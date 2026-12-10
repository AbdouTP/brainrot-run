# BUILD_ANDROID — générer l'APK et l'AAB de BRAINROT RUN

Ce guide part de zéro. Tu n'as rien à coder : tout se fait avec Unity Hub, des menus et des clics.

**Ce qu'il te faut**
- Un PC Windows, macOS ou Linux avec environ 15 Go libres.
- [Unity Hub](https://unity.com/download).
- **Unity 6.3 LTS (6000.3.x)** avec le module **Android Build Support** (y compris *OpenJDK* et *Android SDK & NDK Tools*).
- Un téléphone Android 7.1 ou plus récent (Android 7.1 = API 25, le minimum accepté par Unity 6.3) et son câble USB.

---

## 1. Extraire le ZIP

1. Fais un clic droit sur `BRAINROT_RUN_COMPLETE.zip`, puis **Extraire tout…** (Windows) ou double-clic (macOS).
2. Mets le dossier dans un chemin **court et sans caractères spéciaux**, par exemple `C:\Projets\BRAINROT_RUN` ou `~/Projets/BRAINROT_RUN`. Les chemins très longs ou qui passent par OneDrive provoquent souvent des erreurs de build Android.
3. Vérifie que le dossier contient bien `Assets`, `Packages`, `ProjectSettings` et les fichiers `.md`.

## 2. Ouvrir le dossier dans Unity Hub

1. Ouvre Unity Hub > **Installs** > **Install Editor** et installe **Unity 6.3 LTS**. Coche **Android Build Support**, **OpenJDK** et **Android SDK & NDK Tools**.
   - Unity déjà installé sans Android : **Installs** > roue dentée de ta version > **Add modules** > coche les trois modules Android.
2. Onglet **Projects** > **Add** > **Add project from disk** > choisis le dossier `BRAINROT_RUN`.
3. Clique sur le projet. Si Unity Hub signale une autre version d'éditeur, choisis ta version **6000.3.x** installée et confirme.
4. Le premier import dure plusieurs minutes (modèles, textures, sons, shaders). C'est normal.
5. À la fin, le script de configuration se lance tout seul et affiche **« Projet configuré »**. Il règle :
   - le nom (BRAINROT RUN), la société (AbdouTP), le package `com.abdoutp.brainrotrun` et la version 1.0.0 (code 1) ;
   - IL2CPP, ARM64 + ARMv7, Android 7.1 minimum, orientation portrait, espace couleur Linear ;
   - l'icône, les 5 scènes du build, la qualité, et le pipeline URP.
   Tu peux relancer cette configuration à tout moment avec le menu **BRAINROT RUN > Configure Project**.

## 3. Installer les packages manquants

Les packages nécessaires sont déjà listés dans `Packages/manifest.json` et Unity les télécharge tout seul au premier import :
- Universal RP (URP), uGUI, Input System.

À vérifier :
1. Menu **Window > Package Manager** > **In Project** : *Universal RP*, *Unity UI* et *Input System* doivent apparaître.
2. Si Unity demande **« Enable the new input backends? »** (à cause de l'Input System), tu peux répondre **Yes** ou **No** : le jeu gère les deux systèmes de contrôles. *Yes* redémarre l'éditeur.
3. S'il reste des erreurs rouges dans la **Console** (*Window > General > Console*), ferme Unity, supprime le dossier `Library` du projet et rouvre-le avec Unity Hub.

**Packages facultatifs** (le jeu compile et fonctionne sans eux) :
- **AdMob** (vraies publicités) : section [Publicités AdMob](#publicités-admob-facultatif) plus bas.
- **Unity IAP** (achats réels Google Play) : section [Achats intégrés](#achats-intégrés-google-play-billing-facultatif) plus bas.

## 4. Ouvrir la scène principale

1. Dans la fenêtre **Project**, ouvre `Assets/Scenes/` et double-clique sur **BootScene**.
2. Appuie sur **Play** (▶) en haut. L'écran de chargement s'affiche, puis le menu avec le personnage en 3D.
3. Pour un aperçu fidèle au téléphone, règle la vue **Game** sur un format portrait (liste déroulante en haut à gauche, par exemple *1080x1920 Portrait*).
4. Facultatif : **BRAINROT RUN > Validate Project** contrôle les données, modèles, animations, matériaux, sprites et scènes, et affiche un rapport.

## 5. Configurer Android

1. **File > Build Profiles** (ou *Build Settings*) > sélectionne **Android** > **Switch Platform**. Attends la fin de la conversion.
2. Vérifie que les 5 scènes sont cochées, dans cet ordre : `BootScene`, `MainMenuScene`, `GameplayScene`, `CharacterSelectionScene`, `ShopScene`.
3. **Edit > Project Settings > Player > Android** (onglet robot vert). Ces réglages sont déjà faits, mais tu peux les changer :
   - **Company Name / Product Name** : nom affiché sous l'icône.
   - **Version** (ex. `1.0.0`) et **Bundle Version Code** (à augmenter de 1 à chaque envoi sur Google Play).
   - **Package Name** : `com.abdoutp.brainrotrun` par défaut. Choisis le tien **avant** la première publication, il ne pourra plus changer ensuite.
   - **Scripting Backend** : IL2CPP. **Target Architectures** : ARM64 (obligatoire pour Google Play) + ARMv7.
4. **Edit > Preferences > External Tools** : les cases *JDK*, *Android SDK*, *Android NDK* et *Gradle* doivent être cochées sur « installed with Unity ».

## 6. Lancer un build APK

1. Menu **BRAINROT RUN > Build > Android APK (test)**.
2. Le premier build IL2CPP prend 5 à 20 minutes selon ton PC, les suivants sont plus rapides.
3. À la fin, une fenêtre indique le chemin : `BRAINROT_RUN/Builds/Android/BrainrotRun_1.0.0.apk`. **BRAINROT RUN > Build > Open Build Folder** ouvre le dossier.

*Méthode Unity classique* : **File > Build Profiles > Android > Build**, puis choisis où enregistrer l'APK.

Sans clé de signature personnelle, Unity signe l'APK avec une **clé de debug** : parfait pour tester sur ton téléphone, mais pas pour Google Play (voir l'étape 8).

## 7. Installer l'APK sur un téléphone

**Méthode simple (sans câble)**
1. Copie l'APK sur le téléphone (Google Drive, câble, Bluetooth…).
2. Ouvre-le depuis l'application *Fichiers*. Android demande d'autoriser l'installation d'applications inconnues pour cette app : accepte, puis **Installer**.

**Méthode directe depuis Unity (Build and Run)**
1. Sur le téléphone : **Paramètres > À propos du téléphone** > tape 7 fois sur **Numéro de build** pour activer le mode développeur.
2. **Paramètres > Options pour les développeurs** > active le **Débogage USB**.
3. Branche le téléphone et accepte l'empreinte de l'ordinateur.
4. Dans Unity : **File > Build Profiles > Android** > *Run Device* : choisis ton téléphone > **Build And Run**.

**En ligne de commande (facultatif)** : `adb install -r Builds/Android/BrainrotRun_1.0.0.apk` (adb est dans le SDK Android installé par Unity).

## 8. Générer un AAB pour Google Play

Google Play demande un **Android App Bundle (.aab)** signé avec **ta propre clé**.

1. **Créer ta clé (keystore), une seule fois** : *Project Settings > Player > Android > Publishing Settings* > **Keystore Manager** > *Keystore… > Create New > Anywhere*. Choisis un mot de passe, un alias et une validité de 25 ans ou plus.
   **Sauvegarde le fichier `.keystore` et les mots de passe en lieu sûr** : sans eux, tu ne pourras plus mettre l'application à jour (sauf avec Play App Signing).
2. Dans *Publishing Settings* : coche **Custom Keystore**, sélectionne ton fichier et entre les mots de passe.
3. Menu **BRAINROT RUN > Build > Android App Bundle AAB (Google Play)**, ou *Build Profiles* > coche **Build App Bundle (Google Play)** > **Build**.
4. Fichier obtenu : `Builds/Android/BrainrotRun_1.0.0.aab`.
5. Dans la [Google Play Console](https://play.google.com/console) : crée l'application, active **Play App Signing**, envoie l'AAB en **test interne**, puis remplis la fiche :
   - icône 512 px : `Assets/UI/Marketing/play_store_icon_512.png` ;
   - image de présentation 1024x500 : `Assets/UI/Marketing/feature_graphic_1024x500.png` ;
   - captures d'écran : à prendre sur ton téléphone ;
   - questionnaire de classification du contenu, public cible, politique de confidentialité (URL obligatoire avec des publicités) et section « Sécurité des données ».

**Build automatique (facultatif, ligne de commande)** :
```
Unity -batchmode -quit -projectPath BRAINROT_RUN -executeMethod BrainrotRun.Editor.BuildScript.BuildAab -logFile build.log
```
La signature se lit alors dans les variables d'environnement `BRAINROT_KEYSTORE`, `BRAINROT_KEYSTORE_PASS`, `BRAINROT_KEY_ALIAS` et `BRAINROT_KEY_PASS`. La méthode `BuildScript.BuildApk` produit l'APK. Le code de sortie vaut 1 si le build échoue.

---

## Publicités AdMob (facultatif)

Sans le SDK, le jeu affiche un écran **« PUBLICITÉ SIMULÉE »** à la place des vidéos récompensées (aucune vraie pub, aucun revenu). Pour de vraies publicités :

1. Installe le **Google Mobile Ads Unity Plugin** (version 11.x ou plus récente) :
   - **Recommandé, via OpenUPM** : *Edit > Project Settings > Package Manager* > **Scoped Registries** > `+` :
     Name `OpenUPM`, URL `https://package.openupm.com`, Scope `com.google` > **Save**.
     Puis *Window > Package Manager* > menu **My Registries** > **Google Mobile Ads for Unity** > **Install**.
     Le code AdMob du jeu s'active alors tout seul.
   - **Ou via le `.unitypackage`** : télécharge-le sur la page des [releases GitHub du plugin](https://github.com/googleads/googleads-mobile-unity/releases), puis *Assets > Import Package > Custom Package…*. Ensuite, menu **BRAINROT RUN > Ads > Enable AdMob (SDK installed)**.
2. **Indispensable** : *Assets > Google Mobile Ads > Settings* > **Android App ID**. Pour les tests, mets l'ID de test officiel `ca-app-pub-3940256099942544~3347511713`. **Sans App ID, l'application se ferme au démarrage** (règle du SDK Google).
3. Si le résolveur Android (*External Dependency Manager*) le propose, accepte **Resolve** / **Enable Auto-Resolution**.
4. Le jeu utilise par défaut les **blocs d'annonces de test officiels**. Pour tes vrais identifiants (après avoir créé l'app dans ta console AdMob) :
   - `Assets/Data/Config/AdConfig.asset` : *Android App Id*, *Android Rewarded Id*, *Android Interstitial Id*, puis décoche **Test Mode** seulement pour la version publiée ;
   - remplace aussi l'App ID dans *Assets > Google Mobile Ads > Settings*.
   **Ne clique jamais sur tes propres vraies pubs** : ajoute ton téléphone dans *Test Device Ids* (l'identifiant s'affiche dans le logcat au premier lancement).
5. Réglages déjà appliqués pour Google Play Familles : traitement destiné aux enfants, âge inférieur au consentement, contenu **G**, publicités non personnalisées uniquement, consentement UMP, aucune pub pendant une course, interstitielles limitées, jamais de progression bloquée. Dans AdMob, configure aussi le **message de consentement (RGPD)** dans *Confidentialité et messages*.
6. Avant de publier sans AdMob, décoche `Use Simulated Ads When No Sdk` dans `AdConfig.asset` : les boutons vidéo seront masqués au lieu d'afficher l'écran simulé. Le build AAB affiche un avertissement dans la Console pour te le rappeler.

## Achats intégrés (Google Play Billing, facultatif)

Désactivés par défaut. Le jeu n'utilise **pas Stripe** : pour vendre des pièces dans une app Android, Google impose **Google Play Billing**, et aucune clé secrète ne doit être dans l'app.

1. *Window > Package Manager* > `+` > **Add package by name** : `com.unity.purchasing`, version **`4.14.0`** (l'adaptateur fourni vise Unity IAP **4.x** ; avec la 5.x, le jeu reste sans achats réels, il compile toujours).
2. Dans la Play Console (après un premier envoi d'AAB) : **Monétiser > Produits intégrés**, crée les produits avec exactement ces identifiants :
   - `coins_pack_small` (consommable)
   - `coins_pack_medium` (consommable)
   - `coins_pack_large` (consommable)
   - `remove_ads` (non consommable)
   Ils sont modifiables dans `Assets/Data/Config/ShopConfig.asset`.
3. Dans `ShopConfig.asset`, coche **Enable Real Money Purchases**. L'onglet PIÈCES de la boutique affiche alors les packs avec leurs prix Google Play et le bouton « Restaurer mes achats ».
4. Pour un jeu commercial, ajoute une **vérification des reçus côté serveur** avant de livrer des achats importants. Stripe peut servir pour un site web séparé, jamais pour les pièces du jeu.

---

## Problèmes fréquents

| Problème | Solution |
|---|---|
| « Android module not installed » | Unity Hub > Installs > Add modules > Android Build Support + OpenJDK + SDK & NDK |
| Erreur Gradle / « Build failed » | chemin du projet trop long ou dans OneDrive : déplace le dossier vers `C:\Projets\`. Vérifie *Preferences > External Tools*. |
| L'app se ferme au lancement avec AdMob | App ID manquant dans *Assets > Google Mobile Ads > Settings* |
| Écran rose / objets invisibles | **BRAINROT RUN > Configure Project**, sinon **Rendering > Use Built-in pipeline** |
| Erreurs rouges après une mise à jour d'Unity | ferme Unity, supprime `Library/`, rouvre le projet |
| « App not installed » sur le téléphone | désinstalle l'ancienne version (signature différente), puis réinstalle |
| Pas de son dans l'éditeur | vérifie le bouton *Mute Audio* de la vue Game |
