// Package cardanim writes card animations (.tcganim): every frame of a moving card picture already in the graphics card's own
// format, so the game only unpacks and copies bytes (mod: Runtime/CardAnimations). One file per animation:
//
//	"TCGA", then little-endian int32: version, width, height, format (1 = BC1, 3 = BC3), mip levels, frames, bytes per frame,
//	then float32 frames per second, zeros up to HeaderSize; then the frames one after another, each its whole mip chain
//	(largest first), rows bottom-up as Unity keeps them, deflated on its own; then each frame's deflated length (int32).
package cardanim

import (
	"bufio"
	"bytes"
	"compress/flate"
	"encoding/binary"
	"errors"
	"fmt"
	"image"
	"io"
	"math"
	"math/bits"
	"os"
	"path"
	"runtime"
	"strings"
	"sync"
)

const (
	Version    = 2
	HeaderSize = 64
	BC1        = 1 // no transparency, 8 bytes per 4×4 block
	BC3        = 3 // with transparency, 16 bytes per 4×4 block
	MaxSide    = 4096
	MaxFPS     = 60 // these two are the mod's limits as well (Runtime/CardAnimations)

	// Ext is the file type of card animations.
	Ext = ".tcganim"
)

// IsFile reports whether a file name is a card animation's.
func IsFile(name string) bool { return strings.EqualFold(path.Ext(name), Ext) }

// Check reports what is wrong with an animation file the game can't play: not one at all, another format version, or not all
// of it there (the frames' lengths at the end must account for the whole file).
func Check(file string) error {
	f, err := os.Open(file)
	if err != nil {
		return err
	}
	defer f.Close()
	damaged := errors.New("damaged, or not a card animation")
	head := make([]byte, HeaderSize)
	if _, err := io.ReadFull(f, head); err != nil || string(head[:4]) != "TCGA" {
		return damaged
	}
	if v := binary.LittleEndian.Uint32(head[4:]); v != Version {
		return fmt.Errorf("made by another version of TCG Studio (format %d, this one uses %d)", v, Version)
	}
	st, err := f.Stat()
	if err != nil {
		return err
	}
	frames := int64(binary.LittleEndian.Uint32(head[24:]))
	table := st.Size() - 4*frames
	if frames < 1 || table < HeaderSize {
		return damaged
	}
	lengths := make([]byte, 4*frames)
	if _, err := f.ReadAt(lengths, table); err != nil {
		return err
	}
	end := int64(HeaderSize)
	for ; len(lengths) > 0; lengths = lengths[4:] {
		end += int64(binary.LittleEndian.Uint32(lengths))
	}
	if end != table {
		return damaged
	}
	return nil
}

// MipLevels is the length of the full mip chain (down to 1×1).
func MipLevels(w, h int) int { return bits.Len(uint(max(w, h))) }

// FrameSize is the bytes one frame takes with all its mip levels, unpacked.
func FrameSize(w, h, format, mips int) int {
	block, n := 8, 0
	if format == BC3 {
		block = 16
	}
	for i := 0; i < mips; i++ {
		n += ((max(1, w>>i) + 3) / 4) * ((max(1, h>>i) + 3) / 4) * block
	}
	return n
}

// Writer writes an animation frame by frame.
type Writer struct {
	out                *bufio.Writer
	w, h, format, mips int
	count              int
	lengths            []byte // the table at the end: one int32 per frame written
	packed             bytes.Buffer
	deflate            *flate.Writer
}

// NewWriter starts an animation of count frames of w × h pixels (each a multiple of 4). Transparency is only kept with BC3.
func NewWriter(out io.Writer, w, h, format int, fps float32, count int) (*Writer, error) {
	switch {
	case format != BC1 && format != BC3:
		return nil, fmt.Errorf("unknown animation format %d", format)
	case count < 1 || !(fps > 0 && fps <= MaxFPS):
		return nil, fmt.Errorf("an animation needs frames and a speed up to %d (got %d at %g per second)", MaxFPS, count, fps)
	case w < 4 || h < 4 || w > MaxSide || h > MaxSide || w%4 != 0 || h%4 != 0:
		return nil, fmt.Errorf("frames must be a multiple of 4 pixels wide and high, up to %d (got %d×%d)", MaxSide, w, h)
	}
	aw := &Writer{out: bufio.NewWriterSize(out, 1<<20), w: w, h: h, format: format, mips: MipLevels(w, h), count: count}
	var err error
	if aw.deflate, err = flate.NewWriter(&aw.packed, flate.BestCompression); err != nil {
		return nil, err
	}
	head := make([]byte, HeaderSize)
	copy(head, "TCGA")
	for k, v := range []int{Version, w, h, format, aw.mips, count, FrameSize(w, h, format, aw.mips)} {
		binary.LittleEndian.PutUint32(head[4+4*k:], uint32(v))
	}
	binary.LittleEndian.PutUint32(head[32:], math.Float32bits(fps))
	_, err = aw.out.Write(head)
	return aw, err
}

// Add writes the next frame (its top-left at 0,0).
func (aw *Writer) Add(img *image.NRGBA) error {
	if size := img.Bounds().Size(); size.X != aw.w || size.Y != aw.h {
		return fmt.Errorf("frame %d is %d×%d, the animation %d×%d", aw.written()+1, size.X, size.Y, aw.w, aw.h)
	}
	if aw.written() >= aw.count {
		return fmt.Errorf("more than the %d frames announced", aw.count)
	}
	aw.packed.Reset()
	aw.deflate.Reset(&aw.packed)
	if _, err := aw.deflate.Write(EncodeFrame(img, aw.format, aw.mips)); err != nil {
		return err
	}
	if err := aw.deflate.Close(); err != nil {
		return err
	}
	aw.lengths = binary.LittleEndian.AppendUint32(aw.lengths, uint32(aw.packed.Len()))
	_, err := aw.out.Write(aw.packed.Bytes())
	return err
}

func (aw *Writer) written() int { return len(aw.lengths) / 4 }

// Close finishes the animation (the file underneath stays open).
func (aw *Writer) Close() error {
	if aw.written() != aw.count {
		return fmt.Errorf("%d of %d frames written", aw.written(), aw.count)
	}
	if _, err := aw.out.Write(aw.lengths); err != nil {
		return err
	}
	return aw.out.Flush()
}

// EncodeFrame compresses one picture with its mip chain, rows bottom-up.
func EncodeFrame(img *image.NRGBA, format, mips int) []byte {
	level := flipped(img)
	var out []byte
	for i := 0; i < mips; i++ {
		if i > 0 {
			level = half(level)
		}
		out = append(out, encodeLevel(level, format)...)
	}
	return out
}

func flipped(img *image.NRGBA) *image.NRGBA {
	w, h := img.Bounds().Dx(), img.Bounds().Dy()
	out := image.NewNRGBA(image.Rect(0, 0, w, h))
	for y := 0; y < h; y++ {
		copy(out.Pix[y*out.Stride:], img.Pix[(h-1-y)*img.Stride:(h-1-y)*img.Stride+w*4])
	}
	return out
}

// half averages 2×2 pixels, colour weighted by alpha so transparent pixels don't bleed into the edge.
func half(src *image.NRGBA) *image.NRGBA {
	sw, sh := src.Rect.Dx(), src.Rect.Dy()
	w, h := max(1, sw/2), max(1, sh/2)
	out := image.NewNRGBA(image.Rect(0, 0, w, h))
	for y := 0; y < h; y++ {
		for x := 0; x < w; x++ {
			var c [3]int
			a := 0
			for k := 0; k < 4; k++ {
				p := src.Pix[min(sh-1, y*2+k/2)*src.Stride+min(sw-1, x*2+k%2)*4:]
				a += int(p[3])
				for j := range c {
					c[j] += int(p[j]) * int(p[3])
				}
			}
			d := out.Pix[y*out.Stride+x*4:]
			if a > 0 {
				for j := range c {
					d[j] = byte((c[j] + a/2) / a)
				}
			}
			d[3] = byte((a + 2) / 4)
		}
	}
	return out
}

func encodeLevel(img *image.NRGBA, format int) []byte {
	w, h := img.Rect.Dx(), img.Rect.Dy()
	bw, bh := (w+3)/4, (h+3)/4
	size := 8
	if format == BC3 {
		size = 16
	}
	out := make([]byte, bw*bh*size)
	rows := make(chan int, bh)
	for y := 0; y < bh; y++ {
		rows <- y
	}
	close(rows)
	var wg sync.WaitGroup
	for n := min(bh, runtime.NumCPU()); n > 0; n-- {
		wg.Add(1)
		go func() {
			defer wg.Done()
			var px [16][4]byte
			for by := range rows {
				for bx := 0; bx < bw; bx++ {
					for i := range px {
						copy(px[i][:], img.Pix[min(h-1, by*4+i/4)*img.Stride+min(w-1, bx*4+i%4)*4:][:4])
					}
					b := out[(by*bw+bx)*size:][:size]
					if format == BC3 {
						encodeAlpha(&px, b)
						b = b[8:]
					}
					encodeColour(&px, b)
				}
			}
		}()
	}
	wg.Wait()
	return out
}

// encodeColour: the two end colours lie on the line the block's colours spread along most, then are fitted once more to the
// choices made with them (least squares), keeping whichever is closer.
func encodeColour(px *[16][4]byte, out []byte) {
	var mean [3]float64
	for _, p := range px {
		for j := range mean {
			mean[j] += float64(p[j]) / 16
		}
	}
	var cov [3][3]float64
	for _, p := range px {
		for i := range cov {
			for j := range cov {
				cov[i][j] += (float64(p[i]) - mean[i]) * (float64(p[j]) - mean[j])
			}
		}
	}
	axis := cov[0]
	for i := 1; i < 3; i++ {
		if cov[i][i] > dot(axis, axis)/math.Max(1e-9, math.Sqrt(dot(axis, axis))) {
			axis = cov[i]
		}
	}
	for n := 0; n < 6; n++ {
		var v [3]float64
		for i := range v {
			v[i] = dot(cov[i], axis)
		}
		l := math.Sqrt(dot(v, v))
		if l < 1e-9 {
			break
		}
		for i := range v {
			axis[i] = v[i] / l
		}
	}
	lo, hi := math.Inf(1), math.Inf(-1)
	for _, p := range px {
		t := dot([3]float64{float64(p[0]) - mean[0], float64(p[1]) - mean[1], float64(p[2]) - mean[2]}, axis)
		lo, hi = math.Min(lo, t), math.Max(hi, t)
	}
	var a, b [3]float64
	for i := range a {
		a[i], b[i] = mean[i]+axis[i]*hi, mean[i]+axis[i]*lo
	}
	c0, c1 := to565(a), to565(b)
	idx, err := choose(px, &c0, &c1)
	if a, b, ok := refit(px, idx); ok {
		d0, d1 := to565(a), to565(b)
		if i2, e2 := choose(px, &d0, &d1); e2 < err {
			c0, c1, idx = d0, d1, i2
		}
	}
	binary.LittleEndian.PutUint16(out, c0)
	binary.LittleEndian.PutUint16(out[2:], c1)
	binary.LittleEndian.PutUint32(out[4:], idx)
}

func dot(a, b [3]float64) float64 { return a[0]*b[0] + a[1]*b[1] + a[2]*b[2] }

func to565(c [3]float64) uint16 {
	q := func(v, top float64) uint16 { return uint16(math.Max(0, math.Min(top, math.Round(v*top/255)))) }
	return q(c[0], 31)<<11 | q(c[1], 63)<<5 | q(c[2], 31)
}

func from565(c uint16) [3]int {
	r, g, b := int(c>>11), int(c>>5&63), int(c&31)
	return [3]int{r<<3 | r>>2, g<<2 | g>>4, b<<3 | b>>2}
}

// choose orders the two colours for the four-colour mode (first > second) and picks the closest of the four for each pixel.
func choose(px *[16][4]byte, c0, c1 *uint16) (idx uint32, err int) {
	if *c0 < *c1 {
		*c0, *c1 = *c1, *c0
	}
	a, b := from565(*c0), from565(*c1)
	pal := [4][3]int{a, b}
	n := 4
	if *c0 == *c1 {
		n = 1 // equal colours mean the three-colour mode, whose fourth is transparent
	}
	for j := range a {
		pal[2][j], pal[3][j] = (2*a[j]+b[j]+1)/3, (a[j]+2*b[j]+1)/3
	}
	for i, p := range px {
		best, at := math.MaxInt, 0
		for k := 0; k < n; k++ {
			d := 0
			for j := 0; j < 3; j++ {
				e := int(p[j]) - pal[k][j]
				d += e * e
			}
			if d < best {
				best, at = d, k
			}
		}
		err += best
		idx |= uint32(at) << (2 * i)
	}
	return idx, err
}

func refit(px *[16][4]byte, idx uint32) (a, b [3]float64, ok bool) {
	weight := [4]float64{1, 0, 2.0 / 3, 1.0 / 3}
	var aa, ab, bb float64
	var ax, bx [3]float64
	for i, p := range px {
		s := weight[idx>>(2*i)&3]
		t := 1 - s
		aa, ab, bb = aa+s*s, ab+s*t, bb+t*t
		for j := range ax {
			ax[j] += s * float64(p[j])
			bx[j] += t * float64(p[j])
		}
	}
	det := aa*bb - ab*ab
	if math.Abs(det) < 1e-6 {
		return a, b, false
	}
	for j := range a {
		a[j] = (ax[j]*bb - bx[j]*ab) / det
		b[j] = (bx[j]*aa - ax[j]*ab) / det
	}
	return a, b, true
}

// encodeAlpha: eight steps between the block's highest and lowest alpha.
func encodeAlpha(px *[16][4]byte, out []byte) {
	hi, lo := 0, 255
	for _, p := range px {
		hi, lo = max(hi, int(p[3])), min(lo, int(p[3]))
	}
	out[0], out[1] = byte(hi), byte(lo)
	var idx uint64
	if hi > lo {
		for i, p := range px {
			step := ((hi-int(p[3]))*7 + (hi-lo)/2) / (hi - lo) // 0 = highest … 7 = lowest
			code := step + 1
			if step == 0 {
				code = 0
			} else if step == 7 {
				code = 1
			}
			idx |= uint64(code) << (3 * i)
		}
	}
	for i := 0; i < 6; i++ {
		out[2+i] = byte(idx >> (8 * i))
	}
}
