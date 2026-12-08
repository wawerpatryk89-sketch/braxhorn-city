"""Właściciel 8.12.2026 21:40: "na stajni są blade te drzewa. Nie masz to poprawić, kurwa. Nie mają być blade te drzewa. Mają
wyglądać normalnie". Karty lasu (BraxChampionsLasKladow) mają ciemne igły (atlas: średnio sRGB 53,57,34), ale shader miasta
(CityStaticPBR) dokładał szerokie ODBICIE NIEBA i połysk słońca na normalnych skierowanych w górę - szaro-niebieska poświata,
nasycenie 0.12. Tu ten sam wzór shadera policzony w Pythonie: stare ustawienia vs nowe (bez odbicia, w pełni matowe, lekko
zieleńsze) - drzewo zielone, nie blade; i oba lasy (przy stajni i przy dworcu) na jednym materiale."""
import re
import unittest
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
LK = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsLasKladow.cs").read_text(encoding="utf-8")
SH = (ROOT / "unity-city/Assets/CityRebuild/Shaders/CityStaticPBR.shader").read_text(encoding="utf-8")


def lin(c):
    c = np.array(c, float) / 255
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def srgb(c):
    c = np.clip(c, 0, 1)
    return 255 * np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)


SUN = np.array([-.45, .78, -.42]); SUN /= np.linalg.norm(SUN)


def piksel(n, view, alb, refl, rough):
    """CityStaticPBR's fragment (no AO map, no lamps): the sun's GGX + Lambert, the sky/ground ambient, the broad reflection"""
    sky, gnd, sunc = lin(np.array([.60, .68, .78]) * 255), lin(np.array([.42, .40, .36]) * 255), lin(np.array([1, .98, .94]) * 255)
    n = n / np.linalg.norm(n); v = view / np.linalg.norm(view)
    h = v + SUN; h /= np.linalg.norm(h)
    nl, nv, nh, vh = max(0, n @ SUN), max(n @ v, .001), max(0, n @ h), max(0, v @ h)
    fr = .04 + .96 * (1 - vh) ** 5
    a2 = (rough * rough) ** 2; den = nh * nh * (a2 - 1) + 1; D = a2 / (np.pi * den * den); k = (rough + 1) ** 2 / 8
    G = (nv / (nv * (1 - k) + k)) * (nl / (nl * (1 - k) + k))
    col = ((1 - fr) * alb / np.pi + fr * D * G / max(4 * nv * nl, .001)) * sunc * 2.4 * nl + alb * (gnd + (sky - gnd) * (n[1] * .5 + .5)) * .65
    r = 2 * (n @ v) * n - v
    col = col + (gnd + (sky - gnd) * (r[1] * .5 + .5)) * (.04 + .96 * (1 - nv) ** 5) * (1 - .65 * rough) * refl
    return srgb(col)


def drzewo(refl, rough, barwa):
    alb = lin([53, 57, 34]) * lin(np.array(barwa) * 255)
    os_ = np.array([1., 0, 0]); up = np.array([0, 1., 0])
    out = [piksel(nn, v, alb, refl, rough) for nn in (up - .45 * os_, up + .45 * os_)
           for v in (np.array([-.6, .1, -.79]), np.array([.6, .1, .79]), np.array([0, .15, 1]))]
    m = np.mean(out, 0)
    return m, (m.max() - m.min()) / m.max()


class Kolor(unittest.TestCase):
    def test_wzor_shadera_ten_sam(self):
        for t in ("half3 ambient = lerp(ground,sky,n.y*.5+.5) * _AmbientIntensity;",
                  "colour += environment*viewFresnel*(1-.65*roughness)*_ReflectionStrength*ambientAO;",
                  "half roughness = clamp(arm.g * _Roughness, .085, 1);"):
            self.assertIn(t, SH)

    def test_nie_blade(self):
        stare, s_sat = drzewo(.4, .88, (1, 1, 1))
        nowe, n_sat = drzewo(0, 1, (.94, 1, .86))
        self.assertLess(s_sat, .14)                                  # what the owner saw: grey-green
        self.assertGreater(n_sat, .27)                               # green
        self.assertGreater(nowe[1], nowe[0]); self.assertGreater(nowe[1], nowe[2] + 12)
        self.assertLess(nowe.mean(), stare.mean())                   # no glaze over the crowns
        self.assertGreater(nowe.mean(), 40)                          # not black either

    def test_ustawienia_materialu(self):
        self.assertIn("public const float LasOdbicie = 0f, LasSzorstkosc = 1f;", LK)
        self.assertIn("public static readonly Color LasBarwa = new Color(.94f, 1f, .86f);", LK)
        self.assertIn('m.SetFloat("_ReflectionStrength", LasOdbicie);', LK)
        self.assertIn('m.mainTexture = tex; m.SetColor("_Color", LasBarwa);', LK)
        self.assertIn('m.SetFloat("_Roughness", LasSzorstkosc);', LK)
        # one material for both forests (a second Material() would delete the asset the first uses)
        self.assertIn("public static Material Wspolny() => wspolny ? wspolny : (wspolny = Material());", LK)
        self.assertIn("var mat = Wspolny(); if (!mat) return;", LK)


if __name__ == "__main__":
    unittest.main()
