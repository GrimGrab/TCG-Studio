using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using UnityEngine;

[assembly: SupportedOSPlatform("browser")]

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>What the page (momentStage.ts) calls.</summary>
    internal static partial class Page
    {
        internal static readonly List<(string id, MomentKind kind, float hit, string main, string light, float[] beats, float quiet, bool still)> Known =
            new List<(string, MomentKind, float, string, string, float[], float, bool)>();

        private static MomentDrawing _drawing;
        private static bool _covered;
        private static float[] _corners = GC.AllocateArray<float>(1 << 17, pinned: true); // all layers' corners, one after the other
        private static readonly int[] Counts = GC.AllocateArray<int>(10, pinned: true);   // corners in each layer
        private static readonly float[] Card = GC.AllocateArray<float>(10, pinned: true); // x, y, scale, turn, tilt, shake x, y, value: part, size; 1 = under its cover

        private static void Main() { }

        /// <summary>One moment of moments.json; all of them before the first Start.</summary>
        [JSExport]
        internal static void Know(string id, string kind, double hit, string main, string light, double[] beats, double quiet, bool still) =>
            Known.Add((id, Enum.Parse<MomentKind>(kind), (float)hit, main, light, beats.Select(b => (float)b).ToArray(), (float)quiet, still));

        /// <summary>What each layer adds (1) and is cut from (FxPicture), from back to front: "adds,picture;..."; then after how many the card comes.</summary>
        [JSExport]
        internal static string Layers() =>
            string.Join(";", new MomentDrawing(MomentKind.GoldenBurst, false, 0).Layers.Select(l => (l.Adds ? 1 : 0) + "," + (int)l.Picture)) + "|" + MomentDrawing.Behind;

        [JSExport]
        internal static byte[] Picture(int picture) => FxShapes.Paint((FxPicture)picture, out _, out _);
        [JSExport]
        internal static int PictureWidth(int picture) { FxShapes.Paint((FxPicture)picture, out int w, out _); return w; }

        /// <summary>As in the game: under a black cover for Shadow reveal, face down for the others.</summary>
        [JSExport]
        internal static void Start(string kind)
        {
            var k = Enum.Parse<MomentKind>(kind);
            _covered = k == MomentKind.ShadowReveal;
            _drawing = new MomentDrawing(k, _covered, 77);
        }

        /// <summary>Draws a frame; the three addresses then hold it.</summary>
        [JSExport]
        internal static void Draw(double time, double strength, bool calm)
        {
            _drawing.Draw((float)time, (float)strength, calm);
            int all = _drawing.Layers.Sum(l => l.CornerCount) * FxShapes.PerCorner, at = 0;
            if (all > _corners.Length) _corners = GC.AllocateArray<float>(all * 2, pinned: true);
            for (int i = 0; i < _drawing.Layers.Length; i++)
            {
                var l = _drawing.Layers[i];
                Counts[i] = l.CornerCount;
                Array.Copy(l.Corners, 0, _corners, at, l.CornerCount * FxShapes.PerCorner);
                at += l.CornerCount * FxShapes.PerCorner;
            }
            Card[0] = _drawing.CardAt.x;
            Card[1] = _drawing.CardAt.y;
            Card[2] = _drawing.CardScale;
            Card[3] = _drawing.CardTurn;
            Card[4] = _drawing.CardTilt;
            Card[5] = _drawing.ShakeNow.x;
            Card[6] = _drawing.ShakeNow.y;
            Card[9] = _covered && time < _drawing.Hit ? 1f : 0f;
            MomentDrawing.Price((float)time - _drawing.Hit, out Card[7], out Card[8]);
        }

        [JSExport]
        internal static unsafe int CornersAt() { fixed (float* p = _corners) return (int)p; }
        [JSExport]
        internal static unsafe int CountsAt() { fixed (int* p = Counts) return (int)p; }
        [JSExport]
        internal static unsafe int CardAt() { fixed (float* p = Card) return (int)p; }
    }

    internal sealed partial class MomentInfo
    {
        private static List<MomentInfo> Read() => Page.Known.Select(k => new MomentInfo(k.id, k.kind, k.hit, k.main, k.light, k.beats, k.quiet, k.still)).ToList();
    }
}
