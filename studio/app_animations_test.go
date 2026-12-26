package main

import (
	"bytes"
	"encoding/base64"
	"os"
	"path/filepath"
	"strings"
	"testing"

	"tcgstudio/internal/cardanim"
	"tcgstudio/internal/setfmt"
	"tcgstudio/internal/setups"
)

// An animation is sent frame by frame, ends up with the set's shared files under a name of its own, and leaves nothing behind
// when it is broken off.
func TestMakeCardAnimation(t *testing.T) {
	tmp := t.TempDir()
	t.Setenv("TMP", tmp) // where the unfinished file is kept
	t.Setenv("TEMP", tmp)
	t.Setenv("TMPDIR", tmp)
	home := setups.Home{Root: t.TempDir()}
	if _, err := home.Ensure("1.0"); err != nil {
		t.Fatal(err)
	}
	a := &App{settings: Settings{Workspace: home.Root}}
	p, err := a.ws().Create("dom", "Dominaria")
	if err != nil {
		t.Fatal(err)
	}
	unfinished := func() int {
		files, _ := os.ReadDir(tmp)
		return len(files)
	}
	const w, h = 8, 12
	frame := func(v byte) string { return base64.StdEncoding.EncodeToString(bytes.Repeat([]byte{v, 0, 0, 255}, w*h)) }
	start := func() {
		t.Helper()
		if err := a.StartCardAnimation("dom", "my cat.gif", w, h, 15, 2, false); err != nil {
			t.Fatal(err)
		}
	}
	make2 := func(v byte) (string, []byte) {
		t.Helper()
		start()
		for i := byte(0); i < 2; i++ {
			if err := a.AddCardAnimationFrame(frame(v + i)); err != nil {
				t.Fatal(err)
			}
		}
		rel, err := a.FinishCardAnimation()
		if err != nil {
			t.Fatal(err)
		}
		b, err := os.ReadFile(p.ImagePath(rel))
		if err != nil {
			t.Fatal(err)
		}
		return rel, b
	}

	one, first := make2(10)
	two, second := make2(200)
	if one != "images/my_cat.tcganim" || two == one {
		t.Fatalf("names %q and %q", one, two)
	}
	if again, _ := os.ReadFile(p.ImagePath(one)); !bytes.Equal(again, first) || bytes.Equal(first, second) {
		t.Error("the second animation touched the first")
	}
	if err := cardanim.Check(p.ImagePath(one)); err != nil {
		t.Error(err)
	}
	if n := unfinished(); n != 0 {
		t.Errorf("%d temporary files left", n)
	}

	start()
	if a.AddCardAnimationFrame("AAAA") == nil || a.AddCardAnimationFrame(frame(1)) == nil {
		t.Error("went on after a frame of the wrong size")
	}
	start()
	if err := a.AddCardAnimationFrame(frame(1)); err != nil {
		t.Fatal(err)
	}
	if _, err := a.FinishCardAnimation(); err == nil {
		t.Error("finished with a frame missing")
	}
	start()
	a.CancelCardAnimation()
	if n := unfinished(); n != 0 {
		t.Errorf("%d temporary files left after breaking off", n)
	}

	// A copy that stopped halfway, and one that is no animation.
	for name, b := range map[string][]byte{"half": first[:len(first)/2], "short": first[:len(first)-1], "other": []byte("GIF89a"), "empty": nil} {
		f := filepath.Join(t.TempDir(), "x.tcganim")
		if err := os.WriteFile(f, b, 0o644); err != nil {
			t.Fatal(err)
		}
		if cardanim.Check(f) == nil {
			t.Errorf("%s file passed the check", name)
		}
	}

	// The set's checks name an animation the game can't play.
	old := filepath.Join(filepath.Dir(p.ImagePath(one)), "old.tcganim")
	if err := os.WriteFile(old, append([]byte("TCGA\x01\x00\x00\x00"), first[8:]...), 0o644); err != nil {
		t.Fatal(err)
	}
	p.Set.Cards = []setfmt.Card{{ID: "1", Name: "One", Animation: one, VersionAnimations: map[string]string{"Gold": "images/old.tcganim", "EX": "images/gone.tcganim", "Silver": ""}}}
	var got []string
	for _, i := range p.Set.Validate(p.LibFolder) {
		if strings.Contains(i.Message, "animation") {
			got = append(got, i.Message)
		}
	}
	if len(got) != 2 || !strings.Contains(got[0], "EX animation not found") || !strings.Contains(got[1], "format 1") {
		t.Errorf("checks say %q", got)
	}
}
