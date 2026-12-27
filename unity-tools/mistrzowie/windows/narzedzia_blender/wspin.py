# MAŁPA NA DRZEWIE: klipy wspinania na jej własnym szkielecie (właściciel 27.12.2026, 05:54–05:55). Uruchamiany poza grą; wynik to mały plik GLB z samym szkieletem i nowymi klipami.
# Układ: pień jest przed małpą (Blender −Y), jego powierzchnia przechodzi przez początek układu, oś pnia w (0, −R). Klipy są „w miejscu”: gra przesuwa małpę w górę.
import bpy, sys, math, os
from mathutils import Vector, Quaternion, Matrix
arg = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[-3:]
GLB, WYJ, CO = arg[0], arg[1], arg[2]
R = 0.16; FPS = 24        # pień o średnicy 32 cm przy skali 1 (w grze ok. 40 cm): na cieńszym dłonie lekko odstają, na grubszym lekko wchodzą w korę
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=GLB)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); sc = bpy.context.scene; sc.render.fps = FPS
for o in list(bpy.data.objects):
    if o.type == 'MESH' and ('LOD1' in o.name or 'LOD2' in o.name or o.name.startswith('Icosphere')): bpy.data.objects.remove(o, do_unlink=True)
arm.animation_data_clear()      # importer zostawia włączony klip i ścieżki NLA: bez tego poza wracałaby do klipu przy każdym odświeżeniu
PB = arm.pose.bones; B = arm.data.bones
def spocz(n): return B[n].head_local.copy()
def odswiez(): bpy.context.view_layer.update()
def pien(fi, z, odst=0.0): return Vector(((R + odst) * math.sin(fi), -R + (R + odst) * math.cos(fi), z))
def nieposzona(n):  # macierz kości w układzie szkieletu, gdyby sama nie była obrócona (rodzic już ustawiony)
    b = B[n]; return (PB[b.parent.name].matrix @ b.parent.matrix_local.inverted() @ b.matrix_local) if b.parent else b.matrix_local.copy()
def ustaw(n, q=None, poz=None):  # obrót q (w układzie szkieletu, względem nieobróconej) i ewentualnie nowe miejsce głowy kości
    M = nieposzona(n); r = M.to_3x3(); t = M.to_translation() if poz is None else Vector(poz)
    if q is not None: r = q.to_matrix() @ r
    PB[n].matrix = Matrix.Translation(t) @ r.to_4x4(); odswiez()
def kierunek(n, dziecko):  # dokąd teraz (przed własnym obrotem) celuje odcinek kość → dziecko
    M = nieposzona(n); d = B[n].matrix_local.inverted() @ spocz(dziecko); return (M.to_3x3() @ d).normalized(), d.length
def celuj(n, dziecko, dokad, skret=0.0):
    k, _ = kierunek(n, dziecko); q = k.rotation_difference(Vector(dokad).normalized())
    if skret: q = Quaternion(Vector(dokad).normalized(), skret) @ q
    ustaw(n, q)
def ik(gora, dol, koniec, cel, biegun, skret_g=0.0, skret_d=0.0):
    S = nieposzona(gora).to_translation(); a = (spocz(dol) - spocz(gora)).length; b = (spocz(koniec) - spocz(dol)).length
    T = Vector(cel); d = T - S; L = max(1e-5, min(d.length, (a + b) * .999)); kier = d.normalized(); T = S + kier * L
    x = (a * a - b * b + L * L) / (2 * L); h = math.sqrt(max(0.0, a * a - x * x)); bok = (Vector(biegun) - S); bok = (bok - kier * bok.dot(kier)); bok = bok.normalized() if bok.length > 1e-6 else Vector((1, 0, 0))
    E = S + kier * x + bok * h; celuj(gora, dol, E - S, skret_g); celuj(dol, koniec, T - PB[dol].matrix.to_translation(), skret_d); return E, T
def obroc(n, os, kat):      # dokłada obrót (w układzie szkieletu) do tego, co kość już ma
    M = PB[n].matrix.copy(); t = M.to_translation(); PB[n].matrix = Matrix.Translation(t) @ (Quaternion(Vector(os), kat).to_matrix() @ M.to_3x3()).to_4x4(); odswiez()
def reset():
    for pb in PB: pb.matrix_basis = Matrix.Identity(4)
    PB['Owoc'].scale = (0, 0, 0); odswiez()

# ---------------- poza wspinania w chwili f (0..1 cyklu) ----------------
H = 0.22          # o tyle małpa wchodzi w jednym cyklu (m, przy skali 1)
KLATEK = 14       # klatek na cykl przy 24 kl/s: 0,583 s, czyli 0,377 m/s przy skali 1
WYP = 0.62        # część cyklu, w której kończyna trzyma pień
def faza(f, przes):  # zwraca (wysokość względem środka zasięgu, oderwanie 0..1)
    u = (f + przes) % 1.0
    if u < WYP: return (0.5 - u / WYP) * H * WYP, 0.0                      # trzyma: zjeżdża w dół względem ciała
    v = (u - WYP) / (1 - WYP); g = v * v * (3 - 2 * v); return (-0.5 + g) * H * WYP, math.sin(v * math.pi)   # przekłada w górę, odsunięta od pnia
def poza(f, glowa_x=0.0, glowa_z=0.0, ogon=1.0):
    reset(); s2 = math.sin(f * 2 * math.pi); c2 = math.cos(f * 2 * math.pi); s4 = math.sin(f * 4 * math.pi)
    zm = 0.215 + 0.012 * s4            # miednica: lekko pompuje w rytm podciągania
    ym = 0.104 + 0.008 * math.cos(f * 4 * math.pi)
    ustaw('Miednica', Quaternion((0, 0, 1), math.radians(7) * s2) @ Quaternion((1, 0, 0), math.radians(-9)), (0.012 * s2, ym, zm))
    obroc('Ledzwie', (0, 0, 1), math.radians(-5) * s2); obroc('Klatka', (0, 0, 1), math.radians(-7) * s2)
    for n, k in (('Szyja1', -12), ('Szyja2', -13), ('Glowa', -17)): obroc(n, (1, 0, 0), math.radians(k) + math.radians(2.5) * s4 + math.radians(glowa_x)); obroc(n, (0, 0, 1), math.radians(glowa_z) / 3)      # patrzy w górę pnia
    # ręce: prawa z lewą nogą, lewa z prawą
    for bok, zn, prz in (('P', -1, 0.0), ('L', 1, 0.5)):
        dz, odr = faza(f, prz); cel = pien(zn * math.radians(58 - 10 * odr), 0.47 + dz, 0.012 + 0.05 * odr)
        obroc('Lopatka_' + bok, (0, 1, 0), zn * math.radians(-10) * (dz / (H * WYP) + .5))
        ik('Ramie_' + bok, 'Przedramie_' + bok, 'Dlon_' + bok, cel, (zn * 0.42, 0.30, 0.30))
        celuj('Dlon_' + bok, 'Palce1_' + bok, pien(zn * math.radians(88), cel.z + 0.035) - cel)       # palce obejmują pień, lekko ku górze
        k1 = pien(zn * math.radians(108), cel.z + 0.04) - PB['Palce1_' + bok].matrix.to_translation(); celuj('Palce1_' + bok, 'Palce2_' + bok, k1)
        dz2, odr2 = faza(f, prz + 0.5); cel2 = pien(zn * math.radians(66 - 8 * odr2), 0.075 + dz2, 0.014 + 0.045 * odr2)
        ik('Udo_' + bok, 'Podudzie_' + bok, 'Stopa_' + bok, cel2, (zn * 0.5, 0.16, 0.20))
        celuj('Stopa_' + bok, 'Palce_stopy_' + bok, pien(zn * math.radians(96), cel2.z + 0.03) - cel2)
    for i in range(1, 10): obroc('Ogon%02d' % i, (0, 1, 0), math.radians(3.5) * ogon * math.sin(f * 2 * math.pi - i * .55))       # ogon wisi i kołysze się z opóźnieniem

def pomocnicze():
    for bok in 'LP':
        for pom, gl in (('Ramie_pom_', 'Ramie_'), ('Przedramie_pom_', 'Przedramie_'), ('Dlon_pom_', 'Dlon_'), ('Udo_pom_', 'Udo_'), ('Podudzie_pom_', 'Podudzie_'), ('Stopa_pom_', 'Stopa_')):
            PB[pom + bok].rotation_quaternion = Quaternion().slerp(PB[gl + bok].matrix_basis.to_quaternion(), 0.5)
        q = PB['Dlon_' + bok].matrix_basis.to_quaternion(); tw = Quaternion((q.w, 0, q.y, 0)); tw = tw.normalized() if tw.magnitude > 1e-6 else Quaternion(); PB['Przedramie_skret_' + bok].rotation_quaternion = Quaternion().slerp(tw, 0.5)
    odswiez()

def scena_podgladu():
    bpy.ops.mesh.primitive_cylinder_add(radius=R, depth=3.0, location=(0, -R, 0.4), vertices=40); p = bpy.context.object; m = bpy.data.materials.new('pien'); m.diffuse_color = (.30, .22, .15, 1); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.30, .22, .15, 1); p.data.materials.append(m)
    s = bpy.data.objects.new('slonce', bpy.data.lights.new('slonce', 'SUN')); sc.collection.objects.link(s); s.data.energy = 3.2; s.rotation_euler = (math.radians(55), 0, math.radians(140))
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 1.1; w.node_tree.nodes['Background'].inputs[0].default_value = (.62, .70, .78, 1)
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 5; sc.cycles.device = 'CPU'; sc.render.resolution_x = 400; sc.render.resolution_y = 460; sc.render.image_settings.file_format = 'JPEG'
def kamera(skad, cel=(0, 0.02, 0.33)):
    cam = bpy.data.objects.get('kam') or bpy.data.objects.new('kam', bpy.data.cameras.new('kam'))
    if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    sc.camera = cam; cam.location = skad; d = Vector(cel) - Vector(skad); cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 42

if CO == 'poza':
    scena_podgladu()
    reset(); kamera((1.25, 0.10, 0.36)); sc.render.filepath = os.path.join(WYJ, 'spoczynek.jpg'); bpy.ops.render.render(write_still=True)
    for i, f in enumerate((0.0, 0.25, 0.5, 0.75)):
        poza(f); pomocnicze()
        for nz, skad in (('bok', (1.25, 0.10, 0.36)), ('tyl', (0.0, 1.3, 0.42)), ('skos', (0.85, 0.85, 0.75))):
            kamera(skad); sc.render.filepath = os.path.join(WYJ, 'p%d_%s.jpg' % (i, nz)); bpy.ops.render.render(write_still=True)
    print('GOTOWE')

# ---------------- klipy ----------------
def zbierz(fn, n, petla=True):
    kl = []
    for k in range(n + 1):
        fn((k / n) % 1.0 if petla else k / n); pomocnicze(); kl.append({pb.name: (pb.matrix_basis.to_quaternion(), pb.location.copy(), pb.scale.copy()) for pb in PB})
    return kl
def zapisz(nazwa, kl):
    ac = bpy.data.actions.new(nazwa); arm.animation_data_create(); arm.animation_data.action = ac; poprz = {}
    for k, kl1 in enumerate(kl):
        for pb in PB:
            q, l, sk = kl1[pb.name]; q = q.copy()
            if pb.name in poprz and poprz[pb.name].dot(q) < 0: q.negate()
            poprz[pb.name] = q; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q; pb.keyframe_insert('rotation_quaternion', frame=k)
            if pb.name in ('Miednica', 'Szkielet'): pb.location = l; pb.keyframe_insert('location', frame=k)
            if pb.name == 'Owoc': pb.scale = (0, 0, 0); pb.keyframe_insert('scale', frame=k)
    ac.use_fake_user = True
    try: ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = len(kl) - 1
    except Exception: pass
    arm.animation_data.action = None; return ac
def na_pniu(u):      # trzyma się pnia i rozgląda: kończyny stoją, głowa chodzi na boki, ogon kołysze
    poza(0.12 + 0.0 * u, glowa_x=10 + 8 * math.sin(u * 2 * math.pi), glowa_z=55 * math.sin(u * 2 * math.pi + .6) * (0.6 + 0.4 * math.sin(u * 4 * math.pi)), ogon=0.0)
    for i in range(1, 10): obroc('Ogon%02d' % i, (0, 1, 0), math.radians(5) * math.sin(u * 4 * math.pi - i * .5))

if CO in ('klipy', 'pasek'):
    gora = zbierz(lambda u: poza(u), KLATEK); trzyma = zbierz(na_pniu, 96)
    print('ARM', arm.name, [o.name + ':' + o.type for o in bpy.data.objects if o.parent is None], 'kosci', len(PB))
    if CO == 'pasek':
        scena_podgladu(); sc.render.resolution_x = 300; sc.render.resolution_y = 400
        def pokaz(kl1):
            for pb in PB: q, l, sk = kl1[pb.name]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q; pb.location = l; pb.scale = sk
            odswiez()
        for i in range(8):
            pokaz(gora[int(i * KLATEK / 8)]); kamera((0.95, 0.75, 0.55), (0, 0.03, 0.34)); sc.render.filepath = os.path.join(WYJ, 'w%d.jpg' % i); bpy.ops.render.render(write_still=True)
        for i in range(4):
            pokaz(trzyma[i * 24]); kamera((0.95, 0.75, 0.55), (0, 0.03, 0.34)); sc.render.filepath = os.path.join(WYJ, 't%d.jpg' % i); bpy.ops.render.render(write_still=True)
        print('GOTOWE pasek')
    else:
        for a in list(bpy.data.actions): bpy.data.actions.remove(a)
        zapisz('Wspina', gora); zapisz('Schodzi', gora[::-1]); zapisz('Na_pniu', trzyma)
        for o in list(bpy.data.objects):
            if o.type == 'MESH': bpy.data.objects.remove(o, do_unlink=True)
        for blok in (bpy.data.images, bpy.data.materials, bpy.data.meshes):
            for x in list(blok):
                if x.users == 0: blok.remove(x)
        # plik wykonawcy ma na górze jeden węzeł „Malpa”; tu jest tak samo, żeby ścieżki klipów zgadzały się z prefabem co do litery
        for pb in PB: pb.matrix_basis = Matrix.Identity(4)
        bpy.ops.export_scene.gltf(filepath=WYJ, export_format='GLB', export_animations=True, export_animation_mode='ACTIONS', export_force_sampling=True, export_optimize_animation_size=False, export_skins=True, export_def_bones=False, export_yup=True, export_frame_range=False, export_anim_slide_to_zero=True)
        print('GOTOWE klipy', os.path.getsize(WYJ))
