"""Sprawdzenia dźwięków E1. Bez uruchamiania Unity i bez wymagania prywatnych paczek."""
import re
import unittest
from pathlib import Path

ASSETS = Path(__file__).resolve().parents[2] / "unity-city/Assets"
RUNTIME = ASSETS / "Mistrzowie"


def src(name):
    return (RUNTIME / (name + ".cs")).read_text(encoding="utf-8")


K = src("BraxChampionsKregle")
B = src("BraxChampionsBilard")
A = src("BraxDzwiekiE1")


class DzwiekiE1(unittest.TestCase):
    def test_kregle_kontakty_na_wybranym_torze(self):
        c = src("BraxKontaktKregli")
        self.assertNotIn("BraxDzwiekKul", K)
        for token in ("Nasluch(kula, -1)", "Nasluch(rb[k], k)", "drugi.gra != this",
                      "drugi.numer <= k", "drugi.numer / Pinow != tor", "Efekt.KulaKregiel",
                      "Efekt.Kregle", "Efekt.Upadek", "Efekt.Maszyna"):
            self.assertIn(token, K)
        self.assertIn("gra.KontaktKregli(numer, c)", c)
        self.assertIn("OnCollisionStay(Collision c)", c)
        self.assertIn("gra.DotykToru(c)", c)
        self.assertIn("Time.fixedTime <= kontaktDo", K)
        self.assertIn("c.GetContact(0).normal.y < .7f", K)
        self.assertIn("Toczenie(this, Efekt.Tor, Predkosc(kula).magnitude)", K)
        self.assertIn("Toczenie(this, Efekt.Rynna, rynnaV)", K)
        self.assertIn("trafienie && zbite > 0 && po == 0", K)
        self.assertIn("pelny ? Efekt.Strike : Efekt.Spare", K)

    def test_bilard_wlasciwa_para_i_prawdziwa_luza(self):
        self.assertIn("stol.Kontakt(k, c)", src("BraxChampionsBilardBila"))
        hit = B.split("public void Kontakt(int k, Collision c)")[1].split("void Update()")[0]
        self.assertIn("!ruch || stol < 0 || k / Bil != stol", hit)
        self.assertIn("k < inny) Dzwiek(Efekt.Bile, BraxDzwiekiE1.Sila(c))", hit)
        self.assertLess(hit.index("bandySet.Contains(c.collider)"), hit.index("Efekt.Banda"))
        pocket = B.split("void Wpadla(int k, int i)")[1].split("void ZaStol")[0]
        self.assertEqual(B.count("Efekt.Luza"), 1)
        self.assertLess(pocket.index("Efekt.Luza"), pocket.index("Predkosc(b, Vector3.zero)"))
        for token in ("Efekt.Kij", "Efekt.Sukno, naSuknie", "Efekt.Wygrana", "Efekt.Faul"):
            self.assertIn(token, B)

    def test_tylko_dotkniete_urzadzenia_e1(self):
        level = (ASSETS / "Editor/Mistrzowie/BraxChampionsE1.cs").read_text(encoding="utf-8")
        c = src("BraxKontaktStrefyE1")
        e = src("BraxChampionsE1Ekrany")
        self.assertIn("OnControllerColliderHit(ControllerColliderHit hit)", c)
        self.assertIn("p.parent != strefa.transform.parent", c)
        self.assertIn("hit.collider == ostatni", c)
        self.assertIn("teraz < nastepny", c)
        self.assertIn("g.body.gameObject.AddComponent<BraxKontaktStrefyE1>()", e)
        self.assertIn("Destroy(kontakt)", e)
        for name in ("automat", "cymbergaj", "VR podest", "VR barierka", "automat z pluszakami"):
            self.assertIn('"' + name + '"', level)
            self.assertIn('case "' + name + '"', c)

    def test_telefon_i_cisza_po_wstaniu(self):
        self.assertIn("AudioListener.pause || AudioListener.volume <= 0f", A)
        self.assertNotRegex(A, r"AudioListener\.(pause|volume)\s*=[^=]|ignoreListener|PlayClipAtPoint")
        self.assertIn("s.spatialBlend = 0f", A)
        self.assertIn("Glosy = 4", A)
        self.assertIn("Time.time < od[i]", A)
        self.assertIn("Vector3.Dot(c.relativeVelocity, c.GetContact(0).normal)", A)
        self.assertIn("Object.Destroy(klipy[i])", A)
        self.assertIn("Object.Destroy(glosy[i])", A)
        self.assertIn("Object.Destroy(toczenie)", A)
        for code in (K, B):
            self.assertIn("Slucham => isActiveAndEnabled && BraxChampionsStanowisko.Gra(this,", code)
            self.assertRegex(code, r"void Wstal\(int \w+\)\s*\{\s*dzwieki.Stop\(\)")
            self.assertIn("void OnDisable() { dzwieki.Zwolnij()", code)
            self.assertIn("OnApplicationPause(bool pauza)", code)

    def test_kazdy_efekt_ma_synteze_i_skrypty_maja_meta(self):
        d = re.search(r"enum D\s*\{([^}]+)\}", A).group(1)
        for effect in (token.strip() for token in d.split(",")):
            if effect in ("Tor", "Rynna", "Sukno"):
                self.assertIn("d == D." + effect, A)
            else:
                self.assertIn("case D." + effect + ":", A)
        ids = set()
        for name in ("BraxDzwiekiE1", "BraxKontaktKregli", "BraxKontaktStrefyE1"):
            self.assertIn("class " + name, src(name))
            meta = (RUNTIME / (name + ".cs.meta")).read_text(encoding="utf-8")
            ids.add(re.search(r"guid: ([0-9a-f]{32})", meta).group(1))
        self.assertEqual(len(ids), 3)
