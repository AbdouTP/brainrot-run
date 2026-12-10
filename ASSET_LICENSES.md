# ASSET_LICENSES — origine et licences des ressources

## En résumé

- **Aucun modèle 3D, aucune texture, aucun son, aucune musique et aucune image ne vient d'une banque d'assets externe.**
- Tout a été **créé pour ce projet** par des scripts de génération procédurale (Python + Blender 5.0 en mode script, Pillow, NumPy). Ces scripts sont fournis dans `SourceArt/Generators/`, donc chaque ressource peut être régénérée.
- **Seule ressource externe** : 2 polices Google Fonts sous **SIL Open Font License 1.1** (usage commercial et intégration dans une app autorisés). Leur texte de licence est inclus.
- Les ressources originales de BRAINROT RUN appartiennent au propriétaire du projet (AbdouTP / Kyork Enterprise), qui peut les utiliser commercialement.

## Ressources originales (créées pour BRAINROT RUN)

| Catégorie | Fichiers | Comment elles ont été faites |
|---|---|---|
| 8 personnages 3D riggés + animations | `Assets/Resources/Models/Characters/CH_*.fbx` | modélisés par script dans Blender (`SourceArt/Generators/blender/characters.py`, `rig.py`) : maillages, squelette, animations Idle / Run / Jump / Slide / Hit / Dance par images clés |
| 16 textures de skins | `Assets/Art/Textures/Characters/` | palettes de couleurs générées (`blender/build_all.py`, `game_data.py`) |
| Décors, obstacles, pièce, bonus, podium, coffre | `Assets/Resources/Models/{Environment,Obstacles,Pickups,Props}/` | modélisés par script dans Blender (`blender/props.py`), texture palette commune `T_Props_Palette.png` |
| Routes, sols, textures d'effets | `Assets/Art/Textures/Environment/`, `Assets/Art/Textures/FX/` | dessinées par code (`textures_gen.py`) |
| Interface : boutons, panneaux, icônes, fonds, logo, portraits | `Assets/UI/Resources/UI/` | dessinés par code (`ui_gen.py`) ; portraits = rendus Blender des personnages du jeu |
| Icône de l'app et visuels Play Store | `Assets/UI/AppIcon/`, `Assets/UI/Marketing/` | composés par code à partir des rendus des personnages (`ui_gen.py`) |
| Musiques (menu, course) | `Assets/Resources/Audio/Music/*.ogg` | synthétisées par code (`audio_gen.py`) : mélodies et arrangements originaux |
| 24 effets sonores | `Assets/Resources/Audio/SFX/*.wav` | synthétisés par code (`audio_gen.py`) |
| 8 voix de personnages | `Assets/Resources/Audio/Voices/*.wav` | syllabes inventées synthétisées par code (`audio_gen.py`), aucune voix humaine enregistrée |
| Shaders | `Assets/Shaders/` | écrits pour ce projet |
| Code C# | `Assets/Scripts/` | écrit pour ce projet |
| Données (ScriptableObjects), matériaux, prefabs, scènes | `Assets/Data/`, `Assets/Materials/`, `Assets/Prefabs/`, `Assets/Scenes/` | générés par `unity_assets.py` |

### Personnages et noms
Les 8 personnages (Pomodoro Rapido, Baguettino Furioso, Gattino Gelato, Bananito Bandito, Pinguino Pizzaiolo, Toasterino Bombastico, Ananas Astronauta, Melanzana Mafiosa) sont des **créations originales** dans l'esprit humoristique « brainrot » (objets et animaux avec des noms à l'italienne). Ils ne reprennent ni le nom, ni le design de personnages existants.
« Brainrot » est un terme générique d'internet. Avant de publier, vérifie quand même sur le Play Store qu'aucune autre app ne porte exactement le même nom.

## Ressources externes

| Ressource | Fichier | Auteur | Licence | Source |
|---|---|---|---|---|
| Police **Lilita One** (titres) | `Assets/Resources/Fonts/LilitaOne-Regular.ttf` | Juan Montoreano (2011), nom réservé « Lilita » | SIL Open Font License 1.1 — texte complet : `Assets/Resources/Fonts/OFL_LilitaOne.txt` | Google Fonts, fichier récupéré via le paquet npm `@expo-google-fonts/lilita-one` 0.4.1 |
| Police **Fredoka SemiBold** (textes) | `Assets/Resources/Fonts/Fredoka-SemiBold.ttf` | The Fredoka Project Authors (2016) | SIL Open Font License 1.1 — texte complet : `Assets/Resources/Fonts/OFL_Fredoka.txt` | Google Fonts, fichier récupéré via le paquet npm `@expo-google-fonts/fredoka` 0.4.1 |

Les fichiers de police sont **non modifiés**. L'OFL autorise l'utilisation, l'intégration et la distribution dans une application, y compris commerciale. Elle interdit seulement de vendre la police seule et d'utiliser le nom réservé pour une version modifiée. Le jeu affiche la mention des polices dans *Paramètres*.

Lilita One sert aussi, dans Blender, à générer le texte en relief « BRAINROT RUN » de l'arche entre les mondes et le « x2 » du bonus multiplicateur. Ce texte est devenu de la géométrie 3D : l'OFL ne s'applique pas aux œuvres créées avec la police.

## Packages et SDK (non inclus dans le ZIP, téléchargés par Unity ou par toi)

| Package | Licence | Remarque |
|---|---|---|
| Universal RP, uGUI, Input System (Unity) | Unity Companion License | installés automatiquement depuis `Packages/manifest.json` |
| Google Mobile Ads Unity Plugin (facultatif) | Apache 2.0 (plugin) + conditions Google AdMob | à installer toi-même (BUILD_ANDROID.md) ; utilisation soumise aux règles AdMob et Google Play Familles |
| Unity IAP (facultatif) | Unity Companion License | uniquement si tu actives les achats réels |

## Outils utilisés pour générer les ressources (pas inclus dans le jeu)

Blender 5.0 (GPL, les fichiers créés avec Blender appartiennent à leur auteur), Python 3, Pillow (HPND), NumPy et SciPy (BSD), SoundFile (BSD), FFmpeg (encodage OGG Vorbis). Les rendus intermédiaires (portraits, icônes) sont dans `SourceArt/Renders/`. Aucun de ces outils n'est intégré au jeu.
