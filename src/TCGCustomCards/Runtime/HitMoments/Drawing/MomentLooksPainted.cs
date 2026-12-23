using System;
using System.Linq;
using UnityEngine;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>Dragon and Lucky reels, painted with colours that run into each other (y down, angles in radians).</summary>
    internal sealed partial class MomentDrawing
    {
        // ---- shared parts

        private static Vector2 At(float x, float y) => new Vector2(x, -y);
        private static Color Blend(Color a, Color b, Color c, float k) => k < 0.5f ? Color.Lerp(a, b, k * 2f) : Color.Lerp(b, c, k * 2f - 1f);
        private static Color Dim(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        /// <summary>A rounded thing: light in the middle (moved towards the lamp, up and left), its rim another colour.</summary>
        private static void Puff(FxShapes l, Vector2[] shape, float x, float y, float angle, float wide, float high, Color middle, Color rim, float alpha = 1f, float lamp = 0.25f)
        {
            if (alpha <= 0.003f) return;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle), cx = 0f, cy = 0f, reach = 0f;
            foreach (var p in shape) { cx += p.x / shape.Length; cy += p.y / shape.Length; }
            foreach (var p in shape) reach += (Mathf.Abs(p.x - cx) * Mathf.Abs(wide) + Mathf.Abs(p.y - cy) * Mathf.Abs(high)) / shape.Length;
            Vector2 Put(float px, float py) => At(x + px * wide * cos - py * high * sin, y + px * wide * sin + py * high * cos);
            Vector2 Rim(int i) { var p = shape[i % shape.Length]; return Put(p.x, p.y); }
            var mid = Put(cx, cy) + new Vector2(-0.5f, 0.8f) * (lamp * reach);
            Color a = Fade(middle, alpha), b = Fade(rim, alpha);
            for (int i = 0; i < shape.Length; i += 2) l.Shaded(mid, Rim(i), Rim(i + 1), Rim(Mathf.Min(i + 2, shape.Length)), a, b, b, b);
        }

        private static void Shade(FxShapes l, float x0, float y0, float x1, float y1, Color top, Color bottom) => l.Shaded(At(x0, y0), At(x1, y0), At(x1, y1), At(x0, y1), top, top, bottom, bottom);

        /// <summary>A feather, a lock of hair, a horn: from a root along a bending line to a point. Its middle is lighter, one side in shadow.</summary>
        private static void Feather(FxShapes l, float x, float y, float angle, float length, float wide, float bend, Color root, Color mid, Color tip, float alpha = 1f, float rootWide = 0.35f, int rows = 6)
        {
            if (alpha <= 0.003f) return;
            Vector2 a0 = default, m0 = default, b0 = default;
            Color ca0 = default, cm0 = default, cb0 = default;
            for (int i = 0; i <= rows; i++)
            {
                float s = i / (float)rows, dir = angle + bend * s, half = wide * 0.5f * Mathf.Max(rootWide * (1f - s), Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Min(s, 0.999f), 0.8f)), 0.8f));
                float nx = -Mathf.Sin(dir) * half, ny = Mathf.Cos(dir) * half;
                var c = Fade(Blend(root, mid, tip, s), alpha);
                Vector2 a1 = At(x + nx, y + ny), m1 = At(x, y), b1 = At(x - nx, y - ny);
                Color ca1 = Dim(c, 0.62f), cm1 = Color.Lerp(c, Fade(Color.white, alpha), 0.2f), cb1 = Dim(c, 0.9f);
                if (i > 0)
                {
                    l.Shaded(a0, a1, m1, m0, ca0, ca1, cm1, cm0);
                    l.Shaded(m0, m1, b1, b0, cm0, cm1, cb1, cb0);
                }
                a0 = a1; m0 = m1; b0 = b1; ca0 = ca1; cm0 = cm1; cb0 = cb1;
                x += Mathf.Cos(dir) * length / rows;
                y += Mathf.Sin(dir) * length / rows;
            }
        }

        /// <summary>A tongue of fire: licks up from x, y, soft at its sides.</summary>
        private static void Tongue(FxShapes l, float x, float y, float wide, float tall, float seed, float t, Color root, Color mid, Color tip, float alpha, float lean = 0f)
        {
            if (alpha <= 0.003f || tall < 2f) return;
            const int rows = 9;
            Vector2 a0 = default, m0 = default, b0 = default;
            Color c0 = default, e0 = default;
            for (int i = 0; i <= rows; i++)
            {
                float s = i / (float)rows, sway = (0.55f * Mathf.Sin(s * 4.2f - t * 8f + seed) + 0.3f * Mathf.Sin(s * 8f - t * 13f + seed * 2.3f)) * wide * s;
                float half = wide * 0.5f * Mathf.Pow(1f - s, 0.8f) * (1f + 0.45f * s * Mathf.Sin(s * 9f - t * 11f + seed * 1.7f)) * Mathf.Min(1f, 0.55f + s * 3f);
                float px = x + sway + lean * s * s, py = y - tall * s;
                var c = Blend(root, mid, tip, s);
                c = Fade(c, alpha * Mathf.Min(1f, s * 6f) * Mathf.Pow(1f - s, 0.6f));
                var e = Fade(Color.Lerp(c, tip, 0.6f), 0f);
                Vector2 a1 = At(px - half, py), m1 = At(px, py), b1 = At(px + half, py);
                if (i > 0)
                {
                    l.Shaded(m0, a0, a1, m1, c0, e0, e, c);
                    l.Shaded(m0, b0, b1, m1, c0, e0, e, c);
                }
                a0 = a1; m0 = m1; b0 = b1; c0 = c; e0 = e;
            }
        }

        // ---- Dragon

        private static readonly Color Scarlet = Rgb(222, 36, 28), Crimson = Rgb(150, 12, 22), Belly = Rgb(255, 206, 110), Horn = Rgb(255, 240, 205);
        private const int BodyParts = 104, BodyCuts = 13;
        private readonly Vector2[] _bodyPut = new Vector2[BodyCuts], _bodyWas = new Vector2[BodyCuts];
        private readonly float[] _bodyLight = new float[BodyCuts], _bodyLightWas = new float[BodyCuts];

        private static float BodyThick(float i) => i < 9f ? Mathf.Lerp(50f, 70f, i / 9f) : 72f * Mathf.Pow(1f - (i - 9f) / (BodyParts - 8f), 0.62f) + 5f;

        /// <summary>The dragon: where each part of it is (z > 0 = in front of the card), painted from the tail to the head.</summary>
        private void Coils(Func<float, Vector3> at, bool front, float alpha, float t)
        {
            const float step = 0.0172f;
            if (alpha <= 0.003f) return;
            var l = front ? _shards : _rubble;
            for (int pass = 0; pass < 2; pass++) // fins and legs, then the body over their roots
                for (int i = BodyParts; i >= 1; i--)
                {
                    var p = at(i * step);
                    Vector2 way = (Vector2)at(i * step - 0.02f) - (Vector2)p;
                    float a = Mathf.Atan2(way.y, way.x), thick = BodyThick(i), belly = Mathf.Clamp(Mathf.Cos(a) * 1.7f, -1f, 1f), deep = Mathf.Lerp(0.5f, 1f, p.z * 0.5f + 0.5f), sx = -Mathf.Sin(a), sy = Mathf.Cos(a);
                    bool here = p.z > 0f == front;
                    if (pass == 0)
                    {
                        if (!here || i < 4) continue;
                        float sign = belly < 0f ? 1f : -1f, away = Mathf.Abs(belly);
                        if (i % 3 == 0) // the mane down its back, blowing backwards
                            Feather(l, p.x - sx * belly * thick * 0.7f, p.y - sy * belly * thick * 0.7f, a + sign * (Mathf.PI / 2f + 0.55f) + 0.12f * Mathf.Sin(t * 6f - i * 0.4f), (44f + thick * 0.95f) * (0.45f + 0.55f * away), 26f + thick * 0.22f, sign * 0.7f, Dim(Rgb(255, 120, 30), deep), Dim(Rgb(255, 186, 66), deep), Dim(Rgb(255, 236, 150), deep), alpha, 0.8f, 4);
                        if ((i == 24 || i == 30 || i == 62 || i == 67) && away > 0.35f) Leg(l, p.x + sx * belly * thick * 0.55f, p.y + sy * belly * thick * 0.55f, a, -sign, thick, deep, alpha, 0.2f * Mathf.Sin(t * 4f + i));
                        continue;
                    }
                    for (int k = 0; k < BodyCuts; k++)
                    {
                        float round = Mathf.PI * (k / (BodyCuts - 1f) - 0.5f), across = Mathf.Sin(round), nx = sx * across, ny = sy * across;
                        float point = k % 2 != 0 ? thick * 0.24f : 0f; // each scale is two cuts wide and ends in a point towards the tail
                        _bodyPut[k] = At(p.x + nx * thick - Mathf.Cos(a) * point, p.y + ny * thick - Mathf.Sin(a) * point);
                        _bodyLight[k] = 0.4f + 0.5f * Mathf.Cos(round) - 0.34f * (0.5f * nx + 0.8f * ny);
                    }
                    if (here && i < BodyParts)
                        for (int k = 0; k + 1 < BodyCuts; k++)
                        {
                            bool under = Mathf.Abs(Mathf.PI * ((k + 0.5f) / (BodyCuts - 1f) - 0.5f) - belly * 1.3f) < 0.62f;
                            int row = i + (under ? 0 : k / 2 % 2); // two parts long, every other line of them shifted by one
                            Color c = under ? Belly : Rgb(238, 44, 32);
                            Color Paint(float light, float edge) // dark where the next scale lies on it
                            {
                                light = under ? Mathf.Max(light, 0.55f) : light;
                                return Fade(Dim(light < 0.85f ? Dim(c, light / 0.85f * edge) : Color.Lerp(Dim(c, edge), LightColor, (light - 0.85f) * 0.8f), deep), alpha);
                            }
                            float tail = row % 2 != 0 ? 0.95f : 1.2f, head = row % 2 != 0 ? 0.58f : 0.95f;
                            l.Shaded(_bodyWas[k], _bodyPut[k], _bodyPut[k + 1], _bodyWas[k + 1], Paint(_bodyLightWas[k], tail), Paint(_bodyLight[k], head), Paint(_bodyLight[k + 1], head), Paint(_bodyLightWas[k + 1], tail));
                        }
                    Array.Copy(_bodyPut, _bodyWas, BodyCuts);
                    Array.Copy(_bodyLight, _bodyLightWas, BodyCuts);
                }
            var h = at(0f);
            if (h.z > 0f != front) return;
            Vector2 look = (Vector2)at(-0.02f) - (Vector2)h;
            DragonHead(l, front ? _sparks : _over, h.x, h.y, Mathf.Atan2(look.y, look.x), Mathf.Lerp(0.55f, 1f, h.z * 0.5f + 0.5f), alpha, t);
        }

        private static void Leg(FxShapes l, float x, float y, float along, float side, float thick, float deep, float alpha, float swing)
        {
            float a = along + side * 2.1f + swing, b = a - side * 1.25f, kx = x + Mathf.Cos(a) * thick * 1.25f, ky = y + Mathf.Sin(a) * thick * 1.25f, fx = kx + Mathf.Cos(b) * thick * 1.05f, fy = ky + Mathf.Sin(b) * thick * 1.05f;
            for (int i = -1; i <= 2; i++) Feather(l, fx, fy, b + i * 0.42f, thick * 0.62f, thick * 0.17f, side * 0.7f, Dim(Horn, deep), Dim(Horn, deep), Dim(Rgb(255, 250, 235), deep), alpha, 1f, 3); // claws
            Feather(l, kx - Mathf.Cos(b) * thick * 0.3f, ky - Mathf.Sin(b) * thick * 0.3f, b, thick * 1.65f, thick * 0.55f, 0f, Dim(Scarlet, deep), Dim(Scarlet, deep), Dim(Crimson, deep), alpha, 0.9f, 4);
            Feather(l, x, y, a, thick * 1.6f, thick * 0.95f, 0f, Dim(Crimson, deep), Dim(Scarlet, deep), Dim(Scarlet, deep), alpha, 1f, 4);
        }

        private static readonly Vector2[] JawLow = Points(-46, 14, 20, 30, 74, 40, 112, 36, 122, 42, 108, 58, 60, 68, 0, 66, -44, 48), Mouth = Points(-10, 6, 60, 16, 112, 16, 108, 42, 60, 46, 0, 40);
        private static readonly Vector2[] Skull = Points(-78, -14, -56, -46, -14, -62, 26, -58, 50, -40, 84, -38, 108, -44, 130, -34, 140, -12, 128, 10, 96, 18, 40, 14, 2, 24, -46, 36);
        private static readonly Vector2[] Brow = Points(-14, -56, 22, -62, 54, -44, 60, -30, 34, -38, 4, -40), Nose = Points(100, -46, 118, -54, 136, -44, 142, -26, 126, -18, 106, -24);

        /// <summary>Its head, looking along the angle; it never hangs upside down.</summary>
        private void DragonHead(FxShapes l, FxShapes glow, float x, float y, float angle, float deep, float alpha, float t)
        {
            const float size = 1.55f;
            float up = Mathf.Cos(angle) < 0f ? -1f : 1f, cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            Vector2 Put(float px, float py) => new Vector2(x + (px * cos - py * up * sin) * size, y + (px * sin + py * up * cos) * size);
            void Lock(float px, float py, float a, float length, float wide, float bend, Color c0, Color c1, Color c2, float root = 0.6f, int rows = 6) { var p = Put(px, py); Feather(l, p.x, p.y, angle + up * a, length * size, wide * size, up * bend, Dim(c0, deep), Dim(c1, deep), Dim(c2, deep), alpha, root, rows); }
            void Round_(Vector2[] shape, Color c0, Color c1, float lamp = 0.25f) => Puff(l, shape, x, y, angle, size, size * up, Dim(c0, deep), Dim(c1, deep), alpha, lamp);

            for (int i = 0; i < 11; i++) // the mane
            {
                float k = i / 10f, wave = 0.12f * Mathf.Sin(t * 5f + i * 0.9f);
                Lock(-44f - 14f * Mathf.Sin(Mathf.PI * k), Mathf.Lerp(-54f, 52f, k), Mathf.PI + Mathf.Lerp(0.62f, -0.72f, k) + wave, 104f + 34f * Mathf.Sin(Mathf.PI * k) + (i % 2) * 18f, 34f, (k < 0.5f ? -0.5f : 0.5f) + wave * 2f, Rgb(196, 40, 14), i % 2 == 0 ? Rgb(255, 128, 32) : Rgb(255, 168, 50), Rgb(255, 232, 150));
            }
            for (int far = 1; far >= 0; far--) // antlers, the far one first
            {
                float d = far * 20f, dark = far == 1 ? 0.62f : 1f;
                Color h0 = Dim(Rgb(196, 140, 80), dark), h1 = Dim(Horn, dark), h2 = Dim(Rgb(255, 250, 230), dark);
                Lock(-14f + d, -50f, -2.05f, 178f, 24f, -0.75f, h0, h1, h2, 1f, 8);
                Lock(-46f + d, -100f, -1.35f, 62f, 15f, -0.6f, h0, h1, h2, 1f, 5);
                Lock(-88f + d, -140f, -1.6f, 52f, 12f, -0.6f, h1, h1, h2, 1f, 5);
            }
            for (int i = 0; i < 4; i++) Lock(-6f + i * 22f, 58f, 1.9f + i * 0.08f + 0.1f * Mathf.Sin(t * 5f + i), 54f - i * 5f, 20f, 0.6f, Rgb(214, 60, 16), Rgb(255, 150, 42), Rgb(255, 226, 140)); // beard
            Round_(JawLow, Rgb(206, 40, 32), Rgb(96, 6, 18));
            Fill(l, Mouth, x, y, angle, size, size * up, Dim(Rgb(58, 2, 12), deep), alpha);
            Lock(26f, 38f, 0.02f, 82f, 15f, -0.45f, Rgb(190, 40, 60), Rgb(238, 84, 96), Rgb(255, 130, 130), 1f, 5);
            for (int i = 0; i < 5; i++) Lock(48f + i * 14f, 40f + i * 0.5f, -Mathf.PI / 2f, i == 4 ? 24f : 12f, 9f, 0f, Horn, Horn, Color.white, 1f, 2); // lower teeth
            Round_(Skull, Rgb(255, 84, 58), Rgb(140, 10, 22), 0.4f);
            for (int i = 0; i < 7; i++) Lock(36f + i * 14f, 11f - (i > 3 ? (i - 3) * 1f : 0f), Mathf.PI / 2f, i == 5 ? 34f : i == 1 ? 22f : 13f, 10f, 0f, Horn, Horn, Color.white, 1f, 2); // upper teeth
            for (int i = 0; i < 6; i++) Round_(Points(-52 + i * 13, -18 + i % 2 * 13, -42 + i * 13, -26 + i % 2 * 13, -32 + i * 13, -18 + i % 2 * 13, -42 + i * 13, -8 + i % 2 * 13), Rgb(255, 112, 70), Rgb(186, 22, 24)); // scales on its cheek
            for (int i = 0; i < 3; i++) Lock(-44f + i * 7f, 8f + i * 13f, Mathf.PI - 0.25f - i * 0.25f, 62f - i * 8f, 24f, 0.35f, Rgb(170, 16, 22), Rgb(240, 92, 34), Rgb(255, 214, 110)); // ear and cheek fins
            Round_(Nose, Rgb(255, 214, 120), Rgb(206, 92, 28));
            Fill(l, Points(120, -40, 130, -38, 132, -31, 122, -32), x, y, angle, size, size * up, Dim(Rgb(70, 4, 10), deep), alpha);
            Fill(l, Points(2, -36, 24, -44, 44, -34, 34, -22, 12, -22), x, y, angle, size, size * up, Rgb(40, 0, 6), alpha);
            Round_(Points(8, -34, 24, -40, 39, -32, 31, -25, 14, -25), Rgb(255, 255, 190), Rgb(255, 170, 20), 0f);
            Fill(l, Points(23, -39, 27, -32, 24, -25, 20, -32), x, y, angle, size, size * up, Rgb(30, 0, 0), alpha);
            Round_(Brow, Rgb(255, 214, 110), Rgb(200, 66, 22));
            var eye = Put(24f, -32f);
            Q(glow, FxShapes.Glow, Rgb(255, 220, 90), eye.x, eye.y, 110f, 110f, 0.7f * alpha);
            for (int far = 1; far >= 0; far--) Lock(118f - far * 8f, -8f + far * 4f, -0.5f + far * 0.9f + 0.14f * Mathf.Sin(t * 3.2f + far), 190f, 8f, (far == 1 ? 2.3f : -2.4f) + 0.35f * Mathf.Sin(t * 2.7f + far * 2f), Belly, Rgb(255, 186, 66), Rgb(255, 240, 190), 1.4f, 10); // whiskers
        }

        private void Dragon(float t, float c)
        {
            float fly = 5.6f * Mathf.Pow(c, 1.35f), dive = Smooth((t - 2.1f) / 0.3f);
            Vector3 Path(float q) // up around the card, then into it
            {
                float p = fly - q * 1.5f, a = p * 2.35f - 1.2f, r = 1f - dive * Mathf.Clamp01(1f - q * 2.2f);
                return new Vector3(Mathf.Sin(a) * 540f * r, Mathf.Lerp(1000f, -330f, p / 4.6f) * r + 26f * Mathf.Sin(p * 5f) * r, Mathf.Cos(a));
            }
            var head = Path(0f);
            Q(_light, FxShapes.Glow, _main, 0f, 100f, 2200f, 2000f, 0.2f + 0.5f * c);
            Q(_light, FxShapes.Glow, _pale, head.x, head.y, 800f, 800f, 0.45f);
            Rising(_light, t, 60, _main, 2.5f);
            Coils(Path, false, 1f, t);
            Card(false, _calm ? 0f : 6f * c * c * c * Mathf.Sin(t * 100f), 0f, 0.88f, 0.88f, 0.05f * Mathf.Sin(t * 3f), 0.25f, 0.2f + 0.8f * c);
            Coils(Path, true, 1f, t);
            Q(_sparks, FxShapes.Glow, _pale, 0f, 0f, 1500f * dive + 1f, 1500f * dive + 1f, dive);
        }

        private void DragonAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.5f), away = Out(f / 0.9f), seen = Mathf.Clamp01(f * 4f), scale = Slam(f, 0.4f);
            Vector3 Path(float q) // round and round, behind the card's top and in front of its foot
            {
                float a = 1.2f + 4.5f * away + u * 1.05f - q * 1.75f, r = Mathf.Lerp(0.15f, 1f, away);
                return new Vector3(Mathf.Cos(a) * 760f * r, 60f + Mathf.Sin(a) * 400f * r + 32f * Mathf.Sin(a * 3f), Mathf.Sin(a));
            }
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2400f * _strength, 2200f, Mathf.Lerp(0.4f, 1f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1200f, 1500f, Mathf.Lerp(0.35f, 1f, fade));
            for (int i = 0; i < 20; i++) R(_light, i / 20f * Tau - u * 0.15f, 1800f * Out(u / 0.3f), 300f, i % 2 != 0 ? _pale : _main, Mathf.Lerp(0.12f, 0.8f, fade));
            Rings(u, new[] { _pale, _main, _pale }, 0.12f, 0.9f, 4200f);
            Coils(Path, false, seen, u);
            Card(true, 0f, 5f * Mathf.Sin(u * 1.5f), scale, scale, 0f, 0f, 0.55f + 0.25f * Mathf.Sin(u * 3f));
            Coils(Path, true, seen, u);
            Burst(u, 180, h => h % 3 != 0 ? _pale : _main, 150f);
            Rising(_sparks, u, 60, _pale, 2f);
        }

        // ---- Lucky reels

        private static readonly float[] ReelStops = MomentInfo.Of(MomentKind.LuckyReels).Beats; // the left and the right reel; the middle one stops with the hit
        private const float WindowHigh = 452f, SideReel = 598f, SideStep = 330f, MiddleHalf = 306f, SideHalf = 214f;
        private static readonly Color Cream = Rgb(255, 246, 226), Lacquer = Rgb(196, 14, 40), DarkLacquer = Rgb(70, 0, 20), GoldDark = Rgb(120, 66, 12), GoldMid = Rgb(226, 158, 52), GoldLight = Rgb(255, 238, 170);
        private static readonly Vector2[] Coin16 = Circle(16), Star5 = Enumerable.Range(0, 10).Select(i => new Vector2(Mathf.Sin(i * Tau / 10f), -Mathf.Cos(i * Tau / 10f)) * (i % 2 == 0 ? 1f : 0.45f)).ToArray();
        private static readonly Vector2[] BellShape = Points(-16, -104, 16, -104, 34, -84, 56, -44, 64, 16, 96, 62, 96, 76, -96, 76, -96, 62, -64, 16, -56, -44, -34, -84);

        /// <summary>A polished gold bar, lying or standing.</summary>
        private static void Bar(FxShapes l, float x0, float y0, float x1, float y1, float alpha, float lit = 0f)
        {
            Color dark = Fade(Color.Lerp(GoldDark, GoldMid, lit), alpha), light = Fade(Color.Lerp(GoldLight, Color.white, lit), alpha), mid = Fade(Color.Lerp(GoldMid, GoldLight, lit), alpha);
            if (x1 - x0 > y1 - y0)
            {
                float m = Mathf.Lerp(y0, y1, 0.35f);
                Shade(l, x0, y0, x1, m, mid, light);
                Shade(l, x0, m, x1, y1, light, dark);
                return;
            }
            float w = Mathf.Lerp(x0, x1, 0.35f);
            l.Shaded(At(x0, y0), At(w, y0), At(w, y1), At(x0, y1), mid, light, light, mid);
            l.Shaded(At(w, y0), At(x1, y0), At(x1, y1), At(w, y1), light, dark, dark, light);
        }

        private void Symbol(FxShapes l, int kind, float x, float y, float s, float alpha)
        {
            Q(l, FxShapes.Glow, DarkLacquer, x, y + 104f * s, 330f * s, 60f * s, 0.35f * alpha); // it stands on the drum
            if (kind == 0) // seven
            {
                void Part(float d, Color top, Color bottom)
                {
                    Shade(l, x + (-104f - d) * s, y + (-116f - d) * s, x + (108f + d) * s, y + (-54f + d) * s, Fade(top, alpha), Fade(top, alpha));
                    l.Shaded(At(x + (36f - d) * s, y + (-56f) * s), At(x + (108f + d) * s, y + (-56f) * s), At(x + (10f + d) * s, y + (112f + d) * s), At(x + (-62f - d) * s, y + (112f + d) * s), Fade(top, alpha), Fade(top, alpha), Fade(bottom, alpha), Fade(bottom, alpha));
                }
                Part(16f, GoldLight, GoldDark);
                Part(9f, GoldDark, GoldDark);
                Part(4f, Rgb(255, 70, 70), Rgb(160, 0, 24));
                Shade(l, x - 96f * s, y - 110f * s, x + 100f * s, y - 88f * s, Fade(Color.white, 0.6f * alpha), Fade(Color.white, 0.05f * alpha));
            }
            else if (kind == 1) // a cut stone
            {
                float[] gx = { -112f, -62f, 0f, 62f, 112f };
                for (int i = 0; i < 4; i++)
                {
                    float a = gx[i], b = gx[i + 1];
                    Color up = Fade(i % 2 == 0 ? Rgb(200, 248, 255) : Rgb(96, 214, 250), alpha), down = Fade(new[] { Rgb(120, 226, 255), Rgb(38, 160, 232), Rgb(20, 116, 206), Rgb(10, 78, 160) }[i], alpha), foot = Fade(Rgb(8, 60, 140), alpha);
                    l.Shaded(At(x + a * s, y - 36f * s), At(x + a * 0.6f * s, y - 92f * s), At(x + b * 0.6f * s, y - 92f * s), At(x + b * s, y - 36f * s), up, Fade(Color.white, alpha), up, down);
                    l.Shaded(At(x + a * s, y - 36f * s), At(x + b * s, y - 36f * s), At(x, y + 108f * s), At(x, y + 108f * s), down, down, foot, foot);
                }
                Q(l, FxShapes.Star, Color.white, x - 46f * s, y - 60f * s, 110f * s, 110f * s, 0.9f * alpha);
            }
            else if (kind == 2) // cherries
            {
                Feather(l, x - 46f * s, y + 20f * s, -1.15f, 128f * s, 13f * s, 0.35f, Rgb(70, 110, 30), Rgb(96, 150, 40), Rgb(60, 96, 26), alpha, 1f);
                Feather(l, x + 52f * s, y + 34f * s, -1.85f, 138f * s, 13f * s, 0.2f, Rgb(70, 110, 30), Rgb(96, 150, 40), Rgb(60, 96, 26), alpha, 1f);
                Feather(l, x + 14f * s, y - 98f * s, 0.25f, 112f * s, 56f * s, 0.4f, Rgb(40, 140, 50), Rgb(90, 200, 70), Rgb(30, 110, 40), alpha);
                for (int i = 0; i < 2; i++)
                {
                    float cx = x + (i == 0 ? -50f : 50f) * s, cy = y + (i == 0 ? 52f : 64f) * s;
                    Puff(l, Round, cx, cy, 0f, 54f * s, 54f * s, Rgb(255, 84, 92), Rgb(126, 0, 26), alpha, 0.4f);
                    Q(l, FxShapes.Glow, Color.white, cx - 18f * s, cy - 22f * s, 44f * s, 34f * s, 0.9f * alpha);
                }
            }
            else if (kind == 3) // bell
            {
                Puff(l, Round, x, y + 88f * s, 0f, 24f * s, 24f * s, GoldLight, GoldDark, alpha);
                Puff(l, BellShape, x, y, 0f, 1.08f * s, 1.06f * s, GoldDark, GoldDark, alpha);
                Puff(l, BellShape, x, y, 0f, s, s, Rgb(255, 240, 160), Rgb(204, 122, 22), alpha, 0.5f);
                Shade(l, x - 86f * s, y + 44f * s, x + 86f * s, y + 54f * s, Fade(GoldDark, 0.7f * alpha), Fade(GoldDark, 0.2f * alpha));
            }
            else // star
            {
                Puff(l, Star5, x, y, 0f, 128f * s, 128f * s, GoldDark, GoldDark, alpha, 0f);
                Puff(l, Star5, x, y, 0f, 114f * s, 114f * s, Rgb(255, 246, 170), Rgb(240, 150, 24), alpha, 0f);
            }
        }

        /// <summary>One window with its drum: what passes by after run turns (whole = stopped), 0 = a seven, or the card in the middle one.</summary>
        private void Reel(FxShapes l, float x, float half, float step, float run, int order, float size, bool middle, float spin, float lit, float alpha)
        {
            Color rim = Fade(Rgb(96, 70, 60), alpha), face = Fade(Color.Lerp(Cream, Rgb(255, 226, 130), lit), alpha);
            Shade(l, x - half, -WindowHigh, x + half, -WindowHigh * 0.45f, rim, face);
            Shade(l, x - half, -WindowHigh * 0.45f, x + half, WindowHigh * 0.45f, face, face);
            Shade(l, x - half, WindowHigh * 0.45f, x + half, WindowHigh, face, rim);
            for (int i = Mathf.FloorToInt(run - 2f); i <= run + 2.5f; i++)
            {
                float y = (run - i) * step;
                int kind = middle ? (i % 4 + 4) % 4 : (i * order % 5 + 5) % 5;
                if (middle && kind == 0 || Mathf.Abs(y) > WindowHigh + 130f * size) continue;
                for (int k = spin > 0.12f ? 2 : 0; k >= 0; k--) Symbol(l, kind, x, y - k * 46f * spin, size, alpha * (k == 0 ? 1f - 0.35f * spin : 0.28f)); // it blurs
            }
        }

        /// <summary>Everything around the windows, over what moves in them.</summary>
        private void Cabinet(FxShapes l, FxShapes glow, float t, float lit, float alpha)
        {
            const float wide = 900f;
            Color lacquer = Fade(Lacquer, alpha), dark = Fade(DarkLacquer, alpha), clear = Fade(Rgb(30, 6, 12), 0f), shadow = Fade(Rgb(30, 6, 12), 0.85f * alpha);
            for (int i = 0; i < 3; i++) // the drums turn away at the top and the bottom
            {
                float x = (i - 1) * SideReel, half = i == 1 ? MiddleHalf : SideHalf;
                Shade(l, x - half, -WindowHigh, x + half, -WindowHigh + 170f, shadow, clear);
                Shade(l, x - half, WindowHigh - 170f, x + half, WindowHigh, clear, shadow);
            }
            Shade(l, -wide, -640f, wide, -WindowHigh, dark, lacquer);
            Shade(l, -wide, WindowHigh, wide, 640f, lacquer, dark);
            for (int side = -1; side <= 1; side += 2)
            {
                float inner = side * (MiddleHalf + SideReel - SideHalf) / 2f, half = (SideReel - SideHalf - MiddleHalf) / 2f, outer = side * (SideReel + SideHalf + wide) / 2f, rest = (wide - SideReel - SideHalf) / 2f;
                Shade(l, inner - half, -WindowHigh, inner + half, WindowHigh, lacquer, lacquer);
                Shade(l, outer - rest, -WindowHigh, outer + rest, WindowHigh, lacquer, lacquer);
                Bar(l, side * wide - 14f, -640f, side * wide + 14f, 640f, alpha, lit * 0.4f);
                Puff(l, side > 0 ? Points(30, -44, 30, 44, -34, 0) : Points(-30, -44, -30, 44, 34, 0), inner, 0f, 0f, 1f, 1f, GoldLight, GoldMid, alpha); // the line that counts
            }
            for (int i = 0; i < 3; i++) // gold around each window
            {
                float x = (i - 1) * SideReel, half = i == 1 ? MiddleHalf : SideHalf, on = i == 1 ? lit : Mathf.Max(lit, i == 0 && t > ReelStops[0] || i == 2 && t > ReelStops[1] ? 0.6f : 0f);
                Bar(l, x - half - 15f, -WindowHigh - 15f, x + half + 15f, -WindowHigh + 3f, alpha, on);
                Bar(l, x - half - 15f, WindowHigh - 3f, x + half + 15f, WindowHigh + 15f, alpha, on);
                Bar(l, x - half - 15f, -WindowHigh, x - half + 3f, WindowHigh, alpha, on);
                Bar(l, x + half - 3f, -WindowHigh, x + half + 15f, WindowHigh, alpha, on);
            }
            for (int i = 0; i < 5; i++) Symbol(l, 4, (i - 2) * 270f, -530f, 0.42f, alpha);
            for (int row = 0; row < 2; row++) // running lights
                for (int i = 0; i < 25; i++)
                {
                    float x = Mathf.Lerp(-860f, 860f, i / 24f), y = row == 0 ? -482f - 104f * (i % 2) : 494f, on = (i + (row == 0 ? 0 : 1) + (int)(t * (_calm ? 3f : 10f))) % 3 == 0 ? 1f : 0.2f;
                    if (row == 0) y = i % 2 == 0 ? -484f : -584f;
                    on = Mathf.Lerp(on, 0.65f + 0.35f * Mathf.Sin(t * 9f + i * 2f), lit);
                    Puff(l, Coin16, x, y, 0f, 11f, 11f, Color.Lerp(Rgb(120, 60, 20), Color.white, on), Color.Lerp(Rgb(70, 30, 10), Rgb(255, 214, 90), on), alpha);
                    Q(glow, FxShapes.Glow, _pale, x, y, 90f, 90f, on * 0.75f * alpha);
                }
        }

        private void Lever(float t, float alpha)
        {
            float down = t < 0.3f ? Smooth(t / 0.3f) : Fall(t - 0.3f, 6f), y = Mathf.Lerp(-250f, 210f, down), near = 1f + 0.35f * Mathf.Sin(Mathf.PI * down);
            Shade(_rubble, 900f, -40f, 950f, 110f, Fade(GoldLight, alpha), Fade(GoldDark, alpha));
            Bar(_rubble, 936f, Mathf.Min(y, 35f), 958f, Mathf.Max(y, 35f), alpha);
            Puff(_rubble, Round, 947f, y, 0f, 44f * near, 44f * near, Rgb(255, 110, 110), Rgb(130, 0, 24), alpha, 0.5f);
            Q(_rubble, FxShapes.Glow, Color.white, 933f, y - 16f, 34f, 28f, 0.8f * alpha);
        }

        /// <summary>How far a side reel is: slows down, stops at its time and settles.</summary>
        private static float SideRun(float t, int stop, float turns)
        {
            float k = t / ReelStops[stop];
            return k < 1f ? turns * (1f - Mathf.Pow(1f - k, 1.7f)) : turns + 0.1f * Fall(t - ReelStops[stop], 9f) * Mathf.Sin((t - ReelStops[stop]) * 26f);
        }

        private void ReelSpin(float t, float c)
        {
            float left = 1f - Mathf.Clamp01(c / 0.94f), run = 12f * (1f - left * left * left), shown = Smooth(t / 0.25f);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2600f, 1900f, 0.35f + 0.35f * c);
            Lever(t, shown);
            for (int i = 0; i < 2; i++)
            {
                float done = Mathf.Clamp01(t / ReelStops[i]), hit = t > ReelStops[i] ? Fall(t - ReelStops[i], 4f) : 0f;
                Reel(_rubble, i == 0 ? -SideReel : SideReel, SideHalf, SideStep, SideRun(t, i, i == 0 ? 15f : 20f), i + 1, 1f, false, Mathf.Pow(1f - done, 0.7f), done < 1f ? 0f : 0.3f + 0.7f * hit, shown);
                Q(_sparks, FxShapes.Glow, _pale, i == 0 ? -SideReel : SideReel, 0f, 760f, 900f, 0.7f * hit);
            }
            Reel(_rubble, 0f, MiddleHalf, ReelStep, run, 1, 1.75f, true, left * left, 0f, shown);
            Card(false, 0f, (run - 4f * Mathf.Floor(run / 4f + 0.5f)) * ReelStep, 0.94f, 0.94f, 0f, 0f, 0.3f + (1f - left) * 0.6f);
            Cabinet(_shards, _sparks, t, 0f, shown);
        }

        private void ReelSpinAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.5f), scale = Slam(f, 0.4f), flash = 0.55f + 0.45f * Mathf.Sin(u * (_calm ? 3f : 9f));
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2800f * _strength, 2100f, Mathf.Lerp(0.4f, 1f, fade));
            Lever(9f, 1f);
            for (int i = 0; i < 2; i++) Reel(_rubble, i == 0 ? -SideReel : SideReel, SideHalf, SideStep, i == 0 ? 15f : 20f, i + 1, 1f + 0.08f * flash * Smooth(u), false, 0f, 0.35f + 0.65f * flash, 1f);
            Reel(_rubble, 0f, MiddleHalf, ReelStep, 12f, 1, 1.75f, true, 0f, 1f, 1f);
            Cabinet(_rubble, _over, u + 9f, 1f, 1f);
            var dusk = Fade(Rgb(24, 0, 12), 0.72f * Smooth((u - 0.2f) / 0.4f)); // the side ones step back: the card and its value count now
            for (int side = -1; side <= 1; side += 2) Shade(_rubble, side * SideReel - SideHalf, -WindowHigh, side * SideReel + SideHalf, WindowHigh, dusk, dusk);
            for (int i = 0; i < 24; i++) R(_over, i / 24f * Tau + u * 0.25f, 1900f * Out(u / 0.3f), 330f, i % 2 != 0 ? _pale : _main, Mathf.Lerp(0.12f, 0.8f, fade));
            Q(_over, FxShapes.Glow, _pale, 0f, 0f, 1300f, 1500f, Mathf.Lerp(0.35f, 1f, fade));
            Rings(_over, u, new[] { _pale, _main }, 0.12f, 0.8f, 3800f);
            float flip = -Mathf.Cos(Mathf.PI * Smooth(f / 0.18f));
            Card(flip >= 0f && f >= 0f, 0f, 0f, scale * Mathf.Abs(flip), scale, 0f, 0f, 0.6f + 0.3f * Mathf.Sin(u * 6f));
            for (int i = 0; i < 130; i++) // coins
            {
                var b = _paperBits[i];
                float v = u - b.Delay * 5f;
                if (v < 0f) continue;
                float x = b.Side * (330f + (1f - Fall(v, 1.1f)) / 1.1f * b.Vx * 0.8f), y = 460f - b.Vy * 0.78f * v + 1250f * v * v, turn = Mathf.Cos(v * b.Flip + b.Turn), z = b.Size * 1.5f, flat = Mathf.Max(0.1f, Mathf.Abs(turn));
                if (y > 720f) continue;
                float ex = -Mathf.Sin(b.Turn) * z * 0.16f, ey = Mathf.Cos(b.Turn) * z * 0.16f; // its edge
                Puff(_shards, Coin16, x + ex, y + ey, b.Turn, z, z * flat, GoldMid, GoldDark);
                Puff(_shards, Coin16, x, y, b.Turn, z, z * flat, turn > 0f ? Rgb(255, 226, 120) : Rgb(236, 170, 60), Rgb(196, 118, 20), 1f, 0.5f);
                Puff(_shards, Star5, x, y, b.Turn, z * 0.62f, z * 0.62f * flat, Rgb(255, 246, 190), Rgb(238, 172, 52), 1f, 0f);
                float shine = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(v * b.Flip + b.Turn)), 12f);
                Q(_sparks, FxShapes.Star, _pale, x, y, z * 3f, z * 3f, shine);
            }
            Burst(u, 120, h => h % 3 != 0 ? _pale : _main, 300f);
        }
    }
}
