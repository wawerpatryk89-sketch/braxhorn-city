"""Read the actual restored BAP samples for both camp fighters, including held poses."""
from array import array
import gzip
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
    result = {a['id']:motion(folder/a['file']) for a in actions}
    groups = {
        'walk':('ADVENTURE_WALK','WALK_FORWARD'), 'run':('ENTRY_RUN','RUN'),
        'light_punch':('LIGHT_PUNCH',), 'heavy_punch':('HEAVY_PUNCH',),
        'light_kick':('LIGHT_KICK',), 'heavy_kick':('HEAVY_KICK',),
        'dodge':('LEAN',), 'reaction':('HIT_R1_HEAD','HIT_HEAD','HIT_HEAVY','HIT_BODY'),
    }
    if folder.name == 'BRAX':
        groups['pads_double'] = ('DOUBLE_PUNCH',)
    for group, ids in groups.items():
        selected = next((i for i in ids if i in result),None)
        if not selected or result[selected][2] < 5 or result[selected][1] <= 0:
            raise ValueError(f'{folder.name}/{group}: missing or motionless body action ({selected})')
        n, seconds, arc = result[selected]
        print(f'CAMP_ACTIVE {folder.name} {group} {selected} samples={n} seconds={seconds:.3f} max_joint_arc={arc:.1f}')
    guards = [i for i in ('BLOCK','BLOCK_LOW') if i in result]
    if guards:
        print(f'CAMP_GUARD {folder.name}: '+', '.join(guards))
    else:
        print(f'CAMP_GUARD {folder.name}: runtime guard uses idle fallback')
    still = [k for k, v in result.items() if v[2] < 1]
    print(f'CAMP_ACTIONS {folder.name} files={len(result)} frames={sum(v[0] for v in result.values())} held_or_under_one_degree={len(still)} '+','.join(still))


if __name__ == '__main__':
    for character in ('BRAX', 'NYXA'):
        check(SOURCE/character)
