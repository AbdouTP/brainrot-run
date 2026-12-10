using System;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>In-run HUD: score, distance, coins, multiplier, power-up timers, countdown, hints.</summary>
    public class GameplayHUD : MonoBehaviour
    {
        private class Slot
        {
            public RectTransform root;
            public UIBar bar;
            public bool visible;
        }

        private Text _score, _distance, _coins, _multiplier, _countdown, _hint, _powerName;
        private RectTransform _coinIcon, _hintPill, _countdownRt, _powerNameRt;
        private Image _hintBg;
        private CanvasGroup _group;
        private readonly Slot[] _slots = new Slot[4];
        private int _lastScore = -1, _lastCoins = -1, _lastDistance = -1;
        private float _lastMult = -1f;
        private int _hintTween;

        public static GameplayHUD Create(RectTransform safe, Action onPause)
        {
            var root = UIFactory.Rect("HUD", safe);
            UIFactory.Stretch(root);
            var hud = root.gameObject.AddComponent<GameplayHUD>();
            hud._group = root.gameObject.AddComponent<CanvasGroup>();
            hud.Build(onPause);
            return hud;
        }

        private void Build(Action onPause)
        {
            var pause = UIFactory.IconButton(transform, "Pause", UIFactory.Sprite(UIPaths.Icon("pause")), UITheme.Purple, 130f, onPause);
            UIFactory.Place(pause.Rect, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(100f, -95f), new Vector2(130f, 130f));

            _score = UIFactory.Label(transform, "0", 92, Color.white);
            UIFactory.Place(_score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(560f, 110f));
            _distance = UIFactory.Label(transform, "0 m", 46, UITheme.Yellow);
            UIFactory.Place(_distance.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(400f, 60f));

            var pill = UIFactory.Panel(transform, "Coins", new Color(UITheme.Dark.r, UITheme.Dark.g, UITheme.Dark.b, 0.8f), UIPaths.Pill, 1f);
            UIFactory.Place(pill.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-30f, -95f), new Vector2(300f, 100f));
            var icon = UIFactory.Icon(pill.transform, "Coin", UIFactory.Sprite(UIPaths.IconCoin), new Vector2(110f, 110f));
            UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, 0f), new Vector2(110f, 110f));
            _coinIcon = icon.rectTransform;
            _coins = UIFactory.Label(pill.transform, "0", 58, UITheme.Yellow, TextAnchor.MiddleRight);
            UIFactory.Stretch(_coins.rectTransform, 80f, 6f, 28f, 4f);

            var multBadge = UIFactory.Panel(transform, "Multiplier", UITheme.Pink, UIPaths.Pill, 1.3f);
            UIFactory.Place(multBadge.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-30f, -195f), new Vector2(170f, 74f));
            _multiplier = UIFactory.Label(multBadge.transform, "x1", 44, Color.white);
            UIFactory.Stretch(_multiplier.rectTransform, 8f, 4f, 8f, 2f);

            for (int i = 0; i < 4; i++)
            {
                var slotRoot = UIFactory.Rect("PowerUp" + i, transform);
                UIFactory.Place(slotRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -210f - i * 130f), new Vector2(250f, 120f));
                var data = GameDatabase.Instance != null ? GameDatabase.Instance.GetPowerUp((PowerUpType)i) : null;
                var ic = UIFactory.Icon(slotRoot, "Icon", UIFactory.Sprite(UIPaths.PowerUp((PowerUpType)i)), new Vector2(110f, 110f));
                UIFactory.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(110f, 110f));
                var bar = UIFactory.Bar(slotRoot, "Bar", new Color(0f, 0f, 0f, 0.45f), data != null ? data.color : UITheme.Yellow, new Vector2(130f, 34f));
                UIFactory.Place(bar.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(112f, 0f), new Vector2(130f, 34f));
                _slots[i] = new Slot { root = slotRoot, bar = bar };
                slotRoot.gameObject.SetActive(false);
            }

            _countdown = UIFactory.Label(transform, "", 260, Color.white);
            _countdownRt = _countdown.rectTransform;
            UIFactory.Place(_countdownRt, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 320f));
            _countdown.gameObject.SetActive(false);

            _powerName = UIFactory.Label(transform, "", 90, Color.white);
            _powerNameRt = _powerName.rectTransform;
            UIFactory.Place(_powerNameRt, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 140f));
            _powerName.gameObject.SetActive(false);

            _hintBg = UIFactory.Panel(transform, "Hint", new Color(UITheme.Dark.r, UITheme.Dark.g, UITheme.Dark.b, 0.82f), UIPaths.Pill, 1f);
            _hintPill = _hintBg.rectTransform;
            UIFactory.Place(_hintPill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(940f, 130f));
            _hint = UIFactory.Label(_hintPill, "", 46, Color.white);
            UIFactory.Stretch(_hint.rectTransform, 36f, 10f, 36f, 6f);
            _hintPill.gameObject.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            if (_group == null) return;
            _group.alpha = visible ? 1f : 0f;
            _group.blocksRaycasts = visible;
        }

        public void UpdateRun(int score, int coins, int distance, PowerUpController pu, float multiplier)
        {
            if (score != _lastScore) { _lastScore = score; _score.text = UIFactory.FormatNumber(score); }
            if (coins != _lastCoins) { _lastCoins = coins; _coins.text = UIFactory.FormatNumber(coins); }
            if (distance != _lastDistance) { _lastDistance = distance; _distance.text = UIFactory.FormatNumber(distance) + " m"; }
            if (Mathf.Abs(multiplier - _lastMult) > 0.001f)
            {
                _lastMult = multiplier;
                _multiplier.text = "x" + multiplier.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            }
            // active power-ups stack from the top
            int row = 0;
            for (int i = 0; i < 4; i++)
            {
                var s = _slots[i];
                bool active = pu.IsActive((PowerUpType)i);
                if (active != s.visible)
                {
                    s.visible = active;
                    s.root.gameObject.SetActive(active);
                    if (active) Tweener.Scale(s.root, Vector3.one * 0.3f, Vector3.one, 0.3f, Ease.OutBack);
                }
                if (!active) continue;
                s.root.anchoredPosition = new Vector2(28f, -210f - row * 130f);
                s.bar.SetValue(pu.Remaining01((PowerUpType)i), false);
                row++;
            }
        }

        public void ShowCountdown(string text)
        {
            _countdown.gameObject.SetActive(true);
            _countdown.text = text;
            Tweener.KillOwner(_countdownRt);
            Tweener.Scale(_countdownRt, Vector3.one * 2f, Vector3.one, 0.35f, Ease.OutBack);
            Tweener.Delay(0.75f, () => { if (_countdown != null && _countdown.text == text) _countdown.gameObject.SetActive(false); }, _countdownRt);
        }

        public void ShowPowerUpName(string text, Color color)
        {
            _powerName.gameObject.SetActive(true);
            _powerName.text = text;
            _powerName.color = Color.Lerp(color, Color.white, 0.25f);
            Tweener.KillOwner(_powerNameRt);
            Tweener.Scale(_powerNameRt, Vector3.one * 0.3f, Vector3.one, 0.35f, Ease.OutBack);
            Tweener.Delay(1.1f, () => { if (_powerName != null) _powerName.gameObject.SetActive(false); }, _powerNameRt);
        }

        public void ShowHint(string text, float duration)
        {
            Tweener.Kill(_hintTween);
            if (string.IsNullOrEmpty(text) || duration <= 0f)
            {
                _hintPill.gameObject.SetActive(false);
                return;
            }
            _hint.text = text;
            _hintPill.gameObject.SetActive(true);
            Tweener.Scale(_hintPill, Vector3.one * 0.6f, Vector3.one, 0.3f, Ease.OutBack);
            _hintTween = Tweener.Delay(duration, () => { if (_hintPill != null) _hintPill.gameObject.SetActive(false); }, _hintPill);
        }

        public void PunchCoins()
        {
            if (_coinIcon != null) Tweener.Punch(_coinIcon, 0.22f, 0.25f);
        }
    }
}
