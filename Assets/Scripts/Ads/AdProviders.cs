using System;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Ad network abstraction. Gameplay never talks to a provider directly.</summary>
    public interface IAdProvider
    {
        string Name { get; }
        void Initialize(AdConfig config, Action onDone);
        bool IsRewardedReady { get; }
        bool IsInterstitialReady { get; }
        /// <summary>onClosed(true) only if the user earned the reward.</summary>
        void ShowRewarded(Action<bool> onClosed);
        void ShowInterstitial(Action onClosed);
        bool PrivacyOptionsRequired { get; }
        void ShowPrivacyOptions(Action onDone);
        void Tick(float unscaledDeltaTime);
    }

    /// <summary>
    /// Simulated ads used in the editor and in builds without the AdMob SDK.
    /// The overlay is clearly labelled as a simulation and contains no real advertising.
    /// </summary>
    public class MockAdProvider : IAdProvider
    {
        private AdConfig _config;
        private GameObject _overlay;
        private float _loadTimer;

        public string Name => "Simulated";
        public bool IsRewardedReady => _overlay == null && _loadTimer <= 0f;
        public bool IsInterstitialReady => IsRewardedReady;
        public bool PrivacyOptionsRequired => false;

        public void Initialize(AdConfig config, Action onDone)
        {
            _config = config;
            _loadTimer = 0.5f;
            onDone?.Invoke();
        }

        public void Tick(float dt)
        {
            if (_loadTimer > 0f) _loadTimer -= dt;
        }

        public void ShowRewarded(Action<bool> onClosed) => Show(true, onClosed);

        public void ShowInterstitial(Action onClosed) => Show(false, earned => onClosed?.Invoke());

        public void ShowPrivacyOptions(Action onDone) => onDone?.Invoke();

        private void Show(bool rewarded, Action<bool> onClosed)
        {
            if (_overlay != null) { onClosed?.Invoke(false); return; }
            UIFactory.EnsureEventSystem();
            _overlay = new GameObject("[SimulatedAd]");
            UnityEngine.Object.DontDestroyOnLoad(_overlay);
            var canvas = _overlay.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            var scaler = _overlay.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            _overlay.AddComponent<GraphicRaycaster>();

            var bg = UIFactory.Image(_overlay.transform, "Background", null, new Color(0.08f, 0.06f, 0.14f, 0.97f));
            UIFactory.Stretch(bg.rectTransform);
            var title = UIFactory.Label(_overlay.transform, "PUBLICITÉ SIMULÉE", 76, UITheme.Yellow);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 120));
            var info = UIFactory.Label(_overlay.transform,
                "Mode test : aucune vraie publicité.\nInstalle le SDK Google Mobile Ads pour activer AdMob.",
                40, Color.white, TextAnchor.MiddleCenter, false);
            UIFactory.Place(info.rectTransform, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 200));
            var timer = UIFactory.Label(_overlay.transform, "", 64, Color.white);
            UIFactory.Place(timer.rectTransform, new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 100));

            float duration = rewarded ? Mathf.Max(1f, _config != null ? _config.simulatedAdDuration : 3f) : 1.5f;
            bool finished = false;
            UIButton close = null;
            close = UIFactory.Button(_overlay.transform, "Close", rewarded ? "PASSER" : "FERMER", UITheme.Red, new Vector2(420, 150), () =>
            {
                bool earned = rewarded && finished;
                UnityEngine.Object.Destroy(_overlay);
                _overlay = null;
                _loadTimer = 0.5f;
                onClosed?.Invoke(earned);
            }, null, 52);
            UIFactory.Place(close.Rect, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 150));

            float t = duration;
            Tweener.Value(duration, 0f, duration, v =>
            {
                t = v;
                if (timer != null) timer.text = rewarded ? "Récompense dans " + Mathf.CeilToInt(t) + "…" : "";
            }, Ease.Linear, () =>
            {
                finished = true;
                if (timer != null) timer.text = rewarded ? "Récompense gagnée !" : "";
                if (close != null) close.SetLabel(rewarded ? "RÉCUPÉRER" : "FERMER");
                if (close != null) close.SetColor(UITheme.Green);
            }, 0f, _overlay);
        }
    }
}
