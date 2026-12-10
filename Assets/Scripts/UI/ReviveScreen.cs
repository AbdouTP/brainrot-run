using System;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>"Encore une chance ?" — optional revive (rewarded ad or coins), with a timeout.</summary>
    public class ReviveScreen : UIScreen
    {
        public Action onAd, onCoins, onDecline;
        private Image _ring;
        private Image _portrait;
        private Text _timer;
        private UIButton _adButton, _coinButton, _decline;
        private Text _adNote;
        private float _time, _total;
        private bool _waiting;

        protected override void Build()
        {
            var content = BuildModal("ENCORE UNE CHANCE ?", new Vector2(900f, 1320f), false, UITheme.Pink);
            var ringBg = UIFactory.Image(content, "RingBg", UIFactory.Sprite(UIPaths.ButtonCircle), new Color(0f, 0f, 0f, 0.12f));
            UIFactory.Place(ringBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(380f, 380f));
            _ring = UIFactory.Image(content, "Ring", UIFactory.Sprite(UIPaths.ButtonCircle), UITheme.Yellow);
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            _ring.fillClockwise = false;
            UIFactory.Place(_ring.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(380f, 380f));
            var inner = UIFactory.Image(content, "Inner", UIFactory.Sprite(UIPaths.ButtonCircle), Color.white);
            UIFactory.Place(inner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(320f, 320f));
            _portrait = UIFactory.Icon(inner.transform, "Portrait", null, new Vector2(280f, 280f));
            UIFactory.Place(_portrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 280f));
            _timer = UIFactory.Label(content, "6", 70, Color.white);
            UIFactory.Place(_timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(150f, -330f), new Vector2(120f, 100f));

            _adButton = UIFactory.Button(content, "Ad", "REVIVRE", UITheme.Green, new Vector2(660f, 160f), () => onAd?.Invoke(), UIFactory.Sprite(UIPaths.Icon("video")), 60);
            UIFactory.Place(_adButton.Rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -440f), new Vector2(660f, 160f));
            _adNote = UIFactory.Label(content, "Regarde une courte publicité (facultatif)", 32, UITheme.Dark, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(_adNote.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -605f), new Vector2(720f, 50f));

            _coinButton = UIFactory.Button(content, "Coins", "REVIVRE · 400", UITheme.Gold, new Vector2(660f, 150f), () => onCoins?.Invoke(), UIFactory.Sprite(UIPaths.IconCoin), 54);
            UIFactory.Place(_coinButton.Rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -670f), new Vector2(660f, 150f));

            _decline = UIFactory.Button(content, "Decline", "NON MERCI", UITheme.DisabledGray, new Vector2(500f, 120f), () => Decline(), null, 46);
            _decline.clickSound = "back";
            UIFactory.Place(_decline.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(500f, 120f));
        }

        public void Show(float seconds, int coinCost, CharacterData character)
        {
            _total = Mathf.Max(1f, seconds);
            _time = _total;
            _waiting = false;
            bool ad = AdManager.Instance != null && AdManager.Instance.IsRewardedAvailable(AdPlacements.Revive);
            _adButton.gameObject.SetActive(ad);
            _adNote.gameObject.SetActive(ad);
            bool coins = coinCost > 0;
            _coinButton.gameObject.SetActive(coins);
            _coinButton.SetLabel("REVIVRE · " + UIFactory.FormatNumber(coinCost));
            _coinButton.SetInteractable(Economy.CanAfford(coinCost));
            _coinButton.Rect.anchoredPosition = new Vector2(0f, ad ? -670f : -460f);
            if (character != null)
            {
                var skin = character.GetSkin(Economy.GetSelectedSkin(character.id));
                _portrait.sprite = skin != null && skin.icon != null ? skin.icon : UIFactory.Sprite(UIPaths.Character(character.id, "classic"));
            }
            Open();
        }

        public void SetWaiting(bool waiting) => _waiting = waiting;

        private void Update()
        {
            if (!IsOpen || _waiting) return;
            _time -= Time.unscaledDeltaTime;
            _ring.fillAmount = Mathf.Clamp01(_time / _total);
            _timer.text = Mathf.CeilToInt(Mathf.Max(0f, _time)).ToString();
            if (_time <= 0f) Decline();
        }

        private void Decline()
        {
            if (!IsOpen) return;
            Close();
            onDecline?.Invoke();
        }

        public override bool HandleBack()
        {
            if (!IsOpen) return false;
            Decline();
            return true;
        }
    }
}
