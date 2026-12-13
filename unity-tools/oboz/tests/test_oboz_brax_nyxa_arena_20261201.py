"""OBÓZ 1.12.2026 — Brax z Areny jako gracz, Nyxa do treningu / sparingu / turnieju, plan obozu 7 dni.

Testy statyczne (bez Unity): zgodność zasobów i oddzielenie walki od Areny, haki w BraxGymPlayer / BraxTouchControls, logika walki i planu,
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
        self.assertEqual([x["path"] for x in doc["pliki"]], ["Shaders/SourcePBR.shader"])
        for row in doc["pliki"]:
            with self.subTest(path=row["path"]):
                data = (ARENA / row["path"]).read_bytes()
                self.assertEqual(hashlib.sha256(data).hexdigest(), row["sha256"], "plik Areny zmieniony — miał być 1:1")

    def test_no_arena_combat_assembly(self):
        self.assertFalse((ARENA / "Domain").exists())
        runtime = json.loads(load(ARENA / "Runtime/Oboz.Arena.Runtime.asmdef"))
        editor = json.loads(load(ARENA / "Editor/Oboz.Arena.Editor.asmdef"))
        self.assertNotIn("Oboz.Arena.Domain",runtime["references"])
        self.assertNotIn("Oboz.Arena.Domain",editor["references"])
        self.assertEqual(editor["includePlatforms"], ["Editor"])
        marker=load(ARENA / "Runtime/FighterPosePlayer.cs")
        self.assertIn("public sealed class FighterPosePlayer : MonoBehaviour { }",marker)
        for token in ("PlayableGraph", "void Initialize(", "void Sample("):
            self.assertNotIn(token,marker)
        definition=load(ARENA / "Runtime/FighterDefinition.cs")
        self.assertNotIn("TextAsset configuration",definition)
        self.assertNotIn("TextAsset gaitLayers",definition)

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
        self.assertIn("else if(!ruchy.Przejete && !BraxObozBieznia.Trwa && !BraxObozCwiczenie.Trwa)", g)
        self.assertIn("else UpdateCamera(dt);", g)
        self.assertNotIn("ZabierzPrzesuniecie", g)
        self.assertIn("cameraTarget.x=want.x;cameraTarget.z=want.z;", g)
        # Teleporty, reset i start przy braku klipów (Brax z Areny) nie dotykają Animation.
        self.assertEqual(g.count('if(clips)clips.Play("Idle");'), 3)
        self.assertIn("if (clips)\n        {\n            clips.playAutomatically = false;", g)

    def test_fighter_uses_camp_rules_and_raw_assets(self):
        z=load(OBOZ / "BraxObozZawodnik.cs")
        for token in ("CampStrike", "campActionTime", "BraxGymPlayer.ZglosCios(", "ZmierzCios(", "BraxObozPlan.Bieg(", "clip.SampleAnimation"):
            self.assertIn(token,z)
        for token in ("CombatRules", "new ActionClock()", "ObozArenaWidok.", "CombatConfiguration", "poza.Initialize("):
            self.assertNotIn(token,z)

    def test_scene_cast(self):
        a = load(EDITOR / "BraxObozActors.cs")
        self.assertNotIn("\"monika\"", a)
        self.assertNotIn("\"vorn\"", a)
        self.assertIn("ObozArenaImport.Definicja(\"BRAX\")", a)
        self.assertIn("ObozArenaImport.Definicja(\"NYXA\")", a)
        self.assertIn("player.clips = null", a)
        self.assertIn("ramka.localRotation = Quaternion.identity", a)
        self.assertNotIn("ramka.localRotation = Quaternion.Euler(0f, -90f, 0f)", a)
        for actor in ("BraxObozZawodnik.cs", "BraxObozNyxa.cs"):
            self.assertIn("if (ramka) ramka.localRotation = Quaternion.identity", load(OBOZ / actor))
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
    def test_match_uses_camp_3d_contact(self):
        w = load(OBOZ / "BraxObozWalka.cs")
        for token in ("Physics.CapsuleCast", "new BraxPojedynek3D(", "duel.Step(dt/steps)", "BraxObozPlan.Turniej(", "BraxObozPlan.Sparing(winner,dzienMeczu,numerSparingu,playerWins,opponentWins)", "liga.GotowiDoSparingu", "BraxObozPlan.Nyxa(", "BraxStatystyki.Sparing("):
            self.assertIn(token,w)
        for token in ("new ArenaMatch(", "mecz.Presentation(", "ApplyMovingGait(", "ApplyClinchContact(", "ObozArenaWidok."):
            self.assertNotIn(token,w)

    def test_anatomical_contact_and_swept_bodies(self):
        w=load(OBOZ/"BraxObozWalka.cs")
        e=load(OBOZ/"BraxPojedynek3D.cs")
        for token in ("Physics.CapsuleCastNonAlloc", "Physics.OverlapCapsuleNonAlloc", "Duel.StopAtOpponent", "aktor[i].localPosition=new Vector3(x,0f,0f)"):
            self.assertIn(token,w)
        # Combat contacts still sample the original source clock. Only native
        # calm walking backwards reverses its locomotion sample before a strike.
        self.assertIn('float source=calm&&Id=="WALK_BACK"?Clip.length-Time:Time;',e)
        for token in ("Clip.SampleAnimation(Model.gameObject,source)", "Distance(a,b,c,d)", "Contact(from,to,b", "SeparateTorso();", "f.Available(n)", "a.Previous[k]", "a.Points[k].position"):
            self.assertIn(token,e)
        self.assertLess(e.index('var second=DetectContact(1)'),e.index('ApplyContact(0,first)'))
        self.assertNotIn("poza[i].transform.localRotation=Quaternion.Euler(0f,-90f,0f)",w+e)

    def test_two_thumb_modifiers_and_five_attack_buttons(self):
        b = load(OBOZ / "BraxObozPrzyciski.cs")
        layout = b.split("void Uklad()",1)[1].split("// Free camp",1)[0]
        self.assertEqual(re.findall(r"Ustaw\((\w+),",layout), ["Unik","Chwyt","Garda","Lewo","Prawo","P1","P2","K1","K2","Combo"])
        self.assertLess(b.index('pressed[b]=true'),b.index('if(pressed[Chwyt])'))
        self.assertLess(b.index('if(pressed[Chwyt])'),b.index('if(pressed[b])Nacisniety(b)'))
        self.assertIn('NiskiBlok',b)
        self.assertIn('OnApplicationFocus',b)
        self.assertNotIn('"ENERGIA"',b)
        self.assertNotIn('PIĘŚĆ   ›',load(OBOZ / "BraxObozWalka.cs"))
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
        self.assertIn("DniObozu = 7, DzienTurnieju = 6", p)
        self.assertIn("public static bool DzienSparingu => !DzienTurniejowy;", p)
        self.assertIn("BraxLigaTabela.CelSparingow(Dzien)", p)
        self.assertIn("ZadaniaDniaWykonane", p)
        self.assertIn("WerdyktyCzekaja", p)
        self.assertIn("ZdrowieNaTurniej => Mathf.Round(60f + 40f * Forma)", p)
        for t in ("MetryBiegu = 400f", "WorekTrafien = 30", "NyxaTrafien = 15", "Stanowisk = 2"):
            self.assertIn(t, p)

    def test_plan_is_fed_by_real_actions(self):
        self.assertIn("BraxObozPlan.Sen()", load(OBOZ / "BraxObozSen.cs"))
        self.assertIn("BraxObozPlan.Stanowisko(wynik,dyscyplina)", load(OBOZ / "BraxObozTrainingStation.cs"))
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
        self.assertIn('ARENA_FIGHTERS = {"BRAX": 194, "NYXA": 171', s)
        self.assertIn('"BOKSER": 57, "PITBULL": 47, "DEMON": 160', s)
        self.assertIn("TARBALL_SHA256 = \"dbd956f4e4de9d5b50980c2e0988f80e0fe8157da2f041f000ae1608f61b629c\"", s)
        self.assertEqual(len(re.findall(r'"(BRAX|NYXA)/[^"]+": "[0-9a-f]{64}"', s)), 10)
        self.assertIn('"BRAX": "0af6b8ac36321d2130ae0dd1649b335ed2e20e68ce4c4d15387a88c10ae5896a"', s)
        self.assertIn('"NYXA": "674d89454da316a86c1bc3ceb9f41a911ad6186c407cd95a4a8f43f6b169eb19"', s)
        self.assertNotIn("config.bytes",s.split("FILES =",1)[1].split("def sha",1)[0])
        self.assertNotIn("gait-layers.json",s.split("FILES =",1)[1].split("def sha",1)[0])
        self.assertIn('RELEASE_TAG = "oboz-review-latest"', s)
        self.assertNotIn("--clobber", s)

    def test_workflow_restores_fighters_without_starting_builds(self):
        w = load(ROOT / ".github/workflows/oboz-unity-build.yml")
        self.assertIn("actions: read", w)
        self.assertEqual(w.count("python3 unity-tools/oboz/arena_fighters.py restore"), 2)
        self.assertIn("python3 unity-tools/oboz/arena_fighters.py preflight", w)
        self.assertIn("branches: [gpt/oboz, run/oboz-apk-20261105-0650, codex/oboz-przebudowa-pbr-20261105]", w)
        self.assertIn("github.event.before == '2e18551b54855d860b8876a89f16b1a8af6c0e11'",w)
        self.assertIn("github.event.head_commit.message == 'Owner one-time APK request 20261205-024332 after source QA 47468455909'",w)

    def test_prepared_scene_reuse_requires_same_inputs(self):
        b = load(EDITOR / "BraxObozBuild.cs")
        self.assertIn("File.Exists(StartScene) && File.Exists(BraxObozActors.ScenePath) && TryReuse();", b)
        self.assertIn("options = BuildOptions.None", b)


if __name__ == "__main__":
    unittest.main()
