using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Rounded progress bar (fill is a stretched child).</summary>
    public class UIBar : MonoBehaviour
    {
        public RectTransform fill;
        public Image fillImage;
        public float Value { get; private set; }
        private int _tween;

        public void SetValue(float v, bool animate = true)
        {
            v = Mathf.Clamp01(v);
            Tweener.Kill(_tween);
            if (!animate)
            {
                Value = v;
                Apply(v);
                return;
            }
            float from = Value;
            Value = v;
            _tween = Tweener.Value(from, v, 0.45f, Apply, Ease.OutCubic, null, 0f, this);
        }

        private void Apply(float v)
        {
            if (fill == null) return;
            fill.anchorMax = new Vector2(Mathf.Max(0.0001f, v), 1f);
            if (fillImage != null) fillImage.enabled = v > 0.01f;
        }
    }
}
