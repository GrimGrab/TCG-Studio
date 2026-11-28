<script lang="ts">
  // Packs tab → Simulate: opens many packs the way the mod does (Go internal/packsim, a copy of the mod's roll) from the
  // unsaved draft, and shows what they give. Read-only: nothing here changes the set.
  import { App, money } from '../../lib/api';

  let { project, pack }: { project: any; pack: any } = $props();

  const SIZES = [1000, 10000, 100000];
  let size = $state(10000);
  let busy = $state(false);
  let error = $state('');
  let result = $state.raw<any>(null);
  let ranFor = $state(''); // the pack + cards the result was made from
  let showAllCards = $state(false);

  // What the result depends on: this pack and the cards (rarities, versions, prices).
  const inputKey = $derived(JSON.stringify([pack, project.set.cards.length, project.set.rarities, project.set.variants, project.set.priceDefaults]));
  const stale = $derived(!!result && ranFor !== inputKey);
  // Another pack: the old result doesn't apply.
  let shownPack = $state('');
  $effect(() => { if (pack.id !== shownPack) { shownPack = pack.id; result = null; error = ''; } });

  async function run() {
    busy = true; error = '';
    try {
      const key = inputKey;
      result = await App.SimulatePack($state.snapshot(project.set), pack.id, size, Date.now());
      ranFor = key;
    } catch (e: any) {
      error = String(e?.message ?? e);
      result = null;
    } finally { busy = false; }
  }

  const pct = (v: number) => v >= 0.1 ? `${(v * 100).toFixed(0)}%` : v >= 0.001 ? `${(v * 100).toFixed(2)}%` : v > 0 ? `${(v * 100).toFixed(3)}%` : '0%';
  const num = (v: number) => v >= 10 ? v.toFixed(1) : v >= 0.1 ? v.toFixed(2) : v.toFixed(3);
  const oneIn = (v: number) => v <= 0 ? 'not pulled' : v < 1.05 ? 'every pack' : `1 in ${v >= 100 ? Math.round(v).toLocaleString() : v.toFixed(1)} packs`;
  const rarityName = (id: string) => result?.rarities.find((r: any) => r.id === id)?.name ?? id;

  // Histogram of pack values (one series: Studio's accent colour, a 2px gap between bars, hover shows the bin).
  const W = 640, H = 170, PAD_L = 8, PAD_B = 22, PAD_T = 18;
  const bins = $derived(result?.histogram ?? []);
  const maxPacks = $derived(Math.max(1, ...bins.map((b: any) => b.packs)));
  const top = $derived(bins.length ? bins[bins.length - 1].to : 1);
  const x = (v: number) => PAD_L + (Math.min(v, top) / top) * (W - PAD_L * 2);
  const barW = $derived(bins.length ? (W - PAD_L * 2) / bins.length : 0);
  let hover = $state<number | null>(null);
  const marks = $derived(result ? [
    { v: result.packCost, label: 'cost' },
    { v: (result.marketLow + result.marketHigh) / 2, label: 'shop price' }
  ].filter((m) => m.v > 0 && m.v <= top) : []);
</script>

<section class="block">
  <div class="bhead">
    <h2>Simulate</h2>
    <span class="muted small">Opens packs exactly like the game does, from what you see now (saved or not).</span>
    <span class="grow"></span>
    <span class="seg">
      {#each SIZES as s}<button class:on={size === s} onclick={() => (size = s)}>{s.toLocaleString()}</button>{/each}
    </span>
    <button class="primary" onclick={run} disabled={busy}>{busy ? 'Opening…' : result ? 'Run again' : 'Open packs'}</button>
  </div>

  {#if error}<div class="notice err">{error}</div>{/if}
  {#if !result && !error}
    <div class="notice info">Open {size.toLocaleString()} packs to see how many of each rarity and version a pack gives, the
      chase cards' odds, and what a pack and a box are worth next to their price.</div>
  {/if}

  {#if result}
    {#if stale}<div class="notice">The pack or cards changed since this run. Run again to see the new odds.</div>{/if}
    {#each result.warnings as w}<div class="notice">{w}</div>{/each}

    <div class="stats">
      <div class="stat"><span class="label">Pack value</span><b>{money(result.value.mean)}</b>
        <span class="sub">half the packs {money(result.value.p50)} or less · best {money(result.value.max)}</span></div>
      <div class="stat"><span class="label">Pack price</span><b>{money(result.packCost)}</b>
        <span class="sub">cost · customers pay {money(result.marketLow)}–{money(result.marketHigh)}</span></div>
      <div class="stat"><span class="label">Worth its cost</span><b>{pct(result.beatCost)}</b>
        <span class="sub">of packs · {pct(result.beatMarket)} beat the shop price</span></div>
      {#if result.box}
        <div class="stat"><span class="label">Box of 8</span><b>{money(result.box.value.mean)}</b>
          <span class="sub">cost {money(result.box.cost)} · {result.box.boxes ? `${pct(result.box.beatCost)} worth it` : 'run more packs'}</span></div>
      {:else}
        <div class="stat"><span class="label">Box</span><b>–</b><span class="sub">this pack has no box</span></div>
      {/if}
    </div>
    <span class="muted small">Values use the cards' starting prices (what the game sets them to); in game they drift day by day.
      {result.packs.toLocaleString()} packs of {result.cardsPerPack} cards.</span>

    <h3>Pack values</h3>
    <div class="chart">
      <svg viewBox="0 0 {W} {H}" role="img" aria-label="How many packs were worth each amount">
        <line x1={PAD_L} x2={W - PAD_L} y1={H - PAD_B} y2={H - PAD_B} class="axis" />
        {#each bins as b, i}
          {@const h = (b.packs / maxPacks) * (H - PAD_B - PAD_T)}
          {#if h > 0}
            <path class="bar" class:hot={hover === i}
              d="M{PAD_L + i * barW + 1},{H - PAD_B} v{-(h - Math.min(4, h))} q0,{-Math.min(4, h)} {Math.min(4, (barW - 2) / 2)},{-Math.min(4, h)} h{barW - 2 - 2 * Math.min(4, (barW - 2) / 2)} q{Math.min(4, (barW - 2) / 2)},0 {Math.min(4, (barW - 2) / 2)},{Math.min(4, h)} v{h - Math.min(4, h)} z" />
          {/if}
          <rect x={PAD_L + i * barW} y={PAD_T} width={barW} height={H - PAD_B - PAD_T} fill="transparent"
            role="presentation" onmouseenter={() => (hover = i)} onmouseleave={() => (hover = null)} />
        {/each}
        {#each marks as m}
          <line x1={x(m.v)} x2={x(m.v)} y1={PAD_T - 4} y2={H - PAD_B} class="mark" />
          <text x={x(m.v)} y={PAD_T - 7} class="mlabel" text-anchor="middle">{m.label} {money(m.v)}</text>
        {/each}
        <text x={PAD_L} y={H - 6} class="tick">$0</text>
        <text x={W - PAD_L} y={H - 6} class="tick" text-anchor="end">{money(top)}+</text>
      </svg>
      {#if hover !== null && bins[hover]}
        <div class="tip" style="left: {((PAD_L + (hover + 0.5) * barW) / W) * 100}%">
          {money(bins[hover].from)}–{hover === bins.length - 1 ? 'more' : money(bins[hover].to)}<br />
          <b>{bins[hover].packs.toLocaleString()}</b> packs ({pct(bins[hover].packs / result.packs)})
        </div>
      {/if}
    </div>

    <div class="cols">
      <div>
        <h3>Rarities</h3>
        <table>
          <thead><tr><th>Rarity</th><th class="n" title="Cards of this rarity the pack can give">Cards</th><th class="n">Per pack</th><th class="n" title="Packs with at least one">In packs</th></tr></thead>
          <tbody>{#each result.rarities as r}<tr class:none={r.perPack === 0}><td>{r.name}</td><td class="n">{r.cards}</td><td class="n">{num(r.perPack)}</td><td class="n">{pct(r.inPacks)}</td></tr>{/each}</tbody>
        </table>
      </div>
      <div>
        <h3>Versions</h3>
        <table>
          <thead><tr><th>Version</th><th class="n">Per pack</th><th class="n">Of cards</th></tr></thead>
          <tbody>{#each result.versions as v}<tr><td>{v.name}</td><td class="n">{num(v.perPack)}</td><td class="n">{pct(v.share)}</td></tr>{/each}</tbody>
        </table>
      </div>
    </div>

    {#if result.slots.length > 1}
      <h3>Slots</h3>
      <table>
        <thead><tr><th>Cards</th><th>Came out as</th></tr></thead>
        <tbody>{#each result.slots as s}
          <tr><td>{s.from === s.to ? `#${s.from}` : `#${s.from}–${s.to}`}</td>
            <td>{Object.entries(s.shares).sort((a: any, b: any) => b[1] - a[1]).map(([id, v]: any) => `${rarityName(id)} ${pct(v)}`).join(' · ')}</td></tr>
        {/each}</tbody>
      </table>
      <span class="muted small">A slot gives another rarity when its own run out (no duplicates in a pack) or the card pool has none.</span>
    {/if}

    <h3>Chase cards</h3>
    <table>
      <thead><tr><th>Card</th><th>Version</th><th class="n">Price</th><th class="n">Odds</th></tr></thead>
      <tbody>{#each result.chase as c}
        <tr><td>{c.name} <span class="muted small">{c.rarity}</span></td><td>{c.version}</td><td class="n">{money(c.price)}</td>
          <td class="n" class:muted={!c.pulled}>{oneIn(c.oneIn)}</td></tr>
      {/each}</tbody>
    </table>

    <h3>Every card</h3>
    <table>
      <thead><tr><th>Card</th><th>Rarity</th><th class="n">Pulled</th><th class="n">Odds</th></tr></thead>
      <tbody>{#each showAllCards ? result.cards : result.cards.slice(0, 25) as c}
        <tr><td>{c.name}</td><td>{c.rarity}</td><td class="n">{c.pulled.toLocaleString()}</td><td class="n" class:muted={!c.pulled}>{oneIn(c.oneIn)}</td></tr>
      {/each}</tbody>
    </table>
    {#if result.cards.length > 25}
      <div class="row"><button class="small" onclick={() => (showAllCards = !showAllCards)}>{showAllCards ? 'Show fewer' : `Show all ${result.cards.length}`}</button></div>
    {/if}
  {/if}
</section>

<style>
  .stats { container-type: inline-size; }
  @container (max-width: 640px) { .stats { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
  .chart { position: relative; max-width: 720px; }
  .chart svg { width: 100%; height: auto; display: block; }
  .bar { fill: var(--accent); }
  .bar.hot { fill: var(--accent-2); }
  .axis { stroke: var(--line); stroke-width: 1; }
  .mark { stroke: var(--muted); stroke-width: 1; stroke-dasharray: 3 3; }
  .mlabel, .tick { fill: var(--muted); font-size: 11px; }
  .tip { position: absolute; top: 0; transform: translateX(-50%); pointer-events: none; background: var(--panel-2);
    border: 1px solid var(--line); border-radius: 6px; padding: 4px 8px; font-size: 12px; white-space: nowrap; }
  .cols { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: 16px; }
  table { width: 100%; border-collapse: collapse; font-size: 13px; }
  th { text-align: left; font-weight: 500; color: var(--muted); font-size: 12px; padding: 4px 8px; border-bottom: 1px solid var(--line); }
  td { padding: 4px 8px; border-bottom: 1px solid var(--line); }
  .n { text-align: right; font-variant-numeric: tabular-nums; }
  tr.none td { color: var(--muted); }
</style>
