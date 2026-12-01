using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace TCGCustomCards.Hooks
{
    /// <summary>
    /// Single owner of the game's cleanser spray paths (the Deodorant item): which items count as a cleanser, how strong a puff is and
    /// how long a can lasts, by hand and in an auto cleanser. Features plug in here, nothing else patches these lines:
    /// <list type="bullet">
    /// <item><see cref="RegisterCleanser"/>: more items that spray. Every vanilla "is it Deodorant?" check asks <see cref="IsCleanser"/>
    /// (the item type is mapped to Deodorant right before vanilla compares it, <see cref="AsVanilla"/>).</item>
    /// <item><see cref="Stats"/>: a pipeline over each puff's <see cref="SprayStats"/>, starting at vanilla's numbers.</item>
    /// <item>Auto cleansers keep their cans' types: the save entry of a machine holding other cans than Deodorant is a
    /// <see cref="CleanserSaveData"/> (the save stripper keeps it out of the vanilla save and puts it back, like every entry that
    /// refers to custom content), and vanilla's load loop creates each can as its saved type.</item>
    /// </list>
    /// With nothing registered every patch is vanilla. If the game changed one of these lines, the feature reports itself off and
    /// only the vanilla can sprays.
    /// </summary>
    internal static class Cleansers
    {
        public enum Source { Player, Machine }

        /// <summary>One puff. Range in metres, potency = smell taken away per customer reached, duration = how long a can lasts (× vanilla).</summary>
        public struct SprayStats
        {
            public float Potency, Range, Duration;
        }

        /// <summary>A puff: who sprays, the type of the can it comes from (None: a machine that needs no cans) and the machine (null by hand).</summary>
        public sealed class SprayContext
        {
            public Source Source;
            public EItemType Type = EItemType.None;
            public InteractableAutoCleanser Machine;
            internal bool HasStats;
            internal SprayStats Stats;
            internal int Potency; // this puff's whole potency (fractions rounded at random once per puff)
        }

        public delegate void StatsModifier(SprayContext ctx, ref SprayStats stats);

        /// <summary>Change a puff's stats here (modifiers run in the order they were added; each sees the previous one's result).</summary>
        public static event StatsModifier Stats;

        private const string Feature = "Cleansers";
        /// <summary>Vanilla's hand spray (InteractionPlayerController.RaycastHoldSprayState): DeodorantSprayCheck(pos, 2.5f, 1).</summary>
        private const float HandRange = 2.5f;
        private const int HandPotency = 1;

        private static readonly List<Func<EItemType, bool>> Kinds = new List<Func<EItemType, bool>>();

        /// <summary>More items that work as a cleanser spray.</summary>
        public static void RegisterCleanser(Func<EItemType, bool> isCleanser) => Kinds.Add(isCleanser);

        public static bool IsCleanser(EItemType t)
        {
            if (t == EItemType.Deodorant) return true;
            if (t == EItemType.None || !Core.Compat.Ok(Feature)) return false;
            foreach (var k in Kinds)
            {
                try { if (k(t)) return true; }
                catch (Exception e) { Plugin.Log.LogError($"Cleansers: a cleanser check failed: {e}"); }
            }
            return false;
        }

        /// <summary>Deodorant for any cleanser, else the type itself: what vanilla compares instead of the item's own type.</summary>
        public static EItemType AsVanilla(EItemType t) => t != EItemType.Deodorant && IsCleanser(t) ? EItemType.Deodorant : t;

        // ---- puffs

        private static SprayContext _hand, _machine;

        private static void Ensure(SprayContext ctx, float potency, float range)
        {
            if (ctx.HasStats) return;
            var s = new SprayStats { Potency = potency, Range = range, Duration = 1f };
            if (Stats != null)
                foreach (StatsModifier m in Stats.GetInvocationList())
                {
                    try { m(ctx, ref s); }
                    catch (Exception e) { Plugin.Log.LogError($"Cleansers: a spray stats modifier failed: {e}"); }
                }
            s.Potency = Mathf.Max(0f, s.Potency);
            s.Range = Mathf.Max(0f, s.Range);
            s.Duration = s.Duration > 0.01f ? s.Duration : 0.01f;
            ctx.Stats = s;
            int whole = Mathf.FloorToInt(s.Potency);
            ctx.Potency = whole + (UnityEngine.Random.value < s.Potency - whole ? 1 : 0);
            ctx.HasStats = true;
        }

        private static void Deplete(SprayContext ctx, Item can, float amount)
        {
            ctx.Type = can != null ? can.GetItemType() : EItemType.None;
            if (ctx.Source == Source.Player) Ensure(ctx, HandPotency, HandRange);
            else Ensure(ctx, ctx.Machine != null ? ctx.Machine.m_Potency : 0, ctx.Machine != null ? ctx.Machine.m_CleanserRange : 0f);
            if (can == null) return;
            can.DepleteContent(amount / ctx.Stats.Duration);
        }

        /// <summary>Stands in for <c>Item.DepleteContent</c> in the hand spray: a new puff from the can in hand.</summary>
        public static void HandDeplete(Item can, float amount)
        {
            _hand = new SprayContext { Source = Source.Player };
            Deplete(_hand, can, amount);
        }

        /// <summary>Stands in for <c>Customer.DeodorantSprayCheck</c> in the hand spray.</summary>
        public static void HandSprayCheck(Customer c, Vector3 pos, float range, int potency)
        {
            var ctx = _hand ?? (_hand = new SprayContext { Source = Source.Player });
            Ensure(ctx, potency, range);
            c.DeodorantSprayCheck(pos, ctx.Stats.Range, ctx.Potency);
        }

        /// <summary>Stands in for <c>Item.DepleteContent</c> in an auto cleanser's spray (the can it picked: the least full).</summary>
        public static void MachineDeplete(Item can, float amount)
        {
            if (_machine == null) { can.DepleteContent(amount); return; } // not inside Spray (nothing in vanilla does this)
            Deplete(_machine, can, amount);
        }

        /// <summary>Stands in for <c>Customer.DeodorantSprayCheck</c> in an auto cleanser's spray.</summary>
        public static void MachineSprayCheck(Customer c, Vector3 pos, float range, int potency)
        {
            if (_machine == null) { c.DeodorantSprayCheck(pos, range, potency); return; }
            Ensure(_machine, potency, range); // a machine that needs no cans (the infinite one) gets here without a can
            c.DeodorantSprayCheck(pos, _machine.Stats.Range, _machine.Potency);
        }

        // ---- patches

        private static readonly MethodInfo AsVanillaMethod = AccessTools.Method(typeof(Cleansers), nameof(AsVanilla));
        private static readonly MethodInfo Depl = AccessTools.Method(typeof(Item), nameof(Item.DepleteContent));
        private static readonly MethodInfo Check = AccessTools.Method(typeof(Customer), nameof(Customer.DeodorantSprayCheck));

        private static bool ReturnsItemType(CodeInstruction ci) =>
            (ci.opcode == OpCodes.Call || ci.opcode == OpCodes.Callvirt) && ci.operand is MethodInfo m && m.ReturnType == typeof(EItemType);

        private static bool LoadsDeodorant(CodeInstruction ci) => ci.LoadsConstant((int)EItemType.Deodorant);

        /// <summary>
        /// After every call returning an EItemType that vanilla compares with Deodorant (or, with <paramref name="all"/>, after every such
        /// call), maps the type through <see cref="AsVanilla"/>. Fewer than <paramref name="expected"/> sites = the game changed: reported.
        /// </summary>
        private static IEnumerable<CodeInstruction> MapTypes(IEnumerable<CodeInstruction> instructions, string where, int expected, bool all = false)
        {
            var list = instructions.ToList();
            int n = 0;
            for (int i = list.Count - 2; i >= 0; i--)
                if (ReturnsItemType(list[i]) && (all || LoadsDeodorant(list[i + 1])))
                {
                    list.Insert(i + 1, new CodeInstruction(OpCodes.Call, AsVanillaMethod));
                    n++;
                }
            if (n < expected)
                Core.Compat.Report(Feature, $"{where} has {n} cleanser check(s), expected {expected} - only the vanilla can sprays");
            return list;
        }

        /// <summary>Swaps every call to <paramref name="from"/> for <paramref name="to"/> (same stack: instance first); exactly <paramref name="expected"/>.</summary>
        private static IEnumerable<CodeInstruction> Swap(IEnumerable<CodeInstruction> instructions, string where, MethodInfo from, MethodInfo to, int expected)
        {
            var list = instructions.ToList();
            int n = list.Count(c => c.Calls(from));
            if (n != expected)
            {
                Core.Compat.Report(Feature, $"{where} calls {from.Name} {n} time(s), expected {expected} - custom spray strength and duration are off");
                return list;
            }
            for (int i = 0; i < list.Count; i++)
                if (list[i].Calls(from))
                    list[i] = new CodeInstruction(OpCodes.Call, to).MoveLabelsFrom(list[i]);
            return list;
        }

        [HarmonyPatch(typeof(InteractionPlayerController), nameof(InteractionPlayerController.IsHoldingSpray))]
        private static class HoldingPatch
        {
            // Holding the can = spray mode (:1951) and its tooltip (InputTooltipListDisplay :158).
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> i) => MapTypes(i, "IsHoldingSpray", 1);
        }

        [HarmonyPatch(typeof(InteractionPlayerController), "EvaluatePutItemOnShelf")]
        private static class PutInMachinePatch
        {
            // Putting the can in hand into an auto cleanser (:2541).
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> i) => MapTypes(i, "EvaluatePutItemOnShelf", 1);
        }

        [HarmonyPatch(typeof(InteractableAutoCleanser), nameof(InteractableAutoCleanser.DispenseItemFromBox))]
        private static class BoxToMachinePatch
        {
            // From a box into the machine (:201).
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> i) => MapTypes(i, "DispenseItemFromBox", 1);
        }

        [HarmonyPatch(typeof(Customer), "TakeItemFromShelf")]
        private static class CustomerBuysPatch
        {
            // Smelly customers don't buy cleanser (:1166).
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> i) => MapTypes(i, "Customer.TakeItemFromShelf", 1);
        }

        [HarmonyPatch(typeof(Worker), "AttemptRefillCleanser")]
        private static class WorkerRefillPatch
        {
            // Is the box in hand a cleanser box (:986, :1003)?
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> i) => MapTypes(i, "Worker.AttemptRefillCleanser", 2);
        }

        [HarmonyPatch(typeof(Worker), "AttemptFindBoxToRefillCleanser")]
        private static class WorkerFindBoxPatch
        {
            // The box type is compared with m_TargetBoxItemType, which AttemptRefillCleanser set to Deodorant (:1010, :1052).
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> i) =>
                MapTypes(i, "Worker.AttemptFindBoxToRefillCleanser", 1, all: true);
        }

        [HarmonyPatch(typeof(Worker), "StateUpdate")]
        private static class WorkerAtMachinePatch
        {
            // At the machine: still a cleanser box (:1906)?
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> i) => MapTypes(i, "Worker.StateUpdate", 1);
        }

        [HarmonyPatch(typeof(InteractionPlayerController), "RaycastHoldSprayState")]
        private static class HandSprayPatch
        {
            // DepleteContent(fixedDeltaTime / 2.5f) :1682, then DeodorantSprayCheck(pos, 2.5f, 1) for every customer :1686.
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> i) =>
                Swap(Swap(i, "RaycastHoldSprayState", Depl, AccessTools.Method(typeof(Cleansers), nameof(HandDeplete)), 1),
                    "RaycastHoldSprayState", Check, AccessTools.Method(typeof(Cleansers), nameof(HandSprayCheck)), 1);
        }

        [HarmonyPatch(typeof(InteractableAutoCleanser), "HasEnoughSprayMeter")]
        private static class MachineDepletePatch
        {
            // Depletes the least full can by m_ItemContentDepleteAmountPerSpray (:162). The infinite machine overrides this method.
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> i) =>
                Swap(i, "InteractableAutoCleanser.HasEnoughSprayMeter", Depl, AccessTools.Method(typeof(Cleansers), nameof(MachineDeplete)), 1);
        }

        [HarmonyPatch(typeof(InteractableAutoCleanser), "Spray")]
        private static class MachineSprayPatch
        {
            // HasEnoughSprayMeter(true) (:180), then DeodorantSprayCheck(pos, m_CleanserRange, m_Potency) for every customer (:185).
            private static void Prefix(InteractableAutoCleanser __instance) =>
                _machine = new SprayContext { Source = Source.Machine, Machine = __instance };

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> i) =>
                Swap(i, "InteractableAutoCleanser.Spray", Check, AccessTools.Method(typeof(Cleansers), nameof(MachineSprayCheck)), 1);

            private static void Finalizer() => _machine = null;
        }

        // ---- machine contents in saves

        [HarmonyPatch(typeof(ShelfManager), nameof(ShelfManager.SaveInteractableObjectData))]
        private static class MachineSavePatch
        {
            // :355-386 builds m_AutoCleanserSaveDataList with one entry per non-null machine of m_AutoCleanserList, in order (fills only);
            // before the save finished loading it returns first (:137-141) and the list still holds the loaded entries.
            private static void Postfix(ShelfManager __instance, bool ignoreFinishLoadingCheck)
            {
                if (!ignoreFinishLoadingCheck && !__instance.m_FinishLoadingObjectData) return;
                var machines = __instance.m_AutoCleanserList.Where(m => m).ToList();
                var saves = __instance.m_AutoCleanserSaveDataList;
                if (machines.Count != saves.Count)
                {
                    Plugin.Log.LogWarning($"Cleansers: {machines.Count} auto cleansers but {saves.Count} save entries - custom cans are saved as vanilla ones this time");
                    return;
                }
                for (int i = 0; i < saves.Count; i++)
                {
                    var types = machines[i].GetStoredItemList().Select(c => c ? c.GetItemType() : EItemType.Deodorant).ToList();
                    if (saves[i] == null || types.All(t => t == EItemType.Deodorant)) continue;
                    var own = new CleanserSaveData { canTypes = types };
                    JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(saves[i]), own); // same list order as contentFillList (:365-368)
                    saves[i] = own;
                }
            }
        }

        private static CleanserSaveData _loading;
        private static int _can;

        /// <summary>Stands in for vanilla's first Deodorant of each can in LoadData: the next can's saved type.</summary>
        public static EItemType NextCanType()
        {
            _can++;
            return CurrentCanType();
        }

        /// <summary>The second Deodorant of the same can (its SetMesh).</summary>
        public static EItemType CurrentCanType()
        {
            var types = _loading?.canTypes;
            if (types == null || _can < 0 || _can >= types.Count) return EItemType.Deodorant;
            var t = types[_can];
            return t != EItemType.Deodorant && IsCleanser(t) ? t : EItemType.Deodorant; // a type that isn't loaded is a vanilla can
        }

        [HarmonyPatch(typeof(InteractableAutoCleanser), nameof(InteractableAutoCleanser.LoadData))]
        private static class MachineLoadPatch
        {
            // Each saved can i: GetItemMeshData(Deodorant) (:389), SetMesh(…, Deodorant, …) (:391), SetContentFill(contentFillList[i]).
            private static void Prefix(AutoCleanserSaveData saveData)
            {
                _loading = saveData as CleanserSaveData;
                _can = -1;
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var list = instructions.ToList();
                var at = Enumerable.Range(0, list.Count).Where(i => LoadsDeodorant(list[i])).ToList();
                if (at.Count != 2)
                {
                    Core.Compat.Report(Feature, $"InteractableAutoCleanser.LoadData has {at.Count} Deodorant constants, expected 2 - custom cans load as vanilla ones");
                    return list;
                }
                list[at[0]] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Cleansers), nameof(NextCanType))).MoveLabelsFrom(list[at[0]]);
                list[at[1]] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Cleansers), nameof(CurrentCanType))).MoveLabelsFrom(list[at[1]]);
                return list;
            }

            private static void Finalizer() => _loading = null;
        }
    }

    /// <summary>
    /// An auto cleanser's save entry when it holds other cans than Deodorant: the can types, in the order of contentFillList. It refers
    /// to custom items, so the save stripper keeps it out of the vanilla save (that gets a plain copy: vanilla cans) and puts it back
    /// before the shelves load, remapping the types like any other custom item.
    /// </summary>
    [Serializable]
    public class CleanserSaveData : AutoCleanserSaveData
    {
        public List<EItemType> canTypes;
    }
}
