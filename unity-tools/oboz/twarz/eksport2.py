#!/usr/bin/env python3
"""OBÓZ — mimika v2 do gry (schemat 2): dane twarzy z twarz_rig2 w układzie siatki Unity (ObozArenaImport: x, y, −z,
ta sama kolejność wierzchołków, siatka bez indeksów: trójkąt t = wierzchołki 3t..3t+2).

Schemat 2 = schemat 1 (jaw_*, dod_* — dodatki w osobnej podsiatce z atlasem kolorów) +
  skora_usun            — trójkąty bazy przecinające linię warg (zastąpione podzielonymi),
  skora_v/n/uv/kosc/jaw/blink/tri — nowe trójkąty skóry (podzielone na linii warg + grubość warg) w podsiatce skóry,
                          z UV tekstury postaci i wagami kości skopiowanymi z najbliższego wierzchołka trójkąta źródłowego.
  BRAX_ARENA_SOURCE=<…/SourceData> python3 eksport2.py BRAX       # zapis twarz_BRAX.json
  python3 eksport2.py BRAX --sprawdz                               # czy plik w repo = wynik generatora
"""
import hashlib
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np  # noqa: E402
import podglad as T  # noqa: E402
import postacie2 as B2  # noqa: E402
from eksport import MODEL_SHA, r, zapisz, TU  # noqa: E402,F401


def normalne_wierzcholkow(V, tri):
    n = np.zeros_like(V)
    f = np.cross(V[tri[:, 1]] - V[tri[:, 0]], V[tri[:, 2]] - V[tri[:, 0]])
    for k in range(3):
        np.add.at(n, tri[:, k], f)
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)


def eksport2(kto):
    sha = hashlib.sha256(open(T.SRC + kto + '/model.bytes', 'rb').read()).hexdigest()
    if sha != MODEL_SHA[kto]:
        raise SystemExit(kto + ": model.bytes inny niż v271 obozu (" + sha[:12] + ")")
    par = json.loads(json.dumps(getattr(B2, kto)))
    p, tex, P0, UV0, N0, sw, tw = B2.zbuduj(kto, par)
    S = T.macierze_skory(p, sw)
    Sinv = np.linalg.inv(S)
    me = p.model['meshes'][0]
    Lok = np.array(me['attributes']['position']['array'], dtype=np.float64).reshape(-1, 3)
    blad = np.abs(np.einsum('vij,vj->vi', S[:, :3, :3], Lok) + S[:, :3, 3] - P0).max()
    if blad > 1e-4:
        raise SystemExit(kto + ": niespójne skórowanie spoczynku (" + str(blad) + ")")

    def do_unity(v):
        v = np.asarray(v, float).copy(); v[..., 2] *= -1; return v

    def lok(k, v):          # punkt świata → lokalny siatki (wagi z wierzchołka k)
        return np.einsum('vij,vj->vi', Sinv[k, :3, :3], v) + Sinv[k, :3, 3]

    def kier(k, v):
        return np.einsum('vij,vj->vi', Sinv[k, :3, :3], v)

    # --- skóra: pozostałe trójkąty bazy (indeksy oryginalne) i podzielone ---
    zost = tw.zostale
    baza = (np.nonzero(zost)[0][:, None] * 3 + np.arange(3)).ravel()
    nb = len(baza)
    d_b = tw.d_jaw[:nb]
    ruch = np.linalg.norm(d_b, axis=1) > 1e-5
    ix = baza[ruch]
    jaw_d = do_unity(kier(ix, d_b[ruch]))

    from scipy.spatial import cKDTree
    drzewo = cKDTree(P0)
    SV, SN, SU, SK, SJ, SB, ST = [], [], [], [], [], [], []

    def skora(Vw, Nw, Uw, kos, dj, db, tri, obie=False):
        o = len(SV)
        Vw = np.asarray(Vw, float)
        SV.extend(lok(kos, Vw)); SN.extend(kier(kos, Nw)); SU.extend(Uw); SK.extend(int(k) for k in kos)
        SJ.extend(kier(kos, dj)); SB.extend(kier(kos, db))
        for a, b, c in tri:                # z → −z odwraca kolejność (jak ObozArenaImport): przód zostaje przodem
            ST.extend([o + a, o + c, o + b])
        if obie:                          # druga strona (wnętrze warg widać od środka pyska)
            o2 = len(SV)
            SV.extend(lok(kos, Vw)); SN.extend(kier(kos, -np.asarray(Nw))); SU.extend(Uw); SK.extend(int(k) for k in kos)
            SJ.extend(kier(kos, dj)); SB.extend(kier(kos, db))
            for a, b, c in tri:
                ST.extend([o2 + a, o2 + b, o2 + c])

    # podzielone trójkąty: wagi z najbliższego z 3 wierzchołków trójkąta źródłowego
    nowe = len(tw.P) - nb
    if nowe:
        Vn = tw.P[nb:]; Nn = tw.N[nb:]; Un = tw.UV[nb:]; Dn = tw.d_jaw[nb:]
        zr = np.repeat(tw.usuniete, 9)                       # 3 nowe trójkąty × 3 wierzchołki na trójkąt bazy
        kand = zr[:, None] * 3 + np.arange(3)
        odl = np.linalg.norm(P0[kand] - Vn[:, None, :], axis=2)
        kos = kand[np.arange(len(Vn)), odl.argmin(1)]
        skora(Vn, Nn, Un, kos, Dn, np.zeros_like(Dn), np.arange(nowe).reshape(-1, 3))
    # grubość warg: pas skóry (tekstura linii warg), rozkłada się z otwarciem
    for W in tw.wargi:
        V0, V1 = W['V0'], W['V1']
        dj = (V1 - V0) + tw.obrot(V1, W['w'])
        kos = drzewo.query(V0)[1]
        Nw = normalne_wierzcholkow(V1 + tw.obrot(V1, W['w']), W['tri'])
        skora(V0, Nw, W['UV'], kos, dj, np.zeros_like(dj), W['tri'], obie=True)

    # --- dodatki (osobna podsiatka, atlas kolorów) ---
    atlas = []

    def kolor_ix(c):
        c = tuple(int(round(min(max(x, 0), 255))) for x in c)
        if c not in atlas:
            atlas.append(c)
        return atlas.index(c)

    V, Nd, UVa, K, Dj, Db, TR = [], [], [], [], [], [], []

    def dodaj(Vw, tri, kol_tri, dj, db, gladkie=True, strona=None):
        """strona=None: obie strony; strona=(punkty, +1/−1): jedna strona, normalna od (+1) / do (−1) punktu odniesienia
        danego wierzchołka (zęby: od środka zęba; jama: do środka pyska) — połowa wierzchołków."""
        Vw = np.asarray(Vw, float); dj = np.asarray(dj, float); db = np.asarray(db, float); tri = np.asarray(tri, int).copy()
        if strona is not None:
            ref, zn = strona
            ref = np.broadcast_to(np.asarray(ref, float), Vw.shape)
            f = np.cross(Vw[tri[:, 1]] - Vw[tri[:, 0]], Vw[tri[:, 2]] - Vw[tri[:, 0]])
            c = Vw[tri].mean(1) - ref[tri[:, 0]]
            zle = (f * c).sum(1) * zn < 0
            tri[zle] = tri[zle][:, [0, 2, 1]]
        kos = drzewo.query(Vw)[1]
        Vn = Vw + dj + db
        nv = normalne_wierzcholkow(Vn, tri) if gladkie else None
        for t, (a, b, c) in enumerate(tri):
            pa, pb, pc = Vn[a], Vn[b], Vn[c]
            nf = np.cross(pb - pa, pc - pa); ln = np.linalg.norm(nf)
            if ln < 1e-14 and not gladkie:
                continue
            nf = nf / max(ln, 1e-14)
            ci = kolor_ix(kol_tri[t])
            for strona_ in ((1, -1) if strona is None else (1,)):
                o = len(V)
                for idx in (a, b, c):
                    k = kos[idx]
                    nn = nv[idx] if gladkie else nf
                    V.append(Sinv[k] @ np.r_[Vw[idx], 1.0])
                    Nd.append(Sinv[k, :3, :3] @ (nn * strona_))
                    UVa.append(ci); K.append(int(k))
                    Dj.append(Sinv[k, :3, :3] @ dj[idx]); Db.append(Sinv[k, :3, :3] @ db[idx])
                TR.extend([o, o + 2, o + 1] if strona_ > 0 else [o, o + 1, o + 2])      # z → −z: kolejność odwrócona

    q = par['usta']
    srodek_pyska = np.array([(q['os_x'] + q['gardlo'][0]) / 2, (q['gardlo'][1] + q['gardlo'][2]) / 2, 0.])
    J = tw.jama
    dodaj(J['V'], J['tri'], J['kol'][J['tri']].mean(1), J['d'], np.zeros_like(J['V']), strona=(srodek_pyska, -1))
    Z = tw.zeby
    dodaj(Z['V'], Z['tri'], Z['kol'][Z['tri']].mean(1), Z['d'], np.zeros_like(Z['V']), strona=(Z['srodki'], 1))
    dodaj(tw.jezyk['V'], tw.jezyk['tri'], tw.jezyk['kol'][tw.jezyk['tri']].mean(1), tw.jezyk['d'], np.zeros_like(tw.jezyk['V']))
    for D in tw.dziasla:                                     # wałek: jedna strona, na zewnątrz od osi wałka
        dodaj(D['V'], D['tri'], D['kol'][D['tri']].mean(1), D['d'], np.zeros_like(D['V']), strona=(D['srodki'], 1))
    for pw in tw.powieki:                                    # powieki v1 (kolor skóry z pierścienia wokół oka)
        kol = [pw['kolor'] * pw['ciemn'][t].mean() for t in pw['tri']]
        dodaj(pw['V'], pw['tri'], kol, np.zeros_like(pw['V']), pw['d'], gladkie=False)
    for Z, o in zip(tw.zrenice, [o for o in par['oczy'] for _ in (0, 1)]):   # źrenica i odblask: jedna strona, na zewnątrz oka
        ref = np.array(o['srodek'], float) - np.array(o['normalna'], float) * .02
        dodaj(Z['V'], Z['tri'], [Z['kol']] * len(Z['tri']), np.zeros_like(Z['V']), np.zeros_like(Z['V']), strona=(ref, 1))
    V = np.array(V)[:, :3]; Nd = np.array(Nd); Nd /= np.maximum(np.linalg.norm(Nd, axis=1, keepdims=True), 1e-9)
    n_at = len(atlas)
    uv = np.c_[(np.array(UVa) + .5) / n_at, np.full(len(UVa), .5)]
    SN_ = np.array(SN); SN_ /= np.maximum(np.linalg.norm(SN_, axis=1, keepdims=True), 1e-9)
    rng = np.random.default_rng(1)
    probki = sorted(rng.choice(len(Lok), 12, replace=False).tolist())
    return {
        "schema": 2,
        "kto": kto,
        "zrodlo": "Arena v271 SourceData/" + kto + "/model.bytes sha256 " + sha,
        "generator": "unity-tools/oboz/twarz/eksport2.py (twarz_rig2, postacie2)",
        "wierzcholki": int(len(Lok)),
        "probki_i": probki,
        "probki_v": r(do_unity(Lok[probki])),
        "jaw_i": [int(i) for i in ix],
        "jaw_d": r(jaw_d),
        "skora_usun": [int(t) for t in tw.usuniete],
        "skora_v": r(do_unity(np.array(SV))),
        "skora_n": r(do_unity(SN_), 4),
        "skora_uv": r(np.array(SU), 6),
        "skora_kosc": SK,
        "skora_jaw": r(do_unity(np.array(SJ))),
        "skora_blink": r(do_unity(np.array(SB))),
        "skora_tri": [int(i) for i in ST],
        "dod_v": r(do_unity(V)),
        "dod_n": r(do_unity(Nd), 4),
        "dod_uv": r(uv, 6),
        "dod_kosc": K,
        "dod_jaw": r(do_unity(np.array(Dj))),
        "dod_blink": r(do_unity(np.array(Db))),
        "dod_tri": [int(i) for i in TR],
        "atlas": [int(x) for c in atlas for x in c],
        "otwarcie_mm": round(float(np.linalg.norm(tw.d_jaw, axis=1).max() * 1000), 1),
        "skora_ruchoma": int(ruch.sum()),
    }


if __name__ == '__main__':
    for kto in [a for a in sys.argv[1:] if not a.startswith('--')] or ['BRAX']:
        w = eksport2(kto)
        if '--sprawdz' in sys.argv:
            stary = json.load(open(os.path.join(TU, 'twarz_' + kto + '.json'), encoding='utf-8'))
            print(kto, 'ZGODNY' if stary == json.loads(json.dumps(w)) else 'NIEAKTUALNY')
        else:
            s = zapisz(kto, w)
            print(kto, '→', os.path.relpath(s, TU), os.path.getsize(s), 'B; skóra: usunięte', len(w['skora_usun']), 'nowe wierzch.',
                  len(w['skora_kosc']), '; dodatki', len(w['dod_kosc']), 'wierzch.; atlas', len(w['atlas']) // 3, '; otwarcie', w['otwarcie_mm'], 'mm')
