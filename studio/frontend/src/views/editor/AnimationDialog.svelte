<script lang="ts">
  // Makes a card animation of the files chosen in CardArt (or another choice made here); cut, speed and fit it with the result
  // playing beside it; Use compresses it into the set's files (Go StartCardAnimation …) and gives it to the card's version.
  // The set's Save puts it in the game, like every picture.
  import { onDestroy, onMount, untrack } from 'svelte';
  import { App, errText, projectFile } from '../../lib/api';
  import { MAX_FRAMES, bytesOf, drawFrame, frameSize, freeSource, isVideo, readSource, retrim, secondsLeftOut, toBase64, type Fit, type Source } from '../../lib/cardAnimation';
  import { openPicked } from '../../lib/pickedFiles';
  import { shownImage } from '../../lib/cardLooks';
  import { MAIN_VERSION, setArt, versionLabel } from '../../lib/cardVersions';

  let { project, card, version = '', chosen, imgBust = 0, notify, onclose }: {
    project: any; card: any;
    /** The version it is for ('' or Base = the card's main picture). */
    version?: string;
    /** The GIF, animated picture, video or numbered pictures it is made of. */
    chosen: File[];
    imgBust?: number; notify?: (t: string, k?: string) => void; onclose: () => void;
  } = $props();

  const main = $derived(!version || version === MAIN_VERSION);
  const RATES = [10, 12, 15, 20, 24, 30];

  let files = $state.raw<File[]>([]);
  let source = $state.raw<Source>();
  let rate = $state(0); // 0 = the source's own
  let from = $state(0);
  let first = $state(0), last = $state(0); // frames kept, both included
  let trimmed = false; // chosen with the sliders, not just all of it
  let speed = $state(1);
  let fit = $state<Fit>('crop');
  let busy = $state(''), done = $state(0), problem = $state('');
  let size = $state<[number, number]>(frameSize(63 / 88));
  let stop: AbortController | undefined;
  let closed = false;

  const video = $derived(files.length === 1 && isVideo(files[0].name));
  const count = $derived(source ? last - first + 1 : 0);
  const fps = $derived(Math.min(60, (source?.rate ?? 15) * speed));
  const leftOut = $derived(source ? secondsLeftOut(source, video ? from : 0) : 0);
  const tooLong = $derived(count > MAX_FRAMES);
  const mb = (b: number) => `${(b / 1e6).toFixed(b < 1e7 ? 1 : 0)} MB`;

  // The animation takes the shape of the picture it replaces (none: a card's).
  onMount(() => {
    const now = projectFile(project.id, shownImage(card, version), imgBust);
    if (!now) { void start(chosen); return; }
    const img = new Image();
    img.onload = () => { size = frameSize(img.naturalWidth / img.naturalHeight); if (!closed) void start(chosen); };
    img.onerror = () => { if (!closed) void start(chosen); };
    img.src = now;
  });
  onDestroy(() => { closed = true; stop?.abort(); freeSource(source); });

  async function pick() {
    problem = '';
    try {
      const other = await App.PickCardArt();
      if (!other?.length || closed) return;
      busy = 'Opening'; done = 0;
      const list = await openPicked(other, (part) => (done = part));
      if (!closed) await start(list);
    } catch (e) {
      busy = '';
      problem = errText(e);
    }
  }

  async function start(list: File[]) {
    files = list; rate = 0; from = 0; speed = 1;
    await read(true);
  }

  async function read(fresh = false, keepTrim = false) {
    stop?.abort();
    const mine = (stop = new AbortController());
    busy = 'Reading'; done = 0; problem = '';
    try {
      const got = await readSource(files, { rate: rate || undefined, from, size: untrack(() => size), signal: mine.signal,
        progress: (n, of) => { if (stop === mine) done = n / of; } });
      if (stop !== mine || closed) { freeSource(got); return; }
      const old = source;
      source = got;
      freeSource(old);
      rate = got.rate;
      // Another rate keeps the part that was chosen (numbered pictures are the same frames at any rate).
      if (keepTrim && trimmed && old) [first, last] = retrim(first, last, files.length > 1 ? 1 : got.rate / old.rate, got.frames.length);
      else { first = 0; last = Math.min(got.frames.length, MAX_FRAMES) - 1; trimmed = false; }
      if (fresh) {
        const shape = (got.frames[0].width / got.frames[0].height) / (size[0] / size[1]);
        fit = shape > 1 / 1.15 && shape < 1.15 ? 'crop' : 'whole';
      }
    } catch (e) {
      if (stop !== mine || mine.signal.aborted) return;
      problem = errText(e);
      if (fresh) { freeSource(source); source = undefined; }
    }
    if (stop === mine) busy = '';
  }

  // The result, playing.
  let canvas = $state<HTMLCanvasElement>();
  $effect(() => {
    if (!canvas || !source) return;
    const ctx = canvas.getContext('2d')!;
    const { frames } = source, a = first, n = Math.max(1, count), per = fps, how = fit;
    canvas.width = size[0]; canvas.height = size[1];
    const started = performance.now();
    let raf = 0, shown = -1;
    const loop = () => {
      const i = a + (Math.floor(((performance.now() - started) / 1000) * per) % n);
      if (i !== shown && frames[i]) drawFrame(ctx, frames[(shown = i)], how);
      raf = requestAnimationFrame(loop);
    };
    loop();
    return () => cancelAnimationFrame(raf);
  });

  async function use() {
    if (!source) return;
    const mine = (stop = new AbortController());
    const list = source.frames.slice(first, last + 1), how = fit, [w, h] = size;
    busy = 'Making the animation'; done = 0; problem = '';
    const work = document.createElement('canvas');
    work.width = w; work.height = h;
    const ctx = work.getContext('2d', { willReadFrequently: true })!;
    const pixels = (i: number) => { drawFrame(ctx, list[i], how); return ctx.getImageData(0, 0, w, h).data; };
    const check = () => { if (mine.signal.aborted) throw new DOMException('Stopped', 'AbortError'); };
    try {
      let seeThrough = false;
      for (let i = 0; i < list.length && !seeThrough; i++) {
        const px = pixels(i);
        for (let p = 3; p < px.length; p += 4) if (px[p] < 250) { seeThrough = true; break; }
        if (i % 8 === 7) { await new Promise((r) => setTimeout(r)); check(); }
      }
      await App.StartCardAnimation(project.id, files[0].name, w, h, fps, list.length, seeThrough);
      for (let i = 0; i < list.length; i++) {
        await App.AddCardAnimationFrame(await toBase64(pixels(i)));
        check();
        done = (i + 1) / list.length;
      }
      // Its first frame is the still picture, shown from afar.
      drawFrame(ctx, list[0], how);
      const still = await App.SaveProjectImage(project.id, files[0].name.replace(/\.[^.]*$/, '') + '_still.png', work.toDataURL('image/png'));
      check();
      const rel = await App.FinishCardAnimation();
      if (closed) return; // closed at the last moment: the card stays as it was
      setArt(card, version, { image: still, animation: rel });
      notify?.(`Animation added${main ? '' : ` for ${versionLabel(version)}`}: save the set to use it in the game.`, 'ok');
      onclose();
    } catch (e) {
      void App.CancelCardAnimation();
      if (!mine.signal.aborted) problem = errText(e);
      busy = '';
    }
  }

  function cancel() { stop?.abort(); onclose(); }
</script>

<!-- Capture: the page behind the dialog doesn't get the Esc as well (it would close the card editor or clear the selection). -->
<svelte:window onkeydowncapture={(e) => { if (e.key === 'Escape') { e.stopPropagation(); cancel(); } }} />

<div class="backdrop" role="presentation">
  <div class="dialog" role="dialog" aria-label="Card animation">
    <h3>Animation for {card.name || card.id}{main ? '' : ` · ${versionLabel(version)}`}</h3>
    <div class="cols">
      <div class="view" style:aspect-ratio="{size[0]} / {size[1]}">
        {#if source}<canvas bind:this={canvas}></canvas>
        {:else}<span class="muted small">{busy ? '' : 'The result plays here'}</span>{/if}
      </div>
      <div class="opts">
        <div class="row">
          <button class:primary={!source} disabled={!!busy} onclick={pick}>{source ? 'Choose another file…' : 'Choose a file…'}</button>
        </div>
        <p class="muted small">A GIF, animated WebP, PNG or AVIF, a video (MP4, WebM), or several pictures at once, one per frame, named in order.</p>
        {#if source}
          <label class="field">Fit
            <select bind:value={fit} disabled={!!busy}>
              <option value="crop">Fill the card (edges cut off)</option>
              <option value="whole">Show all of it (blurred sides)</option>
            </select></label>
          <label class="field">Starts at frame {first + 1}
            <input type="range" min="0" max={source.frames.length - 1} value={first} disabled={!!busy}
              oninput={(e) => { trimmed = true; first = Number(e.currentTarget.value); if (last < first) last = first; }} /></label>
          <label class="field">Ends at frame {last + 1} of {source.frames.length}
            <input type="range" min="0" max={source.frames.length - 1} value={last} disabled={!!busy}
              oninput={(e) => { trimmed = true; last = Number(e.currentTarget.value); if (first > last) first = last; }} /></label>
          <label class="field">Speed {speed.toFixed(2)}×
            <input type="range" min="0.25" max="3" step="0.05" bind:value={speed} disabled={!!busy} /></label>
          <div class="row">
            <label class="field">Frames per second
              <select bind:value={rate} disabled={!!busy} onchange={() => read(false, true)} title={files.length > 1 ? 'How fast the pictures play' : 'Fewer = smaller file and room for a longer clip'}>
                {#each [...new Set([...RATES, source.rate])].sort((a, b) => a - b) as r}<option value={r}>{r}</option>{/each}
              </select></label>
            {#if video && source.seconds > 1}
              <label class="field">Read from second
                <input type="number" min="0" max={Math.floor(source.seconds)} step="0.5" bind:value={from} disabled={!!busy} onchange={() => read()} /></label>
            {/if}
          </div>
          <div class="muted small" title="Twice that when it has transparency">{count} frames · {(count / fps).toFixed(1)} s · up to {mb(bytesOf(size[0], size[1], count, false))}</div>
          {#if leftOut}<div class="notice small">The last {leftOut.toFixed(1)} s are not in here: the clip is too long to read at once.
            {video ? 'Read from a later second, or use fewer frames per second.' : files.length > 1 ? 'Pick fewer pictures.' : 'Use fewer frames per second, or cut the file shorter first.'}</div>{/if}
          {#if tooLong}<div class="notice small">An animation can have {MAX_FRAMES} frames: cut it shorter or use fewer frames per second.</div>{/if}
        {/if}
        {#if problem}<div class="notice err small">{problem}</div>{/if}
        {#if busy}<div class="small">{busy}… {Math.round(done * 100)}%<progress max="1" value={done}></progress></div>{/if}
      </div>
    </div>
    <p class="muted small">In the game it plays while the card is near. From afar its first frame shows as the card's picture.</p>
    <div class="row end">
      <button onclick={cancel}>Cancel</button>
      <button class="primary" disabled={!source || !!busy || tooLong} onclick={use}>Use this animation</button>
    </div>
  </div>
</div>

<style>
  .dialog { background: var(--panel); border: 1px solid var(--line); border-radius: var(--radius); padding: 18px 22px; width: min(720px, 94vw);
    max-height: 94vh; overflow: auto; display: flex; flex-direction: column; gap: 10px; }
  .dialog h3, .dialog p { margin: 0; }
  .cols { display: flex; gap: 18px; align-items: flex-start; }
  .view { width: 260px; flex: none; border: 1px solid var(--line); border-radius: 8px; overflow: hidden; display: grid; place-items: center; background: var(--bg); }
  .view canvas { width: 100%; height: 100%; display: block; }
  .opts { flex: 1; min-width: 0; display: flex; flex-direction: column; gap: 10px; }
  .opts input[type="range"] { width: 100%; }
  progress { width: 100%; }
  .end { justify-content: flex-end; }
</style>
