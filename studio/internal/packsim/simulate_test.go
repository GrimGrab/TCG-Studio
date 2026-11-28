package packsim

import (
	"fmt"
	"math"
	"os"
	"strings"
	"testing"

	"tcgstudio/internal/setfmt"
)

func testSet(counts map[string]int) *setfmt.Set {
	s := setfmt.NewSet("t", "Test")
	for _, r := range setfmt.GameRarities {
		for i := 0; i < counts[r]; i++ {
			s.Cards = append(s.Cards, setfmt.Card{ID: fmt.Sprintf("%s-%d", r, i), Name: r, Rarity: r,
				Price: setfmt.CardPrice{Base: 1}})
		}
	}
	s.Packs = []setfmt.Pack{setfmt.NewPack("p", "Pack")}
	return s
}

func near(t *testing.T, what string, got, want, tol float64) {
	t.Helper()
	if math.Abs(got-want) > tol {
		t.Errorf("%s = %.4f, want %.4f ± %.4f", what, got, want, tol)
	}
}

func rarityRow(res *Result, id string) RarityRow {
	for _, r := range res.Rarities {
		if r.ID == id {
			return r
		}
	}
	return RarityRow{}
}

func versionShare(res *Result, key string) float64 {
	for _, v := range res.Versions {
		if v.Key == key {
			return v.Share
		}
	}
	return 0
}

// A pack without slots: every card gets the vanilla-like odds (enough cards per rarity that buckets never empty).
func TestNoSlotsUsesDefaultOdds(t *testing.T) {
	s := testSet(map[string]int{"Common": 60, "Rare": 30, "Epic": 30, "Legendary": 30})
	res, err := Simulate(s, "p", 50000, 1)
	if err != nil {
		t.Fatal(err)
	}
	if res.CardsPerPack != 7 {
		t.Fatalf("cards per pack %d", res.CardsPerPack)
	}
	near(t, "rare per pack", rarityRow(res, "Rare").PerPack, 0.7, 0.02)
	near(t, "epic per pack", rarityRow(res, "Epic").PerPack, 0.14, 0.01)
	near(t, "legendary per pack", rarityRow(res, "Legendary").PerPack, 0.007, 0.002)
}

// Foil % keeps its meaning, and the editions are checked rarest first.
func TestFoilAndEditionOdds(t *testing.T) {
	s := testSet(map[string]int{"Common": 200})
	res, err := Simulate(s, "p", 40000, 2)
	if err != nil {
		t.Fatal(err)
	}
	foil := 0.0
	for _, v := range res.Versions {
		if len(v.Key) > 5 && v.Key[len(v.Key)-5:] == "_foil" {
			foil += v.Share
		}
	}
	near(t, "foil share", foil, 0.05, 0.005)
	// FullArt plain: 0.25% of 95%.
	near(t, "full art", versionShare(res, "FullArt"), 0.0025*0.95, 0.0006)
	// First edition plain: what's left after FullArt, EX, Gold, Silver, then 20% of it.
	left := (1 - 0.0025) * (1 - 0.01) * (1 - 0.04) * (1 - 0.08)
	near(t, "first edition", versionShare(res, "FirstEdition"), 0.95*left*0.2, 0.004)
}

// Exact version weights for a few masks (no randomness).
func TestVersionWeights(t *testing.T) {
	odds := setfmt.NewPack("p", "P").BorderOdds
	var all, foilOnly, plainBase [slotsPerCard]bool
	for i := range all {
		all[i] = true
	}
	for i := bordersPerCard; i < slotsPerCard; i++ {
		foilOnly[i] = true
	}
	plainBase[0] = true

	w := VersionWeights(plainBase, odds, 5)
	near(t, "base only", w[0], 1, 1e-9)

	w = VersionWeights(foilOnly, odds, 5)
	sum := 0.0
	for i := 0; i < bordersPerCard; i++ {
		sum += w[i]
	}
	near(t, "foil-only plain share", sum, 0, 1e-9)
	near(t, "foil-only full art", w[5+bordersPerCard], 0.0025, 1e-9)

	w = VersionWeights(all, odds, 5)
	near(t, "full art foil", w[5+bordersPerCard], 0.05*0.0025, 1e-9)
	total := 0.0
	for _, v := range w {
		total += v
	}
	near(t, "total", total, 1, 1e-9)

	// An edition switched off: its share goes to the editions after it, and the rest to Base.
	noGold := all
	noGold[3], noGold[3+bordersPerCard] = false, false
	w = VersionWeights(noGold, odds, 0)
	near(t, "no gold: gold", w[3], 0, 1e-9)
	near(t, "no gold: silver", w[2], (1-0.0025)*(1-0.01)*0.08, 1e-9)
}

// A no-duplicate pack takes each card once; when a rarity runs out its weight moves to others; a pool smaller than the
// pack is refilled.
func TestBucketsEmpty(t *testing.T) {
	s := testSet(map[string]int{"Common": 5, "Rare": 1})
	s.Packs[0].Slots = []setfmt.Slot{{Count: 2, Weights: map[string]float64{"Rare": 1}}, {Count: 5, Weights: map[string]float64{"Common": 1}}}
	res, err := Simulate(s, "p", 2000, 3)
	if err != nil {
		t.Fatal(err)
	}
	// Slot 1 takes the only rare; slot 2 (rare only) falls back to a common; slots 3–6 take the other commons; slot 7 finds
	// the pool empty, refills it and picks rare or common at equal weight.
	near(t, "rares", rarityRow(res, "Rare").PerPack, 1.5, 0.05)
	near(t, "commons", rarityRow(res, "Common").PerPack, 5.5, 0.05)
	if res.CardsPerPack != 7 {
		t.Fatalf("cards per pack %d", res.CardsPerPack)
	}
	for _, c := range res.Cards {
		if c.Pulled == 0 {
			t.Errorf("card %s never pulled", c.CardID)
		}
	}
}

func TestPrice(t *testing.T) {
	pd := setfmt.DefaultPriceDefaults()
	near(t, "gold foil", Price(pd, setfmt.CardPrice{Base: 1}, 3, true), 5, 1e-9)
	near(t, "minimum", Price(pd, setfmt.CardPrice{Base: 0.01}, 0, false), 0.05, 1e-9)
	near(t, "override", Price(pd, setfmt.CardPrice{Base: 1, Overrides: map[string]float64{"Gold_foil": 12.345}}, 3, true), 12.35, 1e-9)
	near(t, "rounding", Price(pd, setfmt.CardPrice{Base: 0.333}, 1, false), 0.42, 1e-9)
}

// Rarities are matched case-insensitively and SuperLegend counts as Legendary in the default list, like the mod.
func TestRarityNormalisation(t *testing.T) {
	s := testSet(map[string]int{"Common": 20})
	s.Cards = append(s.Cards, setfmt.Card{ID: "sl", Rarity: "SuperLegend", Price: setfmt.CardPrice{Base: 1}},
		setfmt.Card{ID: "lc", Rarity: "rare", Price: setfmt.CardPrice{Base: 1}},
		setfmt.Card{ID: "num", Rarity: "2", Price: setfmt.CardPrice{Base: 1}})
	res, err := Simulate(s, "p", 10, 4)
	if err != nil {
		t.Fatal(err)
	}
	if len(res.Warnings) != 0 {
		t.Errorf("warnings: %v", res.Warnings)
	}
	if rarityRow(res, "Legendary").Cards != 1 || rarityRow(res, "Rare").Cards != 1 || rarityRow(res, "Epic").Cards != 1 {
		t.Errorf("rarities: %+v", res.Rarities)
	}
}

func TestBoxAndValue(t *testing.T) {
	s := testSet(map[string]int{"Common": 50})
	s.Packs[0].BorderOdds = nil
	s.Packs[0].FoilChance = 0
	res, err := Simulate(s, "p", 800, 5)
	if err != nil {
		t.Fatal(err)
	}
	near(t, "pack value", res.Value.Mean, 7, 1e-9)
	if res.Box == nil || res.Box.Boxes != 100 {
		t.Fatalf("box %+v", res.Box)
	}
	near(t, "box cost", res.Box.Cost, 12, 1e-9)
	near(t, "box value", res.Box.Value.Mean, 56, 1e-9)
	near(t, "beat cost", res.BeatCost, 1, 1e-9)
}

// PACKSIM_SET=<set.json> go test -run TestSampleSet -v ./internal/packsim prints a run of a real set's first pack.
func TestSampleSet(t *testing.T) {
	path := os.Getenv("PACKSIM_SET")
	if path == "" {
		t.Skip("set PACKSIM_SET to a set.json")
	}
	s, err := setfmt.Load(path)
	if err != nil {
		t.Fatal(err)
	}
	for _, p := range s.Packs {
		res, err := Simulate(s, p.ID, 20000, 1)
		if err != nil {
			t.Fatal(err)
		}
		t.Logf("%s: %d cards, value %.2f (p50 %.2f), cost %.2f, market %.2f-%.2f, beat cost %.0f%%",
			p.Name, res.CardsPerPack, res.Value.Mean, res.Value.P50, res.PackCost, res.MarketLow, res.MarketHigh, res.BeatCost*100)
		for _, r := range res.Rarities {
			t.Logf("  %-12s %3d cards  %.3f per pack", r.Name, r.Cards, r.PerPack)
		}
		foil := 0.0
		for _, v := range res.Versions {
			if strings.HasSuffix(v.Key, "_foil") {
				foil += v.Share
			}
		}
		t.Logf("  foil %.2f%% (pack says %.2f%%)", foil*100, p.FoilChance)
		for _, c := range res.Chase[:min(3, len(res.Chase))] {
			t.Logf("  chase %s %s %.2f %s", c.Name, c.Version, c.Price, fmt.Sprint(c.OneIn))
		}
		for _, w := range res.Warnings {
			t.Logf("  warning: %s", w)
		}
	}
}
