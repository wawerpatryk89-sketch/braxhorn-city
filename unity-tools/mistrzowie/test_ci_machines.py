"""Exercise the actual encrypted transport, files, workflow and runner-only C# edits."""
import contextlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import time
import unittest
from unittest.mock import patch
import zipfile

import yaml
import ci_machines as m
import ci_stages_editor as editor
from test_checkpoint_118 import fixture, SOURCE, decision

ROOT=Path(__file__).resolve().parents[2]
JOBS=yaml.safe_load((ROOT/'.github/workflows/mistrzowie-apk.yml').read_text())['jobs']


class LocalStore:
    tag='test'
    repo='owner/test'

    def __init__(self, base):
        self.tmp=base/'spool'
        self.store=base/'remote'
        self.tmp.mkdir()
        self.store.mkdir()

    def list(self, create=False):
        return {p.name for p in self.store.iterdir()}

    def check(self, parts):
        for p in parts:
            path=self.store/p['name']
            m.require(path.stat().st_size==p['size'] and m.sha_file(path)==p['hash'],'remote mismatch')

    def upload(self,path):
        dest=self.store/path.name
        m.require(not dest.exists(),'overwrite')
        shutil.copyfile(path,dest)

    def download(self,name):
        return Path(shutil.copyfile(self.store/name,self.tmp/name))


class Machines(unittest.TestCase):
    def setUp(self):
        temp=tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root=Path(temp.name)
        self.r=LocalStore(self.root)
        self.project=self.root/'unity-city'
        self.enterContext(contextlib.chdir(self.root))
        self.enterContext(patch.dict(os.environ, dict(GITHUB_SHA='f'*40,SOURCE_SHA=SOURCE,MM_ZAPISY=SOURCE,
            GITHUB_REPOSITORY=self.r.repo,KLUCZ='test-local-transport',GITHUB_RUN_ID='111',
            GITHUB_RUN_ATTEMPT='3',MM_PART_BYTES='384',GITHUB_OUTPUT=str(self.root/'outputs'),
            RUNNER_TEMP=str(self.root))))
        self.write('mistrzowie.source-commit',SOURCE)
        self.write('mistrzowie-import-gotowy.txt',SOURCE)
        self.write('ProjectSettings/ProjectVersion.txt','m_EditorVersion: '+m.UNITY)
        self.write('Assets/start.cs','// test only')
        self.write('Packages/manifest.json','{}')
        for name in ['Library/SourceAssetDB','Library/ArtifactDB','Library/Artifacts/test',
                     'content-mode.txt','content-patch.json','braxhorn.versioncode','braxhorn.keystore',
                     'braxhorn.keystore.pass','Assets/Extra.keystore','Library/Bee/ignore','mistrzowie-limit-miasta.txt']:
            self.write(name,'1')

    def write(self,path,value):
        target=self.project/path
        target.parent.mkdir(parents=True,exist_ok=True)
        target.write_text(value)

    def fresh(self):
        shutil.rmtree(self.project)
        shutil.rmtree(self.r.tmp)
        self.r.tmp.mkdir()
        for name in ['mm-phases','mm-phases.sh','mm-part1-digest']:
            p=self.root/name
            if p.is_dir():
                shutil.rmtree(p)
            else:
                p.unlink(missing_ok=True)

    def world(self):
        for marker in ('gracz','2a','2b'):
            path='mistrzowie-'+marker+'.json'
            self.write(path,json.dumps(dict(sourceCommit=SOURCE,unity=m.UNITY,status=path)))
        for name in ['Mistrzowie_Explore.unity','Mistrzowie_Explore.unity.meta','Mistrzowie_Start.unity']:
            self.write(m.SCENES/name,name)
        self.write('mistrzowie-swiat-gotowy.txt',SOURCE)
        self.write('mistrzowie-swiat-pbr-expected.txt','texture.png')
        self.write('ProjectSettings/MistrzowiePbrBindings.tsv','material')
        marker=Path('build/Android/etap-1.txt')
        marker.parent.mkdir(exist_ok=True,parents=True)
        marker.write_text('stage 1')

    def data(self):
        self.write('mistrzowie-dane-gotowe.txt',SOURCE)
        for name in ['BraxContentBuild/base/manifest.json','Assets/Resources/BraxContentBase.json']:
            self.write(name,'{"baseId":"base"}')
        for name in ['addressables_content_state.bin','scene-guids.txt']:
            self.write('BraxContentBuild/base/'+name,'data')
        p=self.project/'BraxContentBuild/dane/test.zip'
        p.parent.mkdir(parents=True)
        with zipfile.ZipFile(p,'w') as z:
            z.writestr('a.bundle',b'123')
        index=dict(format=1,baseId='base',parts=[dict(name=p.name,bytes=p.stat().st_size,sha256=m.sha_file(p))],
                   files=[dict(name='a.bundle',bytes=3,part=1)])
        for name in ['BraxContentBuild/dane/spis.json','Assets/Resources/BraxContentDane.json']:
            self.write(name,json.dumps(index))

    def test_import_132_only_for_the_exact_differences(self):
        repo='wawerpatryk89-sketch/braxhorn-city'
        editor='unity-city/'+m.FALA_EDITOR.as_posix()
        files=[(m.MODELE,'added'),(m.MONTAZ,'modified'),(editor,'modified')]+[(f,'modified') for f in m.SINCE_132]
        diff=dict(status='ahead', base_commit=dict(sha=m.IMPORT_132), merge_base_commit=dict(sha=m.IMPORT_132),
                  files=[dict(filename=f,status=s) for f,s in files])
        text={m.MODELE:'# models', m.MONTAZ:'# owner packs', editor:'// isolated FALA fix'}
        asked=[]
        def api(changed=None, other=None):
            def gh(*args):
                asked.append(args[-1])
                if '/compare/' in args[-1]:
                    self.assertTrue(args[-1].endswith(f'/compare/{m.IMPORT_132}...{SOURCE}'))
                    return json.dumps(dict(diff, **(changed or {})))
                name=args[-1].split('/contents/')[1].removesuffix('?ref='+SOURCE)
                return '// other' if name==other else text[name]
            return patch.object(m,'gh',side_effect=gh)
        pins=dict(MODELE_SHA=text[m.MODELE], MONTAZ_SHA=text[m.MONTAZ], FALA_FIX=text[editor])
        with patch.multiple(m, **{k: m.hashlib.sha256(v.encode()).hexdigest() for k,v in pins.items()}):
            with api():
                self.assertEqual(m.fala_fix(repo),text[editor].encode())
            for name in text:
                with api(other=name), self.assertRaisesRegex(RuntimeError,'unexpected '):
                    m.fala_fix(repo)
            asked.clear()
            for change in (dict(status='diverged'), dict(files=diff['files'][1:]),
                           dict(files=diff['files']+[dict(filename='unity-city/Assets/Other.glb',status='added')]),
                           dict(files=diff['files']+[dict(filename='unity-tools/mistrzowie/prepare_assets.py',status='modified')])):
                with api(change):
                    self.assertIsNone(m.fala_fix(repo))
            self.assertEqual(len(asked),4)
            with api(dict(merge_base_commit=dict(sha=SOURCE))), self.assertRaisesRegex(RuntimeError,'unexpected comparison'):
                m.fala_fix(repo)
        self.assertIsNone(m.fala_fix('someone/fork'))

    def test_editor_edits_go_in_and_out_of_the_real_scripts(self):
        import shutil
        paths=(m.ARENA2_EDITOR,m.MONTAZ_EDITOR,m.CITY_EDITOR,m.RESCUE_EDITOR,m.BEACH_EDITOR)
        for p in paths:
            (self.project/p).parent.mkdir(parents=True,exist_ok=True)
            shutil.copy(ROOT/'unity-city'/p,self.project/p)
        read=lambda: {p:(self.project/p).read_bytes() for p in paths}
        source=read()
        m.edit(self.project,m.FIXES)
        fixed=read()
        arena=fixed[m.ARENA2_EDITOR].decode()
        self.assertNotIn('mesh.name',arena)
        self.assertIn('if(nazwa!=new[]{"Model_Welur","Model_Wino","Model_FotelVIP"}[i])',arena)
        self.assertEqual({p for p in paths if source[p]!=fixed[p]},set(paths)-{m.MONTAZ_EDITOR})
        # The saved city is put right before its first check and before it is written (#139: R01 lay beside his deck).
        city=fixed[m.CITY_EDITOR].decode()
        self.assertLess(city.index('BraxPromenadaMontaz.NaprawWieze(scene);'),city.index('            SprawdzPrzeniesienie(scene);'))
        self.assertIn('tower=BraxPromenadaMontaz.WiezaPion(tower.transform).gameObject;',fixed[m.BEACH_EDITOR].decode())
        m.edit(self.project,m.FIXES)                      # a save that already holds the fix
        self.assertEqual(read(),fixed)
        m.edit(self.project,m.COLLECT)
        inside=read()
        city=inside[m.CITY_EDITOR].decode()
        for check in m.CHECKS:
            self.assertEqual(city.count('()=>'+check+');'),2,check)
        body=city.split('static void SprawdzPrzeniesienie(Scene scene)')[1].split('// Sprawdź również starszy zapis')[0]
        self.assertEqual([x.strip()[:20] for x in body.split('{',1)[1].strip().splitlines()],['BraxMontazMM.Zbierz(']*19)
        self.assertEqual(city.count('BraxMontazMM.Koniec();'),1)
        self.assertIn('if(!BraxMontazMM.SaBraki)BraxChampionsPostep.Oznacz("budynki");',city)
        self.assertLess(city.index('            SprawdzPrzeniesienie(scene);'),city.index('BraxMontazMM.Lista();'))
        self.assertLess(city.index('BraxMontazMM.Lista();'),city.index('if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");'))
        self.assertIn(m.CITY_BROKEN,inside[m.MONTAZ_EDITOR].decode())
        self.assertIn('Brak(id, powod);',inside[m.MONTAZ_EDITOR].decode())
        with self.assertRaisesRegex(RuntimeError,'unexpected text'):
            m.edit(self.project,m.COLLECT)
        m.edit(self.project,m.COLLECT,back=True)
        self.assertEqual(read(),fixed)
        for stage in [x for x in m.STAGES if x not in ('world','data')]:        # these two have edits and tests of their own
            m.collect(self.project,stage,install=True)
            here=stage in ('city','city2','city3','city4','player')
            self.assertEqual((self.project/m.COLLECT_MARK).is_file(),here,stage)
            self.assertEqual(read(),inside if here else fixed,stage)
            self.assertNotIn(m.COLLECT_MARK,m.inputs(self.project,'city'))
            m.collect(self.project,stage,install=False)
            self.assertEqual(read(),fixed,stage)
        m.edit(self.project,m.COLLECT)                    # without its mark: never saved as it is
        with self.assertRaisesRegex(RuntimeError,'must not be saved'):
            m.collect(self.project,'city3',install=False)

    def test_world_checks_whole_objects_without_the_camera_blockers(self):
        # The world stage works on the scripts after ci_czesc2.patch, so its edits are tried on exactly those.
        paths={p for p,_,_ in m.FIXES+m.COLLECT_WORLD+m.FIXES_WORLD}
        scripts=ROOT/'unity-city/Assets/Editor/Mistrzowie'
        with tempfile.TemporaryDirectory() as tmp:
            tmp=Path(tmp); project=tmp/'unity-city'
            shutil.copytree(scripts,project/'Assets/Editor/Mistrzowie')
            subprocess.run(['git','init','-q',str(tmp)],check=True)
            subprocess.run(['git','-C',str(tmp),'apply',str(ROOT/'unity-tools/mistrzowie/ci_czesc2.patch')],check=True)
            editor.patch(project/'Assets/Editor/Mistrzowie')
            m.edit(project,m.FIXES)
            before={p:(project/p).read_bytes() for p in paths}
            m.collect(project,'world',install=True)
            inside=(project/m.CITY_EDITOR).read_text(encoding='utf-8-sig')
            split=inside.split('static void SplitIntoAreas(Report report)')[1]
            self.assertLess(split.index('BezBlokadKamery(SceneManager.GetActiveScene(),SprawdzPrzeniesienie);'),split.index('BraxMontazMM.Koniec();'))
            self.assertLess(split.index('BraxMontazMM.Koniec();'),split.index('BraxChampionsPodzial.Podziel('))
            m.collect(project,'world',install=False)
            after={p:(project/p).read_bytes() for p in paths}
            self.assertEqual({p for p in paths if before[p]!=after[p]},{m.CITY_EDITOR,m.TEXTURE_EDITOR})
            self.assertIn('t.textureShape = TextureImporterShape.Texture2D;',after[m.TEXTURE_EDITOR].decode())
            self.assertIn('var inspected = TrzymanePrzezSkrypty(scene);',after[m.TEXTURE_EDITOR].decode())
            m.collect(project,'world',install=True); m.collect(project,'world',install=False)
            self.assertEqual(after,{p:(project/p).read_bytes() for p in paths})
        # The blockers are recognised by the name and the layer that BraxChampionsCameraShell gives them.
        self.assertIn('const string Label="MM | kamera | stropy i ściany";',(scripts/'BraxChampionsCameraShell.cs').read_text(encoding='utf-8-sig'))

    def test_data_stage_drops_the_pack_cache_before_it_writes_the_data_files(self):
        with tempfile.TemporaryDirectory() as tmp:
            project=Path(tmp); script=project/m.CONTENT_EDITOR
            for name in {p for p,_,_ in m.FIXES_DATA+m.FIXES_PHONE}:
                (project/name).parent.mkdir(parents=True,exist_ok=True)
                shutil.copyfile(ROOT/'unity-city'/name,project/name)
            m.collect(project,'data',install=True)
            after=script.read_bytes(); text=after.decode('utf-8')
            baseline=text.split('public static void Baseline(')[1].split('public static string Bucket(')[0]
            for earlier,later in (('BuildPlayerContent(','BuildCache.PurgeCache(false)'),('Check(result);','BuildCache.PurgeCache(false)'),
                                  ('BuildCache.PurgeCache(false)','BraxContentDaneBuild.Zapisz(')):
                self.assertLess(baseline.index(earlier),baseline.index(later))
            self.assertEqual(text.count('PurgeCache'),1)
            # The fix stays in the save; a second run and the end of the stage change nothing.
            m.collect(project,'data',install=True); m.collect(project,'data',install=False)
            self.assertEqual(after,script.read_bytes())

    def test_a_city_that_fails_its_last_check_is_saved_before_the_build_stops(self):
        path=self.project/'mistrzowie-postep.json'
        steps=['fundament','las','MM127 | A2','budynki','hotel T03']
        def city(broken='',skipped=''):
            fixture(self.project,True)
            doc=json.loads(path.read_text())
            path.write_text(json.dumps(doc|dict(kroki=steps)))
            (self.project/m.CITY_BROKEN).unlink(missing_ok=True)
            (self.project/m.SKIPPED).unlink(missing_ok=True)
            if broken:
                self.write(m.CITY_BROKEN,broken)
            if skipped:
                self.write(m.SKIPPED,skipped)
        city('Ratownictwo – sprawdź kierunek dyżuru R01\n')
        with self.assertRaisesRegex(RuntimeError,'city saved, but the build stops here: Ratownictwo'):
            m.save('city3',self.r)
        self.assertFalse(m.read_index(self.r.store/'city3.json','city3')['complete'])
        self.fresh()
        m.prepare('city4',self.r)                         # the next build goes on from it, nothing has to be placed again
        self.assertEqual(json.loads(path.read_text())['kroki'],steps)
        self.assertFalse((self.project/m.CITY_BROKEN).exists())
        self.assertFalse((self.project/m.SKIPPED).exists())
        with self.assertRaisesRegex(RuntimeError,'prior state'):
            shutil.rmtree(self.project); self.r.tmp.joinpath('x').touch(); m.prepare('player',self.r)
        self.project.mkdir(exist_ok=True)
        self.fresh()
        m.prepare('city4',self.r)
        city('x\n')                                       # no machine after city4: its save would close the way
        with self.assertRaisesRegex(RuntimeError,'objects missing from the city: x'):
            m.save('city4',self.r)
        self.assertNotIn('city4.json',self.r.list())
        city()
        m.save('city4',self.r)
        self.assertTrue(m.read_index(self.r.store/'city4.json','city4')['complete'])
        # a skipped step is taken off the done ones and is placed again; what no step answers for stays on the list
        inner='plaża: ognisko: IOException: y'
        city('',f'las: IOException: x\n{inner}\nPARK — aktywnych obiektów 0/1\n')
        m.unfinished(self.project,m.skipped(self.project))
        self.assertFalse(m.verify(self.project,'city2',SOURCE))
        self.assertEqual(json.loads(path.read_text())['kroki'],['fundament','MM127 | A2','hotel T03'])
        self.assertEqual((self.project/m.SKIPPED).read_text(encoding='utf-8'),inner+'\n')

    def test_saved_city_does_not_prepare_the_import_again(self):
        text=(ROOT/'.github/workflows/mistrzowie-apk.yml').read_text(encoding='utf-8')
        self.assertEqual(text.count("print('import=' + str('import' in saved or 'city' in saved).lower(), file=f)"),1)

    def test_import_132_pins_match_this_tree(self):
        for name,digest in ((m.MODELE,m.MODELE_SHA),(m.MONTAZ,m.MONTAZ_SHA),('unity-city/'+m.FALA_EDITOR.as_posix(),m.FALA_FIX)):
            self.assertEqual(m.sha_file(ROOT/name),digest,name)

    def test_models_of_import_132_are_repaired_exactly_as_tested(self):
        import modele_mm127
        paths={Path(p).name:p for p in modele_mm127.PLIKI}
        self.assertEqual(set(paths),set(m.MODELE_132))
        good={paths[k]:v for k,v in m.MODELE_132.items()}
        with patch.object(modele_mm127,'prepare',return_value=good) as prepare:
            m.models_fix()
            prepare.assert_called_once_with(m.PROJECT)
        bad={**good, paths['Fala.glb']:dict(webp=0,mapy=0,uv=0,korzen=0)}
        with patch.object(modele_mm127,'prepare',return_value=bad), self.assertRaisesRegex(RuntimeError,'not repaired as tested'):
            m.models_fix()

    def fala_import(self):
        self.write(m.FALA_EDITOR,'old')
        self.write('Assets/Braxhorn/BarFala/COL.glb','mesh')
        for name,data in [('FALA_OLD',b'old'), ('FALA_FIX',b'new'), ('FALA_COL',b'mesh')]:
            self.enterContext(patch.object(m,name,m.hashlib.sha256(data).hexdigest()))
        with patch.dict(os.environ, SOURCE_SHA=m.IMPORT_132, MM_ZAPISY=m.IMPORT_132):
            for name in ('mistrzowie.source-commit','mistrzowie-import-gotowy.txt'):
                self.write(name,m.IMPORT_132)
            m.save('import',self.r)
        self.fresh()
        self.enterContext(patch.object(m,'Remote',return_value=self.r))
        self.enterContext(patch.object(m,'fala_fix',return_value=b'new'))
        self.models=self.enterContext(patch.object(m,'models_fix'))
        new=self.root/'new'
        new.mkdir()
        return LocalStore(new)

    def test_fala_encrypted_import_reused_without_overwriting_or_publishing_it(self):
        new=self.fala_import()
        old=(self.r.store/'import.json').read_bytes()
        with self.assertRaisesRegex(RuntimeError,'wrong index'):
            m.read_index(self.r.store/'import.json','import')
        m.prepare('import',new)
        self.assertIn('saved=true',Path(os.environ['GITHUB_OUTPUT']).read_text())
        self.assertFalse(self.project.exists())
        self.models.assert_not_called()
        m.prepare('city',new)
        self.assertTrue(m.verify(self.project,'import',SOURCE))
        self.models.assert_called_once_with()
        self.assertEqual((self.project/m.FALA_EDITOR).read_bytes(),b'new')
        self.assertEqual((self.r.store/'import.json').read_bytes(),old)
        self.assertFalse(new.list())
        fixture(self.project,False)
        m.save('city',new)
        self.fresh()
        m.prepare('city2',new)
        self.assertEqual((self.project/m.FALA_EDITOR).read_bytes(),b'new')
        self.assertNotIn('import.json',new.list())
        self.assertNotIn('city.json',self.r.list())

    def test_fala_rejects_stale_world_and_wrong_model(self):
        self.write('mistrzowie-postep.json','{}')
        new=self.fala_import()
        with self.assertRaisesRegex(RuntimeError,'not a clean import'):
            m.prepare('city',new)
        self.assertTrue(m.verify(self.project,'import',m.IMPORT_132))
        (self.project/'mistrzowie-postep.json').unlink()
        with patch.object(m,'FALA_COL','0'*64), patch.object(m,'restore'):
            with self.assertRaisesRegex(RuntimeError,'wrong FALA collision mesh'):
                m.resume_import_132('city',b'new')
        self.assertEqual((self.project/m.FALA_EDITOR).read_text(),'old')
        self.assertTrue(m.verify(self.project,'import',m.IMPORT_132))

    def test_end_to_end_each_machine_restarts_empty(self):
        source = (ROOT/'unity-city'/m.CITY_EDITOR).read_bytes()
        self.write(m.CITY_EDITOR, source.decode())
        for path in (m.ARENA2_EDITOR, m.MONTAZ_EDITOR, m.RESCUE_EDITOR, m.BEACH_EDITOR):
            self.write(path, (ROOT/'unity-city'/path).read_text(encoding='utf-8'))
        m.save('import',self.r)
        self.fresh()
        m.prepare('city',self.r)
        for name in ['braxhorn.keystore','braxhorn.keystore.pass','Assets/Extra.keystore',
                     'Library/Bee/ignore','mistrzowie-limit-miasta.txt']:
            self.assertFalse((self.project/name).exists())
        with patch.dict(os.environ, START_ZADANIA=str(int(time.time()))), patch.object(shutil, 'disk_usage') as disk:
            disk.return_value.free = 64 * 1024**3
            m.deadline('city')
        fixture(self.project,False)
        self.assertNotEqual((self.project/m.CITY_EDITOR).read_bytes(), source)
        with self.assertRaisesRegex(RuntimeError, 'incomplete Unity map check'):
            m.save('city',self.r)
        self.assertNotIn('city.json', self.r.list())
        self.write(m.CITY_OK, '22')
        m.save('city',self.r)
        self.assertFalse(m.read_index(self.r.store/'city.json','city')['complete'])
        self.fresh()
        m.prepare('city2',self.r)
        self.assertEqual((self.project/m.CITY_EDITOR).read_bytes().replace(b'            BraxPromenadaMontaz.NaprawWieze(scene);\n', b''), source)
        for name in (m.CITY_LIST, m.CITY_OK):
            self.assertFalse((self.project/name).exists())
        fixture(self.project,True)
        m.save('city2',self.r)
        for step in ('player','shadows','grass','world','data','delivery','android'):
            self.fresh()
            m.prepare(step,self.r)
            if step=='player':
                self.world()
            if step=='data':
                self.data()
            if step not in ('delivery','android'):
                m.save(step,self.r)
            else:
                self.assertTrue(m.verify(self.project,'data',SOURCE))
        self.assertEqual((self.project/'mistrzowie-swiat-przywrocony.txt').read_text().strip(),SOURCE)

    def test_mixed_source_and_tampered_index_are_rejected(self):
        m.save('import',self.r)
        p=self.r.store/'import.json'
        with patch.dict(os.environ,dict(SOURCE_SHA='1'*40,MM_ZAPISY='1'*40)), self.assertRaisesRegex(RuntimeError,'wrong index'):
            m.read_index(p,'import')
        with patch.dict(os.environ,dict(SOURCE_SHA='1'*40)), self.assertRaisesRegex(RuntimeError,'bad SHA'):
            m.read_index(p,'import')
        doc=json.loads(p.read_text())
        doc['complete']=False
        p.write_text(json.dumps(doc))
        with self.assertRaisesRegex(RuntimeError,'signature'):
            m.read_index(p,'import')

    def test_truncated_file_blocks_the_following_step(self):
        m.save('import',self.r)
        self.fresh()
        p=sorted(self.r.store.glob('*.enc'))[0]
        p.write_bytes(p.read_bytes()[:-1])
        with self.assertRaisesRegex(RuntimeError,'corrupt'):
            m.prepare('city',self.r)

    def test_failed_upload_never_commits_manifest(self):
        with patch.object(self.r,'check',side_effect=RuntimeError('remote mismatch')), self.assertRaises(RuntimeError):
            m.save('import',self.r)
        self.assertNotIn('import.json',self.r.list())

    def test_no_player_on_unfinished_city(self):
        fixture(self.project,False)
        m.save('city',self.r)
        self.fresh()
        with self.assertRaisesRegex(RuntimeError,'prior state'):
            m.prepare('player',self.r)

    def test_failed_last_reserve_keeps_partial_save_but_never_goes_green(self):
        fixture(self.project,False)
        with self.assertRaisesRegex(RuntimeError,'partial'):
            m.save('city4',self.r)
        self.assertIn('city4.json',self.r.list())
        with self.assertRaisesRegex(RuntimeError,'continuation'):
            m.prepare('city4',self.r)

    def test_wrong_baseline_and_missing_data_fail(self):
        self.world()
        self.data()
        self.write('Assets/Resources/BraxContentDane.json','{}')
        with self.assertRaisesRegex(RuntimeError,'data index'):
            m.verify(self.project,'data',SOURCE)
        (self.project/'BraxContentBuild/dane/spis.json').unlink()
        with self.assertRaisesRegex(RuntimeError,'spis'):
            m.verify(self.project,'data',SOURCE)

    def test_time_reserve_includes_transfer_and_rounds_up(self):
        for stage in m.STAGES:
            for minutes in (0,20,40,60):
                remaining=m.budget(stage,minutes*60+1)
                self.assertEqual(remaining+minutes+1+m.RESERVE[stage],360)
            with self.assertRaises(RuntimeError):
                m.budget(stage,359*60)
        with self.assertRaises(RuntimeError):
            m.budget('city',-1)

    def test_github_job_graph_single_full_path(self):
        values={'inputs':dict(etap='apk',pelne_zapisy=True,wznow_po_110=False,commit='f'*40),
                'github':dict(event_name='workflow_dispatch',ref='refs/heads/gpt/miasto-mistrzow-kasyno-t11-20261105'),
                'needs':{'source-tests': {'result': 'success'}, 'prepare-part1':{'result':'skipped'},'prepare-player':{'result':'skipped'}}}
        self.assertTrue(decision(" ".join(JOBS["mm-import"]["if"].splitlines()),values))
        self.assertFalse(decision(JOBS['exploration-apk']['if'],values))
        for stage in m.STAGES:
            job=JOBS['mm-'+stage]
            self.assertEqual(job['timeout-minutes'],360)
            ids=[step.get('id') for step in job['steps']]
            builds=[step for step in job['steps'] if 'buildMethod' in step.get('with',{})]
            self.assertTrue(builds)
            for step in builds:
                self.assertEqual(step['uses'],'game-ci/unity-builder@4423ee75828dff56037d1d1cfdac6b68e3a6ba00')
                self.assertIn('-setDefaultPlatformTextureFormat astc',step['with']['customParameters'])
            self.assertLess(ids.index('phases'),ids.index('termin'))
            if stage!='android':
                self.assertGreater(ids.index('saved'),ids.index('termin'))
        self.assertEqual(JOBS['mm-delivery']['needs'],['mm-zapisy','mm-data'])
        self.assertEqual(JOBS['mm-android']['needs'],['mm-zapisy','mm-delivery'])
        package=JOBS['package-exported-android']
        values['needs']['mm-android']={'result':'success','outputs':{'gradle_uploaded':'121'}}
        self.assertTrue(decision(package['if'],values))
        values['needs']['mm-android']['result']='failure'
        self.assertFalse(decision(package['if'],values))

    def test_city_map_inventory_handles_missing_data_and_stays_local(self):
        required = m.city_maps(self.project)
        self.assertEqual(len(required), 22)
        for path in ('Mistrzowie/Wawer/Zespol/T0.png', 'Mistrzowie/Wawer/Zespol/F6.png',
                     'Source/Mistrzowie/Sedziowie/A1/Color.png', 'Source/Mistrzowie/Sedziowie/A2/Normal.png',
                     'Source/Mistrzowie/CasinoT11/PrivateClub/Voice/B2_Face_04.png'):
            self.assertIn('Assets/' + path, required)
        base = 'Assets/Braxhorn/Komisariat/'
        for path in ('wall.PNG', 'wall.PNG.meta', 'floor.jpg.meta', 'model.fbx', 'other/sky.png'):
            self.write(base + path, 'fixture')
        self.write('Assets/Other/sky.png', 'fixture')
        self.assertEqual(m.city_maps(self.project), sorted(required + [base+'wall.PNG', base+'floor.jpg']))

    def test_no_bare_meta_is_left_out(self):
        # Every picture of this region whose .meta holds only a GUID must be on the list of the city stage.
        for file in m.CITY_MAP_FILES:
            self.write('Assets/' + file, 'fixture')
        self.assertTrue({'Assets/' + f for f in m.CITY_MAP_FILES} <= set(m.city_maps(self.project)))
        assets, bare = ROOT/'unity-city/Assets', 0
        for meta in assets.rglob('*.meta'):
            path = meta.with_suffix('')
            if path.suffix.lower() not in ('.jpg', '.jpeg', '.png', '.tga'):
                continue
            text, name = meta.read_text(encoding='utf-8-sig'), path.relative_to(assets).as_posix()
            # Editor: copied before use. StreamingAssets: not imported. Nutrition and the R1 sky: not in this region.
            if name.startswith(('StreamingAssets/', 'Nutrition/', 'CityRebuild/')) or '/Editor/' in '/' + name:
                continue
            if '\n  serializedVersion:' not in text:
                bare += 1
                self.assertTrue(name in m.CITY_MAP_FILES or name.rsplit('/', 1)[0] in m.CITY_MAP_DIRS, name)
            elif name.rsplit('/', 1)[0] in m.CITY_MAP_DIRS:
                self.assertNotRegex(text, r'textureShape: [^1]', name)          # a real cubemap must never be on the list
        self.assertGreater(bare, 190)

    def test_models_of_the_coming_steps_are_checked_together_before_generation(self):
        code = m.CITY_CHECK
        self.assertLess(code.index('CheckRestoredModels(errors);'), code.index('if (checkedMaps == 0 || errors.Count != 0)'))
        self.assertIn('{ CheckRestoredMaps(); BuildInternal(true); }', code)
        for path in ('H4/Model/BRAXHORN_H4.bxh4', 'P4/BRAXHORN_P4.bxp4', 'MMA/BRAXHORN.bxmma', 'PanoramaV2/PanoramaV2.glb',
                     'AquaparkV10/Aquapark.glb', 'BRAX_MM_MODEL_REIMPORT', 'BraxBarFala.Zbuduj',
                     'BarFala/Fala.glb', 'FindProperty("reportItems")'):
            self.assertIn(path, code)
        # Only the check's own temporary objects may be destroyed, no file of the game may be deleted or written.
        self.assertEqual(code.count('DestroyImmediate('), 1)
        self.assertIn('if (!known.Contains(left)) UnityEngine.Object.DestroyImmediate(left);', code)
        for banned in ('DeleteAsset', 'File.Delete', 'MoveAsset', 'CreateAsset', 'SaveScene'):
            self.assertNotIn(banned, code)
        ed = ROOT/'unity-city/Assets/Editor/Mistrzowie'
        # The same limits as the real steps: a changed step must change its early check too.
        aqua, pano, fuel = ((ed/f).read_text(encoding='utf-8-sig') for f in
                            ('BraxChampionsAquaparkV10.cs', 'BraxNabrzezeMM127.cs', 'BraxChampionsStacjaPaliw.cs'))
        self.assertIn('b.min.x>552 || b.max.x<818 || b.min.z>113 || b.max.z<405 || b.max.y<30', aqua)
        self.assertIn('b.min.z < -186f || b.max.z > -158f || b.max.y < 14f', pano)
        for limit in ('st.zmiany.length<35.8f', 'st.obsluga.length<17.8f', '!=98', 'blendShapeCount>=14)<3'):
            self.assertIn(limit, fuel)

    def test_nothing_missing_from_the_city_can_reach_the_apk(self):
        def report(*warnings):
            path = Path('build/QualityReview/quality-review.json')
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(json.dumps(dict(warnings=warnings), ensure_ascii=False), encoding='utf-8')
        # The exact texts of BraxChampionsFoundation.Optional and SprawdzOsiedle in the log of #124 and in the sources.
        report('Miasto Mistrzów: pominięto MM127 | T11 | KASYNO WAWER: InvalidDataException: x | usunięto pół-ustawione obiekty: 1',
               'DO POPRAWKI PÓŁNOC DOM 01 obrys Ottoman_01 (1.15, 0.81, 0.80) strefa 0.58 x 0.58')
        self.assertEqual(m.skipped(self.project), [])
        self.assertFalse((self.project/m.SKIPPED).exists())
        report('Miasto Mistrzów: pominięto dyskoteka PULS (Z70 / X800): IOException: a\nb | usunięto pół-ustawione obiekty: 3',
               'System.InvalidOperationException: DO POPRAWKI MISTRZOWIE_OSIEDLE X | MIASTO MISTRZÓW | PARK CENTRALNY — aktywnych obiektów 0/1')
        found = m.skipped(self.project)
        self.assertEqual(len(found), 2)
        self.assertTrue(found[0].startswith('dyskoteka PULS (Z70 / X800): IOException'))
        self.assertIn('PARK CENTRALNY — aktywnych obiektów 0/1', found[1])
        self.write(m.SKIPPED, '')
        report('DO POPRAWKI SALON_AUTO_AUTO GT4 (GT4.glb): brak', 'DO POPRAWKI SALON_AUTO_KONFIGURATOR_LAKIER no material')
        self.assertEqual(m.skipped(self.project), ['SALON_AUTO_AUTO GT4 (GT4.glb): brak'])
        self.write(m.SKIPPED, '\n'.join(found))
        # The list is part of a partial save and survives a machine whose own process has nothing to report.
        self.assertIn(m.SKIPPED, m.inputs(self.project, 'city2'))
        report()
        self.assertEqual(m.skipped(self.project), found)
        with patch.object(m, 'verify', return_value=True), patch.object(m, 'publish') as publish:
            for stage in ('city4', 'player'):
                with self.assertRaisesRegex(RuntimeError, 'objects missing from the city: dyskoteka PULS'):
                    m.save(stage, self.r)
            publish.assert_not_called()
        with patch.object(m, 'verify', return_value=False), patch.object(m, 'publish') as publish:
            m.save('city2', self.r)
            publish.assert_called_once()
        source = (ROOT/'unity-city/Assets/Editor/Mistrzowie/BraxChampionsFoundation.cs').read_text(encoding='utf-8-sig')
        self.assertIn('BraxBuildQuality.Warn("Miasto Mistrzów: pominięto "+what', source)

    def test_release_for_the_stages_never_targets_an_older_commit(self):
        calls = []
        def fake(*args):
            calls.append(args)
            if args[:2] == ('release', 'view'):
                raise subprocess.CalledProcessError(1, args)
            return '77' if args[-1] == '.id' else ''
        with patch.object(m, 'gh', side_effect=fake):
            self.assertEqual(m.Remote().list(create=True), set())
        create = [c for c in calls if c[:2] == ('release', 'create')]
        self.assertEqual(len(create), 1)
        self.assertEqual(create[0][2], 'mistrzowie-etapy-'+SOURCE)
        self.assertNotIn('--target', create[0])
        # An existing release is used as it is.
        calls.clear()
        with patch.object(m, 'gh', side_effect=lambda *a: calls.append(a) or ('77' if a[-1] == '.id' else '')):
            m.Remote().list(create=True)
        self.assertFalse([c for c in calls if c[:2] == ('release', 'create')])

    def test_failed_download_is_repeated_and_a_real_failure_still_stops(self):
        run = next(s['run'] for s in JOBS['mm-import']['steps'] if s.get('name') == 'Geometry and source preparation')
        ponow = run[run.index('ponow() {'):run.index('python3 -m pip install')]
        self.assertEqual(run.count('ponow python3 unity-tools/mistrzowie/prepare_'), 7)
        script = 'sleep() { echo "sleep $1"; }\n' + ponow + 'proba() { n=$((n+1)); echo "proba $n"; [ "$n" -ge "$ile" ]; }\nn=0; ile=%s\nponow proba\necho dalej\n'
        ok = subprocess.run(['bash', '-e', '-c', script % 3], capture_output=True, text=True)
        self.assertEqual((ok.returncode, ok.stdout.count('proba '), ok.stdout.splitlines()[-1]), (0, 3, 'dalej'))
        bad = subprocess.run(['bash', '-e', '-c', script % 99], capture_output=True, text=True)
        self.assertNotEqual(bad.returncode, 0)
        self.assertEqual(bad.stdout.count('proba '), 6)
        self.assertNotIn('dalej', bad.stdout)

    def test_editor_patch_on_real_sources(self):
        folder=Path('unity-city/Assets/Editor/Mistrzowie')
        folder.mkdir(parents=True)
        for name in ['BraxChampionsBuild.cs','BraxChampionsPostep.cs']:
            shutil.copyfile(ROOT/folder/name,folder/name)
        subprocess.run(['git','apply',*['--include='+str(x) for x in folder.glob('*.cs')],
                        str(ROOT/'unity-tools/mistrzowie/ci_czesc2.patch')],check=True)
        editor.patch(folder)
        s=(folder/'BraxChampionsBuild.cs').read_text()
        self.assertEqual(s.count('BraxContentBuild.Baseline('),1)
        self.assertLess(s.index('File.WriteAllText(DataReady'),s.index('subtarget=(int)MobileTextureSubtarget.ASTC'))
        self.assertIn('ExportSavedAndroid()',s)
        self.assertIn('mistrzowie-limit-miasta.txt',(folder/'BraxChampionsPostep.cs').read_text())
        before = (self.project/m.CITY_EDITOR).read_bytes()
        m.city_check(self.project, True)
        with self.assertRaisesRegex(RuntimeError, 'unexpected city entry point'):
            m.city_check(self.project, True)
        self.write(m.CITY_OK, '21')
        with self.assertRaisesRegex(RuntimeError, 'incomplete Unity map check'):
            m.city_check(self.project, False)
        self.write(m.CITY_OK, '22')
        m.city_check(self.project, False)
        self.assertEqual((self.project/m.CITY_EDITOR).read_bytes(), before)
        with self.assertRaisesRegex(RuntimeError,'source mismatch'):
            editor.patch(folder)


if __name__=='__main__':
    unittest.main()
