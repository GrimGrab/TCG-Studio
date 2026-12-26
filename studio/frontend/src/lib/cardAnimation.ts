// Card animations. Playing: .tcganim files (Go internal/cardanim: block-compressed frames, rows bottom-up, each deflated) in the previews, one
// shared player per file. Making: reads a GIF, animated WebP/PNG/AVIF, video or numbered pictures with the browser's own
// decoders into evenly timed frames, which AnimationDialog fits to the card and sends to Go.

// ---- reading .tcganim

const HEADER = 64;
export type AnimHeader = { w: number; h: number; alpha: boolean; frames: number; size: number; fps: number;
  /** Where each frame starts in the file; one more = where the last ends. */
  starts: number[] };

export function readHeader(buf: ArrayBuffer): AnimHeader | null {
  if (buf.byteLength < HEADER) return null;
  const v = new DataView(buf);
  const int = (i: number) => v.getInt32(4 + i * 4, true);
  if (v.getUint32(0, false) !== 0x54434741 || int(0) !== 2) return null; // "TCGA", version 2
  const w = int(1), h = int(2), format = int(3), mips = int(4);
  const head = { w, h, alpha: format === 3, frames: int(5), size: int(6), fps: v.getFloat32(32, true), starts: [HEADER] };
  // Sets come from other people too: no sizes the writer (Go cardanim) can't have made.
  if (w < 4 || h < 4 || w > 4096 || h > 4096 || w % 4 || h % 4 || (format !== 1 && format !== 3) || mips < 1 || mips > 13) return null;
  let size = 0;
  for (let i = 0; i < mips; i++) size += Math.ceil(Math.max(1, w >> i) / 4) * Math.ceil(Math.max(1, h >> i) / 4) * (head.alpha ? 16 : 8);
  if (head.size !== size || !(head.fps > 0 && head.fps <= 60)) return null;
  const table = buf.byteLength - head.frames * 4; // the frames' lengths
  if (head.frames < 1 || table < HEADER) return null;
  for (let i = 0; i < head.frames; i++) head.starts.push(head.starts[i] + v.getUint32(table + i * 4, true));
  return head.starts[head.frames] === table ? head : null;
}

/** Exactly size bytes of a stream; a longer one is stopped there (a small packed file can unpack to gigabytes). */
export async function readExactly(stream: ReadableStream<Uint8Array>, size: number): Promise<Uint8Array> {
  const out = new Uint8Array(size), reader = stream.getReader();
  for (let at = 0; ;) {
    const { done, value } = await reader.read();
    if (done && at === size) return out;
    if (done || at + value.length > size) {
      void reader.cancel().catch(() => {});
      throw new Error('damaged animation');
    }
    out.set(value, at);
    at += value.length;
  }
}

async function unpackFrame(buf: ArrayBuffer, head: AnimHeader, frame: number): Promise<Uint8Array> {
  const packed = new Blob([new Uint8Array(buf, head.starts[frame], head.starts[frame + 1] - head.starts[frame])]);
  return readExactly(packed.stream().pipeThrough(new DecompressionStream('deflate-raw')), head.size);
}

/** Decodes the full-size level of an unpacked frame into out (RGBA, top row first). */
export function decodeFrame(b: Uint8Array, head: AnimHeader, out: Uint8ClampedArray) {
  const { w, h, alpha } = head;
  const pal = new Uint8Array(12), apal = new Uint8Array(8);
  const block = alpha ? 16 : 8;
  let at = 0;
  for (let by = 0; by < h; by += 4) for (let bx = 0; bx < w; bx += 4, at += block) {
    const c = alpha ? at + 8 : at;
    const c0 = b[c] | (b[c + 1] << 8), c1 = b[c + 2] | (b[c + 3] << 8);
    for (let e = 0; e < 2; e++) {
      const v = e ? c1 : c0, r = v >> 11, g = (v >> 5) & 63, bl = v & 31;
      pal[e * 3] = (r << 3) | (r >> 2); pal[e * 3 + 1] = (g << 2) | (g >> 4); pal[e * 3 + 2] = (bl << 3) | (bl >> 2);
    }
    for (let k = 0; k < 3; k++) {
      pal[6 + k] = (2 * pal[k] + pal[3 + k] + 1) / 3;
      pal[9 + k] = (pal[k] + 2 * pal[3 + k] + 1) / 3;
    }
    if (alpha) {
      const a0 = b[at], a1 = b[at + 1];
      apal[0] = a0; apal[1] = a1;
      for (let k = 1; k < 7; k++) apal[k + 1] = a0 > a1 ? ((7 - k) * a0 + k * a1 + 3) / 7 : a0; // the writer uses the eight-step mode, or one value
    }
    for (let i = 0; i < 16; i++) {
      const x = bx + (i & 3), y = by + (i >> 2);
      if (x >= w || y >= h) continue;
      const p = ((b[c + 4 + (i >> 2)] >> ((i & 3) * 2)) & 3) * 3;
      const o = ((h - 1 - y) * w + x) * 4;
      out[o] = pal[p]; out[o + 1] = pal[p + 1]; out[o + 2] = pal[p + 2];
      if (alpha) {
        const bit = i * 3, byte = at + 2 + (bit >> 3);
        const pair = b[byte] | (bit >> 3 < 5 ? b[byte + 1] << 8 : 0);
        out[o + 3] = apal[(pair >> (bit & 7)) & 7];
      } else out[o + 3] = 255;
    }
  }
}

type OnFrame = (frame: HTMLCanvasElement) => void;
type Player = { watchers: Set<OnFrame>; canvas?: HTMLCanvasElement; stop: () => void };
const players = new Map<string, Player>();

/**
 * Plays an animation: onframe gets a canvas with each new frame, shared by everything showing the same file (don't keep or
 * change it). Returns what stops it. A file that can't be read never calls back, so the still picture stays.
 */
export function playAnimation(url: string, onframe: OnFrame): () => void {
  let p = players.get(url);
  if (!p) players.set(url, (p = startPlayer(url)));
  const player = p;
  player.watchers.add(onframe);
  if (player.canvas) onframe(player.canvas);
  return () => {
    player.watchers.delete(onframe);
    if (player.watchers.size) return;
    player.stop();
    if (players.get(url) === player) players.delete(url);
  };
}

function startPlayer(url: string): Player {
  const abort = new AbortController();
  const player: Player = { watchers: new Set(), stop: () => abort.abort() };
  (async () => {
    const res = await fetch(url, { signal: abort.signal });
    if (!res.ok) return;
    const buf = await res.arrayBuffer();
    const head = readHeader(buf);
    if (!head || abort.signal.aborted) return;
    const canvas = document.createElement('canvas');
    canvas.width = head.w; canvas.height = head.h;
    const ctx = canvas.getContext('2d')!;
    const image = ctx.createImageData(head.w, head.h);
    const started = performance.now();
    for (let last = -1; !abort.signal.aborted;) {
      const f = Math.floor(((performance.now() - started) / 1000) * head.fps) % head.frames;
      if (f !== last) {
        last = f;
        const frame = await unpackFrame(buf, head, f);
        if (abort.signal.aborted) return;
        decodeFrame(frame, head, image.data);
        ctx.putImageData(image, 0, 0);
        player.canvas = canvas;
        for (const w of [...player.watchers]) w(canvas);
      }
      await new Promise(requestAnimationFrame);
    }
  })().catch(() => { /* aborted or unreadable: the still picture stays */ });
  return player;
}

// ---- reading what the player picked

/** Most frames an animation keeps (each up to a quarter megabyte in the file), and most read from pictures to pick from
 * (all in memory, up to 4 MB each; a video is read MAX_FRAMES at a time, from any second). */
export const MAX_FRAMES = 150;
export const MAX_READ = 300;

const MIME: Record<string, string> = { gif: 'image/gif', webp: 'image/webp', png: 'image/png', apng: 'image/png', avif: 'image/avif', jpg: 'image/jpeg', jpeg: 'image/jpeg' };
const ext = (name: string) => name.split('.').pop()?.toLowerCase() ?? '';
export const isVideo = (name: string) => ['mp4', 'm4v', 'webm', 'mov'].includes(ext(name));

/** Whether chosen files make an animation (a video, several pictures, an animated picture) and not one still picture. */
export async function isMoving(files: File[]): Promise<boolean> {
  if (files.length !== 1) return files.length > 1;
  const [file] = files, type = MIME[ext(file.name)], Decoder = (globalThis as any).ImageDecoder;
  if (isVideo(file.name)) return true;
  if (!type || type === 'image/jpeg' || !Decoder) return false;
  const dec = new Decoder({ data: await file.arrayBuffer(), type });
  try {
    await dec.tracks.ready;
    await dec.completed;
    return (dec.tracks.selectedTrack?.frameCount ?? 0) > 1;
  } catch {
    return false; // not readable here: adding it as a picture says what is wrong
  } finally {
    dec.close();
  }
}

/** Pictures in the order a person means: 2.png before 10.png. */
export const inOrder = <T extends { name: string }>(files: T[]): T[] =>
  [...files].sort((a, b) => a.name.localeCompare(b.name, undefined, { numeric: true }));

/**
 * Which source frame shows at each tick of an even rate, for frames that last different times (milliseconds): at least one
 * tick, at most max.
 */
export function evenly(durations: number[], rate: number, max = MAX_READ): number[] {
  const total = durations.reduce((a, b) => a + b, 0);
  const n = Math.max(1, Math.min(max, Math.round((total / 1000) * rate)));
  const out: number[] = [];
  let i = 0, end = durations[0] ?? 0;
  for (let k = 0; k < n; k++) {
    const t = ((k + 0.5) * 1000) / rate; // the middle of the tick: rounded frame times don't land on the wrong side
    while (t >= end && i < durations.length - 1) end += durations[++i];
    out.push(i);
  }
  return out;
}

/** The rate a source with these frame times was made for (its usual frame), 1–30. */
export function usualRate(durations: number[]): number {
  const mid = [...durations].sort((a, b) => a - b)[durations.length >> 1] || 100;
  return Math.max(1, Math.min(30, Math.round(1000 / mid)));
}

/** frames: evenly timed at rate; the same bitmap may stand at several places. seconds: the source's whole length, also
 * when it was too long to read all of it. */
export type Source = { frames: ImageBitmap[]; rate: number; seconds: number };
export const freeSource = (s: Source | undefined) => { for (const f of new Set(s?.frames)) f.close(); };

type ReadOptions = {
  /** Frames per second to read at (undefined = the source's own; videos 15). */
  rate?: number;
  /** Videos: the second to start reading at. */
  from?: number;
  /** The card picture's size: frames are kept no larger than needed to cover it. */
  size: [number, number];
  progress: (done: number, of: number) => void;
  signal: AbortSignal;
};

/** The same part of a source (first and last frame, both included) after it was read at another rate: ratio = new / old. */
export function retrim(first: number, last: number, ratio: number, frames: number): [number, number] {
  const a = Math.min(frames - 1, Math.round(first * ratio));
  return [a, Math.max(a, Math.min(frames, Math.round((last + 1) * ratio)) - 1)];
}

/** Seconds of the source that were read; the rest was over the limit (`from` = where a video was read from). */
export const secondsLeftOut = (s: Source, from = 0): number => {
  const left = s.seconds - from - s.frames.length / s.rate;
  return left > 0.5 ? left : 0;
};

/** Reads the picked file (or numbered pictures) into evenly timed frames. */
export async function readSource(files: File[], o: ReadOptions): Promise<Source> {
  if (!files.length) throw new Error('No file was picked.');
  if (files.length > 1) return readPictures(inOrder(files), o);
  return isVideo(files[0].name) ? readVideo(files[0], o) : readAnimated(files[0], o);
}

const stopped = (o: ReadOptions) => { if (o.signal.aborted) throw new DOMException('Stopped', 'AbortError'); };

function shrink(from: ImageBitmapSource, w: number, h: number, size: [number, number]): Promise<ImageBitmap> {
  const s = Math.min(1, Math.max(size[0] / w, size[1] / h));
  return createImageBitmap(from, { resizeWidth: Math.max(1, Math.round(w * s)), resizeHeight: Math.max(1, Math.round(h * s)), resizeQuality: 'high' });
}

async function readAnimated(file: File, o: ReadOptions): Promise<Source> {
  const Decoder = (globalThis as any).ImageDecoder;
  if (!Decoder) throw new Error('This PC’s WebView2 is too old to read animated pictures: update Microsoft Edge WebView2.');
  const type = MIME[ext(file.name)];
  if (!type) throw new Error(`${file.name} is not a GIF, WebP, PNG, AVIF or video.`);
  const dec = new Decoder({ data: await file.arrayBuffer(), type });
  const frames: ImageBitmap[] = [];
  try {
    await dec.tracks.ready;
    await dec.completed;
    const n: number = dec.tracks.selectedTrack?.frameCount ?? 0;
    if (n < 2) throw new Error(`${file.name} is a still picture: pick an animated one, a video, or several pictures at once.`);
    // First how long every frame lasts, then only the frames that are used are kept: a long GIF doesn't fill the memory.
    // Frames of up to 10 ms play at 100 ms, as browsers do with such GIFs.
    const durations: number[] = [];
    for (let i = 0; i < n; i++) {
      stopped(o);
      const { image } = await dec.decode({ frameIndex: i });
      const ms = (image.duration ?? 0) / 1000;
      image.close();
      durations.push(ms > 10 ? ms : 100);
      o.progress((i + 1) / 2, n);
    }
    const rate = o.rate ?? usualRate(durations);
    const picks = evenly(durations, rate);
    for (const [k, i] of picks.entries()) {
      stopped(o);
      if (k && i === picks[k - 1]) { frames.push(frames[k - 1]); continue; }
      const { image } = await dec.decode({ frameIndex: i });
      try {
        frames.push(await shrink(image, image.displayWidth, image.displayHeight, o.size));
      } finally {
        image.close();
      }
      o.progress(picks.length + k + 1, picks.length * 2);
    }
    return { frames, rate, seconds: durations.reduce((a, b) => a + b, 0) / 1000 };
  } catch (e) {
    for (const b of frames) b.close();
    throw e;
  } finally {
    dec.close();
  }
}

async function readPictures(files: File[], o: ReadOptions): Promise<Source> {
  const frames: ImageBitmap[] = [];
  const list = files.slice(0, MAX_READ);
  const rate = o.rate ?? 15;
  try {
    for (const f of list) {
      stopped(o);
      if (isVideo(f.name)) throw new Error('Pick one video, or several pictures.');
      const whole = await createImageBitmap(f).catch(() => { throw new Error(`${f.name} could not be read.`); });
      frames.push(await shrink(whole, whole.width, whole.height, o.size));
      whole.close();
      o.progress(frames.length, list.length);
    }
  } catch (e) {
    for (const b of frames) b.close();
    throw e;
  }
  return { frames, rate, seconds: files.length / rate };
}

async function readVideo(file: File, o: ReadOptions): Promise<Source> {
  const url = URL.createObjectURL(file);
  const v = document.createElement('video');
  v.muted = true;
  v.preload = 'auto';
  const wait = (event: string, act: () => void) => new Promise<void>((ok, no) => {
    const done = () => { v.removeEventListener(event, yes); v.removeEventListener('error', bad); };
    const yes = () => { done(); ok(); };
    const bad = () => { done(); no(new Error(`${file.name} can’t be played here. MP4 (H.264) and WebM work.`)); };
    v.addEventListener(event, yes);
    v.addEventListener('error', bad);
    act();
  });
  const frames: ImageBitmap[] = [];
  try {
    await wait('loadeddata', () => { v.src = url; });
    // Some WebMs don't say how long they are until the end was looked for.
    if (!isFinite(v.duration)) await wait('durationchange', () => { v.currentTime = 1e7; });
    const rate = o.rate ?? 15, from = Math.max(0, Math.min(o.from ?? 0, v.duration - 1 / rate));
    const n = Math.max(1, Math.min(MAX_FRAMES, Math.floor((v.duration - from) * rate)));
    for (let i = 0; i < n; i++) {
      stopped(o);
      const t = Math.min(from + (i + 0.5) / rate, v.duration);
      if (Math.abs(v.currentTime - t) > 1e-4) await wait('seeked', () => { v.currentTime = t; });
      frames.push(await shrink(v, v.videoWidth, v.videoHeight, o.size));
      o.progress(i + 1, n);
    }
    return { frames, rate, seconds: v.duration };
  } catch (e) {
    for (const b of frames) b.close();
    throw e;
  } finally {
    v.removeAttribute('src');
    v.load();
    URL.revokeObjectURL(url);
  }
}

// ---- fitting frames to the card

/** crop = fills the card, the overhang is cut off; whole = all of it, the free sides filled with a blurred copy. */
export type Fit = 'crop' | 'whole';

/** The frame size for a card picture of this shape: 512 wide like card art (taller shapes smaller), a multiple of 4. */
export function frameSize(aspect: number): [number, number] {
  const a = aspect > 0.2 && aspect < 5 ? aspect : 63 / 88;
  const s = Math.min(1, 1024 / (512 / a));
  const by4 = (v: number) => Math.max(4, Math.round(v / 4) * 4);
  return [by4(512 * s), by4((512 * s) / a)];
}

export function drawFrame(ctx: CanvasRenderingContext2D | OffscreenCanvasRenderingContext2D, img: ImageBitmap, fit: Fit) {
  const { width: w, height: h } = ctx.canvas;
  const put = (s: number, grow = 0) => {
    const iw = img.width * s + grow, ih = img.height * s + grow;
    ctx.drawImage(img, (w - iw) / 2, (h - ih) / 2, iw, ih);
  };
  ctx.clearRect(0, 0, w, h);
  ctx.imageSmoothingQuality = 'high';
  const cover = Math.max(w / img.width, h / img.height), inside = Math.min(w / img.width, h / img.height);
  if (fit === 'crop' || cover / inside < 1.005) { put(cover); return; }
  ctx.filter = 'blur(22px) brightness(0.75)';
  put(cover, 90); // past the edges, where the blur fades out
  ctx.filter = 'none';
  put(inside);
}

/** The most an animation can take in its file. */
export const bytesOf = (w: number, h: number, frames: number, seeThrough: boolean) => ((w * h * 4) / 3) * (seeThrough ? 1 : 0.5) * frames;

export function toBase64(px: Uint8ClampedArray): Promise<string> {
  return new Promise((ok, no) => {
    const r = new FileReader();
    r.onload = () => ok((r.result as string).split(',', 2)[1]);
    r.onerror = () => no(r.error);
    r.readAsDataURL(new Blob([px as any]));
  });
}
