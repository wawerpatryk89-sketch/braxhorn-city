"""24.12.2026: the memory step of the data stage (ci_dane_pamiec.cs) and the changes that go with it (ci_machines.FIXES_DATA,
FIXES_PHONE). Read as text; that Unity compiles them is proven only by the build."""
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
import yaml
from contextlib import redirect_stdout
from io import StringIO
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import ci_machines as m
import ci_tylko_apk as tylko

STEP = (HERE / 'ci_dane_pamiec.cs').read_text(encoding='utf-8')
CITY = ROOT / 'unity-city'


def listed(name):
    return set(re.findall(r'"([^"]+)"', re.search(name + r'[^{;]*\{([^}]*)\}', STEP)[1]))


def projekt_maszyny(projekt):
    """the files the data stage changes, as the saved project holds them: ci_czesc2.patch and ci_stages_editor.py are in"""
    import ci_stages_editor
    for name in {p for p, _, _ in m.FIXES_DATA + m.FIXES_PHONE}:
        (projekt / name).parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(CITY / name, projekt / name)
    folder = (projekt / m.CITY_EDITOR).parent
    with tempfile.TemporaryDirectory() as d:
        git = Path(d)
        patch = (HERE / 'ci_czesc2.patch').read_text(encoding='utf-8')
        for name in set(re.findall(r'^\+\+\+ b/(\S+)', patch, re.M)):
            (git / name).parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(ROOT / name, git / name)
        subprocess.run(['git', 'init', '-q', d], check=True)
        subprocess.run(['git', 'apply', str(HERE / 'ci_czesc2.patch')], cwd=d, check=True)
        editor = git / 'unity-city' / Path(m.CITY_EDITOR).parent
        for name in ('BraxChampionsPostep.cs',):
            if not (editor / name).exists():
                shutil.copyfile(CITY / Path(m.CITY_EDITOR).parent / name, editor / name)
        ci_stages_editor.patch(editor)
        shutil.copyfile(editor / 'BraxChampionsBuild.cs', folder / 'BraxChampionsBuild.cs')


class DataStage(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        tmp = tempfile.TemporaryDirectory()
        cls.addClassCleanup(tmp.cleanup)
        cls.p = Path(tmp.name)
        projekt_maszyny(cls.p)
        with redirect_stdout(StringIO()):
            m.collect(cls.p, 'data', install=True)
        cls.text = lambda self, name: (self.p / name).read_text(encoding='utf-8-sig')

    def test_checks_memory_step_and_packing_each_start_unity_anew(self):
        # #144: in one process, 19 GB before the memory step began; the machine was lost with its log
        s = self.text(m.CITY_EDITOR)
        pakuj, sprawdz, kontrola = s.index('Contains("-braxPakuj")'), s.index('VerifyGeneratedPbr(true);'), s.index('Contains("-braxKontrola")')
        self.assertLess(pakuj, sprawdz)
        self.assertLess(sprawdz, kontrola)
        # the checks of the villas, the console and the showroom look at the scenes as they were built: never after the step
        cialo = s[s.index('static void BuildExplorationApk(bool exportOnly=false)'):]
        self.assertLess(cialo.index('if (!exportOnly && !Environment.GetCommandLineArgs().Contains("-braxPakuj"))'), cialo.index('SprawdzPoWczytaniu(miasto)'))
        self.assertLess(cialo.index('BraxPlayKontrola.Sprawdz('), cialo.index('Contains("-braxKontrola")'))
        self.assertLess(cialo.index('Contains("-braxKontrola")'), cialo.index('braxhorn.keystore'))
        self.assertIn('!BraxChampionsPamiec.Gotowe', s[pakuj:sprawdz])
        self.assertNotIn('Przygotuj(', s)
        steps = yaml.safe_load((ROOT / '.github/workflows/mistrzowie-apk.yml').read_text(encoding='utf-8'))['jobs']['mm-data']['steps']
        unity = [x for x in steps if 'game-ci' in str(x.get('uses'))]
        self.assertEqual([x['with']['buildMethod'].split('.')[-1] for x in unity], ['BuildAndroid', 'KrokSceny', 'KrokObrazy', 'BuildAndroid'])
        self.assertTrue(unity[0]['with']['customParameters'].endswith('-braxKontrola'))
        self.assertTrue(unity[3]['with']['customParameters'].endswith('-braxPakuj'))
        for before, step in zip(['kontrola', 'pamiec_sceny'], unity[1:3]):
            self.assertIn("steps.%s.outcome == 'success'" % before, step['if'])
        for method in ('KrokSceny', 'KrokObrazy'):
            self.assertIn('public static void %s() => Uruchom(' % method, STEP)
        self.assertEqual((self.p / m.MEMORY_EDITOR).read_bytes(), m.MEMORY_SOURCE.read_bytes())
        self.assertRegex((self.p / (m.MEMORY_EDITOR.as_posix() + '.meta')).read_text(), r'guid: [0-9a-f]{32}\n')

    def test_no_image_of_the_project_is_imported_again_by_a_new_rule(self):
        # Unity keys every texture by the names and versions of all import rules
        self.assertNotIn('AssetPostprocessor', STEP)
        before, after = (CITY / m.GLB_EDITOR).read_text(encoding='utf-8-sig'), self.text(m.GLB_EDITOR)
        for part in ('GetVersion() { return 1; }', 'GetPostprocessOrder() { return 1000; }'):
            self.assertIn(part, before)
            self.assertIn(part, after)
        self.assertEqual(after.count('BraxChampionsPamiec.Import('), 2)

    def test_one_shared_entry_for_a_package_shader(self):
        self.assertIn('path.StartsWith("Packages/", StringComparison.Ordinal) && path.EndsWith(".shader"', self.text(m.CONTENT_EDITOR))

    def test_better_phone_more_texture_memory_and_its_own_graphics_mode(self):
        self.assertIn('ram >= 15000 ? 2048 : ram >= 11000 ? 1536 : ram >= 6000 ? 768 : 640', self.text(m.MM / 'BraxChampionsZasiegWidzenia.cs'))
        g = self.text(m.GRA / 'BraxGrafika.cs')
        self.assertLess(g.index('domyslny = BraxProfilTelefonu.Domyslny();'), g.index('if (Mistrzowie) BraxChampionsZasiegWidzenia.TeksturyNaStart();'))

    def test_the_systems_own_free_memory_decides_over_the_budget(self):
        o = self.text(m.MM / 'BraxChampionsObszary.cs')
        self.assertIn('"getMemoryInfo"', o)
        self.assertLess(o.index('WolneSystemuMb() < ZapasSystemuMb)'), o.index('if (pelno)\n'))


class Machine(unittest.TestCase):
    """The machine survives a full memory, and its log is kept outside it."""
    def test_guard(self):
        guard = (HERE / 'ci_straznik.sh').read_text(encoding='utf-8')
        subprocess.run(['bash', '-n', str(HERE / 'ci_straznik.sh')], check=True)
        self.assertIn('docker update --memory "$ram" --memory-swap -1', guard)
        self.assertIn("grep -aE '^BRAX_(PAMIEC|RES)|^(Opening|Loaded) scene'", guard)      # never Unity's whole log (licence)
        steps = yaml.safe_load((ROOT / '.github/workflows/mistrzowie-apk.yml').read_text(encoding='utf-8'))['jobs']['mm-data']['steps']
        names = [x.get('name', '') for x in steps]
        self.assertLess(names.index('Dodatkowa pamięć wymiany i strażnik maszyny'), names.index('Unity · kontrola świata'))
        back = next(x for x in steps if x.get('id') == 'termin_pakowania')
        self.assertEqual(back['env']['MM_OBRAZ_NA_DYSKU'], '1')
        self.assertIn('sudo swapoff "$path" && sudo rm -- "$path"', back['run'])


class Names(unittest.TestCase):
    def test_old_packed_data_is_never_taken_for_the_new(self):
        self.assertEqual(m.index_name('data'), 'data-r2.json')
        self.assertEqual(m.index_name('android'), 'android-r2.json')
        self.assertEqual(m.index_name('world'), 'world.json')           # the saved world is used as it is
        self.assertEqual(tylko.DANE, m.index_name('data'))
        workflow = (ROOT / '.github/workflows/mistrzowie-apk.yml').read_text(encoding='utf-8')
        self.assertIn("{'data': '-%s', 'android': '-%s'}" % (m.WERSJA_DANYCH['data'], m.WERSJA_DANYCH['android']), workflow)


class ReadableMeshes(unittest.TestCase):
    """Every script of the game that reads a mesh of a model, or gives it to a collider made in play, is on the list."""
    # they read only meshes they made themselves
    OWN = {'BraxRuchySport', 'BraxPokladyV7', 'BraxChampionsSandSteps', 'BraxIsolaSurface'}

    def test_the_list_matches_the_scripts(self):
        reads = re.compile(r'\.isReadable|\.BakeMesh\(|AddComponent<MeshCollider>|CombineMeshes\(|(?:sharedMesh|\bmesh)\.(?:vertices|triangles|uv|normals)\b(?!\s*=[^=])'
                           r'|\.GetTriangles\(|\.GetVertices\(|\.GetIndices\(|textureCoord|StaticBatchingUtility|AcquireReadOnlyMeshData')
        found = set()
        for f in (CITY / 'Assets').rglob('*.cs'):
            if 'Editor' in f.parts:
                continue
            code = re.sub(r'//.*', '', f.read_text(encoding='utf-8-sig'))
            if reads.search(code):
                found.add(f.stem)
        self.assertEqual(found - self.OWN, listed('Czytajace'))

    def test_every_model_type_of_the_project(self):
        types = {'.' + e for f in (CITY / 'Assets').rglob('*mporter.cs') for e in re.findall(r'\[ScriptedImporter\(\d+,\s*"(\w+)"', f.read_text(encoding='utf-8-sig'))}
        self.assertEqual(types, {'.bxmma', '.bxp4', '.bxh4'})
        self.assertTrue(types <= listed('Modele'))


class ImagesStayOnTheDisk(unittest.TestCase):
    """#146: Material.GetTexture loaded every image, unpacked to RGBA32 in an editor without a graphics card: 4.6 -> 39 GB."""
    def test_names_are_read_without_loading(self):
        self.assertNotIn('.GetTexture(', STEP.replace('Material.GetTexture would', ''))
        self.assertIn('objectReferenceInstanceIDValue', STEP)
        for loaded in re.findall(r'(\w+) = AssetDatabase\.LoadAssetAtPath<Texture2D>', STEP):
            self.assertIn('Resources.UnloadAsset(%s);' % loaded, STEP)

    def test_nothing_may_disappear(self):
        # owner, 24.12: "żeby nic nie zniknęło"
        krok = STEP[STEP.index('public static void KrokSceny()'):STEP.index('public static void KrokObrazy()')]
        self.assertLess(krok.index('spis[sceny[i]] = Spis(s);'), krok.index('Przepnij(s);'))
        self.assertLess(krok.index('spis[sceny[0]] = Spis(s);'), krok.index('Przepnij(s);'))
        self.assertLess(krok.index('Przepnij(s);'), krok.index('NicNieZniknelo(sceny);'))
        self.assertLess(krok.index('NicNieZniknelo(sceny);'), krok.index('File.WriteAllLines(Stan'))
        # images are compared too, each by its file
        spis = STEP[STEP.index('static long[] Spis('):STEP.index('static long Skrot(')]
        self.assertIn('foreach (var o in Obrazy(x)) { obrazow++;', spis)
        ile = len(re.findall(r'"[^"]+"', re.search(r'NazwySpisu = \{([^}]*)\}', STEP).group(1)))
        self.assertEqual(ile, len(re.search(r'return new\[\] \{([^}]*)\};', spis).group(1).split(',')))
        self.assertEqual(ile - 2, int(re.search(r'const int Rownych = (\d+);', STEP).group(1)))


class Quality(unittest.TestCase):
    def test_no_lamp_of_a_model_lights_the_whole_city(self):
        # owner, 24.12: "zobacz, co zrobiłaś" - eight Blender lamps (4273 cd, 100 km) turned the whole city white
        steps = STEP[STEP.index('public static void KrokSceny'):STEP.index('public static void KrokObrazy')]
        self.assertLess(steps.index('Przepnij(s);'), steps.index('Lampy(s);'))
        self.assertLess(steps.index('Lampy(s);'), steps.index('SaveScene(s)'))
        after = STEP[STEP.index('static void NicNieZniknelo'):STEP.index('public static void KrokSceny')]
        self.assertIn('Where(ZaMocna)', after[:after.index('if (bledy.Count > 0) throw')])
        power, reach = (float(re.search(n + r' = ([\d.]+)f', STEP)[1]) for n in ('NajwyzszaMoc', 'NajdluzszyZasieg'))
        for _, mo, za in re.findall(r'\("([^"]+)", ([\d.]+)f, ([\d.]+)f\)', STEP):
            self.assertLess(float(mo), power)
            self.assertLess(float(za), reach)

    def test_textures_laid_in_metres_keep_full_precision(self):
        self.assertIn('const int normalneStyczne = 1 << 1 | 1 << 2;', STEP)
        self.assertLess(STEP.index('        Wierzcholki();'), STEP.index('EditorSceneManager.OpenScene(sceny[i]'))

    def test_no_image_gets_smaller(self):
        self.assertIn('TextureImporterNPOTScale.ToLarger', STEP)
        self.assertNotIn('maxTextureSize = 1024', STEP)
        self.assertNotIn('ToNearest', STEP)

    def test_only_what_the_phone_already_instances_leaves_static_batching(self):
        self.assertIn('mats.Any(x => !x || !x.enableInstancing)', STEP)
        self.assertNotIn('enableInstancing =', STEP)


if __name__ == '__main__':
    unittest.main()
