# CI_BUILD — obtenir l'APK automatiquement avec GitHub

Le workflow `.github/workflows/build-android.yml` compile le projet avec Unity 6.3 LTS sur les serveurs de GitHub (outil gratuit GameCI) et joint l'APK au résultat. Il se lance à chaque envoi sur la branche `main`, ou à la main depuis l'onglet **Actions**.

## 1. Récupérer ton fichier de licence Unity (une seule fois)

1. Installe **Unity Hub** (pas besoin d'installer l'éditeur) et connecte-toi avec ton compte Unity.
2. **Préférences** (roue dentée) > **Licences** > **Ajouter** > **Obtenir une licence Personal gratuite**. Clique sur *Ajouter* même si une licence est déjà affichée : c'est ce qui crée le fichier.
3. Ouvre le fichier `Unity_lic.ulf` avec un éditeur de texte (Bloc-notes) :
   - Windows : `C:\ProgramData\Unity\Unity_lic.ulf` (dossier caché : tape le chemin dans la barre de l'Explorateur)
   - macOS : `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux : `~/.local/share/unity3d/Unity/Unity_lic.ulf`
4. Copie **tout** son contenu.
5. Déconnecte-toi ensuite de Unity Hub, pour libérer la licence au profit de GitHub.

## 2. Ajouter les 3 secrets dans le dépôt

Sur GitHub : dépôt **brainrot-run** > **Settings** > **Secrets and variables** > **Actions** > **New repository secret**, trois fois :

| Name | Secret |
|---|---|
| `UNITY_LICENSE` | tout le contenu du fichier `Unity_lic.ulf` |
| `UNITY_EMAIL` | l'adresse e-mail de ton compte Unity |
| `UNITY_PASSWORD` | le mot de passe de ton compte Unity |

Les secrets sont chiffrés par GitHub : personne ne peut les relire, même pas toi, ni Claude.
Si ton compte Unity se connecte via Google ou Apple, définis d'abord un mot de passe sur id.unity.com.

## 3. Lancer le build et télécharger l'APK

1. Onglet **Actions** > **Build Android APK** > **Run workflow** > **Run workflow**.
2. Attends la coche verte. Le premier build prend environ 30 à 60 minutes (téléchargement de Unity, import, IL2CPP) ; les suivants vont plus vite grâce au cache.
3. Clique sur le run terminé, puis en bas, dans **Artifacts**, télécharge **BRAINROT_RUN-APK**. C'est un ZIP qui contient `BrainrotRun.apk`.
4. Copie l'APK sur ton téléphone et installe-le (voir BUILD_ANDROID.md, étape 7).

L'APK est signé avec une clé de debug : parfait pour tester, mais pas pour Google Play. Pour un AAB signé avec ta clé, voir BUILD_ANDROID.md, étape 8.

## En cas d'échec

- **« Secrets Unity manquants »** : un des 3 secrets n'est pas créé ou son nom est mal écrit.
- **Erreur d'activation de licence** : refais l'étape 1 (bouton *Ajouter*), mets à jour `UNITY_LICENSE`, et vérifie que tu t'es bien déconnecté de Unity Hub.
- **Erreur de compilation** : les logs du run indiquent le fichier et la ligne.
