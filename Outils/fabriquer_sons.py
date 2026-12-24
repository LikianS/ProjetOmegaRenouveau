"""Fabrique les sons du héros, des dialogues, des quêtes, des menus et de la boutique.

Tout est calculé ici, sans aucun enregistrement : ces sons appartiennent au jeu.
Usage : python Outils/fabriquer_sons.py   (demande numpy et scipy)
"""
import wave
from pathlib import Path

import numpy as np
from scipy.signal import butter, fftconvolve, sosfilt

SR = 44100
SORTIE = Path(__file__).resolve().parent.parent / "Game/Assets/Son/Refuge"
alea = np.random.default_rng(12)


def temps(d):
    return np.arange(int(SR * d)) / SR


def bruit(d):
    return alea.standard_normal(int(SR * d))


def filtre(x, bas=None, haut=None):
    if bas and haut:
        return sosfilt(butter(2, [bas, haut], "band", fs=SR, output="sos"), x)
    if haut:
        return sosfilt(butter(2, haut, "low", fs=SR, output="sos"), x)
    return sosfilt(butter(2, bas, "high", fs=SR, output="sos"), x)


def frappe(d, chute, attaque=0.002):
    """Enveloppe d'un coup : montée brève, puis extinction."""
    t = temps(d)
    return np.minimum(1, t / attaque) * np.exp(-t / chute)


def bosse(d, sommet):
    """Enveloppe d'un souffle : monte jusqu'à `sommet` (0 à 1), puis retombe."""
    x = temps(d) / d
    return np.where(x < sommet, np.sin(np.pi / 2 * x / sommet), np.cos(np.pi / 2 * (x - sommet) / (1 - sommet))) ** 2


def glisse(f0, f1, d, forme=1.0):
    """Son pur dont la hauteur va de f0 à f1."""
    f = f0 * (f1 / f0) ** ((temps(d) / d) ** forme)
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def bois(f, d=0.25, chute=0.045):
    """Lame de bois frappée, comme un xylophone sourd."""
    t = temps(d)
    s = sum(a * np.sin(2 * np.pi * f * r * t) * np.exp(-t / (chute * c)) for r, a, c in ((1, 1, 1), (2.76, .35, .45), (5.4, .15, .25)))
    choc = filtre(bruit(d), 700, 3500) * np.exp(-t / 0.004) * 0.35
    return (s + choc) * np.minimum(1, t / 0.0012)


def corde(f, d=0.9, eclat=0.5):
    """Corde pincée (Karplus-Strong), entre le luth et la harpe."""
    n = int(SR / f)
    ligne = filtre(bruit(n / SR + 0.01), haut=900 + 5000 * eclat)[:n]
    ligne = ligne - ligne.mean()
    sortie = np.empty(int(SR * d))
    for i in range(len(sortie)):
        v = ligne[i % n]
        ligne[i % n] = 0.4985 * (v + ligne[(i + 1) % n])
        sortie[i] = v
    t = temps(d)
    return sortie / (np.abs(sortie).max() + 1e-9) * np.minimum(1, t / 0.001) * np.minimum(1, (d - t) / (d * 0.4))


def papier(d, sommet=0.3):
    """Froissement de parchemin : un souffle aigu haché de petits craquements."""
    grain = np.repeat(alea.random(int(d * 260) + 1) ** 3, SR // 260 + 1)[: int(SR * d)]
    grain = filtre(grain, haut=400)
    return filtre(bruit(d), 1800, 7500) * grain * bosse(d, sommet)


def mele(d, *parts):
    """Superpose des sons, chacun (volume, départ en secondes, son)."""
    s = np.zeros(int(SR * d))
    for volume, depart, son in parts:
        i = int(SR * depart)
        son = son[: len(s) - i]
        s[i:i + len(son)] += volume * son
    return s


def salle(s, force=0.12, d=0.35):
    """Léger écho d'une pièce."""
    queue = filtre(bruit(d), 300, 4000) * np.exp(-temps(d) / (d / 4))
    echo = fftconvolve(s, queue)[: len(s)]
    return s + force * echo * np.abs(s).max() / (np.abs(echo).max() + 1e-9)


def ecrit(nom, s, crete):
    n = int(SR * 0.012)
    s = filtre(s, bas=35)
    s[-n:] *= np.linspace(1, 0, n)
    s = s / np.abs(s).max() * crete
    with wave.open(str(SORTIE / f"{nom}.wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes((s * 32767).astype("<i2").tobytes())


def main():
    SORTIE.mkdir(parents=True, exist_ok=True)

    # Héros
    ecrit("heros_pas", mele(0.22,
        (1.0, 0, glisse(150, 62, 0.12) * frappe(0.12, 0.022)),
        (0.35, 0.004, filtre(bruit(0.12), 500, 2600) * frappe(0.12, 0.018)),
        (0.16, 0.055, filtre(bruit(0.12), 1200, 4500) * bosse(0.12, 0.25))), 0.13)
    ecrit("heros_attaque", mele(0.34,
        (1.0, 0, filtre(bruit(0.24), 500, 2200) * bosse(0.24, 0.35)),
        (0.6, 0.03, filtre(bruit(0.18), 2500, 7000) * bosse(0.18, 0.4)),
        (0.22, 0.05, glisse(1500, 620, 0.2) * bosse(0.2, 0.3))), 0.5)
    ecrit("heros_esquive", mele(0.42,
        (1.0, 0, filtre(bruit(0.36), 220, 1100) * bosse(0.36, 0.22)),
        (0.5, 0.02, filtre(bruit(0.3), 1100, 3800) * bosse(0.3, 0.3)),
        (0.3, 0, glisse(130, 60, 0.12) * frappe(0.12, 0.03))), 0.6)
    # Ré mineur qui descend et s'éteint : une chute, pas une punition.
    ecrit("heros_mort", salle(mele(2.6,
        (0.9, 0, glisse(120, 42, 0.5) * frappe(0.5, 0.14)),
        (0.25, 0, filtre(bruit(0.3), 200, 900) * frappe(0.3, 0.06)),
        (0.6, 0.12, corde(293.66, 1.6, 0.35)),
        (0.6, 0.42, corde(220.0, 1.7, 0.3)),
        (0.65, 0.78, corde(174.61, 1.7, 0.25)),
        (0.8, 1.2, corde(146.83, 1.4, 0.2))), 0.25, 0.9), 0.55)

    # Dialogues : la plume qui court
    ecrit("dialogue_lettre", mele(0.05, (1.0, 0, bois(620, 0.05, 0.007)), (0.4, 0, filtre(bruit(0.03), 2500, 6500) * frappe(0.03, 0.004))), 0.22)
    # Quête, énigme résolue, Cœur ranimé : deux cordes qui montent
    ecrit("quete_annonce", salle(mele(0.75, (0.8, 0, corde(440.0, 0.7, 0.5)), (0.8, 0.09, corde(587.33, 0.65, 0.5))), 0.12), 0.34)

    # Menus : parchemin déroulé ou replié, avec une note qui monte ou descend
    ecrit("menu_ouvre", salle(mele(0.5, (1.0, 0, papier(0.32, 0.35)), (0.5, 0.0, bois(392.0)), (0.5, 0.075, bois(587.33)))), 0.42)
    ecrit("menu_ferme", salle(mele(0.45, (0.8, 0, papier(0.24, 0.2)), (0.5, 0.0, bois(587.33)), (0.55, 0.075, bois(392.0)))), 0.4)

    # Boutique
    piece = lambda f: sum(a * np.sin(2 * np.pi * f * r * temps(0.4)) for r, a in ((1, 1), (1.51, .6), (2.63, .35))) * frappe(0.4, 0.07, 0.001)
    ecrit("boutique_achat", salle(mele(0.95,
        (0.35, 0, piece(2350)), (0.3, 0.07, piece(2790)), (0.25, 0.12, piece(2560)),
        (0.7, 0.12, corde(587.33, 0.7, 0.6)), (0.7, 0.21, corde(739.99, 0.7, 0.6)), (0.75, 0.3, corde(880.0, 0.62, 0.6)))), 0.4)
    ecrit("boutique_refus", salle(mele(0.5, (0.9, 0, bois(233.08, 0.3, 0.07)), (0.9, 0.13, bois(174.61, 0.35, 0.09)))), 0.42)
    # Pas assez d'or : deux petits coups secs sur le comptoir
    ecrit("boutique_erreur", salle(mele(0.36, (0.9, 0, bois(196.0, 0.18, 0.04)), (0.9, 0.1, bois(185.0, 0.22, 0.045)))), 0.42)


if __name__ == "__main__":
    main()
