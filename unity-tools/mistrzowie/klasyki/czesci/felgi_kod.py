"""The salon's rims from code (unity-city/Assets/Editor/Mistrzowie/BraxChampionsFelgiKod.cs) in Python, for the preview
and the classics: the same section, hub, nuts, spokes; plus the classics' pressed steel wheel with its chrome hubcap.
A rim in its own frame: its face plane z = 0, +z out of the face, the 19" design (scale by inches / 19)."""
import math

import numpy as np

R, Rl, W, Rh, Pcd, Boki = .2415, .2575, .216, .075, .056, 56

# colour (sRGB 0-1 as the C# Color), metallic, roughness
KOLORY = {
    "srebro": ((.82, .83, .85), 1.0, .32), "grafit": ((.25, .26, .28), 1.0, .38), "czern": ((.075, .075, .08), 1.0, .4),
    "braz": ((.66, .47, .22), 1.0, .35), "tytan": ((.55, .57, .61), 1.0, .33), "poler": ((.95, .95, .96), 1.0, .08),
    "beczka": ((.38, .39, .41), 1.0, .45), "nakretka": ((.74, .75, .77), 1.0, .25), "dekiel": ((.06, .06, .065), .6, .35),
    "czerwien": ((.80, .04, .05), 0.0, .35), "lakier_stal": ((.62, .63, .65), .55, .38), "chrom": ((.93, .93, .95), 1.0, .05),
}
FARBA = ["srebro", "grafit", "czern", "braz", "tytan", "lakier_stal"]


def W_(**k):
    d = dict(ramiona=5, podwojne=False, rozstaw=0., skret=0., szerPiasta=.015, szerRant=.019, wklesl=.048, grubosc=.05, kolor=0,
             poler=False, toczona=False, krzyz=False, miska=0., dno=0., sruby=0, kolpak=0., otwory=0)
    d.update(k); return d


WZORY = {
    "SPORT Y": W_(ramiona=5, podwojne=True, rozstaw=.17, szerPiasta=.015, szerRant=.019, wklesl=.048, grubosc=.05, kolor=0, poler=True, toczona=True),
    "TURBINA": W_(ramiona=7, skret=.62, szerPiasta=.015, szerRant=.027, wklesl=.034, grubosc=.046, kolor=1),
    "CZARNE 5": W_(ramiona=5, szerPiasta=.024, szerRant=.047, wklesl=.062, grubosc=.055, kolor=2, poler=True),
    "SIATKA 10": W_(ramiona=10, szerPiasta=.0095, szerRant=.016, wklesl=.026, grubosc=.04, kolor=3),
    "BRAXHORN 20": W_(ramiona=10, podwojne=True, rozstaw=.052, szerPiasta=.0085, szerRant=.0105, wklesl=.052, grubosc=.044, kolor=0, poler=True, toczona=True),
    "RACING 6": W_(ramiona=6, podwojne=True, rozstaw=.095, skret=.12, szerPiasta=.011, szerRant=.014, wklesl=.04, grubosc=.045, kolor=4, poler=True),
    "SPLIT 5": W_(ramiona=5, podwojne=True, rozstaw=.075, szerPiasta=.013, szerRant=.016, wklesl=.072, grubosc=.052, kolor=1, poler=True, toczona=True),
    "GT 6": W_(ramiona=6, szerPiasta=.021, szerRant=.032, wklesl=.058, grubosc=.05, kolor=3),
    # the classics (Polonez, 125p, 126p, Nysa, Żuk): a pressed steel wheel - a shallow dished disc in silver paint with its
    # ring of vent holes, a big chrome hubcap over the nuts
    "STALOWA": W_(ramiona=0, wklesl=.024, kolor=5, kolpak=.118, otwory=8),
}


class Batch:
    def __init__(self): self.p = {}

    def _of(self, m): return self.p.setdefault(m, ([], [], []))

    def tri(self, m, a, b, c, na=None, nb=None, nc=None):
        V, N, F = self._of(m); n = np.cross(b - a, c - a); l = np.linalg.norm(n)
        if l < 1e-14: return
        n = n / l; i = len(V); V += [a, b, c]; N += [na if na is not None else n, nb if nb is not None else n, nc if nc is not None else n]
        F.append([i, i + 1, i + 2])

    def quad(self, m, a, b, c, d, ns=None):
        ns = ns or [None] * 4
        self.tri(m, a, b, c, ns[0], ns[1], ns[2]); self.tri(m, a, c, d, ns[0], ns[2], ns[3])

    def surface(self, m, P, nu, nv, flip=False):
        def nrm(u, v):
            e = 1e-3; du = P(min(1, u + e), v) - P(max(0, u - e), v); dv = P(u, min(1, v + e)) - P(u, max(0, v - e))
            n = np.cross(du, dv); l = np.linalg.norm(n)
            if l < 1e-14:
                uu, vv = min(max(u, .02), .98), min(max(v, .02), .98)
                return nrm(uu, vv) if (uu != u or vv != v) else np.array([0, 0, 1.])
            return n / l
        for i in range(nu):
            for j in range(nv):
                u0, u1, v0, v1 = i / nu, (i + 1) / nu, j / nv, (j + 1) / nv
                a, b, c, d = P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1)
                if np.sum((a - b) ** 2) + np.sum((c - d) ** 2) < 1e-12: continue
                q = [a, b, c, d]; uv = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
                if flip: q = q[::-1]; uv = uv[::-1]
                face = np.cross(q[1] - q[0], q[2] - q[0])
                if np.linalg.norm(face) < 1e-14: face = np.cross(q[2] - q[0], q[3] - q[0])
                ns = []
                for uu, vv in uv:
                    n = nrm(uu, vv); ns.append(n if np.dot(n, face) >= 0 else -n)
                self.quad(m, *q, ns=ns)

    def cylinder(self, m, base, radius, height, sides, Rm, top=True, bottom=False, top_r=-1.):
        """the C# Cylinder: its axis the rotation's local +y"""
        if top_r < 0: top_r = radius
        up = Rm @ np.array([0, 1., 0])
        for i in range(sides):
            a0, a1 = i * 2 * math.pi / sides, (i + 1) * 2 * math.pi / sides
            d0 = Rm @ np.array([math.cos(a0), 0, math.sin(a0)]); d1 = Rm @ np.array([math.cos(a1), 0, math.sin(a1)])
            b0, b1 = base + d0 * radius, base + d1 * radius; t0, t1 = base + up * height + d0 * top_r, base + up * height + d1 * top_r
            self.quad(m, b1, b0, t0, t1)
            if top and top_r > 0: self.tri(m, base + up * height, t1, t0)
            if bottom: self.tri(m, base, b0, b1)


def obrot(b, m, a, e, zew):
    """one edge (a -> e) of a section (r, z) turned round the axis, its faces out of the solid"""
    a, e = np.asarray(a, float), np.asarray(e, float)
    if np.sum((e - a) ** 2) < 1e-10: return
    def P(u, v):
        q = a + (e - a) * u; f = v * 2 * math.pi
        return np.array([math.cos(f) * q[0], math.sin(f) * q[0], q[1]])
    u0, v0 = .5, .5 / Boki
    du = P(.6, v0) - P(.4, v0); dv = P(u0, v0 + .2 / Boki) - P(u0, v0 - .2 / Boki); f0 = v0 * 2 * math.pi
    chce = np.array([math.cos(f0) * zew[0], math.sin(f0) * zew[0], zew[1]])
    b.surface(m, P, 1, Boki, np.dot(np.cross(du, dv), chce) < 0)


def _zew(a, e, pole):
    d = np.asarray(e) - np.asarray(a); z = np.array([d[1], -d[0]]) if pole > 0 else np.array([-d[1], d[0]])
    return z / (np.linalg.norm(z) + 1e-12)


def _pole(sek): return sum(sek[i][0] * sek[(i + 1) % len(sek)][1] - sek[(i + 1) % len(sek)][0] * sek[i][1] for i in range(len(sek)))


def smooth(a, b_, v): t = min(max((v - a) / (b_ - a), 0), 1); return t * t * (3 - 2 * t)


def ramie(b, m, lico, w, th, strona):
    r0 = .06; r1 = w["miska"] + .006 if w["miska"] > 0 else R - .006
    kat = lambda v: th + w["skret"] * v * (strona if w["krzyz"] else 1) + strona * (w["rozstaw"] * v ** .85 + .004)
    szer = lambda v: w["szerPiasta"] + (w["szerRant"] - w["szerPiasta"]) * v ** 1.2 + w["szerRant"] * .55 * smooth(.8, 1, v)
    zR = -w["dno"] + .004 if w["miska"] > 0 else -.011; dz = strona * .0025 if w["krzyz"] else 0.
    przod = lambda v: zR + dz - (w["wklesl"] - .009 + zR + .011) * (1 - v) ** 1.7
    grub = lambda v: w["grubosc"] + (.03 - w["grubosc"]) * v
    garb = lambda u: .0045 * (1 - u * u)
    def pkt(u, v, z, zw=1.):
        a = kat(v); r = r0 + (r1 - r0) * v; hw = szer(v) * zw
        er = np.array([math.cos(a), math.sin(a), 0]); et = np.array([-math.sin(a), math.cos(a), 0])
        return er * r + et * (u * hw) + np.array([0, 0, z])
    def os_(v): a = kat(v); return np.array([-math.sin(a), math.cos(a), 0])
    def pow_(mm, P, nu, nv, chce):
        du = P(.55, .5) - P(.45, .5); dv = P(.5, .55) - P(.5, .45)
        b.surface(mm, P, nu, nv, np.dot(np.cross(du, dv), chce) < 0)
    nv = 12
    pow_(lico, lambda u, v: pkt(u * 2 - 1, v, przod(v) + garb(u * 2 - 1)), 6, nv, np.array([0, 0, 1.]))
    for s in (-1., 1.):
        pow_(m, lambda u, v, s=s: pkt(s * (1 - .12 * u), v, przod(v) + (przod(v) - grub(v) - przod(v)) * u), 2, nv, os_(.5) * s)
    pow_(m, lambda u, v: pkt((u * 2 - 1) * .88, v, przod(v) - grub(v)), 3, nv, np.array([0, 0, -1.]))


def zbuduj(nazwa):
    """the design into a Batch (materials by name)"""
    w = WZORY[nazwa]; b = Batch(); twarz = FARBA[w["kolor"]]
    sek = [(R - .012, -.013), (R - .009, 0), (Rl - .006, 0), (Rl - .001, -.003), (Rl, -.008), (Rl, -.013),
           (R + .006, -.018), (R, -.025), (R, -.05), (R - .027, -.073), (R - .027, -W + .05), (R, -W + .028), (R, -W + .009),
           (Rl - .007, -W + .004), (Rl - .007, -W - .007), (R - .014, -W - .009), (R - .041, -W + .03), (R - .041, -.074), (R - .02, -.04)]
    pole = _pole(sek)
    for i in range(len(sek)):
        a, e = sek[i], sek[(i + 1) % len(sek)]
        m = (("poler" if w["poler"] else twarz) if 1 <= i <= 5 else twarz if (i == 0 or i >= 15) else "beczka")
        obrot(b, m, a, e, _zew(a, e, pole))
    zH = -w["wklesl"]
    if w["otwory"]:
        # the pressed disc: from the barrel's well (R - .041 at -.074) up to the face, a ring of oval vent holes in it
        tarcza_sek = [(R - .02, -.04), (.19, zH - .006), (.15, zH), (Rh + .03, zH + .004), (Rh, zH + .004)]
        for i in range(len(tarcza_sek) - 1):
            a, e = tarcza_sek[i], tarcza_sek[i + 1]
            if i == 2:            # the band with the holes: a ring of quads skipping the holes
                n_ = w["otwory"]
                def P(u, v, a=a, e=e):
                    q = np.asarray(a) + (np.asarray(e) - np.asarray(a)) * u; f = v * 2 * math.pi
                    return np.array([math.cos(f) * q[0], math.sin(f) * q[0], q[1]])
                nu_, nv_ = 6, n_ * 12
                for ii in range(nu_):
                    for jj in range(nv_):
                        uc, vc = (ii + .5) / nu_, (jj + .5) / nv_
                        fr = (vc * n_) % 1.0
                        if .22 < uc < .78 and .25 < fr < .75: continue          # an oval hole
                        u0, u1, v0, v1 = ii / nu_, (ii + 1) / nu_, jj / nv_, (jj + 1) / nv_
                        A, B, C, D = P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1)
                        n = np.array([0, 0, 1.])
                        b.quad(twarz, A, B, C, D, ns=[n] * 4) if np.dot(np.cross(B - A, C - A), n) > 0 else b.quad(twarz, D, C, B, A, ns=[n] * 4)
            else:
                d = np.asarray(e) - np.asarray(a); obrot(b, twarz, a, e, np.array([-d[1], d[0]]) / (np.linalg.norm(d) + 1e-12))
        # the chrome hubcap: a shallow dome over the hub and the nuts
        rk = w["kolpak"]; prof = [(0, zH + .045), (rk * .45, zH + .041), (rk * .8, zH + .03), (rk * .97, zH + .014), (rk, zH + .004), (rk * .96, zH)]
        for i in range(len(prof) - 1):
            a, e = prof[i], prof[i + 1]; d = np.asarray(e) - np.asarray(a)
            obrot(b, "chrom", a, e, np.array([-d[1], d[0]]) / (np.linalg.norm(d) + 1e-12))
        return b
    piasta = [(0, zH + .004), (Rh - .012, zH + .004), (Rh - .003, zH - .002), (Rh, zH - .012), (Rh, zH - .07), (0, zH - .07)]
    for i in range(len(piasta) - 1):
        a, e = piasta[i], piasta[i + 1]; d = np.asarray(e) - np.asarray(a)
        obrot(b, twarz, a, e, np.array([-d[1], d[0]]) / (np.linalg.norm(d) + 1e-12))
    cap = [(0, zH + .013), (.021, zH + .0122), (.027, zH + .0105), (.03, zH + .007), (.03, zH + .003)]
    for i in range(len(cap) - 1):
        a, e = cap[i], cap[i + 1]; d = np.asarray(e) - np.asarray(a)
        obrot(b, "czerwien" if i == 1 else "dekiel", a, e, np.array([-d[1], d[0]]) / (np.linalg.norm(d) + 1e-12))
    Rz = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)        # Quaternion.Euler(90, 0, 0): local +y to +z
    for i in range(5):
        f = math.pi * .5 + i * 2 * math.pi / 5 + math.pi / 5
        p = np.array([math.cos(f) * Pcd, math.sin(f) * Pcd, zH + .003])
        b.cylinder("beczka", p, .0125, .0035, 16, Rz, True)
        b.cylinder("nakretka", p + [0, 0, .0035], .0098, .0125, 6, Rz, False)
        b.cylinder("nakretka", p + [0, 0, .016], .0098, .003, 12, Rz, True, False, .0075)
    for i in range(w["ramiona"]):
        th = math.pi * .5 + i * 2 * math.pi / w["ramiona"]; lico = "poler" if w["toczona"] else twarz
        if w["podwojne"] or w["krzyz"]: ramie(b, twarz, lico, w, th, -1.); ramie(b, twarz, lico, w, th, 1.)
        else: ramie(b, twarz, lico, w, th, 0.)
    return b
