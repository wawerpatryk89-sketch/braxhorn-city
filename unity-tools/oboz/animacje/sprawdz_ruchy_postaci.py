"""Read the actual restored BAP samples for both camp fighters, including held poses."""
from array import array
import gzip
import hashlib
import json
import math
from pathlib import Path
import struct
import sys

SOURCE = Path(__file__).resolve().parents[3] / 'unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData'


def motion(path):
    with gzip.open(path, 'rb') as f:
        magic, bones, frames = struct.unpack('<4sii', f.read(12))
        if magic != b'BAP1' or bones < 1 or frames < 1:
            raise ValueError(f'{path.name}: invalid BAP header')
        animated = []
        for bone in range(bones):
            length, = struct.unpack('<i', f.read(4))
            name = f.read(length).decode().split('/')[-1]
            if name.startswith('mixamorig') and 'Hand' not in name and 'Toe' not in name:
                animated.append(bone)
        times = struct.unpack(f'<{frames}f', f.read(frames * 4))
        values = array('f')
        values.frombytes(f.read())
    if sys.byteorder != 'little':
        values.byteswap()
    if len(values) != frames*bones*10 or not all(map(math.isfinite, values)):
        raise ValueError(f'{path.name}: truncated or non-finite pose')
    if not all(map(math.isfinite, times)) or any(b <= a for a, b in zip(times, times[1:])):
        raise ValueError(f'{path.name}: non-monotonic sample times')
    # Absolute quaternion dot accounts for the two signs of the same rotation.
    min_dot = 1.
    stride = bones*10
    for bone in animated:
        offset = bone*10+3
        x,y,z,w = values[offset:offset+4]
        for i in range(stride+offset,len(values),stride):
            dot = abs(x*values[i]+y*values[i+1]+z*values[i+2]+w*values[i+3])
            min_dot = min(min_dot, dot)
    return frames, times[-1]-times[0], math.degrees(2*math.acos(min(1.,min_dot)))


def check(folder):
    actions = json.loads((folder/'fighter.json').read_text())['actions']
    expected = {'BRAX': 194, 'NYXA': 171}[folder.name]
    if len(actions) != expected or len({a['id'] for a in actions}) != expected:
        raise ValueError(f'{folder.name}: expected {expected} unique v271 clips')
    result = {}
    for action in actions:
        path = folder/action['file']
        if hashlib.sha256(path.read_bytes()).hexdigest() != action['sha256']:
            raise ValueError(f'{path.name}: animation differs from v271 manifest')
        sample = motion(path)
        if sample[0] != action['frames'] or abs(sample[1]-action['duration']) > 1e-5:
            raise ValueError(f'{path.name}: inconsistent frames or duration')
        result[action['id']] = sample
    # Only the movement IDs actually used by the 2.5D controller count here.
    # A present adventure walk or entry run cannot stand in for a missing fight clip.
    groups = {
        'stance':('IDLE',), 'walk':('WALK_FORWARD',), 'back':('WALK_BACK',), 'run':('RUN',),
        'light_punch':('LIGHT_PUNCH',), 'heavy_punch':('HEAVY_PUNCH',),
        'light_kick':('LIGHT_KICK',), 'heavy_kick':('HEAVY_KICK',),
        'dodge':('LEAN',), 'reaction':('HIT_NORMAL_HEAD_HIT',), 'combo':('COMBO',),
        'fall':('FALL',), 'rise':('GETUP',), 'ko':('KO',),
    }
    brax = folder.name == 'BRAX'
    own = ('GT_PunchSlam', 'GT_ClinchKnee', 'GT_RearArchDrop')
    nyxa = ('PAIR210_NYXA_DropBack','PAIR207_NYXA_Armbreak','PAIR207_NYXA_ClimbCrush')
    specials = ('DOUBLE_PUNCH','UPPERCUT','LIGHT_PUNCH_CLOSE','ENERGY_SPECIAL','BACKFLIP') if brax else (
        'ELBOW','CLINCH_KNEE','QUICK_BACK')
    for name in specials + (tuple(key+'_vs_NYXA' for key in own) if brax else nyxa):
        groups[name] = (name,)
    required = {'BLOCK','BLOCK_LOW','CLINCH_HOLD','LAND','DOWN','KO_HOLD','FLY','FLY_LAND','FLY_DOWN',
                'WIN_ROUND','WIN_MATCH','LOSE_MATCH','GROUND_COMBO_ATTACK','APPROACH','AUTO_TAUNT','AUTO_ANGER','AUTO_JOY'}
    for variant in 'ABC':
        required.update(('GROUND_COMBO_REACT_'+variant, 'GROUND_COMBO_DOWN_'+variant))
    for name in (nyxa if brax else own):
        required.update((name+'_React',name+'_React_DOWN235'))
    for mode in ('NORMAL','COMBO'):
        for zone in ('HEAD_HIT','HIT_TO_BODY','RIB_HIT','HEAD_HIT_1_','HIT_ON_SIDE_OF_BODY',
                     'HIT_ON_SIDE_OF_HEAD','KIDNEY_HIT','BIG_HIT_TO_HEAD'):
            name = f'HIT_{mode}_{zone}'
            required.update((name,name+'_MIRROR'))
    missing = sorted(key for key in required if key not in result or result[key][1] <= 0)
    if missing:
        raise ValueError(f'{folder.name}: missing or empty combat clips {missing}')
    for group, ids in groups.items():
        selected = next((i for i in ids if i in result),None)
        if not selected or result[selected][2] < 5 or result[selected][1] <= 0:
            raise ValueError(f'{folder.name}/{group}: missing or motionless body action ({selected})')
        n, seconds, arc = result[selected]
        print(f'CAMP_ACTIVE {folder.name} {group} {selected} samples={n} seconds={seconds:.3f} max_joint_arc={arc:.1f}')
    print(f'CAMP_GUARD {folder.name}: BLOCK, BLOCK_LOW')
    still = [k for k, v in result.items() if v[2] < 1]
    print(f'CAMP_ACTIONS {folder.name} files={len(result)} frames={sum(v[0] for v in result.values())} held_or_under_one_degree={len(still)} '+','.join(still))


if __name__ == '__main__':
    for character in ('BRAX', 'NYXA'):
        check(SOURCE/character)
