"""Blender side of the mine: materials, scene, export, renders"""
import bpy, build, math, os, sys, json, numpy as np, time; from mathutils import Vector, Matrix, Quaternion
import mine, mk; from geo import M, TILE
KT = os.environ.get('KOP_TEX') or '/home/claude/work/Assets/Kopalnia/Textures/'
KSRC = {k: k for k in 'RockWall CoalSeam MineFloor DirtRoad ForestFloor RoadEdge Timber Planks Bark Roof Siding BrickOld Rust ConcreteOld TreadPlate Belt'.split()}; KSRC.update(SheetGreen='Sheet', SheetGrey='Sheet', SheetRed='Sheet', SheetSand='Sheet', CoalFace='CoalSeam', DuctYellow='CabCloth', BeltLoad='Coal')
KTINT = dict(SheetGreen=(.16, .27, .20), SheetGrey=(.55, .57, .58), SheetRed=(.42, .10, .07), SheetSand=(.62, .52, .36), DuctYellow=(1.5, .95, .12), BeltLoad=(1, 1, 1))
_i, _m = build.img, build.material
def img(f, data=False):
    if os.path.exists(KT + f):
        i = bpy.data.images.get('K_' + f) or bpy.data.images.load(KT + f); i.name = 'K_' + f; i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; return i
    return _i(f, data)
build.img = img
def material(name):
    mt = bpy.data.materials.get('EC_' + name)
    if mt: return mt
    if name == 'Netting':
        mt = bpy.data.materials.new('EC_Netting'); mt.use_nodes = True; N = mt.node_tree.nodes; L = mt.node_tree.links; b = N['Principled BSDF']; t = N.new('ShaderNodeTexImage'); t.image = img('Netting.png'); L.new(t.outputs[0], b.inputs['Base Color']); L.new(t.outputs[1], b.inputs['Alpha']); b.inputs['Roughness'].default_value = .7; b.inputs['Metallic'].default_value = .6; n = N.new('ShaderNodeTexImage'); n.image = img('Netting_Normal.jpg', True); nm = N.new('ShaderNodeNormalMap'); L.new(n.outputs[0], nm.inputs[1]); L.new(nm.outputs[0], b.inputs['Normal']); return mt
    if name == 'MineSigns':
        mt = bpy.data.materials.new('EC_MineSigns'); mt.use_nodes = True; N = mt.node_tree.nodes; b = N['Principled BSDF']; t = N.new('ShaderNodeTexImage'); t.image = img('MineSigns_BaseColor.jpg'); mt.node_tree.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .45; return mt
    if name in ('LampMine', 'LampYard', 'HelmetLamp'): build.FLAT[name] = ((.9, .88, .8), 0, .85, (1, .80, .55))
    if name in ('SignalRed', 'SignalGreen'): build.FLAT[name] = (((.35, .02, .015), (.02, .22, .06))[name == 'SignalGreen'], 0, .85, ((1, .04, .02), (.05, 1, .25))[name == 'SignalGreen'])
    if name == 'MineWindow': build.FLAT[name] = ((.022, .027, .028), 0, .94, (1, .72, .42))
    if name == 'GlassMine': build.FLAT[name] = ((.03, .035, .035), 0, .93, None); build.GLASS[name] = .30
    if name.startswith('R_'): build.SRC[name] = name
    if name in KSRC: build.SRC[name] = KSRC[name]
    if name in KTINT: build.TINT[name] = KTINT[name]
    return _m(name)
build.material = material
def obj(name, m, parent=None):
    o = bpy.data.objects.new(name, build.mesh(name, m)); bpy.context.collection.objects.link(o); return o
def scene(mods=None, lod=0):
    A = []
    for n, f in mine.MODULES.items():
        if mods and n not in mods: continue
        m = M(lod); f(m)
        if m.f: obj(n, m)
        A += [(n, a, p, y) for a, p, y in m.anch]
    if hasattr(mine, 'NODES'):
        for n, (f, pv) in mine.NODES.items():
            if mods and n not in mods and 'nodes' not in mods: continue
            m = M(lod); f(m); o = obj(n, m); o.location = pv
    return A
def light(kind, loc, P, col, r=.1, rot=None, spot=None, size=None):
    d = bpy.data.lights.new('l', kind); d.energy = P; d.color = col; d.shadow_soft_size = r; o = bpy.data.objects.new('l', d); o.location = loc; bpy.context.collection.objects.link(o)
    if spot: d.spot_size = math.radians(spot); d.spot_blend = .5
    if rot is not None: o.rotation_euler = Vector(rot).to_track_quat('-Z', 'Y').to_euler()
    return o
def render(out, W, H, spp, view, mods, mode, ex, extra=None):
    bpy.ops.wm.read_factory_settings(use_empty=True); t = time.time(); A = scene(mods); print('mesh', round(time.time() - t, 1), sum(len(o.data.polygons) for o in bpy.data.objects if o.type == 'MESH'), flush=True); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; c = sc.cycles; c.samples = spp; c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'; c.use_adaptive_sampling = True; c.adaptive_threshold = .03; c.max_bounces = 6; c.diffuse_bounces = 4; c.glossy_bounces = 3; c.transparent_max_bounces = 24; c.caustics_reflective = False; c.caustics_refractive = False; c.use_light_tree = True; c.sample_clamp_indirect = 6; sc.render.resolution_x, sc.render.resolution_y = W, H; w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']
    if mode == 'under': bg.inputs[0].default_value = (.5, .6, .8, 1); bg.inputs[1].default_value = .0
    else:
        h = os.environ.get('HDRI'); nt = w.node_tree; e = nt.nodes.new('ShaderNodeTexEnvironment'); e.image = bpy.data.images.load(h); mp = nt.nodes.new('ShaderNodeMapping'); tc = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(tc.outputs['Generated'], mp.inputs[0]); nt.links.new(mp.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], bg.inputs[0]); mp.inputs['Rotation'].default_value[2] = math.radians(float(os.environ.get('HROT', '0'))); bg.inputs[1].default_value = float(os.environ.get('HPOW', '1'))
    on = [p for n, a, p, y in A if 'Lampa' in a]
    for p in on: light('POINT', p, 75 if mode == 'under' else float(os.environ.get('LAMPA', '20')), (1, .78, .52), .07)
    for lm in [q for q in (bpy.data.materials.get('EC_LampMine'), bpy.data.materials.get('EC_LampYard')) if q]: lm.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 60 if mode == 'under' else 10
    if extra: extra(sc, A)
    sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'; sc.view_settings.exposure = ex; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 93
    for k, v in enumerate(view.split(';')):
        v, lens = v.split('@'); a, b = [tuple(float(q) for q in s.split(',')) for s in v.split('>')]; cd = bpy.data.cameras.new('C'); co = bpy.data.objects.new('C', cd); bpy.context.collection.objects.link(co); co.location = a; co.rotation_euler = (Vector(b) - Vector(a)).to_track_quat('-Z', 'Y').to_euler(); cd.lens = float(lens); cd.sensor_width = 36; cd.clip_start = .05; cd.clip_end = 5000; sc.camera = co; f = out if k == 0 else out.replace('.jpg', f'_{k}.jpg'); sc.render.filepath = os.path.abspath(f); t = time.time(); bpy.ops.render.render(write_still=True); print('T', f, round(time.time() - t, 1), flush=True)

def train(y, lift=0., n=3, load=1, A=None):
    """loco and tubs standing on the main track, loco at y heading north (Blender preview only)"""
    import bpy; x = mine.GX + mine.TRK; z = mine.LV + .165; R = Matrix.Rotation(math.pi / 2, 4, 'Z'); G = []
    def put(fn, nm, M4): m = M(0); fn(m); o = obj(nm, m); o.matrix_world = M4; G.append(o); return m
    L = Matrix.Translation((x, y, z)) @ R; put(mine.Loco, 'Lok', L); [put(mine.Loco_wheels, 'LokKola', L @ Matrix.Translation((a, 0, .22))) for a in (-.52, .52)]
    for i in range(n):
        C = Matrix.Translation((x, y - 2.62 - i * 2.14, z)) @ R; put(mine.Cart_frame, 'Rama', C); [put(mine.Cart_wheels, 'Kola', C @ Matrix.Translation((a, 0, .165 + .05))) for a in (-.42, .42)]
        H = C @ Matrix.Translation((0, .33, .60)) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Rotation(math.radians(lift if i == 0 else 0), 4, 'X'); put(mine.Cart_tub, 'Wanna', H)
        if load: put(mine.Cart_coal, 'Wegiel', H)
def forest(sc, A, n=1100, near=True, seed=4):
    """scanned firs and pines round the clearing, forest floor with the openings the game terrain needs as well"""
    import bpy; g = np.random.default_rng(seed)
    with bpy.data.libraries.load('/home/claude/work/real/las2.blend') as (a, b): b.objects = [o for o in a.objects if o.startswith('LAS_')]
    for mt in {m for o in b.objects for m in o.data.materials if m}:      # the vertex colour that the fir multiplies with was lost in simplification
        for q in mt.node_tree.nodes:
            if q.type == 'TEX_IMAGE':
                for l in list(q.outputs[0].links):
                    if l.to_socket.name == 'A': mt.node_tree.links.new(q.outputs[0], mt.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
    for mt in {m for o in b.objects for m in o.data.materials if m and ('twig' in m.name or 'fern' in m.name or 'shrub' in m.name)}:      # translucent needles
        nt = mt.node_tree; p = nt.nodes.get('Principled BSDF')
        if not p or not p.inputs['Base Color'].links: continue
        src = p.inputs['Base Color'].links[0].from_socket; br = nt.nodes.new('ShaderNodeMix'); br.data_type = 'RGBA'; br.blend_type = 'MULTIPLY'; br.inputs[0].default_value = 1; br.inputs[7].default_value = (1.35, 1.35, 1.15, 1); nt.links.new(src, br.inputs[6]); nt.links.new(br.outputs[2], p.inputs['Base Color']); tl = nt.nodes.new('ShaderNodeBsdfTranslucent'); nt.links.new(br.outputs[2], tl.inputs[0]); mx = nt.nodes.new('ShaderNodeMixShader'); mx.inputs[0].default_value = .35; out = [q for q in nt.nodes if q.type == 'OUTPUT_MATERIAL'][0]; old = out.inputs['Surface'].links[0].from_socket; tr = nt.nodes.new('ShaderNodeBsdfTransparent'); al = p.inputs['Alpha']; m2 = nt.nodes.new('ShaderNodeMixShader'); nt.links.new(tr.outputs[0], m2.inputs[1]); nt.links.new(tl.outputs[0], m2.inputs[2]); (nt.links.new(al.links[0].from_socket, m2.inputs[0]) if al.links else setattr(m2.inputs[0], 'default_value', 1)); nt.links.new(old, mx.inputs[1]); nt.links.new(m2.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], out.inputs['Surface'])
    T = [o for o in b.objects if 'fir_' in o.name or 'pine' in o.name]; U = [o for o in b.objects if o not in T and 'rock' not in o.name and 'nettle' not in o.name]; U = U * 3 + [o for o in b.objects if 'rock04' in o.name]; W_ = np.array([3. if 'fir_tree' in o.name else 1.5 if 'pine' in o.name else 1. for o in T]); W_ /= W_.sum(); F32 = np.float32
    def place(o, x, y, z, s, a): q = bpy.data.objects.new('i', o.data); q.location = (x, y, z); q.scale = (s, s, s); q.rotation_euler = (0, 0, a); bpy.context.collection.objects.link(q)
    k = 0; XY = np.stack([g.uniform(-135, 160, 60000), g.uniform(-150, 140, 60000)], -1); d = mine.d_yard(XY.astype(F32)); ins = (XY[:, 0] > -47.5) & (XY[:, 0] < 69.5) & (XY[:, 1] > -45.5) & (XY[:, 1] < 38.5); mnd = (XY[:, 0] > 50) & (XY[:, 0] < 79) & (np.abs(XY[:, 1] - mine.DY) < 8); ok = (d > 4.5) & ~ins & ~mnd; XY = XY[ok]; d = d[ok]; taken = []; from scipy.spatial import cKDTree
    for (x, y), dd in zip(XY, d):
        if k >= n: break
        if g.random() > math.exp(-max(0, dd - 12) / 45): continue
        if taken and min((x - a_) ** 2 + (y - b_) ** 2 for a_, b_ in taken[-400:]) < 4.5: continue
        taken.append((x, y)); o = T[int(g.choice(len(T), p=W_))]; place(o, x, y, -.05, g.uniform(.85, 1.35), g.random() * 6.28); k += 1
    for i in range(2600 if near else 0):
        x, y = g.uniform(-62, 82), g.uniform(-82, 52); d = float(mine.d_yard(np.array([[x, y]], F32))[0])
        if d < 1.6 or d > 26: continue
        o = U[int(g.integers(len(U)))]; place(o, x, y, float(mine.mound_z(np.array([x]), np.array([y]))[0]) + .03, g.uniform(.7, 1.25), g.random() * 6.28)
    X = np.concatenate([np.arange(-400, -60, 20.), np.arange(-60, 90, 1.25), np.arange(90, 420, 20.)]); Y = np.concatenate([np.arange(-420, -90, 20.), np.arange(-90, 60, 1.25), np.arange(60, 420, 20.)]); XX, YY = np.meshgrid(X, Y, indexing='ij'); P = np.stack([XX.ravel(), YY.ravel()], -1).astype(F32); q = np.stack([P[:, 0], P[:, 1], P[:, 0] * 0], -1).astype(float); w = np.clip((mine.d_yard(P) - 1.5) / 6, 0, 1); Z = -.03 + w * (.35 * (mk.vn(q, (9, 9, 9), .3) - .35) + .10 * (mk.vn(q, (2, 2, 2), .8) - .5)); ny = len(Y); m = M(0)
    fc = [(i * ny + j, (i + 1) * ny + j, (i + 1) * ny + j + 1, i * ny + j + 1) for i in range(len(X) - 1) for j in range(ny - 1) if not (50.3 < X[i] + .6 < 70 and 20.2 < Y[j] + .6 < 26) and not (math.hypot(X[i] + .6 - mine.SX, Y[j] + .6 - mine.SY) < 3)]; m.add(np.stack([XX.ravel(), YY.ravel(), Z], -1), fc, [(a / 4, b_ / 4) for a, b_ in P], 'ForestFloor'); obj('Teren', m)

def ropes(z=0.06):
    """hoist ropes: cage - sheave - underside of the drum (in Unity a script draws them)"""
    m = M(0); D = mine.DRUM; r, rd = 1.15, .97; a = math.radians(131.8); n = mk.V3(0, math.cos(a), math.sin(a))
    for i, (x, y) in enumerate(mine.SHE):
        top = mk.V3(x, y, mine.HZ); mk.tube(m, [mk.V3(x, D[1], D[2]) - n * rd, top + n * r], .018, 'SteelGrey', 6, caps=False); mk.tube(m, [top + mk.V3(0, math.cos(t) * r, math.sin(t) * r) for t in np.linspace(0, a, 16)], .018, 'SteelGrey', 6, up=(1, 0, 0), caps=False); mk.tube(m, [mk.V3(x, mine.SY, mine.HZ), mk.V3(x, mine.SY, z + 3.65)], .018, 'SteelGrey', 6, up=(1, 0, 0), caps=False)
    return obj('Liny', m)

def props(only=None, lid=0.):
    """scanned props at the same places as in the Unity prefab (rekw.json: mine x, height, z north, Unity euler angles)"""
    K = {}; X = json.load(open('/home/claude/work/krek.json'))
    for n, x, h, z, ex, ey, ez in json.load(open('/home/claude/work/rekw.json')):
        if only and not only(x, h, z): continue
        if n not in K:
            a = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'/home/claude/work/Assets/Kopalnia/Models/KOP_R_{n}.fbx'); new = [o for o in bpy.data.objects if o not in a]; K[n] = []
            for o in new:
                if not o.name.split('.')[0].endswith('_LOD0'): bpy.data.objects.remove(o); continue
                for s in o.material_slots:
                    if not s.material.get('ok'): s.material.name = 'stary'
                    s.material = material('R_' + n); s.material['ok'] = 1
                K[n].append((o.data, Matrix(o.matrix_world), 'wieko' in o.name)); bpy.data.objects.remove(o)
        # Unity (x, y, z) left-handed, Euler order z, x, y -> Blender (x, z, y)
        R = Matrix.Rotation(math.radians(-ey), 4, 'Z') @ Matrix.Rotation(math.radians(-ex), 4, 'X') @ Matrix.Rotation(math.radians(-ez), 4, 'Y')
        for d, W, w in K[n]: q = bpy.data.objects.new(n, d); bpy.context.collection.objects.link(q); q.matrix_world = Matrix.Translation((x, z, h)) @ R @ W @ (Matrix.Rotation(math.radians(-lid), 4, 'X') if w else Matrix.Identity(4))
