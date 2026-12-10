using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
#if BRAINROT_URP
using UnityEngine.Rendering.Universal;
#endif

namespace BrainrotRun.Editor
{
    /// <summary>
    /// One-time automatic project configuration (runs when the project is opened for the first time):
    /// Android player settings, icons, build scenes, URP asset, quality levels.
    /// Can be re-run from the menu BRAINROT RUN > Configure Project.
    /// </summary>
    [InitializeOnLoad]
    public static class BrainrotProjectSetup
    {
        public const string MarkerPath = "ProjectSettings/BrainrotRunSetup.txt";
        public const string SetupVersion = "1";
        public const string PackageName = "com.abdoutp.brainrotrun";
        public const string UrpFolder = "Assets/Settings/URP";
        public const string UrpAssetPath = UrpFolder + "/BrainrotURP.asset";
        public const string UrpRendererPath = UrpFolder + "/BrainrotURP_Renderer.asset";

        public static readonly string[] Scenes =
        {
            "Assets/Scenes/BootScene.unity",
            "Assets/Scenes/MainMenuScene.unity",
            "Assets/Scenes/GameplayScene.unity",
            "Assets/Scenes/CharacterSelectionScene.unity",
            "Assets/Scenes/ShopScene.unity",
        };

        private const string IconPath = "Assets/UI/AppIcon/app_icon_1024.png";

        static BrainrotProjectSetup()
        {
            if (Application.isBatchMode) return; // BuildScript runs the setup itself in batch mode
            if (File.Exists(MarkerPath) && File.ReadAllText(MarkerPath).Trim() == SetupVersion) return;
            // First opening: wait until the initial import is finished (icon and data available),
            // then configure the project once and show a confirmation.
            double start = EditorApplication.timeSinceStartup;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                bool ready = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath) != null &&
                             AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Resources/Data/GameDatabase.asset") != null;
                if (!ready && EditorApplication.timeSinceStartup - start < 600.0) return;
                EditorApplication.update -= tick;
                if (File.Exists(MarkerPath) && File.ReadAllText(MarkerPath).Trim() == SetupVersion) return;
                Run(true);
            };
            EditorApplication.update += tick;
        }

        [MenuItem("BRAINROT RUN/Configure Project", priority = 0)]
        public static void RunFromMenu() => Run(true);

        public static void Run(bool interactive)
        {
            try
            {
                ConfigurePlayer();
                ConfigureIcons();
                ConfigureScenes();
                ConfigureQuality();
                ConfigureRenderPipeline();
                AssetDatabase.SaveAssets();
                File.WriteAllText(MarkerPath, SetupVersion);
                Debug.Log("[BRAINROT RUN] Project configured: Android portrait, IL2CPP ARM64, " + PackageName +
                          ", 5 scenes, render pipeline: " + (GraphicsSettings.defaultRenderPipeline != null ? GraphicsSettings.defaultRenderPipeline.name : "Built-in"));
                if (interactive)
                    EditorUtility.DisplayDialog("BRAINROT RUN", "Projet configuré.\n\nOuvre Assets/Scenes/BootScene.unity puis appuie sur Play.", "OK");
                ProjectValidator.Validate(false);
            }
            catch (Exception e)
            {
                Debug.LogError("[BRAINROT RUN] Configuration error: " + e);
                if (interactive) EditorUtility.DisplayDialog("BRAINROT RUN", "Erreur de configuration :\n" + e.Message, "OK");
            }
        }

        // ------------------------------------------------------------------ player
        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "AbdouTP";
            PlayerSettings.productName = "BRAINROT RUN";
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1" || PlayerSettings.bundleVersion == "1.0")
                PlayerSettings.bundleVersion = "1.0.0";
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, PackageName);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
            PlayerSettings.SetApiCompatibilityLevel(android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.48f, 0.25f, 0.84f);
        }

        private static void ConfigureIcons()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null)
            {
                Debug.LogWarning("[BRAINROT RUN] App icon not found at Assets/UI/AppIcon/app_icon_1024.png");
                return;
            }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
            // Android legacy + round icons use the same artwork (sizes are generated by Unity)
            var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Android, IconKind.Application);
            if (sizes != null && sizes.Length > 0)
                PlayerSettings.SetIcons(NamedBuildTarget.Android, Enumerable.Repeat(icon, sizes.Length).ToArray(), IconKind.Application);
        }

        private static void ConfigureScenes()
        {
            EditorBuildSettings.scenes = Scenes
                .Where(File.Exists)
                .Select(p => new EditorBuildSettingsScene(p, true))
                .ToArray();
        }

        private static void ConfigureQuality()
        {
            QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
            QualitySettings.vSyncCount = 0;
        }

        // ------------------------------------------------------------------ URP
        private static void ConfigureRenderPipeline()
        {
#if BRAINROT_URP
            try
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
                if (asset == null)
                {
                    Directory.CreateDirectory(UrpFolder);
                    var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, UrpRendererPath);
                    asset = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(asset, UrpAssetPath);
                }
                asset.supportsHDR = false;
                asset.msaaSampleCount = 1;
                asset.renderScale = 1f;
                asset.shadowDistance = 0f;
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();

                GraphicsSettings.defaultRenderPipeline = asset;
                int current = QualitySettings.GetQualityLevel();
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = asset;
                }
                QualitySettings.SetQualityLevel(current, false);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BRAINROT RUN] URP could not be configured automatically, the Built-in pipeline is used (the game works with both). " + e.Message);
                UseBuiltIn();
            }
#else
            Debug.Log("[BRAINROT RUN] URP package not installed: using the Built-in render pipeline (fully supported by the game's shaders).");
#endif
        }

        [MenuItem("BRAINROT RUN/Rendering/Use URP")]
        private static void MenuUseUrp()
        {
            ConfigureRenderPipeline();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("BRAINROT RUN/Rendering/Use Built-in pipeline")]
        public static void UseBuiltIn()
        {
            GraphicsSettings.defaultRenderPipeline = null;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = null;
            }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
            Debug.Log("[BRAINROT RUN] Built-in render pipeline active.");
        }
    }
}
