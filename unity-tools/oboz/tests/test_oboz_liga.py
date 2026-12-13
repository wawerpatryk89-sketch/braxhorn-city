"""Source contracts for League selection and private security staff staging."""
from hashlib import sha256
import importlib.util
from io import BytesIO
from pathlib import Path
import re
from tempfile import TemporaryDirectory
import unittest
from zipfile import ZipFile

TOOLS = Path(__file__).resolve().parents[1]
ASSETS = TOOLS.parents[1]/'unity-city/Assets'


def module(name):
    spec = importlib.util.spec_from_file_location(name, TOOLS/(name+'.py'))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def src(name):
    return (ASSETS/'Oboz'/(name+'.cs')).read_text(encoding='utf8')


class League(unittest.TestCase):
    def test_single_roster(self):
        af = module('arena_fighters')
        ids = list(af.FIGHTERS)
        def strings(line):
            return re.findall('"([A-Z]+)"', line)
        for text, pattern in [(src('BraxLigaTabela'), 'string[] Id='),
                              (src('Arena/Editor/ObozArenaImport'), 'string[] Postacie =')]:
            self.assertEqual(ids, strings(next(s for s in text.splitlines() if pattern in s)))
        self.assertEqual(len(ids), len(set(ids)))
        self.assertEqual(len(ids) % 2, 0)
        self.assertEqual(sum(af.FIGHTERS.values()), 1332)
        for fid in ids:
            self.assertIn('case "'+fid+'":',src('BraxWalka25D'))
            self.assertIn(fid+'/fighter.json', af.PINNED)
            self.assertTrue(fid in af.MODELS or fid+'/model.bytes' in af.PINNED)

    def test_every_station_has_a_score(self):
        hooks = src('BraxObozTrainingStation')
        motions = set(re.findall(r'new Seria\(.*?,"([A-Z_]+)"\)', hooks))
        self.assertGreater(len(motions), 8)
        for motion in motions:
            self.assertIn('case "'+motion+'":',hooks)
        for component, key in [('Wyscig','Wyscig(proba)'), ('Wahadlo','Proba.Uniki'),
                               ('Bieznia','Proba.Bieznia'), ('Cwiczenie','Proba.Drazek'),
                               ('Cwiczenie','Proba.Lina'), ('Cwiczenie','Proba.Skakanka'),
                               ('Walka','Turniej(przeciwnik,playerWins,opponentWins)')]:
            self.assertIn(key,src('BraxOboz'+component))

    def test_staff_separate(self):
        security = module('camp_security')
        actors = (ASSETS/'Editor/Oboz/BraxObozActors.cs').read_text()
        pbr = (ASSETS/'Editor/Oboz/BraxObozPbrPack.cs').read_text()
        registered = set(re.findall(r'case "([a-z0-9_]+)":',
                                   pbr.split('public static Texture2D CharacterMR')[0]))
        for key in security.STAFF:
            self.assertIn('ochrona_'+key,actors)
            self.assertIn('ochrona_'+key,registered)
            self.assertNotIn(key,src('BraxLigaTabela'))
        with self.assertRaises(ValueError):
            security.unpack(b'incomplete', next(iter(security.STAFF.values()))[2])

    def test_private_import(self):
        from PIL import Image
        security = module('camp_security')
        pack, tex = BytesIO(), BytesIO()
        Image.new('RGB',(8,8),(20,90,170)).save(tex, 'PNG')
        with ZipFile(pack,'w') as z:
            z.writestr('Model/test.fbx', b'Geometry Vertices mixamorig')
            z.writestr('Animations/Idle.fbx', b'movement')
            for role in ('BaseColor','Normal','MetallicRoughness'):
                z.writestr('Model/'+role+'.png',tex.getvalue())
        data = pack.getvalue()
        files, idle = security.unpack(data, sha256(data).hexdigest())
        self.assertEqual(files['basecolor.png'],tex.getvalue())
        for role, value in [('roughness',90),('metallic',170)]:
            with Image.open(BytesIO(files[role+'.png'])) as image:
                self.assertEqual(image.getpixel((0,0)),value)
        with TemporaryDirectory() as tmp:
            security.stage(Path(tmp),'unit',files,idle)
            self.assertEqual((Path(tmp)/'animations/ochrona_unit/Idle.fbx').read_bytes(),idle)
            self.assertEqual(len(set(x.read_text() for x in Path(tmp).rglob('*.meta'))),6)

    def test_unity_metallic_smoothness_keeps_original_channels(self):
        from PIL import Image
        security = module('camp_security')
        for mode in ('RGBA', 'RGB'):
            with self.subTest(mode=mode):
                texture = Image.new('RGBA',(3,1))
                texture.putdata([(17,90,170,0),(37,100,180,192),(255,110,190,255)])
                if mode == 'RGB':
                    texture = texture.convert(mode)
                tex, pack = BytesIO(), BytesIO()
                texture.save(tex,'PNG')
                with ZipFile(pack,'w') as z:
                    z.writestr('model.fbx',b'Geometry Vertices mixamorig')
                    for role in ('Color','Normal','MetalSmooth'):
                        z.writestr(role+'.png',tex.getvalue())
                data = pack.getvalue()
                if mode == 'RGB':
                    with self.assertRaisesRegex(ValueError,'roughness missing channel A'):
                        security.unpack(data,sha256(data).hexdigest())
                    continue
                files, _ = security.unpack(data,sha256(data).hexdigest())
                self.assertEqual(files['basecolor.png'],tex.getvalue())
                self.assertEqual(files['model.fbx'],b'Geometry Vertices mixamorig')
                for role, expected in [('metallic',[17,37,255]),('roughness',[255,63,0])]:
                    with Image.open(BytesIO(files[role+'.png'])) as img:
                        self.assertEqual([img.getpixel((x,0)) for x in range(3)],expected)
