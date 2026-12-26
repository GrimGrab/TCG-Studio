using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace TCGCustomCards.Core
{
    // On-disk content format (set.json). Contract shared with the GUI tool; see schema\set.schema.json.

    public enum RenderMode
    {
        /// <summary>The card image is the whole card (e.g. MTG scans); game frame is hidden.</summary>
        FullImage,
        /// <summary>The card image is artwork placed inside the frame of <see cref="SetDef.FrameTemplate"/>.</summary>
        Framed
    }

    public class SetDef
    {
        public const int CurrentSchemaVersion = 1;

        [JsonProperty("schemaVersion")] public int SchemaVersion = CurrentSchemaVersion;
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        /// <summary>How log messages name it: "Name" (id) — ids are random, the name is what people know.</summary>
        [JsonIgnore] public string Label => string.IsNullOrEmpty(Name) ? $"'{Id}'" : $"\"{Name}\" ({Id})";

        /// <summary>Game or series the set belongs to ("Magic: The Gathering", "Gundam"…): groups sets in the binder. Optional.</summary>
        [JsonProperty("collection")] public string Collection;
        /// <summary>Release date "yyyy-mm-dd" (orders sets inside a collection). Optional.</summary>
        [JsonProperty("released")] public string Released;

        [JsonProperty("renderMode"), JsonConverter(typeof(StringEnumConverter))]
        public RenderMode RenderMode = RenderMode.Framed;

        /// <summary>Vanilla expansion whose CardUISetting (frames, borders, foil) and card back are borrowed.</summary>
        [JsonProperty("frameTemplate"), JsonConverter(typeof(StringEnumConverter))]
        public ECardExpansionType FrameTemplate = ECardExpansionType.Tetramon;

        /// <summary>Optional card back image (path in the set's shared folder, see Resolve).</summary>
        [JsonProperty("cardBack")] public string CardBack;

        /// <summary>Set of real MTG cards (imported from Scryfall): enables Forge deck export (MTG mode).</summary>
        [JsonProperty("mtg")] public SetMtgDef Mtg;

        /// <summary>
        /// The set's rarities, lowest first. Empty = Common, Rare, Epic, Legendary. Cards and pack slot weights name a rarity by its
        /// id; every rarity is a new ERarity value of its own (EPL-style), also those four.
        /// </summary>
        [JsonProperty("rarities")] public List<RarityDef> Rarities = new List<RarityDef>();

        [JsonProperty("priceDefaults")] public PriceDefaults PriceDefaults = new PriceDefaults();

        /// <summary>
        /// Card versions the set has, named like the side-car keys ("Base", "Base_foil", "FullArt_foil", …). Empty = all 12.
        /// Others are never generated (packs, trade customers) and are left out of the binder and Check Price unless owned.
        /// </summary>
        [JsonProperty("variants")] public List<string> Variants = new List<string>();
        /// <summary>Allowed versions by slot offset (border + 6 if foil, like the save index); filled by SetLoader.</summary>
        [JsonIgnore] public bool[] VariantMask = Enumerable.Repeat(true, 12).ToArray();
        /// <summary>Every card has every version (the set's list is all 12 and no card has its own list). Filled by SetLoader.</summary>
        [JsonIgnore] public bool AllVariants = true;

        /// <summary>The versions a card has, by slot offset: its own "variants" when it has one, else the set's.</summary>
        public bool[] MaskOf(int pos) => Cards[pos].VariantMask ?? VariantMask;

        /// <summary>
        /// The card shader (accessory library "shaders" id) each version's picture is drawn with ("Gold_foil" → id), for every
        /// card that doesn't say otherwise. Full-image sets only.
        /// </summary>
        [JsonProperty("versionShaders")] public Dictionary<string, string> VersionShaders;
        /// <summary>Shader ids by slot offset (null = no choice, "" = none); null when the set has none. Filled by SetLoader.</summary>
        [JsonIgnore] public string[] ShaderBySlot;

        /// <summary>
        /// The shader chosen for a card's version: the card's own entry, else the set's. "" = "no shader" was chosen;
        /// null = nothing was chosen (a foil version then gets the stock holo of its border).
        /// </summary>
        public string ShaderOf(int pos, int slot) => Cards[pos].ShaderBySlot?[slot] ?? ShaderBySlot?[slot];

        /// <summary>
        /// The set's own take on the six border slots, keyed by slot name ("Gold"): the border (accessory library "borders" id)
        /// its normal and foil versions are drawn with (the edition keeps the game's name). A slot that isn't listed stays the game's.
        /// Full-image sets only. Odds, prices and on/off stay with "borderOdds", "borderMultipliers" and "variants".
        /// </summary>
        [JsonProperty("borders")] public Dictionary<string, BorderSlotDef> Borders;
        /// <summary>The slots' entries by ECardBorderType (null = the game's). Filled by SetLoader.</summary>
        [JsonIgnore] public BorderSlotDef[] SlotDefs = new BorderSlotDef[6];
        /// <summary>Border ids by slot offset (null = none); null when the set has none. Filled by SetLoader.</summary>
        [JsonIgnore] public string[] BorderBySlot;

        /// <summary>The edition label on the set's full-image cards (each card can change any field of it).</summary>
        [JsonProperty("editionLabel")] public EditionLabelDef EditionLabel;

        /// <summary>The border a card's version is drawn with: the card's own entry, else the set's. "" or null = none.</summary>
        public string BorderOf(int pos, int slot) => Cards[pos].BorderBySlot?[slot] ?? BorderBySlot?[slot];

        public bool Allows(int pos, ECardBorderType border, bool foil) => MaskOf(pos)[(int)border + (foil ? 6 : 0)];
        /// <summary>How many of the 12 versions the card has.</summary>
        public int VersionCount(int pos) => MaskOf(pos).Count(v => v);

        /// <summary>A version's key as set.json names it: "Gold", "Gold_foil".</summary>
        public static string VersionKey(ECardBorderType border, bool foil) => foil ? border + "_foil" : border.ToString();

        [JsonProperty("packs")] public List<PackDef> Packs = new List<PackDef>();
        [JsonProperty("cards")] public List<CardDef> Cards = new List<CardDef>();

        /// <summary>Absolute folder the set was loaded from: its set.json (not serialized). Its files are in the library (Resolve).</summary>
        [JsonIgnore] public string FolderPath;

        /// <summary>Rarities by id, case-insensitive (filled by SetLoader).</summary>
        [JsonIgnore] public readonly Dictionary<string, RarityDef> RarityById = new Dictionary<string, RarityDef>(System.StringComparer.OrdinalIgnoreCase);

        public RarityDef RarityOf(CardDef card) => RarityById.TryGetValue(card.Rarity ?? "", out var r) ? r : null;

        /// <summary>
        /// Marker TCG Studio looks for in this DLL (as text) to know the mod reads set files from TCG Studio's shared library
        /// (StudioPaths); Studio refuses to install sets into an older mod. Logged at load so the literal stays
        /// in the build.
        /// </summary>
        public const string LibraryCapability = "tcgcc-capability:studio-setup";

        /// <summary>The set's files folder (card art, card back, pack and box art): &lt;TCG Studio library&gt;\&lt;set id&gt;.
        /// Null without TCG Studio's library (StudioPaths). Set by SetLoader (not serialized).</summary>
        [JsonIgnore] public string LibraryPath;

        /// <summary>Absolute path of a file the set refers to (relative path from set.json), in its files folder
        /// (LibraryPath). Null for an empty path or a set without one.</summary>
        public string Resolve(string relative)
        {
            if (string.IsNullOrEmpty(relative) || string.IsNullOrEmpty(LibraryPath)) return null;
            return Path.Combine(LibraryPath, relative);
        }
    }

    public class PriceDefaults
    {
        /// <summary>Multiplier per ECardBorderType (Base, FirstEdition, Silver, Gold, EX, FullArt).</summary>
        [JsonProperty("borderMultipliers")] public float[] BorderMultipliers = { 1f, 1.25f, 1.5f, 2f, 3f, 5f };
        [JsonProperty("foilMultiplier")] public float FoilMultiplier = 2.5f;
        [JsonProperty("minimum")] public float Minimum = 0.05f;
    }

    public class CardDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonProperty("description")] public string Description = "";
        [JsonProperty("artist")] public string Artist = "";

        /// <summary>Rarity id from <see cref="SetDef.Rarities"/> (a vanilla rarity name when the set has no list).</summary>
        [JsonProperty("rarity")] public string Rarity = "Common";

        /// <summary>Printed card number (display only).</summary>
        [JsonProperty("number")] public string Number;

        /// <summary>Image path relative to the set folder. FullImage: whole card. Framed: artwork only.</summary>
        [JsonProperty("image")] public string Image;
        /// <summary>Double-faced cards: the back face's picture (relative path like <see cref="Image"/>), shown once transformed.</summary>
        [JsonProperty("backImage")] public string BackImage;

        /// <summary>
        /// The card's own versions (same names as the set's "variants"). Absent = the set's list. Never empty once loaded.
        /// </summary>
        [JsonProperty("variants")] public List<string> Variants;
        /// <summary>Own mask by slot offset (border + 6 if foil); null = follow the set. Filled by SetLoader.</summary>
        [JsonIgnore] public bool[] VariantMask;

        /// <summary>A picture per version ("Gold_foil" → path like <see cref="Image"/>). A version without one shows <see cref="Image"/>.</summary>
        [JsonProperty("versionImages")] public Dictionary<string, string> VersionImages;
        /// <summary>Version pictures by slot offset (null entries = main image); null when the card has none. Filled by SetLoader.</summary>
        [JsonIgnore] public string[] VersionImageBySlot;

        /// <summary>
        /// A moving picture (.tcganim) shown in place of <see cref="Image"/> while the card is near; every version that shows
        /// the main image plays it. Null after loading when the file is missing.
        /// </summary>
        [JsonProperty("animation")] public string Animation;
        /// <summary>A version's own animation ("Gold_foil" → path); "" = that version stays still.</summary>
        [JsonProperty("versionAnimations")] public Dictionary<string, string> VersionAnimations;
        /// <summary>Version animations by slot offset: null = no entry, "" = still. Null when the card has none. Filled by SetLoader.</summary>
        [JsonIgnore] public string[] AnimationBySlot;

        /// <summary>The card's own shader per version ("Gold_foil" → library id); "" = none for that version even when the set has a default.</summary>
        [JsonProperty("versionShaders")] public Dictionary<string, string> VersionShaders;
        /// <summary>Own shader ids by slot offset: null = follow the set, "" = none. Null when the card has no entries. Filled by SetLoader.</summary>
        [JsonIgnore] public string[] ShaderBySlot;

        /// <summary>The card's own border per version ("Gold_foil" → library border id); "" = none for that version even when the set has one.</summary>
        [JsonProperty("versionBorders")] public Dictionary<string, string> VersionBorders;
        /// <summary>Own border ids by slot offset: null = follow the set, "" = none. Null when the card has no entries. Filled by SetLoader.</summary>
        [JsonIgnore] public string[] BorderBySlot;

        /// <summary>The card's own edition label choices; a field it leaves out is the set's.</summary>
        [JsonProperty("editionLabel")] public EditionLabelDef EditionLabel;

        /// <summary>
        /// A picture painted over the card's (path like <see cref="Image"/>): white = shader effects, black = none. Shaders read
        /// it as cardMask(uv); the stock holo foils only show where it is white. Null after loading when the file is missing.
        /// </summary>
        [JsonProperty("shaderMask")] public string ShaderMask;
        /// <summary>
        /// The card's own values for parameters of the shaders it is drawn with, by parameter name (1, 2 or 4 numbers). A
        /// shader without a parameter of that name ignores the entry.
        /// </summary>
        [JsonProperty("shaderParams")] public Dictionary<string, List<float>> ShaderParams;
        /// <summary>Whether the card needs a material of its own (a mask or own values) instead of the shader's shared one.</summary>
        [JsonIgnore] public bool HasShaderData => !string.IsNullOrEmpty(ShaderMask) || (ShaderParams != null && ShaderParams.Count > 0);

        [JsonProperty("price")] public CardPrice Price = new CardPrice();
        [JsonProperty("play")] public PlayDef Play = new PlayDef();

        /// <summary>Real MTG card data for Forge deck export; null for non-MTG cards.</summary>
        [JsonProperty("mtg")] public CardMtgDef Mtg;
    }

    /// <summary>One of a set's own rarities (EPL-style: a real rarity of its own in game, with its own pack weights).</summary>
    public class RarityDef
    {
        /// <summary>Id used by cards and pack slots.</summary>
        [JsonProperty("id")] public string Id;
        /// <summary>Shown on the card, binder, Check Price and graded slabs.</summary>
        [JsonProperty("name")] public string Name;
        /// <summary>Optional colour "#RRGGBB" (TCG Studio, rarity picker).</summary>
        [JsonProperty("color")] public string Color;

        /// <summary>Runtime value on MonsterData.Rarity (set by the loader / Registry; not serialized).</summary>
        [JsonIgnore] public ERarity Value;
        /// <summary>Position in the set's list, lowest first.</summary>
        [JsonIgnore] public int Rank;
        /// <summary>
        /// Vanilla rarity for the few vanilla things that only know those (rarity icon, fame, MTG fallback, odds of
        /// packs without slots): by its place in the list. The n-th of up to four is the n-th vanilla rarity; longer lists are
        /// spread evenly over Common…Legendary.
        /// </summary>
        [JsonIgnore] public ERarity Tier;
    }

    public class SetMtgDef
    {
        /// <summary>Forge/Scryfall edition code, upper case (DOM).</summary>
        [JsonProperty("setCode")] public string SetCode;
    }

    public class CardMtgDef
    {
        /// <summary>Name Forge accepts: front face for double-faced/adventure cards, "A // B" for split cards.</summary>
        [JsonProperty("name")] public string Name;
        [JsonProperty("typeLine")] public string TypeLine = "";
        /// <summary>Front-face mana cost, e.g. {1}{B}.</summary>
        [JsonProperty("manaCost")] public string ManaCost = "";
        /// <summary>W U B R G.</summary>
        [JsonProperty("colors")] public List<string> Colors = new List<string>();
        /// <summary>Scryfall rarity (common, uncommon, rare, mythic, special, bonus); empty on older installs.</summary>
        [JsonProperty("rarity")] public string Rarity = "";
        /// <summary>Mana value; 0 on older installs (the deck builder then derives it from ManaCost).</summary>
        [JsonProperty("cmc")] public float Cmc;
        [JsonProperty("power")] public string Power;
        [JsonProperty("toughness")] public string Toughness;
        /// <summary>Double-faced cards: the back face's name (Forge's card name once transformed / played as the back).</summary>
        [JsonProperty("backName")] public string BackName;
    }

    public class CardPrice
    {
        /// <summary>Market price of the Base, non-foil variant.</summary>
        [JsonProperty("base")] public float Base = 0.25f;
        [JsonProperty("foilMultiplier")] public float? FoilMultiplier;
        [JsonProperty("borderMultipliers")] public float[] BorderMultipliers;
        /// <summary>Exact prices by variant key: "Base", "Gold", "Gold_foil", ...</summary>
        [JsonProperty("overrides")] public Dictionary<string, float> Overrides;
    }

    /// <summary>Container for play-table stats. How these are derived (e.g. from MTG data) is up to the authoring tool.</summary>
    public class PlayDef
    {
        /// <summary>Attack per lane: Fire, Earth, Water, Wind.</summary>
        [JsonProperty("laneAttack")] public int[] LaneAttack = { 1, 1, 1, 1 };

        [JsonProperty("element"), JsonConverter(typeof(StringEnumConverter))]
        public EElementIndex Element = EElementIndex.Fire;

        /// <summary>Card id (same set) this card evolves from; null for a basic card.</summary>
        [JsonProperty("evolvesFrom")] public string EvolvesFrom;

        /// <summary>Optional raw PlayEffectData-shaped object (applied in M5).</summary>
        [JsonProperty("effect")] public Newtonsoft.Json.Linq.JObject Effect;
    }

    public class PackDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonProperty("boxName")] public string BoxName;
        [JsonProperty("cardsPerPack")] public int CardsPerPack = 7;
        /// <summary>License unlocked on a new game (and counts for the tutorial box task in custom-only mode).</summary>
        [JsonProperty("starter")] public bool Starter;
        /// <summary>Also sell a box of 8 packs.</summary>
        [JsonProperty("hasBox")] public bool HasBox = true;

        /// <summary>1024² texture in the vanilla card-pack UV layout (TCG Studio's pack editor shows it). Null = vanilla basic pack art.</summary>
        [JsonProperty("packTexture")] public string PackTexture;
        [JsonProperty("packIcon")] public string PackIcon;
        /// <summary>1024² texture in the vanilla card-box UV layout (TCG Studio's box editor shows it).</summary>
        [JsonProperty("boxTexture")] public string BoxTexture;
        [JsonProperty("boxIcon")] public string BoxIcon;

        /// <summary>Wholesale cost of one pack (vanilla basic pack = 1.5).</summary>
        [JsonProperty("packCost")] public float PackCost = 1.5f;
        /// <summary>Wholesale cost of one box. Null = 8 × pack cost (vanilla behaviour).</summary>
        [JsonProperty("boxCost")] public float? BoxCost;
        /// <summary>Market price range as multiples of cost (vanilla pack 1.5–2).</summary>
        [JsonProperty("marketMin")] public float MarketMin = 1.5f;
        [JsonProperty("marketMax")] public float MarketMax = 2f;

        [JsonProperty("license")] public LicenseDef License = new LicenseDef();

        /// <summary>Rarity weights per slot; their counts add up to the pack size (cardsPerPack follows them). Empty = vanilla-like odds for every card.</summary>
        [JsonProperty("slots")] public List<PackSlot> Slots = new List<PackSlot>();
        /// <summary>Percent chance per card to be foil (vanilla 5).</summary>
        [JsonProperty("foilChance")] public float FoilChance = 5f;
        /// <summary>Percent chance per card for each special border, checked rarest first (vanilla values by default).</summary>
        [JsonProperty("borderOdds")] public Dictionary<string, float> BorderOdds = new Dictionary<string, float>
        {
            ["FullArt"] = 0.25f, ["EX"] = 1f, ["Gold"] = 4f, ["Silver"] = 8f, ["FirstEdition"] = 20f
        };
        [JsonProperty("allowDuplicates")] public bool AllowDuplicates;
        /// <summary>Optional card ids this pack draws from; empty = every card in the set.</summary>
        [JsonProperty("cards")] public List<string> Cards = new List<string>();
    }

    /// <summary>
    /// Restock licenses. Vanilla sells each product in a small and a big delivery box, each with its own license row.
    /// The big rows are optional; when missing they default to level +1 and price ×1.5.
    /// </summary>
    public class LicenseDef
    {
        [JsonProperty("packLevel")] public int PackLevel = 1;
        [JsonProperty("packPrice")] public float PackPrice = 100f;
        [JsonProperty("packBigLevel")] public int? PackBigLevel;
        [JsonProperty("packBigPrice")] public float? PackBigPrice;
        [JsonProperty("boxLevel")] public int BoxLevel = 3;
        [JsonProperty("boxPrice")] public float BoxPrice = 200f;
        [JsonProperty("boxBigLevel")] public int? BoxBigLevel;
        [JsonProperty("boxBigPrice")] public float? BoxBigPrice;
    }

    public class PackSlot
    {
        [JsonProperty("count")] public int Count = 1;
        /// <summary>Relative weight per rarity id (the set's rarities; vanilla names when the set has no list).</summary>
        [JsonProperty("weights")] public Dictionary<string, float> Weights = new Dictionary<string, float>();
    }

    // ---- Accessory library (<setup>\accessories\accessories.json, written by TCG Studio) ----

    /// <summary>Custom accessories (deck boxes, playmats, sleeves, dice, comics, collection books, battle decks). Global (not part of a set).</summary>
    public class AccessoryLibraryDef
    {
        public const int CurrentSchemaVersion = 1;
        [JsonProperty("schemaVersion")] public int SchemaVersion = CurrentSchemaVersion;
        [JsonProperty("accessories")] public List<AccessoryDef> Accessories = new List<AccessoryDef>();
        [JsonProperty("furniture")] public List<FurnitureDef> Furniture = new List<FurnitureDef>();
        [JsonProperty("decorations")] public List<DecorationDef> Decorations = new List<DecorationDef>();
        [JsonProperty("employees")] public List<EmployeeDef> Employees = new List<EmployeeDef>();
        [JsonProperty("shaders")] public List<ShaderDef> Shaders = new List<ShaderDef>();
        [JsonProperty("borders")] public List<BorderDef> Borders = new List<BorderDef>();
        /// <summary>The setup's own values for the stock shaders (stock id → parameter name → values), used instead of theirs.</summary>
        [JsonProperty("stockValues")] public Dictionary<string, Dictionary<string, List<float>>> StockValues;
        [JsonIgnore] public string FolderPath;
    }

    /// <summary>
    /// A card shader written in TCG Studio. The game only reads what Studio compiled (<see cref="Bundle"/>: a shader bundle made
    /// from the template TCGCC/CardShader) and the parameters' values and pictures; the code itself stays Studio's.
    /// </summary>
    public class ShaderDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonIgnore] public string Label => string.IsNullOrEmpty(Name) ? $"'{Id}'" : $"\"{Name}\" ({Id})";
        [JsonProperty("bundle")] public string Bundle;
        /// <summary>Stock shaders: the border whose foil version it is the default of.</summary>
        [JsonProperty("border")] public string Border;
        [JsonProperty("params")] public List<ShaderParamDef> Params = new List<ShaderParamDef>();
        /// <summary>
        /// What the shader draws on: absent = the card's picture; <see cref="SeeThrough"/> = the picture, with the rest of the
        /// card front hidden (see-through parts show what is behind the card); <see cref="Over"/> = on top of the whole card
        /// front, the picture under it staying as it is.
        /// </summary>
        [JsonProperty("draws")] public string Draws;
        public const string SeeThrough = "seeThrough", Over = "over";
        [JsonIgnore] public string FolderPath;
    }

    /// <summary>A set's own take on one border slot (set.json "borders").</summary>
    /// <summary>
    /// set.json "editionLabel" (on a set and on a card): the edition text (1st Edition, Silver, Gold, EX) on full-image cards
    /// (Patches/FullImageGradeLabelPatch). Every field is optional: a card's left-out field is the set's, the set's the default.
    /// </summary>
    public class EditionLabelDef
    {
        /// <summary>Drawn at all (default true).</summary>
        [JsonProperty("show")] public bool? Show;
        /// <summary>Moves it from the game's own spot, in % of the card's width (+ = right; default 0).</summary>
        [JsonProperty("x")] public float? X;
        /// <summary>In % of the card's height (+ = up; default -24.882 = near the bottom, chosen in game 2026-09-24).</summary>
        [JsonProperty("y")] public float? Y;
        /// <summary>Size, 1 = the game's (0.3–4).</summary>
        [JsonProperty("size")] public float? Size;
    }

    public class BorderSlotDef
    {
        /// <summary>Library border of the slot's normal version. Empty = the game's rim.</summary>
        [JsonProperty("look")] public string Look;
        /// <summary>Library border of the slot's foil version. Absent = <see cref="Look"/>; "" = the game's rim.</summary>
        [JsonProperty("foilLook")] public string FoilLook;
    }

    /// <summary>
    /// A card border (accessory library "borders", written by TCG Studio): a stack of layers drawn over a full-image card, back
    /// to front. An image layer is a card-shaped picture (see-through where the card shows); a shader layer draws a card shader
    /// on the image layer under it (the shader's art() is that picture) and can be clipped to its shape.
    /// </summary>
    public class BorderDef
    {
        public const string ImageLayer = "image", ShaderLayer = "shader";
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonIgnore] public string Label => string.IsNullOrEmpty(Name) ? $"'{Id}'" : $"\"{Name}\" ({Id})";
        [JsonProperty("icon")] public string Icon;
        /// <summary>
        /// Where the card's picture goes, set by the user in Studio: x, y, width, height as fractions of the border, from its
        /// top left. Absent = the picture covers the whole card under the border.
        /// </summary>
        [JsonProperty("window")] public float[] Window;
        [JsonProperty("layers")] public List<BorderLayerDef> Layers = new List<BorderLayerDef>();
        [JsonIgnore] public string FolderPath;
        /// <summary>Comes with the mod (files are resources of this DLL, not the setup's).</summary>
        [JsonIgnore] public bool BuiltIn;
    }

    public class BorderLayerDef
    {
        /// <summary><see cref="BorderDef.ImageLayer"/> or <see cref="BorderDef.ShaderLayer"/>.</summary>
        [JsonProperty("kind")] public string Kind;
        /// <summary>Image layer: the picture (assets/… in the workspace store).</summary>
        [JsonProperty("file")] public string File;
        [JsonProperty("opacity")] public float Opacity = 1f;
        /// <summary>Shader layer: the card shader (library or stock id).</summary>
        [JsonProperty("shader")] public string Shader;
        /// <summary>Shader layer: only draw where the image layer under it is.</summary>
        [JsonProperty("clip")] public bool Clip = true;
        /// <summary>Shader layer: own values for the shader's parameters, by name (1, 2 or 4 numbers).</summary>
        [JsonProperty("params")] public Dictionary<string, List<float>> Params;
    }

    /// <summary>
    /// A shader parameter. The n-th parameter that isn't a picture is value slot n (_P[n]); the n-th picture is image slot n
    /// (_Tex&lt;n&gt;): the same rule TCG Studio compiled the code with.
    /// </summary>
    public class ShaderParamDef
    {
        public const string Image = "image";
        [JsonProperty("name")] public string Name;
        [JsonProperty("kind")] public string Kind;
        [JsonProperty("value")] public List<float> Value;
        [JsonProperty("image")] public string ImagePath;
    }

    /// <summary>
    /// Decorations sold in the phone's "Buy Decoration" app. Wall / Floor / Ceiling are surface looks (bought once, switched in the
    /// Decorate screen); Poster and Object are placeable decorations (a model on a wall or on the floor; a poster is a model TCG Studio
    /// builds from an image).
    /// </summary>
    public enum DecorationKind { Wall, Floor, Ceiling, Poster, Object }

    public enum DecorationMount { Wall, Floor }

    /// <summary>The shop tab a placeable decoration is listed on.</summary>
    public enum DecorationTab { Poster, Other }

    public class DecorationDef
    {
        /// <summary>Stable id (side-car keys "deco/&lt;id&gt;"). No spaces, ':', '/' or '|'.</summary>
        [JsonProperty("id")] public string Id;
        [JsonProperty("kind"), JsonConverter(typeof(StringEnumConverter))] public DecorationKind Kind;
        [JsonProperty("name")] public string Name;
        /// <summary>How log messages name it: "Name" (id) — ids are random, the name is what people know.</summary>
        [JsonIgnore] public string Label => string.IsNullOrEmpty(Name) ? $"'{Id}'" : $"\"{Name}\" ({Id})";
        [JsonProperty("price")] public float Price = 500f;
        [JsonProperty("icon")] public string Icon;

        // ---- surfaces (Wall / Floor / Ceiling)
        /// <summary>Surface: tiling colour texture (the game's material tiling). Placeable: the model's texture.</summary>
        [JsonProperty("texture")] public string Texture;
        /// <summary>Surface: optional normal map.</summary>
        [JsonProperty("normalMap")] public string NormalMap;
        /// <summary>Surface: optional metallic (R) / smoothness (A) map, Unity Standard layout. Null = not metallic, smoothness below.</summary>
        [JsonProperty("roughnessMap")] public string RoughnessMap;
        /// <summary>Surface: colour multiplied onto the texture, "#RRGGBB".</summary>
        [JsonProperty("color")] public string Color;
        [JsonProperty("smoothness")] public float Smoothness = 0.2f;

        // ---- placeable (Poster / Object)
        /// <summary>
        /// Baked OBJ written by TCG Studio in the decoration's root space (Unity space, metres). Wall mount: the wall is the z = 0 plane,
        /// the model faces +z. Floor mount: stands on y = 0, centred on x/z.
        /// </summary>
        [JsonProperty("mesh")] public string Mesh;
        /// <summary>Object only (posters always hang on a wall).</summary>
        [JsonProperty("mount"), JsonConverter(typeof(StringEnumConverter))] public DecorationMount Mount = DecorationMount.Floor;
        /// <summary>Shop tab. Null = Poster for posters, Other for objects.</summary>
        [JsonProperty("tab"), JsonConverter(typeof(StringEnumConverter))] public DecorationTab? Tab;

        [JsonIgnore] public string FolderPath;
        /// <summary>Made by the mod, not the library: its model and art come from code (the shop whiteboard).</summary>
        [JsonIgnore] public bool BuiltIn;
        [JsonIgnore] public bool IsSurface => Kind == DecorationKind.Wall || Kind == DecorationKind.Floor || Kind == DecorationKind.Ceiling;
        [JsonIgnore] public DecorationMount EffectiveMount => Kind == DecorationKind.Poster ? DecorationMount.Wall : Mount;
        [JsonIgnore] public DecorationTab EffectiveTab => Tab ?? (Kind == DecorationKind.Poster ? DecorationTab.Poster : DecorationTab.Other);
    }

    /// <summary>A hireable employee made in TCG Studio. Speeds are seconds per action, as the game's WorkerData (lower is faster).</summary>
    public class EmployeeDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonIgnore] public string Label => string.IsNullOrEmpty(Name) ? $"'{Id}'" : $"\"{Name}\" ({Id})";
        [JsonProperty("female")] public bool Female;
        /// <summary>Character preset ("Male3"/"Female0"); -1 = one of the game's worker looks.</summary>
        [JsonProperty("model")] public int Model = -1;
        [JsonProperty("portrait")] public string Portrait;
        [JsonProperty("description")] public string Description;
        [JsonProperty("restockSpeed")] public float RestockSpeed = 2f;
        [JsonProperty("checkoutSpeed")] public float CheckoutSpeed = 2f;
        [JsonProperty("walkSpeed")] public float WalkSpeed;
        [JsonProperty("wage")] public float Wage = 100f;
        [JsonProperty("hireCost")] public float HireCost = 500f;
        [JsonProperty("level")] public int Level = 1;
        [JsonProperty("perks")] public List<string> Perks = new List<string>();
        [JsonProperty("voice")] public Runtime.Customers.CustomerVoice Voice;
        [JsonProperty("lines")] public Dictionary<string, List<string>> Lines;
        [JsonProperty("removed")] public Dictionary<string, List<string>> Removed;
        [JsonProperty("anims")] public Dictionary<string, List<string>> Anims;
        [JsonProperty("animsOff")] public Dictionary<string, List<string>> AnimsOff;
        [JsonIgnore] public string FolderPath;
    }

    /// <summary>What a custom furniture piece does: the vanilla behaviour (component) it is built on.</summary>
    public enum FurnitureType
    {
        Shelf, CardShelf, PlayTable, BulkDonationBox, TrashBin, EmptyBoxStorage, CardStorageShelf,
        AutoPackOpener, AutoCleanser, Workbench, CashCounter, WarehouseShelf, TournamentPrizeShelf
    }

    /// <summary>
    /// A new furniture piece: a copy of a vanilla piece of the same <see cref="Type"/> (its behaviour) with its own look, name, price and,
    /// for shelves, its own spots. Sold in the furniture shop next to the vanilla pieces.
    /// </summary>
    public class FurnitureDef
    {
        /// <summary>Stable id (side-car keys "fur/&lt;id&gt;"). No spaces, ':', '/' or '|'.</summary>
        [JsonProperty("id")] public string Id;
        [JsonProperty("type"), JsonConverter(typeof(StringEnumConverter))] public FurnitureType Type;
        [JsonProperty("name")] public string Name;
        /// <summary>How log messages name it: "Name" (id) — ids are random, the name is what people know.</summary>
        [JsonIgnore] public string Label => string.IsNullOrEmpty(Name) ? $"'{Id}'" : $"\"{Name}\" ({Id})";
        [JsonProperty("description")] public string Description;
        /// <summary>Vanilla EObjectType of the same type used as the starting point (e.g. "ShelfSmall"). Empty = the type's default.</summary>
        [JsonProperty("base")] public string Base;
        /// <summary>Furniture shop price. Null = base piece's price.</summary>
        [JsonProperty("price")] public float? Price;
        /// <summary>Shop level needed to buy it. Null = base piece's level.</summary>
        [JsonProperty("level")] public int? Level;
        /// <summary>Shop attractiveness per placed piece (customers). Null = base piece's value.</summary>
        [JsonProperty("decoBonus")] public float? DecoBonus;
        [JsonProperty("icon")] public string Icon;
        /// <summary>Replacement for the base piece's main texture (same UV layout). Null = base art.</summary>
        [JsonProperty("texture")] public string Texture;
        /// <summary>Colour multiplied onto the piece's materials, "#RRGGBB". Null = none.</summary>
        [JsonProperty("tint")] public string Tint;
        /// <summary>Own model: baked OBJ in the piece's local space (Unity space, like figurine models). Null = base model.</summary>
        [JsonProperty("mesh")] public string Mesh;
        /// <summary>
        /// Painted in TCG Studio's face editor: the base's body renderers get meshes with new UVs into one painted atlas
        /// (<see cref="Runtime.FurniturePaint"/>). Replaces texture/tint. Null = none.
        /// </summary>
        [JsonProperty("paint")] public FurniturePaintDef Paint;
        /// <summary>Shelf spots (item or card spots, depending on the type). Null/empty = the base piece's own spots.</summary>
        [JsonProperty("spots")] public List<FurnitureSpotDef> Spots;
        /// <summary>Placement area: the floor box kept free of other furniture/walls when placing. Null = the base piece's.</summary>
        [JsonProperty("area")] public FurnitureAreaDef Area;
        /// <summary>Positions the game uses (seats, where the cashier/worker stands, customer stand points…) by role. Null = the base's.</summary>
        [JsonProperty("points")] public List<FurniturePointDef> Points;

        /// <summary>Made by the mod, not the library: only ever sold and delivered boxed (the shop whiteboard's box).</summary>
        [JsonIgnore] public bool BuiltIn;
        [JsonIgnore] public EObjectType BaseObject = EObjectType.None;
        [JsonIgnore] public string FolderPath;
    }

    public class FurniturePaintDef
    {
        /// <summary>The painted atlas (every part reads it).</summary>
        [JsonProperty("texture")] public string Texture;
        [JsonProperty("parts")] public List<FurniturePaintPartDef> Parts;
    }

    public class FurniturePaintPartDef
    {
        /// <summary>Body renderer under the piece root: "&lt;sibling index&gt;:&lt;name&gt;/…" ("" = the root itself).</summary>
        [JsonProperty("renderer")] public string Renderer;
        /// <summary>Its mesh with the painting UVs: OBJ in the renderer's mesh space, one "usemtl" group per submesh.</summary>
        [JsonProperty("mesh")] public string Mesh;
    }

    public enum FurnitureSpotKind { Items, Card }

    /// <summary>
    /// A position the game uses on a piece, in its local space (metres, degrees). Points of a role replace the base piece's in order;
    /// resizable roles (lists the game picks from) may have more or fewer, the others keep the base's count. See FurnitureKinds.PointRoles.
    /// </summary>
    public class FurniturePointDef
    {
        [JsonProperty("role")] public string Role;
        [JsonProperty("pos")] public float[] Pos = { 0f, 0f, 0f };
        [JsonProperty("rot")] public float[] Rot = { 0f, 0f, 0f };
        /// <summary>Size against the vanilla piece's (screens, drawer, signs…). Null/0 = unchanged.</summary>
        [JsonProperty("scale")] public float? Scale;
    }

    /// <summary>
    /// Placement area in the piece's local space (metres): centre x/z on the floor and width (x) / depth (z). Height and rotation stay
    /// the base piece's. The game checks this box (m_MoveStateValidArea) against other furniture and walls, and snaps pieces by it.
    /// </summary>
    public class FurnitureAreaDef
    {
        [JsonProperty("pos")] public float[] Pos = { 0f, 0f };
        [JsonProperty("size")] public float[] Size;
    }

    /// <summary>
    /// One place where things go, in the piece's local space (metres, degrees). Item spot: a box of <see cref="Size"/> (width, depth, height)
    /// centred on <see cref="Pos"/>, filled with a grid of <see cref="Grid"/> item units (a pack is 1×1×1: 4×8×1 = 32 packs, like vanilla).
    /// Height 0 = items stand on that plane in one layer (vanilla shop shelves).
    /// Card spot: <see cref="Pos"/>/<see cref="Rot"/> is where the card sits.
    /// </summary>
    public class FurnitureSpotDef
    {
        [JsonProperty("kind"), JsonConverter(typeof(StringEnumConverter))] public FurnitureSpotKind Kind = FurnitureSpotKind.Items;
        [JsonProperty("pos")] public float[] Pos = { 0f, 0f, 0f };
        [JsonProperty("rot")] public float[] Rot = { 0f, 0f, 0f };
        [JsonProperty("size")] public float[] Size;
        [JsonProperty("grid")] public int[] Grid;
        /// <summary>Where customers stand to take from this spot (x, z on the floor). Null = in front of the spot.</summary>
        [JsonProperty("customer")] public float[] Customer;
        /// <summary>Price tag position. Null = kept relative to the spot as on the base piece.</summary>
        [JsonProperty("priceTag")] public float[] PriceTag;
        /// <summary>Item spots: whole boxes can be put here (like warehouse-style shelves).</summary>
        [JsonProperty("boxes")] public bool? Boxes;
    }

    /// <summary>Deck boxes, playmats, card sleeves, dice boxes, comics (Manga items), collection books (binders), battle decks (PreconDeck items), figurines (Toy items),
    /// board games (Boardgame_* items) and card supplies (UP_* items) — those two sold in the Tabletop Geek phone shop — and cleanser
    /// sprays (the Deodorant item; how they spray: <see cref="SprayDef"/>, Hooks/Cleansers).</summary>
    public enum AccessoryKind { Deckbox, Playmat, Sleeve, Dice, Comic, Binder, BattleDeck, Figurine, BoardGame, CardSupply, Cleanser }

    /// <summary>Shop list an accessory is sold from instead of its base item's (EPL mods put a board-game model in the figurine tab).</summary>
    public enum AccessoryShop { Base, Items, Accessories, Figurines, Tabletop }

    public class AccessoryDef
    {
        /// <summary>Stable id (side-car keys "acc/&lt;id&gt;"). No spaces, ':', '/' or '|'.</summary>
        [JsonProperty("id")] public string Id;
        [JsonProperty("kind"), JsonConverter(typeof(StringEnumConverter))] public AccessoryKind Kind;
        [JsonProperty("name")] public string Name;
        /// <summary>How log messages name it: "Name" (id) — ids are random, the name is what people know.</summary>
        [JsonIgnore] public string Label => string.IsNullOrEmpty(Name) ? $"'{Id}'" : $"\"{Name}\" ({Id})";
        /// <summary>Vanilla item of the same kind whose model, box size, shop tab and restock rows are copied (e.g. "DeckBox1", "Manga3"). Empty = the kind's default (<see cref="AccessoryKinds.DefaultBase"/>).</summary>
        [JsonProperty("base")] public string Base;
        /// <summary>Full replacement texture in the base item's texture layout (as in TCG Studio's accessory editor). Null = base item's art.</summary>
        [JsonProperty("texture")] public string Texture;
        [JsonProperty("icon")] public string Icon;
        /// <summary>
        /// Figurines, board games and card supplies: own model as a baked OBJ written by TCG Studio (Unity space: left-handed, Y up, UV
        /// origin bottom-left; one object, triangles), placed in the base item's mesh space so it stands in the base item's shelf slot.
        /// Null = the base item's model.
        /// </summary>
        [JsonProperty("mesh")] public string Mesh;
        /// <summary>Shop list to sell it from. Missing = every list the base item is in (<see cref="AccessoryShop.Base"/>).</summary>
        [JsonProperty("shop"), JsonConverter(typeof(StringEnumConverter))] public AccessoryShop Shop = AccessoryShop.Base;
        /// <summary>Wholesale cost per item. Null = base item's cost.</summary>
        [JsonProperty("cost")] public float? Cost;
        /// <summary>Market price range as multiples of cost. Null = base item's range.</summary>
        [JsonProperty("marketMin")] public float? MarketMin;
        [JsonProperty("marketMax")] public float? MarketMax;
        [JsonProperty("license")] public AccessoryLicenseDef License = new AccessoryLicenseDef();
        /// <summary>Cleanser sprays only: how it sprays. Null = like the vanilla can.</summary>
        [JsonProperty("spray")] public SprayDef Spray;

        [JsonIgnore] public EItemType BaseItem = EItemType.None;
        [JsonIgnore] public string FolderPath;
    }

    /// <summary>How a cleanser spray works, as multiples of the vanilla can; 0 or missing = 1 (mirrors setfmt.AccessorySpray in TCG Studio).</summary>
    public class SprayDef
    {
        /// <summary>Largest multiple accepted (setfmt.MaxSprayFactor).</summary>
        public const float Max = 10f;
        /// <summary>Smell one puff removes (vanilla: 1 by hand, 5 in an auto cleanser; a smelly customer has 10).</summary>
        [JsonProperty("strength")] public float Strength;
        /// <summary>How long a can lasts (vanilla: about 125 puffs by hand, 20 auto cleanser sprays).</summary>
        [JsonProperty("duration")] public float Duration;

        public float StrengthOr1 => Strength > 0f ? Strength : 1f;
        public float DurationOr1 => Duration > 0f ? Duration : 1f;
    }

    /// <summary>
    /// Restock licenses, following the base item's rows: deck boxes have a small and a big delivery box (two rows), every other kind
    /// only a big one (one row, which uses level/price). Missing big values default to level +3 and price ×2 (vanilla deck boxes: 5/100, 8/200).
    /// </summary>
    public class AccessoryLicenseDef
    {
        [JsonProperty("level")] public int Level = 1;
        [JsonProperty("price")] public float Price = 100f;
        [JsonProperty("bigLevel")] public int? BigLevel;
        [JsonProperty("bigPrice")] public float? BigPrice;
    }
}
