# ProjetOmega

Jeu d'aventure 3D en monde ouvert : un village, quatre terres, et un Cœur à ranimer dans chacune.

## Histoire

Quelqu'un ne sort plus de chez lui. Il joue, et dans son jeu un village compte sur lui : le Refuge, avec sa mère Mira et sa sœur Lysa.
Une vague de monstres s'y prépare. Repousser cette vague l'aidera à ouvrir une autre porte, la sienne.

1. **Ranimer les quatre Cœurs**, dans l'ordre voulu.
2. **Se préparer** : chaque habitant rencontré se battra au Refuge, et l'énergie mentale en fait le courage.
3. **Repousser la vague finale**, lancée en parlant à Kael. Perdre n'est pas la fin : le Refuge en sort plus fort.
4. **Ouvrir la porte d'entrée**, dans la maison.

- **Énergie mentale** : les réussites la font monter et déclenchent de petits pas dans la vraie vie. Trois donjons, ou une heure et demie de jeu, sans dormir : la fatigue ralentit tout. Huit heures loin du jeu reposent autant qu'une nuit.
- **Les pas se voient** : volets ouverts, téléphone rallumé, repas chaud, photo de famille, pain. Chacun change la maison (`RealLife`).
- **Les deux mondes se mélangent** : chaque donjon, ou chaque demi-heure de jeu, sans dormir fait passer des choses d'un monde à l'autre, en trois degrés (`Blur`, objet « Autre monde » des deux scènes). Dormir remet tout en place.
- **Rentrer ou rester** : maintenir H (Select à la manette) ramène chez soi à tout moment, sauf pendant la vague finale ; un donjon quitté est à refaire. De 8 h à 23 h, la famille appelle cinq fois au cours de l'aventure, et il faut rentrer pour décrocher. Un appel manqué est perdu (`FamilyCall`, `WayHome`).
- **Deux interfaces** : à la maison, du papier clair et une police ordinaire, sans rien de permanent à l'écran (`RealStyle`) ; au Refuge, le bois et le parchemin d'origine (`Sprite/Refuge`, `UITheme`). En marchant, une seule barre dit quoi faire (`GoalMarker`) et le reste n'apparaît que lorsqu'il sert (`GameHud`, `Reveal`) ; les annonces pendent à une enseigne (`HangingSign`) et les dialogues s'écrivent sur un parchemin cloué. Tab montre où l'on en est.
- **Heure réelle** : le soleil du Refuge suit l'horloge de l'ordinateur, et Mira sert le repas de 12 h à 14 h et de 19 h à 22 h.

### Les quatre Cœurs

Quatre terres entourent le Refuge, façonnées par une énergie ancienne et reliées par un équilibre fragile, aujourd'hui menacé.
Chacune porte une émotion. Son premier donjon garde le **Sceau** ; le briser ouvre le donjon du **Cœur**, plus loin.
Une fois la salle résolue, le Cœur ne se ranime que si le héros porte l'aura de la même émotion.

| Terre | Émotion | Sceau | Cœur |
|---|---|---|---|
| Feu | Colère | Salle des Pièges | Arène de la Colère |
| Eau | Tristesse | Salle des Cristaux | Salle des Souvenirs |
| Forêts | Joie | Salle des Gardiens | Salle des Blasons |
| Air | Stress | Salle des Reflets | Salle des Reflets |

Un repère mène au prochain but ; entrer dans une autre terre le change. Chaque Cœur ranimé laisse une force permanente :

- Colère : 15 % de dégâts en plus
- Tristesse : la santé revient deux fois plus vite
- Joie : endurance récupérée 25 % plus vite
- Stress : compétence prête 25 % plus tôt

Chaque terre a son sol (`WorldGround.shader`), ses plantes (`WorldFlora`), ses oiseaux et papillons (`Critters`) et son air (`WorldLife`). Ranimer son Cœur la fait refleurir.

**Souvenirs** : douze objets de la vraie maison, trois par terre, attendent près des sentiers sous une lueur. S'en approcher rend un peu d'énergie mentale, et davantage quand une terre est complète (`Souvenir`). Tab en donne le compte.

### Héros, armes et habitants

Chaque classe manie cinq armes : deux au départ, trois à acheter. Chacune a son effet (`WeaponKind.cs`).

| Classe | Au départ | À acheter |
|---|---|---|
| Chevalier | Épée, Grande Hache | Masse (étourdit), Lance (transperce en ligne), Espadon (balaie et repousse) |
| Archer | Arc, Dague | Arc long (flèches traversantes), Arbalète (un carreau dévastateur), Lames jumelles (deux coups) |
| Mage | Bâton, Dague | Baguette (éclats rapides), Sceptre de givre (fige), Faux (rend de l'endurance) |

Au marché, Gauche et Droite passent d'une arme à l'autre chez un même marchand.

Les trois héros, les douze habitants et les nouvelles armes ont été retravaillés dans Blender à partir des modèles KayKit (CC0). Le fichier source est `Blender/Personnages.blend` ; le jeu lit les FBX de `Game/Assets/Personnages`, qui partagent le squelette KayKit et une seule texture-palette.

Les monstres prennent le visage de la terre où ils vivent : braise pour la Colère, larmes pour la Tristesse, fleurs trop souriantes pour la Joie, horloges pour le Stress. Chaque gardien porte une couronne à son image. Le composant `MonsterLook` des préfabriqués `Assets/Prefabs/Enemy` choisit le modèle ; dans un donjon, il suit l'émotion de la salle.

**Gardiens** : chaque Cœur a le sien. Celui de la Colère clôt les vagues de son arène ; les trois autres y attirent le héros une fois l'énigme de leur salle résolue. S'il est vaincu, il revient droit au gardien, sans refaire l'énigme.

| Gardien | Attaques de zone | Seconde phase |
|---|---|---|
| Colère | Frappe au sol, saut écrasant | Des braises tombent autour du héros |
| Tristesse | Marée qui n'épargne que ceux qui restent près de lui, larmes qui suivent le héros | La marée reflue et noie l'abri |
| Joie | Fleur dont seuls les creux sont sûrs, trois bonds de suite | Une seconde fleur s'ouvre dans les creux, les bonds sèment des confettis |
| Stress | Cadran où toutes les heures sonnent sauf une plage libre, échéances de plus en plus courtes | Une échéance tombe pendant le cadran |

Toute attaque de zone est annoncée au sol (`DangerZone.cs`). On y échappe en sortant de la zone ou en esquivant ; la garde n'arrête que la moitié du coup. Le gardien est vulnérable quand il reprend son souffle ; à mi-vie, il enchaîne deux attaques. Il bondit sur qui garde longtemps ses distances, et vise alors là où le héros court : l'archer et le mage risquent autant que le chevalier. Le déroulement commun est dans `GuardianBoss.cs`, les attaques dans `AngerGuardian.cs`, `SadnessGuardian.cs`, `JoyGuardian.cs` et `StressGuardian.cs`.

Ces règles sont dans `Story.cs`, `Mind.cs`, `GameClock.cs` et `FinalWave.cs`, dans `Game/Assets/Script`.

## Ouvrir le projet

- Unity **2023.2.20f1** (URP 16), dossier `Game/`.
- Sous Windows, cloner dans un chemin court ou activer les chemins longs : `git config --global core.longpaths true`.
- Lancer depuis la scène `Assets/Scenes/Design world.unity`.

## Commandes

| Action | Clavier / souris | Manette |
|---|---|---|
| Se déplacer | ZQSD | Stick gauche |
| Caméra | Souris | Stick droit |
| Courir | Maj gauche | Clic stick gauche |
| Esquiver | Espace | X |
| Attaquer | Clic gauche | A |
| Parer | Clic droit | B |
| Compétence de classe | C | LB |
| Changer d'arme | X | RB |
| Verrouiller une cible | F ou clic molette | RT |
| Interagir, parler | E | A |
| Statistiques | Tab | Y |
| Pause, retour | Échap | Start, B |
| Énigmes : arme / prendre ou poser un miroir | A | LT |
| Énigmes : blason / tourner un miroir | R | RT |
| Aura : colère, tristesse, joie, stress | 1, 2, 3, 4 | Croix haut, bas, droite, gauche |
| Menus | Flèches, Entrée, Échap ou souris | Stick gauche, A, B |

Les touches sont données pour un clavier AZERTY et suivent la position physique (WASD en QWERTY).

## Tester et construire

- Tests : `Window > General > Test Runner > EditMode`.
- Build Windows : `Tools > Build Windows`, sortie dans `Builds/Windows/`.
