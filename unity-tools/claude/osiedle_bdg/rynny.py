"""MIASTO R1 — rynny i rury spustowe (wspólne dla Starego Miasta i osiedla).

8.12.2026, 22:45 właściciel: „Takie rzeczy jak na przykład jak rynny dodałyby detale. Masz detale wszędzie?” /
„To na pewno by polepszyło realizm.” 22:50: „wszystko, co podnosi realizm, to proszę do gry włączyć”.
Stan przed: rynny i rury miały tylko pierzeja wschodnia Rynku, Grodzka nad Brdą, blok 40 i Skłodowskiej 16–24.

Wymiary jak w systemach rynnowych z blachy (tytan-cynk / ocynk; sprawdzone 8.12 w poradniku montażu producenta):
- rynna półokrągła 150 mm pod krawędzią połaci, rura spustowa 100 mm (system 150/100);
- obejmy rury do ściany co najwyżej co 2 m;
- pod okapem odsadzka (dwa kolana) od rynny do ściany;
- dolny odcinek 1,6 m z rury żeliwnej 120 mm z kołnierzem (rura wchodzi w chodnik — tak są odwodnione kamienice
  przy ulicach: woda idzie do kanalizacji, nie na chodnik).
Materiały ze skanów (paleta: rynna_cynk / rynna_grafit / rynna_braz / rynna_zeliwo — metal_plate_02 i
rusty_painted_metal z listy pobierania), barwa na budynek wg stałego skrótu nazwy (cynk naturalny, grafit, stary brąz).
Bez kolizji (BraxBydgoszcz.Kolizja: „rynna*”) — rura 10 cm przy ścianie nie zatrzymuje gracza.
"""
import math
import zlib

import numpy as np

from kit import UP, nrm

R_RYNNA = .075          # rynna 150 mm
R_RURA = .05            # rura spustowa 100 mm
R_ZELIWO = .06          # dolny odcinek żeliwny 120 mm
H_ZELIWO = 1.6          # wysokość odcinka żeliwnego nad chodnikiem
ODSTEP = .04            # prześwit między rurą a ścianą (obejma na trzpieniu)
CO_OBEJMA = 2.0         # największy rozstaw obejm
SEG = 6                 # boki przekroju rury (telefon: rura 10 cm z ulicy)
OD_NAROZNIKA = .28      # oś rury od końca elewacji (przy granicy z sąsiadem / narożniku)
DWIE_RURY_OD = 14.0     # elewacja dłuższa niż 14 m: rury na obu końcach
MIN_OKAP = 2.5          # krótszy okap — bez własnej rynny
MATERIALY = (("rynna_cynk", "rynna_zeliwo"), ("rynna_cynk", "rynna_zeliwo"), ("rynna_grafit", "rynna_zeliwo"), ("rynna_braz", "rynna_zeliwo"))
LICZNIK = {"rynny_m": 0.0, "rury": 0, "obejmy": 0}


def material(klucz):
    """(rynna i rura, dolny odcinek) dla budynku — stały wybór z nazwy (te same rynny przy każdym generowaniu)."""
    return MATERIALY[zlib.crc32(str(klucz).encode("utf-8")) % len(MATERIALY)]


def _czworokat(S, g, mat, pts, ns, t, uv):
    """Czworokąt z normalnymi w wierzchołkach; kolejność trójkątów tak, żeby przód patrzył zgodnie z normalnymi."""
    pts = [np.asarray(p, float) for p in pts]
    sr = np.sum(np.asarray(ns, float), axis=0)
    idx = [0, 1, 2, 0, 2, 3] if float(np.dot(np.cross(pts[1] - pts[0], pts[2] - pts[0]), sr)) > 0 else [0, 2, 1, 0, 3, 2]
    S.tri_list(g, mat, pts, ns, t, uv, None, idx)


def os_rynny(p, n_out, r=R_RYNNA):
    """Środek przekroju rynny dla punktu p na krawędzi połaci: krawędź dachu nad tylną częścią rynny, brzeg rynny
    1,5 cm pod krawędzią."""
    return np.asarray(p, float) + np.asarray(n_out, float) * (r * .45) - UP * .015


def rynna(S, g, a, b, n_out, mat="rynna_cynk", r=R_RYNNA, seg=5):
    """Rynna półokrągła wzdłuż krawędzi połaci a→b (punkty 3D na krawędzi dachu), n_out — poziomo na zewnątrz budynku.
    Blacha widoczna z obu stron (z ulicy spód, z okien i z góry wnętrze), denka na końcach. Zwraca (ca, cb) — oś rynny."""
    a = np.asarray(a, float); b = np.asarray(b, float); n_out = nrm(np.asarray(n_out, float))
    L = float(np.linalg.norm(b - a))
    if L < .3: return None
    t = (b - a) / L; ca, cb = os_rynny(a, n_out, r), os_rynny(b, n_out, r)
    kat = [math.pi + math.pi * k / seg for k in range(seg + 1)]             # od brzegu przy ścianie, dołem, do brzegu od ulicy
    kier = [n_out * math.cos(f) + UP * math.sin(f) for f in kat]
    for k in range(seg):
        d0, d1 = kier[k], kier[k + 1]; u0, u1 = k / seg * math.pi * r, (k + 1) / seg * math.pi * r
        pts = [ca + d0 * r, ca + d1 * r, cb + d1 * r, cb + d0 * r]; uv = [(u0, 0), (u1, 0), (u1, L), (u0, L)]
        _czworokat(S, g, mat, pts, [d0, d1, d1, d0], t, uv)                  # spód (na zewnątrz)
        _czworokat(S, g, mat, pts, [-d0, -d1, -d1, -d0], t, uv)              # wnętrze
    for c, kn in ((ca, -t), (cb, t)):                                       # denka
        pts = [c] + [c + d * r for d in kier]; uv = [(0, 0)] + [(float(np.dot(d, n_out)) * r, float(d[1]) * r) for d in kier]
        for strona in (kn, -kn):
            idx = []
            for k in range(seg):
                tr = [0, 1 + k, 2 + k]
                if float(np.dot(np.cross(pts[tr[1]] - pts[0], pts[tr[2]] - pts[0]), strona)) < 0: tr = [0, 2 + k, 1 + k]
                idx += tr
            S.tri_list(g, mat, pts, strona, n_out, uv, None, idx)
    LICZNIK["rynny_m"] += L
    return ca, cb


def rura_spustowa(S, g, wylot, n_out, odl_sciany, y_dol=0.0, mat="rynna_cynk", mat_zel="rynna_zeliwo", r=R_RURA):
    """Rura spustowa od wylotu rynny do chodnika.
    wylot — punkt 3D na osi rynny; n_out — poziomo na zewnątrz; odl_sciany — odległość osi rynny od lica ściany (m);
    y_dol — poziom chodnika. Króciec pod rynną, odsadzka z dwóch kolan do ściany, pion z obejmami co ≤ 2 m, dolny odcinek
    żeliwny z kołnierzem (schowany 8 cm w chodniku)."""
    wylot = np.asarray(wylot, float); n_out = nrm(np.asarray(n_out, float))
    p0 = wylot - UP * (R_RYNNA - .01)
    przesun = max(0.0, odl_sciany - (r + ODSTEP))
    p1 = p0 - UP * .10
    if przesun > .03:
        p2 = p1 - n_out * przesun - UP * max(.22, przesun * 1.2)          # odsadzka ok. 50° — jak z dwóch kolan 60°
        S.rura(g, mat, p0, p1, r, seg=SEG); S.rura(g, mat, p1, p2, r, seg=SEG)
    else:
        p2 = p1; S.rura(g, mat, p0, p1, r, seg=SEG)
    y_zel = y_dol + H_ZELIWO
    if p2[1] - y_zel < .4:                                                   # niski okap (pawilon): całość z blachy
        dol = np.array([p2[0], y_dol + .02, p2[2]])
        if p2[1] - dol[1] > .15: S.rura(g, mat, p2, dol, r, seg=SEG)
        LICZNIK["rury"] += 1
        return p2, dol
    p3 = np.array([p2[0], y_zel, p2[2]]); p4 = np.array([p2[0], y_dol - .08, p2[2]])
    S.rura(g, mat, p2, p3 - UP * .02, r, seg=SEG)
    S.rura(g, mat_zel, p3 - UP * .06, p4, R_ZELIWO, seg=SEG)
    S.rura(g, mat_zel, p3 - UP * .06, p3 + UP * .03, R_ZELIWO + .014, seg=SEG)                # kołnierz (kielich) żeliwa
    # obejmy: opaska na rurze (trzpień do ściany chowa się za rurą); pierwsza tuż pod odsadzką, ostatnia nad żeliwem
    Lv = float(p2[1] - p3[1]); n = max(2, int(math.ceil(Lv / CO_OBEJMA)))
    for k in range(n):
        y = p2[1] - .18 - (Lv - .45) * k / (n - 1)
        c = np.array([p2[0], y, p2[2]])
        S.rura(g, mat, c - UP * .02, c + UP * .02, r + .011, seg=SEG)
        LICZNIK["obejmy"] += 1
    c = np.array([p2[0], y_dol + H_ZELIWO * .5, p2[2]])                     # obejma żeliwa
    S.rura(g, mat_zel, c - UP * .025, c + UP * .025, R_ZELIWO + .012, seg=SEG)
    LICZNIK["rury"] += 1
    return p2, p4


def okap(S, g, a, b, n_out, wysieg, y_dol=0.0, klucz=None, rury="koniec", przedluz=(0.0, 0.0), od_naroznika=OD_NAROZNIKA):
    """Rynna na całym okapie a→b (punkty 3D na licu ściany, na wysokości krawędzi połaci) z rurami spustowymi.
    wysieg — wysięg okapu poza lico (krawędź połaci = lico + n_out · wysieg); rury: 'koniec' (przy b), 'poczatek',
    'oba', 'brak' albo 'auto' (jedna przy końcu, od 14 m na obu końcach); przedluz — wydłużenie rynny poza a / b
    (narożnik dwóch okapów); od_naroznika — oś rury od końca elewacji (pierzeje ze zdjęć: rura na samej granicy
    kamienic, 8 cm — tam nigdy nie ma okna ani witryny). Zwraca liczbę rur."""
    a = np.asarray(a, float); b = np.asarray(b, float); n_out = nrm(np.asarray(n_out, float))
    L = float(np.linalg.norm(b - a))
    if L < MIN_OKAP: return 0
    t = (b - a) / L; mat, zel = material(klucz if klucz is not None else g)
    ea = a + n_out * wysieg - t * przedluz[0]; eb = b + n_out * wysieg + t * przedluz[1]
    osie = rynna(S, g, ea, eb, n_out, mat)
    if osie is None: return 0
    if rury == "auto": rury = "oba" if L > DWIE_RURY_OD else "koniec"
    miejsca = {"koniec": [L - od_naroznika], "poczatek": [od_naroznika], "oba": [od_naroznika, L - od_naroznika], "brak": []}[rury]
    odl = wysieg + R_RYNNA * .45
    for s in miejsca:
        p = os_rynny(a + n_out * wysieg + t * s, n_out)
        rura_spustowa(S, g, p, n_out, odl, y_dol, mat, zel)
    return len(miejsca)
