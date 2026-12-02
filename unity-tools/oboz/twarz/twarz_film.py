#!/usr/bin/env python3
"""OBÓZ — film do akceptacji mimiki (właściciel 2.12.2026, 03:02: „mimikę twarzy i tak chcę widzieć wyrenderowane filmiki.
Tu.”). Prawdziwa siatka postaci Areny, jej prawdziwe ruchy z Areny (IDLE, PREFIGHT_TALK), a mimika liczona dokładnie
jak w grze (BraxMimikaOsiedla z main: mruganie co 2,3–6,5 s × odstęp, usta z obwiedni nagrania 50 Hz, żuchwa
i zaokrąglenie warg jako kształty siatki, fazy powiek i warg z atlasu Mimika.png po UV2).

    python3 twarz_film.py <SourceData/BRAX> <katalog z twarz.bin i Mimika.png> <głos.ogg> <osiedle_mowa.py z main> <wyjście>

Wyjście: statyczne.bin (UV, UV2), klatki/NNNN.bin (pozycje i normalne po skórze, z kształtami ust), os.json
(fazy powiek i ust na klatkę, kamera). Obraz robi twarz_film.html + twarz_film.js.
"""
from __future__ import annotations

import importlib.util
import json
import random
import struct
import subprocess
import sys
from pathlib import Path

import numpy as np

FPS = 24
PRZED, PO = 1.3, 1.5          # sekundy spokoju przed i po kwestii (mruganie, oddech)
PRZEJSCIE = .3                # płynne przejście IDLE ↔ PREFIGHT_TALK


def modul(sciezka, nazwa):
    spec = importlib.util.spec_from_file_location(nazwa, sciezka)
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m); return m


def obwiednia(mowa, ogg: Path) -> np.ndarray:
    pcm = subprocess.check_output(["ffmpeg", "-nostdin", "-v", "error", "-i", str(ogg), "-ac", "1", "-ar", "8000", "-f", "s16le", "-"])
    b = np.frombuffer(mowa.mouth_track(pcm), np.uint8).reshape(-1, 2).astype(np.float32)
    return b


def ruch_warg(env: np.ndarray, t: float) -> np.ndarray:
    """BraxMimikaOsiedla.RuchWarg: indeks = czas × 50, liniowo między klatkami, /255."""
    if t < 0: return np.zeros(2)
    indeks = t * 50.0; ost = len(env) - 1
    if indeks > ost: return np.zeros(2)
    i = int(indeks); j = min(i + 1, ost)
    return (env[i] + (env[j] - env[i]) * (indeks - i)) / 255.0


def kwaternion(v):
    return v / np.linalg.norm(v)


def lokal_v(p, akcja, t):
    sc, cz, w = p.akcja(akcja)
    t = t % cz[-1] if cz[-1] > 0 else 0
    k = int(np.searchsorted(cz, t, side="right") - 1); k = max(0, min(k, len(cz) - 2))
    u = 0 if cz[k + 1] == cz[k] else (t - cz[k]) / (cz[k + 1] - cz[k])
    a, b = w[k].astype(np.float64), w[k + 1].astype(np.float64)
    qb = b[:, 3:7] * np.sign(np.sum(a[:, 3:7] * b[:, 3:7], 1, keepdims=True))
    v = a + (np.concatenate([b[:, :3], qb, b[:, 7:]], 1) - a) * u
    v[:, 3:7] /= np.linalg.norm(v[:, 3:7], axis=1, keepdims=True)
    return sc, v


def macierze(p, arena_rig, sc, v):
    lok = [arena_rig.m4(n["matrix"]) for n in p.nodes]
    for j, s in enumerate(sc):
        if s in p.po_sciezce and not np.isnan(v[j, 0]):
            m = np.eye(4); m[:3, :3] = arena_rig.q2m(v[j, 3:7]) * v[j, 7:10][None, :]; m[:3, 3] = v[j, :3]
            lok[p.po_sciezce[s]] = m
    return p.swiat(lok)


def glowny(kat: Path, twarz: Path, glos: Path, mowa_py: Path, wyj: Path, odstep: float = .6, ziarno: int = 7, tylko_glowa: bool = False):
    sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tarcze"))
    import arena_rig
    mowa = modul(mowa_py, "osiedle_mowa_main")
    p = arena_rig.Postac(str(kat))
    me = [m for m in p.model["meshes"] if m["bones"]][0]; A = me["attributes"]
    P0 = np.array(A["position"]["array"], np.float64).reshape(-1, 3)
    N0 = np.array(A["normal"]["array"], np.float64).reshape(-1, 3)
    uv = np.array(A["uv"]["array"], np.float32).reshape(-1, 2)
    raw = (twarz / "twarz.bin").read_bytes(); assert raw[:4] == b"BXT1"
    n, = struct.unpack_from("<i", raw, 4); d = np.frombuffer(raw, "<f4", offset=8).reshape(n, 8)
    assert n == len(P0), "twarz.bin nie pasuje do siatki"
    uv2, jawL, rndL = d[:, :2], d[:, 2:5].astype(np.float64), d[:, 5:8].astype(np.float64)
    bind = arena_rig.m4(me["bindMatrix"])
    idx = np.concatenate([np.array(A["skinIndex"]["array"]).reshape(-1, 4), np.array(A["skinIndex2"]["array"]).reshape(-1, 4)], 1).astype(int)
    wag = np.concatenate([np.array(A["skinWeight"]["array"]).reshape(-1, 4), np.array(A["skinWeight2"]["array"]).reshape(-1, 4)], 1)
    wag = wag / np.maximum(wag.sum(1, keepdims=True), 1e-9)
    env = obwiednia(mowa, glos)
    dl_glosu = len(env) / 50.0
    calosc = PRZED + dl_glosu + PO; N = int(round(calosc * FPS))
    (wyj / "klatki").mkdir(parents=True, exist_ok=True)
    np.concatenate([uv, uv2], 1).astype("<f4").tofile(wyj / "statyczne.bin")
    # mimika jak BraxMimikaOsiedla.LateUpdate (te same stałe), deterministycznie
    # kierunek twarzy: przód z pozy spoczynkowej obrócony tak jak kość głowy w danej klatce (kamera patrzy w twarz,
    # a nie w bok — w pozach Areny postać stoi bokiem do przodu z pozy spoczynkowej)
    sw0 = p.swiat(p.lokal())
    przod0 = np.cross(p.pozycja(sw0, "LeftArm") - p.pozycja(sw0, "RightArm"), p.pozycja(sw0, "Neck") - p.pozycja(sw0, "Hips")); przod0 /= np.linalg.norm(przod0)
    R0 = sw0[p.i("Head")][:3, :3]; R0t = (R0 / np.linalg.norm(R0, axis=0, keepdims=True)).T
    def mat_q(R):
        R = R / np.linalg.norm(R, axis=0, keepdims=True); w = np.sqrt(max(0.0, 1 + R[0, 0] + R[1, 1] + R[2, 2])) / 2
        x = np.sqrt(max(0.0, 1 + R[0, 0] - R[1, 1] - R[2, 2])) / 2 * np.sign(R[2, 1] - R[1, 2] or 1)
        y = np.sqrt(max(0.0, 1 - R[0, 0] + R[1, 1] - R[2, 2])) / 2 * np.sign(R[0, 2] - R[2, 0] or 1)
        z = np.sqrt(max(0.0, 1 - R[0, 0] - R[1, 1] + R[2, 2])) / 2 * np.sign(R[1, 0] - R[0, 1] or 1)
        return np.array([x, y, z, w])
    rest_q = {nd["path"]: mat_q(arena_rig.m4(nd["matrix"])[:3, :3]) for nd in p.nodes}
    los = random.Random(ziarno); nastepne = .4 + los.random() * 3.6; poczatek = -10.0; usta = zaokr = 0.0
    os_klatek = []; glowa_srodek = None
    for k in range(N):
        t = k / FPS; dt = 1.0 / FPS
        if t >= nastepne:
            poczatek = t; nastepne = t + (2.3 + los.random() * 4.2) * max(.1, odstep)
        faza = t - poczatek
        powieki = (lambda x: x * x * (3 - 2 * x))(min(1, max(0, faza / .072))) if faza < .072 else 1 - (lambda x: x * x * (3 - 2 * x))(min(1, max(0, (faza - .084) / .12)))
        g = ruch_warg(env, t - PRZED)
        cel = g[0] * .78; szybkosc = 36 if cel > usta else 28
        usta += (cel - usta) * (1 - np.exp(-szybkosc * dt))
        zaokr += (g[1] * .69 - zaokr) * (1 - np.exp(-22 * dt))
        # ciało: IDLE, w czasie kwestii PREFIGHT_TALK (ruchy Areny), płynne przejścia
        mowi = PRZED - PRZEJSCIE <= t <= PRZED + dl_glosu + PRZEJSCIE
        sc1, v1 = lokal_v(p, "IDLE", t)
        sc2, v2 = lokal_v(p, "PREFIGHT_TALK", max(0.0, t - PRZED + PRZEJSCIE))
        a = min(1, max(0, (t - (PRZED - PRZEJSCIE)) / PRZEJSCIE)) * min(1, max(0, (PRZED + dl_glosu + PRZEJSCIE - t) / PRZEJSCIE))
        a = a * a * (3 - 2 * a)
        assert sc1 == sc2
        q2 = v2[:, 3:7] * np.sign(np.sum(v1[:, 3:7] * v2[:, 3:7], 1, keepdims=True))
        v = v1 + (np.concatenate([v2[:, :3], q2, v2[:, 7:]], 1) - v1) * a
        v[:, 3:7] /= np.linalg.norm(v[:, 3:7], axis=1, keepdims=True)
        if tylko_glowa:
            # ujęcie twarzy: ruch z Areny tylko na szyi i głowie, reszta w pozie spoczynkowej — rękawice nie zasłaniają pyska
            spocz = {nd["path"]: nd for nd in p.nodes}
            for j, s_ in enumerate(sc1):
                if not s_.endswith(("Neck", "Head")) and s_ in p.po_sciezce:
                    v[j] = np.nan
                elif s_ in p.po_sciezce:
                    # ruch głowy z Areny tylko w 40 % — bez ciała, które go równoważy, pełny obrót odwracał pysk od kamery
                    q0 = rest_q[s_]; q = v[j, 3:7] * np.sign(np.dot(v[j, 3:7], q0))
                    v[j, 3:7] = (q0 + (q - q0) * .4) / np.linalg.norm(q0 + (q - q0) * .4)
        sw = macierze(p, arena_rig, sc1, v)
        K = np.stack([sw[b] @ arena_rig.m4(inv) for b, inv in zip(me["bones"], me["inverses"])])
        Pm = P0 + usta * jawL + zaokr * rndL
        Sk = np.einsum("vk,vkij->vij", wag, K[idx])
        Pw = np.einsum("vij,vj->vi", Sk, np.c_[Pm, np.ones(len(Pm))] @ bind.T)[:, :3]
        Nw = np.einsum("vij,vj->vi", Sk[:, :3, :3], N0 @ bind[:3, :3].T)
        Nw /= np.maximum(np.linalg.norm(Nw, axis=1, keepdims=True), 1e-9)
        np.concatenate([Pw, Nw], 1).astype("<f4").tofile(wyj / "klatki" / ("%04d.bin" % k))
        glowa = p.pozycja(sw, "Head"); szyja = p.pozycja(sw, "Neck")
        Rg = sw[p.i("Head")][:3, :3]; Rg = Rg / np.linalg.norm(Rg, axis=0, keepdims=True)
        twarz_kier = Rg @ R0t @ przod0
        os_klatek.append(dict(t=round(t, 4), powieki=round(float(powieki), 4), usta=round(float(usta), 4), zaokr=round(float(zaokr), 4),
                              mowi=bool(mowi), glowa=[round(float(x), 4) for x in glowa], szyja=[round(float(x), 4) for x in szyja],
                              twarz=[round(float(x), 4) for x in twarz_kier]))
    sw0 = p.swiat(p.lokal())
    przod = np.cross(p.pozycja(sw0, "LeftArm") - p.pozycja(sw0, "RightArm"), p.pozycja(sw0, "Neck") - p.pozycja(sw0, "Hips"))
    przod /= np.linalg.norm(przod)
    info = dict(klatek=N, fps=FPS, przed=PRZED, glos=dl_glosu, przod=[float(x) for x in przod], wierzcholkow=int(len(P0)),
                stopy=float(min(p.pozycja(sw0, b)[1] for b in ("LeftToeBase", "RightToeBase"))), klatki=os_klatek)
    (wyj / "os.json").write_text(json.dumps(info))
    print("BRAXHORN_OBOZ_TWARZ_FILM klatek", N, "głos %.2f s" % dl_glosu, "mrugnięć", sum(1 for i in range(1, N) if os_klatek[i]["powieki"] > .9 >= os_klatek[i - 1]["powieki"]),
          "usta max %.2f" % max(k["usta"] for k in os_klatek))


if __name__ == "__main__":
    if len(sys.argv) not in (6, 7):
        print(__doc__); sys.exit(2)
    glowny(*(Path(a) for a in sys.argv[1:6]), tylko_glowa=len(sys.argv) == 7 and sys.argv[6] == "glowa")
