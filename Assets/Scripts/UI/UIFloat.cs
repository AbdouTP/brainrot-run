using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Gentle floating + wobble (logo, badges).</summary>
    public class UIFloat : MonoBehaviour
    {
        public float amplitude = 14f;
        public float speed = 1.6f;
        public float rotation = 2.5f;
        private Vector2 _base;
        private float _phase;
        private RectTransform _rt;

        private void Start()
        {
            _rt = transform as RectTransform;
            if (_rt != null) _base = _rt.anchoredPosition;
            _phase = Random.value * 6f;
        }

        private void Update()
        {
            if (_rt == null) return;
            float t = Time.unscaledTime * speed + _phase;
            _rt.anchoredPosition = _base + new Vector2(0f, Mathf.Sin(t) * amplitude);
            _rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f) * rotation);
        }
    }
}
