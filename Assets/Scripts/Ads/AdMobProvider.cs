// Google AdMob provider (Google Mobile Ads Unity plugin v9+).
// Compiled only when BRAINROT_ADMOB is defined: the assembly definition sets it
// automatically when the package "com.google.ads.mobile" is installed through
// OpenUPM / the Package Manager. If you import the .unitypackage instead, add
// BRAINROT_ADMOB yourself (menu BRAINROT RUN > Ads > Enable AdMob define).
#if BRAINROT_ADMOB
using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace BrainrotRun
{
    public class AdMobProvider : IAdProvider
    {
        private AdConfig _cfg;
        private RewardedAd _rewarded;
        private InterstitialAd _interstitial;
        private bool _sdkStarted;
        private bool _initDone;
        private Action _onInitDone;
        private Action<bool> _rewardedCallback;
        private bool _rewardEarned;
        private Action _interstitialCallback;
        private float _rewardedRetry = -1f;
        private float _interstitialRetry = -1f;
        private float _rewardedBackoff = 4f;
        private float _interstitialBackoff = 4f;
        private bool _loadingRewarded;
        private bool _loadingInterstitial;

        public string Name => "AdMob";
        public bool IsRewardedReady => _rewarded != null && _rewarded.CanShowAd();
        public bool IsInterstitialReady => _interstitial != null && _interstitial.CanShowAd();

        public bool PrivacyOptionsRequired =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void Initialize(AdConfig config, Action onDone)
        {
            _cfg = config;
            _onInitDone = onDone;
            MobileAds.RaiseAdEventsOnUnityMainThread = true;

            // 1) User Messaging Platform consent (GDPR / UK / US states).
            var request = new ConsentRequestParameters
            {
                TagForUnderAgeOfConsent = config.tagForUnderAgeOfConsent
            };
            ConsentInformation.Update(request, (FormError updateError) =>
            {
                if (updateError != null)
                {
                    Debug.LogWarning("[BrainrotRun] Consent update failed: " + updateError.Message);
                    StartSdk();
                    return;
                }
                ConsentForm.LoadAndShowConsentFormIfRequired((FormError formError) =>
                {
                    if (formError != null) Debug.LogWarning("[BrainrotRun] Consent form: " + formError.Message);
                    StartSdk();
                });
            });
        }

        private void FinishInit()
        {
            if (_initDone) return;
            _initDone = true;
            _onInitDone?.Invoke();
        }

        private void StartSdk()
        {
            if (_sdkStarted) return;
            if (!ConsentInformation.CanRequestAds())
            {
                // No consent: the game keeps working, ads are simply unavailable.
                FinishInit();
                return;
            }
            _sdkStarted = true;
            MobileAds.SetRequestConfiguration(BuildRequestConfiguration());
            MobileAds.Initialize(status =>
            {
                LoadRewarded();
                LoadInterstitial();
                FinishInit();
            });
        }

        private RequestConfiguration BuildRequestConfiguration()
        {
            var rc = new RequestConfiguration();
            rc.TagForChildDirectedTreatment = _cfg.tagForChildDirectedTreatment
                ? TagForChildDirectedTreatment.True : TagForChildDirectedTreatment.Unspecified;
            rc.TagForUnderAgeOfConsent = _cfg.tagForUnderAgeOfConsent
                ? TagForUnderAgeOfConsent.True : TagForUnderAgeOfConsent.Unspecified;
            switch (_cfg.maxAdContentRating)
            {
                case AdContentRating.PG: rc.MaxAdContentRating = MaxAdContentRating.PG; break;
                case AdContentRating.T: rc.MaxAdContentRating = MaxAdContentRating.T; break;
                case AdContentRating.MA: rc.MaxAdContentRating = MaxAdContentRating.MA; break;
                default: rc.MaxAdContentRating = MaxAdContentRating.G; break;
            }
            if (_cfg.testDeviceIds != null && _cfg.testDeviceIds.Count > 0)
                rc.TestDeviceIds = new List<string>(_cfg.testDeviceIds);
            return rc;
        }

        private AdRequest NewRequest()
        {
            var req = new AdRequest();
            if (_cfg.nonPersonalizedAdsOnly) req.Extras.Add("npa", "1");
            return req;
        }

        // ------------------------------------------------------------- rewarded
        private void LoadRewarded()
        {
            if (!_sdkStarted || _loadingRewarded) return;
            if (_rewarded != null) { _rewarded.Destroy(); _rewarded = null; }
            _loadingRewarded = true;
            RewardedAd.Load(_cfg.RewardedId, NewRequest(), (RewardedAd ad, LoadAdError error) =>
            {
                _loadingRewarded = false;
                if (error != null || ad == null)
                {
                    Debug.Log("[BrainrotRun] Rewarded load failed: " + (error != null ? error.GetMessage() : "null"));
                    _rewardedRetry = _rewardedBackoff;
                    _rewardedBackoff = Mathf.Min(_rewardedBackoff * 2f, 120f);
                    return;
                }
                _rewardedBackoff = 4f;
                _rewarded = ad;
                ad.OnAdFullScreenContentClosed += () => CloseRewarded();
                ad.OnAdFullScreenContentFailed += (AdError e) =>
                {
                    Debug.LogWarning("[BrainrotRun] Rewarded show failed: " + e.GetMessage());
                    _rewardEarned = false;
                    CloseRewarded();
                };
            });
        }

        public void ShowRewarded(Action<bool> onClosed)
        {
            if (!IsRewardedReady) { onClosed?.Invoke(false); return; }
            _rewardedCallback = onClosed;
            _rewardEarned = false;
            _rewarded.Show((Reward reward) => { _rewardEarned = true; });
        }

        private void CloseRewarded()
        {
            var cb = _rewardedCallback;
            _rewardedCallback = null;
            bool earned = _rewardEarned;
            _rewardEarned = false;
            LoadRewarded();
            cb?.Invoke(earned);
        }

        // ------------------------------------------------------------- interstitial
        private void LoadInterstitial()
        {
            if (!_sdkStarted || _loadingInterstitial) return;
            if (_interstitial != null) { _interstitial.Destroy(); _interstitial = null; }
            _loadingInterstitial = true;
            InterstitialAd.Load(_cfg.InterstitialId, NewRequest(), (InterstitialAd ad, LoadAdError error) =>
            {
                _loadingInterstitial = false;
                if (error != null || ad == null)
                {
                    _interstitialRetry = _interstitialBackoff;
                    _interstitialBackoff = Mathf.Min(_interstitialBackoff * 2f, 120f);
                    return;
                }
                _interstitialBackoff = 4f;
                _interstitial = ad;
                ad.OnAdFullScreenContentClosed += () => CloseInterstitial();
                ad.OnAdFullScreenContentFailed += (AdError e) => CloseInterstitial();
            });
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (!IsInterstitialReady) { onClosed?.Invoke(); return; }
            _interstitialCallback = onClosed;
            _interstitial.Show();
        }

        private void CloseInterstitial()
        {
            var cb = _interstitialCallback;
            _interstitialCallback = null;
            LoadInterstitial();
            cb?.Invoke();
        }

        // ------------------------------------------------------------- misc
        public void ShowPrivacyOptions(Action onDone)
        {
            ConsentForm.ShowPrivacyOptionsForm((FormError e) =>
            {
                if (e != null) Debug.LogWarning("[BrainrotRun] Privacy form: " + e.Message);
                onDone?.Invoke();
            });
        }

        public void Tick(float dt)
        {
            if (_rewardedRetry > 0f)
            {
                _rewardedRetry -= dt;
                if (_rewardedRetry <= 0f && Application.internetReachability != NetworkReachability.NotReachable) LoadRewarded();
                else if (_rewardedRetry <= 0f) _rewardedRetry = 5f;
            }
            if (_interstitialRetry > 0f)
            {
                _interstitialRetry -= dt;
                if (_interstitialRetry <= 0f && Application.internetReachability != NetworkReachability.NotReachable) LoadInterstitial();
                else if (_interstitialRetry <= 0f) _interstitialRetry = 5f;
            }
        }
    }
}
#endif
