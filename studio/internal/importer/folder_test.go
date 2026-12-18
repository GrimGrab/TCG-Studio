package importer

import (
	"context"
	"image"
	"image/jpeg"
	"image/png"
	"os"
	"path/filepath"
	"slices"
	"strings"
	"testing"

	"tcgstudio/internal/project"
	"tcgstudio/internal/setfmt"
)

func writeImage(t *testing.T, path string, w, h int) {
	t.Helper()
	if err := os.MkdirAll(filepath.Dir(path), 0o755); err != nil {
		t.Fatal(err)
	}
	f, err := os.Create(path)
	if err != nil {
		t.Fatal(err)
	}
	defer f.Close()
	img := image.NewNRGBA(image.Rect(0, 0, w, h))
	if filepath.Ext(path) == ".jpg" {
		err = jpeg.Encode(f, img, nil)
	} else {
		err = png.Encode(f, img)
	}
	if err != nil {
		t.Fatal(err)
	}
}

// A folder with rarity subfolders, top-level images, a logo, a landscape image and a cards.csv imports as one set.
func TestFolderImport(t *testing.T) {
	dir := filepath.Join(t.TempDir(), "Heroines of Marvel")
	writeImage(t, filepath.Join(dir, "1 Common", "001 Captain Marvel.png"), 500, 700)
	writeImage(t, filepath.Join(dir, "1 Common", "002_Spider-Woman.jpg"), 500, 700)
	writeImage(t, filepath.Join(dir, "2 Shiny", "Black Widow.png"), 700, 500) // landscape, no number, unknown rarity word
	writeImage(t, filepath.Join(dir, "3 Legendary", "010 Storm.png"), 500, 700)
	writeImage(t, filepath.Join(dir, "Wasp.png"), 300, 700) // off-shape, top level
	writeImage(t, filepath.Join(dir, "logo.png"), 200, 100)
	if err := os.WriteFile(filepath.Join(dir, "notes.txt"), []byte("x"), 0o644); err != nil {
		t.Fatal(err)
	}
	csv := "\xef\xbb\xbfFile;Name;Rarity;Price\n002_Spider-Woman.jpg;Jessica Drew;Rare;$1,50\nWasp;;Epic;\nmissing.png;Nobody;;\n"
	if err := os.WriteFile(filepath.Join(dir, "cards.csv"), []byte(csv), 0o644); err != nil {
		t.Fatal(err)
	}

	pv, err := ScanFolder(dir, Options{})
	if err != nil {
		t.Fatal(err)
	}
	if pv.ProjectID != "img-heroines-of-marvel" || pv.Cards != 5 || !pv.Logo || !pv.CSV || pv.CSVRows != 3 || pv.CSVMatched != 2 ||
		!slices.Equal(pv.Unmatched, []string{"missing.png"}) || pv.Rotated != 1 || pv.OffShape != 1 || len(pv.Skipped) != 1 {
		t.Fatalf("preview: %+v", pv)
	}

	ws := project.Workspace{Root: t.TempDir(), Library: project.LibraryDir(t.TempDir())}
	p, err := folderSource{}.Import(context.Background(), ws, dir, folderSource{}.DefaultOptions(), func(Progress) {})
	if err != nil {
		t.Fatal(err)
	}
	type want struct{ id, number, name, rarity, src string }
	var got []want
	for _, c := range p.Set.Cards {
		got = append(got, want{c.ID, c.Number, c.Name, c.Rarity, p.Meta.Cards[c.ID].SrcRarity})
	}
	// File name = name + id (numbers stay in the name by default); cards numbered in file-name order across subfolders.
	exp := []want{
		{"001-captain-marvel", "1", "001 Captain Marvel", "Common", "Common"},
		{"002-spider-woman", "2", "Jessica Drew", "Epic", "Rare"}, // CSV beats folder + file name; id stays the file's
		{"010-storm", "3", "010 Storm", "Legendary", "Legendary"},
		{"black-widow", "4", "Black Widow", "Rare", "Shiny"}, // unknown "Shiny" = 2nd of 5 rarities
		{"wasp", "5", "Wasp", "Epic", "Epic"},
	}
	if !slices.Equal(got, exp) {
		t.Fatalf("cards:\n got %v\nwant %v", got, exp)
	}
	if m := p.Meta.Cards["002-spider-woman"]; m.USD == nil || *m.USD != 1.5 {
		t.Errorf("price: %+v", m.USD)
	}
	if p.Meta.SourceDir != dir || !slices.Equal(p.Meta.RarityOrder, []string{"Common", "Shiny", "Legendary", "Rare", "Epic"}) {
		t.Errorf("meta: %q %v", p.Meta.SourceDir, p.Meta.RarityOrder)
	}
	for _, i := range p.Set.Validate(p.Folder, p.LibFolder) {
		if i.Level == "error" {
			t.Errorf("validation: %+v", i)
		}
	}
	// The landscape card was turned upright; the off-shape one kept its shape.
	shape := func(rel string) image.Config {
		path := filepath.Join(p.LibFolder, rel)
		if _, err := os.Stat(path); err != nil {
			path = filepath.Join(p.Folder, rel)
		}
		f, err := os.Open(path)
		if err != nil {
			t.Fatal(err)
		}
		defer f.Close()
		c, _, err := image.DecodeConfig(f)
		if err != nil {
			t.Fatal(err)
		}
		return c
	}
	if c := shape("images/black-widow.png"); c.Width >= c.Height {
		t.Errorf("landscape not rotated: %dx%d", c.Width, c.Height)
	}
	if c := shape("images/wasp.png"); c.Width != 300 || c.Height != 700 {
		t.Errorf("off-shape image changed: %dx%d", c.Width, c.Height)
	}

	// Refresh prices re-reads cards.csv.
	if err := os.WriteFile(filepath.Join(dir, "cards.csv"), []byte("file,price\n001 Captain Marvel.png,3\n"), 0o644); err != nil {
		t.Fatal(err)
	}
	if _, err := (folderSource{}).RefreshMeta(context.Background(), p); err != nil {
		t.Fatal(err)
	}
	if m := p.Meta.Cards["001-captain-marvel"]; m.USD == nil || *m.USD != 3 {
		t.Errorf("refreshed price: %+v", m.USD)
	}
}

// Names starting with a number stay whole by default; "Strip leading numbers" makes that number the card number.
func TestFolderStripNumbers(t *testing.T) {
	dir := filepath.Join(t.TempDir(), "Names")
	for _, f := range []string{"2099 Spider-Man.png", "3-D Man.png", "Abomination.png", "007.png"} {
		writeImage(t, filepath.Join(dir, f), 500, 700)
	}
	samples := func(opt Options) []FolderSample {
		pv, err := ScanFolder(dir, opt)
		if err != nil {
			t.Fatal(err)
		}
		return pv.Samples
	}
	if got, exp := samples(Options{}), []FolderSample{{"3-D Man.png", "1", "3-D Man"}, {"007.png", "2", "007"},
		{"2099 Spider-Man.png", "3", "2099 Spider-Man"}, {"Abomination.png", "4", "Abomination"}}; !slices.Equal(got, exp) {
		t.Errorf("whole names:\n got %v\nwant %v", got, exp)
	}
	if got, exp := samples(Options{StripNumbers: true}), []FolderSample{{"3-D Man.png", "3", "D Man"}, {"007.png", "007", "007"},
		{"2099 Spider-Man.png", "2099", "Spider-Man"}, {"Abomination.png", "2100", "Abomination"}}; !slices.Equal(got, exp) {
		t.Errorf("stripped:\n got %v\nwant %v", got, exp)
	}
}

func TestFolderRarity(t *testing.T) {
	f := folderRarityFunc([]string{"Bronze", "Silver", "Gold", "Diamond"}, DefaultFolderRarityMap())
	for in, want := range map[string]string{"": "Common", "Bronze": "Common", "Silver": "Rare", "Gold": "Epic", "Diamond": "Legendary",
		"uncommon": "Rare", "Super Rare": "Epic", "Secret Rare": "Legendary", "Base": "Common"} {
		if got := f(in); got != want {
			t.Errorf("%q → %s, want %s", in, got, want)
		}
	}
}

func TestFolderEmpty(t *testing.T) {
	if _, err := ScanFolder(t.TempDir(), Options{}); err == nil {
		t.Error("an empty folder should fail")
	}
}

// cards.csv can say which versions a card comes in and give a version its own picture; those pictures aren't cards.
func TestFolderVersions(t *testing.T) {
	dir := filepath.Join(t.TempDir(), "Versions")
	writeImage(t, filepath.Join(dir, "Storm.png"), 500, 700)
	writeImage(t, filepath.Join(dir, "Rogue.png"), 500, 700)
	writeImage(t, filepath.Join(dir, "Wasp.png"), 500, 700)
	writeImage(t, filepath.Join(dir, "alt", "storm silver.png"), 500, 700)
	writeImage(t, filepath.Join(dir, "storm_gold_holo.jpg"), 700, 500)
	csv := "file,versions,Silver,Gold foil image,Base\n" +
		"Storm.png,\"1st Edition; Silver, silver foil|Gold Foil\",storm silver,storm_gold_holo.jpg,Storm.png\n" +
		"Rogue.png,all,,missing.png,\n" +
		"Wasp,Normal;Shiny,,,\n"
	if err := os.WriteFile(filepath.Join(dir, "cards.csv"), []byte(csv), 0o644); err != nil {
		t.Fatal(err)
	}
	pv, err := ScanFolder(dir, Options{})
	if err != nil {
		t.Fatal(err)
	}
	// 3 cards (the pictures are not cards), the "alt" subfolder held only a picture so it isn't a rarity.
	if pv.Cards != 3 || pv.VersionCards != 2 || pv.VersionPictures != 2 || len(pv.Rarities) != 1 {
		t.Fatalf("preview: %+v", pv)
	}
	joined := strings.Join(pv.Warnings, "\n")
	for _, want := range []string{"Shiny", "missing.png", "Base picture column"} {
		if !strings.Contains(joined, want) {
			t.Errorf("warnings miss %q:\n%s", want, joined)
		}
	}

	ws := project.Workspace{Root: t.TempDir(), Library: project.LibraryDir(t.TempDir())}
	p, err := folderSource{}.Import(context.Background(), ws, dir, folderSource{}.DefaultOptions(), func(Progress) {})
	if err != nil {
		t.Fatal(err)
	}
	by := map[string]setfmt.Card{}
	for _, c := range p.Set.Cards {
		by[c.ID] = c
	}
	storm := by["storm"]
	if !slices.Equal(storm.Variants, []string{"FirstEdition", "Silver", "Silver_foil", "Gold_foil"}) {
		t.Errorf("storm versions: %v", storm.Variants)
	}
	if storm.VersionImages["Silver"] != "images/storm_silver.png" || storm.VersionImages["Gold_foil"] != "images/storm_gold_foil.png" || len(storm.VersionImages) != 2 {
		t.Errorf("storm pictures: %v", storm.VersionImages)
	}
	for _, rel := range storm.Images() {
		if _, err := os.Stat(filepath.Join(p.LibFolder, rel)); err != nil {
			t.Errorf("missing file %s", rel)
		}
	}
	if c := by["rogue"]; c.Variants != nil || c.VersionImages != nil {
		t.Errorf("rogue: %v %v", c.Variants, c.VersionImages)
	}
	if c := by["wasp"]; !slices.Equal(c.Variants, []string{"Base"}) {
		t.Errorf("wasp: %v", c.Variants)
	}
	for _, i := range p.Set.Validate(p.Folder, p.LibFolder) {
		if i.Level == "error" {
			t.Errorf("validation: %+v", i)
		}
	}
}

func TestParseVersion(t *testing.T) {
	for in, want := range map[string]string{"1st Edition": "FirstEdition", "first edition foil": "FirstEdition_foil",
		"Gold_foil": "Gold_foil", "FULL ART": "FullArt", "fullart holo": "FullArt_foil", "Normal": "Base", "Foil": "Base_foil",
		"non-foil": "Base", "ex": "EX"} {
		if got, ok := parseVersion(in); !ok || got != want {
			t.Errorf("%q → %q %v, want %q", in, got, ok, want)
		}
	}
	for _, in := range []string{"", "shiny", "price"} {
		if _, ok := parseVersion(in); ok {
			t.Errorf("%q should not be a version", in)
		}
	}
	for key, want := range map[string]string{"silver": "Silver", "goldfoil": "Gold_foil", "silverimage": "Silver", "image_gold": "Gold",
		"fullart": "FullArt", "fullartimage": "FullArt"} {
		if got, ok := versionColumn(key); !ok || got != want {
			t.Errorf("column %q → %q %v, want %q", key, got, ok, want)
		}
	}
	for _, key := range []string{"file", "name", "number", "rarity", "price", "foilprice", "foil", "artist", "text", "type", "versions"} {
		if _, ok := versionColumn(key); ok {
			t.Errorf("column %q should not be a version picture", key)
		}
	}
}

// A version picture that can't be read only loses that picture (reported apart from left-out cards); "variants" is
// another name for the versions column.
func TestFolderVersionPictureFails(t *testing.T) {
	dir := filepath.Join(t.TempDir(), "Broken")
	writeImage(t, filepath.Join(dir, "Storm.png"), 500, 700)
	if err := os.WriteFile(filepath.Join(dir, "storm gold.png"), []byte("not an image"), 0o644); err != nil {
		t.Fatal(err)
	}
	csv := "file,variants,gold\nStorm.png,Base;Gold,storm gold.png\n"
	if err := os.WriteFile(filepath.Join(dir, "cards.csv"), []byte(csv), 0o644); err != nil {
		t.Fatal(err)
	}
	ws := project.Workspace{Root: t.TempDir(), Library: project.LibraryDir(t.TempDir())}
	var done string
	p, err := folderSource{}.Import(context.Background(), ws, dir, folderSource{}.DefaultOptions(), func(pr Progress) {
		if pr.Stage == "done" {
			done = pr.Message
		}
	})
	if err != nil {
		t.Fatal(err)
	}
	if len(p.Set.Cards) != 1 {
		t.Fatalf("cards: %d", len(p.Set.Cards))
	}
	c := p.Set.Cards[0]
	if !slices.Equal(c.Variants, []string{"Base", "Gold"}) || c.VersionImages != nil {
		t.Errorf("card: %v %v", c.Variants, c.VersionImages)
	}
	if strings.Contains(done, "left out") || !strings.Contains(done, "1 version picture(s) failed") || !strings.Contains(done, "storm_gold.png") {
		t.Errorf("message: %q", done)
	}
}
