package modconfig

import (
	"os"
	"path/filepath"
	"strings"
	"testing"
)

// A setting that takes several of its options (the mod's hit moments) accepts a list, and only of those options.
func TestListOfOptions(t *testing.T) {
	p := filepath.Join(t.TempDir(), FileName)
	if err := os.WriteFile(p, defaultsCfg, 0o644); err != nil {
		t.Fatal(err)
	}
	for v, ok := range map[string]bool{"GoldenBurst, Supernova": true, "None": true, "Meteor": true, "GoldenBurst, Bubbles": false, "Dragon, LuckyReels, Vault, Blacksmith, Constellation, RarityClimb, FiveColors": true, "": false} {
		_, err := SetMany(p, [][3]string{{"Hit moments", "HitEffectsGood", v}})
		if (err == nil) != ok {
			t.Errorf("%q: got error %v", v, err)
		}
	}
	if _, err := SetMany(p, [][3]string{{"MTG - AI deck", "AiDeckStyle", "Random, Sealed"}}); err == nil {
		t.Error("a setting with one value took a list")
	}
}

// After an update the file still has the options of the mod version that wrote it, until the game starts again: new ones can
// be saved all the same.
func TestOptionsNewerThanTheFile(t *testing.T) {
	p := filepath.Join(t.TempDir(), FileName)
	old := strings.ReplaceAll(string(defaultsCfg), "Supernova, Portal, TidalWave, TimeStop, Blossom, Decrypt, ThousandCuts, Summoning, Fireworks, Dragon, LuckyReels, Vault, Blacksmith, Constellation, RarityClimb, FiveColors", "Supernova")
	if old == string(defaultsCfg) {
		t.Fatal("the test's older file is the same as the current one")
	}
	if err := os.WriteFile(p, []byte(old), 0o644); err != nil {
		t.Fatal(err)
	}
	if _, err := SetMany(p, [][3]string{{"Hit moments", "HitEffectsJackpot", "Supernova, Dragon, LuckyReels, Vault, Blacksmith, Constellation, RarityClimb, FiveColors"}}); err != nil {
		t.Error(err)
	}
}
