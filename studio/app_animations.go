package main

import (
	"encoding/base64"
	"errors"
	"fmt"
	"image"
	"os"
	"path/filepath"
	"strings"
	"sync"

	"github.com/wailsapp/wails/v2/pkg/runtime"

	"tcgstudio/internal/cardanim"
	"tcgstudio/internal/fsutil"
)

// Card animations: the page reads the player's GIF, WebP, video or pictures (the browser has the decoders), fits the frames to
// the card and sends them here one by one; Studio compresses them into one file for the game (internal/cardanim).

// cardArtFilters: what the page can read (frontend/src/lib/cardAnimation.ts).
var cardArtFilters = []runtime.FileFilter{{
	DisplayName: "Pictures, animations and videos (*.gif;*.webp;*.png;*.apng;*.avif;*.jpg;*.jpeg;*.mp4;*.m4v;*.webm;*.mov)",
	Pattern:     "*.gif;*.webp;*.png;*.apng;*.avif;*.jpg;*.jpeg;*.mp4;*.m4v;*.webm;*.mov",
}}

// maxAnimationSource: the page holds the picked files in memory.
const maxAnimationSource = 500 << 20

// PickedFile is a file the user chose, for the page to read at /picked/<id>.
type PickedFile struct {
	ID   string `json:"id"`
	Name string `json:"name"`
}

// PickCardArt lets the user choose a card's art: a picture, or what to make an animation from (one animated file or video, or
// a picture per frame); none when cancelled.
// Not a file input on the page: the browser's own file dialog can end Studio when it closes (Wails exits when the
// window, still disabled by that dialog, can't take the focus back).
func (a *App) PickCardArt() ([]PickedFile, error) {
	files, err := runtime.OpenMultipleFilesDialog(a.ctx, runtime.OpenDialogOptions{Title: "Choose a picture, animation or video", Filters: cardArtFilters})
	if err != nil || len(files) == 0 {
		return []PickedFile{}, err
	}
	out := make([]PickedFile, len(files))
	var total int64
	for i, f := range files {
		st, err := os.Stat(f)
		if err != nil {
			return nil, err
		}
		out[i] = PickedFile{ID: picked.add(f), Name: filepath.Base(f)}
		total += st.Size()
	}
	if total > maxAnimationSource {
		return nil, fmt.Errorf("that is %d MB: pick up to %d MB (cut a long video first)", total>>20, maxAnimationSource>>20)
	}
	return out, nil
}

// AddPickedCardImage adds a picture chosen with PickCardArt as card art (addCardImage) and returns its relative path.
func (a *App) AddPickedCardImage(id, pickedID string) (string, error) {
	file := picked.path(pickedID)
	if file == "" {
		return "", errors.New("that file isn't available any more: choose it again")
	}
	return a.addCardImage(id, file)
}

// animJob is the animation being made: one at a time, in a temporary file until it is finished.
type animJob struct {
	sync.Mutex
	set, name string
	w, h      int
	file      *os.File
	out       *cardanim.Writer
}

func (j *animJob) drop() {
	if j.file != nil {
		j.file.Close()
		os.Remove(j.file.Name())
	}
	j.file, j.out = nil, nil
}

// StartCardAnimation begins an animation for project id, named after the file it is made from. see-through: the frames
// have transparency (twice the size).
func (a *App) StartCardAnimation(id, name string, w, h int, fps float64, frames int, seeThrough bool) error {
	if _, err := a.loadProject(id); err != nil {
		return err
	}
	j := &a.anim
	j.Lock()
	defer j.Unlock()
	j.drop()
	f, err := os.CreateTemp("", "tcgstudio-*"+cardanim.Ext)
	if err != nil {
		return err
	}
	format := cardanim.BC1
	if seeThrough {
		format = cardanim.BC3
	}
	j.set, j.name, j.w, j.h, j.file = id, name, w, h, f
	if j.out, err = cardanim.NewWriter(f, w, h, format, float32(fps), frames); err != nil {
		j.drop()
	}
	return err
}

// AddCardAnimationFrame adds the next frame: its pixels (RGBA, top row first) as base64.
func (a *App) AddCardAnimationFrame(rgba string) error {
	j := &a.anim
	j.Lock()
	defer j.Unlock()
	if j.out == nil {
		return errors.New("no animation is being made")
	}
	b, err := base64.StdEncoding.DecodeString(rgba)
	if err == nil && len(b) != j.w*j.h*4 {
		err = errors.New("a frame arrived incomplete")
	}
	if err == nil {
		err = j.out.Add(&image.NRGBA{Pix: b, Stride: j.w * 4, Rect: image.Rect(0, 0, j.w, j.h)})
	}
	if err != nil {
		j.drop()
	}
	return err
}

// FinishCardAnimation stores the finished animation with the set's files under a name of its own and returns its relative
// path: the caller gives it to the card, and the set's Save puts it in the game.
func (a *App) FinishCardAnimation() (string, error) {
	j := &a.anim
	j.Lock()
	defer j.Unlock()
	if j.out == nil {
		return "", errors.New("no animation is being made")
	}
	defer j.drop()
	if err := j.out.Close(); err != nil {
		return "", err
	}
	if err := j.file.Close(); err != nil {
		return "", err
	}
	p, err := a.loadProject(j.set)
	if err != nil {
		return "", err
	}
	name := strings.TrimSuffix(filepath.Base(j.name), filepath.Ext(j.name)) + cardanim.Ext
	rel, dst := p.WriteTarget(freeImageName(p, name))
	if err := os.MkdirAll(filepath.Dir(dst), 0o755); err != nil {
		return "", err
	}
	return rel, fsutil.MoveFile(j.file.Name(), dst)
}

// CancelCardAnimation throws the unfinished animation away.
func (a *App) CancelCardAnimation() {
	a.anim.Lock()
	defer a.anim.Unlock()
	a.anim.drop()
}
