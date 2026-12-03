"""OBÓZ — naprawy po filmie właściciela IMG_3339 (2.12.2026, 21:37: „widzisz, jak jest kamera ustawiona, widzisz, jak on
chodzi … to jest gra 3D, to nie jest gra 2D”; „Gdzie jest Nyxa?”; „spoczynek … on się po ziemi przesuwał cały”). Testy statyczne
i liczbowe — pilnują, żeby przyczyny z filmu nie wróciły:
 1. Brax sunął sztywno po ziemi, zanim telefon wczytał jego dane Areny (~8 s) — teraz niegotowy = bez ruchu, zasłona wczytywania.
 2. Kamera stała z boku (bieg bokiem przez ekran) — w obozie kamera zawsze wraca za plecy, oparty kciuk jej nie blokuje.
 3. Nyxa stała ~100 m dalej, a polecenie trenera przyszło, zanim się wczytała — teraz zbiórka przy trenerze i czekanie na gotowość.
 4. Fałszywy alarm „POPRZEDNI START SIĘ NIE UDAŁ” i podpowiedź nachodząca na pigułkę planu.
"""
import json
import gzip
import math
import unittest
from pathlib import Path

R = Path(__file__).resolve().parents[3]
U = R / "unity-city/Assets"


def czytaj(p):
    return (U / p).read_text("utf-8")


class RuchKamera(unittest.TestCase):
    def setUp(self):
        self.z = czytaj("Oboz/BraxObozZawodnik.cs")
        self.g = czytaj("BraxGymPlayer.cs")
        self.p = czytaj("Oboz/BraxObozPrzyciski.cs")
        self.t = czytaj("Oboz/BraxObozTrener.cs")
        self.n = czytaj("Oboz/BraxObozNyxa.cs")
        self.d = czytaj("Claude/BraxTouchControls.cs")
        self.l = czytaj("Claude/BraxStartLog.cs")

    def test_brax_bez_ruchu_przed_wczytaniem(self):
        self.assertIn("public bool Zajete => !Gotowy || zablokowany || Garda || BezPrzesuniecia;", self.z)
        # BraxGymPlayer: zajęty = prędkość docelowa 0 i bez obrotu (ta sama ścieżka co cios)
        self.assertIn("bool acting=ruchy!=null?ruchy.Zajete:Time.time<actionEnd;", self.g)
        self.assertIn("float target=jumping?speed:!acting?naJoy:0;", self.g)
        self.assertIn("if(direction.sqrMagnitude>.01f && (!acting||jumping))transform.rotation", self.g)

    def test_zaslona_wczytywania(self):
        self.assertIn("if (!zawodnik.Gotowy) return true;", self.p)
        self.assertIn("if (Zaslona) { RysujZaslone(); return; }", self.p)
        self.assertRegex(self.p, r"if \(Zaslona\) return true;\s*if \(BraxMinigra\.TarczeTrwaja\) return BraxMinigra\.DotykTarcz\(p\);\s*if \(BraxMinigra\.Trwa\) return true;")
        self.assertIn('"WCZYTUJĘ ZAWODNIKÓW"', self.p)
        self.assertIn('"BŁĄD DANYCH BRAXA"', self.p)                                  # błąd danych widać, gra się nie wiesza po cichu
        self.assertIn("GUI.depth = -5;", self.p)                                    # nad HUD, pod menu pauzy (−10)
        self.assertIn("BraxTouchControls.WlasneCiosy = true;", self.p)              # nigdy stare przyciski miasta w obozie

    def test_kamera_za_plecami_w_obozie(self):
        self.assertIn("private bool AutoKamera=>AutoCamera||ruchy!=null;", self.g)
        self.assertIn("if(AutoKamera&&joy)", self.g)
        self.assertIn("if(!AutoKamera||reviewEnabled||paused||seat)return;", self.g)
        self.assertNotIn("if(AutoCamera&&joy)", self.g)
        # miasto i osiedle (ruchy == null) — każdy dotyk po prawej to rozglądanie, jak dotąd
        self.assertIn("if(ruchy==null){yaw+=dYaw;pitch=Mathf.Clamp(pitch+dPitch,-32f,70f);lastLook=Time.unscaledTime;return;}", self.g)
        self.assertIn("if(lookAcc>=RozgladanieMin && Mathf.Abs(dYaw)+Mathf.Abs(dPitch)>.1f)", self.g)
        self.assertIn("{lastLook=now;yaw+=dYaw;pitch=", self.g)

    def test_oparty_kciuk_nie_blokuje_kamery(self):
        """Symulacja LookDelta w obozie: drgania 1 px (0,1°) przez 5 s nie liczą się jako rozglądanie, przeciągnięcie tak."""
        prog = float(self.g.split("RozgladanieMin=")[1].split("f")[0])
        k = .121 * 1080 / 1220                                                     # °/px przy czułości 1, moto g86 (1220 px)

        def rozgladanie(delty, dt=1 / 60):
            acc, t, ost, last = 0.0, 0.0, 0.0, None
            for d in delty:
                t += dt
                acc = acc * math.exp(-(t - ost) / .3) + abs(d); ost = t
                if acc >= prog and abs(d) > .1:
                    last = t
            return last

        self.assertIsNone(rozgladanie([0.0] * 300))                                # kciuk stoi
        self.assertIsNone(rozgladanie([k * (1 if i % 7 == 0 else 0) for i in range(300)]))   # drgania 1 px co kilka klatek
        self.assertIsNotNone(rozgladanie([k * 6] * 20))                           # prawdziwe przeciągnięcie 6 px/klatkę

    def test_powrot_za_plecy_szybki(self):
        """KrokZaPlecy (tau 0,32 s, maks. 220°/s): kamera z boku (90°) jest za plecami (< 5°) w niecałą sekundę biegu."""
        tau = .32; martwa = 4.0; maks = 220.0
        yaw, cel, dt, t = 90.0, 0.0, 1 / 60, 0.0
        while abs(yaw - cel) >= martwa + .5 and t < 5:
            d = cel - yaw
            krok = d * (1 - math.exp(-dt / tau)); m = maks * dt
            yaw += max(-m, min(m, krok)); t += dt
        self.assertLess(t, 1.2)
        self.assertIn("public const float ZaPlecamiTau=.32f,ZaPlecamiMartwa=4f,ZaPlecamiMaks=220f;", self.g)

    def test_zbiorka_nyxa_przy_trenerze(self):
        self.assertIn("Zbiorka();", self.t)
        self.assertIn("nyxa.Postaw(p, gracz.transform.position)", self.t)
        self.assertIn("public bool Postaw(Vector3 miejsce, Vector3 patrz)", self.n)
        self.assertIn("if (!gracz || !gracz.ready || BraxEkranStartowy.Czeka || !ZawodnicyGotowi()) return;", self.t)
        self.assertIn("if (nyxa && !nyxa.Gotowa && Time.timeSinceLevelLoad < BraxObozPrzyciski.NyxaMaksCzekania) return false;", self.t)
        # po zasłonie: Brax przodem do trenera i Nyxy, kamera za plecami (TravelTo z kątem kamery)
        self.assertIn("gracz.TravelTo(gracz.transform.position, Mathf.Atan2(-doTrenera.x, -doTrenera.z) * Mathf.Rad2Deg);", self.t)
        self.assertIn("public void TravelTo(Vector3 position,float cameraYaw){yaw=cameraYaw;pitch=19f;transform.rotation=Quaternion.Euler(0,cameraYaw+180f,0);", self.g)

    def test_katy_travelto_kamera_za_plecami(self):
        """TravelTo(p, yaw): kamera na kierunku (sin yaw, cos yaw) od Braxa, Brax patrzy na yaw+180 — przodem do trenera."""
        for dx, dz in ((4, 3), (-2, 5), (0, -6), (5, -1)):
            yaw = math.degrees(math.atan2(-dx, -dz))
            przod = (math.sin(math.radians(yaw + 180)), math.cos(math.radians(yaw + 180)))
            kam = (math.sin(math.radians(yaw)), math.cos(math.radians(yaw)))
            n = math.hypot(dx, dz)
            self.assertAlmostEqual(przod[0], dx / n, 5); self.assertAlmostEqual(przod[1], dz / n, 5)
            self.assertAlmostEqual(kam[0], -dx / n, 5); self.assertAlmostEqual(kam[1], -dz / n, 5)

    def test_bieg_nyxy_bez_slizgania(self):
        self.assertIn("public const float BiegMs = 4.0f, ChodMs = 1.35f;", self.n)
        self.assertIn('ObozArenaWidok.PredkoscNaturalna(Konfiguracja["ENTRY_RUN"], 4.6f)', self.n)
        self.assertIn("vm / naturalnyBieg", self.n)
        self.assertIn('Konfiguracja.Has("ADVENTURE_WALK") ? "ADVENTURE_WALK"', self.n)
        self.assertIn("double t = tempo > 0f ? tempo : CombatRules.ActionSpeed;", self.n)
        # tempo w granicach (bez obcięcia, które dałoby ślizganie), liczone z prawdziwych próbek klipów, jeśli są na dysku
        zrodlo = Path("/home/claude/in/arena_v271/src/SourceData/NYXA/config.bytes")
        if not zrodlo.is_file():
            self.skipTest("brak eksportu Areny na dysku (CI) — tylko test tekstu")
        raw = zrodlo.read_bytes()
        try:
            cfg = json.loads(gzip.decompress(raw))
        except OSError:
            cfg = json.loads(raw)
        def nat(a):
            s = cfg[a]["prefightRootSamples"]; return s[-1][1] / s[-1][0]
        self.assertTrue(.5 <= 4.0 / nat("ENTRY_RUN") <= 1.6)
        self.assertTrue(.5 <= 1.35 / nat("ADVENTURE_WALK") <= 1.6)

    def test_napisy_bez_nakladania(self):
        self.assertIn("bool udany = all.Length > 0 && (", self.l)
        self.assertIn('bool oboz = Application.identifier == "com.braxhorn.oboz";', self.l)
        b = czytaj("Editor/Oboz/BraxObozBuild.cs")
        self.assertIn('const string Package = "com.braxhorn.oboz";', b)        # ta sama nazwa pakietu co w APK obozu
        self.assertIn("bool dol = WlasneCiosy;", self.d)
        self.assertIn("float y = dol ? ukSafe.yMax - m * .5f - s * .046f : ukSafe.y + m * .5f", self.d)


if __name__ == "__main__":
    unittest.main()
