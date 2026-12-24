"""Fresh-machine checkpoints for the combined Champions APK. No Unity/editor dependency."""
from pathlib import Path
import hashlib
import hmac
import json
import os
import re
import shutil
import subprocess as sp
import sys
import time

from ci_checkpoint import validate as check_city

PROJECT = Path('unity-city')
HERE = Path(__file__).resolve().parent
STAGES = ('import','city','city2','city3','city4','player','shadows','grass','world','data','android')
SCENES = Path('Assets/PlayableGenerated/Mistrzowie')
UNITY = '6000.0.85f2'
# 24.12.2026: the data of the saved world is packed again (ci_dane_pamiec.cs). Its save and the APK's get names of their own,
# so the ones packed before the fix are never taken for it. Raise the number with every later change of FIXES_DATA.
WERSJA_DANYCH = {'data': 'r3', 'android': 'r3'}
# Minutes left for local verification, encrypted stream, uploads and cleanup.
RESERVE = dict.fromkeys(STAGES, 78)
RESERVE.update(world=85, data=90, android=30)
MINIMUM = dict(zip(STAGES, (115,100,80,80,80,60,80,65,50,85,245)))


def require(ok, message):
    if not ok:
        raise RuntimeError('BRAX_MM ' + message)


def index_name(stage):
    return stage+('-'+WERSJA_DANYCH[stage] if stage in WERSJA_DANYCH else '')+'.json'


def sha_file(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()


def canon(obj):
    return json.dumps(obj, sort_keys=True, separators=(',', ':')).encode()


def out(key, value):
    with open(os.environ['GITHUB_OUTPUT'], 'a') as f:
        print(key+'='+str(value), file=f)


def budget(stage, elapsed):
    left = 360 - (elapsed+59)//60 - RESERVE[stage]
    require(elapsed>=0, 'clock moved backwards')
    require(left >= MINIMUM[stage], f'{stage} only {left} minutes before save reserve')
    return left


def verify(root, step, source):
    def text(name):
        return (root/name).read_text(encoding='utf-8-sig').strip()

    def nonempty(name):
        p = root/name
        require(p.is_file() and p.stat().st_size > 0 and not p.is_symlink(), 'missing '+str(name))

    require(text('mistrzowie.source-commit') == source, 'wrong source')
    require(text('mistrzowie-import-gotowy.txt') == source, 'wrong import')
    require(('m_EditorVersion: '+UNITY) in text('ProjectSettings/ProjectVersion.txt').splitlines(), 'wrong Unity')
    nonempty('Library/SourceAssetDB')
    nonempty('Library/ArtifactDB')
    require((root/'Library/Artifacts').is_dir(), 'missing imported artifacts')
    if step == 'import':
        return True
    if step.startswith('city'):
        return check_city(root, source)['complete']
    # After the split, the live scene is the authoritative asset.
    if step not in ('world','data','android'):
        check_city(root, source, require_complete=True)
    nonempty(SCENES/'Mistrzowie_Explore.unity')
    nonempty(SCENES/'Mistrzowie_Explore.unity.meta')
    for name, marker in [('player','gracz'),('shadows','2a'),('grass','2b')]:
        if STAGES.index(step) < STAGES.index(name):
            break
        path = f'mistrzowie-{marker}.json'
        doc = json.loads(text(path))
        require((doc['sourceCommit'], doc['status'], doc['unity']) == (source, path, UNITY), 'incompatible '+path)
    if step in ('world','data','android'):
        require(text('mistrzowie-swiat-gotowy.txt') == source, 'world not finalized')
        nonempty('mistrzowie-swiat-pbr-expected.txt')
        nonempty('ProjectSettings/MistrzowiePbrBindings.tsv')
    if step in ('data','android'):
        require(text('mistrzowie-dane-gotowe.txt')==source, 'wrong baseline')
        nonempty('BraxContentBuild/base/scene-guids.txt')
        for name in ('BraxContentBuild/base/manifest.json','BraxContentBuild/base/addressables_content_state.bin',
                     'Assets/Resources/BraxContentBase.json','BraxContentBuild/dane/spis.json',
                     SCENES/'Mistrzowie_Start.unity'):
            nonempty(name)
        require(sha_file(root/'BraxContentBuild/base/manifest.json') ==
                sha_file(root/'Assets/Resources/BraxContentBase.json'), 'content identity')
        spis=json.loads(text('BraxContentBuild/dane/spis.json'))
        require(spis == json.loads(text('Assets/Resources/BraxContentDane.json')), 'different data index')
        require(spis['baseId']==json.loads(text('BraxContentBuild/base/manifest.json'))['baseId'], 'mixed baseline')
        sp.run([sys.executable, HERE.parent/'updates/dane_poza_apk.py','sprawdz',root/'BraxContentBuild/dane'],check=True)
    return True


def run(*args, **kw):
    return sp.run(args, check=True, **kw)


def gh(*args):
    return run('gh', *args, stdout=sp.PIPE, text=True).stdout


def restore_batch(temp, kind, names, stem, tag, repo):
    prefix = stem+'-'+kind+'-'
    options = sorted(n for n in names if n.startswith(prefix) and n.endswith('.enc'))
    if not options:
        return
    name = options[-1]
    match = re.fullmatch(re.escape(prefix)+r'([0-9]{9})-[0-9]+-[0-9]+-([0-9a-f]{64})\.enc',name)
    require(match, 'invalid batch')
    gh('release','download',tag,'--repo',repo,'-p',name,'-D',temp)
    require(sha_file(temp/name) == match[2], 'batch digest')
    base = PROJECT/('mistrzowie-'+kind+'-progress')
    base.mkdir(exist_ok=True)
    dest = base/('resume.bin' if kind == 'shadow' else match[1]+'.bin')
    run('openssl','enc','-d','-aes-256-cbc','-pbkdf2','-pass','env:KLUCZ','-in',temp/name,'-out',dest)
    if kind == 'grass':
        run('gzip','-t',dest)
    print('BRAX_MM_BATCH_RESTORED',kind,match[1])


def inputs(root, stage):
    # Never include credentials, logs, checkout metadata or unrelated runner state.
    paths = ['Assets','Packages','ProjectSettings','Library','mistrzowie.source-commit',
             'braxhorn.versioncode','content-mode.txt','content-patch.json']
    paths += [p.name for p in root.glob('mistrzowie-*') if p.is_file() and p.suffix in ('.json','.txt')
              and p.name not in ('mistrzowie-ci.txt','mistrzowie-limit-miasta.txt','mistrzowie-swiat-przywrocony.txt','mistrzowie-grass-key.txt')]
    if stage == 'data':
        paths.extend(['BraxContentBuild/base','BraxContentBuild/dane'])
    for name in paths:
        require((root/name).exists() and not (root/name).is_symlink(), 'invalid input: '+name)
    settings = root/'ProjectSettings/ProjectSettings.asset'
    if settings.exists():
        require(not re.search(rb'(?im)^\s*(?:AndroidKeystorePass|AndroidKeyaliasPass):[ \t]*[^ \t\r\n]+',settings.read_bytes()), 'password in settings')
    return sorted(paths)


def index_mac(doc):
    key = os.environ['KLUCZ'].encode()
    require(key, 'empty checkpoint secret')
    return hmac.new(key, b'BRAXHORN-MM-20261217\0'+canon(doc), hashlib.sha256).hexdigest()


def chain():
    # 18.12.2026 (owner: "jak padnie, to od ostatniego zapisanego miejsca, z poprawkami"): the saved
    # stages belong to the GAME commit chosen once per run by job mm-zapisy (MM_ZAPISY), not to the
    # commit of the workflow. A fix of the pipeline only (workflow, ci_*.py, tests: tylko_workflow)
    # continues from the last saved stage; any change of the game starts its own chain, so nothing
    # new can be missing from the APK.
    key = os.environ['MM_ZAPISY']
    require(re.fullmatch('[0-9a-f]{40}', key), 'bad save chain')
    return key


def identity():
    source = os.environ['SOURCE_SHA']
    key = chain()
    require(source == key, 'bad SHA')
    # 'workflow' keeps the field of the saves signed before 18.12 (there it equalled the game commit).
    return dict(source=source, workflow=key, unity=UNITY, repository=os.environ['GITHUB_REPOSITORY'])


# #132 imported the same assets. #133 changed only CI, then a planning
# document was added. The permitted deltas are applied BEFORE the
# first city process. Never mix the two chains' city, data or APK checkpoints.
IMPORT_132 = '4d90c466059b1e8c91ce069a6c3f06a55493159d'
FALA_EDITOR = Path('Assets/Editor/Mistrzowie/BraxBarFala.cs')
FALA_OLD = 'd523a9a3dd944849b0cb1ff89b6a3d81b0e94226cc2bb4d9f5e1e2d15139204e'
FALA_FIX = '05e4e2627aba0d9ea16c9c6a04422200c2d991887b2128828527b18f95a8fc58'
FALA_COL = 'acac526c008ed01130222e087df144995dcf9ec45716a4389b3160eb5170b99e'
# 22.12.2026 (#136): glTFast could not read five models of that import. modele_mm127 rewrites only those files; Unity then
# imports them again by itself. The script and its one call are pinned, so the reused import equals a fresh one.
MODELE = 'unity-tools/mistrzowie/modele_mm127.py'
MODELE_SHA = 'f3975a7a46d098556b5d3537db194967827b2df9ef89b03b3ec675734f970d42'
MONTAZ = 'unity-tools/mistrzowie/montaz_wlasciciela.py'
MONTAZ_SHA = 'b7aaafdd760cfb7c7ab3ea297ffe66c9fd828b435798bf9bb44f3a19b4828fab'
MODELE_132 = {
    'Aquapark.glb': dict(webp=6, mapy=0, uv=0, korzen=0), 'Fala.glb': dict(webp=0, mapy=7, uv=0, korzen=0),
    'Stacja.glb': dict(webp=0, mapy=0, uv=0, korzen=1), 'Sklep.glb': dict(webp=0, mapy=0, uv=2, korzen=0),
    'Tankowanie.glb': dict(webp=0, mapy=0, uv=1, korzen=0)}
# Files that never reach Unity.
SINCE_132 = {'.github/workflows/mistrzowie-apk.yml', 'docs/mistrzowie/WDROZENIA_MM127.md',
             'docs/mistrzowie/MODELE_I_BUILD_KROK_PO_KROKU.md',
             'unity-tools/mistrzowie/ci_machines.py', 'unity-tools/mistrzowie/test_ci_machines.py',
             'unity-tools/mistrzowie/test_modele_mm127.py'}


def read_index(path, stage, *, from_132=False):
    body = json.loads(path.read_text())
    sig = body.pop('signature')
    require(hmac.compare_digest(sig,index_mac(body)), 'index signature')
    require(type(body['complete']) is bool and re.fullmatch(r'[0-9]+-[0-9]+',body['run']),'invalid state')
    expected = identity()
    if from_132:
        require(stage == 'import', 'only an import can be reused')
        expected.update(source=IMPORT_132, workflow=IMPORT_132)
    require(body['identity'] == expected and body['stage'] == stage and body['parts'], 'wrong index')
    for i, p in enumerate(body['parts']):
        require(p['name'] == f"{stage}-{body['run']}-{i:04d}.enc" and re.fullmatch('[0-9a-f]{64}',p['hash'])
                and int(p['size'])>0, 'wrong part')
    return body


class Remote:
    def __init__(self, *, from_132=False):
        self.repo = os.environ['GITHUB_REPOSITORY']
        self.sha = IMPORT_132 if from_132 else chain()
        self.tag = 'mistrzowie-etapy-'+self.sha
        self.tmp = Path(os.environ['RUNNER_TEMP']) / ('mm-import-132' if from_132 else 'mm-stream')
        self.tmp.mkdir(exist_ok=True)

    def list(self, create=False):
        if create:
            try:
                gh('release','view',self.tag,'--repo',self.repo,'--json','tagName')
            except sp.CalledProcessError:
                # #135, 22.12.2026: with --target on the game commit GitHub answers 403 as soon as a later commit is the
                # branch head and the two differ in a workflow file (the job's token has no 'workflows' permission). The
                # tag's name holds the game commit; the tag itself stands on the default branch, as mistrzowie-world-cache.
                gh('release','create',self.tag,'--repo',self.repo,'--prerelease',
                   '--title','Miasto Mistrzów · zaszyfrowane etapy '+self.sha[:7],
                   '--notes','Zaszyfrowane zapisy do wznowienia. Pliki techniczne, nie instalator.')
        rid=gh('api',f'repos/{self.repo}/releases/tags/{self.tag}','--jq','.id').strip()
        require(rid.isdigit(),'missing release id')
        rows=gh('api','--paginate',f'repos/{self.repo}/releases/{rid}/assets?per_page=100',
                '--jq','.[] | select(.state=="uploaded") | [.name, .size, (.digest // "-")] | @tsv')
        self.assets={}
        for row in rows.splitlines():
            name,size,digest=row.split(chr(9))
            self.assets[name]=(int(size),digest)
        return set(self.assets)

    def check(self, parts):
        self.list()
        for p in parts:
            require(self.assets.get(p['name']) == (p['size'],'sha256:'+p['hash']), 'unverified remote '+p['name'])

    def upload(self, path):
        for attempt in range(3):
            try:
                gh('release','upload',self.tag,'--repo',self.repo,str(path))
                return
            except sp.CalledProcessError:
                time.sleep(5*(attempt+1))
                if path.name in self.list():
                    self.check([dict(name=path.name,size=path.stat().st_size,hash=sha_file(path))])
                    return
                if attempt==2:
                    raise

    def download(self, name):
        require(re.fullmatch('[a-z0-9.-]+',name) and not name.startswith('.'), 'bad filename')
        dest=self.tmp/name
        if not dest.exists():
            for attempt in range(3):
                try:
                    gh('release','download',self.tag,'--repo',self.repo,'-p',name,'-D',str(self.tmp))
                    break
                except sp.CalledProcessError:
                    dest.unlink(missing_ok=True)
                    if attempt==2:
                        raise
                    time.sleep(5*(attempt+1))
        return dest


def publish(remote, root, stage, complete):
    paths = inputs(root,stage)
    run_id = os.environ['GITHUB_RUN_ID']+'-'+os.environ['GITHUB_RUN_ATTEMPT']
    require(re.fullmatch(r'[0-9]+-[0-9]+',run_id),'invalid run')
    doc=dict(stage=stage,identity=identity(),complete=complete,run=run_id,parts=[])
    # Pipeline failure must not publish a manifest. Only one encrypted chunk on disk.
    # 19.12.2026: Library/BuildCache (the content build's cache) only speeds up a rebuild; saved, it made every
    # later machine restore gigabytes it never reads (DoNotBuildWithPlayer), next to an already full disk (#125).
    cmd=['bash','-eo','pipefail','-c',"""
    tar --exclude=Library/Bee --exclude=Library/Il2cppBuildCache --exclude=Library/BuildCache \
        --exclude='*.keystore' --exclude='*.keystore.pass' --exclude='*.jks' \
        -cf - -- "$@" | zstd -q -T2 -1 | openssl enc -aes-256-cbc -pbkdf2 -salt -pass env:KLUCZ
    """,'pack',*paths]
    with sp.Popen(cmd,cwd=root,stdout=sp.PIPE) as pipe:
        with pipe.stdout as stream:
            while True:
                name=f'{stage}-{run_id}-{len(doc["parts"]):04d}.enc'
                path=remote.tmp/name
                limit=int(os.getenv('MM_PART_BYTES',str(1536*1024*1024)))
                require(0<limit<2**31, 'chunk limit')
                digest=hashlib.sha256()
                with path.open('wb') as dst:
                    while limit:
                        chunk=stream.read(min(limit,4*1024*1024))
                        if not chunk: break
                        dst.write(chunk)
                        digest.update(chunk)
                        limit-=len(chunk)
                size=path.stat().st_size
                if not size:
                    path.unlink()
                    break
                remote.upload(path)
                doc['parts'].append(dict(name=name,hash=digest.hexdigest(),size=size))
                path.unlink()
                print('BRAX_MM_PART',stage,len(doc['parts']),size,flush=True)
        require(pipe.wait()==0 and doc['parts'], 'stream failed')
    remote.check(doc['parts'])
    doc['signature']=index_mac(doc)
    path=remote.tmp/index_name(stage)
    path.write_bytes(canon(doc))
    remote.upload(path)
    path.unlink()
    # Re-read the signed commit record from the service, never from the local spool.
    read_index(remote.download(index_name(stage)),stage)
    print('BRAX_MM_SAVED',stage,'bytes',sum(p['size'] for p in doc['parts']), 'complete',complete)


def restore(remote,root,stage,*,from_132=False):
    doc=read_index(remote.download(index_name(stage)),stage,from_132=from_132)
    for name in ('Assets','ProjectSettings','Packages','Library','BraxContentBuild'):
        require(not (root/name).exists(), 'restore requires empty project: '+name)
    root.mkdir(exist_ok=True)
    with sp.Popen(['bash','-eo','pipefail','-c',
        'openssl enc -d -aes-256-cbc -pbkdf2 -pass env:KLUCZ | zstd -qd | tar -xf - --no-same-owner'],
        cwd=root,stdin=sp.PIPE) as pipe:
        with pipe.stdin as stream:
            for part in doc['parts']:
                p=remote.download(part['name'])
                require(p.stat().st_size==part['size'] and sha_file(p)==part['hash'],'corrupt '+part['name'])
                with p.open('rb') as src:
                    shutil.copyfileobj(src,stream,4*1024*1024)
                p.unlink()
        require(pipe.wait()==0,'restore pipeline')
    require(verify(root,stage,doc['identity']['source']) == doc['complete'], 'wrong completion state')
    print('BRAX_MM_RESTORED',stage,doc['complete'],flush=True)
    return doc


def previous(stage,names):
    if stage == 'player':
        for item in ('city4','city3','city2','city'):
            if item+'.json' in names:
                return item
        raise RuntimeError('missing city')
    return STAGES[STAGES.index(stage)-1]


def fala_fix(repo):
    if repo != 'wawerpatryk89-sketch/braxhorn-city':
        return None
    source = identity()['source']
    # Everything that differs from the imported commit, not only the last commit. One other file = a fresh import.
    diff = json.loads(gh('api', f'repos/{repo}/compare/{IMPORT_132}...{source}'))
    require(diff['merge_base_commit']['sha'] == diff['base_commit']['sha'], 'unexpected comparison')
    files = {f['filename']: f['status'] for f in diff['files']}
    path = 'unity-city/' + FALA_EDITOR.as_posix()
    game = {path: 'modified', MODELE: 'added', MONTAZ: 'modified'}
    if diff['status'] != 'ahead' or {k: v for k, v in files.items() if k not in SINCE_132} != game:
        return None
    def at_source(name):
        return gh('api', '-H', 'Accept: application/vnd.github.raw+json',
                  f'repos/{repo}/contents/{name}?ref={source}').encode()
    for name, digest in ((MODELE, MODELE_SHA), (MONTAZ, MONTAZ_SHA)):
        require(hashlib.sha256(at_source(name)).hexdigest() == digest, 'unexpected '+name)
    fix = at_source(path)
    require(hashlib.sha256(fix).hexdigest() == FALA_FIX, 'unexpected FALA patch')
    return fix


def models_fix():
    """The five MM127 models of import #132, rewritten as a fresh import gets them from montaz_wlasciciela."""
    require(sha_file(HERE/Path(MODELE).name) == MODELE_SHA, 'wrong model script')
    import modele_mm127
    done = {Path(k).name: v for k, v in modele_mm127.prepare(PROJECT).items()}
    require(done == MODELE_132, 'models of #132 not repaired as tested: '+json.dumps(done))


def resume_import_132(stage, fix):
    old = Remote(from_132=True)
    if stage == 'import':
        # Setup on this machine has already checked the current sources.
        # Verify all signed parts in place, without publishing a fictitious import.
        doc = read_index(old.download('import.json'), 'import', from_132=True)
        require(doc['complete'], 'unfinished import #132')
        old.check(doc['parts'])
        out('saved','true')
        out('complete','true')
        print('BRAX_MM_VERIFIED_IMPORT_132', len(doc['parts']), flush=True)
        return
    require(stage == 'city', 'wrong stage for import #132')
    restore(old, PROJECT, 'import', from_132=True)
    for name in ('mistrzowie-postep.json', 'mistrzowie-czesc-1.json', 'mistrzowie-swiat-gotowy.txt'):
        require(not (PROJECT/name).exists(), 'not a clean import: '+name)
    editor = PROJECT/FALA_EDITOR
    require(sha_file(editor) == FALA_OLD and hashlib.sha256(fix).hexdigest() == FALA_FIX, 'wrong FALA editor')
    require(sha_file(PROJECT/'Assets/Braxhorn/BarFala/COL.glb') == FALA_COL, 'wrong FALA collision mesh')
    editor.write_bytes(fix)
    require(sha_file(editor) == FALA_FIX, 'failed to install FALA editor')
    models_fix()
    for marker in ('mistrzowie.source-commit','mistrzowie-import-gotowy.txt'):
        (PROJECT/marker).write_text(chain()+'\n')
    verify(PROJECT,'import',chain())
    out('saved','false')
    print('BRAX_MM_FALA_EDITOR_APPLIED', IMPORT_132, '->', chain(), flush=True)


def prepare(stage,remote):
    names=remote.list(create=stage=='import')
    if stage=='delivery':
        require(restore(remote,PROJECT,'data')['complete'],'incomplete delivery')
        out('saved','false')
        return
    if index_name(stage) in names:
        doc=read_index(remote.download(index_name(stage)),stage)
        remote.check(doc['parts'])
        require(stage!='city4' or doc['complete'], 'city checkpoint requires further continuation')
        out('saved','true')
        out('complete',str(doc['complete']).lower())
        print('BRAX_MM_ALREADY_SAVED',stage)
        return
    if stage in ('import','city') and 'import.json' not in names:
        fix = fala_fix(remote.repo)
        if fix is not None:
            return resume_import_132(stage, fix)
    out('saved','false')
    if stage != 'import':
        prior=previous(stage,names)
        require(index_name(prior) in names,'missing checkpoint '+prior)
        doc=restore(remote,PROJECT,prior)
        require(doc['complete']==(stage not in ('city2','city3','city4')), 'wrong prior state')
    if stage in ('shadows','grass'):
        temp=Path(os.environ['RUNNER_TEMP'])
        digest=sha_file(remote.tmp/index_name(prior))
        (temp/'mm-part1-digest').write_text(digest+'\n')
        script=(HERE/'ci_phase_store.sh').read_text()
        # The pinned script stays byte-identical; only this run's copy keys its batches by the save chain.
        for before,after in [('tag=mistrzowie-world-cache','tag='+remote.tag),
                             ('stem="mm-phase-$GITHUB_SHA-$base"','stem="mm-phase-'+chain()+'-$base"')]:
            require(script.count(before)==1,'phase store mismatch: '+before)
            script=script.replace(before,after)
        (temp/'mm-phases.sh').write_text(script)
        (temp/'mm-phases').mkdir(exist_ok=True)
        restore_batch(temp,'shadow' if stage=='shadows' else 'grass',names,
                      'mm-phase-'+chain()+'-'+digest,remote.tag,remote.repo)
    if stage in ('data','android'):
        (PROJECT/'mistrzowie-swiat-przywrocony.txt').write_text(identity()['source']+'\n')


# The import checkpoint contains both the original images and the previous
# editor's Library. Verifying the archive cannot tell us what LoadAssetAtPath
# will return after Unity opens that Library on a different machine (#132).
# Limit the check to the city's 2D maps. Never touch panoramas or cubemaps.
CITY_MAP_DIRS = (
    'Mistrzowie/Wawer/Zespol',
    'Source/Mistrzowie/CasinoT11/PrivateClub/Voice',
    'Source/Mistrzowie/Sedziowie/A1', 'Source/Mistrzowie/Sedziowie/A2',
    'Source/Mistrzowie/Arena2Premium', 'Source/Mistrzowie/QuadPark/MX',
    'Braxhorn/Komisariat', 'Braxhorn/WiezeV10', 'Braxhorn/IsolaV2/FX',
    'Braxhorn/DebyMM/textures', 'Braxhorn/Prestige/Resources/ImperialVIP',
    'Braxhorn/Riva/Unity/Resources/Riva',
    'Braxhorn/YachtClub/BraxhornYacht/Resources/BHYacht/Ekrany',
    'Braxhorn/YachtClub/BraxhornYacht/Resources/BHYacht/Fotografie',
    # 22.12.2026: a .meta with nothing but its GUID is imported as a Cubemap (#133: all 152 such maps listed above), so
    # LoadAssetAtPath<Texture2D> returns null. test_no_bare_meta_is_left_out compares this list with the repository.
    'Braxhorn/Flora32/Textures', 'Source/Mistrzowie/Arena2Flora/Textures',
    'Source/Mistrzowie/CasinoT11/Salon/Flora/Textures', 'Source/Mistrzowie/WawerFlora', 'Source/Mistrzowie/Flagi',
)
# The treadmill stood switched off in #124 only because its screen came back as a Cubemap.
CITY_MAP_FILES = ('Mistrzowie/BraxhornTreadmillScreen.jpg', 'Kickboxing/Textures/MuralPaint.jpg')
CITY_ENTRY = '    public static void BuildAndroid() => BuildInternal(true);'
CITY_EDITOR = Path('Assets/Editor/Mistrzowie/BraxChampionsBuild.cs')
CITY_LIST = 'mm-restored-maps.lst'
CITY_OK = 'mm-restored-maps.ok'


def city_maps(project):
    # Include the required cast maps even if a transfer lost an entire folder.
    paths = {f'Assets/Mistrzowie/Wawer/Zespol/{key}{i}.png' for key in 'TF' for i in range(7)}
    paths.update(f'Assets/Source/Mistrzowie/Sedziowie/A{i}/{key}.png'
                 for i in (1, 2) for key in ('Color', 'Normal'))
    paths.update(f'Assets/Source/Mistrzowie/CasinoT11/PrivateClub/Voice/B2_Face_{i:02d}.png'
                 for i in range(1, 5))
    for folder in CITY_MAP_DIRS:
        for file in (project/'Assets'/folder).glob('*'):
            if file.suffix == '.meta':
                file = file.with_suffix('')
            if file.suffix.lower() in ('.jpg', '.jpeg', '.png', '.tga'):
                paths.add(file.relative_to(project).as_posix())
    paths.update('Assets/'+file for file in CITY_MAP_FILES if (project/'Assets'/file).exists())
    return sorted(paths)


# As in ci_stages_editor, instrument only the disposable runner copy. This
# runs in the actual Android editor, before BuildInternal generates anything.
# Keep valid imports untouched. Rebuild a bad artifact once from its original
# bytes, preserving the GUID, normal maps, colour space and platform settings.
CITY_CHECK = r'''    static void CheckRestoredMaps()
    {
        var errors = new List<string>();
        int checkedMaps = 0, repaired = 0, warnings = 0;
        foreach (string path in File.ReadAllLines("mm-restored-maps.lst"))
        {
            ++checkedMaps;
            // Kasyno() requires all seven actors. Other assets retain their own
            // generator's validation rules. A changed GUID is never safe to save.
            bool required = path.StartsWith("Assets/Mistrzowie/Wawer/Zespol/", StringComparison.Ordinal);
            try
            {
                if (!File.Exists(path) || !File.Exists(path + ".meta"))
                    throw new FileNotFoundException("source or metadata missing");
                var guid = File.ReadLines(path + ".meta").FirstOrDefault(s => s.StartsWith("guid: "))?.Substring(6).Trim();
                if (guid == null || guid.Length != 32) throw new InvalidDataException("invalid metadata GUID");
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp && AssetDatabase.AssetPathToGUID(path) == guid && imp.textureShape == TextureImporterShape.Texture2D &&
                    AssetDatabase.LoadAssetAtPath<Texture2D>(path)) continue;

                var before = AssetDatabase.GetMainAssetTypeAtPath(path);
                Debug.Log("BRAX_MM_MAP_REIMPORT " + path + " main=" + (before?.Name ?? "null")
                    + " importer=" + (imp ? imp.textureType + "/" + imp.textureShape : "null")
                    + " bytes=" + new FileInfo(path).Length);
                if (imp)
                {
                    if (imp.textureType != TextureImporterType.NormalMap)
                        imp.textureType = TextureImporterType.Default;
                    imp.textureShape = TextureImporterShape.Texture2D;
                    AssetDatabase.WriteImportSettingsIfDirty(path);
                }
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (AssetDatabase.AssetPathToGUID(path) != guid)
                {
                    required = true;
                    throw new InvalidDataException("GUID changed");
                }
                if (!imp || imp.textureShape != TextureImporterShape.Texture2D ||
                    !AssetDatabase.LoadAssetAtPath<Texture2D>(path))
                    throw new InvalidDataException("expected Texture2D, got " +
                        (AssetDatabase.GetMainAssetTypeAtPath(path)?.Name ?? "null"));
                ++repaired;
            }
            catch (Exception ex)
            {
                string issue = path + " | " + ex.Message;
                if (required) errors.Add(issue);
                else { ++warnings; BraxBuildQuality.Warn("BRAX_MM_MAP DO POPRAWKI " + issue); }
            }
        }
        Debug.Log("BRAX_MM_MAPS checked=" + checkedMaps + " repaired=" + repaired
            + " warnings=" + warnings + " errors=" + errors.Count);
        CheckRestoredModels(errors);
        if (checkedMaps == 0 || errors.Count != 0)
            throw new InvalidDataException("BRAX_MM_MAPS " + string.Join("\n", errors));
        File.WriteAllText("mm-restored-maps.ok", checkedMaps.ToString());
    }

    // The models of the hard steps that follow (FALA ... hospital, MMA, patrol): their own conditions, read in the first
    // minutes and reported all at once. Nothing is skipped, replaced or removed here; the steps keep their checks.
    static void CheckRestoredModels(List<string> errors)
    {
        const string H4 = "Assets/Braxhorn/H4/Model/BRAXHORN_H4.bxh4", P4 = "Assets/Braxhorn/P4/BRAXHORN_P4.bxp4",
            Mma = "Assets/Mistrzowie/MMA/BRAXHORN.bxmma", Pano = "Assets/Braxhorn/PanoramaV2/PanoramaV2.glb",
            Aqua = "Assets/Braxhorn/AquaparkV10/Aquapark.glb", Fuel = "Assets/Braxhorn/StacjaV5/", Office = "Assets/Braxhorn/BiuraMM127/";
        int before = errors.Count, repaired = 0;
        var loaded = new HashSet<string>();
        foreach (string path in new[] { H4, P4, Mma, Pano, Aqua, Fuel + "Stacja.glb", Fuel + "Sklep.glb", Fuel + "Tankowanie.glb",
            Office + "BiuroEwa.glb", Office + "AgentEwa.glb" })
        {
            try
            {
                if (!File.Exists(path)) throw new FileNotFoundException("source missing");
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
                {
                    // #132 imported H4 and P4 before their .wav files. Both importers then store an empty asset and no later
                    // process imports it again. The sounds are in the Library now: import the same file once more.
                    Debug.Log("BRAX_MM_MODEL_REIMPORT " + path);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                    if (!AssetDatabase.LoadAssetAtPath<GameObject>(path)) throw new InvalidDataException("no model after a second import");
                    ++repaired;
                }
                loaded.Add(path);
            }
            catch (Exception ex) { errors.Add(path + " | " + ex.Message); }
        }
        // glTFast keeps a model with errors (a lost texture, a wrong UV set) and says only "see inspector". Read them here.
        const string Bar = "Assets/Braxhorn/BarFala/Fala.glb";
        foreach (string path in new[] { Bar, Pano, Aqua, Fuel + "Stacja.glb", Fuel + "Sklep.glb", Fuel + "Tankowanie.glb",
            Office + "BiuroEwa.glb", Office + "AgentEwa.glb" })
        {
            var importer = AssetImporter.GetAtPath(path);
            var report = importer ? new SerializedObject(importer).FindProperty("reportItems") : null;
            if (report == null) { errors.Add(path + " | no import report"); continue; }
            for (int i = 0; i < report.arraySize; i++)
            {
                var item = report.GetArrayElementAtIndex(i);
                if (item.FindPropertyRelative("type").intValue != (int)LogType.Error) continue;
                var words = item.FindPropertyRelative("messages");
                errors.Add(path + " | glTF error " + item.FindPropertyRelative("code").intValue + " " +
                    string.Join(" ", Enumerable.Range(0, words.arraySize).Select(k => words.GetArrayElementAtIndex(k).stringValue)));
            }
        }
        void Check(string id, Action test)
        {
            var known = new HashSet<GameObject>(EditorSceneManager.GetActiveScene().GetRootGameObjects());
            try { test(); }
            catch (Exception ex) { errors.Add(id + " | " + ex.Message); }
            foreach (var left in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (!known.Contains(left)) UnityEngine.Object.DestroyImmediate(left);
        }
        void Need(bool ok, string what) { if (!ok) throw new InvalidDataException(what); }
        AnimationClip[] Clips(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Where(c => c.length > 0 && !c.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
        void Clip(string path, float seconds)
        {
            var clips = Clips(path);
            Need(clips.Length == 1 && clips[0].length >= seconds, "clips " + string.Join(", ", clips.Select(c => c.length)) + ", need one of " + seconds + " s");
        }
        GameObject Prefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Transform Stand(string path, Transform site) => BraxNabrzezeMM127.Model(path, site);

        if (loaded.Contains(H4)) Check("H4", () => Need(Prefab(H4).GetComponent<Braxhorn.H4.H4Rig>() && Prefab(H4).GetComponent<Braxhorn.H4.H4Service>(), "no H4Rig / H4Service"));
        if (loaded.Contains(P4)) Check("P4", () =>
        {
            var p = Prefab(P4).GetComponent<Braxhorn.P4.P4Patrol>();
            Need(p && p.wail && p.yelp && p.unlatch && p.latch && p.wheels.Length == 4 && p.doors.Length == 4, "sounds, wheels or doors");
        });
        if (loaded.Contains(Mma)) Check("MMA", () => Need(Prefab(Mma).GetComponent<BraxMmaAcademy>(), "no BraxMmaAcademy"));
        Check("FALA", BraxBarFala.Zbuduj);
        Check("FALA textures", () => Need(Prefab(Bar).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
            .Where(m => m).SelectMany(m => m.GetTexturePropertyNames().Select(n => m.GetTexture(n))).Where(t => t).Distinct().Count() >= 7, "fewer than 7"));
        if (loaded.Contains(Pano)) Check("Panorama V2", () =>
        {
            Clip(Pano, 0f);
            var site = new GameObject("MM check");
            var names = Stand(Pano, site.transform).GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh).Select(f => f.name).ToArray();
            var b = BraxNabrzezeMM127.Obrys(site);
            Need(Mathf.Abs(b.min.x - 620f) <= 1f && Mathf.Abs(b.max.x - 900f) <= 1f && b.min.z >= -186f && b.max.z <= -158f && b.max.y >= 14f, "position " + b);
            Need(names.Any(n => n.Contains("Tafle barierek")) && names.Any(n => n.Contains("Podłoga")) &&
                names.Any(n => n.StartsWith("06 ") && n.Contains("Deski")), "glass, floors or stairs");
        });
        if (loaded.Contains(Aqua)) Check("Aquapark V10", () =>
        {
            Clip(Aqua, 0f);
            foreach (string data in new[] { "solid.bytes", "water.bytes" })
                Need(AssetDatabase.LoadAssetAtPath<TextAsset>(Path.GetDirectoryName(Aqua) + "/" + data), data);
            Need(BitConverter.ToInt32(AssetDatabase.LoadAssetAtPath<TextAsset>(Path.GetDirectoryName(Aqua) + "/solid.bytes").bytes, 0) >= 447, "447 solids");
            var site = new GameObject("MM check");
            Stand(Aqua, site.transform);
            var b = BraxNabrzezeMM127.Obrys(site);
            Need(b.min.x <= 552 && b.max.x >= 818 && b.min.z <= 113 && b.max.z >= 405 && b.max.y >= 30, "position " + b);
        });
        if (new[] { "Stacja", "Sklep", "Tankowanie" }.All(n => loaded.Contains(Fuel + n + ".glb"))) Check("Z330 V5", () =>
        {
            Clip(Fuel + "Sklep.glb", 35.8f);
            Clip(Fuel + "Tankowanie.glb", 17.8f);
            var site = new GameObject("MM check");
            site.transform.position = BraxChampionsStacjaPaliw.Poczatek;
            var st = site.AddComponent<Braxhorn.Paliwa.BraxhornStation>();
            st.budynek = Stand(Fuel + "Stacja.glb", site.transform);
            Stand(Fuel + "Sklep.glb", site.transform);
            Stand(Fuel + "Tankowanie.glb", site.transform);
            st.Przygotuj();
            Need(st.enabled && st.Komplet(), "points, scale or axes");
            Need(Vector3.Distance(st.Punkt("Wjazd").position, BraxChampionsStacjaPaliw.Poczatek + Vector3.right * 39.25f) <= .03f &&
                Vector3.Distance(st.Punkt("Wyjazd").position, BraxChampionsStacjaPaliw.Poczatek + Vector3.right * 5.25f) <= .03f, "driveways");
            Need(st.budynek.GetComponentsInChildren<BoxCollider>(true).Count(c => c.enabled && c.name.StartsWith("COL_")) == 98, "98 solids");
            Need(site.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(s => s.sharedMesh && s.sharedMesh.blendShapeCount >= 14) >= 3, "staff faces");
        });
        if (loaded.Contains(Office + "AgentEwa.glb")) Check("T12 Ewa", () =>
        {
            Clip(Office + "AgentEwa.glb", 0f);
            Need(Prefab(Office + "AgentEwa.glb").GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(s => s.sharedMesh && s.sharedMesh.blendShapeCount >= 37), "face");
        });
        Debug.Log("BRAX_MM_MODELS repaired=" + repaired + " errors=" + (errors.Count - before));
        EditorUtility.UnloadUnusedAssetsImmediate();
    }
    public static void BuildAndroid() { CheckRestoredMaps(); BuildInternal(true); }'''


def city_check(project, install):
    editor = project / CITY_EDITOR
    listing = project / CITY_LIST
    receipt = project / CITY_OK
    original, probe = CITY_ENTRY.encode(), CITY_CHECK.encode()
    data = editor.read_bytes()
    before, after = (original, probe) if install else (probe, original)
    require(data.count(before) == 1 and after not in data, 'unexpected city entry point')
    if install:
        require(not listing.exists() and not receipt.exists(), 'stale city map check')
        paths = city_maps(project)
        listing.write_text('\n'.join(paths) + '\n', encoding='utf-8')
        print('BRAX_MM_RESTORED_MAPS', len(paths))
    else:
        require(receipt.is_file() and listing.is_file() and
                receipt.read_text() == str(len(listing.read_text(encoding='utf-8').splitlines())),
                'missing or incomplete Unity map check')
        receipt.unlink()
        listing.unlink()
    editor.write_bytes(data.replace(before, after, 1))


# 22.12.2026 (#138). Two kinds of edits of the runner's copy of the editor scripts, each only on the exact text it was
# written for:
#  FIXES stay in the saves. AssetDatabase.CreateAsset renames the object to its file, and Arena 2 then compared the new
#  name with the model's own, which stopped #138. The source file gets the same change with the next change of the game;
#  there the text is already new and nothing is done.
#  COLLECT is taken out before a save. A hard object that failed twice (BraxMontazMM.Jeden, its half already removed) no
#  longer hides the ones after it: the city goes on, the step stays undone and the build still stops with every missing
#  object by name. The same for the checks at the end of the city and of the reopened scene.
#  #139 stood complete and its two hours were lost to one of those checks, so save() now keeps such a city (as unfinished)
#  before it stops the build: the next one goes on from it.
ARENA2_EDITOR = Path('Assets/Editor/Mistrzowie/BraxArena2Blender.cs')
MONTAZ_EDITOR = Path('Assets/Editor/Mistrzowie/BraxMontazMM.cs')
RESCUE_EDITOR = Path('Assets/Editor/Mistrzowie/BraxPromenadaRatownictwo.cs')
BEACH_EDITOR = Path('Assets/Editor/Mistrzowie/BraxChampionsBeachFurnishings.cs')
FIXES = [
    (ARENA2_EDITOR, '''Material[] paleta, int nr, out Material[] materialy)
    {
        var m=new Mesh{name=Tekst(r)};
''', '''Material[] paleta, int nr, out string nazwa, out Material[] materialy)
    {
        // CreateAsset zmienia nazwę siatki na nazwę pliku, dlatego nazwa z modelu wraca osobno.
        nazwa=Tekst(r);
        var m=new Mesh{name=nazwa};
'''),
    (ARENA2_EDITOR, 'var mesh=Czytaj(r,paleta,i,out var mats);', 'var mesh=Czytaj(r,paleta,i,out string nazwa,out var mats);'),
    (ARENA2_EDITOR, 'if(mesh.name!=new[]{"Model_Welur"', 'if(nazwa!=new[]{"Model_Welur"'),
    (ARENA2_EDITOR, 'var go=Nowy(t,mesh.name).gameObject;', 'var go=Nowy(t,nazwa).gameObject;'),
    # #139: the lifeguard R01 lay 1.5 m off his deck. A new city gets the upright tower, a saved one is put right in place.
    (RESCUE_EDITOR, '''    public static void Ratownictwo(Transform city,Transform wieza)
    {
''', '''    // lifeguard_tower.glb ma jeden korzeń obrócony o 90° wokół X, a glTFast oddaje go jako korzeń modelu. TransformPoint
    // liczył więc fotel R01 i schody w przewróconych osiach. Prosty rodzic w tym samym miejscu i skali, wieża się nie rusza.
    internal static Transform WiezaPion(Transform wieza)
    {
        if(Vector3.Dot(wieza.up,Vector3.up)>.999f)return wieza;
        var t=new GameObject(wieza.name).transform;
        t.SetParent(wieza.parent,false);
        t.SetPositionAndRotation(wieza.position,Quaternion.identity);
        t.localScale=wieza.localScale;
        wieza.SetParent(t,true);
        return t;
    }
    // Miasto zapisane przed tą poprawką: przestawia samo stanowisko R01 i dokłada kolizje schodów. Drugi raz nic nie robi.
    internal static void NaprawWieze(UnityEngine.SceneManagement.Scene scena)
    {
        var roots=scena.GetRootGameObjects();
        foreach(var s in roots.SelectMany(o=>o.GetComponentsInChildren<BraxStanowisko>(true)).Where(s=>s.wieza).ToArray())
        {
            var stara=s.wieza;
            var nowa=WiezaPion(stara);
            if(nowa==stara)continue;
            foreach(var a in roots.SelectMany(o=>o.GetComponentsInChildren<BraxAkcjaWodna>(true)))
                if(a.wieza==stara)a.wieza=nowa;
            s.wieza=nowa;
            s.Montuj();
            var kol=roots.SelectMany(o=>o.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t=>t.name=="R1 original lifeguard entrance and stair collisions");
            int n=kol && kol.childCount==0?BraxNabrzezeRatownik.Wejscie(nowa.gameObject,kol,out _):0;
            Debug.Log("MM_RATOWNICTWO wieża R01 w pionie, kolizje schodów "+n);
        }
    }
    public static void Ratownictwo(Transform city,Transform wieza)
    {
'''),
    (BEACH_EDITOR, '''        if(!tower)throw new InvalidOperationException("Cannot import original existing R1 lifeguard tower");
''', '''        if(!tower)throw new InvalidOperationException("Cannot import original existing R1 lifeguard tower");
        tower=BraxPromenadaMontaz.WiezaPion(tower.transform).gameObject;
'''),
    (CITY_EDITOR, '''            SprawdzPrzeniesienie(scene);
            if(!EditorSceneManager.SaveScene(scene))''', '''            BraxPromenadaMontaz.NaprawWieze(scene);
            SprawdzPrzeniesienie(scene);
            if(!EditorSceneManager.SaveScene(scene))'''),
]
CHECKS = ['BraxChampionsWilleDzialki.SprawdzPoWczytaniu(scene)', 'BraxMontazMM.Sprawdz(scene)', 'BraxOdbiorV7.SprawdzZapis(scene)',
          'BraxSluzbyMM.Sprawdz(scene,false)', 'BraxSluzbyMM.Sprawdz(scene,true)', 'BraxParkingH4.Sprawdz(scene)',
          'BraxPromenada12Montaz.Sprawdz(scene)', 'BraxNabrzezeMM127.Sprawdz(scene)', 'BraxChampionsAquapark.SprawdzV10(scene)',
          'BraxBiuraMM127.Sprawdz(scene)', 'BraxBarFala.Sprawdz(scene)', 'BraxZalogaMM127.Sprawdz(scene)',
          'BraxPromenadaMontaz.SprawdzGlosLuki(scene)', 'BraxPromenadaMontaz.SprawdzRatownikow(scene)']
CHECKS_CITY = CHECKS + ['BraxChampionsZOsiedla.SprawdzOsiedle(scene)', 'BraxChampionsWille.SprawdzKonsole(scene)',
                        'KontrolaJakosci(() => BraxSalonKolekcja.Sprawdz(scene))',
                        'BraxChampionsLasKladow.SprawdzMaterial(scene)', 'SprawdzPortITor(scene)']


def calls(names, indent, collected=False):
    return ''.join(indent+(f'BraxMontazMM.Zbierz("{c.split("(")[0]}",()=>{c});' if collected else c+';')+'\n' for c in names)


CITY_BROKEN = 'mm-braki.txt'               # written by Lista() below, read by save(); like the mark never in a save
COLLECT = [
    (MONTAZ_EDITOR, '''    internal static GameObject Jeden(string id, Action wstaw)
    {
''', '''    static readonly List<string> braki = new List<string>(), powody = new List<string>();
    internal static bool SaBraki => braki.Count > 0;
    static void Brak(string id, string powod) { braki.Add(id); powody.Add(powod); Debug.LogError("BRAX_MM_BLAD " + powod); }
    internal static void Zbierz(string co, Action kontrola)
    {
        try { kontrola(); }
        catch (Exception e) { Debug.LogException(e); Brak(co, co + " | " + e.GetType().Name + " " + e.Message); }
    }
    internal static void Koniec()
    {
        if (SaBraki) throw new InvalidDataException("BRAX_MM_BLAD " + braki.Count + " | " + string.Join(" | ", braki));
    }
    internal static void Lista()
    {
        if (SaBraki) File.WriteAllLines("mm-braki.txt", powody.Select(p => p.Replace('\\r', ' ').Replace('\\n', ' ')));
    }

    internal static GameObject Jeden(string id, Action wstaw)
    {
'''),
    (MONTAZ_EDITOR, '''        BraxChampionsPostep.Krok(klucz, () =>
''', '''        try { BraxChampionsPostep.Krok(klucz, () =>
'''),
    (MONTAZ_EDITOR, '''                {
                    BraxChampionsPostep.Zapisz(null, powod);
                    throw new InvalidDataException(powod);
''', '''                {
                    Brak(id, powod);
                    throw new InvalidDataException(powod);
'''),
    (MONTAZ_EDITOR, '''        }, true);
        var wynik''', '''        }, true); }
        catch (InvalidDataException) when (braki.Contains(id) && id != T11) { return null; }
        var wynik'''),
    (CITY_EDITOR, '''                BraxChampionsPostep.Oznacz("budynki");
''', '''                if(!BraxMontazMM.SaBraki)BraxChampionsPostep.Oznacz("budynki");
'''),
    (CITY_EDITOR, '''            SprawdzPrzeniesienie(scene);
            if(!EditorSceneManager.SaveScene(scene))''', '''            SprawdzPrzeniesienie(scene);
            BraxMontazMM.Lista();
            if(!EditorSceneManager.SaveScene(scene))'''),
    (CITY_EDITOR, '''    static void SprawdzPrzeniesienie(Scene scene)
    {
'''+calls(CHECKS_CITY, ' '*8), '''    static void SprawdzPrzeniesienie(Scene scene)
    {
'''+calls(CHECKS_CITY, ' '*8, True)),
    (CITY_EDITOR, calls(CHECKS, ' '*12), calls(CHECKS, ' '*12, True)+'            BraxMontazMM.Koniec();\n'),
]


# World stage only: these texts exist after ci_czesc2.patch, and the check meets the camera blockers for the first time here.
TEXTURE_EDITOR = Path('Assets/Editor/Mistrzowie/BraxChampionsTeksturyGlb.cs')
FIXES_WORLD = [
    # #140: BraxChampionsCameraShell (end of the shadows) hangs a collider under every wall and ceiling. The check counts the
    # parts and colliders of whole objects, so the academy (166) and the V10 towers looked broken with nothing missing.
    (CITY_EDITOR, '''    static void SplitIntoAreas(Report report)
    {
        SprawdzPrzeniesienie(SceneManager.GetActiveScene());
''', '''    // Blokady kamery dochodzą po cieniach. Na czas sprawdzenia stoją osobno, potem wracają na to samo miejsce.
    internal static int BezBlokadKamery(Scene scene, Action<Scene> sprawdz)
    {
        var schowek=new GameObject("blokady kamery na czas sprawdzenia").transform;
        var blokady=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshCollider>(true))
            .Where(c=>c.gameObject.layer==BraxChampionsCameraGuard.Layer && c.name=="MM | kamera | stropy i ściany")
            .Select(c=>(t:c.transform,rodzic:c.transform.parent,nr:c.transform.GetSiblingIndex())).ToArray();
        try
        {
            foreach(var b in blokady)b.t.SetParent(schowek,false);
            sprawdz(scene);
        }
        finally
        {
            foreach(var b in blokady){b.t.SetParent(b.rodzic,false);b.t.SetSiblingIndex(b.nr);}
            UnityEngine.Object.DestroyImmediate(schowek.gameObject);
        }
        Debug.Log("MM_CAMERA sprawdzenie bez blokad kamery "+blokady.Length);
        return blokady.Length;
    }

    static void SplitIntoAreas(Report report)
    {
        BezBlokadKamery(SceneManager.GetActiveScene(),SprawdzPrzeniesienie);
'''),
    # A .meta with the GUID alone imports as a cubemap, so not one image was ever swapped: 11 in #125, 296 (1.8 GB) in #140.
    (TEXTURE_EDITOR, '''        t.textureType = TextureImporterType.Default;
''', '''        t.textureType = TextureImporterType.Default;
        t.textureShape = TextureImporterShape.Texture2D;
'''),
    # Lamps, the boxing timer, paints: a script that holds a material changes it in the game through that reference.
    (TEXTURE_EDITOR, '''    /// <summary>Swaps the uncompressed .glb textures of the scene's renderers for compressed copies and saves the scene.
''', '''    static HashSet<Material> TrzymanePrzezSkrypty(Scene scene)
    {
        var res = new HashSet<Material>();
        foreach (var c in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)))
        {
            if (!c) continue;
            using var so = new SerializedObject(c);
            var it = so.GetIterator(); bool wejdz = true;
            while (it.Next(wejdz))
            {
                wejdz = true;
                if (it.propertyType == SerializedPropertyType.String) { wejdz = false; continue; }
                if (it.isArray && it.arraySize > 0)
                {
                    var e = it.GetArrayElementAtIndex(0).propertyType;
                    if (e != SerializedPropertyType.ObjectReference && e != SerializedPropertyType.Generic && e != SerializedPropertyType.ManagedReference) { wejdz = false; continue; }
                }
                if (it.propertyType == SerializedPropertyType.ObjectReference && it.type.Contains("Material>") && it.objectReferenceValue is Material m) res.Add(m);
            }
        }
        return res;
    }

    /// <summary>Swaps the uncompressed .glb textures of the scene's renderers for compressed copies and saves the scene.
'''),
    (TEXTURE_EDITOR, '''        var inspected = new HashSet<Material>();
''', '''        var inspected = TrzymanePrzezSkrypty(scene);
        Debug.Log("BRAX_GLB_TEXTURES materials held by scripts, left as they are: " + inspected.Count);
'''),
    # A material saved as a file of its own is renamed after the file; the game tells sand, lamps and lifts by the name.
    (TEXTURE_EDITOR, '''        var zapisane = new Dictionary<Material, Material>();
''', '''        string zbior = MatFolder + "/materialy_glb.mat";
        AssetDatabase.DeleteAsset(zbior);
        AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")), zbior);
        var zapisane = new Dictionary<Material, Material>();
'''),
    (TEXTURE_EDITOR, '''            string nazwa = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string g, out long lid) ? g + "_" + lid.ToString("x") : Guid.NewGuid().ToString("N");
            BraxZapisAssetu.Utworz(kv.Value, MatFolder + "/" + nazwa + ".mat");
''', '''            AssetDatabase.AddObjectToAsset(kv.Value, zbior);
'''),
]


# Data stage only. #141 packed the whole city with less than 1 GB of disk left, then had no room for the third data file: the
# pack cache still held the raw files (~16 GB) and a second copy of every bundle. PurgeCache waits for its own background work.
CONTENT_EDITOR = Path('Assets/Editor/Updates/BraxContentBuild.cs')
GLB_EDITOR = Path('Assets/Editor/Mistrzowie/BraxChampionsGlbOsobno.cs')
FIXES_DATA = [
    (CONTENT_EDITOR, '''        AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
        Check(result);
''', '''        AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
        Check(result);
        // Paczki leżą już w Output. Pamięć podręczna pakowania trzyma drugi raz to samo i zabiera miejsce plikom danych.
        try { UnityEditor.Build.Pipeline.Utilities.BuildCache.PurgeCache(false); Debug.Log("BRAX_CONTENT_CACHE usunięta"); }
        catch (Exception e) { Debug.LogWarning("BRAX_CONTENT_CACHE została: " + e.Message); }
'''),
    # 24.12.2026 (owner: "wyrzuca mnie z gry z powodu pamięci RAM"): what the memory of the phone is spent on, measured in the
    # data files of #142. A shader of a package was no entry of its own, so every bundle that used it held a whole copy:
    # glTF/PbrMetallicRoughness 47 times, 215 MB unpacked. SBP keeps every variant its materials use (GenerateBundleMaps).
    (CONTENT_EDITOR, '''            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || scenes.Contains(path) ||
''', '''            bool shaderPakietu = path.StartsWith("Packages/", StringComparison.Ordinal) && path.EndsWith(".shader", StringComparison.Ordinal);
            if (!shaderPakietu && !path.StartsWith("Assets/", StringComparison.Ordinal) || scenes.Contains(path) ||
'''),
    # The data machine starts Unity four times, each with its memory empty: the world's checks (-braxKontrola), the memory step
    # (BraxChampionsPamiec.KrokSceny, KrokObrazy), the packing (-braxPakuj). In #144 it was one process: the checks alone load
    # every material and hold 19 GB on a 16 GB machine, the memory step came on top, and the machine was lost with its log.
    (CITY_EDITOR, '''                BuildExplorationApk();
                report.status="ADDRESSABLES_BASELINE_READY";
''', '''                BuildExplorationApk();
                if(Environment.GetCommandLineArgs().Contains("-braxKontrola"))
                {
                    report.status="WORLD_CHECKED_PACKING_IN_ITS_OWN_PROCESS";
                    return;
                }
                report.status="ADDRESSABLES_BASELINE_READY";
'''),
    # every check looks at the scenes as they were built: all of them run in the first process, none in the packing
    (CITY_EDITOR, '''        if (!exportOnly)
        {
        var miasto = SceneManager.GetSceneByPath(BraxChampionsExplorer.ScenePath);
''', '''        if (!exportOnly && !Environment.GetCommandLineArgs().Contains("-braxPakuj"))
        {
        var miasto = SceneManager.GetSceneByPath(BraxChampionsExplorer.ScenePath);
'''),
    (CITY_EDITOR, '''        Debug.Log("MISTRZOWIE_KONSOLA_GRY_OK 5/5 · media, start, obraz, dźwięk, pauza, wznowienie, menu, zapis");
        }
''', '''        Debug.Log("MISTRZOWIE_KONSOLA_GRY_OK 5/5 · media, start, obraz, dźwięk, pauza, wznowienie, menu, zapis");
        }
        if (Environment.GetCommandLineArgs().Contains("-braxKontrola"))
        {
            AssetDatabase.SaveAssets();
            Debug.Log("BRAX_PAMIEC świat sprawdzony, dalej osobne uruchomienia Unity");
            return;
        }
'''),
    (CITY_EDITOR, '''            if(apk&&!validationOnly&&BraxChampionsEtapy.SwiatPrzywrocony(report.sourceCommit))
            {
''', '''            if(apk&&!validationOnly&&BraxChampionsEtapy.SwiatPrzywrocony(report.sourceCommit))
            {
                if(Environment.GetCommandLineArgs().Contains("-braxPakuj"))
                {
                    string kontrola=reports+"/unity-validation.json";
                    if(!File.Exists(kontrola)||!BraxChampionsPamiec.Gotowe)
                        throw new InvalidOperationException("BRAX_PAMIEC pakowanie bez kontroli świata albo bez kroku pamięci");
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(kontrola),report);
                    PlayerSettings.colorSpace=ColorSpace.Linear;
                    BuildExplorationApk();
                    report.status="ADDRESSABLES_BASELINE_READY";
                    report.checks.Add("Baseline and start scene saved for a separate Android export");
                    return;
                }
'''),
    # the project's last import rule also applies the plan of BraxChampionsPamiec (GetVersion stays: a new one, or a rule of
    # its own, would import every image of the project again)
    (GLB_EDITOR, '''        if (!assetPath.Replace('\\\\', '/').Contains(BraxChampionsGlbOsobno.Folder)) return;
''', '''        if (!assetPath.Replace('\\\\', '/').Contains(BraxChampionsGlbOsobno.Folder)) { BraxChampionsPamiec.Import((TextureImporter)assetImporter, assetPath); return; }
'''),
    (GLB_EDITOR, '''        t.SetPlatformTextureSettings(ps);
''', '''        t.SetPlatformTextureSettings(ps);
        BraxChampionsPamiec.Import(t, assetPath);
'''),
]


# The game's own scripts, changed together with the data: they travel in the data save to the APK. A later "only the APK" run
# (ci_tylko_apk.naloz) writes a newer script of the repository and applies the same rules to it.
MM, GRA = Path('Assets/Mistrzowie'), Path('Assets/Claude')
FIXES_PHONE = [
    # the better the phone, the more of the full resolution stays in memory (owner: "czym lepszy telefon, tym lepsza grafika")
    (MM/'BraxChampionsZasiegWidzenia.cs', '''        QualitySettings.streamingMipmapsMemoryBudget = SystemInfo.systemMemorySize >= 6000 ? 768 : 640;
''', '''        int ram = SystemInfo.systemMemorySize;
        QualitySettings.streamingMipmapsMemoryBudget = ram >= 15000 ? 2048 : ram >= 11000 ? 1536 : ram >= 6000 ? 768 : 640;
'''),
    (GRA/'BraxGrafika.cs', '''        if (Mistrzowie) BraxChampionsZasiegWidzenia.TeksturyNaStart();
        else
        {
            domyslny = BraxProfilTelefonu.Domyslny();
''', '''        domyslny = BraxProfilTelefonu.Domyslny();
        if (Mistrzowie) BraxChampionsZasiegWidzenia.TeksturyNaStart();
        else
        {
'''),
    (GRA/'BraxGrafika.cs', '''    public static string PowodStartu => Mistrzowie ? "Miasto Mistrzów, start na niskiej" : BraxProfilTelefonu.Powod;
''', '''    public static string PowodStartu => BraxProfilTelefonu.Powod;
'''),
    (GRA/'BraxGrafika.cs', '''// Miasto Mistrzów zawsze zaczyna od NISKIEJ. Ręczna zmiana działa do końca sesji.
''', '''// Miasto Mistrzów zaczyna od trybu dobranego do telefonu (BraxProfilTelefonu). Ręczna zmiana działa do końca sesji.
'''),
    # The areas' budget counts Unity's memory and the textures. The second copies of the meshes that filled it are gone (the
    # gallery alone 480 MB), so NISKA gets a third back, and an area's scene bundle now costs about three times its size.
    # Over it stands what the system itself says: free memory over the level at which Android starts closing apps.
    (MM/'BraxChampionsObszary.cs', '''    public const int MnoznikPamieci = 4, BudzetLicznik = 1, BudzetMianownik = 3;
''', '''    public const int MnoznikPamieci = 3, BudzetLicznik = 1, BudzetMianownik = 3;
'''),
    (MM/'BraxChampionsObszary.cs', '''    public const int BudzetMianownikNiska = 4;
''', '''    public const int BudzetMianownikNiska = 3;
    public const int ZapasSystemuMb = 150;
    static float systemNastepne = -1f; static long systemMb = long.MaxValue;
#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject menedzer, stanPamieci;
#endif
    /// <summary>MB left before Android starts closing apps (ActivityManager.MemoryInfo: availMem - threshold), read once a
    /// second; long.MaxValue where the system does not say</summary>
    public static long WolneSystemuMb()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (Time.unscaledTime < systemNastepne) return systemMb;
        systemNastepne = Time.unscaledTime + 1f;
        try
        {
            if (menedzer == null)
            {
                using (var gra = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var ekran = gra.GetStatic<AndroidJavaObject>("currentActivity"))
                    menedzer = ekran.Call<AndroidJavaObject>("getSystemService", "activity");
                stanPamieci = new AndroidJavaObject("android.app.ActivityManager$MemoryInfo");
            }
            menedzer.Call("getMemoryInfo", stanPamieci);
            systemMb = stanPamieci.Get<bool>("lowMemory") ? 0 : (stanPamieci.Get<long>("availMem") - stanPamieci.Get<long>("threshold")) / (1024 * 1024);
        }
        catch (Exception e) { systemMb = long.MaxValue; systemNastepne = float.MaxValue; Debug.LogWarning("A1_OBSZARY MemoryInfo: " + e.Message); }
#endif
        return systemMb;
    }
'''),
    (MM/'BraxChampionsObszary.cs', '''        long mem = Wszystko ? 0 : PamiecMb(); bool pelno = mem > BudzetMb || Time.unscaledTime < niskaDo;
''', '''        long mem = Wszystko ? 0 : PamiecMb(); bool pelno = mem > BudzetMb || Time.unscaledTime < niskaDo;
        if (!Wszystko && WolneSystemuMb() < ZapasSystemuMb)
        {
            if (!pelno && Time.unscaledTime > czekaLog) { czekaLog = Time.unscaledTime + 10f; BraxStartLog.Etap("8 telefon: wolne " + WolneSystemuMb() + " MB ponad próg systemu · " + mem + "/" + BudzetMb + " MB", false); }
            pelno = true;
        }
'''),
    (MM/'BraxChampionsObszary.cs', '''(mianownik == BudzetMianownikNiska ? "NISKA: ¼" : "⅓")''', '''("1/" + mianownik)'''),
    # the next diagnosis shows the whole process (Unity's counters leave out the graphics driver in a release build)
    (GRA/'BraxStartLog.cs', '''    static bool Ready() => SceneManager''', '''    /// <summary>"RSS x MB, swap y MB" of the game's process as Android counts it; empty where it cannot be read</summary>
    static string Proces()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            string rss = "?", swap = "?";
            foreach (var l in File.ReadLines("/proc/self/status"))
            {
                bool r = l.StartsWith("VmRSS:", System.StringComparison.Ordinal), s = l.StartsWith("VmSwap:", System.StringComparison.Ordinal);
                if (!r && !s) continue;
                var czesci = l.Split(new[] { ' ', '\\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (czesci.Length > 1 && long.TryParse(czesci[1], out long kb)) { if (r) rss = (kb / 1024).ToString(); else swap = (kb / 1024).ToString(); }
            }
            return ", RSS " + rss + ", swap " + swap;
        }
        catch { }
#endif
        return "";
    }

    static bool Ready() => SceneManager'''),
    (GRA/'BraxStartLog.cs', ''' + ", grafika " + gpu + ")";''', ''' + ", grafika " + gpu + Proces() + ")";'''),
    (GRA/'BraxStartLog.cs', '''(Texture.desiredTextureMemory / 1048576UL) + ")", false);''', '''(Texture.desiredTextureMemory / 1048576UL) + ", bez streamingu " + (Texture.nonStreamingTextureMemory / 1048576UL) + ")", false);'''),
]

# The step itself lives beside this file and is put into the machine's copy of the project.
MEMORY_SOURCE = HERE/'ci_dane_pamiec.cs'
MEMORY_EDITOR = Path('Assets/Editor/Mistrzowie/BraxChampionsPamiec.cs')
MEMORY_GUID = '5d0c1c1b7f0e4c0a9b2d6f1224202601'


def memory_step(project):
    target = project/MEMORY_EDITOR
    require(target.parent.is_dir(), 'missing editor folder')
    target.write_bytes(MEMORY_SOURCE.read_bytes())
    (project/(MEMORY_EDITOR.as_posix()+'.meta')).write_text('fileFormatVersion: 2\nguid: '+MEMORY_GUID+'\n')
    print('BRAX_MM_EDIT in', target.name, flush=True)



def edit(project, rules, back=False):
    once = back is False and all(x in FIXES+FIXES_WORLD+FIXES_DATA+FIXES_PHONE for x in rules)
    for path in dict.fromkeys(p for p, _, _ in rules):
        file = project/path
        text = file.read_bytes().decode('utf-8')
        eol = '\r\n' if '\r\n' in text else '\n'
        pairs = [(a.replace('\n', eol), b.replace('\n', eol)) for p, a, b in rules if p == path]
        if once and all(text.count(b) == 1 for _, b in pairs):
            print('BRAX_MM_EDIT already fixed', path.name, flush=True)
            continue
        for a, b in ([(b, a) for a, b in reversed(pairs)] if back else pairs):
            require(text.count(a) == 1, f'unexpected text of {path.name}: {a.strip()[:60]}')
            text = text.replace(a, b)
        file.write_bytes(text.encode('utf-8'))
        print('BRAX_MM_EDIT', 'out' if back else 'in', path.name, len(pairs), flush=True)


COLLECT_WORLD = COLLECT+[
    (CITY_EDITOR, '''        BezBlokadKamery(SceneManager.GetActiveScene(),SprawdzPrzeniesienie);
''', '''        BezBlokadKamery(SceneManager.GetActiveScene(),SprawdzPrzeniesienie);
        BraxMontazMM.Koniec();
'''),
]
COLLECT_MARK = 'mm-zbieranie.txt'          # not among inputs(): it can never travel with a save


def collect(project, stage, install):
    if stage == 'data' and install:
        memory_step(project)
        edit(project, FIXES_DATA)
        edit(project, FIXES_PHONE)
    if not (stage.startswith('city') or stage in ('player', 'world')):
        return
    fixes, rules = (FIXES_WORLD, COLLECT_WORLD) if stage == 'world' else (FIXES, COLLECT)
    mark = project/COLLECT_MARK
    if install:
        edit(project, fixes)
        edit(project, rules)
        mark.write_text(stage)
        return
    if mark.is_file():
        edit(project, rules, back=True)
        mark.unlink()
    script = project/MONTAZ_EDITOR
    require(not script.is_file() or b'BRAX_MM_BLAD' not in script.read_bytes(), 'collecting scripts must not be saved')


def deadline(stage):
    now=int(time.time())
    elapsed=now-int(os.environ['START_ZADANIA'])
    mins=budget(stage,elapsed)
    # A full baseline + zip data files must fit alongside the editor image.
    available=shutil.disk_usage(PROJECT).free//(1024**3)
    floor={'import':48,'city':40,'data':38,'android':32}.get(stage,26)
    # called again between two Unity runs: the editor image (~15 GiB of the floor) is on the disk already
    if os.environ.get('MM_OBRAZ_NA_DYSKU')=='1':
        floor-=15
    print('BRAX_MM_DISK',stage,'free_GiB',available,'floor_GiB',floor,flush=True)
    require(available>=floor,'insufficient free space for '+stage)
    if stage == 'city':
        city_check(PROJECT, install=True)
    collect(PROJECT, stage, install=True)
    end=now+60*mins
    # World job must stop before baseline/export, even on an exceptionally fast runner.
    (PROJECT/'mistrzowie-ci.txt').write_text(f'termin={end-180}\nreszta_min=360\nkoniec={end}\n')
    if stage.startswith('city'):
        (PROJECT/'mistrzowie-limit-miasta.txt').write_text(str(min(now+110*60,end-15*60)))
    out('min',mins)
    print('BRAX_MM_BUDGET',stage,'elapsed_sec',elapsed,'unity_min',mins,'reserve_min',RESERVE[stage])


# 22.12.2026 (owner: "Wszystko, co tam jest, wszystko ma być"): BraxChampionsFoundation.Optional removes an object that
# failed and only warns, so #124 was green without the villas and the hospital. The city's list travels with its saves;
# a finished city or player stage with anything on it stops here, by name, before hours of shadows, grass and the APK.
SKIPPED = 'mistrzowie-pominiete.txt'
# Tried twice by their own hard steps, which stop the build themselves when the object is still missing.
RETRIED = ('MM127 | ', 'Wille | ', 'H4 | ')


def skipped(root, report=Path('build/QualityReview/quality-review.json')):
    listing = root/SKIPPED
    found = listing.read_text(encoding='utf-8').splitlines() if listing.is_file() else []
    warnings = json.loads(report.read_text(encoding='utf-8-sig'))['warnings'] if report.is_file() else []
    for text in warnings:
        text = ' '.join(text.split())
        match = re.search(r'Miasto Mistrzów: pominięto (.+)', text)
        if match and not match[1].startswith(RETRIED):
            found.append(match[1][:300])
        found += re.findall(r'([^|]+ — aktywnych obiektów 0/1)', text)
        found += [x[:300] for x in re.findall(r'DO POPRAWKI (SALON_AUTO_AUTO .+)', text)]     # one car of the showroom
    found = list(dict.fromkeys(x.strip() for x in found))
    listing.unlink(missing_ok=True)
    if found:
        listing.write_text('\n'.join(found)+'\n', encoding='utf-8')
    print('BRAX_MM_SKIPPED', len(found), 'report', report.is_file(), flush=True)
    for name in found:
        print('::error::BRAX_MM_SKIPPED '+name, flush=True)
    return found


def unfinished(root, missing):
    """A city that stands but failed its checks: saved as the memory guard would have left it, skipped steps to do again."""
    from ci_checkpoint import COMPLETE, PARTIAL
    part, steps = root/'mistrzowie-czesc-1.json', root/'mistrzowie-postep.json'
    doc = json.loads(part.read_text(encoding='utf-8-sig'))
    require(doc['raport'].count(COMPLETE) == 1, 'unexpected city report')
    doc.update(niedokonczona=True, raport=doc['raport'].replace(COMPLETE, PARTIAL))
    part.write_text(json.dumps(doc, ensure_ascii=False, indent=4), encoding='utf-8')
    doc = json.loads(steps.read_text(encoding='utf-8-sig'))
    again = [k for k in doc['kroki'] if any(m == k or m.startswith(k+':') for m in missing)]
    doc.update(czesc1Gotowa=False, kroki=[k for k in doc['kroki'] if k not in again and not (again and k == 'budynki')])
    steps.write_text(json.dumps(doc, ensure_ascii=False, indent=4), encoding='utf-8')
    # The rest stays on the list: a piece inside a step that is done would otherwise be forgotten.
    left = [m for m in missing if not any(m == k or m.startswith(k+':') for k in again) and not m.endswith('aktywnych obiektów 0/1')]
    (root/SKIPPED).unlink(missing_ok=True)
    if left:
        (root/SKIPPED).write_text('\n'.join(left)+'\n', encoding='utf-8')
    print('BRAX_MM_UNFINISHED', len(missing), 'again', again, flush=True)


def save(stage,remote):
    if stage == 'city' and any((PROJECT / name).exists() for name in (CITY_EDITOR, CITY_LIST, CITY_OK, 'mistrzowie-ci.txt')):
        city_check(PROJECT, install=False)
    collect(PROJECT, stage, install=False)
    listing = PROJECT/CITY_BROKEN
    broken = listing.read_text(encoding='utf-8').splitlines() if listing.is_file() else []
    listing.unlink(missing_ok=True)
    complete=verify(PROJECT,stage,identity()['source'])
    if stage=='world':
        require(Path('build/Android/etap-1.txt').is_file(), 'missing stop before export')
    if stage.startswith('city') or stage=='player':
        missing = skipped(PROJECT)
        # An unfinished city is saved with its list; the machine that finishes it reports everything at once.
        broken = broken+missing if complete else []
        # Nothing follows city4: its own save would close the way for the repair, and city3 holds the same buildings.
        require(not broken or stage in ('city','city2','city3'), 'objects missing from the city: '+' | '.join(broken))
        if broken:
            unfinished(PROJECT, missing)
            complete = verify(PROJECT,stage,identity()['source'])
            require(not complete, 'unfinished city still marked complete')
    publish(remote,PROJECT,stage,complete)
    out('complete',str(complete).lower())
    if stage.startswith('city') and broken:
        for text in broken:
            print('::error::BRAX_MM_BLAD '+text[:600], flush=True)
        raise RuntimeError('city saved, but the build stops here: '+' | '.join(broken)[:2000])
    if stage=='city4':
        require(complete,'part 1 still partial, preserved for continuation')


def publish_base():
    sys.path.insert(0, str(HERE.parent/'updates'))
    from content_snapshot import identity as base_identity
    from durable_cache import view, read_index as draft_index, validate_snapshot
    repo=os.environ['GITHUB_REPOSITORY']
    profile=base_identity(json.loads((PROJECT/'BraxContentBuild/base/manifest.json').read_text()))
    tag='content-base-'+profile['base']
    try:
        draft=view(repo,tag)
    except sp.CalledProcessError:
        draft=None
    if not draft or not draft_index(draft,profile).get('current'):
        run(sys.executable,HERE.parent/'updates/content_snapshot.py','publish-base')
        draft=view(repo,tag)
    current=draft_index(draft,profile)['current']
    validate_snapshot(current)
    assets={a['name']:a for a in draft['assets']}
    for p in current['parts']:
        a=assets[p['name']]
        require(a['size']==p['bytes'], 'incomplete baseline')
        digest=a.get('digest')
        if not digest:
            asset_id=str(a['id'])
            require(asset_id.isdecimal(),'bad baseline asset id')
            digest=gh('api',f'repos/{repo}/releases/assets/{asset_id}','--jq','.digest').strip()
        require(digest=='sha256:'+p['sha256'],'wrong private baseline digest')


if __name__ == '__main__':
    stage=os.environ['MM_STAGE']
    require(stage in STAGES or stage=='delivery' and sys.argv[1] in ('prepare','publish-base'),'invalid phase')
    if sys.argv[1]=='publish-base':
        publish_base()
    elif sys.argv[1]=='deadline':
        deadline(stage)
    else:
        {'prepare':prepare,'save':save}[sys.argv[1]](stage,Remote())
