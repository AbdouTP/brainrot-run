using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Saves on pause/quit and forwards lifecycle events.</summary>
    public class AppLifecycle : MonoBehaviour
    {
        public static event System.Action<bool> ApplicationPaused;

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveManager.Save();
            ApplicationPaused?.Invoke(paused);
        }

        private void OnApplicationFocus(bool focus)
        {
#if !UNITY_EDITOR
            if (!focus) ApplicationPaused?.Invoke(true);
#endif
        }

        private void OnApplicationQuit()
        {
            SaveManager.Save();
        }
    }
}
