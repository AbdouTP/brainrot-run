using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Volumes, mute, vibration, FPS (30/60), quality, privacy, reset progress, credits.</summary>
    public class SettingsPanel : UIScreen
    {
        private Slider _music, _sfx;
        private UIButton _mute, _vibration, _fps30, _fps60, _qLow, _qHigh, _privacy;
        private bool _building;

        protected override void Build()
        {
            _building = true;
            var content = BuildModal("PARAMÈTRES", new Vector2(960f, 1640f), true, UITheme.Purple);
            float y = -10f;

            _music = SliderRow(content, "music", "Musique", ref y, v => { if (!_building && AudioManager.Instance != null) AudioManager.Instance.MusicVolume = v; });
            _sfx = SliderRow(content, "sound_on", "Effets sonores", ref y, v =>
            {
                if (_building || AudioManager.Instance == null) return;
                AudioManager.Instance.SfxVolume = v;
            });

            _mute = ToggleRow(content, "sound_off", "Couper le son", ref y, () =>
            {
                var am = AudioManager.Instance;
                if (am != null) am.Muted = !am.Muted;
                Refresh();
            });
            _vibration = ToggleRow(content, "vibrate", "Vibrations", ref y, () =>
            {
                SaveManager.Data.vibration = !SaveManager.Data.vibration;
                SaveManager.Save();
                if (SaveManager.Data.vibration) Haptics.Medium();
                Refresh();
            });

            var fpsRow = RowBase(content, "fps", "Images / seconde", ref y);
            _fps30 = SmallChoice(fpsRow, "30", new Vector2(-200f, 0f), () => SetFps(30));
            _fps60 = SmallChoice(fpsRow, "60", new Vector2(-30f, 0f), () => SetFps(60));
            var qRow = RowBase(content, "star", "Qualité", ref y);
            _qLow = SmallChoice(qRow, "ÉCO", new Vector2(-200f, 0f), () => SetQuality(0));
            _qHigh = SmallChoice(qRow, "HAUTE", new Vector2(-30f, 0f), () => SetQuality(1));

            y -= 20f;
            _privacy = UIFactory.Button(content, "Privacy", "CONFIDENTIALITÉ", UITheme.Blue, new Vector2(840f, 120f), OpenPrivacy, UIFactory.Sprite(UIPaths.Icon("privacy")), 44);
            UIFactory.Place(_privacy.Rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(840f, 120f));
            y -= 140f;
            var reset = UIFactory.Button(content, "Reset", "RÉINITIALISER LA PARTIE", UITheme.Red, new Vector2(840f, 120f), AskReset, UIFactory.Sprite(UIPaths.Icon("restart")), 42);
            UIFactory.Place(reset.Rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(840f, 120f));

            var credit = UIFactory.Label(content, "BRAINROT RUN · v" + Application.version + "\nCreated by AbdouTP", 36, UITheme.Purple, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(credit.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(860f, 110f));
            var licenses = UIFactory.Label(content, "Polices : Lilita One & Fredoka (SIL Open Font License)", 26, UITheme.Gray, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(licenses.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(860f, 44f));
            _building = false;
        }

        private RectTransform RowBase(RectTransform parent, string icon, string label, ref float y)
        {
            var row = UIFactory.Panel(parent, label, new Color(0f, 0f, 0f, 0.05f), UIPaths.PanelSoft, 1.5f).rectTransform;
            UIFactory.Place(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(860f, 130f));
            var ic = UIFactory.Icon(row, "Icon", UIFactory.Sprite(UIPaths.Icon(icon)), new Vector2(76f, 76f));
            ic.color = UITheme.Purple;
            UIFactory.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(76f, 76f));
            var t = UIFactory.Label(row, label, 42, UITheme.Dark, TextAnchor.MiddleLeft, true, false);
            UIFactory.Stretch(t.rectTransform, 120f, 0f, 400f, 0f);
            y -= 148f;
            return row;
        }

        private Slider SliderRow(RectTransform parent, string icon, string label, ref float y, System.Action<float> onChange)
        {
            var row = RowBase(parent, icon, label, ref y);
            var s = UIFactory.Slider(row, "Slider", 1f, new Vector2(360f, 60f), onChange);
            UIFactory.Place(s.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(360f, 60f));
            return s;
        }

        private UIButton ToggleRow(RectTransform parent, string icon, string label, ref float y, System.Action onClick)
        {
            var row = RowBase(parent, icon, label, ref y);
            var b = UIFactory.Button(row, "Toggle", "OUI", UITheme.Green, new Vector2(200f, 96f), onClick, null, 40);
            UIFactory.Place(b.Rect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(200f, 96f));
            return b;
        }

        private UIButton SmallChoice(RectTransform row, string label, Vector2 pos, System.Action onClick)
        {
            var b = UIFactory.Button(row, label, label, UITheme.Gray, new Vector2(160f, 96f), onClick, null, 38);
            UIFactory.Place(b.Rect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), pos, new Vector2(160f, 96f));
            return b;
        }

        protected override void OnOpen() => Refresh();

        private void Refresh()
        {
            _building = true;
            var am = AudioManager.Instance;
            var d = SaveManager.Data;
            _music.value = am != null ? am.MusicVolume : d.musicVolume;
            _sfx.value = am != null ? am.SfxVolume : d.sfxVolume;
            bool muted = am != null ? am.Muted : d.muted;
            SetToggle(_mute, muted);
            SetToggle(_vibration, d.vibration);
            SetChoice(_fps30, d.targetFps <= 30);
            SetChoice(_fps60, d.targetFps > 30);
            SetChoice(_qLow, d.quality == 0);
            SetChoice(_qHigh, d.quality > 0);
            _building = false;
        }

        private static void SetToggle(UIButton b, bool on)
        {
            b.SetColor(on ? UITheme.Green : UITheme.DisabledGray);
            b.SetLabel(on ? "OUI" : "NON");
        }

        private static void SetChoice(UIButton b, bool selected) => b.SetColor(selected ? UITheme.Pink : UITheme.Gray);

        private void SetFps(int fps)
        {
            SaveManager.Data.targetFps = fps;
            SaveManager.Save();
            GameServices.ApplyPerformanceSettings();
            Refresh();
        }

        private void SetQuality(int q)
        {
            SaveManager.Data.quality = q;
            SaveManager.Save();
            GameServices.ApplyPerformanceSettings();
            Refresh();
        }

        private void OpenPrivacy()
        {
            var ads = AdManager.Instance;
            string msg = "BRAINROT RUN enregistre ta progression uniquement sur ton appareil.\n\n" +
                         "Les publicités sont facultatives (bonus) et configurées pour un public familial : " +
                         "pas de publicité personnalisée, contenu classé tout public.";
            if (ads != null && ads.PrivacyOptionsRequired)
            {
                UIPopup.Confirm(transform.parent, "CONFIDENTIALITÉ", msg + "\n\nTu peux modifier ton choix de consentement.",
                    "MODIFIER", () => ads.ShowPrivacyOptions(null), "FERMER", null, UITheme.Blue);
            }
            else
            {
                UIPopup.Info(transform.parent, "CONFIDENTIALITÉ", msg);
            }
        }

        private void AskReset()
        {
            UIPopup.Confirm(transform.parent, "RÉINITIALISER ?",
                "Toutes tes pièces, personnages, skins, missions et records seront effacés.\nCette action est définitive.",
                "EFFACER", () =>
                {
                    SaveManager.ResetAll();
                    UIToast.Show("Progression réinitialisée", UITheme.Red, 2f);
                    SceneLoader.Load(SceneNames.MainMenu);
                }, "ANNULER", null, UITheme.Red);
        }
    }
}
