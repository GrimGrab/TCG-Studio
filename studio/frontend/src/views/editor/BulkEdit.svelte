<script lang="ts">
  import { App, projectFile, setRarities, rarityName, ELEMENTS, LANES, money, errText } from '../../lib/api';
  import VersionGrid from './VersionGrid.svelte';
  import ShaderGrid, { FOLLOW, MIXED } from './ShaderGrid.svelte';
  import { cardShader, inheritLabel, setShader, writeCardShader } from '../../lib/cardVersions';
  import { ALL_VERSIONS, MAIN_VERSION, cardVersions, followSet, hasOwnVersions, versionsWithArt, writeCardVersions } from '../../lib/cardVersions';
  import { addToPack as addCards, removeFromPack as removeCards } from '../../lib/packPools';
  import type { Goto } from '../../lib/setNav';

  let { project, cards, notify, ondelete, goto, imgBust = 0 }: {
    project: any; cards: any[]; notify: (t: string, k?: string) => void; ondelete: () => void; goto?: Goto; imgBust?: number;
  } = $props();

  let rotating = $state(false);
  async function rotate(turns: number, onlyLandscape: boolean) {
    rotating = true;
    try {
      const turned = await App.RotateCardImages(project.id, cards.filter((c) => !c.animation).map((c) => c.image).filter(Boolean), turns, onlyLandscape);
      const n = Object.keys(turned).length;
      for (const c of cards) if (!c.animation && turned[c.image]) c.image = turned[c.image]; // new files: the game sees them once the set is saved
      if (n) notify(`Rotated ${n} image(s) — Save to put ${n === 1 ? 'it' : 'them'} in the game.`, 'ok');
      else notify(onlyLandscape ? 'No landscape images among the selected cards.' : 'Nothing to rotate.', 'ok');
    } catch (e) { notify(errText(e), 'error'); }
    rotating = false;
  }

  let rarity = $state('');
  let element = $state('');
  let factor = $state(1.25);
  let setBase = $state<number | null>(null);
  let foil = $state<number | null>(null);
  let lanes = $state<(number | null)[]>([null, null, null, null]);
  let packId = $state('');

  /** Shows a field's value when every selected card agrees, otherwise "mixed". */
  function common<T>(get: (c: any) => T): T | 'mixed' {
    const v = get(cards[0]);
    return cards.every((c) => JSON.stringify(get(c)) === JSON.stringify(v)) ? v : 'mixed';
  }

  const locked = (c: any) => !!project.meta?.cards?.[c.id]?.locked;
  const unlocked = $derived(cards.filter((c) => !locked(c)));
  const total = $derived(cards.reduce((s, c) => s + c.price.base, 0));

  function apply(label: string, fn: (c: any) => void, list = cards) {
    list.forEach(fn);
    notify(`${label} → ${list.length} card(s)`, 'ok');
  }

  function setLock(v: boolean) {
    project.meta.cards ??= {};
    for (const c of cards) project.meta.cards[c.id] = { ...(project.meta.cards[c.id] ?? {}), locked: v };
    notify(v ? `Locked ${cards.length} card(s)` : `Unlocked ${cards.length} card(s)`, 'ok');
  }

  // Card versions of the selected cards: on = every one has it, mixed = some have it. Clicking a version gives it to all of
  // them (or takes it from all when every one has it); a card left with its set's list follows the set again.
  const lists = $derived(cards.map((c) => cardVersions(project.set, c)));
  const allHave = $derived(new Set(ALL_VERSIONS.filter((k) => lists.every((l) => l.has(k)))));
  const someHave = $derived(new Set(ALL_VERSIONS.filter((k) => lists.some((l) => l.has(k)))));
  const ownCount = $derived(cards.filter(hasOwnVersions).length);
  const artCount = $derived(cards.filter((c) => versionsWithArt(c).size > 0).length);

  function toggleVersion(k: string) {
    const take = allHave.has(k);
    let skipped = 0;
    for (const c of cards) {
      const next = new Set(cardVersions(project.set, c));
      if (take) next.delete(k); else next.add(k);
      if (next.size === 0) { skipped++; continue; } // a card keeps at least one version
      writeCardVersions(project.set, c, next);
    }
    if (skipped) notify(`${skipped} card(s) kept ${k.replace('_foil', ' foil')}: it is their only version.`);
  }

  // Shaders of the selected cards: one choice per version for all of them.
  let shaders = $state<{ id: string; name: string; builtIn?: boolean }[]>([]);
  $effect(() => { App.ListShaders().then((l) => (shaders = l ?? [])).catch(() => (shaders = [])); });
  let wholeShader = $state(FOLLOW);
  function commonShader(k: string): string {
    const first = cardShader(cards[0], k) ?? FOLLOW;
    return cards.every((c) => (cardShader(c, k) ?? FOLLOW) === first) ? first : MIXED;
  }
  function setShaderForAll(k: string, v: string) {
    if (v === MIXED) return;
    for (const c of cards) writeCardShader(c, k, v === FOLLOW ? undefined : v);
  }
  const shaderName = (id: string) => shaders.find((s) => s.id === id)?.name || 'missing shader';

  function onlyWithArt() {
    let n = 0;
    for (const c of cards) {
      const art = versionsWithArt(c);
      if (!art.size) continue;
      writeCardVersions(project.set, c, new Set([MAIN_VERSION, ...art])); // Base = the main image
      n++;
    }
    notify(n ? `${n} card(s) now have only the versions with their own picture.` : 'None of the selected cards has version pictures.', 'ok');
  }

  function addToPack() {
    const p = project.set.packs.find((p: any) => p.id === packId);
    if (!p) return;
    addCards(project.set, p, cards.map((c) => c.id));
    notify(`Pack "${p.name}" now draws from ${p.cards.length} specific cards`, 'ok');
  }

  function takeFromPack() {
    const p = project.set.packs.find((p: any) => p.id === packId);
    if (!p) return;
    const why = removeCards(project.set, p, cards.map((c) => c.id));
    if (why) notify(why, 'error');
    else notify(`Pack "${p.name}" now draws from ${p.cards.length} specific cards`, 'ok');
  }
</script>

<div class="bulk">
  <div class="stack" aria-hidden="true">
    {#each cards.slice(0, 5) as c, i (c.id)}
      <span class="sc" style="--i:{i}; --n:{Math.min(5, cards.length)}">
        {#if c.image}<img src={projectFile(project.id, c.image, imgBust)} alt="" />{/if}
      </span>
    {/each}
  </div>
  <div class="head">
    <h2>{cards.length} cards selected</h2>
    <div class="meta"><span>Base value <b>{money(total)}</b></span><span>{cards.length - unlocked.length} locked</span></div>
    <span class="muted small">Price changes skip locked cards.</span>
  </div>

  <section>
    <h4>Rarity <span class="muted small">now: {common((c) => rarityName(project.set, c.rarity))}</span></h4>
    <div class="row">
      <select class="grow" bind:value={rarity}><option value="">Choose…</option>{#each setRarities(project.set) as r}<option value={r.id}>{r.name}</option>{/each}</select>
      <button disabled={!rarity} onclick={() => apply(`Rarity ${rarityName(project.set, rarity)}`, (c) => (c.rarity = rarity))}>Apply</button>
    </div>
  </section>

  {#if project.set.packs.length}
    <section>
      <h4>In packs</h4>
      <div class="row">
        <select class="grow" bind:value={packId}><option value="">Pack…</option>{#each project.set.packs as p}<option value={p.id}>{p.name}</option>{/each}</select>
        <button disabled={!packId} onclick={addToPack}>Add to pack's list</button>
        <button disabled={!packId} onclick={takeFromPack} title="Take the selected cards out of this pack. A pack that draws from the whole set gets a list of every other card.">Remove</button>
      </div>
      <div class="muted small">A pack with an empty card list draws from the whole set.</div>
    </section>
  {/if}

  <section>
    <h4>Card versions <span class="muted small">{ownCount} with own list · {artCount} with version pictures</span></h4>
    <VersionGrid set={project.set} on={allHave} mixed={someHave} ontoggle={toggleVersion} keepOne={false} />
    <div class="row">
      <button class="small" disabled={!ownCount} onclick={() => apply('Follow the set versions', followSet)}>Follow set</button>
      <button class="small" onclick={() => apply('All 12 versions', (c) => writeCardVersions(project.set, c, new Set(ALL_VERSIONS)))}>All on</button>
      <button class="small" disabled={!artCount} onclick={onlyWithArt} title="Each card keeps Base (its main image) and the versions that have a picture of their own">Only versions with own art</button>
    </div>
    <div class="muted small">The set's default is under <button class="link small" onclick={() => goto?.('set', { section: 'versions' })}>Set → Card look</button>. Pictures per version are added one card at a time.</div>
  </section>

  {#if cards.length}
    <section>
      <h4>Shader</h4>
      <div class="row">
        <select class="grow" bind:value={wholeShader}>
          <option value={FOLLOW}>Follow the set</option>
          <option value="">No shader</option>
          {#each shaders.filter((s) => !s.builtIn) as s}<option value={s.id}>{s.name || 'Unnamed'}</option>{/each}
          <optgroup label="Comes with the mod">
            {#each shaders.filter((s) => s.builtIn) as s}<option value={s.id}>{s.name}</option>{/each}
          </optgroup>
        </select>
        <button onclick={() => apply(`Shader for every version`, (c) => { for (const k of ALL_VERSIONS) writeCardShader(c, k, wholeShader === FOLLOW ? undefined : wholeShader); })}>Apply to every version</button>
      </div>
      <details>
        <summary class="muted small">A different shader per version</summary>
        <ShaderGrid set={project.set} {shaders} value={commonShader} onchange={setShaderForAll}
          follow={(k) => inheritLabel(project.set, k, setShader(project.set, k), shaderName)} />
      </details>
    </section>
  {/if}

  <section>
    <h4>Price <span class="muted small">base now: {common((c) => c.price.base) === 'mixed' ? 'mixed' : money(cards[0].price.base)}</span></h4>
    <div class="pgrid">
      <span class="lbl">Multiply base</span>
      <input type="number" step="0.05" min="0" bind:value={factor} />
      <button onclick={() => apply(`Price ×${factor}`, (c) => (c.price.base = Math.round(c.price.base * factor * 100) / 100), unlocked)}>Apply</button>
      <span class="lbl">Set base to</span>
      <input type="number" step="0.01" min="0" placeholder="e.g. 0.25" bind:value={setBase} />
      <button disabled={setBase === null} onclick={() => apply(`Base ${money(setBase)}`, (c) => (c.price.base = setBase!), unlocked)}>Apply</button>
      <span class="lbl">Foil multiplier</span>
      <input type="number" step="0.1" min="1" placeholder="set default" bind:value={foil} />
      <button onclick={() => apply(foil ? `Foil ×${foil}` : 'Foil = set default', (c) => (c.price.foilMultiplier = foil || undefined), unlocked)}>Apply</button>
    </div>
    <div class="row">
      <button class="small" onclick={() => setLock(true)}>🔒 Lock prices</button>
      <button class="small" onclick={() => setLock(false)}>Unlock</button>
    </div>
  </section>

  <section>
    <h4>Play table <span class="muted small">lanes now: {JSON.stringify(common((c) => c.play.laneAttack))}</span></h4>
    <div class="lanes">
      {#each LANES as l, i}<label class="field">{l}<input type="number" min="0" placeholder="keep" bind:value={lanes[i]} /></label>{/each}
    </div>
    <button onclick={() => apply('Lane attack', (c) => lanes.forEach((v, i) => { if (v !== null && v !== undefined && !isNaN(v as number)) c.play.laneAttack[i] = v; }))}>Apply lanes (blank = keep)</button>
    <div class="row">
      <select class="grow" bind:value={element}><option value="">Element…</option>{#each ELEMENTS as e}<option>{e}</option>{/each}</select>
      <button disabled={!element} onclick={() => apply(`Element ${element}`, (c) => (c.play.element = element))}>Apply</button>
    </div>
  </section>

  <section>
    <h4>Images</h4>
    <div class="row">
      <button class="small" disabled={rotating} onclick={() => rotate(-1, false)}>⟲ Rotate left</button>
      <button class="small" disabled={rotating} onclick={() => rotate(1, false)}>⟳ Rotate right</button>
    </div>
    <button class="small" disabled={rotating} onclick={() => rotate(1, true)} title="Turns only the images that are wider than tall">Turn landscape cards upright</button>
  </section>

  <div><button class="danger" onclick={ondelete}>Delete {cards.length} cards</button></div>
</div>

<style>
  .bulk { padding: 14px 16px 20px; display: flex; flex-direction: column; gap: 10px; }
  /* A fanned stack of the first selected cards. */
  .stack { position: relative; height: 170px; border-radius: 12px; border: 1px solid var(--line);
    background: radial-gradient(ellipse at 50% 35%, #2b3040, #15171d 75%); overflow: hidden; }
  .sc { position: absolute; left: 50%; top: 22px; width: 92px; height: 128px; border-radius: 6px; background: var(--panel-2); overflow: hidden;
    box-shadow: 0 6px 18px rgba(0, 0, 0, 0.55);
    transform: translateX(calc(-50% + (var(--i) - (var(--n) - 1) / 2) * 34px)) rotate(calc((var(--i) - (var(--n) - 1) / 2) * 7deg)); }
  .sc img { width: 100%; height: 100%; object-fit: cover; }
  .head { display: flex; flex-direction: column; gap: 3px; }
  .head h2 { font-size: 18px; }
  .meta { display: flex; gap: 14px; font-size: 13px; color: var(--muted); }
  .meta b { color: var(--text); }
  section { display: flex; flex-direction: column; gap: 8px; background: var(--bg); border: 1px solid var(--line); border-radius: 10px; padding: 12px; }
  h4 { margin: 0; font-size: 13px; font-weight: 600; display: flex; align-items: baseline; gap: 8px; }
  h4 .muted { font-weight: 400; }
  .pgrid { display: grid; grid-template-columns: auto 1fr auto; gap: 6px 8px; align-items: center; }
  .pgrid .lbl { font-size: 12px; color: var(--muted); }
  .pgrid input { min-width: 0; }
  .lanes { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 6px; }
  .lanes input, .row > select { min-width: 0; width: 100%; }
  .row > select { flex: 1 1 0; }
</style>
