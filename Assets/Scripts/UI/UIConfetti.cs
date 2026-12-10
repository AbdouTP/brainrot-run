using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Lightweight UI confetti burst (rewards, records, unlocks).</summary>
    public class UIConfetti : MonoBehaviour
    {
        private class Piece
        {
            public RectTransform rt;
            public Vector2 vel;
            public float spin;
            public float life;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private static readonly Color[] Colors =
        {
            UITheme.Pink, UITheme.Yellow, UITheme.Blue, UITheme.Green, UITheme.Orange, UITheme.Purple, UITheme.Cyan
        };

        public static void Burst(Transform canvasRoot, Vector2 anchoredOrigin, int count = 60)
        {
            var rt = UIFactory.Rect("Confetti", canvasRoot);
            UIFactory.Stretch(rt);
            var c = rt.gameObject.AddComponent<UIConfetti>();
            var sprite = UIFactory.Sprite(UIPaths.White);
            for (int i = 0; i < count; i++)
            {
                var img = UIFactory.Image(rt, "p", sprite, Colors[i % Colors.Length]);
                var prt = img.rectTransform;
                prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
                prt.sizeDelta = new Vector2(Random.Range(18f, 30f), Random.Range(30f, 48f));
                prt.anchoredPosition = anchoredOrigin;
                float a = Random.Range(20f, 160f) * Mathf.Deg2Rad;
                float sp = Random.Range(900f, 1900f);
                c._pieces.Add(new Piece
                {
                    rt = prt,
                    vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp,
                    spin = Random.Range(-720f, 720f),
                    life = Random.Range(1.6f, 2.4f)
                });
            }
            AudioManager.Play("reward");
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool any = false;
            foreach (var p in _pieces)
            {
                if (p.life <= 0f) continue;
                any = true;
                p.life -= dt;
                p.vel.y -= 2600f * dt;
                p.vel *= 1f - 0.9f * dt;
                p.rt.anchoredPosition += p.vel * dt;
                p.rt.Rotate(0f, 0f, p.spin * dt);
                if (p.life <= 0f) p.rt.gameObject.SetActive(false);
            }
            if (!any) Destroy(gameObject);
        }
    }
}
