#!/usr/bin/env python3
"""OBÓZ — mimika Braxa i Nyxy na geometrii (właściciel 2.12.2026: „mimika twarzy, rozmowa” jak u trenera od GPT).

Z prywatnego eksportu Areny v271 (model.bytes — ten sam, który obóz importuje; sumy w arena_fighters.py) liczy dane twarzy
do gry w układzie siatki Unity (ObozArenaImport: x, y, −z; ta sama kolejność wierzchołków — siatka bez indeksów):
  JawOpen  — przesunięcia wierzchołków twarzy (żuchwa na zawiasie; rozcięcie tylko wzdłuż linii warg między kącikami),
  Blink    — powieki,
  dodatki  — wnętrze pyska, zęby górne/dolne, powieki: osobna podsiatka z kolorami z małego atlasu; wagi skóry
             kopiowane z najbliższego wierzchołka twarzy (porusza się razem z głową tak samo jak skóra obok).
Wynik: twarz_NYXA.json (w gicie; bez modelu — tylko przesunięcia i małe bryły dodatków). Brax od 2.12 (popołudnie):
eksport2.py, schemat 2 (podział trójkątów na linii warg, zęby po łuku, źrenice).

  BRAX_ARENA_SOURCE=<…/SourceData> python3 eksport.py            # oba
  python3 eksport.py --sprawdz                                    # czy pliki w repo = wynik generatora
"""
import hashlib
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np  # noqa: E402
import podglad as T  # noqa: E402
import postacie as B  # noqa: E402

TU = os.path.dirname(os.path.abspath(__file__))
MODEL_SHA = {"BRAX": "ab1ceb48d7a07b6b8d650e7e84a0d49c968eb3c653d147d5a8e389ecf7524b53",
             "NYXA": "7444361df644ad62fb6df8c7736bc802cf77aac15af5292f683fd3dc1f2f402a"}


def r(a, n=5):
    return [round(float(x), n) for x in np.asarray(a).ravel()]


def eksport(kto):
    sha = hashlib.sha256(open(T.SRC + kto + '/model.bytes', 'rb').read()).hexdigest()
    if sha != MODEL_SHA[kto]:
        raise SystemExit(kto + ": model.bytes inny niż v271 obozu (" + sha[:12] + ")")
    par = json.loads(json.dumps(getattr(B, kto)))   # kopia — zbuduj dopisuje szew/oczy
    p, tex, P, UV, sw, tw = B.zbuduj(kto, par)
    B.kolor_powiek(tw, tex)
    S = T.macierze_skory(p, sw)                    # świat = S · [lokalna, 1]
    Sinv = np.linalg.inv(S)
    me = p.model['meshes'][0]
    Lok = np.array(me['attributes']['position']['array'], dtype=np.float64).reshape(-1, 3)
    # kontrola: świat z macierzy = świat z skin()
    blad = np.abs(np.einsum('vij,vj->vi', S[:, :3, :3], Lok) + S[:, :3, 3] - P).max()
    if blad > 1e-4:
        raise SystemExit(kto + ": niespójne skórowanie spoczynku (" + str(blad) + ")")

    def do_unity(v):
        v = np.asarray(v, float).copy(); v[..., 2] *= -1; return v

    def d_lok(ix, d):
        return np.einsum('vij,vj->vi', Sinv[ix, :3, :3], d)

    # JawOpen na skórze
    ruch = np.linalg.norm(tw.d_jaw, axis=1) > 1e-5
    ix = np.nonzero(ruch)[0]
    jaw_d = do_unity(d_lok(ix, tw.d_jaw[ix]))
    # dodatki: wnętrze, zęby, powieki — każdy trójkąt w obie strony (osobne wierzchołki z odwróconą normalną)
    from scipy.spatial import cKDTree
    drzewo = cKDTree(P)
    atlas = []

    def kolor_ix(c):
        c = tuple(int(round(min(max(x, 0), 255))) for x in c)
        if c not in atlas:
            atlas.append(c)
        return atlas.index(c)

    V, Nn, UVa, K, Dj, Db, TR = [], [], [], [], [], [], []

    def dodaj(Vw, tri, kol_tri, dj, db):
        Vw = np.asarray(Vw, float); dj = np.asarray(dj, float); db = np.asarray(db, float)
        kos = drzewo.query(Vw + dj * .0)[1]
        for t, (a, b, c) in enumerate(tri):
            Vn = Vw + dj + db                       # normalna ze stanu odkształconego (zwinięta powieka ma zerowe pole)
            pa, pb, pc = Vn[a], Vn[b], Vn[c]
            n = np.cross(pb - pa, pc - pa); ln = np.linalg.norm(n)
            if ln < 1e-12:
                continue
            n /= ln
            ci = kolor_ix(kol_tri[t])
            for strona in (1, -1):
                o = len(V)
                for idx in (a, b, c):
                    k = kos[idx]
                    V.append(Sinv[k] @ np.r_[Vw[idx], 1.0])
                    Nn.append(Sinv[k, :3, :3] @ (n * strona))
                    UVa.append(ci); K.append(int(k))
                    Dj.append(Sinv[k, :3, :3] @ dj[idx]); Db.append(Sinv[k, :3, :3] @ db[idx])
                TR.extend([o, o + 1, o + 2] if strona > 0 else [o, o + 2, o + 1])

    J = tw.jama
    dodaj(J['V'], J['tri'], J['kol'][J['tri']].mean(1), J['d'], np.zeros_like(J['V']))
    Z = tw.zeby
    dodaj(Z['V'], Z['tri'], [Z['kol']] * len(Z['tri']), Z['d'], np.zeros_like(Z['V']))
    for pw in tw.powieki:
        kol = [pw['kolor'] * pw['ciemn'][t].mean() for t in pw['tri']]
        dodaj(pw['V'], pw['tri'], kol, np.zeros_like(pw['V']), pw['d'])
    V = np.array(V)[:, :3]; Nn = np.array(Nn); Nn /= np.maximum(np.linalg.norm(Nn, axis=1, keepdims=True), 1e-9)
    n_at = len(atlas)
    uv = np.c_[(np.array(UVa) + .5) / n_at, np.full(len(UVa), .5)]
    rng = np.random.default_rng(1)
    probki = sorted(rng.choice(len(Lok), 12, replace=False).tolist())
    q = par['usta']
    # płaska postać (JsonUtility w Unity: bez zagnieżdżonych tablic)
    wynik = {
        "schema": 1,
        "kto": kto,
        "zrodlo": "Arena v271 SourceData/" + kto + "/model.bytes sha256 " + sha,
        "generator": "unity-tools/oboz/twarz/eksport.py",
        "wierzcholki": int(len(Lok)),
        "probki_i": probki,
        "probki_v": r(do_unity(Lok[probki])),
        "jaw_i": [int(i) for i in ix],
        "jaw_d": r(jaw_d),
        "dod_v": r(do_unity(V)),
        "dod_n": r(do_unity(Nn), 4),
        "dod_uv": r(uv, 6),
        "dod_kosc": K,
        "dod_jaw": r(do_unity(np.array(Dj))),
        "dod_blink": r(do_unity(np.array(Db))),
        "dod_tri": TR,
        "atlas": [int(x) for c in atlas for x in c],
        "otwarcie_mm": round(float(np.linalg.norm(tw.d_jaw, axis=1).max() * 1000), 1),
        "skora_ruchoma": int(ruch.sum()),
    }
    return wynik


def zapisz(kto, wynik):
    sciezka = os.path.join(TU, 'twarz_' + kto + '.json')
    with open(sciezka, 'w', encoding='utf-8') as f:
        json.dump(wynik, f, ensure_ascii=False, separators=(',', ':'))
        f.write('\n')
    return sciezka


if __name__ == '__main__':
    kto_lista = [a for a in sys.argv[1:] if not a.startswith('--')] or ['NYXA']     # Brax: eksport2.py (schemat 2)
    for kto in kto_lista:
        w = eksport(kto)
        if '--sprawdz' in sys.argv:
            stary = json.load(open(os.path.join(TU, 'twarz_' + kto + '.json'), encoding='utf-8'))
            print(kto, 'ZGODNY' if stary == json.loads(json.dumps(w)) else 'NIEAKTUALNY')
        else:
            s = zapisz(kto, w)
            print(kto, '→', os.path.relpath(s, TU), os.path.getsize(s), 'B;', 'skóra', w['skora_ruchoma'],
                  'dodatki', len(w['dod_kosc']), 'wierzch.;', 'atlas', len(w['atlas']) // 3, 'kolorów; otwarcie', w['otwarcie_mm'], 'mm')
