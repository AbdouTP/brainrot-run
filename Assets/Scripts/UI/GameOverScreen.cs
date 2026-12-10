using System;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Results: score, distance, coins, record, XP / level, missions, double coins (optional ad).</summary>
    public class GameOverScreen : UIScreen
    {
        public Action onDouble, onReplay, onMenu;
        private Text _title, _score, _distance, _coins, _best, _level, _missions;
        private Image _ribbon;
        private UIBar _xpBar;
        private UIButton _double;
        private RectTransform _recordBadge;

        protected override void Build()
        {
            var content = BuildModal("GAME OVER", new Vector2(940f, 1500f), false, UITheme.Purple);
            _ribbon = card.Find("Ribbon").GetComponent<Image>();
            _title = _ribbon.GetComponentInChildren<Text>();

            var scoreCaption = UIFactory.Label(content, "SCORE", 44, UITheme.Purple, TextAnchor.MiddleCenter, true, false);
            UIFactory.Place(scoreCaption.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(600f, 60f));
            _score = UIFactory.Label(content, "0", 130, UITheme.Pink);
            UIFactory.Place(_score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(800f, 160f));

            var rec = UIFactory.Panel(content, "Record", UITheme.Gold, UIPaths.Pill, 1.2f);
            _recordBadge = rec.rectTransform;
            UIFactory.Place(_recordBadge, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -225f), new Vector2(520f, 80f));
            var recText = UIFactory.Label(rec.transform, "NOUVEAU RECORD !", 44, Color.white);
            UIFactory.Stretch(recText.rectTransform, 12f, 4f, 12f, 2f);

            _distance = Row(content, "distance", "Distance", -330f);
            _coins = Row(content, "coin", "Pièces", -430f);
            _best = Row(content, "trophy", "Meilleur", -530f);

            _level = UIFactory.Label(content, "Niveau 1", 44, UITheme.Dark, TextAnchor.MiddleLeft, true, false);
            UIFactory.Place(_level.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -650f), new Vector2(760f, 60f));
            _xpBar = UIFactory.Bar(content, "XP", new Color(0f, 0f, 0f, 0.15f), UITheme.Blue, new Vector2(760f, 48f));
            UIFactory.Place(_xpBar.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -715f), new Vector2(760f, 48f));
            _missions = UIFactory.Label(content, "", 38, UITheme.Green, TextAnchor.MiddleCenter, true, false);
            UIFactory.Place(_missions.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -790f), new Vector2(800f, 60f));

            _double = UIFactory.Button(content, "Double", "x2 PIÈCES", UITheme.Gold, new Vector2(700f, 150f), () => onDouble?.Invoke(), UIFactory.Sprite(UIPaths.Icon("video")), 56);
            UIFactory.Place(_double.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(700f, 150f));
            var replay = UIFactory.Button(content, "Replay", "REJOUER", UITheme.Green, new Vector2(420f, 160f), () => onReplay?.Invoke(), UIFactory.Sprite(UIPaths.Icon("restart")), 58);
            UIFactory.Place(replay.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(170f, 20f), new Vector2(420f, 160f));
            var menu = UIFactory.Button(content, "Menu", "MENU", UITheme.Blue, new Vector2(300f, 160f), () => onMenu?.Invoke(), UIFactory.Sprite(UIPaths.Icon("home")), 52);
            UIFactory.Place(menu.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-240f, 20f), new Vector2(300f, 160f));
        }

        private Text Row(RectTransform parent, string icon, string label, float y)
        {
            var bg = UIFactory.Panel(parent, label, new Color(0f, 0f, 0f, 0.06f), UIPaths.PanelSoft, 1.5f);
            UIFactory.Place(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(780f, 86f));
            var ic = UIFactory.Icon(bg.transform, "Icon", UIFactory.Sprite(icon == "coin" ? UIPaths.IconCoin : UIPaths.Icon(icon)), new Vector2(70f, 70f));
            UIFactory.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(70f, 70f));
            if (icon != "coin") ic.color = UITheme.Purple;
            var l = UIFactory.Label(bg.transform, label, 42, UITheme.Dark, TextAnchor.MiddleLeft, false, false);
            UIFactory.Stretch(l.rectTransform, 110f, 0f, 300f, 0f);
            var v = UIFactory.Label(bg.transform, "0", 50, UITheme.Dark, TextAnchor.MiddleRight, true, false);
            UIFactory.Stretch(v.rectTransform, 300f, 0f, 30f, 0f);
            return v;
        }

        public void Show(RunResult r, bool record, int xp, int levelBefore, float progressBefore, int levelsGained, int missionsCompleted, bool canDouble)
        {
            _title.text = record ? "BRAVO !" : "GAME OVER";
            _ribbon.color = record ? UITheme.Gold : UITheme.Purple;
            _distance.text = UIFactory.FormatNumber(r.distance) + " m";
            _coins.text = "+" + UIFactory.FormatNumber(r.coins);
            _best.text = UIFactory.FormatNumber(SaveManager.Data.bestScore);
            _recordBadge.gameObject.SetActive(record);
            _double.gameObject.SetActive(canDouble);
            _double.SetInteractable(true);
            _missions.text = missionsCompleted > 0
                ? (missionsCompleted == 1 ? "1 mission accomplie !" : missionsCompleted + " missions accomplies !")
                : "";
            Open();

            // animated score
            Tweener.Value(0f, r.score, 1.1f, v => { if (_score != null) _score.text = UIFactory.FormatNumber(Mathf.RoundToInt(v)); }, Ease.OutCubic, null, 0.15f, this);
            // XP bar
            _level.text = "Niveau " + levelBefore + "   (+" + xp + " XP)";
            _xpBar.SetValue(progressBefore, false);
            if (levelsGained > 0)
            {
                _xpBar.SetValue(1f);
                Tweener.Delay(0.6f, () =>
                {
                    if (this == null) return;
                    _xpBar.SetValue(0f, false);
                    _xpBar.SetValue(Progression.LevelProgress);
                    _level.text = "NIVEAU " + Progression.Level + " !   +" + UIFactory.FormatNumber(GameConfig.Instance.levelUpCoinReward * levelsGained) + " pièces";
                    AudioManager.Play("reward");
                }, this);
            }
            else
            {
                Tweener.Delay(0.3f, () => { if (this != null) _xpBar.SetValue(Progression.LevelProgress); }, this);
            }
            if (record) Tweener.Delay(0.5f, () => { if (this != null) UIConfetti.Burst(transform, new Vector2(0f, 400f), 70); }, this);
            if (record && _recordBadge.GetComponent<UIPulse>() == null) _recordBadge.gameObject.AddComponent<UIPulse>();
        }

        public void OnCoinsDoubled(int total)
        {
            _coins.text = "+" + UIFactory.FormatNumber(total);
            Tweener.Punch(_coins.transform, 0.35f, 0.5f);
            _double.gameObject.SetActive(false);
            UIConfetti.Burst(transform, new Vector2(0f, 0f), 40);
        }

        public override bool HandleBack()
        {
            if (!IsOpen) return false;
            onMenu?.Invoke();
            return true;
        }
    }
}
