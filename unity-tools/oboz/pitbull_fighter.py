#!/usr/bin/env python3
"""Restore the three native Liga rigs using the pinned T motion profile.

Private inputs remain outside git. CI uses its existing GitHub release read
permission; local verification accepts the same three SHA-pinned archives.
No missing input is replaced by another character or movement.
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

HERE=Path(__file__).resolve().parent
MANIFEST=HERE/'pitbull_source.json'
SOURCE=json.loads(MANIFEST.read_text())
ADDITIONAL = json.loads((HERE/'league_t_models.json').read_text())
# Share only motion inputs. Every model has its own immutable source pin, geometry and maps.
def profile(actor):
    if actor == SOURCE['id']:
        return SOURCE
    spec = ADDITIONAL[actor]
    if spec['id'] != actor:
        raise ValueError('Incorrect model id')
    return {**{k: SOURCE[k] for k in ('motion_archives','actions','recovery_source','repository','release_id')}, **spec}


EXPORTER=HERE/'pitbull_export_bpy.py'
MODEL_EXPORTER=HERE/'native_fbx_model.py'
RETARGET=HERE/'animacje/blender/camp_motion.py'
TARGET=HERE.parents[1]/'unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData/PITBULL'
COUNT=len(SOURCE['actions'])+len(SOURCE['recovery_source']['actions'])


def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def save(path,value):Path(path).write_text(json.dumps(value,ensure_ascii=False,separators=(',',':'),allow_nan=False)+'\n')


def packages(source=SOURCE):
    return {'model':{'name':source['archive'],'sha256':source['archive_sha256'],'asset_id':source['asset_id']},
            **source['motion_archives']}


def preflight(repo, source=SOURCE):
    for key,pin in packages(source).items():
        result=subprocess.run(['gh','api',f"repos/{repo}/releases/assets/{pin['asset_id']}"],capture_output=True,text=True)
        if result.returncode:raise RuntimeError(f"{source['id']}: źródło {key} niedostępne (asset {pin['asset_id']})")
        asset=json.loads(result.stdout)
        if asset.get('name')!=pin['name'] or asset.get('state')!='uploaded':
            raise ValueError(source['id']+': niewłaściwe źródło '+key)
        if asset.get('digest') and asset['digest']!='sha256:'+pin['sha256']:
            raise ValueError(source['id']+': zmieniona suma źródła '+key)
    print(source['id']+'_SOURCE preflight: three pinned draft assets accessible; no build started')


def verify(folder, source=SOURCE):
    folder=Path(folder);report=json.loads((folder/'source.json').read_text())
    checks={'id':source['id'],'source_archive_sha256':source['archive_sha256'],
            'source_model_sha256':source['model_sha256'],'manifest_sha256':sha(MANIFEST),
            'exporter_sha256':sha(EXPORTER),'model_exporter_sha256':sha(MODEL_EXPORTER),
            'retarget_sha256':sha(RETARGET),'actions':COUNT,'source_motion_count':len(source['actions']),
            'source_vertices':source['source_vertices'],'bones':source['source_bones'],
            'height_metres':source['height_metres'],'blend_shapes':[]}
    if any(report.get(k)!=v for k,v in checks.items()):
        raise ValueError(source['id']+': native data is not from the pinned source/converter')
    for name,digest in report['files'].items():
        rel=PurePosixPath(name)
        if rel.is_absolute() or '..' in rel.parts or sha(folder.joinpath(*rel.parts))!=digest:
            raise ValueError(source['id']+': generated file checksum mismatch: '+name)
    expected={a['id'] for a in source['actions']}|{a['id'] for a in source['recovery_source']['actions']}
    info=json.loads((folder/'fighter.json').read_text())
    if info.get('id')!=source['id'] or not info.get('complete') or {a['id'] for a in info['actions']}!=expected:
        raise ValueError(source['id']+': incomplete own action set')
    spec=importlib.util.spec_from_file_location('pitbull_camp_motion',RETARGET)
    motion=importlib.util.module_from_spec(spec);spec.loader.exec_module(motion)
    model=json.loads(gzip.decompress((folder/'model.bytes').read_bytes()))
    if (model.get('who') != source['id'] or info.get('base') != source['source_id'] or
            report.get('t_models_sha256') != sha(HERE/'league_t_models.json')):
        raise ValueError(source['id'] + ': mismatched model identity or manifest')
    paths={r['path'] for r in model['nodes']}
    if len([r for r in model['nodes'] if r['name'].startswith('mixamorig')])!=source['source_bones']:
        raise ValueError(source['id']+': native skeleton is incomplete')
    for action in info['actions']:
        actual,times,_=motion.read_bap(folder/action['file'])
        if '' not in actual or not set(actual).issubset(paths) or len(times)!=action['frames']:
            raise ValueError(source['id']+': action does not bind/reset its own skeleton: '+action['id'])
        if abs(times[-1]-action['duration'])>.00001 or sha(folder/action['file'])!=action['sha256']:
            raise ValueError(source['id']+': invalid action duration/hash: '+action['id'])
    if any(m.get('blendShapes') for m in model['meshes']):
        raise ValueError(source['id']+': source has no facial shape channels')
    if not set(info['aliases'].values()).issubset(expected):raise ValueError(source['id']+': missing semantic source')
    return COUNT


def textures(model,output,source=SOURCE):
    from PIL import Image,ImageChops
    folder=model.with_suffix('.fbm')
    for source_name,target_name in (('Color.png','color.png'),('Normal.png','normal.png')):
        shutil.copyfile(folder/source_name,output/target_name)
    prefix = source.get('texture_prefix','anthropomorphic_dog_3d_model')
    metal=Image.open(folder/(prefix+'_metallic.PNG')).convert('RGB')
    rough=Image.open(folder/(prefix+'_roughness.PNG')).convert('RGB')
    if metal.size!=rough.size:raise ValueError(source['id']+': different PBR map dimensions')
    for image in (metal,rough):
        red,green,blue=image.split()
        if ImageChops.difference(red,green).getbbox() or ImageChops.difference(red,blue).getbbox():
            raise ValueError(source['id']+': source PBR map is not scalar grayscale')
    zero=Image.new('L',metal.size,0)
    Image.merge('RGBA',(metal.getchannel('R'),zero,zero,ImageChops.invert(rough.getchannel('R')))).save(output/'metallicSmoothness.png')
    save(output/'material.json',{'diffuse':[1,1,1],'doubleSided':True,
         'sourceMetallicMap':prefix+'_metallic.PNG',
         'sourceRoughnessMap':prefix+'_roughness.PNG'})


def restore(folder=TARGET,repo=SOURCE['repository'],package=None,t_package=None,walk_package=None,source=SOURCE):
    folder=Path(folder)
    if folder.is_dir():
        try:
            print(source['id']+'_NATIVE own actions already verified:',verify(folder,source));return
        except (OSError,ValueError,KeyError):pass
    supplied={'model':package,'T':t_package,'walk':walk_package}
    with tempfile.TemporaryDirectory(prefix='oboz-pitbull-source-') as temp:
        tmp=Path(temp);archives={}
        for key,pin in packages(source).items():
            file=Path(supplied[key]) if supplied[key] is not None else tmp/pin['name']
            if supplied[key] is None:
                with file.open('wb') as stream:
                    result=subprocess.run(['gh','api',f"repos/{repo}/releases/assets/{pin['asset_id']}",
                        '-H','Accept: application/octet-stream'],stdout=stream,stderr=subprocess.PIPE)
                if result.returncode:raise RuntimeError(source['id']+': missing actual '+key+' source; no substitute permitted')
            if sha(file)!=pin['sha256']:raise ValueError(source['id']+': private ZIP checksum mismatch: '+key)
            archives[key]=file
        extracted=tmp/'source';extracted.mkdir()
        with ZipFile(archives['model']) as z:
            for entry in z.infolist():
                rel=PurePosixPath(entry.filename)
                if rel.is_absolute() or '..' in rel.parts:raise ValueError('Unsafe source archive path')
                if entry.is_dir():continue
                dest=extracted.joinpath(*rel.parts);dest.parent.mkdir(parents=True,exist_ok=True)
                dest.write_bytes(z.read(entry))
        model=extracted/source['model']
        if sha(model)!=source['model_sha256']:raise ValueError(source['id']+': model checksum mismatch')
        motions=tmp/'motions';motions.mkdir()
        for key in source['motion_archives']:
            with ZipFile(archives[key]) as z:
                for action in source['actions']:
                    if action['archive']!=key:continue
                    dest=motions/(action['id']+'.fbx');dest.write_bytes(z.read(action['file']))
                    if sha(dest)!=action['sha256']:raise ValueError(source['id']+': source take changed '+action['id'])
        stage=tmp/'native'
        subprocess.run(['blender','--background','--factory-startup','--disable-autoexec','--python-exit-code','1',
                        '--python',str(EXPORTER),'--',str(model),str(motions),str(stage),str(folder.parent),source['id']],check=True)
        textures(model,stage,source)
        report=json.loads((stage/'source.json').read_text())
        report['files']={p.relative_to(stage).as_posix():sha(p) for p in sorted(stage.rglob('*')) if p.is_file() and p.name!='source.json'}
        save(stage/'source.json',report);verify(stage,source)
        folder.parent.mkdir(parents=True,exist_ok=True)
        if folder.exists():shutil.rmtree(folder)
        shutil.copytree(stage,folder)
    print(source['id']+'_NATIVE restored: original geometry, 43 T performances and 4 explicit Arena recovery clips; Unity not run')


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('mode',choices=['preflight','restore','verify'])
    p.add_argument('--repo',default=os.environ.get('GITHUB_REPOSITORY',SOURCE['repository']))
    p.add_argument('--package',type=Path);p.add_argument('--t-package',type=Path);p.add_argument('--walk-package',type=Path)
    p.add_argument('--target',type=Path,default=TARGET);a=p.parse_args()
    if a.mode=='preflight':preflight(a.repo)
    elif a.mode=='restore':restore(a.target,a.repo,a.package,a.t_package,a.walk_package)
    else:print('PITBULL_NATIVE verified own actions:',verify(a.target))


if __name__=='__main__':main()
