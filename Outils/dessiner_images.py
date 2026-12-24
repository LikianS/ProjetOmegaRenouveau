"""Dessine les bulles de l'aura de tristesse et la feuille des arbres.

Tout est calculé ici, sans aucune image de départ : ces dessins appartiennent au jeu.
Usage : python Outils/dessiner_images.py   (demande numpy et Pillow)
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

SORTIE = Path(__file__).resolve().parent.parent / "Game/Assets/Sprite"
FIN = 3  # on dessine trois fois plus grand, puis on réduit : bords lisses


def doux(bas, haut, x):
    x = np.clip((x - bas) / (haut - bas), 0, 1)
    return x * x * (3 - 2 * x)


def tache(x, y, cx, cy, rx, ry, angle, flou):
    """Reflet ovale, incliné, aux bords plus ou moins nets."""
    c, s = np.cos(np.radians(angle)), np.sin(np.radians(angle))
    u, v = (x - cx) * c + (y - cy) * s, -(x - cx) * s + (y - cy) * c
    return 1 - doux(1 - flou, 1 + flou, np.hypot(u / rx, v / ry))


def bulle(nom, taille, centre, rayon, teintes, coeur, bord, irise, graine):
    """Une bulle : cœur transparent, anneau coloré, reflet de fenêtre et contre-reflet."""
    alea = np.random.default_rng(graine)
    larg, haut = taille[0] * FIN, taille[1] * FIN
    y, x = np.mgrid[0:haut, 0:larg]
    x, y = ((x + .5) / FIN - centre[0]) / rayon, ((y + .5) / FIN - centre[1]) / rayon
    r, a = np.hypot(x, y), np.arctan2(y, x)

    # Film de savon : de larges vagues de couleur, plus serrées près du bord.
    onde = 1.1 * r ** 4 + .7 * y - .3 * x
    for _ in range(5):
        fx, fy, p = alea.uniform(-4, 4), alea.uniform(-4, 4), alea.uniform(0, 6.28)
        onde = onde + .24 * np.sin(fx * x + fy * y + p + onde)
    k = (onde * irise) % 1 * len(teintes)
    i, f = np.floor(k).astype(int) % len(teintes), (k % 1)[..., None]
    f = f * f * (3 - 2 * f)
    t = np.array(teintes, float) / 255
    couleur = t[i] * (1 - f) + t[(i + 1) % len(teintes)] * f

    anneau = doux(.62, .98, r)
    alpha = coeur + (bord - coeur) * anneau
    couleur = couleur * (1 - .25 * doux(.9, 1, r)[..., None] * doux(-.6, .4, y)[..., None])
    # Reflet courbe en haut à gauche, qui suit la bulle ; lueur opposée ; filet clair au bord.
    arc = np.abs((a + 2.35 + np.pi) % (2 * np.pi) - np.pi)
    fenetre = doux(.56, .62, r) * (1 - doux(.8, .86, r)) * (1 - doux(.34, .44, arc))
    eclat = doux(.58, .63, r) * (1 - doux(.76, .82, r)) * doux(.54, .6, arc) * (1 - doux(.66, .72, arc)) * (a > -2.35)
    lueur = .5 * doux(.72, .84, r) * (1 - doux(.86, .93, r)) * doux(.35, 1, np.cos(a - .85))
    filet = .55 * doux(.93, .97, r) * (1 - doux(.975, 1, r))
    point = tache(x, y, .34, .5, .06, .045, -35, .5)
    clair = np.clip(.88 * fenetre + .7 * eclat + lueur + filet + .8 * point, 0, 1)[..., None]
    couleur = couleur * (1 - clair) + clair
    alpha = np.maximum(alpha, clair[..., 0] * min(1, bord * 1.35)) * (1 - doux(.99, 1.0, r))

    px = np.dstack([couleur * alpha[..., None], alpha])
    px = px.reshape(taille[1], FIN, taille[0], FIN, 4).mean((1, 3))
    px[..., :3] /= np.maximum(px[..., 3:], 1e-4)
    Image.fromarray((np.clip(px, 0, 1) * 255 + .5).astype("uint8"), "RGBA").save(SORTIE / nom)


def feuille(nom, taille=(577, 433)):
    """Feuille pliée le long de sa nervure, en facettes comme le reste du décor."""
    e = 4
    p0, p1, p2 = np.array([152, 246.]), np.array([255, 205.]), np.array([392, 52.])

    def nervure(t):
        return (1 - t) ** 2 * p0 + 2 * t * (1 - t) * p1 + t * t * p2

    def cote(t, large):
        d = 2 * (1 - t) * (p1 - p0) + 2 * t * (p2 - p1)
        n = np.array([d[1], -d[0]]) / np.hypot(*d)
        return nervure(t) + n * large

    pas = [0, .16, .36, .57, .78, 1]
    haut = [0, 40, 62, 60, 36, 0]
    bas = [0, 44, 72, 70, 42, 0]
    vif, sombre = np.array([188, 224, 40]), np.array([78, 136, 22])
    image = Image.new("RGBA", (taille[0] * e, taille[1] * e))
    d = ImageDraw.Draw(image)

    def forme(points, melange):
        c = tuple(int(v) for v in sombre + (vif - sombre) * melange) + (255,)
        d.polygon([tuple(p * e) for p in points], fill=c, outline=c)

    tige = [(150, 240), (160, 252), (132, 270), (122, 290), (110, 286), (118, 262)]
    forme([np.array(p, float) for p in tige], .3)
    for i in range(5):
        a, b = nervure(pas[i]), nervure(pas[i + 1])
        ha, hb = cote(pas[i], haut[i]), cote(pas[i + 1], haut[i + 1])
        ba, bb = cote(pas[i], -bas[i]), cote(pas[i + 1], -bas[i + 1])
        # Un côté prend la lumière, l'autre reste dans l'ombre du pli.
        forme([a, hb, ha], .74 + .05 * i)
        forme([a, b, hb], .88 + .03 * i)
        forme([a, bb, ba], .16 + .06 * i)
        forme([a, b, bb], .3 + .07 * i)
    ligne = [tuple(nervure(t) * e) for t in np.linspace(0, .97, 40)]
    d.line(ligne, fill=(222, 240, 138, 255), width=4 * e, joint="curve")
    image = image.resize(taille, Image.LANCZOS)
    # Vert sous les pixels transparents : pas de liseré sombre quand la feuille est loin.
    fond = Image.new("RGBA", taille, (110, 160, 46, 0))
    px, vide = np.array(image), np.array(fond)
    px[px[..., 3] == 0] = vide[0, 0]
    Image.fromarray(px, "RGBA").save(SORTIE / nom)


def main():
    lagon = [(64, 132, 214), (96, 196, 226), (150, 120, 214), (226, 134, 196), (120, 170, 236)]
    perle = [(222, 236, 248), (190, 214, 238), (236, 240, 250), (204, 210, 240)]
    brume = [(120, 186, 190), (150, 160, 214), (110, 170, 206), (170, 200, 200)]
    bulle("Bulle1.png", (500, 500), (251, 247), 174, lagon, .62, .97, .62, 4)
    bulle("Bulle2.png", (500, 500), (252, 244), 160, perle, .6, .97, .6, 9)
    bulle("Bulle3.png", (577, 433), (302, 264), 127, brume, .28, .46, .6, 21)
    feuille("Feuille.png")


if __name__ == "__main__":
    main()
