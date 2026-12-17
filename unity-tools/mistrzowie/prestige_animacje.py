"""Wyodrębnij kanały S9 i Imperial w kopii CI, przed importem Unity. Oś X glTFast."""
import json
import struct
from pathlib import Path


def bake(directory):
    for car, clips in [('Imperial', {'Imperial_Presentation': 9}), ('S9', {'V12_Start_Rev': 2, 'S9_Hood': 1})]:
        with (directory / (car + '.glb')).open('rb') as f:
            header = f.read(20)
            if header[:4] != b'glTF':
                raise ValueError(car)
            data = json.loads(f.read(struct.unpack_from('<I', header, 12)[0]))
            f.read(8)
            buf = f.read()

        def read(idx):
            item = data['accessors'][idx]
            view = data['bufferViews'][item['bufferView']]
            size = dict(VEC3=3, VEC4=4, SCALAR=1)[item['type']]
            if item['componentType'] != 5126 or 'sparse' in item:
                raise ValueError(car)
            start = view.get('byteOffset', 0) + item.get('byteOffset', 0)
            stride = view.get('byteStride', size * 4)
            return [struct.unpack_from('<' + 'f' * size, buf, start + i * stride) for i in range(item['count'])]

        result = bytearray(struct.pack('<i', sum(clips.values())))
        for name, count in clips.items():
            clip, = (c for c in data['animations'] if c['name'] == name)
            if len(clip['channels']) != count:
                raise ValueError(name)
            for ch in clip['channels']:
                s = clip['samplers'][ch['sampler']]
                t = ch['target']
                target = data['nodes'][t['node']]['name'].encode('ascii')
                kind = ['translation','rotation','scale'].index(t['path'])
                times, values = read(s['input']), read(s['output'])
                length = times[-1][0]
                if s.get('interpolation','LINEAR') != 'LINEAR' or len(times) != len(values) or any(
                        abs(x[0] - i * length / (len(times) - 1)) > .00002 for i, x in enumerate(times)):
                    raise ValueError(name)
                result += bytes([len(target)]) + target + struct.pack('<Bif', kind, len(times), length)
                for value in values:
                    x, y, z = value[:3]
                    if kind == 1:
                        result += struct.pack('<4f', x, -y, -z, value[3])
                    else:
                        result += struct.pack('<3f', -x if kind == 0 else x, y, z)
        (directory / (car + '.bytes')).write_bytes(result)
        print(car, len(result), 'B', sum(clips.values()), 'kanałów')
