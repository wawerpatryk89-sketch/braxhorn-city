"""MIASTO R1 — tramwaj-restauracja t1 (Tripo właściciela) przed Długą 43: skala 1:1, prawdziwe szyby, wnętrze restauracji.

Właściciel 9.12, 12:25: „ten wagonik… te szyby… żeby wyglądał premium bardziej”; 12:35: okna z odbiciem światła.
Model Tripo ma 1 m długości i proporcje „zabawki” (za szeroki i za wysoki) → skala osobno w osiach do wymiarów wagonu
typu N (Bydgoszcz, nr 33 na zdjęciach IMG_3080–3082): długość ze zderzakami 10,8 m, pudło 2,2 m szerokości, dach 3,25 m.
Szyby były namalowane w teksturze (smugi, nieprzezroczyste) → płaszczyzny cięcia po krawędziach okien zmierzonych na
rzutach (o_bok_*.png, 2000 px = 1 m modelu), ściany w oknach wycięte, w otworach: rama, szyba (alfa BLEND, ciemna bez
tekstury = w grze szkło z odbiciem, BraxRegion.ConvertGltf), za szybą wnętrze ze skanów Poly Haven: podłoga z desek,
boazeria, kremowy sufit, stoliki z wiśni lakierowanej, loże obite brązową skórą, lampki na stolikach i klosze pod sufitem.

uruchom: python -c "import sys; sys.argv=['x','--',WE,WY,TEX]; exec(open('wagon_t1.py').read())"   (bpy)
"""
import math
import sys

import bpy
import bmesh
import mathutils
import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:]
WE, WY, TEX = argv[0], argv[1], argv[2]
SX, SY, SZ = 8.2, 10.8, 8.8                       # m na jednostkę modelu (szer., dł., wys.)
# okna boczne (jednostki modelu, y wzdłuż wagonu) — rzut boczny o_bok_px/o_bok_mx; oba boki symetryczne co do 5 mm
OKNA_Y = [(-.4475, -.3975), (-.369, -.3325), (-.3025, -.261), (-.251, -.215), (-.186, -.071), (-.0575, .055), (.0675, .1825),
          (.216, .2525), (.269, .3025), (.33, .3675), (.3985, .451)]
OKNA_Z = (.1925, .294)
DUZE = (4, 5, 6)                                   # trzy duże okna salonu z uchylnym nadświetlem
CZOLO_X, CZOLO_Z = (-.073, .077), (.195, .277)     # okno czołowe (o_przod_py, 1100 px = 1 m)
# lico zewnętrzne boku w pasie okien (pół szerokości, jednostki modelu) wzdłuż wagonu: salon szeroki, pomosty z drzwiami
# i kabiny węższe (przekrój ścian |n.x| > 0,7 na z 0,20–0,29)
PROF_Y = [0, .20, .22, .25, .28, .31, .34, .37, .40, .43, .46, .48]
PROF_W = [.132, .132, .126, .124, .106, .101, .096, .100, .098, .095, .092, .090]
def lico_w(y): return float(np.interp(abs(y), PROF_Y, PROF_W))

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=WE)
ob = [o for o in bpy.context.scene.objects if o.type == "MESH"][0]
bpy.context.view_layer.objects.active = ob; ob.select_set(True)
ob.scale = (ob.scale[0] * SX, ob.scale[1] * SY, ob.scale[2] * SZ)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
ob.name = "tramwaj_t1"; mat_tripo = ob.data.materials[0]

oy = [(a * SY, b * SY) for a, b in OKNA_Y]; oz = (OKNA_Z[0] * SZ, OKNA_Z[1] * SZ)
cx = (CZOLO_X[0] * SX, CZOLO_X[1] * SX); cz = (CZOLO_Z[0] * SZ, CZOLO_Z[1] * SZ)

# ---- cięcie: płaszczyzny po krawędziach okien, potem usunięcie ścian w środku prostokątów
bm = bmesh.new(); bm.from_mesh(ob.data)
def tnij(co, no):
    g = bm.verts[:] + bm.edges[:] + bm.faces[:]
    bmesh.ops.bisect_plane(bm, geom=g, plane_co=co, plane_no=no, clear_inner=False, clear_outer=False, dist=1e-5)
for a, b in oy:
    tnij((0, a, 0), (0, 1, 0)); tnij((0, b, 0), (0, 1, 0))
for z in oz + cz: tnij((0, 0, z), (0, 0, 1))
for x in cx: tnij((x, 0, 0), (1, 0, 0))
bm.faces.ensure_lookup_table()
usun = []; lico_boku = {}; lico_czola = {}
for f in bm.faces:
    c = f.calc_center_median(); n = f.normal
    if abs(n.x) > .5 and abs(c.x) > (lico_w(c.y / SY) - .014) * SX and oz[0] < c.z < oz[1]:
        for i, (a, b) in enumerate(oy):
            if a < c.y < b:
                usun.append(f); lico_boku.setdefault((i, 1 if c.x > 0 else -1), []).append(abs(c.x)); break
    elif abs(n.y) > .5 and abs(c.y) > 4.3 and cz[0] < c.z < cz[1] and cx[0] < c.x < cx[1]:
        usun.append(f); lico_czola.setdefault(1 if c.y > 0 else -1, []).append(abs(c.y))
# Tripo zrobił w środku drugą, wewnętrzną skorupę z namalowanym wnętrzem (|x| ok. 0,09–0,10 modelu) — przez nowe szyby
# byłoby ją widać; wszystko wewnątrz pudła usunięte, wnętrze budujemy od nowa
wew = []
for f in bm.faces:
    c = f.calc_center_median()
    if abs(c.y) < .455 * SY and .15 * SZ < c.z < .335 * SZ and abs(c.x) < (lico_w(c.y / SY) - .016) * SX: wew.append(f)
print("WNETRZE_TRIPO usunięte", len(wew))
bmesh.ops.delete(bm, geom=list(set(usun) | set(wew)), context="FACES")
bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=.0015)
# gładkie cieniowanie z ostrymi krawędziami powyżej 35° (Tripo: płaskie trójkąty widoczne na pomarańczowych blachach)
for e in bm.edges: e.smooth = not (e.is_boundary or (len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(35)))
for f in bm.faces: f.smooth = True
bm.to_mesh(ob.data); bm.free()
try:
    bpy.ops.mesh.customdata_custom_splitnormals_clear()
except Exception as ex: print("normalne własne:", ex)
print("WYCIETE", len(usun), "okien bocznych", len(lico_boku), "czołowych", len(lico_czola))


# ---- materiały
def mat(nazwa, kol=(1, 1, 1), tex=None, szorst=.6, metal=0.0, emis=None, alfa=None):
    m = bpy.data.materials.new(nazwa); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*kol, 1); b.inputs["Roughness"].default_value = szorst; b.inputs["Metallic"].default_value = metal
    if tex:
        im = nt.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(f"{TEX}/{tex}.jpg")
        if kol != (1, 1, 1):
            mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1
            nt.links.new(im.outputs["Color"], mx.inputs["A"]); mx.inputs["B"].default_value = (*kol, 1)
            nt.links.new(mx.outputs["Result"], b.inputs["Base Color"])
        else: nt.links.new(im.outputs["Color"], b.inputs["Base Color"])
    if emis:
        b.inputs["Emission Color"].default_value = (*emis, 1); b.inputs["Emission Strength"].default_value = 1.0
    if alfa is not None:
        b.inputs["Alpha"].default_value = alfa
        if hasattr(m, "surface_render_method"): m.surface_render_method = "BLENDED"
        else: m.blend_method = "BLEND"
    return m


M = dict(
    szyba=mat("t1_szyba", (.03, .04, .045), szorst=.05, alfa=.35),
    rama=mat("t1_rama", (.22, .17, .13), szorst=.5),
    podloga=mat("t1_podloga", tex="wood_floor", szorst=.55),
    boazeria=mat("t1_boazeria", tex="teak_veneer", szorst=.45),
    sufit=mat("t1_sufit", (.95, .9, .8), tex="white_stucco", szorst=.85),
    stol=mat("t1_stol", tex="lacquered_cherry_wood", szorst=.3),
    skora=mat("t1_skora", (.62, .36, .28), tex="brown_leather", szorst=.5),
    mosiadz=mat("t1_mosiadz", (.78, .6, .32), szorst=.3, metal=1.0),
    klosz=mat("t1_klosz", (1, .96, .88), szorst=.4, emis=(1.0, .78, .5)),
    abazur=mat("t1_abazur", (.93, .86, .7), szorst=.8, emis=(.55, .4, .24)),
)
NAZWY = list(M)
me = bpy.data.meshes.new("wnetrze"); wn = bpy.data.objects.new("wnetrze", me); bpy.context.scene.collection.objects.link(wn)
for k in NAZWY: me.materials.append(M[k])
bw = bmesh.new(); uvl = bw.loops.layers.uv.new("UVMap")
KAFEL = dict(podloga=1.6, boazeria=1.2, sufit=2.0, stol=.9, skora=.7)


def quad(k, a, b, c, d):
    vs = [bw.verts.new(p) for p in (a, b, c, d)]
    f = bw.faces.new(vs); f.material_index = NAZWY.index(k); f.normal_update()
    n = f.normal; ax = max(range(3), key=lambda i: abs(n[i])); u_, v_ = [(1, 2), (0, 2), (0, 1)][ax]
    t = KAFEL.get(k, 1.0)
    for l in f.loops: l[uvl].uv = (l.vert.co[u_] / t, l.vert.co[v_] / t)
    return f


def box(k, x0, x1, y0, y1, z0, z1, bez=()):
    P = lambda x, y, z: mathutils.Vector((x, y, z))
    sc = {"-x": (P(x0, y1, z0), P(x0, y0, z0), P(x0, y0, z1), P(x0, y1, z1)), "+x": (P(x1, y0, z0), P(x1, y1, z0), P(x1, y1, z1), P(x1, y0, z1)),
          "-y": (P(x0, y0, z0), P(x1, y0, z0), P(x1, y0, z1), P(x0, y0, z1)), "+y": (P(x1, y1, z0), P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1)),
          "-z": (P(x0, y1, z0), P(x1, y1, z0), P(x1, y0, z0), P(x0, y0, z0)), "+z": (P(x0, y0, z1), P(x1, y0, z1), P(x1, y1, z1), P(x0, y1, z1))}
    for s, q in sc.items():
        if s not in bez: quad(k, *q)


def walec(k, c, r, h, seg=10):
    for i in range(seg):
        a0, a1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        p0 = (c[0] + r * math.cos(a0), c[1] + r * math.sin(a0)); p1 = (c[0] + r * math.cos(a1), c[1] + r * math.sin(a1))
        quad(k, (*p0, c[2]), (*p1, c[2]), (*p1, c[2] + h), (*p0, c[2] + h))


def kula(k, c, r, seg=10, pas=6):
    for j in range(pas):
        t0, t1 = math.pi * j / pas - math.pi / 2, math.pi * (j + 1) / pas - math.pi / 2
        for i in range(seg):
            a0, a1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
            pt = lambda a, t: (c[0] + r * math.cos(t) * math.cos(a), c[1] + r * math.cos(t) * math.sin(a), c[2] + r * math.sin(t))
            quad(k, pt(a0, t0), pt(a1, t0), pt(a1, t1), pt(a0, t1))


# ---- szyby i ramy w otworach (lico = średnie |x| wyciętych ścian danego okna)
R = .045                                           # szerokość ramy (m)
for (i, s), xs in lico_boku.items():
    a, b = oy[i]; xw = float(np.median(xs))
    xg = s * (xw - .03)
    quad("szyba", *[mathutils.Vector(p) for p in ((xg, a, oz[0]), (xg, b, oz[0]), (xg, b, oz[1]), (xg, a, oz[1]))][::(1 if s > 0 else -1)])
    x0, x1 = sorted((s * (xw - .14), s * (xw + .012)))
    box("rama", x0, x1, a - .01, b + .01, oz[0] - .01, oz[0] + R)           # parapet
    box("rama", x0, x1, a - .01, b + .01, oz[1] - R, oz[1] + .01)
    box("rama", x0, x1, a - .01, a + R, oz[0] + R, oz[1] - R); box("rama", x0, x1, b - R, b + .01, oz[0] + R, oz[1] - R)
    if i in DUZE:                                  # nadświetle uchylne i słupek środkowy
        zt = .2375 * SZ; box("rama", x0, x1, a + R, b - R, zt - .025, zt + .025)
for s, ys in lico_czola.items():
    yw = float(np.median(ys)); yg = s * (yw - .03)
    q = [(cx[0], yg, cz[0]), (cx[1], yg, cz[0]), (cx[1], yg, cz[1]), (cx[0], yg, cz[1])]
    quad("szyba", *[mathutils.Vector(p) for p in (q if s < 0 else q[::-1])])
    y0, y1 = sorted((s * (yw - .14), s * (yw + .012)))
    box("rama", cx[0] - .01, cx[1] + .01, y0, y1, cz[0] - .01, cz[0] + R); box("rama", cx[0] - .01, cx[1] + .01, y0, y1, cz[1] - R, cz[1] + .01)
    box("rama", cx[0] - .01, cx[0] + R, y0, y1, cz[0] + R, cz[1] - R); box("rama", cx[1] - R, cx[1] + .01, y0, y1, cz[0] + R, cz[1] - R)

# ---- wnętrze (ściany od środka, normalne do środka wagonu)
F = .88; SUF = 2.95; XW = .9; XP = .64; YS = 2.85; YE = 4.9      # podłoga, sufit, boazeria salonu i pomostów
P = mathutils.Vector
for (y0, y1, xw) in ((-YS, YS, XW), (YS, YE, XP), (-YE, -YS, XP)):
    quad("podloga", P((-xw, y0, F)), P((xw, y0, F)), P((xw, y1, F)), P((-xw, y1, F)))
    quad("sufit", P((-xw, y1, SUF)), P((xw, y1, SUF)), P((xw, y0, SUF)), P((-xw, y0, SUF)))
    for s in (-1, 1):
        x = s * xw
        def sc(ya, yb, z0, z1, k="boazeria"):
            ya, yb = max(ya, y0), min(yb, y1)
            if yb - ya < .005: return
            q = [P((x, ya, z0)), P((x, yb, z0)), P((x, yb, z1)), P((x, ya, z1))]
            quad(k, *(q if s < 0 else q[::-1]))
        sc(y0, y1, F, oz[0]); sc(y0, y1, oz[1], SUF, "sufit")
        gr = [-YE] + [v for ab in oy for v in ab] + [YE]
        for j in range(0, len(gr), 2): sc(gr[j], gr[j + 1], oz[0], oz[1])      # filary między oknami
        box("rama", *sorted((x, x - s * .05)), y0, y1, oz[0] - .05, oz[0])      # parapet wewnętrzny
for s in (-1, 1):                                  # przegrody salon/pomost (od obu stron) z drzwiami w przejściu
    y = s * YS
    for x0, x1 in ((-XW, -XP), (XP, XW)):
        for zz in ((F, SUF),):
            quad("boazeria", P((x0, y, F)), P((x1, y, F)), P((x1, y, SUF)), P((x0, y, SUF)))
            quad("boazeria", P((x1, y, F)), P((x0, y, F)), P((x0, y, SUF)), P((x1, y, SUF)))
for s in (-1, 1):
    y = s * YE
    def kc(x0, x1, z0, z1, k="boazeria"):
        q = [P((x0, y, z0)), P((x1, y, z0)), P((x1, y, z1)), P((x0, y, z1))]
        quad(k, *(q if s > 0 else q[::-1]))
    kc(-XP, XP, F, cz[0]); kc(-XP, XP, cz[1], SUF, "sufit"); kc(-XP, cx[0], cz[0], cz[1]); kc(cx[1], XP, cz[0], cz[1])

# stoliki z lożami pod dużymi oknami, lampki na stolikach
for i in DUZE:
    a, b = oy[i]; yc = (a + b) / 2
    for s in (-1, 1):
        xin, xout = s * .36, s * XW
        x0, x1 = sorted((xin, xout))
        box("stol", x0, x1, yc - .36, yc + .36, F + .71, F + .75)                 # blat
        xn = s * .6; walec("mosiadz", (xn, yc, F), .035, .71, 8); box("mosiadz", xn - .2, xn + .2, yc - .2, yc + .2, F, F + .02)
        for d in (-1, 1):                          # loża: siedzisko + wysokie oparcie
            yb = yc + d * .62
            box("skora", x0, x1, yb - .24, yb + .24, F + .38, F + .48)
            box("boazeria", x0, x1, yb - .22, yb + .22, F, F + .38)
            yo = yc + d * .86
            box("skora", x0, x1, yo - .06, yo + .06, F + .48, F + 1.12)
        xl = s * (XW - .12)
        walec("mosiadz", (xl, yc, F + .75), .012, .28, 6); kula("abazur", (xl, yc, F + 1.08), .075, 12, 6)
# klosze pod sufitem
for yc in (-2.1, -.7, .7, 2.1):
    walec("mosiadz", (0, yc, SUF - .22), .01, .22, 6); kula("klosz", (0, yc, SUF - .3), .11, 16, 8)
# lada z półką przy jednym pomoście (restauracja: wydawka)
box("stol", -XP, -.05, 3.2, 3.75, F + 1.0, F + 1.05); box("boazeria", -XP, -.1, 3.25, 3.7, F, F + 1.0, bez=("+z",))

bw.normal_update(); bw.to_mesh(me); bw.free()
bpy.ops.object.select_all(action="DESELECT"); wn.select_set(True); ob.select_set(True); bpy.context.view_layer.objects.active = ob
bpy.ops.object.join()
tr = sum(len(p.vertices) - 2 for p in ob.data.polygons)
mn = np.min([v.co for v in ob.data.vertices], axis=0); mx = np.max([v.co for v in ob.data.vertices], axis=0)
print("TROJKATY", tr, "WYMIARY", [round(float(v), 2) for v in mx - mn], "MIN", [round(float(v), 2) for v in mn])
bpy.ops.export_scene.gltf(filepath=WY, export_format="GLB", export_yup=True, use_selection=True, export_apply=True)
print("ZAPIS", WY)
