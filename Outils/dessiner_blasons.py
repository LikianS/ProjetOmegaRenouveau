"""Dessine les cinq blasons de la salle des Blasons, les flammes et l'onde de pluie.

Tout est décrit ici point par point, sans aucune image de départ : ces dessins appartiennent au jeu.
Usage : python Outils/dessiner_blasons.py [dossier de sortie]   (demande numpy et Pillow)
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

SORTIE = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parent.parent / "Game/Assets/textures"
FIN = 2  # on dessine deux fois plus grand, puis on réduit : bords lisses
LARG, HAUT = 1000, 1100
CENTRE = (500, 540)  # milieu de la tête
ENCRE = (24, 22, 30)


def doux(bas, haut, x):
    x = np.clip((x - bas) / (haut - bas), 0, 1)
    return x * x * (3 - 2 * x)


def contour_ecu(marge):
    """Bord de l'écu : haut droit, flancs droits, puis deux arcs jusqu'à la pointe."""
    g, d, h, b, coude = marge, LARG - marge, marge, HAUT - 1.35 * marge, 470
    t = np.linspace(0, 1, 60)
    # Courbe de Bézier du coude à la pointe : elle quitte le flanc à la verticale.
    p1, p2 = (d, coude + 250), (500 + .42 * (d - 500), b - 105)
    arc = [tuple((1 - u) ** 3 * a + 3 * u * (1 - u) ** 2 * m + 3 * u * u * (1 - u) * n + u ** 3 * z
                 for a, m, n, z in zip((d, coude), p1, p2, (500, b))) for u in t]
    return [(g, h), (d, h)] + arc + [(LARG - x, y) for x, y in arc[::-1]]


def ecu(teinte):
    """Champ de couleur à bordure claire, un côté dans la lumière et l'autre dans l'ombre."""
    im = Image.new("RGBA", (LARG * FIN, HAUT * FIN), ENCRE + (0,))
    t = np.array(teinte, float)
    metal = np.array([214, 190, 128.])

    # Dans le jeu, l'écu est posé sur un disque : le champ s'arrête donc aussi au bord de ce disque.
    def remplir(marge, gauche, droite, disque=True):
        for c, x0, x1 in ((gauche, 0, 500), (droite, 500, LARG)):
            masque = Image.new("L", im.size)
            ImageDraw.Draw(masque).polygon([(x * FIN, y * FIN) for x, y in contour_ecu(marge)], fill=255)
            if disque:
                rond = Image.new("L", im.size)
                ImageDraw.Draw(rond).ellipse([marge * FIN, marge * FIN, (LARG - marge) * FIN, (HAUT - marge) * FIN], fill=255)
                masque = ImageChops.multiply(masque, rond)
            boite = (x0 * FIN, 0, x1 * FIN, HAUT * FIN)
            im.paste(tuple(int(v) for v in c) + (255,), boite, masque.crop(boite))

    remplir(3, ENCRE, ENCRE, False)
    remplir(14, metal * 1.08, metal * .78, False)
    remplir(44, ENCRE, ENCRE)
    remplir(52, np.minimum(t * 1.1, 255), t * .87)
    return im


class Tete:
    """Tête vue de face : on décrit une moitié, l'autre est son reflet, plus sombre."""

    def __init__(self, sombre, clair, echelle=1.0):
        self.echelle = echelle
        self.sombre, self.clair = np.array(sombre, float), np.array(clair, float)
        self.im = Image.new("RGBA", (LARG * FIN, HAUT * FIN), tuple(sombre) + (0,))
        self.d = ImageDraw.Draw(self.im)

    def face(self, points, ton, couleur=None):
        for cote in (-1, 1):
            k = np.clip(ton + (.1 if cote < 0 else -.1), 0, 1)
            c = np.array(couleur) if couleur else self.sombre + (self.clair - self.sombre) * k
            c = tuple(int(v) for v in np.clip(c, 0, 255)) + (255,)
            e = self.echelle
            p = [((CENTRE[0] + cote * x * e) * FIN, (CENTRE[1] + y * e) * FIN) for x, y in points]
            self.d.polygon(p, fill=c, outline=c)

    def pointe(self, points, epais, ton, couleur=None):
        """Corne ou bois : une ligne qui s'affine, coupée en deux dans la longueur."""
        p = np.array(points, float)
        l = np.linspace(epais, 0, len(p))
        dirs = np.gradient(p, axis=0)
        n = np.stack([dirs[:, 1], -dirs[:, 0]], 1) / np.hypot(*dirs.T)[:, None]
        for i in range(len(p) - 1):
            a, b, na, nb = p[i], p[i + 1], n[i] * l[i], n[i + 1] * l[i + 1]
            for s, dt in ((1, .12), (-1, -.12)):
                c = None if couleur is None else tuple(np.array(couleur) * (1 + s * .12))
                self.face([a, b, b + s * nb, a + s * na], ton + dt, c)

    def poser(self, champ, trait=9):
        """Pose la tête sur l'écu, cernée d'un trait d'encre."""
        a = self.im.getchannel("A")
        petit = a.resize((LARG, HAUT), Image.LANCZOS).filter(ImageFilter.MaxFilter(2 * trait + 1))
        cerne = petit.filter(ImageFilter.GaussianBlur(3)).point(lambda v: max(0, min(255, (v - 100) * 5)))
        champ.paste(ENCRE + (255,), (0, 0), cerne.resize(a.size, Image.LANCZOS))
        champ.alpha_composite(self.im)
        return champ


def cerf():
    t = Tete((112, 122, 150), (250, 250, 246), .99)
    bois = (226, 196, 140)
    t.pointe([(48, -105), (105, -165), (185, -205), (245, -265), (262, -340)], 22, .5, bois)
    t.pointe([(112, -168), (112, -225), (88, -275)], 14, .5, bois)
    t.pointe([(185, -205), (178, -265), (150, -325)], 14, .5, bois)
    t.pointe([(235, -250), (290, -272), (325, -318)], 13, .5, bois)
    t.pointe([(62, -118), (40, -165), (34, -205)], 11, .5, bois)
    t.face([(70, -78), (150, -130), (232, -112), (200, -55), (100, -22)], .3)
    t.face([(92, -62), (152, -104), (205, -100), (178, -66), (108, -38)], .0)
    t.face([(0, -120), (62, -112), (0, -10)], .95)
    t.face([(62, -112), (96, -48), (48, 5), (0, -10)], .8)
    t.face([(96, -48), (108, 25), (48, 5)], .5)
    t.face([(0, -10), (48, 5), (34, 150), (0, 160)], .9)
    t.face([(48, 5), (108, 25), (82, 110), (34, 150)], .62)
    t.face([(82, 110), (62, 205), (34, 150)], .4)
    t.face([(34, 150), (62, 205), (58, 245), (0, 235), (0, 160)], .72)
    t.face([(58, 245), (34, 285), (0, 292), (0, 235)], .35)
    t.face([(0, 182), (40, 178), (46, 206), (22, 234), (0, 240)], 0, ENCRE)
    t.face([(50, 18), (64, 2), (88, -4), (102, 8), (98, 28), (72, 34)], 0, ENCRE)
    t.face([(76, 4), (90, 4), (86, 15), (76, 15)], 0, (255, 255, 255))
    # Collier de fourrure
    t.face([(78, 130), (128, 190), (100, 215), (118, 285), (74, 285), (68, 350), (34, 320), (0, 385), (0, 292), (34, 285), (62, 235)], .5)
    t.face([(34, 285), (0, 292), (0, 385), (34, 320)], .75)
    return t.poser(ecu((44, 92, 206)))


def lion():
    t = Tete((150, 78, 14), (255, 226, 96), 1.2)
    roux = np.array([196, 96, 20.])
    # Crinière : deux couronnes de mèches
    for n, r0, r1, dec, k in ((11, 170, 318, 0, .72), (10, 150, 262, .5, 1.02)):
        for i in range(n):
            a = -np.pi / 2 + np.pi * (i + dec) / (n - 1 + 2 * dec)
            da = np.pi / n * .72
            e = r1 * (1.0 if i % 2 else .9)
            p = lambda ang, r: (max(0, np.cos(ang) * r), np.sin(ang) * r * 1.04)
            t.face([p(a - da, r0), p(a, e), p(a, r0 * .6)], 0, tuple(roux * k * 1.12))
            t.face([p(a + da, r0), p(a, e), p(a, r0 * .6)], 0, tuple(roux * k * .86))
    t.face([(92, -128), (150, -186), (184, -140), (150, -84)], .55)
    t.face([(116, -126), (150, -160), (164, -134), (142, -104)], .05)
    t.face([(0, -150), (92, -132), (44, -60), (0, -70)], .95)
    t.face([(92, -132), (146, -60), (118, -28), (44, -60)], .78)
    t.face([(146, -60), (152, 40), (98, 34), (118, -28)], .5)
    t.face([(0, -70), (44, -60), (40, 48), (0, 48)], .86)
    t.face([(44, -60), (118, -28), (98, 34), (40, 48)], .66)
    t.face([(152, 40), (112, 140), (90, 70), (98, 34)], .36)
    t.face([(0, 48), (40, 48), (98, 34), (112, 118), (54, 146), (0, 112)], 1)
    t.face([(112, 118), (112, 140), (62, 206), (0, 220), (0, 150), (54, 146)], .6)
    t.face([(0, 142), (52, 150), (40, 182), (0, 190)], 0, (120, 24, 24))
    t.face([(34, 149), (52, 150), (44, 178)], 0, (255, 250, 236))
    t.face([(0, 34), (50, 32), (36, 72), (0, 98)], 0, ENCRE)
    t.face([(0, 90), (5, 90), (5, 142), (52, 152), (112, 128), (54, 142), (0, 134)], 0, ENCRE)
    t.face([(36, -20), (62, -40), (114, -54), (108, -20), (84, 0), (52, -2)], 0, ENCRE)
    t.face([(56, -26), (96, -40), (92, -18), (76, -8), (60, -10)], 0, (255, 246, 190))
    t.face([(68, -33), (82, -37), (80, -10), (68, -10)], 0, ENCRE)
    t.face([(24, -44), (120, -84), (124, -56), (40, -26)], .15)
    return t.poser(ecu((192, 28, 34)))


def sanglier():
    t = Tete((22, 22, 30), (128, 124, 138), 1.24)
    # Crête de soies
    for i, (x, y) in enumerate([(0, -330), (52, -310), (98, -282), (142, -244)]):
        t.face([(max(0, x - 34), -150), (x, y), (x + 38, -140)], .12 + .1 * (i % 2))
    t.face([(92, -140), (178, -262), (232, -190), (190, -80)], .45)
    t.face([(122, -140), (178, -218), (204, -180), (174, -104)], 0, (120, 70, 74))
    t.face([(0, -200), (78, -178), (52, -70), (0, -60)], .7)
    t.face([(78, -178), (160, -100), (118, -30), (52, -70)], .5)
    t.face([(160, -100), (206, 30), (140, 60), (118, -30)], .28)
    t.face([(206, 30), (186, 150), (130, 170), (140, 60)], .12)
    t.face([(0, -60), (52, -70), (72, 80), (0, 80)], .85)
    t.face([(52, -70), (118, -30), (140, 60), (72, 80)], .6)
    t.face([(72, 80), (140, 60), (130, 170), (98, 180)], .38)
    t.face([(98, 170), (150, 166), (110, 250), (0, 276), (0, 200)], .2)
    # Groin
    t.face([(0, 78), (74, 78), (104, 122), (0, 112)], .95)
    t.face([(0, 110), (104, 120), (112, 178), (74, 220), (0, 226)], 0, (206, 142, 138))
    t.face([(0, 110), (104, 120), (100, 138), (0, 128)], 0, (232, 176, 168))
    t.face([(26, 152), (62, 146), (70, 180), (42, 196)], 0, ENCRE)
    # Défenses, sur un fond de bajoue
    t.face([(150, 60), (190, 140), (176, 212), (108, 240)], 0)
    t.pointe([(108, 224), (164, 214), (196, 168), (200, 96)], 27, .5, (244, 236, 210))
    t.face([(56, 0), (72, -22), (122, -36), (120, -4), (84, 12)], 0, ENCRE)
    t.face([(74, -8), (110, -22), (106, -6), (86, 4)], 0, (240, 70, 40))
    t.face([(42, -28), (130, -62), (132, -38), (56, -8)], .1)
    return t.poser(ecu((232, 194, 48)))


def licorne():
    t = Tete((132, 124, 166), (255, 255, 255), 1.12)
    crin, crin2 = (238, 150, 196), (190, 104, 170)
    # Crinière de chaque côté de l'encolure
    t.face([(60, -150), (150, -120), (196, -30), (150, -20), (214, 90), (156, 84), (206, 200), (140, 180), (166, 290), (96, 236), (60, 60)], 0, crin2)
    t.face([(60, -150), (128, -112), (150, -20), (130, 20), (156, 84), (128, 120), (140, 180), (96, 180), (60, 60)], 0, crin)
    t.face([(48, -140), (86, -262), (134, -206), (112, -112)], .7)
    t.face([(72, -150), (92, -222), (116, -196), (100, -128)], 0, (222, 160, 190))
    t.face([(0, -160), (74, -146), (40, -40), (0, -30)], .95)
    t.face([(74, -146), (112, -70), (104, 0), (40, -40)], .78)
    t.face([(104, 0), (100, 70), (70, 130), (44, 60), (40, -40)], .52)
    t.face([(0, -30), (40, -40), (44, 60), (38, 190), (0, 196)], .9)
    t.face([(44, 60), (70, 130), (66, 196), (38, 190)], .62)
    t.face([(0, 196), (38, 190), (66, 196), (78, 246), (50, 292), (0, 304)], .74)
    t.face([(50, 262), (62, 276), (50, 292), (0, 304), (0, 270)], .35)
    t.face([(34, 222), (58, 212), (60, 238), (44, 246)], 0, ENCRE)
    t.face([(0, 266), (50, 256), (50, 263), (0, 274)], 0, ENCRE)
    t.face([(50, -34), (92, -40), (106, -16), (78, -4), (58, -12)], 0, ENCRE)
    t.face([(70, -32), (84, -33), (80, -20)], 0, (255, 255, 255))
    # Toupet, puis corne torsadée
    t.face([(0, -170), (62, -154), (46, -96), (30, -110), (20, -50), (0, -84)], 0, crin)
    t.face([(0, -170), (30, -160), (20, -50), (0, -84)], 0, crin2)
    for i in range(6):
        y0, y1 = -150 - 42 * i, -150 - 42 * (i + 1)
        l0, l1 = 33 * (1 - i / 6), 33 * (1 - (i + 1) / 6)
        t.face([(0, y0 + 10), (l0, y0 - 2), (l1, y1 - 2), (0, y1 + 10)], 0, (255, 218, 110) if i % 2 else (222, 168, 62))
    return t.poser(ecu((112, 52, 168)))


def dragon():
    t = Tete((96, 14, 22), (255, 120, 70), 1.02)
    corne = (236, 222, 186)
    t.pointe([(78, -130), (128, -196), (196, -240), (236, -310), (222, -385)], 34, .5, corne)
    t.pointe([(122, -70), (196, -104), (262, -104), (318, -146)], 24, .5, corne)
    # Collerette
    t.face([(110, -60), (268, -30), (176, 6), (120, 20)], .3)
    t.face([(118, 0), (262, 62), (164, 70), (110, 80)], .2)
    t.face([(110, 60), (222, 152), (136, 134), (92, 130)], .1)
    t.face([(0, -240), (26, -168), (0, -120)], .5)
    t.face([(26, -168), (62, -206), (60, -140), (0, -120)], .3)
    t.face([(0, -156), (84, -140), (46, -56), (0, -40)], .85)
    t.face([(84, -140), (138, -54), (96, -14), (46, -56)], .62)
    t.face([(138, -54), (132, 48), (84, 70), (96, -14)], .36)
    t.face([(0, -40), (46, -56), (40, 120), (0, 128)], .95)
    t.face([(46, -56), (96, -14), (84, 70), (64, 130), (40, 120)], .58)
    t.face([(132, 48), (102, 150), (64, 130), (84, 70)], .24)
    t.face([(0, 128), (40, 120), (64, 130), (86, 176), (60, 214), (0, 206)], .78)
    t.face([(60, 214), (86, 176), (102, 150), (92, 236), (46, 300), (0, 316), (0, 206)], .12)
    # Gueule : crocs et langue de feu
    t.face([(0, 212), (62, 218), (72, 236), (38, 278), (0, 288)], 0, ENCRE)
    t.face([(0, 236), (20, 244), (14, 280), (0, 288)], 0, (255, 190, 50))
    t.face([(40, 208), (68, 206), (56, 252)], 0, (255, 250, 236))
    t.face([(12, 208), (32, 208), (22, 236)], 0, (255, 250, 236))
    t.face([(28, 150), (58, 146), (62, 166), (40, 176)], 0, ENCRE)
    t.face([(46, -28), (118, -44), (112, -12), (78, 8)], 0, ENCRE)
    t.face([(60, -24), (108, -36), (102, -14), (78, 0)], 0, (255, 232, 70))
    t.face([(82, -32), (90, -34), (88, -6), (82, -4)], 0, ENCRE)
    t.face([(34, -52), (130, -78), (134, -48), (48, -28)], .05)
    return t.poser(ecu((34, 122, 74)))


def flammes(nom, cote=512):
    """Quatre langues de feu blanches et floues ; la couleur vient des particules."""
    alea = np.random.default_rng(12)
    n = cote // 2
    feuille = np.zeros((cote, cote))
    for k in range(4):
        y, x = np.mgrid[0:n, 0:n] + .5
        v = (y - 26) / 190  # 0 à la pointe, 1 au pied
        u = (x - n / 2) / 82
        p = alea.uniform(0, 6.28, 4)
        u = u + (1 - v) * (.3 * np.sin(4.2 * v + p[0]) + .14 * np.sin(9 * v + p[1]))
        vv = np.clip(v, 0, 1)
        large = 1.75 * vv ** .8 * (1 - vv) ** .42 + .05 * np.sin(14 * v + p[2])
        d = large - np.abs(u) + .05 * np.sin(6 * u + 11 * v + p[3])
        a = doux(-.02, .4, d) * doux(0, .1, v) * (1 - doux(.93, 1, v))
        j, i = divmod(k, 2)
        feuille[j * n:(j + 1) * n, i * n:(i + 1) * n] = a
    px = np.full((cote, cote, 4), 255, "uint8")
    px[..., 3] = (feuille * 255 + .5).astype("uint8")
    Image.fromarray(px, "RGBA").save(SORTIE / nom)


def onde(nom, cote=512):
    """Rond d'une goutte dans l'eau : un cercle net et un second, plus pâle, à l'intérieur."""
    y, x = np.mgrid[0:cote, 0:cote] + .5
    r = np.hypot(x - cote / 2, y - cote / 2)
    a = 1 - doux(1.2, 3.4, np.abs(r - 251))
    a = np.maximum(a, .35 * (1 - doux(1, 5, np.abs(r - 214))))
    px = np.full((cote, cote, 4), 255, "uint8")
    px[..., 3] = (a * 255 + .5).astype("uint8")
    Image.fromarray(px, "RGBA").save(SORTIE / nom)


def main():
    for nom, dessin in (("cerf", cerf), ("dragon", dragon), ("licorne", licorne), ("lion", lion), ("sanglier", sanglier)):
        dessin().resize((LARG, HAUT), Image.LANCZOS).save(SORTIE / f"{nom}_blason.png")
    flammes("flame.png")
    onde("splash.png")


if __name__ == "__main__":
    main()
