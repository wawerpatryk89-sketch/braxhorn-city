"""MIASTO R1 — upływ czasu na elewacji: mapa zabrudzeń jednej fasady (mnożnik barwy na UV2), 9.12.2026.

Właściciel 8.12 22:13: „tak samo ma być widać upływ czasu w grze”; 9.12: „U ciebie wszystko… sztuczne jak zabawka”. Skan tynku
daje fakturę, ale nie wie, gdzie na ścianie spływa woda. Tu zabrudzenia leżą tam, gdzie powstają na prawdziwej kamienicy:
  • cokół — strefa rozbryzgu przy chodniku (do ok. 0,6 m, ciemniejsza u dołu);
  • zacieki pod parapetami i pod końcami gzymsów nadokiennych — pionowe smugi szerokości okna, zanikające w dół 1–2 m;
  • pas pod gzymsem koronującym i pod gzymsami pośrednimi (cień deszczowy — kurz i sadza);
  • kilka zacieków od okapu (nieszczelna rynna) i duże, miękkie plamy (nierówne wietrzenie farby).
Mapa: RGB, 1,0 = bez zmian, ciemniej = brud w ciepłej szarości (0,36 / 0,34 / 0,31 przy pełnym zabrudzeniu). Ułożenie na UV2:
u ∈ [0,02; 0,98] wzdłuż lica, v ∈ [0,02; 0,98] od chodnika do wysokości H; brzeg 0,02 = biały (elementy bez UV2 — gzymsy,
pilastry — próbkują (0, 0) i nie ciemnieją). Deterministycznie (stałe ziarno), bez rysowania ręką.
"""
import math

import numpy as np

KOLOR = np.array([.36, .34, .31])
MARG = .02


def uv(u, v, L, H):
    return (MARG + (1 - 2 * MARG) * u / L, MARG + (1 - 2 * MARG) * v / H)


def _szum1(n, okres, rng):
    """Gładki szum 1-D (suma sinusów o stałych fazach) długości n próbek, okres w próbkach."""
    x = np.arange(n, dtype=float); s = np.zeros(n)
    for k, a in ((1, 1.0), (2.3, .5), (5.1, .25)):
        s += a * np.sin(2 * math.pi * x * k / okres + rng.uniform(0, 2 * math.pi))
    return (s - s.min()) / max(1e-9, s.max() - s.min())


class Brud:
    def __init__(self, L, H, px=1024, ziarno=76):
        self.L, self.H, self.px = L, H, px
        self.rng = np.random.default_rng(ziarno)
        self.a = np.zeros((px, px))                                   # udział brudu 0..1 (rząd 0 = góra obrazu)

    def _ij(self, u, v):
        x, y = uv(u, v, self.L, self.H)
        return int(round(x * (self.px - 1))), int(round((1 - y) * (self.px - 1)))

    def _maska(self, u0, u1, v0, v1):
        i0, j1 = self._ij(u0, v0); i1, j0 = self._ij(u1, v1)
        i0, i1 = sorted((max(0, i0), min(self.px - 1, i1))); j0, j1 = sorted((max(0, j0), min(self.px - 1, j1)))
        return slice(j0, j1 + 1), slice(i0, i1 + 1)

    def dodaj(self, sl, war):
        self.a[sl] = 1 - (1 - self.a[sl]) * (1 - np.clip(war, 0, 1))

    def cokol(self, h=.6, sila=.28):
        sl = self._maska(0, self.L, 0, h * 2)
        n = self.a[sl].shape
        vv = np.linspace(h * 2, 0, n[0])[:, None]
        szum = _szum1(n[1], 37, self.rng)[None, :]
        self.dodaj(sl, sila * np.exp(-vv / (h * .55)) * (.7 + .6 * szum))

    def _kolumny(self, n, sigma):
        """Losowe natężenie smug w kolumnach (wygładzone o sigma pikseli) — każda smuga inna, bez rytmu."""
        x = self.rng.uniform(0, 1, n + 8)
        k = np.exp(-.5 * (np.arange(-6, 7) / max(.5, sigma)) ** 2); k /= k.sum()
        y = np.convolve(x, k, mode="same")[4:4 + n]
        return (y - y.min()) / max(1e-9, y.max() - y.min())

    def zaciek(self, u0, u1, v, dl=1.4, sila=.22, okres=.11):
        """Smugi spod krawędzi (u0..u1) na wysokości v w dół; każda kolumna ma swoją długość (0,4–1,0 dl) i natężenie,
        koniec smugi zanika do zera (bez ostrej krawędzi)."""
        sl = self._maska(u0 - .06, u1 + .06, max(0, v - 2 * dl), v)
        n = self.a[sl].shape
        if n[0] < 2 or n[1] < 2: return
        px_m = self.px / self.L
        kol = self._kolumny(n[1], okres * px_m * .25) ** 1.8
        uu = np.linspace(-1, 1, n[1]); brzeg = np.clip((1 - np.abs(uu)) * 5, 0, 1)
        dl_k = dl * (.4 + .6 * self._kolumny(n[1], .2 * px_m))
        vv = np.linspace(0, min(2 * dl, v), n[0])[:, None]                                     # odległość pod krawędzią
        t = vv / dl_k[None, :]
        self.dodaj(sl, sila * (.25 + .75 * kol)[None, :] * brzeg[None, :] * np.exp(-t * 1.1) * np.clip(1 - t / 2, 0, 1) ** 1.5)

    def pas_pod(self, u0, u1, v, h=.45, sila=.1):
        sl = self._maska(u0, u1, max(0, v - h), v)
        n = self.a[sl].shape
        if n[0] < 2: return
        vv = np.linspace(0, h, n[0])[:, None]
        self.dodaj(sl, sila * np.exp(-vv / (h * .5)) * (.75 + .5 * _szum1(n[1], 29, self.rng))[None, :])

    def plamy(self, sila=.07, skala=2.5):
        """Duże miękkie plamy: losowe pole na siatce co ok. skala/2 m, wygładzone (dwusześcienne powiększenie) — bez kierunku."""
        from PIL import Image
        nx = max(2, int(self.L / skala * 2)); ny = max(2, int(self.H / skala * 2))
        g = self.rng.uniform(0, 1, (ny, nx))
        im = Image.fromarray((g * 255).astype(np.uint8)).resize((self.px, self.px), Image.BICUBIC)
        s = np.asarray(im, float) / 255
        s = (s - s.min()) / max(1e-9, s.max() - s.min())
        self.dodaj((slice(None), slice(None)), sila * s ** 1.5)

    def obraz(self):
        m = 1 - self.a[..., None] * (1 - KOLOR[None, None, :])
        b = max(1, int(MARG * self.px))
        m[:b] = 1; m[-b:] = 1; m[:, :b] = 1; m[:, -b:] = 1                  # brzeg neutralny
        return np.clip(m, 0, 1)

    def zapisz(self, sciezka):
        from PIL import Image
        Image.fromarray((self.obraz() ** (1 / 2.2) * 255 + .5).astype(np.uint8)).save(sciezka, optimize=True)
