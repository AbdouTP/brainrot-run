using System;
using UnityEngine;

namespace BrainrotRun
{
    /// <summary>
    /// Ads facade, independent from gameplay. Rules enforced here:
    /// - never during a run (RunActive), never blocking progression,
    /// - rewarded ads are always optional,
    /// - interstitials only between runs with a frequency cap,
    /// - the game works offline / without consent / without the SDK.
    /// </summary>
    public class AdManager : MonoBehaviour
    {
        public static AdManager Instance { get; private set; }

        private IAdProvider _provider;
        private AdConfig _cfg;
        private bool _initStarted;
        private float _lastInterstitialTime = -9999f;
        private int _sessionRuns;
        private bool _showing;

        public bool Initialized { get; private set; }
        public static bool RunActive { get; private set; }
        public string ProviderName => _provider != null ? _provider.Name : "None";
        public bool IsShowing => _showing;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            _cfg = GameDatabase.Instance != null ? GameDatabase.Instance.ads : null;
            if (_cfg == null) _cfg = ScriptableObject.CreateInstance<AdConfig>();
#if BRAINROT_ADMOB && UNITY_ANDROID && !UNITY_EDITOR
            _provider = new AdMobProvider();
#else
            _provider = _cfg.useSimulatedAdsWhenNoSdk ? new MockAdProvider() : null;
#endif
        }

        /// <summary>Initializes consent + SDK. onDone is always called (timeout protected).</summary>
        public void Initialize(Action onDone)
        {
            if (Initialized || _provider == null) { Initialized = true; onDone?.Invoke(); return; }
            bool called = false;
            Action finish = () =>
            {
                if (called) return;
                called = true;
                Initialized = true;
                onDone?.Invoke();
            };
            if (!_initStarted)
            {
                _initStarted = true;
                try { _provider.Initialize(_cfg, finish); }
                catch (Exception e) { Debug.LogWarning("[BrainrotRun] Ads init error: " + e.Message); finish(); }
            }
            // never block the boot on the network
            Tweener.Delay(_cfg.initializationTimeout, finish, this);
        }

        private void Update()
        {
            if (_provider != null) _provider.Tick(Time.unscaledDeltaTime);
        }

        // ------------------------------------------------------------ run state
        public static void SetRunActive(bool active) => RunActive = active;

        public void NotifyRunFinished()
        {
            RunActive = false;
            _sessionRuns++;
            SaveManager.Data.runsSinceInterstitial++;
            SaveManager.Save();
        }

        public static bool HasInternet => Application.internetReachability != NetworkReachability.NotReachable;

        // ------------------------------------------------------------ rewarded
        public bool IsRewardedAvailable(string placement)
        {
            return _provider != null && !RunActive && !_showing && _cfg.IsPlacementEnabled(placement) && _provider.IsRewardedReady;
        }

        /// <summary>Why a rewarded ad is not available (shown in the UI).</summary>
        public string UnavailableReason(string placement)
        {
            if (_provider == null || !_cfg.IsPlacementEnabled(placement)) return "Publicités désactivées";
            if (!HasInternet && _provider.Name != "Simulated") return "Pas de connexion internet";
            return "Publicité indisponible";
        }

        public void ShowRewarded(string placement, Action onRewarded, Action onNotRewarded = null)
        {
            if (!IsRewardedAvailable(placement))
            {
                onNotRewarded?.Invoke();
                return;
            }
            _showing = true;
            AudioListener.pause = true;
            _provider.ShowRewarded(earned =>
            {
                _showing = false;
                AudioListener.pause = false;
                if (earned) onRewarded?.Invoke();
                else onNotRewarded?.Invoke();
            });
        }

        // ------------------------------------------------------------ interstitial
        public bool IsInterstitialDue()
        {
            if (_provider == null || !_cfg.interstitialsEnabled || RunActive || _showing) return false;
            if (SaveManager.Data.removeAds) return false;
            if (_sessionRuns <= _cfg.interstitialFreeRunsPerSession) return false;
            if (SaveManager.Data.runsSinceInterstitial < _cfg.interstitialEveryNRuns) return false;
            if (Time.realtimeSinceStartup - _lastInterstitialTime < _cfg.interstitialMinIntervalSeconds) return false;
            return _provider.IsInterstitialReady;
        }

        /// <summary>Shows an interstitial between two runs if the frequency cap allows it.</summary>
        public void ShowInterstitialIfDue(Action onDone)
        {
            if (!IsInterstitialDue()) { onDone?.Invoke(); return; }
            _showing = true;
            _lastInterstitialTime = Time.realtimeSinceStartup;
            SaveManager.Data.runsSinceInterstitial = 0;
            SaveManager.Save();
            AudioListener.pause = true;
            _provider.ShowInterstitial(() =>
            {
                _showing = false;
                AudioListener.pause = false;
                onDone?.Invoke();
            });
        }

        // ------------------------------------------------------------ privacy
        public bool PrivacyOptionsRequired => _provider != null && _provider.PrivacyOptionsRequired;

        public void ShowPrivacyOptions(Action onDone)
        {
            if (_provider == null) { onDone?.Invoke(); return; }
            _provider.ShowPrivacyOptions(onDone);
        }
    }
}
