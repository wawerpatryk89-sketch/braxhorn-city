"""19.12.2026. APK #126 closed on the owner's moto g86 (8 GB, 7393 MB) at CHAMEDO ARENA near 2.7 GB, started on ŚREDNIA;
settings could not be reached before the game (the Champions APK has no start image, so the START / USTAWIENIA screen
never showed). Owner 20:08: "na minimalnych tych ustawieniach ma działać na mojej Motoroli. Potem czym lepszy telefon, tym
wyżej", 20:14: "Ustawienia powinny być też dostępne przed odpaleniem gry", and no more 20-hour builds for a fix.

- his Motorolas and ordinary phones start on NISKA, clearly stronger ones higher; an older manual choice is forgotten once;
- NISKA gives the areas a quarter of the phone's memory (1848 MB on his phone), higher modes a third;
- the start screen with START / USTAWIENIA always shows, with or without its image;
- dispatch input tylko_apk: the APK rebuilt on the saved data of the last game version when only phone scripts changed."""
import contextlib
import json
import os
from pathlib import Path
import re
import tempfile
import unittest
from unittest.mock import patch

import yaml
import ci_tylko_apk as t

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / 'unity-city/Assets'
PROFIL = (A / 'Claude/BraxProfilTelefonu.cs').read_text(encoding='utf-8')
GRAFIKA = (A / 'Claude/BraxGrafika.cs').read_text(encoding='utf-8')
START = (A / 'Claude/BraxStart.cs').read_text(encoding='utf-8')
OBSZ = (A / 'Mistrzowie/BraxChampionsObszary.cs').read_text(encoding='utf-8')
WORKFLOW = (ROOT / '.github/workflows/mistrzowie-apk.yml').read_text()
JOBS = yaml.safe_load(WORKFLOW)['jobs']
INPUTS = yaml.safe_load(WORKFLOW)[True]['workflow_dispatch']['inputs']
G86 = 7393


class Ustawienia(unittest.TestCase):
    def test_owner_motorolas_and_ordinary_phones_start_on_the_minimum(self):
        w = PROFIL[PROFIL.index('public static int Wybierz('):]
        w = w[:w.index('public static bool FlagowaGrafika(')]
        self.assertIn('model.Contains("g86") || model.Contains("edge 60 pro")', w)
        self.assertLess(w.index('Motorola właściciela — minimum"; return 0;'), w.index('return 2;'))
        self.assertIn('dlaczego = "minimum: "', w)
        self.assertEqual(len(re.findall(r'return 0;', w)), 2)
        self.assertIn('FlagowaGrafika(gpu) && ram >= Ram16Gb) { dlaczego = "flagowy telefon: "', w)
        self.assertIn('FlagowaGrafika(gpu) && ram >= Ram12Gb) { dlaczego = "mocny telefon: "', w)
        # the Edge 60 Pro's Mali-G615 MC6 is not a flagship graphics (it was "mocna" before 19.12)
        f = PROFIL[PROFIL.index('public static bool FlagowaGrafika('):]
        self.assertIn('return seria >= 700 && mc >= 7;', f)
        self.assertIn('return Liczba(g, "adreno") >= 740', f)
        self.assertIn('if (g.Contains("xclipse")) return Liczba(g, "xclipse") >= 900;', f)

    def test_an_older_manual_choice_does_not_cover_the_minimum(self):
        # 20.12: once more (b20) - APK #127 ran on the g86 with a third for the areas, i.e. not on NISKA
        self.assertIn('const string Klucz = "braxhorn_grafika_b20";', GRAFIKA)
        for old in ('"braxhorn_grafika_b14"', '"braxhorn_grafika_b19"'):
            self.assertNotIn(old, GRAFIKA)

    def test_niska_on_a_phone_quarters_the_textures(self):
        # every mode on a phone keeps Mip >= 1 (APK #127: 526-552 MB in every mode); NISKA goes to Mip 2 there
        niska = GRAFIKA[GRAFIKA.index('case Tryb.Niska:'):GRAFIKA.index('case Tryb.Srednia:')]
        self.assertIn('Mip(tel ? 2 : 1);', niska)
        self.assertIn('if (Application.isMobilePlatform) n = Mathf.Max(n, 1);', GRAFIKA)

    def test_graphics_on_the_start_screen_are_three_plain_choices(self):
        # 20.12: the single button cycled NISKA -> ŚREDNIA -> WYSOKA on every tap; the owner's NISKA became ŚREDNIA
        panel = START[START.index('void PanelUstawien('):START.index('void OnGUI(')]
        self.assertNotIn('% 3', panel)
        self.assertIn('GUI.Toolbar(', panel)
        self.assertIn('new[] { "NISKA", "ŚREDNIA", "WYSOKA" }', panel)
        self.assertIn('if (ng != g) BraxGrafika.Ustaw((BraxGrafika.Tryb)ng, "ekran startowy");', panel)

    def test_every_change_of_the_mode_is_in_the_start_log(self):
        self.assertIn('if (t != Aktualny) BraxStartLog.Etap("grafika " + Nazwy[(int)Aktualny] + " → " + Nazwy[(int)t] + " (" + skad + ")");', GRAFIKA)
        self.assertIn('public static void Ustaw(Tryb t) => Ustaw(t, "menu gry");', GRAFIKA)
        for key in ('F1', 'F2', 'F3'):
            self.assertIn('"klawisz ' + key + '"', GRAFIKA)
        self.assertIn('(mianownik == BudzetMianownikNiska ? "NISKA: ¼" : "⅓")', OBSZ)

    def test_the_diagnosis_says_how_android_closed_the_game(self):
        log = (A / 'Claude/BraxStartLog.cs').read_text(encoding='utf-8')
        self.assertIn('"getHistoricalProcessExitReasons"', log)
        self.assertIn('if (ver.GetStatic<int>("SDK_INT") < 30) return "";', log)
        self.assertIn('case 3: return "BRAK PAMIĘCI — system zamknął grę";', log)
        self.assertIn('case 5: return "AWARIA NATYWNA (silnik albo sterownik grafiki)";', log)
        self.assertIn('case 6: return "BRAK ODPOWIEDZI (ANR)";', log)
        # an update of the APK or the player closing it never hides the crash before it
        self.assertIn('if (r == 10 || r == 11 || r == 15 || r == 16) continue;', log)
        # shown with the previous start's entries, and kept in this start's log
        self.assertIn('if (PowodAndroida.Length > 0) poprzedni += "\\n" + PowodAndroida;', log)
        self.assertIn('Etap("0 poprzednie zamknięcie: " + PowodAndroida);', log)
        self.assertIn('#if UNITY_ANDROID && !UNITY_EDITOR', log)

    def test_niska_gives_the_areas_a_quarter_of_the_memory(self):
        self.assertIn('public const int BudzetMianownikNiska = 4;', OBSZ)
        self.assertIn('mianownik = niski ? BudzetMianownikNiska : BudzetMianownik;', OBSZ)
        self.assertIn('if (BudzetMb > 0) BudzetMb = Budzet();', OBSZ)
        niska = max(1200, min(3600, G86 // 4))
        self.assertEqual(niska, 1848)
        self.assertLess(niska, 2617)    # under where the phone closed the game on 7.12 and on 19.12 (~2.7 GB)
        # set at the start (before the first area scene) and on every change of the mode, from the menu or the start screen
        self.assertIn('Aktualny = (Tryb)Mathf.Clamp(Reczny ? t : domyslny, 0, 2);\n        BraxChampionsObszary.TrybNiski(Aktualny == Tryb.Niska);', GRAFIKA)
        self.assertIn('Aktualny = t; Reczny = true;\n        BraxChampionsObszary.TrybNiski(t == Tryb.Niska);', GRAFIKA)

    def test_settings_before_the_game_with_or_without_the_start_image(self):
        self.assertIn('if (Application.platform != RuntimePlatform.WebGLPlayer)\n        {\n            obraz = BraxEkranStartowy.Zaladuj();', START)
        self.assertNotIn('RuntimePlatform.WebGLPlayer && BraxEkranStartowy.Zaladuj()', START)
        self.assertIn('if (obraz) BraxEkranStartowy.RysujObraz(!ustawienia); else EkranBezObrazu(!ustawienia);', START)
        self.assertIn('int w = obraz ? BraxEkranStartowy.Dotyk() : 0;', START)
        e = START[START.index('void EkranBezObrazu('):START.index('void PanelUstawien(')]
        self.assertIn('"START"', e)
        self.assertIn('ustawienia = true;', e)
        self.assertIn('ekranStartowy = false;', e)
        # the game scene loads in the background only up to its activation: START still decides when it switches on
        self.assertLess(START.index('while (ekranStartowy)'), START.index('yield return op.Activate();'))


class Fake:
    """GitHub as ci_tylko_apk.py sees it: commits with parents, save chains, a compare, file contents"""

    def __init__(self, parents, saved, files, contents=None):
        self.parents, self.saved, self.files, self.contents = parents, saved, files, contents or {}
        self.ids = {sha: str(i + 1) for i, sha in enumerate(saved)}

    def gh(self, *args, raw=False):
        a = list(args)
        if a[:1] == ['api'] and a[1].startswith('repos/o/r/commits/'):
            return json.dumps({'parents': [{'sha': p} for p in self.parents.get(a[1].rsplit('/', 1)[1], ['0' * 40])]})
        if a[:2] == ['api', '--paginate']:
            rid = a[2].split('/')[4]
            sha = next(s for s, i in self.ids.items() if i == rid)
            return '\n'.join(self.saved[sha])
        if a[:1] == ['api'] and '/compare/' in a[1]:
            return json.dumps({'status': 'ahead', 'behind_by': 0, 'files': self.files})
        if a[:3] == ['api', '-H', 'Accept: application/vnd.github.raw+json']:
            return self.contents[a[3].split('/contents/')[1].split('?')[0]]
        raise AssertionError(a)

    def run(self, cmd, capture_output, text):
        sha = cmd[2].rsplit('mistrzowie-etapy-', 1)[1]
        class R: pass
        r = R()
        if sha in self.saved:
            r.returncode, r.stdout, r.stderr = 0, self.ids[sha] + '\n', ''
        else:
            r.returncode, r.stdout, r.stderr = 1, '', 'gh: Not Found (HTTP 404)'
        return r


class TylkoApk(unittest.TestCase):
    H, C2, C1, BASE = 'd' * 40, 'c' * 40, 'b' * 40, 'a' * 40

    def fake(self, files, saved=None, contents=None):
        return Fake({self.H: [self.C2], self.C2: [self.C1], self.C1: [self.BASE], self.BASE: ['9' * 40]},
                    saved if saved is not None else {self.BASE: ['import.json', t.DANE, 'world.json']}, files, contents)

    def use(self, f):
        self.enterContext(patch.object(t, 'gh', f.gh))
        self.enterContext(patch.object(t.subprocess, 'run', f.run))

    def test_what_may_go_on_the_saved_data(self):
        self.assertEqual(t.rodzaj('unity-city/Assets/Claude/BraxProfilTelefonu.cs', 'modified'), 'kod')
        self.assertEqual(t.rodzaj('unity-city/Assets/Mistrzowie/BraxChampionsObszary.cs', 'modified'), 'kod')
        self.assertEqual(t.rodzaj('.github/workflows/mistrzowie-apk.yml', 'modified'), 'ci')
        self.assertEqual(t.rodzaj('unity-tools/mistrzowie/test_tylko_apk_20261219.py', 'added'), 'ci')
        for name, status in [('unity-city/Assets/Claude/Nowy.cs', 'added'),                       # new file: new meta/GUID
                             ('unity-city/Assets/Claude/BraxStart.cs', 'renamed'),
                             ('unity-city/Assets/Claude/BraxStart.cs', 'removed'),
                             ('unity-city/Assets/Editor/Mistrzowie/BraxChampionsBuild.cs', 'modified'),   # builds the world
                             ('unity-city/Assets/Mistrzowie/Konsola/Cos.cs', 'modified'),          # only directly in the folder
                             ('unity-city/Assets/Claude/BraxStart.cs.meta', 'modified'),
                             ('unity-city/ProjectSettings/QualitySettings.asset', 'modified'),
                             ('unity-tools/mistrzowie/apk_delivery.py', 'modified')]:
            self.assertIsNone(t.rodzaj(name, status), name)

    def test_the_base_is_the_last_game_version_with_saved_data(self):
        self.use(self.fake([]))
        self.assertEqual(t.baza('o/r', self.H), self.BASE)

    def test_no_saved_data_means_the_normal_build(self):
        self.use(self.fake([], saved={self.BASE: ['import.json', 'world.json']}))
        with self.assertRaisesRegex(SystemExit, 'no saved data stage'):
            t.baza('o/r', self.H)

    def test_a_world_change_is_refused(self):
        self.use(self.fake([{'filename': 'unity-city/Assets/Claude/BraxGrafika.cs', 'status': 'modified'},
                            {'filename': 'unity-city/Assets/Editor/Mistrzowie/BraxChampionsBuild.cs', 'status': 'modified'}]))
        with self.assertRaisesRegex(SystemExit, 'need the full build.*BraxChampionsBuild'):
            t.zmiany('o/r', self.BASE, self.H)

    def test_phone_scripts_go_into_the_restored_project(self):
        files = [{'filename': 'unity-city/Assets/Claude/BraxGrafika.cs', 'status': 'modified'},
                 {'filename': '.github/workflows/mistrzowie-apk.yml', 'status': 'modified'}]
        repo = (ROOT / 'unity-city/Assets/Claude/BraxGrafika.cs').read_bytes() + b'// new\n'
        self.use(self.fake(files, contents={'unity-city/Assets/Claude/BraxGrafika.cs': repo}))
        with tempfile.TemporaryDirectory() as d:
            projekt = Path(d) / 'unity-city'
            (projekt / 'Assets/Claude').mkdir(parents=True)
            (projekt / 'Assets/Claude/BraxGrafika.cs').write_text('// old\n')
            with contextlib.redirect_stdout(open(os.devnull, 'w')):
                self.assertEqual(t.naloz('o/r', self.BASE, self.H, projekt), ['unity-city/Assets/Claude/BraxGrafika.cs'])
            text = (projekt / 'Assets/Claude/BraxGrafika.cs').read_text(encoding='utf-8')
            self.assertTrue(text.endswith('// new\n'))
            # what the data stage changed in this script is in the new one as well
            self.assertIn('PowodStartu => BraxProfilTelefonu.Powod;', text)

    def test_a_script_missing_from_the_restored_project_stops(self):
        files = [{'filename': 'unity-city/Assets/Claude/BraxGrafika.cs', 'status': 'modified'}]
        self.use(self.fake(files, contents={'unity-city/Assets/Claude/BraxGrafika.cs': b'// new\n'}))
        with tempfile.TemporaryDirectory() as d, self.assertRaisesRegex(SystemExit, 'not in the restored project'):
            t.naloz('o/r', self.BASE, self.H, Path(d) / 'unity-city')

    def test_the_pipeline_list_matches_the_workflow(self):
        for name in t.PIPELINE - {'.github/workflows/mistrzowie-apk.yml'}:
            self.assertTrue("'" + name + "'" in WORKFLOW, name)


class Workflow(unittest.TestCase):
    def steps(self, job):
        return JOBS[job]['steps']

    def test_input_off_by_default(self):
        self.assertIs(INPUTS['tylko_apk']['default'], False)
        self.assertEqual(INPUTS['tylko_apk']['type'], 'boolean')

    def test_the_base_is_decided_once_in_mm_zapisy(self):
        self.assertEqual(JOBS['mm-zapisy']['outputs']['poprawki'], '${{ steps.zapisy.outputs.poprawki }}')
        step = next(s for s in self.steps('mm-zapisy') if s.get('id') == 'zapisy')
        self.assertEqual(step['env']['TYLKO_APK'], '${{ inputs.tylko_apk }}')
        run = step['run']
        self.assertLess(run.index('BAZA=$(python3 "$RUNNER_TEMP/ci_tylko_apk.py" baza)'), run.index("python3 - <<'PY'"))
        self.assertIn('ci_tylko_apk.py?ref=$GITHUB_SHA', run)
        self.assertIn('set -euo pipefail', run)

    def test_the_fix_goes_in_right_before_unity_builds_the_export(self):
        names = [s.get('name', '') for s in self.steps('mm-android')]
        i = names.index('Poprawka kodu gry na zapisanych danych (tylko APK)')
        self.assertEqual(names[i + 1], 'Unity · android')
        self.assertLess(names.index('Sprawdź zapis i odtwórz poprzedni etap'), i)
        step = self.steps('mm-android')[i]
        self.assertEqual(step['if'], "${{ steps.phases.outputs.saved == 'false' && needs.mm-zapisy.outputs.poprawki != '' }}")
        self.assertEqual(step['run'], 'python3 -u unity-tools/mistrzowie/ci_tylko_apk.py naloz')


if __name__ == '__main__':
    unittest.main()
