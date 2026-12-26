using TCGCustomCards.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace TCGCustomCards.Patches
{
    /// <summary>
    /// Shows a card's animation in place of its still picture (Runtime/CardAnimations plays the files). SetCardUIPatch, the owner
    /// of the picture, tells it which Image shows the card and which file belongs to it. The Image's sprite is swapped once
    /// when the animation starts and once when it stops; borders and card shaders use that sprite, so they follow.
    /// A card plays under the same rule card shaders run by: not while it is far away (CardUI.m_IsFarDistanceCulled, the
    /// game's own foil distance) and not while it is hidden. Then it shows its still, also when a nearer copy is moving.
    /// </summary>
    internal sealed class CardAnimationLayer : MonoBehaviour
    {
        /// <summary>Seconds a card must be showing before its file is opened: pages flicked past and one-frame pictures (deck builder tiles) don't read anything.</summary>
        private const float Settle = 0.2f;

        public CardUI Ui;
        private Image _picture;
        private Sprite _still, _live;
        private string _path, _lastPath;
        private float _shown;

        /// <summary>SetCardUI is about to run: no animation until <see cref="Follow"/> names one.</summary>
        public static void BeforeCardSet(CardUI ui)
        {
            if (!ui.TryGetComponent<CardAnimationLayer>(out var l)) return;
            l.ShowStill();
            l._path = null;
        }

        /// <summary>The CardUI now shows a card with this animation (null = none) on this Image, which has the still picture.</summary>
        public static void Follow(CardUI ui, Image picture, string path)
        {
            if (string.IsNullOrEmpty(path) || picture == null || picture.sprite == null) return;
            if (!ui.TryGetComponent<CardAnimationLayer>(out var l))
            {
                l = ui.gameObject.AddComponent<CardAnimationLayer>();
                l.Ui = ui;
            }
            if (path != l._lastPath) l._shown = 0f; // the same card set again goes on without a flash of the still
            l._path = l._lastPath = path;
            l._picture = picture;
            l._still = picture.sprite;
        }

        private void OnDisable() => Stop();

        private void LateUpdate()
        {
            if (_path == null) return;
            if (_picture == null || Ui == null || !Plugin.CardAnimations.Value || Ui.m_IsFarDistanceCulled ||
                !_picture.gameObject.activeInHierarchy) { Stop(); return; }
            _shown += Time.unscaledDeltaTime;
            if (_shown < Settle) return;
            var clip = CardAnimations.Use(_path);
            if (clip == null) { ShowStill(); return; }
            if (_picture.sprite == _live && _live != null) return;
            if (_picture.sprite != _still) return; // the game put something else there
            _live = clip.Like(_still);
            Put(_live);
        }

        private void Stop()
        {
            _shown = 0f;
            ShowStill();
        }

        private void ShowStill()
        {
            if (!ReferenceEquals(_live, null) && _picture != null && ReferenceEquals(_picture.sprite, _live)) Put(_still);
            _live = null;
        }

        private void Put(Sprite sprite)
        {
            _picture.sprite = sprite;
            CardBorderView.PictureChanged(Ui, sprite);
        }
    }
}
