using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>
    /// Draws a hit moment: for any time, the shapes in each layer and where the card is, in card units (the card is about 565 × 787,
    /// y up). The mod shows them in the pack opening (MomentPlayer) and TCG Studio's Hit moments page shows the same ones (this folder is
    /// built into the page, studio/moments), so nothing here may use the game or more of Unity than its vectors, colours and maths.
    /// Here: what all moments share, Golden burst and Shadow reveal; the others are in the MomentLooks files.
    /// </summary>
    internal sealed partial class MomentDrawing
    {
        public const float Freeze = 0.07f; // the hit: a white blink before the card slams in
        private const float Tau = Mathf.PI * 2f;
        public static readonly Color Black = Rgb(4, 2, 10); // over a hidden card

        private static readonly float[] Heartbeats = MomentInfo.Of(MomentKind.ShadowReveal).Beats;
        private static readonly float Silence = MomentInfo.Of(MomentKind.ShadowReveal).Quiet;

        private static readonly Color[] ConfettiColors = { Rgb(255, 199, 56), Rgb(255, 238, 180), Rgb(236, 120, 30), Rgb(222, 48, 48), Color.white };
        private static readonly Color[] Hues = Enumerable.Range(0, 24).Select(i => Color.HSVToRGB(i / 24f, 0.8f, 1f)).ToArray();

        private struct Spark { public float Angle, Speed, Size, Life, Turn; public int Hue; }
        private struct Pulled { public float Angle, From, Size, Phase; public int Hue; }
        private struct Paper { public float Side, Vx, Vy, Size, Turn, Flip, Delay, Life; public Color Color; }
        private struct Ember { public float X, Y, Size, Speed, Phase; }
        private struct Shard { public Vector2 At; public float Size, Speed, Spin; public Vector3 Shape; }

        // ---- the layers, from the back to the front; the card is between Rim and Shade
        public const int Behind = 5; // so many are behind the card
        public readonly FxShapes[] Layers;
        private readonly FxShapes _dark = new FxShapes(), _light = new FxShapes(true), _rubble = new FxShapes(), _over = new FxShapes(true), _rim = new FxShapes(true, FxPicture.Rim);
        private readonly FxShapes _shade = new FxShapes(false, FxPicture.Card), _shards = new FxShapes(), _sparks = new FxShapes(true), _confetti = new FxShapes(), _flash = new FxShapes();

        // ---- the one drawn
        private readonly MomentKind _kind;
        private readonly MomentInfo _info;
        private readonly Color _main, _pale;
        private readonly float _hit;
        public float Hit => _hit;
        private float _time, _strength;
        private bool _calm;
        private readonly bool _covered;
        private readonly Spark[] _sparkBits = new Spark[260];
        private readonly Pulled[] _pulledBits = new Pulled[110];
        private readonly Paper[] _paperBits = new Paper[190];
        private readonly Ember[] _emberBits = new Ember[60];
        private readonly Shard[] _shardBits = new Shard[44];
        private readonly System.Random _random;

        // ---- where the card is in the frame drawn last
        public Vector2 CardAt { get; private set; }
        public float CardScale { get; private set; }
        /// <summary>Degrees: 0 = face up, 180 = face down. Turned first, then tilted.</summary>
        public float CardTurn { get; private set; }
        public float CardTilt { get; private set; }
        /// <summary>How far all layers are moved.</summary>
        public Vector2 ShakeNow { get; private set; }
        /// <summary>The card is the game's again: only what is left of the light is drawn.</summary>
        public bool Leaving { get; set; }

        /// <param name="covered">The card lies face up under something black, not face down.</param>
        public MomentDrawing(MomentKind kind, bool covered, int seed)
        {
            Layers = new[] { _dark, _light, _rubble, _over, _rim, _shade, _shards, _sparks, _confetti, _flash };
            _kind = kind;
            _covered = covered;
            _info = MomentInfo.Of(kind);
            _hit = _info.Hit;
            _main = _info.Main;
            _pale = _info.Light;
            _random = new System.Random(seed);
            Scatter();
        }

        /// <summary>The frame at a time in seconds.</summary>
        /// <param name="calm">Less flashing: no white blink, no shaking.</param>
        public void Draw(float time, float strength, bool calm)
        {
            _time = time;
            _strength = strength;
            _calm = calm;
            foreach (var l in Layers) l.Begin();
            float after = time - _hit;
            _dark.Quad(FxShapes.Solid, Vector2.zero, Vector2.one * 9000f, 0f, new Color(0f, 0f, 0f, 0.94f * Smooth(time / 0.3f)));
            var shake = Shake(after);
            ShakeNow = shake;
            if (_kind != MomentKind.GoldenBurst && _kind != MomentKind.ShadowReveal) DrawOwn(time, after);
            else if (after >= 0f) Reveal(after, shake);
            else if (_kind == MomentKind.ShadowReveal) Heartbeat();
            else Charge(shake);
            if (after >= 0f) WhiteBlink(after);
        }

        /// <summary>The card's value, <paramref name="u"/> seconds after the hit: how much of it is counted up, and its size (0 = not there yet).</summary>
        public static void Price(float u, out float part, out float size)
        {
            float k = Smooth((u - 0.25f) / 0.12f);
            part = 1f - Mathf.Pow(1f - Mathf.Clamp01((u - 0.3f) / 0.9f), 3f);
            size = k <= 0f ? 0f : Mathf.Lerp(1.8f, 1f, k) * (1f + 0.05f * Mathf.Exp(-Mathf.Max(0f, u - 0.4f) * 4f) * Mathf.Sin(u * 30f));
        }

        private void Scatter()
        {
            for (int i = 0; i < _sparkBits.Length; i++)
                _sparkBits[i] = new Spark { Angle = Range(0f, Tau), Speed = Mathf.Lerp(500f, 2900f, Low()), Size = Mathf.Lerp(20f, 90f, Low()), Life = Range(0.7f, 2.2f), Hue = _random.Next(24), Turn = Range(0f, Tau) };
            for (int i = 0; i < _pulledBits.Length; i++)
                _pulledBits[i] = new Pulled { Angle = Range(0f, Tau), From = Range(700f, 1300f), Size = Range(14f, 40f), Phase = Range(0f, 1f), Hue = _random.Next(24) };
            for (int i = 0; i < _paperBits.Length; i++)
                _paperBits[i] = new Paper
                {
                    Side = i % 2 == 0 ? -1f : 1f, Vx = Range(300f, 1500f), Vy = Range(1300f, 2700f), Size = Range(16f, 34f), Turn = Range(0f, Tau),
                    Flip = Range(5f, 12f), Delay = Range(0f, 0.18f), Life = Range(2.4f, 3.8f), Color = ConfettiColors[_random.Next(ConfettiColors.Length)],
                };
            for (int i = 0; i < _emberBits.Length; i++)
                _emberBits[i] = new Ember { X = Range(-1050f, 1050f), Y = Range(0f, 1f), Size = Range(8f, 26f), Speed = Range(0.06f, 0.2f), Phase = Range(0f, Tau) };
            for (int i = 0; i < _shardBits.Length; i++)
                _shardBits[i] = new Shard { At = new Vector2(Range(-280f, 280f), Range(-390f, 390f)), Size = Range(50f, 150f), Speed = Range(900f, 2300f), Spin = Range(-9f, 9f), Shape = new Vector3(Range(0f, 1f), Range(0f, 1f), Range(0f, 1f)) };
        }

        private Vector3 Shake(float after)
        {
            if (_calm) return Vector3.zero;
            float size = after >= 0f ? (_kind == MomentKind.Meteor ? 85f : 46f) * _strength * Mathf.Exp(-after * 6f) : _info.Still ? 0f : 10f * Mathf.Pow(_time / _hit, 3f);
            return new Vector3(Mathf.Sin(_time * 97f), Mathf.Cos(_time * 83f), 0f) * size;
        }

        /// <summary>Puts the card there, with light along its edge.</summary>
        /// <param name="rimAt">Where the light goes when not <paramref name="at"/> (its layer shakes by itself).</param>
        private void PoseCard(Vector2 at, float scale, float turn, float tilt, Color rim, float rimLight, Vector2? rimAt = null)
        {
            CardAt = at;
            CardScale = scale;
            CardTurn = turn;
            CardTilt = tilt;
            float width = Mathf.Abs(Mathf.Cos(turn * Mathf.Deg2Rad));
            if (width > 0.05f) _rim.Card(rimAt ?? at, new Vector2(scale * width, scale), tilt, Fade(rim, rimLight));
        }

        /// <summary>Golden burst before the hit: face down, light and sparks pulled in, trembling harder and harder.</summary>
        private void Charge(Vector3 shake)
        {
            float t = _time, c = t / _hit, ease = c * c * c, tremble = _calm ? 0f : ease * 16f;
            _light.Quad(FxShapes.Glow, Vector2.zero, new Vector2(Mathf.Lerp(700f, 1900f, ease), Mathf.Lerp(900f, 2100f, ease)), 0f, Fade(_main, c * 0.95f));
            for (int i = 0; i < 22; i++)
                _light.Ray((i * Tau / 22f + Mathf.Sin(i * 7f) * 0.2f) * Mathf.Rad2Deg, Mathf.Lerp(300f, 1300f, ease), Mathf.Lerp(40f, 190f, ease), Fade(_pale, ease * 0.95f));
            foreach (var b in _pulledBits)
            {
                float p = (c * 1.6f + b.Phase) % 1f, d = b.From * Mathf.Pow(1f - p, 1.6f) + 240f;
                _light.Quad(FxShapes.Star, new Vector2(Mathf.Cos(b.Angle + p), Mathf.Sin(b.Angle + p)) * d, Vector2.one * b.Size, 0f, Fade(_pale, Mathf.Sin(Mathf.PI * p) * Mathf.Clamp01(c * 3f)));
            }
            var at = (Vector2)shake + new Vector2(Mathf.Sin(t * 120f), Mathf.Cos(t * 103f)) * tremble;
            float scale = Mathf.Lerp(0.92f, 1.12f, ease);
            PoseCard(at, scale, _covered ? 0f : 180f, tremble * 0.07f * Mathf.Sin(t * 90f), _pale, c * 1.2f);
        }

        /// <summary>Shadow reveal before the hit: a black card whose outline each heartbeat lights up, then nothing.</summary>
        private void Heartbeat()
        {
            float t = _time, beat = 0f;
            bool on = t <= Silence;
            if (on)
                foreach (float b in Heartbeats)
                    if (t > b) beat = Mathf.Max(beat, Mathf.Exp(-(t - b) * 4.5f));
            _light.Quad(FxShapes.Glow, Vector2.zero, new Vector2(1500f, 1800f) * (1f + beat * 0.4f), 0f, Fade(_main, on ? beat * 0.75f + 0.08f : 0f));
            for (int i = 0; i < 14; i++) _light.Ray(i * 360f / 14f + t * 6f, 1300f, 210f, Fade(_main, beat * 0.45f));
            PoseCard(Vector2.zero, Mathf.Lerp(0.86f, 1.04f, t / _hit) * (1f + 0.05f * beat), 0f, 0f, _pale, on ? beat * 1.1f + 0.12f : 0f);
        }

        /// <summary>Golden burst's and Shadow reveal's hit and what stays after it, <paramref name="u"/> seconds in.</summary>
        private void Reveal(float u, Vector3 shake)
        {
            float f = u - Freeze, size = _strength;
            float glow = Mathf.Lerp(0.42f, 1f, Mathf.Exp(-u * 1.5f)) * (_calm ? 0.6f : 1f), grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(u / 0.22f), 3f);
            const int rays = 28;
            for (int i = 0; i < rays; i++)
            {
                bool odd = i % 2 == 1;
                float angle = i * 360f / rays + (u * (odd ? -0.13f : 0.2f) + (odd ? 0.05f : 0f)) * Mathf.Rad2Deg;
                _light.Ray(angle, (odd ? 1350f : 1900f) * grow * size, (odd ? 260f : 440f) * size,
                    Fade(odd ? _pale : _main, glow * 0.85f * (0.8f + 0.2f * Mathf.Sin(u * 3f + i * 2f))));
            }
            _light.Quad(FxShapes.Glow, Vector2.zero, Vector2.one * (2300f * size), 0f, Fade(_main, glow * 0.95f));
            _light.Quad(FxShapes.Glow, Vector2.zero, new Vector2(1300f, 1600f), 0f, Fade(_pale, glow * 0.8f));
            for (int k = 0; k < 4; k++)
            {
                float r = (u - k * 0.1f) / 0.75f;
                if (r <= 0f || r >= 1f) continue;
                float d = Mathf.Lerp(500f, 3600f, 1f - Mathf.Pow(1f - r, 3f)) * size;
                _light.Quad(FxShapes.Ring, Vector2.zero, Vector2.one * d, 0f, Fade(k % 2 == 1 ? _main : _pale, (1f - r) * (_calm ? 0.4f : 1.2f)));
            }

            // Face down until the hit, the card turns over as it lands; one under a cover was face up all along.
            float turn = _covered ? 0f : 180f * (1f - Smooth(f / 0.2f));
            float scale = f < 0f ? 1.12f : 1f + (f < 1f ? 0.75f * Mathf.Exp(-f * 9f) * Mathf.Cos(f * 13f) : 0f);
            float tilt = 2.9f * Mathf.Exp(-Mathf.Max(0f, f) * 5f) * Mathf.Sin(f * 20f);
            PoseCard(Leaving ? Vector2.zero : (Vector2)shake + Vector2.up * (6f * Mathf.Sin(u * 1.6f)), scale, turn, tilt, _pale, 0.55f + 0.25f * Mathf.Sin(u * 3f));

            if (_kind == MomentKind.ShadowReveal && u < 1.3f) Shatter(u);
            foreach (var b in _sparkBits)
            {
                if (u > b.Life) continue;
                float d = (1f - Mathf.Exp(-2.6f * u)) / 2.6f * b.Speed * size, left = 1f - u / b.Life;
                var color = MainOrPale(b.Hue);
                var at = new Vector2(Mathf.Cos(b.Angle) * (200f + d), Mathf.Sin(b.Angle) * (290f + d) - 170f * u * u);
                if (u < 0.35f) _sparks.Quad(FxShapes.Glow, at, new Vector2(b.Speed * 0.16f * size, b.Size * 0.3f), b.Angle * Mathf.Rad2Deg, Fade(color, left)); // a streak at first
                _sparks.Quad(FxShapes.Star, at, Vector2.one * (b.Size * (0.5f + left)), b.Turn * Mathf.Rad2Deg, Fade(color, left * (_calm ? 1f : 0.7f + 0.3f * Mathf.Sin(u * 24f + b.Turn))));
            }
            foreach (var b in _emberBits)
            {
                float up = (b.Y + u * b.Speed) % 1f;
                _sparks.Quad(FxShapes.Glow, new Vector2(b.X + 40f * Mathf.Sin(u * 1.4f + b.Phase), Mathf.Lerp(-600f, 600f, up)), Vector2.one * (b.Size * 2f), 0f,
                    Fade(_pale, Smooth(u / 0.8f) * 0.6f * Mathf.Sin(Mathf.PI * up)));
            }
            if (_kind == MomentKind.GoldenBurst) Confetti(u);
        }

        private void WhiteBlink(float u)
        {
            if (_calm) return;
            float f = u - Freeze;
            _flash.Quad(FxShapes.Solid, Vector2.zero, Vector2.one * 9000f, 0f, Fade(_kind == MomentKind.GoldenBurst ? Rgb(255, 246, 220) : Color.white, f < 0f ? 1f : Mathf.Exp(-f * 7f)));
        }

        private readonly List<Vector2> _corners = new List<Vector2>(), _cut = new List<Vector2>();

        /// <summary>Slanted rainbow bands of light over the card, from <paramref name="at"/> (-1 to 1 across it) on.</summary>
        private void Bands(float at, float scale, int count, float width, Func<int, float> alpha)
        {
            const float slant = 0.35f;
            var across = new Vector2(Mathf.Cos(slant), -Mathf.Sin(slant));
            var along = new Vector2(Mathf.Sin(slant), Mathf.Cos(slant)) * 800f;
            var half = FxShapes.CardSize / 2f - Vector2.one * 6f; // inside the round corners' reach, nearly
            for (int i = 0; i < count; i++)
            {
                var start = across * (at * 950f + i * width);
                _corners.Clear();
                _corners.Add(start - along);
                _corners.Add(start + along);
                _corners.Add(start + across * width + along);
                _corners.Add(start + across * width - along);
                Cut(Vector2.right, half.x);
                Cut(Vector2.left, half.x);
                Cut(Vector2.up, half.y);
                Cut(Vector2.down, half.y);
                for (int k = 0; k < _corners.Count; k++) _corners[k] *= scale;
                _sparks.Fill(_corners, Fade(Hue(i * 24f / count), alpha(i)));
            }
        }

        /// <summary>Keeps the part of <see cref="_corners"/> up to <paramref name="limit"/> in this direction.</summary>
        private void Cut(Vector2 direction, float limit)
        {
            _cut.Clear();
            for (int i = 0; i < _corners.Count; i++)
            {
                Vector2 a = _corners[i], b = _corners[(i + 1) % _corners.Count];
                float da = limit - Vector2.Dot(a, direction), db = limit - Vector2.Dot(b, direction);
                if (da >= 0f) _cut.Add(a);
                if (da >= 0f != db >= 0f) _cut.Add(Vector2.Lerp(a, b, da / (da - db)));
            }
            _corners.Clear();
            _corners.AddRange(_cut);
        }

        private void Shatter(float u)
        {
            foreach (var b in _shardBits)
            {
                var at = b.At + b.At.normalized * ((1f - Mathf.Exp(-2f * u)) / 2f * b.Speed) + Vector2.down * (300f * u * u);
                DrawShard(_shards, at.x, -at.y, b.Size, b.Spin * u, b.Shape, Rgb(11, 6, 20), _main, Mathf.Clamp01(1.3f - u));
            }
        }

        private void Confetti(float u)
        {
            foreach (var b in _paperBits)
            {
                float v = u - b.Delay;
                if (v < 0f || v > b.Life) continue;
                float x = b.Side * (1080f - (1f - Mathf.Exp(-1.5f * v)) / 1.5f * b.Vx) + 30f * Mathf.Sin(v * 3f + b.Turn);
                float y = -640f + (1f - Mathf.Exp(-1.7f * v)) / 1.7f * b.Vy * 1.25f - 190f * v * v, flip = Mathf.Abs(Mathf.Cos(v * b.Flip + b.Turn)), shade = 0.65f + 0.35f * flip;
                _confetti.Quad(FxShapes.Solid, new Vector2(x, y), new Vector2(b.Size, b.Size * 1.6f * flip), (b.Turn + v * 2f) * Mathf.Rad2Deg,
                    new Color(b.Color.r * shade, b.Color.g * shade, b.Color.b * shade, Mathf.Clamp01((b.Life - v) * 2f)));
            }
        }

        private static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, x);
        private static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
        private static Color Fade(Color c, float alpha) => new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha));
        private static Color Hue(float i) => Hues[((int)i % 24 + 24) % 24];
        private float Range(float min, float max) => min + (max - min) * (float)_random.NextDouble();
        private float Low() { float r = Range(0f, 1f); return r * r; } // mostly small
    }
}
