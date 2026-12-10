using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Short notification banner shown above everything.</summary>
    public class UIToast : MonoBehaviour
    {
        private static UIToast _instance;
        private RectTransform _banner;
        private Text _text;
        private Image _bg;
        private int _tween;

        private static UIToast Instance
        {
            get
            {
                if (_instance == null)
                {
                    var canvas = UIFactory.CreateCanvas("[Toast]", 15000);
                    DontDestroyOnLoad(canvas.gameObject);
                    canvas.GetComponent<GraphicRaycaster>().enabled = false;
                    _instance = canvas.gameObject.AddComponent<UIToast>();
                    var safe = UIFactory.SafeRoot(canvas.transform);
                    _instance._bg = UIFactory.Panel(safe, "Toast", UITheme.Dark, UIPaths.Pill, 1f);
                    _instance._banner = _instance._bg.rectTransform;
                    UIFactory.Place(_instance._banner, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 200f), new Vector2(900f, 120f));
                    _instance._text = UIFactory.Label(_instance._banner, "", 46, Color.white);
                    UIFactory.Stretch(_instance._text.rectTransform, 40f, 10f, 40f, 6f);
                    _instance._banner.gameObject.SetActive(false);
                }
                return _instance;
            }
        }

        public static void Show(string message, Color? color = null, float duration = 2f)
        {
            var t = Instance;
            t._text.text = message;
            t._bg.color = color ?? UITheme.Dark;
            t._banner.gameObject.SetActive(true);
            Tweener.Kill(t._tween);
            var b = t._banner;
            t._tween = Tweener.MoveAnchored(b, new Vector2(0f, 200f), new Vector2(0f, -230f), 0.35f, Ease.OutBack, 0f, () =>
            {
                t._tween = Tweener.MoveAnchored(b, new Vector2(0f, -230f), new Vector2(0f, 200f), 0.3f, Ease.InBack, duration, () =>
                {
                    if (b != null) b.gameObject.SetActive(false);
                });
            });
        }
    }
}
