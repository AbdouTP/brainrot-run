using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>Main menu: 3D character on its podium, PLAY, characters, shop, missions, daily gift, settings.</summary>
    public class MainMenuController : MonoBehaviour
    {
        private RectTransform _safe;
        private CharacterStage _stage;
        private MissionsPanel _missions;
        private DailyRewardPanel _daily;
        private SettingsPanel _settings;
        private Image _missionBadge, _dailyBadge, _shopBadge;
        private Text _name, _level, _best;
        private Image _rarity;
        private UIBar _xp;
        private bool _leaving;

        private static bool _dailyShownThisSession;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _dailyShownThisSession = false; }

        private void Start()
        {
            GameServices.EnsureInitialized();
            Time.timeScale = 1f;
            UIFactory.EnsureEventSystem();
            // started from this scene in the editor: Boot normally does this
            if (AdManager.Instance != null && !AdManager.Instance.Initialized) AdManager.Instance.Initialize(null);

            _stage = CharacterStage.Create(new Vector3(0f, 1.6f, -9.8f), new Vector3(0f, 1.1f, 0f));
            _stage.SetFocusAnchor(new Vector2(0.5f, 0.5f));

            var canvas = UIFactory.CreateCanvas("MainMenuUI", 10);
            _safe = UIFactory.SafeRoot(canvas.transform);
            BuildTopBar();
            BuildCenter();
            BuildButtons();

            _missions = UIScreen.Create<MissionsPanel>(_safe, "Missions");
            _missions.Closed = RefreshBadges;
            _daily = UIScreen.Create<DailyRewardPanel>(_safe, "DailyReward");
            _daily.Closed = RefreshBadges;
            _settings = UIScreen.Create<SettingsPanel>(_safe, "Settings");

            RefreshCharacter(false);
            RefreshProgress();
            RefreshBadges();

            Economy.CollectionChanged += OnCollectionChanged;
            MissionManager.Changed += RefreshBadges;
            DailyRewardManager.Changed += RefreshBadges;
            Economy.CoinsChanged += OnCoins;
            SaveManager.DataReset += OnDataReset;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetDuck(false);
                AudioManager.Instance.PlayMenuMusic();
            }

            if (!_dailyShownThisSession && DailyRewardManager.CanClaim)
            {
                _dailyShownThisSession = true;
                Tweener.Delay(0.7f, () => { if (this != null && _daily != null && !_leaving) _daily.Open(); }, this);
            }
        }

        private void OnDestroy()
        {
            Economy.CollectionChanged -= OnCollectionChanged;
            MissionManager.Changed -= RefreshBadges;
            DailyRewardManager.Changed -= RefreshBadges;
            Economy.CoinsChanged -= OnCoins;
            SaveManager.DataReset -= OnDataReset;
        }

        // ------------------------------------------------------------------ layout
        private void BuildTopBar()
        {
            // level badge + XP
            var lvl = UIFactory.Panel(_safe, "Level", new Color(UITheme.Dark.r, UITheme.Dark.g, UITheme.Dark.b, 0.82f), UIPaths.Pill, 1f);
            UIFactory.Place(lvl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(30f, -80f), new Vector2(330f, 100f));
            var star = UIFactory.Icon(lvl.transform, "Star", UIFactory.Sprite(UIPaths.Icon("star")), new Vector2(110f, 110f));
            star.color = UITheme.Yellow;
            UIFactory.Place(star.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30f, 4f), new Vector2(110f, 110f));
            _level = UIFactory.Label(star.transform, "1", 46, UITheme.Dark, TextAnchor.MiddleCenter, true, false);
            UIFactory.Stretch(_level.rectTransform, 10f, 14f, 10f, 4f);
            var caption = UIFactory.Label(lvl.transform, "NIVEAU", 30, Color.white, TextAnchor.UpperLeft, true, false);
            UIFactory.Stretch(caption.rectTransform, 96f, 46f, 20f, 10f);
            _xp = UIFactory.Bar(lvl.transform, "XP", new Color(1f, 1f, 1f, 0.18f), UITheme.Cyan, new Vector2(200f, 30f));
            UIFactory.Place(_xp.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f, 16f), new Vector2(205f, 30f));

            var coins = UIFactory.CoinBadge(_safe, new Vector2(290f, 100f));
            UIFactory.Place((RectTransform)coins.transform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-180f, -80f), new Vector2(290f, 100f));

            var settings = UIFactory.IconButton(_safe, "Settings", UIFactory.Sprite(UIPaths.Icon("settings")), UITheme.Purple, 120f, () => _settings.Open());
            UIFactory.Place(settings.Rect, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-90f, -80f), new Vector2(120f, 120f));

            var logo = UIFactory.Image(_safe, "Logo", UIFactory.Sprite(UIPaths.Logo), Color.white);
            logo.preserveAspect = true;
            UIFactory.Place(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(760f, 392f));
            var f = logo.gameObject.AddComponent<UIFloat>();
            f.amplitude = 10f;
            f.rotation = 1.5f;

            var bestPill = UIFactory.Panel(_safe, "Best", new Color(UITheme.Dark.r, UITheme.Dark.g, UITheme.Dark.b, 0.7f), UIPaths.Pill, 1.2f);
            UIFactory.Place(bestPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -550f), new Vector2(460f, 80f));
            var trophy = UIFactory.Icon(bestPill.transform, "Trophy", UIFactory.Sprite(UIPaths.Icon("trophy")), new Vector2(60f, 60f));
            trophy.color = UITheme.Yellow;
            UIFactory.Place(trophy.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(60f, 60f));
            _best = UIFactory.Label(bestPill.transform, "", 40, Color.white, TextAnchor.MiddleCenter, true, true);
            UIFactory.Stretch(_best.rectTransform, 80f, 4f, 24f, 2f);
        }

        private void BuildCenter()
        {
            var drag = StageDragArea.Create(_safe, new Vector2(0.15f, 0.36f), new Vector2(0.85f, 0.66f));
            drag.onTap = () => { if (_stage != null) _stage.Dance(); };

            _rarity = MenuCommon.RarityBadge(_safe, Rarity.Common, new Vector2(240f, 64f), 34);
            UIFactory.Place(_rarity.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 625f), new Vector2(240f, 64f));
            _name = UIFactory.Label(_safe, "", 66, Color.white);
            UIFactory.Place(_name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 545f), new Vector2(900f, 90f));
        }

        private void BuildButtons()
        {
            var play = UIFactory.Button(_safe, "Play", "JOUER", UITheme.Green, new Vector2(620f, 210f), Play, UIFactory.Sprite(UIPaths.Icon("play")), 96);
            UIFactory.Place(play.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 360f), new Vector2(620f, 210f));
            play.gameObject.AddComponent<UIPulse>().amount = 0.035f;

            var chars = SideButton("Characters", "character", "PERSOS", UITheme.Blue, new Vector2(-330f, 160f), () => Go(SceneNames.CharacterSelection));
            var shop = SideButton("Shop", "shop", "BOUTIQUE", UITheme.Orange, new Vector2(330f, 160f), () => Go(SceneNames.Shop));
            var missions = SideButton("Missions", "missions", "MISSIONS", UITheme.Pink, new Vector2(-110f, 160f), () => _missions.Open());
            var gift = SideButton("Daily", "gift", "CADEAU", UITheme.Gold, new Vector2(110f, 160f), () => _daily.Open());
            _missionBadge = MenuCommon.Badge(missions.transform);
            _dailyBadge = MenuCommon.Badge(gift.transform);
            _shopBadge = MenuCommon.Badge(shop.transform);
            UIAnimations.StaggerPop(chars.transform.parent, 0.03f, 0.05f);

            var credit = UIFactory.Label(_safe, "Created by AbdouTP", 30, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, false, true);
            UIFactory.Place(credit.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(600f, 44f));
        }

        private UIButton SideButton(string name, string icon, string label, Color color, Vector2 pos, System.Action onClick)
        {
            var b = UIFactory.Button(_safe, name, "", color, new Vector2(200f, 200f), onClick, UIFactory.Sprite(UIPaths.Icon(icon)), 30);
            UIFactory.Place(b.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), pos, new Vector2(200f, 200f));
            if (b.icon != null) UIFactory.Place(b.icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(104f, 104f));
            var t = UIFactory.Label(b.transform, label, 32, Color.white);
            UIFactory.Place(t.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(196f, 48f));
            b.label = t;
            return b;
        }

        // ------------------------------------------------------------------ state
        private void RefreshCharacter(bool animate)
        {
            var c = Economy.SelectedCharacter;
            if (c == null && GameDatabase.Instance != null && GameDatabase.Instance.characters.Count > 0)
                c = GameDatabase.Instance.characters[0];
            if (c == null) return;
            _stage.Show(c, Economy.GetSelectedSkin(c.id), animate);
            _name.text = c.displayName;
            MenuCommon.SetRarity(_rarity, c.rarity);
        }

        private void RefreshProgress()
        {
            _level.text = Progression.Level.ToString();
            _xp.SetValue(Progression.LevelProgress, false);
            int best = SaveManager.Data.bestScore;
            _best.text = best > 0 ? "Record : " + UIFactory.FormatNumber(best) : "Bats ton premier record !";
        }

        private void RefreshBadges()
        {
            if (_missionBadge == null) return;
            _missionBadge.gameObject.SetActive(MissionManager.HasClaimable);
            _dailyBadge.gameObject.SetActive(DailyRewardManager.CanClaim);
            _shopBadge.gameObject.SetActive(CanAffordSomething());
        }

        private static bool CanAffordSomething()
        {
            var db = GameDatabase.Instance;
            if (db == null) return false;
            foreach (var p in db.powerUps)
            {
                if (p == null) continue;
                int cost = Economy.GetUpgradeCost(p);
                if (cost > 0 && Economy.CanAfford(cost)) return true;
            }
            return db.shop != null && Economy.CanAfford(db.shop.chestPrice);
        }

        private void OnCollectionChanged() => RefreshCharacter(true);
        private void OnCoins(int _) => RefreshBadges();

        private void OnDataReset()
        {
            RefreshCharacter(true);
            RefreshProgress();
            RefreshBadges();
        }

        private void Play()
        {
            if (_leaving) return;
            Go(SceneNames.Gameplay);
        }

        private void Go(string scene)
        {
            if (_leaving || SceneLoader.IsLoading) return;
            _leaving = true;
            SceneLoader.Load(scene);
        }

        private void Update()
        {
            if (!MenuCommon.BackPressed || _leaving) return;
            if (MenuCommon.CloseTopScreen(_safe)) return;
            UIPopup.Confirm(_safe, "QUITTER ?", "Tu veux vraiment quitter BRAINROT RUN ?", "QUITTER", MenuCommon.QuitGame, "RESTER", null, UITheme.Red);
        }
    }
}
