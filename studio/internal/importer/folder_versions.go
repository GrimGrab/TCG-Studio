package importer

import (
	"fmt"
	"path/filepath"
	"slices"
	"sort"
	"strings"

	"tcgstudio/internal/setfmt"
)

// ---------------------------------------------------------------- Image folder: card versions from cards.csv
// Two kinds of columns (player request):
//   - "versions" (also "variants"/"version"): the versions a card comes in, e.g. "1st Edition; Silver; Silver foil"
//     → the card's own set.json "variants" (empty or "all" = the set's list).
//   - a column named after a version ("Silver", "Gold foil", "1st Edition foil", "Silver image"…): that version's own
//     picture, a file in the folder → the card's "versionImages". Files named there are pictures of a card, not cards.

// versionPic is a version's own picture found in the folder.
type versionPic struct {
	Path   string
	Aspect float64 // like cardIn.Aspect
}

// allVersions lists the 12 version keys in the game's spelling and grid order (Base, Base_foil, FirstEdition, …).
func allVersions() []string {
	var out []string
	for _, b := range setfmt.Borders {
		out = append(out, b, b+"_foil")
	}
	return out
}

// parseVersion reads a version name the way players write it ("1st Edition", "silver foil", "Gold_foil", "FullArt",
// "Normal", "Foil") and returns the game's key ("FirstEdition", "Silver_foil", …).
func parseVersion(s string) (string, bool) {
	k := strings.ToLower(strings.NewReplacer(" ", "", "_", "", "-", "", ".", "").Replace(strings.TrimSpace(s)))
	if k == "" {
		return "", false
	}
	if k == "nonfoil" {
		k = "base"
	}
	foil := false
	for _, suf := range []string{"foil", "holo"} {
		if t, ok := strings.CutSuffix(k, suf); ok {
			k, foil = t, true
			break
		}
	}
	var border string
	switch k {
	case "", "base", "normal", "regular", "standard":
		border = "Base"
	case "firstedition", "1stedition", "1sted", "1st", "first", "1ed":
		border = "FirstEdition"
	case "silver":
		border = "Silver"
	case "gold":
		border = "Gold"
	case "ex":
		border = "EX"
	case "fullart", "full":
		border = "FullArt"
	default:
		return "", false
	}
	if k == "" && !foil {
		return "", false
	}
	if foil {
		return border + "_foil", true
	}
	return border, true
}

// versionColumn tells whether a cards.csv header (lower case, no spaces) names a version's picture: "silver",
// "goldfoil", "1stedition_foil", "silverimage", "image_gold"… Returns the version key.
func versionColumn(key string) (string, bool) {
	if key == "foil" || key == "foilprice" { // the foil price, not a picture
		return "", false
	}
	k := key
	for _, w := range []string{"image", "img", "picture", "pic", "art"} {
		if t := strings.TrimLeft(strings.TrimPrefix(k, w), "_-:"); t != k && t != "" {
			k = t
			break
		}
		if t := strings.TrimRight(strings.TrimSuffix(k, w), "_-:"); t != k && t != "" {
			k = t
			break
		}
	}
	return parseVersion(k)
}

// parseVersionList reads a "versions" cell: names split by ; , | / or +. Returns the keys in grid order (nil = all 12 or
// "all"/empty, i.e. follow the set) and the names it didn't know.
func parseVersionList(cell string) (keys []string, unknown []string) {
	cell = strings.TrimSpace(cell)
	if cell == "" || strings.EqualFold(cell, "all") {
		return nil, nil
	}
	on := map[string]bool{}
	for _, part := range strings.FieldsFunc(cell, func(r rune) bool { return strings.ContainsRune(";,|/+", r) }) {
		if strings.TrimSpace(part) == "" {
			continue
		}
		if k, ok := parseVersion(part); ok {
			on[k] = true
		} else {
			unknown = append(unknown, strings.TrimSpace(part))
		}
	}
	for _, k := range allVersions() {
		if on[k] {
			keys = append(keys, k)
		}
	}
	if len(keys) == len(allVersions()) {
		keys = nil
	}
	return keys, unknown
}

// rowVersions is what one cards.csv row says about versions: its versions list and its picture per version (file
// values as written in the row).
type rowVersions struct {
	versions []string
	pictures map[string]string // version key → file as written
}

// csvVersions reads the version columns of every row; problems become preview warnings.
type csvVersions struct {
	rows     []rowVersions
	unknown  []string // version names nobody knows (each once)
	baseCols bool     // a "Base" picture column: the base picture is the row's own file
}

func readCSVVersions(rows []map[string]string) csvVersions {
	var out csvVersions
	seen := map[string]bool{}
	for _, r := range rows {
		var rv rowVersions
		for key, val := range r {
			val = strings.TrimSpace(val)
			switch {
			case key == "versions": // also "variants"/"version" (readCardsCSV's aliases)
				var unk []string
				rv.versions, unk = parseVersionList(val)
				for _, u := range unk {
					if !seen[strings.ToLower(u)] {
						seen[strings.ToLower(u)] = true
						out.unknown = append(out.unknown, u)
					}
				}
			case val == "":
			default:
				v, ok := versionColumn(key)
				if !ok {
					continue
				}
				if v == "Base" {
					out.baseCols = true
					continue
				}
				if rv.pictures == nil {
					rv.pictures = map[string]string{}
				}
				rv.pictures[v] = val
			}
		}
		out.rows = append(out.rows, rv)
	}
	return out
}

// folderIndex finds an image in the folder by its path in the folder, its file name, or its name without extension.
type folderIndex struct {
	byRel, byBase, bySte map[string]folderFile
}

func newFolderIndex(files []folderFile) folderIndex {
	ix := folderIndex{byRel: map[string]folderFile{}, byBase: map[string]folderFile{}, bySte: map[string]folderFile{}}
	for _, f := range files {
		rel := strings.ToLower(filepath.ToSlash(f.rel))
		base := strings.ToLower(filepath.Base(f.rel))
		stem := strings.TrimSuffix(base, filepath.Ext(base))
		ix.byRel[rel] = f
		if _, ok := ix.byBase[base]; !ok {
			ix.byBase[base] = f
		}
		if _, ok := ix.bySte[stem]; !ok {
			ix.bySte[stem] = f
		}
	}
	return ix
}

// find returns the image a cards.csv cell names: its path in the folder, its file name, or its name without extension.
func (ix folderIndex) find(name string) (string, bool) {
	n := strings.ToLower(filepath.ToSlash(strings.TrimSpace(name)))
	if f, ok := ix.byRel[n]; ok {
		return f.path, true
	}
	if f, ok := ix.byBase[n]; ok {
		return f.path, true
	}
	if f, ok := ix.bySte[n]; ok {
		return f.path, true
	}
	return "", false
}

// versionPictures resolves the rows' version pictures against the folder. Returns per row the pictures found, the set of
// files that are version pictures (so they aren't cards; a file that is also some row's own card file stays a card), and
// the values no file was found for.
func versionPictures(ix folderIndex, rows []map[string]string, cv csvVersions) (per []map[string]versionPic, pics map[string]bool, missing []string) {
	cardFiles := map[string]bool{}
	for _, r := range rows {
		if p, ok := ix.find(r["file"]); ok {
			cardFiles[strings.ToLower(p)] = true
		}
	}
	pics = map[string]bool{}
	per = make([]map[string]versionPic, len(rows))
	for i, rv := range cv.rows {
		for _, v := range sortedVersionKeys(rv.pictures) {
			name := rv.pictures[v]
			p, ok := ix.find(name)
			if !ok {
				missing = append(missing, name)
				continue
			}
			vp := versionPic{Path: p}
			if fit, _, ok := folderShape(p); ok {
				vp.Aspect = fit
			}
			if per[i] == nil {
				per[i] = map[string]versionPic{}
			}
			per[i][v] = vp
			if !cardFiles[strings.ToLower(p)] {
				pics[strings.ToLower(p)] = true
			}
		}
	}
	return per, pics, missing
}

func sortedVersionKeys[T any](m map[string]T) []string {
	keys := make([]string, 0, len(m))
	for k := range m {
		keys = append(keys, k)
	}
	order := map[string]int{}
	for i, k := range allVersions() {
		order[k] = i
	}
	sort.Slice(keys, func(i, j int) bool { return order[keys[i]] < order[keys[j]] })
	return keys
}

// versionWarnings are the preview's notes about the version columns.
func versionWarnings(cv csvVersions, missing []string, offList []string) []string {
	var w []string
	if len(cv.unknown) > 0 {
		w = append(w, fmt.Sprintf("cards.csv names version(s) Studio doesn't know: %s — use Base, 1st Edition, Silver, Gold, EX or Full Art, with “foil” for the foil one",
			strings.Join(firstN(cv.unknown, 6), ", ")))
	}
	if len(missing) > 0 {
		w = append(w, fmt.Sprintf("%d version picture(s) in cards.csv aren't in the folder: %s", len(missing), strings.Join(firstN(missing, 6), ", ")))
	}
	if cv.baseCols {
		w = append(w, "cards.csv has a Base picture column: the Base version always shows the card's own file (the file column), so that column is left out")
	}
	if len(offList) > 0 {
		w = append(w, fmt.Sprintf("%d card(s) have a picture for a version they don't come in (it's kept, but only shows if you switch that version on): %s",
			len(offList), strings.Join(firstN(offList, 6), ", ")))
	}
	return w
}

func firstN(list []string, n int) []string {
	if len(list) <= n {
		return list
	}
	return append(append([]string{}, list[:n]...), "…")
}

// allows reports whether a card's versions list (nil = all) includes v.
func allows(versions []string, v string) bool {
	return len(versions) == 0 || slices.Contains(versions, v)
}
