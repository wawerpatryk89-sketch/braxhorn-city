#!/usr/bin/env python3
"""MIASTO R1 — koła do motorów żużlowych właściciela.

8.12.2026, 23:49 właściciel (4 motory Meshy bez kół): „Trzeba dorobić koła do nich, profesjonalne, z prawdziwych tekstur,
z dużym bieżnikiem, pamiętaj.” 9.12, 00:03: „w żużlu bez hamulca jeżdżą… Wszystko jak w prawdziwym żużlu”.

Wymiary jak w prawdziwym motocyklu żużlowym:
- tył: opona 3.75-19 (opona żużlowa FIM, np. Mitas SW-07 3,75-19 — sprawdzone 8.12 w ofertach opon): obręcz 19″ (482,6 mm),
  przekrój 95 mm, średnica zewnętrzna ok. 673 mm, bieżnik z dużych klocków w rzędach w poprzek opony;
- przód: opona 2.75-23: obręcz 23″ (584,2 mm), przekrój 70 mm, średnica ok. 724 mm, drobniejsze klocki w trzech rzędach;
- koła szprychowe (36 szprych, krzyżowane), obręcz aluminiowa, piasta; z tyłu duża zębatka napędu (ok. 60 zębów,
  podziałka 12,7 mm → średnica ok. 243 mm); ŻADNYCH hamulców (tarcz, bębnów, zacisków) — w żużlu ich nie ma.

Tekstury z prawdziwych skanów (Poly Haven, CC0), wycinki bez spoin: guma — rubber_tiles (gumowe płyty), metal —
metal_plate_02 (blacha z patyną). Wycinek siedzi w pliku GLB (kolor, normalne, szorstkość/metal), UV koła mieszczą się
w wycinku (odbicie lustrzane co pół okresu — bez szwów).

Układ koła: oś = +Z, koło w płaszczyźnie XY, środek w zerze, metry. Modeli właściciela ten skrypt nie dotyka.

    kola.py <katalog tekstur Poly Haven (…_diff.jpg, …_nor.jpg, …_rough.jpg)> <katalog wyjściowy>
"""
import io
import json
import math
import struct
import sys
from pathlib import Path

import numpy as np

CAL = .0254
SKALA_DO_MODELI = .96          # motory Meshy mają błotnik tuż nad kołem 23″ — koła o 4 % mniejsze mieszczą się z prześwitem


class Bryla:
    """Siatki wg materiału: wierzchołki, normalne, UV, trójkąty."""
    def __init__(self): self.cz = {}

    def _c(self, m): return self.cz.setdefault(m, {"v": [], "n": [], "uv": [], "i": []})

    def dodaj(self, m, v, n, uv, idx):
        c = self._c(m); b = len(c["v"])
        c["v"] += [tuple(map(float, p)) for p in v]; c["n"] += [tuple(map(float, p)) for p in n]
        c["uv"] += [tuple(map(float, p)) for p in uv]; c["i"] += [b + k for k in idx]

    def czworokat(self, m, p, n, uv):
        """p: 4 punkty dookoła; n: jedna normalna albo 4; kolejność poprawiana tak, by przód patrzył zgodnie z normalną."""
        p = [np.asarray(q, float) for q in p]; ns = [np.asarray(n, float)] * 4 if np.ndim(n) == 1 else [np.asarray(q, float) for q in n]
        sr = np.sum(ns, axis=0)
        idx = [0, 1, 2, 0, 2, 3] if float(np.dot(np.cross(p[1] - p[0], p[2] - p[0]), sr)) > 0 else [0, 2, 1, 0, 3, 2]
        self.dodaj(m, p, ns, uv, idx)

    def trojkatow(self): return sum(len(c["i"]) for c in self.cz.values()) // 3


def _uv_lustro(k, okres, a0, a1):
    """Współrzędna tekstury dla pierścienia k: tam i z powrotem w wycinku [a0, a1] co `okres` pierścieni (bez szwu)."""
    f = (k % (2 * okres)) / okres
    return a0 + (a1 - a0) * (f if f <= 1 else 2 - f)


def toczenie(B, m, profil, seg, uv_obwod, uv_profil, okres=8):
    """Bryła obrotowa wokół osi Z z profilu [(r, z)] (kolejność: normalna na zewnątrz po lewej stronie kierunku profilu)."""
    pr = np.asarray(profil, float); dl = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(pr, axis=0), axis=1))])
    vv = [uv_profil[0] + (uv_profil[1] - uv_profil[0]) * d / dl[-1] for d in dl]
    # normalne profilu (w płaszczyźnie r–z), wygładzone
    st = np.gradient(pr, axis=0); nr = np.stack([st[:, 1], -st[:, 0]], axis=1); nr /= np.maximum(np.linalg.norm(nr, axis=1, keepdims=True), 1e-9)
    for k in range(seg):
        f0, f1 = 2 * math.pi * k / seg, 2 * math.pi * (k + 1) / seg
        u0, u1 = _uv_lustro(k, okres, *uv_obwod), _uv_lustro(k + 1, okres, *uv_obwod)
        for j in range(len(pr) - 1):
            pts, ns, uv = [], [], []
            for (f, u), jj in (((f0, u0), j), ((f1, u1), j), ((f1, u1), j + 1), ((f0, u0), j + 1)):
                r, z = pr[jj]; c, s = math.cos(f), math.sin(f)
                pts.append((r * c, r * s, z)); ns.append((nr[jj, 0] * c, nr[jj, 0] * s, nr[jj, 1])); uv.append((u, vv[jj]))
            B.czworokat(m, pts, ns, uv)


def klocek(B, m, r0, kat, z0, dl, szer, wys, uv):
    """Klocek bieżnika: podstawa na promieniu r0, środek w kącie `kat` i pozycji z0, długość po obwodzie dl, szerokość
    szer, wysokość wys; górą węższy o 12 % (jak odlany w formie). 5 ścian (spód w oponie)."""
    c, s = math.cos(kat), math.sin(kat); er = np.array([c, s, 0.]); et = np.array([-s, c, 0.]); ez = np.array([0., 0., 1.])
    P = lambda a, b, h, sk: er * (r0 + h) + et * (a * dl / 2 * sk) + ez * (z0 + b * szer / 2 * sk)
    d = [P(-1, -1, -.004, 1), P(1, -1, -.004, 1), P(1, 1, -.004, 1), P(-1, 1, -.004, 1)]
    g = [P(-1, -1, wys, .88), P(1, -1, wys, .88), P(1, 1, wys, .88), P(-1, 1, wys, .88)]
    u0, u1, v0, v1 = uv
    B.czworokat(m, g, er, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])
    for a, b, nn in ((0, 1, -ez), (1, 2, et), (2, 3, ez), (3, 0, -et)):
        B.czworokat(m, [d[a], d[b], g[b], g[a]], nn, [(u0, v0), (u1, v0), (u1, v0 + (v1 - v0) * .3), (u0, v0 + (v1 - v0) * .3)])


def walec(B, m, a, b, r, seg, uv):
    """Pręt / tuleja między punktami a i b."""
    a, b = np.asarray(a, float), np.asarray(b, float); ax = (b - a) / np.linalg.norm(b - a)
    p = np.cross(ax, [0, 0, 1.] if abs(ax[2]) < .9 else [1., 0, 0]); p /= np.linalg.norm(p); q = np.cross(ax, p)
    u0, u1, v0, v1 = uv
    for k in range(seg):
        f0, f1 = 2 * math.pi * k / seg, 2 * math.pi * (k + 1) / seg
        d0 = p * math.cos(f0) + q * math.sin(f0); d1 = p * math.cos(f1) + q * math.sin(f1)
        B.czworokat(m, [a + d0 * r, a + d1 * r, b + d1 * r, b + d0 * r], [d0, d1, d1, d0],
                    [(u0 + (u1 - u0) * k / seg, v0), (u0 + (u1 - u0) * (k + 1) / seg, v0), (u0 + (u1 - u0) * (k + 1) / seg, v1), (u0 + (u1 - u0) * k / seg, v1)])


def tarcza(B, m, r0, r1, z, strona, seg, uv, zeby=0, wys_zeba=0.0):
    """Pierścień płaski (kołnierz piasty, zębatka) na wysokości z, przodem w stronę `strona` (±1 po osi Z)."""
    u0, u1, v0, v1 = uv; n = (0., 0., float(strona))
    for k in range(seg):
        f0, f1 = 2 * math.pi * k / seg, 2 * math.pi * (k + 1) / seg
        ra = r1 + (wys_zeba if zeby and k % 2 == 0 else 0.0)
        if r0 < 1e-9:                                                        # pełne denko: wachlarz trójkątów (bez trójkątów o zerowym polu)
            pts = [(0., 0., z), (ra * math.cos(f0), ra * math.sin(f0), z), (ra * math.cos(f1), ra * math.sin(f1), z)]
            B.dodaj(m, pts, [n] * 3, [(u0, v0), (u1, v0), (u1, v1)], [0, 1, 2] if strona > 0 else [0, 2, 1])
            continue
        pts = [(r0 * math.cos(f0), r0 * math.sin(f0), z), (ra * math.cos(f0), ra * math.sin(f0), z), (ra * math.cos(f1), ra * math.sin(f1), z), (r0 * math.cos(f1), r0 * math.sin(f1), z)]
        B.czworokat(m, pts, n, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)])


# wycinki skanów w UV (obraz 2048 px; pojedyncza płyta bez spoin)
UV_GUMA = (20 / 2048, 460 / 2048, 540 / 2048, 1010 / 2048)            # rubber_tiles: jedna gumowa płyta
UV_METAL = (707 / 2048, 1027 / 2048, 333 / 2048, 867 / 2048)          # metal_plate_02: jedna blacha


def kolo(tyl, skala=SKALA_DO_MODELI):
    """Koło żużlowe: tył 3.75-19 albo przód 2.75-23. Zwraca (Bryla, promień zewnętrzny, szerokość opony)."""
    B = Bryla(); s = skala
    if tyl: d_obr, szer, n_rz, wys_kl = 19 * CAL, 3.75 * CAL, 46, .010
    else: d_obr, szer, n_rz, wys_kl = 23 * CAL, 2.75 * CAL, 64, .006
    rb = d_obr / 2 * s; w = szer / 2 * s; hsek = szer * (1.0 if tyl else 1.0) * s; rk = rb + hsek - wys_kl * s      # promień korony (bez klocków)
    seg = 72
    # --- opona: stopka przy obręczy → bok (najszerzej w 45 % wysokości) → bark → korona (lekko wypukła)
    pol = [(rb + .004 * s, .62 * w), (rb + .18 * hsek, .90 * w), (rb + .45 * hsek, 1.00 * w), (rb + .72 * hsek, .96 * w), (rk - .012 * s, .86 * w),
           (rk - .003 * s, .62 * w), (rk, .30 * w), (rk + .0015 * s, 0.0)]
    profil = [(r, -z) for r, z in pol] + [(r, z) for r, z in reversed(pol[:-1])]
    ug0, ug1, vg0, vg1 = UV_GUMA
    toczenie(B, "guma", profil, seg, (ug0, ug0 + (ug1 - ug0) * .62), (vg0, vg0 + (vg1 - vg0) * .55), okres=9)
    # --- bieżnik: rzędy klocków w poprzek; rzędy na przemian przesunięte (tył: 3 i 4 duże klocki, przód: 3 i 2 małe)
    obw = 2 * math.pi * rk; dl_kl = obw / n_rz * (.58 if tyl else .55)
    for k in range(n_rz):
        kat = 2 * math.pi * k / n_rz
        if tyl: zz = (-.66, 0, .66) if k % 2 == 0 else (-.80, -.27, .27, .80); sz = (2 * w * .25) if k % 2 == 0 else (2 * w * .2)
        else: zz = (-.62, 0, .62) if k % 2 == 0 else (-.33, .33); sz = 2 * w * .22
        for z_ in zz:
            zc = z_ * w; rr = rk - (.0105 * s if abs(z_) > .6 else .003 * s if abs(z_) > .2 else 0.0)        # korona opada ku barkom
            klocek(B, "guma", rr, kat, zc, dl_kl, sz, wys_kl * s, (ug0 + (ug1 - ug0) * .7, ug1, vg0 + (vg1 - vg0) * .6, vg1))
    # --- obręcz aluminiowa: kołnierze po bokach, studnia w środku (widoczna od środka koła)
    ro = rb + .012 * s; wo = (.038 if tyl else .028) * s; gr = .006 * s
    pr_obr = [(ro, wo), (ro - .014 * s, wo), (ro - .020 * s, wo * .55), (ro - .030 * s, wo * .35), (ro - .030 * s, -wo * .35), (ro - .020 * s, -wo * .55), (ro - .014 * s, -wo), (ro, -wo)]
    um0, um1, vm0, vm1 = UV_METAL
    toczenie(B, "obrecz", pr_obr, seg, (um0, um1), (vm0, vm0 + (vm1 - vm0) * .4), okres=9)
    for strona in (-1, 1):                                                   # czoła kołnierzy obręczy (bok koła)
        tarcza(B, "obrecz", ro - .014 * s, ro, strona * wo, strona, seg, (um0, um0 + (um1 - um0) * .2, vm0, vm0 + (vm1 - vm0) * .1))
    # --- piasta: tuleja, dwa kołnierze ze szprychami
    rp = (.030 if tyl else .022) * s; rkol = (.052 if tyl else .034) * s; zk = (.040 if tyl else .046) * s; zp = (.062 if tyl else .058) * s
    walec(B, "piasta", (0, 0, -zp), (0, 0, zp), rp, 16, (um0, um1, vm0 + (vm1 - vm0) * .5, vm0 + (vm1 - vm0) * .7))
    for strona in (-1, 1):
        walec(B, "piasta", (0, 0, strona * (zk - .004 * s)), (0, 0, strona * (zk + .004 * s)), rkol, 24, (um0, um1, vm0 + (vm1 - vm0) * .7, vm0 + (vm1 - vm0) * .75))
        for st in (-1, 1):
            tarcza(B, "piasta", rp, rkol, strona * zk + st * .004 * s, st, 24, (um0, um0 + (um1 - um0) * .3, vm0 + (vm1 - vm0) * .75, vm0 + (vm1 - vm0) * .85))
        tarcza(B, "piasta", 0.0, rp, strona * zp, strona, 16, (um0, um0 + (um1 - um0) * .2, vm0 + (vm1 - vm0) * .85, vm0 + (vm1 - vm0) * .9))
    # --- 36 szprych, krzyżowane na 3: po 18 z każdego kołnierza, na przemian w obie strony; nypel przy obręczy
    n_sz = 36; r_obr_w = ro - .030 * s; rs = .0017 * s * 1.25
    for k in range(n_sz):
        strona = 1 if k % 2 == 0 else -1
        kier = 1 if (k // 2) % 2 == 0 else -1
        kat_p = 2 * math.pi * k / n_sz; kat_o = kat_p + kier * 2 * math.pi * 3 / n_sz * 1.18
        a = (rkol * .86 * math.cos(kat_p), rkol * .86 * math.sin(kat_p), strona * zk)
        b = (r_obr_w * math.cos(kat_o), r_obr_w * math.sin(kat_o), strona * wo * .18)
        walec(B, "szprychy", a, b, rs, 5, (um0, um0 + (um1 - um0) * .1, vm0, vm1))
        bn = np.asarray(b); an = np.asarray(a); d = (an - bn) / np.linalg.norm(an - bn)
        walec(B, "szprychy", bn, bn + d * .016 * s, rs * 2.1, 6, (um0, um0 + (um1 - um0) * .1, vm0, vm0 + (vm1 - vm0) * .1))
    # --- tył: duża zębatka napędu po prawej stronie motocykla (−Z), 60 zębów; mocowana do kołnierza piasty
    if tyl:
        zz_ = -(zk + .014 * s); rz = .2426 / 2 * s; gr_z = .004 * s
        for st in (-1, 1): tarcza(B, "zebatka", rkol * .8, rz - .006 * s, zz_ + st * gr_z / 2, st, 120, (um0, um1, vm0, vm1), zeby=60, wys_zeba=.006 * s)
        toczenie(B, "zebatka", [(rz - .003 * s, zz_ - gr_z / 2), (rz - .003 * s, zz_ + gr_z / 2)], 60, (um0, um1), (vm0, vm0 + .01), okres=10)
        for k in range(6):                                                   # sześć śrub i tulejek dystansowych do piasty
            f = 2 * math.pi * k / 6; c = np.array([rkol * .95 * math.cos(f), rkol * .95 * math.sin(f), 0.])
            walec(B, "piasta", c + (0, 0, -zk), c + (0, 0, zz_ - gr_z), .005 * s, 6, (um0, um0 + .02, vm0, vm0 + .02))
    return B, rk + wys_kl * s, 2 * w


# ------------------------------------------------------------------ zapis GLB
def _jpg(img, q=90):
    b = io.BytesIO(); img.convert("RGB").save(b, "JPEG", quality=q); return b.getvalue()


def tekstury(kat):
    """Skany Poly Haven w całości (UV kół trzymają się wycinka jednej płyty): kolor, normalne, ORM (szorstkość w G, metal w B)."""
    from PIL import Image
    kat = Path(kat); wyn = {}
    for nazwa, metal in (("rubber_tiles", 0), ("metal_plate_02", 255)):
        d = Image.open(kat / (nazwa + "_diff.jpg")).convert("RGB").resize((1024, 1024)); n = Image.open(kat / (nazwa + "_nor.jpg")).convert("RGB").resize((1024, 1024))
        r = Image.open(kat / (nazwa + "_rough.jpg")).convert("L").resize((1024, 1024))
        orm = Image.merge("RGB", (Image.new("L", r.size, 255), r, Image.new("L", r.size, metal)))
        wyn[nazwa] = (_jpg(d), _jpg(n), _jpg(orm))
        if metal:
            # jasne metale (aluminium piasty i zębatki, stal szprych): ten sam skan, rozjaśniony i odbarwiony z rdzawego
            # brązu do szarości metalu — glTF nie zna mnożnika barwy większego od 1, więc jasny wariant jest w pliku
            a = np.asarray(d, np.float32) / 255.0; lum = (a ** 2.2) @ np.array([.2126, .7152, .0722], np.float32)
            j = (.8 * lum[..., None] + .2 * a ** 2.2) * 5.2
            j = np.clip(j, 0, 1) ** (1 / 2.2)
            wyn[nazwa + "_jasny"] = (_jpg(Image.fromarray((j * 255).astype(np.uint8))), wyn[nazwa][1], wyn[nazwa][2])
    return wyn


# materiał → (skan, mnożnik barwy, metaliczność, szorstkość)
MATERIALY = {
    "guma": ("rubber_tiles", (1.0, 1.0, 1.0), 0.0, 1.0),
    "obrecz": ("metal_plate_02", (.36, .38, .42), 1.0, .55),            # obręcz anodowana na czarno
    "piasta": ("metal_plate_02_jasny", (.82, .84, .86), 1.0, .5),       # aluminium
    "szprychy": ("metal_plate_02_jasny", (1.0, 1.0, 1.0), 1.0, .4),     # stal nierdzewna
    "zebatka": ("metal_plate_02_jasny", (.9, .9, .92), 1.0, .45),       # aluminium
}


def zapisz_glb(bryly, sciezka, tex, macierze=None, dodatkowe=None):
    """bryly: lista (nazwa węzła, Bryla); macierze: {nazwa: 4×4 (wierszami)} — położenie w układzie motoru;
    dodatkowe: {materiał: bajty obrazu PNG} — materiały z własnym obrazem (tabliczka z numerem), matowe, dwustronne."""
    buf = bytearray(); widoki, akcesory, siatki, wezly, obrazy, tekstury_, materialy, mat_nr = [], [], [], [], [], [], [], {}

    def widok(dane, cel=None):
        while len(buf) % 4: buf.append(0)
        widoki.append({"buffer": 0, "byteOffset": len(buf), "byteLength": len(dane), **({"target": cel} if cel else {})}); buf.extend(dane); return len(widoki) - 1

    tex_nr = {}
    for skan, (d, n, orm) in tex.items():
        nr = []
        for dane in (d, n, orm):
            obrazy.append({"bufferView": widok(dane), "mimeType": "image/jpeg"}); tekstury_.append({"source": len(obrazy) - 1, "sampler": 0}); nr.append(len(tekstury_) - 1)
        tex_nr[skan] = nr
    for m, (skan, kol, met, szo) in MATERIALY.items():
        d, n, orm = tex_nr[skan]
        materialy.append({"name": "zuzel_kolo_" + m, "pbrMetallicRoughness": {"baseColorTexture": {"index": d}, "baseColorFactor": [min(kol[0], 1.0), min(kol[1], 1.0), min(kol[2], 1.0), 1.0],
                                                                          "metallicRoughnessTexture": {"index": orm}, "metallicFactor": met, "roughnessFactor": szo},
                          "normalTexture": {"index": n}, "doubleSided": False})
        mat_nr[m] = len(materialy) - 1
    for m, dane in (dodatkowe or {}).items():
        obrazy.append({"bufferView": widok(dane), "mimeType": "image/png"}); tekstury_.append({"source": len(obrazy) - 1, "sampler": 0})
        materialy.append({"name": "zuzel_" + m, "pbrMetallicRoughness": {"baseColorTexture": {"index": len(tekstury_) - 1}, "metallicFactor": 0.0, "roughnessFactor": .6},
                          "doubleSided": False})
        mat_nr[m] = len(materialy) - 1
    for nazwa, B in bryly:
        if B is None:                                                    # pusty węzeł (zawias osi skrętu)
            w = {"name": nazwa}
            if macierze and nazwa in macierze: w["matrix"] = np.asarray(macierze[nazwa], float).T.reshape(-1).tolist()
            wezly.append(w); continue
        prym = []
        for m, c in B.cz.items():
            v = np.asarray(c["v"], "<f4"); n = np.asarray(c["n"], "<f4"); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
            uv = np.asarray(c["uv"], "<f4"); i = np.asarray(c["i"], "<u4")
            a = {}
            for klucz, dane, typ in (("POSITION", v, "VEC3"), ("NORMAL", n.astype("<f4"), "VEC3"), ("TEXCOORD_0", uv, "VEC2")):
                akcesory.append({"bufferView": widok(dane.tobytes(), 34962), "componentType": 5126, "count": len(dane), "type": typ,
                                 **({"min": v.min(0).tolist(), "max": v.max(0).tolist()} if klucz == "POSITION" else {})}); a[klucz] = len(akcesory) - 1
            akcesory.append({"bufferView": widok(i.tobytes(), 34963), "componentType": 5125, "count": len(i), "type": "SCALAR"})
            prym.append({"attributes": a, "indices": len(akcesory) - 1, "material": mat_nr[m]})
        siatki.append({"name": nazwa, "primitives": prym})
        w = {"name": nazwa, "mesh": len(siatki) - 1}
        if macierze and nazwa in macierze: w["matrix"] = np.asarray(macierze[nazwa], float).T.reshape(-1).tolist()      # glTF: kolumnami
        wezly.append(w)
    j = {"asset": {"version": "2.0", "generator": "Braxhorn R1 zuzel/kola.py"}, "scene": 0, "scenes": [{"nodes": list(range(len(wezly)))}], "nodes": wezly, "meshes": siatki,
         "materials": materialy, "textures": tekstury_, "images": obrazy, "samplers": [{"magFilter": 9729, "minFilter": 9987, "wrapS": 10497, "wrapT": 10497}],
         "accessors": akcesory, "bufferViews": widoki, "buffers": [{"byteLength": len(buf)}]}
    js = json.dumps(j, separators=(",", ":")).encode("utf-8"); js += b" " * (-len(js) % 4)
    while len(buf) % 4: buf.append(0)
    with open(sciezka, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, 12 + 8 + len(js) + 8 + len(buf))); f.write(struct.pack("<I4s", len(js), b"JSON")); f.write(js)
        f.write(struct.pack("<I4s", len(buf), b"BIN\x00")); f.write(bytes(buf))


if __name__ == "__main__":
    if len(sys.argv) != 3: sys.exit(__doc__)
    tex = tekstury(sys.argv[1]); out = Path(sys.argv[2]); out.mkdir(parents=True, exist_ok=True)
    opis = {}
    for nazwa, tyl in (("zuzel_kolo_przod", False), ("zuzel_kolo_tyl", True)):
        B, R, szer = kolo(tyl); zapisz_glb([(nazwa, B)], out / (nazwa + ".glb"), tex)
        opis[nazwa] = {"promien": round(R, 4), "szerokosc_opony": round(szer, 4), "trojkatow": B.trojkatow()}
        print(nazwa, opis[nazwa], "%.1f MB" % ((out / (nazwa + ".glb")).stat().st_size / 1e6))
    (out / "zuzel_kola.json").write_text(json.dumps(opis, indent=1), encoding="utf-8")
