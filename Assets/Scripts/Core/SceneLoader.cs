using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BrainrotRun
{
    public static class SceneNames
    {
        public const string Boot = "BootScene";
        public const string MainMenu = "MainMenuScene";
        public const string Gameplay = "GameplayScene";
        public const string CharacterSelection = "CharacterSelectionScene";
        public const string Shop = "ShopScene";
    }

    /// <summary>Scene transitions with a colored fade overlay.</summary>
    public class SceneLoader : MonoBehaviour
    {
        private static SceneLoader _instance;
        private CanvasGroup _fade;
        private Image _fadeImage;
        private Text _tip;

        public static bool IsLoading { get; private set; }

        private static readonly string[] Tips =
        {
            "Glisse vers le haut pour sauter !",
            "Glisse vers le bas pour te baisser sous les barrières.",
            "Le bouclier te protège d'un choc.",
            "Améliore tes bonus dans la boutique.",
            "Reviens chaque jour pour ta récompense !",
            "Les missions quotidiennes rapportent des pièces.",
            "Le turbo te rend invincible pendant quelques secondes."
        };

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(this); return; }
            _instance = this;
            var go = new GameObject("[SceneFade]");
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20000;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            _fade = go.AddComponent<CanvasGroup>();
            _fade.alpha = 0f;
            _fade.blocksRaycasts = false;
            _fadeImage = UIFactory.Image(go.transform, "Fade", UIFactory.Sprite(UIPaths.MenuBackground), Color.white);
            _fadeImage.preserveAspect = false;
            UIFactory.Stretch(_fadeImage.rectTransform);
            var spinner = UIFactory.Image(go.transform, "Coin", UIFactory.Sprite(UIPaths.IconCoin), Color.white);
            UIFactory.Place(spinner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 170));
            spinner.gameObject.AddComponent<UISpin>().speed = -240f;
            _tip = UIFactory.Label(go.transform, "", 42, UITheme.Dark, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(_tip.rectTransform, new Vector2(0.5f, 0.38f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 160));
            go.SetActive(false);
        }

        public static void Load(string sceneName, Action beforeActivate = null)
        {
            GameServices.EnsureInitialized();
            if (_instance == null || IsLoading) return;
            _instance.StartCoroutine(_instance.LoadRoutine(sceneName, beforeActivate));
        }

        private IEnumerator LoadRoutine(string sceneName, Action beforeActivate)
        {
            IsLoading = true;
            Time.timeScale = 1f;
            _fade.gameObject.SetActive(true);
            _fade.blocksRaycasts = true;
            _tip.text = Tips[UnityEngine.Random.Range(0, Tips.Length)];
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.25f;
                _fade.alpha = Mathf.Clamp01(t);
                yield return null;
            }
            beforeActivate?.Invoke();
            var op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Debug.LogError("[BrainrotRun] Scene not in build settings: " + sceneName);
                IsLoading = false;
                _fade.alpha = 0f;
                _fade.blocksRaycasts = false;
                _fade.gameObject.SetActive(false);
                yield break;
            }
            while (!op.isDone) yield return null;
            yield return null; // let the scene build its UI
            Resources.UnloadUnusedAssets();
            t = 1f;
            while (t > 0f)
            {
                t -= Time.unscaledDeltaTime / 0.3f;
                _fade.alpha = Mathf.Clamp01(t);
                yield return null;
            }
            _fade.blocksRaycasts = false;
            _fade.gameObject.SetActive(false);
            IsLoading = false;
        }
    }
}
