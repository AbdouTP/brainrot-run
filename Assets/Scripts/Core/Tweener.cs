using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrainrotRun
{
    public enum Ease { Linear, InQuad, OutQuad, InOutQuad, OutCubic, OutBack, OutElastic, InBack }

    /// <summary>
    /// Tiny tween engine (unscaled time, so it also animates the pause menu).
    /// Tweens bound to a UnityEngine.Object owner stop automatically when it is destroyed.
    /// </summary>
    public class Tweener : MonoBehaviour
    {
        private class TweenItem
        {
            public int id;
            public float from, to, duration, delay, time;
            public Action<float> onUpdate;
            public Action onComplete;
            public Ease ease;
            public object owner;
            public bool ownerIsUnityObject;
            public bool killed;
        }

        private static Tweener _instance;
        private readonly List<TweenItem> _items = new List<TweenItem>();
        private readonly List<TweenItem> _adding = new List<TweenItem>();
        private int _nextId = 1;

        private static Tweener Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameServices.EnsureInitialized();
                    if (_instance == null)
                    {
                        var go = new GameObject("[Tweener]");
                        DontDestroyOnLoad(go);
                        _instance = go.AddComponent<Tweener>();
                    }
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(this); return; }
            _instance = this;
        }

        public static int Value(float from, float to, float duration, Action<float> onUpdate, Ease ease = Ease.OutQuad,
            Action onComplete = null, float delay = 0f, object owner = null)
        {
            var inst = Instance;
            var t = new TweenItem
            {
                id = inst._nextId++,
                from = from,
                to = to,
                duration = Mathf.Max(0.0001f, duration),
                delay = delay,
                onUpdate = onUpdate,
                onComplete = onComplete,
                ease = ease,
                owner = owner,
                ownerIsUnityObject = owner is UnityEngine.Object
            };
            inst._adding.Add(t);
            return t.id;
        }

        public static int Delay(float seconds, Action action, object owner = null)
        {
            return Value(0f, 1f, Mathf.Max(0.0001f, seconds), null, Ease.Linear, action, 0f, owner);
        }

        public static void Kill(int id)
        {
            if (_instance == null) return;
            foreach (var t in _instance._items) if (t.id == id) t.killed = true;
            foreach (var t in _instance._adding) if (t.id == id) t.killed = true;
        }

        public static void KillOwner(object owner)
        {
            if (_instance == null || owner == null) return;
            foreach (var t in _instance._items) if (ReferenceEquals(t.owner, owner)) t.killed = true;
            foreach (var t in _instance._adding) if (ReferenceEquals(t.owner, owner)) t.killed = true;
        }

        // ------------------------------------------------------------ helpers
        public static int Scale(Transform tr, Vector3 from, Vector3 to, float duration, Ease ease = Ease.OutBack, float delay = 0f, Action done = null)
        {
            if (tr == null) return 0;
            tr.localScale = from;
            return Value(0f, 1f, duration, v => { if (tr != null) tr.localScale = Vector3.LerpUnclamped(from, to, v); }, ease, done, delay, tr);
        }

        public static int Fade(CanvasGroup cg, float to, float duration, float delay = 0f, Action done = null)
        {
            if (cg == null) return 0;
            float from = cg.alpha;
            return Value(from, to, duration, v => { if (cg != null) cg.alpha = v; }, Ease.OutQuad, done, delay, cg);
        }

        public static int MoveAnchored(RectTransform rt, Vector2 from, Vector2 to, float duration, Ease ease = Ease.OutCubic, float delay = 0f, Action done = null)
        {
            if (rt == null) return 0;
            rt.anchoredPosition = from;
            return Value(0f, 1f, duration, v => { if (rt != null) rt.anchoredPosition = Vector2.LerpUnclamped(from, to, v); }, ease, done, delay, rt);
        }

        public static int Punch(Transform tr, float amount = 0.18f, float duration = 0.35f)
        {
            if (tr == null) return 0;
            Vector3 baseScale = Vector3.one;
            return Value(0f, 1f, duration, v =>
            {
                if (tr == null) return;
                float s = 1f + Mathf.Sin(v * Mathf.PI * 3f) * amount * (1f - v);
                tr.localScale = baseScale * s;
            }, Ease.Linear, () => { if (tr != null) tr.localScale = baseScale; }, 0f, tr);
        }

        // ------------------------------------------------------------ update
        private void Update()
        {
            if (_adding.Count > 0)
            {
                _items.AddRange(_adding);
                _adding.Clear();
            }
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _items.Count; i++)
            {
                var t = _items[i];
                if (t.killed) continue;
                if (t.ownerIsUnityObject && (t.owner as UnityEngine.Object) == null) { t.killed = true; continue; }
                if (t.delay > 0f) { t.delay -= dt; continue; }
                t.time += dt;
                float p = Mathf.Clamp01(t.time / t.duration);
                try
                {
                    t.onUpdate?.Invoke(Mathf.LerpUnclamped(t.from, t.to, Evaluate(t.ease, p)));
                    if (p >= 1f)
                    {
                        t.killed = true;
                        t.onComplete?.Invoke();
                    }
                }
                catch (Exception e)
                {
                    t.killed = true;
                    Debug.LogException(e);
                }
            }
            _items.RemoveAll(x => x.killed);
        }

        public static float Evaluate(Ease ease, float t)
        {
            switch (ease)
            {
                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
                case Ease.OutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case Ease.OutBack:
                {
                    const float c1 = 1.70158f, c3 = c1 + 1f;
                    return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
                }
                case Ease.InBack:
                {
                    const float c1 = 1.70158f, c3 = c1 + 1f;
                    return c3 * t * t * t - c1 * t * t;
                }
                case Ease.OutElastic:
                {
                    if (t <= 0f) return 0f;
                    if (t >= 1f) return 1f;
                    const float c4 = (2f * Mathf.PI) / 3f;
                    return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
                }
                default: return t;
            }
        }
    }
}
