using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    public enum AdContentRating { G = 0, PG = 1, T = 2, MA = 3 }

    /// <summary>
    /// Advertising configuration (Assets/Resources/Data/AdConfig.asset).
    /// Defaults are Google's OFFICIAL TEST ids: replace them with your own ids from
    /// the AdMob console only when you publish, and set testMode = false.
    /// The App ID must ALSO be entered in Assets > Google Mobile Ads > Settings.
    /// </summary>
    [CreateAssetMenu(fileName = "AdConfig", menuName = "BRAINROT RUN/Ad Config")]
    public class AdConfig : ScriptableObject
    {
        public const string TestAppIdAndroid = "ca-app-pub-3940256099942544~3347511713";
        public const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917";
        public const string TestInterstitialAndroid = "ca-app-pub-3940256099942544/1033173712";

        [Header("AdMob identifiers (Android)")]
        public string androidAppId = TestAppIdAndroid;
        public string androidRewardedId = TestRewardedAndroid;
        public string androidInterstitialId = TestInterstitialAndroid;

        [Header("Test mode")]
        [Tooltip("When true the official Google test ad units are always used.")]
        public bool testMode = true;
        public List<string> testDeviceIds = new List<string>();

        [Header("Families policy / protection of minors")]
        [Tooltip("Tags every request as child-directed (COPPA / Google Play Families).")]
        public bool tagForChildDirectedTreatment = true;
        [Tooltip("Tags requests for users under the age of consent (GDPR).")]
        public bool tagForUnderAgeOfConsent = true;
        public AdContentRating maxAdContentRating = AdContentRating.G;
        [Tooltip("Requests non-personalized ads only.")]
        public bool nonPersonalizedAdsOnly = true;

        [Header("Interstitials (between runs only, never during a run)")]
        public bool interstitialsEnabled = true;
        public int interstitialEveryNRuns = 3;
        public float interstitialMinIntervalSeconds = 90f;
        [Tooltip("No interstitial during the first N runs of a session.")]
        public int interstitialFreeRunsPerSession = 2;

        [Header("Rewarded placements (always optional)")]
        public bool rewardedDoubleCoins = true;
        public bool rewardedRevive = true;
        public bool rewardedDailyExtra = true;
        public bool rewardedFreeCoins = true;

        [Header("Without the AdMob SDK")]
        [Tooltip("Shows clearly labelled simulated ads when the SDK is not installed (editor / dev).")]
        public bool useSimulatedAdsWhenNoSdk = true;
        public float simulatedAdDuration = 3f;

        [Header("Networking")]
        public float initializationTimeout = 6f;

        public string RewardedId =>
            testMode || string.IsNullOrEmpty(androidRewardedId) ? TestRewardedAndroid : androidRewardedId;

        public string InterstitialId =>
            testMode || string.IsNullOrEmpty(androidInterstitialId) ? TestInterstitialAndroid : androidInterstitialId;

        public bool IsPlacementEnabled(string placement)
        {
            switch (placement)
            {
                case AdPlacements.DoubleCoins: return rewardedDoubleCoins;
                case AdPlacements.Revive: return rewardedRevive;
                case AdPlacements.DailyExtra: return rewardedDailyExtra;
                case AdPlacements.FreeCoins: return rewardedFreeCoins;
                default: return true;
            }
        }
    }

    public static class AdPlacements
    {
        public const string DoubleCoins = "double_coins";
        public const string Revive = "revive";
        public const string DailyExtra = "daily_extra";
        public const string FreeCoins = "free_coins";
        public const string BetweenRuns = "between_runs";
    }
}
