using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Character selection: 3D preview, rarity, description, skins, unlock with coins, select.</summary>
    public class CharacterSelectionController : MonoBehaviour
    {
        private class Tile
        {
            public UIButton button;
            public Image portrait, frame, lockIcon, check;
            public Text price;
        }

        private class SkinTile
        {
            public UIButton button;
            public Image portrait, lockIcon, frame;
            public Text name, price;
        }

        private RectTransform _safe;
        private CharacterStage _stage;
        private readonly List<Tile> _tiles = new List<Tile>();
        private readonly List<SkinTile> _skinTiles = new List<SkinTile>();
        private Text _name, _description, _count;
        private Image _rarity;
        private UIButton _action;
        private int _index;
        private int _previewSkin;
        private bool _leaving;

        private List<CharacterData> Characters => GameDatabase.Instance != null ? GameDatabase.Instance.characters : new List<CharacterData>();

        private void Start()
        {
            GameServices.EnsureInitialized();
            Time.timeScale = 1f;
            UIFactory.EnsureEventSystem();
            _stage = CharacterStage.Create(new Vector3(0f, 1.2f, -9.8f), new Vector3(0f, -0.46f, 0f));
            _stage.SetFocusAnchor(new Vector2(0.5f, 0.71f));

            var canvas = UIFactory.CreateCanvas("CharacterSelectionUI", 10);
            _safe = UIFactory.SafeRoot(canvas.transform);
            MenuCommon.TopBar(_safe, "PERSONNAGES", Back, out _);
            Build();

            _index = Mathf.Max(0, GameDatabase.Instance != null ? GameDatabase.Instance.IndexOfCharacter(Economy.SelectedCharacterId) : 0);
            _previewSkin = CurrentCharacter != null ? Economy.GetSelectedSkin(CurrentCharacter.id) : 0;
            Refresh(true);
            Economy.CollectionChanged += OnCollectionChanged;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
        }

        private void OnDestroy()
        {
            Economy.CollectionChanged -= OnCollectionChanged;
        }

        private CharacterData CurrentCharacter
        {
            get
            {
                var list = Characters;
                return list.Count > 0 ? list[Mathf.Clamp(_index, 0, list.Count - 1)] : null;
            }
        }

        // ------------------------------------------------------------------ layout
        private void Build()
        {
            var drag = StageDragArea.Create(_safe, new Vector2(0.15f, 0.56f), new Vector2(0.85f, 0.88f));
            drag.onTap = () => { if (_stage != null) _stage.Dance(); };

            var prev = UIFactory.IconButton(_safe, "Prev", UIFactory.Sprite(UIPaths.Icon("arrow_left")), UITheme.Purple, 130f, () => Step(-1));
            UIFactory.Place(prev.Rect, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(95f, 1370f), new Vector2(130f, 130f));
            var next = UIFactory.IconButton(_safe, "Next", UIFactory.Sprite(UIPaths.Icon("arrow_right")), UITheme.Purple, 130f, () => Step(1));
            UIFactory.Place(next.Rect, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-95f, 1370f), new Vector2(130f, 130f));

            _count = UIFactory.Label(_safe, "", 36, Color.white, TextAnchor.MiddleCenter, true, true);
            UIFactory.Place(_count.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1690f), new Vector2(500f, 50f));

            _rarity = MenuCommon.RarityBadge(_safe, Rarity.Common, new Vector2(240f, 62f), 34);
            UIFactory.Place(_rarity.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1020f), new Vector2(240f, 62f));
            _name = UIFactory.Label(_safe, "", 70, Color.white);
            UIFactory.Place(_name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 950f), new Vector2(980f, 90f));
            var descBg = UIFactory.Panel(_safe, "Description", new Color(UITheme.Dark.r, UITheme.Dark.g, UITheme.Dark.b, 0.55f), UIPaths.PanelSoft, 1.4f);
            UIFactory.Place(descBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 855f), new Vector2(960f, 96f));
            _description = UIFactory.Label(descBg.transform, "", 34, Color.white, TextAnchor.MiddleCenter, false, false);
            UIFactory.Stretch(_description.rectTransform, 24f, 6f, 24f, 6f);

            for (int i = 0; i < 2; i++)
            {
                int captured = i;
                var st = new SkinTile();
                st.button = UIFactory.Button(_safe, "Skin" + i, "", Color.white, new Vector2(440f, 150f), () => PreviewSkin(captured), null, 30);
                UIFactory.Place(st.button.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(i == 0 ? -230f : 230f, 725f), new Vector2(440f, 150f));
                st.frame = UIFactory.Image(st.button.transform, "Selected", UIFactory.Sprite(UIPaths.Icon("check")), UITheme.Green);
                UIFactory.Place(st.frame.rectTransform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-30f, 30f), new Vector2(50f, 50f));
                st.portrait = UIFactory.Icon(st.button.transform, "Portrait", null, new Vector2(120f, 120f));
                UIFactory.Place(st.portrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(120f, 120f));
                st.name = UIFactory.Label(st.button.transform, "", 34, UITheme.Dark, TextAnchor.MiddleLeft, true, false);
                UIFactory.Stretch(st.name.rectTransform, 150f, 64f, 16f, 14f);
                st.price = UIFactory.Label(st.button.transform, "", 32, UITheme.Purple, TextAnchor.MiddleLeft, false, false);
                UIFactory.Stretch(st.price.rectTransform, 150f, 14f, 16f, 80f);
                st.lockIcon = UIFactory.Icon(st.button.transform, "Lock", UIFactory.Sprite(UIPaths.Icon("lock")), new Vector2(54f, 54f));
                st.lockIcon.color = UITheme.DisabledGray;
                UIFactory.Place(st.lockIcon.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-30f, -30f), new Vector2(54f, 54f));
                _skinTiles.Add(st);
            }

            _action = UIFactory.Button(_safe, "Action", "CHOISIR", UITheme.Green, new Vector2(680f, 150f), OnAction, null, 56);
            UIFactory.Place(_action.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 550f), new Vector2(680f, 150f));

            var list = Characters;
            for (int i = 0; i < list.Count; i++)
            {
                int captured = i;
                int col = i % 4, row = i / 4;
                var c = list[i];
                var t = new Tile();
                t.button = UIFactory.Button(_safe, "Char_" + c.id, "", Color.white, new Vector2(232f, 196f), () => Select(captured), null, 30);
                UIFactory.Place(t.button.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-378f + col * 252f, 345f - row * 216f), new Vector2(232f, 196f));
                t.frame = UIFactory.Image(t.button.transform, "RarityGlow", UIFactory.Sprite(UIPaths.ButtonCircle), RarityUtil.Color(c.rarity) * new Color(1f, 1f, 1f, 0.45f));
                UIFactory.Place(t.frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(160f, 160f));
                t.portrait = UIFactory.Icon(t.button.transform, "Portrait", null, new Vector2(150f, 150f));
                UIFactory.Place(t.portrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(150f, 150f));
                t.price = UIFactory.Label(t.button.transform, "", 30, UITheme.Gold, TextAnchor.MiddleCenter, true, true);
                UIFactory.Place(t.price.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(220f, 42f));
                t.lockIcon = UIFactory.Icon(t.button.transform, "Lock", UIFactory.Sprite(UIPaths.Icon("lock")), new Vector2(56f, 56f));
                t.lockIcon.color = UITheme.Dark;
                UIFactory.Place(t.lockIcon.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-30f, -30f), new Vector2(56f, 56f));
                t.check = UIFactory.Icon(t.button.transform, "Check", UIFactory.Sprite(UIPaths.Icon("check")), new Vector2(60f, 60f));
                t.check.color = UITheme.Green;
                UIFactory.Place(t.check.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-30f, -30f), new Vector2(60f, 60f));
                _tiles.Add(t);
            }
        }

        private static Sprite Portrait(CharacterData c, int skin)
        {
            var s = c.GetSkin(skin);
            if (s != null && s.icon != null) return s.icon;
            return UIFactory.Sprite(UIPaths.Character(c.id, s != null ? s.id : "classic"));
        }

        // ------------------------------------------------------------------ state
        private void Refresh(bool showModel)
        {
            var c = CurrentCharacter;
            if (c == null) return;
            bool unlocked = Economy.IsCharacterUnlocked(c.id);
            _previewSkin = Mathf.Clamp(_previewSkin, 0, Mathf.Max(0, c.skins.Count - 1));
            if (showModel) _stage.Show(c, _previewSkin, true);
            _name.text = c.displayName;
            _description.text = c.description;
            MenuCommon.SetRarity(_rarity, c.rarity);
            _count.text = Economy.UnlockedCount + " / " + Characters.Count + " débloqués";

            // grid
            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i];
                var ch = Characters[i];
                bool owned = Economy.IsCharacterUnlocked(ch.id);
                bool selected = ch.id == Economy.SelectedCharacterId;
                t.portrait.sprite = Portrait(ch, Economy.GetSelectedSkin(ch.id));
                t.portrait.color = owned ? Color.white : new Color(0.35f, 0.32f, 0.45f, 1f);
                t.lockIcon.gameObject.SetActive(!owned);
                t.check.gameObject.SetActive(selected);
                t.price.text = owned ? "" : UIFactory.FormatNumber(ch.price);
                t.button.SetColor(i == _index ? UITheme.Yellow : Color.white);
                t.button.transform.localScale = i == _index ? Vector3.one * 1.06f : Vector3.one;
            }

            // skins
            for (int i = 0; i < _skinTiles.Count; i++)
            {
                var st = _skinTiles[i];
                bool exists = i < c.skins.Count;
                st.button.gameObject.SetActive(exists);
                if (!exists) continue;
                var skin = c.skins[i];
                bool skinOwned = Economy.IsSkinUnlocked(c.id, i);
                st.portrait.sprite = Portrait(c, i);
                st.name.text = skin.displayName;
                st.price.text = skinOwned
                    ? (unlocked && Economy.GetSelectedSkin(c.id) == i ? "Équipé" : "Disponible")
                    : UIFactory.FormatNumber(skin.price) + " pièces";
                st.lockIcon.gameObject.SetActive(!skinOwned);
                st.frame.gameObject.SetActive(i == _previewSkin);
                st.button.SetColor(i == _previewSkin ? UITheme.Yellow : Color.white);
            }

            // action button
            var previewSkin = c.GetSkin(_previewSkin);
            if (!unlocked)
            {
                _action.SetLabel("DÉBLOQUER · " + UIFactory.FormatNumber(c.price));
                _action.SetColor(UITheme.Gold);
                _action.SetInteractable(true);
            }
            else if (!Economy.IsSkinUnlocked(c.id, _previewSkin))
            {
                _action.SetLabel("ACHETER LE SKIN · " + UIFactory.FormatNumber(previewSkin != null ? previewSkin.price : 0));
                _action.SetColor(UITheme.Pink);
                _action.SetInteractable(true);
            }
            else if (Economy.SelectedCharacterId == c.id && Economy.GetSelectedSkin(c.id) == _previewSkin)
            {
                _action.SetLabel("SÉLECTIONNÉ");
                _action.SetColor(UITheme.DisabledGray);
                _action.SetInteractable(true);
            }
            else
            {
                _action.SetLabel("CHOISIR");
                _action.SetColor(UITheme.Green);
                _action.SetInteractable(true);
            }
        }

        private void Step(int dir)
        {
            int n = Characters.Count;
            if (n == 0) return;
            Select(((_index + dir) % n + n) % n);
        }

        private void Select(int index)
        {
            if (index == _index) { _stage.Dance(); return; }
            _index = index;
            var c = CurrentCharacter;
            _previewSkin = c != null ? Economy.GetSelectedSkin(c.id) : 0;
            Refresh(true);
            AudioManager.PlayVoice(c);
        }

        private void PreviewSkin(int index)
        {
            var c = CurrentCharacter;
            if (c == null || index >= c.skins.Count) return;
            _previewSkin = index;
            _stage.Show(c, index, true);
            Refresh(false);
        }

        private void OnAction()
        {
            var c = CurrentCharacter;
            if (c == null) return;
            if (!Economy.IsCharacterUnlocked(c.id))
            {
                if (!Economy.CanAfford(c.price))
                {
                    NotEnough(c.price);
                    return;
                }
                UIPopup.Confirm(_safe, "DÉBLOQUER ?", "Débloquer " + c.displayName + " pour " + UIFactory.FormatNumber(c.price) + " pièces ?",
                    "OUI", () =>
                    {
                        if (!Economy.TryUnlockCharacter(c)) { NotEnough(c.price); return; }
                        Economy.SelectCharacter(c.id);
                        Celebrate(c.displayName + " débloqué !");
                    }, "NON", null, UITheme.Gold);
                return;
            }
            if (!Economy.IsSkinUnlocked(c.id, _previewSkin))
            {
                var skin = c.GetSkin(_previewSkin);
                int price = skin != null ? skin.price : 0;
                if (!Economy.CanAfford(price))
                {
                    NotEnough(price);
                    return;
                }
                int skinIndex = _previewSkin;
                UIPopup.Confirm(_safe, "NOUVEAU SKIN", "Acheter « " + (skin != null ? skin.displayName : "") + " » pour " + UIFactory.FormatNumber(price) + " pièces ?",
                    "OUI", () =>
                    {
                        if (!Economy.TryBuySkin(c, skinIndex)) { NotEnough(price); return; }
                        Economy.SelectCharacter(c.id);
                        Economy.SelectSkin(c.id, skinIndex);
                        Celebrate("Skin débloqué !");
                    }, "NON", null, UITheme.Pink);
                return;
            }
            if (Economy.SelectedCharacterId == c.id && Economy.GetSelectedSkin(c.id) == _previewSkin)
            {
                _stage.Dance();
                return;
            }
            Economy.SelectCharacter(c.id);
            Economy.SelectSkin(c.id, _previewSkin);
            AudioManager.Play("reward", 0.7f);
            UIToast.Show(c.displayName + " est prêt à courir !", UITheme.Green, 1.6f);
            _stage.Dance();
        }

        private void Celebrate(string message)
        {
            AudioManager.Play("purchase");
            UIConfetti.Burst(_safe, new Vector2(0f, 400f), 80);
            UIToast.Show(message, UITheme.Gold, 2f);
            Haptics.Medium();
            if (_stage != null) _stage.Dance();
        }

        private void NotEnough(int price)
        {
            int missing = Mathf.Max(0, price - Economy.Coins);
            AudioManager.Play("error");
            _action.Shake();
            UIToast.Show("Il te manque " + UIFactory.FormatNumber(missing) + " pièces", UITheme.Red, 1.8f);
        }

        private void OnCollectionChanged() => Refresh(false);

        private void Back()
        {
            if (_leaving) return;
            _leaving = true;
            SceneLoader.Load(SceneNames.MainMenu);
        }

        private void Update()
        {
            if (!MenuCommon.BackPressed || _leaving) return;
            if (MenuCommon.CloseTopScreen(_safe)) return;
            Back();
        }
    }
}
