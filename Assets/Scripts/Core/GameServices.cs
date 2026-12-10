using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Creates the persistent service objects (audio, ads, tweens, scene loader)
    /// and loads the save. Runs automatically before the first scene loads, so any
    /// scene can be played directly from the editor.
    /// </summary>
    public static class GameServices
    {
        public static bool Initialized { get; private set; }
        public static GameObject Root { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Initialized = false;
            Root = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            EnsureInitialized();
        }

        public static void EnsureInitialized()
        {
            if (Initialized) return;
            Initialized = true;

            Input.multiTouchEnabled = false;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Physics.simulationMode = SimulationMode.Script; // gameplay uses custom collision

            SaveManager.Load();

            Root = new GameObject("[GameServices]");
            Object.DontDestroyOnLoad(Root);
            Root.AddComponent<Tweener>();
            Root.AddComponent<SceneLoader>();
            Root.AddComponent<AudioManager>();
            Root.AddComponent<AdManager>();
            Root.AddComponent<AppLifecycle>();

            ApplyPerformanceSettings();
            MissionManager.RefreshIfNeeded();
            StoreManager.Initialize();
        }

        public static void ApplyPerformanceSettings()
        {
            var data = SaveManager.Data;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = data.targetFps <= 30 ? 30 : 60;
            int levels = QualitySettings.names.Length;
            if (levels > 0)
            {
                // quality 0 = low, 1 = high; map onto the project's quality levels
                int level = data.quality <= 0 ? 0 : levels - 1;
                if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
            }
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.antiAliasing = data.quality <= 0 ? 0 : 2;
        }

        public static bool HighQuality => SaveManager.Data.quality > 0;
    }
}
