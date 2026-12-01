"""Szkielet postaci Areny w Pythonie: pozy BAP1, świat kości, IK dwóch kości (jak w grze), skinning 8 wpływów.
Osie three.js (y w górę); postać Areny patrzy w +x."""
import gzip, json, struct
import numpy as np


def m4(a):
    return np.array(a, dtype=np.float64).reshape(4, 4).T


def q2m(q):
    x, y, z, w = q
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
                     [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])


def z_do(a, b):
    """Najmniejszy obrót (3×3) przenoszący kierunek a na kierunek b (jak Quaternion.FromToRotation)."""
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b)
    v = np.cross(a, b); c = float(np.dot(a, b))
    if c < -.999999:
        o = np.cross(a, [1, 0, 0]) if abs(a[0]) < .9 else np.cross(a, [0, 1, 0]); o /= np.linalg.norm(o)
        return 2 * np.outer(o, o) - np.eye(3)
    K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + K + K @ K / (1 + c)


class Postac:
    def __init__(self, kat):
        self.kat = kat
        self.model = json.loads(gzip.open(kat + '/model.bytes').read())
        self.conf = json.loads(gzip.open(kat + '/config.bytes').read())
        self.nodes = self.model['nodes']
        self.po_sciezce = {nd['path']: i for i, nd in enumerate(self.nodes)}
        self.po_nazwie = {nd['name']: i for i, nd in enumerate(self.nodes)}
        self._akcje = {}

    def akcja(self, nazwa):
        if nazwa not in self._akcje:
            b = gzip.open(self.kat + '/actions/' + nazwa + '.bytes').read()
            assert b[:4] == b'BAP1'
            n, f = struct.unpack_from('<ii', b, 4); o = 12; sc = []
            for i in range(n):
                l, = struct.unpack_from('<i', b, o); o += 4; sc.append(b[o:o+l].decode()); o += l
            czasy = np.frombuffer(b, dtype='<f4', count=f, offset=o).copy(); o += 4 * f
            w = np.frombuffer(b, dtype='<f4', count=n*f*10, offset=o).reshape(f, n, 10)
            self._akcje[nazwa] = (sc, czasy - czasy[0], w)
        return self._akcje[nazwa]

    def lokal(self, akcja=None, klatka=0):
        lok = [m4(n['matrix']) for n in self.nodes]
        if akcja:
            sc, cz, w = self.akcja(akcja); k = min(max(klatka, 0), len(cz) - 1)
            for j, s in enumerate(sc):
                if s in self.po_sciezce:
                    v = w[k, j]; m = np.eye(4); m[:3, :3] = q2m(v[3:7]) * np.array(v[7:10])[None, :]; m[:3, 3] = v[0:3]
                    lok[self.po_sciezce[s]] = m
        return lok

    def swiat(self, lok):
        out = [None] * len(self.nodes)
        for i, nd in enumerate(self.nodes):
            out[i] = lok[i] if nd['parent'] < 0 else out[nd['parent']] @ lok[i]
        return out

    def i(self, nazwa):
        return self.po_nazwie[nazwa if nazwa.startswith('mixamorig') else 'mixamorig' + nazwa]

    def pozycja(self, sw, nazwa):
        return sw[self.i(nazwa)][:3, 3].copy()

    def obroc_kosc(self, lok, sw, idx, R):
        """Dokłada obrót świata R (3×3) do kości idx (w miejscu przegubu) — zmienia lokalną macierz."""
        rodzic = sw[self.nodes[idx]['parent']]
        W = sw[idx].copy(); W[:3, :3] = R @ W[:3, :3]
        lok[idx] = np.linalg.inv(rodzic) @ W

    def ik_ramie(self, lok, strona, cel, biegun, kosci=('Arm', 'ForeArm', 'Hand')):
        """IK dwóch kości (ramię–przedramię) jak BraxObozLina.IK: nadgarstek do `cel`, łokieć w stronę `biegun`."""
        a, b, c = (self.i(strona + k) for k in kosci)
        sw = self.swiat(lok)
        A, B, C = sw[a][:3, 3], sw[b][:3, 3], sw[c][:3, 3]
        l1, l2 = np.linalg.norm(B - A), np.linalg.norm(C - B)
        d = cel - A; dl = np.clip(np.linalg.norm(d), 1e-4, (l1 + l2) * .999); dn = d / np.linalg.norm(d)
        p = biegun - A; p = p - dn * np.dot(p, dn); p = p / max(np.linalg.norm(p), 1e-6)
        x = (l1 * l1 - l2 * l2 + dl * dl) / (2 * dl); h = np.sqrt(max(l1 * l1 - x * x, 0))
        B2 = A + dn * x + p * h; C2 = A + dn * dl
        self.obroc_kosc(lok, sw, a, z_do(B - A, B2 - A))
        sw = self.swiat(lok)
        B, C = sw[b][:3, 3], sw[c][:3, 3]
        self.obroc_kosc(lok, sw, b, z_do(C - B, C2 - B))
        return lok

    def ik_noga(self, lok, strona, cel, biegun):
        return self.ik_ramie(lok, strona, cel, biegun, ('UpLeg', 'Leg', 'Foot'))

    def przysiad(self, lok, glebokosc, kolana_przod):
        """Obniża biodra o `glebokosc`, stopy zostają w miejscu (IK nóg, kolana w stronę `kolana_przod`)."""
        sw = self.swiat(lok)
        stopy = {s: self.pozycja(sw, s + 'Foot') for s in ('Left', 'Right')}
        h = self.i('Hips'); rodzic = sw[self.nodes[h]['parent']]
        W = sw[h].copy(); W[1, 3] -= glebokosc; lok[h] = np.linalg.inv(rodzic) @ W
        sw = self.swiat(lok)
        for s, cel in stopy.items():
            kolano = self.pozycja(sw, s + 'Leg')
            self.ik_noga(lok, s, cel, kolano + kolana_przod * .5)
        return lok

    def skin(self, sw, bez_broni=True):
        wyj = []
        for me in self.model['meshes']:
            if bez_broni and not me['bones']:
                continue
            A = me['attributes']
            P = np.array(A['position']['array'], dtype=np.float64).reshape(-1, 3)
            N = np.array(A['normal']['array'], dtype=np.float64).reshape(-1, 3)
            UV = np.array(A['uv']['array'], dtype=np.float64).reshape(-1, 2)
            bind = m4(me['bindMatrix'])
            kosci = np.stack([sw[b] @ m4(inv) for b, inv in zip(me['bones'], me['inverses'])])
            idx = np.concatenate([np.array(A['skinIndex']['array']).reshape(-1, 4), np.array(A['skinIndex2']['array']).reshape(-1, 4)], 1).astype(int)
            wag = np.concatenate([np.array(A['skinWeight']['array']).reshape(-1, 4), np.array(A['skinWeight2']['array']).reshape(-1, 4)], 1)
            wag = wag / np.maximum(wag.sum(1, keepdims=True), 1e-9)
            Ph = np.c_[P, np.ones(len(P))] @ bind.T
            S = np.einsum('vk,vkij->vij', wag, kosci[idx])
            Pw = np.einsum('vij,vj->vi', S, Ph)[:, :3]
            Nw = np.einsum('vij,vj->vi', S[:, :3, :3], N @ bind[:3, :3].T)
            Nw /= np.maximum(np.linalg.norm(Nw, axis=1, keepdims=True), 1e-9)
            if me.get('index'):
                ix = np.array(me['index'], dtype=int); Pw, Nw, UV = Pw[ix], Nw[ix], UV[ix]
            wyj.append(np.c_[Pw, Nw, UV])
        return np.concatenate(wyj)

    def stopy(self, sw):
        return min(sw[self.i(b)][1, 3] for b in ('LeftToeBase', 'RightToeBase', 'LeftFoot', 'RightFoot'))
