"""24.12.2026: the memory step of the data stage (ci_dane_pamiec.cs) and the changes that go with it (ci_machines.FIXES_DATA,
FIXES_PHONE). Read as text; that Unity compiles them is proven only by the build."""
import re
import shutil
import sys
import tempfile
import unittest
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


class DataStage(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        tmp = tempfile.TemporaryDirectory()
        cls.addClassCleanup(tmp.cleanup)
        cls.p = Path(tmp.name)
        for name in {p for p, _, _ in m.FIXES_DATA + m.FIXES_PHONE}:
            (cls.p / name).parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(CITY / name, cls.p / name)
        with redirect_stdout(StringIO()):
            m.collect(cls.p, 'data', install=True)
        cls.text = lambda self, name: (self.p / name).read_text(encoding='utf-8-sig')

    def test_the_step_runs_on_the_split_world_before_the_packing(self):
        s = self.text(m.CITY_EDITOR)
        self.assertLess(s.index('var areaScenes=BraxChampionsPodzial.Sceny();'), s.index('BraxChampionsPamiec.Przygotuj('))
        self.assertLess(s.index('BraxChampionsPamiec.Przygotuj('), s.index('BraxContentBuild.Baseline("mistrzowie"'))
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


class Quality(unittest.TestCase):
    def test_textures_laid_in_metres_keep_full_precision(self):
        self.assertIn('const int normalneStyczne = 1 << 1 | 1 << 2;', STEP)
        self.assertLess(STEP.index('        Wierzcholki();'), STEP.index('Rozpoznaj(EditorSceneManager'))

    def test_no_image_gets_smaller(self):
        self.assertIn('TextureImporterNPOTScale.ToLarger', STEP)
        self.assertNotIn('maxTextureSize = 1024', STEP)
        self.assertNotIn('ToNearest', STEP)

    def test_only_what_the_phone_already_instances_leaves_static_batching(self):
        self.assertIn('mats.Any(x => !x || !x.enableInstancing)', STEP)
        self.assertNotIn('enableInstancing =', STEP)


if __name__ == '__main__':
    unittest.main()
