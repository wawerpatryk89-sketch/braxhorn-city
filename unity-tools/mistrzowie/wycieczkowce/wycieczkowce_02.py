"""MIASTO MISTRZÓW - the owner's two cruise ships for the harbour's cruise berths (10.12.2026 03:14: "Sprawdź, czy ten wycieczkowiec
się nadaje. Jeżeli tak, popraw go, zrób go z tekstur zajebistych, prawdziwe baseny, prawdziwe szkło i tamte nasze
wypierdalamy"; 03:15 "Zmień nazwę na P&M Divina"; "Ze zwiedzaniem to ma być ten wycieczkowiec"; 03:20 "dasz mu tam tekstury,
prawdziwe baseny, porobisz mu prawdziwe barierki, jakąś rozrywkę tam porobisz ... Dyskotekę możesz zrobić na nim małą";
03:25 Aurelia_PM.glb "Tamte wycieczkowce obydwa wypierdalać w pizdu. Daj jeszcze nasze. Pięknie zrobić"). His models
(MSC_Divina_PM.glb 174 m, Aurelia_PM.glb 117 m: whole ships with their decks inside - atrium, shops and café, cabins,
restaurant, panorama lounge, galley, casino, theatre, fitness, lido bar, bridge, sun deck with its pool; one material per
part, no UVs) made ready for the phone and the harbour:
  - the long axis along y, the bow to glTF +z, his real size, the middle over the origin, the keel on y = 0, the waterline
    where he drew it (his z 0);
  - Poly Haven on every material that is one (box UVs in real metres): the decks teak_veneer, the dark wood
    smoked_walnut_veneer, the marble marble_01, the carpets poly_wool_herringbone, the fabrics (sofas, chairs, theatre
    seats, the casino's felt) velour_velvet, the linen stretch_poplin, the walls white_stucco_02, the stone floors
    large_floor_tiles_02, the engine room concrete_floor_02, the pools' tiles long_white_tiles - each in his part's colour;
    the paints a clear coat, the metals polished, the glass clear, the pools' water clear aqua;
  - his ship's name lettering out (MSC is not ours: each ship carries P&M DIVINA / P&M AURELIA in the game, on both bows and
    her stern - the profile's places);
  - nothing glowing; LOD1 her outside alone at 35 %, LOD2 at 10 % (her inside only close by: 04:18 the game's weight).
Blender (bpy) only; never starts Unity, a build or a workflow.

    python wycieczkowce_02.py OUT_DIR KEY=GLB [KEY=GLB ...]
    python3 ../salon/przygotuj_auta_salonu.py OUT_PARENT --target wycieczkowce_02 --pack-name braxhorn-sklep-wycieczkowce-02 --pack
"""
import json
import math
import sys
from pathlib import Path

import bpy  # first: the bpy wheel provides bmesh and mathutils only after it
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "motorowki"))
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "jachty"))
import motorowki_02 as M                                                      # noqa: E402
from jachty_02 import czesc                                                   # noqa: E402

# his material (exact name) -> (Poly Haven slug, tile m, roughness, tinted by his colour)
MAPY = {
    "Teak": ("teak_veneer", 1.4, .62, False), "TeakLight": ("teak_veneer", 1.4, .6, False), "TeakDark": ("smoked_walnut_veneer", 1.2, .5, False),
    "Walnut": ("smoked_walnut_veneer", 1.0, .45, False), "Marble": ("marble_01", 1.8, .22, False),
    "Carpet": ("poly_wool_herringbone", .7, .92, True), "BlueCarpet": ("poly_wool_herringbone", .7, .92, True),
    "BlueFabric": ("velour_velvet", .5, .85, True), "BlackFabric": ("velour_velvet", .5, .85, True), "Cream": ("velour_velvet", .5, .85, True),
    "Red": ("velour_velvet", .5, .85, True), "GreenFelt": ("velour_velvet", .4, .9, True),
    "Linen": ("stretch_poplin", .5, .9, True), "Wall": ("white_stucco_02", 1.6, .8, True),
    "Stone": ("large_floor_tiles_02", 2.0, .45, True), "Concrete": ("concrete_floor_02", 2.0, .85, False),
    "PoolTile": ("long_white_tiles", .8, .3, True),
}
LAKIER = ("HullBlue", "Navy", "Ivory", "White", "Orange")
METAL = {"Gold": (.20, .95), "Brass": (.24, .9), "Silver": (.14, .95), "Steel": (.18, .9)}
SZKLO = ("Glass", "GlassClear", "DarkGlass")
NAZWA = ("ship_name",)
CIEMNE = ("hullblue", "navy", "black")                                       # her dark paints: her name in light letters on them
# her inside, left out of the far levels
WNETRZE = ("crew_storage", "engine_room", "atrium", "retail", "cabins__cabins", "corridor", "galley", "panorama_lounge", "restaurant",
           "casino", "fitness", "theater", "bridge_interior", "bar__", "premium_lounge", "plank_seams", "stairs",
           # (the Aurelia's)
           "suite_0", "royal_bath", "royal_bedroom", "royal_living", "spa_technical__spa", "crew_quarters", "grand_lounge", "dining",
           "reception", "signature_club", "cocktail_bar")


def material(m):
    nt = m.node_tree; b = nt.nodes.get("Principled BSDF") if nt else None
    if b is None:
        return None
    kolor = tuple(b.inputs["Base Color"].default_value)
    for x in [x for x in nt.nodes if x.type == "TEX_IMAGE"]:
        nt.nodes.remove(x)
    if "Emission Strength" in b.inputs:
        b.inputs["Emission Strength"].default_value = 0
    n = m.name
    if n == "Water":
        b.inputs["Base Color"].default_value = (.12, .58, .66, 1); b.inputs["Roughness"].default_value = .02
        b.inputs["Metallic"].default_value = 0; b.inputs["Alpha"].default_value = .42; m.blend_method = "BLEND"   # (her tiles show through)
        return None
    if n in SZKLO:
        b.inputs["Roughness"].default_value = .03; b.inputs["Metallic"].default_value = .1
        b.inputs["Alpha"].default_value = max(.22, min(.55, b.inputs["Alpha"].default_value if n != "DarkGlass" else .6)); m.blend_method = "BLEND"
        return None
    if n in METAL:
        b.inputs["Roughness"].default_value, b.inputs["Metallic"].default_value = METAL[n]
        return None
    if n in MAPY:
        slug, tile, rough, tint = MAPY[n]
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = M.obraz(slug, "diff")
        if tint:
            mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1
            nt.links.new(t.outputs["Color"], mix.inputs[6]); mix.inputs[7].default_value = kolor
            nt.links.new(mix.outputs[2], b.inputs["Base Color"])
        else:
            nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
        b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = 0
        if (M.TEX / (slug + "_nor.jpg")).exists():
            tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = M.obraz(slug, "nor")
            nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(tn.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
        return tile
    if n in LAKIER:                                                          # her paint: a clear coat
        b.inputs["Roughness"].default_value = .10; b.inputs["Metallic"].default_value = .15
    return None


def Kopanie():
    """(03:14 "prawdziwe baseny") where his pool is a sheet of water 2 cm over a tiled slab (the Divina's two on her sun deck,
    on a plinth 0.65 m over her deck) a real basin is dug under it: a prism 1 cm inside his water's outline from just under
    his water down to 6 cm over the underside of the deck below it (the ceiling of the deck under) - at most 1.45 m - is cut
    out of every part it crosses (his slab, his plinth, his deck, its seams), and the basin's walls and floor are tiled
    (his PoolTile); his water stays on top. Returns the pools dug."""
    dug = 0
    for x in list(M.meshe()):
        if not x.data.materials or not all(m and m.name == "Water" for m in x.data.materials):
            continue
        me = x.data; mw = x.matrix_world
        rodzic = list(range(len(me.vertices)))
        def f(i):
            while rodzic[i] != i:
                rodzic[i] = rodzic[rodzic[i]]; i = rodzic[i]
            return i
        for pg in me.polygons:
            v = list(pg.vertices)
            for a_ in v[1:]:
                ra, rb = f(v[0]), f(a_)
                if ra != rb:
                    rodzic[ra] = rb
        wyspy = {}
        for i in range(len(me.vertices)):
            wyspy.setdefault(f(i), []).append(mw @ me.vertices[i].co)
        for pts in wyspy.values():
            w = max(p.z for p in pts); cx = sum(p.x for p in pts) / len(pts); cy = sum(p.y for p in pts) / len(pts)
            # how deep is it now: down from just under his water through his own faces
            z, dno, sufit = w - .01, None, None
            for _ in range(8):
                h = M.promien(Vector((cx, cy, z)))
                if not h:
                    break
                if "water" not in h[3] and dno is None:
                    dno = h[0].z
                if h[1].z < -.5 and dno is not None and dno - h[0].z > .05:
                    sufit = h[0].z; break
                z = h[0].z - .01
            if dno is None or w - dno >= .4 or sufit is None:
                continue
            F = max(sufit + .06, w - 1.45)
            # his outline (convex: his pools are rounded rectangles) 1 cm inward
            p2 = sorted(set((round(p.x, 4), round(p.y, 4)) for p in pts))
            def krzyz(o, a_, b_):
                return (a_[0] - o[0]) * (b_[1] - o[1]) - (a_[1] - o[1]) * (b_[0] - o[0])
            dol, gora = [], []
            for q in p2:
                while len(dol) >= 2 and krzyz(dol[-2], dol[-1], q) <= 0:
                    dol.pop()
                dol.append(q)
            for q in reversed(p2):
                while len(gora) >= 2 and krzyz(gora[-2], gora[-1], q) <= 0:
                    gora.pop()
                gora.append(q)
            obrys = dol[:-1] + gora[:-1]                                       # counter-clockwise
            sx, sy = sum(q[0] for q in obrys) / len(obrys), sum(q[1] for q in obrys) / len(obrys)
            def wglab(q, d):
                vx, vy = sx - q[0], sy - q[1]; n = max(1e-6, (vx * vx + vy * vy) ** .5)
                return (q[0] + vx / n * d, q[1] + vy / n * d)
            ciecie = [wglab(q, .01) for q in obrys]
            n = len(ciecie)
            cm = bpy.data.meshes.new("kopanie")
            cm.from_pydata([(q[0], q[1], F - .03) for q in ciecie] + [(q[0], q[1], w - .012) for q in ciecie], [],   # (3 cm under its floor: no face shared)
                           [list(range(n))[::-1], list(range(n, 2 * n))] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)])
            cm.update()
            noz = bpy.data.objects.new("kopanie", cm); bpy.context.scene.collection.objects.link(noz)
            lo_, hi_ = M.bb([noz])
            for o in list(M.meshe()):
                if o is noz or o is x:
                    continue
                l, h = M.bb([o])
                if l.x > hi_.x or h.x < lo_.x or l.y > hi_.y or h.y < lo_.y or l.z > hi_.z or h.z < lo_.z:
                    continue
                md = o.modifiers.new("kopanie", "BOOLEAN"); md.operation = "DIFFERENCE"; md.solver = "EXACT"; md.object = noz
                bpy.context.view_layer.objects.active = o
                bpy.ops.object.modifier_apply(modifier=md.name)
            bpy.data.objects.remove(noz)
            # the basin: tiled walls (facing in) from its floor to just under his water, its floor
            sciany = [wglab(q, .025) for q in obrys]                         # (1.5 cm inside the cut: the tiles hide its faces)
            bm_ = bpy.data.meshes.new("basen")
            bm_.from_pydata([(q[0], q[1], F) for q in sciany] + [(q[0], q[1], w - .015) for q in sciany], [],
                            [list(range(n))] + [[i, n + i, n + (i + 1) % n, (i + 1) % n] for i in range(n)])
            bm_.update()
            tile = next(m for m in bpy.data.materials if m.name == "PoolTile")
            bm_.materials.append(tile)
            ob = bpy.data.objects.new(x.name.split("__")[0] + "__Pool_Basin_" + str(dug + 1) + "__PoolTile", bm_)
            bpy.context.scene.collection.objects.link(ob)
            M.uv_pudelko(ob, MAPY["PoolTile"][1])
            dug += 1
            print("WYCIECZKOWIEC_02 basen wykopany", ob.name, "woda", round(w, 2), "dno", round(F, 2), "glebokosc", round(w - F, 2), flush=True)
    return dug


def Baseny():
    """her pools (03:14 "prawdziwe baseny"): each island of his Water faces - its middle at the surface, its half sizes along
    her beam and her length, its surface and its floor (a ray down from just under the surface to his tiles) - for a swim
    zone in the game"""
    wynik = []
    for x in M.meshe():
        if not x.data.materials or not any(m and m.name == "Water" for m in x.data.materials):
            continue
        me = x.data; mw = x.matrix_world
        rodzic = list(range(len(me.vertices)))
        def f(i):
            while rodzic[i] != i:
                rodzic[i] = rodzic[rodzic[i]]; i = rodzic[i]
            return i
        for pg in me.polygons:
            if me.materials[pg.material_index].name != "Water":
                continue
            v = list(pg.vertices)
            for a_ in v[1:]:
                ra, rb = f(v[0]), f(a_)
                if ra != rb:
                    rodzic[ra] = rb
        wyspy = {}
        for pg in me.polygons:
            if me.materials[pg.material_index].name == "Water":
                for i in pg.vertices:
                    wyspy.setdefault(f(i), set()).add(i)
        for vs in wyspy.values():
            pts = [mw @ me.vertices[i].co for i in vs]
            x0, x1 = min(p.x for p in pts), max(p.x for p in pts); y0, y1 = min(p.y for p in pts), max(p.y for p in pts)
            w = max(p.z for p in pts)
            if (x1 - x0) * (y1 - y0) < 2.0:
                continue
            c = Vector(((x0 + x1) * .5, (y0 + y1) * .5, w))
            dno, z = w - 1.2, w - .01
            for _ in range(4):                                                 # under his water's own faces to his tiles
                h = M.promien(Vector((c.x, c.y, z)))
                if not h:
                    break
                if "water" not in h[3]:
                    dno = h[0].z; break
                z = h[0].z - .01
            if w - dno < .3:
                continue
            wynik.append((c, (x1 - x0) * .5, (y1 - y0) * .5, w, dno))
    return wynik


def Dyskoteka(wejscie):
    """(03:20 "Dyskotekę możesz zrobić na nim małą") an open square of her highest open teak deck, nothing on it or over it:
    a height map by rays from above every 0.5 m over each teak deck (highest first), a cell free where the ray lands on
    the deck's planks at the deck's height; the largest free square (8, 7 or 6 m) nearest her middle line"""
    poklady = sorted([x for x in M.meshe() if ("floor" in x.name.lower() or "pool_deck" in x.name.lower())
                      and any(m and m.name.startswith("Teak") for m in x.data.materials)], key=lambda x: -M.bb([x])[1].z)
    lo, hi = M.bb(M.meshe())
    for x in poklady:
        l, h = M.bb([x]); krok = .5
        nx, ny = int((h.x - l.x) / krok) + 1, int((h.y - l.y) / krok) + 1
        wys = np.full((nx, ny), np.nan)
        for i in range(nx):
            for j in range(ny):
                r = M.promien(Vector((l.x + i * krok, l.y + j * krok, hi.z + 5)))
                if r and r[1].z > .95 and (r[2] is x or "plank_seams" in r[2].name.lower() or r[3].startswith("teak")):
                    wys[i, j] = r[0].z
        if np.all(np.isnan(wys)):
            continue
        z0 = np.nanmedian(wys)
        wolne = (np.abs(np.nan_to_num(wys, nan=-99) - z0) < .06).astype(np.int32)
        ii = np.pad(wolne, ((1, 0), (1, 0))).cumsum(0).cumsum(1)
        for bok in (8.0, 7.0, 6.0):
            n = int(bok / krok) + 1
            if n > nx or n > ny:
                continue
            suma = ii[n:, n:] - ii[:-n, n:] - ii[n:, :-n] + ii[:-n, :-n]
            ok = np.argwhere(suma == n * n)
            if len(ok):
                srodki = [(l.x + (i + (n - 1) * .5) * krok, l.y + (j + (n - 1) * .5) * krok) for i, j in ok]
                cx, cy = min(srodki, key=lambda c: abs(c[0]) * 2 + (abs(c[1] - wejscie.y) * .05 if wejscie is not None else 0))
                print("WYCIECZKOWIEC_02 dyskoteka", x.name, "bok", bok, "srodek", round(cx, 2), round(cy, 2), round(z0, 2), flush=True)
                return Vector((cx, cy, z0)), bok
    return None


def przygotuj(key, glb, out, nazwa):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(glb))
    for x in M.meshe():
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    for x in [x for x in bpy.data.objects if x.type == "EMPTY"]:
        bpy.data.objects.remove(x)
    bpy.context.view_layer.update()
    usuniete = []
    for x in list(M.meshe()):
        n = czesc(x) if "__" in x.name else x.name.lower()
        if any(k in x.name.lower() for k in NAZWA) or x.name == "Cube":          # his lettering (not ours), a stray cube
            usuniete.append(x.name); bpy.data.objects.remove(x)
    lo, hi = M.bb(M.meshe())
    woda_z = 0.0 if lo.z < 0 < hi.z else lo.z + (hi.z - lo.z) * .1            # his waterline: his z 0
    korzen = bpy.data.objects.new(key, None); bpy.context.scene.collection.objects.link(korzen)
    for x in M.meshe():
        x.parent = korzen
    if hi.x - lo.x > hi.y - lo.y:                                            # the long axis to y
        korzen.rotation_euler = (0, 0, math.pi / 2)
    bpy.context.view_layer.update()
    lo, hi = M.bb(M.meshe()); L = hi.y - lo.y
    def szer(znak):
        pts = [x.matrix_world @ v.co for x in M.meshe() if "hull" in x.name.lower() for v in x.data.vertices]
        sel = [p.x for p in pts if znak * (p.y - (lo.y + hi.y) * .5) > L * .42 and p.z > woda_z + 3]
        return (max(sel) - min(sel)) if sel else 99
    dziob = 1 if szer(1) < szer(-1) else -1                                   # the narrower end
    korzen.rotation_euler.z += math.pi if dziob > 0 else 0                    # the bow to Blender -y (glTF +z)
    bpy.context.view_layer.update()
    lo, hi = M.bb(M.meshe())
    korzen.location = Vector((-(lo.x + hi.x) * .5, -(lo.y + hi.y) * .5, -lo.z))
    woda = woda_z - lo.z
    bpy.context.view_layer.update()
    for x in M.meshe():
        mw = x.matrix_world.copy(); x.parent = None; x.matrix_world = mw
    bpy.data.objects.remove(korzen)
    bpy.ops.object.select_all(action="DESELECT")
    for x in M.meshe():
        x.select_set(True); bpy.context.view_layer.objects.active = x
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    lo, hi = M.bb(M.meshe()); L = hi.y - lo.y
    kafle = {m.name: material(m) for m in bpy.data.materials}
    for x in M.meshe():
        t = [kafle.get(m.name) for m in x.data.materials if m]
        t = [v for v in t if v]
        if t:
            M.uv_pudelko(x, min(t))
    wykopane = Kopanie()
    kadlub = [x for x in M.meshe() if x.name.lower().startswith("00_hull__") and any(k in x.name.lower() for k in ("structure", "sculpted_hull"))]
    burta = max((x.matrix_world @ v.co).z for x in kadlub for v in x.data.vertices) if kadlub else hi.z * .35
    # her name's places: both bows (the hull's flat side 12 % of her length from the stem, 60 % up from the water to the
    # hull's top) and her stern
    znaki = []
    def trafienie(p, kier):
        h = M.promien(p, kier)
        return h if h and h[2] in kadlub else None
    for strona, s_ in ((1, "lewa"), (-1, "prawa")):
        for fy in (.12, .15, .10, .18):
            y = lo.y + L * fy
            for fz in (.62, .55, .70, .48):
                z = woda + (burta - woda) * fz
                h = trafienie(Vector((strona * 40, y, z)), Vector((-strona, 0, 0)))
                if h and strona * h[1].x > .85:
                    znaki.append(dict(nazwa="nazwa_" + s_, p=h[0], n=h[1], cap=min(2.2, (burta - woda) * .16), ciemne=h[3] in CIEMNE)); break
            else:
                continue
            break
    for fz in (.55, .62, .45, .70):
        z = woda + (burta - woda) * fz
        h = trafienie(Vector((0, hi.y + 5, z)), Vector((0, -1, 0)))
        if h and h[1].y > .6:
            znaki.append(dict(nazwa="nazwa_rufa", p=h[0], n=h[1], cap=min(1.6, (burta - woda) * .12), ciemne=h[3] in CIEMNE)); break
    # the ensign's staff: on her stern's top deck, on the middle line
    rufa = None
    for i in range(120):
        h = M.promien(Vector((0, hi.y - .1 - .1 * i, hi.z + 5)), Vector((0, 0, -1)))
        if h and h[1].z > .6 and h[0].z > woda + 2:
            rufa = h[0]; break
    # where one comes aboard (03:15 "Ze zwiedzaniem"): her highest open teak deck (the sun deck by the pool), a point on its
    # planks found by rays from above along her middle line, and the deck's height
    wejscie = None
    poklady = sorted([x for x in M.meshe() if "floor" in x.name.lower() and any(m and m.name.startswith("Teak") for m in x.data.materials)],
                     key=lambda x: -M.bb([x])[1].z)
    for x in poklady:
        l, h = M.bb([x])
        for f in (.5, .4, .6, .3, .7, .2, .8):
            r = M.promien(Vector(((l.x + h.x) * .5, l.y + (h.y - l.y) * f, hi.z + 5)))
            if r and r[2] is x and r[1].z > .8:
                wejscie = r[0]; break
        if wejscie is not None:
            break
    # her hull's half-beam at the quay (from the water to 4 m over it): she lies 1 m off the quay's fenders by it
    szer_woda = max((abs((x.matrix_world @ v.co).x) for x in kadlub for v in x.data.vertices
                     if woda <= (x.matrix_world @ v.co).z <= woda + 4), default=(hi.x - lo.x) * .5)
    baseny = Baseny()
    dysk = Dyskoteka(wejscie)
    for m in bpy.data.materials:
        b = m.node_tree.nodes.get("Principled BSDF") if m.node_tree else None
        if b and "Emission Strength" in b.inputs:
            b.inputs["Emission Strength"].default_value = 0
    bpy.ops.export_scene.gltf(filepath=str(out / (key + ".glb")), export_format="GLB", export_image_format="JPEG",
                              export_jpeg_quality=88, export_apply=True, export_yup=True)
    g = lambda v: [round(v.x, 3), round(v.z, 3), round(-v.y, 3)] if v is not None else None
    prof = dict(nazwa=nazwa, dlugosc=round(hi.y - lo.y, 3), szerokosc=round(hi.x - lo.x, 3), wysokosc=round(hi.z - lo.z, 3),
                trojkaty=sum(len(p.vertices) - 2 for x in M.meshe() for p in x.data.polygons), woda=round(woda, 3), burta=round(burta, 3),
                rufa=g(rufa), wejscie=g(wejscie), usuniete=usuniete, szer_woda=round(szer_woda, 3), wykopane=wykopane,
                baseny=[dict(c=g(c), rx=round(rx, 3), rz=round(rz, 3), woda=round(w, 3), dno=round(d, 3)) for c, rx, rz, w, d in baseny],
                dyskoteka=(dict(c=g(dysk[0]), bok=round(dysk[1], 2)) if dysk else None),
                znaki=[dict(nazwa=z["nazwa"], p=g(z["p"]), n=g(z["n"]), cap=round(z["cap"], 3), ciemne=z["ciemne"]) for z in znaki])
    # her inside, and her inside floors (carpet, stone, marble - her open decks are teak and stay)
    for x in [x for x in M.meshe() if any(k in x.name.lower() for k in WNETRZE)
              or ("floor" in x.name.lower() and not any(m and m.name.startswith("Teak") for m in x.data.materials))]:
        bpy.data.objects.remove(x)
    for x in M.meshe():
        if len(x.data.polygons) > 40:
            d = x.modifiers.new("lod", "DECIMATE"); d.ratio = .35
    bpy.ops.export_scene.gltf(filepath=str(out / (key + "_lod1.glb")), export_format="GLB", export_image_format="JPEG",
                              export_jpeg_quality=88, export_apply=True, export_yup=True)
    dg = bpy.context.evaluated_depsgraph_get()
    prof["trojkaty_lod1"] = sum(len(p.vertices) - 2 for x in M.meshe() for p in x.evaluated_get(dg).data.polygons)
    for x in M.meshe():
        for d in x.modifiers:
            if d.type == "DECIMATE":
                d.ratio = .10
    bpy.ops.export_scene.gltf(filepath=str(out / (key + "_lod2.glb")), export_format="GLB", export_image_format="JPEG",
                              export_jpeg_quality=88, export_apply=True, export_yup=True)
    dg = bpy.context.evaluated_depsgraph_get()
    prof["trojkaty_lod2"] = sum(len(p.vertices) - 2 for x in M.meshe() for p in x.evaluated_get(dg).data.polygons)
    (out / (key + ".json")).write_text(json.dumps(prof, ensure_ascii=False, indent=1), encoding="utf-8")
    kat = out / "katalog.json"
    k = json.loads(kat.read_text(encoding="utf-8")) if kat.exists() else {"auta": {}}
    k["auta"][key] = dict(prof)
    kat.write_text(json.dumps(k, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("WYCIECZKOWIEC_02", key, json.dumps(prof, ensure_ascii=False), flush=True)
    return prof


NAZWY = {"divina": "P&M DIVINA", "aurelia": "P&M AURELIA"}


def main(argv):
    if len(argv) < 2:
        raise SystemExit(__doc__)
    out = Path(argv[0]); out.mkdir(parents=True, exist_ok=True)
    for a in argv[1:]:
        key, glb = a.split("=", 1)
        przygotuj(key, Path(glb), out, NAZWY.get(key, key.upper()))


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:])
