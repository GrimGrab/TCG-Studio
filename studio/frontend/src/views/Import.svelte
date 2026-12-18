<script lang="ts">
  import { onMount, onDestroy, untrack } from 'svelte';
  import { accFile } from '../lib/urls';
  import { App, OnFileDrop, OnFileDropOff, errText, ask } from '../lib/api';
  import { boxesFromPacks } from '../lib/smartArt';
  import { queue, enqueue, unqueue, cancel, listen, jobKey, isQueued, type ImportJob } from '../lib/importQueue.svelte';
  import { renderAccessoryIcon } from '../lib/accessoryArt';
  import GamePicker from './GamePicker.svelte';
  import { matchSearch } from '../lib/search';
  import SetPreview from './SetPreview.svelte';

  let { open, notify }: { open: (id: string) => void; notify: (t: string, k?: string) => void } = $props();

  const LANG_NAMES: Record<string, string> = { en: 'English', fr: 'Français', de: 'Deutsch', it: 'Italiano', es: 'Español', pt: 'Português', ja: '日本語' };

  function remembered(key: string, def: string): string {
    try { return localStorage.getItem('import.' + key) ?? def; } catch { return def; }
  }
  function remember(key: string, v: string) {
    try { localStorage.setItem('import.' + key, v); } catch {}
  }

  let sources = $state<any[]>([]);
  let sourceId = $state(remembered('source', 'scryfall'));
  let lang = $state(remembered('lang', 'en'));
  let sets = $state<any[]>([]);
  let loading = $state(true);
  let query = $state('');
  let group = $state('main');
  let options = $state<any>(null);
  let pickedCode = $state(''); // the set shown in the preview panel (its row follows list reloads)
  const picked = $derived(pickedCode ? sets.find((x) => x.code === pickedCode) ?? null : null);
  const importedCount = $derived(sets.filter((x) => x.imported).length);
  const monthYear = (d: string) => {
    const t = d ? new Date(d + 'T00:00:00') : null;
    return t && !isNaN(+t) ? t.toLocaleDateString(undefined, { month: 'short', year: 'numeric' }) : '';
  };
  const importing = $derived(queue.current);
  let eplImporting = $state(false);
  // Sets the shared catalog has but this setup doesn't: added instantly instead of imported again.
  let inCatalog = $state<Record<string, boolean>>({});
  async function loadCatalog() {
    try { inCatalog = Object.fromEntries((await App.CatalogList('set')).filter((e: any) => !e.here).map((e: any) => [e.id, true])); } catch { /* optional */ }
  }
  async function addFromCatalog(row: any) {
    try {
      const r = await App.AddFromCatalog('set', [row.projectId]);
      if (r.added?.length) { row.imported = true; notify(`Added "${row.name ?? row.projectId}" from the catalog — Install it on the Sets page to play.`, 'ok'); }
      await loadCatalog();
    } catch (e) { notify(errText(e), 'error'); }
  }
  const progress = $derived(queue.progress);

  // Two tabs: a card game's sets (one picker for every game, whatever database it comes from) and imports from files
  // (image folder, EPL mod, TCG Studio file). Each tab remembers what was picked last.
  const gameSources = $derived(sources.filter((s) => !s.local));
  const fileSources = $derived(sources.filter((s) => s.local));
  const FILE_TITLES: Record<string, string> = { folder: 'My own card images', epl: 'EPL mod', tcgitems: 'TCG Studio file' };
  const FILE_GLYPHS: Record<string, string> = { folder: '🖼', epl: '🧩', tcgitems: '📦' };
  const FILE_HINTS: Record<string, string> = {
    folder: 'Card images on your computer, one folder per set (optional cards.csv for names and prices).',
    epl: 'Convert an Enhanced Prefab Loader mod (folder or .zip) into sets and items.',
    tcgitems: 'A .tcgitems or .tcgsetup file someone shared from TCG Studio.',
  };
  let recentGames = $state<string[]>(remembered('recentGames', '').split(',').filter(Boolean));
  function pickGame(id: string) {
    recentGames = [id, ...recentGames.filter((g) => g !== id)].slice(0, 5);
    remember('recentGames', recentGames.join(','));
    remember('gameSource', id);
    pickSource(id);
  }
  function pickFiles(id: string) {
    remember('fileSource', id);
    pickSource(id);
  }
  function showTab(files: boolean) {
    if (files === !!source?.local) return;
    if (files) pickFiles(remembered('fileSource', 'folder'));
    else pickGame(remembered('gameSource', recentGames[0] ?? 'scryfall'));
  }

  const today = new Date().toISOString().slice(0, 10);
  const source = $derived(sources.find((s) => s.id === sourceId));
  const langs = $derived<string[]>(source?.languages ?? []);
  const groups = $derived([...new Set(sets.map((s) => s.group).filter(Boolean))]);
  const shown = $derived(
    sets.filter((s) => {
      if (group === 'main' && !s.main) return false;
      if (group !== 'main' && group !== 'all' && s.group !== group) return false;
      return matchSearch(query, s.name) || s.code.toLowerCase() === query.trim().toLowerCase();
    })
  );

  async function load(refresh = false) {
    if (!source) return;
    if (source.local) {
      sets = []; loading = false;
      if (source.id === 'epl') { if (eplPath) previewEPL(); } else if (source.id === SHARED) { if (sharePath) previewShare(); } else if (folderPath) previewFolder();
      return;
    }
    loading = true;
    const id = sourceId, l = langs.length ? lang : '';
    try {
      const got = await App.SourceSets(id, l, refresh);
      if (id === sourceId) sets = got;
    } catch (e) {
      notify(`Could not reach ${source.name}: ` + errText(e), 'error');
      sets = [];
    }
    loading = false;
  }

  async function pickSource(id: string) {
    if (eplImporting || id === sourceId && options) return;
    if (sourceId === 'epl') clearEPL();
    else if (sourceId === SHARED) clearShare();
    sourceId = id;
    remember('source', id);
    pickedCode = '';
    sets = [];
    group = 'main';
    options = await App.DefaultImportOptions(id);
    // Keep the set's own rarities: on by default for every source, remembered per source once changed.
    options.keepRarities = remembered('keepRarities.' + id, '1') === '1';
    if (langs.length && !langs.includes(lang)) lang = langs[0];
    load();
  }

  function pickLang() {
    remember('lang', lang);
    load();
  }

  // Image folder (the player's own card images): pick a folder, preview what it makes, import.
  let folderPath = $state(remembered('folder', ''));
  let folderName = $state('');
  let preview = $state<any>(null);
  let previewErr = $state('');
  let stripNumbers = $state(remembered('stripNumbers', '') === '1');

  function toggleStrip() {
    remember('stripNumbers', stripNumbers ? '1' : '');
    if (folderPath) previewFolder();
  }

  async function chooseFolder() {
    try {
      const dir = await App.PickImportFolder();
      if (!dir) return;
      folderPath = dir;
      folderName = '';
      remember('folder', dir);
      await previewFolder();
    } catch (e) { notify(errText(e), 'error'); }
  }

  async function previewFolder() {
    const dir = folderPath;
    try {
      const p = await App.PreviewImportFolder(dir, { ...options, setName: folderName.trim(), stripNumbers } as any);
      if (dir !== folderPath) return;
      preview = p;
      previewErr = '';
      if (!folderName) folderName = p.name;
    } catch (e) {
      preview = null;
      previewErr = errText(e);
    }
  }

  // EPL mod (experimental): a mod made for Enhanced Prefab Loader, converted once into Studio sets.
  // Not remembered: leaving the page or a finished import starts empty again.
  let eplPath = $state('');
  let epl = $state<any>(null);
  let eplErr = $state('');
  let eplBusy = $state(false);
  let rarityChoice = $state<Record<string, Record<string, string>>>({}); // set code → tier → game rarity
  let pickSets = $state<Record<string, boolean>>({}); // set code → import it
  let pickItems = $state<Record<string, boolean>>({}); // item key → convert it
  // Where the content came from, saved with everything the import makes (shown as "from <mod>" and used by the Source sort).
  let originMod = $state('');
  let originAuthor = $state('');
  let originLink = $state('');
  let originFor = ''; // the mod path these were filled for
  const eplCount = $derived(Object.values(pickSets).filter(Boolean).length + Object.values(pickItems).filter(Boolean).length);
  const GAME_RARITIES = ['Common', 'Rare', 'Epic', 'Legendary'];

  async function useEPL(path: string) {
    if (!path) return;
    eplPath = path;
    await previewEPL();
  }

  function clearEPL() {
    eplPath = ''; epl = null; eplErr = '';
    rarityChoice = {}; pickSets = {}; pickItems = {};
    originMod = ''; originAuthor = ''; originLink = ''; originFor = '';
  }

  async function chooseEPL(folder: boolean) {
    try { await useEPL(await (folder ? App.PickEPLFolder() : App.PickEPLMod())); } catch (e) { notify(errText(e), 'error'); }
  }

  // Dropping the mod's folder or .zip (or a file inside the folder) anywhere on the page while EPL mod is chosen; an item
  // file while TCG Studio file is chosen.
  async function dropped(paths: string[]) {
    if (importing || eplBusy || shareBusy || !paths?.length) return;
    try {
      if (source?.id === 'epl') await useEPL(await App.EPLModPath(paths[0]));
      else if (source?.id === SHARED) await useShare(await App.SharePath(paths[0]));
    } catch (e) { notify(errText(e), 'error'); }
  }

  async function previewEPL() {
    const path = eplPath;
    eplBusy = true;
    try {
      const p = await App.PreviewEPL(path, stripNumbers);
      if (path !== eplPath) return;
      epl = p;
      eplErr = '';
      const rc: Record<string, Record<string, string>> = {};
      for (const set of p.sets ?? []) rc[set.code] = Object.fromEntries((set.tiers ?? []).map((t: any) => [t.name, t.rarity]));
      rarityChoice = rc;
      await loadCatalog();
      pickSets = Object.fromEntries((p.sets ?? []).map((x: any) => [x.code, !x.imported && !inCatalog[x.projectId]]));
      if (originFor !== path) { originMod = p.modName ?? ''; originAuthor = ''; originLink = ''; originFor = path; }
      pickItems = Object.fromEntries((p.items ?? []).map((x: any) => [x.key, !x.exists]));
    } catch (e) {
      epl = null;
      eplErr = errText(e);
    }
    eplBusy = false;
    if (!queue.current) queue.progress = null;
  }

  // Import EPL mod: every ticked set (one after another) and accessory in one go.
  async function importEPL() {
    const sets = (epl?.sets ?? []).filter((x: any) => pickSets[x.code]);
    const items = (epl?.items ?? []).filter((x: any) => pickItems[x.key]).map((x: any) => x.key);
    if (sets.some((x: any) => x.imported) && !(await ask('Some ticked sets are already imported. Delete them first to import them again — they will be skipped now. Continue?'))) return;
    queue.current = epl.name; eplImporting = true;
    queue.progress = { stage: 'cards', done: 0, total: 0, message: 'Starting…' };
    let ok = false;
    try {
      const r: any = await App.ImportEPL(eplPath, { sets: sets.filter((x: any) => !x.imported).map((x: any) => x.code), rarity: rarityChoice, items,
        options: { ...options, stripNumbers, originMod: originMod.trim(), originAuthor: originAuthor.trim(), originLink: originLink.trim() } } as any);
      const parts = [];
      if (r.sets.length) parts.push(`${r.sets.length} set${r.sets.length === 1 ? '' : 's'}`);
      if (r.items) parts.push(`${r.items} accessor${r.items === 1 ? 'y' : 'ies'}`);
      notify(parts.length ? `Imported ${parts.join(' and ')} from ${epl.name}` : 'Nothing was imported', parts.length ? 'ok' : 'error');
      for (const msg of r.problems ?? []) notify(msg, 'error');
      // Texture variants (e.g. each comic cover) get a shop icon of their own, rendered from their texture.
      if ((r.icons ?? []).length) {
        const tpl = await App.AccessoryTemplates().then((raw: string) => (raw ? JSON.parse(raw) : null)).catch(() => null);
        const models: Record<string, any> = {};
        const icons: Record<string, string> = {};
        let made = 0;
        for (const job of r.icons) {
          queue.progress = { stage: 'items', done: made, total: r.icons.length, message: `Making icons… ${made + 1} / ${r.icons.length}` };
          try {
            const key = `${job.kind}/${job.base}`; // tabletop items: one model per base
            models[key] ??= await App.AccessoryModelFor(job.kind, job.base);
            const size = tpl?.items?.find((i: any) => i.type === job.base)?.iconRect ?? [512, 512];
            const url = accFile(job.texture);
            icons[job.id] = await renderAccessoryIcon(models[key], url, size[0], size[1]);
            made++;
          } catch (e) { notify(`Icon for ${job.id}: ${errText(e)}`, 'error'); }
        }
        if (made) await App.SetAccessoryIcons(icons).catch((e: any) => notify('Saving icons: ' + errText(e), 'error'));
      }
      // Packs the mod sells without a box get one with the pack's front on it.
      for (const [k, id] of r.sets.entries()) {
        queue.progress = { stage: 'art', done: k, total: r.sets.length, message: `Making boxes… ${k + 1} / ${r.sets.length}` };
        try {
          const p: any = await App.LoadProject(id);
          if (await boxesFromPacks(p)) await App.SaveProject(p);
        } catch (e) { notify(`Box art for ${id}: ${errText(e)}`, 'error'); }
      }
      ok = true;
    } catch (e) {
      notify(errText(e), 'error');
    }
    queue.current = null; eplImporting = false;
    queue.progress = null;
    if (ok) clearEPL(); else await previewEPL();
  }

  // TCG Studio file (.tcgitems): sets and items another player exported from their Catalog page. Imported into the catalog
  // and (ticked) this setup; ids this PC already uses get new ones. The person importing names the source.
  const SHARED = 'tcgitems';
  let sharePath = $state(''); // not remembered, like the EPL mod
  let share = $state<any>(null);
  let shareErr = $state('');
  let shareBusy = $state(false);
  let sharePick = $state<Record<string, boolean>>({}); // "kind/id" → import it
  let shareAddHere = $state(true);
  let shareSource = $state({ name: '', author: '', link: '' });
  let kinds = $state<any[]>([]);
  const shareKey = (it: any) => `${it.kind}/${it.id}`;
  const shareCount = $derived(Object.values(sharePick).filter(Boolean).length);
  const shareGroups = $derived(kinds.map((k) => [k, (share?.items ?? []).filter((it: any) => it.kind === k.id)] as [any, any[]]).filter(([, l]) => l.length));

  async function useShare(path: string) {
    if (!path) return;
    sharePath = path;
    await previewShare();
  }

  function clearShare() {
    sharePath = ''; share = null; shareErr = ''; sharePick = {};
    shareSource = { name: '', author: '', link: '' };
  }

  async function chooseShare() {
    try { await useShare(await App.PickShareFile()); } catch (e) { notify(errText(e), 'error'); }
  }

  async function previewShare() {
    const path = sharePath;
    shareBusy = true;
    try {
      if (!kinds.length) kinds = await App.ContentKinds();
      const p = await App.PreviewShare(path);
      if (path !== sharePath) return;
      share = p;
      shareErr = '';
      sharePick = Object.fromEntries((p.items ?? []).map((it: any) => [shareKey(it), true]));
      shareSource = { name: p.source?.name ?? '', author: p.source?.author ?? '', link: p.source?.link ?? '' };
    } catch (e) {
      share = null;
      shareErr = errText(e);
    }
    shareBusy = false;
  }

  function pickShareGroup(kind: string, on: boolean) {
    for (const it of share?.items ?? []) if (it.kind === kind) sharePick[shareKey(it)] = on;
  }

  async function importShare() {
    const picks = (share?.items ?? []).filter((it: any) => sharePick[shareKey(it)]).map((it: any) => ({ kind: it.kind, id: it.id }));
    if (!picks.length) return;
    shareBusy = true; eplImporting = true;
    queue.current = sharePath.split(/[\\/]/).pop() ?? 'file';
    queue.progress = { stage: 'share', done: 0, total: 0, message: 'Starting…' };
    let ok = false;
    try {
      const r: any = await App.ImportShare(sharePath, { picks, source: { name: shareSource.name.trim(), author: shareSource.author.trim(), link: shareSource.link.trim() }, addHere: shareAddHere } as any);
      const sets = r.items.filter((x: any) => x.kind === 'set').length;
      const renamed = r.items.filter((x: any) => x.origId).length;
      notify(`Imported ${r.items.length} item${r.items.length === 1 ? '' : 's'} into the catalog` +
        (shareAddHere ? ` and this setup${sets ? ' — install the sets on the Sets page to play' : ''}` : ' — add them to a setup with Add from catalog') +
        (renamed ? ` (${renamed} got a new id: this PC already had one with theirs)` : '') + '.', 'ok');
      ok = true;
    } catch (e) {
      notify(errText(e), 'error');
    }
    queue.current = null; queue.progress = null;
    shareBusy = false; eplImporting = false;
    if (ok) clearShare(); else await previewShare();
  }

  const pct = (v: number) => (v >= 1 ? v.toFixed(2) : v >= 0.01 ? v.toFixed(3) : v.toFixed(4));

  // The shared library already has this set made another way (other format or size): ask what to do.
  let choice = $state<any>(null); // { set, art, resolve }
  const fmtName = (f: string) => (f === 'jpg' ? 'JPEG' : 'PNG');
  const widthName = (w: number) => (w ? `${w} px` : 'original size');

  function askLibrary(set: any, art: any): Promise<'use' | 'download' | ''> {
    return new Promise((resolve) => (choice = { set, art, resolve }));
  }
  function answer(v: 'use' | 'download' | '') {
    choice?.resolve(v);
    choice = null;
  }

  // One queue job for set s of the current source, with the page's options as they are now.
  function job(s: any, useLibrary: boolean): ImportJob {
    const l = langs.length ? lang : '';
    const folder = source?.id === 'folder';
    return { key: jobKey(sourceId, s.code, l), source: sourceId, code: s.code, name: source?.local ? s.name : s.code.toUpperCase(),
      cards: s.cards ?? 0, ownArt: !!source?.ownArt,
      opt: { ...$state.snapshot(options), lang: l, useLibrary, setName: folder ? folderName.trim() : '', stripNumbers: folder && stripNumbers } };
  }
  const keyOf = (s: any) => jobKey(sourceId, s.code, langs.length ? lang : '');
  const waiting = (s: any) => isQueued(keyOf(s));

  // Import button: starts right away, or joins the queue while another import runs.
  async function doImport(s: any) {
    const l = langs.length ? lang : '';
    let useLibrary = false;
    const art = source?.local ? null : await App.LibraryArt(sourceId, s.code, l).catch(() => null);
    if (art && (art.format !== (options.imageFormat || 'png') || art.width !== options.imageWidth)) {
      const v = await askLibrary(s, art);
      if (!v) return;
      useLibrary = v === 'use';
    }
    enqueue([job(s, useLibrary)], notify);
  }

  // Import all: every set in the list as filtered now (source, group, search) that isn't imported or queued yet.
  // Catalog sets are added straight away; art already on this PC in another format is used as is (no dialog per set).
  const notYet = $derived(shown.filter((s) => !s.imported && !waiting(s) && !(s.releasedAt && s.releasedAt > today)));
  async function importAll() {
    const fromCat = notYet.filter((s) => inCatalog[s.projectId]);
    const fresh = notYet.filter((s) => !inCatalog[s.projectId]);
    const upcoming = shown.filter((s) => !s.imported && s.releasedAt && s.releasedAt > today).length;
    const cards = fresh.reduce((n, s) => n + (s.cards ?? 0), 0);
    const msg = [`Import ${fresh.length} ${source?.game ?? ''} set${fresh.length === 1 ? '' : 's'}${cards ? ` (about ${cards.toLocaleString()} cards)` : ''} one after another?`];
    if (fromCat.length) msg.push(`${fromCat.length} more ${fromCat.length === 1 ? 'is' : 'are'} in the catalog and will be added straight away.`);
    if (upcoming) msg.push(`${upcoming} upcoming set${upcoming === 1 ? ' is' : 's are'} left out (card images may be missing).`);
    msg.push('Sets whose card art is already on this PC in another format use that art. You can use other pages while it runs; "Cancel all" stops it.');
    if (!(await ask(msg.join('\n\n')))) return;
    if (fromCat.length) {
      try {
        const r = await App.AddFromCatalog('set', fromCat.map((s) => s.projectId));
        if (r.added?.length) notify(`Added ${r.added.length} set${r.added.length === 1 ? '' : 's'} from the catalog`, 'ok');
        await loadCatalog();
      } catch (e) { notify(errText(e), 'error'); }
    }
    if (fresh.length) enqueue(fresh.map((s) => job(s, true)), notify);
    else load();
  }

  // Reload the list after every finished import (the queue runs on while this page is closed).
  let seen = queue.finished;
  $effect(() => {
    if (queue.finished === seen) return;
    seen = queue.finished;
    untrack(() => { load(); loadCatalog(); });
  });

  onMount(async () => {
    // migration:import-page-paths
    // Paths older versions remembered.
    try { localStorage.removeItem('import.epl'); localStorage.removeItem('import.share'); } catch {}
    loadCatalog();
    listen();
    sources = await App.ImportSources();
    if (!sources.some((s) => s.id === sourceId)) sourceId = sources[0]?.id;
    if (sources.find((s) => s.id === sourceId)?.local) await pickSource(sourceId);
    else pickGame(sourceId); // also puts it on the picker's recent list
  });
  onMount(() => OnFileDrop((_x: number, _y: number, paths: string[]) => dropped(paths), false));
  onDestroy(() => OnFileDropOff());
</script>

<div class="page">
  <header class="head">
    <h2>Import</h2>
    <nav class="tabbar">
      <button class:on={source && !source.local} disabled={eplImporting} onclick={() => showTab(false)}>Card game sets</button>
      <button class:on={!!source?.local} disabled={eplImporting} onclick={() => showTab(true)}>From files</button>
    </nav>
    <span class="grow"></span>
    {#if !source?.local}<button onclick={() => load(true)} disabled={loading} title="Ask {source?.name ?? 'the source'} for its set list again">Refresh list</button>{/if}
  </header>

  <div class="toolbar">
    {#if source && !source.local}
      <GamePicker games={gameSources} value={sourceId} recent={recentGames} disabled={eplImporting} onpick={pickGame} />
      <input class="search" placeholder="Search sets by name or code…" bind:value={query} />
      <select bind:value={group} title="Which sets to list">
        <option value="main">Main sets</option>
        <option value="all">All sets</option>
        {#each groups as g}<option value={g}>{g}</option>{/each}
      </select>
    {:else if source}
      <span class="muted">Import from a folder or file on this PC</span>
    {/if}
    {#if langs.length}
      <select bind:value={lang} onchange={pickLang} title="Card language">
        {#each langs as l}<option value={l}>{LANG_NAMES[l] ?? l}</option>{/each}
      </select>
    {/if}
    <span class="grow"></span>
    {#if options && source?.id !== SHARED}
      <!-- The 4 import options, summed up on the button. -->
      <details class="settings">
        <summary title="Import settings">⚙ {[widthName(options.imageWidth), fmtName(options.imageFormat || 'png'),
          options.keepRarities ? 'own rarities' : '4 game rarities', source?.variants ? (options.includeVariants ? 'with variants' : 'no variants') : '']
          .filter(Boolean).join(' · ')}</summary>
        <div class="menu">
          {#if source?.variants}
            <label class="check"><input type="checkbox" bind:checked={options.includeVariants} /> Include variant printings</label>
          {/if}
          <label class="check" title="On: the set keeps the source's own rarities (Secret Rare, SR, Mythic…, or a mod's tiers) as rarities of its own in game — their names on the cards, in the binder and in Check Price, and pack odds per rarity. Off: every card gets one of the game's 4 rarities.">
            <input type="checkbox" bind:checked={options.keepRarities} onchange={() => remember('keepRarities.' + sourceId, options.keepRarities ? '1' : '')} />
            Keep the set's own rarities</label>
          <label class="field">Card image width
            <select bind:value={options.imageWidth}>
              <option value={384}>384 px</option><option value={512}>512 px</option><option value={0}>Original size</option>
            </select>
          </label>
          <label class="field" title="JPEG card art is about 6× smaller; card scans lose a little detail. Pack art always stays PNG. The default is set in Settings → Downloads.">Card image format
            <select bind:value={options.imageFormat}>
              <option value="png">PNG (best quality)</option><option value="jpg">JPEG (about 6× smaller)</option>
            </select>
          </label>
        </div>
      </details>
    {/if}
    {#if source && !source.local && !loading && notYet.length}
      <button disabled={eplImporting} onclick={importAll}
        title="Imports every set in this list (as filtered by the menu and search) that isn't imported yet, one after another">Import all ({notYet.length})</button>
    {/if}
  </div>

  <!-- Only while an import runs: other tasks (back faces in the set editor) send progress on the same event. -->
  {#if progress && importing}
    <div class="progress">
      <div class="row"><b class="grow">Importing {importing}{queue.jobs.length ? ` — ${queue.jobs.length} more queued` : ''}</b>
        <button class="small" onclick={() => cancel(false)} title={queue.jobs.length ? 'Stop this set; the queue goes on with the next one' : ''}>Cancel</button>
        {#if queue.jobs.length}<button class="small" onclick={() => cancel(true)}>Cancel all</button>{/if}</div>
      <div class="bar"><div style="width:{progress.total ? (100 * progress.done) / progress.total : 5}%"></div></div>
      <div class="muted">{progress.stage === 'cards' ? 'Card list' : progress.stage === 'items' ? 'Accessories' : progress.stage === 'share' ? 'Shared items' : progress.stage === 'art' ? 'Pack art' : 'Images'} — {progress.message}</div>
      {#if queue.jobs.length}
        <details>
          <summary class="muted">Queue</summary>
          <div class="queue">
            {#each queue.jobs as j (j.key)}
              <span class="chip">{j.name}<button class="x" title="Take it out of the queue" onclick={() => unqueue(j.key)}>×</button></span>
            {/each}
          </div>
        </details>
      {/if}
    </div>
  {/if}

  <div class="main" class:md={!!source && (source.local || !loading)}>
  {#if source?.local}
    <!-- Files: the three kinds on the left, the chosen one's pane on the right (drop zone → what's inside → import). -->
    <nav class="list">
      <div class="listhead muted small">Import from</div>
      {#each fileSources as s (s.id)}
        <button class="kind" class:picked={s.id === sourceId} disabled={eplImporting || (s.id === 'epl' && !!importing)} onclick={() => pickFiles(s.id)}
          title={s.id === 'epl' && importing && !eplImporting ? 'Wait for the import queue to finish' : ''}>
          <span class="glyph">{FILE_GLYPHS[s.id] ?? '📄'}</span>
          <span class="info"><span class="name">{FILE_TITLES[s.id] ?? s.name}</span><span class="sub">{FILE_HINTS[s.id] ?? s.game}</span></span>
        </button>
      {/each}
    </nav>
    <div class="detail">
      <section class="pane">
        <header class="pane-hero">
          <span class="bigglyph">{FILE_GLYPHS[sourceId] ?? '📄'}</span>
          <div class="grow">
            <h1>{FILE_TITLES[sourceId] ?? source.name}</h1>
            <div class="muted">{FILE_HINTS[sourceId] ?? source.game}</div>
          </div>
          {#if sourceId === 'epl'}<span class="badge warn">experimental</span>{/if}
        </header>

  {#if source?.id === SHARED}
        {#if !sharePath}
          <button class="drop" disabled={!!importing || shareBusy} onclick={chooseShare}>
            <b>Drop a .tcgitems or .tcgsetup file here</b><span class="muted">or click to choose one</span>
          </button>
        {:else}
          <div class="filebar">
            <span class="path" title={sharePath}>{sharePath}</span>
            <button class="small" disabled={!!importing || shareBusy} onclick={previewShare}>Re-read</button>
            <button class="small" disabled={!!importing || shareBusy} onclick={chooseShare}>Choose another…</button>
          </div>
        {/if}
        <div class="notice info">Sets, accessories, furniture and decorations another player exported from their <b>Catalog</b> page
          (Export…). They go into your catalog and, ticked below, into this setup. Nothing you have is replaced: anything whose id you
          already use gets a new one.</div>
        {#if shareBusy && !share}<p class="muted">Reading the file…</p>{/if}
        {#if shareErr}<div class="notice err">{shareErr}</div>{/if}
        {#if share}
          <div class="stats">
            {#each shareGroups.slice(0, 4) as [k, list] (k.id)}
              <div class="stat"><span class="label">{k.title}</span><b>{list.length}</b></div>
            {/each}
          </div>
          <div class="block">
            <div class="bhead"><h2>Source</h2><span class="muted small">Saved with everything this import adds (shown as “shared: …”).
              Leave the name empty to list them as your own.</span></div>
            <div class="row origin">
              <label class="field grow">Name<input bind:value={shareSource.name} placeholder="e.g. Bob's playmats" disabled={!!importing} /></label>
              <label class="field">Made by<input bind:value={shareSource.author} placeholder="optional" disabled={!!importing} /></label>
            </div>
            <label class="field">Link<input bind:value={shareSource.link} placeholder="optional, e.g. where it was posted" disabled={!!importing} /></label>
          </div>
          {#each shareGroups as [k, list] (k.id)}
            <div class="block">
              <div class="bhead"><h2>{k.title}</h2><span class="count">{list.length}</span><span class="grow"></span>
                <button class="small" disabled={!!importing} onclick={() => pickShareGroup(k.id, true)}>Select all</button>
                <button class="small" disabled={!!importing} onclick={() => pickShareGroup(k.id, false)}>Deselect all</button></div>
              <div class="picklist">
                {#each list as it (shareKey(it))}
                  <label class="check"><input type="checkbox" bind:checked={sharePick[shareKey(it)]} disabled={!!importing} />
                    <span>{it.name || it.id} <span class="muted small">{it.sub ? `— ${it.sub}` : ''}{it.newId !== it.id ? ` · gets a new id (you already have one with id “${it.id}”)` : ''}</span></span></label>
                {/each}
              </div>
            </div>
          {/each}
          <div class="actionbar">
            <label class="check"><input type="checkbox" bind:checked={shareAddHere} disabled={!!importing} /> Add to this setup
              <span class="muted small">(sets are added, not installed)</span></label>
            <span class="grow muted">{shareCount} selected{share.studio ? ` · made with TCG Studio ${share.studio}` : ''}</span>
            <button class="primary big" disabled={!!importing || shareBusy || !shareCount} onclick={importShare}>Import selected</button>
          </div>
        {/if}
  {:else if source?.id === 'epl'}
        {#if !eplPath}
          <div class="droprow">
            <button class="drop" disabled={!!importing || eplBusy} onclick={() => chooseEPL(false)} title="Pick the mod's download: .zip, .rar or .7z">
              <b>Drop the mod's .zip, .rar or .7z here</b><span class="muted">or click to choose the download</span>
            </button>
            <button class="drop" disabled={!!importing || eplBusy} onclick={() => chooseEPL(true)}
              title="The mod's folder after unpacking it (the one with BepInEx or plugins in it, or the mod's own folder)">
              <b>…or an unpacked mod folder</b><span class="muted">click to choose the folder</span>
            </button>
          </div>
        {:else}
          <div class="filebar">
            <span class="path" title={eplPath}>{eplPath}</span>
            <button class="small" disabled={!!importing || eplBusy} onclick={previewEPL}>Re-read</button>
            <button class="small" disabled={!!importing || eplBusy} onclick={() => chooseEPL(false)}>Choose another…</button>
          </div>
        {/if}
        <div class="notice info">Converts the card sets of an Enhanced Prefab Loader mod into Studio sets, once: cards, the mod's pack
          &amp; box art and card back with its pack odds, plus its accessories, figurines and furniture. EPL isn't needed in the game.
          The art belongs to the mod's authors, so converted sets stay on this PC (left out of setup exports).</div>
        <label class="check opt">
          <input type="checkbox" bind:checked={stripNumbers} onchange={() => { remember('stripNumbers', stripNumbers ? '1' : ''); if (eplPath) previewEPL(); }} disabled={!!importing || eplBusy} />
          <span><b>Strip leading numbers</b><br />
            <span class="muted small">Leaves out the number many mods put before their names (“001 - 2019 Base Playmat” → “2019 Base Playmat”)
              for sets, packs, boxes, accessories, figurines and furniture. Only a number followed by a separator (- : . ) |) counts,
              so names like “2019 Base” stay whole. Card names are never changed.</span></span>
        </label>
        {#if eplBusy}<p class="muted">Reading the mod… {progress?.stage === 'unpack' && progress.total ? `(${progress.done} / ${progress.total} MB unpacked)` : ''}</p>{/if}
        {#if eplErr}<div class="notice err">{eplErr}</div>{/if}
        {#if epl}
          <div class="stats">
            <div class="stat"><span class="label">Card sets</span><b>{(epl.sets ?? []).length}</b></div>
            <div class="stat"><span class="label">Cards</span><b>{(epl.sets ?? []).reduce((n: number, x: any) => n + (x.cards ?? 0), 0)}</b></div>
            <div class="stat"><span class="label">Items</span><b>{(epl.items ?? []).length}</b><span class="sub">accessories, furniture…</span></div>
            <div class="stat"><span class="label">Not imported</span><b>{(epl.skipped ?? []).length}</b></div>
          </div>
          {#each epl.warnings ?? [] as w}<div class="notice">{w}</div>{/each}
          <div class="block">
            <div class="bhead"><h2>About this mod</h2><span class="muted small">Saved with everything this import makes (shown as “from …”).</span></div>
            <div class="row origin">
              <label class="field grow">Mod name<input bind:value={originMod} placeholder={epl.modName} disabled={!!importing} /></label>
              <label class="field">Author<input bind:value={originAuthor} placeholder="optional" disabled={!!importing} /></label>
            </div>
            <label class="field">Link<input bind:value={originLink} placeholder="optional, e.g. the mod's Nexus page" disabled={!!importing} /></label>
          </div>
          {#if !(epl.sets ?? []).length}<p class="muted">This mod has no card sets.</p>{/if}
          {#each epl.sets ?? [] as set (set.code)}
            <div class="block">
              <div class="bhead">
                <label class="check grow"><input type="checkbox" bind:checked={pickSets[set.code]} disabled={!!importing || set.imported} /> <h2>{set.name}</h2></label>
                {#if set.imported}<span class="badge ok">imported</span>{:else if inCatalog[set.projectId]}<span class="badge">in catalog</span>{/if}
              </div>
              <div class="muted small">{set.cards} cards · {set.renderMode === 'FullImage' ? 'full card images' : 'art in the game frame'} · project {set.projectId}</div>
              {#each set.packs ?? [] as pk}
                <div class="small">Pack <b>{pk.name}</b>{pk.box ? ` + box ${pk.box}` : ''} <span class="muted">· {pk.strategy} odds · foil {pk.foilChance}% per card</span></div>
              {/each}
              {#each set.warnings ?? [] as w}<div class="notice">{w}</div>{/each}
              {#if set.problemCount}
                <div class="notice">{set.problemCount} card(s) can't be read and will be left out: {(set.problems ?? []).join('; ')}{set.problemCount > (set.problems ?? []).length ? ' …' : ''}</div>
              {/if}
              <details>
                {#if options?.keepRarities}
                  <summary>Rarities — {(set.tiers ?? []).length} tiers in the mod, each kept as a rarity of its own</summary>
                  <p class="muted small">Every tier becomes a rarity of the set with the mod's own name, pack odds and card prices.
                    Per pack = cards of that tier in an average pack.</p>
                  <table class="rar">
                    <thead><tr><th>Mod tier</th><th>Cards</th><th>Per pack</th></tr></thead>
                    <tbody>{#each set.tiers ?? [] as t}<tr><td>{t.name}</td><td>{t.cards}</td><td>{pct(t.perPack)}</td></tr>{/each}</tbody>
                  </table>
                {:else}
                  <summary>Rarities — {(set.tiers ?? []).length} tiers in the mod → our 4</summary>
                  <p class="muted small">Picked by how often the mod's packs give a card of each tier; change any of them. Per pack = cards of that tier in an average pack.
                    Tick “Keep the set's own rarities” in ⚙ to keep every tier instead.</p>
                  <table class="rar">
                    <thead><tr><th>Mod tier</th><th>Cards</th><th>Per pack</th><th>Game rarity</th></tr></thead>
                    <tbody>
                      {#each set.tiers ?? [] as t}
                        <tr><td>{t.name}</td><td>{t.cards}</td><td>{pct(t.perPack)}</td>
                          <td><select bind:value={rarityChoice[set.code][t.name]} disabled={!!importing}>
                            {#each GAME_RARITIES as r}<option value={r}>{r}</option>{/each}
                          </select></td></tr>
                      {/each}
                    </tbody>
                  </table>
                {/if}
              </details>
              {#if set.imported}
                <div class="row"><span class="muted grow">Already imported — open it, or delete it first to import it again.</span>
                  <button onclick={() => open(set.projectId)}>Open</button></div>
              {:else if inCatalog[set.projectId]}
                <div class="row"><span class="muted grow">In the catalog already (imported in another setup or earlier) — add it instantly instead of converting again.</span>
                  <button onclick={() => addFromCatalog(set)} title="Already imported in another setup or earlier — added instantly, no download">Add from catalog</button></div>
              {/if}
            </div>
          {/each}
          {#if (epl.items ?? []).length}
            <div class="block">
              <div class="bhead"><h2>Accessories, figurines, furniture &amp; decorations</h2><span class="count">{epl.items.length}</span><span class="grow"></span>
                <button class="small" disabled={!!importing} onclick={() => (pickItems = Object.fromEntries(epl.items.map((x: any) => [x.key, true])))}>Select all</button>
                <button class="small" disabled={!!importing} onclick={() => (pickItems = Object.fromEntries(epl.items.map((x: any) => [x.key, false])))}>Deselect all</button></div>
              <p class="muted small">They go to the Accessories, Furniture and Decorations pages with the mod's own textures and models;
                fine-tune them there (figurine size on the shelf, furniture item spots, decoration price).</p>
              <div class="picklist">
                {#each epl.items as it (it.key)}
                  <label class="check"><input type="checkbox" bind:checked={pickItems[it.key]} disabled={!!importing} />
                    <span>{it.name} <span class="muted small">— {it.kind === 'Decoration' ? `${it.base} decoration` : it.kind}{it.note ? ` (${it.note})` : ''}{it.exists ? ' · already converted (replaced)' : ''}</span></span></label>
                {/each}
              </div>
            </div>
          {/if}
          {#if (epl.skipped ?? []).length}
            <details class="block">
              <summary>Not imported ({epl.skipped.length})</summary>
              <ul>{#each epl.skipped as k}<li>{k.kind}: {k.name} <span class="muted">— {k.reason}</span></li>{/each}</ul>
            </details>
          {/if}
          <div class="actionbar">
            <span class="grow muted">{eplCount} selected</span>
            <button class="primary big" disabled={!!importing || eplBusy || !eplCount} onclick={importEPL}>Import EPL mod</button>
          </div>
        {/if}
  {:else}
        {#if !folderPath}
          <button class="drop" disabled={!!importing} onclick={chooseFolder}>
            <b>Drop a folder of card images here</b><span class="muted">or click to choose one</span>
          </button>
        {:else}
          <div class="filebar">
            <span class="path" title={folderPath}>{folderPath}</span>
            <button class="small" disabled={!!importing} onclick={previewFolder} title="Read the folder again">Re-read</button>
            <button class="small" disabled={!!importing} onclick={chooseFolder}>Choose another…</button>
          </div>
        {/if}
        <label class="check opt">
          <input type="checkbox" bind:checked={stripNumbers} onchange={toggleStrip} disabled={!!importing} />
          <span><b>Strip leading numbers</b><br />
            <span class="muted small">For files named with a card number first, like <code>001 Captain Marvel.png</code>: that number
              becomes the card's number and is left out of its name (“Captain Marvel”, card 001). Leave it off when the file names are
              just the card names: names that start with a number then stay whole (<code>2099 Spider-Man.png</code> stays
              “2099 Spider-Man”) and cards are numbered 1, 2, 3… in file-name order.</span></span>
        </label>
        {#if previewErr}<div class="notice err">{previewErr}</div>{/if}
        {#if preview}
          <div class="stats">
            <div class="stat"><span class="label">Card images</span><b>{preview.cards}</b>
              <span class="sub">{preview.rotated ? `${preview.rotated} landscape, turned upright` : 'all portrait'}</span></div>
            <div class="stat"><span class="label">Rarities</span><b>{preview.rarities.length}</b><span class="sub">from the subfolders</span></div>
            <div class="stat"><span class="label">cards.csv</span><b>{preview.csv ? `${preview.csvMatched}/${preview.csvRows}` : '—'}</b>
              <span class="sub">{preview.csv ? 'rows matched' : 'none in the folder'}</span></div>
            <div class="stat"><span class="label">Set logo</span><b>{preview.logo ? 'Yes' : '—'}</b><span class="sub">{preview.logo ? 'for the pack art' : 'logo.png / set.png'}</span></div>
          </div>
          {#if preview.versionCards || preview.versionPictures}
            <p class="muted small">From cards.csv: {preview.versionCards} card(s) with their own versions, {preview.versionPictures} version picture(s).</p>
          {/if}
          {#each preview.warnings ?? [] as w}<div class="notice">{w}</div>{/each}
          <div class="block">
            <div class="bhead"><h2>Set</h2><span class="muted small">project {preview.projectId}</span></div>
            <label class="field">Set name<input bind:value={folderName} disabled={!!importing} /></label>
          </div>
          <div class="twocol">
            {#if preview.samples?.length}
              <div class="block">
                <div class="bhead"><h2>First cards</h2></div>
                <table class="rar">
                  <thead><tr><th>File</th><th>#</th><th>Name</th></tr></thead>
                  <tbody>{#each preview.samples as c}<tr><td class="muted">{c.file}</td><td>{c.number}</td><td>{c.name}</td></tr>{/each}
                    {#if preview.cards > preview.samples.length}<tr><td class="muted" colspan="3">… {preview.cards - preview.samples.length} more</td></tr>{/if}</tbody>
                </table>
              </div>
            {/if}
            <div class="block">
              <div class="bhead"><h2>Rarities</h2></div>
              <table class="rar">
                <thead><tr><th>Rarity</th><th>Cards</th><th>{options?.keepRarities ? 'Pack slots' : 'In game'}</th></tr></thead>
                <tbody>{#each preview.rarities as r}<tr><td>{r.name}</td><td>{r.cards}</td><td>{r.game}</td></tr>{/each}</tbody>
              </table>
            </div>
          </div>
          {#if preview.unmatched?.length}<p class="muted small">Not found: {preview.unmatched.slice(0, 8).join(', ')}{preview.unmatched.length > 8 ? '…' : ''}</p>{/if}
          {#if preview.skipped?.length}<p class="muted small">Skipped: {preview.skipped.slice(0, 8).join(', ')}{preview.skipped.length > 8 ? '…' : ''}</p>{/if}
          <div class="actionbar">
            {#if preview.imported}
              <span class="muted grow">Already imported — open it, or delete it first to import again.</span>
              <button class="big" onclick={() => open(preview.projectId)}>Open</button>
            {:else if inCatalog[preview.projectId]}
              <span class="grow"></span>
              <button class="primary big" onclick={() => addFromCatalog(preview)} title="Already imported in another setup or earlier — added instantly, no download">Add from catalog</button>
            {:else}
              <span class="grow muted">{preview.cards} cards</span>
              <button class="primary big" disabled={eplImporting || !preview.cards || waiting({ code: preview.dir }) || queue.key === keyOf({ code: preview.dir })}
                onclick={() => doImport({ code: preview.dir, name: folderName.trim() || preview.name, cards: preview.cards })}>{importing ? 'Queue' : 'Import'}</button>
            {/if}
          </div>
        {/if}
        <details class="block" open={!folderPath}>
          <summary><b>How to set up the folder</b></summary>
          <p>Use card images you own (scans or screenshots). Studio copies them into a new set; your folder isn't changed.</p>
          <pre>My Set\                  ← set name = folder name
  logo.png               ← optional: set logo for the pack art
  cards.csv              ← optional, see below
  1 Common\  Captain Marvel.png …
  2 Rare\    …
  3 Legendary\ …</pre>
          <ul>
            <li><b>Rarity</b> = the subfolder, lowest first by name (a leading number like “1 ” only sets the order and is
              dropped from the name). Images not in a subfolder are Common. With <b>Keep the set's own rarities</b> ticked, each
              subfolder becomes a rarity of the set with that name (“Secret Rare”, “Gold Foil”…), in that order; unticked, they're
              put on the game's Common / Rare / Epic / Legendary (known names like Uncommon, Mythic, Secret by meaning, others
              by folder order).</li>
            <li><b>Name</b> = the file name (<code>Captain Marvel.png</code> → “Captain Marvel”; underscores become spaces).
              Cards are numbered 1, 2, 3… in file-name order — or tick <b>Strip leading numbers</b> when the files start with
              the card number. Adding or renaming other images later never changes which card is which in saves.</li>
            <li><b>cards.csv</b> (comma or semicolon separated): a <code>file</code> column plus any of <code>name, number,
              rarity, price, foilPrice, artist, text, type</code>. Its values beat the folder and file name; <code>price</code>
              (USD) is the real price Gamify uses, read again by Refresh prices.</li>
            <li><b>Versions</b> in cards.csv: a <code>versions</code> column lists the versions a card comes in, e.g.
              <code>1st Edition; Silver; Silver foil</code> (empty or <code>all</code> = every version the set has). Names: Base,
              1st Edition, Silver, Gold, EX, Full Art, each with “foil” for its foil version. A column named after a version
              (<code>Silver</code>, <code>Gold foil</code>, <code>1st Edition foil</code>…) gives that version its own picture: a file
              in the folder, in any subfolder (a subfolder with only version pictures isn't a rarity). Those pictures don't become
              cards of their own. A version without one shows the card's file; a foil version first uses its normal version's
              picture, so Silver foil uses the Silver picture.</li>
            <li>Card-shaped images (5:7, like 63×88 mm) fill the card; landscape ones are turned upright.</li>
          </ul>
        </details>
  {/if}
      </section>
    </div>
  {:else if loading}
    <p class="muted">Loading sets from {source?.name ?? '…'}…</p>
  {:else}
    <!-- Master–detail: the set list on the left, the picked set's preview on the right; each scrolls on its own. -->
    <div class="list">
      <div class="listhead muted small">{shown.length} set{shown.length === 1 ? '' : 's'}{importedCount ? ` · ${importedCount} imported` : ''}</div>
      {#each shown as s (s.code)}
        <div class="set" class:picked={picked?.code === s.code} role="button" tabindex="0"
          onclick={(e) => { if (!(e.target as HTMLElement).closest('button')) pickedCode = s.code; }}
          onkeydown={(e) => { if (e.key === 'Enter' && e.target === e.currentTarget) pickedCode = s.code; }}>
          <div class="icon">
            {#if s.icon}<img class:mono={s.iconMono} src={s.icon} alt="" />{:else}<span>{s.code.slice(0, 4).toUpperCase()}</span>{/if}
          </div>
          <div class="info">
            <div class="name">{s.name}</div>
            <div class="sub">{[s.code.toUpperCase(), monthYear(s.releasedAt), s.cards ? `${s.cards} cards` : '', group === 'main' ? '' : s.group].filter(Boolean).join(' · ')}</div>
          </div>
          <div class="state">
            {#if s.releasedAt && s.releasedAt > today}<span class="badge" title="Not released yet — card images may be missing">upcoming</span>{/if}
            {#if s.imported}<span class="badge ok">imported</span>
            {:else if queue.key === keyOf(s)}<span class="badge warn">importing</span>
            {:else if waiting(s)}<span class="badge">queued</span>
            {:else if inCatalog[s.projectId]}<span class="badge" title="Already on this PC — added instantly">in catalog</span>{/if}
            {@render setActions(s, true)}
          </div>
        </div>
      {:else}
        <p class="muted empty">No set matches.</p>
      {/each}
    </div>
    <div class="detail">
      {#if picked}
        <SetPreview {source} set={picked} {options} lang={langs.length ? lang : ''} keepRarities={!!options?.keepRarities}
          actions={setActions} />
      {:else}
        <div class="placeholder">
          <h1>{source?.game}</h1>
          <p class="muted">{sets.length} sets from {source?.name}{importedCount ? `, ${importedCount} imported in this setup` : ''}.</p>
          <p>Pick a set on the left to see its cards, rarities, value and booster pack before you import it.</p>
        </div>
      {/if}
    </div>
  {/if}
  </div>
</div>

{#snippet setActions(s: any, small: boolean)}
  {#if s.imported}
    <button class:small onclick={() => open(s.projectId)}>Open</button>
  {:else if inCatalog[s.projectId]}
    <button class="primary" class:small onclick={() => addFromCatalog(s)} title="Already imported in another setup or earlier — added instantly, no download">{small ? 'Add' : 'Add from catalog'}</button>
  {:else if queue.key === keyOf(s)}
    <button class="primary" class:small disabled>Importing…</button>
  {:else if waiting(s)}
    <button class:small onclick={() => unqueue(keyOf(s))} title="Waiting for the imports before it — click to take it out of the queue">{small ? 'Unqueue' : 'Queued — take out'}</button>
  {:else}
    <button class="primary" class:small disabled={eplImporting} onclick={() => doImport(s)}
      title={importing ? 'Imported after the sets already running or queued' : ''}>{importing ? 'Queue' : 'Import'}</button>
  {/if}
{/snippet}


{#if choice}
  <div class="backdrop" role="presentation">
    <div class="dialog">
      <h3>{choice.set.name} is already on this PC</h3>
      <p>Its card art is in the shared library as <b>{fmtName(choice.art.format)}</b> ({widthName(choice.art.width)},
        {choice.art.cards} images), used by your other setups. You picked <b>{fmtName(options.imageFormat || 'png')}</b>
        ({widthName(options.imageWidth)}).</p>
      <div class="col">
        <button class="primary" onclick={() => answer('use')}>Use the {fmtName(choice.art.format)} art on this PC <span class="muted">— nothing to download, no extra space</span></button>
        <button onclick={() => answer('download')}>Download {fmtName(options.imageFormat || 'png')} <span class="muted">— replaces the shared art for every setup with this set</span></button>
        <button onclick={() => answer('')}>Cancel</button>
      </div>
    </div>
  </div>
{/if}

<style>
  .dialog { background: var(--panel); border: 1px solid var(--line); border-radius: var(--radius); padding: 18px 22px; max-width: 520px; display: flex; flex-direction: column; gap: 10px; }
  .dialog h3 { margin: 0; }
  .dialog p { margin: 0; }
  .col { display: flex; flex-direction: column; gap: 6px; }
  .col button { text-align: left; }
  /* Page = fixed header + toolbar; the body below fills the rest. Sets: list and preview scroll on their own. */
  .page { display: flex; flex-direction: column; height: 100%; overflow: hidden; }
  .head { display: flex; align-items: center; gap: 24px; padding: 16px 24px 0; border-bottom: 1px solid var(--line); }
  .head h2 { font-size: 20px; padding-bottom: 10px; }
  .tabbar { align-self: flex-end; padding: 0; border-bottom: none; }
  .head > button { margin-bottom: 8px; }
  .toolbar { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; padding: 12px 24px; border-bottom: 1px solid var(--line); background: var(--panel); }
  .toolbar .search { width: 260px; }
  .settings { position: relative; }
  .settings summary { list-style: none; cursor: pointer; padding: 6px 12px; border: 1px solid var(--line); border-radius: 6px; background: var(--panel-2); font-size: 13px; }
  .settings summary::-webkit-details-marker { display: none; }
  .settings[open] summary { border-color: var(--accent); }
  .settings .menu { position: absolute; right: 0; top: calc(100% + 6px); z-index: 60; width: 300px; display: flex; flex-direction: column; gap: 12px;
    background: var(--panel); border: 1px solid var(--line); border-radius: 10px; padding: 14px; box-shadow: 0 10px 28px rgba(0, 0, 0, 0.45); }
  .progress { background: var(--panel); border: 1px solid var(--accent-2); border-radius: var(--radius); padding: 12px; margin: 12px 24px 0; display: flex; flex-direction: column; gap: 8px; }
  .bar { height: 8px; background: var(--bg); border-radius: 4px; overflow: hidden; }
  .bar div { height: 100%; background: var(--accent); transition: width 0.2s; }
  .queue { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 6px; }
  .chip { display: inline-flex; align-items: center; gap: 4px; padding: 2px 4px 2px 8px; border: 1px solid var(--line); border-radius: 10px; font-size: 12px; }
  .chip .x { padding: 0 5px; border: none; background: none; line-height: 1; }
  .main { flex: 1; min-height: 0; overflow: auto; padding: 16px 24px; }
  .main.md { display: grid; grid-template-columns: 380px minmax(0, 1fr); padding: 0; overflow: hidden; }
  .list { overflow: auto; border-right: 1px solid var(--line); padding: 8px; display: flex; flex-direction: column; gap: 2px; }
  .listhead { padding: 4px 8px 6px; }
  .empty { padding: 8px; }
  .set { display: flex; align-items: center; gap: 10px; padding: 8px; border-radius: 8px; cursor: pointer; border: 1px solid transparent; }
  .set:hover { background: var(--panel); }
  .set.picked { background: var(--panel-2); border-color: var(--accent-2); }
  .set .icon { width: 48px; height: 28px; flex: none; display: grid; place-items: center; }
  .set .icon img { width: 48px; height: 28px; object-fit: contain; } /* fixed box: tall pack pictures (Yu-Gi-Oh!) fit inside */
  .set .icon img.mono { filter: invert(1) opacity(0.85); }
  .set .icon span { font-size: 10px; color: var(--muted); border: 1px dashed var(--line); border-radius: 4px; padding: 3px 4px; }
  .set .info { flex: 1; min-width: 0; }
  .set .name { font-weight: 600; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
  .set .sub { font-size: 12px; color: var(--muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
  .set .state { display: flex; align-items: center; gap: 6px; flex: none; }
  .detail { overflow: auto; min-width: 0; }
  .placeholder { margin: 18vh auto 0; max-width: 420px; text-align: center; display: flex; flex-direction: column; gap: 8px; }
  .placeholder h1 { font-size: 22px; }
  .placeholder p { margin: 0; }
  /* From files: kind nav + pane (drop zone, file bar, blocks, action bar). */
  .kind { display: flex; align-items: center; gap: 12px; padding: 10px; border-radius: 8px; border: 1px solid transparent; background: none; text-align: left; }
  .kind:hover:not(:disabled) { background: var(--panel); border-color: transparent; }
  .kind.picked { background: var(--panel-2); border-color: var(--accent-2); }
  .kind .glyph { font-size: 22px; width: 32px; text-align: center; flex: none; }
  .kind .info { display: flex; flex-direction: column; min-width: 0; }
  .kind .name { font-weight: 600; }
  .kind .sub { font-size: 12px; color: var(--muted); white-space: normal; }
  .bigglyph { font-size: 34px; width: 64px; height: 64px; display: grid; place-items: center; background: var(--panel); border: 1px solid var(--line); border-radius: 12px; flex: none; }
  .pane-hero .grow > div { margin-top: 2px; }
  .drop { display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 6px; min-height: 150px; width: 100%;
    border: 2px dashed var(--line); border-radius: 12px; background: var(--panel); font-size: 15px; }
  .drop:hover:not(:disabled) { border-color: var(--accent); background: var(--panel-2); }
  .droprow { display: grid; grid-template-columns: 2fr 1fr; gap: 12px; }
  .filebar { display: flex; align-items: center; gap: 8px; background: var(--panel); border: 1px solid var(--line); border-radius: 8px; padding: 8px 10px; }
  .filebar .path { flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-family: Consolas, monospace; font-size: 12px; }
  .pane p { margin: 0; }
  .pane .opt { align-items: flex-start; gap: 10px; }
  .pane .opt input { margin-top: 2px; width: 18px; height: 18px; }
  .origin .field:last-child { width: 220px; }
  .picklist { display: flex; flex-direction: column; gap: 4px; max-height: 280px; overflow: auto; }
  .picklist .check { align-items: flex-start; }
  .twocol { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 16px; align-items: start; }
  .count { font-size: 11px; color: var(--muted); background: var(--panel-2); border-radius: 8px; padding: 0 6px; }
  .bhead h2 { margin: 0; }
  .bhead .check h2 { font-size: 15px; }
  .actionbar { position: sticky; bottom: 0; display: flex; align-items: center; gap: 12px; background: var(--panel-2); border: 1px solid var(--line);
    border-radius: 10px; padding: 10px 14px; box-shadow: 0 -6px 18px rgba(0, 0, 0, 0.35); }
  button.big { padding: 9px 22px; font-size: 15px; }
  .rar { border-collapse: collapse; width: 100%; font-size: 13px; }
  .rar th, .rar td { text-align: left; padding: 4px 12px 4px 0; border-top: 1px solid var(--line); }
  .rar thead th { font-weight: 500; color: var(--muted, #aaa); border-top: none; }
  .pane pre { margin: 6px 0; padding: 10px; background: var(--bg); border-radius: 6px; }
  .pane ul { margin: 6px 0; padding-left: 20px; display: flex; flex-direction: column; gap: 4px; }
  details.block summary { cursor: pointer; }
</style>
