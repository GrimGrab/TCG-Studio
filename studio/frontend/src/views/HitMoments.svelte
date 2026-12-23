<script lang="ts">
  // Hit moments page: plays the reveals of big pulls (lib/momentStage.ts: drawn by the mod's own code) on cards of this setup's sets.
  // Its settings are the mod's [Hit moments] (one write, App.SaveModSettings); the preview plays with the unsaved ones.
  import { onMount } from 'svelte';
  import { App, errText } from '../lib/api';
  import { Draft } from '../lib/draft.svelte';
  import SaveBar from './SaveBar.svelte';
  import { projectFile } from '../lib/urls';
  import { MOMENTS, TIERS, momentInfo, type MomentId } from '../lib/hitMoments';
  import { openStage, type MomentStage } from '../lib/momentStage';
  import { playMomentSound, stopMomentSound } from '../lib/hitMomentSound';

  let { notify }: { notify: (t: string, k?: string) => void } = $props();

  type Pick = { name: string; url: string; price: number };
  let canvas = $state<HTMLCanvasElement>();
  let sets = $state<{ id: string; name: string }[]>([]);
  let setId = $state('');
  let cards = $state<Pick[]>([]); // the set's most valuable ones
  let cardAt = $state(0);
  let moment = $state<MomentId>('gold');

  // The settings by key, as the file has them (text). Without the mod: its defaults, for trying things out.
  const SECTION = 'Hit moments';
  const draft = new Draft<Record<string, string>>({});
  let loaded = $state(false);
  let ready = $state(false);
  let problem = $state('');
  let noStage = $state(''); // why the effects can't be drawn
  let saving = $state(false);
  let gameRunning = $state(false);
  const strength = $derived(+draft.value.HitStrength || 1);
  const speed = $derived(+draft.value.HitSpeed || 1);
  const volume = $derived(+(draft.value.HitVolume ?? 1));
  const calm = $derived(draft.value.ReduceFlashing === 'true');
  const outOfOrder = $derived(loaded && !(+draft.value.HitPriceGood < +draft.value.HitPriceBig && +draft.value.HitPriceBig < +draft.value.HitPriceJackpot));

  function show(sections: any[]) {
    draft.reset(Object.fromEntries((sections.find((s) => s.name === SECTION)?.entries ?? []).map((e: any) => [e.key, e.value])));
    loaded = true;
  }

  function showFile(v: any) {
    show(v.sections);
    gameRunning = v.gameRunning;
    ready = true;
  }

  async function save() {
    const before = draft.stored();
    saving = true;
    try {
      showFile(await App.SaveModSettings(Object.keys(before).filter((k) => before[k] !== draft.value[k]).map((k) => ({ section: SECTION, key: k, value: String(draft.value[k]) }))));
      notify(gameRunning ? 'Saved. The next pack you open in the game uses it.' : 'Saved.', 'ok');
    } catch (e) { notify(errText(e), 'error'); }
    saving = false;
  }

  const chosen = (key: string) => (draft.value[key] ?? '').split(',').map((x) => x.trim()).filter((x) => x && x !== 'None');
  function choose(key: string, kind: string, on: boolean) {
    const now = chosen(key);
    draft.value[key] = MOMENTS.map((m) => m.kind).filter((k) => (k === kind ? on : now.includes(k))).join(', ') || 'None';
  }

  let cardImage: HTMLImageElement | null = null;
  let backImage: HTMLImageElement | null = null;
  let stage = $state.raw<MomentStage>();
  let closed = false;
  let time = 0, running = false, frame = 0, last = 0;
  const card = $derived<Pick | undefined>(cards[cardAt]);

  onMount(() => {
    void start();
    const resize = new ResizeObserver(() => { fit(); draw(); });
    if (canvas) {
      resize.observe(canvas);
      openStage(canvas).then((s) => { if (closed) s.close(); else { stage = s; draw(); } }).catch((e) => (noStage = errText(e)));
    }
    return () => { closed = true; stage?.close(); resize.disconnect(); cancelAnimationFrame(frame); stopMomentSound(); };
  });

  async function start() {
    try { showFile(await App.ModSettings()); } catch (e) {
      problem = errText(e);
      try { show(await App.ModSettingDefaults()); } catch (e2) { notify(errText(e2), 'error'); }
    }
    try {
      const back = await App.GlobalCardBack();
      if (back) backImage = await picture(back);
      sets = ((await App.ListProjects()) ?? []).filter((s: any) => s.cover).map((s: any) => ({ id: s.id, name: s.name }));
      if (sets.length) { setId = sets[0].id; await loadSet(); } else rest();
    } catch (e) { notify(errText(e), 'error'); }
  }

  function picture(url: string): Promise<HTMLImageElement | null> {
    return new Promise((done) => {
      const i = new Image();
      i.onload = () => done(i);
      i.onerror = () => done(null);
      i.src = url;
    });
  }

  async function loadSet() {
    const id = setId;
    try {
      const p = await App.LoadProject(id);
      if (id !== setId) return; // another set was chosen meanwhile
      cards = (p.set?.cards ?? []).filter((c) => c.image).sort((a, b) => (b.price?.base ?? 0) - (a.price?.base ?? 0)).slice(0, 25)
        .map((c) => ({ name: c.name, url: projectFile(id, c.image), price: c.price?.base ?? 0 }));
      await showCard(0);
    } catch (e) { notify(errText(e), 'error'); }
  }

  async function showCard(n: number) {
    cardAt = cards.length ? (n + cards.length) % cards.length : 0;
    const url = cards[cardAt]?.url, img = url ? await picture(url) : null;
    if (url !== cards[cardAt]?.url) return;
    cardImage = img;
    rest();
  }

  /** The card as it lies after the moment. */
  function rest() {
    running = false;
    stopMomentSound();
    time = momentInfo(moment).length;
    fit();
    draw();
  }

  function play(id: MomentId = moment) {
    if (!stage) return;
    moment = id;
    time = 0;
    last = performance.now();
    if (volume > 0) playMomentSound(id, volume, speed, last).catch((e) => notify('The sound could not be played: ' + errText(e), 'error')); else stopMomentSound();
    if (!running) { running = true; frame = requestAnimationFrame(tick); }
  }

  function tick(now: number) {
    if (!running) return;
    time += Math.min(0.05, (now - last) / 1000) * speed;
    last = now;
    draw();
    if (time < momentInfo(moment).length) frame = requestAnimationFrame(tick); else running = false;
  }

  function fit() {
    if (!canvas) return;
    canvas.width = Math.round(canvas.clientWidth * devicePixelRatio);
    canvas.height = Math.round(canvas.clientHeight * devicePixelRatio);
  }

  function draw() {
    stage?.draw(moment, time, { card: cardImage, back: backImage, price: card?.price ?? 0, strength, calm });
  }
</script>

{#if ready}<SaveBar dirty={draft.dirty} {saving} onsave={save} onrevert={() => draft.revert()} />{/if}

<div class="setpages scroll">
  <div class="pane">
    <header class="pane-hero">
      <div class="grow">
        <h1>Hit moments</h1>
        <div class="muted small">How a big pull is revealed when you open a pack.</div>
      </div>
    </header>
    {#if problem}<div class="notice">You can try the effects here, but not save anything: {problem}</div>{/if}
    {#if noStage}<div class="notice">The effects can't be shown here: {noStage}</div>{/if}
    <div class="page-cols">
      <div class="left">
        <div class="block player">
          <canvas bind:this={canvas} onclick={() => play()} title="Click to play again"></canvas>
          <div class="bfoot">
            <button class="primary" disabled={!stage} onclick={() => play()}>▶ Play</button>
            {#if sets.length}
              <select bind:value={setId} onchange={loadSet} aria-label="Set">{#each sets as s (s.id)}<option value={s.id}>{s.name}</option>{/each}</select>
            {/if}
            <div class="grow"></div>
            <button disabled={cards.length < 2} onclick={() => showCard(cardAt - 1)} aria-label="Previous card">‹</button>
            <span class="small">{card?.name ?? 'No card pictures in this setup yet'}</span>
            <button disabled={cards.length < 2} onclick={() => showCard(cardAt + 1)} aria-label="Next card">›</button>
          </div>
        </div>
        <div class="block">
          <div class="bhead"><h2>Effects</h2><span class="muted small">Click one to play it.</span></div>
          <div class="effects">
            {#each MOMENTS as m (m.id)}
              <button class="moment" class:on={moment === m.id} onclick={() => play(m.id)}>
                <b>{m.name}</b><span class="muted small">{m.about}</span>
              </button>
            {/each}
          </div>
        </div>
      </div>
      {#if loaded}<aside class="page-side">
        <div class="block">
          <div class="bhead"><h2>In the game</h2></div>
          <label class="check"><input type="checkbox" checked={draft.value.HitMoments === 'true'} onchange={(e) => (draft.value.HitMoments = String(e.currentTarget.checked))} /> Play hit moments when I open packs</label>
        </div>
        {#each TIERS as t (t.price)}
          <div class="block">
            <div class="bhead"><h2>{t.name}</h2></div>
            <label class="field">Cards worth at least ($)
              <input type="number" min="0" max="100000" step="1" value={draft.value[t.price]} oninput={(e) => (draft.value[t.price] = e.currentTarget.value)} />
            </label>
            <div class="picks">
              {#each MOMENTS as m (m.id)}
                <label class="check"><input type="checkbox" checked={chosen(t.effects).includes(m.kind)} onchange={(e) => choose(t.effects, m.kind, e.currentTarget.checked)} /> {m.name}</label>
              {/each}
            </div>
            <div class="muted small">{chosen(t.effects).length > 1 ? 'One of these plays, at random.' : chosen(t.effects).length ? 'This one always plays.' : 'None chosen: these cards open as usual.'}</div>
          </div>
        {/each}
        {#if outOfOrder}<div class="notice">The prices should go up from Good hit to Jackpot. As they are, a card gets the last tier in the list whose price it reaches.</div>{/if}
        <div class="block">
          <div class="bhead"><h2>Look and sound</h2></div>
          <label class="field">Strength {Math.round(strength * 100)}%<input type="range" min="0.5" max="1.5" step="0.05" value={strength} oninput={(e) => (draft.value.HitStrength = e.currentTarget.value)} /></label>
          <label class="field">Speed {Math.round(speed * 100)}%<input type="range" min="0.5" max="2" step="0.05" value={speed} oninput={(e) => (draft.value.HitSpeed = e.currentTarget.value)} /></label>
          <label class="field">Volume {Math.round(volume * 100)}%<input type="range" min="0" max="1" step="0.05" value={volume} oninput={(e) => (draft.value.HitVolume = e.currentTarget.value)} /></label>
          <label class="check"><input type="checkbox" checked={calm} onchange={(e) => (draft.value.ReduceFlashing = String(e.currentTarget.checked))} /> Reduce flashing</label>
        </div>
      </aside>{/if}
    </div>
  </div>
</div>

<style>
  .scroll { flex: 1; min-height: 0; overflow: auto; }
  /* Stays in view while the page scrolls. */
  .player { position: sticky; top: 0; z-index: 2; }
  canvas { display: block; width: 100%; max-width: calc(55vh * 16 / 9); margin: 0 auto; aspect-ratio: 16 / 9; border-radius: 6px; cursor: pointer; }
  .left { display: flex; flex-direction: column; gap: 14px; min-width: 0; align-self: stretch; }
  .page-side { position: static; }
  .effects { display: grid; grid-template-columns: repeat(auto-fill, minmax(230px, 1fr)); gap: 8px; }
  .picks { display: grid; grid-template-columns: 1fr 1fr; gap: 4px 10px; }
  .moment { display: flex; flex-direction: column; align-items: flex-start; gap: 3px; text-align: left; white-space: normal; }
  .moment.on { border-color: var(--accent); }
</style>
