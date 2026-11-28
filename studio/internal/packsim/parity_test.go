package packsim

import (
	"os"
	"path/filepath"
	"regexp"
	"strconv"
	"strings"
	"testing"

	"tcgstudio/internal/setfmt"
)

// The simulator is a copy of the mod's roll. These tests read the mod's constants from its source and fail when they no
// longer match the copy here (change both together).

func modFile(t *testing.T, rel string) string {
	t.Helper()
	p := filepath.Join("..", "..", "..", "src", "TCGCustomCards", rel)
	b, err := os.ReadFile(p)
	if err != nil {
		t.Skip("mod source not found")
	}
	return string(b)
}

func TestDefaultWeightsMatchMod(t *testing.T) {
	src := modFile(t, filepath.Join("Runtime", "PackRoller.cs"))
	block := regexp.MustCompile(`(?s)DefaultWeights\s*=\s*new Dictionary<string, float>\([^)]*\)\s*\{(.*?)\};`).FindStringSubmatch(src)
	if block == nil {
		t.Fatal("PackRoller.DefaultWeights not found")
	}
	got := map[string]float64{}
	for _, m := range regexp.MustCompile(`\["(\w+)"\]\s*=\s*([\d.]+)f`).FindAllStringSubmatch(block[1], -1) {
		v, _ := strconv.ParseFloat(m[2], 64)
		got[m[1]] = v
	}
	if len(got) != len(defaultWeights) {
		t.Fatalf("mod has %v, simulator %v", got, defaultWeights)
	}
	for k, v := range defaultWeights {
		if got[k] != v {
			t.Errorf("%s: mod %v, simulator %v", k, got[k], v)
		}
	}
}

func TestEditionOrderMatchesMod(t *testing.T) {
	src := modFile(t, filepath.Join("Runtime", "CardVersions.cs"))
	block := regexp.MustCompile(`(?s)EditionCheckOrder\s*=\s*\{(.*?)\};`).FindStringSubmatch(src)
	if block == nil {
		t.Fatal("CardVersions.EditionCheckOrder not found")
	}
	var mod []string
	for _, m := range regexp.MustCompile(`ECardBorderType\.(\w+)`).FindAllStringSubmatch(block[1], -1) {
		mod = append(mod, m[1])
	}
	var ours []string
	for _, b := range editionCheckOrder {
		ours = append(ours, setfmt.Borders[b])
	}
	if strings.Join(mod, ",") != strings.Join(ours, ",") {
		t.Errorf("mod checks %v, simulator %v", mod, ours)
	}
}

// The simulator takes its defaults from setfmt; check those still are the mod's (pack size, odds, prices).
func TestDefaultsMatchMod(t *testing.T) {
	src := modFile(t, filepath.Join("Core", "Defs.cs"))
	num := func(pattern string) float64 {
		m := regexp.MustCompile(pattern).FindStringSubmatch(src)
		if m == nil {
			t.Fatalf("not found in Defs.cs: %s", pattern)
		}
		v, _ := strconv.ParseFloat(m[1], 64)
		return v
	}
	pd := setfmt.DefaultPriceDefaults()
	if v := num(`FoilMultiplier = ([\d.]+)f;`); v != pd.FoilMultiplier {
		t.Errorf("foil multiplier: mod %v, Studio %v", v, pd.FoilMultiplier)
	}
	if v := num(`public float Minimum = ([\d.]+)f;`); v != pd.Minimum {
		t.Errorf("minimum: mod %v, Studio %v", v, pd.Minimum)
	}
	m := regexp.MustCompile(`BorderMultipliers = \{([^}]*)\}`).FindStringSubmatch(src)
	if m == nil {
		t.Fatal("BorderMultipliers not found")
	}
	parts := strings.Split(m[1], ",")
	for i, p := range parts {
		v, _ := strconv.ParseFloat(strings.TrimSuffix(strings.TrimSpace(p), "f"), 64)
		if i >= len(pd.BorderMultipliers) || v != pd.BorderMultipliers[i] {
			t.Errorf("border multiplier %d: mod %v, Studio %v", i, v, pd.BorderMultipliers)
		}
	}
	np := setfmt.NewPack("p", "P")
	if v := num(`FoilChance = ([\d.]+)f;`); v != np.FoilChance {
		t.Errorf("foil chance: mod %v, Studio %v", v, np.FoilChance)
	}
	if v := num(`CardsPerPack = (\d+);`); int(v) != np.CardsPerPack {
		t.Errorf("cards per pack: mod %v, Studio %v", v, np.CardsPerPack)
	}
	odds := regexp.MustCompile(`(?s)BorderOdds = new Dictionary<string, float>\s*\{(.*?)\};`).FindStringSubmatch(src)
	if odds == nil {
		t.Fatal("BorderOdds not found")
	}
	for _, m := range regexp.MustCompile(`\["(\w+)"\]\s*=\s*([\d.]+)f`).FindAllStringSubmatch(odds[1], -1) {
		v, _ := strconv.ParseFloat(m[2], 64)
		if np.BorderOdds[m[1]] != v {
			t.Errorf("border odds %s: mod %v, Studio %v", m[1], v, np.BorderOdds[m[1]])
		}
	}
}
