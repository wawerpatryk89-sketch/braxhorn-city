#!/usr/bin/env python3
"""OBÓZ — film mimiki v2 do akceptacji właściciela: Blender (Cycles, CPU) renderuje głowę z teksturą postaci, z kształtami
JawOpen i Blink takimi jak w grze; usta idą za głośnością nagranych kwestii (jak BraxObozTwarzRuch: rms·6, 9/s).

  BRAX_ARENA_SOURCE=<…/SourceData> python3 film2.py BRAX out.mp4 [--kwestie "TEKST|TEKST"] [--klatki 0-60] [--sila 0.6]
Wymaga modułu bpy (Blender jako moduł Pythona) i ffmpeg.
"""
import argparse
import json
import os
import subprocess
import sys
import tempfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np  # noqa: E402

FPS = 24


def dane(kto):
    import postacie2 as B2
    import podglad as T
    par = json.loads(json.dumps(getattr(B2, kto)))
    p, tex, P, UV, N, sw, tw = B2.zbuduj(kto, par)
    c = np.array(par['srodek_twarzy'], float)
    # skóra: tylko głowa (szybciej), rozłożona na trójkąty
    g = np.repeat(np.linalg.norm(tw.P.reshape(-1, 3, 3).mean(1) - c, axis=1) < .3, 3)
    skora = dict(V=tw.P[g], UV=tw.UV[g], N=tw.N[g], jaw=tw.d_jaw[g], blink=np.zeros_like(tw.P[g]))
    wargi = []
    for W in tw.wargi:
        tri = W['tri']
        V0 = W['V0'][tri].reshape(-1, 3)
        dj = ((W['V1'] - W['V0']) + tw.obrot(W['V1'], W['w']))[tri].reshape(-1, 3)
        wargi.append(dict(V=V0, UV=W['UV'][tri].reshape(-1, 2), jaw=dj))
    dod = []

    def warstwa(D, kol_v, blink=None):
        tri = D['tri']
        V = D['V'][tri].reshape(-1, 3)
        dj = D.get('d', np.zeros_like(D['V']))[tri].reshape(-1, 3) if blink is None else np.zeros_like(V)
        db = blink[tri].reshape(-1, 3) if blink is not None else np.zeros_like(V)
        K = kol_v[tri].reshape(-1, 3) if np.ndim(kol_v) == 2 else np.broadcast_to(np.asarray(kol_v, float), V.shape)
        dod.append(dict(V=V, K=np.asarray(K, float), jaw=dj, blink=db))

    for D in (tw.jama, tw.jezyk, tw.zeby, *tw.dziasla):
        warstwa(D, D['kol'])
    for pw in tw.powieki:
        kol = pw['kolor'][None, :] * pw['ciemn'][:, None]
        warstwa(dict(V=pw['V'], tri=pw['tri']), kol, blink=pw['d'])
    for Z in tw.zrenice:
        warstwa(dict(V=Z['V'], tri=Z['tri'], d=np.zeros_like(Z['V'])), Z['kol'])
    return par, T.SRC + kto + '/color.png', skora, wargi, dod, c


def obwiednia(wav, n_klatek, sila):
    import soundfile as sf
    a, sr = sf.read(wav)
    if a.ndim > 1:
        a = a.mean(1)
    otw, wyn = 0.0, []
    for k in range(n_klatek):
        t = k / FPS
        s = a[int(t * sr): int(t * sr) + 1024]
        cel = min(1.0, np.sqrt((s ** 2).mean()) * 6) if len(s) else 0.0
        krok = 9.0 / FPS
        otw = min(otw + krok, cel * sila) if cel * sila > otw else max(otw - krok, cel * sila)
        wyn.append(otw)
    return wyn


def scena(kto, out, kwestie, zakres, sila, wav=None, krotki=False):
    import bpy
    par, tex_path, skora, wargi, dod, c = dane(kto)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene

    def obiekt(nazwa, V, UV=None, N=None, K=None, jaw=None, blink=None, mat=None):
        me = bpy.data.meshes.new(nazwa)
        n = len(V)
        me.from_pydata(V.tolist(), [], [(i, i + 1, i + 2) for i in range(0, n, 3)])
        if UV is not None:
            uv = me.uv_layers.new(name='UV')
            uv.data.foreach_set('uv', np.asarray(UV, np.float32).ravel())
        if K is not None:
            ca = me.color_attributes.new('kol', 'BYTE_COLOR', 'CORNER')
            k4 = np.c_[np.clip(np.asarray(K) / 255.0, 0, 1), np.ones(n)]
            # BYTE_COLOR przechowuje sRGB; foreach_set przyjmuje wartości liniowe → odwrotność sRGB
            lin = np.where(k4[:, :3] <= .04045, k4[:, :3] / 12.92, ((k4[:, :3] + .055) / 1.055) ** 2.4)
            ca.data.foreach_set('color', np.c_[lin, np.ones(n)].astype(np.float32).ravel())
        me.polygons.foreach_set('use_smooth', [True] * (n // 3))
        if N is not None:
            me.normals_split_custom_set_from_vertices(np.asarray(N).tolist())
        ob = bpy.data.objects.new(nazwa, me)
        sc.collection.objects.link(ob)
        if mat:
            me.materials.append(mat)
        ob.shape_key_add(name='Basis')
        for nazwa_k, d in (('JawOpen', jaw), ('Blink', blink)):
            k = ob.shape_key_add(name=nazwa_k)
            dd = np.zeros_like(V) if d is None else d
            k.data.foreach_set('co', (V + dd).astype(np.float32).ravel())
        return ob

    img = bpy.data.images.load(tex_path)
    m_sk = bpy.data.materials.new('skora'); m_sk.use_nodes = True
    nt = m_sk.node_tree; b = nt.nodes['Principled BSDF']
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = img
    nt.links.new(t.outputs['Color'], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = .78
    b.inputs['Specular IOR Level'].default_value = .25
    m_wa = m_sk.copy(); m_wa.name = 'wargi'
    bw = m_wa.node_tree.nodes['Principled BSDF']
    mix = m_wa.node_tree.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'
    mix.inputs['Factor'].default_value = 1.0; mix.inputs[7].default_value = (.5, .45, .45, 1)
    tw_ = m_wa.node_tree.nodes['Image Texture']
    m_wa.node_tree.links.new(tw_.outputs['Color'], mix.inputs[6]); m_wa.node_tree.links.new(mix.outputs[2], bw.inputs['Base Color'])
    m_d = bpy.data.materials.new('dodatki'); m_d.use_nodes = True
    bd = m_d.node_tree.nodes['Principled BSDF']
    at = m_d.node_tree.nodes.new('ShaderNodeVertexColor'); at.layer_name = 'kol'
    m_d.node_tree.links.new(at.outputs['Color'], bd.inputs['Base Color'])
    bd.inputs['Roughness'].default_value = .45
    bd.inputs['Specular IOR Level'].default_value = .35

    obs = [obiekt('skora', skora['V'], UV=skora['UV'], N=skora['N'], jaw=skora['jaw'], mat=m_sk)]
    for i, W in enumerate(wargi):
        obs.append(obiekt('warga%d' % i, W['V'], UV=W['UV'], jaw=W['jaw'], mat=m_wa))
    for i, D in enumerate(dod):
        obs.append(obiekt('dod%d' % i, D['V'], K=D['K'], jaw=D['jaw'], blink=D['blink'], mat=m_d))

    # światło: kluczowe z góry z przodu, wypełniające z boku, kontra
    for nazwa, poz, moc, kol in (('klucz', (1.2, .9, .7), 4.0, (1, .97, .92)), ('wyp', (.8, .1, -1.2), 1.4, (.85, .9, 1)),
                                  ('kontra', (-1, .8, .3), 2.0, (1, 1, 1))):
        L = bpy.data.lights.new(nazwa, 'SUN'); L.energy = moc; L.color = kol
        o = bpy.data.objects.new(nazwa, L); sc.collection.objects.link(o)
        d = -np.array(poz, float); d /= np.linalg.norm(d)
        o.rotation_mode = 'QUATERNION'
        o.rotation_quaternion = _kwaternion_z(d)
    sc.world = bpy.data.worlds.new('swiat'); sc.world.use_nodes = True
    sc.world.node_tree.nodes['Background'].inputs['Color'].default_value = (.32, .33, .35, 1)
    sc.world.node_tree.nodes['Background'].inputs['Strength'].default_value = .55

    cam = bpy.data.cameras.new('kam'); cam.lens = 72
    ko = bpy.data.objects.new('kam', cam); sc.collection.objects.link(ko); sc.camera = ko
    ko.rotation_mode = 'QUATERNION'

    # oś czasu: ujęcia (kamera, kwestie, mrugnięcia, otwarcie szerokie)
    import soundfile as sf
    glosy = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'unity-city', 'Assets', 'Oboz', 'Glosy')
    spis = {e['tekst']: e['plik'] for e in json.load(open(os.path.join(glosy, kto, 'spis.json'), encoding='utf-8'))['pozycje']}
    sr = 24000
    plan = [('przod', [.62, .02, 0], 4.2, kwestie[0]), ('34', [.45, .06, .42], 4.2, kwestie[1]),
            ('bok', [.08, .03, .62], 3.6, kwestie[2] if len(kwestie) > 2 else None), ('zblizenie', [.5, .1, .12], 3.6, None)]
    if krotki:                            # próbka głosu: przód i 3/4, trzy kwestie
        plan = [('przod', [.62, .02, 0], 4.0, kwestie[0]), ('34', [.45, .06, .42], 3.4, kwestie[1]),
                ('przod', [.62, .02, 0], 4.6, kwestie[2] if len(kwestie) > 2 else None)]
    pliki = dict(zip(kwestie, wav)) if wav else {}
    audio = np.zeros(int(sum(p[2] for p in plan) * sr) + sr)
    klatki = []                           # (ujęcie, oko, jaw, blink)
    t0 = 0.0
    for nazwa, oko, dl, tekst in plan:
        n = int(dl * FPS)
        if tekst:
            a, s_ = sf.read(pliki[tekst] if tekst in pliki else os.path.join(glosy, spis[tekst]))
            a = a if a.ndim == 1 else a.mean(1)
            i0 = int((t0 + .45) * sr)
            audio[i0:i0 + len(a)] += a[:len(audio) - i0]
        klatki += [(nazwa, oko, k) for k in range(n)]
        t0 += dl
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, 'g.wav')
        sf.write(wav, audio.astype(np.float32), sr)
        env = obwiednia(wav, len(klatki), sila)
        # zbliżenie: powolne pełne otwarcie i zamknięcie (pokaz zębów)
        jaw = []
        for i, (nazwa, oko, k) in enumerate(klatki):
            if nazwa == 'zblizenie':
                n = int(3.6 * FPS)
                jaw.append(float(np.sin(np.pi * min(k / (n * .8), 1)) ** 1.3))
            else:
                jaw.append(env[i])
        blink = np.zeros(len(klatki))
        for t_b in ((2.6, 6.9, 10.2) if not krotki else (2.4, 6.2, 9.6)):
            for i in range(len(klatki)):
                dt = i / FPS - t_b
                if 0 <= dt < .08:
                    blink[i] = dt / .08
                elif .08 <= dt < .14:
                    blink[i] = 1
                elif .14 <= dt < .28:
                    blink[i] = 1 - (dt - .14) / .14
        sc.render.engine = 'CYCLES'
        sc.cycles.device = 'CPU'; sc.cycles.samples = 14; sc.cycles.use_denoising = True
        try:
            sc.cycles.denoiser = 'OPENIMAGEDENOISE'
        except Exception:  # noqa: BLE001
            pass
        sc.render.resolution_x, sc.render.resolution_y = 480, 540
        sc.render.image_settings.file_format = 'PNG'
        sc.view_settings.view_transform = 'Standard'
        a_, b_ = zakres if zakres else (0, len(klatki))
        for i in range(a_, min(b_, len(klatki))):
            nazwa, oko, k = klatki[i]
            cel = c + (np.array([0, -.035, 0]) if nazwa == 'zblizenie' else np.array([.015, -.015, 0]))
            pos = cel + np.array(oko) * (.6 if nazwa == 'zblizenie' else 1)
            ko.location = pos.tolist()
            d = cel - pos; d /= np.linalg.norm(d)
            ko.rotation_quaternion = _kwaternion_z(d)
            for ob in obs:
                ob.data.shape_keys.key_blocks['JawOpen'].value = jaw[i]
                ob.data.shape_keys.key_blocks['Blink'].value = blink[i]
            sc.render.filepath = os.path.join(tmp, 'k%04d.png' % i)
            bpy.ops.render.render(write_still=True)
            print('klatka', i, '/', len(klatki), flush=True)
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', str(FPS), '-start_number', str(a_), '-i',
                        os.path.join(tmp, 'k%04d.png'), '-ss', str(a_ / FPS), '-i', wav, '-shortest', '-c:v', 'libx264', '-preset',
                        'veryfast', '-crf', '20', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '96k', out], check=True)
    print('zapisano', out)


def _kwaternion_z(d):
    """Obrót, który kieruje oś −Z obiektu (kamera/światło w Blenderze) w kierunek d; góra ≈ +Y świata postaci."""
    from mathutils import Matrix
    f = np.asarray(d, float); f /= np.linalg.norm(f)
    gora = np.array([0., 1., 0.]) if abs(f[1]) < .95 else np.array([1., 0., 0.])
    r = np.cross(f, gora); r /= np.linalg.norm(r)
    u = np.cross(r, f)
    M = Matrix(((r[0], u[0], -f[0]), (r[1], u[1], -f[1]), (r[2], u[2], -f[2])))
    return M.to_quaternion()


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    ap.add_argument('kto'); ap.add_argument('out')
    ap.add_argument('--kwestie', default='')
    ap.add_argument('--klatki', default='')
    ap.add_argument('--sila', type=float, default=1.0)
    ap.add_argument('--wav', default='', help='pliki nagrań kwestii (|), zamiast nagrań z Assets/Oboz/Glosy')
    ap.add_argument('--krotki', action='store_true')
    a = ap.parse_args()
    kw = [k for k in a.kwestie.split('|') if k] or ['GOTOWA NA LEKCJĘ, NYXA?', 'MÓWIŁEM, ŻE TO MÓJ DZIEŃ.', 'JASNE, TRENERZE!']
    zk = tuple(int(x) for x in a.klatki.split('-')) if a.klatki else None
    scena(a.kto, a.out, kw, zk, a.sila, [w for w in a.wav.split('|') if w] or None, a.krotki)
