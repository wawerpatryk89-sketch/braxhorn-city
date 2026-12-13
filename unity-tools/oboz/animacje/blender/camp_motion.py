"""Bake camp motion in the original bind space of each league member. No FBX or user data in Git."""
import gzip
import hashlib
import json
import math
import os
from pathlib import Path
import struct
import subprocess
import tempfile
from zipfile import ZipFile

# Unity-city Mistrzowie, restore_patryk_globalny.py, approved 13 November package.
ARCHIVE = 'Patryk_globalny_13-11_Unity.zip'
PACKAGE_SHA = '30ff44d34c5c45b1a8876e1266396b57faca6537e6d6f73600f152f6cea06887'
PREFIX = 'unity-city/Assets/Source/Prywatne/Postacie/patryk/Ruchy/'
# Studio 5cc9fff, baseline-catalog.json / defaults.idle / dailyIdle.
IDLE_FILE = 'TrainerCamp_Idle_fb2ab37c561a.fbx'
IDLE_SHA = 'fb2ab37c561a82bb921267ed47b45e84305049b2a8dcaa3216b7b8491ef9504d'
IDLE_RANGE = (36.657303370786515, 40.65628192032686)
WALK_FILE = 'TrainerCamp_Walk_a87c79f90322.fbx'
WALK_SHA = 'a87c79f903222e09fc6b56ef11d7154715cb5d58825432d816f1b6061422cb67'
GUARD_SHA = '06dc7d7a149bbdaafcecccabc94ddde5542f4027685382e7c137bf956d1372fc'
MOTIONS = {'CAMP_REST': IDLE_FILE, 'CAMP_GUARD': 'CombatIdle.fbx',
           'CAMP_WALK': WALK_FILE, 'CAMP_RUN': 'Run.fbx'}


def sources(folder, package=None):
    if package is None:
        # Same private draft as the city. Only read the two motion files.
        repo = os.environ['GITHUB_REPOSITORY']
        url = f'repos/{repo}/releases'
        release = json.loads(subprocess.check_output(['gh', 'api', url + '/443180649']))
        if not release['draft'] or release['tag_name'] != 'postacie-globalne-20261112':
            raise ValueError('Wrong source for camp movement')
        asset, = [a for a in release['assets'] if a['name'] == ARCHIVE and a['state'] == 'uploaded']
        package = folder / ARCHIVE
        with package.open('wb') as out:
            subprocess.run(['gh', 'api', url + '/assets/' + str(asset['id']),
                            '-H', 'Accept: application/octet-stream'], stdout=out, check=True)
    if hashlib.sha256(package.read_bytes()).hexdigest() != PACKAGE_SHA:
        raise ValueError('Unexpected city motion package')
    trainer = Path(__file__).resolve().parents[2] / 'trener/BRAXHORN_CAMP_TRENER_MIMIKA_V4.zip'
    hashes = {IDLE_FILE: IDLE_SHA, WALK_FILE: WALK_SHA, MOTIONS['CAMP_GUARD']: GUARD_SHA}
    with ZipFile(trainer) as camp, ZipFile(package) as city:
        for name in MOTIONS.values():
            data = camp.read('Animacje/' + name) if name in (IDLE_FILE, WALK_FILE) else city.read(PREFIX + name)
            if name in hashes and hashlib.sha256(data).hexdigest() != hashes[name]:
                raise ValueError('Studio animation mismatch: ' + name)
            (folder / name).write_bytes(data)


def samples(path, clip):
    import bpy
    from mathutils import Matrix
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), use_anim=True, anim_offset=0.0, use_image_search=False)
    scene = bpy.context.scene
    rig, = [o for o in scene.objects if o.type == 'ARMATURE']
    action = rig.animation_data.action
    fps = scene.render.fps / scene.render.fps_base
    start, end = (f / fps for f in action.frame_range)
    if clip == 'CAMP_REST':
        if end < IDLE_RANGE[1]:
            raise ValueError('Incomplete studio idle take')
        start, end = IDLE_RANGE
    if end <= start:
        raise ValueError('Empty motion ' + clip)
    n = round((end-start)*30)
    basis = Matrix.Rotation(-math.pi/2, 4, 'X')
    bones = {b.name.replace(':', ''): b for b in rig.pose.bones}
    rest = {name: basis @ rig.matrix_world @ b.bone.matrix_local for name,b in bones.items()}
    frames = []
    for i in range(n+1):
        t = (start + (end-start)*i/n)*fps
        scene.frame_set(math.floor(t), subframe=t-math.floor(t))
        frames.append({name: basis @ rig.matrix_world @ b.matrix for name,b in bones.items()})
    return rest, frames, end-start


def retarget(rows, take, clip):
    from mathutils import Matrix, Quaternion, Vector
    src, frames, length = take
    local = [Matrix([r['matrix'][i::4] for i in range(4)]) for r in rows]
    world, index = [], {}
    for i, row in enumerate(rows):
        p = row['parent']
        world.append(world[p] @ local[i] if p >= 0 else local[i])
        if row['name'].startswith('mixamorig'):
            index[row['name']] = i
    hip = 'mixamorigHips'
    def side(m):
        v = m['mixamorigRightArm'].translation - m['mixamorigLeftArm'].translation
        v.y = 0
        return v.normalized()
    target = {key: world[i] for key,i in index.items()}
    a, b = side(src), side(target)
    align = Quaternion((0,1,0), math.atan2(a.cross(b).y, a.dot(b)))
    def leg(m):
        return sum((m['mixamorigLeft'+p].translation-m['mixamorigLeft'+q].translation).length
                   for p,q in (('UpLeg','Leg'),('Leg','Foot')))
    ratio = leg(target)/leg(src)
    children = {'Spine':'Spine1','Spine1':'Spine2','Spine2':'Neck','Neck':'Head'}
    for s in ('Left','Right'):
        for parent,child in [('Shoulder','Arm'),('Arm','ForeArm'),('ForeArm','Hand'),('Hand','HandMiddle1'),
                             ('UpLeg','Leg'),('Leg','Foot'),('Foot','ToeBase')]:
            children[s+parent] = s+child
    # Use the bone axis, not the rig's T/A-pose angle. Parent-relative
    # lengths and scales are never imported from the donor.
    fixes = {}
    for key, i in index.items():
        if key not in src: continue
        if 'Hand' in key and not key.endswith('Hand'):
            # Keep glove digits in the local grip of the target rig.
            continue
        tip = 'mixamorig'+children.get(key[len("mixamorig"):], '')
        delta = Quaternion()
        if tip in src and tip in target:
            initial = target[tip].translation-target[key].translation
            wanted = align @ (src[tip].translation-src[key].translation)
            delta = initial.rotation_difference(wanted)
            if key.endswith('Hand') and all(key+d in m for m in (target,src) for d in ('Index1','Pinky1')):
                def palm(m):
                    return m[key+'Index1'].translation-m[key+'Pinky1'].translation
                axis = wanted.normalized()
                current, goal = delta @ palm(target), align @ palm(src)
                current -= axis*current.dot(axis)
                goal -= axis*goal.dot(axis)
                if min(current.length,goal.length)>1e-5:
                    twist = math.atan2(axis.dot(current.cross(goal)), current.dot(goal))
                    delta = Quaternion(axis,twist) @ delta
        fixes[i] = src[key].to_quaternion().inverted() @ align.inverted() @ delta @ world[i].to_quaternion()
    # The original gloves are open in bind pose. Curl in the local palm
    # plane only for the boxing loops. Do not scale or translate finger bones.
    grip = {}
    if clip == 'CAMP_GUARD':
        for hand,sign in [('mixamorigLeftHand',1),('mixamorigRightHand',-1)]:
            if not all(hand+k in target for k in ('', 'Middle1','Index1','Pinky1')):
                continue
            wrist = target[hand].translation
            across = target[hand+'Index1'].translation-target[hand+'Pinky1'].translation
            normal = (target[hand+'Middle1'].translation-wrist).cross(across).normalized()*sign
            for finger in ['Index','Middle','Ring','Pinky']:
                base = hand+finger
                if not all(base+str(j) in target for j in range(1,5)):
                    continue
                along = (target[base+'1'].translation-wrist).normalized()
                parent = target[hand].to_quaternion()
                for j,bend in enumerate((55,130,185),1):
                    key = base+str(j)
                    original = target[base+str(j+1)].translation-target[key].translation
                    angle = math.radians(bend)
                    direction = along*math.cos(angle)+normal*math.sin(angle)
                    rotation = original.rotation_difference(direction) @ target[key].to_quaternion()
                    grip[index[key]] = parent.inverted() @ rotation
                    parent = rotation
    n = len(frames)-1
    first = frames[0][hip].translation
    drift = frames[-1][hip].translation-first
    ankle = ['mixamorig'+s+part for s in ('Left','Right') for part in ('Foot','ToeBase')]
    height = {k:target[k].translation.y for k in ankle}
    poses = []
    for f,frame in enumerate(frames):
        moved = frame[hip].translation-first-drift*(f/n)
        moved.y = frame[hip].translation.y-src[hip].translation.y
        offset = (align @ moved)*ratio
        placed, pose = [], {}
        for i,row in enumerate(rows):
            p, key = row['parent'], row['name']
            parent = placed[p] if p >= 0 else Matrix.Identity(4)
            t,q,s = local[i].decompose()
            if i in fixes:
                q = parent.to_quaternion().inverted() @ align @ frame[key].to_quaternion() @ fixes[i]
            if i in grip:
                q = grip[i]
            if key == hip:
                t += parent.inverted().to_3x3() @ offset
            if key in index:
                pose[i] = (t,q.normalized(),s)
            placed.append(parent @ Matrix.LocRotScale(t,q,s))
        # Anchor the lowest shoe, preserve the two airborne phases of a run.
        lift = min(placed[index[k]].translation.y-height[k] for k in ankle)
        flying = min(frame[k].translation.y-src[k].translation.y for k in ankle)
        correction = (max(0.,flying)*ratio if clip=='CAMP_RUN' else 0.)-lift
        i = index[hip]
        p = rows[i]['parent']
        adjust = Vector((0,correction,0))
        t,q,s = pose[i]
        pose[i] = (t+(world[p].inverted().to_3x3() @ adjust if p>=0 else adjust),q,s)
        poses.append(pose)
    # Spread only the end-to-start difference, never fade a moving leg to a hold.
    count = max(3,round(n*.18))
    for f in range(n-count+1,n+1):
        u = (f-n+count)/count
        weight = u*u*(3-2*u)
        for i in index.values():
            t,q,s = poses[f][i]
            ta,qa,_ = poses[0][i]
            tb,qb,_ = poses[n][i]
            q = q.slerp(qa @ qb.inverted() @ q,weight)
            poses[f][i] = (t+(ta-tb)*weight,q.normalized(),s)
    # Reset authored armature offsets too when the preceding strike animated them.
    paths = list(index.values())
    parent = rows[index[hip]]['parent']
    while parent >= 0:
        if rows[parent]['path'] and parent not in paths:
            paths.insert(0,parent)
            for pose in poses:
                pose[parent] = local[parent].decompose()
        parent = rows[parent]['parent']
    data = bytearray(struct.pack('<4sii',b'BAP1',len(paths),n+1))
    for i in paths:
        path = rows[i]['path'].encode()
        data += struct.pack('<i',len(path))+path
    data += struct.pack(f'<{n+1}f',*(length*i/n for i in range(n+1)))
    for pose in poses:
        for i in paths:
            t,q,s = pose[i]
            values = (*t, q.x,q.y,q.z,q.w,*s)
            if not all(map(math.isfinite,values)):
                raise ValueError('Invalid sampled motion: '+clip)
            data += struct.pack('<10f',*values)
    return gzip.compress(data,mtime=0)


def bake_movements(model_root, output, package=None):
    import bpy
    models = {}
    participants = ['BRAX','NYXA']
    participants.extend(k for k in ('VEXA','KROV','NINA','DANNY','BEAR','BOSS')
                        if (model_root / k / 'model.bytes').is_file())
    for actor in participants:
        with gzip.open(model_root / actor / 'model.bytes','rt') as f:
            models[actor] = json.load(f)['nodes']
        (output / actor).mkdir(exist_ok=True, parents=True)
    with tempfile.TemporaryDirectory(prefix='camp-motions-') as temp:
        sources(Path(temp), package)
        for clip,file in MOTIONS.items():
            take = samples(Path(temp) / file, clip)
            for actor, rows in models.items():
                data = retarget(rows, take, clip)
                (output / actor / (clip+'.bytes')).write_bytes(data)
                print('CAMP_MOTION',actor,clip,len(take[1]),len(data))
    bpy.ops.wm.read_factory_settings(use_empty=True)
