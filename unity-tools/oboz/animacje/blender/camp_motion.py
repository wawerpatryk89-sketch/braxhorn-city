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
# Confirmed unchanged in Studio v71, 6e884d05a9de1ca0af71f1e11c6ef723c83b1dd7:
# public/przymiarka/ruch/baseline-catalog.json / defaults.idle / dailyIdle.
IDLE_FILE = 'TrainerCamp_Idle_fb2ab37c561a.fbx'
IDLE_SHA = 'fb2ab37c561a82bb921267ed47b45e84305049b2a8dcaa3216b7b8491ef9504d'
IDLE_RANGE = (36.657303370786515, 40.65628192032686)
WALK_FILE = 'TrainerCamp_Walk_a87c79f90322.fbx'
WALK_SHA = 'a87c79f903222e09fc6b56ef11d7154715cb5d58825432d816f1b6061422cb67'
GUARD_SHA = '06dc7d7a149bbdaafcecccabc94ddde5542f4027685382e7c137bf956d1372fc'
# Owner 18.12: "everybody stands like robots" - the 4 s slice of Regular_Light
# above barely moves. CAMP_REST now uses the full Rokoko Regular_Medium take
# (BA-0087): weight shifts from foot to foot, arms and head move. Source: the
# owner-reviewed Rokoko test (branch claude/pokoj-prob-postaci, bokser2_rk.fbx,
# state Idle <- Regular_Medium_mixamo.fbx, rk_przenies.py), armature and that
# one action only, unchanged samples (24 fps, 196 frames).
REST_FILE = 'Rokoko_Regular_Medium_idle.fbx'
REST_SHA = 'a6ba96a15603ed2b11e0885cc7428a11f8258791217284cc46485b1b818bedcf'
MOTIONS = {'CAMP_REST': REST_FILE, 'CAMP_GUARD': 'CombatIdle.fbx',
           'CAMP_WALK': WALK_FILE, 'CAMP_RUN': 'Run.fbx'}
# These are the existing production station motions, not substitute gestures.
# Every participant receives them on their own bind skeleton. The original
# Brax clips and the independently authored Nyxa partner clips stay unchanged.
EXERCISES = ('DRAZEK', 'LINA', 'SKAKANKA', 'SKOK_TOR', 'OPONA', 'SANIE', 'BALE',
             'PRZECIAGANIE', 'PORECZE', 'FALE', 'STOPIEN', 'ROZGRZEWKA', 'ROWER',
             'WYCISKANIE', 'BRZUSZKI', 'HANTLE', 'KETTLEBELL', 'START_BIEGU',
             'UNIK_LEWY', 'UNIK_PRAWY')
# The pads have four approved source movements. They are camp drills shared
# on each native rig, never aliases for a different fighter's own combat style.
# Fighters whose native model wears closed boxing gloves. Their finger bones
# sit inside the glove, which is already a fist. Owner 18.12: the young
# boxer's gloves were deformed. Rendered on his real model (Blender 5.1):
# the CAMP_GUARD curl (55/130/185 deg per joint) and donor finger rotations
# crush the glove mesh; the palm twist (Index1 -> Pinky1 is not a real palm
# in a glove) turns relaxed gloves outward. For these fighters finger bones
# always keep their bind pose, and relaxed loops keep only the bone-axis swing.
GLOVED = ('BOKSER',)
RELAXED = ('CAMP_REST', 'CAMP_WALK', 'CAMP_RUN')
PAD_MOTIONS = {'OBOZ_TARCZE_L_PROSTY':'LIGHT_PUNCH',
               'OBOZ_TARCZE_P_PROSTY':'DOUBLE_PUNCH',
               'OBOZ_TARCZE_P_WYSOKI':'HEAVY_KICK',
               'OBOZ_TARCZE_P_NISKI':'LIGHT_KICK'}


def participants():
    # The camp's authoritative intake registry also controls its motion batch.
    # BOSS is explicitly excluded by the owner; an asset being present does not
    # make a staff member or an Arena NPC a camp participant.
    import importlib.util
    path = Path(__file__).resolve().parents[2] / 'arena_fighters.py'
    spec = importlib.util.spec_from_file_location('camp_fighter_intake', path)
    source = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(source)
    return tuple(actor for actor in source.FIGHTERS if actor != 'BOSS')


def read_bap(path):
    """Read a complete native pose stream, rejecting broken paths and values."""
    raw = gzip.decompress(Path(path).read_bytes())
    if len(raw) < 12:
        raise ValueError('Truncated pose stream: ' + str(path))
    magic, count, frames = struct.unpack_from('<4sii', raw)
    if magic != b'BAP1' or count < 1 or frames < 2:
        raise ValueError('Invalid pose stream: ' + str(path))
    paths, at = [], 12
    for _ in range(count):
        if at + 4 > len(raw):
            raise ValueError('Missing bone path: ' + str(path))
        length, = struct.unpack_from('<i', raw, at)
        at += 4
        # Native fight clips also reset the model root (Unity's empty path).
        if length < 0 or at + length > len(raw):
            raise ValueError('Invalid bone path: ' + str(path))
        paths.append(raw[at:at+length].decode('utf8'))
        at += length
    if len(set(paths)) != count or len(raw) != at + frames * 4 + frames * count * 40:
        raise ValueError('Invalid pose dimensions: ' + str(path))
    times = struct.unpack_from(f'<{frames}f', raw, at)
    values = struct.unpack_from(f'<{frames*count*10}f', raw, at + frames * 4)
    if times[0] != 0 or any(b <= a for a,b in zip(times,times[1:])) or not all(map(math.isfinite, (*times,*values))):
        raise ValueError('Invalid pose samples: ' + str(path))
    poses = [[values[(f*count+b)*10:(f*count+b+1)*10] for b in range(count)] for f in range(frames)]
    return paths, times, poses


def inspect_clip(path, rows):
    """Check actual bindings and changing body rotations, not a filename count."""
    paths, times, poses = read_bap(path)
    known = {r['path'] for r in rows}
    if not set(paths).issubset(known):
        raise ValueError('Pose paths do not belong to target: ' + str(path))
    arc = 0.
    body = [i for i,p in enumerate(paths) if p.split('/')[-1].startswith('mixamorig')
            and 'Hand' not in p.split('/')[-1] and 'Toe' not in p.split('/')[-1]]
    for i in body:
        a = poses[0][i][3:7]
        aa = math.sqrt(sum(v*v for v in a))
        for frame in poses[1:]:
            b = frame[i][3:7]
            bb = math.sqrt(sum(v*v for v in b))
            if min(aa,bb) < .99 or max(aa,bb) > 1.01:
                raise ValueError('Non-unit body rotation: ' + str(path))
            dot = min(1., abs(sum(x*y for x,y in zip(a,b)) / (aa*bb)))
            arc = max(arc, math.degrees(2*math.acos(dot)))
    if arc < .15:
        raise ValueError('Static body pose cannot be used as a motion: ' + str(path))
    return {'frames': len(times), 'duration': times[-1], 'bindings': len(paths),
            'body_arc_degrees': round(arc,4), 'sha256': hashlib.sha256(Path(path).read_bytes()).hexdigest()}


def bap_take(rows, path):
    """Resolve a production exercise in the source character's native space."""
    from mathutils import Matrix, Quaternion, Vector
    paths, times, poses = read_bap(path)
    indices = {r['path']: i for i,r in enumerate(rows)}
    if not set(paths).issubset(indices):
        raise ValueError('Exercise uses a different source skeleton: ' + str(path))
    local = [Matrix([r['matrix'][i::4] for i in range(4)]) for r in rows]
    def world(matrices):
        result = []
        for i,row in enumerate(rows):
            parent = row['parent']
            if parent >= i or parent < -1:
                raise ValueError('Invalid source hierarchy')
            result.append(result[parent] @ matrices[i] if parent >= 0 else matrices[i])
        return {row['name']: result[i] for i,row in enumerate(rows) if row['name'].startswith('mixamorig')}
    rest, frames = world(local), []
    for pose in poses:
        frame = list(local)
        for name,value in zip(paths,pose):
            frame[indices[name]] = Matrix.LocRotScale(Vector(value[:3]),
                Quaternion((value[6],*value[3:6])), Vector(value[7:]))
        frames.append(world(frame))
    return rest, frames, times[-1]


def sources(folder, package=None):
    if package is None and os.environ.get('BRAX_CAMP_MOTION_PACKAGE'):
        # A verified local copy uses the exact same checksum gate as CI.
        package = Path(os.environ['BRAX_CAMP_MOTION_PACKAGE'])
    if package is not None:
        package = Path(package)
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
    rest = Path(__file__).resolve().parents[1] / 'rokoko' / REST_FILE
    if hashlib.sha256(rest.read_bytes()).hexdigest() != REST_SHA:
        raise ValueError('Rokoko rest take changed: ' + REST_FILE)
    (folder / REST_FILE).write_bytes(rest.read_bytes())
    with ZipFile(trainer) as camp, ZipFile(package) as city:
        for name in MOTIONS.values():
            if name == REST_FILE:
                continue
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
    if clip == 'CAMP_REST' and Path(path).name == IDLE_FILE:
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


def retarget(rows, take, clip, *, exercise=False, palm_twist=True, fingers=True):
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
        if (not exercise or not fingers) and 'Hand' in key and not key.endswith('Hand'):
            # Keep glove digits in the local grip of the target rig.
            continue
        tip = 'mixamorig'+children.get(key[len("mixamorig"):], '')
        delta = Quaternion()
        if tip in src and tip in target:
            initial = target[tip].translation-target[key].translation
            wanted = align @ (src[tip].translation-src[key].translation)
            delta = initial.rotation_difference(wanted)
            if palm_twist and key.endswith('Hand') and all(key+d in m for m in (target,src) for d in ('Index1','Pinky1')):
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
    if clip == 'CAMP_GUARD' and fingers:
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
        # Exercises must retain the authored squat, jump and climb. Flattening
        # feet or cancelling pelvis travel here would erase the actual task.
        moved = frame[hip].translation-src[hip].translation if exercise else frame[hip].translation-first-drift*(f/n)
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
        if not exercise:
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
    for f in (() if exercise else range(n-count+1,n+1)):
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


def load_models(model_root, output):
    models = {}
    for actor in participants():
        with gzip.open(model_root / actor / 'model.bytes','rt') as f:
            models[actor] = json.load(f)['nodes']
        (output / actor).mkdir(exist_ok=True, parents=True)
    return models


def bake_exercises(models, model_root, output, selected=None):
    source = output.parent / 'ExercisePoses'
    coverage = {actor:{} for actor in models}
    entries = {'OBOZ_'+exercise:source/('OBOZ_'+exercise+'.bytes') for exercise in EXERCISES}
    entries.update({clip:model_root/'BRAX/actions'/(native+'.bytes') for clip,native in PAD_MOTIONS.items()})
    if selected is not None:
        if not set(selected).issubset(entries):
            raise ValueError('Unknown camp exercise requested')
        entries = {clip:entries[clip] for clip in selected}
    # Preserve the source's jump/climb/grip and every native recipient's bind
    # lengths. Retargeting does not alter the model geometry or combat styles.
    for clip,original in entries.items():
        take = bap_take(models['BRAX'], original)
        for actor,rows in models.items():
            target = output / actor / (clip+'.bytes')
            own_partner = source / (clip+'_NYXA.bytes')
            if actor == 'BRAX':
                target.write_bytes(original.read_bytes())
            elif actor == 'NYXA' and clip in ('OBOZ_PRZECIAGANIE','OBOZ_START_BIEGU'):
                target.write_bytes(own_partner.read_bytes())
            else:
                target.write_bytes(retarget(rows, take, clip, exercise=True,
                                            fingers=actor not in GLOVED))
            coverage[actor][clip] = inspect_clip(target, rows)
            print('CAMP_EXERCISE_BINDING',actor,clip,coverage[actor][clip]['bindings'])
    return coverage


def refresh_exercise(model_root, output, clip):
    """Keep all recipients in sync when CI chooses a verified source take."""
    file = output/'coverage.json'
    report = json.loads(file.read_text())
    if report['required_participants'] != list(participants()):
        raise ValueError('Camp coverage must match the current league before refreshing a source')
    models = load_models(model_root,output)
    coverage = bake_exercises(models,model_root,output,[clip])
    for actor,clips in coverage.items():
        report['characters'][actor].update(clips)
    file.write_text(json.dumps(report,indent=2)+'\n')


def bake_movements(model_root, output, package=None):
    import bpy
    models = load_models(model_root,output)
    roster = participants()
    coverage = {actor: {} for actor in roster}
    with tempfile.TemporaryDirectory(prefix='camp-motions-') as temp:
        sources(Path(temp), package)
        for clip,file in MOTIONS.items():
            take = samples(Path(temp) / file, clip)
            for actor, rows in models.items():
                gloved = actor in GLOVED
                twist = not (gloved and clip in RELAXED)
                data = retarget(rows, take, clip, palm_twist=twist, fingers=not gloved)
                if gloved:
                    print('CAMP_MOTION_GLOVES', actor, clip, 'fingers kept in glove, palm twist', twist)
                target = output / actor / (clip+'.bytes')
                target.write_bytes(data)
                coverage[actor][clip] = inspect_clip(target, rows)
                print('CAMP_MOTION',actor,clip,len(take[1]),len(data))
    for actor,clips in bake_exercises(models,model_root,output).items():
        coverage[actor].update(clips)
    required = list(MOTIONS)+['OBOZ_'+e for e in EXERCISES]+list(PAD_MOTIONS)
    if len(roster) != 10 or len(set(roster)) != 10 or set(coverage) != set(roster):
        raise ValueError('Invalid camp motion participant set')
    for actor in roster:
        if set(coverage[actor]) != set(required):
            raise ValueError('Incomplete camp motions: ' + actor)
        for clip, meta in coverage[actor].items():
            if hashlib.sha256((output / actor / (clip+'.bytes')).read_bytes()).hexdigest() != meta['sha256']:
                raise ValueError('Changed clip after export: ' + actor + '/' + clip)
    print('OBOZ_MOTION_VERIFIED roster=' + ','.join(roster) +
          ' per_actor=' + str(len(required)) + ' total=' + str(len(required)*len(roster)))
    (output / 'coverage.json').write_text(json.dumps({
        'schema':1, 'source_idle_sha256':REST_SHA, 'source_idle_file':REST_FILE,
        'required_clips':list(MOTIONS)+['OBOZ_'+e for e in EXERCISES]+list(PAD_MOTIONS),
        'required_participants':list(roster), 'characters':coverage,
        'unity_sampled':False, 'phone_verified':False}, indent=2)+'\n')
    bpy.ops.wm.read_factory_settings(use_empty=True)


if __name__ == '__main__':
    import argparse
    import sys
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--refresh-exercise',required=True)
    parser.add_argument('--models',required=True,type=Path)
    parser.add_argument('--output',required=True,type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index('--')+1:])
    refresh_exercise(args.models,args.output,args.refresh_exercise)
