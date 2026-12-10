using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Rotates around the local Y axis (attachments, menu props).</summary>
    public class SpinY : MonoBehaviour
    {
        public float speed = 90f;
        public bool unscaled;

        private void Update()
        {
            transform.Rotate(0f, speed * (unscaled ? Time.unscaledDeltaTime : Time.deltaTime), 0f, Space.Self);
        }
    }
}
