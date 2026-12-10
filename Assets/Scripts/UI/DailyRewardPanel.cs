using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>7-day login calendar. The optional extra reward uses a rewarded ad (never required).</summary>
    public class DailyRewardPanel : UIScreen
    {
        private class Day
        {
            public Image bg;
            public Text label, amount;
            public Image icon, check;
        }

        private readonly List<Day> _days = new List<Day>();
        private UIButton _claim, _extra;
        private Text _info;
        private float _refresh;

        protected override void Build()
        {
            var content = BuildModal("CADEAU DU JOUR", new Vector2(960f, 1380f), true, UITheme.Gold);
            int count = DailyRewardManager.DayCount;
            var grid = UIFactory.Rect("Grid", content);
            UIFactory.Stretch(grid, 0f, 420f, 0f, 20f);
            for (int i = 0; i < count; i++)
            {
                bool last = i == count - 1;
                int col = i % 3, row = i / 3;
                var d = new Day();
                d.bg = UIFactory.Panel(grid, "Day" + (i + 1), Color.white, UIPaths.PanelSoft, 1.2f);
                var rt = d.bg.rectTransform;
                if (last && count == 7)
                    UIFactory.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2 * 260f), new Vector2(860f, 240f));
                else
                    UIFactory.Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((col - 1) * 290f, -row * 260f), new Vector2(270f, 240f));
                d.label = UIFactory.Label(rt, "JOUR " + (i + 1), 36, UITheme.Purple, TextAnchor.MiddleCenter, true, false);
                UIFactory.Place(d.label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(260f, 50f));
                d.icon = UIFactory.Icon(rt, "Icon", UIFactory.Sprite(last ? UIPaths.IconChest : (i >= 3 ? UIPaths.IconCoinPile : UIPaths.IconCoin)), new Vector2(110f, 110f));
                UIFactory.Place(d.icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(last ? 140f : 110f, last ? 140f : 110f));
                d.amount = UIFactory.Label(rt, UIFactory.FormatNumber(DailyRewardManager.RewardForDay(i)), 42, UITheme.Gold, TextAnchor.MiddleCenter, true, true);
                UIFactory.Place(d.amount.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(260f, 56f));
                d.check = UIFactory.Icon(rt, "Check", UIFactory.Sprite(UIPaths.Icon("check")), new Vector2(90f, 90f));
                d.check.color = UITheme.Green;
                UIFactory.Place(d.check.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-30f, -30f), new Vector2(80f, 80f));
                _days.Add(d);
            }

            _claim = UIFactory.Button(content, "Claim", "RÉCUPÉRER", UITheme.Green, new Vector2(680f, 160f), Claim, UIFactory.Sprite(UIPaths.Icon("gift")), 60);
            UIFactory.Place(_claim.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(680f, 160f));
            _extra = UIFactory.Button(content, "Extra", "BONUS x2", UITheme.Purple, new Vector2(680f, 140f), Extra, UIFactory.Sprite(UIPaths.Icon("video")), 50);
            UIFactory.Place(_extra.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(680f, 140f));
            _info = UIFactory.Label(content, "", 34, UITheme.Dark, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(_info.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(860f, 60f));
        }

        protected override void OnOpen()
        {
            Refresh();
            UIAnimations.StaggerPop(card.Find("Content/Grid"), 0.05f, 0.1f);
        }

        private void Refresh()
        {
            int today = DailyRewardManager.CurrentDayIndex;
            bool canClaim = DailyRewardManager.CanClaim;
            for (int i = 0; i < _days.Count; i++)
            {
                var d = _days[i];
                bool claimed = i < today || (i == today && !canClaim);
                bool isToday = i == today;
                d.check.gameObject.SetActive(claimed);
                d.bg.color = isToday ? (canClaim ? UITheme.Yellow : new Color(0.88f, 1f, 0.9f)) : (claimed ? new Color(0.88f, 1f, 0.9f) : Color.white);
                var pulse = d.bg.GetComponent<UIPulse>();
                if (isToday && canClaim && pulse == null) { pulse = d.bg.gameObject.AddComponent<UIPulse>(); pulse.amount = 0.04f; }
                if (pulse != null) pulse.enabled = isToday && canClaim;
                if (pulse != null && !pulse.enabled) d.bg.transform.localScale = Vector3.one;
            }
            _claim.gameObject.SetActive(canClaim);
            var ads = AdManager.Instance;
            bool extraPossible = DailyRewardManager.ExtraAvailable && ads != null;
            _extra.gameObject.SetActive(extraPossible);
            if (extraPossible)
            {
                bool ready = ads.IsRewardedAvailable(AdPlacements.DailyExtra);
                _extra.SetInteractable(ready);
                _extra.SetLabel("BONUS +" + UIFactory.FormatNumber(DailyRewardManager.TodayReward));
                _info.text = ready ? "Bonus facultatif : regarde une courte publicité" : ads.UnavailableReason(AdPlacements.DailyExtra);
            }
            else
            {
                _info.text = canClaim ? "Connecte-toi chaque jour pour de plus gros cadeaux !" : "Reviens dans " + DateUtil.FormatCountdown(DateUtil.TimeUntilTomorrow);
            }
            _refresh = 1f;
        }

        private void Claim()
        {
            int reward = DailyRewardManager.Claim();
            if (reward <= 0) return;
            AudioManager.Play("reward");
            UIToast.Show("+" + UIFactory.FormatNumber(reward) + " pièces !", UITheme.Gold, 1.8f);
            UIConfetti.Burst(transform, new Vector2(0f, 200f), 60);
            Haptics.Medium();
            Refresh();
        }

        private void Extra()
        {
            var ads = AdManager.Instance;
            if (ads == null) return;
            _extra.SetInteractable(false);
            ads.ShowRewarded(AdPlacements.DailyExtra, () =>
            {
                int reward = DailyRewardManager.ClaimExtra();
                if (reward > 0)
                {
                    AudioManager.Play("reward");
                    UIToast.Show("Bonus : +" + UIFactory.FormatNumber(reward) + " pièces !", UITheme.Gold, 1.8f);
                    UIConfetti.Burst(transform, new Vector2(0f, 0f), 50);
                }
                if (this != null) Refresh();
            }, () =>
            {
                UIToast.Show("Publicité non terminée : pas de bonus.", UITheme.Red, 1.8f);
                if (this != null) Refresh();
            });
        }

        private void Update()
        {
            if (!IsOpen) return;
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh <= 0f) Refresh();
        }
    }
}
