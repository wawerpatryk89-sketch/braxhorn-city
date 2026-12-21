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

    def test_fala_only_for_exact_editor_change(self):
        repo='wawerpatryk89-sketch/braxhorn-city'
        files=['unity-city/'+m.FALA_EDITOR.as_posix(), 'unity-tools/mistrzowie/ci_machines.py',
               'unity-tools/mistrzowie/test_ci_machines.py']
        commit=dict(sha=SOURCE, parents=[dict(sha=m.FALA_PARENT)],
                    files=[dict(filename=f,status='modified') for f in files])
        fix='// isolated FALA fix'
        with patch.object(m,'FALA_FIX',m.hashlib.sha256(fix.encode()).hexdigest()), \
             patch.object(m,'gh',side_effect=[json.dumps(commit),fix]):
            self.assertEqual(m.fala_fix(repo),fix.encode())
        with patch.object(m,'gh',side_effect=[json.dumps(commit),'// other']):
            with self.assertRaisesRegex(RuntimeError,'unexpected FALA patch'):
                m.fala_fix(repo)
        for change in (dict(parents=[dict(sha=SOURCE)]),
                       dict(files=commit['files']+[dict(filename='Assets/Other.glb',status='added')])):
            with patch.object(m,'gh',return_value=json.dumps(dict(commit,**change))) as api:
                self.assertIsNone(m.fala_fix(repo))
                self.assertEqual(api.call_count,1)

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
        m.prepare('city',new)
        self.assertTrue(m.verify(self.project,'import',SOURCE))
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
        self.assertEqual((self.project/m.CITY_EDITOR).read_bytes(), source)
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
