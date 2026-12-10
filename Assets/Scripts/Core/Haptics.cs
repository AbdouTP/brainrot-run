using UnityEngine;

namespace BrainrotRun
{
    /// <summary>Short vibrations (Android), respecting the "Vibrations" setting.</summary>
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static bool _resolved;
#endif

        public static void Light() => Vibrate(15);
        public static void Medium() => Vibrate(35);
        public static void Heavy() => Vibrate(90);

        public static void Vibrate(long milliseconds)
        {
            if (!SaveManager.Data.vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (!_resolved)
                {
                    _resolved = true;
                    using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    {
                        var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    }
                }
                if (_vibrator != null) _vibrator.Call("vibrate", milliseconds);
                else if (milliseconds >= 60) Handheld.Vibrate();
            }
            catch (System.Exception)
            {
                if (milliseconds >= 60) Handheld.Vibrate();
            }
#endif
        }
    }
}
