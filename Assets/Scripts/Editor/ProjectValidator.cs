using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BrainrotRun.Editor
{
    /// <summary>
    /// BRAINROT RUN > Validate Project: checks every data asset, model, material, sound, sprite,
    /// shader and scene the game needs, and reports problems in the Console.
    /// </summary>
    public static class ProjectValidator
    {
        private static readonly string[] SoundIds =
        {
            "click", "back", "error", "reward", "purchase", "mission", "jump", "land", "slide", "whoosh", "stumble",
            "crash", "shield_break", "coin", "powerup", "powerup_end", "magnet", "turbo", "countdown", "go",
            "biome", "revive", "record", "gameover"
        };

        private static readonly string[] MaterialPaths =
        {
            "Materials/FX/M_BlobShadow", "Materials/FX/M_FX_Sparkle", "Materials/FX/M_FX_Star", "Materials/FX/M_FX_Cloud",
            "Materials/FX/M_FX_Ring", "Materials/FX/M_FX_Soft", "Materials/FX/M_FX_Speedline", "Materials/FX/M_Shield",
            "Materials/Environment/M_Sky"
        };

        private static readonly string[] Icons =
        {
            "play", "pause", "settings", "shop", "character", "missions", "gift", "home", "restart", "close", "sound_on",
            "sound_off", "music", "music_off", "back", "lock", "check", "star", "trophy", "video", "arrow_left",
            "arrow_right", "vibrate", "fps", "calendar", "crown", "plus", "bolt", "skin", "privacy", "distance"
        };

        private static readonly string[] Shaders = { "BrainrotRun/Toon", "BrainrotRun/UnlitTransparent", "BrainrotRun/Sky" };

        [MenuItem("BRAINROT RUN/Validate Project", priority = 1)]
        public static void ValidateFromMenu() => Validate(true);

        public static bool Validate(bool interactive)
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var db = Resources.Load<GameDatabase>("Data/GameDatabase");
            if (db == null)
            {
                errors.Add("Resources/Data/GameDatabase.asset introuvable.");
            }
            else
            {
                if (db.config == null) errors.Add("GameDatabase: GameConfig manquant.");
                CheckCharacters(db, errors, warnings);
                CheckPowerUps(db, errors);
                CheckBiomes(db, errors);
                CheckObstacles(db, errors);
                if (db.missions == null || db.missions.templates.Count == 0) errors.Add("MissionConfig manquant ou vide.");
                if (db.dailyRewards == null) errors.Add("DailyRewardConfig manquant.");
                if (db.shop == null) errors.Add("ShopConfig manquant.");
                CheckAds(db, errors, warnings);
                CheckAudio(db, errors);
            }

            foreach (var p in MaterialPaths)
                if (Resources.Load<Material>(p) == null) errors.Add("Matériau manquant : Resources/" + p);
            foreach (var s in Shaders)
                if (Shader.Find(s) == null) errors.Add("Shader introuvable : " + s);
            foreach (var i in Icons)
                if (Resources.Load<Sprite>(UIPaths.Icon(i)) == null) errors.Add("Sprite manquant : Resources/" + UIPaths.Icon(i));
            foreach (var p in new[] { UIPaths.ButtonRounded, UIPaths.ButtonCircle, UIPaths.ButtonTab, UIPaths.Panel, UIPaths.PanelSoft,
                         UIPaths.Pill, UIPaths.PillFill, UIPaths.White, UIPaths.Pattern, UIPaths.LoadingScreen, UIPaths.MenuBackground,
                         UIPaths.Rays, UIPaths.Glow, UIPaths.Logo, UIPaths.BadgeDot, UIPaths.IconCoin, UIPaths.IconChest,
                         UIPaths.IconGift, UIPaths.IconCoinPile })
                if (Resources.Load<Sprite>(p) == null) errors.Add("Sprite manquant : Resources/" + p);
            for (int t = 0; t < 4; t++)
                if (Resources.Load<Sprite>(UIPaths.PowerUp((PowerUpType)t)) == null) errors.Add("Sprite bonus manquant : " + (PowerUpType)t);
            if (Resources.Load<Font>("Fonts/LilitaOne-Regular") == null) warnings.Add("Police Lilita One introuvable (police de secours utilisée).");
            if (Resources.Load<Font>("Fonts/Fredoka-SemiBold") == null) warnings.Add("Police Fredoka introuvable (police de secours utilisée).");

            foreach (var scene in BrainrotProjectSetup.Scenes)
            {
                if (!File.Exists(scene)) errors.Add("Scène manquante : " + scene);
                else if (!EditorBuildSettings.scenes.Any(s => s.path == scene && s.enabled)) warnings.Add("Scène absente des Build Settings : " + scene + " (BRAINROT RUN > Configure Project)");
            }

            var sb = new StringBuilder();
            sb.AppendLine("[BRAINROT RUN] Validation : " + errors.Count + " erreur(s), " + warnings.Count + " avertissement(s).");
            foreach (var e in errors) sb.AppendLine("  ERREUR : " + e);
            foreach (var w in warnings) sb.AppendLine("  Attention : " + w);
            if (errors.Count > 0) Debug.LogError(sb.ToString());
            else if (warnings.Count > 0) Debug.LogWarning(sb.ToString());
            else Debug.Log(sb.ToString());
            if (interactive)
                EditorUtility.DisplayDialog("BRAINROT RUN", errors.Count == 0
                    ? "Projet valide ✔\n" + warnings.Count + " avertissement(s)."
                    : errors.Count + " erreur(s) trouvée(s). Détails dans la Console.", "OK");
            return errors.Count == 0;
        }

        private static void CheckCharacters(GameDatabase db, List<string> errors, List<string> warnings)
        {
            if (db.characters.Count < 8) errors.Add("Il faut 8 personnages, trouvé : " + db.characters.Count);
            foreach (var c in db.characters)
            {
                if (c == null) { errors.Add("Personnage nul dans GameDatabase."); continue; }
                var model = Resources.Load<GameObject>(c.modelPath);
                if (model == null) { errors.Add(c.id + " : modèle introuvable " + c.modelPath); continue; }
                var clips = Resources.LoadAll<AnimationClip>(c.modelPath).Where(a => !a.name.StartsWith("__preview__")).Select(a => a.name).ToList();
                foreach (var state in new[] { "Idle", "Run", "Jump", "Slide", "Hit", "Dance" })
                    if (!clips.Any(n => n.EndsWith(state, System.StringComparison.OrdinalIgnoreCase)))
                        errors.Add(c.id + " : animation '" + state + "' introuvable");
                if (c.skins.Count == 0) errors.Add(c.id + " : aucun skin");
                foreach (var s in c.skins)
                {
                    if (s.material == null) errors.Add(c.id + "/" + s.id + " : matériau manquant");
                    if (s.icon == null) warnings.Add(c.id + "/" + s.id + " : icône manquante (chargée par chemin)");
                }
                if (c.voice == null) warnings.Add(c.id + " : voix manquante");
            }
        }

        private static void CheckPowerUps(GameDatabase db, List<string> errors)
        {
            if (db.powerUps.Count < 4) errors.Add("Il faut 4 bonus, trouvé : " + db.powerUps.Count);
            foreach (var p in db.powerUps)
            {
                if (p == null) { errors.Add("Bonus nul dans GameDatabase."); continue; }
                if (Resources.Load<GameObject>(p.modelPath) == null) errors.Add(p.name + " : modèle introuvable " + p.modelPath);
            }
        }

        private static void CheckBiomes(GameDatabase db, List<string> errors)
        {
            if (db.biomes.Count < 4) errors.Add("Il faut 4 environnements, trouvé : " + db.biomes.Count);
            foreach (var b in db.biomes)
            {
                if (b == null) { errors.Add("Biome nul dans GameDatabase."); continue; }
                if (b.roadMaterial == null) errors.Add(b.id + " : matériau de route manquant");
                if (b.groundMaterial == null) errors.Add(b.id + " : matériau de sol manquant");
                foreach (var d in b.farDecor.Concat(b.nearDecor))
                    if (Resources.Load<GameObject>(d.modelPath) == null) errors.Add(b.id + " : décor introuvable " + d.modelPath);
            }
        }

        private static void CheckObstacles(GameDatabase db, List<string> errors)
        {
            var o = db.obstacles;
            if (o == null) { errors.Add("ObstacleDatabase manquant."); return; }
            if (o.obstacles.Count < 8) errors.Add("Pas assez d'obstacles : " + o.obstacles.Count);
            foreach (var d in o.obstacles)
            {
                if (d.prefab == null) { errors.Add("Obstacle " + d.id + " : prefab manquant"); continue; }
                var holder = d.prefab.GetComponent<ModelHolder>();
                if (holder != null && Resources.Load<GameObject>(holder.modelPath) == null) errors.Add("Obstacle " + d.id + " : modèle introuvable " + holder.modelPath);
                if (d.prefab.GetComponent<Obstacle>() == null) errors.Add("Obstacle " + d.id + " : composant Obstacle manquant");
            }
            if (o.coinPrefab == null) errors.Add("Prefab de pièce manquant.");
            if (o.powerUpPrefabs.Count < 4 || o.powerUpPrefabs.Any(p => p == null)) errors.Add("Prefabs de bonus manquants.");
            if (o.propsMaterial == null) errors.Add("Matériau des props manquant.");
            if (Resources.Load<GameObject>(o.roadModel) == null) errors.Add("Modèle de route introuvable : " + o.roadModel);
            if (Resources.Load<GameObject>(o.biomeGateModel) == null) errors.Add("Arche de biome introuvable : " + o.biomeGateModel);
        }

        private static void CheckAds(GameDatabase db, List<string> errors, List<string> warnings)
        {
            var a = db.ads;
            if (a == null) { errors.Add("AdConfig manquant."); return; }
            bool testIds = a.androidAppId == AdConfig.TestAppIdAndroid;
            if (!a.testMode && testIds) warnings.Add("AdConfig : mode test désactivé mais les identifiants sont ceux de test Google.");
            if (!a.tagForChildDirectedTreatment || !a.nonPersonalizedAdsOnly)
                warnings.Add("AdConfig : vérifie la conformité Google Play Familles (enfants / publicité non personnalisée).");
#if !BRAINROT_ADMOB
            warnings.Add("SDK Google Mobile Ads non installé : publicités simulées dans l'éditeur, aucune publicité réelle (voir BUILD_ANDROID.md).");
#endif
        }

        private static void CheckAudio(GameDatabase db, List<string> errors)
        {
            var lib = db.audio;
            if (lib == null) { errors.Add("AudioLibrary manquante."); return; }
            if (lib.menuMusic == null) errors.Add("Musique du menu manquante.");
            if (lib.gameMusic == null) errors.Add("Musique de jeu manquante.");
            foreach (var id in SoundIds)
            {
                var e = lib.Get(id);
                if (e == null || e.clips == null || e.clips.Length == 0 || e.clips.Any(c => c == null)) errors.Add("Son manquant : " + id);
            }
        }
    }
}
