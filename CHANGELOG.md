# CHANGELOG

## [1.0.1] — 2026-12-10

### Ajouté
- Build automatique de l'APK sur GitHub Actions (GameCI) : `.github/workflows/build-android.yml`, entrée `BuildScript.BuildApkCI`, guide CI_BUILD.md.

### Corrigé
- Erreur de compilation sous Unity 6.3 avec URP : `ShadowQuality` ambigu dans BrainrotProjectSetup.
- API Android minimale passée de 24 à 25 (minimum d'Unity 6.3).
- Version de l'éditeur fixée à 6000.3.8f1 (image GameCI disponible).
- Le message « Build réussi » affiche la taille réelle du fichier APK/AAB.

## [1.0.0] — 2026-12-10

Première version complète du projet Unity BRAINROT RUN.

### Ajouté
- **Jeu** : course infinie 3D sur 3 voies en portrait, swipes (gauche, droite, saut, glissade, descente rapide), vitesse progressive, génération procédurale des obstacles avec un passage toujours libre, pooling, origine flottante pour les très longues courses, collisions dédiées.
- **États de partie** : compte à rebours, course, pause, seconde chance (vidéo ou 400 pièces, une fois par course), fin de partie, rejouer, retour au menu, meilleur score.
- **8 personnages originaux** riggés en FBX, avec les animations Idle, Run, Jump, Slide, Hit et Dance, 2 skins chacun, voix et portraits.
- **4 mondes** (City, Tropical, Desert, Candy) qui changent tous les 700 m, avec arche de transition, ciel, brouillard, lumière, courbure de route et décors propres à chaque monde.
- **Obstacles** : barrières basse et haute, caisse, rocher, trou, mur, tunnel bas, voitures garées ou en mouvement.
- **Bonus** : aimant, bouclier, turbo, pièces x2, améliorables (5 niveaux).
- **Progression** : pièces, XP et niveaux, multiplicateur de score, sauvegarde locale sécurisée (écriture atomique + copie de secours), déblocages, raretés, 3 missions quotidiennes, récompense quotidienne sur 7 jours, coffre aléatoire, records et statistiques.
- **Interface** : écran de chargement, menu avec personnage 3D, HUD, pause, seconde chance, fin de partie animée, sélection de personnage, boutique (Bonus / Skins / Coffre / Pièces), missions, paramètres, récompenses quotidiennes, notifications, crédit « Created by AbdouTP ».
- **Audio** : 2 musiques, 24 effets sonores, 8 voix, AudioManager avec volumes séparés et coupure du son, vibrations.
- **Publicités** : AdManager (vidéos récompensées pour doubler les pièces, la seconde chance, le bonus quotidien et les pièces gratuites ; interstitielles limitées entre les parties), identifiants de test officiels Google par défaut, consentement UMP, réglages enfants / Familles, mode simulé quand le SDK n'est pas installé.
- **Achats** : architecture compatible Google Play Billing (Unity IAP 4.x), désactivée par défaut, aucune clé secrète, pas de Stripe dans le client.
- **Rendu** : URP (création automatique de l'asset) avec repli Built-in, shaders toon / transparent / ciel compatibles avec les deux, 60 FPS par défaut et option 30 FPS, qualité basse / haute.
- **Outils Unity** : configuration automatique au premier lancement, menu de validation, builds APK et AAB depuis un menu ou en ligne de commande, activation d'AdMob.
- **Documentation** : README, BUILD_ANDROID, ASSET_LICENSES, FINAL_REPORT.
- **SourceArt** : tous les scripts qui ont généré les modèles, textures, sons, sprites et fichiers Unity, plus les outils de vérification.
