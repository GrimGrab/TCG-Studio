using System.Collections.Generic;
using TCGCustomCards.Core;
using UnityEngine;

namespace TCGCustomCards.Runtime
{
    /// <summary>
    /// Custom cleanser sprays (accessory kind Cleanser): they spray like the vanilla can through Hooks/Cleansers, with their own strength
    /// and can duration (<see cref="SprayDef"/>). Hooks/Cleansers also keeps their type in an auto cleanser across saves.
    /// </summary>
    internal static class CustomCleansers
    {
        public static void Init()
        {
            Hooks.Cleansers.RegisterCleanser(t => Registry.GetAccessoryByItem(t)?.Def.Kind == AccessoryKind.Cleanser);
            Hooks.Cleansers.Stats += Apply;
        }

        /// <summary>Cleansers whose first puff was logged (one line each per game start).</summary>
        private static readonly HashSet<EItemType> Logged = new HashSet<EItemType>();

        private static void Apply(Hooks.Cleansers.SprayContext ctx, ref Hooks.Cleansers.SprayStats s)
        {
            var acc = Registry.GetAccessoryByItem(ctx.Type);
            if (acc == null || acc.Def.Kind != AccessoryKind.Cleanser) return;
            var spray = acc.Def.Spray;
            if (Logged.Add(ctx.Type))
                Plugin.Log.LogInfo($"Cleanser {acc.Def.Label}: first puff ({ctx.Source}), strength x{spray?.StrengthOr1 ?? 1f}, can lasts x{spray?.DurationOr1 ?? 1f}");
            if (spray == null) return;
            s.Potency *= spray.StrengthOr1;
            s.Duration *= spray.DurationOr1;
        }
    }
}
