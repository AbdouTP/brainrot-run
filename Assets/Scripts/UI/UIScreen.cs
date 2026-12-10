using System;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Base class of every screen / modal: fade + pop animations.</summary>
    public class UIScreen : MonoBehaviour
    {
        public CanvasGroup Group { get; private set; }
        public RectTransform Root => (RectTransform)transform;
        public bool IsOpen { get; private set; }
        protected RectTransform card;
        public Action Closed;

        public static T Create<T>(Transform parent, string name) where T : UIScreen
        {
            var rt = UIFactory.Rect(name, parent);
            UIFactory.Stretch(rt);
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            var screen = rt.gameObject.AddComponent<T>();
            screen.Group = cg;
            screen.Build();
            rt.gameObject.SetActive(false);
            return screen;
        }

        protected virtual void Build() { }
        protected virtual void OnOpen() { }
        protected virtual void OnClose() { }

        public virtual void Open()
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            IsOpen = true;
            Group.blocksRaycasts = true;
            Group.interactable = true;
            Group.alpha = 0f;
            Tweener.KillOwner(Group);
            Tweener.Fade(Group, 1f, 0.18f);
            if (card != null) Tweener.Scale(card, Vector3.one * 0.82f, Vector3.one, 0.32f, Ease.OutBack);
            OnOpen();
        }

        public virtual void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Group.blocksRaycasts = false;
            Group.interactable = false;
            OnClose();
            Tweener.KillOwner(Group);
            Tweener.Fade(Group, 0f, 0.14f, 0f, () =>
            {
                if (this != null) gameObject.SetActive(false);
                Closed?.Invoke();
            });
        }

        /// <summary>Dim background + rounded card with a title ribbon and an optional close button.</summary>
        protected RectTransform BuildModal(string title, Vector2 size, bool closeButton, Color ribbonColor)
        {
            UIFactory.Dim(transform, closeButton ? (Action)Close : null);
            var panel = UIFactory.Panel(transform, "Card", UITheme.PanelTint);
            panel.raycastTarget = true;
            card = panel.rectTransform;
            UIFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), size);

            var ribbon = UIFactory.Panel(card, "Ribbon", ribbonColor, UIPaths.ButtonTab);
            UIFactory.Place(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(Mathf.Min(size.x - 80f, 760f), 130f));
            var t = UIFactory.Label(ribbon.transform, title, 66, Color.white);
            UIFactory.Stretch(t.rectTransform, 30f, 16f, 30f, 6f);

            if (closeButton)
            {
                var close = UIFactory.IconButton(card, "Close", UIFactory.Sprite(UIPaths.Icon("close")), UITheme.Red, 110f, Close);
                close.clickSound = "back";
                UIFactory.Place(close.Rect, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-20f, -10f), new Vector2(110f, 110f));
            }

            var content = UIFactory.Rect("Content", card);
            UIFactory.Stretch(content, 40f, 40f, 40f, 90f);
            return content;
        }

        /// <summary>Handles the Android back button for the top-most open screen.</summary>
        public virtual bool HandleBack()
        {
            if (!IsOpen) return false;
            Close();
            return true;
        }
    }
}
