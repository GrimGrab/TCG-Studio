package packsim

import (
	"fmt"
	"math"
	"sort"

	"tcgstudio/internal/setfmt"
)

// MaxPacks caps one run (a 24-card pack × 200,000 takes well under a second).
const MaxPacks = 200000

// PacksPerBox mirrors the mod: a box is 8 packs.
const PacksPerBox = 8

// Result is what Simulate found, ready for the Packs tab.
type Result struct {
	Packs        int      `json:"packs"`
	CardsPerPack int      `json:"cardsPerPack"`
	Seed         int64    `json:"seed"`
	Warnings     []string `json:"warnings"`

	// Value of one pack's cards at their generated prices (what the game starts them at; daily drift moves it later).
	Value Spread `json:"value"`
	// Prices to compare it with: wholesale cost and the customers' price range (cost × marketMin … marketMax).
	PackCost   float64 `json:"packCost"`
	MarketLow  float64 `json:"marketLow"`
	MarketHigh float64 `json:"marketHigh"`
	BeatCost   float64 `json:"beatCost"`   // share of packs worth at least their cost
	BeatMarket float64 `json:"beatMarket"` // share of packs worth at least the middle of the market range
	Histogram  []Bin   `json:"histogram"`  // pack values; the last bin also holds everything above it
	Box        *Box    `json:"box"`        // nil when the pack has no box

	Rarities []RarityRow  `json:"rarities"`
	Slots    []SlotRow    `json:"slots"`
	Versions []VersionRow `json:"versions"`
	Chase    []ChaseRow   `json:"chase"`
	Cards    []CardRow    `json:"cards"`
}

// Spread sums up a list of values.
type Spread struct {
	Mean float64 `json:"mean"`
	P10  float64 `json:"p10"`
	P50  float64 `json:"p50"`
	P90  float64 `json:"p90"`
	Max  float64 `json:"max"`
}

type Bin struct {
	From  float64 `json:"from"`
	To    float64 `json:"to"`
	Packs int     `json:"packs"`
}

type Box struct {
	Cost       float64 `json:"cost"` // boxCost, else 8 × pack cost
	MarketLow  float64 `json:"marketLow"`
	MarketHigh float64 `json:"marketHigh"`
	Value      Spread  `json:"value"` // 8 packs in a row from the run
	Boxes      int     `json:"boxes"`
	BeatCost   float64 `json:"beatCost"`
}

type RarityRow struct {
	ID      string  `json:"id"`
	Name    string  `json:"name"`
	Cards   int     `json:"cards"`   // cards of this rarity in the pack's pool
	PerPack float64 `json:"perPack"` // average number in a pack
	InPacks float64 `json:"inPacks"` // share of packs with at least one
}

// SlotRow is one of the pack's slots (positions in reveal order) and what rarity its cards turned out.
type SlotRow struct {
	From   int                `json:"from"` // 1-based positions
	To     int                `json:"to"`
	Shares map[string]float64 `json:"shares"` // rarity id → share of the cards in these positions
}

type VersionRow struct {
	Key     string  `json:"key"` // "Gold_foil"
	Name    string  `json:"name"`
	PerPack float64 `json:"perPack"`
	Share   float64 `json:"share"` // of all cards pulled
}

// ChaseRow is one of the most valuable card versions the pack can give.
type ChaseRow struct {
	CardID  string  `json:"cardId"`
	Name    string  `json:"name"`
	Rarity  string  `json:"rarity"`
	Version string  `json:"version"`
	Price   float64 `json:"price"`
	Pulled  int     `json:"pulled"`
	OneIn   float64 `json:"oneIn"` // packs per copy; 0 = never pulled in this run
}

type CardRow struct {
	CardID string  `json:"cardId"`
	Name   string  `json:"name"`
	Rarity string  `json:"rarity"`
	Pulled int     `json:"pulled"`
	OneIn  float64 `json:"oneIn"` // packs per copy (any version); 0 = never pulled
}

// Simulate opens n packs of the set's pack packID (the unsaved draft is fine) and sums up what came out.
func Simulate(set *setfmt.Set, packID string, n int, seed int64) (*Result, error) {
	var pack *setfmt.Pack
	for i := range set.Packs {
		if set.Packs[i].ID == packID {
			pack = &set.Packs[i]
		}
	}
	if pack == nil {
		return nil, fmt.Errorf("pack %q not found", packID)
	}
	if n < 1 {
		n = 1
	}
	if n > MaxPacks {
		n = MaxPacks
	}
	r, warn, err := newRoller(set, pack, seed)
	if err != nil {
		return nil, err
	}
	res := &Result{Packs: n, CardsPerPack: len(r.slots), Seed: seed, Warnings: warn,
		PackCost: pack.PackCost, MarketLow: pack.PackCost * pack.MarketMin, MarketHigh: pack.PackCost * pack.MarketMax}
	if res.Warnings == nil {
		res.Warnings = []string{}
	}

	nr := len(r.rarities)
	rarityCount := make([]int, nr)
	rarityPacks := make([]int, nr)
	slotRarity := make([][]int, len(r.slots)) // per position, per rarity
	for i := range slotRarity {
		slotRarity[i] = make([]int, nr)
	}
	versionCount := [slotsPerCard]int{}
	cardCount := make([]int, len(r.cards))
	versionPulls := map[int]int{} // card*12 + slot
	values := make([]float64, n)

	buf := make([]pull, 0, len(r.slots))
	seen := make([]bool, nr)
	for p := 0; p < n; p++ {
		buf = r.open(buf[:0])
		for i := range seen {
			seen[i] = false
		}
		v := 0.0
		for pos, x := range buf {
			rarityCount[x.rarity]++
			seen[x.rarity] = true
			slotRarity[pos][x.rarity]++
			versionCount[x.slot]++
			cardCount[x.card]++
			versionPulls[x.card*slotsPerCard+x.slot]++
			v += r.cards[x.card].price[x.slot]
		}
		for i, s := range seen {
			if s {
				rarityPacks[i]++
			}
		}
		values[p] = v
	}
	fn := float64(n)
	total := float64(n * len(r.slots))

	// Rarities.
	inPool := make([]int, nr)
	for _, ci := range r.pool {
		inPool[r.cards[ci].rarity]++
	}
	for i, x := range r.rarities {
		res.Rarities = append(res.Rarities, RarityRow{ID: x.id, Name: x.name, Cards: inPool[i],
			PerPack: float64(rarityCount[i]) / fn, InPacks: float64(rarityPacks[i]) / fn})
	}

	// Slots: the pack's own slots, or one row for a pack without them.
	groups := [][2]int{{0, len(r.slots)}}
	if len(pack.Slots) > 0 {
		groups = nil
		at := 0
		for _, s := range pack.Slots {
			if s.Count > 0 {
				groups = append(groups, [2]int{at, at + s.Count})
				at += s.Count
			}
		}
	}
	for _, g := range groups {
		row := SlotRow{From: g[0] + 1, To: g[1], Shares: map[string]float64{}}
		cards := float64((g[1] - g[0]) * n)
		for ri, x := range r.rarities {
			c := 0
			for pos := g[0]; pos < g[1]; pos++ {
				c += slotRarity[pos][ri]
			}
			if c > 0 {
				row.Shares[x.id] = float64(c) / cards
			}
		}
		res.Slots = append(res.Slots, row)
	}

	// Versions.
	for s := 0; s < slotsPerCard; s++ {
		if versionCount[s] == 0 {
			continue
		}
		key := setfmt.Borders[s%bordersPerCard]
		if s >= bordersPerCard {
			key += "_foil"
		}
		res.Versions = append(res.Versions, VersionRow{Key: key, Name: VersionName(s),
			PerPack: float64(versionCount[s]) / fn, Share: float64(versionCount[s]) / total})
	}

	// Chase: the dearest versions the pack can give (any chance at all), with how often this run pulled them.
	type cv struct{ card, slot int }
	var chase []cv
	inPack := map[int]bool{}
	for _, ci := range r.pool {
		if inPack[ci] {
			continue
		}
		inPack[ci] = true
		c := &r.cards[ci]
		w := VersionWeights(c.mask, r.edition, r.foil)
		for s := 0; s < slotsPerCard; s++ {
			if w[s] > 0 {
				chase = append(chase, cv{ci, s})
			}
		}
	}
	sort.SliceStable(chase, func(a, b int) bool {
		return r.cards[chase[a].card].price[chase[a].slot] > r.cards[chase[b].card].price[chase[b].slot]
	})
	for i := 0; i < len(chase) && i < 10; i++ {
		c := &r.cards[chase[i].card]
		pulled := versionPulls[chase[i].card*slotsPerCard+chase[i].slot]
		res.Chase = append(res.Chase, ChaseRow{CardID: c.id, Name: c.name, Rarity: r.rarities[c.rarity].name,
			Version: VersionName(chase[i].slot), Price: c.price[chase[i].slot], Pulled: pulled, OneIn: oneIn(fn, pulled)})
	}

	// Cards in the pool, rarest first.
	for ci := range inPack {
		c := &r.cards[ci]
		res.Cards = append(res.Cards, CardRow{CardID: c.id, Name: c.name, Rarity: r.rarities[c.rarity].name,
			Pulled: cardCount[ci], OneIn: oneIn(fn, cardCount[ci])})
	}
	sort.Slice(res.Cards, func(a, b int) bool {
		ra, rb := rankOf(r, res.Cards[a].CardID), rankOf(r, res.Cards[b].CardID)
		if ra != rb {
			return ra > rb
		}
		if res.Cards[a].Pulled != res.Cards[b].Pulled {
			return res.Cards[a].Pulled < res.Cards[b].Pulled
		}
		return res.Cards[a].CardID < res.Cards[b].CardID
	})

	// Value.
	res.Value = spread(values)
	mid := (res.MarketLow + res.MarketHigh) / 2
	beatCost, beatMarket := 0, 0
	for _, v := range values {
		if v >= res.PackCost {
			beatCost++
		}
		if v >= mid {
			beatMarket++
		}
	}
	res.BeatCost, res.BeatMarket = float64(beatCost)/fn, float64(beatMarket)/fn
	res.Histogram = histogram(values, 20)

	if pack.HasBox {
		box := &Box{Cost: float64(PacksPerBox) * pack.PackCost}
		if pack.BoxCost != nil {
			box.Cost = *pack.BoxCost
		}
		box.MarketLow, box.MarketHigh = box.Cost*pack.MarketMin, box.Cost*pack.MarketMax
		var boxes []float64
		for i := 0; i+PacksPerBox <= n; i += PacksPerBox {
			v := 0.0
			for _, x := range values[i : i+PacksPerBox] {
				v += x
			}
			boxes = append(boxes, v)
		}
		box.Boxes = len(boxes)
		if len(boxes) > 0 {
			box.Value = spread(boxes)
			beat := 0
			for _, v := range boxes {
				if v >= box.Cost {
					beat++
				}
			}
			box.BeatCost = float64(beat) / float64(len(boxes))
		} else {
			box.Value = Spread{Mean: res.Value.Mean * PacksPerBox}
		}
		res.Box = box
	}
	return res, nil
}

func oneIn(packs float64, pulled int) float64 {
	if pulled == 0 {
		return 0
	}
	return packs / float64(pulled)
}

func rankOf(r *roller, cardID string) int {
	for _, c := range r.cards {
		if c.id == cardID {
			return c.rarity
		}
	}
	return -1
}

func spread(values []float64) Spread {
	s := append([]float64(nil), values...)
	sort.Float64s(s)
	sum := 0.0
	for _, v := range s {
		sum += v
	}
	at := func(q float64) float64 { return s[int(math.Min(float64(len(s)-1), math.Floor(q*float64(len(s)))))] }
	return Spread{Mean: sum / float64(len(s)), P10: at(0.1), P50: at(0.5), P90: at(0.9), Max: s[len(s)-1]}
}

// histogram spreads values over bins from 0 to the 99th percentile; the last bin also counts everything above.
func histogram(values []float64, bins int) []Bin {
	s := append([]float64(nil), values...)
	sort.Float64s(s)
	top := s[int(math.Min(float64(len(s)-1), math.Floor(0.99*float64(len(s)))))]
	if top <= 0 {
		top = s[len(s)-1]
	}
	if top <= 0 {
		top = 1
	}
	width := top / float64(bins)
	out := make([]Bin, bins)
	for i := range out {
		out[i] = Bin{From: float64(i) * width, To: float64(i+1) * width}
	}
	for _, v := range s {
		i := int(v / width)
		if i >= bins {
			i = bins - 1
		}
		out[i].Packs++
	}
	return out
}
