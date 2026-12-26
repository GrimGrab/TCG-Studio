using System.Collections.Generic;
using System.IO;
using System.Linq;
using TCGCustomCards.Core;
using UnityEngine;

namespace TCGCustomCards.Runtime
{
    /// <summary>A loaded custom set with its runtime ids, game-facing data and storage.</summary>
    internal class CustomSet
    {
        public SetDef Def;
        public ECardExpansionType Expansion;
        public readonly List<EMonsterType> Shown = new List<EMonsterType>();
        public readonly List<MonsterData> Monsters = new List<MonsterData>();
        public readonly Dictionary<EMonsterType, int> PosByMonster = new Dictionary<EMonsterType, int>();
        public readonly Dictionary<string, int> PosByCardId = new Dictionary<string, int>();
        public CardStore Store;

        private CardUISetting _uiSetting;
        private Sprite _cardBack;
        private bool _cardBackResolved;

        public CardDef Card(int pos) => Def.Cards[pos];
        /// <summary>The card's rarity entry (always found: SetLoader rejects unknown rarities).</summary>
        public RarityDef Rarity(int pos) => Def.RarityOf(Card(pos)) ?? Def.Rarities[0];
        public string ImagePath(CardDef card) => string.IsNullOrEmpty(card.Image) ? null : Def.Resolve(card.Image);
        public Sprite CardImage(int pos) => ImageCache.Get(ImagePath(Card(pos)));

        /// <summary>
        /// The card's own picture for this version (set.json "versionImages"), or null when that version shows the main image.
        /// A foil without one uses the same border's normal picture (Gold foil → Gold), then the main image.
        /// </summary>
        public string VersionImagePath(int pos, ECardBorderType border, bool foil)
        {
            var bySlot = Card(pos).VersionImageBySlot;
            if (bySlot == null) return null;
            string rel = bySlot[(int)border + (foil ? CardStore.BordersPerCard : 0)];
            if (string.IsNullOrEmpty(rel) && foil) rel = bySlot[(int)border];
            return string.IsNullOrEmpty(rel) ? null : Def.Resolve(rel);
        }

        /// <summary>The card shader (library id) chosen for this version (set.json "versionShaders"): "" = none, null = no choice.</summary>
        public string ShaderId(int pos, ECardBorderType border, bool foil) =>
            Def.ShaderOf(pos, (int)border + (foil ? CardStore.BordersPerCard : 0));

        /// <summary>The picture of this version: its own one, else the main image.</summary>
        public string ImagePath(int pos, ECardBorderType border, bool foil) =>
            VersionImagePath(pos, border, foil) ?? ImagePath(Card(pos));

        /// <summary>
        /// The animation this version plays while near, or null: its own entry ("" = still); none for a version with its own
        /// picture; a foil then goes by its border's normal version; else the card's (TCG Studio's lib/cardVersions
        /// shownAnimation picks the same).
        /// </summary>
        public string AnimationPath(int pos, ECardBorderType border, bool foil)
        {
            var card = Card(pos);
            string rel = null;
            bool settled = false;
            for (int slot = (int)border + (foil ? CardStore.BordersPerCard : 0); slot >= 0 && !settled; slot -= CardStore.BordersPerCard)
            {
                rel = card.AnimationBySlot?[slot];
                settled = rel != null || !string.IsNullOrEmpty(card.VersionImageBySlot?[slot]);
            }
            if (!settled) rel = card.Animation;
            return string.IsNullOrEmpty(rel) ? null : Def.Resolve(rel);
        }

        /// <summary>Whether any of the card's versions has a picture of its own.</summary>
        public bool HasVersionImages(int pos) => Card(pos).VersionImageBySlot != null;

        /// <summary>The picture of this version, untrimmed (Framed art, thumbnails of that version).</summary>
        public Sprite CardImage(int pos, ECardBorderType border, bool foil) => ImageCache.Get(ImagePath(pos, border, foil));

        private bool _trimLogged;
        private int _trimSeen, _trimNone, _trimSum;

        /// <summary>
        /// The card as drawn on full-image cards: without the scan's printed border when [Visuals] HidePrintedBorders is on
        /// (SetCardUIPatch stretches it back to the texture's shape). CardImage stays whole for thumbnails and Framed art.
        /// </summary>
        public Sprite CardFace(int pos) => Face(ImagePath(Card(pos)));

        /// <summary><see cref="CardFace(int)"/> for one version: its own picture, else the main image.</summary>
        public Sprite CardFace(int pos, ECardBorderType border, bool foil) => Face(ImagePath(pos, border, foil));

        private Sprite Face(string path)
        {
            if (!Plugin.HidePrintedBorders.Value) return ImageCache.Get(path);
            var sprite = ImageCache.GetTrimmedCard(path, Mathf.Clamp(Plugin.PrintedBorderMax.Value, 0f, 0.2f), out int b);
            if (!_trimLogged && sprite != null)
            {
                _trimSeen++;
                if (b == 0) _trimNone++; else _trimSum += b;
                if (_trimSeen >= Mathf.Min(20, Def.Cards.Count))
                {
                    _trimLogged = true;
                    int trimmed = _trimSeen - _trimNone;
                    Plugin.Log.LogInfo($"Printed border trim {Def.Id}: first {_trimSeen} cards shown, {trimmed} trimmed " +
                                       $"(avg {(trimmed > 0 ? _trimSum / trimmed : 0)} px of {sprite.texture.width}), {_trimNone} without a border");
                }
            }
            return sprite;
        }

        /// <summary>Double-faced card with a back-face picture.</summary>
        public bool HasBackFace(int pos) => !string.IsNullOrEmpty(Card(pos).BackImage);

        /// <summary>The back face as drawn on full-image cards (same border trim as <see cref="CardFace"/>), or null.</summary>
        public Sprite BackFace(int pos)
        {
            var card = Card(pos);
            if (string.IsNullOrEmpty(card.BackImage)) return null;
            string path = Def.Resolve(card.BackImage);
            if (!Plugin.HidePrintedBorders.Value) return ImageCache.Get(path);
            return ImageCache.GetTrimmedCard(path, Mathf.Clamp(Plugin.PrintedBorderMax.Value, 0f, 0.2f), out _);
        }

        /// <summary>
        /// Shallow copy of the template expansion's CardUISetting (frame sprites are shared, read-only). Edition names always
        /// come from the standard list (<see cref="StandardEditionNames"/>): the Ascension and Ghost templates name editions
        /// their own way (Ascension calls 1st Edition "Silver Edition"), which made a custom card's label disagree with its look.
        /// </summary>
        public CardUISetting UISetting
        {
            get
            {
                if (_uiSetting != null) return _uiSetting;
                var so = CSingleton<InventoryBase>.Instance.m_MonsterData_SO;
                var t = so.m_CardUISettingList[(int)Def.FrameTemplate];
                _uiSetting = new CardUISetting
                {
                    expansionType = Expansion,
                    openPackCanUseRarity = true,
                    openPackCanHaveDuplicate = t.openPackCanHaveDuplicate,
                    artistNameIndex = 0,
                    iconIndex = 0,
                    bgIndex = 0,
                    previousEvoStageIconExpansion = ECardExpansionType.None,
                    cardUISettingDataList = WithStandardNames(t.cardUISettingDataList, so)
                };
                return _uiSetting;
            }
        }

        private static readonly System.Reflection.MethodInfo CloneMethod =
            HarmonyLib.AccessTools.Method(typeof(object), "MemberwiseClone");

        /// <summary>
        /// Copies of the template's data entries (vanilla cards keep theirs untouched) carrying the standard edition name lists,
        /// one name per ECardBorderType. Falls back to the template's own entries when the standard list isn't usable.
        /// </summary>
        private List<CardUISettingData> WithStandardNames(List<CardUISettingData> template, MonsterData_ScriptableObject so)
        {
            var (shortNames, fullNames) = StandardEditionNames(so);
            if (shortNames == null) return template;
            var copies = new List<CardUISettingData>(template.Count);
            foreach (var d in template)
            {
                if (d == null) { copies.Add(null); continue; }
                var c = (CardUISettingData)CloneMethod.Invoke(d, null);
                (c.cardBorderNameList, c.cardBorderFullNameList) = (shortNames, fullNames);
                copies.Add(c);
            }
            if (Def.FrameTemplate != ECardExpansionType.Tetramon)
                Plugin.Log.LogInfo($"Card versions: {Def.Label} uses the standard edition names (frame template {Def.FrameTemplate})");
            return copies;
        }

        /// <summary>
        /// The standard edition names (Basic, 1st Edition, Silver, Gold, EX, Full Art = I2 terms): Tetramon's normal-border data
        /// entry, the only list that names all six editions in ECardBorderType order. Null when the game changed that.
        /// </summary>
        private static (List<string> shortNames, List<string> fullNames) StandardEditionNames(MonsterData_ScriptableObject so)
        {
            var list = so.m_CardUISettingList?.Count > 0 ? so.m_CardUISettingList[0]?.cardUISettingDataList : null;
            var d = list?.Count > 0 ? list[0] : null;
            int n = (int)ECardBorderType.FullArt + 1;
            if (d?.cardBorderNameList == null || d.cardBorderFullNameList == null ||
                d.cardBorderNameList.Count < n || d.cardBorderFullNameList.Count < n)
            {
                Compat.Report("Standard edition names", "Tetramon's edition name lists no longer have one name per edition - custom sets keep their frame template's names");
                return (null, null);
            }
            return (d.cardBorderNameList, d.cardBorderFullNameList);
        }

        /// <summary>Optional card back shared by every custom set that doesn't set its own (the setup's, written by TCG Studio).</summary>
        public static string GlobalCardBackPath => Core.StudioPaths.SetupFile(Path.Combine("game", "card_back.png"));

        /// <summary>Image file used for this set's back (set's own → global), or null for the frame template's back.</summary>
        public string CardBackPath
        {
            get
            {
                if (!_cardBackPathResolved)
                {
                    _cardBackPathResolved = true;
                    string own = string.IsNullOrEmpty(Def.CardBack) ? null : Def.Resolve(Def.CardBack);
                    string global = GlobalCardBackPath;
                    _cardBackPath = own != null && File.Exists(own) ? own : global != null && File.Exists(global) ? global : null;
                }
                return _cardBackPath;
            }
        }
        private string _cardBackPath;
        private bool _cardBackPathResolved;

        public Sprite CardBack
        {
            get
            {
                if (!_cardBackResolved)
                {
                    // Priority: the set's own back → the setup's global back → the frame template's back.
                    _cardBackResolved = true;
                    if (!string.IsNullOrEmpty(Def.CardBack)) _cardBack = ImageCache.GetCardBack(Def.Resolve(Def.CardBack));
                    if (_cardBack == null) _cardBack = ImageCache.GetCardBack(GlobalCardBackPath);
                }
                return _cardBack ?? CSingleton<InventoryBase>.Instance.m_MonsterData_SO.m_CardBackImageList[(int)Def.FrameTemplate];
            }
        }

        /// <summary>Base market prices from the set definition, written into the store.</summary>
        public void ApplyGeneratedPrices()
        {
            for (int slot = 0; slot < Store.SlotCount; slot++)
                Store.Market[slot].generatedMarketPrice =
                    PriceModel.Compute(Def, Card(CardStore.CardPos(slot)), CardStore.Border(slot), CardStore.Foil(slot));
        }
    }

    /// <summary>
    /// Allocates runtime enum ints for custom content. Ints are ephemeral (recomputed every launch);
    /// everything persisted by the mod uses stable string ids.
    /// </summary>
    internal static class Registry
    {
        public const int ExpansionBase = 100;
        public const int MonsterBase = 1_000_000;
        public const int PackTypeBase = 100;

        public static readonly List<CustomSet> Sets = new List<CustomSet>();
        public static readonly List<CustomPack> Packs = new List<CustomPack>();
        private static readonly Dictionary<int, CustomPack> ByPackType = new Dictionary<int, CustomPack>();
        private static readonly Dictionary<int, CustomPack> ByItem = new Dictionary<int, CustomPack>();

        public static bool IsCustom(ECollectionPackType p) => (int)p >= PackTypeBase;
        public static CustomPack Get(ECollectionPackType p) => ByPackType.TryGetValue((int)p, out var c) ? c : null;
        /// <summary>Pack whose pack or box item is <paramref name="item"/>.</summary>
        public static CustomPack GetByItem(EItemType item) => ByItem.TryGetValue((int)item, out var c) ? c : null;
        public static bool IsCustomPackItem(EItemType item) => ByItem.TryGetValue((int)item, out var c) && c.PackItem == item;
        public static bool IsCustomBoxItem(EItemType item) => ByItem.TryGetValue((int)item, out var c) && c.BoxItem == item;

        /// <summary>Called by ItemInjector once item ints are known.</summary>
        public static void RegisterItem(EItemType item, CustomPack pack) => ByItem[(int)item] = pack;

        /// <summary>Custom deck boxes / playmats (global accessory library, not part of a set).</summary>
        public static readonly List<CustomAccessory> Accessories = new List<CustomAccessory>();
        private static readonly Dictionary<int, CustomAccessory> ByAccessoryItem = new Dictionary<int, CustomAccessory>();
        public static CustomAccessory GetAccessoryByItem(EItemType item) => ByAccessoryItem.TryGetValue((int)item, out var a) ? a : null;
        public static void RegisterItem(EItemType item, CustomAccessory acc) => ByAccessoryItem[(int)item] = acc;
        /// <summary>Any custom item (pack, box, accessory) injected this session.</summary>
        public static bool IsCustomItem(EItemType item) => ByItem.ContainsKey((int)item) || ByAccessoryItem.ContainsKey((int)item);

        public static void BuildAccessories(List<AccessoryDef> defs)
        {
            foreach (var def in defs) Accessories.Add(new CustomAccessory { Def = def });
        }

        /// <summary>Custom furniture ints live in [FurnitureBase, FurnitureEnd): vanilla uses 0–56, other loaders 200000+.</summary>
        public const int FurnitureBase = 1000;
        public const int FurnitureEnd = 2000;
        public static readonly List<CustomFurniture> Furniture = new List<CustomFurniture>();
        private static readonly Dictionary<int, CustomFurniture> ByObject = new Dictionary<int, CustomFurniture>();

        /// <summary>Allocates furniture ints in id order (stable across launches while the library doesn't change).</summary>
        public static void BuildFurniture(List<FurnitureDef> defs)
        {
            int next = FurnitureBase;
            foreach (var def in defs.OrderBy(d => d.Id, System.StringComparer.Ordinal))
            {
                if (next >= FurnitureEnd) { Plugin.Log.LogError($"Too many custom furniture pieces; {def.Label} and later skipped"); break; }
                var f = new CustomFurniture { Def = def, Object = (EObjectType)next++ };
                Furniture.Add(f);
                ByObject[(int)f.Object] = f;
            }
        }

        public static CustomFurniture GetFurniture(EObjectType t) => ByObject.TryGetValue((int)t, out var f) ? f : null;
        /// <summary>A custom piece that exists this session (its prefab was built).</summary>
        public static bool IsCustomFurniture(EObjectType t) => ByObject.TryGetValue((int)t, out var f) && f.Prefab != null;
        /// <summary>In our furniture block (ours whether or not it is still installed).</summary>
        public static bool InFurnitureBlock(int v) => v >= FurnitureBase && v < FurnitureEnd;

        /// <summary>
        /// Custom EDecoObject ints live in [DecoBase, DecoEnd): vanilla uses 1–183 (184–499 left for game updates); the owned-count list
        /// CPlayerData.m_DecorationInventoryList has 1000 slots.
        /// </summary>
        public const int DecoBase = 500;
        public const int DecoEnd = 1000;
        public static readonly List<CustomDecoration> Decorations = new List<CustomDecoration>();
        private static readonly Dictionary<int, CustomDecoration> ByDeco = new Dictionary<int, CustomDecoration>();

        /// <summary>Placeable decorations get ints in id order; surfaces get their list index when injected.</summary>
        public static void BuildDecorations(List<DecorationDef> defs)
        {
            int next = DecoBase;
            foreach (var def in defs.OrderBy(d => d.Id, System.StringComparer.Ordinal))
            {
                var d = new CustomDecoration { Def = def };
                if (!def.IsSurface)
                {
                    if (next >= DecoEnd) { Plugin.Log.LogError($"Too many custom decorations; {def.Label} skipped"); continue; }
                    d.Object = (EDecoObject)next++;
                    ByDeco[(int)d.Object] = d;
                }
                Decorations.Add(d);
            }
        }

        public static CustomDecoration GetDecoration(EDecoObject t) => ByDeco.TryGetValue((int)t, out var d) ? d : null;
        /// <summary>A custom placeable decoration that exists this session (its prefab was built).</summary>
        public static bool IsCustomDecoration(EDecoObject t) => ByDeco.TryGetValue((int)t, out var d) && d.Prefab != null;
        public static bool InDecoBlock(int v) => v >= DecoBase && v < DecoEnd;

        /// <summary>Surface decoration at a wall/floor/ceiling list index, or null (vanilla / not ours).</summary>
        public static CustomDecoration GetSurface(DecorationKind kind, int index)
        {
            foreach (var d in Decorations) if (d.Def.Kind == kind && d.Index == index && d.Index >= 0) return d;
            return null;
        }
        private static readonly Dictionary<int, CustomSet> ByExpansion = new Dictionary<int, CustomSet>();
        private static readonly Dictionary<int, CustomSet> ByMonster = new Dictionary<int, CustomSet>();
        private static readonly Dictionary<string, CustomSet> ById = new Dictionary<string, CustomSet>();

        /// <summary>Returned for custom monster ids that no longer exist (removed set/card) so the game never gets null.</summary>
        public static readonly MonsterData MissingMonster = NewMonster((EMonsterType)(MonsterBase - 1), "Missing Card", ERarity.Common);

        public static bool IsCustom(ECardExpansionType e) => (int)e >= ExpansionBase;
        public static bool IsCustom(EMonsterType m) => (int)m >= MonsterBase - 1;

        public static CustomSet Get(ECardExpansionType e) => ByExpansion.TryGetValue((int)e, out var s) ? s : null;
        public static CustomSet Get(string setId) => ById.TryGetValue(setId, out var s) ? s : null;

        public static bool TryGetCard(EMonsterType m, out CustomSet set, out int pos)
        {
            pos = -1;
            if (ByMonster.TryGetValue((int)m, out set) && set.PosByMonster.TryGetValue(m, out pos)) return true;
            set = null;
            return false;
        }

        /// <summary>
        /// Custom rarity ints (sets' own rarities that aren't vanilla names) start here: clear of vanilla (0–4) and of the custom
        /// expansion ints (100+) that GetTranslationPatch answers for numeric terms. Allocated per launch; the save keeps stable ids.
        /// </summary>
        public const int RarityBase = 1000;
        private static readonly Dictionary<int, (CustomSet set, RarityDef rarity)> ByRarity = new Dictionary<int, (CustomSet, RarityDef)>();

        public static bool IsCustomRarity(ERarity r) => (int)r >= RarityBase;
        public static bool TryGetRarity(ERarity r, out CustomSet set, out RarityDef rarity)
        {
            bool ok = ByRarity.TryGetValue((int)r, out var e);
            set = e.set;
            rarity = e.rarity;
            return ok;
        }

        /// <summary>Rarity entry of a custom card's monster, or null for vanilla cards.</summary>
        public static RarityDef RarityOf(EMonsterType m) => TryGetCard(m, out var set, out int pos) ? set.Rarity(pos) : null;

        public static int MaxExpansionInt => Sets.Count == 0 ? -1 : Sets.Max(s => (int)s.Expansion);

        public static void Build(List<SetDef> defs)
        {
            int nextMonster = MonsterBase;
            int nextRarity = RarityBase;
            foreach (var def in defs.OrderBy(d => d.Id, System.StringComparer.Ordinal))
            {
                var set = new CustomSet { Def = def, Expansion = (ECardExpansionType)(ExpansionBase + Sets.Count) };
                foreach (var r in def.Rarities)
                {
                    r.Value = (ERarity)nextRarity++;
                    ByRarity[(int)r.Value] = (set, r);
                }
                for (int pos = 0; pos < def.Cards.Count; pos++)
                {
                    var card = def.Cards[pos];
                    var id = (EMonsterType)nextMonster++;
                    var md = NewMonster(id, card.Name, set.Rarity(pos).Value);
                    md.ArtistName = card.Artist ?? "";
                    md.Description = card.Description ?? "";
                    md.ElementIndex = card.Play.Element;
                    int[] a = card.Play.LaneAttack;
                    // Play uses Fire/Earth/Water/Wind when FireElement != 0, otherwise Str/Vit/Spi/Mag ÷ 2 — fill both so lanes match either way.
                    md.BaseStats = new Stats
                    {
                        FireElement = a[0], EarthElement = a[1], WaterElement = a[2], WindElement = a[3],
                        Strength = a[0] * 2, Vitality = a[1] * 2, Spirit = a[2] * 2, Magic = a[3] * 2
                    };
                    set.Shown.Add(id);
                    set.Monsters.Add(md);
                    set.PosByMonster[id] = pos;
                    set.PosByCardId[card.Id] = pos;
                    ByMonster[(int)id] = set;
                }
                // Evolution links (same set only).
                for (int pos = 0; pos < def.Cards.Count; pos++)
                {
                    string from = def.Cards[pos].Play.EvolvesFrom;
                    if (string.IsNullOrEmpty(from)) continue;
                    int prev = set.PosByCardId[from];
                    set.Monsters[pos].PreviousEvolution = set.Monsters[prev].MonsterType;
                    set.Monsters[prev].NextEvolution = set.Monsters[pos].MonsterType;
                }
                set.Store = new CardStore(def.Cards.Count);
                set.ApplyGeneratedPrices();
                PlayEffects.Build(set);

                foreach (var packDef in def.Packs)
                {
                    var pack = new CustomPack { Set = set, Def = packDef, PackType = (ECollectionPackType)(PackTypeBase + Packs.Count) };
                    if (packDef.Cards.Count == 0) for (int pos = 0; pos < def.Cards.Count; pos++) pack.Pool.Add(pos);
                    else foreach (var id in packDef.Cards) pack.Pool.Add(set.PosByCardId[id]);
                    Packs.Add(pack);
                    ByPackType[(int)pack.PackType] = pack;
                }

                Sets.Add(set);
                ByExpansion[(int)set.Expansion] = set;
                ById[def.Id] = set;
                int own = def.Rarities.Count(r => IsCustomRarity(r.Value));
                Plugin.Log.LogInfo($"Registered set {def.Label} as expansion {(int)set.Expansion}, monsters {(int)set.Shown.First()}..{(int)set.Shown.Last()}" +
                                   (own > 0 ? $", {own} own rarities" : ""));
            }
        }

        private static MonsterData NewMonster(EMonsterType id, string name, ERarity rarity) => new MonsterData
        {
            Name = name,
            ArtistName = "",
            ArtistNameList = new List<string>(),
            Description = "",
            EffectAmount = Vector3.zero,
            ElementIndex = EElementIndex.Fire,
            Rarity = rarity,
            MonsterType = id,
            NextEvolution = EMonsterType.None,
            PreviousEvolution = EMonsterType.None,
            Roles = new List<EMonsterRole>(),
            BaseStats = new Stats(),
            SkillList = new List<ESkill>(),
            IconList = new List<Sprite>(),
            BGList = new List<Sprite>()
        };

        /// <summary>Resets every store's player state (new game / before applying a side-car).</summary>
        public static void ResetAllPlayerState()
        {
            foreach (var s in Sets) s.Store.ResetPlayerState();
        }
    }
}
