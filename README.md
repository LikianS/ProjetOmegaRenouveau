# ProjetOmega

Jeu d'aventure 3D en monde ouvert : un village, quatre terres, et un Cœur à ranimer dans chacune.

## Histoire

Quatre terres entourent le Refuge, façonnées par une énergie ancienne et reliées par un équilibre fragile, aujourd'hui menacé.
Chacune porte une émotion. Son premier donjon garde le **Sceau** ; le briser ouvre le donjon du **Cœur**, plus loin.
Une fois la salle résolue, le Cœur ne se ranime que si le héros porte l'aura de la même émotion.

| Terre | Émotion | Sceau | Cœur |
|---|---|---|---|
| Feu | Colère | Salle des Pièges | Arène de la Colère |
| Eau | Tristesse | Salle des Cristaux | Salle des Souvenirs |
| Forêts | Joie | Salle des Gardiens | Salle des Blasons |
| Air | Stress | Salle des Reflets | Salle des Reflets |

Le Refuge est le monde intérieur de quelqu'un qui n'arrive plus à ranger sa chambre : chaque retour à la maison y fait écho.
Un repère mène au prochain but ; entrer dans une autre terre le change. Chaque Cœur ranimé laisse une force permanente :

- Colère : 15 % de dégâts en plus
- Tristesse : la santé revient deux fois plus vite
- Joie : endurance récupérée 25 % plus vite
- Stress : compétence prête 25 % plus tôt

Ces règles et ces textes sont dans `Game/Assets/Script/Story.cs`.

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
