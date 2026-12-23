package modconfig

import (
	"encoding/json"
	"os"
	"path/filepath"
	"regexp"
	"strings"
	"testing"
)

// moments.json is the one list of hit moments. The mod's enum and the settings that choose from it have to repeat the names:
// this fails when they differ, or when a default differs between the mod and defaults.cfg.
func TestHitMomentsAreTheOneList(t *testing.T) {
	var moments []struct{ ID, Kind string }
	assets := filepath.Join("..", "..", "frontend", "src", "assets", "moments")
	b, err := os.ReadFile(filepath.Join(assets, "moments.json"))
	if err != nil {
		t.Fatal(err)
	}
	if err := json.Unmarshal(b, &moments); err != nil {
		t.Fatal(err)
	}
	kinds := []string{"None"}
	for _, m := range moments {
		kinds = append(kinds, m.Kind)
		if _, err := os.Stat(filepath.Join(assets, m.ID+".wav")); err != nil {
			t.Errorf("%s has no recording: %v", m.Kind, err)
		}
	}
	src := func(rel ...string) string {
		b, err := os.ReadFile(filepath.Join(append([]string{"..", "..", "..", "src", "TCGCustomCards"}, rel...)...))
		if err != nil {
			t.Skip("mod source not found")
		}
		return string(b)
	}
	enum := regexp.MustCompile(`(?s)enum MomentKind\s*\{(.*?)\}`).FindStringSubmatch(src("Runtime", "HitMoments", "Drawing", "MomentInfo.cs"))
	if enum == nil {
		t.Fatal("enum MomentKind not found")
	}
	sorted := func(list []string) string {
		seen := map[string]bool{}
		for _, x := range list {
			seen[strings.TrimSpace(x)] = true
		}
		out, _ := json.Marshal(seen) // keys in order
		return string(out)
	}
	var inEnum []string
	for _, m := range regexp.MustCompile(`(\w+) = \d+`).FindAllStringSubmatch(enum[1], -1) {
		inEnum = append(inEnum, m[1])
	}
	if sorted(inEnum) != sorted(kinds) {
		t.Errorf("enum MomentKind and moments.json differ:\n%s\n%s", sorted(inEnum), sorted(kinds))
	}
	plugin, found := src("Plugin.cs"), 0
	for _, s := range Defaults() {
		for _, e := range s.Entries {
			if e.Type != "MomentKind" {
				continue
			}
			found++
			if sorted(e.Options) != sorted(kinds) {
				t.Errorf("%s in defaults.cfg offers other effects than moments.json", e.Key)
			}
			bind := regexp.MustCompile(`(?s)"` + e.Key + `",(.*?),`).FindStringSubmatch(plugin)
			if bind == nil {
				t.Errorf("%s: not bound in Plugin.cs", e.Key)
				continue
			}
			var def []string
			for _, m := range regexp.MustCompile(`MomentKind\.(\w+)`).FindAllStringSubmatch(bind[1], -1) {
				def = append(def, m[1])
			}
			if sorted(def) != sorted(strings.Split(e.Default, ",")) {
				t.Errorf("%s: the mod's default is %v, defaults.cfg says %s", e.Key, def, e.Default)
			}
		}
	}
	if found != 3 {
		t.Errorf("%d settings choose effects, want 3", found)
	}
}
