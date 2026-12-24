"""Compose la musique des donjons : « Sous la pierre », ré mineur, 48 mesures à 66 à la noire.

Notes et instruments sont écrits ici, sans aucun enregistrement : cette musique appartient au jeu.
Le morceau est enroulé sur lui-même (la fin de chaque note déborde sur le début) : la boucle est sans couture.
Usage : python Outils/composer_donjon.py sortie.wav   (demande numpy et scipy)
"""
import sys
import wave

import numpy as np
from scipy.signal import lfilter

SR = 44100
TEMPS = 60 / 66          # durée d'une noire
MESURES = 48
N = int(round(MESURES * 4 * TEMPS * SR / 1024)) * 1024   # longueur ronde : Unity n'ajoute pas de blanc à la fin
alea = np.random.default_rng(7)

NOTES = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


def hauteur(nom):
    """« Bb3 » → numéro MIDI."""
    return NOTES[nom[0]] + ("#" in nom) - ("b" in nom[1:]) + 12 * (int(nom[-1]) + 1)


def freq(m):
    return 440 * 2 ** ((m - 69) / 12)


def axe(d):
    return np.arange(int(SR * d)) / SR


def tenue(t, d, monte, tombe):
    """Enveloppe d'un son tenu pendant d secondes, avec montée et chute douces."""
    return np.sin(np.pi / 2 * np.clip(t / monte, 0, 1)) ** 2 * np.cos(np.pi / 2 * np.clip((t - d) / tombe, 0, 1)) ** 2


def harmoniques(phase, poids):
    """Somme des poids[h-1] × sin(h × phase), par puissances successives (bien plus rapide)."""
    z = np.exp(1j * phase)
    p, s = np.ones_like(z), np.zeros(len(z))
    for a in poids:
        p = p * z
        s += a * p.imag
    return s


# ---------- Instruments ----------

def cordes(m, d, clarte=1.0):
    """Petit ensemble à cordes : quatre archets légèrement désaccordés."""
    t, f = axe(d + 1.6), freq(m)
    s = np.zeros((2, len(t)))
    for k, (ecart, cote) in enumerate(((-5, .2), (-2, .75), (3, .35), (6, .85))):
        vib = .0022 * np.sin(2 * np.pi * (4.6 + .25 * k) * t + alea.uniform(0, 6)) * np.clip(t / 1.2, 0, 1)
        phase = 2 * np.pi * np.cumsum(f * 2 ** (ecart / 1200) * (1 + vib)) / SR + alea.uniform(0, 6)
        voix = harmoniques(phase, [np.exp(-(h * f / (1900 * clarte)) ** 1.1) / h for h in range(1, 17) if h * f < 9000])
        s += np.array([[1 - cote], [cote]]) * voix
    return s * tenue(t, d, min(1.1, d * .4), 1.5)


def choeur(m, d):
    """Voix lointaines, bouche mi-close."""
    t, f = axe(d + 2), freq(m)
    s = np.zeros((2, len(t)))
    for ecart, cote in ((-7, .25), (4, .7), (0, .5)):
        vib = .004 * np.sin(2 * np.pi * 5.1 * t + alea.uniform(0, 6)) * np.clip(t / 1.5, 0, 1)
        phase = 2 * np.pi * np.cumsum(f * 2 ** (ecart / 1200) * (1 + vib)) / SR
        formants = [np.exp(-((h * f - 480) / 190) ** 2) + .4 * np.exp(-((h * f - 900) / 160) ** 2)
                    + .06 * np.exp(-((h * f - 2500) / 350) ** 2) + .15 / h for h in range(1, 13)]
        s += np.array([[1 - cote], [cote]]) * harmoniques(phase, formants)
    return s * tenue(t, d, min(1.6, d * .45), 1.9)


def flute(m, d):
    """Flûte de bois : son presque pur, un peu de souffle, vibrato tardif."""
    t, f = axe(d + .5), freq(m)
    vib = .0045 * np.sin(2 * np.pi * 4.9 * t) * np.clip((t - .35) / .8, 0, 1)
    phase = 2 * np.pi * np.cumsum(f * (1 + vib - .012 * np.exp(-t / .04))) / SR
    s = np.sin(phase) + .22 * np.sin(2 * phase) + .1 * np.sin(3 * phase) + .03 * np.sin(4 * phase)
    r = np.exp(-2 * np.pi * 90 / SR)
    souffle = lfilter([1 - r], [1, -2 * r * np.cos(2 * np.pi * f / SR), r * r], alea.standard_normal(len(t)))
    s = s + .035 * souffle / souffle.std()
    return s * tenue(t, d, .09, .4)


def harpe(m, d=3.2):
    """Corde pincée (Karplus-Strong) : une salve de bruit qui tourne et s'adoucit."""
    f = freq(m)
    n = int(SR / f - .5)
    reste = SR / f - .5 - n                       # partie fractionnaire du retard : note juste
    x = np.zeros(int(SR * d))
    x[:n] = alea.uniform(-1, 1, n)
    x[:n] = np.convolve(np.r_[x[:n], x[:n]], np.ones(5) / 5, "same")[n // 2:n // 2 + n]
    x[:n] -= x[:n].mean()
    p = .5 ** (1 / (f * .9))                       # moitié du volume toutes les 0,9 s
    g = np.convolve([1 - reste, reste], [.5, .5]) * p
    s = lfilter([1], np.r_[1, np.zeros(n - 1), -g], x)
    t = axe(d)
    return s / np.abs(s).max() * np.minimum(1, t / .002) * np.minimum(1, (d - t) / .8)


def boite(m, d=3.5):
    """Boîte à musique : le souvenir de la maison, tout au fond du donjon."""
    t, f = axe(d), freq(m)
    s = sum(a * np.sin(2 * np.pi * f * r * t) * np.exp(-t / c) for r, a, c in ((1, 1, 1.1), (2.0, .28, .7), (3.01, .16, .35), (5.42, .1, .12), (8.9, .05, .05)))
    return s * np.minimum(1, t / .0015) * np.minimum(1, (d - t) / .5)


def tambour(d=1.6):
    t = axe(d)
    peau = np.sin(2 * np.pi * np.cumsum(52 + 46 * np.exp(-t / .035)) / SR) * np.exp(-t / .36)
    main = lfilter([.06], [1, -.94], alea.standard_normal(len(t))) * np.exp(-t / .03)
    return (peau + 1.4 * main) * np.minimum(1, t / .003)


def goutte(f):
    t = axe(.25)
    return np.sin(2 * np.pi * np.cumsum(f * (1 + .5 * t / .25)) / SR) * np.exp(-t / .035) * np.minimum(1, t / .002)


# ---------- Mélange circulaire ----------

class Piste:
    def __init__(self):
        self.s = np.zeros((2, N))

    def pose(self, mesure, temps, son, volume, cote=.5, flou=.010):
        """Place un son ; ce qui dépasse la fin revient au début."""
        i = int(((mesure * 4 + temps) * TEMPS + alea.normal(0, flou)) * SR) % N
        if son.ndim == 1:
            son = np.array([[np.cos(cote * np.pi / 2)], [np.sin(cote * np.pi / 2)]]) * son
        while son.shape[1]:
            k = min(N - i, son.shape[1])
            self.s[:, i:i + k] += volume * son[:, :k]
            son, i = son[:, k:], 0


def voute(s, duree=4.2, sombre=3400):
    """Écho d'une grande salle de pierre, lui aussi enroulé sur la boucle."""
    t = axe(duree)
    sortie = np.empty_like(s)
    for c in (0, 1):
        ri = alea.standard_normal(len(t)) * np.exp(-6.9 * t / duree) * np.clip(t / .025, 0, 1)
        R = np.fft.rfft(ri, N)
        f = np.fft.rfftfreq(N, 1 / SR)
        R *= np.exp(-(f / sombre) ** 1.1) * (1 - np.exp(-(f / 160) ** 2))
        sortie[c] = np.fft.irfft(np.fft.rfft(s[c]) * R, N)
    return sortie / np.sqrt((sortie ** 2).mean()) * np.sqrt((s ** 2).mean())


def vent():
    """Courant d'air dans les couloirs : un bruit grave qui enfle et retombe."""
    f = np.fft.rfftfreq(N, 1 / SR)
    t = np.arange(N) / N
    s = np.empty((2, N))
    for c in (0, 1):
        b = np.fft.irfft(np.fft.rfft(alea.standard_normal(N)) * np.exp(-((f - 260) / 170) ** 2), N)
        s[c] = b / b.std() * (.55 + .3 * np.sin(2 * np.pi * 7 * t + c) + .15 * np.sin(2 * np.pi * 17 * t + 2 * c))
    return s


# ---------- Partition ----------

# Une ligne par mesure : basse, puis accord des cordes.
ACCORDS = {
    "Dm": ("D2", "D3 A3 D4 F4"), "Dm/A": ("A1", "D3 A3 D4 F4"), "Dm/F": ("F2", "D3 A3 D4 F4"),
    "Bb": ("Bb1", "D3 Bb3 D4 F4"), "F": ("F2", "C3 A3 C4 F4"), "C": ("C2", "E3 G3 C4 E4"),
    "Gm": ("G2", "D3 Bb3 D4 G4"), "Eb": ("Eb2", "Eb3 Bb3 Eb4 G4"), "A": ("A1", "E3 A3 C#4 E4"),
    "Asus": ("A1", "E3 A3 D4 E4"),
}
GRILLE = [m.split() for m in (
    "Dm Dm Bb Bb Gm Gm Asus A",         # 1. L'entrée : on descend, presque rien
    "Dm C F Bb Gm Dm/A Eb A",           # 2. Le thème, à la flûte
    "Bb C Dm Dm/F Bb Gm Eb A",          # 3. Les cordes prennent le relais
    "Dm Dm Bb Bb Gm Gm Eb A",           # 4. La salle vide : gouttes et tambour
    "Dm C F Bb Gm Dm/A Eb A",           # 5. Le thème à la boîte à musique, la flûte répond
    "Bb F Gm Dm Bb Gm Asus A",          # 6. On s'éloigne, et tout recommence
)]
SUITE = [a for ligne in GRILLE for a in ligne]

# Mélodies : « note durée » en noires, « - » pour un silence ; chaque ligne vaut huit mesures.
THEME = "A4 2 D5 1 E5 1 | E5 1.5 D5 .5 C5 2 | A4 2 C5 1 F5 1 | D5 3 - 1 | Bb4 1.5 C5 .5 D5 2 | A4 2 F4 1 G4 1 | G4 1.5 Bb4 .5 Eb5 2 | D5 1 C#5 3"
CHANT = "D5 4 | E5 3 G5 1 | F5 2 A5 2 | A5 3 G5 1 | F5 3 D5 1 | D5 2 Bb4 2 | Bb4 2 G4 2 | A4 4"
REPONSE = "- 4 | - 2 G4 1 E4 1 | F4 4 | - 2 F4 1 Bb4 1 | G4 4 | - 2 D5 1 A4 1 | Bb4 4 | A4 2 E4 2"
ADIEU = "D5 2 F5 2 | C5 4 | Bb4 2 D5 2 | A4 4 | F4 2 D5 2 | Bb4 4 | A4 2 D5 2 | C#5 4"
ECHOS = "A5 1 - 3 | - 4 | F5 1 D5 1 - 2 | - 4 | - 1 Bb4 1 D5 2 | - 4 | %s | - 4"


def lire(ligne):
    """Rend (mesure, temps, note, durée) pour chaque note de la ligne."""
    for i, mesure in enumerate(ligne.split("|")):
        mots, temps = mesure.split(), 0
        for note, duree in zip(mots[::2], map(float, mots[1::2])):
            if note != "-":
                yield i, temps, hauteur(note), duree
            temps += duree
        assert temps == 4, f"mesure {i + 1} : {temps} temps"


def composer():
    fond, chant, coups = Piste(), Piste(), Piste()

    # Cordes et basse : volume et clarté suivent le récit.
    corps = [.62, .52, .62, .6, .55, .5]
    i = 0
    while i < MESURES:
        n = 1
        while i + n < MESURES and SUITE[i + n] == SUITE[i] and (i + n) % 8:
            n += 1
        basse, accord = ACCORDS[SUITE[i]]
        d, v = n * 4 * TEMPS, corps[i // 8]
        fond.pose(i, 0, cordes(hauteur(basse), d, 1.3), .15 * (.55 + v * .6))
        for note in accord.split()[1 if i // 8 in (0, 3) else 0:]:
            fond.pose(i, 0, cordes(hauteur(note), d, .8 + .7 * v), .2 * v, flou=.03)
        i += n

    # Chœur : dans les parties 3, 5 et 6, la note haute de l'accord et sa quinte.
    for i, nom in enumerate(SUITE):
        if i // 8 in (2, 4, 5):
            for note in ACCORDS[nom][1].split()[1:3]:
                fond.pose(i, 0, choeur(hauteur(note), 4 * TEMPS), .085 if i // 8 == 2 else .06, flou=.04)

    # Harpe : arpèges qui changent de dessin selon la partie.
    dessins = {0: (0, None, 2, None, 3, None, None, None), 1: (0, 2, 3, 2, 1, 3, 2, None), 2: (0, 1, 2, 3, 2, 3, 1, 2),
               3: (0, None, None, None, None, 2, None, None), 4: (0, 2, 3, 2, 1, 3, 2, None), 5: (0, None, 2, 3, None, 2, None, None)}
    for i, nom in enumerate(SUITE):
        accord = [hauteur(x) for x in ACCORDS[nom][1].split()]
        for k, degre in enumerate(dessins[i // 8]):
            if degre is not None:
                chant.pose(i, k / 2, harpe(accord[degre]), alea.uniform(.24, .31) * (1.15 if k == 0 else 1), .3 + .1 * degre)

    for m, t, note, d in lire(THEME):
        chant.pose(8 + m, t, flute(note, d * TEMPS * .96), .24, .42)
        chant.pose(32 + m, t, boite(note + 12), .2, .6)
    for m, t, note, d in lire(CHANT):
        for octave, v in ((0, .16), (-12, .08)):
            chant.pose(16 + m, t, cordes(note + octave, d * TEMPS, 1.7), v, flou=.02)
    for m, t, note, d in lire(REPONSE):
        chant.pose(32 + m, t, flute(note, d * TEMPS * .96), .17, .35)
    for m, t, note, d in lire(ADIEU):
        chant.pose(40 + m, t, flute(note, d * TEMPS * .96), .18, .42)
    for depart, reprise in ((0, "D5 1 E5 1 - 2"), (24, "G5 1 Eb5 1 - 2")):
        for m, t, note, d in lire(ECHOS % reprise):
            chant.pose(depart + m, t, boite(note), .2, .65)

    # Tambour : un cœur lent, plus présent au milieu du morceau.
    for i in range(MESURES):
        v = (.0, .28, .42, .5, .34, .25)[i // 8]
        if v:
            coups.pose(i, 0, tambour(), v)
            if i // 8 in (2, 3) or i % 2:
                coups.pose(i, .75 if i // 8 == 3 else 2.5, tambour(), v * .6)
    # Gouttes d'eau, toujours sur des notes de la gamme.
    for i in range(MESURES):
        if i // 8 in (0, 3, 5) and alea.random() < .75:
            coups.pose(i, alea.uniform(0, 4), goutte(freq(alea.choice([86, 89, 93, 98]))), .16, alea.uniform(.1, .9))

    # Le fond reste derrière la mélodie.
    s = .5 * fond.s + chant.s + 1.1 * coups.s + .5 * voute(.3 * fond.s + chant.s + .3 * coups.s) + .007 * vent()

    # Coupe l'infra-grave, puis arrondit doucement les pointes au lieu de les écrêter.
    f = np.fft.rfftfreq(N, 1 / SR)
    s = np.fft.irfft(np.fft.rfft(s) * (1 - np.exp(-(f / 38) ** 4)) / (1 + (f / 9000) ** 4), N)
    s *= 10 ** (-14.5 / 20) / np.sqrt((s ** 2).mean())
    s = .92 * np.tanh(s / .92)
    # La boucle se referme là où le son passe par zéro, juste avant la première note.
    fin = np.abs(s[:, -int(.4 * SR):-int(.03 * SR)]).max(0)
    calme = np.maximum(np.maximum(fin[:-2], fin[1:-1]), fin[2:]).argmin() + 1
    return np.roll(s, int(.4 * SR) - calme, axis=1)


def main():
    s = composer()
    with wave.open(sys.argv[1], "wb") as f:
        f.setnchannels(2)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes((s.T * 32767 + alea.uniform(-.5, .5, s.T.shape)).astype("<i2").tobytes())
    print(f"{N / SR:.1f} s")


if __name__ == "__main__":
    main()
