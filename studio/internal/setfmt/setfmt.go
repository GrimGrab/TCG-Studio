// Package setfmt mirrors the mod's set.json contract (TCG Custom Cards/src/TCGCustomCards/Core/Defs.cs)
// and its validation (Core/SetLoader.cs). Keep both sides in step.
package setfmt

import (
	"encoding/json"
	"fmt"
	"os"
	"path/filepath"
	"sort"
	"strings"

	"tcgstudio/internal/cardanim"
)

const CurrentSchemaVersion = 1

var Rarities = []string{"Common", "Rare", "Epic", "Legendary", "SuperLegend"}
var Borders = []string{"Base", "FirstEdition", "Silver", "Gold", "EX", "FullArt"}
var Elements = []string{"Fire", "Earth", "Water", "Wind"}
var FrameTemplates = []string{"Tetramon", "Destiny", "Ghost", "Megabot", "FantasyRPG", "CatJob", "Ascension"}

type Set struct {
	SchemaVersion int    `json:"schemaVersion"`
	ID            string `json:"id"`
	Name          string `json:"name"`
	// Collection: the game or series the set belongs to ("Magic: The Gathering", "Gundam"…); the mod's binder groups sets
	// by it. Released: "yyyy-mm-dd", orders sets inside a collection. Both optional (mirror of the mod's SetDef).
	Collection    string        `json:"collection,omitempty"`
	Released      string        `json:"released,omitempty"`
	RenderMode    string        `json:"renderMode"`    // FullImage | Framed
	FrameTemplate string        `json:"frameTemplate"` // vanilla expansion name
	CardBack      string        `json:"cardBack,omitempty"`
	Mtg           *SetMtg       `json:"mtg,omitempty"`      // real MTG set: lets the mod export decks to Forge
	Rarities      []Rarity      `json:"rarities,omitempty"` // the set's own rarities, lowest first; empty = vanilla ones
	PriceDefaults PriceDefaults `json:"priceDefaults"`
	// Variants: the card versions the set has ("Base", "Base_foil", "FullArt_foil", …); empty = all 12. Mirrors the mod's
	// SetDef.Variants: others are never generated and are left out of the binder and Check Price unless owned.
	Variants []string `json:"variants,omitempty"`
	// VersionShaders: the card shader (library id) each version's picture is drawn with ("Gold_foil" → id), for every card
	// that doesn't say otherwise. Full-image sets only. Mirrors the mod's SetDef.VersionShaders.
	VersionShaders map[string]string `json:"versionShaders,omitempty"`
	// Borders: the set's own take on the six border slots, by slot name ("Gold"): the library borders its normal and foil
	// versions are drawn with. Full-image sets only. Mirrors the mod's SetDef.Borders.
	Borders map[string]BorderSlot `json:"borders,omitempty"`
	// EditionLabel: the edition label (1st Edition, Silver, Gold, EX) on the set's full-image cards. Mirrors the mod's
	// SetDef.EditionLabel.
	EditionLabel *EditionLabel `json:"editionLabel,omitempty"`
	Packs   []Pack                `json:"packs"`
	Cards   []Card                `json:"cards"`
}

type PriceDefaults struct {
	BorderMultipliers []float64 `json:"borderMultipliers"`
	FoilMultiplier    float64   `json:"foilMultiplier"`
	Minimum           float64   `json:"minimum"`
}

type Card struct {
	ID          string `json:"id"`
	Name        string `json:"name"`
	Description string `json:"description"`
	Artist      string `json:"artist"`
	Rarity      string `json:"rarity"` // id from Set.Rarities (vanilla name when the set has none)
	Number      string `json:"number,omitempty"`
	Image       string `json:"image"`
	BackImage   string `json:"backImage,omitempty"` // double-faced cards: the back face's picture (mod shows it once transformed)
	// Variants: the card's own versions (same names as Set.Variants); empty = the set's list. Mirrors the mod's CardDef.Variants.
	Variants []string `json:"variants,omitempty"`
	// VersionImages: a picture per version ("Gold_foil" → relative path); a version without one shows Image.
	VersionImages map[string]string `json:"versionImages,omitempty"`
	// Animation: a moving picture (.tcganim, internal/cardanim) shown in place of Image while the card is near; the still
	// picture shows from afar. Every version that shows Image plays it. Mirrors the mod's CardDef.Animation.
	Animation string `json:"animation,omitempty"`
	// VersionAnimations: a version's own animation ("Gold_foil" → relative path); "" = that version stays still. A version
	// without an entry: none when it has its own picture, a foil then follows its non-foil version, then Animation.
	VersionAnimations map[string]string `json:"versionAnimations,omitempty"`
	// VersionShaders: the card's own shader per version; "" = none for that version even when the set has a default.
	VersionShaders map[string]string `json:"versionShaders,omitempty"`
	// VersionBorders: the card's own border per version (library border id); "" = none for that version even when the
	// set's slot has one. Mirrors the mod's CardDef.VersionBorders.
	VersionBorders map[string]string `json:"versionBorders,omitempty"`
	// EditionLabel: the card's own edition label choices; each field it leaves out is the set's.
	EditionLabel *EditionLabel `json:"editionLabel,omitempty"`
	// ShaderMask: a picture painted over the card's (white = shader effects, black = none), which shaders read as
	// cardMask(uv); the stock holo foils show only where it is white. Mirrors the mod's CardDef.ShaderMask.
	ShaderMask string `json:"shaderMask,omitempty"`
	// ShaderParams: this card's own values for parameters of the shaders it is drawn with, by parameter name (1, 2 or 4
	// numbers, like the parameter's kind). A shader without a parameter of that name ignores the entry.
	ShaderParams map[string][]float64 `json:"shaderParams,omitempty"`
	Price        CardPrice            `json:"price"`
	Play         Play                 `json:"play"`
	Mtg          *CardMtg             `json:"mtg,omitempty"`
}

// SetMtg marks a set as real Magic: The Gathering cards.
type SetMtg struct {
	SetCode string `json:"setCode"` // Forge/Scryfall edition code, upper case (DOM)
}

// CardMtg is what the mod needs to export a card to a Forge deck (MTG mode).
type CardMtg struct {
	Name     string   `json:"name"`               // name Forge knows: front face for DFC/adventure, "A // B" for split cards
	TypeLine string   `json:"typeLine,omitempty"` // full Scryfall type line
	ManaCost string   `json:"manaCost,omitempty"` // front face, e.g. {1}{B}
	Colors   []string `json:"colors,omitempty"`   // W U B R G
	// Deck builder filters (mod's MTG deck builder)
	Rarity    string  `json:"rarity,omitempty"`    // Scryfall rarity: common, uncommon, rare, mythic (special, bonus)
	CMC       float64 `json:"cmc,omitempty"`       // mana value
	Power     string  `json:"power,omitempty"`     // creatures only; may be "*"
	Toughness string  `json:"toughness,omitempty"` // creatures only
	BackName  string  `json:"backName,omitempty"`  // double-faced cards: the back face's name (Forge's name once transformed)
}

type CardPrice struct {
	Base              float64            `json:"base"`
	FoilMultiplier    *float64           `json:"foilMultiplier,omitempty"`
	BorderMultipliers []float64          `json:"borderMultipliers,omitempty"`
	Overrides         map[string]float64 `json:"overrides,omitempty"`
}

type Play struct {
	LaneAttack  []int           `json:"laneAttack"`
	Element     string          `json:"element"`
	EvolvesFrom string          `json:"evolvesFrom,omitempty"`
	Effect      json.RawMessage `json:"effect,omitempty"`
}

type Pack struct {
	ID              string             `json:"id"`
	Name            string             `json:"name"`
	BoxName         string             `json:"boxName,omitempty"`
	CardsPerPack    int                `json:"cardsPerPack"`
	Starter         bool               `json:"starter"`
	HasBox          bool               `json:"hasBox"`
	PackTexture     string             `json:"packTexture,omitempty"`
	PackIcon        string             `json:"packIcon,omitempty"`
	BoxTexture      string             `json:"boxTexture,omitempty"`
	BoxIcon         string             `json:"boxIcon,omitempty"`
	PackCost        float64            `json:"packCost"`
	BoxCost         *float64           `json:"boxCost,omitempty"`
	MarketMin       float64            `json:"marketMin"`
	MarketMax       float64            `json:"marketMax"`
	License         License            `json:"license"`
	Slots           []Slot             `json:"slots"`
	FoilChance      float64            `json:"foilChance"`
	BorderOdds      map[string]float64 `json:"borderOdds"`
	AllowDuplicates bool               `json:"allowDuplicates"`
	Cards           []string           `json:"cards"`
}

// License mirrors LicenseDef: small/big delivery rows for the pack and the box. Big rows are optional
// (the mod defaults them to level +1, price ×1.5).
type License struct {
	PackLevel    int      `json:"packLevel"`
	PackPrice    float64  `json:"packPrice"`
	PackBigLevel *int     `json:"packBigLevel,omitempty"`
	PackBigPrice *float64 `json:"packBigPrice,omitempty"`
	BoxLevel     int      `json:"boxLevel"`
	BoxPrice     float64  `json:"boxPrice"`
	BoxBigLevel  *int     `json:"boxBigLevel,omitempty"`
	BoxBigPrice  *float64 `json:"boxBigPrice,omitempty"`
}

type Slot struct {
	Count   int                `json:"count"`
	Weights map[string]float64 `json:"weights"`
}

// NewSet returns a set with the mod's defaults.
func NewSet(id, name string) *Set {
	return &Set{
		SchemaVersion: CurrentSchemaVersion, ID: id, Name: name,
		RenderMode: "Framed", FrameTemplate: "Tetramon",
		PriceDefaults: DefaultPriceDefaults(), Packs: []Pack{}, Cards: []Card{},
	}
}

func DefaultPriceDefaults() PriceDefaults {
	return PriceDefaults{BorderMultipliers: []float64{1, 1.25, 1.5, 2, 3, 5}, FoilMultiplier: 2.5, Minimum: 0.05}
}

func DefaultPlay() Play { return Play{LaneAttack: []int{1, 1, 1, 1}, Element: "Fire"} }

// NewPack returns a pack with the mod's defaults (vanilla-like odds when Slots is empty).
// MaxCardsPerPack mirrors the mod's PackSizePatches.MaxCards (the opening's final reveal fits 3 rows of 8).
const MaxCardsPerPack = 24

func NewPack(id, name string) Pack {
	return Pack{
		ID: id, Name: name, CardsPerPack: 7, HasBox: true, PackCost: 1.5, MarketMin: 1.5, MarketMax: 2,
		License: License{PackLevel: 1, PackPrice: 100, BoxLevel: 3, BoxPrice: 200},
		Slots:   []Slot{}, FoilChance: 5,
		BorderOdds: map[string]float64{"FullArt": 0.25, "EX": 1, "Gold": 4, "Silver": 8, "FirstEdition": 20},
		Cards:      []string{},
	}
}

func Load(path string) (*Set, error) {
	b, err := os.ReadFile(path)
	if err != nil {
		return nil, err
	}
	b = []byte(strings.TrimPrefix(string(b), "\uFEFF"))
	var s Set
	if err := json.Unmarshal(b, &s); err != nil {
		return nil, fmt.Errorf("%s: %w", path, err)
	}
	s.normalize()
	return &s, nil
}

func (s *Set) Save(path string) error {
	b, err := s.Marshal()
	if err != nil {
		return err
	}
	tmp := path + ".tmp"
	if err := os.WriteFile(tmp, b, 0o644); err != nil {
		return err
	}
	return os.Rename(tmp, path)
}

// Marshal returns the set.json bytes Save writes (after filling defaults).
func (s *Set) Marshal() ([]byte, error) {
	s.normalize()
	return json.MarshalIndent(s, "", "  ")
}

// normalize fills defaults the mod would apply, so the editor always sees complete data.
func (s *Set) normalize() {
	if s.SchemaVersion == 0 {
		s.SchemaVersion = CurrentSchemaVersion
	}
	if s.RenderMode == "" {
		s.RenderMode = "Framed"
	}
	if s.FrameTemplate == "" {
		s.FrameTemplate = "Tetramon"
	}
	if len(s.PriceDefaults.BorderMultipliers) != 6 {
		s.PriceDefaults = DefaultPriceDefaults()
	}
	if s.Cards == nil {
		s.Cards = []Card{}
	}
	if s.Packs == nil {
		s.Packs = []Pack{}
	}
	for i := range s.Rarities {
		r := &s.Rarities[i]
		if r.Name == "" {
			r.Name = r.ID
		}
	}
	for i := range s.Cards {
		c := &s.Cards[i]
		if c.Rarity == "" {
			c.Rarity = s.RarityList()[0].ID
		}
		if len(c.Play.LaneAttack) != 4 {
			c.Play.LaneAttack = []int{1, 1, 1, 1}
		}
		if c.Play.Element == "" {
			c.Play.Element = "Fire"
		}
	}
	for i := range s.Packs {
		p := &s.Packs[i]
		if p.CardsPerPack == 0 {
			p.CardsPerPack = 7
		}
		// Slots decide the pack's size: cardsPerPack is their total (it only matters on its own for packs without slots).
		if n := SlotTotal(p.Slots); n > 0 {
			p.CardsPerPack = n
		}
		if p.Slots == nil {
			p.Slots = []Slot{}
		}
		if p.Cards == nil {
			p.Cards = []string{}
		}
		if p.BorderOdds == nil {
			p.BorderOdds = NewPack("", "").BorderOdds
		}
	}
}

// Issue is a validation finding. Errors make the mod reject the set; warnings are logged by the mod.
type Issue struct {
	Level   string `json:"level"` // error | warning
	Where   string `json:"where"`
	Message string `json:"message"`
}

// SafeID reports an id usable in deck text, side-car keys and as a folder name (mirror of SetLoader.IsSafeId).
func SafeID(id string) bool {
	return id != "" && id != "." && id != ".." && !strings.ContainsAny(id, " \t:/\\|")
}

func contains(list []string, v string) bool {
	for _, x := range list {
		if x == v {
			return true
		}
	}
	return false
}

// Validate mirrors SetLoader.Validate. folders are where image paths are looked up, in order (Studio passes the set's
// shared folder); none or only "" skips the file checks.
func (s *Set) Validate(folders ...string) []Issue {
	var out []Issue
	add := func(level, where, format string, args ...any) {
		out = append(out, Issue{Level: level, Where: where, Message: fmt.Sprintf(format, args...)})
	}
	for _, v := range s.Variants {
		if !IsVariant(v) {
			add("error", "set", "unknown card version %q (Base, FirstEdition, Silver, Gold, EX, FullArt, each optionally + _foil)", v)
		}
	}
	for _, k := range sortedKeys(s.VersionShaders) {
		if !IsVariant(k) {
			add("error", "set", "versionShaders: unknown version %q (Base, FirstEdition, Silver, Gold, EX, FullArt, each optionally + _foil)", k)
		}
	}
	for _, k := range sortedSlotKeys(s.Borders) {
		if !isBorder(k) {
			add("error", "set", "borders: unknown border %q (Base, FirstEdition, Silver, Gold, EX, FullArt)", k)
		}
	}
	if msg := s.EditionLabel.problem(); msg != "" {
		add("error", "set", "editionLabel: %s", msg)
	}
	// find is the file in the first folder that has it; checked = there was a folder to look in.
	find := func(rel string) (file string, checked bool) {
		for _, folder := range folders {
			if folder == "" {
				continue
			}
			checked = true
			file = filepath.Join(folder, rel)
			if _, err := os.Stat(file); err == nil {
				return file, true
			}
		}
		return "", checked
	}
	fileMissing := func(rel string) bool {
		file, checked := find(rel)
		return rel != "" && checked && file == ""
	}
	// animationProblem says why an animation won't play ("" = it does, or there is none).
	animationProblem := func(rel string) string {
		if rel == "" {
			return ""
		}
		file, checked := find(rel)
		if !checked {
			return ""
		}
		if file == "" {
			return fmt.Sprintf("not found %q", rel)
		}
		if err := cardanim.Check(file); err != nil {
			return fmt.Sprintf("%q can't be played, %v", rel, err)
		}
		return ""
	}

	if s.SchemaVersion > CurrentSchemaVersion {
		add("error", "set", "schemaVersion %d is newer than supported (%d)", s.SchemaVersion, CurrentSchemaVersion)
	}
	if !SafeID(s.ID) {
		add("error", "set", "set id %q is missing or contains spaces, ':', '/', '|'", s.ID)
	}
	if s.RenderMode != "FullImage" && s.RenderMode != "Framed" {
		add("error", "set", "renderMode must be FullImage or Framed")
	}
	if !contains(FrameTemplates, s.FrameTemplate) {
		add("error", "set", "frameTemplate %q is not a usable vanilla expansion", s.FrameTemplate)
	}
	if len(s.PriceDefaults.BorderMultipliers) != 6 {
		add("error", "set", "priceDefaults.borderMultipliers must have 6 entries")
	}
	if len(s.Cards) == 0 {
		add("error", "set", "no cards")
	}

	rarityIDs := map[string]bool{}
	for i, r := range s.Rarities {
		w := "rarity " + r.ID
		if r.ID == "" {
			add("error", "set", "rarity #%d: missing id", i+1)
			continue
		}
		if !SafeID(r.ID) {
			add("error", w, "id may not contain spaces, ':', '/', '|'")
		}
		if rarityIDs[r.ID] {
			add("error", w, "duplicate id")
		}
		rarityIDs[r.ID] = true
	}
	knownRarity := func(id string) bool {
		if s.OwnRarities() {
			return rarityIDs[id]
		}
		return contains(Rarities, id)
	}

	ids := map[string]bool{}
	for _, c := range s.Cards {
		w := "card " + c.ID
		if c.ID == "" {
			add("error", "card", "card with missing id")
			continue
		}
		if ids[c.ID] {
			add("error", w, "duplicate id")
		}
		ids[c.ID] = true
		if !SafeID(c.ID) {
			add("error", w, "id may not contain spaces, ':', '/', '|'")
		}
		if !knownRarity(c.Rarity) {
			add("error", w, "unknown rarity %q", c.Rarity)
		} else if c.Rarity == "SuperLegend" && !s.OwnRarities() {
			add("warning", w, "SuperLegend has no rarity icon in the game (shows as Common) — use Legendary")
		}
		if c.Price.BorderMultipliers != nil && len(c.Price.BorderMultipliers) != 6 {
			add("error", w, "price.borderMultipliers must have 6 entries")
		}
		if len(c.Play.LaneAttack) != 4 {
			add("error", w, "play.laneAttack must have 4 entries")
		}
		if !contains(Elements, c.Play.Element) {
			add("warning", w, "element %q is not Fire/Earth/Water/Wind", c.Play.Element)
		}
		if c.Image == "" {
			add("warning", w, "no image")
		} else if fileMissing(c.Image) {
			add("warning", w, "image not found %q", c.Image)
		}
		if c.BackImage != "" && fileMissing(c.BackImage) {
			add("warning", w, "back image not found %q", c.BackImage)
		}
		for _, v := range c.Variants {
			if !IsVariant(v) {
				add("error", w, "variants: unknown version %q (Base, FirstEdition, Silver, Gold, EX, FullArt, each optionally + _foil)", v)
			}
		}
		for _, k := range sortedKeys(c.VersionImages) {
			if !IsVariant(k) {
				add("error", w, "versionImages: unknown version %q (Base, FirstEdition, Silver, Gold, EX, FullArt, each optionally + _foil)", k)
			} else if rel := c.VersionImages[k]; rel != "" && fileMissing(rel) {
				add("warning", w, "%s image not found %q (main image shown)", k, rel)
			}
		}
		if msg := animationProblem(c.Animation); msg != "" {
			add("warning", w, "animation %s: choose it again (the still picture is shown)", msg)
		}
		for _, k := range sortedKeys(c.VersionAnimations) {
			if !IsVariant(k) {
				add("error", w, "versionAnimations: unknown version %q (Base, FirstEdition, Silver, Gold, EX, FullArt, each optionally + _foil)", k)
			} else if msg := animationProblem(c.VersionAnimations[k]); msg != "" {
				add("warning", w, "%s animation %s: choose it again (the still picture is shown)", k, msg)
			}
		}
		for _, k := range sortedKeys(c.VersionShaders) {
			if !IsVariant(k) {
				add("error", w, "versionShaders: unknown version %q (Base, FirstEdition, Silver, Gold, EX, FullArt, each optionally + _foil)", k)
			}
		}
		for _, k := range sortedKeys(c.VersionBorders) {
			if !IsVariant(k) {
				add("error", w, "versionBorders: unknown version %q (Base, FirstEdition, Silver, Gold, EX, FullArt, each optionally + _foil)", k)
			}
		}
		if msg := c.EditionLabel.problem(); msg != "" {
			add("error", w, "editionLabel: %s", msg)
		}
		if fileMissing(c.ShaderMask) {
			add("warning", w, "shader mask not found %q (effects show everywhere)", c.ShaderMask)
		}
		for name, v := range c.ShaderParams {
			if n := len(v); n != 1 && n != 2 && n != 4 {
				add("error", w, "shaderParams: %q needs 1, 2 or 4 numbers", name)
			}
		}
	}
	for _, c := range s.Cards {
		if c.Play.EvolvesFrom != "" && !ids[c.Play.EvolvesFrom] {
			add("error", "card "+c.ID, "evolvesFrom %q not found in set", c.Play.EvolvesFrom)
		}
	}

	packIDs := map[string]bool{}
	for _, p := range s.Packs {
		w := "pack " + p.ID
		if !SafeID(p.ID) {
			add("error", w, "pack id missing or contains spaces, ':', '/', '|'")
		}
		if packIDs[p.ID] {
			add("error", w, "duplicate id")
		}
		packIDs[p.ID] = true
		size := p.CardsPerPack
		if n := SlotTotal(p.Slots); n > 0 {
			size = n // slots decide the pack's size
		}
		if size < 1 || size > MaxCardsPerPack {
			add("error", w, "a pack must have 1–%d cards (slots add up to %d)", MaxCardsPerPack, size)
		}
		for _, sl := range p.Slots {
			for r := range sl.Weights {
				if !knownRarity(r) {
					add("error", w, "unknown rarity %q in slot weights", r)
				}
			}
		}
		for b := range p.BorderOdds {
			if !contains(Borders, b) {
				add("error", w, "unknown border %q in borderOdds", b)
			}
		}
		for _, id := range p.Cards {
			if !ids[id] {
				add("error", w, "card %q not in set", id)
			}
		}
		for _, img := range []string{p.PackTexture, p.PackIcon, p.BoxTexture, p.BoxIcon} {
			if fileMissing(img) {
				add("warning", w, "image not found %q (vanilla art used)", img)
			}
		}
	}
	return out
}

// SlotTotal is the number of cards a pack's slots give (0 = no slots).
func SlotTotal(slots []Slot) int {
	n := 0
	for _, s := range slots {
		n += s.Count
	}
	return n
}

// IsVariant reports whether v names one of the 12 card versions: a border, optionally + "_foil" (case-insensitive, like the mod).
func IsVariant(v string) bool {
	b := strings.TrimSuffix(strings.TrimSuffix(v, "_foil"), "_Foil")
	for _, x := range Borders {
		if strings.EqualFold(x, b) {
			return true
		}
	}
	return false
}

// pictures is the one place a card's picture fields are named: main, back, one per version (in key order), mask, animations. Images and
// RepointImages both walk it, so a new picture field added here is listed, shared, moved and converted everywhere at once.
func (c *Card) pictures(visit func(rel *string)) {
	visit(&c.Image)
	visit(&c.BackImage)
	for _, k := range sortedKeys(c.VersionImages) {
		v := c.VersionImages[k]
		visit(&v)
		c.VersionImages[k] = v
	}
	visit(&c.ShaderMask)
	visit(&c.Animation)
	for _, k := range sortedKeys(c.VersionAnimations) {
		v := c.VersionAnimations[k]
		visit(&v)
		c.VersionAnimations[k] = v
	}
}

// Images lists every picture the card uses (each once, empty ones left out). The one list Storage, sharing and file moves
// go through.
func (c *Card) Images() []string {
	var out []string
	seen := map[string]bool{}
	c.pictures(func(rel *string) {
		if *rel != "" && !seen[*rel] {
			seen[*rel] = true
			out = append(out, *rel)
		}
	})
	return out
}

// RepointImages rewrites every picture path of the card through re: exactly the pictures Images lists (empty ones too,
// which re should leave alone).
func (c *Card) RepointImages(re func(*string)) { c.pictures(re) }

func sortedKeys(m map[string]string) []string {
	keys := make([]string, 0, len(m))
	for k := range m {
		keys = append(keys, k)
	}
	sort.Strings(keys)
	return keys
}

// CardAllowsVariant reports whether the card has this version: its own list, else the set's.
func (s *Set) CardAllowsVariant(c *Card, border string, foil bool) bool {
	if len(c.Variants) == 0 {
		return s.AllowsVariant(border, foil)
	}
	return (&Set{Variants: c.Variants}).AllowsVariant(border, foil)
}

// AllowsVariant reports whether the set has this version (no list = all 12).
func (s *Set) AllowsVariant(border string, foil bool) bool {
	if len(s.Variants) == 0 {
		return true
	}
	want := border
	if foil {
		want += "_foil"
	}
	for _, v := range s.Variants {
		if strings.EqualFold(v, want) {
			return true
		}
	}
	return false
}

// ShaderIDs lists the card shaders the set and its cards name (each once, in a stable order; "" = "none" left out).
func (s *Set) ShaderIDs() []string {
	var out []string
	seen := map[string]bool{}
	add := func(m map[string]string) {
		for _, k := range sortedKeys(m) {
			if id := m[k]; id != "" && !seen[id] {
				seen[id] = true
				out = append(out, id)
			}
		}
	}
	add(s.VersionShaders)
	for i := range s.Cards {
		add(s.Cards[i].VersionShaders)
	}
	return out
}

// RenameShaders points the set's and its cards' shader choices at new ids (old id → new id).
func (s *Set) RenameShaders(renamed map[string]string) {
	if len(renamed) == 0 {
		return
	}
	re := func(m map[string]string) {
		for k, id := range m {
			if to, ok := renamed[id]; ok {
				m[k] = to
			}
		}
	}
	re(s.VersionShaders)
	for i := range s.Cards {
		re(s.Cards[i].VersionShaders)
	}
}
