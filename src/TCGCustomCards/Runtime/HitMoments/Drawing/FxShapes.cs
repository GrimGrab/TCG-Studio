using System;
using System.Collections.Generic;
using UnityEngine;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>What a layer's shapes are cut from: the light shapes, a whole card, or the light along a card's edge.</summary>
    internal enum FxPicture { Shapes, Card, Rim }

    /// <summary>A layer of coloured shapes, made again for every frame: Begin, then Quad / Ray / Fill / Card.</summary>
    internal sealed class FxShapes
    {
        public const int Glow = 0, Ring = 1, Star = 2, Beam = 3, Solid = 4;
        public const int PerCorner = 8; // x, y, u, v, r, g, b, a

        private const int Cell = 128, Cells = 5;
        /// <summary>The card as drawn; its corners; and the space around it in the picture of the light along its edge.</summary>
        public static readonly Vector2 CardSize = new Vector2(568f, 790f);
        private const float RimSpace = 120f, Round = 26f;

        /// <summary>Its light is added to what is behind it.</summary>
        public readonly bool Adds;
        public readonly FxPicture Picture;
        /// <summary>4 corners per shape, <see cref="PerCorner"/> numbers each.</summary>
        public float[] Corners { get; private set; } = new float[256 * 4 * PerCorner];
        public int CornerCount { get; private set; }

        public FxShapes(bool adds = false, FxPicture picture = FxPicture.Shapes)
        {
            Adds = adds;
            Picture = picture;
        }

        public void Begin() => CornerCount = 0;

        /// <summary>The layer's card or rim picture, turned and scaled like the card.</summary>
        public void Card(Vector2 centre, Vector2 scale, float degrees, Color color)
        {
            var size = CardSize + Vector2.one * (Picture == FxPicture.Rim ? RimSpace * 2f : 0f);
            float a = degrees * Mathf.Deg2Rad;
            var right = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (size.x * scale.x / 2f);
            var up = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (size.y * scale.y / 2f);
            Corner(centre - right - up, 0f, 0f, color);
            Corner(centre - right + up, 0f, 1f, color);
            Corner(centre + right + up, 1f, 1f, color);
            Corner(centre + right - up, 1f, 0f, color);
        }

        /// <summary>A filled shape with straight sides (3 or more corners, no hollows).</summary>
        public void Fill(List<Vector2> corners, Color color)
        {
            for (int i = 1; i + 1 < corners.Count; i += 2) Four(Solid, corners[0], corners[i], corners[i + 1], corners[Mathf.Min(i + 2, corners.Count - 1)], color);
        }

        public void Quad(int shape, Vector2 centre, Vector2 size, float degrees, Color color)
        {
            float a = degrees * Mathf.Deg2Rad;
            var right = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (size.x / 2f);
            var up = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (size.y / 2f);
            Four(shape, centre - right - up, centre - right + up, centre + right + up, centre + right - up, color);
        }

        /// <summary>A beam from the middle outwards, <paramref name="width"/> wide at its end.</summary>
        public void Ray(float degrees, float length, float width, Color color)
        {
            float a = degrees * Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * length;
            var side = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (width / 2f);
            Four(Beam, -side, along - side, along + side, side, color); // the picture itself widens outwards
        }

        private void Four(int shape, Vector2 bottomLeft, Vector2 topLeft, Vector2 topRight, Vector2 bottomRight, Color color)
        {
            if (shape == Solid) { Shaded(bottomLeft, topLeft, topRight, bottomRight, color, color, color, color); return; }
            const float edge = 0.5f / Cell;
            float u0 = (shape + edge) / Cells, u1 = (shape + 1 - edge) / Cells;
            Corner(bottomLeft, u0, edge, color);
            Corner(topLeft, u0, 1f - edge, color);
            Corner(topRight, u1, 1f - edge, color);
            Corner(bottomRight, u1, edge, color);
        }

        /// <summary>A solid piece whose colour runs from corner to corner (in order around it).</summary>
        public void Shaded(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            const float u = (Solid + 0.5f) / Cells; // the middle of the full shape: at its edges the next shape would show through as seams
            Corner(a, u, 0.5f, ca);
            Corner(b, u, 0.5f, cb);
            Corner(c, u, 0.5f, cc);
            Corner(d, u, 0.5f, cd);
        }

        private void Corner(Vector2 pos, float u, float v, Color color)
        {
            int i = CornerCount++ * PerCorner;
            if (i == Corners.Length) { var more = new float[i * 2]; Array.Copy(Corners, more, i); Corners = more; }
            var c = Corners;
            c[i] = pos.x;
            c[i + 1] = pos.y;
            c[i + 2] = u;
            c[i + 3] = v;
            c[i + 4] = color.r;
            c[i + 5] = color.g;
            c[i + 6] = color.b;
            c[i + 7] = color.a;
        }

        // ------------------------------------------------------------------ the pictures: white, only their alpha counts, first row at the bottom

        public static byte[] Paint(FxPicture picture, out int width, out int height)
        {
            if (picture != FxPicture.Shapes) return Rounded(picture == FxPicture.Rim ? RimSpace : 0f, out width, out height);
            width = Cell * Cells;
            height = Cell;
            var px = new byte[width * height];
            for (int s = 0; s < Cells; s++)
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                        px[y * width + s * Cell + x] = (byte)(Mathf.Clamp01(Alpha(s, (x + 0.5f) / Cell * 2f - 1f, (y + 0.5f) / Cell * 2f - 1f)) * 255f);
            return px;
        }

        /// <summary>A card with round corners: filled, or with <paramref name="space"/> around it only the light along its edge.</summary>
        private static byte[] Rounded(float space, out int w, out int h)
        {
            const float unit = 3f; // card units per pixel
            w = Mathf.CeilToInt((CardSize.x + space * 2f) / unit);
            h = Mathf.CeilToInt((CardSize.y + space * 2f) / unit);
            var px = new byte[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) * unit - CardSize.x / 2f - space) - CardSize.x / 2f + Round;
                    float dy = Mathf.Abs((y + 0.5f) * unit - CardSize.y / 2f - space) - CardSize.y / 2f + Round;
                    float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f) - Round; // + = off the card
                    float glow = space <= 0f ? 0f : Mathf.Clamp01(1f - outside / space);
                    float a = space <= 0f ? 0.5f - outside / unit : Mathf.Clamp01((outside + 8f) / 6f) * (0.55f * glow * glow * glow + (outside < 7f ? 0.45f : 0.45f * Mathf.Clamp01(1f - (outside - 7f) / 5f)));
                    px[y * w + x] = (byte)(Mathf.Clamp01(a) * 255f);
                }
            return px;
        }

        private static float Alpha(int shape, float x, float y) // x, y: -1..1
        {
            float r = Mathf.Sqrt(x * x + y * y), inside = Mathf.Clamp01(1f - r);
            switch (shape)
            {
                case Glow: return inside * inside;
                case Ring: return Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(r - 0.85f) / 0.13f), 1.6f);
                case Star: // four thin points and a soft core
                    return Mathf.Clamp01(0.02f / (Mathf.Abs(x * y) + 0.012f) - 0.15f) * inside + Mathf.Pow(inside, 6f);
                case Beam:
                {
                    float out01 = (y + 1f) / 2f, across = Mathf.Clamp01(1f - Mathf.Abs(x) / Mathf.Lerp(0.12f, 1f, out01));
                    return across * across * Mathf.Pow(1f - out01, 1.15f);
                }
                default: return 1f;
            }
        }
    }
}
