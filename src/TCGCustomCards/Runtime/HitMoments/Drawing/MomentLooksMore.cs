using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>Portal to Fireworks (y down, angles in radians).</summary>
    internal sealed partial class MomentDrawing
    {
        private static readonly float ClockStop = MomentInfo.Of(MomentKind.TimeStop).Beats[0]; // Time stop: it strikes twelve
        private static readonly float Sheathed = MomentInfo.Of(MomentKind.ThousandCuts).Quiet; // Thousand cuts: the sword goes back
        private const float ReelStep = 880f;   // Lucky reels: from one plate to the next

        private static readonly Color Orange = Rgb(255, 140, 35), Brass = Rgb(225, 165, 70), Gold = Rgb(255, 215, 120);

        private static readonly Vector2[] Square = { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };
        private static readonly Vector2[] Round = Circle(24);

        private struct Rocket { public float X, Y, At, Size, Hue; }
        private static readonly Rocket[] Rockets =
        {
            new Rocket { X = -700f, Y = -300f, At = MomentInfo.Of(MomentKind.Fireworks).Beats[0], Size = 330f, Hue = 0f }, new Rocket { X = 640f, Y = -390f, At = MomentInfo.Of(MomentKind.Fireworks).Beats[1], Size = 300f, Hue = 14f }, new Rocket { X = -430f, Y = -470f, At = MomentInfo.Of(MomentKind.Fireworks).Beats[2], Size = 260f, Hue = 8f },
            new Rocket { X = 820f, Y = -120f, At = MomentInfo.Of(MomentKind.Fireworks).Beats[3], Size = 340f, Hue = 20f }, new Rocket { X = -860f, Y = 10f, At = MomentInfo.Of(MomentKind.Fireworks).Beats[4], Size = 290f, Hue = 4f },
        };

        private struct Slash { public float At, Angle; public Vector2 From, To; }
        private struct Slice { public Vector2 Mid; public Vector2[] Corners; public float Speed, Spin; }
        private static readonly Slash[] Slashes = MakeSlashes(); // when, and from where to where over the card
        private static readonly Slice[] Slices = MakeSlices();   // the card cut along them

        private readonly Vector2[] _sea = new Vector2[41];

        // ---- shared parts

        private static Vector2[] Circle(int n) => Enumerable.Range(0, n).Select(i => new Vector2(Mathf.Cos(i * Tau / n), Mathf.Sin(i * Tau / n))).ToArray();
        private static Vector2[] Points(params float[] xy) => Enumerable.Range(0, xy.Length / 2).Select(i => new Vector2(xy[i * 2], xy[i * 2 + 1])).ToArray();

        /// <summary>A solid shape without dents: stretched, then turned and put at x, y.</summary>
        private void Fill(FxShapes l, Vector2[] shape, float x, float y, float angle, float wide, float high, Color c, float alpha = 1f)
        {
            if (alpha <= 0.003f) return;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            _corners.Clear();
            foreach (var p in shape) _corners.Add(new Vector2(x + p.x * wide * cos - p.y * high * sin, -(y + p.x * wide * sin + p.y * high * cos)));
            l.Fill(_corners, Fade(c, alpha));
        }

        private void Box(FxShapes l, float x0, float y0, float x1, float y1, Color c, float alpha = 1f) => Fill(l, Square, (x0 + x1) / 2f, (y0 + y1) / 2f, 0f, x1 - x0, y1 - y0, c, alpha);

        /// <summary>A straight line of light, fading at its ends; stretch 2.4 = pieces of a longer line that run into each other.</summary>
        private static void Line(FxShapes l, float x0, float y0, float x1, float y1, float width, Color c, float alpha, float stretch = 1.35f)
        {
            float dx = x1 - x0, dy = y1 - y0;
            Q(l, FxShapes.Glow, c, (x0 + x1) / 2f, (y0 + y1) / 2f, Mathf.Sqrt(dx * dx + dy * dy) * stretch, width, alpha, Mathf.Atan2(dy, dx));
        }

        private static float Noise(float a, float b, float c = 0f) => Mathf.Abs(Mathf.Sin(a + b + c) * 43758.547f) % 1f;
        private static float Out(float x) => 1f - Mathf.Pow(1f - Mathf.Clamp01(x), 3f); // fast, then slower
        private static float Fall(float u, float rate) => Mathf.Exp(-u * rate);

        // ---- Portal

        private void Portal(float t, float c)
        {
            float fallen = 1720f * 6f * Mathf.Pow(c, 2.2f), y = (fallen + 860f) % 1720f - 860f, open = Smooth(t / 0.35f), fast = Mathf.Pow(c, 1.5f);
            Portals(t, open, 0.8f + 0.4f * fast);
            foreach (var b in _pulledBits) // air rushing down with it
            {
                float at = (b.Phase + fallen / 1720f * (0.7f + b.Size / 60f)) % 1f * 1300f - 650f;
                Q(_over, FxShapes.Glow, b.Hue % 2 != 0 ? _main : Orange, Mathf.Cos(b.Angle) * 420f, at, 8f, 60f + 420f * fast, 0.7f * fast);
            }
            Q(_over, FxShapes.Glow, _pale, 0f, y - 420f * fast, 420f, 1100f * fast + 1f, 0.55f * fast);
            Card(false, 0f, y, 0.68f, 0.68f, _calm ? 0f : 0.12f * Mathf.Sin(t * 5f) * (1f - c), 0f, 0.3f + 0.7f * c);
            float near = Mathf.Clamp01((Mathf.Abs(y) - 420f) / 200f); // each time it goes through
            Q(_sparks, FxShapes.Glow, y > 0f ? Orange : _main, 0f, y > 0f ? 540f : -540f, 1100f, 420f, near * (_calm ? 0.3f : 0.9f) * open);
        }

        private void Portals(float t, float open, float alpha)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var c = side > 0 ? Orange : _main;
                float y = side * 540f, w = 900f * open;
                Q(_light, FxShapes.Glow, c, 0f, y, w * 1.9f, 620f * open, alpha * 0.6f);
                Fill(_rubble, Round, 0f, y, 0f, w * 0.42f, w * 0.075f, Rgb(4, 5, 12), open);
                for (int i = 0; i < 4; i++) Q(_over, FxShapes.Ring, i == 3 ? Color.white : c, 0f, y, w * (1f + 0.05f * Mathf.Sin(t * 7f + i * 2f)), w * 0.19f * (1f + 0.12f * Mathf.Sin(t * 9f + i * 1.7f)), alpha * 0.9f);
                for (int i = 0; i < 18; i++)
                {
                    float a = i / 18f * Tau + t * 3f * side;
                    Q(_over, FxShapes.Star, c, Mathf.Cos(a) * w * 0.45f, y + Mathf.Sin(a) * w * 0.085f, 46f, 46f, alpha * 0.8f);
                }
            }
        }

        private void PortalAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.6f), scale = Slam(f, 0.4f);
            Portals(u + 2.2f, Mathf.Lerp(1f, 1.25f, Fall(u, 4f)), Mathf.Lerp(0.55f, 1.2f, fade));
            Q(_over, FxShapes.Glow, _main, 0f, -260f, 2100f * _strength, 1300f, Mathf.Lerp(0.3f, 0.9f, fade));
            Q(_over, FxShapes.Glow, Orange, 0f, 260f, 2100f * _strength, 1300f, Mathf.Lerp(0.3f, 0.9f, fade));
            Rings(u, new[] { _pale, _main }, 0.1f, 0.8f, 3600f, 0.24f, -200f);
            Rings(u, new[] { Orange, _pale }, 0.1f, 0.8f, 3600f, 0.24f, 200f);
            foreach (var b in _emberBits) // still falling from one into the other
            {
                float y = (b.Y + u * b.Speed * 4f) % 1f * 1080f - 540f;
                Q(_over, FxShapes.Star, y < 0f ? _main : Orange, b.X * 0.36f, y, b.Size * 2f, b.Size * 2f, 0.9f * Smooth(u));
            }
            Card(true, 0f, f < 0f ? 0f : 60f * Fall(f, 6f) * Mathf.Sin(f * 20f), scale, scale, 0f, 0f, 0.6f + 0.25f * Mathf.Sin(u * 3f));
            Burst(u, 170, h => h % 3 == 0 ? _main : h % 3 == 1 ? Orange : _pale, 0f);
        }

        // ---- Tidal wave

        /// <summary>The sea with its foam: its surface at each x, filled to the bottom.</summary>
        private void Sea(FxShapes water, FxShapes light, float t, float level, float wave, float crest, float crestX, Color c, float alpha, float foam)
        {
            for (int i = 0; i <= 40; i++)
            {
                float x = Mathf.Lerp(-1300f, 1300f, i / 40f), near = (x - crestX) / 420f;
                _sea[i] = new Vector2(x, level + wave * (Mathf.Sin(x * 0.006f + t * 3f) + 0.5f * Mathf.Sin(x * 0.013f - t * 4.1f)) - crest * Mathf.Exp(-near * near));
            }
            for (int i = 0; i < 40; i++)
            {
                Vector2 a = _sea[i], b = _sea[i + 1];
                _corners.Clear();
                _corners.Add(new Vector2(a.x, -900f));
                _corners.Add(new Vector2(a.x, -a.y));
                _corners.Add(new Vector2(b.x, -b.y));
                _corners.Add(new Vector2(b.x, -900f));
                if (a.y < 900f && b.y < 900f) water.Fill(_corners, Fade(c, alpha));
                Line(light, a.x, a.y, b.x, b.y, 34f, _pale, foam * 0.8f, 2.4f);
            }
        }

        private void Tide(float t, float c)
        {
            float rise = Mathf.Pow(c, 1.6f), over = Smooth((c - 0.55f) / 0.4f), bob = _calm ? 0f : 1f, near = Smooth(c), wet = over * 0.9f + rise * 0.1f;
            Q(_light, FxShapes.Glow, _main, 0f, 200f, 2600f, 1600f, 0.25f + 0.4f * c);
            for (int i = 0; i < 80; i++) // rain
            {
                var b = _pulledBits[i];
                Q(_light, FxShapes.Glow, _pale, (b.Angle * 380f + t * 500f) % 2500f - 1250f, (b.Phase + t * 1.6f) % 1f * 1300f - 650f, 5f, 70f, 0.4f * c, 0.3f);
            }
            Sea(_rubble, _over, t, Mathf.Lerp(640f, -60f, rise), 26f, 520f * Smooth(c * 1.4f), Mathf.Lerp(1500f, 250f, c), Rgb(6, 58, 104), 1f, 0.5f);
            Card(false, 14f * bob * Mathf.Sin(t * 2.3f), 26f * bob * Mathf.Sin(t * 3f), 0.92f, 0.92f, 0.07f * bob * Mathf.Sin(t * 2.6f), 0.35f * c, 0.2f + 0.4f * c);
            Sea(_shards, _sparks, t + 4f, Mathf.Lerp(700f, -760f, wet), 34f, 560f * Smooth(c * 1.2f) * (1f - over * 0.5f), Mathf.Lerp(1700f, 0f, near), Rgb(14, 104, 168), 0.93f, 0.95f);
            for (int i = 0; i < 7; i++) // light from above, under water
                Q(_sparks, FxShapes.Glow, _pale, Mathf.Lerp(-900f, 900f, i / 6f) + 70f * Mathf.Sin(t * 1.3f + i * 2f), -200f, 210f, 1500f, over * 0.3f * (0.6f + 0.4f * Mathf.Sin(t * 3f + i * 1.9f)), 0.3f);
            Q(_sparks, FxShapes.Glow, _pale, 0f, 0f, 1100f * over + 1f, 1300f * over + 1f, over * Smooth((c - 0.8f) / 0.2f) * 0.8f);
            foreach (var b in _pulledBits) // bubbles
                Q(_sparks, FxShapes.Ring, _pale, Mathf.Cos(b.Angle) * b.From * 0.9f + 12f * Mathf.Sin(t * 6f + b.Angle), Mathf.Lerp(640f, -600f, (b.Phase + t * (0.5f + b.Size / 60f)) % 1f), b.Size * 1.1f, b.Size * 1.1f, over * 0.8f);
            for (int i = 0; i < 90; i++) // spray off the crest
            {
                var b = _sparkBits[i];
                float age = (t * 1.3f + b.Turn) % 1f, x = Mathf.Lerp(1700f, 0f, near) + Mathf.Cos(b.Angle) * (120f + 420f * age);
                float y = Mathf.Lerp(700f, -760f, wet) - 420f * Smooth(c * 1.2f) - Mathf.Abs(Mathf.Sin(b.Angle)) * 420f * age + 480f * age * age;
                Q(_sparks, FxShapes.Star, _pale, x, y, b.Size * 0.9f, b.Size * 0.9f, (1f - age) * c);
            }
        }

        private void TideAfter(float u)
        {
            float f = u - Freeze, fall = Out(u / 0.75f), fade = Fall(u, 1.4f), scale = Slam(f, 0.3f);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2400f * _strength, 2000f, Mathf.Lerp(0.45f, 1f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1100f, 1400f, Mathf.Lerp(0.3f, 0.9f, fade));
            for (int i = 0; i < 26; i++) // the water thrown up beside the card
            {
                float side = i % 2 != 0 ? 1f : -1f, k = i / 2 / 12f, a = -Mathf.PI / 2f + side * Mathf.Lerp(0.12f, 1.15f, k), l = 1500f * _strength * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u / 1.1f)) * Mathf.Lerp(1f, 0.6f, k);
                Q(_light, FxShapes.Glow, i % 4 < 2 ? _pale : _main, side * 180f + Mathf.Cos(a) * l / 2f, 420f + Mathf.Sin(a) * l / 2f, l * 1.2f + 1f, 120f, 0.75f * Mathf.Clamp01(1.1f - u), a);
            }
            Rings(u, new[] { _pale, _main, _pale }, 0.14f, 1.1f, 4200f, 0.2f, 430f);
            Sea(_rubble, _over, u + 6f, Mathf.Lerp(-760f, 455f, fall), Mathf.Lerp(60f, 20f, fall), 0f, 0f, Rgb(6, 58, 104), 1f, 0.6f);
            Card(true, 0f, 12f * Mathf.Sin(u * 2f), scale, scale, 0.02f * Mathf.Sin(u * 1.7f), 0f, 0.5f + 0.25f * Mathf.Sin(u * 2.4f));
            Sea(_shards, _sparks, u + 2f, Mathf.Lerp(-760f, 540f, fall), Mathf.Lerp(60f, 22f, fall), 0f, 0f, Rgb(14, 104, 168), Mathf.Lerp(0.93f, 0.8f, fall), 0.9f);
            Burst(u, 230, h => h % 3 != 0 ? _pale : _main, 900f, 0.95f);
            for (int i = 0; i < 60; i++) // drops falling back
            {
                var b = _pulledBits[i];
                Q(_sparks, FxShapes.Glow, _pale, b.Angle * 380f - 1200f, (b.Phase + u * (0.5f + b.Size / 80f)) % 1f * 1250f - 650f, 7f, 46f, 0.6f * Smooth(u) * Fall(u, 0.5f));
            }
        }

        // ---- Time stop

        /// <summary>The dial behind the card.</summary>
        private void Dial(float size, float minute, float hour, float alpha, float lit)
        {
            float r = 560f * size;
            Q(_light, FxShapes.Glow, _main, 0f, 0f, r * 3.4f, r * 3.4f, 0.5f * alpha);
            Q(_light, FxShapes.Ring, _main, 0f, 0f, r * 2f / 0.85f, r * 2f / 0.85f, 0.5f * alpha);
            Q(_light, FxShapes.Ring, _pale, 0f, 0f, r * 1.24f / 0.85f, r * 1.24f / 0.85f, 0.16f * alpha);
            for (int i = 0; i < 60; i++)
            {
                bool big = i % 5 == 0, on = big && i / 5 <= lit;
                float a = i / 60f * Tau - Mathf.PI / 2f, from = r * (big ? 0.76f : 0.87f), cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                Line(_light, cos * from, sin * from, cos * r * 0.97f, sin * r * 0.97f, big ? 52f : 16f, on || !big ? _pale : _main, (big ? 1.3f : 0.6f) * alpha);
            }
            Hand(hour, 440f, 26f, size, alpha);
            Hand(minute, 535f, 15f, size, alpha);
        }

        private void Hand(float angle, float l, float w, float size, float alpha)
        {
            angle -= Mathf.PI / 2f;
            Fill(_rubble, new[] { new Vector2(-60f, 0f), new Vector2(l * 0.7f, -w), new Vector2(l, 0f), new Vector2(l * 0.7f, w) }, 0f, 0f, angle, size, size, Brass, alpha);
            Line(_over, 0f, 0f, Mathf.Cos(angle) * l * size, Mathf.Sin(angle) * l * size, 60f, _pale, 0.6f * alpha);
        }

        private void Clock(float t, float _)
        {
            bool still = t > ClockStop;
            float c = Mathf.Min(t, ClockStop) / ClockStop, since = t - ClockStop, dim = still ? Smooth(since / 0.12f) : 0f, run = Mathf.Pow(c, 2.4f);
            Dial(Smooth(t / 0.4f), run * 7f * Tau, Mathf.Lerp(-0.25f, 0f, run) * Tau, Mathf.Lerp(1f, 0.45f, dim), 12f * run);
            foreach (var b in _pulledBits) // dust drawn along by the hands, until it hangs in the air
            {
                float a = b.Angle + run * 9f * (900f / b.From), d = b.From * 0.85f;
                Q(_over, FxShapes.Star, MainOrPale(b.Hue), Mathf.Cos(a) * d, Mathf.Sin(a) * d * 0.72f, b.Size * 2f, b.Size * 2f, Mathf.Lerp(0.9f, 0.5f, dim) * Smooth(t * 2f));
            }
            float z = Mathf.Lerp(0.9f, 0.62f, Smooth(t / 0.5f));
            Card(false, 0f, 0f, z, z, _calm ? 0f : 0.09f * Mathf.Sin(c * c * 26f) * (1f - dim * 0.4f), 0.45f * dim, still ? 0.25f + Fall(since, 9f) : 0.35f + 0.4f * c);
            if (!still) return;
            float wave = Smooth(since / 0.45f), size = Mathf.Lerp(700f, 3000f, wave); // the wave that stops it all
            Q(_sparks, FxShapes.Ring, _pale, 0f, 0f, size, size, 0.5f * (1f - wave));
        }

        private void ClockAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.5f), back = 1f - Fall(u, 1.8f), scale = Slam(f, 0.3f);
            Dial(Mathf.Lerp(1f, 1.12f, back) * Mathf.LerpUnclamped(1f, _strength, 0.3f), -back * 3f * Tau, -back * 0.25f * Tau, Mathf.Lerp(0.5f, 1.2f, fade), 12f);
            Q(_over, FxShapes.Glow, _pale, 0f, 0f, 1200f, 1500f, Mathf.Lerp(0.3f, 1f, fade));
            Rings(u, new[] { _pale, _main, Brass, _pale }, 0.1f, 0.9f, 4400f);
            foreach (var b in _pulledBits) // time runs again, the dust flies on
            {
                float a = b.Angle + 9f * (900f / b.From) - back * 1.6f, d = b.From * (0.85f + back * 0.35f);
                Q(_over, FxShapes.Star, MainOrPale(b.Hue), Mathf.Cos(a) * d, Mathf.Sin(a) * d * 0.72f, b.Size * 2f, b.Size * 2f, 0.5f + 0.4f * Mathf.Sin(u * 3f + b.Phase * Tau));
            }
            float flip = -Mathf.Cos(Mathf.PI * Smooth(f / 0.18f));
            Card(flip >= 0f && f >= 0f, 0f, 5f * Mathf.Sin(u * 1.5f), scale * Mathf.Abs(flip), scale, 0f, 0f, 0.55f + 0.25f * Mathf.Sin(u * 2.6f));
            Burst(u, 180, h => h % 3 == 0 ? _main : h % 3 == 1 ? _pale : Brass, 120f);
        }

        // ---- Blossom

        private const int PetalRows = 11;
        private const float RootY = 445f, LookDown = 0.42f; // where the petals grow from; how far from above we see the flower
        private static readonly float[] PetalCuts = { -1f, -0.94f, -0.72f, -0.48f, -0.24f, 0f, 0.24f, 0.48f, 0.72f, 0.94f, 1f }; // across a petal: its rim, its veins
        private static readonly float[] PetalWidth = Enumerable.Range(0, PetalRows + 1).Select(i => i / (float)PetalRows).Select(s => 0.1f * (1f - s) + 1.3f * Mathf.Pow(s, 0.8f) * Mathf.Pow(1f - Mathf.Pow(s, 2.4f), 0.8f)).ToArray();
        private static readonly Color PetalRoot = Rgb(255, 236, 214), PetalPink = Rgb(255, 146, 192), PetalTip = Rgb(226, 44, 128), PetalOutside = Rgb(214, 58, 132), PetalDark = Rgb(70, 6, 50);

        private struct PetalAt { public float Around; public int Ring; } // 0 = the outer ring
        private static PetalAt[] PetalRing(int ring, bool front) => Enumerable.Range(0, 8).Select(i => new PetalAt { Around = (i + (ring % 2 == 0 ? 0.5f : 0f)) * Tau / 8f, Ring = ring })
            .Where(p => Mathf.Sin(p.Around) > 0.5f == front).OrderBy(p => Mathf.Sin(p.Around)).ToArray();
        // From the farthest to the nearest: behind the card from the outer ring in, in front of it from the inner ring out.
        private static readonly PetalAt[] BackPetals = new[] { 0, 1, 2 }.SelectMany(r => PetalRing(r, false)).ToArray(), FrontPetals = new[] { 2, 1, 0 }.SelectMany(r => PetalRing(r, true)).ToArray();

        private readonly Vector2[,] _petalAt = new Vector2[PetalRows + 1, 11];
        private readonly Color[,] _petalColor = new Color[PetalRows + 1, 11];

        /// <summary>One petal in space, cupped and curving from root to tip. open 0 = part of the bud, 1 = spread out.</summary>
        /// <param name="lit">Light from inside the flower shining through it.</param>
        private void Petal(FxShapes l, PetalAt p, float tall, float open, float lit, float sway)
        {
            float cosA = Mathf.Cos(p.Around), sinA = Mathf.Sin(p.Around), front = Mathf.Max(0f, sinA), down = Mathf.Sin(LookDown), level = Mathf.Cos(LookDown);
            float rise0 = Mathf.LerpUnclamped(0.5f + 0.12f * p.Ring, 0.12f + 0.42f * p.Ring - (0.1f + 0.36f * p.Ring) * front, open) + sway;
            float rise1 = Mathf.LerpUnclamped(2.6f - 0.1f * p.Ring, 0.62f + 0.36f * p.Ring - (0.35f + 0.4f * p.Ring) * front, open) + sway * 2f; // how steeply it climbs at its root and at its tip
            float outwards = 14f, high = 0f, step = tall / PetalRows;
            for (int i = 0; i <= PetalRows; i++)
            {
                float s = i / (float)PetalRows, rise = Mathf.LerpUnclamped(rise0, rise1, s), cosR = Mathf.Cos(rise), sinR = Mathf.Sin(rise), wide = PetalWidth[i] * tall * 0.225f;
                if (i > 0) { outwards += cosR * step; high += sinR * step; }
                for (int k = 0; k < PetalCuts.Length; k++)
                {
                    float q = PetalCuts[k], cup = 0.34f * q * q * wide, r = outwards - sinR * cup, h = high + cosR * cup, side = q * wide;
                    float x = r * cosA - side * sinA, z = r * sinA + side * cosA, near = 1f + z / 4200f; // z towards us
                    _petalAt[i, k] = new Vector2(x * near, -(RootY - (h * level - z * down) * near));

                    float nr = -sinR, nh = cosR, ns = -0.68f * q, nx = nr * cosA - ns * sinA, nz = nr * sinA + ns * cosA; // away from the surface, on its inner side
                    bool outside = nh * down + nz * level < 0f;
                    float light = (-0.42f * nx + 0.74f * nh + 0.52f * nz) * (outside ? -1f : 1f) / 1.2f;
                    var c = s < 0.45f ? Color.Lerp(PetalRoot, PetalPink, s / 0.45f) : Color.Lerp(PetalPink, PetalTip, Mathf.Pow((s - 0.45f) / 0.55f, 1.7f));
                    if (outside) c = Color.Lerp(c, PetalOutside, 0.5f);
                    float shade = 0.5f - 0.55f * light + (k % 2 == 0 ? 0.045f : -0.02f) + 0.3f * Mathf.Pow(1f - s, 5f) + (2 - p.Ring) * 0.05f; // veins, and dark between the roots
                    c = Color.Lerp(c, PetalDark, Mathf.Clamp(shade, 0f, 0.82f));
                    if (k == 0 || k == PetalCuts.Length - 1) c = Color.Lerp(c, PetalRoot, 0.55f);
                    _petalColor[i, k] = Color.Lerp(c, PetalRoot, Mathf.Clamp01(lit * (1f - 0.75f * s) * (1f - 0.45f * Mathf.Abs(q))));
                }
            }
            for (int n = 0; n + 1 < PetalCuts.Length; n++) // from its far rim to the near one
                for (int i = 0, k = cosA > 0f ? n : PetalCuts.Length - 2 - n; i < PetalRows; i++)
                    l.Shaded(_petalAt[i, k], _petalAt[i + 1, k], _petalAt[i + 1, k + 1], _petalAt[i, k + 1], _petalColor[i, k], _petalColor[i + 1, k], _petalColor[i + 1, k + 1], _petalColor[i, k + 1]);
        }

        /// <param name="open">Of each ring.</param>
        private void Petals(FxShapes l, PetalAt[] petals, float grow, Func<int, float> open, float lit, float t)
        {
            if (grow < 0.02f) return;
            foreach (var p in petals) Petal(l, p, (1010f + 45f * p.Ring) * grow, open(p.Ring), lit, 0.014f * Mathf.Sin(t * 1.5f + p.Around * 2f + p.Ring));
        }

        private void Blossom(float t, float c)
        {
            float pulse = _calm ? 0f : Mathf.Max(0f, Mathf.Sin(t * t * 6f)) * c, z = Mathf.Lerp(0.95f, 0.5f, Smooth(c * 2f)), grow = Out(c * 1.7f) * (1f + 0.012f * pulse), lit = 0.55f * Smooth((c - 0.45f) * 2f) + 0.3f * pulse;
            float Open(int ring) => 0.95f * (1f - Smooth((c - 0.12f - 0.1f * (2 - ring)) / 0.55f)); // the inner ring closes first
            Q(_light, FxShapes.Glow, _main, 0f, 60f, Mathf.Lerp(900f, 2300f, c), Mathf.Lerp(1000f, 2100f, c), 0.35f + 0.5f * c);
            for (int i = 0; i < 16; i++) R(_light, i / 16f * Tau + t * 0.3f, 1500f, 230f, _pale, 0.28f * lit * (0.7f + 0.3f * Mathf.Sin(t * 5f + i * 2f)));
            Petals(_rubble, BackPetals, grow, Open, lit, t);
            Card(false, 0f, Mathf.Lerp(-30f, 40f, Smooth(c * 2f)), z, z, 0f, 0f, 0.3f + c * 0.5f);
            Petals(_shards, FrontPetals, grow, Open, lit, t);
            Q(_sparks, FxShapes.Glow, _pale, 0f, 60f, 620f, 1000f, (0.25f + 0.5f * pulse) * Smooth((c - 0.5f) * 3f));
            foreach (var b in _pulledBits)
            {
                float p = (c * 1.5f + b.Phase) % 1f, d = b.From * (1f - p) + 200f;
                Q(_sparks, FxShapes.Star, _pale, Mathf.Cos(b.Angle) * d, Mathf.Sin(b.Angle) * d, b.Size * 1.3f, b.Size * 1.3f, Mathf.Sin(Mathf.PI * p) * Mathf.Clamp01(c * 2f));
            }
        }

        private void BlossomAfter(float u)
        {
            float f = Mathf.Max(0f, u - Freeze), fade = Fall(u, 1.5f), scale = Slam(u - Freeze, 0.2f), wide = Out(f / 0.55f), lit = 0.7f * Fall(f, 2.2f) + 0.07f + 0.04f * Mathf.Sin(u * 2f);
            float Open(int ring) { float v = Mathf.Max(0f, f - 0.05f * ring); return 1f - Fall(v, 5.5f) * Mathf.Cos(v * 6.5f); } // the outer ring first, a little too far and back
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2500f * _strength, 2100f, Mathf.Lerp(0.5f, 1f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1300f, 1500f, Mathf.Lerp(0.35f, 1f, fade));
            for (int i = 0; i < 18; i++) R(_light, i / 18f * Tau + u * 0.12f, 1700f * wide, 260f, _pale, Mathf.Lerp(0.18f, 0.6f, fade));
            Rings(u, new[] { _pale, _main }, 0.12f, 0.9f, 3800f);
            Petals(_rubble, BackPetals, 0.98f + 0.06f * _strength * wide, Open, lit, u);
            Q(_over, FxShapes.Glow, PetalRoot, 0f, 330f, 1100f, 700f, 0.35f + 0.5f * fade); // light from its heart on the petals
            Card(true, 0f, 5f * Mathf.Sin(u * 1.5f) - 14f, scale, scale, 0f, 0f, 0.5f + 0.25f * Mathf.Sin(u * 2.4f));
            Petals(_shards, FrontPetals, 0.98f + 0.06f * _strength * wide, Open, lit, u);
            for (int i = 0; i < 34; i++) // golden threads around its heart
            {
                float a = (i + 0.5f) / 34f * Tau / 2f, r = (105f + 45f * Noise(i, 1.3f)) * wide, x = Mathf.Cos(a) * r * 1.5f, y = RootY - 6f + Mathf.Sin(a) * r * 0.3f - 34f * wide;
                Line(_sparks, x * 0.35f, RootY, x, y, 7f, Gold, 0.55f);
                Q(_sparks, FxShapes.Glow, Gold, x, y, 24f, 24f, 0.9f);
            }
            for (int i = 0; i < 110; i++) // loose petals
            {
                var b = _paperBits[i];
                float v = u - b.Delay;
                if (v <= 0f) continue;
                float d = 1f - Fall(v, 2.2f), x = b.Side * (120f + b.Vx * 0.85f * d) + 60f * Mathf.Sin(v * 1.6f + b.Turn), y = 200f - (b.Vy - 1100f) * 0.75f * d + 170f * v;
                float a = b.Turn + v * 1.4f, turned = Mathf.Cos(v * b.Flip * 0.3f + b.Turn), high = b.Size * 2f * (0.35f + 0.65f * Mathf.Abs(turned)), alpha = Mathf.Clamp01((b.Life + 1.4f - v) * 1.5f);
                Loose(x, y, a, b.Size * 0.85f, high, turned > 0f, alpha);
            }
            Burst(u, 110, h => _pale, -40f, 0.8f);
        }

        /// <summary>A petal in the air: light at its root, dark at its tip, folded along the middle.</summary>
        private void Loose(float x, float y, float angle, float wide, float high, bool inside, float alpha)
        {
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            Vector2 At(float px, float py) => new Vector2(x + px * wide * cos - (py + 0.5f) * high * sin, -(y + px * wide * sin + (py + 0.5f) * high * cos));
            Color root = Fade(inside ? PetalRoot : PetalPink, alpha), middle = Fade(inside ? PetalPink : PetalOutside, alpha), tip = Fade(PetalTip, alpha), dim = Fade(Color.Lerp(PetalPink, PetalTip, inside ? 0.45f : 0.8f), alpha);
            for (int side = -1; side <= 1; side += 2)
            {
                var rim = side < 0 ? middle : dim;
                _shards.Shaded(At(0f, 0f), At(side * 0.62f, -0.26f), At(side * 0.8f, -0.56f), At(0f, -0.5f), root, rim, rim, middle);
                _shards.Shaded(At(0f, -0.5f), At(side * 0.8f, -0.56f), At(side * 0.52f, -0.86f), At(0f, -1f), middle, rim, tip, tip);
            }
        }

        // ---- Decrypt

        private void Code(float t, float alpha)
        {
            for (int i = 0; i < 38; i++)
            {
                float x = Mathf.Lerp(-1060f, 1060f, i / 37f), head = Mathf.Floor(((Noise(i * 91.7f, 47.3f) + t * Mathf.Lerp(0.35f, 0.9f, Noise(i * 91.7f, 94.6f))) % 1f * 1.7f - 0.2f) * 38f);
                for (int k = 0; k < 11; k++)
                {
                    float row = head - k, on = Noise(row * 12.9f, i * 78.2f, Mathf.Floor(t * 6f) * 3.1f), size = on > 0.6f ? 22f : 14f;
                    if (on > 0.25f) Fill(_rubble, Square, x, row * 34f - 640f, 0f, size, size, k != 0 ? _main : _pale, (k != 0 ? 0.5f * (1f - k / 11f) : 0.95f) * alpha);
                }
            }
        }

        /// <summary>The squares over the card: how much of each is there, and how far it has moved.</summary>
        private void Pixels(float t, Func<float, float> there, float away)
        {
            float flick = Mathf.Floor(t * (_calm ? 4f : 14f));
            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 11; j++)
                {
                    float n = (i * 11 + j) * 12.9898f, size = there(Noise(n, 78.233f));
                    if (size <= 0f) continue;
                    float x = ((i + 0.5f) / 8f - 0.5f) * W, y = ((j + 0.5f) / 11f - 0.5f) * H, bright = Mathf.Pow(Noise(n, (flick + 5f) * 78.233f), 3f);
                    Fill(_shards, Square, x * (1f + away * Noise(n, 156.466f) * 1.6f), y * (1f + away * Noise(n, 234.699f) * 1.1f), 0f, 73f * size, 73f * size, Color.Lerp(Rgb(3, 24, 14), Rgb(60, 235, 130), bright));
                }
        }

        private void Decrypt(float t, float c)
        {
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 1700f, 1900f, 0.2f + 0.25f * c);
            Code(t, 0.35f + 0.65f * c);
            float jump = _calm || Mathf.Sin(t * 31f) < 0.75f ? 0f : 26f * c * Mathf.Sin(Mathf.Floor(t * 18f) * 5f), y = 400f * Mathf.Cos(Mathf.Pow(c, 1.8f) * 9f * Mathf.PI);
            Card(false, jump, 0f, 1f, 1f, 0f, 0.3f * c, 0.3f + 0.5f * c);
            Pixels(t, late => Mathf.Clamp01((c * 1.7f - late) / 0.12f), 0f);
            Q(_sparks, FxShapes.Glow, _pale, 0f, y, 1000f, 22f, 1f); // the reader goes up and down, faster and faster
            Q(_sparks, FxShapes.Glow, _main, 0f, y, 1100f, 150f, 0.7f);
        }

        private void DecryptAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.5f), glitch = _calm || f < 0f || f > 0.45f ? 0f : 38f * Mathf.Sin(Mathf.Floor(u * 28f) * 7f) * (1f - f / 0.45f), scale = Slam(f, 0.14f);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2300f * _strength, 2200f, Mathf.Lerp(0.35f, 1f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1000f, 1300f, Mathf.Lerp(0.2f, 0.8f, fade));
            Code(u * 0.6f + 2f, Mathf.Lerp(0.5f, 1f, fade));
            for (int k = 0; k < 4; k++) // frames running outwards
            {
                float r = (u - k * 0.13f) / 0.8f;
                if (r <= 0f || r >= 1f) continue;
                float z = Mathf.Lerp(1f, 3.4f, 1f - (1f - r) * (1f - r)) * _strength, w = W / 2f * z, h = H / 2f * z, e = 9f * z, a = (1f - r) * (_calm ? 0.4f : 0.9f);
                var color = k % 2 != 0 ? _main : _pale;
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(_rubble, -w, side * h - e, w, side * h + e, color, a);
                    Box(_rubble, side * w - e, -h, side * w + e, h, color, a);
                }
            }
            Card(true, Leaving ? 0f : glitch, 0f, scale, scale, 0f, 0f, 0.5f + 0.2f * Mathf.Sin(u * 3f));
            if (u < 0.9f) Pixels(u, late => Mathf.Clamp01((late * 0.6f + 0.3f - u) / 0.15f), 2.4f * _strength * (1f - Fall(u, 3f)));
            float y = Mathf.Lerp(-460f, 1400f, u * 0.35f % 1f);
            if (y < 460f && u > 0.5f)
            {
                Q(_sparks, FxShapes.Glow, _pale, 0f, y, 760f, 14f, 0.7f);
                Q(_sparks, FxShapes.Glow, _main, 0f, y, 800f, 120f, 0.35f);
            }
            Burst(u, 90, MainOrPale, 0f, 0.9f);
        }

        // ---- Thousand cuts

        private static Slash[] MakeSlashes() => new[] { (0.62f, -40f), (-0.75f, 60f), (0.12f, 150f), (1.25f, 70f), (-0.3f, -170f), (-1.2f, -60f), (0.85f, -230f) }.Select((c, i) =>
        {
            var (angle, off) = c;
            Vector2 way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), mid = new Vector2(-way.y, way.x) * off;
            float Far(Vector2 d) => Mathf.Min((Mathf.Sign(d.x) * W / 2f - mid.x) / d.x, (Mathf.Sign(d.y) * H / 2f - mid.y) / d.y); // to the card's edge
            return new Slash { At = MomentInfo.Of(MomentKind.ThousandCuts).Beats[i], Angle = angle, From = mid - way * Far(-way), To = mid + way * Far(way) };
        }).ToArray();

        private static Slice[] MakeSlices()
        {
            var parts = new List<Vector2[]> { new[] { new Vector2(-W / 2f, -H / 2f), new Vector2(W / 2f, -H / 2f), new Vector2(W / 2f, H / 2f), new Vector2(-W / 2f, H / 2f) } };
            foreach (var cut in Slashes)
            {
                var next = new List<Vector2[]>();
                foreach (var p in parts)
                    for (int s = 1; s >= -1; s -= 2)
                    {
                        float Side(Vector2 v) => ((cut.To.x - cut.From.x) * (v.y - cut.From.y) - (cut.To.y - cut.From.y) * (v.x - cut.From.x)) * s;
                        var half = new List<Vector2>();
                        for (int i = 0; i < p.Length; i++)
                        {
                            Vector2 a = p[i], b = p[(i + 1) % p.Length];
                            float da = Side(a), db = Side(b);
                            if (da >= 0f) half.Add(a);
                            if (da * db < 0f) half.Add(Vector2.Lerp(a, b, da / (da - db)));
                        }
                        if (half.Count > 2) next.Add(half.ToArray());
                    }
                parts = next;
            }
            return parts.Select((p, n) =>
            {
                var mid = p.Aggregate(Vector2.zero, (sum, v) => sum + v) / p.Length;
                return new Slice { Mid = mid, Corners = p.Select(v => v - mid).ToArray(), Speed = Mathf.Lerp(700f, 1900f, Noise(n * 127.1f, 311.7f)), Spin = Mathf.Lerp(-4f, 4f, Noise(n * 127.1f, 623.4f)) };
            }).ToArray();
        }

        private void Blades(float t, float _)
        {
            float last = 0f, quiet = Smooth((t - 1.55f) / 0.15f);
            foreach (var b in Slashes)
                if (t > b.At) last = Mathf.Max(last, Fall(t - b.At, 9f));
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 1700f, 1900f, 0.12f * (1f - quiet) + (_calm ? 0.2f : 0.5f) * last);
            float jolt = _calm ? 0f : 14f * last * Mathf.Sin(t * 120f);
            Card(false, jolt, 0f, 1f, 1f, 0f, Mathf.Lerp(0.35f, 0.93f, quiet), 0.15f * (1f - quiet) + last * 0.8f);
            foreach (var b in Slashes)
            {
                float a = t - b.At;
                if (a <= 0f) continue;
                Line(_sparks, b.From.x + jolt, b.From.y, b.To.x + jolt, b.To.y, 9f, _pale, Mathf.Lerp(0.75f, 0.3f, quiet)); // the mark it leaves on the card
                float k = Mathf.Clamp01(a / 0.06f), young = 1f - Mathf.Clamp01(a / 0.3f);
                if (young <= 0f) continue;
                Vector2 way = new Vector2(Mathf.Cos(b.Angle), Mathf.Sin(b.Angle)) * 1500f, from = (b.From + b.To) / 2f - way, to = from + way * (2f * k);
                Line(_sparks, from.x, from.y, to.x, to.y, 34f * young + 4f, Color.white, 1.3f * young);
                Line(_sparks, from.x, from.y, to.x, to.y, 170f * young, _main, young);
            }
            float glint = Mathf.Clamp01(1f - Mathf.Abs(t - Sheathed) / 0.13f); // the sword goes back
            Q(_sparks, FxShapes.Star, Color.white, -560f, 330f, 520f * glint, 520f * glint, glint, 0.3f);
            Q(_sparks, FxShapes.Glow, _pale, -560f, 330f, 900f * glint, 16f, glint, -0.5f);
        }

        private void BladesAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.7f), flash = Fall(u, 2.4f), l = 1700f * Out(u / 0.3f) * _strength, scale = Slam(f, 0.12f);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2300f * _strength, 2300f * _strength, Mathf.Lerp(0.4f, 1f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1000f, 1300f, Mathf.Lerp(0.2f, 0.9f, fade));
            foreach (var b in Slashes) // every cut at once
            {
                Vector2 mid = (b.From + b.To) / 2f, way = new Vector2(Mathf.Cos(b.Angle), Mathf.Sin(b.Angle)) * l;
                Line(_light, mid.x - way.x, mid.y - way.y, mid.x + way.x, mid.y + way.y, 26f, _pale, Mathf.Lerp(0.16f, 1.2f, flash));
                Line(_light, mid.x - way.x, mid.y - way.y, mid.x + way.x, mid.y + way.y, 150f, _main, Mathf.Lerp(0.3f, 1f, flash));
            }
            Card(true, 0f, 5f * Mathf.Sin(u * 1.5f), scale, scale, 0f, 0f, 0.5f + 0.25f * Mathf.Sin(u * 2.6f));
            if (u < 1.7f)
                foreach (var p in Slices) // the dark slides off along the cuts
                {
                    float free = Mathf.Max(0f, u - 0.18f), gone = Mathf.Clamp01((1.7f - u) * 1.5f);
                    var at = p.Mid + p.Mid.normalized * (60f * Mathf.Clamp01(u / 0.3f) + p.Speed * free * _strength) + new Vector2(0f, 700f * free * free);
                    Fill(_shards, p.Corners, at.x, at.y, p.Spin * free, 1.03f, 1.03f, _main, gone);
                    Fill(_shards, p.Corners, at.x, at.y, p.Spin * free, 0.97f, 0.97f, Rgb(22, 8, 14), gone);
                }
            Burst(u, 150, MainOrPale, 200f, 1.2f);
            Rising(_sparks, u, 45, _main, 1.6f);
        }

        // ---- Summoning

        /// <summary>A magic circle, drawn as far as done (0-1).</summary>
        private void MagicCircle(float x, float y, float r, float flat, float spin, float done, float alpha)
        {
            Vector2 At(float a, float d) => new Vector2(x + Mathf.Cos(a) * d, y + Mathf.Sin(a) * d * flat);
            void Arc(float d, float from, float width, Color c)
            {
                for (int i = 0; i < 48 && i / 48f <= done; i++)
                {
                    float a = from + i / 48f * Tau;
                    Vector2 p = At(a, d), q = At(a + Tau / 48f, d);
                    Line(_light, p.x, p.y, q.x, q.y, width, c, alpha * 0.75f, 2.4f);
                }
            }
            Arc(r, spin, 30f, _main);
            Arc(r, spin, 9f, Gold);
            Arc(r * 0.8f, -spin, 10f, Gold);
            Arc(r * 0.42f, spin, 10f, _pale);
            for (int i = 0; i < 6; i++) // the six-pointed star
            {
                float k = Mathf.Clamp01(done * 6f - i), a = -spin + i % 3 * Tau / 3f + (i > 2 ? Mathf.PI / 3f : 0f);
                if (k <= 0f) continue;
                Vector2 p = At(a, r * 0.8f), q = Vector2.Lerp(p, At(a + Tau / 3f, r * 0.8f), k);
                Line(_light, p.x, p.y, q.x, q.y, 26f, _main, alpha * 0.8f);
                Line(_light, p.x, p.y, q.x, q.y, 8f, Gold, alpha);
            }
            for (int i = 0; i < 12 && i / 12f <= done; i++) // the signs between the rings
            {
                float a = spin + i / 12f * Tau, z = r * 0.055f;
                var mid = At(a, r * 0.9f);
                for (int n = 0; n < 3; n++)
                {
                    float q = a + (i * 5 + n * 7) % 6 * Mathf.PI / 6f, px = Mathf.Cos(q) * z, py = Mathf.Sin(q) * z * flat;
                    float cx = mid.x + Mathf.Cos(a + 1.57f) * (n - 1) * z * 0.6f, cy = mid.y + Mathf.Sin(a + 1.57f) * (n - 1) * z * 0.6f * flat;
                    Line(_light, cx - px, cy - py, cx + px, cy + py, 9f, _pale, alpha);
                }
            }
        }

        private void Summon(float t, float c)
        {
            float done = Mathf.Clamp01(t / 1.3f), up = Smooth((t - 1.05f) / 1.25f), beam = Smooth((t - 1f) / 0.9f), y = Mathf.Lerp(430f, 0f, up), z = Mathf.Lerp(0.001f, 0.92f, up);
            Q(_light, FxShapes.Glow, _main, 0f, 430f, 2300f, 760f, 0.25f + 0.6f * c);
            Q(_light, FxShapes.Glow, _main, 0f, -100f, 900f * beam, 2300f, beam * 0.8f);
            Q(_light, FxShapes.Glow, _pale, 0f, -100f, 420f * beam, 2300f, beam * 0.6f);
            MagicCircle(0f, 430f, 720f, 0.24f, t * 0.6f + c * c * c * 5f, done, 0.8f + 0.5f * beam);
            foreach (var b in _pulledBits)
            {
                float p = (b.Phase + t * (0.4f + beam)) % 1f;
                Q(_light, FxShapes.Star, b.Hue % 3 != 0 ? _main : Gold, Mathf.Cos(b.Angle) * b.From * 0.5f, 430f + Mathf.Sin(b.Angle) * 130f - p * 1000f, b.Size * 1.4f, b.Size * 1.4f, Mathf.Sin(Mathf.PI * p) * beam);
            }
            Card(false, 0f, y, z * Mathf.Abs(Mathf.Cos(up * 5f * Mathf.PI)), z, 0f, 0f, up * 1.1f);
            Q(_sparks, FxShapes.Glow, _pale, 0f, y, 900f * z + 200f, 1200f * z + 80f, beam * (1f - up * 0.6f));
        }

        private void SummonAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.5f), away = 1f - Fall(u, 5f), scale = Slam(f, 0.35f);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2400f * _strength, 2300f * _strength, Mathf.Lerp(0.4f, 1f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, -100f, 700f * fade + 1f, 2400f, fade);
            MagicCircle(0f, 0f, 610f * away * Mathf.LerpUnclamped(1f, _strength, 0.3f), 1f, u * 0.35f + 3f * away, 1f, Mathf.Lerp(0.75f, 1.3f, fade)); // stands up behind the card
            MagicCircle(0f, 450f, 760f, 0.2f, -u * 0.5f, 1f, 0.45f);
            Rings(u, new[] { _pale, _main, Gold }, 0.12f, 0.9f, 4200f);
            Card(true, 0f, 8f * Mathf.Sin(u * 1.6f), scale, scale, 0f, 0f, 0.6f + 0.25f * Mathf.Sin(u * 2.6f));
            Burst(u, 170, h => h % 3 == 0 ? _main : h % 3 == 1 ? Gold : _pale, 0f);
            Rising(_sparks, u, 60, _main, 2f);
        }

        // ---- Fireworks

        private void Shell(float age, float x, float y, float size, float hue, int count = 34)
        {
            if (age <= 0f || age > 1.7f) return;
            float left = 1f - age / 1.7f, far = size * (1f - Fall(age, 3.2f));
            Color a = Hue(hue), b = Hue(hue + 4f);
            if (age < 0.25f) Q(_light, FxShapes.Glow, Color.white, x, y, size * 1.6f, size * 1.6f, (1f - age / 0.25f) * (_calm ? 0.3f : 0.9f));
            Q(_light, FxShapes.Glow, a, x, y, size * 2f, size * 2f, 0.35f * left);
            for (int i = 0; i < count; i++)
            {
                bool inner = i % 3 == 0;
                float way = i / (float)count * Tau + hue, d = far * (inner ? 0.55f : 0.95f + 0.1f * Mathf.Sin(i * 7f)), cos = Mathf.Cos(way), sin = Mathf.Sin(way);
                float px = x + cos * d, py = y + sin * d + 130f * age * age, z = size * 0.12f * (0.4f + left);
                Q(_light, FxShapes.Glow, inner ? b : a, px - cos * d * 0.16f, py - sin * d * 0.16f, d * 0.42f + 1f, z * 0.35f, left, way);
                Q(_light, FxShapes.Star, age > 0.7f && (i + (int)(age * 16f)) % 2 != 0 ? Color.white : inner ? b : a, px, py, z, z, left * 1.2f);
            }
        }

        private void Fireworks(float t, float c)
        {
            Sky(t, 0f);
            float up = Smooth((t - 1.35f) / 0.95f), y = Mathf.Lerp(980f, 0f, up), z = Mathf.Lerp(0.3f, 0.95f, up);
            Q(_light, FxShapes.Glow, Rgb(60, 50, 130), 0f, 620f, 3000f, 900f, 0.5f);
            foreach (var r in Rockets)
            {
                float a = t - r.At, k = Mathf.Clamp01(a / 0.5f);
                if (a <= 0f) continue;
                if (a >= 0.5f) { Shell(a - 0.5f, r.X, r.Y, r.Size, r.Hue); continue; }
                for (int i = 0; i < 9; i++)
                {
                    float q = 1f - Mathf.Max(0f, k - i * 0.035f), rise = 1f - q * q;
                    Q(_light, FxShapes.Glow, i != 0 ? Rgb(255, 190, 90) : Color.white, Mathf.Lerp(r.X * 0.75f, r.X, rise), Mathf.Lerp(680f, r.Y, rise), 34f - i * 2.5f, 60f, 1f - i / 9f);
                }
            }
            bool launched = t > 1.35f;
            for (int i = 0; i < 24 && launched; i++)
            {
                float age = i / 24f;
                Q(_light, FxShapes.Glow, i < 6 ? _pale : _main, Mathf.Sin(t * 50f + i * 3f) * 40f * age, y + 260f * z + age * 620f, 360f * z * (1f - age) + 20f, 420f * z * (1f - age) + 20f, (1f - age) * 0.8f);
            }
            Card(false, _calm ? 0f : 10f * Mathf.Sin(t * 60f) * up, y, z * Mathf.Max(0.05f, Mathf.Abs(Mathf.Cos(up * 6f * Mathf.PI))), launched ? z : 0.001f, 0f, 0f, launched ? 0.8f * c : 0f);
            for (int i = 0; i < 60 && launched; i++)
            {
                var b = _sparkBits[i];
                float age = (t * 2.4f + b.Turn) % 1f;
                Q(_sparks, FxShapes.Star, _pale, Mathf.Cos(b.Angle) * 240f * age, y + 330f * z + 500f * age, b.Size * 0.8f, b.Size * 0.8f, 1f - age);
            }
        }

        private static readonly float[] ShowTimes = { 0.45f, 2.3f, 4.1f };

        private void FireworksAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.4f), scale = Slam(f, 0.45f);
            Sky(u, 0f);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2300f * _strength, 2300f * _strength, Mathf.Lerp(0.25f, 1f, fade));
            Q(_light, FxShapes.Glow, Rgb(60, 50, 130), 0f, 620f, 3000f, 900f, 0.5f);
            Shell(u, 0f, 0f, 1350f * _strength, 0f, 60);
            Shell(u - 0.08f, 0f, 0f, 950f * _strength, 9f, 44);
            foreach (var r in Rockets)
                foreach (float again in ShowTimes) Shell(u - again - r.At * 0.9f, r.X * 1.05f, r.Y, r.Size, r.Hue + 7f * again); // the show goes on
            Card(true, 0f, 5f * Mathf.Sin(u * 1.6f), scale, scale, 0f, 0f, 0.55f + 0.25f * Mathf.Sin(u * 3f));
            Burst(u, 200, h => Hue(h), 260f, 1.1f);
        }
    }
}
