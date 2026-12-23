using System;
using System.Collections.Generic;
using System.Linq;
using TCGCustomCards.Hooks;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>
    /// [Hit moments]: big pulls get their own reveal in the pack opening. Decides, once per pack, which cards get one: the card's price
    /// picks the tier, and one of the effects chosen for it plays. <see cref="MomentPlayer"/> hides those cards and plays
    /// it. Visual only: cards, odds and values are the game's.
    /// </summary>
    internal static class Moments
    {
        private static readonly MomentKind[] All = MomentInfo.All.ToArray();
        private static readonly Dictionary<int, MomentKind> Picked = new Dictionary<int, MomentKind>(); // card index → its moment, this pack
        private static MomentKind _last;
        private static int _previews;

        public static void Init()
        {
            PackOpening.Dealt += OnDealt;
            PackOpening.Arrived += OnArrived;
            PackOpening.Skipped += MomentPlayer.Skip;
            PackOpening.Left += MomentPlayer.Leave;
            PackOpening.Finished += MomentPlayer.Clear;
        }

        private static void OnDealt(CardOpeningSequence s)
        {
            Picked.Clear();
            MomentPlayer.Clear();
            if (Plugin.HitMoments.Value) Pick(PackOpening.Values(s));
            if (Plugin.PreviewHitMoment.Value)
            {
                var chosen = Plugin.HitEffectsGood.Value | Plugin.HitEffectsBig.Value | Plugin.HitEffectsJackpot.Value;
                var all = All.Where(k => (chosen & k) != 0).ToList();
                if (all.Count > 0) Picked[0] = all[_previews++ % all.Count];
            }
            if (Picked.Count == 0) return;
            try { MomentPlayer.Prepare(s, Picked); }
            catch { GiveUp(); throw; } // PackOpening logs it
        }

        private static void Pick(IReadOnlyList<float> values)
        {
            for (int i = 0; i < values.Count; i++)
            {
                var kind = EffectFor(values[i]);
                if (kind != MomentKind.None) Picked[i] = kind;
            }
        }

        /// <summary>One of the effects chosen for the highest tier the price reaches, not the same one twice in a row if there are more.</summary>
        private static MomentKind EffectFor(float price)
        {
            MomentKind chosen;
            if (price >= Plugin.HitPriceJackpot.Value) chosen = Plugin.HitEffectsJackpot.Value;
            else if (price >= Plugin.HitPriceBig.Value) chosen = Plugin.HitEffectsBig.Value;
            else if (price >= Plugin.HitPriceGood.Value) chosen = Plugin.HitEffectsGood.Value;
            else return MomentKind.None;
            var on = All.Where(k => (chosen & k) != 0).ToList();
            if (on.Count > 1) on.Remove(_last);
            return on.Count == 0 ? MomentKind.None : _last = on[UnityEngine.Random.Range(0, on.Count)];
        }

        private static void OnArrived(CardOpeningSequence s, int index)
        {
            if (!Picked.TryGetValue(index, out var kind)) return;
            Picked.Remove(index);
            try { PackOpening.Hold(s, MomentPlayer.Play(s, index, kind, PackOpening.Values(s)[index])); }
            catch { GiveUp(); throw; }
        }

        /// <summary>This pack opens as the game's, with every card showing.</summary>
        private static void GiveUp()
        {
            Picked.Clear();
            MomentPlayer.Clear();
        }
    }
}
