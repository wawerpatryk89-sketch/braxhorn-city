"""MIASTO R1 — żużel: czy motorem da się przejechać z boksu parku maszyn na tor i pod taśmę.

Z siatki gry (osiedle.bin) brane są ściany z kolizją przecięte poziomo na wysokości 0,45 m i 0,85 m nad ziemią (tak sprawdza
przeszkody BraxVessel: kula na wysokości koła i kolan), rysowane na siatce 0,25 m i poszerzane o pół szerokości motoru.
Potem wypełnienie od punktu na torze: każdy boks musi być w tym samym obszarze. Druga próba z zamkniętą bramą wjazdową
pokazuje, że jedyna droga na tor prowadzi przez bramę (siatka nie „przecieka” przez bandę).

    python3 dojazd.py <osiedle.bin> <osiedle_punkty.json>
"""
import json
import struct
import sys
from collections import deque
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "osiedle_bdg"))
from warstwa_stadionu import otworz_byd2

KRATKA, ZAPAS = .25, 2            # siatka 0,25 m; poszerzenie przeszkód o 2 kratki (motor ma ok. 0,7 m szerokości)
BEZ_KOLIZJI_OD = ("okno", "balustrada", "szyba_", "dj_", "ej_", "pz_ros_", "rynna", "st_swiatlo", "st_wykl")
BEZ_KOLIZJI = {"pcv", "opaska", "parapet", "stal", "stal_balustrada", "rura_gaz", "linia_biala", "lampa", "tabliczka", "domofon", "kratka", "obrobka",
               "kp_alu", "kub_folia", "pw_kwiaty", "pw_bambus", "pw_trawa_ozd", "pw_drzewko", "st_siatka", "st_tasma"}


def siatki(bin_path, naglowek=None):
    """Czytaj po jednej siatce. Test kolizji i kontrola taśmy używają tej samej geometrii."""
    with otworz_byd2(bin_path, "rb") as plik:
        def liczba():
            return struct.unpack("<I", plik.read(4))[0]
        if plik.read(4) != b"BYD2":
            raise ValueError("Brak nagłówka BYD2")
        opis = plik.read(liczba())
        if naglowek is not None:
            naglowek.update(json.loads(opis))
        for _ in range(liczba()):
            g = plik.read(liczba()).decode().split("#")[0]
            m = plik.read(liczba()).decode()
            nv, ni = liczba(), liczba()
            v = np.frombuffer(plik.read(nv * 56), "<f4", nv * 14).reshape(-1,14)
            idx = np.frombuffer(plik.read(ni * 4), "<u4", ni).reshape(-1,3)
            yield g, m, v[:, :3], idx
        if plik.read(1):
            raise ValueError("Dodatkowe dane po siatkach")


def przeszkody(bin_path, x0, z0, nx, nz):
    zaj = np.zeros((nx, nz), bool)
    for _, m, xyz, idx in siatki(bin_path):
        nv = len(xyz)
        v = xyz.astype(float)
        if nv == 0 or m in BEZ_KOLIZJI or m.startswith(BEZ_KOLIZJI_OD): continue
        if v[:, 0].max() < x0 or v[:, 0].min() > x0 + nx * KRATKA or v[:, 2].max() < z0 or v[:, 2].min() > z0 + nz * KRATKA: continue
        T = v[idx]                                                                    # (n, 3, 3)
        nrm = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); dl = np.linalg.norm(nrm, axis=1)
        T = T[(dl > 1e-9) & (np.abs(nrm[:, 1]) < .7 * np.maximum(dl, 1e-9)) & (np.ptp(T[:, :, 1], axis=1) > .32)]   # strome, wyższe niż próg 0,3 m
        for h in (.45, .85):
            for a, b, c in T[(T[:, :, 1].min(1) < h) & (T[:, :, 1].max(1) > h)]:
                pk = []
                for p, q in ((a, b), (b, c), (c, a)):
                    if (p[1] - h) * (q[1] - h) < 0: pk.append(p + (q - p) * ((h - p[1]) / (q[1] - p[1])))
                if len(pk) != 2: continue
                n = int(np.linalg.norm(pk[1] - pk[0]) / (KRATKA * .4)) + 2
                pts = pk[0][None, :] + (pk[1] - pk[0])[None, :] * np.linspace(0, 1, n)[:, None]
                ix = ((pts[:, 0] - x0) / KRATKA).astype(int); iz = ((pts[:, 2] - z0) / KRATKA).astype(int)
                w = (ix >= 0) & (ix < nx) & (iz >= 0) & (iz < nz); zaj[ix[w], iz[w]] = True
    gr = zaj.copy()
    for dx in range(-ZAPAS, ZAPAS + 1):
        for dz in range(-ZAPAS, ZAPAS + 1):
            if dx * dx + dz * dz <= ZAPAS * ZAPAS + 1: gr |= np.roll(np.roll(zaj, dx, 0), dz, 1)
    return gr


def obszar(gr, start):
    """Kratki osiągalne z `start` (ruch w 4 kierunkach po wolnych kratkach)."""
    odw = np.zeros_like(gr); q = deque([start]); odw[start] = True; nx, nz = gr.shape
    while q:
        i, j = q.popleft()
        for a, b in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
            if 0 <= a < nx and 0 <= b < nz and not odw[a, b] and not gr[a, b]: odw[a, b] = True; q.append((a, b))
    return odw


def sprawdz(bin_path, punkty_path):
    import stadion as S
    C0 = np.array(S.C0); x0, z0 = C0[0] - 120, C0[1] - 135; nx, nz = int(240 / KRATKA), int(270 / KRATKA)
    kom = lambda p: (int((p[0] - x0) / KRATKA), int((p[1] - z0) / KRATKA))
    gr = przeszkody(bin_path, x0, z0, nx, nz)
    tor = kom(S.L2(-10.0, S.BW + 6.0)); tasma = kom(S.L2(S.START_V - 3.0, -S.BW - 6.0))
    odw = obszar(gr, tor)
    motory = json.loads(Path(punkty_path).read_text(encoding="utf-8"))["zuzel_motory"]
    # Sprawdź środek całej drogi od stojaka przez bramę boksu. Sam plac (4,5 m
    # przed motorem) nie ujawniał betonu przecinającego wyloty 14, 15, 16 i 20.
    def wyjazd(w):
        for s in np.arange(0., 4.51, KRATKA / 2):
            if not odw[kom((w[0] + w[2] * s, w[1] + w[3] * s))]: return False
        return True
    boksy = {w[6]: wyjazd(w) for w in motory}
    # Przejścia sprawdzamy od strony ulicy i z miasta za trybuną, na szerokości pieszego.
    wejscia = {}
    info = json.loads(Path(punkty_path).with_name("osiedle_opis.json").read_text(encoding="utf-8"))["stadion"]["trybuna_glowna"]["wejscie"]
    def droga(punkty):
        for a,b in zip(punkty,punkty[1:]):
            p, q = np.array(a), np.array(b)
            dl = np.linalg.norm(q - p)
            n = np.array([(q-p)[1],(p-q)[0]]) / dl
            for x in np.linspace(p,q,int(np.ceil(2 * dl / KRATKA))+1):
                if not all(odw[kom(S.L2(*(x+n*dv)))] for dv in (-.33,0.,.33)):
                    return False
        return True
    v, w = info["os_v"], info["rozgalezienie_w"]
    wejscia["Sportowa"] = all(droga([(v,-108.),(v,w),(bok,w),(bok,info["wyjscie_w"])])
                               for bok in info["obejscia_v"])
    wejscia["trybuna_B"] = droga([(-33.6,53.),(-33.6,75.)])
    g2 = gr.copy(); bx, bz = kom(S.L2(S.HS + 9.0, S.BW + 16.0)); r = int(6 / KRATKA)                  # brama wjazdowa zamknięta
    g2[max(0, bx - r):bx + r, max(0, bz - r):bz + r] = True
    odw2 = obszar(g2, tor)
    return {"wejscia": wejscia, "tor_wolny": not bool(gr[tor]), "pod_tasme": bool(odw[tasma]), "boksy_z_dojazdem": sorted(n for n, o in boksy.items() if o),
            "boksy_bez_dojazdu": sorted(n for n, o in boksy.items() if not o),
            "bez_bramy_dojezdza": sorted(w[6] for w in motory if odw2[kom((w[0] + w[2] * 4.5, w[1] + w[3] * 4.5))])}


if __name__ == "__main__":
    if len(sys.argv) != 3: sys.exit(__doc__)
    print(sprawdz(sys.argv[1], sys.argv[2]))
