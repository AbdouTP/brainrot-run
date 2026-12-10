using UnityEngine;

namespace BrainrotRun
{
    public class UISpin : MonoBehaviour
    {
        public float speed = 90f;

        private void Update()
        {
            transform.Rotate(0f, 0f, speed * Time.unscaledDeltaTime);
        }
    }
}
