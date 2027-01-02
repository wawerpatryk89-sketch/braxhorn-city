"""props for the mine from Poly Haven scans (CC0): FBX with three detail levels, 4K maps in the layout of this package"""
import bpy, sys, json, os, math, numpy as np; sys.path.insert(0, '/home/claude/work/real'); from fetch import model; from PIL import Image; from mathutils import Vector, Matrix; Image.MAX_IMAGE_PIXELS = None
T = '/home/claude/work/Assets/Kopalnia/Textures/'; R = '/home/claude/work/Assets/Kopalnia/Models/'; INFO = {}
IDS = dict(wooden_military_crate='Skrzynia', picke_dirty_01='Kilof', rusted_spade_01='Lopata', sledgehammer_01='Mlot', binder_notebook='Lista', metal_toolbox='Skrzynka', bench_vice_01='Imadlo', medical_box='Apteczka', Barrel_01='Beczka', hand_truck='Wozek_reczny', wooden_bucket_02='Wiadro', cardboard_box_01='Paczka')
SKIP = ('Icosphere', 'binder_notebook')
def go(i, n):
    d = model(i, '4k'); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=d + '/m.gltf'); [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o.name in SKIP]; O = [o for o in bpy.data.objects if o.type == 'MESH']; g = json.load(open(d + '/m.gltf')); mats = {}
    for k, m in enumerate(g['materials']):
        p = m.get('pbrMetallicRoughness', {}); uri = lambda t: d + '/' + g['images'][g['textures'][t['index']]['source']]['uri'] if t else None; c, a, nm = uri(p.get('baseColorTexture')), uri(p.get('metallicRoughnessTexture')), uri(m.get('normalTexture')); N = f'R_{n}' + (f'_{k}' if len(g['materials']) > 1 else ''); mats[m['name']] = N
        im = Image.open(c).convert('RGB'); sz = im.size; im.save(T + N + '_BaseColor.jpg', quality=88, optimize=True)
        (Image.open(nm).convert('RGB') if nm else Image.new('RGB', (64, 64), (128, 128, 255))).save(T + N + '_Normal.jpg', quality=88, optimize=True)
        q = Image.open(a).convert('RGB').resize((2048, 2048), Image.LANCZOS) if a else Image.new('RGB', (64, 64), (255, int(255 * p.get('roughnessFactor', .8)), int(255 * p.get('metallicFactor', 0)))); ao, ro, me = q.split(); Image.merge('RGBA', (me, ao, Image.new('L', q.size, 0), ro.point(lambda v: 255 - v))).save(T + N + '_Mask.png', optimize=True, compress_level=6); print('  mapy', N, sz, flush=True)
    for m in bpy.data.materials: m.name = 'EC_' + mats.get(m.name, m.name)
    for o in O: o.data.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4); o.parent = None
    A = np.concatenate([np.array([v.co[:] for v in o.data.vertices]) for o in O]); lo, hi = A.min(0), A.max(0); names = [(o.name, len(o.data.polygons), tuple(round(float(x), 2) for x in np.array([v.co[:] for v in o.data.vertices]).mean(0))) for o in O]
    keep = []; parts = {'': O}
    if n == 'Skrzynia' and any('lid' in o.name.lower() for o in O): parts = {'': [o for o in O if 'lid' not in o.name.lower()], '_wieko': [o for o in O if 'lid' in o.name.lower()]}
    c0 = Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2])); st = {}
    for suf, L in parts.items():
        bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in L]; bpy.context.view_layer.objects.active = L[0]
        if len(L) > 1: bpy.ops.object.join()
        b = bpy.context.view_layer.objects.active; b.data.transform(Matrix.Translation(-c0)); piv = Vector((0, 0, 0))
        if suf: P = np.array([v.co[:] for v in b.data.vertices]); piv = Vector((0, float(P[:, 1].max()), float(P[:, 2].min()))); b.data.transform(Matrix.Translation(-piv)); INFO[n + '_zawias'] = [round(x, 4) for x in piv]
        n0 = sum(len(f.vertices) - 2 for f in b.data.polygons); st[suf] = [n0]; b.name = f'{n}{suf}_LOD0'; b.location = piv
        for l, want in ((1, .28), (2, .07)):
            c = b.copy(); c.data = b.data.copy(); bpy.context.collection.objects.link(c); c.name = f'{n}{suf}_LOD{l}'; m = c.modifiers.new('d', 'DECIMATE'); m.ratio = max(want, min(1, 60 / n0)); bpy.context.view_layer.objects.active = c; bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.ops.object.modifier_apply(modifier='d'); st[suf].append(sum(len(f.vertices) - 2 for f in c.data.polygons))
    [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o.type != 'MESH']
    bpy.ops.export_scene.fbx(filepath=R + f'KOP_R_{n}.fbx', use_selection=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='OFF', bake_anim=False, path_mode='STRIP')
    INFO[n] = dict(scan=i, dim=[round(float(x), 3) for x in hi - lo], tris=st, mats=list(mats.values()), authors=list(json.load(open(d + '/info.json'))['authors'])); print(n, INFO[n], names[:6], flush=True)
for i, n in IDS.items():
    if len(sys.argv) < 2 or n in sys.argv[1:]: go(i, n)
old = json.load(open('/home/claude/work/krek.json')) if os.path.exists('/home/claude/work/krek.json') else {}; old.update(INFO); json.dump(old, open('/home/claude/work/krek.json', 'w'), indent=1)
