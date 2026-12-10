using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Displays the coin balance with a counting animation.</summary>
    public class CoinCounter : MonoBehaviour
    {
        public Text label;
        public RectTransform icon;
        private float _shown;
        private int _target;

        private void OnEnable()
        {
            Economy.CoinsChanged += OnCoins;
            SaveManager.DataReset += OnReset;
            _target = Economy.Coins;
            _shown = _target;
            Refresh();
        }

        private void OnDisable()
        {
            Economy.CoinsChanged -= OnCoins;
            SaveManager.DataReset -= OnReset;
        }

        private void OnReset() => OnCoins(Economy.Coins);

        private void OnCoins(int value)
        {
            bool gained = value > _target;
            _target = value;
            if (gained && icon != null) Tweener.Punch(icon, 0.25f, 0.4f);
        }

        private void Update()
        {
            if (Mathf.Abs(_shown - _target) < 0.5f) { if ((int)_shown != _target) { _shown = _target; Refresh(); } return; }
            float speed = Mathf.Max(30f, Mathf.Abs(_target - _shown) * 4f);
            _shown = Mathf.MoveTowards(_shown, _target, speed * Time.unscaledDeltaTime);
            Refresh();
        }

        private void Refresh()
        {
            if (label != null) label.text = UIFactory.FormatNumber(Mathf.RoundToInt(_shown));
        }
    }
}
