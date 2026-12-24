# Inventaire des licences

Relevé du 24 décembre 2026, à partir des fichiers du projet et des pages d'origine. Ce n'est pas un avis juridique.
« Utilisé » veut dire : relié à une scène du jeu, au dossier `Resources` ou aux réglages du projet.

- 🟢 vendable tel quel
- 🟡 vendable sous condition (crédit, déclaration, preuve à garder)
- 🔴 origine inconnue : à retrouver ou à remplacer avant de vendre

## À régler en premier

1. **Le dépôt GitHub est public.** La licence de l'Asset Store permet de vendre un jeu qui contient ses packs, pas de distribuer leurs fichiers. Les règles de Mixamo vont dans le même sens. Il faut rendre le dépôt privé, ou en retirer ces packs, historique compris.
2. **Quatre images utilisées n'ont pas d'origine connue**, et cinq blasons sont à confirmer.
3. **Cinq fichiers audio demandent un crédit** ou une preuve, et le jeu n'a pas encore d'écran de crédits.
4. **Deux packs sont payants.** Il faut retrouver la facture, et une licence par personne qui travaille avec.
5. **Des images viennent d'une IA**, dont le titre « Next Quest ». Steam demande de le déclarer.

## Modèles 3D

Tous les packs de l'Asset Store ci-dessous sont sous la licence standard (« Standard Unity Asset Store EULA », type « Extension Asset », une licence par utilisateur).

| Pack | Dossier | Prix affiché | Fichiers utilisés | État |
|---|---|---|---|---|
| [Ultimate Low Poly Dungeon](https://assetstore.unity.com/packages/slug/143535) | `BrokenVector` | gratuit | 319 sur 426 | 🟢 |
| [Low-Poly Medieval Market](https://assetstore.unity.com/packages/slug/262473) | `Low-Poly Medieval Market` | gratuit | 200 sur 202 | 🟢 |
| [STYLIZED Fantasy Armory](https://assetstore.unity.com/packages/slug/249203) | `Daniel Mistage` | gratuit | 146 sur 148 | 🟢 |
| [WasteOvergrowth](https://assetstore.unity.com/packages/slug/290387) | `URP_WasteOvergrowth_SA` | gratuit | 122 sur 123 | 🟢 |
| [Free: House Interior](https://assetstore.unity.com/packages/slug/223416) | `StudioBillion` | gratuit | 101 sur 101 | 🟢 |
| [Stylised Fantasy House](https://assetstore.unity.com/packages/slug/257964) | `NaaszArts` | gratuit | 21 sur 22 | 🟢 |
| [Fantasy Spider](https://assetstore.unity.com/packages/slug/236418) | `Spiders` | gratuit | 12 sur 12 | 🟢 |
| [Stylized Free Skeleton](https://assetstore.unity.com/packages/slug/298650) | `Skeleton` | gratuit | 11 sur 14 | 🟢 |
| [RPG Hero PBR HP Polyart](https://assetstore.unity.com/packages/slug/121480) | `RPGHero` | gratuit | 2 sur 19 | 🟢 |
| [Cartoon FX Remaster Free](https://assetstore.unity.com/packages/slug/109565) | `JMO Assets` | gratuit | 1 sur 33 | 🟢 |
| [Modular Building Kit](https://assetstore.unity.com/packages/slug/273019) | `Modular Building Kit` | **4,60** | 61 sur 62 | 🟡 facture à retrouver |
| [Runes and Portals](https://assetstore.unity.com/packages/slug/85098) | `@PaulosCreations` | **4,59** | 2 sur 11 | 🟡 facture à retrouver |
| [Peasant Nolant (démo)](https://assetstore.unity.com/packages/slug/252440) | `Stylized NPC - Peasant Nolant` | gratuit | aucun | 🟢 inutilisé |
| [Star Pack](https://assetstore.unity.com/packages/slug/185515) | `Andtech` | page illisible | aucun | 🟡 inutilisé, licence non vérifiée |

| Hors Asset Store | Dossier | Licence | État |
|---|---|---|---|
| KayKit Adventurers, de Kay Lousberg | `KayKit` | CC0, texte joint (`KayKit/LICENSE.txt`) | 🟢 |
| Héros, habitants et armes retravaillés | `Personnages`, `Blender` | faits à partir de KayKit (CC0) | 🟢 |
| Personnage de la maison, « Ch22 », et ses animations | racine d'`Assets` | Mixamo (Adobe) : usage commercial permis dans un jeu, fichiers seuls interdits | 🟡 page officielle à relire |
| `tree1.fbx`, `tree2.fbx` | racine d'`Assets` | inconnue | inutilisés |

Le prix est celui affiché le jour du relevé, dans la monnaie proposée par le site. Un pack payant a pu être gratuit pendant une promotion.

## Musiques

| Fichier | Où on l'entend | Auteur | Licence | État |
|---|---|---|---|---|
| `Creative Commons Music Peaceful Village…flac` | village | Stefan Grossmann | [CC BY 4.0](https://opengameart.org/content/peaceful-village) | 🟡 crédit obligatoire |
| `Desperation sets in.mp3` | monde ouvert | Marty Opsahl / MegaPixel Music Lab | [CC BY 3.0](https://opengameart.org/content/desperation-sets-in), au choix parmi quatre licences | 🟡 crédit et lien SoundCloud |
| `Dungeon 04.ogg` | donjons | Beau Buckley, « Emberstorm Music Collection » | non retrouvée | 🟡 auteur connu, licence à demander |

## Sons

| Fichier | Où on l'entend | Origine | État |
|---|---|---|---|
| `Menu Selection Click.wav` | menus | NenadSimic, [CC BY 3.0](https://opengameart.org/content/menu-selection-click) | 🟡 crédit obligatoire |
| `Picked Coin Echo 2.wav` | objet ramassé | NenadSimic, [CC BY 3.0](https://opengameart.org/content/picked-coin-echo-2) | 🟡 crédit obligatoire |
| `01._damage_grunt_male.wav` | héros blessé | VoiceBosch, [conditions](https://www.voicebosch.com/soundbiter) : libre dans un projet, revente du son seul interdite | 🟢 crédit apprécié |
| `Combat/*.wav` (7 sons) et `telephone.wav` | combats, téléphone | fabriqués pour le jeu par un script | 🟢 |
| `Refuge/*.wav` (11 sons) | héros, dialogues, quêtes, menus, boutique | calculés par `Outils/fabriquer_sons.py`, sans enregistrement ; ils remplacent les 11 sons d'origine inconnue | 🟢 |
| `16445.mp3` | jamais | Universal Soundbank, site injoignable le jour du relevé | inutilisé |
| `sans titre.mp3` | jamais | inconnue | inutilisé |

## Images et polices

| Fichier | Usage | Origine | État |
|---|---|---|---|
| `ChatGPT Image 13 mai 2025…png` | titre « Next Quest » | IA d'OpenAI, signée dans le fichier | 🟡 à déclarer |
| `Icônes de fantasy médiévale colorées.png` | icônes | IA d'OpenAI, signée dans le fichier | 🟡 à déclarer |
| `Interface médiévale…png` (2), `Cadre.png`, `processed_image.png` et `Sprite/Refuge` | interface | très probablement IA, d'après le style et la ressemblance avec l'image Gemini | 🟡 à confirmer, puis à déclarer |
| `Gemini_Generated_Image…png` | jamais | IA de Google, signée dans le fichier | inutilisé |
| `soapbubble.png`, `soapbubble2.png`, `sopabubble3.png` | aura de tristesse | inconnue | 🔴 |
| `WhatsApp Image 2025-05-13…png` | feuilles | inconnue | 🔴 |
| Cinq blasons (`textures/*_blason.png`) | énigme des blasons | inconnue ; le style rappelle les blasons de Wikimedia Commons, dont beaucoup demandent un crédit | 🟡 à confirmer |
| `image (1).png`, `image (2).png` | aide des commandes | photo de manette Xbox, origine inconnue ; marque de Microsoft | 🟡 à redessiner |
| `flame.png`, `splash.png` | effets | inconnue, formes très simples | 🟡 à confirmer |
| `SolGrains.png`, `SolMotifs.png`, `Photo.png`, `Carreaux.png` | sols, maison | faites pour le jeu | 🟢 |
| `AppIcon.png` | icône du jeu | assemblée pour le jeu, à partir de ses images | 🟡 comme ses images |
| MedievalSharp, de Wojciech Kalinowski | police du Refuge | SIL Open Font License | 🟢 joindre le texte de la licence |
| LiberationSans | police de Unity | SIL Open Font License | 🟢 joindre le texte de la licence |
| Emojis EmojiOne | exemple livré avec TextMesh Pro | licence propre à EmojiOne | 🟡 à retirer si le jeu ne s'en sert pas |

## Code, shaders et contributions

- Aucun script ni shader du jeu ne porte la mention d'un auteur extérieur.
- Quatre noms apparaissent dans l'historique du dépôt. Chaque contributeur garde ses droits sur son travail : il faut l'accord écrit de chacun avant de vendre.
- Les textes, scripts, modèles ou sons faits avec l'aide d'une IA entrent aussi dans la question de Steam dès que le joueur les voit ou les entend.

## Crédits à afficher dans le jeu

> Musique : « Peaceful Village », Stefan Grossmann, CC BY 4.0
> Musique : « Desperation Sets In », Marty Opsahl / MegaPixel Music (soundcloud.com/megapixelmusic), CC BY 3.0
> Musique : « Dungeon 04 », Beau Buckley (licence à confirmer)
> Sons : « Menu Selection Click » et « Picked Coin Echo 2 », NenadSimic, CC BY 3.0
> Sons : VoiceBosch
> Personnages d'après KayKit, Kay Lousberg, CC0
> Police : MedievalSharp, Wojciech Kalinowski, SIL Open Font License

Les licences CC BY demandent aussi un lien vers la licence, et de signaler toute modification.

## Sources

[Licence de l'Asset Store](https://unity.com/legal/as-terms) (articles 2.2.1 et 2.2.1.1) · [Déclaration de l'IA sur Steam](https://partner.steamgames.com/doc/gettingstarted/contentsurvey) · [Mixamo, réponses de la communauté Adobe](https://community.adobe.com/questions-696/mixamo-faq-licensing-royalties-ownership-eula-and-tos-589400) · [MedievalSharp](https://fontlibrary.org/en/font/medievalsharp)
