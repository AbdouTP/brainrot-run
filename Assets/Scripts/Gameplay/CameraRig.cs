using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Third-person camera behind the runner, with shake and turbo FOV.</summary>
    public class CameraRig : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 3.5f, -6.4f);
        public float lookAhead = 7f;
        public float lookHeight = 1.3f;
        public float followX = 0.65f;
        public float baseFov = 64f;
        public float turboFov = 74f;

        private Camera _cam;
        private float _x, _y;
        private float _shake;
        private float _fovTarget;
        private float _introBlend = 1f;

        public Camera Camera => _cam;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _fovTarget = baseFov;
        }

        public void Snap()
        {
            if (target == null) return;
            _x = target.position.x * followX;
            _y = target.position.y;
            LateUpdate();
        }

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);
        public void SetTurbo(bool on) => _fovTarget = on ? turboFov : baseFov;

        /// <summary>1 = intro framing (closer, from the front side), 0 = gameplay.</summary>
        public void SetIntroBlend(float t) => _introBlend = Mathf.Clamp01(t);

        private void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            Vector3 p = target.position;
            _x = Mathf.Lerp(_x, p.x * followX, 1f - Mathf.Exp(-10f * dt));
            _y = Mathf.Lerp(_y, p.y * 0.4f, 1f - Mathf.Exp(-6f * dt));
            Vector3 pos = new Vector3(_x, offset.y + _y, p.z + offset.z);
            Vector3 look = new Vector3(_x, lookHeight + _y * 0.5f, p.z + lookAhead);

            if (_introBlend > 0f)
            {
                Vector3 introPos = new Vector3(p.x + 2.2f, 1.6f, p.z + 4.8f);
                Vector3 introLook = new Vector3(p.x, 1.0f, p.z);
                float e = Tweener.Evaluate(Ease.InOutQuad, _introBlend);
                pos = Vector3.Lerp(pos, introPos, e);
                look = Vector3.Lerp(look, introLook, e);
            }

            if (_shake > 0f)
            {
                pos += Random.insideUnitSphere * _shake * 0.35f;
                _shake = Mathf.MoveTowards(_shake, 0f, dt * 2.5f);
            }
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, _fovTarget, 1f - Mathf.Exp(-4f * dt));
        }
    }
}
