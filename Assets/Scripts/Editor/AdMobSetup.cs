using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BrainrotRun.Editor
{
    /// <summary>
    /// The game compiles without the Google Mobile Ads SDK. Without it, rewarded ads use a clearly labelled
    /// simulated overlay (no real advertising) when AdConfig.useSimulatedAdsWhenNoSdk is true, otherwise the ad buttons are hidden.
    /// When the SDK is installed with the .unitypackage (not through the Package Manager),
    /// use this menu to add the BRAINROT_ADMOB define. Installing it with the Package Manager
    /// (com.google.ads.mobile) enables the define automatically.
    /// </summary>
    public static class AdMobSetup
    {
        private const string Define = "BRAINROT_ADMOB";

        [MenuItem("BRAINROT RUN/Ads/Enable AdMob (SDK installed)", priority = 60)]
        private static void Enable()
        {
            if (System.Type.GetType("GoogleMobileAds.Api.MobileAds, GoogleMobileAds") == null &&
                !System.AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name.StartsWith("GoogleMobileAds")))
            {
                EditorUtility.DisplayDialog("BRAINROT RUN", "Le SDK Google Mobile Ads n'est pas détecté.\nInstalle-le d'abord (voir BUILD_ANDROID.md).", "OK");
                return;
            }
            SetDefine(true);
            EditorUtility.DisplayDialog("BRAINROT RUN",
                "AdMob activé.\n\nPense à renseigner l'App ID dans Assets > Google Mobile Ads > Settings " +
                "(identifiant de test par défaut : " + AdConfig.TestAppIdAndroid + ").", "OK");
        }

        [MenuItem("BRAINROT RUN/Ads/Disable AdMob", priority = 61)]
        private static void Disable() => SetDefine(false);

        private static void SetDefine(bool on)
        {
            var target = NamedBuildTarget.Android;
            var defines = PlayerSettings.GetScriptingDefineSymbols(target).Split(';').Where(d => !string.IsNullOrWhiteSpace(d)).ToList();
            defines.Remove(Define);
            if (on) defines.Add(Define);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", defines));
            Debug.Log("[BRAINROT RUN] " + Define + (on ? " enabled" : " disabled") + " for Android.");
        }
    }
}
