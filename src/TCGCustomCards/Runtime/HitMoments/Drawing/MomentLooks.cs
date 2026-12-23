using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>
    /// The moments that draw everything themselves, with y down and angles in radians (<see cref="Q"/> turns them into the layers').
    /// Behind the card: <c>_light</c>, <c>_rubble</c> (solid), <c>_over</c> (light). In front: <c>_shards</c> (solid), then <c>_sparks</c> (light).
    /// </summary>
    internal sealed partial class MomentDrawing
    {
        private const float W = 561.5f, H = 785f;

        private static readonly float[] Strikes = MomentInfo.Of(MomentKind.Thunderstrike).Beats; // Thunderstrike's bolts beside the card
        private static readonly float[] Cracks = MomentInfo.Of(MomentKind.DeepFreeze).Beats;    // Deep freeze

        private struct Facet { public float X, Y, Late, Speed, Spin; public Vector2[] Corners; public Color Shade; }
        private static readonly Facet[] Ice = MakeIce();

        private void DrawOwn(float t, float after)
        {
            float c = t / _hit;
            switch (_kind)
            {
                case MomentKind.Meteor: if (after < 0f) Meteor(t, c); else MeteorAfter(after); break;
                case MomentKind.Thunderstrike: if (after < 0f) Storm(t, c); else StormAfter(after); break;
                case MomentKind.Prismatic: if (after < 0f) Prism(t, c); else PrismAfter(after); break;
                case MomentKind.DeepFreeze: if (after < 0f) DeepFreeze(t, c); else FreezeAfter(after); break;
                case MomentKind.Phoenix: if (after < 0f) Phoenix(t, c); else PhoenixAfter(after); break;
                case MomentKind.Supernova: if (after < 0f) Nova(t, c); else NovaAfter(after); break;
                case MomentKind.Portal: if (after < 0f) Portal(t, c); else PortalAfter(after); break;
                case MomentKind.TidalWave: if (after < 0f) Tide(t, c); else TideAfter(after); break;
                case MomentKind.TimeStop: if (after < 0f) Clock(t, c); else ClockAfter(after); break;
                case MomentKind.Blossom: if (after < 0f) Blossom(t, c); else BlossomAfter(after); break;
                case MomentKind.Decrypt: if (after < 0f) Decrypt(t, c); else DecryptAfter(after); break;
                case MomentKind.ThousandCuts: if (after < 0f) Blades(t, c); else BladesAfter(after); break;
                case MomentKind.Summoning: if (after < 0f) Summon(t, c); else SummonAfter(after); break;
                case MomentKind.Fireworks: if (after < 0f) Fireworks(t, c); else FireworksAfter(after); break;
                case MomentKind.Dragon: if (after < 0f) Dragon(t, c); else DragonAfter(after); break;
                case MomentKind.LuckyReels: if (after < 0f) ReelSpin(t, c); else ReelSpinAfter(after); break;
                case MomentKind.Vault: if (after < 0f) Vault(t, c); else VaultAfter(after); break;
                case MomentKind.Blacksmith: if (after < 0f) Smith(t, c); else SmithAfter(after); break;
                case MomentKind.Constellation: if (after < 0f) Stars(t, c); else StarsAfter(after); break;
                case MomentKind.RarityClimb: if (after < 0f) Climb(t, c); else ClimbAfter(after); break;
                case MomentKind.FiveColors: if (after < 0f) FiveColors(t, c); else FiveColorsAfter(after); break;
            }
        }

        // ---- shared parts

        private static void Q(FxShapes l, int shape, Color c, float x, float y, float w, float h, float alpha, float angle = 0f)
        {
            if (alpha > 0.003f) l.Quad(shape, new Vector2(x, -y), new Vector2(w, h), -angle * Mathf.Rad2Deg, Fade(c, alpha));
        }

        private static void R(FxShapes l, float angle, float length, float width, Color c, float alpha)
        {
            if (alpha > 0.003f) l.Ray(-angle * Mathf.Rad2Deg, length, width, Fade(c, alpha));
        }

        /// <summary>The card (width = how much of it a turn leaves to see), darkened, with light along its edge.</summary>
        private void Card(bool face, float x, float y, float width, float scale, float angle, float dark, float rim)
        {
            width = Mathf.Clamp(width / Mathf.Max(scale, 0.0001f), 0.02f, 1f);
            float side = Mathf.Acos(width) * Mathf.Rad2Deg;
            var at = new Vector2(x, -y);
            PoseCard(Leaving ? Vector2.zero : at + ShakeNow, scale, face || _covered ? side : 180f - side, -angle * Mathf.Rad2Deg, _pale, rim, at);
            if (dark > 0.003f && !Leaving) _shade.Card(at, new Vector2(scale * width, scale) * 1.01f, -angle * Mathf.Rad2Deg, Fade(Rgb(4, 2, 10), dark));
        }

        private void Rings(float u, Color[] colors, float gap, float time, float to, float flat = 1f, float y = 0f) => Rings(_light, u, colors, gap, time, to, flat, y);

        private void Rings(FxShapes l, float u, Color[] colors, float gap, float time, float to, float flat = 1f, float y = 0f)
        {
            for (int k = 0; k < colors.Length; k++)
            {
                float r = (u - k * gap) / time;
                if (r <= 0f || r >= 1f) continue;
                float d = Mathf.Lerp(400f, to, 1f - Mathf.Pow(1f - r, 3f)) * _strength;
                Q(l, FxShapes.Ring, colors[k], 0f, y, d, d * flat, (1f - r) * (_calm ? 0.4f : 1.2f));
            }
        }

        private void Burst(float u, int count, System.Func<int, Color> color, float weight, float speed = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                var b = _sparkBits[i];
                if (u > b.Life) continue;
                float d = (1f - Mathf.Exp(-2.6f * u)) / 2.6f * b.Speed * speed * _strength, left = 1f - u / b.Life;
                float x = Mathf.Cos(b.Angle) * (200f + d), y = Mathf.Sin(b.Angle) * (290f + d) + weight * u * u, z = b.Size * (0.5f + left);
                var c = color(b.Hue);
                if (u < 0.35f) Q(_sparks, FxShapes.Glow, c, x, y, b.Speed * 0.16f, b.Size * 0.3f, left, b.Angle);
                Q(_sparks, FxShapes.Star, c, x, y, z, z, left, b.Turn);
            }
        }

        private static float Slam(float f, float size) => 1f + (f < 0f ? size : f < 1f ? size * Mathf.Exp(-f * 9f) * Mathf.Cos(f * 13f) : 0f);

        private void DrawShard(FxShapes l, float x, float y, float size, float angle, Vector3 k, Color fill, Color edge, float alpha)
        {
            float c = Mathf.Cos(-angle), s = Mathf.Sin(-angle);
            void Part(float z, Color color)
            {
                _corners.Clear();
                foreach (var p in new[] { new Vector2(-k.x * 0.7f, 0.5f), new Vector2(0.6f, k.y * 0.4f), new Vector2(k.z - 0.5f, -0.6f) })
                    _corners.Add(new Vector2(x + (p.x * c - p.y * s) * z, -y + (p.x * s + p.y * c) * z));
                l.Fill(_corners, color);
            }
            Part(size * 1.12f, new Color(edge.r, edge.g, edge.b, edge.a * alpha));
            Part(size, Fade(fill, alpha));
        }

        private void Bolt(FxShapes l, float x0, float y0, float x1, float y1, float seed, float width, float jag, float alpha)
        {
            if (alpha <= 0.01f) return;
            const int n = 14;
            float dx = x1 - x0, dy = y1 - y0, len = Mathf.Max(1f, Mathf.Sqrt(dx * dx + dy * dy)), px = x0, py = y0;
            for (int i = 1; i <= n; i++)
            {
                float p = i / (float)n;
                float off = i == n ? 0f : jag * (Mathf.Sin(seed * 12.9f + i * 78.2f) + 0.6f * Mathf.Sin(seed * 39.3f + i * 11.1f)) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, p * 1.4f + 0.1f));
                float x = x0 + dx * p - dy / len * off, y = y0 + dy * p + dx / len * off;
                float part = Mathf.Sqrt((x - px) * (x - px) + (y - py) * (y - py)), a = Mathf.Atan2(y - py, x - px);
                Q(l, FxShapes.Glow, _main, (x + px) / 2f, (y + py) / 2f, part * 1.9f, width * 7f, alpha * 0.6f, a);
                Q(l, FxShapes.Glow, _pale, (x + px) / 2f, (y + py) / 2f, part * 1.7f, width * 1.8f, alpha * 1.5f, a);
                px = x; py = y;
            }
        }

        private void Sky(float t, float move)
        {
            foreach (var b in _emberBits)
                Q(_light, FxShapes.Star, Rgb(200, 215, 255), b.X - t * move * b.Size, Mathf.Lerp(-600f, 600f, b.Y), b.Size * 1.3f, b.Size * 1.3f, 0.35f + 0.25f * Mathf.Sin(t * 3f + b.Phase));
        }

        private void Rising(FxShapes l, float u, int count, Color c, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                var b = _emberBits[i];
                float up = (b.Y + u * b.Speed * speed) % 1f;
                Q(l, FxShapes.Glow, c, b.X + 50f * Mathf.Sin(u * 1.8f + b.Phase), Mathf.Lerp(640f, -600f, up), b.Size * 2.2f, b.Size * 2.2f, Smooth(u / 0.5f) * 0.85f * Mathf.Sin(Mathf.PI * up));
            }
        }

        private Color MainOrPale(int hue) => hue % 3 != 0 ? _main : _pale;

        // ---- Meteor

        private void Meteor(float t, float c)
        {
            float p = Mathf.Pow(c, 1.7f);
            Vector2 At(float k) => new Vector2(Mathf.LerpUnclamped(1150f, 0f, k), Mathf.LerpUnclamped(-700f, 0f, k));
            Sky(t, 0.5f);
            Q(_light, FxShapes.Glow, _main, 0f, 420f, 2600f, 900f, p * 0.7f); // the ground lights up as it comes
            for (int i = 26; i >= 0; i--)
            {
                float k = p - i * 0.02f * (0.4f + c);
                if (k < -0.15f) continue;
                var tail = At(k);
                float size = Mathf.Lerp(130f, 700f, p) * (1f - i / 34f), wave = 18f * Mathf.Sin(t * 40f + i * 2f);
                Q(_light, FxShapes.Glow, i < 4 ? _pale : _main, tail.x + wave, tail.y - wave, size, size, 0.75f - i * 0.025f);
            }
            for (int i = 0; i < 70; i++) // what it loses on the way
            {
                var b = _pulledBits[i];
                float age = p - b.Phase;
                if (age <= 0f) continue;
                var born = At(b.Phase);
                Q(_light, FxShapes.Star, _pale, born.x + Mathf.Cos(b.Angle) * age * 500f, born.y + Mathf.Sin(b.Angle) * age * 300f + age * 300f, b.Size * 1.5f, b.Size * 1.5f, Mathf.Clamp01(1f - age * 2.2f));
            }
            var at = At(p);
            float z = Mathf.Lerp(0.12f, 0.95f, p);
            Card(false, at.x, at.y, z * Mathf.Max(0.06f, Mathf.Abs(Mathf.Cos(t * 13f))), z, Mathf.Lerp(0.9f, 0f, p) + 0.25f * Mathf.Sin(t * 9f) * (1f - p), 0f, 1f);
            for (int i = 0; i < 14; i++) // fire around it, thickest where it's heading
            {
                float a = 2.6f + (i / 13f - 0.5f) * 3.4f, d = z * (330f + 40f * Mathf.Sin(t * 35f + i * 2.3f));
                Q(_sparks, FxShapes.Glow, i % 3 != 0 ? _main : _pale, at.x + Mathf.Cos(a) * d * 0.8f, at.y + Mathf.Sin(a) * d, z * 420f, z * 420f, 0.75f);
            }
            Q(_sparks, FxShapes.Glow, _main, at.x, at.y, z * 1100f, z * 1300f, 0.45f);
        }

        private void MeteorAfter(float u)
        {
            float f = u - Freeze, cool = Mathf.Exp(-u * 0.9f);
            Sky(u + 1.1f, 0.5f);
            Q(_light, FxShapes.Glow, _main, 0f, 430f, 3000f * _strength, 1000f, Mathf.Lerp(0.45f, 1f, cool));
            Q(_light, FxShapes.Glow, _pale, 0f, 440f, 1700f, 380f, Mathf.Lerp(0.35f, 1f, cool));
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 1500f, 1700f, Mathf.Lerp(0.3f, 0.9f, cool));
            Rings(u, new[] { _pale, _main, _main }, 0.12f, 0.9f, 4200f, 0.24f, 410f); // over the ground
            foreach (var b in _shardBits) // rubble
            {
                float x = b.At.x * 1.6f + Mathf.Sign(b.At.x) * b.Speed * 0.42f * u, y = 420f - b.Speed * (0.45f + 0.5f * b.Shape.x) * u + 1500f * u * u;
                if (y < 760f) DrawShard(_rubble, x, y, b.Size * 0.75f, b.Spin * u, b.Shape, Rgb(43, 23, 16), Fade(_main, 1.2f - u), 1f);
            }
            Card(true, 0f, f < 0f ? 0f : 26f * Mathf.Exp(-f * 7f) * Mathf.Cos(f * 22f), Slam(f, 0.5f), Slam(f, 0.5f), 0.09f * Mathf.Exp(-Mathf.Max(0f, f) * 5f) * Mathf.Sin(f * 24f), 0f, 0.35f + 0.65f * cool);
            Burst(u, 170, MainOrPale, 700f, 0.8f);
            Rising(_sparks, u, 45, _main, 1.5f);
        }

        // ---- Thunderstrike

        private void Storm(float t, float c)
        {
            float lit = 0f;
            foreach (float b in Strikes)
                if (t > b) lit = Mathf.Max(lit, Mathf.Exp(-(t - b) * 9f));
            Clouds(t, (_calm ? 0.2f : 0.65f) * lit);
            for (int i = 0; i < Strikes.Length; i++)
            {
                float a = t - Strikes[i], side = i % 2 != 0 ? 1f : -1f, x = side * Mathf.Lerp(850f, 480f, i / 2f);
                if (a <= 0f || a > 0.35f) continue;
                float flicker = _calm ? 0.5f : a < 0.06f || (a > 0.1f && a < 0.17f) ? 1f : 0.35f;
                Bolt(_light, x + side * 160f, -760f, x, 640f, i * 3 + 1, 24f, 75f, flicker * (1f - a / 0.35f));
                Bolt(_light, x + side * 40f, -120f, x + side * 330f, 420f, i * 3 + 2, 14f, 50f, flicker * 0.7f * (1f - a / 0.35f));
            }
            for (int i = 0; i < 6; i++) Arc(_light, t, i, c * c * 0.7f); // the air around the card starts to crackle
            Card(false, 0f, 0f, 0.94f + 0.06f * c, 0.94f + 0.06f * c, 0f, Mathf.Lerp(0.6f, 0.25f, lit), 0.15f + lit * 0.9f);
        }

        private void StormAfter(float u)
        {
            float f = u - Freeze, fade = Mathf.Exp(-u * 1.3f);
            Clouds(u + 1.35f, (_calm ? 0.25f : 0.7f) * fade);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 1900f * _strength, 1900f * _strength, Mathf.Lerp(0.4f, 1f, fade));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1000f, 1300f, Mathf.Lerp(0.25f, 0.8f, fade));
            if (u < 0.55f)
            {
                float seed = 20f + (_calm ? 0f : Mathf.Floor(u / 0.07f) * 5f), alpha = 1.3f * (1f - u / 0.55f);
                Bolt(_light, 0f, -760f, 0f, -330f, seed, 48f, 70f, alpha);
                Bolt(_light, -500f, -760f, -130f, -330f, seed + 1f, 20f, 70f, alpha);
                Bolt(_light, 520f, -760f, 130f, -330f, seed + 2f, 20f, 70f, alpha);
            }
            Rings(u, new[] { _pale, _main }, 0.08f, 0.5f, 3000f);
            float flip = -Mathf.Cos(Mathf.PI * Smooth(f / 0.12f)), scale = Slam(f, 0.35f);
            Card(flip >= 0f && f >= 0f, 0f, 0f, scale * Mathf.Abs(flip), scale, 0f, 0f, 0.5f + 0.5f * fade);
            for (int i = 0; i < 11; i++) Arc(_sparks, u + 5f, i, Mathf.Lerp(0.45f, 1.2f, fade)); // keeps crackling
            Burst(u, 120, MainOrPale, 600f, 0.9f);
        }

        private void Clouds(float t, float lit)
        {
            for (int i = 0; i < 16; i++)
                Q(_light, FxShapes.Glow, i % 2 != 0 ? Rgb(70, 85, 140) : Rgb(45, 55, 105), Mathf.Lerp(-1200f, 1200f, i / 15f) + 60f * Mathf.Sin(t * 0.6f + i * 2f), -560f + 90f * Mathf.Sin(i * 5f), 800f, 460f, 0.5f + lit);
        }

        /// <summary>A short spark along the card's edge that jumps to another spot several times a second.</summary>
        private void Arc(FxShapes l, float t, int i, float alpha)
        {
            float step = Mathf.Floor(t * (_calm ? 3f : 11f) + i * 0.37f);
            float Rnd(int n) => Mathf.Abs(Mathf.Sin(step * 12.9898f + i * 78.233f + n * 37.7f) * 43758.547f) % 1f;
            if (Rnd(9) > 0.6f) return;
            float side = Rnd(2) > 0.5f ? 1f : -1f, from = Mathf.Lerp(-0.9f, 0.4f, Rnd(3)), to = from + Mathf.Lerp(0.25f, 0.6f, Rnd(4)), away = 1f + 0.1f * Rnd(5);
            if (Rnd(1) > 0.4f) Bolt(l, side * W * away / 2f, from * H / 2f, side * W / 2f, to * H / 2f, step + i, 6f, 26f, alpha);
            else Bolt(l, from * W / 2f, side * H * away / 2f, to * W / 2f, side * H / 2f, step + i, 6f, 26f, alpha);
        }

        // ---- Prismatic

        private void Prism(float t, float c)
        {
            float open = Smooth(c * 1.6f), spin = Mathf.Pow(c, 2.4f) * 9f * Mathf.PI, width = Mathf.Abs(Mathf.Cos(spin)), edge = Mathf.Pow(1f - width, 3f);
            PrismLight(open, t, 1f);
            float scale = Mathf.Lerp(0.94f, 1.08f, c * c * c);
            Card(false, 0f, 0f, scale * width, scale, 0f, 0f, 0.3f + c * 0.7f);
            // Each time it passes edge-on.
            Q(_sparks, FxShapes.Glow, Hue(spin / Mathf.PI * 5f), 0f, 0f, 240f + 500f * c, 1500f, edge * (_calm ? 0.4f : 1f));
            Q(_sparks, FxShapes.Glow, Color.white, 0f, 0f, 60f, 1200f, edge);
        }

        /// <summary>The white beam from the left, and the rainbow it becomes on the right.</summary>
        private void PrismLight(float open, float t, float alpha)
        {
            float reach = Smooth(open * 2.5f), x = Mathf.Lerp(-2000f, -800f, reach), y = Mathf.Lerp(-700f, -300f, reach), fan = Mathf.Clamp01((open - 0.3f) / 0.7f);
            Q(_light, FxShapes.Glow, Color.white, x, y, 2300f, 70f, 0.95f * alpha, 0.36f);
            Q(_light, FxShapes.Glow, Color.white, x, y, 2300f, 24f, alpha, 0.36f);
            for (int i = 0; i < 24 && fan > 0f; i++)
                R(_light, Mathf.Lerp(-0.12f, 0.62f, i / 23f) * fan + 0.1f * (1f - fan) + 0.012f * Mathf.Sin(t * 2f + i), 2000f * fan, 330f * fan, Hues[i], 0.6f * fan * alpha);
            Q(_light, FxShapes.Glow, Color.white, 0f, 0f, 900f, 1200f, 0.45f * open * alpha);
        }

        private void PrismAfter(float u)
        {
            float f = u - Freeze, soft = _calm ? 0.5f : 1f, scale = Slam(f, 0.22f);
            PrismLight(1f, u + 1.8f, Mathf.Exp(-u * 2.2f) * soft); // gone by the time the price is read
            for (int i = 0; i < 24; i++) // a rainbow around it
            {
                float d = Mathf.Lerp(700f, 2250f - i * 34f, Smooth(u / 0.7f)) * _strength;
                Q(_light, FxShapes.Ring, Hues[i], 0f, 0f, d, d, Mathf.Lerp(0.1f, 0.28f, Mathf.Exp(-u * 1.6f)) * soft);
            }
            Rings(u, new[] { Hues[0], Hues[4], Hues[8], Hues[12], Hues[16], Hues[20] }, 0.07f, 0.8f, 4200f);
            Card(true, 0f, 5f * Mathf.Sin(u * 1.6f), scale, scale, 0f, 0f, 0.6f + 0.2f * Mathf.Sin(u * 3f));
            if (!Leaving) Bands(Mathf.Lerp(-1.1f, 1f, u * 0.45f % 1.4f), scale, 24, 22f, i => 0.3f * Mathf.Sin(Mathf.PI * i / 23f));
            foreach (var b in _pulledBits) // glints hanging in the air
                Q(_sparks, FxShapes.Star, Hues[b.Hue], Mathf.Cos(b.Angle) * b.From * 1.05f, Mathf.Sin(b.Angle) * b.From * 0.6f, b.Size * 3f, b.Size * 3f, Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * 2.2f + b.Phase * Tau)), 4f) * Smooth(u * 3f));
        }

        // ---- Deep freeze

        private void DeepFreeze(float t, float c)
        {
            float last = 9f;
            foreach (float x in Cracks)
                if (t > x) last = t - x;
            float jolt = _calm ? 0f : 9f * Mathf.Exp(-last * 14f) * Mathf.Sin(last * 90f), frozen = Smooth(t / 1.05f);
            Cold(t, Smooth(c * 1.5f));
            Card(false, jolt, 0f, 1f, 1f, 0f, 0.15f + 0.2f * frozen, 0.15f + 0.6f * frozen);
            foreach (var p in Ice)
            {
                float k = Mathf.Clamp01((frozen * 1.35f - p.Late) / 0.3f);
                if (k > 0f) IcePiece(p, jolt + p.X, p.Y, k, 0f, 0.86f * k);
            }
            for (int i = 0; i < Cracks.Length; i++)
            {
                if (t <= Cracks[i]) continue;
                float young = Mathf.Exp(-(t - Cracks[i]) * 5f), reach = Mathf.Clamp01((t - Cracks[i]) / 0.06f), l = Mathf.Lerp(230f, 430f, i / 2f) * reach;
                float sx = (i == 0 ? -60f : i == 1 ? 70f : 0f) + jolt, sy = i == 0 ? 120f : i == 1 ? -130f : 0f;
                for (int n = 0; n < 5; n++)
                {
                    float a = n / 5f * Tau + i * 0.7f + 0.4f;
                    Bolt(_sparks, sx, sy, sx + Mathf.Cos(a) * Mathf.Min(l, 330f), sy + Mathf.Sin(a) * l, i * 9 + n, 5f, 22f, 0.55f + young);
                }
            }
            Q(_sparks, FxShapes.Glow, _pale, 0f, 0f, 1300f, 1500f, 0.7f * Mathf.Exp(-last * 8f));
        }

        private void FreezeAfter(float u)
        {
            float f = u - Freeze, scale = Slam(f, 0.16f);
            Cold(u + 2.1f, 1f);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 2200f * _strength, 2200f * _strength, Mathf.Lerp(0.35f, 1f, Mathf.Exp(-u * 2f)));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1100f, 1400f, Mathf.Lerp(0.35f, 0.9f, Mathf.Exp(-u * 2f)));
            Rings(u, new[] { _pale, _main, _pale }, 0.09f, 0.7f, 3600f);
            Card(true, 0f, 5f * Mathf.Sin(u * 1.4f), scale, scale, 0f, 0f, 0.55f + 0.25f * Mathf.Sin(u * 2.4f));
            if (u < 1.8f)
                foreach (var p in Ice) // the ice flies off
                {
                    float a = Mathf.Atan2(p.Y, p.X), d = (1f - Mathf.Exp(-2.4f * u)) / 2.4f * p.Speed * _strength;
                    IcePiece(p, p.X + Mathf.Cos(a) * d, p.Y + Mathf.Sin(a) * d + 420f * u * u, 1f + u * 0.5f, p.Spin * u, 0.9f * Mathf.Clamp01(1.8f - u));
                }
            foreach (var b in _pulledBits) // snow
                Q(_sparks, FxShapes.Star, _pale, b.Angle * 350f - 1100f + 45f * Mathf.Sin(u + b.Angle * 9f), (b.Phase + u * (0.05f + b.Size * 0.003f)) % 1f * 1300f - 650f, b.Size * 1.5f, b.Size * 1.5f, 0.75f * Smooth(u), b.Angle + u * 0.4f);
            Burst(u, 130, h => _pale, 260f);
        }

        private void Cold(float t, float k)
        {
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 1700f, 1900f, 0.35f * k);
            for (int i = 0; i < 12; i++) // mist
                Q(_light, FxShapes.Glow, Rgb(120, 170, 215), Mathf.Lerp(-1150f, 1150f, i / 11f) + 90f * Mathf.Sin(t * 0.5f + i * 1.9f), 590f + 30f * Mathf.Sin(i * 4f), 800f, 330f, 0.32f * k);
        }

        private void IcePiece(Facet p, float x, float y, float scale, float angle, float alpha)
        {
            float c = Mathf.Cos(angle) * scale, s = Mathf.Sin(angle) * scale;
            _corners.Clear();
            foreach (var k in p.Corners) _corners.Add(new Vector2(x + k.x * c - k.y * s, -(y + k.x * s + k.y * c)));
            _shards.Fill(_corners, Fade(p.Shade, alpha));
        }

        /// <summary>The card cut into uneven triangles, growing from the lower left.</summary>
        private static Facet[] MakeIce()
        {
            const int cols = 5, rows = 7;
            float Rnd(float a, float b) => Mathf.Abs(Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.547f) % 1f;
            Vector2 At(int i, int j) => new Vector2(
                Mathf.Lerp(-W / 2f, W / 2f, (i + (i % cols != 0 ? (Rnd(i, j) - 0.5f) * 0.7f : 0f)) / cols),
                Mathf.Lerp(-H / 2f, H / 2f, (j + (j % rows != 0 ? (Rnd(j, i + 9) - 0.5f) * 0.7f : 0f)) / rows));
            var list = new List<Facet>();
            for (int i = 0; i < cols; i++)
                for (int j = 0; j < rows; j++)
                    foreach (var three in new[] { new[] { At(i, j), At(i + 1, j), At(i, j + 1) }, new[] { At(i + 1, j), At(i + 1, j + 1), At(i, j + 1) } })
                    {
                        int n = list.Count;
                        var mid = (three[0] + three[1] + three[2]) / 3f;
                        float tone = Rnd(n, 3);
                        list.Add(new Facet
                        {
                            X = mid.x, Y = mid.y, Corners = three.Select(p => p - mid).ToArray(), Late = Mathf.Clamp01((mid.x / W + 0.5f) * 0.4f + (0.5f - mid.y / H) * 0.6f),
                            Speed = Mathf.Lerp(900f, 2600f, Rnd(n, 5)), Spin = Mathf.Lerp(-7f, 7f, Rnd(n, 7)),
                            Shade = Color.Lerp(Rgb(70, 140, 195), Rgb(205, 235, 255), tone),
                        });
                    }
            return list.ToArray();
        }

        // ---- Phoenix

        private void Phoenix(float t, float c)
        {
            float ease = c * c, tremble = _calm ? 0f : 7f * c * c * c;
            Q(_light, FxShapes.Glow, _main, 0f, 380f, Mathf.Lerp(500f, 2400f, ease), Mathf.Lerp(300f, 1500f, ease), 0.3f + 0.7f * c);
            Flames(_light, t, Mathf.Lerp(0.15f, 1f, ease), 0, 60);
            Rising(_light, t, 60, _main, 3f);
            Card(false, tremble * Mathf.Sin(t * 110f), Mathf.Lerp(0f, 40f, ease), 0.96f, 0.96f, 0f, ease * 0.97f, 0.2f + ease * 0.6f);
            Flames(_sparks, t + 7f, Mathf.Lerp(0f, 1.1f, Mathf.Clamp01(c * 1.5f - 0.3f)), 60, 260); // in front: swallows it
        }

        /// <summary>Tongues of fire from below the card.</summary>
        private void Flames(FxShapes l, float t, float high, int from, int to)
        {
            if (high <= 0.01f) return;
            for (int i = from; i < to; i++)
            {
                var b = _sparkBits[i];
                float life = (t * Mathf.Lerp(0.9f, 1.7f, b.Life / 2.2f) + b.Turn) % 1f, z = Mathf.Lerp(330f, 130f, life) * Mathf.Lerp(0.75f, 1f, b.Size / 90f);
                Q(l, FxShapes.Glow, life < 0.35f ? _pale : _main, Mathf.Cos(b.Angle) * Mathf.Lerp(420f, 260f, life) + 40f * Mathf.Sin(t * 5f + b.Turn), 470f - life * 1000f * high, z, z * 1.9f, 0.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(life + 0.08f)));
            }
        }

        private void PhoenixAfter(float u)
        {
            float f = u - Freeze, spread = 1f - Mathf.Pow(1f - Mathf.Clamp01(f / 0.45f), 3f), flap = 0.1f * Mathf.Sin(u * 2.6f) * Smooth((u - 0.4f) / 0.6f);
            Q(_light, FxShapes.Glow, _main, 0f, 60f, 2500f * _strength, 1900f, Mathf.Lerp(0.4f, 0.95f, Mathf.Exp(-u * 1.5f)));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1100f, 1400f, Mathf.Lerp(0.35f, 0.9f, Mathf.Exp(-u * 1.5f)));
            for (int side = -1; side <= 1; side += 2)
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 0; i < 13; i++) // feathers, the top ones longest
                    {
                        float k = i / 12f, up = Mathf.Lerp(0.42f, -1.02f + layer * 0.12f, k) * spread + 0.5f * (1f - spread) + flap * (0.4f + k);
                        float l = (layer != 0 ? 640f : 1050f) * Mathf.Lerp(0.55f, 1f, Mathf.Sin(Mathf.PI * (0.15f + 0.6f * k))) * spread * _strength, a = side > 0 ? up : Mathf.PI - up;
                        Q(_light, FxShapes.Glow, layer != 0 ? _pale : _main, side * 150f + Mathf.Cos(a) * l / 2f, -40f + Mathf.Sin(a) * l / 2f - 40f * k, l * 1.25f, layer != 0 ? 95f : 160f,
                            (layer != 0 ? 0.55f : 0.8f) * (0.85f + 0.15f * Mathf.Sin(u * 9f + i * 1.7f + side)), a + side * 0.12f);
                    }
            for (int i = 0; i < 5; i++) Q(_light, FxShapes.Glow, i % 2 != 0 ? _pale : _main, (i - 2) * 75f * spread, 420f + 90f * spread, 110f, 620f * spread, 0.6f, (2 - i) * 0.16f); // the tail
            Rings(u, new[] { _pale, _main }, 0.12f, 0.8f, 3800f);
            float rise = 260f * (1f - Smooth(f / 0.35f)), scale = Slam(f, 0.2f);
            Card(true, 0f, rise + 14f * Mathf.Sin(u * 2.6f), scale, scale, 0f, Mathf.Clamp01(1f - f / 0.3f), 0.6f + 0.25f * Mathf.Sin(u * 5f));
            Burst(u, 160, MainOrPale, -60f, 0.9f);
            Rising(_sparks, u, 60, _pale, 2.2f);
        }

        // ---- Supernova

        private const float DiscFrom = 1.5f, DiscTo = 3.4f; // the glowing disc around the hole, in the hole's radius

        private static readonly Color[] Heat = { Rgb(255, 246, 228), Rgb(255, 176, 92), Rgb(240, 78, 140), Rgb(120, 50, 235) }; // from its inner edge out

        /// <summary>
        /// Where a point of the disc is seen. We look at it nearly from the side; the hole bends the light of its far half
        /// (<paramref name="a"/> below 0) up and over the top.
        /// </summary>
        private static Vector2 Orbit(float r, float a, float hole)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a), bent = Smooth(-s * 1.15f), over = 1.17f + 0.27f * (r - DiscFrom);
            float x = Mathf.Lerp(r, over, bent) * c * hole, y = Mathf.Lerp(r * 0.25f, over, bent) * s * hole;
            return new Vector2(x * 0.97f + y * 0.24f, y * 0.97f - x * 0.24f); // the whole thing leans
        }

        /// <summary>A soft stroke along the disc, <paramref name="part"/> of its width wide.</summary>
        private void DiscStroke(float r, float a, float length, float part, float hole, float alpha)
        {
            Vector2 at = Orbit(r, a, hole), from = Orbit(r, a - length / 2f, hole), to = Orbit(r, a + length / 2f, hole), along = to - from, outwards = Orbit(r + 0.1f, a, hole) - at;
            float l = along.magnitude;
            if (l < 0.01f) return;
            float wide = Mathf.Abs(along.x * outwards.y - along.y * outwards.x) / l * 10f * part;
            float toUs = 1f - 0.62f * Mathf.Cos(a), x = Mathf.Clamp01((r - DiscFrom) / (DiscTo - DiscFrom)); // the side that turns towards us is brighter and hotter
            float heat = Mathf.Clamp(x * 3f + (1f - toUs) * 0.7f, 0f, 2.99f);
            Q(_sparks, FxShapes.Glow, Color.Lerp(Heat[(int)heat], Heat[(int)heat + 1], heat % 1f), at.x, at.y, l * 2.3f, Mathf.Max(7f, wide), alpha * toUs * Smooth(x * 7f + 0.25f) * (1f - x * x), Mathf.Atan2(along.y, along.x));
        }

        private void BlackHole(float t, float turned, float hole, float alpha)
        {
            Q(_light, FxShapes.Glow, _main, 0f, 0f, hole * 10f, hole * 6.5f, alpha * 0.5f, -0.24f);
            Q(_light, FxShapes.Glow, Heat[2], 0f, 0f, hole * 6f, hole * 5f, alpha * 0.45f);
            for (int i = 0; i < 2; i++) // thin jets out of its poles
                for (int k = 0; k < 2; k++)
                    R(_light, -0.24f + (i * 2 - 1) * Tau / 4f, hole * (k == 0 ? 5.4f : 4.4f), hole * (k == 0 ? 0.9f : 0.3f), k == 0 ? _main : _pale, alpha * (0.4f + 0.1f * Mathf.Sin(t * 21f + i * 2f)));

            for (int ring = 0; ring < 6; ring++) // the disc: an even glow
            {
                float r = DiscFrom + 0.12f + ring * 0.32f;
                for (int i = 0; i < 56; i++) DiscStroke(r, (i + ring * 0.5f) * Tau / 56f, Tau / 40f, 0.62f, hole, alpha * 0.27f);
            }
            for (int i = 0; i < 300; i++) // and streaks racing in it, the inner ones faster
            {
                float r = DiscFrom + (DiscTo - DiscFrom) * Mathf.Pow(Noise(i, 3.1f), 1.3f), a = Noise(i, 8.7f) * Tau + turned * 5.5f / Mathf.Pow(r, 1.5f);
                float piece = Mathf.Lerp(0.06f, 0.17f, Noise(i, 5.3f)), wide = Mathf.Lerp(0.03f, 0.11f, Noise(i, 1.9f)), lit = alpha * Mathf.Lerp(0.2f, 0.7f, Noise(i, 6.1f));
                for (int k = -1; k <= 1; k++) DiscStroke(r, a + k * piece, piece, wide, hole, lit * (k == 0 ? 1f : 0.6f)); // in three, to follow the bend
            }
            for (int i = 0; i < 40; i++) // the far side once more, bent under the hole
            {
                float a = (i + 0.5f) / 40f * Tau / 2f, d = hole * 1.13f;
                Q(_light, FxShapes.Glow, Heat[1], Mathf.Cos(a - 0.24f) * d, Mathf.Sin(a - 0.24f) * d, hole * 0.3f, hole * 0.13f, alpha * 0.5f * (1f - 0.5f * Mathf.Cos(a)), a - 0.24f + Tau / 4f);
            }

            Fill(_shards, Shadow, 0f, 0f, 0f, hole, hole, Color.black);
            for (int i = 0; i < 72; i++) // light that went around it: a thin bright edge
            {
                float a = i * Tau / 72f, d = hole * 1.02f;
                Q(_sparks, FxShapes.Glow, Heat[0], Mathf.Cos(a) * d, Mathf.Sin(a) * d, hole * 0.24f, hole * 0.055f, alpha * (0.85f - 0.4f * Mathf.Cos(a + 0.24f)), a + Tau / 4f);
            }
        }

        private static readonly Vector2[] Shadow = Circle(72);

        private void Nova(float t, float c)
        {
            float pull = Mathf.Clamp01(t / 2.3f), k = pull * pull * pull, gone = Smooth((t - 1.9f) / 0.35f), closing = Smooth((t - 2.45f) / 0.3f);
            float hole = 205f * Smooth((t - 0.75f) / 1.2f) * (1f - closing) * (1f + 0.012f * Mathf.Sin(t * 31f));
            foreach (var b in _pulledBits) // every star spirals in, drawn out as it goes
            {
                Vector2 At(float back)
                {
                    float p = Mathf.Clamp01((t - back) / 2.3f), p3 = p * p * p, d = b.From * Mathf.Pow(1f - Mathf.Clamp01(p3 * 1.15f + b.Phase * 0.25f * p), 1.2f), a = b.Angle + 5f * p3 + t * 0.1f;
                    return new Vector2(Mathf.Cos(a) * d * 1.2f, Mathf.Sin(a) * d * 0.75f);
                }
                Vector2 now = At(0f), then = At(0.07f);
                if (now.magnitude < Mathf.Max(30f, hole)) continue;
                Q(_light, FxShapes.Star, _pale, now.x, now.y, b.Size * 1.3f, b.Size * 1.3f, 0.8f);
                Line(_light, then.x, then.y, now.x, now.y, b.Size * 0.3f, b.Hue % 3 == 0 ? Heat[1] : _pale, 0.9f * k);
            }

            float left = (1f - k) * (1f - gone) + 0.001f;
            Card(false, 0f, 0f, left * (1f - 0.3f * k), left * (1f + 0.25f * k), 9f * k, 0.75f * k, gone < 1f ? 0.4f : 0f);
            if (hole > 1f) BlackHole(t, t + 2.5f * k + 1.5f * closing, hole, Smooth((t - 0.75f) / 0.7f) * (1f + 0.6f * closing));

            for (int i = 0; i < 130; i++) // the card comes apart into light that goes round and in
            {
                float v = (t - 0.95f - 1.15f * i / 130f) / Mathf.Lerp(0.45f, 0.8f, Noise(i, 2.3f));
                if (v <= 0f || v >= 1f || hole < 20f) continue;
                float side = Noise(i, 4.4f) * Tau, out0 = Mathf.Lerp(420f, 260f, i / 130f);
                Vector2 At(float w) { float d = Mathf.Lerp(out0, hole, w * w), a = side + 3.4f * w * w; return new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * Mathf.Lerp(1.15f, 0.8f, w)); }
                Vector2 now = At(v), then = At(Mathf.Max(0f, v - 0.13f));
                Line(_sparks, then.x, then.y, now.x, now.y, Mathf.Lerp(16f, 6f, v), i % 3 == 0 ? Heat[0] : i % 3 == 1 ? Heat[1] : Heat[2], Mathf.Sin(Mathf.PI * v));
            }

            float fall = Mathf.Clamp01((t - 2.35f) / 0.4f); // the last light falls in with it
            if (fall > 0f && fall < 1f) Q(_sparks, FxShapes.Ring, _pale, 0f, 0f, 2300f * (1f - fall * fall), 2300f * (1f - fall * fall), 0.8f * fall);
            float dot = Mathf.Clamp01((t - 2.72f) / 0.1f), star = 120f + 60f * Mathf.Sin(t * 30f);
            Q(_sparks, FxShapes.Glow, _main, 0f, 0f, star * 2.6f, star * 2.6f, dot * 0.7f);
            Q(_sparks, FxShapes.Star, Color.white, 0f, 0f, star, star, dot);
        }

        private static readonly Color[] Cloud = { Rgb(170, 60, 255), Rgb(255, 70, 150), Rgb(60, 150, 255), Rgb(255, 140, 70) };

        private void NovaAfter(float u)
        {
            float f = u - Freeze, away = 1f - Mathf.Exp(-u * 2.2f), size = _strength, wide = 1f - Mathf.Pow(1f - Mathf.Clamp01(u / 0.3f), 3f);
            for (int i = 0; i < 14; i++) // the cloud it leaves
            {
                float a = i * 2.4f + u * 0.05f, d = away * (300f + i % 5 * 190f) * size, z = Mathf.Lerp(300f, 1250f, away) * size;
                Q(_light, FxShapes.Glow, Cloud[i % 4], Mathf.Cos(a) * d * 1.3f, Mathf.Sin(a) * d * 0.7f, z, z, Mathf.Lerp(0.34f, 0.8f, Mathf.Exp(-u * 1.2f)));
            }
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 1400f, 1600f, Mathf.Lerp(0.35f, 1f, Mathf.Exp(-u * 1.5f)));
            float streak = Mathf.Lerp(0.35f, 1.3f, Mathf.Exp(-u * 1.6f));
            Q(_light, FxShapes.Glow, _pale, 0f, 0f, 4200f * wide, 46f, streak);
            Q(_light, FxShapes.Glow, _main, 0f, 0f, 4600f * wide, 170f, streak * 0.8f);
            Rings(u, new[] { _pale, _main, Rgb(255, 110, 170), _pale }, 0.16f, 1.4f, 5200f);
            Rings(u, new[] { Rgb(255, 190, 120), _pale }, 0.1f, 1.2f, 5600f, 0.2f);
            foreach (var b in _pulledBits) // the stars are back
            {
                float d = b.From * away * 1.15f;
                Q(_light, FxShapes.Star, b.Hue % 4 != 0 ? _pale : Rgb(255, 150, 210), Mathf.Cos(b.Angle) * d * 1.2f, Mathf.Sin(b.Angle) * d * 0.75f, b.Size * 2f, b.Size * 2f, 0.55f + 0.45f * Mathf.Sin(u * 3f + b.Phase * Tau));
            }
            float zoom = f < 0f ? 0.02f : Mathf.Max(0.02f, (1f - Mathf.Exp(-f * 14f)) * Slam(f, 0.6f));
            Card(true, 0f, 6f * Mathf.Sin(u * 1.3f), zoom, zoom, 0.9f * Mathf.Exp(-Mathf.Max(0f, f) * 9f), 0f, 0.6f + 0.25f * Mathf.Sin(u * 2.4f));
            Burst(u, 260, h => h % 4 == 0 ? _pale : h % 4 == 1 ? _main : h % 4 == 2 ? Rgb(255, 120, 180) : Rgb(120, 180, 255), 0f, 1.25f);
        }
    }
}
