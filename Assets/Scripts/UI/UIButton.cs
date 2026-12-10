using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Cartoon button: squash on press, sound + vibration on click.</summary>
    public class UIButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        public Image background;
        public Text label;
        public Image icon;
        public Color baseColor = Color.white;
        public Action onClick;
        public string clickSound = "click";
        public float pressScale = 0.92f;

        private bool _interactable = true;
        private bool _pressed;
        private int _tween;

        public RectTransform Rect => (RectTransform)transform;
        public bool Interactable => _interactable;
        public bool Pressed => _pressed;

        public void SetLabel(string text)
        {
            if (label != null) label.text = text;
        }

        public void SetColor(Color c)
        {
            baseColor = c;
            if (background != null) background.color = _interactable ? c : Desaturate(c);
        }

        public void SetIcon(Sprite s)
        {
            if (icon != null) icon.sprite = s;
        }

        /// <summary>A non-interactable button still reacts (shake) so it never feels "dead".</summary>
        public void SetInteractable(bool value)
        {
            _interactable = value;
            if (background != null) background.color = value ? baseColor : Desaturate(baseColor);
            if (label != null) label.color = value ? Color.white : new Color(1f, 1f, 1f, 0.8f);
        }

        private static Color Desaturate(Color c)
        {
            float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            return new Color(g * 0.8f, g * 0.8f, g * 0.85f, c.a);
        }

        public void OnPointerDown(PointerEventData e)
        {
            _pressed = true;
            if (pressScale >= 0.999f) return;
            Tweener.Kill(_tween);
            Vector3 from = transform.localScale;
            _tween = Tweener.Value(0f, 1f, 0.08f, v =>
            {
                if (this != null) transform.localScale = Vector3.Lerp(from, Vector3.one * pressScale, v);
            }, Ease.OutQuad, null, 0f, this);
        }

        public void OnPointerUp(PointerEventData e)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (_pressed) Release();
        }

        private void Release()
        {
            _pressed = false;
            if (pressScale >= 0.999f) return;
            Tweener.Kill(_tween);
            Vector3 from = transform.localScale;
            _tween = Tweener.Value(0f, 1f, 0.22f, v =>
            {
                if (this != null) transform.localScale = Vector3.LerpUnclamped(from, Vector3.one, v);
            }, Ease.OutBack, null, 0f, this);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!_interactable)
            {
                AudioManager.Play("error");
                Shake();
                return;
            }
            AudioManager.Play(clickSound);
            Haptics.Light();
            try { onClick?.Invoke(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        public void Shake()
        {
            var rt = Rect;
            Vector2 basePos = rt.anchoredPosition;
            Tweener.Value(0f, 1f, 0.3f, v =>
            {
                if (rt != null) rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(v * Mathf.PI * 6f) * 14f * (1f - v), 0f);
            }, Ease.Linear, () => { if (rt != null) rt.anchoredPosition = basePos; }, 0f, this);
        }

        private void OnDisable()
        {
            _pressed = false;
            transform.localScale = Vector3.one;
        }
    }
}
