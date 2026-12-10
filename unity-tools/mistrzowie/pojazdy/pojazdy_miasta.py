"""MIASTO MISTRZÓW - the city's service vehicles from the owner's estate release (Osiedle_14_pojazdow_z_tablicami.zip, his
models; 9.12.2026 22:10: "Policję stawiasz koło komisariatu. Ambulans stawiasz, kurwa, z 2 co najmniej. Ambulanse koło
szpitala"; "A jeszcze był taki bus antyterrorystów ... też był dobry"; "trzeba zrobić postój taksówek ... i tą taksówkę
wstawić w mieście"; 22:11 "z możliwością dojazdy dla mnie, będę chciał sobie jechać po mieście ... Drzwi się muszą
otwierać ... Koła się muszą kręcić, kierownica też się musi kręcić"). Made ready for the phone and for driving:
  - as the salon's cars: front +z (glTF), real metres, the tyres on y = 0, nothing glowing, images at most 2048;
  - the four wheels each under its own node "Wheel FL/FR/RL/RR" at its centre, unturned (a car turns them about their x):
    every round part of a corner (tyre, rim, disc - parts of shared meshes split off by their loose pieces) goes with it;
  - the steering wheel (its rim found by rays-free geometry: the ring in front of the driver's seat, its spokes and hub
    the pieces inside the ring) under "BX_Kierownica" at its centre, its glTF +z along the column away from the driver;
  - the far LOD (every part to 30 %); the doors are cut afterwards on the side elevation's shut lines
    (pojazdy_drzwi.py, the salon's drzwi_salonu.split with these bodies' profiles).
Blender (bpy) only; never starts Unity, a build or a workflow.

    python pojazdy_miasta.py SRC_DIR OUT_DIR      (OUT_DIR/<key>.glb, <key>_lod1.glb, katalog.json)
"""
import json
import math
import sys
from pathlib import Path

import bpy  # first: the bpy wheel provides bmesh and mathutils only after it
import bmesh
import numpy as np
from mathutils import Matrix, Vector

# key -> source, name, real length (m), the steering wheel: (its rim's mesh, its rim's centre in Blender metres) or named nodes
POJAZDY = {
    "policja_bx10001": dict(src="Braxhorn_Policja_Kombi_BX10001.glb", nazwa="POLICJA BX 10001", dl=4.72,
                            ster=("Kabina", (.44, -.46, 1.15))),
    "policja_bx10002": dict(src="Braxhorn_Policja_Kombi_BX10002.glb", nazwa="POLICJA BX 10002", dl=4.72,
                            ster=("Kabina", (.44, -.46, 1.15))),
    "spkp_bx10003": dict(src="R5_Braxhorn_SPKP_BX10003.glb", nazwa="POLICJA SPKP BX 10003", dl=5.97,
                         ster_wezly=("Wieniec kierownicy kierowcy", "Szprycha kierownicy", "Piasta kierownicy")),
    "ambulans_bx10004": dict(src="Braxhorn_Ambulans_BX10004.glb", nazwa="AMBULANS BX 10004", dl=6.21,
                             ster=("Moulded black ABS", (.46, -1.54, 1.63))),
    "taxi_bx10005": dict(src="Braxhorn_Taxi_BX10005.glb", nazwa="TAXI BX 10005", dl=4.62,
                         ster=("Poly Haven Leather White - graphite hide", (.39, -.48, 1.18))),
}
ROGI = ("FL", "FR", "RL", "RR")


def meshe():
    return [o for o in bpy.data.objects if o.type == "MESH"]


def bb(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    return (Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))),
            Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))))


def wyspy(o):
    """the mesh's loose pieces (welded at 0.5 mm, so a UV seam does not split one): [(vertex indices, centre, size)]"""
    me = o.data; n = len(me.vertices)
    if n == 0:
        return []
    co = np.empty(n * 3); me.vertices.foreach_get("co", co); co = co.reshape(n, 3)
    mw = np.array(o.matrix_world); co = co @ mw[:3, :3].T + mw[:3, 3]
    _, inv = np.unique(np.round(co / .0005).astype(np.int64), axis=0, return_inverse=True); inv = inv.ravel()
    ev = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ev); ev = inv[ev.reshape(-1, 2)]
    m = inv.max() + 1; rodzic = np.arange(m)
    def korz(a):
        while rodzic[a] != a:
            rodzic[a] = rodzic[rodzic[a]]; a = rodzic[a]
        return a
    for a, b in ev:
        ra, rb = korz(a), korz(b)
        if ra != rb:
            rodzic[ra] = rb
    k = np.array([korz(i) for i in range(m)])[inv]
    out = []
    for r in np.unique(k):
        idx = np.where(k == r)[0]; p = co[idx]
        out.append((idx, p.mean(0), np.ptp(p, 0)))
    return out


def oddziel(o, grupy):
    """each group of vertex indices of `o` into an object of its own (marked first: a separation renumbers the mesh)"""
    for nazwa, idx in grupy:
        o.vertex_groups.new(name=nazwa).add([int(i) for i in idx], 1., "REPLACE")
    nowe = {}
    for nazwa, _ in grupy:
        bpy.ops.object.select_all(action="DESELECT"); bpy.context.view_layer.objects.active = o; o.select_set(True)
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="DESELECT")
        o.vertex_groups.active_index = o.vertex_groups[nazwa].index
        bpy.ops.object.vertex_group_select()
        bpy.ops.mesh.separate(type="SELECTED"); bpy.ops.object.mode_set(mode="OBJECT")
        n = [x for x in bpy.context.selected_objects if x is not o]
        if n:
            n[0].name = o.name + " | " + nazwa
            for g in list(n[0].vertex_groups):
                n[0].vertex_groups.remove(g)
            nowe[nazwa] = n[0]
    for g in list(o.vertex_groups):
        o.vertex_groups.remove(g)
    return nowe


def wezel(nazwa, macierz, dzieci):
    e = bpy.data.objects.new(nazwa, None); bpy.context.scene.collection.objects.link(e)
    e.matrix_world = macierz; bpy.context.view_layer.update()
    for d in dzieci:
        mw = d.matrix_world.copy(); d.parent = e; d.matrix_world = mw
    return e


def kola():
    """the four corners: the source's wheel meshes (Wheel_Front_L, Wheel_FL ...), then every round piece of any other mesh
    lying inside a wheel's cylinder (the tyres, rims and discs of shared meshes) - all under "Wheel XX" at its centre"""
    zrodla = {}
    for o in meshe():
        n = o.name.lower().replace("_", " ")
        for r, wz in (("FL", ("front l", " fl")), ("FR", ("front r", " fr")), ("RL", ("rear l", " rl")), ("RR", ("rear r", " rr"))):
            if n.startswith("wheel") and any((n + " ").find(w + " ") >= 0 or n.endswith(w.strip()) for w in wz):
                zrodla.setdefault(r, []).append(o)
    if set(zrodla) != set(ROGI):
        # (the SPKP bus: "Koło | ..." per corner by its place - left +x, the nose -y; the arches' liners are not wheels)
        import re
        wz = re.compile(r"(?i)wheel|koło|kolo|opona|felg|tyre|tire")
        nie = re.compile(r"(?i)wnęk|wnek|nadkol|arch|well|house|piast|kołnierz")
        lo, hi = bb(meshe()); cx, cy = (lo.x + hi.x) * .5, (lo.y + hi.y) * .5
        zrodla = {}
        for o in meshe():
            if not wz.search(o.name) or nie.search(o.name):
                continue
            l, h = bb([o]); c = (l + h) * .5
            if h.y - l.y > 1.2 or h.z > lo.z + (hi.z - lo.z) * .5:          # one corner's part, low on the car
                continue
            zrodla.setdefault(("F" if c.y < cy else "R") + ("L" if c.x > cx else "R"), []).append(o)
        if set(zrodla) != set(ROGI):
            raise SystemExit("POJAZDY_MIASTA: wheels found " + str(sorted(zrodla)))
    srodki = {}
    for r, cz in zrodla.items():
        lo, hi = bb(cz); srodki[r] = ((lo + hi) * .5, max(hi.y - lo.y, hi.z - lo.z) * .5, hi.x - lo.x)
    dobrane = {r: list(cz) for r, cz in zrodla.items()}
    wlasne = {o for cz in zrodla.values() for o in cz}
    for o in [o for o in meshe() if o not in wlasne]:
        lo, hi = bb([o])
        if not any(lo.z < c.z + R and hi.z > c.z - R and lo.y < c.y + R and hi.y > c.y - R for c, R, _ in srodki.values()):
            continue
        grupy = []
        for idx, c, s in wyspy(o):
            for r, (sc, R, w) in srodki.items():
                d = math.hypot(c[1] - sc.y, c[2] - sc.z)
                # inside the wheel's cylinder, round in the side view (a tyre, a rim, a disc - not an arch liner or a caliper)
                if d < R * .2 and abs(c[0] - sc.x) < max(w, .12) and s[1] < R * 2.1 and s[2] < R * 2.1 and abs(s[1] - s[2]) < .25 * max(s[1], s[2]) and max(s[1], s[2]) > R * .6:
                    grupy.append((r + "_%d" % len(grupy), idx)); break
        if grupy:
            for nazwa, ob in oddziel(o, grupy).items():
                dobrane[nazwa[:2]].append(ob)
    for r in ROGI:
        c = srodki[r][0]
        wezel("Wheel " + r, Matrix.Translation(c), dobrane[r])
    return {r: [tuple(round(v, 4) for v in srodki[r][0]), round(srodki[r][1], 4)] for r in ROGI}, {r: len(dobrane[r]) for r in ROGI}


def kierownica(cfg):
    """the steering wheel: its rim (the piece of its mesh round the given centre, 0.25-0.6 m) and every piece inside the ring
    (spokes, hub, badge) of any mesh; or the source's own named nodes"""
    czesci = []
    if "ster_wezly" in cfg:
        czesci = [o for o in meshe() if any(o.name.startswith(p) for p in cfg["ster_wezly"])]
    else:
        nazwa, c0 = cfg["ster"]
        o = bpy.data.objects.get(nazwa)
        if o is None:
            raise SystemExit("POJAZDY_MIASTA: no mesh " + nazwa)
        kand = [(np.linalg.norm(c - np.array(c0)), idx, c, s) for idx, c, s in wyspy(o) if .25 < s.max() < .6]
        if not kand or min(kand, key=lambda k: k[0])[0] > .12:
            raise SystemExit("POJAZDY_MIASTA: no steering wheel ring in " + nazwa + " near " + str(c0))
        _, idx, c, s = min(kand, key=lambda k: k[0])
        co = np.array([tuple(o.matrix_world @ o.data.vertices[i].co) for i in idx])
        _, _, vt = np.linalg.svd(co - c, full_matrices=False); n = vt[2]
        R = np.percentile(np.linalg.norm((co - c) - np.outer((co - c) @ n, n), axis=1), 90)
        czesci.append(oddziel(o, [("kierownica_wieniec", idx)])["kierownica_wieniec"])
        for m in [m for m in meshe() if m not in czesci]:
            lo, hi = bb([m])
            if (Vector(c) - (lo + hi) * .5).length > 1.5:
                continue
            grupy = [("kierownica_%d" % i, idx2) for i, (idx2, c2, s2) in enumerate(wyspy(m))
                     if np.linalg.norm((c2 - c) - ((c2 - c) @ n) * n) < R * .95 and abs((c2 - c) @ n) < .09 and s2.max() < 2 * R]
            czesci += list(oddziel(m, grupy).values()) if grupy else []
    v = np.array([tuple(x.matrix_world @ w.co) for x in czesci for w in x.data.vertices])
    c = v.mean(0); _, _, vt = np.linalg.svd(v - c, full_matrices=False); n = Vector(vt[2]).normalized()
    if n.y > 0:
        n = -n                                                            # along the column away from the driver: to the nose (-y)
    Y = -n; Z = (Vector((0, 0, 1)) - Vector((0, 0, 1)).dot(Y) * Y).normalized(); X = Y.cross(Z)
    wezel("BX_Kierownica", Matrix.Translation(Vector(c)) @ Matrix((X, Y, Z)).transposed().to_4x4(), czesci)
    return [round(float(x), 4) for x in c], len(czesci)


def przygotuj(key, src, out):
    cfg = POJAZDY[key]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(src))
    for m in bpy.data.materials:                                          # nothing glowing (the owner's rule)
        if m.node_tree and "Principled BSDF" in m.node_tree.nodes and "Emission Strength" in m.node_tree.nodes["Principled BSDF"].inputs:
            m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 0
    for x in meshe():
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    for x in [x for x in bpy.data.objects if x.type in ("EMPTY", "ARMATURE")]:
        bpy.data.objects.remove(x)
    bpy.context.view_layer.update()
    lo, hi = bb(meshe())
    if not (hi.y - lo.y > hi.x - lo.x and abs((hi.y - lo.y) - cfg["dl"]) < .1 and abs(lo.z) < .1):
        raise SystemExit("POJAZDY_MIASTA %s: not front -y / real length / on the ground: %s %s" % (key, lo, hi))
    srodki, czesci_kol = kola()
    ster, czesci_steru = kierownica(cfg)
    korzen = bpy.data.objects.new(cfg["nazwa"] + " | miasto (przód +z)", None); bpy.context.scene.collection.objects.link(korzen)
    for x in [x for x in bpy.data.objects if x.parent is None and x is not korzen]:
        x.parent = korzen
    lo, hi = bb(meshe())
    korzen.location -= Vector(((lo.x + hi.x) * .5, (lo.y + hi.y) * .5, lo.z)); bpy.context.view_layer.update()
    for im in bpy.data.images:                                            # the phone's budget: 2048 at most
        if im.size[0] > 2048:
            im.scale(2048, int(2048 * im.size[1] / im.size[0]))
    trojkaty = sum(len(p.vertices) - 2 for x in meshe() for p in x.data.polygons)
    def eksport(plik):
        bpy.ops.export_scene.gltf(filepath=str(plik), export_format="GLB", export_image_format="JPEG", export_jpeg_quality=88,
                                  export_apply=True, export_yup=True, export_extras=False)
    eksport(out / (key + ".glb"))
    for x in meshe():
        if len(x.data.polygons) > 200:
            md = x.modifiers.new("lod", "DECIMATE"); md.ratio = .3
    eksport(out / (key + "_lod1.glb"))
    lo, hi = bb(meshe())
    return dict(nazwa=cfg["nazwa"], zrodlo=cfg["src"], dlugosc=round(hi.y - lo.y, 3), szerokosc=round(hi.x - lo.x, 3),
                wysokosc=round(hi.z - lo.z, 3), trojkaty=trojkaty, kola=["Wheel " + r for r in ROGI], kolaCzesci=czesci_kol,
                kierownica="BX_Kierownica", kierownicaCzesci=czesci_steru)


def main(argv):
    if len(argv) < 2:
        raise SystemExit(__doc__)
    src, out = Path(argv[0]), Path(argv[1]) / "pojazdy_miasta_01"; out.mkdir(parents=True, exist_ok=True)
    tylko = argv[2:]
    kat_p = out / "katalog.json"
    katalog = json.loads(kat_p.read_text(encoding="utf-8")) if kat_p.exists() else {"cel": "pojazdy_miasta_01", "auta": {}}
    for key, cfg in POJAZDY.items():
        if tylko and key not in tylko:
            continue
        katalog["auta"][key] = przygotuj(key, src / cfg["src"], out)
        print("POJAZDY_MIASTA", key, json.dumps(katalog["auta"][key], ensure_ascii=False), flush=True)
    kat_p.write_text(json.dumps(katalog, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])
