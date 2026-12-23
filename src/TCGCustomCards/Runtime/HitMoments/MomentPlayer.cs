using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace TCGCustomCards.Runtime.HitMoments
{
    /// <summary>
    /// Hides the cards that get a hit moment and plays it: a build-up around the hidden card, the hit, and what stays until the player
    /// moves on. What it looks like is drawn by <see cref="MomentDrawing"/>; here it is put into the game's pack opening.
    /// <para>Cards are hidden with what the game has: lying face down (its own back), or under a black cover for Shadow reveal and double-faced cards. The
    /// opening follows the camera, so the card and the light shake, not the camera. Everything is drawn in card units (the card is
    /// about 565 × 787) in nested canvases of our own: a change on the opening's canvas would make Unity rebuild every card in the
    /// shop.</para>
    /// </summary>
    internal class MomentPlayer : MonoBehaviour
    {
        private const float LookTime = 1.2f;       // the player sees the card this long before moving on
        private const float LeaveTime = 0.2f;
        private const float CardUnit = 0.0001137f; // Card3dUIGroup's scale in the opening
        private const float BehindZ = 0.03f;       // behind the deepest stack (24 cards, 0.001 apart)
        private const float FrontZ = -0.05f;      // the card's back is a solid model: closer than the edge of a turning, enlarged card (0.032 × 1.3) comes
        private const float WrapperBack = 1.5f;    // the torn pack this many times as far away: behind the behind layer, before the game's black background

        private static MomentPlayer _player; // the current scene's (destroyed with it)

        // ---- the scene
        private CardOpeningSequence _opening;
        private Transform _behind, _front;
        private CanvasGroup _behindGroup, _frontGroup;
        private FxLayer[] _layers; // the drawing's, in its order
        private Vector3 _valueScale; // of the game's value text
        // ---- this pack
        private readonly Dictionary<int, MomentKind> _hidden = new Dictionary<int, MomentKind>(); // still to come
        private readonly Dictionary<int, GameObject> _covers = new Dictionary<int, GameObject>();
        private readonly List<(Transform card, Vector3 scale)> _tuckedAway = new List<(Transform, Vector3)>();

        // ---- the one playing
        private MomentKind _kind; // None = nothing is
        private MomentDrawing _drawing;
        private Transform _card;
        private int _index;
        private Vector3 _cardScale, _cardPos;
        private Quaternion _arrivedAs; // as the player saw it: the first card's stack is still turning over when packs open fast
        private float _time, _hit, _speed, _fade, _value;
        private bool _leaving, _landed, _iconNew, _iconValue;
        private Vector3 _behindAt, _frontAt;
        private Transform _wrapper; // the torn pack while it is moved back
        private Vector3 _wrapperPos, _wrapperScale;

        // ------------------------------------------------------------------ from Moments

        /// <summary>Hides this pack's hits before any card shows, and gets everything ready so the moment itself doesn't stutter.</summary>
        public static void Prepare(CardOpeningSequence s, IReadOnlyDictionary<int, MomentKind> hits)
        {
            if (_player == null) _player = Create(s);
            foreach (var h in hits)
                if (h.Key < s.m_Card3dUIList.Count) _player.Hide(h.Key, h.Value);
            foreach (var kind in hits.Values.Distinct()) MomentSound.Prepare(kind);
            _player.ShowGameValue(0);
            _player.enabled = true;
        }

        /// <summary>Starts the moment of the card that just arrived; returns how long to keep it there.</summary>
        public static float Play(CardOpeningSequence s, int index, MomentKind kind, float value)
        {
            _player.Begin(s, index, kind, value);
            return (_player._hit + LookTime) / _player._speed;
        }

        /// <summary>Straight to the hit; after it there is nothing left to skip.</summary>
        public static void Skip()
        {
            if (_player == null || _player._kind == MomentKind.None || _player._time >= _player._hit) return;
            _player._time = _player._hit;
            MomentSound.SkipTo(_player._hit);
        }

        /// <summary>The card in front leaves: it and the stack are the game's again.</summary>
        public static void Leave()
        {
            if (_player == null) return;
            if (_player._kind != MomentKind.None) { _player._leaving = _player._drawing.Leaving = true; _player.GiveCardBack(); }
            _player.ShowGameValue(_player._opening != null ? Hooks.PackOpening.Index(_player._opening) + 1 : 0);
        }

        public static void Clear() { if (_player != null) _player.Reset(); }

        // ------------------------------------------------------------------ building

        private static MomentPlayer Create(CardOpeningSequence s)
        {
            // CardOpeningSequence_WorldUIGrp: CardOpeningGrp (the cards), then the "new" / "high value" icons. Drawn in that order.
            var group = s.m_NewCardIcon.transform.parent;
            Transform cards = CardsRoot(s);
            if (cards.parent != group) throw new InvalidOperationException("the cards and the \"new card\" icon no longer share a parent");
            var add = GlowShader(s);
            var behind = Layer(group, "TCGCC_MomentBehind");
            var front = Layer(group, "TCGCC_MomentFront");
            behind.SetSiblingIndex(cards.GetSiblingIndex());
            front.SetSiblingIndex(cards.GetSiblingIndex() + 1);
            var p = front.gameObject.AddComponent<MomentPlayer>();
            p._opening = s;
            p._behind = behind;
            p._front = front;
            p._behindGroup = behind.gameObject.AddComponent<CanvasGroup>();
            p._frontGroup = front.gameObject.AddComponent<CanvasGroup>();
            p._valueScale = s.m_CardOpeningSequenceUI.m_CardValueText.transform.localScale;
            var layers = new MomentDrawing(MomentKind.GoldenBurst, false, 0).Layers; // which add light, and how many
            p._layers = layers.Select((l, i) => FxLayer.Add(i < MomentDrawing.Behind ? behind : front, "Layer" + i, l.Adds ? add : null)).ToArray();
            p.enabled = false;
            Plugin.Log.LogInfo($"Hit moments: ready (light: {(add != null ? add.name : "none found, drawn without added light")})");
            return p;
        }

        private static Transform CardsRoot(CardOpeningSequence s) => s.m_Card3dUIList[0].transform.parent;

        private static Transform Layer(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>The shader of the game's own pack-opening sparkle (adds light); null when it's gone.</summary>
        private static Shader GlowShader(CardOpeningSequence s)
        {
            const string name = "Legacy Shaders/Particles/Additive";
            if (s.m_OpenPackVFX != null)
                foreach (var r in s.m_OpenPackVFX.GetComponentsInChildren<Renderer>(true))
                    if (r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name == name) return r.sharedMaterial.shader;
            return Shader.Find(name);
        }

        // ------------------------------------------------------------------ hiding

        private void Hide(int index, MomentKind kind)
        {
            _hidden[index] = kind;
            if (kind != MomentKind.ShadowReveal && !ShowsItsFaceOnTheBack(Hooks.PackOpening.Cards(_opening)[index])) return; // face down: TurnHidden
            var card = _opening.m_Card3dUIList[index].m_ScaleGrp;
            var cover = FxLayer.Add(card, "TCGCC_MomentCover", null); // last child: over the card's front
            cover.transform.localPosition = new Vector3(-3.7f, 0f, -3f);         // the card's middle, less than the gap to the next card
            var black = new FxShapes(false, FxPicture.Card);
            black.Card(Vector2.zero, Vector2.one * 1.03f, 0f, MomentDrawing.Black);
            cover.Show(black);
            _covers[index] = cover.gameObject;
        }

        /// <summary>A double-faced card lying face down would give itself away.</summary>
        private static bool ShowsItsFaceOnTheBack(CardData c) =>
            Registry.IsCustom(c.expansionType) && Registry.Get(c.expansionType) is CustomSet set
            && set.PosByMonster.TryGetValue(c.monsterType, out int pos) && set.HasBackFace(pos);

        /// <summary>
        /// Cards waiting for their moment show the player their back whichever way the stack is turned: it comes out of the pack back
        /// first and turns over with the first card, passing edge-on when a hidden card changes sides.
        /// </summary>
        private void TurnHidden()
        {
            if (_hidden.Count == 0) return;
            bool stackFaceUp = Quaternion.Angle(CardsRoot(_opening).localRotation, Quaternion.identity) < 90f;
            foreach (int i in _hidden.Keys)
                if (!_covers.ContainsKey(i)) _opening.m_Card3dUIList[i].m_ScaleGrp.localRotation = Quaternion.Euler(0f, stackFaceUp ? 180f : 0f, 0f);
        }

        /// <summary>
        /// The game shows a cheaper card's value before the card has arrived. Switched off as a component: the game adds the value to
        /// the pack's total again whenever it finds the text's object off.
        /// </summary>
        private void ShowGameValue(int nextCard)
        {
            var text = GameValue;
            if (text == null) return;
            text.enabled = !_hidden.ContainsKey(nextCard);
            text.transform.localScale = _valueScale;
        }

        private TextMeshProUGUI GameValue =>
            _opening != null && _opening.m_CardOpeningSequenceUI != null ? _opening.m_CardOpeningSequenceUI.m_CardValueText : null;

        private void Uncover(int index)
        {
            if (_covers.TryGetValue(index, out var cover) && cover != null) Destroy(cover);
            _covers.Remove(index);
        }

        // ------------------------------------------------------------------ playing

        private void Begin(CardOpeningSequence s, int index, MomentKind kind, float value)
        {
            _hidden.Remove(index);
            GiveCardBack();
            _kind = kind;
            _index = index;
            _value = value;
            _card = s.m_Card3dUIList[index].m_ScaleGrp;
            _cardScale = _card.localScale;
            _cardPos = _card.localPosition;
            _arrivedAs = Quaternion.Inverse(_front.parent.rotation) * _card.rotation;
            _time = 0f;
            _fade = 1f;
            _leaving = _landed = false;
            _drawing = new MomentDrawing(kind, _covers.ContainsKey(index), Environment.TickCount);
            _hit = MomentInfo.Of(kind).Hit;
            _speed = Plugin.HitSpeed.Value;
            _behindGroup.alpha = _frontGroup.alpha = 1f;
            // The rest of the stack would show around the card as it shrinks, shakes and turns.
            for (int i = index + 1; i < s.m_Card3dUIList.Count; i++)
            {
                var t = s.m_Card3dUIList[i].m_ScaleGrp;
                _tuckedAway.Add((t, t.localScale));
                t.localScale = Vector3.zero;
            }
            // "New" and "high value" would give the card away: they come back with the hit. So does the game's own pop of the card.
            _iconNew = s.m_NewCardIcon.activeSelf;
            _iconValue = s.m_HighValueCardIcon.activeSelf;
            s.m_NewCardIcon.SetActive(false);
            s.m_HighValueCardIcon.SetActive(false);
            if (_iconNew || _iconValue) s.m_CardAnimList[index].Play("OpenCardDefaultPos");
            MoveWrapperBack();
            enabled = true;
            MomentSound.Play(kind, _speed);
        }

        /// <summary>
        /// Puts the layers in line with the card as the camera sees it, scaled so their card units match the card's although one is
        /// farther away and the other closer. Every frame: the first card arrives while the stack is still turning into place.
        /// </summary>
        private void PlaceLayers()
        {
            var cam = CSingleton<InteractionPlayerController>.Instance.m_Cam.transform;
            var slot = _opening.m_Card3dUIList[_index].transform;
            var parent = _front.parent;
            Vector3 eye = parent.InverseTransformPoint(cam.position), card = parent.InverseTransformPoint(slot.position);
            void Place(Transform layer, float z)
            {
                float ratio = card.z - eye.z > 0.01f ? (z - eye.z) / (card.z - eye.z) : 1f;
                layer.localPosition = eye + (card - eye) * ratio;
                layer.localScale = Vector3.one * (CardUnit * ratio);
            }
            Place(_behind, BehindZ);
            Place(_front, card.z + FrontZ);
            _behindAt = _behind.localPosition;
            _frontAt = _front.localPosition;
        }

        /// <summary>
        /// The torn pack lies closer than the behind layer, so it would stay bright over the darkness and the light. Moved away from the
        /// camera and enlarged alike it looks the same, but both now fall on it.
        /// </summary>
        private void MoveWrapperBack()
        {
            ReturnWrapper();
            _wrapper = _opening.m_CardPackAnimator.transform;
            _wrapperPos = _wrapper.localPosition;
            _wrapperScale = _wrapper.localScale;
            var eye = _wrapper.parent.InverseTransformPoint(CSingleton<InteractionPlayerController>.Instance.m_Cam.transform.position);
            _wrapper.localPosition = eye + (_wrapperPos - eye) * WrapperBack;
            _wrapper.localScale = _wrapperScale * WrapperBack;
        }

        private void ReturnWrapper()
        {
            if (_wrapper != null)
            {
                _wrapper.localPosition = _wrapperPos;
                _wrapper.localScale = _wrapperScale;
            }
            _wrapper = null;
        }

        /// <summary>The card, the stack and the game's icons as they were.</summary>
        private void GiveCardBack()
        {
            foreach (var (card, scale) in _tuckedAway)
                if (card != null) card.localScale = scale;
            _tuckedAway.Clear();
            if (_card == null) return;
            _card.localScale = _cardScale;
            _card.localPosition = _cardPos;
            _card.localRotation = Quaternion.identity;
            _card = null;
            Uncover(_index);
        }

        private void Reset()
        {
            GiveCardBack();
            ReturnWrapper();
            _kind = MomentKind.None;
            foreach (int i in _hidden.Keys)
                if (_opening != null && i < _opening.m_Card3dUIList.Count && _opening.m_Card3dUIList[i] != null && _opening.m_Card3dUIList[i].m_ScaleGrp != null) _opening.m_Card3dUIList[i].m_ScaleGrp.localRotation = Quaternion.identity;
            _hidden.Clear();
            foreach (int i in _covers.Keys.ToList()) Uncover(i);
            ShowGameValue(-1);
            Blank();
            MomentSound.Stop();
            enabled = false;
        }

        private void Blank()
        {
            foreach (var l in _layers)
                if (l != null) l.Show(null);
        }

        private void OnDisable() // the opening closed in the middle
        {
            if (_kind != MomentKind.None || _hidden.Count > 0) Reset();
        }

        private void LateUpdate() // after the game's card animations
        {
            try { Tick(); }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Hit moments: {_kind} stopped: {e}");
                Reset(); // never leaves a card hidden
            }
        }

        private void Tick()
        {
            TurnHidden();
            if (_kind == MomentKind.None) { if (_hidden.Count == 0) enabled = false; return; }
            _time += Time.deltaTime * _speed;
            if (_leaving)
            {
                _fade -= Time.deltaTime / LeaveTime;
                _behindGroup.alpha = _frontGroup.alpha = Mathf.Clamp01(_fade);
                if (_fade <= 0f) { _kind = MomentKind.None; ReturnWrapper(); Blank(); return; }
            }
            float after = _time - _hit;
            if (!_leaving) PlaceLayers();
            _drawing.Draw(_time, Plugin.HitStrength.Value, Plugin.ReduceFlashing.Value);
            Vector3 shake = _drawing.ShakeNow;
            _behind.localPosition = _behindAt + shake * _behind.localScale.x;
            _front.localPosition = _frontAt + shake * _front.localScale.x;
            if (after >= 0f && !_landed && !_leaving) Land();
            PoseCard();
            if (after >= 0f) Price(after);
            for (int i = 0; i < _layers.Length; i++) _layers[i].Show(_drawing.Layers[i]);
        }

        private void Land()
        {
            _landed = true;
            Uncover(_index);
            _opening.m_NewCardIcon.SetActive(_iconNew);
            _opening.m_HighValueCardIcon.SetActive(_iconValue);
        }

        private void PoseCard()
        {
            if (_card == null) return;
            float eased = Mathf.SmoothStep(0f, 1f, _time / 0.2f); // out of how it arrived
            _card.localScale = _cardScale * Mathf.Lerp(1f, _drawing.CardScale, eased);
            _card.localPosition = _cardPos + (Vector3)_drawing.CardAt * eased;
            _card.rotation = _front.parent.rotation * Quaternion.Slerp(_arrivedAs, Quaternion.Euler(0f, 0f, _drawing.CardTilt) * Quaternion.Euler(0f, _drawing.CardTurn, 0f), eased); // tilted as the player sees it, whichever side is up
        }

        /// <summary>The game's number under "Card value", hidden until now, appears and counts up.</summary>
        private void Price(float u)
        {
            var text = GameValue;
            if (_leaving || text == null) return; // leaving: it belongs to the next card
            MomentDrawing.Price(u, out float part, out float size);
            text.enabled = size > 0f;
            text.text = GameInstance.GetPriceString(_value * part);
            text.transform.localScale = _valueScale * size;
        }
    }
}
