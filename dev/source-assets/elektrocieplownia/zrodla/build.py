import bpy, sys, os, json, time, math
sys.path.insert(0, '/home/claude/work')
import plant; from geo import M
ROOT = '/home/claude/work/Assets/Elektrocieplownia'; T = os.environ.get('EC_TEX') or ROOT + '/Textures/'
TINT = dict(CabDark=(0.19, 0.195, 0.205), PlasticBlack=(0.056, 0.056, 0.06), CabTrim=(1.0, 0.97, 0.9), CabSeat=(0.5, 0.51, 0.54), Rubber=(0.085, 0.083, 0.08), ConcreteDark=(.42, .41, .40), CladdingBlue=(.20, .34, .46), CladdingDark=(.33, .36, .38), SteelYellow=(.95, .66, .08), SteelGreen=(.24, .40, .33), SteelRed=(.62, .13, .09), SteelGrey=(.62, .65, .67), TruckPaint=(.060, .068, .077), TruckGreen=(.20, .62, .05), TruckTub=(.13, .14, .15))
SRC = dict(CabDark='CabLeather', PlasticBlack='CabLeather', CabTrim='CabLiner', CabSeat='CabCloth', Rubber='RubberWorn', ConcreteDark='Concrete', CladdingLight='Cladding', CladdingBlue='Cladding', CladdingDark='Cladding', SteelGrey='Steel', SteelYellow='Steel', SteelGreen='Steel', SteelRed='Steel', TruckGreen='TruckPaint', TruckTub='Steel')
# flat materials: colour, metallic, smoothness, emission
FLAT = dict(Void=((.006, .006, .007), 0, .1, None), Ceramic=((.16, .07, .045), 0, .75, None), RoadPaint=((.62, .62, .58), 0, .3, None), Glass=((.02, .028, .03), 0, .95, None),
            LampGlass=((.9, .85, .75), 0, .6, (1, .78, .50)), BeaconGlass=((.45, .02, .015), 0, .85, (1, .03, .015)), ScreenGlow=((.02, .03, .03), 0, .8, (.25, .75, .62)), Alu=((.58, .60, .62), 1, .68, None),
            TruckGlass=((.020, .030, .028), 0, .97, None), TruckGlassFar=((.012, .016, .018), 0, .96, None), GlassSmoke=((.010, .011, .012), 0, .90, None), GlossBlack=((.008, .008, .009), 0, .93, None), Chrome=((.82, .83, .85), 1, .93, None), Mirror=((.80, .82, .84), 1, .985, None), AluPolished=((.74, .75, .77), 1, .86, None),
            LampLens=((.62, .68, .74), .25, .97, (.92, .96, 1)), LampCover=((.9, .93, .95), 0, .98, None), LampBlack=((.012, .012, .013), 0, .80, None), LampTrim=((.20, .21, .22), 1, .80, None), TruckHead=((.75, .77, .78), .3, .9, (1, .93, .80)), TruckTail=((.42, .012, .010), 0, .85, (1, .03, .02)), TruckAmber=((.72, .25, .02), 0, .85, (1, .42, .04)), TruckReverse=((.7, .72, .74), 0, .85, (1, .97, .9)))
GLASS = dict(TruckGlass=.14, GlassSmoke=.80, LampCover=.03)
FLAT.update({k: FLAT['LampLens'] for k in ('LampHigh', 'LampFog', 'LampWork')}); FLAT.update({k: FLAT['TruckAmber'] for k in ('TruckBlinkL', 'TruckBlinkR', 'TruckBeacon')}); FLAT.update(TruckStop=FLAT['TruckTail'], MirrorL=FLAT['Mirror'], MirrorR=FLAT['Mirror'], ScreenDash=FLAT['ScreenGlow'], ScreenMid=FLAT['ScreenGlow'])
DETAIL = dict(Chimney=(15, 51), CoolingTower=(13, 22))   # repeats of the concrete detail map
NORM = dict(Concrete=1, Gravel=1.2, Coal=1.3)

def img(f, data=False):
    i = bpy.data.images.get(f) or bpy.data.images.load(T + f); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; return i

def material(name):
    mt = bpy.data.materials.get('EC_' + name)
    if mt: return mt
    mt = bpy.data.materials.new('EC_' + name); mt.use_nodes = True; nt = mt.node_tree; N = nt.nodes; L = nt.links; b = N['Principled BSDF']; mt.use_backface_culling = False
    if name in FLAT:
        c, me, sm, em = FLAT[name]; b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Metallic'].default_value = me; b.inputs['Roughness'].default_value = 1 - sm
        if em: b.inputs['Emission Color'].default_value = (*em, 1); b.inputs['Emission Strength'].default_value = 0
        if name in GLASS:      # see-through with full reflections, like 'Preserve Specular Lighting' in URP
            a = GLASS[name]; tr = N.new('ShaderNodeBsdfTransparent'); gl = N.new('ShaderNodeBsdfGlossy'); gl.inputs['Roughness'].default_value = 1 - sm; gl.inputs['Color'].default_value = (1, 1, 1, 1); df = N.new('ShaderNodeBsdfDiffuse'); df.inputs['Color'].default_value = (*c, 1)
            m1 = N.new('ShaderNodeMixShader'); m1.inputs[0].default_value = a; L.new(tr.outputs[0], m1.inputs[1]); L.new(df.outputs[0], m1.inputs[2]); fr = N.new('ShaderNodeFresnel'); fr.inputs[0].default_value = 1.5; ge = N.new('ShaderNodeNewGeometry'); io = N.new('ShaderNodeMix'); io.inputs[2].default_value = 1.5; io.inputs[3].default_value = 1 / 1.5; L.new(ge.outputs['Backfacing'], io.inputs[0]); L.new(io.outputs[0], fr.inputs[0]); m2 = N.new('ShaderNodeMixShader'); L.new(fr.outputs[0], m2.inputs[0]); L.new(m1.outputs[0], m2.inputs[1]); L.new(gl.outputs[0], m2.inputs[2]); L.new(m2.outputs[0], N['Material Output'].inputs['Surface']); return mt
        if name == 'Glass': b.inputs['Specular IOR Level'].default_value = .5
        return mt
    s = SRC.get(name, name); t = N.new('ShaderNodeTexImage')
    if name == 'Trees':
        t.image = img('Trees.png'); L.new(t.outputs[0], b.inputs['Base Color']); L.new(t.outputs[1], b.inputs['Alpha']); b.inputs['Roughness'].default_value = .9; return mt
    if name == 'GrilleMesh':
        t.image = img('GrilleMesh_BaseColor.jpg'); L.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .35; nm = N.new('ShaderNodeNormalMap'); q = N.new('ShaderNodeTexImage'); q.image = img('GrilleMesh_Normal.jpg', True); L.new(q.outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], b.inputs['Normal']); return mt
    if name in ('Signs', 'TruckDecals', 'TruckMark'): b.inputs['Specular IOR Level'].default_value = .5; t.image = img(name.replace('Mark', 'Decals') + '_BaseColor.jpg'); L.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .07 if name == 'TruckMark' else .5; return mt
    t.image = img(s + '_BaseColor.jpg'); colr = t.outputs[0]
    def mul(a, fac=None, val=None):
        m = N.new('ShaderNodeMix'); m.data_type = 'RGBA'; m.blend_type = 'MULTIPLY'; m.inputs[0].default_value = 1; L.new(a, m.inputs[6])
        if val: m.inputs[7].default_value = (*val, 1)
        else: L.new(fac, m.inputs[7])
        return m.outputs[2]
    if name in TINT: colr = mul(colr, val=TINT[name])
    mk = N.new('ShaderNodeTexImage'); mk.image = img(s + '_Mask.png', True); sp = N.new('ShaderNodeSeparateColor'); L.new(mk.outputs[0], sp.inputs[0])
    g = N.new('ShaderNodeMath'); g.operation = 'MULTIPLY_ADD'; L.new(sp.outputs[1], g.inputs[0]); g.inputs[1].default_value = .6; g.inputs[2].default_value = .4
    cmb = N.new('ShaderNodeCombineColor'); [L.new(g.outputs[0], cmb.inputs[i]) for i in range(3)]; colr = mul(colr, cmb.outputs[0]); L.new(colr, b.inputs['Base Color'])
    L.new(sp.outputs[0], b.inputs['Metallic']); inv = N.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1; L.new(mk.outputs[1], inv.inputs[1]); L.new(inv.outputs[0], b.inputs['Roughness'])
    nm = N.new('ShaderNodeNormalMap'); nt_ = N.new('ShaderNodeTexImage'); nt_.image = img(s + '_Normal.jpg', True); L.new(nt_.outputs[0], nm.inputs['Color']); nm.inputs['Strength'].default_value = NORM.get(s, 1); L.new(nm.outputs[0], b.inputs['Normal'])
    if name in DETAIL:
        uv = N.new('ShaderNodeUVMap'); mp = N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (*DETAIL[name], 1); L.new(uv.outputs[0], mp.inputs[0]); d = N.new('ShaderNodeTexImage'); d.image = img('Concrete_BaseColor.jpg'); L.new(mp.outputs[0], d.inputs[0])
        bc = N.new('ShaderNodeBrightContrast'); L.new(d.outputs[0], bc.inputs[0]); bc.inputs[1].default_value = .62; bc.inputs[2].default_value = .25; L.new(mul(colr, bc.outputs[0]), b.inputs['Base Color'])
    if name == 'Windows':
        e = N.new('ShaderNodeTexImage'); e.image = img('Windows_Emission.jpg'); L.new(e.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 0
    return mt

def mesh(name, m):
    me = bpy.data.meshes.new(name); me.from_pydata(m.v, [], m.f); uv = me.uv_layers.new(name='UVMap'); import numpy as np
    li = np.zeros(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', li); uv.data.foreach_set('uv', np.array(m.uv, np.float32)[li].ravel())
    for n in m.mats: me.materials.append(material(n))
    me.polygons.foreach_set('material_index', np.array(m.m, np.int32)); me.polygons.foreach_set('use_smooth', np.ones(len(m.f), bool)); me.update()
    if m.nr:      # exact normals from the distance field, automatic ones elsewhere
        nn = np.zeros((len(m.v), 3), np.float32); nn[list(m.nr)] = list(m.nr.values()); auto = np.zeros(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('normal', auto); auto = auto.reshape(-1, 3); z = np.abs(nn).sum(1) < 1e-6; nn[z] = auto[z]; me.normals_split_custom_set_from_vertices(nn.tolist())
    return me

def truck_objects(pose=None, lod=0, skip=('Usyp',)):
    """assemble the truck in Blender. pose: dict C=(x,y,yaw) N=(x,y,yaw) lift, steer, roll, load"""
    import truck, numpy as np; from mathutils import Matrix, Vector, Quaternion
    p = dict(C=(0, 0, 0), N=(0, 0, 0), lift=0, steer=0, roll=.4, load=1, gate=0, doorL=0, doorP=0, wheel=None, wipe=None); p.update(pose or {}); out = {}
    def frame(v): x, y, yaw = p[v]; return Matrix.Translation((x, y, 0)) @ Matrix.Rotation(yaw, 4, 'Z')
    tip = math.radians(p['lift']); H = Vector(truck.to_blender(truck.HINGE)); TR = frame('N') @ Matrix.Translation(H) @ Matrix.Rotation(-tip, 4, 'X') @ Matrix.Translation(-H)
    A = Vector(truck.to_blender(truck.RAM_A)); B = (frame('N').inverted() @ TR) @ Vector(truck.to_blender(truck.RAM_B)); ax = (B - A); L = ax.length; q = Vector((0, 0, 1)).rotation_difference(ax.normalized()).to_matrix().to_4x4()
    for n in truck.NODES:
        if n in skip: continue
        m, pv, an, v = truck.build(n, lod)
        if not m.f: continue
        o = bpy.data.objects.new('TIR_' + n, mesh('TIR_' + n, m)); bpy.context.collection.objects.link(o); M0 = Matrix.Translation(pv)
        if n.startswith('Kolo_P'): W = frame('C') @ M0 @ Matrix.Rotation(p['steer'], 4, 'Z') @ Matrix.Rotation(p['roll'], 4, 'X')
        elif 'Kolo' in n: W = frame(v) @ M0 @ Matrix.Rotation(p['roll'], 4, 'X')
        elif n in ('Wanna',): W = TR @ M0
        elif n == 'Ladunek': W = TR @ M0 @ Matrix.Translation((0, 0, -(1 - p['load']) * 1.9))
        elif n == 'Klapa': W = TR @ M0 @ Matrix.Rotation(math.radians(p['gate']), 4, 'X')
        elif n.startswith('Silownik'): k = int(n[-1]); W = frame('N') @ Matrix.Translation(A) @ q @ Matrix.Translation((0, 0, (L - 2.24) * k / 4))
        elif n.startswith('Drzwi'): W = frame('C') @ M0 @ Matrix.Rotation(math.radians(-p['doorL'] if n[-1] == 'L' else p['doorP']), 4, 'Z')
        elif n == 'Kierownica': W = frame('C') @ M0 @ Matrix.Rotation(math.radians(-(math.degrees(-p['steer']) * 12 if p['wheel'] is None else p['wheel'])), 4, Vector(truck.to_blender((-.50, 0, .866))))
        elif n.startswith('Wyciera') and p['wipe'] is not None:
            import cab; k = int(n[-1]); A_, B_ = cab.wiper_frame(k, cab.SWEEP[0])[1], cab.wiper_frame(k, p['wipe'])[1]; C_ = np.array([truck.to_blender(e) for e in np.eye(3)]).T; W = frame('C') @ M0 @ Matrix((C_ @ B_ @ A_.T @ C_.T).tolist()).to_4x4()
        else: W = frame(v if v != 'U' else 'N') @ M0
        o.matrix_world = W; out[n] = o
    return out

def module(name, lod):
    m = M(lod); plant.MODULES[name](m); return m

def export():
    os.makedirs(ROOT + '/Models', exist_ok=True); stats = {}
    for name in plant.MODULES:
        bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.unit_settings.scale_length = 1
        for lod in range(3):
            m = module(name, lod); o = bpy.data.objects.new(f'{name}_LOD{lod}', mesh(f'{name}_LOD{lod}', m)); bpy.context.collection.objects.link(o)
            tris = sum(len(f) - 2 for f in m.f); stats.setdefault(name, []).append(tris)
            if lod == 0:
                for an, p, yaw in m.anch: e = bpy.data.objects.new(an, None); e.location = p; bpy.context.collection.objects.link(e)
        bpy.ops.export_scene.fbx(filepath=f'{ROOT}/Models/EC_{name}.fbx', use_selection=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH', 'EMPTY'}, use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    bpy.ops.wm.read_factory_settings(use_empty=True); k = 0
    for i, j in plant.GROUND:
        m = M(0); plant.ground_tile(m, i, j); o = bpy.data.objects.new(f'Ground_{i}_{j}', mesh(f'Ground_{i}_{j}', m)); bpy.context.collection.objects.link(o); k += sum(len(f) - 2 for f in m.f)
    stats['Ground'] = [k] * 3
    bpy.ops.export_scene.fbx(filepath=f'{ROOT}/Models/EC_Ground.fbx', apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    import truck
    for fn, names in (('EC_Ciezarowka', [n for n in truck.NODES if n != 'Usyp']), ('EC_Usyp', ['Usyp'])):
        bpy.ops.wm.read_factory_settings(use_empty=True); T3 = [0, 0, 0]; seen = set()
        for n in names:
            for lod in range(3):
                m, pv, an, v = truck.build(n, lod)
                if not m.f: continue
                o = bpy.data.objects.new(f'TIR_{n}_LOD{lod}', mesh(f'TIR_{n}_LOD{lod}', m)); o.location = pv; bpy.context.collection.objects.link(o); T3[lod] += sum(len(f) - 2 for f in m.f)
                if lod == 0:
                    for a, p in an: e = bpy.data.objects.new(a, None); e.location = p; bpy.context.collection.objects.link(e)
        stats[fn[3:]] = T3
        bpy.ops.export_scene.fbx(filepath=f'{ROOT}/Models/{fn}.fbx', apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH', 'EMPTY'}, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    # placement empties: Unity reads positions from here, so no axis maths is needed there
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for i, (n, x, y) in enumerate(plant.LAYOUT): e = bpy.data.objects.new(f'PLACE_{i:02d}_{n}', None); e.location = (x, y, 0); bpy.context.collection.objects.link(e)
    bpy.ops.export_scene.fbx(filepath=f'{ROOT}/Models/EC_Layout.fbx', apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'EMPTY'}, add_leaf_bones=False, bake_anim=False)
    json.dump(stats, open('/home/claude/work/stats.json', 'w'))
    for k, v in stats.items(): print(k, v)
    tot = [sum(stats[n][l] for n, _, _ in plant.LAYOUT) for l in range(3)]; print('tir', stats['Ciezarowka'], stats['Usyp']); print('scene tris per LOD', tot)

def scene(skip=()):
    bpy.ops.wm.read_factory_settings(use_empty=True); ms = {}; A = []
    for n, x, y in plant.LAYOUT:
        if n in skip: continue
        if n == 'Ground':
            m = M(0); [plant.ground_tile(m, i, j) for i, j in plant.GROUND]; ms[n] = (mesh(n, m), [])
        if n not in ms: m = module(n, 0); ms[n] = (mesh(n, m), m.anch)
        o = bpy.data.objects.new(n, ms[n][0]); o.location = (x, y, 0); bpy.context.collection.objects.link(o)
        A += [(n, a, (p[0] + x, p[1] + y, p[2])) for a, p, _ in ms[n][1]]
    return A

if __name__ == '__main__': t = time.time(); export(); print('t', time.time() - t)
