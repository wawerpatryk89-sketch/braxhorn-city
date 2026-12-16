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
        self.assertEqual(ids, ['BRAX','NYXA','VEXA','KROV','BULDOG','NINA','DANNY','BOKSER','PITBULL','GORYL'])
        self.assertEqual(sum(af.FIGHTERS.values()), 1206)
        for fid in ids:
            self.assertIn('case "'+fid+'":',src('BraxWalka25D'))
        for fid in af.ARENA_FIGHTERS:
            self.assertIn(fid+'/fighter.json', af.PINNED)
            self.assertTrue(fid in af.MODELS or fid+'/model.bytes' in af.PINNED)
        boxer = module('bokser_fighter')
        self.assertEqual(boxer.COUNT, 57)
        self.assertEqual(boxer.SOURCE['source_id'], 'liga_bokser_f3f17f96')
        self.assertEqual(boxer.SOURCE['asset_id'], 823703881)
        self.assertEqual(boxer.SOURCE['archive_sha256'],
                         '5c18b6f6373b00fc4e71297f4e517ea852ce9b66118155a5b8ed5914274c4b24')
        self.assertEqual(boxer.SOURCE['blend_sha256'],
                         '03b45a0b057cf8ea2283b1c245f7c2ece7d2567562f710c8d5b0d6f8f9f8d2ad')
        pitbull = module('pitbull_fighter')
        self.assertEqual(pitbull.COUNT, 47)
        self.assertEqual(len(pitbull.SOURCE['actions']), 43)
        self.assertEqual(pitbull.SOURCE['source_id'], 'liga_pitbull_db87aab0')
        self.assertEqual(pitbull.SOURCE['asset_id'], 740143807)
        self.assertEqual(pitbull.SOURCE['archive_sha256'],
                         '5ad0658647a77b79f3d0e654d83e10e5f57d4cc1bd52a00eb43acb6292cd26ab')
        self.assertEqual(pitbull.SOURCE['model_sha256'],
                         '6523822cfaea158fcb7532c69d29b1f99b8c8d611bf70b3d0115ca179245436c')
        self.assertEqual(pitbull.SOURCE['repository'], boxer.SOURCE['repository'])
        self.assertEqual(pitbull.SOURCE['release_id'], boxer.SOURCE['release_id'])
        for removed in ('BEAR','DEMON'):
            self.assertNotIn(removed,af.FIGHTERS)
            self.assertNotIn(removed,af.MODELS)
            self.assertNotIn(removed+'/fighter.json',af.PINNED)
        for actor, asset, digest in (
            ('BULDOG',740157375,'22df5b6f06574514d09c1b2ad1cf973f0269a89d6c3d24ff02a994da2fb731b4'),
            ('GORYL',740154297,'791ba5b0a88a8ecb38c5ab78207210b404ffa46b99c72b61217877587f80e87b')):
            spec = pitbull.profile(actor)
            self.assertEqual(spec['id'], actor)
            self.assertEqual(spec['asset_id'], asset)
            self.assertEqual(spec['archive_sha256'], digest)
            self.assertNotEqual(spec['model_sha256'], pitbull.SOURCE['model_sha256'])
            self.assertEqual(len(spec['actions'])+len(spec['recovery_source']['actions']), af.FIGHTERS[actor])
            self.assertIn(actor,af.T_RIGS)
            self.assertIn('NativeT("'+actor+'")',src('BraxWalka25D'))
            self.assertIn('id=="'+actor+'"',src('BraxAnimacjeWalki'))
        self.assertNotIn('BOSS', af.FIGHTERS)
        self.assertNotIn('ZOMBIE', af.FIGHTERS)
        self.assertNotIn('LWICA', af.FIGHTERS)

    def test_selection_releases_spectator_and_never_stacks_a_reserve_on_a_controller(self):
        league = ''.join(src('BraxObozLiga').split())
        bouts = ''.join(src('BraxObozLigaWalki').split())
        manual = league.split('publicboolWybierz(',1)[1].split('voidZachowajPozycje(',1)[0]
        self.assertLess(manual.index('OddajOczekiwanie(i)'), manual.index('ZachowajPozycje(i,gracz)'))
        self.assertLess(manual.index('ZachowajPozycje(i,gracz)'), manual.index('Obsada(true)'))
        transfer = league.split('voidZachowajPozycje(',1)[1].split('publicvoidUstawTurniej(',1)[0]
        self.assertIn('if(wybrany==gra||wybrany==rywal)return;', transfer)
        self.assertIn('miejsca[gra]=miejsca[wybrany]', transfer)
        self.assertIn('kierunki[gra]=kierunki[wybrany]', transfer)
        self.assertIn('Partner.transform.SetPositionAndRotation(miejsca[wybrany],kierunki[wybrany])', transfer)
        for change in (league.split('publicvoidUstawTurniej(',1)[1], bouts.split('publicboolUstawSparing(',1)[1]):
            self.assertLess(change.index('OddajOczekiwanie(next)'), change.index('ZachowajPozycje(next)'))
            self.assertLess(change.index('ZachowajPozycje(next)'), change.index('T.partner=next'))
            self.assertLess(change.index('T.partner=next'), change.index('Obsada(true)'))

    def test_fighters_and_spectators_can_pass_at_the_ring(self):
        routes = ''.join(src('BraxObozLigaZajecia').split())
        approach = routes.split('publicboolPodejdzDoBiegu(',1)[1].split('boolWolnyKrokDojscia(',1)[0]
        self.assertIn('!ScenaDnia&&state.bezPostepu>=.2f&&(ZawodnikWalczy(i)||oczekujaNaWalke[i])', approach)
        self.assertIn('!WolnyKrokDojscia(i,obejscie,', approach)
        # Passers-by are still subject to the same 64 cm body spacing.
        self.assertIn('sqrMagnitude<.64f*.64f*K*K', routes)
        bouts = ''.join(src('BraxObozLigaWalki').split())
        places = bouts.split('voidPrzygotujOczekiwanie()',1)[1].split('boolZacznijWalkeNpc(',1)[0]
        self.assertLess(places.index('if(m.wejscie&&m.wejscie.przed)p.y=m.wejscie.przed.position.y'),
                        places.index('Wolne(refp)'))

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
