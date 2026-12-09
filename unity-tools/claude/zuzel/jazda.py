"""MIASTO R1 — żużel: symulacja wzoru jazdy z BraxVessel (tryb `zuzel`) na torze stadionu przy Sportowej.

9.12.2026, 00:03 właściciel: „Prędkość odpowiednia, taka jaka powinna być. Wszystko jak w prawdziwym żużlu”.
Dane z internetu (9.12): tor w Bydgoszczy 348 m, rekord 4 okrążeń 59,64 s (8.05.2011) → średnio 84 km/h ze startu
zatrzymanego; motocykl 500 cm³, ok. 70 KM, 77 kg, jeden bieg, bez hamulców; do ok. 70 mil/h (113 km/h) na prostej,
0–60 mil/h w ok. 3 s. Ten plik liczy te same wzory co C# (BraxVessel.JedzLad, gałąź zuzel) w metrach i sprawdza, czy
przy dobrej jeździe wychodzi czas i prędkości jak na prawdziwym torze. Jeździec próbny: jedzie za punktem na linii
z dwóch półokręgów (promień 40 m) i prostych, zamyka gaz przed łukiem.

    python3 jazda.py [parametr=wartość …]
"""
import math
import sys

# tor jak w osiedle_bdg/stadion.py (metry): proste ±HS, łuki półelipsy AE × BW, szerokość prosta / łuk
HS, AE, BW, SZ_PROSTA, SZ_LUK = 33.0, 31.0, 37.96, 13.0, 17.0
START_V = -2.0             # linia startu: 35 m przed wejściem w pierwszy łuk (stadion.START_V)
# parametry jazdy = wartości wpisywane motorowi w BraxR1Zuzel.cs (tam × K, bo gra liczy w jednostkach)
PARAMETRY = dict(vmax=31.0, acc=10.5, spadek=.60, silnik=.35, turn=95.0, bok0=12.0, bok1=8.0, k0=4.0, k1=2.0, slizg=40.0, tarcie=.78)


def tor(v, w):
    """(odległość od wewnętrznej krawędzi, szerokość toru w tym miejscu)."""
    if abs(v) <= HS: return abs(w) - BW, SZ_PROSTA
    ex, ey = (abs(v) - HS) / AE, w / BW; ro = math.hypot(ex, ey) or 1e-6
    f = min(1.0, (abs(v) - HS + 4) / (AE + 4)); f = f * f * (3 - 2 * f)
    return (ro - 1) * math.hypot(AE * ex / ro, BW * ey / ro), SZ_PROSTA + (SZ_LUK - SZ_PROSTA) * f


def roznica(a, b): return (a - b + 180) % 360 - 180


def krok(st, gaz, ster, dt, P):
    """Jeden krok jazdy: st = [v, w, prędkość, kąt motoru, kąt jazdy, prędkość obrotu]; zwraca nowy stan i kąt ślizgu."""
    v, w, s, yaw, kurs, yv = st
    v01 = min(1.0, abs(s) / P["vmax"])
    if gaz > .05: cel = gaz * P["vmax"]; a = P["acc"] * (1 - P["spadek"] * v01 * v01) if cel > s else P["acc"] * P["silnik"]
    else: cel = 0.0; a = P["acc"] * P["silnik"]                 # bez hamulca: samo hamowanie silnikiem
    s += max(-a * dt, min(a * dt, cel - s))
    eff = min(1.0, abs(s) / 1.2) * (1 + (.42 - 1) * v01)
    yv += (ster * P["turn"] * eff - yv) * (1 - math.exp(-dt * 6))
    yaw += yv * dt
    d = roznica(yaw, kurs)
    wmax = min(140.0, math.degrees((P["bok0"] + P["bok1"] * max(0.0, gaz)) / max(1.0, abs(s))))
    kurs += math.copysign(min(abs(d), min(wmax, abs(d) * (P["k0"] - P["k1"] * max(0.0, gaz))) * dt), d)
    d = roznica(yaw, kurs)
    if abs(d) > P["slizg"]: d = math.copysign(P["slizg"], d); yaw = kurs + d
    s -= s * abs(math.sin(math.radians(d))) * P["tarcie"] * dt
    kr = math.radians(kurs)
    return [v + math.cos(kr) * s * dt, w + math.sin(kr) * s * dt, s, yaw, kurs, yv], d


def linia(R, cx):
    """Linia jazdy: półokręgi promienia R o środkach (±cx, 0) i proste w = ∓R."""
    Ls, La = 2 * cx, math.pi * R; L = 2 * (Ls + La)

    def punkt(s):
        s %= L
        if s < Ls: return -cx + s, -R
        s -= Ls
        if s < La: a = -math.pi / 2 + s / R; return cx + R * math.cos(a), R * math.sin(a)
        s -= La
        if s < Ls: return cx - s, R
        a = math.pi / 2 - (s - Ls) / R; return -cx - R * math.cos(a), R * math.sin(a)

    def rzut(v, w):
        if abs(v) <= cx: return (v + cx) if w < 0 else (Ls + La + cx - v)
        if v > 0: return Ls + (math.atan2(w, v - cx) + math.pi / 2) * R
        return 2 * Ls + La + (math.pi / 2 - math.atan2(w, -cx - v)) * R
    return rzut, punkt


def bieg(P=None, R=40.0, cx=HS + 1, wyprz=18.0, v_wej=26.0, odp=25.0, okrazen=4):
    """Bieg ze startu zatrzymanego spod taśmy (v = 0 na prostej startowej). Zwraca słownik z czasami i prędkościami."""
    P = dict(PARAMETRY, **(P or {})); rzut, punkt = linia(R, cx); dt = 1 / 60
    st = [START_V - .05, -R, 0.0, 0.0, 0.0, 0.0]; t = 0.0; okr = -1; t0 = 0.0; czasy = []; sl = []; vm = 0.0; vluk = []; dmin, zapas = 99.0, 99.0; t100 = None
    while okr < okrazen and t < 240:
        c = punkt(rzut(st[0], st[1]) + wyprz + st[2] * .25)
        ster = max(-1.0, min(1.0, roznica(math.degrees(math.atan2(c[1] - st[1], c[0] - st[0])), st[3]) / 9.0))
        przed = (st[1] < 0 and 0 < cx - st[0] < odp) or (st[1] > 0 and 0 < st[0] + cx < odp)
        gaz = 0.0 if przed and st[2] > v_wej else 1.0
        pv = st[0]; st, d = krok(st, gaz, ster, dt, P); t += dt
        od, sz = tor(st[0], st[1]); dmin = min(dmin, od); zapas = min(zapas, sz - od)
        if abs(st[0]) > HS and okr >= 1: sl.append(abs(d)); vluk.append(st[2])
        vm = max(vm, st[2])
        if t100 is None and st[2] >= 100 / 3.6: t100 = t
        if st[1] < 0 and pv < START_V <= st[0]:
            okr += 1
            if okr == 0: t0 = t
            else: czasy.append(t - t0)
    okrz = [czasy[0]] + [czasy[i] - czasy[i - 1] for i in range(1, len(czasy))] if czasy else []
    return {"czas": czasy[-1] if len(czasy) == okrazen else None, "okrazenia": [round(x, 2) for x in okrz], "v_max_kmh": round(vm * 3.6, 1),
            "v_luk_kmh": round(sum(vluk) / max(1, len(vluk)) * 3.6, 1), "slizg_sr": round(sum(sl) / max(1, len(sl)), 1), "slizg_max": round(max(sl) if sl else 0, 1),
            "do_kraweznika_m": round(dmin, 2), "do_bandy_m": round(zapas, 2), "do_100_kmh_s": round(t100, 2) if t100 else None}


if __name__ == "__main__":
    zm = {}
    for a in sys.argv[1:]: k, x = a.split("="); zm[k] = float(x)
    print(bieg({k: v for k, v in zm.items() if k in PARAMETRY}, **{k: v for k, v in zm.items() if k not in PARAMETRY}))
