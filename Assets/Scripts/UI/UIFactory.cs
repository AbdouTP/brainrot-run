using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Builds the whole UI in code with the game's sprites and fonts.</summary>
    public static class UIFactory
    {
        public static Sprite Sprite(string path) => ResourceCache.Sprite(path);

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var existing = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (existing != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if BRAINROT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            EnsureEventSystem();
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = false;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 0.5625f;
            // phones (tall): match width; tablets (wide): match height
            scaler.matchWidthOrHeight = aspect > 0.62f ? 1f : 0f;
            scaler.referencePixelsPerUnit = 100f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>Full-screen child that follows the device safe area (notches).</summary>
        public static RectTransform SafeRoot(Transform canvas)
        {
            var rt = Rect("SafeArea", canvas);
            Stretch(rt);
            rt.gameObject.AddComponent<SafeArea>();
            return rt;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced && sprite != null) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        public static Image Icon(Transform parent, string name, Sprite sprite, Vector2 size)
        {
            var img = Image(parent, name, sprite, Color.white);
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = size;
            return img;
        }

        /// <summary>9-sliced rounded panel. cornerScale &gt; 1 makes the corners smaller.</summary>
        public static Image Panel(Transform parent, string name, Color color, string spritePath = UIPaths.Panel, float cornerScale = 1f)
        {
            var img = Image(parent, name, Sprite(spritePath), color, true);
            img.pixelsPerUnitMultiplier = cornerScale;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool title = true, bool outline = true)
        {
            var rt = Rect("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = title ? UITheme.TitleFont : UITheme.BodyFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(10, size / 2);
            t.resizeTextMaxSize = size;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(UITheme.Dark.r, UITheme.Dark.g, UITheme.Dark.b, 0.95f);
                o.effectDistance = new Vector2(Mathf.Max(2f, size * 0.06f), -Mathf.Max(2f, size * 0.06f));
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.35f);
                s.effectDistance = new Vector2(0f, -Mathf.Max(3f, size * 0.09f));
            }
            return t;
        }

        public static UIButton Button(Transform parent, string name, string label, Color color, Vector2 size,
            Action onClick, Sprite icon = null, int fontSize = 56)
        {
            var bg = Image(parent, name, Sprite(UIPaths.ButtonRounded), color, true);
            bg.raycastTarget = true;
            bg.rectTransform.sizeDelta = size;
            bg.pixelsPerUnitMultiplier = size.y < 120f ? 1.6f : 1f;
            var btn = bg.gameObject.AddComponent<UIButton>();
            btn.background = bg;
            btn.onClick = onClick;
            btn.baseColor = color;

            float pad = 24f;
            if (icon != null)
            {
                float isz = Mathf.Min(size.y * 0.62f, 110f);
                var ic = Icon(bg.transform, "Icon", icon, new Vector2(isz, isz));
                bool iconOnly = string.IsNullOrEmpty(label);
                if (iconOnly)
                    Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(isz, isz));
                else
                    Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(pad, 4), new Vector2(isz, isz));
                btn.icon = ic;
                pad += iconOnly ? 0f : isz + 10f;
            }
            if (!string.IsNullOrEmpty(label))
            {
                var t = Label(bg.transform, label, fontSize, Color.white);
                Stretch(t.rectTransform, icon != null ? pad : 20f, 14f, 20f, 8f);
                btn.label = t;
            }
            return btn;
        }

        public static UIButton IconButton(Transform parent, string name, Sprite icon, Color color, float size, Action onClick)
        {
            var bg = Image(parent, name, Sprite(UIPaths.ButtonCircle), color);
            bg.raycastTarget = true;
            bg.rectTransform.sizeDelta = new Vector2(size, size);
            var btn = bg.gameObject.AddComponent<UIButton>();
            btn.background = bg;
            btn.onClick = onClick;
            btn.baseColor = color;
            if (icon != null)
            {
                var ic = Icon(bg.transform, "Icon", icon, new Vector2(size * 0.58f, size * 0.58f));
                Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, size * 0.03f), new Vector2(size * 0.58f, size * 0.58f));
                btn.icon = ic;
            }
            return btn;
        }

        public static UIBar Bar(Transform parent, string name, Color background, Color fill, Vector2 size)
        {
            var bg = Panel(parent, name, background, UIPaths.Pill, size.y < 80 ? 96f / size.y : 1f);
            bg.rectTransform.sizeDelta = size;
            var f = Panel(bg.transform, "Fill", fill, UIPaths.PillFill, size.y < 80 ? 96f / size.y : 1f);
            var frt = f.rectTransform;
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(1f, 1f);
            frt.offsetMin = new Vector2(6f, 6f);
            frt.offsetMax = new Vector2(-6f, -6f);
            var bar = bg.gameObject.AddComponent<UIBar>();
            bar.fill = frt;
            bar.fillImage = f;
            bar.SetValue(0f, false);
            return bar;
        }

        public static Slider Slider(Transform parent, string name, float value, Vector2 size, Action<float> onChange)
        {
            var root = Rect(name, parent);
            root.sizeDelta = size;
            var bg = Panel(root, "Background", UITheme.Darken(UITheme.Gray, 0.8f), UIPaths.Pill, 96f / Mathf.Max(20f, size.y * 0.45f));
            var bgrt = bg.rectTransform;
            bgrt.anchorMin = new Vector2(0f, 0.28f);
            bgrt.anchorMax = new Vector2(1f, 0.72f);
            bgrt.offsetMin = bgrt.offsetMax = Vector2.zero;
            var fillArea = Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.28f);
            fillArea.anchorMax = new Vector2(1f, 0.72f);
            fillArea.offsetMin = new Vector2(4f, 4f);
            fillArea.offsetMax = new Vector2(-4f, -4f);
            var fill = Panel(fillArea, "Fill", UITheme.Pink, UIPaths.PillFill, 96f / Mathf.Max(20f, size.y * 0.4f));
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var handleArea = Rect("Handle Slide Area", root);
            Stretch(handleArea, size.y * 0.5f, 0f, size.y * 0.5f, 0f);
            var handle = Image(handleArea, "Handle", Sprite(UIPaths.ButtonCircle), Color.white);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(size.y, 0f);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            slider.transition = Selectable.Transition.None;
            var nav = slider.navigation;
            nav.mode = Navigation.Mode.None;
            slider.navigation = nav;
            if (onChange != null) slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }

        public static ScrollRect ScrollList(Transform parent, string name, bool vertical, out RectTransform content)
        {
            var root = Rect(name, parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(1, 1, 1, 0);
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Rect("Viewport", root);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Rect("Content", viewport);
            if (vertical)
            {
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
            }
            else
            {
                content.anchorMin = new Vector2(0f, 0f);
                content.anchorMax = new Vector2(0f, 1f);
                content.pivot = new Vector2(0f, 0.5f);
            }
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.horizontalFit = vertical ? ContentSizeFitter.FitMode.Unconstrained : ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = !vertical;
            scroll.vertical = vertical;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30f;
            scroll.decelerationRate = 0.12f;
            return scroll;
        }

        public static VerticalLayoutGroup VerticalLayout(RectTransform rt, float spacing, RectOffset padding = null)
        {
            var l = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            l.spacing = spacing;
            l.padding = padding ?? new RectOffset(0, 0, 0, 0);
            l.childAlignment = TextAnchor.UpperCenter;
            l.childControlWidth = true;
            l.childControlHeight = false;
            l.childForceExpandWidth = true;
            l.childForceExpandHeight = false;
            return l;
        }

        public static LayoutElement LayoutSize(Component c, float preferredHeight, float preferredWidth = -1f)
        {
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            if (preferredWidth > 0f) { le.preferredWidth = preferredWidth; le.minWidth = preferredWidth; }
            return le;
        }

        /// <summary>Coin icon + live amount, in a pill.</summary>
        public static CoinCounter CoinBadge(Transform parent, Vector2 size)
        {
            var pill = Panel(parent, "Coins", UITheme.Dark * new Color(1, 1, 1, 0.82f), UIPaths.Pill, 96f / (size.y * 0.9f));
            pill.rectTransform.sizeDelta = size;
            var icon = Icon(pill.transform, "Coin", Sprite(UIPaths.IconCoin), new Vector2(size.y * 1.05f, size.y * 1.05f));
            Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(size.y * 0.25f, 0f), new Vector2(size.y * 1.05f, size.y * 1.05f));
            var t = Label(pill.transform, "0", Mathf.RoundToInt(size.y * 0.55f), UITheme.Yellow, TextAnchor.MiddleRight);
            Stretch(t.rectTransform, size.y * 0.85f, 4f, 26f, 2f);
            var cc = pill.gameObject.AddComponent<CoinCounter>();
            cc.label = t;
            cc.icon = icon.rectTransform;
            return cc;
        }

        /// <summary>Full-screen dim layer that blocks clicks behind modals.</summary>
        public static Image Dim(Transform parent, Action onClick = null)
        {
            var img = Image(parent, "Dim", null, UITheme.Dim);
            img.raycastTarget = true;
            Stretch(img.rectTransform, -20, -20, -20, -20);
            if (onClick != null)
            {
                var b = img.gameObject.AddComponent<UIButton>();
                b.background = img;
                b.baseColor = UITheme.Dim;
                b.pressScale = 1f;
                b.clickSound = "back";
                b.onClick = onClick;
            }
            return img;
        }

        /// <summary>12 345 style formatting (culture independent, safe with IL2CPP).</summary>
        public static string FormatNumber(long n)
        {
            bool neg = n < 0;
            ulong v = neg ? (ulong)(-(n + 1)) + 1UL : (ulong)n;
            string digits = v.ToString();
            var sb = new System.Text.StringBuilder();
            int lead = digits.Length % 3;
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (i - lead) % 3 == 0) sb.Append(' ');
                sb.Append(digits[i]);
            }
            return neg ? "-" + sb : sb.ToString();
        }
    }
}
