using System;
using System.Collections.Generic;
using HarmonyLib;
using TCGCustomCards.Core;
using TCGCustomCards.Debug;
using UnityEngine;

namespace TCGCustomCards.Hooks
{
    /// <summary>
    /// The player's card-by-card reveal (<c>CardOpeningSequence.Update</c>): tells features when a pack is dealt, a card has arrived,
    /// and the player moves on, and lets one of them keep a card on screen a little longer (<see cref="Hold"/>).
    /// <para>Holding uses the game's own waiting state (-1), the one it sits in for 0.9 s on a new or valuable card. That wait ends in a
    /// coroutine setting state 5, so a hold only ends once the game itself has reached 5: ending it earlier would let the late
    /// coroutine throw a running opening back to 5.</para>
    /// With nobody subscribed the opening runs exactly as the game's.
    /// </summary>
    internal static class PackOpening
    {
        private const int Dealing = 0, FirstReveal = 4, Shown = 5, NextReveal = 6, Layout = 7, Waiting = -1;
        private const float SkipAfter = 0.25f; // a click this soon still belongs to the previous card
        private const float KeyUpLimit = 2f;   // longest wait for the skip click to be let go

        /// <summary>A pack was rolled; its cards aren't visible yet.</summary>
        public static event Action<CardOpeningSequence> Dealt;
        /// <summary>The card with this index is now in front of the player.</summary>
        public static event Action<CardOpeningSequence, int> Arrived;
        /// <summary>The player clicked during a hold.</summary>
        public static event Action Skipped;
        /// <summary>The card in front is leaving.</summary>
        public static event Action Left;
        /// <summary>The reveal is over: the cards are about to be laid out together.</summary>
        public static event Action Finished;

        private static readonly AccessTools.FieldRef<CardOpeningSequence, List<CardData>> CardsRef =
            Compat.Field<CardOpeningSequence, List<CardData>>(typeof(PackOpening), "m_ManualOpenCardDataList");
        private static readonly AccessTools.FieldRef<CardOpeningSequence, List<float>> ValuesRef =
            Compat.Field<CardOpeningSequence, List<float>>(typeof(PackOpening), "m_CardValueList");
        private static readonly AccessTools.FieldRef<CardOpeningSequence, float> HighValueRef =
            Compat.Field<CardOpeningSequence, float>(typeof(PackOpening), "m_HighValueCardThreshold");
        private static readonly AccessTools.FieldRef<CardOpeningSequence, int> IndexRef =
            Compat.Field<CardOpeningSequence, int>(typeof(PackOpening), "m_CurrentOpenedCardIndex");
        private static readonly AccessTools.FieldRef<CardOpeningSequence, bool> KeyDownRef =
            Compat.Field<CardOpeningSequence, bool>(typeof(PackOpening), "m_IsAutoFireKeydown");
        private static readonly AccessTools.FieldRef<CardOpeningSequence, float> FireTimerRef =
            Compat.Field<CardOpeningSequence, float>(typeof(PackOpening), "m_AutoFireTimer");

        public static IReadOnlyList<CardData> Cards(CardOpeningSequence s) => CardsRef(s);
        public static IReadOnlyList<float> Values(CardOpeningSequence s) => ValuesRef(s);
        /// <summary>The card in front (in <see cref="Left"/>: the one leaving).</summary>
        public static int Index(CardOpeningSequence s) => IndexRef(s);
        /// <summary>The price from which the game itself celebrates a card (grows with the shop level).</summary>
        public static float HighValue(CardOpeningSequence s) => HighValueRef(s);

        private static CardOpeningSequence _held; // the opening being held (null = none)
        private static float _heldSince, _holdFor, _skippedAt;
        private static bool _gameReady, _skipped;

        /// <summary>Keeps the card that just arrived for this many seconds. Only from <see cref="Arrived"/>.</summary>
        public static void Hold(CardOpeningSequence s, float seconds)
        {
            _held = s;
            _heldSince = Time.unscaledTime;
            _holdFor = seconds;
            _gameReady = _skipped = false;
        }

        private static void Raise(string what, Action run)
        {
            HangWatch.Step("pack opening: " + what);
            try { run(); }
            catch (Exception e)
            {
                _held = null; // a failing feature never keeps the opening waiting
                Plugin.Log.LogError($"Pack opening ({what}): {e}");
            }
        }

        [HarmonyPatch(typeof(CardOpeningSequence), "Update")]
        private static class UpdatePatch
        {
            private static void Prefix(CardOpeningSequence __instance, out int __state)
            {
                if (_held != null) KeepHolding(__instance);
                __state = __instance.m_StateIndex;
            }

            private static void Postfix(CardOpeningSequence __instance, int __state)
            {
                int now = __instance.m_StateIndex;
                if (now == __state) return;
                if (__state == Dealing && now == Dealing + 1)
                {
                    if (Dealt != null) Raise("dealt", () => Dealt(__instance));
                }
                else if ((__state == FirstReveal || __state == NextReveal) && (now == Shown || now == Waiting))
                {
                    int index = IndexRef(__instance);
                    if (Arrived != null) Raise("card " + index, () => Arrived(__instance, index));
                    // Straight to "shown" (no wait of the game's own pending): the hold starts from there.
                    if (_held == __instance && now == Shown) { _gameReady = true; __instance.m_StateIndex = Waiting; }
                }
                else if (now == Layout) { if (Finished != null) Raise("finished", Finished); }
                else if (__state == Shown && Left != null) Raise("next card", Left);
            }

            private static void KeepHolding(CardOpeningSequence s)
            {
                if (_held != s || (s.m_StateIndex != Waiting && s.m_StateIndex != Shown))
                {
                    _held = null; // another scene, or the opening went somewhere else: not ours any more
                    return;
                }
                if (s.m_StateIndex == Shown) { _gameReady = true; s.m_StateIndex = Waiting; }
                float now = Time.unscaledTime;
                if (!_skipped && now - _heldSince > SkipAfter && InputManager.GetKeyDownAction(EGameAction.OpenPack))
                {
                    _skipped = true;
                    _skippedAt = now;
                    if (Skipped != null) Raise("skip", Skipped);
                    if (_held == null) { _held = s; _holdFor = 0f; } // Raise gave up: still leave through the ready check below
                }
                if (!_gameReady || (!_skipped && now - _heldSince < _holdFor)) return;
                // The click that skipped must not also turn the card: wait until the game has seen it let go.
                if (_skipped && now - _skippedAt < KeyUpLimit && (KeyDownRef(s) || FireTimerRef(s) > 0f || InputManager.GetKeyDownAction(EGameAction.OpenPack))) return;
                _held = null;
                s.m_StateIndex = Shown;
            }
        }
    }
}
