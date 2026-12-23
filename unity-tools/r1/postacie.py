"""Postacie nowego Miasta R1 z Blendera razem z ruchem -> jeden plik na postać, czytany wprost przez grę.

blender -b -Y --factory-startup PLIK.blend -P postacie.py -- KATALOG             (obsada z kolekcji wg grupy.py)
blender -b -Y --factory-startup -P postacie.py -- KATALOG --glb brax.glb NAZWA   (Brax: wszystkie klipy z pliku)

Kość = kość szkieletu albo sztywna część (dłoń, głowa, taca, koło motocykla) z własnym ruchem. Kształtów i ruchów nie poprawiam.
"""
import collections
import gzip
import json
import struct
import sys
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from grupy import postac  # noqa: E402

K = 1.294
B = np.array([[1, 0, 0, 0], [0, 0, 1, 0], [0, 1, 0, 0], [0, 0, 0, 1]], np.float64)
D = bpy.data
arg = sys.argv[sys.argv.index('--') + 1:]
OUT = Path(arg[0]); OUT.mkdir(parents=True, exist_ok=True)
FPS = 15


def do_gry(m):
    m = B @ np.array(m, np.float64) @ B
    m = m.copy(); m[:3, 3] *= K
    return m


def rozloz(m):
    """Macierz -> pozycja, kwaternion, jedna skala (jednostki gry)."""
    a = m[:3, :3]; s = np.linalg.norm(a, axis=0); s = np.where(s < 1e-9, 1e-9, s); r = a / s
    if np.linalg.det(r) < 0:
        r = -r; s = -s
    t = np.trace(r)
    if t > 0:
        w = np.sqrt(1 + t) / 2; q = [(r[2, 1] - r[1, 2]) / (4 * w), (r[0, 2] - r[2, 0]) / (4 * w), (r[1, 0] - r[0, 1]) / (4 * w), w]
    else:
        i = int(np.argmax(np.diag(r))); j, k = (i + 1) % 3, (i + 2) % 3
        x = np.sqrt(max(1e-12, 1 + r[i, i] - r[j, j] - r[k, k])) / 2; q = [0, 0, 0, 0]; q[i] = x
        q[j] = (r[j, i] + r[i, j]) / (4 * x); q[k] = (r[k, i] + r[i, k]) / (4 * x); q[3] = (r[k, j] - r[j, k]) / (4 * x)
    q = np.array(q); q /= np.linalg.norm(q)
    return [*m[:3, 3], *q, *s]


def eksport(nazwa, obiekty, klipy, wyn_mat, dane=None):
    """klipy: [(nazwa, od, do, akcja albo None)]. Kości liczone w układzie świata względem punktu postaci."""
    sc = bpy.context.scene
    szk = [o for o in obiekty if o.type == 'ARMATURE']
    siatki = [o for o in obiekty if o.type in ('MESH', 'FONT') and not o.hide_render]
    kosci = [(a, b) for a in szk for b in a.data.bones] + [(o, None) for o in siatki if not any(m.type == 'ARMATURE' for m in o.modifiers)]
    nr = {(o.name_full, b.name if b else None): i for i, (o, b) in enumerate(kosci)}
    # punkt postaci: środek stóp w pierwszej klatce
    sc.frame_set(int(klipy[0][1])); bpy.context.view_layer.update()
    rogi = np.concatenate([(np.array(o.bound_box) @ np.array(o.matrix_world)[:3, :3].T + np.array(o.matrix_world)[:3, 3]) for o in siatki])
    lo, hi = rogi.min(0), rogi.max(0)
    punkt = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]])
    G = np.eye(4); G[:3, 3] = -np.array([punkt[0], punkt[2], punkt[1]]) * K

    def stan():
        w = []
        for o, b in kosci:
            m = np.array(o.matrix_world, np.float64)
            if b:
                m = m @ np.array(o.pose.bones[b.name].matrix, np.float64)
            w.append(G @ do_gry(m))
        return w
    wiaz = []
    for o, b in kosci:
        wiaz.append(np.array(b.matrix_local, np.float64) if b else np.eye(4))
    # siatka: wierzchołki w układzie kości (sztywne) albo szkieletu (skóra); macierz wiązania sprowadza je do kości
    P, N, U, W, J, T, M, baza = [], [], [], [], [], [], [], 0
    dep = bpy.context.evaluated_depsgraph_get()
    for o in siatki:
        skora = next((m.object for m in o.modifiers if m.type == 'ARMATURE' and m.object), None)
        if skora:
            wyl = [(m, m.show_viewport) for m in o.modifiers]
            me = o.data; do_szk = np.array(skora.matrix_world.inverted() @ o.matrix_world, np.float64)
        else:
            me = D.meshes.new_from_object(o.evaluated_get(dep), depsgraph=dep)
            do_szk = np.eye(4)
        if not me or not len(me.polygons):
            continue
        me.calc_loop_triangles()
        nl = len(me.loops)
        vi = np.empty(nl, np.int32); me.loops.foreach_get('vertex_index', vi)
        co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
        no = np.empty(nl * 3, np.float32); me.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3)
        uv = np.zeros((nl, 2), np.float32)
        if len(me.uv_layers):
            a = np.empty(nl * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', a); uv = a.reshape(-1, 2)
        if skora:
            naz = [g.name for g in o.vertex_groups]
            wagi = np.zeros((len(co), 4), np.float32); idk = np.zeros((len(co), 4), np.int32)
            for v in me.vertices:
                g = sorted(((x.weight, nr[(skora.name_full, naz[x.group])]) for x in v.groups if x.weight > 0 and (skora.name_full, naz[x.group]) in nr), reverse=True)[:4]
                su = sum(x[0] for x in g)
                if su <= 0:
                    raise RuntimeError(f'{nazwa}: wierzchołek bez kości w {o.name}')
                for j, (we, b) in enumerate(g):
                    wagi[v.index, j] = we / su; idk[v.index, j] = b
        else:
            wagi = np.zeros((len(co), 4), np.float32); wagi[:, 0] = 1; idk = np.full((len(co), 4), nr[(o.name_full, None)], np.int32)
        p = co @ do_szk[:3, :3].T + do_szk[:3, 3]; n = no @ np.linalg.pinv(do_szk[:3, :3])
        p = p[:, [0, 2, 1]] * K; n = n[:, [0, 2, 1]]; n /= np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True))
        x = np.column_stack([p[vi], n, uv, wagi[vi], idk[vi].astype(np.float32)]).astype('<f4')
        _, pick, rev = np.unique(x.view(f'V{x.shape[1] * 4}').ravel(), return_index=True, return_inverse=True); x = x[pick]
        tri = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', tri)
        mi = np.empty(len(me.loop_triangles), np.int32); me.loop_triangles.foreach_get('material_index', mi)
        tri = rev.ravel()[tri.reshape(-1, 3)[:, [0, 2, 1]]] + baza
        for j in np.unique(mi):
            sl = o.material_slots[j].material if j < len(o.material_slots) else None
            T.append(tri[mi == j]); M.append(wyn_mat(sl))
        P.append(x[:, :3]); N.append(x[:, 3:6]); U.append(x[:, 6:8]); W.append(x[:, 8:12]); J.append(x[:, 12:16]); baza += len(x)
        if not skora:
            D.meshes.remove(me)
    # wiązania w jednostkach gry
    wz = []
    for m in wiaz:
        g = do_gry(m); wz.append(np.linalg.inv(g))
    nagl = {'nazwa': nazwa, 'fps': FPS, 'kosci': len(kosci), 'wierzcholki': baza, 'klipN': [], 'klipK': [], 'material': M, 'trojkaty': [int(len(t)) for t in T], 'punkt': [float(punkt[0] * K), float(punkt[2] * K), float(punkt[1] * K)],
            'wysokosc': float((hi[2] - lo[2]) * K), 'rozmowa': {'imie': str((dane or {}).get('Imię', '')), 'powitanie': str((dane or {}).get('Przywitanie', '')), 'klient': str((dane or {}).get('Klient', (dane or {}).get('Kwestia klienta', ''))), 'odpowiedz': str((dane or {}).get('Odpowiedź', ''))}, 'nazwy': [b.name if b else o.name for o, b in kosci]}
    ruch = []
    for kn, od, do, akcja in klipy:
        if akcja:
            for a in szk:
                a.animation_data_create(); a.animation_data.action = akcja
                for t in a.animation_data.nla_tracks:
                    t.mute = True
        krok = sc.render.fps / sc.render.fps_base / FPS
        kl = np.arange(od, do + .01, krok); klatki = []
        for f in kl:
            sc.frame_set(int(f), subframe=float(f - int(f)))
            klatki.append([rozloz(m) for m in stan()])
        a = np.array(klatki, np.float32); ruch.append(a); nagl['klipN'].append(kn); nagl['klipK'].append(int(len(kl)))
    h = json.dumps(nagl, ensure_ascii=False).encode('utf-8')
    P, N, U, W, J = map(np.concatenate, (P, N, U, W, J))
    w8 = np.round(W * 255).astype(np.int32); w8[:, 0] += 255 - w8.sum(1)
    dane_b = b'R1P2' + struct.pack('<I', len(h)) + h + np.array(wz, '<f4').tobytes() + P.astype('<f4').tobytes() + N.astype('<f4').tobytes() + U.astype('<f4').tobytes() + \
        w8.astype('u1').tobytes() + J.astype('<u2').tobytes() + b''.join(t.astype('<i4').tobytes() for t in T) + b''.join(a.tobytes() for a in ruch)
    plik = OUT / (''.join(c if c.isalnum() else '_' for c in nazwa) + '.postac')
    plik.write_bytes(gzip.compress(dane_b, 5))
    ru = [round(float(np.abs(a - a[:1])[:, :, :7].max()), 3) for a in ruch]
    print(f"P {nazwa}: kości={len(kosci)} trójkąty={sum(len(t) for t in T)} klipy={list(zip(nagl['klipN'], nagl['klipK']))} ruch={ru} wysokość={nagl['wysokosc'] / K:.2f} m KB={plik.stat().st_size // 1024}", flush=True)
    return plik


if __name__ == '__main__':
    if '--glb' in arg:
        g, nazwa = arg[arg.index('--glb') + 1:][:2]
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=g)
        mats = []
        def wm(m):
            n = m.name if m else ''
            if n not in mats:
                mats.append(n)
            return mats.index(n)
        ob = list(bpy.context.scene.objects)
        ark = next(o for o in ob if o.type == 'ARMATURE')
        ob = [ark] + [o for o in ob if o.type == 'MESH' and any(m.type == 'ARMATURE' for m in o.modifiers)]
        kl = [(a.name, a.frame_range[0], a.frame_range[1], a) for a in D.actions]
        eksport(nazwa, ob, kl, wm)
        print('P MATERIAŁY', mats)
        sys.exit(0)
    ex = {}
    src = (Path(__file__).resolve().parent / 'eksport_a.py').read_text(encoding='utf-8')
    exec(compile(src[:src.index("nazwa, scena, lista = wybierz()")], 'eksport_a.py', 'exec'), ex)   # te same materiały i tekstury co miasto
    maty, ids = [], {}

    def wm(m):
        if not m:
            raise RuntimeError('postać bez materiału')
        if m.name_full not in ids:
            ids[m.name_full] = len(maty); maty.append(ex['opis_materialu'](m))
        return ids[m.name_full]
    lista = [k for k in D.collections if postac(k.name) and not k.name.endswith(('.001', '.002'))]
    # tylko postacie w scenie: jedna klatka liczy się wtedy ułamek sekundy
    sc = D.scenes.new('postacie'); bpy.context.window.scene = sc
    zr = max((s for s in D.scenes if s is not sc and not s.name.startswith('Rozmowy')), key=lambda s: len(s.objects))
    sc.render.fps, sc.render.fps_base = zr.render.fps, zr.render.fps_base
    for k in lista:
        sc.collection.children.link(k)
    bpy.context.view_layer.update()
    ile = 0; bledy = []; spis = []
    for k in sorted(lista, key=lambda c: c.name):
        ob = list(k.all_objects); dn = {}
        for o in ob:
            for kk in ('Imię', 'Start', 'Koniec', 'Przywitanie', 'Klient', 'Odpowiedź', 'Kwestia klienta', 'Drużyna', 'Boks', 'Kolor'):
                if kk in o and isinstance(o[kk], (int, float, str)):
                    dn[kk] = o[kk]
        ak = [o.animation_data.action for o in ob if o.animation_data and o.animation_data.action]
        od = float(dn.get('Start', min((a.frame_range[0] for a in ak), default=1))); do = float(dn.get('Koniec', max((a.frame_range[1] for a in ak), default=od)))
        do = min(do, od + 60 * sc.render.fps)
        try:
            f = eksport(k.name, ob, [('ruch', od, do, None)], wm, dn); ile += 1; spis.append(f.name)
        except Exception as e:
            bledy.append([k.name, str(e)]); print('P BŁĄD', k.name, e, flush=True)
    (OUT / 'materialy.json').write_text(json.dumps({'materialy': maty, 'bledy': bledy, 'postacie': spis}, ensure_ascii=False), encoding='utf-8')
    print(f'P RAZEM {Path(D.filepath).name}: postaci={ile} błędów={len(bledy)}')
    if bledy:
        sys.exit(3)
