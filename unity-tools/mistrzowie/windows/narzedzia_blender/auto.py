# Oględziny pojazdu od wykonawcy: wymiary, części, materiały, ruch, zdjęcia z kilku stron.
# python3 -I auto.py -- plik.glb katalog_wyj [zdjecia]
import bpy, sys, os, math, re
from mathutils import Vector
glb, wyj = sys.argv[sys.argv.index('--') + 1], sys.argv[sys.argv.index('--') + 2]; zdj = len(sys.argv) > sys.argv.index('--') + 3
os.makedirs(wyj, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
sc = bpy.context.scene; ob = list(bpy.data.objects); siatki = [o for o in ob if o.type == 'MESH']
for o in ob:
    if o.animation_data: o.animation_data.action = None
for o in ob: o.matrix_basis = o.matrix_basis      # nic nie zmienia; ruch demonstracyjny odpięty wyżej
bpy.context.view_layer.update()
def pudlo(lista):
    mn = Vector((1e9, 1e9, 1e9)); mx = -mn
    for o in lista:
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            for i in range(3): mn[i] = min(mn[i], p[i]); mx[i] = max(mx[i], p[i])
    return mn, mx
mn, mx = pudlo(siatki); roz = mx - mn
tr = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in siatki)
print('OBIEKTY', len(ob), 'siatki', len(siatki), 'trojkaty', tr, 'materialy', len(bpy.data.materials), 'obrazy', [(i.name, i.size[0], i.size[1]) for i in bpy.data.images][:14])
print('WYMIARY szer(X) %.3f  dl(Y) %.3f  wys(Z) %.3f   min %s max %s' % (roz.x, roz.y, roz.z, tuple(round(v, 3) for v in mn), tuple(round(v, 3) for v in mx)))
gora = [o for o in ob if o.parent is None]; print('KORZENIE', [(o.name, o.type, tuple(round(v, 3) for v in o.location), tuple(round(v, 3) for v in o.scale)) for o in gora][:10])
def szukaj(wz): return [o for o in ob if re.search(wz, o.name, re.I)]
for nazwa, wz in (('KOLA', r'wheel|kolo|tyre|tire|rim|felg'), ('DRZWI', r'door|drzwi|slide|hatch|klapa|tail'), ('MASKA', r'hood|bonnet|maska|engine|silnik'), ('SZYBY', r'glass|szyb|window|windshield'), ('SWIATLA', r'light|lamp|lampa|reflektor|led'), ('WYDECH', r'exhaust|wydech|pipe|rura'), ('KIEROWNICA', r'steer|kierown'), ('FOTELE', r'seat|fotel|siedz'), ('NAPISY', r'letter|napis|logo|badge|emblem|text|scandal|plate|tablic'), ('EKRAN', r'gps|screen|ekran|digit|speed|tacho|needle|wskaz')):
    l = szukaj(wz); print(nazwa, len(l), [o.name for o in l][:26])
kola = [o for o in szukaj(r'wheel|kolo') if o.type in ('MESH', 'EMPTY')]
for o in kola[:12]:
    if o.type == 'MESH': a, b = pudlo([o]); print('  kolo', o.name, 'srodek', tuple(round(v, 3) for v in (a + b) / 2), 'srednica %.3f' % max((b - a).y, (b - a).z), 'szer %.3f' % (b - a).x, 'dol %.3f' % a.z)
    else: print('  kolo(pusty)', o.name, tuple(round(v, 3) for v in o.matrix_world.translation), 'dzieci', [c.name for c in o.children][:5])
print('AKCJE', [(a.name, tuple(round(v) for v in a.frame_range)) for a in bpy.data.actions][:30])
print('NAZWY', [o.name for o in ob][:400])
if zdj:
    cam = bpy.data.objects.new('kam', bpy.data.cameras.new('kam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 40; cam.data.clip_end = 200
    s = bpy.data.objects.new('slonce', bpy.data.lights.new('slonce', 'SUN')); sc.collection.objects.link(s); s.data.energy = 3.2; s.rotation_euler = (math.radians(52), 0, math.radians(35))
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 1.1; w.node_tree.nodes['Background'].inputs[0].default_value = (.72, .78, .86, 1)
    bpy.ops.mesh.primitive_plane_add(size=60, location=((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z - .002)); zi = bpy.context.object; m = bpy.data.materials.new('ziemia'); m.diffuse_color = (.33, .33, .34, 1); zi.data.materials.append(m)
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 10; sc.cycles.device = 'CPU'; sc.cycles.use_denoising = False; sc.render.resolution_x = 800; sc.render.resolution_y = 500; sc.render.image_settings.file_format = 'JPEG'
    sr = (mn + mx) / 2; D = max(roz.x, roz.y)
    def fot(nazwa, skad, cel, lens=40):
        cam.data.lens = lens; cam.location = skad; cam.rotation_euler = (Vector(cel) - Vector(skad)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(wyj, nazwa + '.jpg'); bpy.ops.render.render(write_still=True)
    ujecia = sys.argv[sys.argv.index('--') + 3].split(',')
    wszystkie = {
        'przod34': ((sr.x + D * .75, sr.y - D * 1.15, mn.z + roz.z * .75), sr),
        'tyl34': ((sr.x - D * .75, sr.y + D * 1.15, mn.z + roz.z * .8), sr),
        'bok': ((sr.x + D * 1.55, sr.y, mn.z + roz.z * .5), sr),
        'przod': ((sr.x, sr.y - D * 1.5, mn.z + roz.z * .5), sr),
        'tyl': ((sr.x, sr.y + D * 1.5, mn.z + roz.z * .5), sr),
        'gora': ((sr.x + .01, sr.y, mx.z + D * 1.5), sr),
    }
    for u in ujecia:
        if u in wszystkie: fot(u, *wszystkie[u])
    print('GOTOWE zdjecia', ujecia)
