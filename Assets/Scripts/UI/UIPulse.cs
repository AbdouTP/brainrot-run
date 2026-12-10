using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Breathing scale, used on the PLAY button and on notifications.</summary>
    public class UIPulse : MonoBehaviour
    {
        public float amount = 0.05f;
        public float speed = 3f;
        private float _phase;
        private UIButton _button;

        private void OnEnable()
        {
            _phase = Random.value * 3f;
            _button = GetComponent<UIButton>();
        }

        private void OnDisable()
        {
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (_button != null && _button.Pressed) return; // the button's press animation wins
            float s = 1f + Mathf.Sin(Time.unscaledTime * speed + _phase) * amount;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
