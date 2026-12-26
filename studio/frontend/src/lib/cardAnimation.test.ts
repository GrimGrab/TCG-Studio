import { afterEach, describe, expect, it, vi } from 'vitest';
import { decodeFrame, evenly, frameSize, inOrder, isMoving, readExactly, readHeader, readSource, retrim, secondsLeftOut, usualRate } from './cardAnimation';
import { artLabel, hasOwnArt, setArt, shownAnimation, isAnimated } from './cardVersions';

describe('reading animations', () => {
  it('decodes a frame, bottom row first in the file', () => {
    // 4×8, one mip: the block stored first (red) is the bottom half, the second (black, then white in its last pixel) the top.
    const block = new Uint8Array(16);
    const c = new DataView(block.buffer);
    c.setUint16(0, 0xf800, true);
    c.setUint16(8, 0xffff, true);
    c.setUint32(12, 0x15555555, true); // colour 2 (black) everywhere, colour 1 (white) in the last pixel
    const packed = new Uint8Array([1, 16, 0, 0xef, 0xff, ...block]); // deflate's "stored" form
    const buf = new ArrayBuffer(64 + packed.length + 4);
    new Uint8Array(buf).set(packed, 64);
    const v = new DataView(buf);
    v.setUint32(64 + packed.length, packed.length, true);
    v.setUint32(0, 0x54434741, false);
    [2, 4, 8, 1, 1, 1, 16].forEach((n, i) => v.setInt32(4 + i * 4, n, true));
    v.setFloat32(32, 12, true);
    const head = readHeader(buf)!;
    expect(head).toMatchObject({ w: 4, h: 8, alpha: false, frames: 1, fps: 12, starts: [64, 64 + packed.length] });
    // Sizes the writer can't have made are refused before anything is unpacked.
    for (const [at, bad] of [[8, 40000], [8, 5], [28, 1 << 30], [20, 99], [24, 0], [16, 2]]) {
      const copy = buf.slice(0);
      new DataView(copy).setInt32(at, bad, true);
      expect(readHeader(copy)).toBeNull();
    }
    const out = new Uint8ClampedArray(4 * 8 * 4);
    decodeFrame(block, head, out);
    const at = (x: number, y: number) => [...out.slice((y * 4 + x) * 4, (y * 4 + x) * 4 + 4)];
    expect(at(0, 7)).toEqual([255, 0, 0, 255]);
    expect(at(0, 0)).toEqual([0, 0, 0, 255]);
    expect(at(3, 0)).toEqual([255, 255, 255, 255]); // last pixel of the top block = its highest row
  });
  it('stops unpacking at the size a frame has', async () => {
    let sent = 0;
    const stream = (parts: number) => new ReadableStream<Uint8Array>({ pull(c) { if (sent++ < parts) c.enqueue(new Uint8Array(4).fill(7)); else c.close(); } });
    expect([...(await readExactly(stream(2), 8))]).toEqual(Array(8).fill(7));
    sent = 0;
    await expect(readExactly(stream(1), 8)).rejects.toThrow('damaged');
    sent = 0;
    await expect(readExactly(stream(1e6), 8)).rejects.toThrow('damaged');
    expect(sent).toBeLessThan(10);
  });
  it('refuses other files', () => {
    expect(readHeader(new ArrayBuffer(200))).toBeNull();
    expect(readHeader(new ArrayBuffer(10))).toBeNull();
  });
});

describe('timing', () => {
  it('spreads uneven frames over an even rate', () => {
    expect(evenly([100, 200, 100], 10)).toEqual([0, 1, 1, 2]);
    expect(evenly([66, 67, 67], 15)).toEqual([0, 1, 2]);
    expect(evenly([40, 40, 40, 40], 12.5)).toEqual([1, 3]);
    expect(evenly(Array(1000).fill(100), 10, 50)).toHaveLength(50);
  });
  it('finds the source rate', () => {
    expect(usualRate([66, 67, 133, 67])).toBe(15);
    expect(usualRate([5000])).toBe(1);
  });
  it('tells how much of a long source was left out', () => {
    const source = (frames: number, rate: number, seconds: number) => ({ frames: Array(frames).fill({}), rate, seconds });
    expect(secondsLeftOut(source(300, 15, 40))).toBe(20);
    expect(secondsLeftOut(source(150, 15, 40), 30)).toBe(0);
    expect(secondsLeftOut(source(61, 15, 4.1))).toBe(0);
  });
  it('keeps the chosen part at another rate', () => {
    expect(retrim(30, 59, 10 / 15, 40)).toEqual([20, 39]);
    expect(retrim(20, 39, 1.5, 60)).toEqual([30, 59]);
    expect(retrim(20, 60, 1, 61)).toEqual([20, 60]);
    expect(retrim(9, 9, 0.1, 1)).toEqual([0, 0]);
  });
  it('orders numbered pictures and keeps sizes a multiple of 4', () => {
    expect(inOrder([{ name: 'f10.png' }, { name: 'f2.png' }]).map((f) => f.name)).toEqual(['f2.png', 'f10.png']);
    expect(frameSize(63 / 88)).toEqual([512, 716]);
    for (const v of frameSize(0.31)) expect(v % 4).toBe(0);
  });
});

describe('reading a GIF', () => {
  afterEach(() => { vi.unstubAllGlobals(); });
  // The browser's decoder and bitmaps, with frame i lasting durations[i] milliseconds.
  function fakeBrowser(durations: number[]) {
    const bitmaps: { frame: number; closed: number }[] = [];
    let open = 0;
    vi.stubGlobal('ImageDecoder', class {
      tracks = { ready: Promise.resolve(), selectedTrack: { frameCount: durations.length } };
      completed = Promise.resolve();
      async decode({ frameIndex }: { frameIndex: number }) {
        open++;
        return { image: { frame: frameIndex, duration: durations[frameIndex] * 1000, displayWidth: 100, displayHeight: 140, close: () => open-- } };
      }
      close() {}
    });
    vi.stubGlobal('createImageBitmap', async (image: any) => {
      const b = { frame: image.frame, closed: 0, close() { this.closed++; } };
      bitmaps.push(b);
      return b;
    });
    return { bitmaps, open: () => open };
  }
  // Node 18 has no File: the parts of one that are used.
  const file = (name: string) => ({ name, arrayBuffer: async () => new ArrayBuffer(4) }) as File;
  const gif = () => file('cat.gif');
  const options = (more = {}) => ({ size: [512, 716] as [number, number], progress: () => {}, signal: new AbortController().signal, ...more });

  it('spreads the frames by how long they last and keeps only those', async () => {
    const b = fakeBrowser([100, 300, 100]);
    const s = await readSource([gif()], options());
    expect(s.frames.map((f: any) => f.frame)).toEqual([0, 1, 1, 1, 2]);
    expect([s.rate, s.seconds, b.bitmaps.length, b.open()]).toEqual([10, 0.5, 3, 0]);
    expect(b.bitmaps.every((x) => !x.closed)).toBe(true);
  });
  it('keeps no frame a lower rate leaves out', async () => {
    const b = fakeBrowser(Array(1000).fill(50));
    const s = await readSource([gif()], options({ rate: 10 }));
    expect([s.frames.length, b.bitmaps.length, s.seconds]).toEqual([300, 300, 50]);
    expect((s.frames[1] as any).frame).toBe(3); // the frame showing at 0.15 s
  });
  it('frees everything when it is stopped', async () => {
    const b = fakeBrowser([100, 100, 100]);
    const stop = new AbortController();
    const progress = (done: number, of: number) => { if (done / of > 0.7) stop.abort(); };
    await expect(readSource([gif()], options({ signal: stop.signal, progress }))).rejects.toThrow('Stopped');
    expect(b.bitmaps.length).toBeGreaterThan(0);
    expect(b.bitmaps.every((x) => x.closed)).toBe(true);
    expect(b.open()).toBe(0);
  });
  it('tells a still from an animation', async () => {
    fakeBrowser([100]);
    expect(await isMoving([gif()])).toBe(false);
    await expect(readSource([gif()], options())).rejects.toThrow('still picture');
    fakeBrowser([100, 100]);
    expect(await isMoving([gif()])).toBe(true);
    expect(await isMoving([file('a.jpg')])).toBe(false);
    expect(await isMoving([file('a.mp4')])).toBe(true);
    expect(await isMoving([file('1.png'), file('2.png')])).toBe(true);
  });
});

describe('which animation a version plays', () => {
  it('goes version, non-foil version, card, and stops at own pictures', () => {
    const card: any = { image: 'a.png', animation: 'a.tcganim', versionImages: { Gold: 'g.png' }, versionAnimations: { EX: 'ex.tcganim', Silver_foil: '' } };
    expect(shownAnimation(card, '')).toBe('a.tcganim');
    expect(shownAnimation(card, 'FullArt_foil')).toBe('a.tcganim');
    expect(shownAnimation(card, 'EX_foil')).toBe('ex.tcganim');
    expect(shownAnimation(card, 'Silver_foil')).toBe('');
    expect(shownAnimation(card, 'Silver')).toBe('a.tcganim');
    expect(shownAnimation(card, 'Gold')).toBe('');
    expect(shownAnimation(card, 'Gold_foil')).toBe('');
  });
  it('writes and removes them', () => {
    const card: any = {};
    setArt(card, '', { image: 'm.png', animation: 'm.tcganim' });
    setArt(card, 'gold', { image: 'g.png', animation: 'g.tcganim' });
    expect(card).toEqual({ image: 'm.png', animation: 'm.tcganim', versionImages: { Gold: 'g.png' }, versionAnimations: { Gold: 'g.tcganim' } });
    expect(['', 'Gold', 'Gold_foil', 'EX'].map((k) => artLabel(card, k))).toEqual(['Main art', 'Own animation', 'Non-foil art', 'Main art']);
    // A picture replaces the animation, and that version stays still while the main art moves.
    setArt(card, 'Gold', { image: 'g2.png' });
    expect([artLabel(card, 'Gold'), shownAnimation(card, 'Gold'), shownAnimation(card, 'EX')]).toEqual(['Own picture', '', 'm.tcganim']);
    setArt(card, 'Gold', undefined);
    expect([hasOwnArt(card, 'Gold'), shownAnimation(card, 'Gold')]).toEqual([false, 'm.tcganim']);
    setArt(card, 'Base', { image: 'n.png' });
    expect(isAnimated(card)).toBe(false);
    expect(card.image).toBe('n.png');
    expect(card.versionAnimations).toBeUndefined();
  });
});
