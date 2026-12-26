package project

import (
	"encoding/json"
	"path"
	"regexp"
	"sort"
	"strconv"
	"strings"
	"time"

	"tcgstudio/internal/cardanim"
	"tcgstudio/internal/fontname"
	"tcgstudio/internal/fsutil"
)

// FreshName gives a set file a new name ("images/x_texture.png" → "images/x_texture.v<time>.png"; an earlier ".v…" mark is
// replaced): the game keeps reading the file set.json names until the set is saved with the new one, so nothing changes in
// the game before Save. Older versions stay until the Storage page deletes unused files.
func FreshName(rel string) string {
	ext := path.Ext(rel)
	base := freshMark.ReplaceAllString(strings.TrimSuffix(rel, ext), "")
	return base + ".v" + strconv.FormatInt(time.Now().UnixMilli(), 36) + ext
}

var freshMark = regexp.MustCompile(`\.v[0-9a-z]+$`)

// ImplicitFiles are used by name without being referenced (the art generator's default set icon).
var ImplicitFiles = []string{"images/set_icon.svg", "images/set_icon.png"}

// IsRelFile reports whether s looks like a relative path to a set file ("images/1.jpg").
func IsRelFile(s string) bool {
	if s == "" || strings.ContainsAny(s, ":\\") || strings.HasPrefix(s, "/") || !strings.Contains(s, "/") {
		return false
	}
	for _, part := range strings.Split(s, "/") {
		if part == "" || part == "." || part == ".." {
			return false
		}
	}
	return fsutil.IsImage(s) || cardanim.IsFile(s) || fontname.IsFont(s) // fonts: the pack/box editor's text layers
}

// Files lists every file the set refers to, as relative paths (each once, sorted): set.json's card images, card back and
// pack/box art; every file path in studio.json (pack art editor layers and bases, product photos, Smart-art parts); and
// the set icon the art generator picks up by name when it exists. Storage's unused files and setup export use it, so a
// file the set needs is never left behind or deleted.
func (p *Project) Files() []string {
	seen := map[string]bool{}
	add := func(rel string) {
		if IsRelFile(rel) {
			seen[rel] = true
		}
	}
	add(p.Set.CardBack)
	for _, c := range p.Set.Cards {
		for _, img := range c.Images() {
			add(img)
		}
	}
	for _, pk := range p.Set.Packs {
		add(pk.PackTexture)
		add(pk.PackIcon)
		add(pk.BoxTexture)
		add(pk.BoxIcon)
	}
	if p.Meta != nil {
		if b, err := json.Marshal(p.Meta); err == nil {
			var v any
			if json.Unmarshal(b, &v) == nil {
				fsutil.WalkStrings(v, add)
			}
		}
	}
	for _, rel := range ImplicitFiles {
		if fsutil.Exists(p.ImagePath(rel)) {
			seen[rel] = true
		}
	}
	out := make([]string, 0, len(seen))
	for rel := range seen {
		out = append(out, rel)
	}
	sort.Strings(out)
	return out
}

// RepointFiles rewrites every reference to a file in set.json and studio.json through to (rel → new rel; unchanged when
// to returns rel). The caller saves the project.
func (p *Project) RepointFiles(to func(rel string) string) {
	re := func(s *string) {
		if IsRelFile(*s) {
			*s = to(*s)
		}
	}
	re(&p.Set.CardBack)
	for i := range p.Set.Cards {
		p.Set.Cards[i].RepointImages(re)
	}
	for i := range p.Set.Packs {
		pk := &p.Set.Packs[i]
		re(&pk.PackTexture)
		re(&pk.PackIcon)
		re(&pk.BoxTexture)
		re(&pk.BoxIcon)
	}
	if p.Meta == nil {
		return
	}
	b, err := json.Marshal(p.Meta)
	if err != nil {
		return
	}
	var v any
	if json.Unmarshal(b, &v) != nil {
		return
	}
	v = fsutil.MapStrings(v, func(s string) string {
		if IsRelFile(s) {
			return to(s)
		}
		return s
	})
	if nb, err := json.Marshal(v); err == nil {
		var m Meta
		if json.Unmarshal(nb, &m) == nil {
			*p.Meta = m
		}
	}
}
