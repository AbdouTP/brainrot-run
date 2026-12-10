using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BrainrotRun.Editor
{
    /// <summary>
    /// One-click Android builds (APK for testing, AAB for Google Play).
    /// Batch mode:
    ///   Unity -batchmode -quit -projectPath . -executeMethod BrainrotRun.Editor.BuildScript.BuildApk
    ///   Unity -batchmode -quit -projectPath . -executeMethod BrainrotRun.Editor.BuildScript.BuildAab
    /// Optional signing through environment variables:
    ///   BRAINROT_KEYSTORE, BRAINROT_KEYSTORE_PASS, BRAINROT_KEY_ALIAS, BRAINROT_KEY_PASS
    /// </summary>
    public static class BuildScript
    {
        public const string OutputFolder = "Builds/Android";

        [MenuItem("BRAINROT RUN/Build/Android APK (test)", priority = 20)]
        public static void BuildApk() => Build(false);

        [MenuItem("BRAINROT RUN/Build/Android App Bundle AAB (Google Play)", priority = 21)]
        public static void BuildAab() => Build(true);

        /// <summary>
        /// Used by the GitHub Actions workflow (.github/workflows/build-android.yml, GameCI).
        /// Output file from the command-line argument -brainrotOutput (relative to the project).
        /// </summary>
        public static void BuildApkCI() => Build(false, GetArg("-brainrotOutput"));

        /// <summary>AAB variant for the workflow (needs the keystore environment variables).</summary>
        public static void BuildAabCI() => Build(true, GetArg("-brainrotOutput"));

        private static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        [MenuItem("BRAINROT RUN/Build/Open Build Folder", priority = 40)]
        public static void OpenFolder()
        {
            Directory.CreateDirectory(OutputFolder);
            EditorUtility.RevealInFinder(Path.GetFullPath(OutputFolder));
        }

        private static void Build(bool appBundle, string outputFile = null)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Fail("Le module Android n'est pas installé. Unity Hub > Installs > (ta version) > Add modules > Android Build Support (+ OpenJDK + Android SDK & NDK).");
                return;
            }
            BrainrotProjectSetup.Run(false);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            ApplySigningFromEnvironment();
#if !BRAINROT_ADMOB
            if (appBundle)
                Debug.LogWarning("[BRAINROT RUN] AAB construit SANS le SDK AdMob : aucune vraie publicité. " +
                                 "Les récompenses \"vidéo\" utilisent l'écran PUBLICITÉ SIMULÉE (si AdConfig > Use Simulated Ads When No Sdk est coché). " +
                                 "Installe AdMob (BUILD_ANDROID.md) ou décoche cette option avant de publier.");
#endif
            EditorUserBuildSettings.buildAppBundle = appBundle;
            string file = string.IsNullOrEmpty(outputFile)
                ? Path.Combine(OutputFolder, "BrainrotRun_" + PlayerSettings.bundleVersion + (appBundle ? ".aab" : ".apk"))
                : outputFile;
            string dir = Path.GetDirectoryName(Path.GetFullPath(file));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) scenes = BrainrotProjectSetup.Scenes.Where(File.Exists).ToArray();
            if (scenes.Length == 0)
            {
                Fail("Aucune scène dans les Build Settings.");
                return;
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = file,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                string msg = "Build réussi : " + Path.GetFullPath(file) + " (" + (new FileInfo(file).Length / (1024f * 1024f)).ToString("0.0") + " Mo, " + summary.totalTime.TotalSeconds.ToString("0") + " s)";
                Debug.Log("[BRAINROT RUN] " + msg);
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("BRAINROT RUN", msg, "OK");
                    EditorUtility.RevealInFinder(Path.GetFullPath(file));
                }
            }
            else
            {
                Fail("Build échoué : " + summary.result + " (" + summary.totalErrors + " erreur(s)). Voir la Console.");
            }
        }

        private static void ApplySigningFromEnvironment()
        {
            string ks = Environment.GetEnvironmentVariable("BRAINROT_KEYSTORE");
            if (string.IsNullOrEmpty(ks) || !File.Exists(ks)) return;
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("BRAINROT_KEYSTORE_PASS") ?? "";
            PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("BRAINROT_KEY_ALIAS") ?? "";
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("BRAINROT_KEY_PASS") ?? "";
        }

        private static void Fail(string message)
        {
            Debug.LogError("[BRAINROT RUN] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else EditorUtility.DisplayDialog("BRAINROT RUN", message, "OK");
        }
    }
}
