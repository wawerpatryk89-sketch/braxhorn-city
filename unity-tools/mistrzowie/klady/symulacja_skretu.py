#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the quad's steering counted off the phone (7.12.2026, owner, APK 95: "Kłady trochę lepiej skrętne
muszą być").

A numerical copy of BraxChampionsKlad.FixedUpdate on flat ground: the same springs, dampers, tyre forces, friction
circle, brakes and anti-roll torque, stepped at the physics rate (0.02 s) on a rigid body with the body box's inertia.
It is NOT PhysX and NOT the phone: it compares one set of the quad's numbers with another (how wide the bend is, how far
the quad leans in a quick change of direction, whether it comes round on the brake). The values of the game are read
from the C# file, so the script always counts what the code holds.

    python3 unity-tools/mistrzowie/klady/symulacja_skretu.py          # the table: before 7.12 and now, both machines
"""
import math
import re
from pathlib import Path

import numpy as np

K = 2.33 / 1.80                                   # world metres per real metre (BraxClaudeOsiedle.K)
KLAD = Path(__file__).resolve().parents[3] / "unity-city/Assets/Mistrzowie/BraxChampionsKlad.cs"

# the two machines (BraxChampionsKlady.Osiagi; the real sizes of przygotuj_klady.py)
RAPTOR = dict(masa=280.0, vMaxKmh=105.0, przysp=5.2, awd=False, skok=0.26)
RANCHER = dict(masa=355.0, vMaxKmh=75.0, przysp=3.4, awd=True, skok=0.21)
# the quad's numbers before 7.12: one grip for the four tyres, the side force at the ground, every wheel a quarter of the brake
PRZED = dict(przyczepnosc=1.05, tyl=1.0, nad=0.0, skret_max=0.30, hamulec_wg_nacisku=False)


def teraz():
    """The numbers the game's code holds now."""
    src = KLAD.read_text(encoding="utf-8")

    def pole(nazwa):
        return float(re.search(r"public float " + nazwa + r" = ([\d.]+)f;", src).group(1))

    skret = float(re.search(r"Skret\(float v01\) => maxSkret \* Mathf\.Lerp\(1f, ([\d.]+)f,", src).group(1))
    return dict(przyczepnosc=pole("przyczepnosc"), tyl=pole("przyczepnoscTyl"), nad=pole("bocznaNad"), skret_max=skret,
                hamulec_wg_nacisku="hamulec * 7.5f * K * sila / g" in src)


def _mnoz(a, b):
    w1, x1, y1, z1 = a
    w2, x2, y2, z2 = b
    return np.array([w1 * w2 - x1 * x2 - y1 * y2 - z1 * z2, w1 * x2 + x1 * w2 + y1 * z2 - z1 * y2,
                     w1 * y2 - x1 * z2 + y1 * w2 + z1 * x2, w1 * z2 + x1 * y2 - y1 * x2 + z1 * w2])


def _macierz(q):
    w, x, y, z = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def _obrot(os, stopnie):
    a = math.radians(stopnie) / 2
    os = os / np.linalg.norm(os)
    return np.array([math.cos(a), *(math.sin(a) * os)])


class Klad:
    def __init__(self, masa, vMaxKmh, przysp, awd, skok, przyczepnosc, tyl, nad, skret_max, hamulec_wg_nacisku,
                 promien=0.30, max_skret=32.0, dlugosc=1.845, szerokosc=1.155, rozstaw_osi=1.28, rozstaw_kol=0.92, siodlo=0.83):
        self.masa, self.vMaxKmh, self.przysp, self.awd, self.skok = masa, vMaxKmh, przysp, awd, skok
        self.przyczepnosc, self.tyl, self.nad, self.skret_max, self.hamulec_wg_nacisku = przyczepnosc, tyl, nad, skret_max, hamulec_wg_nacisku
        self.promien, self.max_skret = promien, max_skret
        x, z = rozstaw_kol / 2, rozstaw_osi / 2
        self.spoczynek = np.array([[-x, promien, z], [x, promien, z], [-x, promien, -z], [x, promien, -z]]) * K
        self.srodek = np.array([0, 0.42 * K, -0.05 * K])                     # rb.centerOfMass
        yb, yt = promien * 0.75, siodlo + 0.05                               # the body's box (BraxChampionsKlady)
        w, h, d = szerokosc * 0.62 * K, (yt - yb) * K, dlugosc * 0.92 * K
        self.I = np.array([masa / 12 * (h * h + d * d), masa / 12 * (w * w + d * d), masa / 12 * (w * w + h * h)])
        self.q = np.array([1.0, 0, 0, 0])
        self.poz, self.v, self.w = np.zeros(3), np.zeros(3), np.zeros(3)
        self.kompresja, self.skret = np.zeros(4), 0.0

    def kmh(self):
        return float(self.v @ (_macierz(self.q) @ np.array([0, 0, 1.0]))) * 3.6 / K

    def krok(self, gaz, hamulec, skret_wej, dt=0.02):
        R = _macierz(self.q)
        up, fwd = R[:, 1], R[:, 2]
        g, m = 9.81 * K, self.masa
        com = self.poz + R @ self.srodek
        F, T = np.array([0, -m * g, 0.0]), np.zeros(3)
        v_max, v_n = self.vMaxKmh / 3.6 * K, self.v @ fwd
        zamek = self.max_skret * (1 + (self.skret_max - 1) * min(max(abs(self.kmh()) / max(1, self.vMaxKmh), 0), 1))
        tempo = (160 if skret_wej == 0 else 110) * dt
        self.skret += max(-tempo, min(tempo, skret_wej * zamek - self.skret))
        k_spr = m * g * 0.25 / (0.4 * self.skok * K)
        c_tl = 2 * 0.42 * math.sqrt(k_spr * m * 0.25)
        zasieg = (self.skok + self.promien) * K
        na_ziemi = 0
        for i in range(4):
            gora = self.poz + R @ (self.spoczynek[i] + np.array([0, 0.6 * self.skok * K, 0]))
            stara = self.kompresja[i]
            odl = gora[1] / up[1] if up[1] > 1e-3 else -1.0
            if odl < 0 or odl > zasieg:
                self.kompresja[i] = 0
                continue
            na_ziemi += 1
            punkt = gora - up * odl
            c = zasieg - odl
            self.kompresja[i] = c
            sila = k_spr * c + c_tl * (c - stara) / dt
            if c > 0.92 * self.skok * K:
                sila += k_spr * 6 * (c - 0.92 * self.skok * K)
            sila = max(0.0, sila)
            F += up * sila
            T += np.cross(gora - com, up * sila)
            n0 = np.array([0, 1.0, 0])
            kier = _macierz(_obrot(up, self.skret)) @ fwd if i < 2 else fwd
            wf = kier - n0 * (kier @ n0)
            wf /= np.linalg.norm(wf)
            wr = np.cross(n0, wf)
            vp = self.v + np.cross(self.w, punkt - com)
            v_lat, v_lon = vp @ wr, vp @ wf
            lim = self.przyczepnosc * (self.tyl if i >= 2 else 1.0) * sila
            boczna = max(-lim, min(lim, -v_lat * m * 0.25 / dt * 0.55))
            wzdluz = 0.0
            napedowe = self.awd or i >= 2
            if gaz > 0 and napedowe:
                wzdluz += gaz * self.przysp * K * (1 - min(max(v_n / v_max, 0), 1) ** 2) * m / (4 if self.awd else 2)
            if hamulec > 0:
                if v_n > 0.8 * K:
                    wzdluz -= hamulec * 7.5 * K * (sila / g if self.hamulec_wg_nacisku else m * 0.25)
                elif napedowe and v_n > -14 / 3.6 * K:
                    wzdluz -= hamulec * self.przysp * 0.6 * K * m / (4 if self.awd else 2)
            if gaz == 0 and hamulec == 0:
                wzdluz -= max(-lim * 0.3, min(lim * 0.3, v_lon * m * 0.25 * 0.35))
            razem = math.hypot(boczna, wzdluz)
            if razem > lim and razem > 0:
                boczna *= lim / razem
                wzdluz *= lim / razem
            F += wr * boczna + wf * wzdluz
            T += np.cross(punkt + up * (self.nad * K) - com, wr * boczna) + np.cross(punkt - com, wf * wzdluz)
        if na_ziemi >= 2:                                                    # the anti-roll torque past 28 degrees
            a, b = up - fwd * (up @ fwd), np.array([0, 1.0, 0]) - fwd * fwd[1]
            przechyl = math.degrees(math.atan2(np.cross(a, b) @ fwd, a @ b))
            if abs(przechyl) > 28:
                T += fwd * math.copysign(1, przechyl) * (abs(przechyl) - 28) * m * 0.12 * K
        self.v += F / m * dt
        self.w = R @ (R.T @ self.w + (R.T @ T) / self.I * dt)
        self.v *= max(0, 1 - 0.02 * dt)
        self.w *= max(0, 1 - 0.6 * dt)
        wn = np.linalg.norm(self.w)
        if wn > 9:
            self.w *= 9 / wn
            wn = 9.0
        com = com + self.v * dt
        if wn > 1e-9:
            self.q = _mnoz(_obrot(self.w, math.degrees(wn * dt)), self.q)
            self.q /= np.linalg.norm(self.q)
        self.poz = com - _macierz(self.q) @ self.srodek
        return up[1]


def _rozped(k, kmh):
    t = 0.0
    while k.kmh() < kmh and t < 40:
        k.krok(1, 0, 0)
        t += 0.02


def promien_luku(maszyna, liczby, kmh, sekundy=6.0):
    """Full lock held at kmh (the throttle keeps the speed): the bend's radius in real metres over its last two seconds."""
    k = Klad(**maszyna, **liczby)
    _rozped(k, kmh)
    kat, predkosc = [], []
    for _ in range(int(sekundy / 0.02)):
        k.krok(1 if k.kmh() < kmh else 0, 0, 1.0)
        f = _macierz(k.q)[:, 2]
        kat.append(math.atan2(f[0], f[2]))
        predkosc.append(k.kmh())
    kat = np.unwrap(np.array(kat[-100:]))
    obrot = abs(kat[-1] - kat[0]) / (99 * 0.02)
    return (sum(predkosc[-100:]) / 100 / 3.6) / obrot if obrot > 1e-6 else float("inf")


def manewr(maszyna, liczby, kmh, plan):
    """plan: (seconds, throttle, brake, thumb -1..1) one after another, from kmh. Returns the widest lean (degrees), the
    widest angle between the nose and the way it goes while over 15 km/h (degrees: over ~45 it has come round), rolled over."""
    k = Klad(**maszyna, **liczby)
    _rozped(k, kmh)
    przechyl = poslizg = 0.0
    for czas, gaz, hamulec, kciuk in plan:
        for _ in range(int(czas / 0.02)):
            up_y = k.krok(gaz if k.kmh() < kmh else 0, hamulec, kciuk)
            R = _macierz(k.q)
            f = R[:, 2]
            przechyl = max(przechyl, math.degrees(math.acos(max(-1, min(1, R[1, 1])))))
            vh = np.array([k.v[0], k.v[2]])
            szybkosc = np.linalg.norm(vh) / K * 3.6
            if szybkosc < 8:
                return przechyl, poslizg, False
            if szybkosc > 15:
                poslizg = max(poslizg, abs(math.degrees(math.atan2(f[0] * vh[1] - f[2] * vh[0], f[0] * vh[0] + f[2] * vh[1]))))
            if up_y < 0.35:
                return przechyl, poslizg, True
    return przechyl, poslizg, False


MANEWRY = {
    "slalom": [(1.2, 1, 0, 1), (1.2, 1, 0, -1), (1.2, 1, 0, 1), (1.2, 1, 0, -1)],
    "szybkie kontry": [(0.5, 1, 0, 1), (0.5, 1, 0, -1)] * 3,
    "skręt, potem hamulec": [(1.0, 1, 0, 1), (3.0, 0, 1, 1)],
    "hamulec i skręt naraz": [(3.0, 0, 1, 1)],
    "pół skrętu i hamulec": [(1.0, 1, 0, 0.5), (3.0, 0, 1, 0.5)],
    "skręt, gaz puszczony": [(1.0, 1, 0, 1), (3.0, 0, 0, 1)],
    "skręt na gazie": [(4.0, 1, 0, 1)],
}


if __name__ == "__main__":
    nowe = teraz()
    print("liczby w kodzie:", nowe)
    for nazwa, maszyna, predkosci in (("RAPTOR", RAPTOR, (30, 45, 60, 75, 90)), ("RANCHER", RANCHER, (30, 45, 60))):
        print(nazwa, "- promień łuku przy pełnym skręcie (m): przed 7.12 -> teraz")
        for v in predkosci:
            a, b = promien_luku(maszyna, PRZED, v), promien_luku(maszyna, nowe, v)
            print("  %3d km/h  %5.1f -> %5.1f  (%+.0f %%)" % (v, a, b, (b / a - 1) * 100))
        szybko = (45, 70, 95) if nazwa == "RAPTOR" else (35, 50, 68)
        for opis, plan in MANEWRY.items():
            for v in szybko:
                p0, s0, r0 = manewr(maszyna, PRZED, v, plan)
                p1, s1, r1 = manewr(maszyna, nowe, v, plan)
                print("  %-22s %3d km/h  przechył %2.0f -> %2.0f st.  poślizg %3.0f -> %3.0f st.%s" % (
                    opis, v, p0, p1, s0, s1, "  PRZEWRÓCONY" if r1 else ""))
