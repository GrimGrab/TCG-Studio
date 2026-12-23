using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>One effect (about each: <see cref="MomentInfo"/>), or as a setting any number of them.</summary>
    [Flags]
    public enum MomentKind
    {
        None = 0, GoldenBurst = 1, Meteor = 2, Thunderstrike = 4, Prismatic = 8, DeepFreeze = 16, Phoenix = 32, ShadowReveal = 64, Supernova = 128,
        Portal = 256, TidalWave = 512, TimeStop = 1024, Blossom = 2048, Decrypt = 4096,
        ThousandCuts = 8192, Summoning = 16384, Fireworks = 32768, Dragon = 65536, LuckyReels = 131072,
        Vault = 262144, Blacksmith = 524288, Constellation = 1048576, RarityClimb = 2097152, FiveColors = 4194304,
    }

    /// <summary>What there is to know about a moment: assets/moments/moments.json of TCG Studio's page, explained in its lib/hitMoments.ts.</summary>
    internal sealed partial class MomentInfo // Read(): from the mod's own copy of the file, or from the page
    {
        public readonly string Id;
        public readonly MomentKind Kind;
        public readonly float Hit, Quiet;
        public readonly Color Main, Light;
        public readonly float[] Beats;
        public readonly bool Still;

        private MomentInfo(string id, MomentKind kind, float hit, string main, string light, float[] beats, float quiet, bool still)
        {
            Id = id;
            Kind = kind;
            Hit = hit;
            Main = Rgb(main);
            Light = Rgb(light);
            Beats = beats;
            Quiet = quiet;
            Still = still;
        }

        private static readonly Dictionary<MomentKind, MomentInfo> ByKind = Read().ToDictionary(m => m.Kind);

        /// <summary>Every moment, in Studio's order.</summary>
        public static IEnumerable<MomentKind> All => ByKind.Keys;
        public static MomentInfo Of(MomentKind kind) => ByKind[kind];

        private static Color Rgb(string text)
        {
            var c = text.Split(',').Select(x => int.Parse(x) / 255f).ToArray();
            return new Color(c[0], c[1], c[2]);
        }
    }
}
