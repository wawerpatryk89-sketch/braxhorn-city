"""Składa scenę obozu z eksportu Unity (BraxObozEksportBlender) w plik .blend — Blender 5.1.

Użycie: python3 import_obozu.py EKSPORT WYNIK.blend   (moduł bpy 5.1.2)

• Osie: Unity (lewoskrętny, Y w górę) → Blender (prawoskrętny, Z w górę) przez zamianę Y↔Z; trójkąty odwrócone.
• Skala: świat gry jest większy K = 1,294 raza; w Blenderze 1 jednostka = 1 metr obozu (wszystko dzielone przez K).
• Kolekcje: jedna na każdą część obozu (dziecko korzenia sceny), obiekty wyłączone w grze w osobnej, ukrytej kolekcji.
• Każdy obiekt pamięta ścieżkę z Unity i numer (własności „unity_sciezka”, „unity_id”), żeby zmiany dało się odnieść z powrotem.
"""
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

C = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
KOLOR = ('_MainTex', '_BaseMap', 'baseColorTexture', '_BaseColorMap', '_BaseColorTexture', '_Color2D')
NORMALNA = ('_BumpMap', '_NormalMap', 'normalTexture', '_NormalTex')
SZORSTKOSC = ('_RoughnessTex',)
ORM = ('metallicRoughnessTexture', '_MetallicRoughnessTex', '_ORM')
BARWA = ('_Color', '_BaseColor', 'baseColorFactor', '_TintColor')


class Skladacz:
    def __init__(self, zrodlo):
        self.z = Path(zrodlo).resolve()   # Blender szuka obrazów względem pliku .blend
        self.s = json.loads((self.z / 'scena.json').read_text(encoding='utf-8'))
        self.k = self.s['k']
        self.bin = np.memmap(self.z / 'siatki.bin', dtype=np.uint8, mode='r')
        self.obrazy, self.mats, self.meshes, self.kolekcje = {}, {}, {}, {}
        self.podwojne = 0

    # ---- tekstury i materiały ----
    def obraz(self, tid, dane=False):
        if tid < 0:
            return None
        klucz = (tid, dane)
        if klucz not in self.obrazy:
            t = self.s['tekstury'][tid]
            img = None
            if t.get('wynik'):
                img = bpy.data.images.load(str(self.z / t['wynik']), check_existing=not dane)
                img.name = t['nazwa'] or f't{tid}'
                if dane:
                    img.colorspace_settings.name = 'Non-Color'
            self.obrazy[klucz] = img
        return self.obrazy[klucz]

    def material(self, mid):
        if mid < 0:
            return None
        if mid in self.mats:
            return self.mats[mid]
        d = self.s['materialy'][mid]
        m = bpy.data.materials.new(d['nazwa'] or f'mat{mid}')
        m['unity_shader'] = d['shader']; m['unity_id'] = mid; m['unity_plik'] = d.get('plik', '')
        m.use_nodes = True
        nt = m.node_tree; N, L = nt.nodes, nt.links
        bsdf = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
        mapy = {x['n']: x for x in d['mapy']}; liczby = {x['n']: x['v'] for x in d['liczby']}; barwy = {x['n']: x['v'] for x in d['barwy']}
        uv = N.new('ShaderNodeUVMap')

        def tex(nazwa, dane=False, skala=1.0):
            w = mapy.get(nazwa)
            img = self.obraz(w['tekstura'], dane) if w else None
            if not img:
                return None
            n = N.new('ShaderNodeTexImage'); n.image = img
            mp = N.new('ShaderNodeMapping')
            st = w['st']
            glowna = mapy.get('_MainTex', w)['st'] if d['shader'].startswith('Braxhorn/') else st
            mp.inputs['Scale'].default_value = (glowna[0] * skala, glowna[1] * skala, 1)
            mp.inputs['Location'].default_value = (glowna[2], glowna[3], 0)
            L.new(uv.outputs['UV'], mp.inputs['Vector']); L.new(mp.outputs['Vector'], n.inputs['Vector'])
            return n

        def pierwsza(nazwy, dane=False):
            for n in nazwy:
                t = tex(n, dane)
                if t:
                    return t
            return None

        tint = next((barwy[n] for n in BARWA if n in barwy), [1, 1, 1, 1])
        kolor = pierwsza(KOLOR); normalna = pierwsza(NORMALNA, True)
        szor = tex('_RoughnessTex', True)
        ao = tex('_OcclusionTex', True) if szor else None
        gniazdo_kol = kolor.outputs['Color'] if kolor else None
        gniazdo_nor = normalna.outputs['Color'] if normalna else None
        gniazdo_szor = None
        if szor:
            rozdz = N.new('ShaderNodeSeparateColor'); L.new(szor.outputs['Color'], rozdz.inputs['Color'])
            gniazdo_szor = rozdz.outputs['Green' if liczby.get('_PackedORM', 0) > .5 else 'Red']
        else:
            orm = pierwsza(ORM, True)
            if orm:
                rozdz = N.new('ShaderNodeSeparateColor'); L.new(orm.outputs['Color'], rozdz.inputs['Color'])
                gniazdo_szor = rozdz.outputs['Green']
                L.new(rozdz.outputs['Blue'], bsdf.inputs['Metallic'])

        def miks(a, b, fak):
            n = N.new('ShaderNodeMix'); n.data_type = 'RGBA'; n.clamp_factor = True
            L.new(fak, n.inputs['Factor'])
            L.new(a, n.inputs[6]); L.new(b, n.inputs[7]); return n.outputs[2]

        if 'OBOZ_GROUND_BLEND' in (d.get('slowa') or []):
            # Podłoże obozu: ściółka + trawnik (zielony), żwir (czerwony), błoto (niebieski) z kolorów wierzchołków.
            vc = N.new('ShaderNodeVertexColor'); vc.layer_name = 'Kolor'
            maska = N.new('ShaderNodeSeparateColor'); L.new(vc.outputs['Color'], maska.inputs['Color'])
            for kan, baza, skala in (('Green', '_Lawn', '_LawnUVScale'), ('Red', '_Ground', '_GroundUVScale'), ('Blue', '_Mud', '_MudUVScale')):
                sk = liczby.get(skala, 1)
                a, b, c = tex(baza + 'Color', False, sk), tex(baza + 'Normal', True, sk), tex(baza + 'Roughness', True, sk)
                if a and gniazdo_kol: gniazdo_kol = miks(gniazdo_kol, a.outputs['Color'], maska.outputs[kan])
                if b and gniazdo_nor: gniazdo_nor = miks(gniazdo_nor, b.outputs['Color'], maska.outputs[kan])
                if c and gniazdo_szor:
                    r = N.new('ShaderNodeSeparateColor'); L.new(c.outputs['Color'], r.inputs['Color'])
                    f = N.new('ShaderNodeMix'); f.data_type = 'FLOAT'
                    L.new(maska.outputs[kan], f.inputs['Factor']); L.new(gniazdo_szor, f.inputs[2]); L.new(r.outputs['Red'], f.inputs[3])
                    gniazdo_szor = f.outputs[0]
        lin = [max(0.0, c) for c in tint[:3]]
        if d['shader'] in ('Standard', 'Standard (Specular setup)') or not kolor:
            lin = [c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in lin]   # kolory z inspektora są sRGB
        if gniazdo_kol:
            if any(abs(c - 1) > .01 for c in lin):
                mn = N.new('ShaderNodeMix'); mn.data_type = 'RGBA'; mn.blend_type = 'MULTIPLY'; mn.inputs['Factor'].default_value = 1
                L.new(gniazdo_kol, mn.inputs[6]); mn.inputs[7].default_value = (*lin, 1); gniazdo_kol = mn.outputs[2]
            L.new(gniazdo_kol, bsdf.inputs['Base Color'])
        else:
            bsdf.inputs['Base Color'].default_value = (*lin, 1)
        if gniazdo_nor:
            nm = N.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = liczby.get('_BumpScale', liczby.get('normalTexture_scale', 1)) or 1
            L.new(gniazdo_nor, nm.inputs['Color']); L.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
        if gniazdo_szor:
            L.new(gniazdo_szor, bsdf.inputs['Roughness'])
        else:
            bsdf.inputs['Roughness'].default_value = 1 - liczby['_Glossiness'] if '_Glossiness' in liczby else liczby.get('roughnessFactor', 1 - liczby.get('_Smoothness', .3))
            if not bsdf.inputs['Metallic'].is_linked:
                bsdf.inputs['Metallic'].default_value = min(1, max(0, liczby.get('_Metallic', 0)))
        # Emisja i przezroczystość.
        em = barwy.get('_EmissionColor')
        if em and max(em[:3]) > .02 and '_EMISSION' in (d.get('slowa') or []):
            moc = max(1.0, max(em[:3])); bsdf.inputs['Emission Color'].default_value = (*[c / moc for c in em[:3]], 1)
            bsdf.inputs['Emission Strength'].default_value = moc
        wyciecie = d['kolejka'] >= 2450 and d['kolejka'] < 2600 or '_ALPHATEST_ON' in (d.get('slowa') or []) or '_Cutoff' in liczby and d['shader'] != 'Standard'
        if kolor and wyciecie:
            prog = N.new('ShaderNodeMath'); prog.operation = 'GREATER_THAN'; prog.inputs[1].default_value = liczby.get('_Cutoff', .4)
            L.new(kolor.outputs['Alpha'], prog.inputs[0]); L.new(prog.outputs[0], bsdf.inputs['Alpha'])
        elif d['kolejka'] >= 2900:
            bsdf.inputs['Alpha'].default_value = max(.08, min(1, tint[3]))
            if kolor and self.s['tekstury'][mapy[next(n for n in KOLOR if n in mapy)]['tekstura']].get('wynik', '').endswith('.png'):
                L.new(kolor.outputs['Alpha'], bsdf.inputs['Alpha'])
        m.diffuse_color = (*lin, 1)
        self.mats[mid] = m
        return m

    # ---- siatki ----
    def siatka(self, sid, mats):
        klucz = (sid, tuple(mats))
        if klucz in self.meshes:
            return self.meshes[klucz]
        w = self.s['siatki'][sid]; n = w['wierzcholki']; o = w['offset']

        def blok(typ, kol):
            nonlocal o
            b = n * kol * np.dtype(typ).itemsize
            a = np.frombuffer(self.bin[o:o + b].tobytes(), dtype=typ).reshape(n, kol); o += b
            return a
        poz = blok(np.float32, 3); nor = blok(np.float32, 3) if w['normalne'] else None
        uv = blok(np.float32, 2) if w['uv'] else None; kol = blok(np.uint8, 4) if w['kolory'] else None
        ind = np.frombuffer(self.bin[o:o + w['indeksy'] * 4].tobytes(), dtype=np.int32)
        tri, mi = [], []
        for i, p in enumerate(w['podsiatki']):
            a = ind[p['start']:p['start'] + p['ile']]
            if p['topologia'] == 'Quads':
                q = a.reshape(-1, 4); a = np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]]).ravel()
            elif p['topologia'] != 'Triangles':
                continue
            t = a.reshape(-1, 3)[:, ::-1]
            tri.append(t); mi.append(np.full(len(t), min(i, max(0, len(mats) - 1)), np.int32))
        me = bpy.data.meshes.new(w['nazwa'] or f'siatka{sid}')
        if tri:
            tri = np.concatenate(tri); mi = np.concatenate(mi)
            dobre = (tri[:, 0] != tri[:, 1]) & (tri[:, 1] != tri[:, 2]) & (tri[:, 0] != tri[:, 2])
            tri, mi = tri[dobre], mi[dobre]
            # Unity ma ściany dwustronne z dwóch trójkątów plecami do siebie w tym samym miejscu; Blender rysuje obie
            # strony sam, a taka para zacienia się nawzajem na czarno (szczyty dachów). Zostaje jeden z pary.
            _, wsp = np.unique(np.round(poz, 4), axis=0, return_inverse=True)
            _, pierwsze = np.unique(np.sort(wsp.reshape(-1)[tri], axis=1), axis=0, return_index=True)
            pierwsze.sort(); self.podwojne += len(tri) - len(pierwsze); tri, mi = tri[pierwsze], mi[pierwsze]
            me.vertices.add(n); me.vertices.foreach_set('co', poz[:, [0, 2, 1]].ravel())
            f = len(tri); me.loops.add(f * 3); me.loops.foreach_set('vertex_index', tri.ravel().astype(np.int32))
            me.polygons.add(f); me.polygons.foreach_set('loop_start', np.arange(0, f * 3, 3, dtype=np.int32))
            me.polygons.foreach_set('material_index', mi)
            if uv is not None:
                me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv[tri.ravel()].ravel())
            if kol is not None:
                me.color_attributes.new('Kolor', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', (kol / 255.0).astype(np.float32).ravel())
            me.update(calc_edges=True)
            if nor is not None:
                me.normals_split_custom_set_from_vertices(nor[:, [0, 2, 1]])
        for x in mats:
            me.materials.append(self.material(x))
        self.meshes[klucz] = me
        return me

    # ---- scena ----
    def kolekcja(self, nazwa, rodzic=None, ukryta=False):
        if nazwa not in self.kolekcje:
            c = bpy.data.collections.new(nazwa); (rodzic or bpy.context.scene.collection).children.link(c)
            if ukryta:
                c.hide_viewport = c.hide_render = True
            self.kolekcje[nazwa] = c
        return self.kolekcje[nazwa]

    def macierz(self, m):
        u = Matrix([m[i:i + 4] for i in range(0, 16, 4)])
        return Matrix.Scale(1 / self.k, 4) @ C @ u @ C

    @staticmethod
    def czesc(sciezka):
        p = sciezka.split('/')
        return p[1] if len(p) > 1 else p[0]

    def zloz(self):
        ukryte = self.kolekcja('WYŁĄCZONE W GRZE', ukryta=True); bez = 0
        for o in self.s['obiekty']:
            if o['siatka'] < 0:
                bez += 1; continue
            me = self.siatka(o['siatka'], o['materialy'])
            ob = bpy.data.objects.new(o['sciezka'].split('/')[-1][:60], me)
            ob.matrix_world = self.macierz(o['m'])
            ob['unity_sciezka'] = o['sciezka']; ob['unity_id'] = o['id']; ob['kolizja'] = o['kolizja']
            (self.kolekcja(self.czesc(o['sciezka'])[:60]) if o['widoczny'] else ukryte).objects.link(ob)
            ob.visible_shadow = o['cien']
        nap = self.kolekcja('NAPISY')
        for t in self.s['napisy']:
            if not t['widoczny'] or not t['tekst'].strip():
                continue
            cu = bpy.data.curves.new('Napis', 'FONT'); cu.body = t['tekst']; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'
            ob = bpy.data.objects.new('Napis · ' + t['tekst'][:24].replace('\n', ' '), cu); nap.objects.link(ob)
            m = self.macierz(t['m']); skala = m.to_scale()
            # TextMesh patrzy w −Z Unity; tekst Blendera leży w XY i patrzy w +Z, więc obrót osi: X→X, Y→Y(góra), Z→−Z.
            rot = m.to_quaternion().to_matrix().to_4x4() @ Matrix.Rotation(math.radians(90), 4, 'X')
            cu.size = t['znak'] * (t['font'] or 13) * .1 * 1.15 * abs(skala.z)
            s = Vector((t['srodek'][0], t['srodek'][2], t['srodek'][1])) / self.k
            ob.matrix_world = Matrix.Translation(s) @ rot
            mat = bpy.data.materials.new('Napis'); mat.use_nodes = True
            b = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (*t['barwa'][:3], 1)
            cu.materials.append(mat)
        sw = self.kolekcja('ŚWIATŁA')
        for l in self.s['swiatla']:
            if l['typ'] != 'Directional' and not l['wlaczone']:
                continue
            typ = {'Directional': 'SUN', 'Spot': 'SPOT'}.get(l['typ'], 'POINT')
            d = bpy.data.lights.new(l['sciezka'].split('/')[-1][:60], typ); d.color = [min(1, c) for c in l['barwa'][:3]]
            d.energy = l['moc'] * math.pi if typ == 'SUN' else l['moc'] * 18
            if typ == 'SPOT': d.spot_size = math.radians(l['kat'])
            if typ == 'SUN': d.angle = math.radians(.53)
            else: d.use_shadow = False
            ob = bpy.data.objects.new(d.name, d); sw.objects.link(ob)
            m = self.macierz(l['m']); kier = (m.to_3x3() @ Vector((0, 1, 0))).normalized()
            ob.matrix_world = Matrix.Translation(m.translation) @ kier.to_track_quat('-Z', 'Y').to_matrix().to_4x4()
        self.niebo()
        print('OBOZ_BLEND obiekty', len(self.s['obiekty']) - bez, 'spis bez siatki', bez, 'siatki', len(self.meshes), 'materiały', len(self.mats), 'obrazy', len(self.obrazy), 'podwójne ściany scalone', self.podwojne)

    def niebo(self):
        w = bpy.context.scene.world or bpy.data.worlds.new('Niebo'); bpy.context.scene.world = w; w.use_nodes = True
        d = self.s['materialy'][self.s['niebo']] if self.s.get('niebo', -1) >= 0 else None
        nt = w.node_tree; bg = next(n for n in nt.nodes if n.type == 'BACKGROUND')
        mapa = next((x for x in d['mapy'] if self.s['tekstury'][x['tekstura']].get('wynik', '').endswith(('.hdr', '.exr'))), None) if d else None
        if not mapa:
            bg.inputs['Color'].default_value = (.55, .68, .85, 1); return
        liczby = {x['n']: x['v'] for x in d['liczby']}
        env = nt.nodes.new('ShaderNodeTexEnvironment'); env.image = bpy.data.images.load(str(self.z / self.s['tekstury'][mapa['tekstura']]['wynik']))
        tc, mp = nt.nodes.new('ShaderNodeTexCoord'), nt.nodes.new('ShaderNodeMapping')
        mp.inputs['Rotation'].default_value = (0, 0, math.radians(liczby.get('_Rotation', 0)))
        nt.links.new(tc.outputs['Generated'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], env.inputs['Vector'])
        nt.links.new(env.outputs['Color'], bg.inputs['Color']); bg.inputs['Strength'].default_value = liczby.get('_Exposure', 1)


def main(zrodlo, wynik):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.view_settings.view_transform = 'Standard'   # jak w grze: bez filmowej krzywej
    s = Skladacz(zrodlo); s.zloz()
    sc['oboz_commit'] = s.s['commit']; sc['oboz_K'] = s.k
    bpy.ops.wm.save_as_mainfile(filepath=str(Path(wynik).resolve()), compress=True)
    print('OBOZ_BLEND zapisano', wynik)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
