package unityfs

import (
	"bytes"
	"compress/flate"
	"encoding/binary"
	"image"
	"io"
	"math"
	"testing"

	"tcgstudio/internal/cardanim"
)

// What cardanim compresses must read back as the same picture with the decoder the game's own textures are read with.
func TestCardAnimationFrames(t *testing.T) {
	const w, h = 64, 88
	img := image.NewNRGBA(image.Rect(0, 0, w, h))
	for y := 0; y < h; y++ {
		for x := 0; x < w; x++ {
			p := img.Pix[y*img.Stride+x*4:]
			p[0], p[1], p[2], p[3] = byte(x*4), byte(y*2), byte(255-x*3), byte(255-y)
			if y < 8 { // the top is plain red: tells up from down
				p[0], p[1], p[2], p[3] = 255, 0, 0, 255
			}
		}
	}
	for _, f := range []struct{ anim, unity int }{{cardanim.BC1, FmtDXT1}, {cardanim.BC3, FmtDXT5}} {
		mips := cardanim.MipLevels(w, h)
		data := cardanim.EncodeFrame(img, f.anim, mips)
		if len(data) != cardanim.FrameSize(w, h, f.anim, mips) {
			t.Fatalf("format %d: %d bytes, FrameSize says %d", f.anim, len(data), cardanim.FrameSize(w, h, f.anim, mips))
		}
		got, err := decode(data, w, h, f.unity) // rows as stored or already turned upright: find out from the red top
		if err != nil {
			t.Fatal(err)
		}
		at := func(x, y int) []byte { return got.Pix[y*got.Stride+x*4:] }
		upright := at(30, 2)[0] > 240 && at(30, 2)[1] < 15 && at(30, 2)[2] < 15
		if !upright && !(at(30, h-3)[0] > 240 && at(30, h-3)[1] < 15) {
			t.Fatalf("format %d: the red top is at neither end", f.anim)
		}
		var sum float64
		for y := 0; y < h; y++ {
			for x := 0; x < w; x++ {
				gy := y
				if !upright {
					gy = h - 1 - y
				}
				a, b := img.Pix[y*img.Stride+x*4:], at(x, gy)
				n := 3
				if f.anim == cardanim.BC3 {
					n = 4
				} else if b[3] != 255 {
					t.Fatalf("BC1 pixel %d,%d is see-through", x, y)
				}
				for k := 0; k < n; k++ {
					d := float64(a[k]) - float64(b[k])
					sum += d * d
				}
			}
		}
		if rms := math.Sqrt(sum / (w * h * 3)); rms > 5 {
			t.Errorf("format %d: off by %.1f on average", f.anim, rms)
		}
	}
}

func TestCardAnimationFile(t *testing.T) {
	img := image.NewNRGBA(image.Rect(0, 0, 16, 24))
	var b bytes.Buffer
	aw, err := cardanim.NewWriter(&b, 16, 24, cardanim.BC1, 12, 3)
	if err != nil {
		t.Fatal(err)
	}
	for i := 0; i < 3; i++ {
		if aw.Close() == nil {
			t.Error("closed with frames missing")
		}
		if err := aw.Add(img); err != nil {
			t.Fatal(err)
		}
	}
	if err := aw.Close(); err != nil {
		t.Fatal(err)
	}
	if aw.Add(img) == nil {
		t.Error("took more frames than announced")
	}
	size := cardanim.FrameSize(16, 24, cardanim.BC1, 5)
	if got := int(binary.LittleEndian.Uint32(b.Bytes()[28:])); got != size {
		t.Errorf("header says %d bytes a frame, want %d", got, size)
	}
	// Every frame unpacks to what was compressed, and the lengths account for the whole file.
	want := cardanim.EncodeFrame(img, cardanim.BC1, 5)
	at, table := cardanim.HeaderSize, b.Bytes()[b.Len()-3*4:]
	for i := 0; i < 3; i++ {
		n := int(binary.LittleEndian.Uint32(table[i*4:]))
		frame, err := io.ReadAll(flate.NewReader(bytes.NewReader(b.Bytes()[at : at+n])))
		if err != nil || !bytes.Equal(frame, want) {
			t.Fatalf("frame %d: %d bytes back (%v), want %d", i, len(frame), err, len(want))
		}
		at += n
	}
	if at+3*4 != b.Len() {
		t.Errorf("frames end at %d in a file of %d bytes", at, b.Len())
	}
	if _, err := cardanim.NewWriter(&b, 15, 24, cardanim.BC1, 12, 1); err == nil {
		t.Error("a width that is no multiple of 4 was accepted")
	}
}
