"""MIASTO R1 — podgląd w Blenderze (Cycles) z materiałami gry: skan Poly Haven (barwa, relief, szorstkość) × _Color z palety.

9.12.2026, 04:21 właściciel (porównanie z bankiem innego wykonawcy, renderowanym w Blenderze): „U ciebie wszystko jest
kurwa sztuczne jak zabawka”. Dotychczasowy podgląd (three.js w przeglądarce bez GPU) nie miał globalnego oświetlenia ani
cieni kontaktowych. Ten skrypt renderuje ten sam plik .glb co podgląd, z tą samą paletą (out/paleta.json, ta sama trafia do
gry), niebem HDRI z Poly Haven i słońcem — jak podglądy kolegi („podgląd Blender, tekstury Poly Haven”).

    /tmp/venv_bl/bin/python podglad_blender.py <plik.glb> <paleta.json> <katalog tekstur> <niebo.hdr> <ujęcia.json> [próbki]
ujęcia.json: [[plik.jpg, [oko x, y, z], [cel x, y, z], ogniskowa_mm], …] — współrzędne generatora (x wschód, y góra, z północ).
"""
import json
import math
import os
import sys

import bpy
from mathutils import Vector


def materialy(paleta, tex_dir, out_dir):
    cache = {}

    def obraz(sciezka, kolor):
        if not os.path.exists(sciezka): return None
        if sciezka not in cache:
            im = bpy.data.images.load(sciezka); im.colorspace_settings.name = "sRGB" if kolor else "Non-Color"; cache[sciezka] = im
        return cache[sciezka]

    def zrob(nazwa):
        d = paleta.get(nazwa, {"tex": None, "kol": [200, 200, 200], "szorst": .9})
        m = bpy.data.materials.new(nazwa); m.use_nodes = True
        nt = m.node_tree; N = nt.nodes; L = nt.links; b = N["Principled BSDF"]
        szorst = float(d.get("szorst", .9)); metal = float(d.get("metal", 0.0))
        b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = szorst
        tint = d.get("tint") or [c / 255 for c in d.get("kol", [200, 200, 200])]
        tl = [max(0.0, t) ** 2.2 for t in tint]
        if nazwa.startswith("okno") or d.get("okno"):
            # 9.12: szyba z ciemnym pokojem za nią — dielektryk (odbicie z Fresnela jak szkło), nie metaliczne lustro
            # 9.12, 12:35: jak shader gry BydgoszczOkno — ciemny pokój + odbicie gładkiej szyby zespolonej (F0 0,28 + Schlick
            # z „Facing”); odbija prawdziwe niebo HDR i kamienice sceny, więc szyby nie wychodzą czarne
            out = N["Material Output"]; N.remove(b)
            em = N.new("ShaderNodeEmission"); em.inputs["Color"].default_value = (.05, .046, .042, 1); em.inputs["Strength"].default_value = 1.0
            gl = N.new("ShaderNodeBsdfGlossy"); gl.inputs["Roughness"].default_value = .02
            lw = N.new("ShaderNodeLayerWeight"); p5 = N.new("ShaderNodeMath"); p5.operation = "POWER"; p5.inputs[1].default_value = 5.0
            L.new(lw.outputs["Facing"], p5.inputs[0])
            fr = N.new("ShaderNodeMath"); fr.operation = "MULTIPLY_ADD"; fr.inputs[1].default_value = .72; fr.inputs[2].default_value = .28
            L.new(p5.outputs["Value"], fr.inputs[0])
            mx = N.new("ShaderNodeMixShader"); L.new(fr.outputs["Value"], mx.inputs["Fac"])
            L.new(em.outputs["Emission"], mx.inputs[1]); L.new(gl.outputs["BSDF"], mx.inputs[2]); L.new(mx.outputs["Shader"], out.inputs["Surface"])
            return m
        if d.get("przezr"):
            # 10.12: jak w grze (BraxBydgoszcz → CityStaticPBR, mieszanie alfa): wynik = α·(barwa szkła·(1−metal) + niebo·F·0,6)
            # + (1−α)·to, co za szybą; F = F0 + (1−F0)(1−cosθ)^5, F0 = 0,04·(1−metal) + metal·jasność barwy
            out = N["Material Output"]; N.remove(b)
            al = float(d["przezr"]); f0 = .04 * (1 - metal) + metal * (.2126 * tl[0] + .7152 * tl[1] + .0722 * tl[2])
            tr = N.new("ShaderNodeBsdfTransparent"); tr.inputs["Color"].default_value = (1 - al, 1 - al, 1 - al, 1)
            df = N.new("ShaderNodeBsdfDiffuse"); df.inputs["Color"].default_value = (*[al * (1 - metal) * c for c in tl], 1)
            gl = N.new("ShaderNodeBsdfGlossy"); gl.inputs["Roughness"].default_value = float(d.get("szorst", .03))
            lw = N.new("ShaderNodeLayerWeight"); p5 = N.new("ShaderNodeMath"); p5.operation = "POWER"; p5.inputs[1].default_value = 5.0
            L.new(lw.outputs["Facing"], p5.inputs[0])
            fr = N.new("ShaderNodeMath"); fr.operation = "MULTIPLY_ADD"; fr.inputs[1].default_value = 1 - f0; fr.inputs[2].default_value = f0
            L.new(p5.outputs["Value"], fr.inputs[0])
            sk = N.new("ShaderNodeMath"); sk.operation = "MULTIPLY"; sk.inputs[1].default_value = .6 * al
            L.new(fr.outputs["Value"], sk.inputs[0])
            kc = N.new("ShaderNodeCombineColor")
            for i_ in range(3): L.new(sk.outputs["Value"], kc.inputs[i_])
            L.new(kc.outputs["Color"], gl.inputs["Color"])
            a1 = N.new("ShaderNodeAddShader"); a2 = N.new("ShaderNodeAddShader")
            L.new(tr.outputs["BSDF"], a1.inputs[0]); L.new(df.outputs["BSDF"], a1.inputs[1])
            L.new(a1.outputs["Shader"], a2.inputs[0]); L.new(gl.outputs["BSDF"], a2.inputs[1]); L.new(a2.outputs["Shader"], out.inputs["Surface"])
            return m
        nakl = d.get("nakl") or d.get("alfa")
        if nakl and os.path.exists(os.path.join(out_dir, nakl)):
            uv = N.new("ShaderNodeUVMap"); uv.uv_map = "UVMap.001" if d.get("nakl") else "UVMap"
            im = N.new("ShaderNodeTexImage"); im.image = obraz(os.path.join(out_dir, nakl), True)
            # plik podglądu ma UV2 tak jak gra (v w górę), a importer glTF Blendera odwraca v — odwracamy z powrotem
            fl = N.new("ShaderNodeMapping"); fl.inputs["Scale"].default_value = (1, -1, 1); fl.inputs["Location"].default_value = (0, 1, 0)
            L.new(uv.outputs["UV"], fl.inputs["Vector"]); L.new(fl.outputs["Vector"], im.inputs["Vector"])
            if d.get("alfa"):
                mp = N.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1 / max(.01, float(d.get("m", 1.0))),) * 3
                L.new(uv.outputs["UV"], mp.inputs["Vector"]); L.new(mp.outputs["Vector"], im.inputs["Vector"])
                L.new(im.outputs["Alpha"], b.inputs["Alpha"])
            mix = N.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs["Factor"].default_value = 1.0
            L.new(im.outputs["Color"], mix.inputs["A"]); mix.inputs["B"].default_value = (*([1, 1, 1] if d.get("nakl") else tl), 1)
            L.new(mix.outputs["Result"], b.inputs["Base Color"])
            return m
        tex = d.get("tex")
        if tex and os.path.exists(os.path.join(tex_dir, tex + "_diff.jpg")):
            uv = N.new("ShaderNodeUVMap"); uv.uv_map = "UVMap"
            mp = N.new("ShaderNodeMapping"); s = 1 / max(.01, float(d.get("m", 2.0))); mp.inputs["Scale"].default_value = (s, s, s)
            L.new(uv.outputs["UV"], mp.inputs["Vector"])
            im = N.new("ShaderNodeTexImage"); im.image = obraz(os.path.join(tex_dir, tex + "_diff.jpg"), True)
            L.new(mp.outputs["Vector"], im.inputs["Vector"])
            mix = N.new("ShaderNodeMix"); mix.data_type = "RGBA"; mix.blend_type = "MULTIPLY"; mix.inputs["Factor"].default_value = 1.0
            L.new(im.outputs["Color"], mix.inputs["A"]); mix.inputs["B"].default_value = (*tl, 1)
            L.new(mix.outputs["Result"], b.inputs["Base Color"])
            br = d.get("brud_uv2")
            if br and os.path.exists(os.path.join(out_dir, br)):
                # 9.12: upływ czasu — mapa zabrudzeń fasady (brud.py) na UV2 mnoży barwę jak w grze (_BRAX_BRUD)
                uv2 = N.new("ShaderNodeUVMap"); uv2.uv_map = "UVMap.001"
                fl = N.new("ShaderNodeMapping"); fl.inputs["Scale"].default_value = (1, -1, 1); fl.inputs["Location"].default_value = (0, 1, 0)
                imb = N.new("ShaderNodeTexImage"); imb.image = obraz(os.path.join(out_dir, br), True); imb.extension = "EXTEND"
                L.new(uv2.outputs["UV"], fl.inputs["Vector"]); L.new(fl.outputs["Vector"], imb.inputs["Vector"])
                mb = N.new("ShaderNodeMix"); mb.data_type = "RGBA"; mb.blend_type = "MULTIPLY"; mb.inputs["Factor"].default_value = 1.0
                L.new(mix.outputs["Result"], mb.inputs["A"]); L.new(imb.outputs["Color"], mb.inputs["B"])
                L.new(mb.outputs["Result"], b.inputs["Base Color"])
            nor = obraz(os.path.join(tex_dir, tex + "_nor.jpg"), False)
            if nor:
                imn = N.new("ShaderNodeTexImage"); imn.image = nor; L.new(mp.outputs["Vector"], imn.inputs["Vector"])
                nm = N.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = 1.0
                L.new(imn.outputs["Color"], nm.inputs["Color"]); L.new(nm.outputs["Normal"], b.inputs["Normal"])
            ro = obraz(os.path.join(tex_dir, tex + "_rough.jpg"), False)
            if ro and tex != "grass004":
                imr = N.new("ShaderNodeTexImage"); imr.image = ro; L.new(mp.outputs["Vector"], imr.inputs["Vector"])
                mm = N.new("ShaderNodeMath"); mm.operation = "MULTIPLY"; mm.inputs[1].default_value = szorst
                L.new(imr.outputs["Color"], mm.inputs[0]); L.new(mm.outputs["Value"], b.inputs["Roughness"])
            return m
        b.inputs["Base Color"].default_value = (*tl, 1)
        if d.get("emisja"):
            b.inputs["Emission Color"].default_value = (*tl, 1); b.inputs["Emission Strength"].default_value = float(d["emisja"])
        return m
    return zrob


def main():
    glb, pal, tex_dir, hdr, uj = sys.argv[1:6]
    probki = int(sys.argv[6]) if len(sys.argv) > 6 else 64
    paleta = json.load(open(pal, encoding="utf-8")); out_dir = os.path.dirname(pal)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=glb)
    # tylko okolica ujęć (pamięć: cała dzielnica z setkami tekstur 2K nie mieści się w 7 GB): trójkąty dalej niż ZASIEG od oka
    import bmesh
    import numpy as np
    ujecia = json.load(open(uj, encoding="utf-8")); ZASIEG = float(os.environ.get("ZASIEG", "170"))
    oczy = np.array([[o_[0], o_[2]] for _, o_, _, _ in ujecia])
    for o in list(bpy.context.scene.objects):
        if o.type != "MESH": continue
        me = o.data; n = len(me.vertices); co = np.empty(n * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
        mw = np.array(o.matrix_world); co = co @ mw[:3, :3].T + mw[:3, 3]
        d = np.min(np.linalg.norm(co[:, None, :2] - oczy[None, :, :], axis=2), axis=1)
        if (d > ZASIEG).all(): bpy.data.objects.remove(o, do_unlink=True); continue
        if (d > ZASIEG).any():
            bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
            bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.nonzero(d > ZASIEG)[0]], context="VERTS"); bm.to_mesh(me); bm.free()
        if len(me.polygons) == 0: bpy.data.objects.remove(o, do_unlink=True)
    zrob = materialy(paleta, tex_dir, out_dir); mats = {}
    for o in bpy.context.scene.objects:
        if o.type != "MESH": continue
        nazwa = o.name.split("|", 1)[1].split(".")[0] if "|" in o.name else o.name
        if nazwa not in mats: mats[nazwa] = zrob(nazwa)
        o.data.materials.clear(); o.data.materials.append(mats[nazwa])
        for p in o.data.polygons: p.use_smooth = True
    # 9.12: modele właściciela z własnymi materiałami (MODELE="plik.glb|x|z|kx|kz;…", jak punkty.modele: oś +x modelu = (kx, kz))
    # — szyba „t1_szyba”/„*szyba*” bez tekstury jak w grze: ciemne szkło przezroczyste z odbiciem (Fresnel, F0 0,25)
    for wpis in [w_ for w_ in os.environ.get("MODELE", "").split(";") if w_]:
        pola_ = wpis.split("|"); plik, mx_, mz_, kx_, kz_ = pola_[:5]; my_ = float(pola_[5]) if len(pola_) > 5 else 0.0   # 10.12: opcjonalna wysokość
        przed = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath=plik)
        nowe = [o for o in bpy.data.objects if o not in przed and o.parent is None]
        for o in nowe:
            # generator (x, z) → Blender (x, y) bez zmiany znaku (jak kamery niżej); oś +x modelu na (kx, kz)
            o.location = (float(mx_), float(mz_), my_); o.rotation_mode = "XYZ"
            o.rotation_euler = (o.rotation_euler[0], o.rotation_euler[1], math.atan2(float(kz_), float(kx_)))
        for o in bpy.data.objects:
            if o in przed or o.type != "MESH": continue
            for m in o.data.materials:
                if m and "szyba" in m.name and not m.get("_szklo"):
                    m["_szklo"] = 1; nt = m.node_tree; N = nt.nodes; L = nt.links; out = N["Material Output"]
                    for n_ in list(N):
                        if n_ != out: N.remove(n_)
                    tr = N.new("ShaderNodeBsdfTransparent"); tr.inputs["Color"].default_value = (.62, .66, .68, 1)
                    gl = N.new("ShaderNodeBsdfGlossy"); gl.inputs["Roughness"].default_value = .03
                    lw = N.new("ShaderNodeLayerWeight"); p5 = N.new("ShaderNodeMath"); p5.operation = "POWER"; p5.inputs[1].default_value = 5.0
                    L.new(lw.outputs["Facing"], p5.inputs[0])
                    fr = N.new("ShaderNodeMath"); fr.operation = "MULTIPLY_ADD"; fr.inputs[1].default_value = .75; fr.inputs[2].default_value = .25
                    L.new(p5.outputs["Value"], fr.inputs[0])
                    mx = N.new("ShaderNodeMixShader"); L.new(fr.outputs["Value"], mx.inputs["Fac"])
                    L.new(tr.outputs["BSDF"], mx.inputs[1]); L.new(gl.outputs["BSDF"], mx.inputs[2]); L.new(mx.outputs["Shader"], out.inputs["Surface"])
    sc = bpy.context.scene
    w = bpy.data.worlds.new("niebo"); sc.world = w; w.use_nodes = True
    env = w.node_tree.nodes.new("ShaderNodeTexEnvironment"); env.image = bpy.data.images.load(hdr)
    w.node_tree.links.new(env.outputs["Color"], w.node_tree.nodes["Background"].inputs["Color"])
    w.node_tree.nodes["Background"].inputs["Strength"].default_value = 1.0
    sl = bpy.data.lights.new("slonce", "SUN"); sl.energy = 4.0; sl.angle = math.radians(1.2)
    so = bpy.data.objects.new("slonce", sl); sc.collection.objects.link(so); so.rotation_euler = (math.radians(50), 0, math.radians(215))
    sc.render.engine = "CYCLES"; sc.cycles.samples = probki; sc.cycles.use_denoising = True; sc.cycles.use_adaptive_sampling = True
    sc.view_settings.exposure = float(os.environ.get("EKSPOZYCJA", "0"));   # 10.12: zdjęcia wnętrz (jak aparat w środku)
    sc.cycles.max_bounces = 6; sc.render.resolution_x, sc.render.resolution_y = (int(x) for x in os.environ.get("ROZDZIELCZOSC", "1280x720").split("x")); sc.render.image_settings.file_format = "JPEG"
    sc.render.image_settings.quality = 90
    # 9.12: tonowanie jak u wykonawcy Miasta Mistrzów — Khronos PBR Neutral (AgX odbarwia nasycone barwy: złoto, ochra)
    for vt in ("Khronos PBR Neutral", "AgX"):
        try: sc.view_settings.view_transform = vt; break
        except Exception: pass
    cam = bpy.data.cameras.new("kamera"); co = bpy.data.objects.new("kamera", cam); sc.collection.objects.link(co); sc.camera = co
    for plik, oko, cel, mm in ujecia:
        e = Vector((oko[0], oko[2], oko[1])); c = Vector((cel[0], cel[2], cel[1]))      # generator (x, y, z) → Blender (x, z, y)
        co.location = e; co.rotation_euler = (c - e).to_track_quat("-Z", "Y").to_euler(); cam.lens = mm; cam.clip_start = .05; cam.clip_end = 3000
        sc.render.filepath = plik; bpy.ops.render.render(write_still=True); print("UJĘCIE", plik, flush=True)


if __name__ == "__main__":
    main()
