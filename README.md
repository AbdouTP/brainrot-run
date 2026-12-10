# BRAINROT RUN

Jeu de course infinie 3D pour Android (portrait 9:16), fait avec Unity.
Tu cours sur 3 voies avec des personnages « Brainrot » originaux, tu évites les obstacles et tu ramasses des pièces dans 4 mondes qui s'enchaînent.

**Created by AbdouTP**

> Pour générer l'APK, suis **[BUILD_ANDROID.md](BUILD_ANDROID.md)** étape par étape.
> Le bilan honnête de ce qui a été vérifié (et de ce qui ne l'a pas été) est dans **[FINAL_REPORT.md](FINAL_REPORT.md)**.

---

## Démarrage rapide

1. Extrais `BRAINROT_RUN_COMPLETE.zip`.
2. Dans Unity Hub : **Add > Add project from disk**, puis choisis le dossier `BRAINROT_RUN`. Version conseillée : **Unity 6.3 LTS (6000.3.x)**.
3. Au premier lancement, le projet se configure tout seul (Android, URP, icône, scènes). Une fenêtre « Projet configuré » s'affiche.
4. Ouvre `Assets/Scenes/BootScene.unity` et appuie sur **Play**.

Dans l'éditeur, tu peux jouer au clavier ou à la souris :

| Action | Téléphone | Clavier | Souris |
|---|---|---|---|
| Voie de gauche / droite | glisser à gauche / droite | ← → ou A D | glisser |
| Sauter | glisser vers le haut | ↑, W ou Espace | glisser vers le haut |
| Glisser | glisser vers le bas | ↓ ou S | glisser vers le bas |
| Pause / retour | bouton pause / touche retour Android | Échap | — |

---

## Contenu du jeu

### Course
- 3 voies, vitesse qui augmente progressivement (11 à 26 m/s), saut, glissade, descente rapide en l'air.
- Obstacles générés procéduralement par rangées, avec **toujours au moins un passage libre**. Tous les objets sont recyclés (pooling) pour rester fluide.
- Score, distance, pièces, multiplicateur de score lié au niveau du joueur, meilleur score sauvegardé.
- Compte à rebours, pause, écran de fin, rejouer, retour au menu.
- Une seconde chance par course : avec une vidéo récompensée ou 400 pièces.
- Conseils de tutoriel pendant la première partie.

### 8 personnages originaux (ScriptableObjects `Assets/Data/Characters`)

| Personnage | Rareté | Prix | Skins |
|---|---|---|---|
| Pomodoro Rapido | Commun | gratuit | Classique, Pomodoro Doré (900) |
| Baguettino Furioso | Commun | 1 500 | Classique, Baguette Brûlée (900) |
| Gattino Gelato | Rare | 4 000 | Fraise, Menthe Choco (1 600) |
| Bananito Bandito | Rare | 6 000 | Classique, Banane Tigrée (1 600) |
| Pinguino Pizzaiolo | Épique | 12 000 | Classique, Pingouin Royal (2 600) |
| Toasterino Bombastico | Épique | 15 000 | Turquoise, Rétro Rouge (2 600) |
| Ananas Astronauta | Légendaire | 30 000 | Mission Sol, Galaxie (4 000) |
| Melanzana Mafiosa | Légendaire | 40 000 | Don Classique, Don Blanc (4 000) |

Chaque personnage est un vrai modèle 3D riggé (FBX) avec ses animations **Idle, Run, Jump, Slide, Hit** et **Dance** (célébration dans les menus), plus une voix et un portrait.

### 4 mondes qui changent automatiquement tous les 700 m
Brainrot City, Tropical World, Desert Chaos et Candy World. Chacun a sa route, son sol, son ciel, son brouillard, sa lumière, sa courbure de route et ses décors 3D. Une arche marque le passage d'un monde à l'autre.

### Obstacles
Barrière basse, barrière haute, caisse, rocher, trou, mur, tunnel bas, voitures (garées ou qui roulent vers toi).

### Bonus (améliorables dans la boutique)
Aimant à pièces, Bouclier, Turbo (vitesse + invincibilité), Pièces x2.

### Progression
- Pièces (COINS), niveau et XP, sauvegarde locale (JSON avec sauvegarde de secours).
- Déblocage de personnages et de skins, raretés.
- 3 missions par jour + bonus quand elles sont toutes faites.
- Récompense quotidienne sur 7 jours (avec bonus supplémentaire par vidéo).
- Coffre aléatoire (skin ou pièces), pièces gratuites par vidéo (limitées par jour).
- Records et statistiques.

### Interface
Menu principal avec le personnage en 3D, HUD, pause, seconde chance, fin de partie, sélection de personnage, boutique (Bonus / Skins / Coffre / Pièces), missions, paramètres (musique, effets sonores, coupure du son, vibrations, 30 ou 60 images/s, qualité, confidentialité, réinitialisation, crédits) et récompenses quotidiennes.

---

## Publicités (AdMob) : à lire

- Le projet **compile sans le SDK AdMob**. Sans le SDK, les vidéos récompensées affichent un écran clairement marqué **« PUBLICITÉ SIMULÉE »** (aucune vraie publicité) pour tester les récompenses.
- Avec le SDK installé (voir BUILD_ANDROID.md), le jeu utilise par défaut les **identifiants de test officiels Google** :
  - App ID : `ca-app-pub-3940256099942544~3347511713`
  - Récompensée : `ca-app-pub-3940256099942544/5224354917`
  - Interstitielle : `ca-app-pub-3940256099942544/1033173712`
- Tes vrais identifiants se mettent dans **un seul fichier** : `Assets/Data/Config/AdConfig.asset` (dans l'Inspector), puis décoche `Test Mode`. Aucun identifiant réel n'est inventé dans ce projet.
- Règles appliquées : **jamais de publicité pendant une course**, interstitielle au plus toutes les 3 parties, 90 s minimum entre deux, jamais pendant les 2 premières parties d'une session. La progression n'est **jamais bloquée** derrière une publicité.
- Public jeune / Google Play Familles : traitement « destiné aux enfants » et « âge inférieur au consentement » activés, contenu classé **G**, **publicités non personnalisées uniquement**, formulaire de consentement UMP si nécessaire, bouton « Confidentialité » dans les paramètres.

## Achats intégrés (argent réel)

- **Désactivés par défaut** (`Assets/Data/Config/ShopConfig.asset` → `Enable Real Money Purchases`).
- **Stripe n'est pas utilisé dans le client** : sur Android, les biens numériques vendus dans une app passent par **Google Play Billing**, et aucune clé secrète ne doit être dans l'app.
- Une architecture prête pour Google Play Billing est fournie (`Assets/Scripts/Economy/Store/`) : elle s'active quand tu installes Unity IAP 4.x et que tu crées les produits dans la Play Console. Voir BUILD_ANDROID.md, section « Achats intégrés ».
- Stripe peut servir plus tard à un site web séparé (boutique de goodies, etc.), jamais aux pièces du jeu.

---

## Structure du projet

```
BRAINROT_RUN/
├── Assets/
│   ├── Art/Textures/        textures des personnages, routes, sols, effets, palette des décors
│   ├── Data/                ScriptableObjects : personnages, bonus, mondes, obstacles, missions,
│   │                        récompenses, boutique, publicités (AdConfig), audio, réglages du jeu
│   ├── Materials/           matériaux des personnages, décors et routes
│   ├── Prefabs/             obstacles, pièce, bonus
│   ├── Resources/           modèles FBX, audio, polices, matériaux d'effets, GameDatabase
│   ├── Scenes/              BootScene, MainMenuScene, GameplayScene, CharacterSelectionScene, ShopScene
│   ├── Scripts/             code C# (namespace BrainrotRun) + Editor/ (configuration, build, validation)
│   ├── Shaders/             shaders toon, transparent et ciel (URP et Built-in)
│   └── UI/                  sprites d'interface, icônes, logo, icône de l'app, visuels Play Store
├── Packages/manifest.json
├── ProjectSettings/         version d'Unity + liste des scènes du build
├── SourceArt/               scripts Python/Blender qui ont généré toutes les ressources + outils de vérification
├── README.md  BUILD_ANDROID.md  ASSET_LICENSES.md  CHANGELOG.md  FINAL_REPORT.md
```

## Menu « BRAINROT RUN » dans Unity

| Menu | Rôle |
|---|---|
| Configure Project | refait toute la configuration (Android, icône, scènes, URP, qualité) |
| Validate Project | vérifie données, modèles, animations, matériaux, sprites, scènes et affiche un rapport |
| Build > Android APK (test) | génère `Builds/Android/BrainrotRun_1.0.0.apk` |
| Build > Android App Bundle AAB (Google Play) | génère le `.aab` pour la Play Console |
| Ads > Enable / Disable AdMob | active le code AdMob si le SDK a été installé avec le `.unitypackage` |
| Rendering > Use URP / Use Built-in pipeline | change de pipeline de rendu |

## Réglages faciles à modifier (sans coder)

Tout se règle dans l'Inspector en cliquant sur le fichier :
- `Assets/Data/Config/GameConfig.asset` : vitesses, saut, distances, longueur des mondes, score, XP, prix de la seconde chance…
- `Assets/Data/Characters/CH_*.asset` : nom, description, rareté, prix, skins.
- `Assets/Data/PowerUps/PU_*.asset` : durée et prix des améliorations.
- `Assets/Data/Biomes/BIOME_*.asset` : couleurs, brouillard, décors, matériaux.
- `Assets/Data/Obstacles/ObstacleDatabase.asset` : obstacles, fréquence, mondes où ils apparaissent.
- `Assets/Data/Config/MissionConfig.asset`, `DailyRewardConfig.asset`, `ShopConfig.asset`, `AdConfig.asset`, `AudioLibrary.asset`.

Le **nom de package** Android (`com.abdoutp.brainrotrun`) se change dans *Edit > Project Settings > Player > Android > Other Settings > Package Name*.

---

Code, modèles, textures, sons et musiques : créations originales générées pour ce projet (voir [ASSET_LICENSES.md](ASSET_LICENSES.md)).
Polices : Lilita One et Fredoka, sous licence SIL Open Font License 1.1.
