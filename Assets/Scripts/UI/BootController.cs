using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>
    /// First scene: splash screen, save loading, ads consent/initialization (with timeout),
    /// then the main menu. Never blocks the game if ads are unavailable.
    /// </summary>
    public class BootController : MonoBehaviour
    {
        private UIBar _bar;
        private Text _status;

        private IEnumerator Start()
        {
            GameServices.EnsureInitialized();
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = UITheme.Purple;
            }
            BuildUI();
            yield return null;

            if (GameDatabase.Instance == null)
            {
                _status.text = "Données du jeu introuvables (Resources/Data/GameDatabase).";
                Debug.LogError("[BrainrotRun] GameDatabase missing. Run BRAINROT RUN > Validate Project in the editor.");
                yield break;
            }

            _bar.SetValue(0.3f);
            _status.text = "Chargement de ta progression…";
            yield return new WaitForSecondsRealtime(0.25f);

            bool adsDone = false;
            _bar.SetValue(0.55f);
            _status.text = "Préparation…";
            if (AdManager.Instance != null) AdManager.Instance.Initialize(() => adsDone = true);
            else adsDone = true;

            var db = GameDatabase.Instance;
            float timeout = db.ads != null ? db.ads.initializationTimeout : 6f;
            float t = 0f;
            while (!adsDone && t < timeout)
            {
                t += Time.unscaledDeltaTime;
                _bar.SetValue(0.55f + 0.35f * Mathf.Clamp01(t / timeout), false);
                yield return null;
            }

            _bar.SetValue(1f);
            _status.text = "C'est parti !";
            yield return new WaitForSecondsRealtime(0.35f);
            SceneLoader.Load(SceneNames.MainMenu);
        }

        private void BuildUI()
        {
            var canvas = UIFactory.CreateCanvas("BootUI", 10);
            var bg = UIFactory.Image(canvas.transform, "Splash", UIFactory.Sprite(UIPaths.LoadingScreen), Color.white);
            bg.preserveAspect = false;
            UIFactory.Stretch(bg.rectTransform);
            var aspect = bg.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = 1080f / 1920f;

            var safe = UIFactory.SafeRoot(canvas.transform);
            _bar = UIFactory.Bar(safe, "Progress", new Color(0f, 0f, 0f, 0.35f), UITheme.Yellow, new Vector2(700f, 50f));
            UIFactory.Place(_bar.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(700f, 50f));
            _bar.SetValue(0.05f, false);
            _status = UIFactory.Label(safe, "", 40, Color.white, TextAnchor.MiddleCenter, false, true);
            UIFactory.Place(_status.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(900f, 70f));
        }
    }
}
