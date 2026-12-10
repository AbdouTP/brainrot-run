using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Daily missions: progress, claim rewards, bonus when all are claimed, reset timer.</summary>
    public class MissionsPanel : UIScreen
    {
        private class Row
        {
            public Image bg;
            public Text description, progress, reward;
            public UIBar bar;
            public UIButton claim;
            public Image check;
        }

        private readonly List<Row> _rows = new List<Row>();
        private RectTransform _list;
        private Text _timer, _bonus;
        private float _timerRefresh;

        protected override void Build()
        {
            var content = BuildModal("MISSIONS", new Vector2(960f, 1400f), true, UITheme.Blue);
            var sub = UIFactory.Label(content, "Nouvelles missions chaque jour !", 40, UITheme.Dark, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(860f, 60f));
            _list = UIFactory.Rect("List", content);
            UIFactory.Stretch(_list, 0f, 230f, 0f, 90f);
            _bonus = UIFactory.Label(content, "", 38, UITheme.Purple, TextAnchor.MiddleCenter, true, false);
            UIFactory.Place(_bonus.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(860f, 80f));
            var timerBg = UIFactory.Panel(content, "Timer", new Color(0f, 0f, 0f, 0.07f), UIPaths.Pill, 1.4f);
            UIFactory.Place(timerBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(620f, 84f));
            var clock = UIFactory.Icon(timerBg.transform, "Icon", UIFactory.Sprite(UIPaths.Icon("calendar")), new Vector2(56f, 56f));
            clock.color = UITheme.Purple;
            UIFactory.Place(clock.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(56f, 56f));
            _timer = UIFactory.Label(timerBg.transform, "", 38, UITheme.Dark, TextAnchor.MiddleCenter, false, false);
            UIFactory.Stretch(_timer.rectTransform, 80f, 0f, 20f, 0f);
        }

        protected override void OnOpen()
        {
            MissionManager.RefreshIfNeeded();
            MissionManager.Changed += Refresh;
            Refresh();
            UIAnimations.StaggerPop(_list, 0.07f, 0.1f);
        }

        protected override void OnClose()
        {
            MissionManager.Changed -= Refresh;
        }

        private void OnDestroy()
        {
            MissionManager.Changed -= Refresh;
        }

        private Row CreateRow(int index)
        {
            var r = new Row();
            r.bg = UIFactory.Panel(_list, "Mission" + index, Color.white, UIPaths.PanelSoft, 1f);
            var rt = r.bg.rectTransform;
            UIFactory.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -index * 300f), new Vector2(870f, 280f));
            r.description = UIFactory.Label(rt, "", 44, UITheme.Dark, TextAnchor.UpperLeft, true, false);
            UIFactory.Stretch(r.description.rectTransform, 36f, 150f, 260f, 26f);
            r.bar = UIFactory.Bar(rt, "Bar", new Color(0f, 0f, 0f, 0.12f), UITheme.Green, new Vector2(540f, 52f));
            UIFactory.Place(r.bar.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 40f), new Vector2(540f, 52f));
            r.progress = UIFactory.Label(r.bar.transform, "0/0", 34, Color.white);
            UIFactory.Stretch(r.progress.rectTransform);
            var coin = UIFactory.Icon(rt, "Coin", UIFactory.Sprite(UIPaths.IconCoin), new Vector2(70f, 70f));
            UIFactory.Place(coin.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-190f, -70f), new Vector2(70f, 70f));
            r.reward = UIFactory.Label(rt, "", 50, UITheme.Gold, TextAnchor.MiddleLeft, true, true);
            UIFactory.Place(r.reward.rectTransform, new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(-150f, -70f), new Vector2(140f, 70f));
            int captured = index;
            r.claim = UIFactory.Button(rt, "Claim", "RÉCUPÉRER", UITheme.Green, new Vector2(250f, 110f), () => Claim(captured), null, 36);
            UIFactory.Place(r.claim.Rect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 26f), new Vector2(250f, 110f));
            r.check = UIFactory.Icon(rt, "Check", UIFactory.Sprite(UIPaths.Icon("check")), new Vector2(100f, 100f));
            r.check.color = UITheme.Green;
            UIFactory.Place(r.check.rectTransform, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 30f), new Vector2(100f, 100f));
            return r;
        }

        private void Refresh()
        {
            var missions = MissionManager.Current;
            while (_rows.Count < missions.Count) _rows.Add(CreateRow(_rows.Count));
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                bool visible = i < missions.Count;
                row.bg.gameObject.SetActive(visible);
                if (!visible) continue;
                var m = missions[i];
                row.description.text = MissionManager.GetDescription(m);
                row.progress.text = UIFactory.FormatNumber(Mathf.Min(m.progress, m.target)) + " / " + UIFactory.FormatNumber(m.target);
                row.bar.SetValue(m.target > 0 ? Mathf.Clamp01(m.progress / (float)m.target) : 0f, false);
                row.bar.fillImage.color = m.Completed ? UITheme.Green : UITheme.Blue;
                row.reward.text = UIFactory.FormatNumber(m.reward);
                row.claim.gameObject.SetActive(m.Completed && !m.claimed);
                row.check.gameObject.SetActive(m.claimed);
                row.bg.color = m.claimed ? new Color(0.88f, 1f, 0.9f) : Color.white;
                if (m.Completed && !m.claimed && row.claim.GetComponent<UIPulse>() == null) row.claim.gameObject.AddComponent<UIPulse>();
            }
            var cfg = GameDatabase.Instance != null ? GameDatabase.Instance.missions : null;
            int bonus = cfg != null ? cfg.allCompletedBonus : 0;
            _bonus.text = MissionManager.AllClaimed
                ? "Toutes les missions sont terminées. Reviens demain !"
                : (bonus > 0 ? "Bonus de " + UIFactory.FormatNumber(bonus) + " pièces si tu termines les " + missions.Count + " missions !" : "");
            _timerRefresh = 0f;
        }

        private void Claim(int index)
        {
            int coins = MissionManager.Claim(index);
            if (coins <= 0) return;
            AudioManager.Play("mission");
            UIToast.Show("+" + UIFactory.FormatNumber(coins) + " pièces !", UITheme.Gold, 1.6f);
            UIConfetti.Burst(transform, new Vector2(0f, 200f), 40);
            Haptics.Light();
        }

        private void Update()
        {
            if (!IsOpen) return;
            _timerRefresh -= Time.unscaledDeltaTime;
            if (_timerRefresh > 0f) return;
            _timerRefresh = 1f;
            _timer.text = "Nouvelles missions dans " + DateUtil.FormatCountdown(DateUtil.TimeUntilTomorrow);
            if (MissionManager.Current.Count > 0 && SaveManager.Data.missionsDate != DateUtil.TodayKey)
            {
                MissionManager.RefreshIfNeeded();
                Refresh();
            }
        }
    }
}
