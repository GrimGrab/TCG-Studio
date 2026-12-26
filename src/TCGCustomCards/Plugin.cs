using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TCGCustomCards.Core;
using TCGCustomCards.Debug;
using TCGCustomCards.Runtime;

namespace TCGCustomCards
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "tcgcustomcards";
        public const string Name = "TCG Custom Cards";
        public const string Version = BuildInfo.Version; // from TCG Custom Cards\VERSION

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> DumpDiagnostics, CustomerDebug, PreviewHitMoment;
        internal static ConfigEntry<bool> CardAnimations;
        internal static ConfigEntry<bool> HitMoments, ReduceFlashing;
        internal static ConfigEntry<float> HitPriceGood, HitPriceBig, HitPriceJackpot, HitVolume, HitStrength, HitSpeed;
        internal static ConfigEntry<Runtime.HitMoments.MomentKind> HitEffectsGood, HitEffectsBig, HitEffectsJackpot;
        internal static ConfigEntry<float> CustomerCrowdRange;
        internal static ConfigEntry<bool> ShowVanillaCards;
        internal static ConfigEntry<bool> ShowVanillaPacks;
        internal static ConfigEntry<bool> ShowVanillaFurniture;
        internal static ConfigEntry<bool> ShowVanillaEmployees;
        internal static ConfigEntry<bool> EmployeeTalk;
        internal static ConfigEntry<float> EmployeeChattiness;
        internal static ConfigEntry<bool> StinkyCustomers;
        internal static ConfigEntry<bool> Personalities, CustomerNameplates, CustomerInspectOnLook, CustomerLastNameInitialOnly, NameplatesLookedAtOnly, CustomerChatting, CustomerTableBanter, CustomerNicknames, CustomerBrowsing, CustomerTrading, CustomerAnimations, CustomerFriendships;
        internal static ConfigEntry<float> RegularChance, TournamentRegularChance, PromoteChance, PromoteSpend, NameplateDistance;
        internal static ConfigEntry<int> MaxRegulars;
        internal static ConfigEntry<KeyboardShortcut> RegularsListKey, KickOutKey, ProfileKey;
        internal static ConfigEntry<bool> CustomerDialogue, CustomerTraitEffects, CustomerWishlists, CustomerLoyalty,
            CustomerPackRipping, CustomerRivalries, CustomerShoplifting, CustomerImpatience;
        internal static ConfigEntry<bool> CustomerTalkSounds;
        internal static ConfigEntry<int> CustomerMaxVoices, CustomerCrowdReactors;
        internal static ConfigEntry<float> CustomerTalkVolume;
        internal static ConfigEntry<float> CustomerChattiness, CustomerLineSeconds, CustomerLineTextSize, CustomerPackHitPrice, CustomerPatienceSeconds, CustomerPackRipChance;
        internal static ConfigEntry<UI.CustomerPadButton> KickOutPadButton, ProfilePadButton;
        internal static ConfigEntry<bool> ShowVanillaPosters, ShowVanillaDecoObjects, ShowVanillaSurfaces;
        /// <summary>[Content] ShowVanilla&lt;Kind&gt; per accessory kind.</summary>
        internal static readonly System.Collections.Generic.Dictionary<AccessoryKind, ConfigEntry<bool>> ShowVanillaAccessory =
            new System.Collections.Generic.Dictionary<AccessoryKind, ConfigEntry<bool>>();
        internal static ConfigEntry<float> CardBackScale;
        internal static ConfigEntry<bool> MtgModeEnabled;
        internal static ConfigEntry<string> MtgForgeFolder;
        internal static ConfigEntry<bool> MtgPlayInWindow;
        internal static ConfigEntry<bool> MtgBoard3D;
        internal static ConfigEntry<float> MtgHandHeight;
        internal static ConfigEntry<bool> MtgDeckBuilder;
        internal static ConfigEntry<bool> MtgPreloadForge;
        internal static ConfigEntry<Runtime.Mtg.AiDeckStyle> MtgAiDeckStyle;
        internal static ConfigEntry<Runtime.Mtg.AiDeckSets> MtgAiDeckSets;
        internal static ConfigEntry<int> MtgAiDeckSetsMin, MtgAiDeckSetsMax, MtgAiDeckSize, MtgAiSealedBoosters, MtgAiFullPowerShopLevel;
        internal static ConfigEntry<Runtime.Mtg.AiDeckPower> MtgAiDeckPower;
        internal static ConfigEntry<bool> MtgAiPowerFollowsShopLevel, MtgAiKeepDeckOnRematch, MtgAiRevealDeck;
        internal static ConfigEntry<Runtime.Mtg.AiPlayStyle> MtgAiPlayStyle;
        internal static ConfigEntry<bool> MtgCasualBestOf3;
        internal static ConfigEntry<int> MtgYourStartingLife, MtgCustomerStartingLife, MtgYourCommanderLife, MtgCustomerCommanderLife;
        internal static ConfigEntry<int> MtgDraftPodSize, MtgDraftMinPicks;
        internal static ConfigEntry<float> MtgDraftStrengthWeight;
        internal static ConfigEntry<bool> MtgDraftPausesClock;
        internal static ConfigEntry<int> MtgAiDeckColorsMin, MtgAiDeckColorsMax;
        /// <summary>[MTG] AiDeckWeight1Color … AiDeckWeight5Colors: how often each colour count is rolled.</summary>
        internal static readonly ConfigEntry<int>[] MtgAiDeckColorWeights = new ConfigEntry<int>[5];
        internal static ConfigEntry<float> FullImageInset;
        internal static ConfigEntry<bool> FullImageFoilGlow;
        internal static ConfigEntry<bool> CardShaders;
        internal static ConfigEntry<bool> CustomBorders;
        internal static ConfigEntry<bool> HidePrintedBorders;
        internal static ConfigEntry<float> PrintedBorderMax;
        internal static ConfigEntry<string> ShopSignImage, ShopSignCrop;
        internal static ConfigEntry<bool> ShowShopNameOnSign;
        internal static ConfigEntry<bool> ShelfPackInOpening;
        internal static ConfigEntry<string> ShopSignFont, ShopSignTextColor, ShopSignOutlineColor;
        internal static ConfigEntry<float> ShopSignTextSize, ShopSignOutline;
        internal static ConfigEntry<string> PhoneWallpaperImage, PhoneWallpaperCrop, OpenSignImage, OpenSignCrop, ClosedSignImage, ClosedSignCrop;
        internal static ConfigEntry<string> CreditCardImages, CreditCardCrops, LoadingScreenImages, LoadingScreenCrops, MainMenuImage, MainMenuCrop;
        internal static ConfigEntry<bool> CreditCardKeepChip, CreditCardKeepPrint;
        internal static ConfigEntry<Runtime.LoadingCardMode> LoadingScreenCard;
        internal static ConfigEntry<string> LoadingScreenCardImage, LoadingScreenCardCrop;
        internal static ConfigEntry<bool> HoloFoil;
        internal static ConfigEntry<bool> HoloFoilRim;
        internal static ConfigEntry<bool> EnhancedBinder;
        /// <summary>The removed [Binder] Layout setting was Classic (first load of a save without its own layout).</summary>
        internal static bool OldClassicLayout;
        internal static ConfigEntry<KeyboardShortcut> BinderFavouriteKey;
        internal static ConfigEntry<UI.BinderPadButton> BinderPadVersion;
        internal static ConfigEntry<UI.BinderPadButton> BinderPadFavourite;
        internal static string PluginDir;

        /// <summary>
        /// Folder for the mod's diagnostic dumps: &lt;game&gt;\BepInEx\TCGCustomCards (next to LogOutput.log), never the plugin folder,
        /// which holds only the mod's own files.
        /// </summary>
        internal static string DumpDir
        {
            get
            {
                string dir = Path.Combine(BepInEx.Paths.BepInExRootPath, "TCGCustomCards");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            PluginDir = Path.GetDirectoryName(Info.Location);
            Debug.HangWatch.Start();

            var cfgBefore = ConfigMoves.Snapshot(Config); // see ConfigMoves: settings moved to a sub-section keep their value
            EnhancedBinder = Config.Bind("Binder", "EnhancedBinder", true,
                "On = the improved binder (one slot per card with a version switcher, fast sorting). Off = the game's own binder, unchanged.");
            // migration:settings-binder-layout
            // [Binder] Layout was removed: the layout is now per save (binder panel). Its old value is the default for older saves.
            OldClassicLayout = cfgBefore.TryGetValue(("Binder", "Layout"), out var oldLayout) && oldLayout == "Classic";
            BinderFavouriteKey = Config.Bind("Binder", "FavouriteKey", new KeyboardShortcut(UnityEngine.KeyCode.T),
                "In the binder, this key marks the card under the mouse (or held up close) as a favourite, or unmarks it. Favourites " +
                "get a red heart in the binder and their own filter in the binder panel. Only with EnhancedBinder on. The MTG deck " +
                "builder shares the same favourites: this key over a card there (or a click on its heart) marks it too, with EnhancedBinder on or off.");
            BinderPadVersion = Config.Bind("Binder", "ControllerVersionButton", UI.BinderPadButton.RightStickClick,
                "Controller button that switches the card you are aiming at to the next version you own (the mouse wheel does this " +
                "with a mouse). The choices are buttons the game leaves free in the binder. Only with EnhancedBinder on.");
            BinderPadFavourite = Config.Bind("Binder", "ControllerFavouriteButton", UI.BinderPadButton.LeftStickClick,
                "Controller button that marks the card you are aiming at (or holding up close) as a favourite, or unmarks it. The " +
                "choices are buttons the game leaves free in the binder. Only with EnhancedBinder on.");
            DumpDiagnostics = Config.Bind("Debug", "DumpDiagnostics", false,
                "Write runtime game data (list sizes, materials, restock entries) to diagnostics.txt once per session after a save loads.");
            PreviewHitMoment = Config.Bind("Debug", "PreviewHitMoment", false,
                "Play a hit moment on the first card of every pack you open, whatever it is worth and even with HitMoments off: the effects that are switched on, in turn.");
            CustomerDebug = Config.Bind("Debug", "CustomerDebug", false,
                "Customers - Personalities on: a live panel beside a customer you keep on screen (ProfileKey) shows what they are doing inside: game or mod state, where they are heading, till and bag, patience timer, pack ripping, mood, theft, kick.");
            ShowVanillaCards = Config.Bind("Content", "ShowVanillaCards", true,
                "Show the vanilla card sets (binder tabs, set pickers, trade customers). Off = custom sets only (no card trades if you have none). Nothing is deleted; turning it back on restores vanilla.");
            ShowVanillaPacks = Config.Bind("Content", "ShowVanillaPacks", true,
                "Sell vanilla card packs/boxes (restock list, customer demand, worker pack list, play-table prizes). Off = custom packs only (none if you have none). Items you already own stay.");
            foreach (var (kind, key, what, where) in new[]
            {
                (AccessoryKind.Deckbox, "ShowVanillaDeckBoxes", "deck boxes", "restock list, deck box picker, play tables, customer demand"),
                (AccessoryKind.Playmat, "ShowVanillaPlaymats", "playmats", "restock list, playmat picker, play tables, customer demand"),
                (AccessoryKind.Sleeve, "ShowVanillaSleeves", "card sleeves", "restock list, customer demand"),
                (AccessoryKind.Dice, "ShowVanillaDice", "dice boxes", "restock list, customer demand"),
                (AccessoryKind.Comic, "ShowVanillaComics", "comics", "restock list, play tables, customer demand"),
                (AccessoryKind.Binder, "ShowVanillaCollectionBooks", "collection books", "restock list, customer demand"),
                (AccessoryKind.BattleDeck, "ShowVanillaBattleDecks", "battle decks", "booster-pack restock list, customer demand"),
                (AccessoryKind.Figurine, "ShowVanillaFigurines", "figurines", "restock list, customer demand"),
                (AccessoryKind.BoardGame, "ShowVanillaBoardGames", "board games", "Tabletop Geek shop, customer demand"),
                (AccessoryKind.CardSupply, "ShowVanillaCardSupplies", "card supplies", "Tabletop Geek shop: toploaders, holders, pocket pages, albums, tower deck boxes, playmat tubes; customer demand"),
                (AccessoryKind.Cleanser, "ShowVanillaCleansers", "cleanser sprays", "restock list, customer demand"),
            })
            {
                // Cleansers are the only way to clean a smelly customer: the vanilla can stays until you have one of your own.
                string none = kind == AccessoryKind.Cleanser ? "the vanilla can stays while you have none of your own" : "none if you have none";
                var entry = Config.Bind("Content", key, true,
                    $"Sell and use the vanilla {what} ({where}). Off = only your custom {what} from TCG Studio ({none}). " +
                    "Items you already own stay.");
                entry.SettingChanged += (_, __) => VanillaFilter.Apply();
                ShowVanillaAccessory[kind] = entry;
            }
            ShowVanillaFurniture = Config.Bind("Content", "ShowVanillaFurniture", true,
                "Sell the vanilla furniture in the furniture shop. Off = only your custom furniture from TCG Studio (the cash counter, " +
                "workbench, trash bin and empty box storage stay unless you have a custom one of that kind). Placed furniture stays.");
            ShowVanillaEmployees = Config.Bind("Content", "ShowVanillaEmployees", true,
                "List the game's own employees in the hire app. Off = only your employees from TCG Studio; anyone already hired stays.");
            EmployeeTalk = Config.Bind("Customers - Employees", "EmployeeTalk", false,
                "Employees say things while they work, in text and with a voice (TalkSounds), the game's own and yours.");
            EmployeeChattiness = Config.Bind("Customers - Employees", "EmployeeChattiness", 1f, new ConfigDescription(
                "How often employees talk. 1 = normal, 0 = only when something big happens to them.", new AcceptableValueRange<float>(0f, 2f)));
            StinkyCustomers = Config.Bind("Gameplay", "StinkyCustomers", true,
                "New customers can arrive stinky (vanilla). Off = no new stinky customers; ones already stinky stay until they leave " +
                "or you spray them. Applies live.");
            Personalities = Config.Bind("Customers", "Personalities", false,
                "On = customers have names and personalities: walk-ins get a name for their visit, and some come back as regulars " +
                "with the same name and look. Off = vanilla customers. Regulars stay in your save either way. Applies live.");
            RegularChance = Config.Bind("Customers", "RegularChance", 0.3f, new ConfigDescription(
                "Chance that a new customer is one of your regulars (when one of that body type hasn't been " +
                "in today) instead of a walk-in.", new AcceptableValueRange<float>(0f, 1f)));
            TournamentRegularChance = Config.Bind("Customers", "TournamentRegularChance", 0.6f, new ConfigDescription(
                "Chance that a tournament slot a walk-in got goes to one of your regulars instead (some slots go to regulars anyway, by Regular Chance: the two together make about 7 in 10 with the defaults). Stays a walk-in when no regular of that body type is left.",
                new AcceptableValueRange<float>(0f, 1f)));
            MaxRegulars = Config.Bind("Customers", "MaxRegulars", 30, new ConfigDescription(
                "Walk-ins stop becoming regulars once you have this many. Regulars you made in TCG Studio count too.",
                new AcceptableValueRange<int>(0, 200)));
            PromoteSpend = Config.Bind("Customers", "PromoteSpend", 100f, new ConfigDescription(
                "A walk-in who pays at least this much in one visit becomes a regular. 0 = never this way.",
                new AcceptableValueRange<float>(0f, 10000f)));
            PromoteChance = Config.Bind("Customers", "PromoteChance", 0.1f, new ConfigDescription(
                "Chance that any other walk-in who bought something becomes a regular when they leave.",
                new AcceptableValueRange<float>(0f, 1f)));
            CustomerLastNameInitialOnly = Config.Bind("Customers", "LastNameInitialOnly", false,
                "New customers get their last name as an initial (Maya R.) instead of in full (Maya Rossi). Names they already have don't change.");
            CustomerNameplates = Config.Bind("Customers", "Nameplates", true,
                "Show names above nearby customers (regulars in gold). Applies live.");
            NameplatesLookedAtOnly = Config.Bind("Customers", "NameplatesLookedAtOnly", true,
                "Nameplates on: only the customer you're looking at shows their name (off: everyone nearby).");
            NameplateDistance = Config.Bind("Customers", "NameplateDistance", 6f, new ConfigDescription(
                "Names show for customers closer than this (metres).", new AcceptableValueRange<float>(1f, 30f)));
            CustomerInspectOnLook = Config.Bind("Customers", "InspectOnLook", true,
                "Show a panel about the customer you look at: portrait, traits, mood, wishes, table record, pulls and reviews. Off: only when you press ProfileKey.");
            RegularsListKey = Config.Bind("Customers", "RegularsListKey", new KeyboardShortcut(UnityEngine.KeyCode.F6),
                "This key shows or hides the list of your regulars.");
            KickOutKey = Config.Bind("Customers", "KickOutKey", new KeyboardShortcut(UnityEngine.KeyCode.K),
                "Look at a customer and press this key to kick them out (unpaid things go back on their shelves or are dropped where they stand; someone you started scanning pays first). To stop a thief, left click them instead.");
            ProfileKey = Config.Bind("Customers", "ProfileKey", new KeyboardShortcut(UnityEngine.KeyCode.J),
                "The panel about a customer shows while you look at them. Press this key while looking at them to keep it on screen after you look away; press it again to let go.");
            KickOutPadButton = Config.Bind("Customers", "KickOutPadButton", UI.CustomerPadButton.SelectButton,
                "Controller button for KickOutKey (look at a customer: kick them out). Change it if it clashes with something in the game.");
            ProfilePadButton = Config.Bind("Customers", "ProfilePadButton", UI.CustomerPadButton.RightStickClick,
                "Controller button for ProfileKey: keep the panel of the customer you look at on screen, or the regulars list when you look at nobody.");
            CustomerDialogue = Config.Bind("Customers - Behaviour", "Dialogue", true,
                "Customers say things that fit them and what happens (lines from TCG Studio's Customers page).");
            CustomerChattiness = Config.Bind("Customers - Behaviour", "Chattiness", 1f, new ConfigDescription(
                "Dialogue on: how often customers talk. 0 = only important moments, 1 = normal, 3 = a lot.", new AcceptableValueRange<float>(0f, 3f)));
            CustomerLineSeconds = Config.Bind("Customers - Behaviour", "LineSeconds", 4f, new ConfigDescription(
                "Dialogue on: how long a customer's line stays above their head, in seconds. The game's own popups (money, its customer lines) keep their time.", new AcceptableValueRange<float>(1f, 15f)));
            CustomerLineTextSize = Config.Bind("Customers - Behaviour", "LineTextSize", 1.3f, new ConfigDescription(
                "Dialogue on: size of a customer's line above their head. 1 = the game's popup size, 2 = twice as big. The game's own popups keep their size.", new AcceptableValueRange<float>(0.5f, 3f)));
            CustomerTalkSounds = Config.Bind("Customers - Behaviour", "TalkSounds", false,
                "Customers talk Animal Crossing style when they say something (the game's own lines too, with or without Personalities): each person has their own voice, from where they stand, and a line's mood changes how it sounds.");
            CustomerTalkVolume = Config.Bind("Customers - Behaviour", "TalkVolume", 0.5f, new ConfigDescription(
                "How loud the talking sounds are, on top of the game's sound effects volume.", new AcceptableValueRange<float>(0f, 1f)));
            CustomerMaxVoices = Config.Bind("Customers - Behaviour", "MaxVoices", 3, new ConfigDescription(
                "How many customers can be heard talking at once. When that many are talking, someone closer to you replaces the farthest; anyone else's line stays silent (its text still shows).", new AcceptableValueRange<int>(1, 12)));
            CustomerCrowdReactors = Config.Bind("Customers - Behaviour", "HitReactors", 3,
                new ConfigDescription("How many of the closest customers react to someone pulling a hit: half as many again for a big pull, twice as many for a huge one. Friends and rivals in range react as well.", new AcceptableValueRange<int>(0, 12)));
            CustomerCrowdRange = Config.Bind("Customers - Behaviour", "HitReactionRange", 10f,
                new ConfigDescription("How far away, in metres, a customer can be and still react to someone pulling a hit: half as far again for a big pull, twice as far for a huge one.", new AcceptableValueRange<float>(1f, 30f)));
            CustomerTraitEffects = Config.Bind("Customers - Behaviour", "TraitEffects", true,
                "Traits change how customers shop (big spenders bring more money, hagglers buy less at high prices, …).");
            CustomerWishlists = Config.Bind("Customers - Behaviour", "Wishlists", true,
                "Collectors look for a few cards; they ask for them, pay more for them and tip you when they find one on your card shelves.");
            CustomerLoyalty = Config.Bind("Customers - Behaviour", "Loyalty", true,
                "Regulars build up loyalty to your shop, shown as a bar with named tiers. A record of your relationship: it changes how they greet you, not what they do.");
            CustomerPackRipping = Config.Bind("Customers - Behaviour", "PackRipping", true,
                "Customers sometimes open the packs they bought right in the shop and celebrate big pulls (chance: PackRipChance; the Pack ripper trait always does). Their cards stay theirs.");
            CustomerPackRipChance = Config.Bind("Customers - Behaviour", "PackRipChance", 10f, new ConfigDescription(
                "PackRipping on: chance that any customer who bought packs opens them in the shop, in percent. The Pack ripper trait adds 100% (always).", new AcceptableValueRange<float>(0f, 100f)));
            CustomerPackHitPrice = Config.Bind("Customers - Behaviour", "PackHitPrice", 10f, new ConfigDescription(
                "PackRipping on: a pulled card worth at least this much counts as a hit (cheering, the card shown above their head, a little shop XP).", new AcceptableValueRange<float>(0f, 10000f)));
            CustomerRivalries = Config.Bind("Customers - Behaviour", "Rivalries", true,
                "Tetramon games between two named customers (casual tables, Tetramon tournaments) are won by the better player (table skill) instead of a coin flip; Magic tournaments keep using deck strength. Records and rivals are kept, also against you.");
            CustomerImpatience = Config.Bind("Customers - Behaviour", "Impatience", true,
                "Customers who wait too long at the till (in the queue, or at the counter before you scan anything) give up: they put their items back on the shelves they came from and leave. Items that don't fit are left in a box on the floor, cards go back into your collection. Off = nobody leaves because of waiting.");
            CustomerPatienceSeconds = Config.Bind("Customers - Behaviour", "PatienceSeconds", 180f, new ConfigDescription(
                "Impatience on: how long a customer waits at the till (to pay or to trade cards) before giving up, in seconds. Traits change it (Impatient customers give up after a quarter of this).", new AcceptableValueRange<float>(20f, 900f)));
            CustomerNicknames = Config.Bind("Customers - Behaviour", "Nicknames", true,
                "Regulars can earn a nickname for what they do in your shop, rarely, and it can be taken by someone who does it better.");
            CustomerTableBanter = Config.Bind("Customers - Behaviour", "TableBanter", true,
                "Customers playing each other at a table talk now and then, and the other one sometimes answers. Needs Personalities and Dialogue.");
            CustomerChatting = Config.Bind("Customers - Behaviour", "Chatting", true,
                "Customers sometimes walk up to each other and chat for a bit (small talk, gossip about today's pulls, thefts and trades), then go back to shopping. Gossips, Hype and Tire-kickers chat most.");
            CustomerBrowsing = Config.Bind("Customers - Behaviour", "Browsing", true,
                "Tire-kickers wander from shelf to shelf looking at the stock, pick things up and put them back, and stay longer while buying little.");
            CustomerAnimations = Config.Bind("Customers - Behaviour", "Animations", true,
                "Customers play the animations made in TCG Studio (Customers → Animations) at the moments they're set for there (a pull, a trade, a chat line, …).");
            CustomerTrading = Config.Bind("Customers - Behaviour", "Trading", true,
                "Regulars keep a small binder of their best cards and trade with each other while chatting, the cards showing above their heads. Hustlers sometimes rip people off, and their victims hold a grudge.");
            CustomerFriendships = Config.Bind("Customers - Behaviour", "Friendships", true,
                "Customers who chat, trade fairly and play together become friends. Friends seek each other out to chat, wave, cheer each other's pulls, comfort each other's bad luck, and come by together more often. A rip-off ends a friendship.");
            CustomerShoplifting = Config.Bind("Customers - Behaviour", "Shoplifting", true,
                "Some customers (Thief trait) try to walk out without paying. They show in red with a warning; look at them and left click to make them pay. A thief who gets out takes the stock.");
            const string decoSection = "Content - Decorations";
            ShowVanillaPosters = Config.Bind(decoSection, "ShowVanillaPosters", true,
                "Sell the vanilla posters and fan art in the Buy Decoration app (Poster tab). Off = only your custom posters from TCG Studio. " +
                "Posters you own or have placed stay.");
            ShowVanillaDecoObjects = Config.Bind(decoSection, "ShowVanillaDecoObjects", true,
                "Sell the vanilla statues, signs and plants in the Buy Decoration app (Other tab). Off = only your custom decorations from " +
                "TCG Studio. Decorations you own or have placed stay.");
            ShowVanillaSurfaces = Config.Bind(decoSection, "ShowVanillaSurfaces", true,
                "Sell the vanilla wall, floor and ceiling looks in the Buy Decoration app. Off = only your custom looks from TCG Studio " +
                "(the default look stays). Looks you bought stay in the Decorate screen.");
            CardBackScale = Config.Bind("Visuals", "CardBackScale", 1.08f, new ConfigDescription(
                "Size of custom card-back art on 3D cards relative to the vanilla art window (1 = same as the vanilla art, larger also covers the dark border). Applies live to newly shown cards.",
                new AcceptableValueRange<float>(0.9f, 1.25f)));
            CardBackScale.SettingChanged += (_, __) => CardBackMesh.ClearCache();
            FullImageInset = Config.Bind("Visuals", "FullImageInset", 0.9f, new ConfigDescription(
                "Full-image cards: art size of Base/1st Edition/Silver/Gold/EX cards relative to Full Art, so the grade's border rim shows " +
                "around it (1 = no rim). Full Art cards always fill the card. Applies to newly shown cards.",
                new AcceptableValueRange<float>(0.7f, 1f)));
            HidePrintedBorders = Config.Bind("Visuals", "HidePrintedBorders", false,
                "Full-image cards: crop the card scan's own printed border (the black/white/yellow rim of the real card) so the game's " +
                "border frames the card directly; the rest is stretched back to the full card size. Detected per image (borderless " +
                "printings are left alone); image files are not changed. Applies to newly shown cards.");
            PrintedBorderMax = Config.Bind("Visuals", "PrintedBorderMax", 0.1f, new ConfigDescription(
                "Full-image cards with HidePrintedBorders on: the widest printed border that is cropped, as a fraction of the card " +
                "width; anything wider is treated as artwork and left alone. Applies to newly shown cards.",
                new AcceptableValueRange<float>(0f, 0.2f)));
            FullImageFoilGlow = Config.Bind("Visuals", "FullImageFoilGlow", true,
                "Full-image foil cards: draw the game's foil glow over the artwork, like vanilla does over monster art. Applies live.");
            CardShaders = Config.Bind("Visuals", "CardShaders", true,
                "Draw card versions with the shaders given to them in TCG Studio (Shaders page; a set's Set tab and a card's Shader " +
                "tab), and foil cards with the stock holo (Foil). Off = every card is drawn normally. Applies live.");
            CardAnimations = Config.Bind("Visuals", "CardAnimations", true,
                "Play the animations given to cards in TCG Studio (a card's Image menu, or its editor's Look tab per version). Cards far away always show their still picture. Off = still pictures everywhere. Applies live.");
            CustomBorders = Config.Bind("Visuals", "CustomBorders", true,
                "Full-image cards: draw the borders given to a set's border slots in TCG Studio (Borders page; a set's Borders & " +
                "versions page) instead of the game's border rim. Off = the game's rim everywhere. Applies to newly shown cards.");
            ShopSignImage = Config.Bind("Visuals", "ShopSignImage", "",
                "Your own picture for the sign above the shop entrance: a file name in the active setup's Game look folder (TCG Studio's " +
                "Game look page copies the image you choose there) or a full path to a PNG/JPG. Best at about 4:1 (e.g. 4096×1000); " +
                "other shapes are cropped (see ShopSignCrop). Empty = the vanilla sign. Applies live.");
            ShopSignCrop = Config.Bind("Visuals", "ShopSignCrop", "",
                "The part of ShopSignImage shown on the sign: x,y,width,height as fractions of the image (0-1, from its top-left " +
                "corner), set with the crop box in TCG Studio's Game look page. Empty = the largest 4.11:1 area from the middle. Applies live.");
            ShowShopNameOnSign = Config.Bind("Visuals", "ShowShopNameOnSign", true,
                "Show your shop's name on the sign above the entrance. Turn it off when your ShopSignImage already has a name or logo. Applies live.");
            ShelfPackInOpening = Config.Bind("Visuals", "ShelfPackInOpening", true,
                "Pack opening: show the pack with the same picture layout as on the shelf (and in TCG Studio's pack editor), so its " +
                "back and crimps look as they do on the shelf; it still tears open as usual. Needs TCG Studio to have read the game " +
                "files once. Off = the game's own opening pack. Applies the next time you open a pack.");
            HitMoments = Config.Bind("Hit moments", "HitMoments", false,
                "Big pulls get their own reveal when you open a pack: the card stays hidden while the tension builds, then bursts out. Only for show: odds, cards and values stay the same. Click to go straight to the reveal. Applies to the next pack you open.");
            HitPriceGood = Config.Bind("Hit moments", "HitPriceGood", 50f, new ConfigDescription(
                "Cards worth at least this much ($) are a good hit (HitEffectsGood). Applies to the next pack you open.",
                new AcceptableValueRange<float>(0f, 100000f)));
            HitEffectsGood = Config.Bind("Hit moments", "HitEffectsGood",
                Runtime.HitMoments.MomentKind.GoldenBurst | Runtime.HitMoments.MomentKind.Meteor | Runtime.HitMoments.MomentKind.Thunderstrike,
                "Effects that can play for a good hit, picked at random. None = these cards open as usual. Applies to the next pack you open.");
            HitPriceBig = Config.Bind("Hit moments", "HitPriceBig", 150f, new ConfigDescription(
                "Cards worth at least this much ($) are a big hit (HitEffectsBig). Applies to the next pack you open.",
                new AcceptableValueRange<float>(0f, 100000f)));
            HitEffectsBig = Config.Bind("Hit moments", "HitEffectsBig",
                Runtime.HitMoments.MomentKind.Prismatic | Runtime.HitMoments.MomentKind.DeepFreeze | Runtime.HitMoments.MomentKind.Phoenix,
                "Effects that can play for a big hit, picked at random. None = these cards open as usual. Applies to the next pack you open.");
            HitPriceJackpot = Config.Bind("Hit moments", "HitPriceJackpot", 300f, new ConfigDescription(
                "Cards worth at least this much ($) are a jackpot (HitEffectsJackpot). Applies to the next pack you open.",
                new AcceptableValueRange<float>(0f, 100000f)));
            HitEffectsJackpot = Config.Bind("Hit moments", "HitEffectsJackpot",
                Runtime.HitMoments.MomentKind.ShadowReveal | Runtime.HitMoments.MomentKind.Supernova,
                "Effects that can play for a jackpot, picked at random. None = these cards open as usual. Applies to the next pack you open.");
            HitVolume = Config.Bind("Hit moments", "HitVolume", 1f, new ConfigDescription(
                "Loudness of the hit moment sound. 1 = as loud as on TCG Studio's Hit moments page. The game's sound effects slider doesn't lower it, but at 0 it is silent too.",
                new AcceptableValueRange<float>(0f, 1f)));
            ReduceFlashing = Config.Bind("Hit moments", "ReduceFlashing", false,
                "Hit moments without the white flash and the shaking, and with softer light.");
            HitStrength = Config.Bind("Hit moments", "HitStrength", 1f, new ConfigDescription(
                "Size of the light, rings and shake (1 = as designed). TCG Studio's Hit moments page shows the difference.",
                new AcceptableValueRange<float>(0.5f, 1.5f)));
            HitSpeed = Config.Bind("Hit moments", "HitSpeed", 1f, new ConfigDescription(
                "How fast hit moments play (1 = as designed). Applies to the next pack you open.",
                new AcceptableValueRange<float>(0.5f, 2f)));
            const string signText = "Visuals - Shop sign text";
            ShopSignFont = Config.Bind(signText, "ShopSignFont", "",
                "Font of the shop name on the sign: a .ttf/.otf file name in the active setup's Game look folder (TCG Studio's Game look page " +
                "copies the font you choose there) or a full path. Empty = the game's own font. Applies live.");
            ShopSignTextColor = Config.Bind(signText, "ShopSignTextColor", "",
                "Colour of the shop name on the sign as #RRGGBB. Empty = the game's gold. It still dims at night. Applies live.");
            ShopSignTextSize = Config.Bind(signText, "ShopSignTextSize", 1f, new ConfigDescription(
                "Size of the shop name on the sign (1 = the game's size). Long names are still shrunk to fit. Applies live.",
                new AcceptableValueRange<float>(0.5f, 2f)));
            ShopSignOutline = Config.Bind(signText, "ShopSignOutline", 0f, new ConfigDescription(
                "Outline around the letters of the shop name, as a fraction of the font size (0 = none, 0.1 = a bold outline). Applies live.",
                new AcceptableValueRange<float>(0f, 0.3f)));
            ShopSignOutlineColor = Config.Bind(signText, "ShopSignOutlineColor", "#000000",
                "Colour of the shop name's outline (ShopSignOutline) as #RRGGBB. Applies live.");
            ShopSign.Init();
            const string look = "Visuals - Game look";
            PhoneWallpaperImage = Config.Bind(look, "PhoneWallpaperImage", "",
                "Your own wallpaper for the phone's home screen: a file name in the active setup's Game look folder (TCG Studio's Game look page " +
                "copies the image you choose there) or a full path to a PNG/JPG. Best upright at about 10:17; other shapes are cropped " +
                "(see PhoneWallpaperCrop). Empty = the vanilla wallpaper. Applies live.");
            PhoneWallpaperCrop = Config.Bind(look, "PhoneWallpaperCrop", "",
                "The part of PhoneWallpaperImage shown on the phone: x,y,width,height as fractions of the image (0-1, from its top-left " +
                "corner), set with the crop box in TCG Studio's Game look page. Empty = the largest phone-shaped area from the middle. Applies live.");
            OpenSignImage = Config.Bind(look, "OpenSignImage", "",
                "Your own picture for the OPEN side of the open/closed sign at the door, drawn inside the sign's black frame: a file name " +
                "in the active setup's Game look folder (TCG Studio's Game look page copies it there) or a full path to a PNG/JPG. Best at about " +
                "8:5; other shapes are cropped (see OpenSignCrop). Empty = the vanilla side. Applies live.");
            OpenSignCrop = Config.Bind(look, "OpenSignCrop", "",
                "The part of OpenSignImage shown on the sign: x,y,width,height as fractions of the image (0-1, from its top-left corner). " +
                "Empty = the largest 8:5 area from the middle. Applies live.");
            ClosedSignImage = Config.Bind(look, "ClosedSignImage", "",
                "Your own picture for the CLOSED side of the open/closed sign at the door, like OpenSignImage. Empty = the vanilla side. Applies live.");
            ClosedSignCrop = Config.Bind(look, "ClosedSignCrop", "",
                "The part of ClosedSignImage shown on the sign: x,y,width,height as fractions of the image (0-1, from its top-left corner). " +
                "Empty = the largest 8:5 area from the middle. Applies live.");
            CreditCardImages = Config.Bind(look, "CreditCardImages", "",
                "Your own designs for the credit card customers pay with, separated by | : file names in the active setup's Game look " +
                "folder (TCG Studio's Game look page copies the images you choose there) or full paths to PNG/JPG files. Each time a " +
                "customer pays by card they hand over one of them at random (the card at the counter shows the same). Best at about " +
                "1.59:1 (a real card's shape); other shapes are cropped (see CreditCardCrops). Empty = the vanilla card. Applies live.");
            CreditCardCrops = Config.Bind(look, "CreditCardCrops", "",
                "The part of each CreditCardImages design shown on the card, in the same order, separated by | : x,y,width,height as " +
                "fractions of the image (0-1, from its top-left corner). Empty = the largest 1.59:1 area from the middle. Applies live.");
            CreditCardKeepChip = Config.Bind(look, "CreditCardKeepChip", true,
                "Keep the vanilla card's chip on top of the CreditCardImages designs. Applies live.");
            CreditCardKeepPrint = Config.Bind(look, "CreditCardKeepPrint", true,
                "Keep the vanilla card's embossed number, expiry date and name on top of the CreditCardImages designs. Applies live.");
            LoadingScreenImages = Config.Bind(look, "LoadingScreenImages", "",
                "Your own pictures for the loading screen, separated by | : file names in the active setup's Game look folder (TCG Studio's " +
                "Game look page copies the images you choose there) or full paths to PNG/JPG files. Each time the loading screen opens " +
                "it shows one of them at random. Best at 16:9; other shapes are cropped (see LoadingScreenCrops). Empty = the vanilla " +
                "black screen. The game's text and spinning card stay on top. Applies the next time it opens.");
            LoadingScreenCrops = Config.Bind(look, "LoadingScreenCrops", "",
                "The part of each LoadingScreenImages picture that's shown, in the same order, separated by | : x,y,width,height as " +
                "fractions of the image (0-1, from its top-left corner). Empty = the largest 16:9 area from the middle.");
            LoadingScreenCard = Config.Bind(look, "LoadingScreenCard", Runtime.LoadingCardMode.RandomFromMySets,
                "The card spinning on the loading screen: Vanilla = the game's card back, RandomFromMySets = a random card from your " +
                "installed sets (picked each time the screen opens), GlobalCardBack = your setup's card back (TCG Studio's Game look " +
                "page, Card back), Picture = LoadingScreenCardImage, Hidden = no card. Applies the next time it opens.");
            LoadingScreenCardImage = Config.Bind(look, "LoadingScreenCardImage", "",
                "Your own picture for the loading screen's card when LoadingScreenCard is Picture: a file name in the active setup's Game " +
                "look folder (TCG Studio's Game look page copies the image you choose there) or a full path to a PNG/JPG. Best at a card's " +
                "shape (about 5:7); other shapes are cropped (see LoadingScreenCardCrop).");
            LoadingScreenCardCrop = Config.Bind(look, "LoadingScreenCardCrop", "",
                "The part of LoadingScreenCardImage on the card: x,y,width,height as fractions of the image (0-1, from its top-left " +
                "corner). Empty = the largest card-shaped area from the middle.");
            MainMenuImage = Config.Bind(look, "MainMenuImage", "",
                "Your own background for the main menu: a file name in the active setup's Game look folder (TCG Studio's Game look page " +
                "copies the image you choose there) or a full path to a PNG/JPG. Best at 16:9; other shapes are cropped (see " +
                "MainMenuCrop). The logo and buttons stay on top. Empty = the vanilla background. Applies live.");
            MainMenuCrop = Config.Bind(look, "MainMenuCrop", "",
                "The part of MainMenuImage that's shown: x,y,width,height as fractions of the image (0-1, from its top-left corner). " +
                "Empty = the largest 16:9 area from the middle. Applies live.");
            PhoneWallpaper.Init();
            DoorSign.Init();
            CreditCard.Init();
            ScreenPictures.Init();
            LoadingScreenLook.Init();
            BoxLook.Bind(Config);
            HoloFoil = Config.Bind("Foil", "HoloFoil", true,
                "Full-image foil cards: a foil version that has no shader chosen in TCG Studio is drawn with the stock holo of its " +
                "border (a different look per border; TCG Studio lists them on the Shaders page, where a copy can be changed). " +
                "Off = the game's own foil glow. Applies to newly shown cards.");
            HoloFoilRim = Config.Bind("Foil", "HoloFoilRim", true,
                "Full-image foil cards: draw the stock holo on the border rim too, instead of the game's foil (needs HoloFoil). Applies live.");
            MtgModeEnabled = Config.Bind("MTG", "MtgMode", true,
                "Offer Magic: The Gathering (played in Forge against the AI) when you sit at a play table with a deck that contains " +
                "MTG cards. Needs TCG Studio > Setup > Install MTG mode.");
            MtgPreloadForge = Config.Bind("MTG", "PreloadForge", true,
                "On = start Forge in the background a few seconds after a save loads (only when MTG mode is on and installed), so the " +
                "first MTG game, deck check or draft doesn't wait for it. Forge then uses memory for the whole session. Off = start it " +
                "when it's first needed.");
            MtgForgeFolder = Config.Bind("MTG", "ForgeFolder", "",
                "Folder of the Forge install made by TCG Studio. Empty = <game folder>\\TCGForge.");
            MtgPlayInWindow = Config.Bind("MTG", "PlayInForgeWindow", false,
                "Off = play MTG at the table inside the game (customer opponent, win/lose counts like a normal duel). " +
                "On = open Forge's own window with your deck instead (no result comes back to the shop).");
            MtgBoard3D = Config.Bind("MTG", "Board3D", true,
                "On = MTG games show your real cards in 3D on the play table (top-down view). Off = the flat 2D board. Applies to the next game.");
            MtgHandHeight = Config.Bind("MTG", "HandHeight", 0.0756f, new ConfigDescription(
                "3D table: height of your hand's centre on screen (0 = bottom edge, 0.12 = a bit above it; negative = partly below " +
                "the edge, like MTG Arena). Hover a card to see it whole. Applies live.", new AcceptableValueRange<float>(-0.15f, 0.3f)));
            MtgDeckBuilder = Config.Bind("MTG", "MtgDeckBuilder", true,
                "On = the workbench's Edit Deck opens the MTG deck builder (search/filter your MTG cards, free basic lands, 60-card " +
                "decks) and MTG games use its active deck. Off = the vanilla deck builder (MTG games then pad your 50-card deck " +
                "with free lands). Your vanilla decks are kept either way.");
            // MTG AI opponent. Settings that only matter for some choice are hidden in TCG Studio by settings-meta.json
            // (studio/internal/modconfig); the F1 menu shows them all, so their descriptions say when they apply.
            const string aiDeck = "MTG - AI deck", aiOpp = "MTG - AI opponent", aiCol = "MTG - AI deck colours", match = "MTG - Match";
            const string next = " Applies to the next game (not in PlayInForgeWindow mode).";
            MtgAiDeckStyle = Config.Bind(aiDeck, "AiDeckStyle", Runtime.Mtg.AiDeckStyle.Random,
                "How the customer builds their deck. Random = a deck from Forge's deck generator (size, colours and power below). " +
                "Sealed = Forge opens boosters of the customer's sets and builds the best 40-card deck, like a sealed event." + next);
            MtgAiDeckSets = Config.Bind(aiDeck, "AiDeckSets", Runtime.Mtg.AiDeckSets.RandomLicensed,
                "Which sets the customer plays. RandomInstalled = random sets from every installed MTG set. RandomLicensed = random " +
                "sets among those whose packs you've unlocked in the shop (all installed sets until you have one). MatchMyDeck = the " +
                "sets your deck uses." + next);
            MtgAiDeckSetsMin = Config.Bind(aiDeck, "AiDeckSetsMin", 1, new ConfigDescription(
                "Random sets only: fewest sets a customer mixes into their deck." + next,
                new AcceptableValueRange<int>(1, 10)));
            MtgAiDeckSetsMax = Config.Bind(aiDeck, "AiDeckSetsMax", 10, new ConfigDescription(
                "Random sets only: most sets a customer mixes into their deck (set Min and Max equal for a fixed number)." + next, new AcceptableValueRange<int>(1, 10)));
            MtgAiDeckSize = Config.Bind(aiDeck, "AiDeckSize", 60, new ConfigDescription(
                "Random style: cards in the customer's deck (40 = quicker games)." + next,
                new AcceptableValueRange<int>(40, 100)));
            MtgAiSealedBoosters = Config.Bind(aiDeck, "AiSealedBoosters", 6, new ConfigDescription(
                "Sealed style: boosters a customer opens to build their deck (more = more cards to pick from = a stronger deck)." + next, new AcceptableValueRange<int>(3, 12)));
            MtgAiPowerFollowsShopLevel = Config.Bind(aiDeck, "AiDeckPowerFollowsShopLevel", true,
                "On = customers' decks get stronger as your shop levels up: weak at level 0, strong from AiFullPowerShopLevel. " +
                "Off = AiDeckPower decides." + next);
            MtgAiDeckPower = Config.Bind(aiDeck, "AiDeckPower", Runtime.Mtg.AiDeckPower.Normal, new ConfigDescription(
                "With AiDeckPowerFollowsShopLevel off: how strong customers' decks are, by Forge's card ratings. Weak = the best-rated cards are left out. Normal = every " +
                "card. Strong = mostly the best-rated cards (Sealed: more boosters). Random = anything in between, per customer." + next));
            MtgAiFullPowerShopLevel = Config.Bind(aiDeck, "AiFullPowerShopLevel", 35, new ConfigDescription(
                "With AiDeckPowerFollowsShopLevel on: shop level at which customers' decks reach full strength (it rises a little every level before that)." + next, new AcceptableValueRange<int>(1, 100)));
            MtgAiDeckColorsMin = Config.Bind(aiCol, "AiDeckColorsMin", 1, new ConfigDescription(
                "Random style: fewest colours the customer's deck may have. Decks with 3+ colours need mana fixing from the sets, so small or " +
                "old sets may give fewer colours." + next,
                new AcceptableValueRange<int>(1, 5)));
            MtgAiDeckColorsMax = Config.Bind(aiCol, "AiDeckColorsMax", 5, new ConfigDescription(
                "Random style: most colours the customer's deck may have (set Min and Max equal for a fixed count)." + next, new AcceptableValueRange<int>(1, 5)));
            int[] colorWeights = { 15, 45, 25, 10, 5 };
            for (int i = 0; i < 5; i++)
            {
                string what = i == 0 ? "1 colour" : $"{i + 1} colours";
                MtgAiDeckColorWeights[i] = Config.Bind(aiCol, i == 0 ? "AiDeckWeight1Color" : $"AiDeckWeight{i + 1}Colors", colorWeights[i],
                    new ConfigDescription($"Random style: how often a {what} deck is picked, relative to the other weights (0 = never; only " +
                                          "counts between Min and Max are used)." + next,
                        new AcceptableValueRange<int>(0, 100)));
            }
            MtgAiPlayStyle = Config.Bind(aiOpp, "AiPlayStyle", Runtime.Mtg.AiPlayStyle.Default,
                "How the customer plays (Forge's AI profiles). Default = Forge's standard AI. Cautious = holds back, avoids risky " +
                "attacks. Reckless = attacks a lot. Experimental = Forge's newest AI logic. Random = one of them per customer." + next);
            MtgAiKeepDeckOnRematch = Config.Bind(aiOpp, "AiKeepDeckOnRematch", true,
                "On = a rematch against the same customer uses the same deck (learn it and beat it). Off = a new deck every game." + next);
            MtgAiRevealDeck = Config.Bind(aiOpp, "AiRevealDeckAfterMatch", true,
                "On = after the game the customer shows their deck list (click Continue to close it). Off = straight to the result screen.");
            MtgCasualBestOf3 = Config.Bind(match, "CasualBestOf3", false,
                "On = MTG games at a table outside tournaments are a best of 3 (the first to win 2 games wins; Forge lets the loser " +
                "of a game choose to play or draw next). Also switched in the deck picker when you sit down. Tournaments use the " +
                "host's choice. Not in PlayInForgeWindow mode.");
            MtgYourStartingLife = Config.Bind(match, "YourStartingLife", 20, new ConfigDescription(
                "Your life at the start of an MTG game (Magic's normal is 20)." + next, new AcceptableValueRange<int>(1, 100)));
            MtgCustomerStartingLife = Config.Bind(match, "CustomerStartingLife", 20, new ConfigDescription(
                "The customer's life at the start of an MTG game (Magic's normal is 20)." + next, new AcceptableValueRange<int>(1, 100)));
            MtgYourCommanderLife = Config.Bind(match, "YourCommanderLife", 40, new ConfigDescription(
                "Your life at the start of a Commander game (Commander's normal is 40; 20-30 makes 1v1 games faster)." + next, new AcceptableValueRange<int>(1, 100)));
            MtgCustomerCommanderLife = Config.Bind(match, "CustomerCommanderLife", 40, new ConfigDescription(
                "The customer's life at the start of a Commander game (Commander's normal is 40)." + next, new AcceptableValueRange<int>(1, 100)));
            const string draft = "MTG - Draft";
            MtgDraftPodSize = Config.Bind(draft, "PodSize", 8, new ConfigDescription(
                "Magic: Draft tournaments: most players per draft table (pod). Bigger tournaments are split into even pods; your pod " +
                "drafts with you, the others are drafted by Forge.", new AcceptableValueRange<int>(2, 16)));
            MtgDraftMinPicks = Config.Bind(draft, "MinPicksPerPlayer", 23, new ConfigDescription(
                "Magic: Draft tournaments: hosting needs at least this many cards per player (packs per player × the smallest pack " +
                "size of the chosen sets). 23 = enough for a 40-card deck with 17 lands.", new AcceptableValueRange<int>(1, 100)));
            MtgDraftStrengthWeight = Config.Bind(draft, "StrengthWeight", 0.015f, new ConfigDescription(
                "Magic: Draft tournaments: how much a better drafted deck (Forge's card ratings) wins customer-vs-customer matches. " +
                "0 = coin flip; the chance stays between 20% and 80%.", new AcceptableValueRange<float>(0f, 0.1f)));
            MtgDraftPausesClock = Config.Bind(draft, "PausesClock", true,
                "On = the shop's clock stops while you pick cards and build your draft deck.");
            ShowVanillaCards.SettingChanged += (_, __) => VanillaFilter.Apply();
            ShowVanillaPacks.SettingChanged += (_, __) => VanillaFilter.Apply();
            DevTools.Init(Config);
            ConfigMoves.Run(Config, cfgBefore); // after every Bind

            StudioPaths.Load(PluginDir);
            if (StudioPaths.Problem != null) StartCoroutine(UI.ContentMissingNotice.ShowWhenInShop());
            Registry.Build(SetLoader.LoadAll());
            Registry.BuildAccessories(AccessoryLoader.Load(StudioPaths.Setup));
            var furniture = AccessoryLoader.LoadFurniture(StudioPaths.Setup);
            var whiteboardBox = Runtime.Customers.Whiteboard.BoxDef();
            if (whiteboardBox != null) furniture.Add(whiteboardBox);
            Registry.BuildFurniture(furniture);
            var decorations = AccessoryLoader.LoadDecorations(StudioPaths.Setup);
            var whiteboard = Runtime.Customers.Whiteboard.Def();
            if (whiteboard != null) decorations.Add(whiteboard);
            Registry.BuildDecorations(decorations);
            Runtime.Employees.Roster.Init(AccessoryLoader.LoadEmployees(StudioPaths.Setup));
            Runtime.Customers.Cast.Init(StudioPaths.Setup);
            Runtime.Employees.EmployeeLife.Init();
            Runtime.CustomCleansers.Init();
            Runtime.HitMoments.Moments.Init();
            Runtime.Clothes.Wardrobe.Init(StudioPaths.Setup);

            _harmony = new Harmony(Guid);
            Core.Compat.Patch(_harmony, typeof(Plugin).Assembly); // one class at a time: a game change switches off only that feature
            Hooks.TableSession.OnSit = Runtime.Mtg.MtgTableChoice.OnSit;
            Runtime.Mtg.MtgEvents.Register();
            Runtime.Mtg.MtgDraftEvent.Register();

            Log.LogInfo($"{Name} {Version} loaded with {Registry.Sets.Count} custom set(s), {Registry.Accessories.Count} accessor(ies) and {Registry.Furniture.Count} furniture piece(s), {Registry.Decorations.Count} decoration(s)");
            Log.LogInfo("Supports " + Core.SetDef.LibraryCapability + " (content files from the TCG Studio workspace)");
            WatchConfig();
        }

        // ---- Live config: TCG Studio's "Mod settings" edits the .cfg file; reload it so "Applies live" settings change in game.

        private FileSystemWatcher _cfgWatcher;
        private volatile bool _cfgTouched;
        private float _cfgReloadAt = -1f;

        private void WatchConfig()
        {
            try
            {
                string file = Config.ConfigFilePath;
                _cfgWatcher = new FileSystemWatcher(Path.GetDirectoryName(file), Path.GetFileName(file))
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
                };
                FileSystemEventHandler touched = (_, __) => _cfgTouched = true; // watcher thread: only set a flag
                _cfgWatcher.Changed += touched;
                _cfgWatcher.Created += touched;
                _cfgWatcher.Renamed += (_, __) => _cfgTouched = true; // studio writes a temp file and renames it over the cfg
                _cfgWatcher.EnableRaisingEvents = true;
            }
            catch (System.Exception e)
            {
                Log.LogWarning($"Config file watcher unavailable ({e.Message}); settings changed outside the game apply on restart");
            }
        }

        private void Update()
        {
            Debug.HangWatch.Frame();
            Debug.SpikeWatch.Frame();
            Runtime.Mtg.MtgSession.PreloadTick();
            if (_cfgTouched)
            {
                // Debounce: editors may write several times in a row.
                _cfgTouched = false;
                _cfgReloadAt = UnityEngine.Time.unscaledTime + 0.4f;
            }
            if (_cfgReloadAt >= 0f && UnityEngine.Time.unscaledTime >= _cfgReloadAt)
            {
                _cfgReloadAt = -1f;
                try
                {
                    // Entries whose value changed raise SettingChanged (same handlers as the F1 menu); unchanged ones don't,
                    // so our own saves (after an F1 edit) are a harmless no-op.
                    Config.Reload();
                }
                catch (System.Exception e)
                {
                    Log.LogWarning($"Config reload failed: {e.Message}");
                }
            }
        }

        private void OnDestroy() => _cfgWatcher?.Dispose();

        private void OnApplicationFocus(bool focused) => Debug.HangWatch.Focus(focused);
    }
}
