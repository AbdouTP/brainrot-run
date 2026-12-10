using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BrainrotRun
{
    /// <summary>
    /// Shop (COINS only by default): power-up upgrades, skins, mystery chest, free coins (optional ad).
    /// Real-money packs appear only when enabled in ShopConfig AND the store (Google Play Billing) is ready.
    /// </summary>
    public class ShopController : MonoBehaviour
    {
        private enum Tab { Bonus = 0, Skins = 1, Chest = 2, Coins = 3 }

        private class UpgradeRow
        {
            public PowerUpData data;
            public Text level, duration;
            public Image[] pips;
            public UIButton buy;
        }

        private class SkinRow
        {
            public CharacterData character;
            public int skin;
            public UIButton action;
            public Text status;
        }

        private RectTransform _safe;
        private readonly RectTransform[] _pages = new RectTransform[4];
        private readonly UIButton[] _tabs = new UIButton[4];
        private readonly List<UpgradeRow> _upgrades = new List<UpgradeRow>();
        private readonly List<SkinRow> _skins = new List<SkinRow>();
        private UIButton _chestButton, _freeCoins;
        private RectTransform _chestIcon;
        private Text _freeInfo;
        private RectTransform _productList;
        private Text _storeInfo;
        private Tab _tab;
        private bool _leaving, _opening;

        private static readonly string[] TabNames = { "BONUS", "SKINS", "COFFRE", "PIÈCES" };
        private static readonly string[] TabIcons = { "bolt", "skin", "gift", "plus" };

        private ShopConfig Shop => GameDatabase.Instance != null ? GameDatabase.Instance.shop : null;

        private void Start()
        {
            GameServices.EnsureInitialized();
            Time.timeScale = 1f;
            UIFactory.EnsureEventSystem();
            BuildBackdrop();
            var canvas = UIFactory.CreateCanvas("ShopUI", 10);
            _safe = UIFactory.SafeRoot(canvas.transform);
            MenuCommon.TopBar(_safe, "BOUTIQUE", Back, out _);
            BuildTabs();
            BuildBonusPage();
            BuildSkinsPage();
            BuildChestPage();
            BuildCoinsPage();
            ShowTab(Tab.Bonus);
            Economy.CoinsChanged += OnCoins;
            Economy.CollectionChanged += RefreshAll;
            StoreManager.StateChanged += RefreshProducts;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
        }

        private void OnDestroy()
        {
            Economy.CoinsChanged -= OnCoins;
            Economy.CollectionChanged -= RefreshAll;
            StoreManager.StateChanged -= RefreshProducts;
        }

        private void BuildBackdrop()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UITheme.DeepPurple;
            var bgCanvas = UIFactory.CreateCanvas("ShopBackground", 0);
            var bg = UIFactory.Image(bgCanvas.transform, "Background", UIFactory.Sprite(UIPaths.MenuBackground), Color.white);
            UIFactory.Stretch(bg.rectTransform);
            var pattern = UIFactory.Image(bgCanvas.transform, "Pattern", UIFactory.Sprite(UIPaths.Pattern), new Color(1f, 1f, 1f, 0.12f));
            pattern.type = Image.Type.Tiled;
            UIFactory.Stretch(pattern.rectTransform);
        }

        // ------------------------------------------------------------------ tabs
        private void BuildTabs()
        {
            for (int i = 0; i < 4; i++)
            {
                int captured = i;
                var b = UIFactory.Button(_safe, "Tab" + i, TabNames[i], UITheme.Purple, new Vector2(245f, 120f), () => ShowTab((Tab)captured),
                    UIFactory.Sprite(UIPaths.Icon(TabIcons[i])), 34);
                UIFactory.Place(b.Rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-390f + i * 260f, -215f), new Vector2(245f, 120f));
                _tabs[i] = b;
                var page = UIFactory.Rect("Page" + i, _safe);
                UIFactory.Stretch(page, 30f, 30f, 30f, 360f);
                _pages[i] = page;
            }
        }

        private void ShowTab(Tab tab)
        {
            _tab = tab;
            for (int i = 0; i < 4; i++)
            {
                bool on = i == (int)tab;
                _pages[i].gameObject.SetActive(on);
                _tabs[i].SetColor(on ? UITheme.Pink : UITheme.Purple);
                _tabs[i].transform.localScale = on ? Vector3.one * 1.05f : Vector3.one;
            }
            RefreshAll();
            var content = _pages[(int)tab].GetComponentInChildren<ScrollRect>();
            if (content != null) UIAnimations.StaggerPop(content.content, 0.04f, 0.02f);
        }

        private RectTransform ScrollPage(Tab tab)
        {
            var scroll = UIFactory.ScrollList(_pages[(int)tab], "Scroll", true, out var content);
            UIFactory.Stretch((RectTransform)scroll.transform);
            UIFactory.VerticalLayout(content, 22f, new RectOffset(0, 0, 10, 40));
            return content;
        }

        // ------------------------------------------------------------------ bonus page
        private void BuildBonusPage()
        {
            var content = ScrollPage(Tab.Bonus);
            var db = GameDatabase.Instance;
            if (db == null) return;
            foreach (var p in db.powerUps)
            {
                if (p == null) continue;
                var row = new UpgradeRow { data = p };
                var bg = UIFactory.Panel(content, p.displayName, UITheme.PanelTint, UIPaths.Panel, 1.6f);
                UIFactory.LayoutSize(bg, 300f);
                var iconBg = UIFactory.Image(bg.transform, "IconBg", UIFactory.Sprite(UIPaths.ButtonCircle), p.color);
                UIFactory.Place(iconBg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 10f), new Vector2(190f, 190f));
                var icon = UIFactory.Icon(iconBg.transform, "Icon", p.icon != null ? p.icon : UIFactory.Sprite(UIPaths.PowerUp(p.type)), new Vector2(160f, 160f));
                UIFactory.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, 160f));
                var name = UIFactory.Label(bg.transform, p.displayName, 50, UITheme.Dark, TextAnchor.UpperLeft, true, false);
                UIFactory.Stretch(name.rectTransform, 240f, 200f, 300f, 26f);
                var desc = UIFactory.Label(bg.transform, p.description, 32, UITheme.Dark, TextAnchor.UpperLeft, false, false);
                UIFactory.Stretch(desc.rectTransform, 240f, 120f, 300f, 92f);
                row.duration = UIFactory.Label(bg.transform, "", 32, UITheme.Purple, TextAnchor.MiddleLeft, true, false);
                UIFactory.Stretch(row.duration.rectTransform, 240f, 76f, 300f, 172f);
                row.pips = new Image[Mathf.Max(1, p.MaxLevel)];
                for (int i = 0; i < row.pips.Length; i++)
                {
                    var pip = UIFactory.Panel(bg.transform, "Pip" + i, UITheme.Gray, UIPaths.Pill, 3f);
                    UIFactory.Place(pip.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(240f + i * 62f, 30f), new Vector2(54f, 30f));
                    row.pips[i] = pip;
                }
                row.level = UIFactory.Label(bg.transform, "", 34, UITheme.Purple, TextAnchor.MiddleRight, true, false);
                UIFactory.Place(row.level.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -26f), new Vector2(240f, 50f));
                var captured = row;
                row.buy = UIFactory.Button(bg.transform, "Upgrade", "", UITheme.Green, new Vector2(250f, 120f), () => Upgrade(captured), UIFactory.Sprite(UIPaths.IconCoin), 40);
                UIFactory.Place(row.buy.Rect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-26f, 30f), new Vector2(250f, 120f));
                _upgrades.Add(row);
            }
        }

        private void Upgrade(UpgradeRow row)
        {
            int cost = Economy.GetUpgradeCost(row.data);
            if (cost < 0) return;
            if (!Economy.TryUpgradePowerUp(row.data))
            {
                NotEnough(cost, row.buy);
                return;
            }
            AudioManager.Play("purchase");
            Tweener.Punch(row.buy.transform.parent, 0.06f, 0.35f);
            UIToast.Show(row.data.displayName + " amélioré !", UITheme.Green, 1.4f);
            Haptics.Light();
        }

        // ------------------------------------------------------------------ skins page
        private void BuildSkinsPage()
        {
            var content = ScrollPage(Tab.Skins);
            var db = GameDatabase.Instance;
            if (db == null) return;
            foreach (var c in db.characters)
            {
                if (c == null) continue;
                for (int s = 1; s < c.skins.Count; s++)
                {
                    var skin = c.skins[s];
                    var row = new SkinRow { character = c, skin = s };
                    var bg = UIFactory.Panel(content, c.id + "_" + skin.id, UITheme.PanelTint, UIPaths.Panel, 1.6f);
                    UIFactory.LayoutSize(bg, 230f);
                    var glow = UIFactory.Image(bg.transform, "Glow", UIFactory.Sprite(UIPaths.ButtonCircle), RarityUtil.Color(c.rarity) * new Color(1f, 1f, 1f, 0.4f));
                    UIFactory.Place(glow.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(180f, 180f));
                    var portrait = UIFactory.Icon(bg.transform, "Portrait",
                        skin.icon != null ? skin.icon : UIFactory.Sprite(UIPaths.Character(c.id, skin.id)), new Vector2(180f, 180f));
                    UIFactory.Place(portrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(180f, 180f));
                    var name = UIFactory.Label(bg.transform, skin.displayName, 46, UITheme.Dark, TextAnchor.UpperLeft, true, false);
                    UIFactory.Stretch(name.rectTransform, 230f, 120f, 300f, 30f);
                    var who = UIFactory.Label(bg.transform, c.displayName, 32, UITheme.Purple, TextAnchor.UpperLeft, false, false);
                    UIFactory.Stretch(who.rectTransform, 230f, 70f, 300f, 100f);
                    row.status = UIFactory.Label(bg.transform, "", 30, UITheme.DisabledGray, TextAnchor.UpperLeft, false, false);
                    UIFactory.Stretch(row.status.rectTransform, 230f, 20f, 300f, 150f);
                    var captured = row;
                    row.action = UIFactory.Button(bg.transform, "Action", "", UITheme.Green, new Vector2(250f, 120f), () => SkinAction(captured), null, 38);
                    UIFactory.Place(row.action.Rect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(250f, 120f));
                    _skins.Add(row);
                }
            }
        }

        private void SkinAction(SkinRow row)
        {
            var c = row.character;
            if (!Economy.IsCharacterUnlocked(c.id))
            {
                AudioManager.Play("error");
                row.action.Shake();
                UIToast.Show("Débloque d'abord " + c.displayName + " !", UITheme.Red, 1.8f);
                return;
            }
            if (!Economy.IsSkinUnlocked(c.id, row.skin))
            {
                int price = c.skins[row.skin].price;
                if (!Economy.CanAfford(price)) { NotEnough(price, row.action); return; }
                UIPopup.Confirm(_safe, "NOUVEAU SKIN", "Acheter « " + c.skins[row.skin].displayName + " » pour " + UIFactory.FormatNumber(price) + " pièces ?",
                    "OUI", () =>
                    {
                        if (!Economy.TryBuySkin(c, row.skin)) { NotEnough(price, row.action); return; }
                        Economy.SelectSkin(c.id, row.skin);
                        AudioManager.Play("purchase");
                        UIConfetti.Burst(_safe, Vector2.zero, 60);
                        UIToast.Show("Skin débloqué et équipé !", UITheme.Gold, 1.8f);
                    }, "NON", null, UITheme.Pink);
                return;
            }
            bool equipped = Economy.GetSelectedSkin(c.id) == row.skin;
            Economy.SelectSkin(c.id, equipped ? 0 : row.skin);
            UIToast.Show(equipped ? "Skin classique équipé" : "Skin équipé !", UITheme.Green, 1.3f);
        }

        // ------------------------------------------------------------------ chest page
        private void BuildChestPage()
        {
            var page = _pages[(int)Tab.Chest];
            var card = UIFactory.Panel(page, "ChestCard", UITheme.PanelTint, UIPaths.Panel, 1f);
            UIFactory.Stretch(card.rectTransform, 0f, 40f, 0f, 20f);
            var rays = UIFactory.Image(card.transform, "Rays", UIFactory.Sprite(UIPaths.Rays), new Color(1f, 0.85f, 0.3f, 0.5f));
            UIFactory.Place(rays.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -360f), new Vector2(760f, 760f));
            rays.gameObject.AddComponent<UISpin>().speed = 20f;
            var chest = UIFactory.Icon(card.transform, "Chest", UIFactory.Sprite(UIPaths.IconChest), new Vector2(460f, 460f));
            UIFactory.Place(chest.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -360f), new Vector2(460f, 460f));
            chest.gameObject.AddComponent<UIFloat>();
            _chestIcon = chest.rectTransform;
            var title = UIFactory.Label(card.transform, "COFFRE MYSTÈRE", 64, UITheme.Purple, TextAnchor.MiddleCenter, true, false);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -660f), new Vector2(900f, 90f));
            var shop = Shop;
            string contents = shop != null
                ? "Contient " + UIFactory.FormatNumber(shop.chestMinCoins) + " à " + UIFactory.FormatNumber(shop.chestMaxCoins) + " pièces\nou un skin de tes personnages (" + Mathf.RoundToInt(shop.chestSkinChance * 100f) + " % de chance).\nPayé uniquement avec des pièces du jeu."
                : "";
            var desc = UIFactory.Label(card.transform, contents, 36, UITheme.Dark, TextAnchor.MiddleCenter, false, false);
            UIFactory.Place(desc.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -800f), new Vector2(880f, 180f));
            _chestButton = UIFactory.Button(card.transform, "Open", "OUVRIR · " + UIFactory.FormatNumber(shop != null ? shop.chestPrice : 0), UITheme.Gold,
                new Vector2(620f, 170f), OpenChest, UIFactory.Sprite(UIPaths.IconCoin), 58);
            UIFactory.Place(_chestButton.Rect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(620f, 170f));
        }

        private void OpenChest()
        {
            var shop = Shop;
            if (shop == null || _opening) return;
            if (!Economy.CanAfford(shop.chestPrice)) { NotEnough(shop.chestPrice, _chestButton); return; }
            if (!Economy.TrySpend(shop.chestPrice)) return;
            _opening = true;
            _chestButton.SetInteractable(false);
            AudioManager.Play("whoosh");
            Vector2 basePos = _chestIcon.anchoredPosition;
            Tweener.Value(0f, 1f, 1.1f, v =>
            {
                if (_chestIcon == null) return;
                _chestIcon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(v * 40f) * 10f * v);
                _chestIcon.localScale = Vector3.one * (1f + v * 0.15f);
            }, Ease.Linear, () =>
            {
                if (this == null) return;
                _chestIcon.localRotation = Quaternion.identity;
                _chestIcon.localScale = Vector3.one;
                GiveChestReward(shop);
                _opening = false;
                _chestButton.SetInteractable(true);
            }, 0f, this);
        }

        private void GiveChestReward(ShopConfig shop)
        {
            // candidate skins: not owned, character owned
            var candidates = new List<KeyValuePair<CharacterData, int>>();
            var db = GameDatabase.Instance;
            if (db != null)
                foreach (var c in db.characters)
                {
                    if (c == null || !Economy.IsCharacterUnlocked(c.id)) continue;
                    for (int s = 1; s < c.skins.Count; s++)
                        if (!Economy.IsSkinUnlocked(c.id, s)) candidates.Add(new KeyValuePair<CharacterData, int>(c, s));
                }
            UIConfetti.Burst(_safe, new Vector2(0f, 300f), 90);
            AudioManager.Play("reward");
            Haptics.Medium();
            if (candidates.Count > 0 && Random.value < shop.chestSkinChance)
            {
                var pick = candidates[Random.Range(0, candidates.Count)];
                Economy.GrantSkin(pick.Key.id, pick.Value);
                UIPopup.Info(_safe, "SKIN GAGNÉ !", "« " + pick.Key.skins[pick.Value].displayName + " » pour " + pick.Key.displayName +
                                                   "\nÉquipe-le dans l'onglet SKINS.");
            }
            else
            {
                int coins = Random.Range(shop.chestMinCoins, shop.chestMaxCoins + 1);
                coins = Mathf.RoundToInt(coins / 10f) * 10;
                Economy.AddCoins(coins);
                UIPopup.Info(_safe, "BRAVO !", "Tu gagnes " + UIFactory.FormatNumber(coins) + " pièces !");
            }
        }

        // ------------------------------------------------------------------ coins page
        private void BuildCoinsPage()
        {
            var content = ScrollPage(Tab.Coins);
            var shop = Shop;

            var free = UIFactory.Panel(content, "FreeCoins", UITheme.PanelTint, UIPaths.Panel, 1.6f);
            UIFactory.LayoutSize(free, 330f);
            var pile = UIFactory.Icon(free.transform, "Pile", UIFactory.Sprite(UIPaths.IconCoinPile), new Vector2(200f, 200f));
            UIFactory.Place(pile.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 10f), new Vector2(200f, 200f));
            var t = UIFactory.Label(free.transform, "PIÈCES GRATUITES", 48, UITheme.Dark, TextAnchor.UpperLeft, true, false);
            UIFactory.Stretch(t.rectTransform, 250f, 220f, 30f, 30f);
            var d = UIFactory.Label(free.transform, "+" + UIFactory.FormatNumber(shop != null ? shop.freeCoinsAmount : 0) + " pièces contre une courte publicité facultative.", 32, UITheme.Dark, TextAnchor.UpperLeft, false, false);
            UIFactory.Stretch(d.rectTransform, 250f, 130f, 30f, 100f);
            _freeInfo = UIFactory.Label(free.transform, "", 30, UITheme.Purple, TextAnchor.MiddleLeft, false, false);
            UIFactory.Stretch(_freeInfo.rectTransform, 250f, 30f, 330f, 220f);
            _freeCoins = UIFactory.Button(free.transform, "Watch", "REGARDER", UITheme.Green, new Vector2(290f, 120f), WatchFreeCoins, UIFactory.Sprite(UIPaths.Icon("video")), 38);
            UIFactory.Place(_freeCoins.Rect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-26f, 26f), new Vector2(290f, 120f));

            var tips = UIFactory.Panel(content, "Tips", UITheme.PanelTint, UIPaths.Panel, 1.6f);
            UIFactory.LayoutSize(tips, 300f);
            var tipText = UIFactory.Label(tips.transform,
                "Gagne des pièces en courant, avec les missions du jour, le cadeau quotidien et en montant de niveau !",
                38, UITheme.Dark, TextAnchor.MiddleCenter, false, false);
            UIFactory.Stretch(tipText.rectTransform, 40f, 20f, 40f, 20f);

            if (shop != null && shop.enableRealMoneyPurchases)
            {
                var header = UIFactory.Label(content, "PACKS (achat intégré)", 44, Color.white, TextAnchor.MiddleCenter, true, true);
                UIFactory.LayoutSize(header, 80f);
                _storeInfo = UIFactory.Label(content, "", 32, Color.white, TextAnchor.MiddleCenter, false, true);
                UIFactory.LayoutSize(_storeInfo, 60f);
                var listRt = UIFactory.Rect("Products", content);
                UIFactory.VerticalLayout(listRt, 20f);
                var fitter = listRt.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                _productList = listRt;
                foreach (var p in shop.products)
                {
                    var product = p;
                    var bg = UIFactory.Panel(listRt, p.productId, UITheme.PanelTint, UIPaths.Panel, 1.6f);
                    UIFactory.LayoutSize(bg, 200f);
                    var icon = UIFactory.Icon(bg.transform, "Icon", UIFactory.Sprite(p.removesAds ? UIPaths.Icon("crown") : UIPaths.IconCoinPile), new Vector2(150f, 150f));
                    UIFactory.Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(150f, 150f));
                    var title = UIFactory.Label(bg.transform, p.title, 42, UITheme.Dark, TextAnchor.MiddleLeft, true, false);
                    UIFactory.Stretch(title.rectTransform, 200f, 20f, 300f, 20f);
                    var buy = UIFactory.Button(bg.transform, "Buy", StoreManager.GetPrice(p), UITheme.Blue, new Vector2(250f, 120f), () => Buy(product), null, 40);
                    UIFactory.Place(buy.Rect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(250f, 120f));
                }
                var restore = UIFactory.Button(content, "Restore", "RESTAURER MES ACHATS", UITheme.Purple, new Vector2(700f, 110f), Restore, null, 36);
                UIFactory.LayoutSize(restore, 110f);
            }
        }

        private void WatchFreeCoins()
        {
            var ads = AdManager.Instance;
            var shop = Shop;
            if (ads == null || shop == null) return;
            if (FreeCoinsLeft() <= 0) { UIToast.Show("Reviens demain pour plus de pièces gratuites !", UITheme.Purple, 1.8f); return; }
            if (!ads.IsRewardedAvailable(AdPlacements.FreeCoins)) { UIToast.Show(ads.UnavailableReason(AdPlacements.FreeCoins), UITheme.Red, 1.8f); return; }
            _freeCoins.SetInteractable(false);
            ads.ShowRewarded(AdPlacements.FreeCoins, () =>
            {
                var data = SaveManager.Data;
                if (data.freeCoinsDate != DateUtil.TodayKey) { data.freeCoinsDate = DateUtil.TodayKey; data.freeCoinsCount = 0; }
                data.freeCoinsCount++;
                SaveManager.Save();
                Economy.AddCoins(shop.freeCoinsAmount);
                AudioManager.Play("reward");
                UIToast.Show("+" + UIFactory.FormatNumber(shop.freeCoinsAmount) + " pièces !", UITheme.Gold, 1.6f);
                if (this != null) RefreshAll();
            }, () =>
            {
                UIToast.Show("Publicité non terminée : pas de récompense.", UITheme.Red, 1.6f);
                if (this != null) RefreshAll();
            });
        }

        private int FreeCoinsLeft()
        {
            var shop = Shop;
            if (shop == null) return 0;
            var data = SaveManager.Data;
            int used = data.freeCoinsDate == DateUtil.TodayKey ? data.freeCoinsCount : 0;
            return Mathf.Max(0, shop.freeCoinsPerDay - used);
        }

        private void Buy(ShopProduct p)
        {
            StoreManager.Purchase(p, result =>
            {
                switch (result)
                {
                    case PurchaseResult.Success:
                        AudioManager.Play("purchase");
                        UIToast.Show("Merci ! Achat validé.", UITheme.Green, 2f);
                        break;
                    case PurchaseResult.Cancelled:
                        UIToast.Show("Achat annulé", UITheme.Purple, 1.5f);
                        break;
                    case PurchaseResult.NotAvailable:
                        UIToast.Show("Boutique Google Play indisponible", UITheme.Red, 1.8f);
                        break;
                    default:
                        UIToast.Show("L'achat a échoué", UITheme.Red, 1.8f);
                        break;
                }
            });
        }

        private void Restore()
        {
            StoreManager.Restore(ok => UIToast.Show(ok ? "Achats restaurés" : "Restauration impossible", ok ? UITheme.Green : UITheme.Red, 1.8f));
        }

        // ------------------------------------------------------------------ refresh
        private void OnCoins(int _) => RefreshAll();

        private void RefreshAll()
        {
            foreach (var row in _upgrades)
            {
                int level = Economy.GetPowerUpLevel(row.data.type);
                int cost = Economy.GetUpgradeCost(row.data);
                row.level.text = "NIV. " + level + "/" + row.data.MaxLevel;
                float now = row.data.DurationAtLevel(level);
                row.duration.text = cost >= 0
                    ? "Durée : " + now.ToString("0.#") + " s  →  " + row.data.DurationAtLevel(level + 1).ToString("0.#") + " s"
                    : "Durée : " + now.ToString("0.#") + " s (maximum)";
                for (int i = 0; i < row.pips.Length; i++) row.pips[i].color = i < level ? row.data.color : UITheme.Gray;
                if (cost < 0)
                {
                    row.buy.SetLabel("MAX");
                    if (row.buy.icon != null) row.buy.icon.gameObject.SetActive(false);
                    row.buy.SetColor(UITheme.DisabledGray);
                    row.buy.SetInteractable(false);
                }
                else
                {
                    row.buy.SetLabel(UIFactory.FormatNumber(cost));
                    if (row.buy.icon != null) row.buy.icon.gameObject.SetActive(true);
                    row.buy.SetInteractable(true); // tapping without enough coins explains what is missing
                    row.buy.SetColor(Economy.CanAfford(cost) ? UITheme.Green : UITheme.DisabledGray);
                }
            }

            foreach (var row in _skins)
            {
                var c = row.character;
                bool charOwned = Economy.IsCharacterUnlocked(c.id);
                bool owned = Economy.IsSkinUnlocked(c.id, row.skin);
                bool equipped = owned && Economy.GetSelectedSkin(c.id) == row.skin;
                if (!charOwned)
                {
                    row.action.SetLabel(UIFactory.FormatNumber(c.skins[row.skin].price));
                    row.action.SetInteractable(true);
                    row.action.SetColor(UITheme.DisabledGray);
                    row.status.text = "Personnage verrouillé";
                }
                else if (!owned)
                {
                    int price = c.skins[row.skin].price;
                    row.action.SetLabel(UIFactory.FormatNumber(price));
                    row.action.SetInteractable(true);
                    row.action.SetColor(Economy.CanAfford(price) ? UITheme.Pink : UITheme.DisabledGray);
                    row.status.text = "À débloquer";
                }
                else
                {
                    row.action.SetLabel(equipped ? "ÉQUIPÉ" : "ÉQUIPER");
                    row.action.SetColor(equipped ? UITheme.DisabledGray : UITheme.Green);
                    row.action.SetInteractable(true);
                    row.status.text = equipped ? "Équipé (touche pour retirer)" : "Possédé";
                }
            }

            var shop = Shop;
            if (_chestButton != null && shop != null && !_opening)
            {
                _chestButton.SetInteractable(true);
                _chestButton.SetColor(Economy.CanAfford(shop.chestPrice) ? UITheme.Gold : UITheme.DisabledGray);
            }

            if (_freeCoins != null)
            {
                int left = FreeCoinsLeft();
                var ads = AdManager.Instance;
                bool ready = ads != null && ads.IsRewardedAvailable(AdPlacements.FreeCoins);
                _freeCoins.SetInteractable(true); // a tap explains why when it is not available
                _freeCoins.SetColor(left > 0 && ready ? UITheme.Green : UITheme.DisabledGray);
                _freeInfo.text = left > 0
                    ? (ready ? left + " restante(s) aujourd'hui" : (ads != null ? ads.UnavailableReason(AdPlacements.FreeCoins) : ""))
                    : "Reviens demain !";
            }
            RefreshProducts();
        }

        private void RefreshProducts()
        {
            if (_productList == null) return;
            bool available = StoreManager.IsAvailable;
            _productList.gameObject.SetActive(available);
            if (_storeInfo != null)
                _storeInfo.text = available ? "Paiement sécurisé par Google Play" : "Boutique Google Play indisponible pour le moment";
        }

        private void NotEnough(int price, UIButton b)
        {
            int missing = Mathf.Max(0, price - Economy.Coins);
            AudioManager.Play("error");
            if (b != null) b.Shake();
            UIToast.Show("Il te manque " + UIFactory.FormatNumber(missing) + " pièces", UITheme.Red, 1.8f);
        }

        private void Back()
        {
            if (_leaving) return;
            _leaving = true;
            SceneLoader.Load(SceneNames.MainMenu);
        }

        private float _refreshTimer;

        private void Update()
        {
            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 2f;
                if (_tab == Tab.Coins) RefreshAll(); // ad availability can change while the page is open
            }
            if (!MenuCommon.BackPressed || _leaving) return;
            if (MenuCommon.CloseTopScreen(_safe)) return;
            Back();
        }
    }
}
