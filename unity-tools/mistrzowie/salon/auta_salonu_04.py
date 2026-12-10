"""MIASTO MISTRZÓW - the owner's new BRAXHORN cars from his "Work" (10.12.2026 12:15 Braxhorn_R9_Spyder.glb "Masz Spidera,
zobacz, ten jest kot w chuj"; 12:16 "Ta lakier w konfiguratorze, no ten jest dobry"; 12:28 "na kierownicy też dawaj ...
Znaczek nasz"; 12:56 the orange one's screen "bardzo nisko wyświetlacz"; 13:01 Braxhorn_Vanta_X.glb "trzeba lampy przednie
dopasować, bo to stają uszczelki ... Weź się od razu dopasuj ... I zapisz ... Od razu moje znaczki robić ... Znaczki
zostawić"), made ready for the salon's gallery (pack pojazdy_salon_04, encrypted - the repository is public):
  - every car's lamps (13:18 "Chuja tam przerobiłeś"; 13:19 "Lampy trzeba wszędzie sprawdzać ... Lampy odstają"): each
    lamp unit (the source's "Front"/"Back") measured against the body's paint; VANTA X's headlamps stood 1-5 cm proud of
    it (the "uszczelki"): pressed flush (lampy_licuj); 16:23 "czarną uszczelkę na lampie ... Nie chcę jej widzieć": the
    lamp's dark frame outside its glass takes the body's paint (uszczelka_w_lakier: the lamp set into the body, 16:24
    "Lampa wmontowana w karoserię"); its dark inside behind the glass a silver reflector's (no black ring left);
  - r9_bx10021 BRAXHORN R9 SPYDER: its navigation screen sat low in the console: the screen's own piece (with its frame, if
    it is a piece of its own) raised 11 cm and tilted a little towards the driver;
  - both: each wheel under "Wheel FL/FR/RL/RR" at its centre (the calipers stay: they don't roll), each door under
    "BX_DoorPivot_FL/FR" at its front edge (the salon opens them), the steering wheel under "BX_Kierownica" at its centre;
    the BRAXHORN badge's places as pairs of empty nodes (BX_Znaczek_<where> at its middle, its child BX_Znaczek_<where>_N
    10 cm out along the surface's normal): the nose, the tail and the steering wheel's hub (under BX_Kierownica, so it turns
    with it) - the salon puts its BRAXHORN cap there (BraxChampionsSalonAuto: BraxChampionsFelgiKod.Znaczek);
  - the root: the real length, front -y (glTF +z), the middle over the origin, the tyres on the ground; textures 2048 at
    most; near about 220k triangles (the big pieces thinned evenly); a far LOD (<key>_lod1.glb, about 30 % of that).

    /tmp/bpyenv/.venv/bin/python auta_salonu_04.py VANTA_GLB R9_GLB OUT_DIR
    python3 przygotuj_auta_salonu.py OUT_DIR --target pojazdy_salon_04 --pack-name braxhorn-sklep-salon-auta-04 --pack

Never starts Unity, a build or a workflow."""
import json
import math
import sys
from pathlib import Path

import bpy  # noqa: I001 (the bpy module first: bmesh and mathutils come with it)
import bmesh
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

AUTA = {
    "vanta_bx10020": {"nazwa": "BRAXHORN VANTA X", "farba": "Paint"},
    "r9_bx10021": {"nazwa": "BRAXHORN R9 SPYDER", "farba": "Paint"},
}
KOLA = ("FL", "FR", "RL", "RR")


def bb(obj):
    lo = Vector((1e9,) * 3); hi = Vector((-1e9,) * 3)
    for x in obj:
        for c in x.bound_box:
            w = x.matrix_world @ Vector(c); lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
    return lo, hi


def wezel(nazwa, macierz, dzieci, rodzic=None):
    e = bpy.data.objects.new(nazwa, None); bpy.context.scene.collection.objects.link(e)
    e.empty_display_size = .05
    if rodzic is not None:
        e.parent = rodzic
    e.matrix_world = macierz
    bpy.context.view_layer.update()
    for d in dzieci:
        mw = d.matrix_world.copy(); d.parent = e; d.matrix_world = mw
    return e


def znaczek(nazwa, srodek, normalna, rodzic=None):
    """The badge's middle and a point 10 cm out along its normal (the salon reads the normal from the two)."""
    p = wezel(nazwa, Matrix.Translation(srodek), [], rodzic)
    wezel(nazwa + "_N", Matrix.Translation(srodek + normalna.normalized() * .1), [], p)
    return p


def uszczelka_w_lakier(o, nad):
    """16:23 "Ty widzisz czarną uszczelkę na lampie ... Nie chcę jej widzieć": the lamp unit's dark frame (its dark, opaque,
    untextured pieces) where no glass (Lens) lies over it takes the body's paint - the configurator's colour, the frame
    gone into the body; what is behind the glass stays dark, as a real lamp's inside. Returns the faces repainted."""
    mats = [m.name if m else "" for m in o.data.materials]
    if "Lens" not in mats or "Paint" not in bpy.data.materials:
        return 0
    ciemne = set()
    for i, m in enumerate(o.data.materials):
        b = m.node_tree.nodes.get("Principled BSDF") if m and m.node_tree else None
        if b is None or b.inputs["Base Color"].links:
            continue
        c = b.inputs["Base Color"].default_value
        if b.inputs["Alpha"].default_value > .9 and .2126 * c[0] + .7152 * c[1] + .0722 * c[2] < .05:
            ciemne.add(i)
    if "Paint" not in mats:
        o.data.materials.append(bpy.data.materials["Paint"]); mats.append("Paint")
    i_p, i_l = mats.index("Paint"), mats.index("Lens")
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
    sz = bm.copy()
    for f in [f for f in sz.faces if f.material_index != i_l]:
        sz.faces.remove(f)
    szklo = BVHTree.FromBMesh(sz); sz.free()
    odkryte = []
    for f in bm.faces:
        if f.material_index not in ciemne:
            continue
        c = f.calc_center_median(); r = nad(c)
        if r is None:
            continue
        if szklo.ray_cast(c + r[2] * .0005, r[2], .08)[0] is None:
            odkryte.append(f.index)
    bm.free()
    # behind the glass the same dark pieces read as a black ring round the light (16:23 again): the lamp's inside goes a
    # silver reflector's (no black left in the lamp; cut along the pieces' own edges - repainting part of them left ragged
    # dark teeth, 10.12 16:30)
    r = bpy.data.materials.get("BX_Reflektor")
    if r is None:
        r = bpy.data.materials.new("BX_Reflektor"); r.use_nodes = True
        b = r.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (.62, .64, .68, 1); b.inputs["Metallic"].default_value = .95
        b.inputs["Roughness"].default_value = .22
    o.data.materials.append(r); i_r = len(o.data.materials) - 1
    odkryte = set(odkryte); wnetrze = 0
    for p in o.data.polygons:
        if p.index in odkryte:
            p.material_index = i_p
        elif p.material_index in ciemne:
            p.material_index = i_r; wnetrze += 1
    o.data.update()
    return {"rama_w_lakier": len(odkryte), "wnetrze_srebrne": wnetrze}


def lampy_licuj(meshe, k=.1, baza=.0015, prog=.004):
    """Every lamp unit (the source's "Front" and "Back" pieces) checked against the body's paint: where it stood proud of
    it (VANTA X's headlamps 1-5 cm, the owner's "stają uszczelki ... Lampy odstają"), its depth over the paint pressed to
    a tenth (the lens a few millimetres over the paint, its frame 1-3 mm: flush, as a real car's), its order of layers
    kept. What lies over the paint's hole (no paint straight under it) moves as its nearest neighbours on the paint do;
    what is inside the body stays. Returns per piece the protrusion before and after (mm, median and the most)."""
    shell = meshe.get("Shell")
    if shell is None:
        return {}
    mats = [m.name if m else "" for m in shell.data.materials]
    t = bmesh.new(); t.from_mesh(shell.data); t.transform(shell.matrix_world)
    for f in [f for f in t.faces if mats[f.material_index] != "Paint"]:
        t.faces.remove(f)
    drzewo = BVHTree.FromBMesh(t); t.free()

    def nad(w):
        loc, nor, _, _ = drzewo.find_nearest(w)
        if loc is None:
            return None
        s = (w - loc).dot(nor)
        return s, ((w - loc) - nor * s).length, nor

    wynik = {}
    for nazwa in ("Front", "Back"):
        o = meshe.get(nazwa)
        if o is None:
            continue
        mw = o.matrix_world; odw = mw.inverted()
        W = [mw @ v.co for v in o.data.vertices]
        ruch, przed = {}, []
        for i, w in enumerate(W):
            r = nad(w)
            if r is None or r[1] > .01:
                continue                                                 # no paint straight under it
            s, _, nor = r; przed.append(s)
            cel = s if s <= 0 else k * s + baza * min(1.0, s / .003)
            ruch[i] = nor * (cel - s)
        pod_farba = len(ruch) / max(1, len(W))
        if pod_farba < .95:
            # a unit set in an opening of the body (VANTA X's and R9's tail lamps, 10.12 13:25: pressed they came out
            # crumpled): the paint under it is the opening's walls, not its face - left as the owner made it
            wynik[nazwa] = {"pod_farba": round(pod_farba, 2), "zmienione": 0, "uwaga": "w otworze nadwozia - bez zmian"}
            continue
        if len(przed) < 50 or float(np.percentile(przed, 50)) < prog:
            wynik[nazwa] = {"przed_mm": round(float(np.percentile(przed, 50)) * 1000, 1) if przed else None, "zmienione": 0}
            continue
        kd = KDTree(len(ruch))
        for i in ruch:
            kd.insert(W[i], i)
        kd.balance()
        for i, w in enumerate(W):
            if i in ruch:
                continue
            bl = kd.find_n(w, 8); suma = Vector(); wagi = 0.0
            for _, j, d in bl:
                g = 1.0 / (d + .002); suma += ruch[j] * g; wagi += g
            ruch[i] = suma / wagi if wagi else Vector()
        for i, v in enumerate(o.data.vertices):
            v.co = odw @ (W[i] + ruch[i])
        o.data.update()
        po = [r[0] for r in (nad(mw @ v.co) for v in o.data.vertices) if r is not None and r[1] <= .01]
        wynik[nazwa] = {"przed_mm": [round(float(np.percentile(przed, q)) * 1000, 1) for q in (50, 100)],
                        "po_mm": [round(float(np.percentile(po, q)) * 1000, 1) for q in (50, 100)], "zmienione": len(W)}
        wynik[nazwa]["uszczelka_w_lakier"] = uszczelka_w_lakier(o, nad)
    return wynik


def ekran_wyzej(obj, podnies=.11, pochyl=12.0):
    """R9 SPYDER: the navigation screen's piece raised and tilted towards the driver."""
    mats = [m.name if m else "" for m in obj.data.materials]
    if "Nav" not in mats:
        return 0
    i_nav = mats.index("Nav")
    bm = bmesh.new(); bm.from_mesh(obj.data); bm.faces.ensure_lookup_table()
    start = [f for f in bm.faces if f.material_index == i_nav]
    wyspa = set(start); stos = list(start)
    while stos:
        f = stos.pop()
        for e in f.edges:
            for g in e.link_faces:
                if g not in wyspa:
                    wyspa.add(g); stos.append(g)
    if len(wyspa) > 4000:
        bm.free(); print("R9 ekran: kawałek ekranu sklejony z kabiną (" + str(len(wyspa)) + " ścian) - nie ruszony"); return 0
    verts = {v for f in wyspa for v in f.verts}
    c = sum((v.co for v in verts), Vector()) / len(verts)
    # tilted about the screen's own width axis (local y), its top back towards the driver (+x in the source: the front is -x)
    obr = Matrix.Rotation(math.radians(pochyl), 3, "Y")
    for v in verts:
        v.co = c + obr @ (v.co - c) + Vector((.0, 0, podnies))
    bm.to_mesh(obj.data); bm.free()
    return len(wyspa)


def przygotuj(key, src, out):
    cfg = AUTA[key]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(src))
    meshe = {x.name: x for x in bpy.data.objects if x.type == "MESH"}
    raport = {}
    raport["lampy"] = lampy_licuj(meshe)                                 # every car: the lamps flush with the body
    if key.startswith("r9") and "Cabin" in meshe:
        raport["ekran_scian"] = ekran_wyzej(meshe["Cabin"])
    for m in bpy.data.materials:                                         # nothing glowing (the owner's rule)
        if m.node_tree and "Principled BSDF" in m.node_tree.nodes:
            b = m.node_tree.nodes["Principled BSDF"]
            if "Emission Strength" in b.inputs:
                b.inputs["Emission Strength"].default_value = 0
    for x in meshe.values():                                             # free of the source's nodes, world kept
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    for x in [x for x in bpy.data.objects if x.type in ("EMPTY", "ARMATURE")]:
        bpy.data.objects.remove(x)
    bpy.context.view_layer.update()
    # turned: the source's front is -x; the salon's frame (as auta_salonu_03) wants it -y (glTF +z)
    for x in meshe.values():
        x.matrix_world = Matrix.Rotation(math.radians(90), 4, "Z") @ x.matrix_world
    bpy.context.view_layer.update()
    # the wheels (the calipers stay where they are), the doors, the steering wheel
    for r in KOLA:
        k = meshe.get("Wheel_" + r)
        if k is None:
            raise SystemExit(key + ": brak koła Wheel_" + r)
        lo, hi = bb([k]); wezel("Wheel " + r, Matrix.Translation((lo + hi) * .5), [k])
    for strona, nazwa, lewe in (("FL", "Door_L", True), ("FR", "Door_R", False)):
        d = meshe.get(nazwa)
        if d is None:
            continue
        lo, hi = bb([d])
        zawias = Vector((hi.x if (lo.x + hi.x) > 0 else lo.x, lo.y + .02, lo.z + (hi.z - lo.z) * .55))
        wezel("BX_DoorPivot_" + strona, Matrix.Translation(zawias), [d])
    ster = meshe.get("Steering")
    kier = None
    if ster is not None:
        v = np.array([tuple(ster.matrix_world @ w.co) for w in ster.data.vertices])
        c = v.mean(0); _, _, vt = np.linalg.svd(v - c); n = Vector(vt[2]).normalized()
        if n.y > 0:
            n = -n                                                       # along the column away from the driver (towards -y)
        Y = -n; Z = (Vector((0, 0, 1)) - Vector((0, 0, 1)).dot(Y) * Y).normalized(); X = Y.cross(Z)
        kier = wezel("BX_Kierownica", Matrix.Translation(Vector(c)) @ Matrix((X, Y, Z)).transposed().to_4x4(), [ster])
        # the hub's face towards the driver (+y): the farthest point of the wheel near its middle along the column
        d = (v - c) @ np.array(tuple(-n)); r = np.linalg.norm((v - c) - np.outer(d, np.array(tuple(-n))), axis=1)
        piasta = d[r < .05].max() if (r < .05).any() else .03
        znaczek("BX_Znaczek_Kierownica", Vector(c) + (-n) * (piasta + .002), -n, kier)
    # the nose and the tail: rays along the car's axis at mid height of the lamps' line
    nadwozie = [x for x in meshe.values() if x.name in ("Shell", "Front", "Back")]
    lo, hi = bb(list(meshe.values()))
    for nazwa, start, kierunek, wys in (("BX_Znaczek_Przod", -20.0, 1.0, .52), ("BX_Znaczek_Tyl", 20.0, -1.0, .60)):
        najb = None
        for x in nadwozie:
            bm = bmesh.new(); bm.from_mesh(x.data); bm.transform(x.matrix_world)
            t = BVHTree.FromBMesh(bm); bm.free()
            for dz in (0.0, .03, -.03, .06):
                hit = t.ray_cast(Vector((0, start, lo.z + (hi.z - lo.z) * wys + dz)), Vector((0, kierunek, 0)))
                if hit[0] is not None and (najb is None or abs(hit[0].y - start) < abs(najb[0].y - start)):
                    najb = hit
        if najb is not None:
            nrm = najb[1] if najb[1].y * kierunek < 0 else -najb[1]
            znaczek(nazwa, najb[0] + nrm.normalized() * .002, nrm)
            raport[nazwa] = [round(v, 3) for v in najb[0]]
    # the root: real length, the middle over the origin, the tyres on the ground
    korzen = bpy.data.objects.new(cfg["nazwa"], None); bpy.context.scene.collection.objects.link(korzen)
    for x in [x for x in bpy.data.objects if x.parent is None and x is not korzen]:
        x.parent = korzen
    bpy.context.view_layer.update()
    lo, hi = bb([x for x in bpy.data.objects if x.type == "MESH"])
    korzen.location -= Vector(((lo.x + hi.x) * .5, (lo.y + hi.y) * .5, lo.z)); bpy.context.view_layer.update()
    for im in bpy.data.images:                                           # the phone's budget: 2048 at most
        if im.size[0] > 2048:
            im.scale(2048, int(2048 * im.size[1] / im.size[0]))
    trojkaty = sum(len(p.vertices) - 2 for x in bpy.data.objects if x.type == "MESH" for p in x.data.polygons)

    def eksport(plik):
        bpy.ops.export_scene.gltf(filepath=str(plik), export_format="GLB", export_image_format="JPEG", export_jpeg_quality=88,
                                  export_apply=True, export_yup=True, export_extras=False)
    out.mkdir(parents=True, exist_ok=True)
    # the phone's budget: about 220k triangles near (the salon's other cars 160k), the big pieces thinned evenly
    if trojkaty > 220000:
        r = 220000 / trojkaty
        for x in [x for x in bpy.data.objects if x.type == "MESH"]:
            if len(x.data.polygons) > 2000:
                md = x.modifiers.new("lod0", "DECIMATE"); md.ratio = r
        raport["trojkaty_lod0"] = 220000
    eksport(out / (key + ".glb"))
    for x in [x for x in bpy.data.objects if x.type == "MESH"]:
        if len(x.data.polygons) > 200:
            md = x.modifiers.new("lod", "DECIMATE"); md.ratio = .3
    eksport(out / (key + "_lod1.glb"))
    lo, hi = bb([x for x in bpy.data.objects if x.type == "MESH"])
    return dict(nazwa=cfg["nazwa"], dlugosc=round(hi.y - lo.y, 3), szerokosc=round(hi.x - lo.x, 3), wysokosc=round(hi.z - lo.z, 3),
                trojkaty=trojkaty, lakier=cfg["farba"], kola=["Wheel " + r for r in KOLA], drzwi=["BX_DoorPivot_FL", "BX_DoorPivot_FR"],
                kierownica="BX_Kierownica" if kier else None, **raport)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    vanta, r9, wy = Path(a[0]), Path(a[1]), Path(a[2]) / "pojazdy_salon_04"
    katalog = {"cel": "pojazdy_salon_04", "auta": {"vanta_bx10020": przygotuj("vanta_bx10020", vanta, wy), "r9_bx10021": przygotuj("r9_bx10021", r9, wy)}}
    (wy / "katalog.json").write_text(json.dumps(katalog, ensure_ascii=False, indent=1), encoding="utf-8")
    print("AUTA_SALONU_04", json.dumps(katalog, ensure_ascii=False))
