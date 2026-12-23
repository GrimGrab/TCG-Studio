using System;
using System.Linq;
using UnityEngine;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>Vault to Five colours (y down, angles in radians).</summary>
    internal sealed partial class MomentDrawing
    {
        private static readonly Vector2[] Disc = Circle(40), Nugget = Circle(12), ClimbGem = Points(0, -1, 0.78f, 0, 0, 1, -0.78f, 0), ClimbGemShine = Points(0, -1, 0, 0, -0.78f, 0);
        private static readonly float[] Bolts = MomentInfo.Of(MomentKind.Vault).Beats.Take(3).ToArray(); // Vault: its bolts in threes,
        private static readonly float Unlocked = MomentInfo.Of(MomentKind.Vault).Beats[3];              // then the door gives
        private static readonly float[] Blows = MomentInfo.Of(MomentKind.Blacksmith).Beats;
        private static readonly float[] Notes = MomentInfo.Of(MomentKind.Constellation).Beats; // when each star lights up
        private static readonly float[] Steps = MomentInfo.Of(MomentKind.RarityClimb).Beats;
        private static readonly float[] Come = MomentInfo.Of(MomentKind.FiveColors).Beats;

        /// <summary>Blacksmith: the card's outline.</summary>
        private static readonly Vector2[] Plate = Points(-W / 2 + 22, -H / 2, W / 2 - 22, -H / 2, W / 2, -H / 2 + 22, W / 2, H / 2 - 22, W / 2 - 22, H / 2, -W / 2 + 22, H / 2, -W / 2, H / 2 - 22, -W / 2, -H / 2 + 22);
        /// <summary>Constellation: x, y, and 1 for the crown's tips.</summary>
        private static readonly Vector3[] Figure =
        {
            new Vector3(-318, 428, 0), new Vector3(318, 428, 0), new Vector3(318, -410, 0), new Vector3(366, -508, 1), new Vector3(160, -438, 0),
            new Vector3(0, -520, 1), new Vector3(-160, -438, 0), new Vector3(-366, -508, 1), new Vector3(-318, -410, 0),
        };
        /// <summary>Rarity climb and Five colours: each colour and its light.</summary>
        private static readonly Color[][] ClimbColors =
        {
            new[] { Rgb(190, 205, 235), Color.white }, new[] { Rgb(40, 120, 255), Rgb(165, 215, 255) }, new[] { Rgb(175, 60, 255), Rgb(235, 185, 255) }, new[] { Rgb(255, 135, 20), Rgb(255, 228, 150) },
        };
        private static readonly Color[][] ManaColors =
        {
            new[] { Rgb(255, 226, 140), Rgb(255, 250, 225) }, new[] { Rgb(40, 130, 255), Rgb(170, 220, 255) }, new[] { Rgb(150, 60, 220), Rgb(220, 170, 255) }, new[] { Rgb(255, 62, 28), Rgb(255, 190, 130) }, new[] { Rgb(50, 205, 80), Rgb(190, 255, 180) },
        };

        // The vault's and the smithy's metal: light comes from the top left. Rows are (position, from, to), see Skin.
        private static readonly Color Steel = Rgb(138, 148, 168), BrightSteel = Rgb(176, 186, 204), Wall = Rgb(34, 38, 49), BrassMetal = Rgb(214, 154, 62), Iron = Rgb(78, 83, 99), HammerSteel = Rgb(134, 142, 160), Wood = Rgb(150, 92, 48), Leather = Rgb(104, 58, 36);
        private static readonly Color Fire = Rgb(255, 92, 14), Golden = Rgb(255, 190, 84), LightColor = Rgb(255, 250, 238);
        private static readonly Vector2[] Octagon = Circle(8), Stud = Enumerable.Range(0, 8).Select(i => new Vector2(Mathf.Cos((i + 0.5f) / 8f * Tau), Mathf.Sin((i + 0.5f) / 8f * Tau))).ToArray();
        private static readonly float[] Whole = { 0f, 1f }, Fifths = { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f }, Rounded = { 0f, 0.12f, 0.3f, 0.45f, 0.7f, 0.88f, 1f }, RoundTones = { -0.35f, 0.05f, 0.42f, 0.02f, -0.3f, -0.52f };
        private static readonly float[] AnvilCuts = { 0f, 0.04f, 0.3f, 0.68f, 0.96f, 1f }, AnvilTones = { 0.22f, 0.06f, -0.1f, -0.26f, -0.45f }, WaistTones = { -0.5f, -0.38f, -0.22f, -0.08f, 0.05f, 0.2f }, WaistWarm = { 0.9f, 0.6f, 0.35f, 0.3f, 0.45f, 0.8f };
        private static readonly float[] HornCuts = { 0f, 0.12f, 0.35f, 0.6f, 0.85f, 1f }, HornTones = { 0.6f, 0.18f, -0.12f, -0.38f, -0.5f }, HornWarm = { 0.2f, 0f, 0.1f, 0.5f, 1f };
        private static readonly float[] HandleCuts = { 0f, 0.12f, 0.3f, 0.52f, 0.78f, 1f }, HandleTones = { -0.05f, 0.34f, 0.08f, -0.2f, -0.46f }, LeatherTones = { 0.02f, 0.26f, 0.06f, -0.22f, -0.45f };
        private static readonly float[] HeadCuts = { 0f, 0.03f, 0.23f, 0.255f, 0.745f, 0.77f, 0.97f, 1f }, HeadTones = { 0.5f, 0.2f, 0.7f, -0.04f, -0.12f, -0.42f, -0.2f };
        private static readonly Vector3[] HingeRows = Rows(-92, -716, -590, -80, -722, -584, -32, -722, -584, -26, -714, -592, 26, -714, -592, 32, -722, -584, 80, -722, -584, 92, -716, -590), UpperHinge = HingeRows.Select(r => new Vector3(r.x - 235f, r.y, r.z)).ToArray(), LowerHinge = HingeRows.Select(r => new Vector3(r.x + 235f, r.y, r.z)).ToArray(), SpokeRows = Rows(60, -25, 25, 210, -16, 16, 306, -13, 13);
        private static readonly Vector3[] FootRows = Rows(612, -372, 380, 626, -392, 400, 700, -400, 408), WaistRows = Rows(482, -330, 350, 496, -252, 262, 520, -196, 205, 548, -172, 182, 576, -184, 194, 598, -240, 250, 614, -330, 338);
        private static readonly Vector3[] HornRows = Rows(-440, 399, 484, -520, 399, 474, -610, 399, 454, -700, 399, 430, -770, 399, 411, -812, 399, 402), BodyRows = Rows(399, -456, 486, 406, -456, 486, 462, -450, 480, 484, -420, 450);
        private static readonly Vector3[] HandleRows = Rows(-1246, -17, 17, -1180, -24, 24, -960, -25, 25, -700, -22, 22, -380, -28, 28, 230, -36, 36);
        private static readonly Vector2[] HandleOutline = Points(-1252, -23, -960, -31, -700, -28, -380, -34, 230, -42, 230, 42, -380, 34, -700, 28, -960, 31, -1252, 23);
        /// <summary>The wood's grain: x, length, y. The rings: x, half the height, width.</summary>
        private static readonly Vector3[] Grain = Rows(-930, 190, -6, -880, 150, 7, -230, 260, -9, -190, 200, 6), GoldRings = Rows(-732, 34, 18, -326, 41, 18, -962, 36, 34);
        /// <summary>The hammer's head from top to bottom: y, half its width, and what it's made of from there on (0 steel, 1 gold, 2 iron).</summary>
        private static readonly Vector3[] HammerHead = Rows(-212, 62, 0, -192, 84, 0, -152, 88, 0, -132, 70, 0, -108, 70, 0, -98, 100, 1, -84, 104, 1, -74, 98, 2, 22, 98, 1, 32, 104, 1, 46, 100, 0, 56, 72, 0, 74, 72, 0, 94, 108, 0, 116, 112, 0, 134, 98, 0);
        private static readonly Vector3[] HeadOutline = HammerHead.Select(h => new Vector3(h.x, -1086f - h.y, -1074f + h.y)).ToArray();
        private static readonly Vector3[] HeadRows = HammerHead.Select((h, i) => new Vector3(h.x + (i == 0 ? 6f : i == HammerHead.Length - 1 ? -6f : 0f), -1080f - h.y, -1080f + h.y)).ToArray();
        private static readonly Vector4[] Rune = { new Vector4(0, -30, 0, 30), new Vector4(0, -4, -24, -28), new Vector4(0, -4, 24, -28), new Vector4(-15, 30, 15, 30) };
        private static Vector3[] Rows(params float[] v) => Enumerable.Range(0, v.Length / 3).Select(i => new Vector3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2])).ToArray();

        private struct GoldPiece { public float X, Y, Size, Turn, Flat, Late; public Color Shade; }
        /// <summary>The gold in front of the vault, from the back to the front.</summary>
        private static readonly GoldPiece[] Heap = Enumerable.Range(0, 84).Select(n =>
        {
            float R(int k) => Noise(n * 127.1f, k * 311.7f);
            float x = Mathf.Lerp(-900f, 900f, R(1)), off = (Mathf.Abs(x) - 430f) / 300f, high = 190f * Mathf.Exp(-off * off);
            return new GoldPiece
            {
                X = x, Y = 610f - high * R(2), Size = Mathf.Lerp(34f, 52f, R(3)), Turn = Mathf.Lerp(-0.5f, 0.5f, R(4)), Flat = Mathf.Lerp(0.3f, 0.8f, R(5)), Late = R(6),
                Shade = n % 3 == 0 ? Rgb(255, 196, 62) : n % 3 == 1 ? Rgb(236, 164, 40) : Rgb(255, 212, 96),
            };
        }).OrderBy(b => b.Y).ToArray();

        private static float Grown(float u) => Out(u / 0.3f);
        /// <summary>Seconds since the last of these times.</summary>
        private static float Since(float[] times, float t) { float last = -99f; foreach (float b in times) if (t > b) last = b; return t - last; }
        private static int Passed(float[] times, float t) { int n = 0; foreach (float b in times) if (t > b) n++; return n; }

        // ---- shaded metal, wood and leather, for the vault and the smithy

        /// <summary>From x, y and how far back, to where it is on the screen (y up, for the layers).</summary>
        private delegate Vector2 Place(float x, float y, float z);
        private static readonly Place Flat = (x, y, z) => new Vector2(x, -y), Sideways = (y, x, z) => new Vector2(x, -y);

        /// <summary>The metal lighter (to 1) or darker (to -1), with some coloured light on it.</summary>
        private static Color Tint(Color c, float k, float warm = 0f, Color? by = null) =>
            Color.Lerp(k > 0f ? Color.Lerp(c, LightColor, k) : new Color(c.r * (1f + Mathf.Max(-1f, k)), c.g * (1f + Mathf.Max(-1f, k)), c.b * (1f + Mathf.Max(-1f, k))), by ?? Fire, warm);
        /// <summary>1 where an edge at this place on a circle faces the light, -1 on the other side.</summary>
        private static float Facing(float a) => Mathf.Cos(a + 2.2f);
        /// <summary>Turned metal: the light lies on it in wedges.</summary>
        private static float Polished(float a) => Mathf.Pow(Mathf.Cos(a - 0.94f), 8f) + 0.6f * Mathf.Pow(Mathf.Cos(a + 0.75f), 16f) + 0.25f * Mathf.Pow(Mathf.Cos(a - 1.75f), 24f);

        private void Four(FxShapes l, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color, float alpha)
        {
            _corners.Clear();
            _corners.Add(a);
            _corners.Add(b);
            _corners.Add(c);
            _corners.Add(d);
            l.Fill(_corners, Fade(color, alpha));
        }

        private void Shape(FxShapes l, Vector2[] shape, Func<Vector2, Vector2> at, Color color, float alpha)
        {
            _corners.Clear();
            foreach (var p in shape) _corners.Add(at(p));
            l.Fill(_corners, Fade(color, alpha));
        }

        /// <summary>A flat shape r times its size, put at x, y, z.</summary>
        private void Shape(FxShapes l, Vector2[] shape, Place at, float x, float y, float z, float r, Color color, float alpha)
        {
            _corners.Clear();
            foreach (var p in shape) _corners.Add(at(x + p.x * r, y + p.y * r, z));
            l.Fill(_corners, Fade(color, alpha));
        }

        /// <summary>A ring in n pieces, each coloured by where it is on the circle (a), so that it looks round.</summary>
        private void Band(FxShapes l, Place at, float r0, float r1, int n, Func<float, Color> color, float alpha, float z = 0f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Tau, b = (i + 1.03f) / n * Tau, ca = Mathf.Cos(a), sa = Mathf.Sin(a), cb = Mathf.Cos(b), sb = Mathf.Sin(b);
                Four(l, at(ca * r1, sa * r1, z), at(cb * r1, sb * r1, z), at(cb * r0, sb * r0, z), at(ca * r0, sa * r0, z), color(a + Mathf.PI / n), alpha);
            }
        }

        /// <summary>The outside of a round slab, from z0 to z1; the side away from us first.</summary>
        private void Edge(FxShapes l, Place at, float r, float z0, float z1, Func<float, Color> color, float alpha)
        {
            for (int k = 0; k < 48; k++)
            {
                int i = 24 + (k % 2 != 0 ? (k + 1) / 2 : -k / 2);
                float a = (i - 0.52f) / 48f * Tau, b = (i + 0.52f) / 48f * Tau, ca = Mathf.Cos(a) * r, sa = Mathf.Sin(a) * r, cb = Mathf.Cos(b) * r, sb = Mathf.Sin(b) * r;
                Four(l, at(ca, sa, z1), at(cb, sb, z1), at(cb, sb, z0), at(ca, sa, z0), color(i / 48f * Tau), alpha);
            }
        }

        /// <summary>A body in rows of (position, from, to), cut lengthwise: color(cut, row) shades each piece. at(across, position) puts it in place.</summary>
        private void Skin(FxShapes l, Vector3[] rows, float[] cuts, Func<int, int, Color> color, Place at, float alpha)
        {
            for (int j = 0; j + 1 < rows.Length; j++)
                for (int i = 0; i + 1 < cuts.Length; i++)
                {
                    Vector3 p = rows[j], q = rows[j + 1];
                    float c = cuts[i], d = Mathf.Min(1f, cuts[i + 1] + 0.012f), over = q.x + Mathf.Sign(q.x - p.x) * (j + 2 < rows.Length ? 1f : 0f);
                    Four(l, at(Mathf.Lerp(p.y, p.z, c), p.x, 0f), at(Mathf.Lerp(p.y, p.z, d), p.x, 0f), at(Mathf.Lerp(q.y, q.z, d), over, 0f), at(Mathf.Lerp(q.y, q.z, c), over, 0f), color(i, j), alpha);
                }
        }

        private void Rivet(FxShapes l, Place at, float x, float y, float r, Color metal, float alpha)
        {
            void D(float dx, float k, Color c) => Shape(l, Stud, at, x + dx * r, y + dx * r * 1.2f, 0f, r * k, c, alpha);
            D(0.22f, 1.18f, Rgb(9, 10, 14));
            D(0f, 1f, Tint(metal, -0.12f));
            D(-0.2f, 0.68f, Tint(metal, 0.32f));
            D(-0.32f, 0.3f, Tint(metal, 0.8f));
        }

        // ---- Vault

        /// <summary>The doorway behind the card: a wall of steel plates, the door's frame, and how much gold light there is inside.</summary>
        private void Doorway(float alpha, float lit)
        {
            for (int i = 0; i < 6; i++) Box(_rubble, -1900f, -800f + i * 266f, 1900f, -532f + i * 266f, Tint(Wall, 0.02f - i * 0.03f, lit * 0.1f, Golden), alpha);
            for (int i = -5; i <= 5; i++) // its plates
            {
                Box(_rubble, i * 330f - 5f, -800f, i * 330f + 2f, 800f, Rgb(6, 7, 11), alpha);
                Box(_rubble, i * 330f + 2f, -800f, i * 330f + 5f, 800f, Rgb(52, 57, 70), alpha);
            }
            for (int y = -400; y <= 400; y += 400)
            {
                Box(_rubble, -1900f, y - 5f, 1900f, y + 2f, Rgb(6, 7, 11), alpha);
                Box(_rubble, -1900f, y + 2f, 1900f, y + 5f, Rgb(48, 53, 66), alpha);
            }
            for (int i = -3; i <= 3; i++)
                for (int y = -400; y <= 400; y += 400)
                    for (int n = 0; n < 4; n++)
                    {
                        float x = i * 330f + (n % 2 != 0 ? 32f : -32f), ry = y + (n > 1 ? 32f : -32f);
                        if (Mathf.Sqrt(x * x + ry * ry) > 740f) Rivet(_rubble, Flat, x, ry, 11f, Wall, alpha);
                    }
            void B(float r0, float r1, Func<float, Color> c, float part = 1f) => Band(_rubble, Flat, r0, r1, 72, c, alpha * part);
            B(716f, 742f, a => Rgb(8, 9, 13), 0.7f); // the frame
            B(692f, 718f, a => Tint(Steel, -0.35f + 0.4f * Facing(a), lit * 0.15f, Golden));
            B(654f, 694f, a => Tint(Steel, -0.5f + 0.4f * Polished(a), lit * 0.2f, Golden));
            B(642f, 656f, a => Tint(Steel, -0.55f - 0.3f * Facing(a), lit * 0.2f, Golden));
            B(624f, 644f, a => Tint(BrassMetal, 0.02f + 0.45f * Facing(a)));
            B(606f, 626f, a => Tint(BrassMetal, -0.28f - 0.35f * Facing(a)));
            B(572f, 608f, a => Tint(Steel, -0.72f - 0.16f * Facing(a), lit * 0.35f, Golden));
            B(530f, 574f, a => Tint(Steel, -0.6f - 0.25f * Facing(a), lit * 0.5f, Golden)); // the way in, step by step
            B(490f, 532f, a => Tint(Steel, -0.75f - 0.15f * Facing(a), lit * 0.5f, Golden));
            Fill(_rubble, Disc, 0f, 0f, 0f, 492f, 492f, Rgb(18, 13, 10), alpha);
            for (int i = 0; i < 12; i++) // the holes the bolts sit in
            {
                float a = (i + 0.5f) / 12f * Tau;
                var put = Radial(Flat, a, 0f);
                Four(_rubble, put(-52f, 574f, 0f), put(-52f, 646f, 0f), put(52f, 646f, 0f), put(52f, 574f, 0f), Tint(BrassMetal, 0.1f + 0.4f * Facing(a)), alpha);
                Four(_rubble, put(-45f, 570f, 0f), put(-45f, 640f, 0f), put(45f, 640f, 0f), put(45f, 570f, 0f), Rgb(7, 7, 10), alpha);
            }
            for (int i = 0; i < 2; i++) // the hinges
                Skin(_rubble, i == 0 ? UpperHinge : LowerHinge, Rounded, (c, r) => Tint(r == 3 ? BrassMetal : Steel, RoundTones[c] - 0.2f), Flat, alpha);
            Q(_over, FxShapes.Glow, _main, 0f, 0f, 1900f, 1900f, lit);
            Q(_over, FxShapes.Glow, _pale, 0f, 0f, 1150f, 1150f, lit);
        }

        /// <summary>Along a line from the middle outwards: (across it, how far out).</summary>
        private static Place Radial(Place at, float a, float z, float dx = 0f, float dy = 0f)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return (across, r, _) => at(r * c - across * s + dx, r * s + across * c + dy, z);
        }

        /// <summary>How a rod lying at angle a is lit from its one side to its other, in fifths.</summary>
        private static float Rod(float a, int i)
        {
            float n = (i + 0.5f) / 5f * 2f - 1f, to = Facing(a + Mathf.PI / 2f);
            return 0.12f + 0.42f * to * n + 0.35f * Mathf.Max(0f, 1f - Mathf.Abs(n - 0.4f * to) * 2.2f) - 0.45f * n * n;
        }

        /// <summary>The round door, swung towards us by turn round its left edge. bolts: 1 = in the wall, 0 = pulled back. open = the gem and the gold light on its edge.</summary>
        private void Door(float turn, float wheel, Func<int, float> bolts, float alpha, float open)
        {
            if (alpha <= 0.003f) return;
            float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
            Place at = (x, y, z) =>
            {
                float a = x + 560f, near = 1f / (1f - (a * sin - z * cos) / 2600f);
                return new Vector2((-560f + a * cos + z * sin) * near, -y * near);
            };
            Place shadow = (x, y, z) => at(x + 16f, y + 22f, z);
            void D(float r, Color c, float x = 0f, float y = 0f, float z = 0f, Vector2[] shape = null, float part = 1f) => Shape(_shards, shape ?? Nugget, at, x, y, z, r, c, alpha * part);
            void B(float r0, float r1, int n, Func<float, Color> c, float z = 0f) => Band(_shards, at, r0, r1, n, c, alpha, z);
            void E(float r, float z0, float z1, float k, float f, Color metal) => Edge(_shards, at, r, z0, z1, a => Tint(metal, k + f * Facing(a), open * 0.3f, Golden), alpha);
            void Slab(Place put, float r0, float r1, float w0, float w1, Color c, float part = 1f) => Four(_shards, put(-w0, r0, 0f), put(-w1, r1, 0f), put(w1, r1, 0f), put(w0, r0, 0f), c, alpha * part);

            // Behind its face: the plug that fills the doorway, with the bolts coming out of it, and the thick edge.
            E(470f, 172f, 196f, -0.1f, 0.28f, BrassMetal);
            E(476f, 84f, 172f, -0.4f, 0.28f, Steel);
            E(470f, 64f, 84f, -0.75f, 0.28f, Steel);
            for (int i = 0; i < 12; i++)
            {
                float a = (i + 0.5f) / 12f * Tau, r = 520f + 104f * bolts(i % 3), ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                if (sin > 0.6f && ca < 0f) continue; // behind it
                var put = Radial(at, a, 128f);
                Slab(put, 440f, r + 4f, 40f, 40f, Rgb(14, 16, 22));
                Skin(_shards, new[] { new Vector3(440f, -35f, 35f), new Vector3(r - 12f, -35f, 35f), new Vector3(r, -27f, 27f) }, Fifths, (c, row) => Tint(BrightSteel, Rod(a, c) - (row > 0 ? 0.22f : 0f), open * 0.3f, Golden), put, alpha);
                Skin(_shards, new[] { new Vector3(r - 34f, -36f, 36f), new Vector3(r - 24f, -36f, 36f) }, Fifths, (c, _) => Tint(BrassMetal, Rod(a, c)), put, alpha);
                if (sin <= 0.3f) continue;
                void End(float k, float light) => Shape(_shards, Nugget, p => at(r * ca - p.y * k * sa, r * sa + p.y * k * ca, 128f + p.x * k), Tint(BrightSteel, light, open * 0.25f, Golden), alpha); // its round end
                End(37f, -0.9f);
                End(32f, -0.12f);
                End(21f, 0.4f);
            }
            E(541f, 50f, 64f, -0.62f, 0.3f, Steel);
            E(541f, 14f, 50f, -0.3f, 0.3f, Steel);
            E(541f, 0f, 14f, 0.12f, 0.3f, Steel);

            // Its face, from the edge inwards.
            B(520f, 541f, 48, a => Tint(Steel, 0.06f + 0.5f * Facing(a)));
            B(464f, 522f, 72, a => Tint(Steel, -0.22f + 0.62f * Polished(a)));
            B(448f, 466f, 48, a => Tint(Steel, -0.5f - 0.42f * Facing(a)));
            B(338f, 450f, 48, a => Tint(Steel, -0.62f + 0.26f * Polished(a + 0.5f)));
            for (int i = 0; i < 12; i++) // the rods that pull the bolts, sliding in their slots
            {
                float a = (i + 0.5f) / 12f * Tau, slide = 34f * (bolts(i % 3) - 1f);
                var put = Radial(at, a, 0f);
                Slab(put, 344f, 446f, 25f, 25f, Rgb(12, 14, 19));
                Skin(_shards, new[] { new Vector3(372f + slide, -17f, 17f), new Vector3(448f, -17f, 17f) }, Fifths, (c, _) => Tint(BrightSteel, Rod(a, c)), put, alpha);
                Skin(_shards, new[] { new Vector3(372f + slide, -23f, 23f), new Vector3(398f + slide, -23f, 23f) }, Fifths, (c, _) => Tint(BrassMetal, Rod(a, c)), put, alpha);
            }
            for (int i = 0; i < 24; i++) Rivet(_shards, at, Mathf.Cos(i / 24f * Tau) * 493f, Mathf.Sin(i / 24f * Tau) * 493f, 15f, BrightSteel, alpha);
            B(324f, 340f, 48, a => Tint(BrassMetal, 0.06f + 0.5f * Facing(a)));
            B(308f, 326f, 48, a => Tint(BrassMetal, -0.3f - 0.36f * Facing(a)));
            B(0f, 310f, 48, a => Tint(Steel, -0.42f + 0.42f * Polished(a - 0.4f)));
            for (int i = 0; i < 48; i++) // a dial under the wheel
                Slab(Radial(at, i / 48f * Tau, 0f), i % 4 != 0 ? 284f : 268f, 302f, i % 4 != 0 ? 1.8f : 3.6f, i % 4 != 0 ? 1.8f : 3.6f, Rgb(236, 214, 160), i % 4 != 0 ? 0.55f : 0.9f);
            D(541f, Rgb(7, 8, 14), 0f, 0f, 0f, Disc, 0.4f * sin); // turned away from the light

            // The wheel stands out from it on a shaft and throws a shadow.
            Color outline = Rgb(44, 24, 8);
            Band(_shards, shadow, 196f, 246f, 40, a => Rgb(5, 6, 10), alpha * 0.38f);
            for (int i = 0; i < 5; i++) Slab(Radial(at, wheel + i / 5f * Tau, 0f, 16f, 22f), 60f, 316f, 24f, 16f, Rgb(5, 6, 10), 0.38f);
            for (int k = 0; k < 4; k++) D(92f, Tint(Steel, -0.55f + 0.1f * k), 0f, 0f, -16f * k, Disc);
            for (int i = 0; i < 5; i++)
            {
                float a = wheel + i / 5f * Tau;
                var put = Radial(at, a, -64f);
                Slab(put, 60f, 312f, 29f, 18f, outline);
                Skin(_shards, SpokeRows, Fifths, (c, _) => Tint(BrassMetal, Rod(a, c)), put, alpha);
            }
            B(194f, 246f, 40, a => outline, -66f);
            for (int k = 0; k < 5; k++) // its rim is round: lit outside on one side, inside on the other
            {
                float n = k / 4f * 2f - 1f;
                B(199f + k * 8.4f, 208.5f + k * 8.4f, 40, a => Tint(BrassMetal, 0.16f + 0.5f * n * Facing(a) + 0.34f * (1f - Mathf.Abs(n)) - 0.3f * n * n), -68f);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = wheel + i / 5f * Tau, x = Mathf.Cos(a) * 316f, y = Mathf.Sin(a) * 316f;
                D(45f, outline, x, y, -68f);
                D(40f, Tint(BrassMetal, -0.32f), x, y, -70f);
                D(34f, Tint(BrassMetal, 0.02f), x - 4f, y - 5f, -72f);
                D(23f, Tint(BrassMetal, 0.32f), x - 9f, y - 11f, -74f);
                D(10f, Rgb(255, 248, 220), x - 14f, y - 17f, -76f);
            }
            B(78f, 100f, 32, a => Tint(BrassMetal, 0.05f + 0.5f * Facing(a)), -72f);
            B(60f, 80f, 32, a => Tint(BrassMetal, -0.3f - 0.35f * Facing(a)), -72f);
            var gem = Color.Lerp(Rgb(150, 20, 24), Rgb(255, 176, 50), open); // the lock: red, then gold
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Tau, b = (i + 1.02f) / 8f * Tau;
                Four(_shards, at(Mathf.Cos(a) * 61f, Mathf.Sin(a) * 61f, -74f), at(Mathf.Cos(b) * 61f, Mathf.Sin(b) * 61f, -74f), at(Mathf.Cos(b) * 32f, Mathf.Sin(b) * 32f, -74f), at(Mathf.Cos(a) * 32f, Mathf.Sin(a) * 32f, -74f), Tint(gem, -0.1f + 0.5f * Facing((i + 0.5f) / 8f * Tau)), alpha);
            }
            D(33f, Tint(gem, 0.3f), 0f, 0f, -74f, Octagon);
            D(9f, Color.white, -14f, -16f, -75f);
            var middle = at(0f, 0f, -74f);
            Q(_sparks, FxShapes.Glow, open > 0f ? _main : Rgb(255, 40, 40), middle.x, -middle.y, 330f * cos + 40f, 330f, alpha * (0.4f + 0.6f * open));
        }

        private void Vault(float t, float _)
        {
            float come = Smooth(t / 0.4f), open = Mathf.Clamp01((t - Unlocked) / (_hit - Unlocked));
            float clunk = Fall(Mathf.Min(Since(Bolts, t), t > Unlocked ? t - Unlocked : 99f), 13f), jolt = _calm ? 0f : 13f * clunk * Mathf.Sin(t * 150f);
            Doorway(come, open);
            Q(_over, FxShapes.Ring, _pale, 0f, 0f, 1330f, 1330f, Smooth((t - Unlocked) / 0.1f) * 0.9f); // the first light round its edge
            for (int i = 0; i < 26; i++) R(_over, i / 26f * Tau + 0.1f * Mathf.Sin(i * 9f + t * 3f), 1500f, 260f, i % 2 != 0 ? _pale : _main, open * 0.75f);
            Card(false, 0f, 0f, 0.8f, 0.8f, 0f, 0.75f * (1f - open), open);
            Door(1.28f * Mathf.Pow(open, 2.4f) + 0.02f * clunk * open, 10.5f * Smooth((t - 0.25f) / (Unlocked - 0.35f)), i => 1f - Smooth((t - Bolts[i]) / 0.1f), come, Smooth((t - Unlocked) / 0.12f));
            if (clunk > 0.02f)
                for (int i = 0; i < 48; i++) // dust knocked off
                {
                    var b = _sparkBits[i];
                    float d = 560f + (1f - clunk) * 190f * (b.Size / 60f);
                    Q(_sparks, FxShapes.Glow, Rgb(150, 160, 185), Mathf.Cos(b.Angle) * d + jolt, Mathf.Sin(b.Angle) * d, b.Size * 2.4f, b.Size * 2.4f, clunk * 0.4f);
                }
            Q(_sparks, FxShapes.Glow, _pale, 0f, 0f, 2600f, 2000f, open * open * open);
        }

        private void VaultAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.4f), pour = Grown(u * 0.45f), scale = Slam(f, 0.45f);
            Doorway(1f, Mathf.Lerp(0.75f, 1f, fade));
            for (int i = 0; i < 26; i++) R(_over, i / 26f * Tau + u * (i % 2 != 0 ? 0.1f : -0.07f), 1900f * Grown(u) * _strength, 330f, i % 2 != 0 ? _pale : _main, Mathf.Lerp(0.32f, 1f, fade) * (0.8f + 0.2f * Mathf.Sin(u * 2.3f + i * 2f)));
            Q(_over, FxShapes.Glow, _main, 0f, 0f, 2500f * _strength, 2100f, Mathf.Lerp(0.3f, 1f, fade));
            Rings(_over, u, new[] { _pale, _main, _pale }, 0.13f, 0.9f, 4200f);
            Card(true, 0f, 5f * Mathf.Sin(u * 1.6f), scale, scale, 0f, 0f, 0.6f + 0.25f * Mathf.Sin(u * 3f));
            foreach (var b in Heap) // gold pouring out of it
            {
                float x = b.X * Mathf.Lerp(0.45f, 1f, pour), y = b.Y + (1f - pour) * (260f + b.Late * 420f);
                Fill(_shards, Nugget, x, y + 7f, b.Turn, b.Size * 1.1f, b.Size * 1.1f * b.Flat, Rgb(84, 44, 8));
                Fill(_shards, Nugget, x, y, b.Turn, b.Size, b.Size * b.Flat, b.Shade);
                Fill(_shards, Nugget, x, y, b.Turn, b.Size * 0.8f, b.Size * 0.8f * b.Flat, Rgb(188, 116, 24));
                Fill(_shards, Nugget, x, y - 1.5f, b.Turn, b.Size * 0.74f, b.Size * 0.74f * b.Flat, Rgb(255, 222, 120));
            }
            Door(Mathf.Lerp(1.28f, 1.47f, Grown(u * 0.4f)), 10.5f, i => 0f, 1f, 1f);
            for (int i = 0; i < Heap.Length; i += 3) // it glitters
            {
                var b = Heap[i];
                float on = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * 2.6f + i * 1.9f)), 8f) * pour;
                if (Mathf.Abs(b.X) > 300f || b.Y > 420f) Q(_sparks, FxShapes.Star, Rgb(255, 250, 225), b.X - 8f, b.Y - 8f, 150f * on, 150f * on, on);
            }
            Burst(u, 200, h => h % 3 != 0 ? _pale : _main, 420f);
            Rising(_sparks, u, 60, _pale, 1.4f);
        }

        // ---- Blacksmith

        private void Anvil(float lit)
        {
            float Warm(float k) => k * (0.16f + 0.3f * Mathf.Min(1.4f, lit));
            Skin(_rubble, FootRows, AnvilCuts, (c, r) => Tint(Iron, AnvilTones[c] + (r > 0 ? -0.25f : 0.25f), Warm(r > 0 ? 0.25f : 0.7f)), Flat, 1f);
            Skin(_rubble, WaistRows, AnvilCuts, (c, r) => Tint(Iron, AnvilTones[c] + WaistTones[r], Warm(WaistWarm[r])), Flat, 1f);
            Skin(_rubble, HornRows, HornCuts, (c, r) => Tint(Iron, HornTones[c], Warm(HornWarm[c])), Sideways, 1f);
            Skin(_rubble, BodyRows, AnvilCuts, (c, r) => Tint(Iron, AnvilTones[c] + (r == 0 ? 0.5f : r == 1 ? 0.02f : -0.5f), Warm(r == 0 ? 0.4f : r == 1 ? 0.15f : 1f)), Flat, 1f);
            Four(_rubble, new Vector2(-440f, -384f), new Vector2(462f, -384f), new Vector2(486f, -400f), new Vector2(-456f, -400f), Tint(Iron, 0.22f, Warm(0.45f)), 1f); // the polished top
            Four(_rubble, new Vector2(-452f, -396f), new Vector2(484f, -396f), new Vector2(486f, -400f), new Vector2(-456f, -400f), Tint(Iron, 0.6f, Warm(0.6f)), 1f);
            Four(_rubble, new Vector2(372f, -387f), new Vector2(408f, -387f), new Vector2(414f, -395f), new Vector2(376f, -395f), Rgb(12, 12, 17), 1f);
            Rivet(_rubble, Flat, -300f, 436f, 11f, Iron, 1f);
            Rivet(_rubble, Flat, 330f, 436f, 11f, Iron, 1f);
            Q(_over, FxShapes.Glow, _main, 0f, 400f, 1250f, 70f, lit);
            Q(_over, FxShapes.Glow, _pale, 0f, 398f, 760f, 26f, lit);
        }

        /// <summary>Swinging round a point at the right: 0 = down on the card's top edge.</summary>
        private void Hammer(float up, float hot, float alpha)
        {
            if (alpha <= 0.003f) return;
            float cos = Mathf.Cos(up), sin = Mathf.Sin(up), heat = Mathf.Min(1.3f, hot);
            Place at = (x, y, z) => new Vector2(1080f + x * cos - y * sin, 266f - x * sin - y * cos), along = (y, x, z) => at(x, y, 0f);
            Color ink = Rgb(13, 11, 13);
            void Dark(Vector2[] shape, Color c, float part = 1f) => Shape(_shards, shape, p => at(p.x, p.y, 0f), c, alpha * part);
            void Bar(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, Color c, float part = 1f) => Four(_shards, at(ax, ay, 0f), at(bx, by, 0f), at(cx, cy, 0f), at(dx, dy, 0f), c, alpha * part);
            // The handle: wood, a leather grip between two gold rings, a gold collar at the head.
            Dark(HandleOutline, ink);
            Skin(_shards, HandleRows, HandleCuts, (c, r) => Tint(Wood, HandleTones[c], c > 3 ? 0.3f * heat : 0f), along, alpha);
            foreach (var g in Grain) Bar(g.x, g.z, g.x + g.y * 0.5f, g.z - 1.6f, g.x + g.y, g.z, g.x + g.y * 0.5f, g.z + 1.6f, Rgb(74, 40, 18), 0.8f);
            Bar(-722f, -30f, -318f, -37f, -318f, 37f, -722f, 30f, ink);
            for (int i = 0; i < 14; i++) // each turn of the leather
            {
                float x = -716f + i * 28f, h = 27f + i * 0.5f;
                for (int c = 0; c < 5; c++)
                {
                    float x0 = x + 15f * (c / 5f - 0.5f), x1 = x + 15f * ((c + 1) / 5f - 0.5f), y0 = Mathf.Lerp(-h, h, c / 5f), y1 = Mathf.Lerp(-h, h, (c + 1.06f) / 5f);
                    Bar(x0, y0, x0 + 25f, y0, x1 + 25f, y1, x1, y1, Tint(Leather, LeatherTones[c], c > 3 ? 0.3f * heat : 0f));
                }
            }
            foreach (var ring in GoldRings)
            {
                float x = ring.x, h = ring.y, w = ring.z;
                Bar(x - 4f, -h - 4f, x + w + 4f, -h - 4f, x + w + 4f, h + 4f, x - 4f, h + 4f, ink);
                Skin(_shards, new[] { new Vector3(x, -h, h), new Vector3(x + w * 0.25f, -h - 2f, h + 2f), new Vector3(x + w * 0.75f, -h - 2f, h + 2f), new Vector3(x + w, -h, h) }, HandleCuts, (c, r) => Tint(BrassMetal, HandleTones[c] + (r == 0 ? 0.25f : r == 1 ? 0.08f : -0.25f), c > 3 ? 0.35f * heat : 0f), along, alpha);
            }
            // The head: eight-sided steel, a dark block in the middle with gold edges and a rune, flaring out to the face that strikes.
            Skin(_shards, HeadOutline, Whole, (c, r) => ink, at, alpha);
            Skin(_shards, HeadRows, HeadCuts, (c, r) =>
            {
                Vector3 a = HammerHead[r], b = HammerHead[r + 1];
                float slope = Mathf.Clamp((b.y - a.y) / Mathf.Max(8f, b.x - a.x), -1f, 1f), low = Smooth(((a.x + b.x) / 2f + 40f) / 170f);
                return Tint(a.z == 0f ? HammerSteel : a.z == 1f ? BrassMetal : Iron, HeadTones[c] + 0.3f * slope - 0.3f * low, Mathf.Min(0.92f, heat * 1.5f) * low * (slope < 0f ? 1f : 0.8f) + (c == 6 ? 0.2f : 0f));
            }, at, alpha);
            for (int part = 0; part < 2; part++) // cut into it, filling with fire
                foreach (var line in Rune)
                {
                    float dx = line.z - line.x, dy = line.w - line.y, w = (part > 0 ? 3.6f : 7.5f) / Mathf.Sqrt(dx * dx + dy * dy), ex = dx * w, ey = dy * w, nx = -ey, ny = ex, x0 = -1080f + line.x, y0 = -26f + line.y, x1 = -1080f + line.z, y1 = -26f + line.w;
                    Bar(x0 - ex + nx, y0 - ey + ny, x1 + ex + nx, y1 + ey + ny, x1 + ex - nx, y1 + ey - ny, x0 - ex - nx, y0 - ey - ny, part > 0 ? Color.Lerp(Rgb(120, 46, 20), Rgb(255, 190, 90), heat / 1.3f) : Rgb(9, 8, 11));
                }
            Vector2 face = at(-1080f, 128f, 0f), rune = at(-1080f, -26f, 0f);
            Q(_sparks, FxShapes.Glow, _main, face.x, -face.y, 420f, 220f, hot * alpha * 0.8f);
            Q(_sparks, FxShapes.Glow, _main, rune.x, -rune.y, 190f, 210f, (0.15f + 0.5f * heat) * alpha);
        }

        /// <summary>Sparks off the anvil, a seconds after a blow.</summary>
        private void Struck(float a, int count, float size, float top)
        {
            if (a <= 0f || a > 1.1f) return;
            for (int i = 0; i < Mathf.Min(count, _sparkBits.Length); i++)
            {
                var b = _sparkBits[i];
                float d = (1f - Mathf.Exp(-2.6f * a)) / 2.6f * b.Speed * size, left = 1f - a / 1.1f, side = Mathf.Cos(b.Angle), up = Mathf.Abs(Mathf.Sin(b.Angle));
                float x = side * (90f + d), y = top - up * d * 0.62f + 1050f * a * a, vx = side * b.Speed * size, vy = -up * b.Speed * size * 0.62f + 2100f * a;
                Q(_sparks, FxShapes.Glow, b.Hue % 3 != 0 ? _main : _pale, x, y, 40f + 0.11f * Mathf.Sqrt(vx * vx + vy * vy) * left, b.Size * 0.36f, left * 1.3f, Mathf.Atan2(vy, vx));
                if (b.Hue % 2 != 0) Q(_sparks, FxShapes.Star, _pale, x, y, b.Size * 0.8f, b.Size * 0.8f, left);
            }
        }

        private void Smith(float t, float c)
        {
            int done = Passed(Blows, t);
            float since = done > 0 ? t - Blows[done - 1] : 9f, last = done > 0 ? Fall(since, 7f) : 0f, next = (done < Blows.Length ? Blows[done] : _hit) - t, down = Mathf.Clamp01(1f - next / 0.17f);
            float up = 0.29f * Smooth(since / 0.3f) * (1f - down * down), heat = Mathf.Lerp(0.22f, 0.3f + 0.17f * done, Smooth(since / 0.1f)), jolt = _calm ? 0f : 16f * last * Mathf.Sin(t * 130f);
            Q(_light, FxShapes.Glow, Rgb(255, 60, 10), 0f, 620f, 2900f, 1300f, 0.35f + 0.35f * c + 0.3f * last); // the fire
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 1500f, 1700f, heat * 0.8f + last * 0.5f);
            Rising(_light, t, 60, _main, 3f);
            if (next < 0.17f)
                for (int i = 1; i < 9; i++) // the air behind the hammer as it comes down
                {
                    float a = up + i * 0.034f * (0.29f - up) / 0.29f * 1.2f;
                    Q(_light, FxShapes.Glow, i < 4 ? _pale : _main, 1080f - 1080f * Mathf.Cos(a), -266f - 1080f * Mathf.Sin(a), 330f, 330f, 0.3f * (1f - i / 9f) * Smooth((0.17f - next) / 0.06f));
                }
            Anvil(heat + last);
            float flat = 1f - 0.09f * last, high = 0.68f * flat, y = 396f - H * high / 2f;
            Card(false, 0f, y + jolt * 0.3f, 0.68f / Mathf.Sqrt(flat), high, 0f, 0.55f, 0.5f + heat * 0.6f);
            Fill(_sparks, Plate, 0f, y + jolt * 0.3f, 0f, 0.68f, 0.68f * flat, _main, heat * 0.75f); // red hot
            Fill(_sparks, Plate, 0f, y + jolt * 0.3f, 0f, 0.68f, 0.68f * flat, _pale, last * (_calm ? 0.3f : 0.7f));
            Q(_sparks, FxShapes.Glow, _main, 0f, 100f, 760f, 900f, heat * 0.5f);
            Hammer(up, heat + last, Smooth(t / 0.2f));
            Q(_sparks, FxShapes.Glow, _pale, 0f, -138f, 1500f * last + 1f, 420f * last + 1f, last * 1.2f);
            for (int i = 0; i < Blows.Length; i++) Struck(t - Blows[i], 90 + 35 * i, 0.75f + 0.15f * i, -138f);
        }

        private void SmithAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.4f), hot = Fall(u, 1.7f), z = Slam(f, 0.35f), y = 2f - (z - 1f) * 200f;
            Q(_light, FxShapes.Glow, Rgb(255, 60, 10), 0f, 620f, 3000f, 1400f, Mathf.Lerp(0.5f, 1f, fade));
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2400f * _strength, 2200f, Mathf.Lerp(0.38f, 1f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1050f, 1350f, Mathf.Lerp(0.2f, 1f, fade));
            for (int i = 0; i < 20; i++) R(_light, i / 20f * Tau + u * 0.12f, 1750f * Grown(u) * _strength, 300f, i % 2 != 0 ? _pale : _main, Mathf.Lerp(0.12f, 0.9f, fade));
            Rings(u, new[] { _pale, _main, _main }, 0.12f, 0.9f, 4400f, 0.2f, 398f);
            Rings(u, new[] { _pale, _main }, 0.1f, 0.7f, 3600f);
            Anvil(Mathf.Lerp(0.45f, 1f, fade));
            Card(true, 0f, y, z, z, 0f, 0f, 0.45f + 0.7f * hot + 0.15f * Mathf.Sin(u * 3f));
            Fill(_sparks, Plate, 0f, y, 0f, z, z, _main, hot * 0.7f);
            for (int i = 0; i < 26; i++) // steam as it cools
            {
                float side = i % 2 != 0 ? 1f : -1f, a = (u * 0.42f + i * 0.137f) % 1f, w = 170f + 380f * a;
                Q(_sparks, FxShapes.Glow, Rgb(165, 175, 195), side * (300f + 60f * Mathf.Sin(i * 5f) + 170f * a + 40f * Mathf.Sin(u * 1.5f + i)), 400f - 880f * a, w, w, 0.34f * Mathf.Sin(Mathf.PI * a) * Smooth(u * 1.4f) * Fall(u, 0.28f));
            }
            Struck(u, 260, 1.25f * _strength, -138f);
            Burst(u, 150, h => h % 3 != 0 ? _main : _pale, 800f);
            Rising(_sparks, u, 60, _main, 2.2f);
            Hammer(0.75f * Smooth(u / 0.4f), hot, Mathf.Clamp01(1.6f - u * 2.6f));
        }

        // ---- Constellation

        /// <summary>A deep sky turning round the card.</summary>
        private void Heavens(float t, float turn, float alpha)
        {
            float a = -0.5f + turn * 0.4f;
            for (int i = 0; i < 9; i++) // the milky way
            {
                float k = i / 8f - 0.5f, x = Mathf.Cos(a) * k * 2500f, y = Mathf.Sin(a) * k * 2500f;
                Q(_light, FxShapes.Glow, i % 2 != 0 ? Rgb(96, 54, 190) : _main, x, y, 1150f, 560f + 120f * Mathf.Sin(i * 4f), 0.3f * alpha, a);
                Q(_light, FxShapes.Glow, Rgb(150, 170, 255), x + 60f * Mathf.Sin(i * 3f), y, 620f, 170f, 0.17f * alpha, a);
            }
            foreach (var b in _pulledBits)
            {
                float r = 120f + b.Phase * 1150f;
                Q(_light, FxShapes.Star, b.Hue % 5 != 0 ? _pale : Gold, Mathf.Cos(b.Angle + turn) * r, Mathf.Sin(b.Angle + turn) * r, b.Size * 1.7f, b.Size * 1.7f, alpha * (0.65f + 0.35f * Mathf.Sin(t * 4f + b.Hue)));
            }
            foreach (var b in _sparkBits)
            {
                float r = 60f + Mathf.Pow(b.Speed / 2900f, 0.6f) * 1230f, z = b.Size * 0.2f + 5f;
                Q(_light, FxShapes.Glow, _pale, Mathf.Cos(b.Angle + turn) * r, Mathf.Sin(b.Angle + turn) * r, z, z, alpha * 0.8f);
            }
        }

        /// <summary>The stars that draw a crowned card, and the lines between them, as they are t seconds in.</summary>
        private void DrawFigure(float t, float lit)
        {
            for (int i = 0; i < Figure.Length; i++)
            {
                float a = t - Notes[i];
                if (a <= 0f) continue;
                Vector3 p = Figure[i], to = Figure[(i + 1) % Figure.Length];
                bool gold = p.z > 0f;
                float k = Smooth(a / (i + 1 < Notes.Length ? Notes[i + 1] - Notes[i] : 0.2f)), xe = Mathf.Lerp(p.x, to.x, k), ye = Mathf.Lerp(p.y, to.y, k);
                Line(_over, p.x, p.y, xe, ye, 60f, gold || to.z > 0f ? Gold : _main, 0.5f + 0.5f * lit, 1.5f);
                Line(_over, p.x, p.y, xe, ye, 13f, _pale, 1f + lit, 1.7f);
                if (k < 1f) Q(_over, FxShapes.Star, Color.white, xe, ye, 130f, 130f, 1f); // the light drawing it
                float flare = Fall(a, 5f), z = (gold ? 150f : 135f) * (1f + 1.5f * flare + 0.35f * lit) * (1f + 0.08f * Mathf.Sin(t * 5f + i * 2f));
                Q(_over, FxShapes.Glow, gold ? Gold : _main, p.x, p.y, z * 1.5f, z * 1.5f, 0.6f + 0.4f * flare);
                Q(_over, FxShapes.Star, gold ? Rgb(255, 244, 205) : Color.white, p.x, p.y, z * 1.25f, z * 1.25f, 1f);
                if (flare > 0.03f) Q(_over, FxShapes.Ring, gold ? Gold : _pale, p.x, p.y, 420f * (1f - flare) + 40f, 420f * (1f - flare) + 40f, flare * 0.8f);
            }
        }

        private void Stars(float t, float c)
        {
            float whole = Smooth((t - Notes[Notes.Length - 1] - 0.15f) / 0.2f), fall = Mathf.Pow(Mathf.Clamp01((t - 2.45f) / (_hit - 2.45f)), 1.8f);
            Heavens(t, t * 0.09f, Smooth(t / 0.5f));
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 1300f, 1500f, 0.15f + 0.5f * whole);
            DrawFigure(t, whole);
            Card(false, 0f, 0f, 1f, 1f, 0f, Mathf.Lerp(0.96f, 0.35f, Smooth(t - 1.5f)), 0.8f * whole);
            if (fall > 0f) // the comet
            {
                for (int i = 30; i >= 0; i--)
                {
                    float k = fall - i * 0.016f * (0.3f + fall), z = Mathf.Lerp(120f, 420f, fall) * (1f - i / 34f);
                    if (k > 0f) Q(_sparks, FxShapes.Glow, i < 5 ? Color.white : i < 14 ? _pale : _main, Mathf.Lerp(1250f, 0f, k), Mathf.Lerp(-760f, 0f, k), z, z, 0.9f - i * 0.026f);
                }
                Q(_sparks, FxShapes.Star, Color.white, Mathf.Lerp(1250f, 0f, fall), Mathf.Lerp(-760f, 0f, fall), 800f * (0.4f + fall), 800f * (0.4f + fall), 1f, t * 2f);
            }
            if (c > 0.9f) Q(_sparks, FxShapes.Glow, _pale, 0f, 0f, 1700f, 1700f, (c - 0.9f) * 7f);
        }

        private void StarsAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.5f), scale = Slam(f, 0.4f);
            Heavens(u + _hit, _hit * 0.09f + u * 0.07f + 0.9f * (1f - Fall(u, 1.6f)), 1f);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2400f * _strength, 2200f, Mathf.Lerp(0.35f, 1f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1050f, 1350f, Mathf.Lerp(0.25f, 1f, fade));
            for (int i = 0; i < 16; i++) R(_light, i / 16f * Tau + 0.2f + u * 0.06f, 1900f * Grown(u) * _strength, 260f, i % 4 != 0 ? _pale : Gold, Mathf.Lerp(0.1f, 0.85f, fade));
            Rings(u, new[] { _pale, _main, Gold, _pale }, 0.15f, 1f, 4400f);
            for (int i = 0; i < 14; i++) // shooting stars
            {
                float a = (u - 0.35f - i * 0.37f) / 0.75f;
                if (a <= 0f || a >= 1f) continue;
                float x = Mathf.Lerp(-500f, 1250f, Mathf.Pow(Mathf.Abs(Mathf.Sin(i * 12.9f)), 0.8f)) - 900f * a, y = Mathf.Lerp(-640f, -120f, Mathf.Abs(Mathf.Sin(i * 7.7f))) + 520f * a, lit = Mathf.Sin(Mathf.PI * a);
                Q(_light, FxShapes.Glow, _pale, x + 150f, y - 87f, 430f, 12f, lit, -0.524f);
                Q(_light, FxShapes.Star, Color.white, x, y, 120f, 120f, lit);
            }
            DrawFigure(u + _hit, Mathf.Lerp(0.35f, 1f, fade) + 0.15f * Mathf.Sin(u * 2.4f));
            Card(true, 0f, 5f * Mathf.Sin(u * 1.5f), scale, scale, 0f, 0f, 0.6f + 0.25f * Mathf.Sin(u * 2.4f));
            Burst(u, 210, h => h % 4 == 0 ? _pale : h % 4 == 1 ? _main : h % 4 == 2 ? Gold : Color.white, 0f, 1.1f);
        }

        // ---- Rarity climb

        /// <summary>Flames all round the card's edge, blowing outwards.</summary>
        private void Aura(float t, Color c, Color light, float power, float size, float top)
        {
            float w = W / 2f * size, h = H / 2f * size, round = 4f * (w + h);
            for (int i = 0; i < 72; i++)
            {
                float p = (i / 72f + t * 0.02f) % 1f * round, x, y, a;
                if (p < 2f * w) { x = p - w; y = -h; a = -Mathf.PI / 2f; }
                else if ((p -= 2f * w) < 2f * h) { x = w; y = p - h; a = 0f; }
                else if ((p -= 2f * h) < 2f * w) { x = w - p; y = h; a = Mathf.PI / 2f; }
                else { x = -w; y = h - (p - 2f * w); a = Mathf.PI; }
                float lick = 0.55f + 0.45f * Mathf.Sin(t * 13f + i * 2.4f) * Mathf.Sin(t * 7.3f + i * 1.1f), l = (130f + 190f * lick) * power, bend = a + 0.45f * Mathf.Sin(t * 5f + i * 0.9f);
                Q(_light, FxShapes.Glow, c, x + Mathf.Cos(bend) * l * 0.32f, top + y + Mathf.Sin(bend) * l * 0.32f, l * 1.5f + 1f, 120f, 0.62f * Mathf.Min(1f, power), bend);
                Q(_light, FxShapes.Glow, light, x + Mathf.Cos(bend) * l * 0.12f, top + y + Mathf.Sin(bend) * l * 0.12f, l * 0.85f + 1f, 62f, 0.6f * Mathf.Min(1f, power), bend);
            }
        }

        /// <summary>The four gems under the card: how far it has climbed.</summary>
        private void Gems(float t, float y, float alpha)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 150f, a = t - Steps[i];
                bool on = a > 0f;
                float z = 40f * (1f + (on ? 0.7f * Fall(a, 7f) : 0f));
                void Part(float k, Color c, Vector2[] shape = null) => Fill(_rubble, shape ?? ClimbGem, x, y, 0f, z * k, z * k, c, alpha);
                Part(1.34f, Rgb(66, 46, 24));
                Part(1.22f, Rgb(206, 156, 78));
                Part(1.02f, Rgb(40, 28, 18));
                Part(0.9f, on ? ClimbColors[i][0] : Rgb(44, 42, 50));
                Part(0.9f, on ? ClimbColors[i][1] : Rgb(66, 64, 74), ClimbGemShine);
                if (!on) continue;
                Q(_over, FxShapes.Glow, ClimbColors[i][0], x, y, 260f, 260f, (0.55f + 0.6f * Fall(a, 5f)) * alpha);
                Q(_over, FxShapes.Star, Color.white, x - 9f, y - 12f, 420f * Fall(a, 6f) + 40f, 420f * Fall(a, 6f) + 40f, alpha);
            }
        }

        private void Climb(float t, float c)
        {
            int step = Passed(Steps, t);
            Color color = ClimbColors[Mathf.Max(0, step - 1)][0], light = ClimbColors[Mathf.Max(0, step - 1)][1];
            float kick = step > 0 ? Fall(t - Steps[step - 1], 7f) : 0f, last = Mathf.Clamp01((t - Steps[3]) / (_hit - Steps[3])), last2 = last * last, last3 = last2 * last, come = Smooth(t / 0.4f);
            float power = step > 0 ? 0.34f + 0.2f * step + 0.5f * kick + 0.5f * last2 : 0.12f * Smooth(t / 0.3f);
            float size = 0.8f + 0.02f * step + 0.09f * kick + 0.12f * last3, tremble = _calm ? 0f : 1.5f * step + 13f * last2, y = -46f - 10f * Mathf.Sin(t * 2.2f);
            Q(_light, FxShapes.Glow, color, 0f, y, 1500f + 260f * step, 1600f + 200f * step, (0.16f + 0.13f * step) * come + 0.5f * kick);
            for (int i = 0; i < 18; i++) R(_light, i / 18f * Tau + t * 0.25f, 900f + 230f * step + 500f * last, 170f + 20f * step, i % 2 != 0 ? color : light, (0.05f + 0.09f * step) * come + 0.5f * kick + 0.4f * last2);
            for (int i = 0; i < 4; i++) // each step's wave
            {
                float r = (t - Steps[i]) / 0.65f;
                if (r <= 0f || r >= 1f) continue;
                float d = Mathf.Lerp(500f, 2700f + 300f * i, Out(r));
                Q(_light, FxShapes.Ring, ClimbColors[i][0], 0f, y, d, d, (1f - r) * (_calm ? 0.4f : 1.2f));
                Q(_light, FxShapes.Ring, ClimbColors[i][1], 0f, y, d * 0.86f, d * 0.86f, (1f - r) * 0.6f);
            }
            Aura(t, color, light, power, size, y);
            Gems(t, 500f, Smooth(t / 0.3f));
            Card(false, tremble * Mathf.Sin(t * 91f), y + tremble * Mathf.Cos(t * 107f), size, size, 0.035f * Mathf.Sin(t * 2.6f) + tremble * 0.0014f * Mathf.Sin(t * 80f), step > 0 ? 0f : 0.3f * (1f - t / Steps[0]), 0.15f + 0.2f * step);
            for (int i = 0; i < 4; i++) // sparks knocked off by each step
            {
                float v = t - Steps[i];
                if (v <= 0f || v > 0.8f) continue;
                for (int n = i * 45; n < Mathf.Min(i * 45 + 45 + 15 * i, _sparkBits.Length); n++)
                {
                    var b = _sparkBits[n];
                    float d = (1f - Mathf.Exp(-3f * v)) / 3f * b.Speed * 1.1f, left = 1f - v / 0.8f, z = b.Size * 1.3f * left + 8f;
                    Q(_sparks, FxShapes.Star, ClimbColors[i][b.Hue % 2 != 0 ? 0 : 1], Mathf.Cos(b.Angle) * (200f + d), y + Mathf.Sin(b.Angle) * (290f + d), z, z, left);
                }
            }
            for (int i = 0; i < Mathf.Min(18 * step + 30 * Mathf.CeilToInt(last), _pulledBits.Length); i++) // drawn in
            {
                var b = _pulledBits[i];
                float p = (c * 3f + b.Phase) % 1f, d = b.From * Mathf.Pow(1f - p, 1.5f) + 200f;
                Q(_sparks, FxShapes.Star, light, Mathf.Cos(b.Angle + p) * d, y + Mathf.Sin(b.Angle + p) * d, b.Size * 1.2f, b.Size * 1.2f, Mathf.Sin(Mathf.PI * p));
            }
            Q(_sparks, FxShapes.Glow, _pale, 0f, y, 1700f * last3 + 1f, 1900f * last3 + 1f, last3);
        }

        private void ClimbAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.4f), flip = -Mathf.Cos(Mathf.PI * Smooth(f / 0.22f)), y = -46f * Fall(Mathf.Max(0f, f), 5f), scale = Slam(f, 0.5f);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2500f * _strength, 2300f, Mathf.Lerp(0.42f, 1f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1100f, 1400f, Mathf.Lerp(0.25f, 1f, fade));
            for (int i = 0; i < 24; i++) R(_light, i / 24f * Tau + u * (i % 2 != 0 ? 0.16f : -0.1f), 1900f * Grown(u) * _strength, i % 2 != 0 ? 230f : 380f, i % 2 != 0 ? _pale : _main, Mathf.Lerp(0.2f, 1f, fade) * (0.8f + 0.2f * Mathf.Sin(u * 3f + i * 2f)));
            for (int arm = 0; arm < 3; arm++)
                for (int i = 0; i < 26; i++) // a whirl of fire flying apart
                {
                    float k = i / 26f, a = arm / 3f * Tau + k * 3.4f + u * 3.2f * Fall(u, 0.5f) + 1f, d = (260f + 900f * k) * (0.5f + 0.7f * Grown(u * 0.5f));
                    Q(_light, FxShapes.Glow, i % 3 != 0 ? _main : _pale, Mathf.Cos(a) * d, Mathf.Sin(a) * d * 0.86f, 330f * (1f - k * 0.5f), 120f, Mathf.Lerp(0.1f, 0.8f, fade) * (1f - k * 0.7f), a + 1.9f);
                }
            Rings(u, new[] { _pale, _main, ClimbColors[2][0], ClimbColors[1][0] }, 0.11f, 0.85f, 4400f);
            Aura(u + 3f, _main, _pale, Mathf.Lerp(0.42f, 1.35f, fade), 1f, 0f);
            Card(flip >= 0f && f >= 0f, 0f, y + 5f * Mathf.Sin(u * 1.6f), scale * Mathf.Max(0.02f, Mathf.Abs(flip)), scale, 0.05f * Fall(Mathf.Max(0f, f), 5f) * Mathf.Sin(f * 20f), 0f, 0.75f + 0.25f * Mathf.Sin(u * 3f));
            Burst(u, 260, h => h % 6 == 0 ? ClimbColors[2][0] : h % 3 != 0 ? _main : _pale, 260f, 1.15f);
            Rising(_sparks, u, 60, _main, 2.6f);
        }

        // ---- Five colours

        /// <summary>A ball of coloured light with its tail; at(k) = where it was k ago.</summary>
        private void Orb(Func<float, Vector3> at, bool front, Color c, Color light, float size, float t)
        {
            var l = front ? _sparks : _light;
            var before = at(16 * 0.022f);
            for (int i = 15; i >= 0; i--)
            {
                Vector3 p = at(i * 0.022f), b = before;
                before = p;
                if (p.z > 0f != front) continue;
                float deep = Mathf.Lerp(0.7f, 1.15f, p.z * 0.5f + 0.5f) * size, k = 1f - i / 16f, way = Mathf.Sqrt((b.x - p.x) * (b.x - p.x) + (b.y - p.y) * (b.y - p.y));
                if (i > 0)
                {
                    float a = Mathf.Atan2(b.y - p.y, b.x - p.x);
                    Q(l, FxShapes.Glow, c, p.x, p.y, way * 2.2f + 90f * k * deep, 120f * k * deep, 0.55f * k, a);
                    Q(l, FxShapes.Glow, light, p.x, p.y, way * 2f + 40f * k * deep, 40f * k * deep, 0.5f * k, a);
                    continue;
                }
                Q(l, FxShapes.Glow, c, p.x, p.y, 460f * deep, 460f * deep, 0.75f);
                Q(l, FxShapes.Glow, c, p.x, p.y, 230f * deep, 230f * deep, 1f);
                Q(l, FxShapes.Glow, light, p.x, p.y, 170f * deep, 170f * deep, 1f);
                Q(l, FxShapes.Glow, Color.white, p.x, p.y, 96f * deep, 96f * deep, 1f);
                Q(l, FxShapes.Ring, light, p.x, p.y, 190f * deep, 190f * deep * (0.35f + 0.2f * Mathf.Sin(t * 5f)), 0.8f, t * 2.4f);
                Q(l, FxShapes.Ring, c, p.x, p.y, 230f * deep, 230f * deep * (0.35f + 0.2f * Mathf.Cos(t * 4f)), 0.8f, -t * 1.9f);
                Q(l, FxShapes.Star, light, p.x, p.y, 330f * deep, 330f * deep, 0.7f, t);
            }
        }

        private void FiveColors(float t, float c)
        {
            float pull = Mathf.Clamp01((t - 1.65f) / (_hit - 1.75f)), into = pull * pull * pull;
            Vector3 At(int i, float k) // flies in from outside, then circles the card, faster and closer
            {
                float q = t - k, near = Out((q - Come[i]) / 0.5f), p = Mathf.Clamp01((q - 1.65f) / (_hit - 1.75f)), from = i / 5f * Tau - Mathf.PI / 2f, a = from + q * 1.15f + 7.5f * p * p, r = 1f - p * p * p;
                return new Vector3(Mathf.Lerp(Mathf.Cos(from) * 1700f, Mathf.Cos(a) * 640f * r, near), Mathf.Lerp(Mathf.Sin(from) * 1300f, (Mathf.Sin(a) * 330f + Mathf.Cos(a) * 90f) * r, near), Mathf.Sin(a));
            }
            float link = Smooth((t - Come[4] - 0.25f) / 0.3f) * (1f - into), size = Mathf.Lerp(1f, 0.6f, into);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 1700f, 1700f, 0.1f + 0.4f * c + 0.4f * into);
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = At(i, 0f), to = At((i + 1) % 5, 0f);
                Q(_light, FxShapes.Glow, ManaColors[i][0], p.x * 1.1f, p.y * 1.1f, 1300f, 1100f, 0.3f * Smooth((t - Come[i]) / 0.4f)); // each lights its side of the dark
                Line(_light, p.x, p.y, to.x, to.y, 26f, ManaColors[i][0], 0.7f * link, 1.4f);
                Line(_light, p.x, p.y, to.x, to.y, 7f, Color.white, 0.8f * link, 1.4f);
            }
            for (int i = 0; i < 5; i++) { int n = i; Orb(k => At(n, k), false, ManaColors[i][0], ManaColors[i][1], size, t); }
            float tremble = _calm ? 0f : 11f * into;
            Card(false, tremble * Mathf.Sin(t * 97f), tremble * Mathf.Cos(t * 83f) + 8f * Mathf.Sin(t * 2f), 0.8f + 0.1f * into, 0.8f + 0.1f * into, 0.03f * Mathf.Sin(t * 1.7f), 0.35f * (1f - c), 0.2f + 0.8f * pull);
            for (int i = 0; i < 5; i++)
            {
                int n = i;
                var p = At(i, 0f);
                Line(_sparks, p.x, p.y, 0f, 0f, 70f, ManaColors[i][0], 0.8f * pull, 1.3f); // it feeds the card
                Line(_sparks, p.x, p.y, 0f, 0f, 16f, ManaColors[i][1], pull, 1.3f);
                Orb(k => At(n, k), true, ManaColors[i][0], ManaColors[i][1], size, t);
                float a = t - Come[i] - 0.35f; // it arrives
                if (a > 0f && a < 0.4f) Q(_sparks, FxShapes.Ring, ManaColors[i][1], p.x, p.y, 200f + 900f * a, 200f + 900f * a, 1f - a / 0.4f);
            }
            Q(_sparks, FxShapes.Glow, _pale, 0f, 0f, 1900f * into + 1f, 1900f * into + 1f, into);
        }

        private void FiveColorsAfter(float u)
        {
            float f = u - Freeze, fade = Fall(u, 1.4f), away = Grown(u * 0.35f), flip = -Mathf.Cos(Mathf.PI * Smooth(f / 0.2f)), scale = Slam(f, 0.45f);
            Vector3 At(int i, float k)
            {
                float a = i / 5f * Tau + (u - k) * 0.95f + 2.2f * (1f - Mathf.Exp(-(u - k) * 2f));
                return new Vector3(Mathf.Cos(a) * 760f * away, (Mathf.Sin(a) * 400f + Mathf.Cos(a) * 90f) * away, Mathf.Sin(a));
            }
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2300f * _strength, 2100f, Mathf.Lerp(0.2f, 0.9f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1000f, 1300f, Mathf.Lerp(0.2f, 1f, fade));
            for (int i = 0; i < 30; i++) R(_light, i / 30f * Tau + u * 0.13f, 1950f * Grown(u) * _strength, 330f, ManaColors[i % 5][0], Mathf.Lerp(0.34f, 1f, fade) * (0.8f + 0.2f * Mathf.Sin(u * 2.5f + i * 2f)));
            Rings(u, ManaColors.Select(m => m[0]).ToArray(), 0.1f, 0.95f, 4600f);
            for (int i = 0; i < 5; i++) { int n = i; Orb(k => At(n, k), false, ManaColors[i][0], ManaColors[i][1], 0.62f, u); }
            Card(flip >= 0f && f >= 0f, 0f, 5f * Mathf.Sin(u * 1.6f), scale * Mathf.Max(0.02f, Mathf.Abs(flip)), scale, 0f, 0f, 0.6f + 0.25f * Mathf.Sin(u * 3f));
            for (int i = 0; i < 5; i++) { int n = i; Orb(k => At(n, k), true, ManaColors[i][0], ManaColors[i][1], 0.62f, u); }
            Burst(u, 250, h => ManaColors[h % 5][h % 2], 60f, 1.1f);
        }
    }
}
