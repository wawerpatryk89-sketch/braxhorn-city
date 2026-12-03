"""OBÓZ 1.12.2026 — Brax z Areny jako gracz, Nyxa do treningu / sparingu / turnieju, plan obozu 7 dni.

Testy statyczne (bez Unity): kopia kodu Areny 1:1, haki w BraxGymPlayer / BraxTouchControls, logika walki i planu,
dotyk w minigrach, dostawa paczki postaci i krok w workflow. Kompilacja Unity i telefon — osobno (build właściciela).
"""
import hashlib
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
CITY = ROOT / "unity-city"
OBOZ = CITY / "Assets/Oboz"
ARENA = OBOZ / "Arena"
EDITOR = CITY / "Assets/Editor/Oboz"


def load(p: Path) -> str:
    return p.read_text(encoding="utf-8")


class ArenaCopyIsVerbatim(unittest.TestCase):
    def test_hashes_match_source_manifest(self):
        doc = json.loads(load(ARENA / "ZRODLO-ARENA.json"))
        self.assertEqual(doc["commitEksportu"], "bb39e2e9f7d9410e5a9ce43e1b93ad2534586f65")
        self.assertGreaterEqual(len(doc["pliki"]), 33)
        for row in doc["pliki"]:
            with self.subTest(path=row["path"]):
                data = (ARENA / row["path"]).read_bytes()
                self.assertEqual(hashlib.sha256(data).hexdigest(), row["sha256"], "plik Areny zmieniony — miał być 1:1")

    def test_assemblies_and_package(self):
        domain = json.loads(load(ARENA / "Domain/Oboz.Arena.Domain.asmdef"))
        runtime = json.loads(load(ARENA / "Runtime/Oboz.Arena.Runtime.asmdef"))
        editor = json.loads(load(ARENA / "Editor/Oboz.Arena.Editor.asmdef"))
        self.assertTrue(domain["noEngineReferences"])
        self.assertIn("Oboz.Arena.Domain", runtime["references"])
        self.assertEqual(editor["includePlatforms"], ["Editor"])
        manifest = json.loads(load(CITY / "Packages/manifest.json"))
        self.assertEqual(manifest["dependencies"].get("com.unity.nuget.newtonsoft-json"), "3.2.1")

    def test_every_new_asset_has_meta(self):
        for p in list(ARENA.rglob("*")) + [OBOZ / n for n in ("BraxObozZawodnik.cs", "BraxObozWalka.cs", "BraxObozNyxa.cs",
                                                               "BraxObozPlan.cs", "BraxObozPlanHud.cs", "BraxObozPrzyciski.cs",
                                                               "BraxObozMiejsceWalki.cs", "BraxDotyk.cs")]:
            if p.name.endswith(".meta"):
                continue
            with self.subTest(path=str(p.relative_to(CITY))):
                self.assertTrue(p.with_name(p.name + ".meta").is_file())


class PlayerIsArenaBrax(unittest.TestCase):
    def test_gym_player_hooks_are_backward_compatible(self):
        g = load(CITY / "Assets/BraxGymPlayer.cs")
        self.assertIn("public interface IRuchy", g)
        self.assertIn("(!clips && ruchy==null)", g)
        self.assertIn("public static void ZglosCios(Vector3 skad,Vector3 kierunek,bool kop)=>OnCios?.Invoke(skad,kierunek,kop);", g)
        self.assertIn("ruchy.Ruch(!acting && dt>0f?przebyty/dt:0f,body.isGrounded,dt);", g)
        # Same legacy city path; only a loaded camp player can select a bag camera.
        self.assertIn("if(ruchy==null)UpdateCamera(Mathf.Min(Time.deltaTime,.1f));", g)
        self.assertIn("else if(!ruchy.Przejete)", g)
        self.assertIn("else UpdateCamera(dt);", g)
        self.assertIn("step+=ruchy.ZabierzPrzesuniecie()", g)
        # Teleporty, reset i start przy braku klipów (Brax z Areny) nie dotykają Animation.
        self.assertEqual(g.count('if(clips)clips.Play("Idle");'), 3)
        self.assertIn("if (clips)\n        {\n            clips.playAutomatically = false;", g)

    def test_fighter_uses_arena_rules_not_copies(self):
        z = load(OBOZ / "BraxObozZawodnik.cs")
        for token in ("CombatRules.ButtonMove(Konfiguracja", "CombatRules.ActionTempo(Konfiguracja.Character", "new ActionClock()",
                      "zegar.RemainingMs(Tempo) <= 100", "BraxGymPlayer.ZglosCios(", "ObozArenaWidok.RuchAutorski(",
                      "\"BACKFLIP\", \"BACK_ROLL\", \"QUICK_BACK\"", "Has(\"ENERGY_SPECIAL\")", "BraxObozPlan.Bieg("):
            self.assertIn(token, z)
        self.assertNotRegex(z, r"void Start\(string", "przeciążony Start myli Unity")

    def test_scene_cast(self):
        a = load(EDITOR / "BraxObozActors.cs")
        self.assertNotIn("\"monika\"", a)
        self.assertNotIn("\"vorn\"", a)
        self.assertIn("ObozArenaImport.Definicja(\"BRAX\")", a)
        self.assertIn("ObozArenaImport.Definicja(\"NYXA\")", a)
        self.assertIn("player.clips = null", a)
        self.assertIn("ramka.localRotation = Quaternion.Euler(0f, -90f, 0f)", a)
        self.assertIn("AddComponent<BraxObozPrzyciski>()", a)
        self.assertIn("AddComponent<BraxObozPlanHud>()", a)

    def test_importer_targets_and_texture_policy(self):
        imp = load(ARENA / "Editor/ObozArenaImport.cs")
        self.assertIn('"Assets/Source/Prywatne/Oboz/Arena/SourceData"', imp)
        self.assertIn('"Assets/PlayableGenerated/Oboz/Arena"', imp)
        self.assertNotIn("Resources/", imp.split("namespace", 1)[1].replace("NIE w Resources", ""))
        self.assertIn("maxTextureSize = 2048", imp)
        self.assertIn("TextureImporterFormat.ASTC_4x4", imp)
        self.assertIn("streamingMipmaps = true", imp)
        self.assertIn("isReadable = false", imp)


class FightWithNyxa(unittest.TestCase):
    def test_match_is_arena_match(self):
        w = load(OBOZ / "BraxObozWalka.cs")
        for token in ("new ArenaMatch(brax.Konfiguracja, nyxa.Konfiguracja", "mecz.UseCpu(1, poziom",
                      "mecz.Presentation(i)", "ApplyMovingGait(", "ApplyClinchContact(", "mecz.ConfigureTraining(Tryby[tryb], Drill)",
                      "kierunek.Press(d, Time.realtimeSinceStartupAsDouble * 1000.0, mecz.Player.Face)", "FightButton.Retreat",
                      "BraxObozPlan.Turniej(", "BraxObozPlan.Sparing()", "BraxObozPlan.Nyxa(", "BraxStatystyki.Sparing("):
            self.assertIn(token, w)
        modes = re.search(r"Tryby = \{([^}]*)\}", w).group(1)
        self.assertEqual(modes.count("TrainingBehavior."), 7)

    def test_buttons_mirror_arena(self):
        b = load(OBOZ / "BraxObozPrzyciski.cs")
        for label in ("\"P1\"", "\"P2\"", "\"K1\"", "\"K2\"", "\"COMBO\"", "\"ENERGIA\"", "\"UNIK\"", "\"GARDA\"", "\"DÓŁ\"", "\"BIEG\"", "\"CHWYT\""):
            self.assertIn(label, b)
        t = load(CITY / "Assets/Claude/BraxTouchControls.cs")
        self.assertIn("if (PunktZajety != null && PunktZajety(p)) continue;", t)
        self.assertIn("if (OnFoot && !WlasneCiosy)", t)
        self.assertIn("if (BezJoysticka) return;", t)

    def test_fight_places_and_tournament_arena(self):
        a = load(EDITOR / "BraxObozActors.cs")
        self.assertIn("\"ARENA 2 · HALA\"", a)
        self.assertIn("\"ARENA 3 · LEŚNA\"", a)
        self.assertIn("turniej.turniejowa = true", a)
        m = load(OBOZ / "BraxObozMiejsceWalki.cs")
        self.assertIn("BraxInterakcje.Dodaj(this)", m)


class CampPlan(unittest.TestCase):
    def test_seven_days_and_tournament(self):
        p = load(OBOZ / "BraxObozPlan.cs")
        self.assertIn("DniObozu = 7, DzienTurnieju = 7", p)
        self.assertIn("public static bool DzienSparingu => !DzienTurniejowy && D.dzien % 2 == 0;", p)
        self.assertIn("ZdrowieNaTurniej => Mathf.Round(60f + 40f * Forma)", p)
        for t in ("MetryBiegu = 400f", "WorekTrafien = 30", "NyxaTrafien = 15", "Stanowisk = 2"):
            self.assertIn(t, p)

    def test_plan_is_fed_by_real_actions(self):
        self.assertIn("BraxObozPlan.Sen()", load(OBOZ / "BraxObozSen.cs"))
        self.assertIn("BraxObozPlan.Stanowisko(wynik)", load(OBOZ / "BraxObozTrainingStation.cs"))
        self.assertIn("BraxObozPlan.Worek(kop, zawodnik && zawodnik.Akcja == \"COMBO\")", load(OBOZ / "BraxObozPlanHud.cs"))
        self.assertIn("BraxSport.UpewnijHud()", load(OBOZ / "BraxObozPlanHud.cs"))


class TouchWorksOnPhone(unittest.TestCase):
    def test_one_tap_one_click_in_camp_ui(self):
        # 01.12: filmy z APK 5e822b1 — samo GUI.Button reaguje na palec; druga ścieżka z Input.GetTouch dawała
        # podwójne naciśnięcie. Wszystkie przyciski obozu idą przez BraxDotyk.Klik = jedno GUI.Button.
        for name in ("BraxMinigra.cs", "BraxStatystykiHud.cs", "BraxObozWalka.cs", "BraxObozPlanHud.cs"):
            src = load(OBOZ / name)
            with self.subTest(name=name):
                self.assertNotIn("GUI.Button(", src)
                self.assertIn("BraxDotyk.Klik(", src)
        d = load(OBOZ / "BraxDotyk.cs")
        self.assertIn("public static bool Klik(Rect r) => GUI.Button(r, GUIContent.none, GUIStyle.none);", d)
        self.assertNotIn("Input.GetTouch", d)


class DeliveryAndBuild(unittest.TestCase):
    def test_fighter_package_script(self):
        s = load(ROOT / "unity-tools/oboz/arena_fighters.py")
        self.assertIn('FIGHTERS = {"BRAX": 194, "NYXA": 171}', s)
        self.assertIn("TARBALL_SHA256 = \"dbd956f4e4de9d5b50980c2e0988f80e0fe8157da2f041f000ae1608f61b629c\"", s)
        self.assertEqual(len(re.findall(r'"(BRAX|NYXA)/[^"]+": "[0-9a-f]{64}"', s)), 16)
        self.assertIn('RELEASE_TAG = "oboz-review-latest"', s)
        self.assertNotIn("--clobber", s)

    def test_workflow_restores_fighters_without_starting_builds(self):
        w = load(ROOT / ".github/workflows/oboz-unity-build.yml")
        self.assertIn("actions: read", w)
        self.assertEqual(w.count("python3 unity-tools/oboz/arena_fighters.py restore"), 2)
        self.assertIn("python3 unity-tools/oboz/arena_fighters.py preflight", w)
        self.assertIn("branches: [gpt/oboz, run/oboz-apk-20261105-0650]", w)

    def test_prepared_scene_reuse_requires_same_inputs(self):
        b = load(EDITOR / "BraxObozBuild.cs")
        self.assertIn("File.Exists(StartScene) && File.Exists(BraxObozActors.ScenePath) && TryReuse();", b)
        self.assertIn("options = BuildOptions.None", b)


if __name__ == "__main__":
    unittest.main()
