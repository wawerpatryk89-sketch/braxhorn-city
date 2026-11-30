"""Put the collection's car GLBs (and the owner's BRAXHORN cars, decrypted locally in $PODGLAD_AUTA: never in the repository) into the dumped showroom geometry (the render's models): each at its floor point, its yaw,
its real length (nominal), the model's bottom centre on the floor - as BraxChampionsSalonAuto.Postaw does in Unity."""
import json, math, os, shutil, struct, sys
from pathlib import Path
import numpy as np
geo, autos, repo, models = Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3]), Path(sys.argv[4])

def glb_bounds(path):
    d = path.read_bytes(); n = struct.unpack_from('<I', d, 12)[0]; j = json.loads(d[20:20 + n])
    def mat(node):
        if 'matrix' in node: return np.array(node['matrix']).reshape(4, 4).T
        t = node.get('translation', [0, 0, 0]); r = node.get('rotation', [0, 0, 0, 1]); s = node.get('scale', [1, 1, 1])
        x, y, z, w = r
        R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
        M = np.eye(4); M[:3, :3] = R @ np.diag(s); M[:3, 3] = t; return M
    lo = np.full(3, np.inf); hi = np.full(3, -np.inf)
    def walk(i, P):
        nd = j['nodes'][i]; M = P @ mat(nd)
        if 'mesh' in nd:
            for pr in j['meshes'][nd['mesh']]['primitives']:
                a = j['accessors'][pr['attributes']['POSITION']]
                mn, mx = np.array(a['min'], float), np.array(a['max'], float)
                if a.get('normalized'):   # (KHR_mesh_quantization: the ints' range)
                    d = {5120: 127., 5121: 255., 5122: 32767., 5123: 65535.}[a['componentType']]; mn, mx = mn / d, mx / d
                for k in range(8):
                    c = np.array([mx[0] if k & 1 else mn[0], mx[1] if k & 2 else mn[1], mx[2] if k & 4 else mn[2], 1.0])
                    w = M @ c; lo[:] = np.minimum(lo, w[:3]); hi[:] = np.maximum(hi, w[:3])
        for c in nd.get('children', []): walk(c, M)
    for r in j['scenes'][j.get('scene', 0)]['nodes']: walk(r, np.eye(4))
    return lo, hi

d = json.loads(geo.read_text())
(models / 'cars').mkdir(parents=True, exist_ok=True)
for line in autos.read_text().splitlines():
    if not line.startswith('AUTO '): continue
    _, plik, x, y, z, yaw, dl = line.split(); x, y, z, yaw, dl = map(float, (x, y, z, yaw, dl))
    src = repo / 'public/assets/cars-src' / (plik + '.glb')
    if not src.exists() and os.environ.get('PODGLAD_AUTA'):
        src = Path(os.environ['PODGLAD_AUTA']) / (plik + '.glb')
        tex = src.parent / '_tekstury' / plik
        if tex.is_dir(): shutil.copytree(tex, models / 'cars' / '_tekstury' / plik, dirs_exist_ok=True)
    if not src.exists(): print(plik, 'MISSING', src); continue
    shutil.copy(src, models / 'cars' / src.name)
    lo, hi = glb_bounds(src); size = hi - lo
    ax = int(np.argmax(size[[0, 2]])) * 2        # the length's axis (x or z)
    s = dl / size[ax]
    a = math.radians(yaw)
    extra = 0.0 if ax == 2 else 90.0               # a model lying along x: turned so its length is along z
    a2 = math.radians(yaw + extra)
    c = (lo + hi) / 2
    # Unity local of the model's bottom centre (glTFast flips x): (-cx, miny, cz) x s, turned by the yaw about y
    lx, ly, lz = -c[0] * s, lo[1] * s, c[2] * s
    rx = lx * math.cos(a2) + lz * math.sin(a2); rz = -lx * math.sin(a2) + lz * math.cos(a2)
    q = [0.0, math.sin(a2 / 2), 0.0, math.cos(a2 / 2)]
    d['models'].append(dict(path='Assets/Source/Mistrzowie/cars/' + src.name, pos=[x - rx, y - ly, z - rz], yaw=yaw + extra, rot=q, scale=s, template=False, name=plik))
    print(plik, 'size', np.round(size, 3), 'axis', 'xyz'[ax], 'scale', round(s, 4))
geo.write_text(json.dumps(d))
