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
# Minutes left for local verification, encrypted stream, uploads and cleanup.
RESERVE = dict.fromkeys(STAGES, 78)
RESERVE.update(world=85, data=90, android=30)
MINIMUM = dict(zip(STAGES, (115,100,80,80,80,60,80,65,50,85,245)))


def require(ok, message):
    if not ok:
        raise RuntimeError('BRAX_MM ' + message)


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


def read_index(path, stage):
    body = json.loads(path.read_text())
    sig = body.pop('signature')
    require(hmac.compare_digest(sig,index_mac(body)), 'index signature')
    require(type(body['complete']) is bool and re.fullmatch(r'[0-9]+-[0-9]+',body['run']),'invalid state')
    require(body['identity'] == identity() and body['stage'] == stage and body['parts'], 'wrong index')
    for i, p in enumerate(body['parts']):
        require(p['name'] == f"{stage}-{body['run']}-{i:04d}.enc" and re.fullmatch('[0-9a-f]{64}',p['hash'])
                and int(p['size'])>0, 'wrong part')
    return body


class Remote:
    def __init__(self):
        self.repo = os.environ['GITHUB_REPOSITORY']
        self.sha = chain()
        self.tag = 'mistrzowie-etapy-'+self.sha
        self.tmp = Path(os.environ['RUNNER_TEMP'])/'mm-stream'
        self.tmp.mkdir(exist_ok=True)

    def list(self, create=False):
        if create:
            try:
                gh('release','view',self.tag,'--repo',self.repo,'--json','tagName')
            except sp.CalledProcessError:
                gh('release','create',self.tag,'--repo',self.repo,'--target',self.sha,'--prerelease',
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
    path=remote.tmp/(stage+'.json')
    path.write_bytes(canon(doc))
    remote.upload(path)
    path.unlink()
    # Re-read the signed commit record from the service, never from the local spool.
    read_index(remote.download(stage+'.json'),stage)
    print('BRAX_MM_SAVED',stage,'bytes',sum(p['size'] for p in doc['parts']), 'complete',complete)


def restore(remote,root,stage):
    doc=read_index(remote.download(stage+'.json'),stage)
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
    require(verify(root,stage,identity()['source']) == doc['complete'], 'wrong completion state')
    print('BRAX_MM_RESTORED',stage,doc['complete'],flush=True)
    return doc


def previous(stage,names):
    if stage == 'player':
        for item in ('city4','city3','city2','city'):
            if item+'.json' in names:
                return item
        raise RuntimeError('missing city')
    return STAGES[STAGES.index(stage)-1]


def prepare(stage,remote):
    names=remote.list(create=stage=='import')
    if stage=='delivery':
        require(restore(remote,PROJECT,'data')['complete'],'incomplete delivery')
        out('saved','false')
        return
    if stage+'.json' in names:
        doc=read_index(remote.download(stage+'.json'),stage)
        remote.check(doc['parts'])
        require(stage!='city4' or doc['complete'], 'city checkpoint requires further continuation')
        out('saved','true')
        out('complete',str(doc['complete']).lower())
        print('BRAX_MM_ALREADY_SAVED',stage)
        return
    out('saved','false')
    if stage != 'import':
        prior=previous(stage,names)
        require(prior+'.json' in names,'missing checkpoint '+prior)
        doc=restore(remote,PROJECT,prior)
        require(doc['complete']==(stage not in ('city2','city3','city4')), 'wrong prior state')
    if stage in ('shadows','grass'):
        temp=Path(os.environ['RUNNER_TEMP'])
        digest=sha_file(remote.tmp/(prior+'.json'))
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
)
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
        if (checkedMaps == 0 || errors.Count != 0)
            throw new InvalidDataException("BRAX_MM_MAPS " + string.Join("\n", errors));
        File.WriteAllText("mm-restored-maps.ok", checkedMaps.ToString());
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


def deadline(stage):
    now=int(time.time())
    elapsed=now-int(os.environ['START_ZADANIA'])
    mins=budget(stage,elapsed)
    # A full baseline + zip data files must fit alongside the editor image.
    available=shutil.disk_usage(PROJECT).free//(1024**3)
    floor={'import':48,'city':40,'data':38,'android':32}.get(stage,26)
    print('BRAX_MM_DISK',stage,'free_GiB',available,'floor_GiB',floor,flush=True)
    require(available>=floor,'insufficient free space for '+stage)
    if stage == 'city':
        city_check(PROJECT, install=True)
    end=now+60*mins
    # World job must stop before baseline/export, even on an exceptionally fast runner.
    (PROJECT/'mistrzowie-ci.txt').write_text(f'termin={end-180}\nreszta_min=360\nkoniec={end}\n')
    if stage.startswith('city'):
        (PROJECT/'mistrzowie-limit-miasta.txt').write_text(str(min(now+110*60,end-15*60)))
    out('min',mins)
    print('BRAX_MM_BUDGET',stage,'elapsed_sec',elapsed,'unity_min',mins,'reserve_min',RESERVE[stage])


def save(stage,remote):
    if stage == 'city' and any((PROJECT / name).exists() for name in (CITY_EDITOR, CITY_LIST, CITY_OK, 'mistrzowie-ci.txt')):
        city_check(PROJECT, install=False)
    complete=verify(PROJECT,stage,identity()['source'])
    if stage=='world':
        require(Path('build/Android/etap-1.txt').is_file(), 'missing stop before export')
    publish(remote,PROJECT,stage,complete)
    out('complete',str(complete).lower())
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
