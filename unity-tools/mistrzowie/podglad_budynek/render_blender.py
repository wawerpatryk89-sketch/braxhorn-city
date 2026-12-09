"""ACCEPTANCE RENDERS of a building the region's generator makes (owner 8.12.2026 23:03: "Jak to normalne zdjęcie banku do
akceptacji, inaczej się nie puszcza"; 23:04 "PULS ... Najbardziej realistycznie wygląda ... tak ma być wszystko").

Blender (the `bpy` module, Cycles on the CPU, path traced, denoised) renders what the C# generator placed, recorded by the preview
runner (Program.cs on the shim: podglad.json - the triangles by material with the game's UVs and colour gains; modele.json - the
Poly Haven models it placed): the same Poly Haven maps the game tiles (2k colour, GL normal, roughness), polished gold as a metal,
glass as glass, the LED lines and panels as light, the interior lamps as lamps, a physical sky with the sun. Unity's left-handed
y-up space becomes Blender's right-handed z-up one by swapping y and z (each triangle's winding turned with it).
This is NOT a screenshot of Unity or of the phone: the game's own shader (CityStaticPBR) is simpler; the geometry, the materials'
maps and colours and the placing are the game's.

  python render_blender.py <podglad.json> <modele.json> <tex dir> <models dir> <views.json> <out prefix> [samples] [width] [height]
views.json: [{"name": "...", "eye": [x, y, z], "at": [x, y, z], "lens": 28, "exposure": 0, "night": false}] in plan units (x K).
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

podglad, modele, texdir, modeldir, viewsf, out = sys.argv[1:7]
SAMPLES = int(sys.argv[7]) if len(sys.argv) > 7 else 48
W = int(sys.argv[8]) if len(sys.argv) > 8 else 1440
H = int(sys.argv[9]) if len(sys.argv) > 9 else 810
D = json.loads(Path(podglad).read_text())
K = D['K']
TEX = Path(texdir)


def B(p):
    """Unity (x, y, z) -> Blender (x, z, y)."""
    return (p[0], p[2], p[1])


bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = SAMPLES
scene.cycles.use_denoising = True
scene.cycles.max_bounces = 8
scene.cycles.transparent_max_bounces = 64      # the forest's cards one behind another (8: the far ones went black)
scene.render.resolution_x, scene.render.resolution_y = W, H
import os
# Khronos PBR Neutral: the albedos as they are, the gold stays gold (AgX bleached it to cream on the 9.12 renders)
scene.view_settings.view_transform = os.environ.get('PODGLAD_TON', 'Khronos PBR Neutral')
if scene.view_settings.view_transform == 'AgX':
    scene.view_settings.look = os.environ.get('PODGLAD_LOOK', 'AgX - Medium High Contrast')


def image(name, colour):
    p = TEX / name
    if not p.exists():
        return None
    img = bpy.data.images.load(str(p), check_existing=True)
    img.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'
    return img


mats = {}


def material(m):
    key = m['name']
    if key in mats:
        return mats[key]
    mat = bpy.data.materials.new(key)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes['Principled BSDF']
    c = m['color']
    bsdf.inputs['Base Color'].default_value = (min(c[0], 1), min(c[1], 1), min(c[2], 1), 1)
    bsdf.inputs['Roughness'].default_value = m['roughness']
    bsdf.inputs['Metallic'].default_value = m['metallic']
    slug = m['slug'] or ''                                                 # a plain colour (Surface) has none
    if slug in ('@ekran', '@led', '@telebim'):                             # the TOP 10 board's screen: the page painted (it shines);
        # '@led': a 192 x 96 LED picture (PODGLAD_LED), each a square as the game's point filter; '@telebim': the live screens'
        # picture (PODGLAD_TELEBIM: rendered from a track camera's place)
        img = bpy.data.images.load(os.environ[{'@ekran': 'PODGLAD_EKRAN', '@led': 'PODGLAD_LED', '@telebim': 'PODGLAD_TELEBIM'}[slug]], check_existing=True)
        tc = nt.nodes.new('ShaderNodeTexCoord'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = img
        if slug == '@led':
            t.interpolation = 'Closest'
        nt.links.new(tc.outputs['UV'], t.inputs['Vector'])
        # the game draws it unlit over the panel (Braxhorn/ChampionsTablica): its own colours, no reflection of the sky
        bsdf.inputs['Base Color'].default_value = (0, 0, 0, 1); bsdf.inputs['Roughness'].default_value = 1.0
        bsdf.inputs['Specular IOR Level'].default_value = 0.0
        nt.links.new(t.outputs['Color'], bsdf.inputs['Emission Color']); bsdf.inputs['Emission Strength'].default_value = 1.25
        mats[key] = mat
        return mat
    if slug == '@las':                                                     # the forest's cards: the game's atlas, cut out at 0.5
        atlas = bpy.data.images.load('/home/claude/mm/unity-city/Assets/Source/Mistrzowie/Las/las_atlas.png', check_existing=True)
        tc = nt.nodes.new('ShaderNodeTexCoord'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = atlas
        nt.links.new(tc.outputs['UV'], t.inputs['Vector'])
        mul = nt.nodes.new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs['Factor'].default_value = 1.0
        nt.links.new(t.outputs['Color'], mul.inputs['A']); mul.inputs['B'].default_value = (c[0], c[1], c[2], 1)
        nt.links.new(mul.outputs['Result'], bsdf.inputs['Base Color'])
        cut = nt.nodes.new('ShaderNodeMath'); cut.operation = 'GREATER_THAN'; cut.inputs[1].default_value = .5
        nt.links.new(t.outputs['Alpha'], cut.inputs[0]); nt.links.new(cut.outputs['Value'], bsdf.inputs['Alpha'])
        bsdf.inputs['Roughness'].default_value = 1.0
        mats[key] = mat
        return mat
    if slug == '@shader:Braxhorn/Ognisko':                                # 9.12 the beach fire's flames: 17:26 the owner's own fire
        # (Braxhorn/Ognisko plays his flipbook): one of his frames (PODGLAD_OGIEN, a cell cut from ogien_klatki.png),
        # premultiplied as the game's - its light added, the scene behind dimmed by its cover (Blend One OneMinusSrcAlpha)
        nt.nodes.remove(bsdf)
        if not os.environ.get('PODGLAD_OGIEN'):
            print('OGIEN: no PODGLAD_OGIEN frame - the flames left out (as the game without his pack)')
            nt.links.new(nt.nodes.new('ShaderNodeBsdfTransparent').outputs['BSDF'], nt.nodes['Material Output'].inputs['Surface'])
            mats[key] = mat
            return mat
        img = bpy.data.images.load(os.environ['PODGLAD_OGIEN'], check_existing=True); img.alpha_mode = 'CHANNEL_PACKED'
        tc = nt.nodes.new('ShaderNodeTexCoord'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = img; t.extension = 'CLIP'
        nt.links.new(tc.outputs['UV'], t.inputs['Vector'])
        em = nt.nodes.new('ShaderNodeEmission'); em.inputs['Strength'].default_value = 1.15
        nt.links.new(t.outputs['Color'], em.inputs['Color'])
        cz = nt.nodes.new('ShaderNodeEmission'); cz.inputs['Color'].default_value = (0, 0, 0, 1); cz.inputs['Strength'].default_value = 0
        kr = nt.nodes.new('ShaderNodeMath'); kr.operation = 'MULTIPLY'; kr.inputs[1].default_value = .92
        nt.links.new(t.outputs['Alpha'], kr.inputs[0])
        tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mix = nt.nodes.new('ShaderNodeMixShader')
        nt.links.new(kr.outputs['Value'], mix.inputs['Fac']); nt.links.new(tr.outputs['BSDF'], mix.inputs[1]); nt.links.new(cz.outputs['Emission'], mix.inputs[2])
        add = nt.nodes.new('ShaderNodeAddShader')
        nt.links.new(mix.outputs['Shader'], add.inputs[0]); nt.links.new(em.outputs['Emission'], add.inputs[1])
        nt.links.new(add.outputs['Shader'], nt.nodes['Material Output'].inputs['Surface'])
        mats[key] = mat
        return mat
    if slug.startswith('@obraz:'):                                         # a picture on its own UVs (the tape's red / white
        # stripes, a screen's photo): its colours, its alpha cut at 0.5 as the game's cutout, its glow where it shines
        img = bpy.data.images.load(slug[7:], check_existing=True)
        tc = nt.nodes.new('ShaderNodeTexCoord'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = img
        nt.links.new(tc.outputs['UV'], t.inputs['Vector'])
        nt.links.new(t.outputs['Color'], bsdf.inputs['Base Color'])
        if img.channels == 4:
            cut = nt.nodes.new('ShaderNodeMath'); cut.operation = 'GREATER_THAN'; cut.inputs[1].default_value = .5
            nt.links.new(t.outputs['Alpha'], cut.inputs[0]); nt.links.new(cut.outputs['Value'], bsdf.inputs['Alpha'])
        e = m['emission']
        if e[0] + e[1] + e[2] > 0:
            nt.links.new(t.outputs['Color'], bsdf.inputs['Emission Color']); bsdf.inputs['Emission Strength'].default_value = max(e)
        mats[key] = mat
        return mat
    if slug == '@zloto':                                                   # ZlotoPolerowane: polished gold
        bsdf.inputs['Base Color'].default_value = (1.0, 0.68, 0.24, 1)
        bsdf.inputs['Metallic'].default_value = 1.0
        bsdf.inputs['Roughness'].default_value = 0.16
    elif slug:
        colour_slug, surface_slug = (slug.split('|') + [None])[:2]
        surface_slug = surface_slug or colour_slug
        tc = nt.nodes.new('ShaderNodeTexCoord')
        mp = nt.nodes.new('ShaderNodeMapping')
        s = 1.0 / max(1e-3, m['tile'])
        mp.inputs['Scale'].default_value = (s, s, s)
        nt.links.new(tc.outputs['UV'], mp.inputs['Vector'])
        diff = image(colour_slug + '_diff.jpg', True)
        if diff:
            t = nt.nodes.new('ShaderNodeTexImage'); t.image = diff
            nt.links.new(mp.outputs['Vector'], t.inputs['Vector'])
            mul = nt.nodes.new('ShaderNodeMix'); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'
            mul.inputs['Factor'].default_value = 1.0
            nt.links.new(t.outputs['Color'], mul.inputs['A'])
            # the game's colour gain (Fotoskan) is a gamma-space factor that may exceed 1: in linear light it is its square-ish
            gain = [max(0.0, v) ** 2.2 for v in c[:3]]
            mul.inputs['B'].default_value = (gain[0], gain[1], gain[2], 1)
            nt.links.new(mul.outputs['Result'], bsdf.inputs['Base Color'])
        nor = image(surface_slug + '_nor.jpg', False)
        if nor:
            t = nt.nodes.new('ShaderNodeTexImage'); t.image = nor
            nt.links.new(mp.outputs['Vector'], t.inputs['Vector'])
            nm = nt.nodes.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = .06 if colour_slug in ('nero_marquina', 'nero_bank') else .8
            nt.links.new(t.outputs['Color'], nm.inputs['Color']); nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
        rough = image(surface_slug + '_rough.jpg', False)
        if rough and colour_slug not in ('nero_marquina', 'nero_bank'):
            t = nt.nodes.new('ShaderNodeTexImage'); t.image = rough
            nt.links.new(mp.outputs['Vector'], t.inputs['Vector'])
            nt.links.new(t.outputs['Color'], bsdf.inputs['Roughness'])
        if colour_slug in ('nero_marquina', 'nero_bank'):
            bsdf.inputs['Roughness'].default_value = 0.12                     # polished stone
        if 'posadzka' in key or 'blat' in key:
            bsdf.inputs['Roughness'].default_value = 0.18                     # the hall's polished floor, the counters' tops
            for l in list(nt.links):
                if l.to_socket == bsdf.inputs['Roughness']:
                    nt.links.remove(l)
    e = m['emission']
    if e[0] + e[1] + e[2] > 0:
        mx = max(e)
        bsdf.inputs['Emission Color'].default_value = (e[0] / mx, e[1] / mx, e[2] / mx, 1)
        bsdf.inputs['Emission Strength'].default_value = mx * (1.6 if 'led_zloty' in key else 6.0 if 'panel' in key or 'led' in key else 2.5)
    if m['transparent']:
        frost = 'trawiona' in key
        bsdf.inputs['Transmission Weight'].default_value = .65 if frost else 1.0
        bsdf.inputs['Roughness'].default_value = .55 if frost else .02
        bsdf.inputs['IOR'].default_value = 1.45
        tint = c[:3] if not frost else (0.95, 0.96, 0.97)
        bsdf.inputs['Base Color'].default_value = (min(1, tint[0] * 1.6), min(1, tint[1] * 1.6), min(1, tint[2] * 1.6), 1)
    mats[key] = mat
    return mat


# ---- the generator's geometry
for i, p in enumerate(D['partie']):
    v, n, uv, t = p['v'], p['n'], p['uv'], p['t']
    verts = [B(v[3 * k:3 * k + 3]) for k in range(len(v) // 3)]
    faces = [(t[k], t[k + 2], t[k + 1]) for k in range(0, len(t), 3)]
    me = bpy.data.meshes.new(p['m']['name'])
    me.from_pydata(verts, [], faces)
    me.validate(clean_customdata=False)
    uvl = me.uv_layers.new(name='UV')
    for poly in me.polygons:
        poly.use_smooth = True
        for li in poly.loop_indices:
            vi = me.loops[li].vertex_index
            uvl.data[li].uv = (uv[2 * vi], uv[2 * vi + 1])
    normals = [B(n[3 * k:3 * k + 3]) for k in range(len(n) // 3)]
    try:
        me.normals_split_custom_set_from_vertices(normals)
    except Exception as ex:                                                  # noqa: BLE001
        print('normals', p['m']['name'], ex)
    me.materials.append(material(p['m']))
    ob = bpy.data.objects.new(p['m']['name'], me)
    scene.collection.objects.link(ob)

# ---- the models it placed (Poly Haven plants at their real size x K, the project's clipped shrub to its planter's height)
# Unity's rotation R seen in Blender: through the y/z swap M, after the glTF importer's own axes (a half turn about z away from
# the game's glTF import)
Mx = Matrix(((1, 0, 0), (0, 0, 1), (0, 1, 0))); Nm = Matrix(((-1, 0, 0), (0, -1, 0), (0, 0, 1)))
for m in json.loads(Path(modele).read_text()):
    src = m['src']
    if 'park_shrub' in src:
        f = Path('/home/claude/mm/unity-city') / src; height = .95 * K
    else:
        slug = Path(src).parent.name; f = Path(modeldir) / slug / (slug + '.gltf'); height = None
    if not f.exists():
        print('model missing', f); continue
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(f))
    new = [o for o in bpy.data.objects if o not in before]
    root = bpy.data.objects.new('model ' + m['name'], None); scene.collection.objects.link(root)
    for o in new:
        if o.parent is None:
            o.parent = root
    bpy.context.view_layer.update()
    if 'kamera' in m['name']:
        # placed by its own origin and its full turn (the game's Model()): Unity's rotation R seen through the y/z swap M,
        # after the glTF importer's own axes (a half turn about z away from the game's glTF import)
        qx, qy, qz, qw = m['q']
        Rb = Mx @ Quaternion((qw, qx, qy, qz)).to_matrix() @ Mx @ Nm
        root.matrix_world = Matrix.Translation(Vector(B(m['p']))) @ Rb.to_4x4() @ Matrix.Scale(K, 4)
        continue
    if 'POD MOSTEM' in m['name'] or 'ŻWIROWNIA' in m['name'] or 'WYPOŻYCZALNIA' in m['name']:
        # the game's Rekwizyt() / Model(): the full turn, the real size (its scale: K x BraxChampionsRealSize), then the turned
        # bounds' middle over p and their foot on p.y (9.12 the rental's pendant lamps: their top under p.y, the ceiling)
        qx, qy, qz, qw = m['q']
        Rb = Mx @ Quaternion((qw, qx, qy, qz)).to_matrix() @ Mx @ Nm
        root.matrix_world = Rb.to_4x4() @ Matrix.Scale(m.get('s', K), 4)
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in new if o.type == 'MESH' for c in o.bound_box]
        lo = Vector((min(q.x for q in pts), min(q.y for q in pts), min(q.z for q in pts)))
        hi = Vector((max(q.x for q in pts), max(q.y for q in pts), max(q.z for q in pts)))
        p = B(m['p'])
        dz = p[2] - (hi.z if 'lampa nad' in m['name'] else lo.z)
        root.matrix_world = Matrix.Translation(Vector((p[0] - (lo.x + hi.x) * .5, p[1] - (lo.y + hi.y) * .5, dz))) @ root.matrix_world
        continue
    pts = [o.matrix_world @ Vector(c) for o in new if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(q.x for q in pts), min(q.y for q in pts), min(q.z for q in pts)))
    hi = Vector((max(q.x for q in pts), max(q.y for q in pts), max(q.z for q in pts)))
    s = (height / max(1e-4, hi.z - lo.z)) if height else K
    root.scale = (s, s, s)
    q = m['q']
    yaw = math.degrees(2 * math.atan2(q[1], q[3]))
    root.rotation_euler = (0, 0, math.radians(-yaw))
    p = B(m['p'])
    root.location = (p[0] - (lo.x + hi.x) * .5 * s, p[1] - (lo.y + hi.y) * .5 * s, p[2] - lo.z * s)

# ---- the street in front and the land round the plot (context only: X800's asphalt, its sidewalk, the access path, lawn)
def plane(name, x0, x1, z0, z1, y, mat):
    me = bpy.data.meshes.new(name)
    me.from_pydata([B((x0 * K, y * K, z0 * K)), B((x1 * K, y * K, z0 * K)), B((x1 * K, y * K, z1 * K)), B((x0 * K, y * K, z1 * K))], [], [(0, 1, 2, 3)])
    uvl = me.uv_layers.new(name='UV')
    for li, (a, b) in zip(range(4), [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]):
        uvl.data[li].uv = (a, b)
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me); scene.collection.objects.link(ob)


asfalt = material(dict(name='kontekst_asfalt', slug='asphalt_02', tile=3.0, color=[.55, .55, .55, 1], roughness=.8, metallic=0, emission=[0, 0, 0], transparent=False))
chodnik = material(dict(name='kontekst_chodnik', slug='concrete_pavement_02', tile=2.0, color=[1, 1, 1, 1], roughness=.7, metallic=0, emission=[0, 0, 0], transparent=False))
trawa = material(dict(name='kontekst_trawa', slug='sparse_grass', tile=2.0, color=[1, 1, 1, 1], roughness=.9, metallic=0, emission=[0, 0, 0], transparent=False))
if os.environ.get('PODGLAD_SCENA', 'bank') == 'bank':        # other scenes bring their own land (KontekstKolei)
    plane('ulica X800', 760, 810, 700, 930, .0, asfalt)
    plane('chodnik X800', 810, 817, 700, 930, .16, chodnik)
    plane('dojście', 817, 825, 805, 825, .159, chodnik)
    plane('trawnik', 817, 1000, 700, 930, .155, trawa)

# ---- light: the sky and the sun (afternoon, from the south-west, on the front) or the night
world = bpy.data.worlds.new('niebo'); scene.world = world; world.use_nodes = True
sky = world.node_tree.nodes.new('ShaderNodeTexSky'); sky.sky_type = 'MULTIPLE_SCATTERING'
sky.sun_elevation = math.radians(34); sky.sun_rotation = math.radians(215); sky.sun_disc = False
bg = world.node_tree.nodes['Background']; world.node_tree.links.new(sky.outputs['Color'], bg.inputs['Color']); bg.inputs['Strength'].default_value = .55
sun_data = bpy.data.lights.new('słońce', 'SUN'); sun_data.energy = 3.2; sun_data.angle = math.radians(.6); sun_data.color = (1, .96, .9)
sun = bpy.data.objects.new('słońce', sun_data); scene.collection.objects.link(sun)
d = Vector((.62, .38, -.62)).normalized()
sun.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
for l in D['swiatla']:
    ld = bpy.data.lights.new('lampa', 'POINT'); ld.energy = l['i'] * 140; ld.color = tuple(l['c']); ld.shadow_soft_size = .08
    lo = bpy.data.objects.new('lampa', ld); lo.location = B(l['p']); scene.collection.objects.link(lo)
# the lights that only come on at night (BraxChampionsLatarnie groups), written by Program.cs next to podglad.json
nocne = []
noc_plik = Path(str(podglad) + '.noc.json')
for l in (json.loads(noc_plik.read_text()) if noc_plik.exists() else []):
    ld = bpy.data.lights.new('lampa nocą', 'POINT'); ld.energy = l['i'] * 140; ld.color = tuple(l['c']); ld.shadow_soft_size = .12
    lo = bpy.data.objects.new('lampa nocą', ld); lo.location = B(l['p']); scene.collection.objects.link(lo); nocne.append(lo)

# ---- the views
cam_data = bpy.data.cameras.new('aparat'); cam = bpy.data.objects.new('aparat', cam_data); scene.collection.objects.link(cam); scene.camera = cam
for v in json.loads(Path(viewsf).read_text()):
    eye = Vector(B([c * K for c in v['eye']])); at = Vector(B([c * K for c in v['at']]))
    cam.location = eye
    cam.rotation_euler = (at - eye).to_track_quat('-Z', 'Y').to_euler()
    cam_data.lens = v.get('lens', 28)
    scene.view_settings.exposure = v.get('exposure', 0)
    night = v.get('night', False)
    sun.hide_render = night; bg.inputs['Strength'].default_value = .02 if night else .55
    for lo in nocne: lo.hide_render = not night
    # the lamps' diffusers: the day material, glowing at night (BraxChampionsLatarnie swaps LedDzien for LedNoc)
    for mat in bpy.data.materials:
        if mat.name.startswith('latarnia_led_dzien') and mat.node_tree:
            bs = mat.node_tree.nodes.get('Principled BSDF')
            if bs:
                bs.inputs['Emission Color'].default_value = (1, .95, .86, 1); bs.inputs['Emission Strength'].default_value = 25.0 if night else 0.0
    # 9.12 the beach fire: 17:36 for the trial it burns day and night (BraxChampionsOgnisko.TylkoNoca = false) - his flames
    # turned to the camera about their foot (Braxhorn/Ognisko's billboard), the coals glowing (the day material at night only
    # when PODGLAD_OGIEN_NOCA is set: TylkoNoca = true)
    tylko_noca = bool(os.environ.get('PODGLAD_OGIEN_NOCA'))
    for ob in scene.objects:
        if ob.type == 'MESH' and ob.active_material and ob.active_material.name.startswith('plaża ognisko płomień'):
            ob.hide_render = tylko_noca and not night
            if 'stopa' not in ob:
                vs = [ob.matrix_world @ q.co for q in ob.data.vertices]
                st = Vector(((min(q.x for q in vs) + max(q.x for q in vs)) * .5, (min(q.y for q in vs) + max(q.y for q in vs)) * .5, min(q.z for q in vs)))
                mw = ob.matrix_world.copy()
                for q in ob.data.vertices: q.co = (mw @ q.co) - st
                ob.matrix_world = Matrix.Translation(st); ob['stopa'] = 1
            dx, dy = eye.x - ob.location.x, eye.y - ob.location.y
            ob.rotation_euler = (0, 0, math.atan2(dy, dx) - math.pi / 2)
    for mat in bpy.data.materials:
        if mat.name.startswith('plaza_ognisko_zar') and mat.node_tree:
            bs = mat.node_tree.nodes.get('Principled BSDF')
            if bs:
                bs.inputs['Emission Color'].default_value = (1, .34, .07, 1); bs.inputs['Emission Strength'].default_value = 14.0 if (night or not tylko_noca) else 0.0
    # "pora": "zlota" - the owner's picture's light: a low warm sun from the front-left, the sky going gold
    # "zlota_bok": the same low warm sun from the south-west, on the long south side
    zlota = v.get('pora') in ('zlota', 'zlota_bok')
    sky.sun_elevation = math.radians(12 if zlota else 34)
    # "pora": "gra" - the game's own sun (BraxCityMaterials.SunDirection: from the south-west, 51 deg up)
    gra = v.get('pora') == 'gra'
    if gra:
        sky.sun_elevation = math.radians(51)
    sun_data.color = (1, .80, .58) if zlota else (1, .96, .9); sun_data.energy = 2.8 if zlota else 3.2
    kier = Vector((.45, .80, -.28)) if v.get('pora') == 'zlota_bok' else Vector((.80, -.30, -.26)) if zlota else Vector((.45, .42, -.78)) if gra else d
    sun.rotation_euler = kier.normalized().to_track_quat('-Z', 'Y').to_euler()
    if zlota: bg.inputs['Strength'].default_value = .38
    # the game's own balance (BraxChampionsPBR: sun 2.4 x cos, the sky's ambient .65 x (.60, .68, .78)): the sun about seven
    # times the sky on level ground - the sky here weaker than for the buildings' views
    if gra and not night: bg.inputs['Strength'].default_value = .2; sun_data.energy = 3.4
    scene.render.filepath = out + '_' + v['name'] + '.png'
    bpy.ops.render.render(write_still=True)
    print('RENDER', v['name'], scene.render.filepath, flush=True)
