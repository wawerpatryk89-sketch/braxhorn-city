"""Encrypted camp authoring checkpoint; never a player/content update package."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tarfile
import tempfile
from assets import OPENSSL, safe, digest
from checkpoint_inputs import IMAGE, is_sidecar, path_for, records_for

STATE = 'Assets/PlayableGenerated/Oboz/build-state.json'
VEG = 'Assets/Source/Prywatne/Oboz/environment/vegetation/'
CATALOG = VEG + 'authorized-tree-catalog.json'
ATLASES = {VEG + 'billboards/' + tree + '_Billboard_Color.png'
           for tree in ('pine_tree_01_b', 'tree_small_02')}
LOCK = 'Packages/packages-lock.json'
GENERATED = ATLASES | {CATALOG, LOCK}


def repair_catalog(content, records):
    # Old archives contain Unity's byte copies, but not the original render
    # catalog. Only its two measured billboard entries can be reconstructed.
    doc = json.loads(content)

    def patch(row, key):
        name = VEG + row[key]
        if name not in ATLASES:
            raise ValueError('Unexpected camp billboard')
        rec = records[name]
        delta = rec['bytes'] - row['bytes']
        row.update(bytes=rec['bytes'], sha256=rec['sha256'])
        return delta

    for prototype in doc['prototypes']:
        patch(prototype['billboard'], 'relativeFile')
    for row in doc['textures']:
        if row['file'].startswith('billboards/'):
            doc['sourceInstallFileBytes'] += patch(row, 'file')
    raw = (json.dumps(doc, ensure_ascii=False, indent=2) + '\n').encode()
    rec = records[CATALOG]
    if len(raw) != rec['bytes'] or hashlib.sha256(raw).hexdigest() != rec['sha256']:
        raise ValueError('Forest catalog does not match the recorded scene')
    return raw


def generated_inputs(project, stage, seen, records):
    required = GENERATED.intersection(records)
    archived = GENERATED.intersection(seen)
    if archived and archived != required:
        raise ValueError('Partial generated checkpoint')
    if required.intersection(ATLASES | {CATALOG}) and required != GENERATED:
        raise ValueError('Incomplete forest checkpoint records')
    pending = []
    for name in sorted(required):
        target = path_for(project, name)
        if matches(target, records[name]):
            continue
        if name == LOCK:
            manifest = 'Packages/manifest.json'
            if target.exists() or not matches(path_for(project, manifest), records.get(manifest)):
                raise ValueError('Changed Unity package inputs')
            if not archived:
                continue  # Preflight requires a lock except for #80, which used UPM.
        if target.exists():
            # Only untracked forest products on an exact, disposable CI replay.
            tracked = subprocess.check_output(['git', '-C', str(project), 'ls-files', '--', name])
            if tracked or os.environ.get('GITHUB_ACTIONS') != 'true':
                raise ValueError('Cannot replace authored input: ' + name)
        staged = path_for(stage, name)
        if not archived:
            staged.parent.mkdir(parents=True, exist_ok=True)
            if name == CATALOG:
                staged.write_bytes(repair_catalog(target.read_bytes(), records))
            else:
                copies = (stage / 'Assets/PlayableGenerated/Oboz/Vegetation').glob('Billboard-*.png')
                original = next((p for p in copies if matches(p, records[name])), None)
                if original is None:
                    raise ValueError('No byte-identical original for ' + name)
                shutil.copyfile(original, staged)
        if not matches(staged, records[name]):
            raise ValueError('Incorrect generated input: ' + name)
        pending.append((staged, target))
    # Validate the entire set before replacing any render or .meta file.
    for staged, target in pending:
        target.parent.mkdir(parents=True, exist_ok=True)
        os.replace(staged, target)
    print(f'BRAXHORN_OBOZ_CHECKPOINT generated_inputs_restored={len(pending)}')


def matches(path, record):
    return (record is not None and path.is_file() and not path.is_symlink()
            and path.stat().st_size == record['bytes'] and digest(path) == record['sha256'])


def can_complete_stub(project, name, target, staged, records):
    # A clean checkout can contain just Unity's GUID, with no importer at all.
    # Never overwrite an authored setting, another GUID or a changed source.
    if (not name.startswith(('Assets/Source/Public/Oboz/', 'Assets/Source/Prywatne/Oboz/'))
            or not target.is_file() or target.is_symlink() or target.stat().st_size > 64):
        return False
    stub = re.fullmatch(rb'fileFormatVersion: 2\r?\nguid: ([0-9a-f]{32})\r?\n?', target.read_bytes())
    if not stub or not matches(staged, records.get(name)):
        return False
    data = staged.read_bytes()
    if (re.findall(rb'(?m)^guid: ([0-9a-f]{32})\r?$', data) != [stub[1]]
            or not re.search(rb'(?m)^[A-Za-z0-9_]+Importer:\r?$', data)):
        return False
    source = name[:-len('.meta')]
    return matches(safe(project, source), records.get(source))


def can_resume_importer(project, name, target, staged, records):
    # Only for an exact replay on the disposable runner. A normal cache restore
    # must preserve local importer settings. No source or GUID may be substituted.
    source = name[:-len('.meta')]
    if (not name.startswith('Assets/') or source not in records or name not in records
            or not target.is_file() or target.is_symlink() or matches(target, records[name])
            or not matches(staged, records[name])
            or not matches(path_for(project, source), records[source])):
        return False
    current, saved = target.read_bytes(), staged.read_bytes()
    header = rb'fileFormatVersion: 2\r?\nguid: ([0-9a-f]{32})(?:\r?\n|$)'
    guid = re.match(header, current)
    if not guid or not re.match(header, saved):
        return False
    for data in (current, saved):
        if re.findall(rb'(?m)^guid:[ \t]*([^\r\n]*)\r?$', data) != [guid[1]]:
            return False
    importers = rb'(?m)^([A-Za-z0-9_]+Importer):\r?$'
    kinds = re.findall(importers, saved)
    if len(kinds) != 1:
        return False
    suffix = Path(source).suffix.lower()
    if ((suffix in IMAGE and kinds != [b'TextureImporter'])
            or (suffix == '.fbx' and kinds != [b'ModelImporter'])):
        return False
    if re.fullmatch(header, current):
        # The shop and chef generators also emit two-line GUID stubs, outside Oboz.
        return (name.startswith(('Assets/Source/Public/Oboz/', 'Assets/Source/Prywatne/Oboz/'))
                or (name.startswith('Assets/Source/') and (suffix in IMAGE or suffix == '.fbx')))
    if suffix not in IMAGE or re.findall(importers, current) != kinds:
        return False
    # Only replace an untouched checked-in texture recipe (e.g. treadmill or
    # forest). HEAD has already been pinned to the checkpoint's game tree.
    result = subprocess.run(['git', '-C', str(project), 'cat-file', 'blob', 'HEAD:./' + name],
                            stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
    return result.returncode == 0 and result.stdout == current


def permitted(name):
    return (name.startswith('Assets/PlayableGenerated/Oboz/') or
            name in ('Assets/PlayableGenerated.meta', 'Assets/PlayableGenerated/Oboz.meta') or
            (name.startswith('Assets/Source/') and name.endswith('.meta')))


def manifest_records(state):
    data = json.loads(state.read_text(encoding='utf-8-sig'))
    return {item['path']: item for key in ('files', 'inputFiles')
            for item in (data.get(key) or [])}


def dependency_meta(name):
    # Includes GUIDs generated by Unity for scripts and folders outside Source.
    return name.startswith('Assets/') and name.endswith('.meta')


def restore_plain(plain, project, exact_resume=False):
    with tempfile.TemporaryDirectory(dir=project.parent) as tmp:
        stage = Path(tmp); seen = set()
        with tarfile.open(plain, 'r:gz') as tar:
            for member in tar:
                if (not member.isfile() or member.name in seen
                        or not (permitted(member.name) or dependency_meta(member.name)
                                or is_sidecar(member.name) or member.name in GENERATED)):
                    raise ValueError('Unexpected checkpoint member')
                dest = safe(stage, member.name); dest.parent.mkdir(parents=True, exist_ok=True)
                with tar.extractfile(member) as src, dest.open('xb') as out:
                    shutil.copyfileobj(src, out)
                os.utime(dest, (member.mtime, member.mtime))
                seen.add(member.name)
        if STATE not in seen:
            raise ValueError('Missing completed camp state')
        records = (records_for(json.loads((stage / STATE).read_text(encoding='utf-8-sig')))
                   if exact_resume else manifest_records(stage / STATE))
        for name in seen:
            if is_sidecar(name) and not matches(stage / name, records.get(name)):
                raise ValueError('Unverified FBX sidecar')
            if not permitted(name) and not matches(stage / name, records.get(name)):
                raise ValueError('Unverified dependency metadata')
            if safe(project, name).resolve() != project.resolve() / name or (project / name).is_symlink():
                raise ValueError('Refusing linked checkpoint target')
        if exact_resume:
            generated_inputs(project, stage, seen, records)
        completed = 0
        allowed = can_resume_importer if exact_resume else can_complete_stub
        for name in sorted(seen - GENERATED):
            target = safe(project, name); target.parent.mkdir(parents=True, exist_ok=True)
            staged = safe(stage, name)
            if is_sidecar(name) and target.exists():
                # An explicit input on the runner always wins. A mismatch is reported
                # by the complete resume audit and checked again by the Unity editor.
                continue
            if name.endswith('.meta') and target.exists():
                if not allowed(project, name, target, staged, records):
                    continue
                completed += 1
                if exact_resume and not re.fullmatch(rb'fileFormatVersion: 2\r?\nguid: [0-9a-f]{32}\r?\n?', target.read_bytes()):
                    print('BRAX_OBOZ_CHECKPOINT_IMPORTER ' + json.dumps(name))
            os.replace(staged, target)
        print(f'BRAXHORN_OBOZ_CHECKPOINT verified_importers_restored={completed}')


def run(mode, project, archive, exact_resume=False):
    if exact_resume and mode != 'restore-checked':
        raise ValueError('Exact resume requires a verified checkpoint')
    if not os.environ.get('KLUCZ'):
        raise ValueError('Missing encryption key binding')
    project = project.resolve(); archive = archive.resolve()
    archive.parent.mkdir(parents=True, exist_ok=True)
    if mode == 'restore-checked':
        # Cache/artifact transport is not proof of checkpoint integrity. Check
        # both fields before decrypting or touching the current generated world.
        metadata = json.loads(archive.with_suffix(archive.suffix+'.json').read_text())
        if (metadata.get('bytes') != archive.stat().st_size or
                metadata.get('sha256') != digest(archive)):
            raise ValueError('Prepared camp checkpoint checksum or size mismatch')
    with tempfile.TemporaryDirectory(dir=archive.parent) as tmp:
        plain = Path(tmp)/'world.tar.gz'
        if mode == 'pack':
            state = project/STATE
            if not state.is_file():
                raise ValueError('No completed camp generation')
            records = manifest_records(state)
            paths = []
            for name in sorted(GENERATED.intersection(records)):
                path = path_for(project, name)
                if not matches(path, records[name]):
                    raise ValueError('Generated input differs from completed camp state: ' + name)
                paths.append(path)
            for path in (project/'Assets').rglob('*'):
                name = path.relative_to(project).as_posix()
                # Unity can unpack textures from FBX only on the original import.
                # Transport those bytes with the encrypted checkpoint, never the entire source tree.
                if is_sidecar(name) and name in records:
                    if not matches(path, records[name]):
                        raise ValueError('FBX texture differs from saved camp state')
                    paths.append(path)
                elif path.is_file() and (permitted(name) or (dependency_meta(name) and name in records)):
                    paths.append(path)
            with tarfile.open(plain, 'w:gz', compresslevel=3, dereference=True) as tar:
                for path in sorted(paths):
                    if path.is_symlink(): raise ValueError('Symlink checkpoint source')
                    tar.add(path, arcname=path.relative_to(project).as_posix(), recursive=False)
            candidate = Path(tmp)/'world.enc'
            subprocess.run(OPENSSL+['-salt', '-in', str(plain), '-out', str(candidate), '-pass', 'env:KLUCZ'], check=True)
            if archive.exists(): raise FileExistsError('Immutable checkpoint already exists')
            os.replace(candidate, archive)
            archive.with_suffix(archive.suffix+'.json').write_text(json.dumps({'sha256':digest(archive),'bytes':archive.stat().st_size})+'\n')
        else:
            subprocess.run(OPENSSL+['-d', '-in', str(archive), '-out', str(plain), '-pass', 'env:KLUCZ'], check=True)
            restore_plain(plain, project, exact_resume)
    print('BRAXHORN_OBOZ_CHECKPOINT '+mode+'=ok; generation dependencies are checked again in Unity')


if __name__ == '__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('mode',choices=['pack','restore','restore-checked']);p.add_argument('--project',type=Path,default=Path('unity-city'));p.add_argument('--archive',type=Path,required=True)
    p.add_argument('--exact-resume', action='store_true', help='Replay pinned importers on a disposable CI checkout')
    a=p.parse_args();run(a.mode,a.project,a.archive,a.exact_resume)
