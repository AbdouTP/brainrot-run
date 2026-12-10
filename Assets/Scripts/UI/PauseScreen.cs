using System;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    public class PauseScreen : UIScreen
    {
        public Action onResume, onRestart, onMenu;
        private UIButton _sound, _music;
        private Text _best;

        protected override void Build()
        {
            var content = BuildModal("PAUSE", new Vector2(860f, 1180f), false, UITheme.Purple);
            var resume = UIFactory.Button(content, "Resume", "REPRENDRE", UITheme.Green, new Vector2(640f, 170f), () => onResume?.Invoke(), UIFactory.Sprite(UIPaths.Icon("play")), 64);
            UIFactory.Place(resume.Rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(640f, 170f));
            var restart = UIFactory.Button(content, "Restart", "RECOMMENCER", UITheme.Orange, new Vector2(640f, 150f), () =>
            {
                UIPopup.Confirm(transform.parent, "RECOMMENCER ?", "Ta course actuelle s'arrête.\nLes pièces ramassées sont conservées.",
                    "OUI", () => onRestart?.Invoke(), "NON", null, UITheme.Orange);
            }, UIFactory.Sprite(UIPaths.Icon("restart")), 54);
            UIFactory.Place(restart.Rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(640f, 150f));
            var menu = UIFactory.Button(content, "Menu", "MENU", UITheme.Blue, new Vector2(640f, 150f), () =>
            {
                UIPopup.Confirm(transform.parent, "QUITTER ?", "Retourner au menu principal ?\nLes pièces ramassées sont conservées.",
                    "OUI", () => onMenu?.Invoke(), "NON", null, UITheme.Blue);
            }, UIFactory.Sprite(UIPaths.Icon("home")), 54);
            UIFactory.Place(menu.Rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(640f, 150f));

            _music = UIFactory.IconButton(content, "Music", UIFactory.Sprite(UIPaths.Icon("music")), UITheme.Pink, 140f, ToggleMusic);
            UIFactory.Place(_music.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-100f, 150f), new Vector2(140f, 140f));
            _sound = UIFactory.IconButton(content, "Sound", UIFactory.Sprite(UIPaths.Icon("sound_on")), UITheme.Pink, 140f, ToggleSound);
            UIFactory.Place(_sound.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(100f, 150f), new Vector2(140f, 140f));

            _best = UIFactory.Label(content, "", 40, UITheme.Dark, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(_best.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(700f, 80f));
        }

        protected override void OnOpen()
        {
            Refresh();
            _best.text = "Meilleur score : " + UIFactory.FormatNumber(SaveManager.Data.bestScore);
        }

        private void ToggleMusic()
        {
            var am = AudioManager.Instance;
            if (am == null) return;
            am.MusicVolume = am.MusicVolume > 0.01f ? 0f : 0.7f;
            Refresh();
        }

        private void ToggleSound()
        {
            var am = AudioManager.Instance;
            if (am == null) return;
            am.Muted = !am.Muted;
            Refresh();
        }

        private void Refresh()
        {
            var am = AudioManager.Instance;
            if (am == null) return;
            _music.SetIcon(UIFactory.Sprite(UIPaths.Icon(am.MusicVolume > 0.01f ? "music" : "music_off")));
            _music.SetColor(am.MusicVolume > 0.01f ? UITheme.Pink : UITheme.DisabledGray);
            _sound.SetIcon(UIFactory.Sprite(UIPaths.Icon(am.Muted ? "sound_off" : "sound_on")));
            _sound.SetColor(am.Muted ? UITheme.DisabledGray : UITheme.Pink);
        }

        public override bool HandleBack()
        {
            if (!IsOpen) return false;
            onResume?.Invoke();
            return true;
        }
    }
}
