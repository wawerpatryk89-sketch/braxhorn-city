#!/usr/bin/env python3
"""Create the authored BRAXHORN CAMP board, its 2K PBR atlas and a real preview.

blender --background --factory-startup --disable-autoexec --python-exit-code 1 \
  --python unity-tools/oboz/tablica/blender/board.py -- --build-only
blender --background --factory-startup --disable-autoexec --python-exit-code 1 \
  --python unity-tools/oboz/tablica/blender/board.py -- --render-only

All modelling dimensions are source metres. No camp scale K is baked here.
Source coordinates follow Unity (X right, Y up, front -Z); conversion occurs
once in xyz() and the FBX export uses -Z forward / Y up.
"""
import argparse
import json
import math
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

ROOT = Path(__file__).resolve().parents[4]
ASSETS = ROOT / 'unity-city/Assets/Oboz/Tablica3D'
WORK = ROOT / 'unity-tools/oboz/tablica'
BLEND = WORK / 'BraxhornCampBoard.blend'
PREVIEW = WORK / 'preview/BraxhornCampBoard.png'
SCREEN = ROOT / 'unity-city/Assets/Resources/Oboz/TablicaPlansze/Bieznia.png'
SIZE = 2048
MODEL = 'BRAXHORN_CAMP_BOARD'
REGIONS = {'Frame': (0, 0), 'Trim': (1, 0), 'Rubber': (0, 1), 'Hardware': (1, 1)}


def xyz(x, y, z):
    return Vector((x, -z, y))


def save_texture(name, data, noncolor=False):
    image = bpy.data.images.new(name, width=SIZE, height=SIZE, alpha=True)
    image.colorspace_settings.name = 'Non-Color' if noncolor else 'sRGB'
    image.pixels.foreach_set(np.ascontiguousarray(data, dtype=np.float32).ravel())
    image.file_format = 'PNG'
    image.filepath_raw = str(ASSETS / (name + '.png'))
    image.save()
    return image


def value_noise(rng, n, grid):
    lattice = rng.random((grid + 1, grid + 1), dtype=np.float32)
    u = np.arange(n, dtype=np.float32) * grid / n
    a = np.floor(u).astype(np.int32)
    f = u - a
    f = f * f * (3 - 2 * f)
    v0 = lattice[a[:, None], a[None, :]] * (1 - f[None, :]) + lattice[a[:, None], a[None, :] + 1] * f[None, :]
    v1 = lattice[a[:, None] + 1, a[None, :]] * (1 - f[None, :]) + lattice[a[:, None] + 1, a[None, :] + 1] * f[None, :]
    return v0 * (1 - f[:, None]) + v1 * f[:, None]


def textures():
    rng = np.random.default_rng(134081)
    n = SIZE // 2
    albedo = np.ones((SIZE, SIZE, 4), dtype=np.float32)
    normal = np.ones_like(albedo)
    rma = np.ones_like(albedo)
    standard = np.ones_like(albedo)
    settings = {
        'Frame': ((.040, .052, .064), .48, .28, .18),
        'Trim': ((.44, .355, .215), .32, .88, .07),
        'Rubber': ((.008, .011, .014), .82, .02, .12),
        'Hardware': ((.42, .455, .475), .28, .94, .055),
    }
    for name, (col, rough, metal, relief) in settings.items():
        tx, ty = REGIONS[name]
        sl = np.s_[ty*n:(ty+1)*n, tx*n:(tx+1)*n]
        micro = rng.random((n, n), dtype=np.float32) - .5
        broad = value_noise(rng, n, 28) - .5
        fine = value_noise(rng, n, 256) - .5
        brushing = np.repeat((rng.random((n, 1), dtype=np.float32) - .5), n, axis=1)
        if name in ('Trim', 'Hardware'):
            grain = .012 * broad + .020 * brushing + .004 * micro
            height = .35 * fine + .65 * brushing
        else:
            grain = .006 * broad + .004 * fine + .002 * micro
            height = .72 * fine + .28 * micro
        albedo[sl][:, :, :3] = np.clip(np.array(col, dtype=np.float32)[None, None, :] + grain[:, :, None], 0, 1)
        actual_rough = np.clip(rough + .05 * broad + .045 * micro, .08, .98)
        actual_metal = np.clip(metal + .012 * broad, 0, 1)
        # Tangent-space coating relief; shallow enough to remain powder coat,
        # not stone. The trim's directional normal gives a brushed highlight.
        dy, dx = np.gradient(height)
        vectors = np.stack((-dx * relief, -dy * relief, np.ones_like(height)), axis=2)
        vectors /= np.linalg.norm(vectors, axis=2)[:, :, None]
        normal[sl][:, :, :3] = vectors * .5 + .5
        rma[sl][:, :, 0] = actual_rough
        rma[sl][:, :, 1] = actual_metal
        rma[sl][:, :, 2] = 1.0
        standard[sl][:, :, :3] = actual_metal[:, :, None]
        standard[sl][:, :, 3] = 1.0 - actual_rough
    return {
        'albedo': save_texture('BraxhornBoard_Albedo', albedo),
        'normal': save_texture('BraxhornBoard_Normal', normal, True),
        'rma': save_texture('BraxhornBoard_RMA', rma, True),
        'standard': save_texture('BraxhornBoard_MetallicSmoothness', standard, True),
    }


def material(name, images):
    mat = bpy.data.materials.new('Braxhorn_' + name)
    mat.use_nodes = True
    tree = mat.node_tree
    p = tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = (1, 1, 1, 1)
    base = tree.nodes.new('ShaderNodeTexImage')
    base.image = images['albedo']
    tree.links.new(base.outputs['Color'], p.inputs['Base Color'])
    mask = tree.nodes.new('ShaderNodeTexImage')
    mask.image = images['rma']
    split = tree.nodes.new('ShaderNodeSeparateColor')
    tree.links.new(mask.outputs['Color'], split.inputs['Color'])
    tree.links.new(split.outputs['Red'], p.inputs['Roughness'])
    tree.links.new(split.outputs['Green'], p.inputs['Metallic'])
    nt = tree.nodes.new('ShaderNodeTexImage')
    nt.image = images['normal']
    nm = tree.nodes.new('ShaderNodeNormalMap')
    tree.links.new(nt.outputs['Color'], nm.inputs['Color'])
    tree.links.new(nm.outputs['Normal'], p.inputs['Normal'])
    if name in ('Trim', 'Hardware'):
        p.inputs['Anisotropic'].default_value = .28
    mat['Unity_MetallicGlossMap'] = images['standard'].name + '.png'
    mat['Unity_NormalMap'] = images['normal'].name + '.png'
    mat['PBR_RMA_channels'] = 'R=roughness, G=metallic, B=AO(1); linear'
    mat['UV_atlas_quadrant'] = list(REGIONS[name])
    return mat


def link_model(obj):
    for collection in list(obj.users_collection):
        collection.objects.unlink(obj)
    bpy.data.collections[MODEL].objects.link(obj)
    obj.parent = bpy.data.objects['BraxhornCampBoard']
    return obj


def unwrap(obj, region):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.025)
    bpy.ops.object.mode_set(mode='OBJECT')
    tx, ty = REGIONS[region]
    # A 16 px guard keeps filtering inside each material's atlas quadrant.
    margin = 16.0 / SIZE
    for loop in obj.data.uv_layers.active.data:
        loop.uv = (tx*.5 + margin + loop.uv.x*(.5-2*margin), ty*.5 + margin + loop.uv.y*(.5-2*margin))


def finish(obj, mat, region, bevel=.008, segments=3):
    link_model(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    if bevel:
        mod = obj.modifiers.new('Machined edge radii', 'BEVEL')
        mod.width = bevel
        mod.segments = segments
        mod.affect = 'EDGES'
        mod.harden_normals = True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    for face in obj.data.polygons:
        face.use_smooth = True
    weighted = obj.modifiers.new('Panel weighted normals', 'WEIGHTED_NORMAL')
    weighted.keep_sharp = True
    weighted.weight = 35
    bpy.ops.object.modifier_apply(modifier=weighted.name)
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    unwrap(obj, region)
    return obj


def box(name, center, size, mat, region='Frame', bevel=.009):
    bpy.ops.mesh.primitive_cube_add(size=1, location=xyz(*center))
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = (size[0], size[2], size[1])
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(obj, mat, region, bevel)


def ring(name, center_y, outer, inner, z, depth, mat, region='Frame', bevel=.006):
    vertices = []
    for zz in (z-depth/2, z+depth/2):
        for w, h in (outer, inner):
            for x, y in ((-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2)):
                vertices.append(xyz(x, center_y+y, zz))
    faces = []
    for i in range(4):
        j = (i+1) % 4
        faces += [(i,4+i,4+j,j),(8+i,8+j,12+j,12+i),
                  (i,j,8+j,8+i),(4+i,12+i,12+j,4+j)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    return finish(obj, mat, region, bevel)


def cylinder(name, center, radius, depth, mat, region='Hardware', normal=(0,1,0), vertices=24, bevel=.002):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=xyz(*center))
    obj = bpy.context.object
    obj.name = name
    direction = xyz(*normal).normalized()
    obj.rotation_euler = direction.to_track_quat('Z','Y').to_euler()
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return finish(obj, mat, region, bevel, 2)


def screen_plane():
    mesh = bpy.data.meshes.new('Screen_4800x2700mm')
    vertices = [xyz(-2.4,-1.35,0), xyz(2.4,-1.35,0), xyz(2.4,1.35,0), xyz(-2.4,1.35,0)]
    mesh.from_pydata(vertices, [], [(0,3,2,1)])
    mesh.update()
    obj = bpy.data.objects.new('Screen', mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = xyz(0,2.25,-.18)
    link_model(obj)
    uv = mesh.uv_layers.new(name='Screen_UV')
    coords = ((0,0),(1,0),(1,1),(0,1))
    for loop in mesh.loops:
        uv.data[loop.index].uv = coords[loop.vertex_index]
    mat = bpy.data.materials.new('Braxhorn_Screen')
    mat.use_nodes = True
    p = mat.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value = (.007,.011,.015,1)
    p.inputs['Roughness'].default_value = .30
    p.inputs['Emission Color'].default_value = (.007,.011,.015,1)
    p.inputs['Emission Strength'].default_value = .3
    obj.data.materials.append(mat)
    obj['Source_Width_Metres'] = 4.8
    obj['Source_Height_Metres'] = 2.7
    obj['Unity_Centre'] = [0,2.25,-.18]
    obj['Unity_Front'] = '-Z'
    return obj


def build():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    bpy.context.scene.unit_settings.system = 'METRIC'
    bpy.context.scene.unit_settings.scale_length = 1
    collection = bpy.data.collections.new(MODEL)
    bpy.context.scene.collection.children.link(collection)
    root = bpy.data.objects.new('BraxhornCampBoard', None)
    collection.objects.link(root)
    root['Units'] = 'metres; camp K not baked'
    root['Screen_Material'] = 'Braxhorn_Screen'
    images = textures()
    mats = {name: material(name, images) for name in REGIONS}
    frame, trim, rubber, steel = (mats[n] for n in ('Frame','Trim','Rubber','Hardware'))
    box('Sealed_body', (0,2.25,.025), (5.06,2.96,.31), frame, bevel=.042)
    ring('Continuous_bevelled_bezel',2.25,(5.12,3.02),(4.82,2.72),-.146,.13,frame,bevel=.014)
    ring('Muted_brushed_trim',2.25,(4.918,2.818),(4.887,2.787),-.217,.008,trim,'Trim',.0025)
    ring('Display_compression_gasket',2.25,(4.827,2.727),(4.800,2.700),-.185,.016,rubber,'Rubber',.002)
    screen_plane()
    led = bpy.data.materials.new('Braxhorn_LED')
    led.use_nodes = True
    pp = led.node_tree.nodes.get('Principled BSDF')
    pp.inputs['Base Color'].default_value = (.24,.17,.085,1)
    pp.inputs['Roughness'].default_value = .36
    pp.inputs['Emission Color'].default_value = (.44,.31,.13,1)
    pp.inputs['Emission Strength'].default_value = .45
    ring('Low_output_edge_light',2.25,(4.858,2.758),(4.850,2.750),-.207,.003,led,'Trim',.001)
    for x, side in ((-1.77,'Left'),(1.77,'Right')):
        box(side+'_steel_post',(x,1.22,.095),(.165,2.30,.19),frame,bevel=.014)
        box(side+'_base_plate',(x,.072,.095),(.66,.105,.55),frame,bevel=.018)
        box(side+'_isolating_foot',(x,.014,.095),(.62,.028,.51),rubber,'Rubber',.009)
        box(side+'_post_weld_collar',(x,.15,.095),(.235,.07,.255),frame,bevel=.009)
        for dx in (-.245,.245):
            for dz in (-.19,.19):
                cylinder(side+'_anchor_washer',(x+dx,.133,.095+dz),.034,.009,steel)
                cylinder(side+'_hex_anchor',(x+dx,.147,.095+dz),.024,.019,steel,vertices=6)
                cylinder(side+'_anchor_socket',(x+dx,.157,.095+dz),.009,.0015,rubber,'Rubber',vertices=6,bevel=.0005)
        for y in (1.08,3.36):
            box(side+'_rear_mounting_strap',(x,y,.198),(.32,.145,.04),frame,bevel=.012)
            for dx in (-.11,.11):
                cylinder(side+'_mount_bolt',(x+dx,y,.226),.018,.012,steel,normal=(0,0,1),vertices=6)
    box('Back_service_panel_gasket',(0,2.15,.19),(2.18,1.70,.018),rubber,'Rubber',.025)
    box('Back_service_panel',(0,2.15,.21),(2.14,1.66,.031),frame,bevel=.018)
    for x in (-.99,.99):
        for y in (1.43,2.15,2.87):
            cylinder('Service_panel_fastener',(x,y,.234),.013,.008,steel,normal=(0,0,1),vertices=8)
    for x in (-1.43,1.43):
        box('Rear_vent_recess',(x,3.19,.189),(1.03,.29,.012),rubber,'Rubber',.012)
        for n in range(6):
            bar=box('Weather_louvre',(x,3.075+n*.046,.213),(.97,.020,.038),frame,bevel=.006)
            bar.rotation_euler.x = math.radians(13)
    box('Service_lock_surround',(.82,2.15,.239),(.10,.13,.022),trim,'Trim',.012)
    cylinder('Service_lock',(.82,2.15,.258),.025,.017,steel,normal=(0,0,1))
    box('Key_slot',(.82,2.15,.269),(.007,.026,.002),rubber,'Rubber',.001)
    # Keep the authored parts in a reproducible generator, but export one mesh
    # per PBR material instead of dozens of Android draw calls.
    for region in REGIONS:
        members=[o for o in collection.objects if o.type=='MESH' and len(o.data.materials)>0 and o.data.materials[0]==mats[region]]
        if len(members)<2:continue
        bpy.ops.object.select_all(action='DESELECT')
        for obj in members:obj.select_set(True)
        bpy.context.view_layer.objects.active=members[0]
        names=[obj.name for obj in members]
        bpy.ops.object.join()
        obj=bpy.context.object
        obj.name='Housing_'+region
        obj['Construction_parts']=' | '.join(names)
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    # No scene colliders are exported: Unity's placement builder owns collision.
    bpy.ops.object.select_all(action='DESELECT')
    for obj in collection.objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(filepath=str(ASSETS/'BraxhornCampBoard.fbx'),use_selection=True,
        object_types={'EMPTY','MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
        use_mesh_modifiers=True,mesh_smooth_type='FACE',use_custom_props=True,
        add_leaf_bones=False,bake_anim=False,path_mode='RELATIVE')
    meshes=[o for o in collection.objects if o.type=='MESH']
    triangles=sum(sum(len(f.vertices)-2 for f in o.data.polygons) for o in meshes)
    manifest={
        'units':'metres before Unity camp K', 'camp_scale_baked':False,
        'front_unity':'-Z','screen_object':'Screen','screen_material':'Braxhorn_Screen',
        'screen_width':4.8,'screen_height':2.7,'screen_centre_unity':[0,2.25,-.18],
        'screen_uv':'0..1, upright viewed from -Z','body_width':5.12,'total_height':3.76,
        'mesh_objects':len(meshes),'triangles':triangles,'texture_resolution':[SIZE,SIZE],
        'materials':list(m.name for m in mats.values())+['Braxhorn_Screen','Braxhorn_LED'],
        'maps':{'base_color':'BraxhornBoard_Albedo.png','normal_opengl':'BraxhornBoard_Normal.png',
                'R_roughness_G_metallic_B_AO':'BraxhornBoard_RMA.png',
                'Unity_R_metallic_A_smoothness':'BraxhornBoard_MetallicSmoothness.png'},
        'atlas_quadrants':REGIONS,'preview':'studio render of this geometry, no simulated results',
    }
    (ASSETS/'BraxhornCampBoard.manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
    for image in images.values():image.pack()
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND))
    print('BRAX_BOARD_BUILT '+json.dumps(manifest))


def attach_screen(path):
    if not path.is_file():
        print('BRAX_BOARD_SCREEN_PLACEHOLDER '+str(path))
        return
    mat=bpy.data.materials['Braxhorn_Screen']
    old=mat.node_tree.nodes.get('Dynamic board template preview')
    if old:mat.node_tree.nodes.remove(old)
    node=mat.node_tree.nodes.new('ShaderNodeTexImage')
    node.name='Dynamic board template preview'
    node.image=bpy.data.images.load(str(path),check_existing=True)
    node.image.colorspace_settings.name='sRGB'
    p=mat.node_tree.nodes.get('Principled BSDF')
    mat.node_tree.links.new(node.outputs['Color'],p.inputs['Base Color'])
    mat.node_tree.links.new(node.outputs['Color'],p.inputs['Emission Color'])
    p.inputs['Emission Strength'].default_value=.65
    p.inputs['Roughness'].default_value=.36
    node.image.pack()


def point_at(obj, target):
    obj.rotation_euler=(target-obj.location).to_track_quat('-Z','Y').to_euler()


def render(path):
    scene=bpy.context.scene
    attach_screen(path)
    # Unity's +Z-view camera is left-handed. Mirror X only in the studio
    # presentation so the unchanged 0..1 Screen UV reads as it does from
    # Unity's -Z front. The FBX is exported before this preview transform.
    bpy.data.objects['BraxhornCampBoard'].scale.x=-1
    old=bpy.data.collections.get('PREVIEW_ONLY_NOT_EXPORTED')
    if old:
        for obj in list(old.objects):bpy.data.objects.remove(obj,do_unlink=True)
        bpy.data.collections.remove(old)
    studio=bpy.data.collections.new('PREVIEW_ONLY_NOT_EXPORTED')
    scene.collection.children.link(studio)
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002))
    floor=bpy.context.object
    floor.name='Studio_ground_not_exported'
    for col in list(floor.users_collection):col.objects.unlink(floor)
    studio.objects.link(floor)
    mat=bpy.data.materials.new('Preview_ground')
    mat.use_nodes=True
    p=mat.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(.20,.215,.23,1)
    p.inputs['Roughness'].default_value=.78
    floor.data.materials.append(mat)
    def light(name,pos,power,size,color):
        data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size;data.color=color
        obj=bpy.data.objects.new(name,data);studio.objects.link(obj);obj.location=xyz(*pos);point_at(obj,xyz(0,2,0));return obj
    light('Large_soft_key',(-4.5,7,-5),1550,5.0,(1,.94,.84))
    light('Screen_fill',(4.0,4.8,-5.5),1150,4.0,(.80,.90,1.0))
    light('Rear_edge',(0,6,4),1750,3.0,(1,.86,.65))
    world=bpy.data.worlds.new('Neutral_studio')
    world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.16,.18,.22,1)
    world.node_tree.nodes['Background'].inputs[1].default_value=.45;scene.world=world
    camera=bpy.data.objects.new('Board_preview_camera',bpy.data.cameras.new('Board_preview_camera'))
    studio.objects.link(camera);scene.camera=camera
    camera.data.lens=61
    target=xyz(0,1.92,0)
    direction=xyz(.31,.19,-1).normalized()
    camera.location=target+direction*8
    point_at(camera,target)
    scene.render.resolution_x=1920;scene.render.resolution_y=1440;scene.render.resolution_percentage=100
    # Fit the actual model bounds once, leaving room for both bolted feet.
    bpy.context.view_layer.update()
    corners=[o.matrix_world@Vector(v) for o in bpy.data.collections[MODEL].objects if o.type=='MESH' for v in o.bound_box]
    for _ in range(60):
        bpy.context.view_layer.update()
        projected=[world_to_camera_view(scene,camera,p) for p in corners]
        if min(p.x for p in projected)>.065 and max(p.x for p in projected)<.935 and min(p.y for p in projected)>.07 and max(p.y for p in projected)<.94:break
        camera.location=target+(camera.location-target)*1.025
        point_at(camera,target)
    scene.render.engine='CYCLES'
    scene.cycles.samples=128
    scene.cycles.use_denoising=False
    scene.cycles.max_bounces=6
    scene.cycles.diffuse_bounces=3
    scene.cycles.glossy_bounces=3
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.render.image_settings.file_format='PNG'
    scene.render.filepath=str(PREVIEW)
    PREVIEW.parent.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(WORK/'preview/BraxhornCampBoardStudio.blend'))
    bpy.ops.render.render(write_still=True)
    print('BRAX_BOARD_PREVIEW '+str(PREVIEW))


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--build-only',action='store_true')
    parser.add_argument('--render-only',action='store_true')
    parser.add_argument('--screen',type=Path,default=SCREEN)
    argv=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    args=parser.parse_args(argv)
    ASSETS.mkdir(parents=True,exist_ok=True)
    WORK.mkdir(parents=True,exist_ok=True)
    if args.render_only:bpy.ops.wm.open_mainfile(filepath=str(BLEND))
    else:build()
    if not args.build_only:render(args.screen)

if __name__=='__main__':main()
