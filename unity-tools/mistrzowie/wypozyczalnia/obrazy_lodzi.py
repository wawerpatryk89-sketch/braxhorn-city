"""MIASTO MISTRZÓW - the rental office's pictures of our boats (owner 9.12.2026 18:13: "No jeszcze mógłbyś zrobić obrazki, nie?
Gdzieś tam na ścianach, jakie mamy łodzie i motorówki. Jachty."; 18:14 "skutery wodne, motorówki i jachty. Tak, ja będę później
więcej tych motorówek robił więcej"). Photographs of the very models that lie in the marina (Assets/Source/HarborBeach/Models,
CC BY 4.0 - CREDITS.md there): the jet ski (jetski_01, Jungle Jim), the motorboat (bateau_riva_boat, Configcars / maxipub), the
yacht (yacht, Sergei), each on the open sea in the afternoon sun, sitting in the water as in the marina (BraxChampionsHarbour:
.20 / .17 / .12 of the hull's height under the waterline), three quarters from the bow. 1536 x 1024 JPEG into
Assets/Source/Mistrzowie/Wypozyczalnia/obrazy/ (BraxChampionsWypozyczalnia frames them on the office's wall). A new boat
of his joins as one more line of LODZIE. Blender (bpy) only; never starts Unity, a build or a workflow.

    python obrazy_lodzi.py   (with the bpy module: /tmp/bpyenv/.venv/bin/python)
"""
import math
import os
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
MODELE = ROOT / "unity-city/Assets/Source/HarborBeach/Models"
OUT = ROOT / "unity-city/Assets/Source/Mistrzowie/Wypozyczalnia/obrazy"
# (picture, model, real length m, share of its height under water, camera: angle from the bow (deg), distance in lengths,
#  height over the water m, lens mm)
LODZIE = (
    ("skuter_wodny", "jetski_01.glb", 3.3, .20, 40, 1.95, 1.5, 50),
    ("motorowka", "bateau_riva_boat.glb", 8.5, .17, 36, 1.12, 2.8, 45),
    ("jacht", "yacht.glb", 24.0, .12, 34, 1.08, 6.0, 42),
    # 18:38 (the motorboats repainted, "porobić zdjęcia ... Każdego"): the Riva's two other colours as the marina has them
    # (BraxChampionsHarbour.RivaWariant: its wood's colour multiplied, its boot top's colour)
    ("motorowka_heban", "bateau_riva_boat.glb", 8.5, .17, 36, 1.12, 2.8, 45),
    # (10.12 02:54 "Tamtych pousuwaj": the light classic is no longer at a berth - its photograph is not taken again)
)
RIVA_DREWNO = {"Cube_2_1__0", "Mat_0", "Mat.4_0", "Mat_2", "Mat.1_1", "Mat_3", "Mat_4", "arriere"}
# 21:17 (owner: "Te mógłbyś też przemalować na trochę inne kolory ... potuningować lekko"): as BraxChampionsHarbour.RivaKolory -
# the wood multiplied, the boot top and piping ("rouge"), the upholstery (blanc, Mat.1_0: target / the map's mean)
RIVA_KOLORY = {"mahon": ((1, 1, 1), (.30, .03, .05), (.90, .84, .72)),
               "heban": ((.36, .30, .27), (.86, .86, .84), (.55, .07, .06)),
               "jasna": ((1.5, 1.42, 1.3), (.04, .07, .18), (.88, .88, .86))}
RIVA_TAPICERKA = {"blanc": (.549, .671, .694), "Mat.1_0": (.435, .533, .553)}


def riva(wariant):
    """the Riva in a colour of the marina's: its wood multiplied, its boot top ("rouge") recoloured, its upholstery"""
    import re
    drewno, pas, tap = RIVA_KOLORY[wariant]
    for mt in bpy.data.materials:
        if not mt.node_tree:
            continue
        baza = re.sub(r"\.\d{3}$", "", mt.name); b = mt.node_tree.nodes.get("Principled BSDF")
        if not b or (baza not in RIVA_DREWNO and baza != "rouge" and baza not in RIVA_TAPICERKA):
            continue
        if baza in RIVA_DREWNO and wariant == "mahon":
            continue
        if baza in RIVA_TAPICERKA:
            c = tuple(t / m for t, m in zip(tap, RIVA_TAPICERKA[baza]))
        else:
            c = drewno if baza in RIVA_DREWNO else pas
        inp = b.inputs["Base Color"]
        if inp.is_linked:
            src = inp.links[0].from_socket; mx = mt.node_tree.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"
            mx.inputs[0].default_value = 1; mt.node_tree.links.new(src, mx.inputs[6]); mx.inputs[7].default_value = (*c, 1)
            mt.node_tree.links.new(mx.outputs[2], inp)
        else:
            inp.default_value = (*c, 1)
# 19:47 (owner: "Tak, zrób Braxhorn ... nie żadnej ten. Znaczy Riva ... każda flaga ma powiewać"): the Riva as the marina has it
# (BraxChampionsHarbour.RivaBraxhorn) - its foreign scripts off (the GLB's nodes), BRAXHORN in polished steel letters on the
# transom and on both sides (Montserrat SemiBold, the city's letter kit's font), on the hull's own faces: their normals measured
# 9.12 by rays on the hull behind each mark (Blender axes: the transom raked 37 degrees, the sides flared and turning in toward
# the stern); and its stern flag the BRAXHORN ensign (Assets/Source/Mistrzowie/Flagi/braxhorn_bandera.png) on the same staff,
# caught in the wave of BraxChampionsFlagi (the arena banners' shader formula, frozen at one instant)
RIVA_ZNAKI = {"configcars", "Extrude", "Extrude_1", "Extrude_2", "Extrude_3", "Extrude_4"}
RIVA_NORMALNE = {"configcars": (0, .80, .60), "burta": (.918, .227, .326)}
# (node, cap height m, max width m, depth m)
RIVA_NAPISY = (("configcars", .11, .72, .014), ("Extrude_1", .06, .46, .01), ("Extrude_2", .06, .46, .01))
FONT = ROOT / "unity-tools/mistrzowie/fonts/Montserrat-SemiBold-latin.ttf"
FLAGA = ROOT / "unity-city/Assets/Source/Mistrzowie/Flagi/braxhorn_bandera.png"


def granice(obs):
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
    return (Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts))),
            Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts))))


def napis(s, tekst, c, n, cap, maks, gl, mat, nazwa):
    """3D letters as the game's (BraxChampionsHarbour.FaceText: Montserrat SemiBold, tracked, centred on c, standing proud of the
    face whose normal is n, upright)"""
    from mathutils import Matrix
    cu = bpy.data.curves.new(nazwa, 'FONT'); cu.body = tekst; cu.font = bpy.data.fonts.load(str(FONT), check_existing=True)
    cu.size = cap / .70; cu.space_character = 1.12; cu.align_x = 'CENTER'; cu.align_y = 'BOTTOM_BASELINE'
    cu.extrude = gl * .5; cu.bevel_depth = .0008; cu.bevel_resolution = 2
    ob = bpy.data.objects.new(nazwa, cu); s.collection.objects.link(ob); ob.data.materials.append(mat)
    bpy.context.view_layer.update()
    w = max(v[0] for v in ob.bound_box) - min(v[0] for v in ob.bound_box)
    if w > maks:
        cu.size *= maks / w; cap *= maks / w
    n = Vector(n).normalized(); up = Vector((0, 0, 1)); Y = (up - up.dot(n) * n).normalized(); X = Y.cross(n)
    ob.matrix_world = Matrix.Translation(Vector(c) + n * (.01 + gl * .5) - Y * cap * .5) @ Matrix((X, Y, n)).transposed().to_4x4()
    return ob


def farba(nazwa, kolor, rough, metal):
    m = bpy.data.materials.new(nazwa); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*kolor, 1); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    return m


def numer_lodzi(model, wariant):
    """the berth's number of a boat (21:17 'numerek swój'): its place in BraxChampionsHarbour.Motorowki, L01 -> 01"""
    import re
    h = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsHarbour.cs").read_text(encoding="utf-8")
    blok = h[h.index("Motorowki=\n"):h.index("};", h.index("Motorowki=\n"))]
    pary = re.findall(r'\("(\w+)","(\w+)"\)', blok)
    return "%02d" % (pary.index((model, wariant)) + 1)


# 21:17 the Riva's number by the bow (as BraxChampionsHarbour.RivaNumery: Blender's axes, model units, measured by rays)
RIVA_NUMER, RIVA_NUMER_N, RIVA_NUMER_CAP = (1.276, -2.27, -.116), (.86, -.09, -.50), .30


def riva_numer(s, nr):
    korzen = bpy.data.objects["lodz"]
    stal = farba("stal_numer", (.93, .93, .95), .14, 1)
    for strona in (1, -1):
        p = korzen.matrix_world @ Vector((strona * RIVA_NUMER[0], RIVA_NUMER[1], RIVA_NUMER[2]))
        napis(s, nr, p, (strona * RIVA_NUMER_N[0], RIVA_NUMER_N[1], RIVA_NUMER_N[2]), RIVA_NUMER_CAP, .62, .02, stal, "numer_%s_%d" % (nr, strona))


def riva_braxhorn(s):
    """BRAXHORN on the Riva: its marks and its flag replaced as BraxChampionsHarbour.RivaBraxhorn does in the marina"""
    meshe = {}
    for o in bpy.data.objects:
        if o.type == 'MESH' and o.parent:
            meshe.setdefault(o.parent.name, []).append(o)
    for k in RIVA_ZNAKI | {"flag"}:
        for o in meshe.get(k, []):
            o.hide_render = True
    stal = bpy.data.materials.new("stal_polerowana"); stal.use_nodes = True; b = stal.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (.93, .93, .95, 1); b.inputs["Metallic"].default_value = 1; b.inputs["Roughness"].default_value = .14
    font = bpy.data.fonts.load(str(FONT))
    for wezel, cap, maks, gl in RIVA_NAPISY:
        if wezel not in meshe:
            raise SystemExit("RIVA: no node " + wezel)
        lo, hi = granice(meshe[wezel]); c = (lo + hi) * .5
        n = Vector(RIVA_NORMALNE["configcars"]) if wezel == "configcars" else Vector(RIVA_NORMALNE["burta"])
        if wezel != "configcars":
            n.x *= 1 if c.x > 0 else -1
        n.normalize()
        cu = bpy.data.curves.new("BRAXHORN_" + wezel, 'FONT'); cu.body = "BRAXHORN"; cu.font = font
        cu.size = cap / .70; cu.space_character = 1.12; cu.align_x = 'CENTER'; cu.align_y = 'BOTTOM_BASELINE'
        cu.extrude = gl * .5; cu.bevel_depth = .0008; cu.bevel_resolution = 2
        ob = bpy.data.objects.new("BRAXHORN_" + wezel, cu); s.collection.objects.link(ob); ob.data.materials.append(stal)
        bpy.context.view_layer.update()
        w = max(v[0] for v in ob.bound_box) - min(v[0] for v in ob.bound_box)
        if w > maks:
            cu.size *= maks / w; cap *= maks / w
        up = Vector((0, 0, 1)); Y = (up - up.dot(n) * n).normalized(); X = Y.cross(n)
        from mathutils import Matrix
        R = Matrix((X, Y, n)).transposed()
        ob.matrix_world = Matrix.Translation(c + n * (.004 + gl * .5) - Y * cap * .5) @ R.to_4x4()
    # the flag
    if "flag" not in meshe or "Cube_2_4_2" not in meshe:
        raise SystemExit("RIVA: no flag / staff")
    flo, fhi = granice(meshe["flag"]); slo, shi = granice(meshe["Cube_2_4_2"])
    lot = ((flo + fhi) - (slo + shi)) * .5; lot.z = 0; lot.normalize()
    szer = abs((fhi - flo).dot(Vector((abs(lot.x), abs(lot.y), 0)))); wys = szer * 2 / 3
    gora = Vector(((slo.x + shi.x) * .5, (slo.y + shi.y) * .5, shi.z - .008))
    bok = lot.cross(Vector((0, 0, 1)))
    nx, ny, amp, dlf = 14, 8, .10, 1.15
    verts, uvs, faces = [], [], []
    for j in range(ny + 1):
        for i in range(nx + 1):
            u, tt = i / nx, j / ny; t = .55 + .45 * tt; wv = u * math.sqrt(t)
            ph = 1.3 - (u * .8 + t * .6) * dlf * 2 * math.pi
            d = (math.sin(ph) + .35 * math.sin(ph * 2.3 + 1.7)) * amp * wv * szer
            verts.append(gora + lot * (u * szer) - Vector((0, 0, tt * wys)) + bok * d); uvs.append((u, 1 - tt))
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i; faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    me = bpy.data.meshes.new("bandera_braxhorn"); me.from_pydata([tuple(v) for v in verts], [], faces)
    uvl = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            uvl.data[li].uv = uvs[me.loops[li].vertex_index]
    for poly in me.polygons:
        poly.use_smooth = True
    fl = bpy.data.objects.new("bandera_braxhorn", me); s.collection.objects.link(fl)
    m = bpy.data.materials.new("bandera"); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]
    tx = t.nodes.new("ShaderNodeTexImage"); tx.image = bpy.data.images.load(str(FLAGA)); tx.extension = 'CLIP'
    t.links.new(tx.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .72
    if "Sheen Weight" in b.inputs:
        b.inputs["Sheen Weight"].default_value = .3
    me.materials.append(m)
    print("RIVA_BRAXHORN napisy=3 flaga %.2f x %.2f m" % (szer, wys), flush=True)


# 23:12-23:16 (owner: his two new models, "Tekstury dodaj ... Śmigło, żeby się ruszało"): the racer and the Apex X12 as the marina
# has them - the pack's own GLB (motorowki/motorowki_02.py: OUT_DIR/<model>.glb and its profile <model>.json), in the berth's
# colour (BraxChampionsHarbour.Kolory02, read from the C#: the same numbers, sRGB -> linear), BRAXHORN and the number on both
# sides, the waving BRAXHORN flag on its stern staff (PlaceMotorowka02's sizes), its hull's bottom 0.50 m under the water. His
# boats' photographs only into the encrypted pack (--motorowki02=DIR --zdjecia=OUT_DIR).
NOWE = (("racer_czerwony", "racer", "czerwony"), ("racer_czarny", "racer", "czarny"),
        ("apex_kobalt", "apex", "kobalt"), ("apex_pomarancz", "apex", "pomarancz"),
        # 10.12 his two Sketchfab runabouts (agt14032013, CC BY 4.0); 02:54 the third runabout out ("Tamtych pousuwaj"), his
        # Vortex R12 in, in cobalt and graphite (the berths mixed: BraxChampionsHarbour.Motorowki gives each its number)
        ("speedster_mahon", "speedster", "mahon"), ("gt_heban", "gt", "heban"),
        ("vortex_kobalt", "vortex", "kobalt"), ("vortex_grafit", "vortex", "grafit"))


def kolory02():
    import re
    h = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsHarbour.cs").read_text(encoding="utf-8")
    blok = h[h.index("Kolory02=new"):h.index("};", h.index("Kolory02=new"))]
    out = {}
    for klucz, wnetrze in re.findall(r'\{"(\w+)",new Dictionary<string,Color>\{(.*?)\}\}', blok):
        lin = lambda c: c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
        out[klucz] = {m: tuple(lin(float(v)) for v in (r, g, b))
                      for m, r, g, b in re.findall(r'\{"([^"]+)",new Color\(([\d.]+)f,([\d.]+)f,([\d.]+)f\)\}', wnetrze)}
    return out


def flaga(s, gora, lot, szer, wys, amp=.10):
    bok = lot.cross(Vector((0, 0, 1)))
    nx, ny, dlf = 14, 8, 1.15
    verts, uvs, faces = [], [], []
    for j in range(ny + 1):
        for i in range(nx + 1):
            u, tt = i / nx, j / ny; t = .55 + .45 * tt; wv = u * math.sqrt(t)
            ph = 1.3 - (u * .8 + t * .6) * dlf * 2 * math.pi
            d = (math.sin(ph) + .35 * math.sin(ph * 2.3 + 1.7)) * amp * wv * szer
            verts.append(gora + lot * (u * szer) - Vector((0, 0, tt * wys)) + bok * d); uvs.append((u, 1 - tt))
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i; faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    me = bpy.data.meshes.new("bandera_braxhorn"); me.from_pydata([tuple(v) for v in verts], [], faces)
    uvl = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        poly.use_smooth = True
        for li in poly.loop_indices:
            uvl.data[li].uv = uvs[me.loops[li].vertex_index]
    fl = bpy.data.objects.new("bandera_braxhorn", me); s.collection.objects.link(fl)
    m = bpy.data.materials.new("bandera"); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]
    tx = t.nodes.new("ShaderNodeTexImage"); tx.image = bpy.data.images.load(str(FLAGA), check_existing=True); tx.extension = 'CLIP'
    t.links.new(tx.outputs["Color"], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = .72
    me.materials.append(m)


def nowa_lodz(s, katalog, model, wariant):
    """his new boat at the marina's waterline, in its colour, with its marks and flag; returns (bow sign, height, length)"""
    import json
    przed = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(Path(katalog) / (model + ".glb")))
    nowe = [o for o in bpy.data.objects if o not in przed]
    prof = json.loads((Path(katalog) / (model + ".json")).read_text(encoding="utf-8"))
    korzen = bpy.data.objects.new('lodz', None); s.collection.objects.link(korzen)
    for o in nowe:
        if o.parent is None:
            o.parent = korzen
    korzen.location.z = -(prof["dno"] + (prof.get("zanurzenie") or .50))            # its draft (a third of its hull's depth)
    bpy.context.view_layer.update()
    for mt in bpy.data.materials:                                 # the berth's colour (his material by its name)
        kol = kolory02().get(model + "_" + wariant, {}).get(mt.name.split(".")[0]) if mt.node_tree else None
        b = mt.node_tree.nodes.get("Principled BSDF") if kol else None
        if b:
            inp = b.inputs["Base Color"]
            mix = inp.links[0].from_node if inp.links else None
            if mix is not None and mix.type in ("MIX", "MIX_RGB") and getattr(mix, "blend_type", "") == "MULTIPLY":
                for i in mix.inputs:                                      # a map times its colour: the colour changes, the grain stays
                    if i.type == "RGBA" and not i.is_linked:
                        i.default_value = (*kol, 1)
            else:
                for l in list(inp.links):
                    mt.node_tree.links.remove(l)
                inp.default_value = (*kol, 1)
    B = lambda g: korzen.matrix_world @ Vector((g[0], -g[2], g[1]))             # glTF -> Blender (the boat's place)
    Bn = lambda g: Vector((g[0], -g[2], g[1])).normalized()
    stal = farba("stal_znaki", (.93, .93, .95), .14, 1)
    h = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsHarbour.cs").read_text(encoding="utf-8")
    ciemne = h[h.index("ZnakiCiemne02="):h.index("};", h.index("ZnakiCiemne02="))]
    znaki = farba("grafit_znaki", (.035, .037, .042), .35, .2) if '"%s_%s"' % (model, wariant) in ciemne else stal
    nr = numer_lodzi(model, wariant)
    for z in prof.get("znaki", []):
        tekst = "BRAXHORN" if z["nazwa"].startswith("napis") else nr
        cap = z.get("cap") or min(.20 if tekst == "BRAXHORN" else .30, z["h"] * .42)
        napis(s, tekst, B(z["p"]), Bn(z["n"]), cap, prof["dlugosc"] * .24 if tekst == "BRAXHORN" else .62, .014, znaki, "znak_" + z["nazwa"])
    if prof.get("rufa"):
        stopa = B(prof["rufa"]); szczyt = stopa + Vector((0, 0, .95))
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=.014, depth=.95, location=(stopa + szczyt) * .5)
        bpy.context.object.data.materials.append(stal)
        flaga(s, szczyt - Vector((0, 0, .01)), Vector((0, 1, 0)), .45, .30)          # flying aft (the bow is Blender -y)
    print("NOWA_LODZ", model, wariant, nr, "znaki=%d" % len(prof.get("znaki", [])), flush=True)
    return -1, prof["wysokosc"], prof["dlugosc"]


# 10.12 (owner 03:31 "jak zrobisz te jachty, motorówki wszystkie i wycieczkowce, tak? To masz porobić ich zdjęcia i jeszcze raz
# zrobić tam, gdzie jest wypożyczalnia motorówek i jachtów. I jeszcze masz zrobić przy wycieczki statkiem wycieczkowym oferty"):
# his new yachts, jet skis and cruise ships as their packs have them (jachty/jachty_02.py, skutery/skutery_02.py,
# wycieczkowce/wycieczkowce_02.py: OUT_DIR/<key>.glb and its profile), sitting on their measured waterline, three quarters
# from the bow; their photographs only into their encrypted packs (--modele02=DIR --rodzaj=jacht|skuter|statek --zdjecia=OUT)
# (rodzaj: camera angle from the bow, distance in lengths, height over the water in lengths, lens)
KADRY02 = {"jacht": (34, 1.08, .25, 42), "skuter": (40, 1.95, .45, 50), "statek": (30, .84, .13, 35)}


def model02(s, katalog, key, rodzaj):
    """his model at its waterline (the profile's: woda from its keel; a jet ski's dno + zanurzenie); (bow sign, height, length)"""
    import json
    przed = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(Path(katalog) / (key + ".glb")))
    nowe = [o for o in bpy.data.objects if o not in przed]
    prof = json.loads((Path(katalog) / (key + ".json")).read_text(encoding="utf-8"))
    korzen = bpy.data.objects.new('lodz', None); s.collection.objects.link(korzen)
    for o in nowe:
        if o.parent is None:
            o.parent = korzen
    bpy.context.view_layer.update()
    lo, hi = granice([o for o in nowe if o.type == 'MESH'])
    woda = (prof.get("dno", 0) + (prof.get("zanurzenie") or .25)) if rodzaj == "skuter" else (prof.get("woda") or (hi.z - lo.z) * .15)
    korzen.location = Vector((-(lo.x + hi.x) * .5, -(lo.y + hi.y) * .5, -(lo.z + woda)))
    bpy.context.view_layer.update()
    print("MODEL02", key, rodzaj, "%.1f m" % (hi.y - lo.y), "woda %.2f" % woda, flush=True)
    return -1, hi.z - lo.z - woda, hi.y - lo.y                                     # (his bow: glTF +z = Blender -y)


W, H, PROBKI = 1536, 1024, int(os.environ.get('OBRAZY_PROBKI', 96))   # (denoised: 64 reads the same, two thirds of the time)
if os.environ.get('OBRAZY_PROBA'):                      # a quick look at the framing: small and noisy, into /tmp
    W, H, PROBKI = 768, 512, 16; OUT = Path('/tmp/obrazy_proba')


def scena():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.samples = PROBKI; s.cycles.use_denoising = True
    s.render.resolution_x, s.render.resolution_y = W, H
    s.render.image_settings.file_format = 'JPEG'; s.render.image_settings.quality = 92
    s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = -.35
    # the sky and the sun: the afternoon, from behind the camera's left
    w = bpy.data.worlds.new('niebo'); s.world = w; w.use_nodes = True; nt = w.node_tree
    sky = nt.nodes.new('ShaderNodeTexSky'); sky.sun_elevation = math.radians(32); sky.sun_rotation = math.radians(215)
    for k, v in (('air_density', .55), ('dust_density', .15), ('ozone_density', 1.4)):
        if hasattr(sky, k): setattr(sky, k, v)
    bg = nt.nodes['Background']; bg.inputs['Strength'].default_value = .3
    nt.links.new(sky.outputs['Color'], bg.inputs['Color'])
    sd = bpy.data.lights.new('slonce', 'SUN'); sd.energy = 4.2; sd.angle = math.radians(.6); sd.color = (1, .96, .9)
    so = bpy.data.objects.new('slonce', sd); s.collection.objects.link(so)
    so.rotation_euler = (math.radians(58), 0, math.radians(215 - 180))
    # the sea: a wide plane, deep blue-green, glossy, small waves from two noises in its bump
    bpy.ops.mesh.primitive_plane_add(size=4000)
    morze = bpy.context.object; morze.name = 'morze'
    m = bpy.data.materials.new('morze'); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (.004, .03, .06, 1); b.inputs['Roughness'].default_value = .06
    b.inputs['IOR'].default_value = 1.333
    tc = t.nodes.new('ShaderNodeTexCoord'); mp = t.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (.9, 2.2, .9)
    n1 = t.nodes.new('ShaderNodeTexNoise'); n1.inputs['Scale'].default_value = 1.6; n1.inputs['Detail'].default_value = 8; n1.inputs['Roughness'].default_value = .62
    bump = t.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .22; bump.inputs['Distance'].default_value = .5
    t.links.new(tc.outputs['Object'], mp.inputs['Vector']); t.links.new(mp.outputs['Vector'], n1.inputs['Vector'])
    t.links.new(n1.outputs['Fac'], bump.inputs['Height']); t.links.new(bump.outputs['Normal'], b.inputs['Normal'])
    morze.data.materials.append(m)
    return s


def lodz(s, plik, dlugosc, zanurzenie):
    przed = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(MODELE / plik))
    nowe = [o for o in bpy.data.objects if o not in przed]
    korzen = bpy.data.objects.new('lodz', None); s.collection.objects.link(korzen)
    for o in nowe:
        if o.parent is None:
            o.parent = korzen
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in nowe if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    dl = hi - lo
    if dl.x > dl.y:                                     # its length along y (bow +y or -y: the camera finds the bow below)
        korzen.rotation_euler.z = math.pi / 2; bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in nowe if o.type == 'MESH' for c in o.bound_box]
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    sk = dlugosc / max(1e-4, hi.y - lo.y)
    korzen.scale = (sk, sk, sk); bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in nowe if o.type == 'MESH' for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    korzen.location -= Vector(((lo.x + hi.x) * .5, (lo.y + hi.y) * .5, lo.z + (hi.z - lo.z) * zanurzenie))
    bpy.context.view_layer.update()
    # the bow: the end whose cross-section is narrower near the top of the hull (a pointed bow, a broad transom)
    pts = [o.matrix_world @ v.co for o in nowe if o.type == 'MESH' for v in o.data.vertices]
    L = hi.y - lo.y
    def szer(znak):
        sel = [p.x for p in pts if znak * p.y > L * .38 and p.z > 0]
        return (max(sel) - min(sel)) if sel else 0
    return (1 if szer(1) < szer(-1) else -1), hi.z - lo.z, L


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    tylko = [a.split("=", 1)[1] for a in sys.argv[1:] if a.startswith("--tylko=")]
    opc = lambda k: next((a.split("=", 1)[1] for a in sys.argv[1:] if a.startswith(k + "=")), None)
    katalog02, zdjecia = opc("--motorowki02"), opc("--zdjecia")
    modele02, rodzaj = opc("--modele02"), opc("--rodzaj")
    if modele02 and rodzaj and zdjecia:
        import json
        Path(zdjecia).mkdir(parents=True, exist_ok=True)
        for key in json.loads((Path(modele02) / "katalog.json").read_text(encoding="utf-8"))["auta"]:
            if tylko and key not in tylko:
                continue
            s = scena()
            dziob, h, L = model02(s, modele02, key, rodzaj)
            kat, odl, wys, obiektyw = KADRY02[rodzaj]
            kadr(s, dziob, h, L, kat, odl, wys * L, obiektyw, Path(zdjecia) / (key + ".jpg"))
            print("OBRAZ_MODELU02", key, s.render.filepath, flush=True)
        return
    if katalog02 and zdjecia:
        Path(zdjecia).mkdir(parents=True, exist_ok=True)
        for nazwa, model, wariant in NOWE:
            if tylko and nazwa not in tylko:
                continue
            s = scena()
            dziob, h, L = nowa_lodz(s, katalog02, model, wariant)
            # (the camera lower by a small boat: 10.12 the runabout's flared sides and its number were hidden from 2.8 m)
            kadr(s, dziob, h, L, 36, 1.12, 2.8 * min(1., L / 8.5), 45, Path(zdjecia) / (nazwa + ".jpg"))
        return
    for nazwa, plik, dlugosc, zanurzenie, kat, odl, wys, obiektyw in LODZIE:
        if tylko and nazwa not in tylko:
            continue
        s = scena()
        dziob, h, L = lodz(s, plik, dlugosc, zanurzenie)
        if nazwa.startswith("motorowka"):
            riva(nazwa.split("_", 1)[1] if "_" in nazwa else "mahon")
        if nazwa.startswith("motorowka"):
            riva_braxhorn(s)
            riva_numer(s, numer_lodzi("riva", nazwa.split("_", 1)[1] if "_" in nazwa else "mahon"))
        kadr(s, dziob, h, L, kat, odl, wys, obiektyw, OUT / (nazwa + ".jpg"))
        print("OBRAZ_LODZI", nazwa, plik, "%.1f m" % L, s.render.filepath, flush=True)


def kadr(s, dziob, h, L, kat, odl, wys, obiektyw, plik):
    """three quarters from the bow: the camera kat degrees off the bow, odl lengths away, wys metres over the water"""
    a = math.radians(kat)
    oko = Vector((math.sin(a) * L * odl, dziob * math.cos(a) * L * odl, wys))
    cel = Vector((0, dziob * L * .04, h * .18))
    cd = bpy.data.cameras.new('aparat'); cd.lens = obiektyw
    cam = bpy.data.objects.new('aparat', cd); s.collection.objects.link(cam); s.camera = cam
    cam.location = oko; cam.rotation_euler = (cel - oko).to_track_quat('-Z', 'Y').to_euler()
    s.render.filepath = str(plik)
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
