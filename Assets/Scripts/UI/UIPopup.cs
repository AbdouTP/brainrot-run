using System;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Generic confirm / info dialog.</summary>
    public class UIPopup : UIScreen
    {
        private Text _message;
        private UIButton _yes, _no;
        private Text _title;
        private Action _onYes, _onNo;

        protected override void Build()
        {
            var content = BuildModal("", new Vector2(900f, 680f), false, UITheme.Purple);
            _title = card.Find("Ribbon").GetComponentInChildren<Text>();
            _message = UIFactory.Label(content, "", 46, UITheme.Dark, TextAnchor.MiddleCenter, false, false);
            UIFactory.Stretch(_message.rectTransform, 10f, 170f, 10f, 30f);
            _yes = UIFactory.Button(content, "Yes", "OK", UITheme.Green, new Vector2(360f, 140f), () => Answer(true));
            UIFactory.Place(_yes.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(190f, 10f), new Vector2(360f, 140f));
            _no = UIFactory.Button(content, "No", "ANNULER", UITheme.Red, new Vector2(360f, 140f), () => Answer(false));
            _no.clickSound = "back";
            UIFactory.Place(_no.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-190f, 10f), new Vector2(360f, 140f));
        }

        private void Answer(bool yes)
        {
            var cb = yes ? _onYes : _onNo;
            _onYes = _onNo = null;
            Close();
            cb?.Invoke();
        }

        public void Setup(string title, string message, string yesLabel, Action onYes, string noLabel, Action onNo, Color? yesColor = null)
        {
            _title.text = title;
            _message.text = message;
            _yes.SetLabel(yesLabel);
            _yes.SetColor(yesColor ?? UITheme.Green);
            _onYes = onYes;
            _onNo = onNo;
            bool hasNo = !string.IsNullOrEmpty(noLabel);
            _no.gameObject.SetActive(hasNo);
            if (hasNo) _no.SetLabel(noLabel);
            _yes.Rect.anchoredPosition = new Vector2(hasNo ? 190f : 0f, 10f);
        }

        public override bool HandleBack()
        {
            if (!IsOpen) return false;
            Answer(false);
            return true;
        }

        // ------------------------------------------------------------ static helpers
        public static UIPopup Confirm(Transform parent, string title, string message, string yes, Action onYes,
            string no = "ANNULER", Action onNo = null, Color? yesColor = null)
        {
            var p = Create<UIPopup>(parent, "Popup");
            p.Closed = () => { if (p != null) Destroy(p.gameObject, 0.05f); };
            p.Setup(title, message, yes, onYes, no, onNo, yesColor);
            p.Open();
            return p;
        }

        public static UIPopup Info(Transform parent, string title, string message, Action onOk = null)
        {
            return Confirm(parent, title, message, "OK", onOk, null, null);
        }
    }
}
