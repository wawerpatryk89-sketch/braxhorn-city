"""Powrót na tor i jazda pod prąd (właściciel 9.12.2026 11:28: "jak się wypadnie z toru, to potem chyba nie wiadomo, w którą
stronę jechać"; 12:15 "rób dalej, rób jak najlepiej").

Sprawdzane: pomiar okrążenia (BraxChampionsTorCzas) wie, czy kład jest na torze i w którą stronę jedzie; pod prąd przez 1,2 s
- czerwony napis "POD PRĄD! ZAWRÓĆ"; poza torem 2 s (do minuty) albo pod prąd 3 s - przycisk "WRÓĆ NA TOR" (pod ZSIĄDŹ, klawisz
T), który stawia kład na linii toru 5 m przed miejscem, gdzie był na nim ostatnio jadąc dobrze, przodem w stronę jazdy, w
miejscu (jak wracają rywale); okrążenie dalej liczy 90 % trasy po kolei. Nic nie było uruchamiane w Unity ani na telefonie."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RT = ROOT / "unity-city/Assets/Mistrzowie"
CZAS = (RT / "BraxChampionsTorCzas.cs").read_text(encoding="utf-8")
KLAD = (RT / "BraxChampionsKlad.cs").read_text(encoding="utf-8")


class PowrotNaTor(unittest.TestCase):
    def test_wie_gdzie_i_ktoredy(self):
        self.assertIn("public bool PodPrad => jedzie && przeciw > 1.2f;", CZAS)
        self.assertIn("public bool ProsiPowrotu => jedzie && ostatni >= 0 && ((poza > 2f && poza < 60f) || przeciw > 3f);", CZAS)
        self.assertIn("if (OdLinii(p, i, n) > polSzerokosci) { poza += dt;", CZAS)
        self.assertIn("bool wstecz = v > 1.5f && Vector3.Dot(ruch.normalized, t.normalized) < -.5f;", CZAS)
        self.assertIn("bool dalej = ostatni < 0 || (i - ostatni + n) % n <= 12;", CZAS)          # not a part reached across
        self.assertLess(CZAS.index("Kierunek(p, i, n);"), CZAS.index("bool przezMete"))
        self.assertIn("if (liczy && zaliczone >= n * .9f)", CZAS)                               # the lap check unchanged

    def test_wraca_przodem(self):
        self.assertIn("int n = punkty.Length, j = (ostatni - 1 + n) % n;", CZAS)              # 5 m before (a point every 5 m)
        self.assertIn("k.Ustaw(punkty[j] + Vector3.up * 1.5f, Quaternion.LookRotation(kier.normalized, Vector3.up), Vector3.zero);", CZAS)
        self.assertIn('Pokaz("Z POWROTEM NA TORZE · JEDŹ ZA STRZAŁKAMI", 2.5f);', CZAS)

    def test_ekran(self):
        self.assertIn("rWroc=new Rect(l+21*u,t+89*u,196*u,58*u);", KLAD)
        self.assertIn("if (rWroc.Contains(p) && tor && tor.ProsiPowrotu) { wroc = true; continue; }", KLAD)
        self.assertIn("if (Input.GetKeyDown(KeyCode.T) && tor && tor.ProsiPowrotu) wroc = true;", KLAD)
        self.assertIn("if (wroc) tor.WrocNaTor(this);", KLAD)
        self.assertIn('Etykieta(new Rect(cx-169*u,top+115*u,338*u,57*u),"POD PRĄD! ZAWRÓĆ",czerwony);', KLAD)
        self.assertIn('Etykieta(rWroc,"WRÓĆ NA TOR",zloto);', KLAD)


if __name__ == "__main__":
    unittest.main()
