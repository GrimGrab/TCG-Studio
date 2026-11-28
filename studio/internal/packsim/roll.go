// Package packsim opens packs the way the mod does, so Studio can show what a pack really gives before the game is run.
// It is a copy of the mod's roll (Runtime/PackRoller.cs, Runtime/CardVersions.cs) and price (Runtime/PriceModel.cs), with
// the set loading rules it depends on (Core/SetLoader.cs). Keep it in step with those files: parity_test.go reads their
// constants and fails when they change.
package packsim

import (
	"fmt"
	"math"
	"math/rand"
	"strconv"
	"strings"

	"tcgstudio/internal/setfmt"
)

// defaultWeights mirrors PackRoller.DefaultWeights: the odds of every card in a pack without slots, by vanilla tier.
var defaultWeights = map[string]float64{"Common": 87.9, "Rare": 10, "Epic": 2, "Legendary": 0.1}

// editionCheckOrder mirrors CardVersions.EditionCheckOrder (border indices, rarest first).
var editionCheckOrder = []int{5, 4, 3, 2, 1} // FullArt, EX, Gold, Silver, FirstEdition

const (
	bordersPerCard = 6
	slotsPerCard   = 12
)

// rarity is one of the set's rarities as the mod loads it.
type rarity struct {
	id, name, tier string
}

// card is a set card as the mod loads it: its rarity, the versions it has and their prices.
type card struct {
	id, name string
	rarity   int // index into roller.rarities
	mask     [slotsPerCard]bool
	price    [slotsPerCard]float64
}

// roller holds one pack, loaded once, and rolls it again and again.
type roller struct {
	rarities []rarity
	cards    []card
	pool     []int             // card indices the pack draws from (pack.cards, else every card)
	slots    []map[int]float64 // weights per pack position, by rarity index
	dupes    bool
	versionW map[[slotsPerCard]bool]*[slotsPerCard]float64
	edition  map[string]float64
	foil     float64
	rnd      *rand.Rand
}

// newRoller loads the set and pack like SetLoader + Registry do. Cards the mod would refuse (unknown rarity) are left out
// and reported, so a draft with a mistake still simulates.
func newRoller(set *setfmt.Set, pack *setfmt.Pack, seed int64) (*roller, []string, error) {
	var warn []string
	r := &roller{dupes: pack.AllowDuplicates, edition: pack.BorderOdds, foil: pack.FoilChance,
		versionW: map[[slotsPerCard]bool]*[slotsPerCard]float64{}, rnd: rand.New(rand.NewSource(seed))}

	// Rarities: SetLoader.ValidateRarities (default list = Common…Legendary; ids case-insensitive).
	defaultList := len(set.Rarities) == 0
	if defaultList {
		for _, id := range setfmt.GameRarities {
			r.rarities = append(r.rarities, rarity{id: id, name: id})
		}
	} else {
		for _, x := range set.Rarities {
			name := x.Name
			if name == "" {
				name = x.ID
			}
			r.rarities = append(r.rarities, rarity{id: x.ID, name: name})
		}
	}
	n := len(r.rarities)
	for i := range r.rarities {
		t := i
		if n > 4 {
			t = int(math.Round(float64(i) * 3 / float64(n-1)))
		}
		r.rarities[i].tier = setfmt.GameRarities[t]
	}
	rarityIndex := func(id string) int {
		for i, x := range r.rarities {
			if strings.EqualFold(x.id, id) {
				return i
			}
		}
		return -1
	}

	// Cards: SetLoader's rarity normalisation, version masks and PriceModel prices.
	pd := set.PriceDefaults
	if len(pd.BorderMultipliers) != bordersPerCard {
		pd = setfmt.DefaultPriceDefaults()
	}
	byID := map[string]int{}
	for ci := range set.Cards {
		c := &set.Cards[ci]
		rid := c.Rarity
		if strings.TrimSpace(rid) == "" {
			rid = r.rarities[0].id
		} else if v, err := strconv.Atoi(rid); err == nil && v >= 0 && v < len(setfmt.Rarities) {
			rid = setfmt.Rarities[v]
		}
		if defaultList && strings.EqualFold(rid, "SuperLegend") {
			rid = "Legendary"
		}
		ri := rarityIndex(rid)
		if ri < 0 {
			warn = append(warn, fmt.Sprintf("Card %s has an unknown rarity %q: the game skips this set until it is fixed.", c.ID, c.Rarity))
			continue
		}
		k := card{id: c.ID, name: c.Name, rarity: ri}
		if k.name == "" {
			k.name = c.ID
		}
		for s := 0; s < slotsPerCard; s++ {
			b, f := s%bordersPerCard, s >= bordersPerCard
			k.mask[s] = set.CardAllowsVariant(c, setfmt.Borders[b], f)
			k.price[s] = Price(pd, c.Price, b, f)
		}
		byID[c.ID] = len(r.cards)
		r.cards = append(r.cards, k)
	}
	if len(r.cards) == 0 {
		return nil, warn, fmt.Errorf("the set has no cards to put in a pack")
	}

	// Pool: Registry (pack.cards, else every card).
	if len(pack.Cards) == 0 {
		for i := range r.cards {
			r.pool = append(r.pool, i)
		}
	} else {
		for _, id := range pack.Cards {
			if i, ok := byID[id]; ok {
				r.pool = append(r.pool, i)
			} else {
				warn = append(warn, fmt.Sprintf("The pack lists card %s, which isn't in the set.", id))
			}
		}
		if len(r.pool) == 0 {
			return nil, warn, fmt.Errorf("none of the pack's cards are in the set")
		}
	}

	// Weights per pack position: PackRoller.Roll.
	if len(pack.Slots) == 0 {
		w := map[int]float64{}
		for i, x := range r.rarities {
			same := 0
			for _, y := range r.rarities {
				if y.tier == x.tier {
					same++
				}
			}
			w[i] = defaultWeights[x.tier] / float64(same)
		}
		size := pack.CardsPerPack
		if size < 1 {
			size = 7
		}
		for i := 0; i < size; i++ {
			r.slots = append(r.slots, w)
		}
	} else {
		for si, s := range pack.Slots {
			w := map[int]float64{}
			for id, v := range s.Weights {
				ri := rarityIndex(id)
				if ri < 0 {
					warn = append(warn, fmt.Sprintf("Slot %d names an unknown rarity %q: the game skips this set until it is fixed.", si+1, id))
					continue
				}
				w[ri] += v
			}
			for i := 0; i < s.Count; i++ {
				r.slots = append(r.slots, w)
			}
		}
	}
	if len(r.slots) > setfmt.MaxCardsPerPack {
		warn = append(warn, fmt.Sprintf("The pack has %d cards; the game allows at most %d.", len(r.slots), setfmt.MaxCardsPerPack))
	}
	return r, warn, nil
}

// pull is one card of an opened pack.
type pull struct {
	card, slot int // card index, version slot (border + 6 if foil)
	rarity     int
}

// open rolls one pack (PackRoller.Roll), appending to out.
func (r *roller) open(out []pull) []pull {
	buckets := r.buckets()
	for _, w := range r.slots {
		ci := r.pick(buckets, w)
		c := &r.cards[ci]
		out = append(out, pull{card: ci, slot: r.version(c), rarity: c.rarity})
	}
	return out
}

func (r *roller) buckets() [][]int {
	b := make([][]int, len(r.rarities))
	for _, ci := range r.pool {
		ri := r.cards[ci].rarity
		b[ri] = append(b[ri], ci)
	}
	return b
}

// pick mirrors PackRoller.PickCard: a rarity by weight among those that still have cards (else any non-empty one, else a
// refilled pool), then a card from it, removed unless the pack allows duplicates.
func (r *roller) pick(buckets [][]int, w map[int]float64) int {
	type cand struct {
		ri int
		w  float64
	}
	var cands []cand
	// The mod walks its weights dictionary in insertion order; the order changes nothing but which rarity takes the
	// rounding tail, so rarity order is used here for a stable seed.
	for ri := range r.rarities {
		if v, ok := w[ri]; ok && v > 0 && len(buckets[ri]) > 0 {
			cands = append(cands, cand{ri, v})
		}
	}
	if len(cands) == 0 {
		for ri := range buckets {
			if len(buckets[ri]) > 0 {
				cands = append(cands, cand{ri, 1})
			}
		}
	}
	if len(cands) == 0 { // pool used up (no-duplicate pack with fewer cards than slots): refill and allow repeats
		copy(buckets, r.buckets())
		for ri := range buckets {
			if len(buckets[ri]) > 0 { // the mod only has buckets for rarities with cards
				cands = append(cands, cand{ri, 1})
			}
		}
	}
	sum := 0.0
	for _, c := range cands {
		sum += c.w
	}
	roll := r.rnd.Float64() * sum
	ri := cands[len(cands)-1].ri
	for _, c := range cands {
		if roll < c.w {
			ri = c.ri
			break
		}
		roll -= c.w
	}
	b := buckets[ri]
	idx := r.rnd.Intn(len(b))
	ci := b[idx]
	if !r.dupes {
		buckets[ri] = append(b[:idx:idx], b[idx+1:]...)
	}
	return ci
}

// version mirrors CardVersions.RollPackCard: one draw over the card's versions by the pack's weights for its version list.
func (r *roller) version(c *card) int {
	w, ok := r.versionW[c.mask]
	if !ok {
		w = packWeights(c.mask, r.edition, r.foil)
		r.versionW[c.mask] = w
	}
	return rollVersion(c.mask, w, r.rnd.Float64())
}

// VersionWeights is the chance of each version (slot = border + 6 if foil) for a card with these versions, as one pack
// card (CardVersions.PackWeights, then Roll's normalisation).
func VersionWeights(mask [slotsPerCard]bool, editionOdds map[string]float64, foilChance float64) [slotsPerCard]float64 {
	w := packWeights(mask, editionOdds, foilChance)
	out := [slotsPerCard]float64{}
	total, allowed := 0.0, 0
	for i := range w {
		if mask[i] {
			allowed++
			total += math.Max(0, w[i])
		}
	}
	for i := range w {
		switch {
		case !mask[i]:
		case total <= 0:
			out[i] = 1 / float64(allowed)
		default:
			out[i] = math.Max(0, w[i]) / total
		}
	}
	return out
}

func packWeights(mask [slotsPerCard]bool, odds map[string]float64, foilChance float64) *[slotsPerCard]float64 {
	w := &[slotsPerCard]float64{}
	hasPlain, hasFoil := false, false
	for b := 0; b < bordersPerCard; b++ {
		hasPlain = hasPlain || mask[b]
		hasFoil = hasFoil || mask[b+bordersPerCard]
	}
	fc := math.Min(1, math.Max(0, foilChance/100))
	pFoil := 0.0
	switch {
	case hasPlain && hasFoil:
		pFoil = fc
	case hasFoil:
		pFoil = 1
	}
	editions(mask, false, 1-pFoil, odds, w)
	editions(mask, true, pFoil, odds, w)
	return w
}

func editions(mask [slotsPerCard]bool, foil bool, share float64, odds map[string]float64, w *[slotsPerCard]float64) {
	off := 0
	if foil {
		off = bordersPerCard
	}
	lowest := -1
	for b := 0; b < bordersPerCard && lowest < 0; b++ {
		if mask[b+off] {
			lowest = b
		}
	}
	if lowest < 0 || share <= 0 {
		return
	}
	left := 1.0
	if odds != nil {
		for _, b := range editionCheckOrder {
			pct, ok := odds[setfmt.Borders[b]] // the mod's borderOdds dictionary is case-sensitive
			if !mask[b+off] || !ok {
				continue
			}
			p := left * math.Min(1, math.Max(0, pct/100))
			w[b+off] += share * p
			left -= p
		}
	}
	w[lowest+off] += share * left
}

// rollVersion mirrors CardVersions.Roll with next01 = u.
func rollVersion(mask [slotsPerCard]bool, w *[slotsPerCard]float64, u float64) int {
	total, allowed := 0.0, 0
	for i := range w {
		if mask[i] {
			allowed++
			total += math.Max(0, w[i])
		}
	}
	if allowed == 0 {
		return 0
	}
	uniform := total <= 0
	roll := u * total
	if uniform {
		roll = u * float64(allowed)
	}
	last := -1
	for i := range w {
		if !mask[i] {
			continue
		}
		last = i
		if uniform {
			roll--
		} else {
			roll -= math.Max(0, w[i])
		}
		if roll < 0 {
			return i
		}
	}
	return last
}

// Price mirrors PriceModel.Compute: an exact override for the version, else base × border × foil, at least the minimum,
// rounded to cents (halves away from zero). The mod works in float32; prices are rounded the same way here.
func Price(pd setfmt.PriceDefaults, p setfmt.CardPrice, border int, foil bool) float64 {
	key := setfmt.Borders[border]
	if foil {
		key += "_foil"
	}
	if v, ok := p.Overrides[key]; ok {
		return round2(v)
	}
	mults := pd.BorderMultipliers
	if len(p.BorderMultipliers) == bordersPerCard {
		mults = p.BorderMultipliers
	}
	fm := pd.FoilMultiplier
	if p.FoilMultiplier != nil {
		fm = *p.FoilMultiplier
	}
	v := float64(float32(p.Base) * float32(mults[border]))
	if foil {
		v = float64(float32(v) * float32(fm))
	}
	return round2(math.Max(v, float64(float32(pd.Minimum))))
}

func round2(v float64) float64 {
	f := float64(float32(v)) * 100
	return math.Round(f) / 100 // math.Round rounds halves away from zero, like MidpointRounding.AwayFromZero
}

// VersionName is a version's label as the mod's screens show it (CardVersions.Label).
func VersionName(slot int) string {
	b, foil := slot%bordersPerCard, slot >= bordersPerCard
	name := setfmt.Borders[b]
	switch b {
	case 1:
		name = "1st Edition"
	case 5:
		name = "Full Art"
	}
	if foil {
		if b == 0 {
			return "Foil"
		}
		return name + " Foil"
	}
	return name
}
