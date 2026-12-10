using System;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Helpers shared by the menu scenes (top bar, back button routing, red dots).</summary>
    public static class MenuCommon
    {
        public static bool BackPressed
        {
            get
            {
#if BRAINROT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                var kb = UnityEngine.InputSystem.Keyboard.current;
                return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        /// <summary>Gives the back button to the top-most open screen. Returns false if none was open.</summary>
        public static bool CloseTopScreen(Transform root)
        {
            if (root == null) return false;
            var screens = root.GetComponentsInChildren<UIScreen>(false);
            UIScreen top = null;
            int topIndex = -1;
            foreach (var s in screens)
            {
                if (!s.IsOpen) continue;
                int idx = s.transform.GetSiblingIndex();
                if (top == null || idx > topIndex || s is UIPopup) { top = s; topIndex = idx; }
                if (s is UIPopup) break;
            }
            return top != null && top.HandleBack();
        }

        /// <summary>Title ribbon + back button + coin badge used by secondary scenes.</summary>
        public static RectTransform TopBar(Transform safe, string title, Action onBack, out CoinCounter coins)
        {
            var bar = UIFactory.Rect("TopBar", safe);
            UIFactory.Place(bar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1080f, 200f));
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.sizeDelta = new Vector2(0f, 200f);

            var back = UIFactory.IconButton(bar, "Back", UIFactory.Sprite(UIPaths.Icon("back")), UITheme.Purple, 130f, onBack);
            back.clickSound = "back";
            UIFactory.Place(back.Rect, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(100f, 0f), new Vector2(130f, 130f));

            var ribbon = UIFactory.Panel(bar, "Title", UITheme.Pink, UIPaths.ButtonTab);
            UIFactory.Place(ribbon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-20f, 0f), new Vector2(520f, 130f));
            var t = UIFactory.Label(ribbon.transform, title, 62, Color.white);
            UIFactory.Stretch(t.rectTransform, 24f, 14f, 24f, 6f);

            coins = UIFactory.CoinBadge(bar, new Vector2(270f, 96f));
            UIFactory.Place((RectTransform)coins.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(270f, 96f));
            return bar;
        }

        /// <summary>Small red notification dot in the corner of a button.</summary>
        public static Image Badge(Transform button, float size = 46f)
        {
            var dot = UIFactory.Image(button, "Badge", UIFactory.Sprite(UIPaths.BadgeDot), Color.white);
            UIFactory.Place(dot.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-14f, -14f), new Vector2(size, size));
            var p = dot.gameObject.AddComponent<UIPulse>();
            p.amount = 0.15f;
            p.speed = 5f;
            dot.gameObject.SetActive(false);
            return dot;
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Text for a rarity badge.</summary>
        public static Image RarityBadge(Transform parent, Rarity rarity, Vector2 size, int fontSize = 38)
        {
            var bg = UIFactory.Panel(parent, "Rarity", RarityUtil.Color(rarity), UIPaths.Pill, 96f / size.y);
            bg.rectTransform.sizeDelta = size;
            var t = UIFactory.Label(bg.transform, RarityUtil.Label(rarity).ToUpperInvariant(), fontSize, Color.white);
            UIFactory.Stretch(t.rectTransform, 14f, 4f, 14f, 2f);
            return bg;
        }

        public static void SetRarity(Image badge, Rarity rarity)
        {
            if (badge == null) return;
            badge.color = RarityUtil.Color(rarity);
            var t = badge.GetComponentInChildren<Text>();
            if (t != null) t.text = RarityUtil.Label(rarity).ToUpperInvariant();
        }
    }
}
