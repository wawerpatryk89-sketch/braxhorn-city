#!/usr/bin/env python3
"""Private intake for the actual new City Liga boxer; never substitutes a rig.

The existing CI GitHub permission reads one pinned asset from the Postacie draft.
No release is published or changed. A missing source stops intake explicitly.
For local verification use --package /path/to/the/verified/source.zip.
"""
from __future__ import annotations

import argparse
import gzip
import hashlib
import importlib.util
import json
import os
from pathlib import Path, PurePosixPath
import shutil
import subprocess
import tempfile
from zipfile import ZipFile

HERE = Path(__file__).resolve().parent
MANIFEST = HERE/'bokser_source.json'
SOURCE = json.loads(MANIFEST.read_text())
EXPORTER = HERE/'bokser_export_bpy.py'
TARGET = HERE.parents[1]/'unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData/BOKSER'
COUNT = len(SOURCE['actions'])


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def preflight(repo):
    result = subprocess.run(['gh','api',f"repos/{repo}/releases/assets/{SOURCE['asset_id']}"],
                            capture_output=True,text=True)
    if result.returncode:
        raise RuntimeError('BOKSER: brak odczytu źródła Ligi w szkicu Postacie (asset '+str(SOURCE['asset_id'])+')')
    asset = json.loads(result.stdout)
    if asset.get('name') != SOURCE['archive'] or asset.get('state') != 'uploaded':
        raise ValueError('BOKSER: niewłaściwa paczka źródłowa')
    if asset.get('digest') and asset['digest'] != 'sha256:'+SOURCE['archive_sha256']:
        raise ValueError('BOKSER: źródłowy ZIP zmienił sumę')
    print('BOKSER_SOURCE preflight: pinned Liga draft asset accessible; no build started')


def verify(folder):
    folder = Path(folder)
    report = json.loads((folder/'source.json').read_text())
    checks = {'id':'BOKSER','source_archive_sha256':SOURCE['archive_sha256'],
              'source_blend_sha256':SOURCE['blend_sha256'],'exporter_sha256':sha(EXPORTER),
              'manifest_sha256':sha(MANIFEST),'actions':COUNT,'source_vertices':SOURCE['source_vertices'],
              'bones':SOURCE['source_bones'],'blend_shapes':SOURCE['blend_shapes'],
              'height_metres':SOURCE['height_metres']}
    if any(report.get(k) != v for k,v in checks.items()):
        raise ValueError('BOKSER: native data is not from the pinned source/converter')
    for name,digest in report['files'].items():
        rel = PurePosixPath(name)
        if rel.is_absolute() or '..' in rel.parts or sha(folder.joinpath(*rel.parts)) != digest:
            raise ValueError('BOKSER: generated file checksum mismatch: '+name)
    info = json.loads((folder/'fighter.json').read_text())
    expected = {a['klip']:a for a in SOURCE['actions']}
    if info.get('id') != 'BOKSER' or not info.get('complete') or {a['id'] for a in info['actions']} != set(expected):
        raise ValueError('BOKSER: incomplete own action set')
    spec = importlib.util.spec_from_file_location('boxer_camp_motion',HERE/'animacje/blender/camp_motion.py')
    motion = importlib.util.module_from_spec(spec); spec.loader.exec_module(motion)
    model = json.loads(gzip.decompress((folder/'model.bytes').read_bytes()))
    paths = {r['path'] for r in model['nodes']}
    if len([r for r in model['nodes'] if r['name'].startswith('mixamorig')]) != SOURCE['source_bones']:
        raise ValueError('BOKSER: native skeleton is incomplete')
    for action in info['actions']:
        actual,times,_ = motion.read_bap(folder/action['file'])
        if not set(actual).issubset(paths) or len(times) != expected[action['id']]['klatki']:
            raise ValueError('BOKSER: action does not bind to its own skeleton: '+action['id'])
        if abs(times[-1]-action['duration']) > .00001 or sha(folder/action['file']) != action['sha256']:
            raise ValueError('BOKSER: invalid action duration/hash: '+action['id'])
    for mesh in model['meshes']:
        if [s['name'] for s in mesh.get('blendShapes',[])] != SOURCE['blend_shapes'] or 'uv2' not in mesh['attributes']:
            raise ValueError('BOKSER: face shapes/UV were lost')
    return COUNT


def restore(folder=TARGET,repo=SOURCE['repository'],package=None):
    folder = Path(folder)
    if folder.is_dir():
        try:
            count = verify(folder)
            print('BOKSER_NATIVE source and '+str(count)+' own actions already verified')
            return
        except (OSError,ValueError,KeyError):
            pass
    with tempfile.TemporaryDirectory(prefix='oboz-boxer-source-') as temp:
        tmp = Path(temp)
        if package is None:
            package = tmp/SOURCE['archive']
            with package.open('wb') as f:
                result = subprocess.run(['gh','api',f"repos/{repo}/releases/assets/{SOURCE['asset_id']}",
                    '-H','Accept: application/octet-stream'],stdout=f,stderr=subprocess.PIPE)
            if result.returncode:
                raise RuntimeError('BOKSER: nie pobrano własnego modelu; intake stopped, no substitute permitted')
        package = Path(package)
        if sha(package) != SOURCE['archive_sha256']:
            raise ValueError('BOKSER: private source ZIP checksum mismatch')
        with ZipFile(package) as z:
            blend = tmp/SOURCE['blend']
            blend.write_bytes(z.read(SOURCE['blend']))
        if sha(blend) != SOURCE['blend_sha256']:
            raise ValueError('BOKSER: private source blend checksum mismatch')
        stage = tmp/'native'
        subprocess.run(['blender','--background','--factory-startup','--disable-autoexec',
            '--python-exit-code','1','--python',str(EXPORTER),'--',str(blend),str(stage)],check=True)
        verify(stage)
        folder.parent.mkdir(parents=True,exist_ok=True)
        if folder.exists():
            shutil.rmtree(folder)
        shutil.copytree(stage,folder)
    print('BOKSER_NATIVE restored: real City Liga model, 57 own actions, 5 facial shapes; Unity not run')


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('mode',choices=['preflight','restore','verify'])
    p.add_argument('--repo',default=os.environ.get('GITHUB_REPOSITORY',SOURCE['repository']))
    p.add_argument('--package',type=Path)
    p.add_argument('--target',type=Path,default=TARGET)
    a = p.parse_args()
    if a.mode == 'preflight':preflight(a.repo)
    elif a.mode == 'restore':restore(a.target,a.repo,a.package)
    else:print('BOKSER_NATIVE verified own actions:',verify(a.target))


if __name__ == '__main__':main()
