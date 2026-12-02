"""MIASTO R1 — pierzeja Starego Portu od kamienicy Rosenthala do Mostu Bernardyńskiego, 1:1 wg zdjęć właściciela
(2.12.2026, 02:18–02:19, IMG_2957–2958, 2983–2989, 3001–3043; satelita IMG_3044–3047; właściciel 02:17: „takie znaczne
budynki zrób perfekcyjnie, bo to znane w Bydgoszczy są”, 04:17: „zrób to do końca”).

Budynki (obrysy OSM bez zmian, lica od strony ulicy Stary Port / Brdy):
  • Stary Port 3 (w139275361; IMG_2957, 2958, 3030–3032, 3040): kremowa, 5 kondygnacji, 7 osi, w środku balkony I–III p.,
    parter boniowany: od Rosenthala bank z dwoma wielkimi oknami półkolistymi (szyld zmieniony: BANK), dalej restauracja
    (IMG_3036: ciemny kaseton, łuk z kwiatów — nazwa zmieniona: RISTORANTE), drzwi nr 5, zielone drzwi bramy.
  • Stary Port 7 (w139275380; IMG_2957–2958, 3037–3039): jasnokremowa, 5 kondygnacji, 6 osi, balkony kute na 2. i 5. osi,
    wsporniki-konsole, parter z witrynami.
  • Pocztowa 1 (w139275356; IMG_2958, 3026–3029): biało-szara, 4 kondygnacje + poddasze, pisany napis „Apartamenty Stary
    Port” nad I p. (nazwa ulicy — bez zmiany), parter z witrynami; ściana od Pocztowej z oknami.
  • Poczta Główna, Jagiellońska 6 (w139276451; IMG_2958, 2983, 2985, 3021–3029): neogotyk z czerwonej cegły — cokół
    granitowy z okienkami piwnic, okna parteru z łukiem odcinkowym, I p. półkoliste w obramieniach z ciemnej cegły,
    pasy wzorów z czarnej cegły (krzyżyki, romby), fryz z ząbków pod gzymsem, szczyty schodkowe z pinaklami, stromy dach
    z dachówki z lukarnami, wieżyczka zegarowa na narożniku od Pocztowej (IMG_3029: tarcza zegara w szczycie);
    od Starego Portu brama z kutymi wrotami między ceglanymi filarami (IMG_3022).
  • Spichrz, Stary Port 13 (w89654068; IMG_2986, 3012–3016): mur pruski — ciemne belki, wypełnienie z czerwonej cegły,
    3 kondygnacje, małe okna z czarnymi okiennicami, wysoki dach z dachówki z dwoma rzędami długich lukarn, pisany szyld
    na ścianie od Brdy (nazwa zmieniona: „Spichrz 13”).
  • Stary Port 15 (w381334400; IMG_2987–2988, 3006–3011): współczesny — ciemnoszara cegła, 4 kondygnacje wąskich wysokich
    okien, nad nimi dwie kondygnacje z czarnego szkła cofnięte schodkowo, w parterze restauracje (RESTAURACJA).
  • Stary Port 17 (w139276449; IMG_2988, 3009): jasnoszara, 4 kondygnacje + łupkowe poddasze z lukarnami, napis
    „STARY PORT 17” na fasadzie.
  • Stary Port 19 (w139276454; IMG_2998, 2.12 16:50 poprawka: IMG_2989 to budynek przy Rybim Rynku, nie ten): kamienica
    z czerwonej (różowawej) cegły, 5 kondygnacji, okna z łukiem odcinkowym, gzymsy kordonowe z cegły, gzyms koronujący
    na kroksztynach; od pawilonu ślepa ściana z cegły.
  • Stary Port 21 (w139276443; IMG_3001–3002, 2998): grafitowy pawilon z blachy na rąbek, wysoki (~7,4 m), w dole rząd
    niskich okien, wyżej wysokie szyby.
  • Pawilon przy hotelu, Bernardyńska 13 (w139276461; IMG_3001–3002): grafitowy, parterowy, duże szyby.
  • Hotel, Stary Port 21 (w139276455; IMG_3001–3005, 2996): podstawa z czerwonej cegły (2 kondygnacje), wieża z niebieskiego
    szkła do ok. 33 m (siatka słupków), szyld zmieniony: HOTEL.
Pozostałe budynki pasa (Bernardyńska 13 i 15, podwórza Jagiellońskiej 8–12) — bez zdjęć: generator, lista do właściciela.
"""

import math

import numpy as np
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm
from pierzeja_wsch import Lico, _czesci, polac
from pierzeja_pld import okna, boniowanie, tralki_pas
from pierzeja_pn import lico, obram, gzyms_glowny, balkon, lizeny, luk, reszta_scian, dach, dach_spadzisty, stozek
from plac_teatralny import Ciag, otwory, _snap, _bryla, szczyt
import szyldy3d as SZ

OSM = {"sp3": "w139275361", "sp7": "w139275380", "apart": "w139275356", "poczta": "w139276451", "sp13": "w89654068",
       "sp15": "w381334400", "sp17": "w139276449", "sp19": "w139276454", "pawilon": "w139276443", "hotel": "w139276455", "pawilon_hotelu": "w139276461"}
WSZYSTKIE = set(OSM.values())
LICA = {
    "sp3": [(-49.3, -88.7), (-32.2, -95.2)],
    "sp7": [(-32.2, -95.2), (-16.5, -101.1)],
    "apart": [(-16.5, -101.1), (1.4, -107.5)],
    "apart_pocztowa": [(1.4, -107.5), (11.9, -77.8)],
    "poczta": [(16.0, -119.9), (53.9, -134.0)],
    "poczta_rog": [(53.9, -134.0), (55.5, -129.9), (57.7, -124.1)],
    "poczta_naroznik": [(16.0, -119.9), (12.9, -114.5)],
    "poczta_pocztowa": [(13.8, -111.8), (14.9, -108.3), (15.5, -107.8), (21.6, -85.7), (22.5, -82.9), (23.0, -82.9), (23.7, -80.7),
                        (23.4, -80.4), (24.4, -77.7), (25.1, -77.9), (27.4, -70.8), (27.1, -70.4), (33.5, -49.4)],
    "sp13": [(92.2, -159.0), (118.3, -169.4)],
    "sp13_zach": [(97.0, -147.0), (92.2, -159.0)],
    "sp13_wsch": [(118.3, -169.4), (123.1, -157.4)],
    "sp13_pn": [(123.1, -157.4), (97.0, -147.0)],
    "sp15": [(124.5, -172.0), (143.9, -180.7)],
    "sp15_zach": [(134.1, -148.9), (128.3, -162.8), (124.5, -172.0)],
    "sp17": [(143.9, -180.7), (165.3, -190.2)],
    "sp19": [(165.3, -190.2), (189.2, -202.5)],
    "sp19_wsch": [(189.2, -202.5), (194.5, -192.5)],
    "pawilon": [(192.3, -203.6), (203.9, -209.5)],
    "pawilon_wsch": [(203.9, -209.5), (212.2, -184.7)],
    "hotel": [(213.2, -212.5), (238.5, -220.6)],
    "pawilon_hotelu": [(213.2, -212.5), (212.1, -216.2), (228.9, -228.1), (229.8, -226.0), (233.8, -227.2), (236.8, -225.9), (238.5, -220.6)],
    "hotel_zach": [(217.0, -198.8), (213.2, -212.5)],
    "hotel_wsch": [(238.5, -220.6), (243.1, -207.0)],
}
H = {"sp3": 18.4, "sp7": 18.0, "apart": 16.4, "poczta": 11.0, "sp13": 9.8, "sp15": 14.2, "sp17": 15.0, "sp19": 17.2, "pawilon": 7.4, "hotel": 7.6, "pawilon_hotelu": 4.4}
H_HOTEL_WIEZA = 33.0
H_SP15_GORA = 20.6


def _witryny(F, k_nr, lista, mat_rama="pt_rama"):
    """Witryny i drzwi parteru: [(rodzaj, polygon)] w układzie lica F."""
    for rodzaj, q in lista:
        a, b, c_, d_ = q.bounds
        if rodzaj == "drzwi":
            F.drzwi(q, mat_rama, gl=.3, k_nr=k_nr)
        else:
            F.okno(q, k_nr, gl=.25, mat_ramy=mat_rama, slupki=[(a + c_) / 2] if c_ - a > 2.0 else [], rygle=[d_ - .5])
        k_nr += 1
    return k_nr


def _rzedy(F, k_nr, osie, rzedy, w, **kw):
    for v0, v1, nad in rzedy:
        k_nr = okna(F, dict(us=osie, v0=v0, v1=v1, w=w, nad=nad, **kw), k_nr)
    return k_nr


# ------------------------------------------------------------------------------------------------ kamienice 3 i 7
def sp3(C, k_nr, S, g):
    Hh = H["sp3"]; F = C.seg[0][1]; L = F.L
    osie = [L * (i + .5) / 7 for i in range(7)]; dx = L / 7
    rz = ((5.2, 7.25, "gzyms"), (8.5, 10.45, "trojkat"), (11.7, 13.55, "segment"), (14.6, 16.2, None))
    parter = [("okno", luk(osie[0] + .2, .6, 1.25, 2.9)), ("okno", luk(osie[1] + .7, .6, 1.25, 2.9)),
              ("drzwi", box(osie[2] + .3, 0, osie[2] + 1.5, 3.1)), ("okno", box(osie[3] - .9, .6, osie[4] + .9, 3.4)),
              ("drzwi", box(osie[5] - .45, 0, osie[5] + .45, 2.8)), ("drzwi", box(osie[6] - .6, 0, osie[6] + .6, 3.2))]
    pq = [q for _, q in parter]
    F.sciana("sp_parter3", 0, 4.6, pq)
    F.sciana("sp_krem3", 4.6, Hh, otwory(osie, [(a, b) for a, b, _ in rz], 1.2))
    k_nr = _witryny(F, k_nr, parter)
    boniowanie(F, "sp_parter3", .45, 4.4, pq, krok=.42, d=.03)
    k_nr = _rzedy(F, k_nr, osie, rz, 1.2, rama="pt_rama_jasna", opaska="sp_gzyms", parapet="sp_gzyms", gl=.2)
    F.gzyms("sp_gzyms", 0, L, 4.6, [(.1, .08), (.14, .18)])
    F.gzyms("sp_gzyms", 0, L, 8.05, [(.07, .05)]); F.gzyms("sp_gzyms", 0, L, 11.25, [(.07, .05)])
    lizeny(F, [osie[2] - dx / 2, osie[4] + dx / 2], 4.6, Hh - 1.2, w=.42, mat="sp_gzyms")
    for v in (5.05, 8.3, 11.5):                                           # balkony kute na trzech środkowych osiach
        balkon(F, osie[2] - .8, osie[4] + .8, v, d=.9)
    gzyms_glowny(F, Hh - 1.05, "sp_gzyms", zabki=True)
    SZ.szyld(F, "sp_szyld_bank", osie[0] - .9, osie[1] + 1.6, 3.55, 4.25)
    SZ.szyld(F, "sp_szyld_ristorante", osie[3] - 1.0, osie[4] + 1.0, 3.55, 4.25)
    ramka = box(osie[3] - 1.25, 0, osie[4] + 1.25, 3.75).difference(box(osie[3] - 1.0, 0, osie[4] + 1.0, 3.5))   # łuk z kwiatów (IMG_3036)
    F.relief("sp_kwiaty", ramka, .22)
    return k_nr


def sp7(C, k_nr, S, g):
    Hh = H["sp7"]; F = C.seg[0][1]; L = F.L
    osie = [L * (i + .5) / 6 for i in range(6)]
    rz = ((5.1, 7.1, "gzyms"), (8.3, 10.2, "gzyms"), (11.4, 13.2, None), (14.3, 15.9, None))
    parter = [("okno", box(.5, .55, osie[1] + .6, 3.5)), ("drzwi", box(osie[2] - .6, 0, osie[2] + .6, 3.1)),
              ("okno", box(osie[3] - .7, .55, osie[4] + .7, 3.5)), ("drzwi", box(osie[5] - .55, 0, osie[5] + .55, 3.0))]
    F.sciana("sp_parter7", 0, 4.5, [q for _, q in parter])
    F.sciana("sp_krem7", 4.5, Hh, otwory(osie, [(a, b) for a, b, _ in rz], 1.15))
    k_nr = _witryny(F, k_nr, parter)
    k_nr = _rzedy(F, k_nr, osie, rz, 1.15, rama="pt_rama_jasna", opaska="sp_gzyms", parapet="sp_gzyms", gl=.2)
    F.gzyms("sp_gzyms", 0, L, 4.5, [(.1, .08), (.14, .16)])
    for v in (7.95, 11.15, 14.05): F.gzyms("sp_gzyms", 0, L, v, [(.06, .05)])
    for i in (1, 4):
        for v in (5.0, 8.2, 11.3): balkon(F, osie[i] - .95, osie[i] + .95, v, d=.75)
    gzyms_glowny(F, Hh - 1.05, "sp_gzyms", zabki=True)
    SZ.szyld(F, "sp_szyld_sklep", osie[3] - .6, osie[4] + .6, 3.6, 4.2)
    return k_nr


def apart(C, k_nr, S, g, pocztowa=False):
    Hh = H["apart"]; F = C.seg[0][1]; L = F.L
    n = max(3, int(L // 2.7)); osie = [L * (i + .5) / n for i in range(n)]
    rz = ((4.9, 6.75, "gzyms"), (8.9, 10.7, None), (11.9, 13.7, None))
    if pocztowa:
        parter = [("okno", box(u - .8, .9, u + .8, 3.0)) for i, u in enumerate(osie) if i != 1] + [("drzwi", box(osie[1] - .6, 0, osie[1] + .6, 3.0))]
    else:
        parter = [("okno", box(.5, .5, osie[1] + .7, 3.4)), ("drzwi", box(osie[2] - .6, 0, osie[2] + .6, 3.0)),
                  ("okno", box(osie[3] - .7, .5, osie[n - 2] + .7, 3.4)), ("drzwi", box(osie[n - 1] - .55, 0, osie[n - 1] + .55, 3.0))]
    F.sciana("sp_apart_parter", 0, 4.3, [q for _, q in parter])
    F.sciana("sp_apart", 4.3, Hh, otwory(osie, [(a, b) for a, b, _ in rz], 1.1))
    k_nr = _witryny(F, k_nr, parter, mat_rama="pn_rama_ciemna")
    k_nr = _rzedy(F, k_nr, osie, rz, 1.1, rama="pt_rama_jasna", opaska="sp_gzyms", parapet="sp_gzyms", gl=.18)
    F.gzyms("sp_gzyms", 0, L, 4.3, [(.1, .08), (.14, .15)])
    F.gzyms("sp_gzyms", 0, L, 7.3, [(.06, .05)])
    if not pocztowa:                                                     # pisany napis między I a II p. (IMG_2958, 3029)
        SZ.szyld(F, "sp_szyld_apart", L * .18, L * .82, 7.45, 8.55)
    gzyms_glowny(F, Hh - 1.0, "sp_gzyms", zabki=False)
    return k_nr


# ------------------------------------------------------------------------------------------------ Poczta Główna
def _wzor_krzyzyki(F, u0, u1, v, krok=.9, r=.14, mat="sp_cegla_ciemna"):
    """Pas wzoru z czarnej cegły (IMG_3027, 3029): krzyżyki „X” z cegieł zendrówek co krok."""
    for u in np.arange(u0 + krok / 2, u1 - .2, krok):
        for s in (1, -1):
            q = LineString([(u - r, v - r * s), (u + r, v + r * s)]).buffer(.045, cap_style=2)
            F.relief(mat, q, .02)


def _okno_gotyk(F, k_nr, u, v0, v1, w, luk_="pol", mat_obr="sp_cegla_ciemna", rama="pt_rama"):
    """Okno z łukiem (pol — półkolisty, odc — odcinkowy), obramienie z ciemnej cegły, parapet."""
    r = w / 2
    if luk_ == "pol":
        q = luk(u, v0, r, v1 - r)
    else:
        h_ = .32; Rr = (r * r + h_ * h_) / (2 * h_)
        pts = [(u + Rr * math.sin(a), v1 - h_ - (Rr - h_) + Rr * math.cos(a)) for a in np.linspace(math.asin(r / Rr), -math.asin(r / Rr), 9)]
        q = Polygon([(u - r, v0), (u + r, v0)] + pts + [(u - r, v1 - h_)]).buffer(0)
    F.okno(q, k_nr, gl=.3, mat_ramy=rama, slupki=[u], rygle=[v1 - w * .75]); k_nr += 1
    F.relief(mat_obr, q.buffer(.16, join_style=1).difference(q).difference(box(u - 2, v0 - 1, u + 2, v0 + (v1 - v0) * .55)), .05)
    F.S.box(F.g, "sp_granit", F.P(u - r - .15, v0 - .12, 0), F.t, UP, F.n, w + .3, .12, .14, bez=("-z",))
    return q, k_nr


# Poczta (IMG_2983, 2985 z bliska, 2958, 3021–3029): DWIE wysokie kondygnacje (parter 0–5,2 na granitowym cokole, I p.
# 5,2–9,9), nad I p. pas zielonoszarej glazury i fryz z łuczków, gzyms ~11 m, stromy dach (~58°) z dachówki z rzędem
# lukarn z ostrymi daszkami, wysokie szczyty (wimpergi) z pinaklami, ryzalit wejściowy z portalem ostrołukowym, rozetą
# i parą okien, smukła wieżyczka na narożniku od Pocztowej, latarnia (dzwonnica) na dachu skrzydła wschodniego.
PO_GZ = 11.0                  # okap
PO_KAL = 9.2                  # kalenica nad okapem
PO_D = 12.0                   # głębokość traktu dachu


def _wimperga(F, u, v, w, h, mat="sp_cegla_ciemna"):
    """Trójkątny naczółek z ciemnej cegły nad oknem (IMG_2983: okna I p. z ostrymi „daszkami”)."""
    F.relief(mat, Polygon([(u - w / 2, v), (u + w / 2, v), (u, v + h)]).difference(Polygon([(u - w / 2 + .14, v + .02), (u + w / 2 - .14, v + .02), (u, v + h - .2)])), .07)
    F.relief(mat, LineString([(u, v + h - .05), (u, v + h + .35)]).buffer(.05), .08)


def _fryz(F, u0, u1, v):
    """Pas glazury, fryz z łuczków i gzyms okapowy (IMG_2983: ciemne poziome pasy pod dachem)."""
    F.relief("sp_glazura", box(u0, v - .25, u1, v), .05)
    for u in np.arange(u0 + .2, u1 - .3, .5):
        F.relief("sp_cegla_poczta", luk(u + .2, v + .05, .2, v + .3).difference(luk(u + .2, v + .05, .12, v + .3)), .06)
    F.gzyms("sp_glazura", u0, u1, v + .55, [(.08, .1), (.16, .22), (.26, .42)])


def _lukarna(S, g, F, u, v0, w=1.6, h=2.0, k_nr=0, gl=1.2):
    """Lukarna z ostrym daszkiem: ściana czołowa w licu dachu (cofnięta 0,35 m), okno, boki do połaci, dwuspadowy daszek."""
    o = -.35
    q = box(u - w / 2, v0, u + w / 2, v0 + h)
    ok = box(u - w / 2 + .3, v0 + .2, u + w / 2 - .3, v0 + h - .25)
    tri = Polygon([(u - w / 2 - .12, v0 + h), (u + w / 2 + .12, v0 + h), (u, v0 + h + w * .95)])
    Fl = Lico(F.S, F.g, F.o + F.n * o, F.t, F.n, F.L)
    Fl.tri("sp_cegla_poczta", q.union(tri).difference(ok))
    Fl.okno(ok, k_nr, gl=.12, mat_ramy="pt_rama"); k_nr += 1
    Fl.relief("sp_glazura", tri.difference(tri.buffer(-.12)), .05)
    for s_ in (-1, 1):                                                      # boki lukarny (do wnętrza dachu)
        uu = u + s_ * w / 2
        a = Fl.P(uu, v0, 0); b = Fl.P(uu, v0 + h, 0)
        S.quad(g, "sp_cegla_poczta", a, a - F.n * gl, b - F.n * gl, b, kier=F.t * s_)
    top = Fl.P(u, v0 + h + w * .95, .1)
    for s_ in (-1, 1):                                                      # daszek
        e = Fl.P(u + s_ * (w / 2 + .18), v0 + h - .08, .1)
        polac(S, g, "sp_dach_ciemny", [e, top, top - F.n * (gl + .2), e - F.n * (gl + .2)])
    stozek(S, g, "sp_glazura", top + UP * .02, top + UP * .55, .05, .01, seg=4)
    return k_nr


def _szczyt_poczty(S, g, F, uc, wsz, v0, hs, k_nr, okna_=2, rozeta=False, schodki=True):
    """Wysoki szczyt (wimperga): ostry trójkąt z pinaklami po bokach i na szczycie, ślepe ostrołukowe blendy, okna."""
    a, b = uc - wsz / 2, uc + wsz / 2
    if schodki:
        pts = [(a, v0), (b, v0), (b, v0 + .6)]
        for k in range(1, 5):
            f = k / 5; pts += [(b - wsz / 2 * f + .0, v0 + .6 + hs * f - .5), (b - wsz / 2 * f, v0 + .6 + hs * f)]
        pts += [(uc, v0 + hs + .6)]
        for k in range(4, 0, -1):
            f = k / 5; pts += [(a + wsz / 2 * f, v0 + .6 + hs * f), (a + wsz / 2 * f, v0 + .6 + hs * f - .5)]
        pts += [(a, v0 + .6)]
        sz = Polygon(pts).buffer(0)
    else:
        sz = Polygon([(a, v0), (b, v0), (uc, v0 + hs)])
    otw = []
    if okna_ == 2: otw = [luk(uc - wsz * .17, v0 + .9, .38, v0 + 2.4), luk(uc + wsz * .17, v0 + .9, .38, v0 + 2.4)]
    elif okna_ == 1: otw = [luk(uc, v0 + 1.0, .45, v0 + 2.6)]
    k_nr = szczyt(F, a, b, v0, sz, "sp_cegla_poczta", otw, k_nr, gr=.5)
    for du in (-wsz * .34, wsz * .34):                                     # ślepe blendy ostrołukowe
        u_ = uc + du; vv = v0 + .8
        bl = Polygon([(u_ - .28, vv), (u_ + .28, vv), (u_ + .28, vv + hs * .35), (u_, vv + hs * .35 + .45), (u_ - .28, vv + hs * .35)])
        if sz.buffer(-.2).contains(bl): F.relief("sp_glazura", bl, -.06 + .0)
    F.relief("sp_cegla_ciemna", sz.difference(sz.buffer(-.16)).difference(box(a - 1, v0 - 1, b + 1, v0 + .05)), .06)
    if rozeta:
        c = F.P(uc, v0 + hs * .52, .03)
        F.S.rura(F.g, "sp_cegla_ciemna", c, c + F.n * .08, .55, seg=16, kapsle=True)
        F.S.rura(F.g, "witraz", c + F.n * .08, c + F.n * .1, .42, seg=16, kapsle=True)
    for u_, v_, hh in ((a + .15, v0 + .6, 1.5), (b - .15, v0 + .6, 1.5), (uc, v0 + hs + .5, 1.3)):
        p = F.P(u_, v_, -.1)
        S.box(g, "sp_cegla_poczta", p - F.t * .16 + F.n * .06 - UP * .4, F.t, UP, -F.n, .32, .6, .32)
        stozek(S, g, "sp_cegla_poczta", p + UP * .2, p + UP * hh, .17, .02, seg=4)
        stozek(S, g, "sp_glazura", p + UP * hh, p + UP * (hh + .25), .03, .01, seg=4)
    return k_nr


def _okna_poczty(F, k_nr, us, wimp=True, par=1.25):
    """Okna parteru (łuk odcinkowy, 1,2–4,1 m) i I p. (półkoliste 5,9–8,7 m) z naczółkami; parapety granitowe."""
    for u in us:
        _, k_nr = _okno_gotyk(F, k_nr, u, 1.35, 4.15, par, luk_="odc")
        _, k_nr = _okno_gotyk(F, k_nr, u, 5.95, 8.75, par * .95, luk_="pol")
        if wimp: _wimperga(F, u, 8.95, par * .95 + .5, .75)
    return k_nr


def poczta_front(C, k_nr, S, g, szczyty=True, zegar=False, lukarny=True):
    """Lico Poczty (każdy odcinek ciągu): cokół granitowy, 2 kondygnacje, pasy glazury, wzory, fryz, gzyms, lukarny."""
    Hh = PO_GZ
    for us, F in C.seg:
        L = F.L
        if L < 1.2:
            F.sciana("sp_cegla_poczta", 0, Hh); continue
        n = max(1, int(round(L / 3.0))); osie = [L * (i + .5) / n for i in range(n)]
        q_all = []
        for u in osie:
            q_all += [box(u - .62, 1.35, u + .62, 4.15), luk(u, 5.95, .6, 8.75 - .6)]
        piw = [box(u - .4, .25, u + .4, .7) for u in osie]
        F.sciana("sp_granit", 0, 1.0, piw)
        F.sciana("sp_cegla_poczta", 1.0, Hh - .55, q_all)
        for q in piw: F.okno(q, k_nr, gl=.15, mat_ramy="latarnia_czarna"); k_nr += 1
        k_nr = _okna_poczty(F, k_nr, osie)
        F.gzyms("sp_granit", 0, L, 1.0, [(.06, .06)])
        F.relief("sp_glazura", box(0, 5.05, L, 5.3), .04)
        _wzor_krzyzyki(F, 0, L, 4.7, krok=.9, r=.12)
        _fryz(F, 0, L, Hh - .55)
        if lukarny and L > 5:
            for u in osie[::2] if n > 3 else osie:
                k_nr = _lukarna(S, g, F, u, Hh + .35, k_nr=k_nr)
        if szczyty and L > 9:
            k_nr = _szczyt_poczty(S, g, F, L * .5, min(6.5, L * .35), Hh, 8.5, k_nr)
        if zegar and L > 9:
            c = F.P(L * .5, Hh + 4.3, .1)
            S.rura(g, "sp_zegar", c, c + F.n * .05, .55, seg=16, kapsle=True)
            for k in range(12):
                a_ = 2 * math.pi * k / 12; d_ = (F.t * math.cos(a_) + UP * math.sin(a_)) * .45
                S.box(g, "latarnia_czarna", c + d_ + F.n * .05 - F.t * .02, F.t, UP, F.n, .04, .04, .02)
            S.box(g, "latarnia_czarna", c + F.n * .06 - F.t * .02, F.t, UP, F.n, .04, .32, .02)
            S.box(g, "latarnia_czarna", c + F.n * .06 - UP * .02, F.t, UP, F.n, .24, .04, .02)
    return k_nr


def poczta_stary_port(C, k_nr, S, g):
    """Główne lico od Starego Portu (IMG_2983, 2985), ~40 m od narożnika z Pocztową: część zachodnia (3 osie, 3 lukarny),
    szczyt środkowy, część środkowa (3 osie, 3 lukarny), ryzalit wejściowy (portal, rozeta, wimperga), część wschodnia."""
    F = C.seg[0][1]; L = F.L; Hh = PO_GZ
    r0, r1 = L - 9.4, L - 2.6                                              # ryzalit wejściowy
    osie_z = [2.6, 5.4, 8.2]; osie_s = [L * .5 - 2.6, L * .5 + 2.6]; osie_c = [r0 - 6.2, r0 - 3.4]; osie_w = [L - 1.3]
    osie = osie_z + osie_s + osie_c + osie_w
    q_all = []
    for u in osie:
        q_all += [box(u - .62, 1.35, u + .62, 4.15), luk(u, 5.95, .6, 8.75 - .6)]
    portal = luk((r0 + r1) / 2, 0, 1.15, 3.2)
    ryz_ok = [luk((r0 + r1) / 2 - .75, 6.3, .42, 8.9), luk((r0 + r1) / 2 + .75, 6.3, .42, 8.9)]
    for du in (-2.4, 2.4): q_all.append(box((r0 + r1) / 2 + du - .45, 1.6, (r0 + r1) / 2 + du + .45, 4.1))
    piw = [box(u - .4, .25, u + .4, .7) for u in osie]
    F.sciana("sp_granit", 0, 1.0, piw + [portal])
    F.sciana("sp_cegla_poczta", 1.0, Hh - .55, q_all + [portal] + ryz_ok)
    for q in piw: F.okno(q, k_nr, gl=.15, mat_ramy="latarnia_czarna"); k_nr += 1
    k_nr = _okna_poczty(F, k_nr, osie)
    for du in (-2.4, 2.4):
        q = box((r0 + r1) / 2 + du - .45, 1.6, (r0 + r1) / 2 + du + .45, 4.1)
        F.okno(q, k_nr, gl=.25, mat_ramy="pt_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2]); k_nr += 1
    for q in ryz_ok:
        F.okno(q, k_nr, gl=.25, mat_ramy="pt_rama", slupki=[(q.bounds[0] + q.bounds[2]) / 2]); k_nr += 1
        F.relief("sp_cegla_ciemna", q.buffer(.14).difference(q).difference(box(-1, 0, L + 1, 7.6)), .05)
    F.drzwi(portal, "r14_drzwi_braz", gl=.35, k_nr=k_nr); k_nr += 1           # portal ostrołukowy z profilowaniem
    for k in range(3):
        rr = 1.15 + .18 * (k + 1)
        F.relief("sp_cegla_ciemna" if k % 2 else "sp_cegla_poczta", luk((r0 + r1) / 2, 0, rr, 3.2).difference(luk((r0 + r1) / 2, 0, rr - .18, 3.2)), .05 + .05 * k)
    _wimperga(F, (r0 + r1) / 2, 4.6, 3.6, 1.6, mat="sp_cegla_poczta")
    c = F.P((r0 + r1) / 2, 10.1 - .2, .06)                                  # rozeta nad parą okien (IMG_2985)
    S.rura(g, "sp_cegla_ciemna", c - F.n * .04, c + F.n * .08, .62, seg=16, kapsle=True)
    S.rura(g, "witraz", c + F.n * .08, c + F.n * .1, .48, seg=16, kapsle=True)
    for u_ in (r0, r1):                                                     # przypory ryzalitu z pinaklami
        F.relief("sp_cegla_poczta", box(u_ - .35, 1.0, u_ + .35, Hh + 1.2), .35)
        p = F.P(u_, Hh + 1.2, .35)
        stozek(S, g, "sp_cegla_poczta", p, p + UP * 2.4, .3, .03, seg=4)
    F.relief("sp_cegla_poczta", box(r0, 1.0, r1, Hh - .6), .18)              # lico ryzalitu wysunięte
    F.gzyms("sp_granit", 0, L, 1.0, [(.06, .06)])
    F.relief("sp_glazura", box(0, 5.05, L, 5.3), .04)
    _wzor_krzyzyki(F, 0, r0 - .5, 4.7, krok=.9, r=.12)
    _fryz(F, 0, L, Hh - .55)
    for u in osie_z + osie_c:                                               # lukarny z ostrymi daszkami
        k_nr = _lukarna(S, g, F, u, Hh + .4, k_nr=k_nr)
    k_nr = _szczyt_poczty(S, g, F, L * .5, 6.6, Hh, 9.6, k_nr, okna_=2)
    k_nr = _szczyt_poczty(S, g, F, (r0 + r1) / 2, r1 - r0 - .4, Hh, 8.8, k_nr, okna_=1, rozeta=False)
    # wieżyczka narożna od Pocztowej (IMG_2958, 2983: smukła, z pinaklem)
    p = F.P(.0, 0, -.2)
    S.box(g, "sp_cegla_poczta", p - F.t * .7 - F.n * .7, F.t, UP, -F.n, 1.4, Hh + 3.2, 1.4)
    for k in range(3):
        F.relief("sp_glazura", box(-.7, 5.05 + k * 3.3, .7, 5.3 + k * 3.3).intersection(box(0, 0, .7, 99)), .72)
    stozek(S, g, "sp_dach_ciemny", p + UP * (Hh + 3.2), p + UP * (Hh + 8.5), .95, .05, seg=8)
    stozek(S, g, "sp_glazura", p + UP * (Hh + 8.5), p + UP * (Hh + 9.3), .04, .01, seg=4)
    return k_nr


def brama_poczty(S, g, a, b, y0=0.0):
    """Brama dziedzińca (IMG_3022): dwa filary z cegły z kamiennymi kapami, kute wrota dwuskrzydłowe, łuk z cegieł nad."""
    a = np.array([a[0], y0, a[1]]); b = np.array([b[0], y0, b[1]]); L = float(np.linalg.norm(b - a)); t = (b - a) / L
    n = nrm(np.cross(UP, t))
    for p in (a, b - t * .9):
        S.box(g, "sp_cegla_poczta", p - n * .45, t, UP, n, .9, 3.6, .9)
        S.box(g, "sp_granit", p - t * .05 - n * .5 + UP * 3.6, t, UP, n, 1.0, .18, 1.0)
        stozek(S, g, "sp_granit", p + t * .45 + UP * 3.78, p + t * .45 + UP * 4.3, .38, .1, seg=4)
    Lw = L - 1.8; o = a + t * .9
    F = Lico(S, g, o - n * .05, t, n, Lw)
    for k in range(2):
        u0, u1 = k * Lw / 2 + .04, (k + 1) * Lw / 2 - .04
        rama_ = box(u0, .05, u1, 3.1).difference(box(u0 + .08, .13, u1 - .08, 3.02))
        F.relief("latarnia_czarna", rama_, .05, w0=-.025)
        for u in np.arange(u0 + .14, u1 - .05, .13):
            F.relief("latarnia_czarna", box(u - .012, .13, u + .012, 3.02), .025, w0=-.012)
        for v in (.9, 1.9):
            F.relief("latarnia_czarna", box(u0 + .08, v - .02, u1 - .08, v + .02), .03, w0=-.015)
    S.box(g, "sp_cegla_poczta", a + t * .9 - n * .3 + UP * 3.25, t, UP, n, Lw, .35, .6)


# ------------------------------------------------------------------------------------------------ spichrz 13
def mur_pruski(F, k_nr, Hk, v0=0.0, okna_=True, n_pol=None, mat_wyp="sp_cegla_spichrz", belka="belka_ciemna", gora=None):
    """Ściana z muru pruskiego: belki poziome (podwaliny, rygle co kondygnację), słupy co ~1,3 m, zastrzały w polach
    skrajnych, wypełnienie z cegły; małe okna co drugie pole z czarnymi okiennicami (IMG_3012–3014)."""
    L = F.L; n = n_pol or max(2, int(round(L / 1.3))); kr = L / n
    poziom = [v0 + sum(Hk[:i]) for i in range(len(Hk) + 1)]
    otw = []
    if okna_:
        for j in range(len(Hk)):
            for i in range(1, n - 1, 2):
                u = (i + .5) * kr; vb = poziom[j] + Hk[j] * .38
                otw.append(box(u - .36, vb, u + .36, vb + .78))
    top = poziom[-1] if gora is None else gora
    F.sciana(mat_wyp, v0, top, otw)
    for v in poziom:
        F.relief(belka, box(0, v - .1, L, v + .1).intersection(box(0, v0, L, top)), .06)
    for i in range(n + 1):
        F.relief(belka, box(i * kr - .09, v0, i * kr + .09, top), .06)
    for j in range(len(Hk)):
        for i in (0, n - 1):
            a, b = (i * kr, poziom[j] + .1), ((i + 1) * kr, poziom[j + 1] - .1)
            if i == n - 1: a, b = ((i + 1) * kr, poziom[j] + .1), (i * kr, poziom[j + 1] - .1)
            F.relief(belka, LineString([a, b]).buffer(.08, cap_style=2).intersection(box(i * kr, poziom[j], (i + 1) * kr, poziom[j + 1])), .05)
    import zabytki as ZB
    for q in otw:
        F.okno(q, k_nr, gl=.12, mat_ramy="belka_ciemna", slupki=[(q.bounds[0] + q.bounds[2]) / 2]); k_nr += 1
        u0, v0_, u1, v1 = q.bounds
        for s in (-1, 1):                                                # okiennice otwarte (czarne)
            uu0, uu1 = (u0 - .4, u0 - .02) if s < 0 else (u1 + .02, u1 + .4)
            F.relief("sp_okiennica", box(uu0, v0_, uu1, v1), .04, w0=.06)
            for vv in (v0_ + .15, v1 - .15):
                F.relief("latarnia_czarna", box(uu0 + .03, vv - .02, uu1 - .03, vv + .02), .015, w0=.1)
    return k_nr


def spichrz13(S, g, P, k_nr):
    """Spichrz Stary Port 13: mur pruski z cegłą, 3 kondygnacje (3,4 + 3,2 + 3,2 m), dach 55° z dachówki, kalenica wzdłuż
    dłuższego boku, dwa rzędy długich lukarn od Brdy i od podwórza, szczyty z muru pruskiego."""
    Hk = [3.4, 3.2, 3.2]; Hw = sum(Hk)
    Cf = Ciag(S, g, P, LICA["sp13"]); Ct = Ciag(S, g, P, LICA["sp13_pn"])
    Cz = Ciag(S, g, P, LICA["sp13_zach"]); Cw = Ciag(S, g, P, LICA["sp13_wsch"])
    Ff = Cf.seg[0][1]; Lf = Ff.L
    Wd = Cz.seg[0][1].L; a = Wd / 2; tg = math.tan(math.radians(55)); Hs = a * tg
    for C in (Cf, Ct):
        k_nr = mur_pruski(C.seg[0][1], k_nr, Hk)
    for C in (Cz, Cw):
        F = C.seg[0][1]
        k_nr = mur_pruski(F, k_nr, Hk)
        sz = Polygon([(0, Hw), (F.L, Hw), (F.L / 2, Hw + Hs)])
        Fs = Lico(S, g, F.o, F.t, F.n, F.L)
        okn = [box(F.L / 2 - 1.6, Hw + 1.0, F.L / 2 - .9, Hw + 1.9), box(F.L / 2 + .9, Hw + 1.0, F.L / 2 + 1.6, Hw + 1.9), box(F.L / 2 - .35, Hw + 3.6, F.L / 2 + .35, Hw + 4.4)]
        Fs.tri("sp_cegla_spichrz", sz.difference(unary_union(okn)))
        for q in okn: Fs.okno(q, k_nr, gl=.12, mat_ramy="belka_ciemna"); k_nr += 1
        for v in (Hw + 2.6, Hw + 5.0):
            Fs.relief("belka_ciemna", box(0, v - .1, F.L, v + .1).intersection(sz), .06)
        for u in np.arange(F.L / 6, F.L, F.L / 6):
            Fs.relief("belka_ciemna", box(u - .09, Hw, u + .09, Hw + Hs).intersection(sz.buffer(-.05)), .06)
        Fs.relief("deska_ciemna", sz.difference(sz.buffer(-.22)).difference(box(-1, Hw - 1, F.L + 1, Hw + .05)), .1, w0=.05)
    # dach: dwie połacie od okapu (wysunięty 0,45 m) do kalenicy, lukarny ciągłe w dwóch rzędach na obu połaciach
    from pierzeja_wsch import polac
    Lc = Lf; ok = .45
    R = lambda u, w, y: Ff.P(u, y, w)
    ye = Hw - ok * tg
    for s in (0, 1):
        if s == 0: polac(S, g, "sp_dach", [R(-.35, ok, ye), R(Lc + .35, ok, ye), R(Lc + .35, -a, Hw + Hs), R(-.35, -a, Hw + Hs)])
        else: polac(S, g, "sp_dach", [R(-.35, -Wd - ok, ye), R(-.35, -a, Hw + Hs), R(Lc + .35, -a, Hw + Hs), R(Lc + .35, -Wd - ok, ye)])
    for s, w0 in ((1, 0.0), (-1, -Wd)):                                    # lukarny pasmowe (IMG_2986)
        for (f0, f1, h_, u0, u1) in ((.18, .46, .75, 2.2, Lc - 2.2), (.55, .78, .6, 5.0, Lc - 5.0)):
            wa = w0 - s * a * f0 if s > 0 else w0 + a * f0
            wb = w0 - s * a * f1 if s > 0 else w0 + a * f1
            ya = Hw + (Hs * f0); yb = Hw + (Hs * f1)
            # ściana czołowa lukarny (pionowa) z rzędem małych okien
            Fl = Lico(S, g, R(u0, wa, 0) - UP * 0, Ff.t, Ff.n * s, u1 - u0)
            front = box(0, ya, u1 - u0, ya + h_)
            okl = [box(k + .15, ya + .12, k + .85, ya + h_ - .12) for k in np.arange(.3, u1 - u0 - 1.0, 1.35)]
            Fl.tri("deska_ciemna", front.difference(unary_union(okl)))
            for q in okl: Fl.okno(q, k_nr, gl=.06, mat_ramy="belka_ciemna"); k_nr += 1
            # daszek lukarny: od góry ściany do połaci; boczne trójkąty (policzki) z desek
            polac(S, g, "sp_dach", [R(u0 - .2, wa + s * .25, ya + h_ + .05), R(u1 + .2, wa + s * .25, ya + h_ + .05), R(u1 + .2, wb, yb), R(u0 - .2, wb, yb)])
            from pierzeja_wsch import plaski_wielokat
            for uu, kk in ((u0, -Ff.t), (u1, Ff.t)):
                plaski_wielokat(S, g, "deska_ciemna", [R(uu, wa, ya), R(uu, wa, ya + h_), R(uu, wb, yb)], kk)
    S.box(g, "pw_komin", R(Lc * .3, -a + .5, Hw + Hs - 1.2), Ff.t, UP, -Ff.n, .6, 2.0, .6)
    SZ.szyld(Ff, "sp_szyld_spichrz", 1.8, 9.6, 4.2, 5.6)
    return k_nr


# ------------------------------------------------------------------------------------------------ Stary Port 15
def sp15(S, g, P, k_nr):
    """Ciemnoszara cegła, 4 kondygnacje (parter 4,4 m, wyżej 3,25 m), wąskie wysokie okna, czarne szkło 2 kondygnacje
    cofnięte o 1,2 m (schodkowo), restauracje w parterze."""
    Hh = H["sp15"]
    Cf = Ciag(S, g, P, LICA["sp15"]); Cz = Ciag(S, g, P, LICA["sp15_zach"])
    for C, front in ((Cf, True), (Cz, False)):
        for us, F in C.seg:
            L = F.L
            if L < 1.0: F.sciana("sp_scoria", 0, Hh); continue
            n = max(1, int(L // 2.1)); osie = [L * (i + .5) / n for i in range(n)]
            wit = [box(u - .8, .3, u + .8, 3.9) for u in osie] if front else [box(u - .55, .6, u + .55, 3.5) for u in osie[1::2]]
            otw = wit + [box(u - .42, v, u + .42, v + 2.35) for u in osie for v in (5.0, 8.25, 11.5)]
            F.sciana("sp_scoria", 0, Hh, otw)
            for q in otw:
                a_, b_, c_, d_ = q.bounds
                F.okno(q, k_nr, gl=.12, mat_ramy="mo_rama_grafit", rygle=[d_ - .45] if d_ - b_ > 2.5 else []); k_nr += 1
            for v in (4.45, 7.7, 10.95):
                F.relief("sp_scoria_jasna", box(0, v - .06, L, v + .06), .03)
            F.gzyms("mo_rama_grafit", 0, L, Hh - .1, [(.05, .1)])
            if front:
                SZ.szyld(F, "sp_szyld_rest", osie[0] - .6, osie[min(2, n - 1)] + .6, 3.95, 4.4)
                if n > 5: SZ.szyld(F, "sp_szyld_rest", osie[-3] - .6, osie[-1] + .6, 3.95, 4.4)
    # nadbudowa z czarnego szkła (dwie kondygnacje, druga cofnięta)
    for h0, h1, cof in ((Hh, Hh + 3.3, 1.0), (Hh + 3.3, H_SP15_GORA, 2.6)):
        Q = P.buffer(-cof, join_style=2)
        if Q.is_empty: continue
        Q = max(_czesci(Q), key=lambda q: q.area)
        from shapely.geometry.polygon import orient
        pts = list(orient(Q, 1.0).exterior.coords)
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            if math.hypot(x1 - x0, z1 - z0) < .3: continue
            F = lico(S, g, Q, (x0, z0), (x1, z1))
            F.sciana("sp_czarne_szklo", h0, h1)
            for u in np.arange(0, F.L, 1.5):
                F.relief("mo_rama_grafit", box(u - .04, h0, u + .04, h1), .05)
            F.relief("mo_rama_grafit", box(0, h1 - .2, F.L, h1), .06)
            F.relief("mo_rama_grafit", box(0, h0, F.L, h0 + .12), .06)
        dach(S, g, Q, h1)
        if cof < 2.0:                                                   # balustrada szklana tarasu na dachu niższej części
            pass
    dach(S, g, P, Hh)
    return k_nr


# ------------------------------------------------------------------------------------------------ 17, 19
def sp17(C, k_nr, S, g):
    Hh = H["sp17"]; F = C.seg[0][1]; L = F.L
    n = max(5, int(L // 2.8)); osie = [L * (i + .5) / n for i in range(n)]
    rz = ((4.9, 6.75, "gzyms"), (8.1, 9.95, None), (11.3, 13.1, None))
    parter = [("okno", box(u - .6, .9, u + .6, 3.2)) for i, u in enumerate(osie) if i != n // 2] + [("drzwi", box(osie[n // 2] - .7, 0, osie[n // 2] + .7, 3.2))]
    F.sciana("sp_szary17", 0, Hh, [q for _, q in parter] + otwory(osie, [(a, b) for a, b, _ in rz], 1.05))
    k_nr = _witryny(F, k_nr, parter, mat_rama="pt_rama_jasna")
    k_nr = _rzedy(F, k_nr, osie, rz, 1.05, rama="pt_rama_jasna", opaska="sp_gzyms", parapet="sp_gzyms", gl=.18)
    boniowanie(F, "sp_szary17", .4, 4.2, [q for _, q in parter], krok=.45, d=.025)
    F.gzyms("sp_gzyms", 0, L, 4.3, [(.1, .08), (.14, .15)])
    SZ.szyld(F, "sp_szyld_17", osie[n // 2] - 1.5, osie[n // 2] + 1.5, 10.25, 11.0)
    gzyms_glowny(F, Hh - 1.0, "sp_gzyms", zabki=False)
    return k_nr


def sp19(C, k_nr, S, g, slepa=False):
    """Stary Port 19 (IMG_2998): cegła, 5 kondygnacji, okna z łukiem odcinkowym, gzymsy kordonowe, gzyms koronujący
    na kroksztynach; slepa — ściana od pawilonu bez okien (cegła, tylko gzyms)."""
    Hh = H["sp19"]
    for us, F in C.seg:
        L = F.L
        if slepa or L < 3.0:
            F.sciana("sp_cegla19", -.6, Hh); F.gzyms("sp_cegla19_ciemna", 0, L, Hh - .7, [(.12, .08), (.16, .2)]); continue
        n = max(1, int(L // 2.7)); osie = [L * (i + .5) / n for i in range(n)]
        rz = [(.9 + 3.3 * k, .9 + 3.3 * k + 2.0) for k in range(5)]
        q_all = []
        for u in osie:
            for k, (v0, v1) in enumerate(rz):
                if k == 0 and u == osie[n // 2]: q_all.append(("drzwi", box(u - .65, 0, u + .65, 2.9)))
                else: q_all.append(("okno", box(u - .5, v0, u + .5, v1)))
        F.sciana("sp_cegla19", -.6, Hh, [q for _, q in q_all])
        for rodz, q in q_all:
            u0, v0, u1, v1 = q.bounds; uc = (u0 + u1) / 2
            if rodz == "drzwi": F.drzwi(q, "r14_drzwi_braz", gl=.3, k_nr=k_nr); k_nr += 1; continue
            F.okno(q, k_nr, gl=.2, mat_ramy="pt_rama_jasna", slupki=[uc], rygle=[v1 - .55]); k_nr += 1
            r_ = .7; h_ = .22; Rr = (r_ * r_ + h_ * h_) / (2 * h_)                      # nadproże odcinkowe z cegły
            pts = [(uc + Rr * math.sin(a), v1 + h_ - Rr + Rr * math.cos(a)) for a in np.linspace(-math.asin(r_ / Rr), math.asin(r_ / Rr), 9)]
            F.relief("sp_cegla19_ciemna", Polygon([(uc - r_, v1), (uc + r_, v1)] + pts[::-1]).buffer(0).difference(q), .05)
            F.S.box(F.g, "sp_cegla19_ciemna", F.P(u0 - .12, v0 - .1, 0), F.t, UP, F.n, u1 - u0 + .24, .1, .1, bez=("-z",))
        for k in range(1, 5): F.gzyms("sp_cegla19_ciemna", 0, L, .9 + 3.3 * k - .55, [(.1, .05), (.08, .1)])
        F.relief("cokol4", box(0, -.6, L, .6).difference(unary_union([q for _, q in q_all]).buffer(.03)), .04)
        F.gzyms("sp_cegla19_ciemna", 0, L, Hh - 1.0, [(.12, .06)])
        for u in np.arange(.2, L - .1, .55): F.S.box(F.g, "sp_cegla19_ciemna", F.P(u, Hh - .88, 0), F.t, UP, F.n, .22, .3, .25)
        F.gzyms("sp_cegla19_ciemna", 0, L, Hh - .58, [(.14, .3), (.12, .4)])
    return k_nr


def dach_czterospadowy(S, g, P, Hh, kal, mat="pz_dachowka", wole_oko=None):
    """Dach czterospadowy na prostokącie opisanym (IMG_2989): okap 0,4 m, kalenica wzdłuż dłuższego boku."""
    from pierzeja_wsch import polac
    r = list(P.minimum_rotated_rectangle.exterior.coords)[:4]
    e1 = np.subtract(r[1], r[0]); e2 = np.subtract(r[2], r[1])
    if np.linalg.norm(e1) < np.linalg.norm(e2): r = r[1:] + r[:1]; e1, e2 = e2, e1
    L, W = float(np.linalg.norm(e1)), float(np.linalg.norm(e2)); ax = np.array([e1[0], 0, e1[1]]) / L; bx = np.array([e2[0], 0, e2[1]]) / W
    o = np.array([r[0][0], Hh, r[0][1]]); ok = .4
    c = [o - ax * ok - bx * ok, o + ax * (L + ok) - bx * ok, o + ax * (L + ok) + bx * (W + ok), o - ax * ok + bx * (W + ok)]
    k0 = o + ax * (W / 2) + bx * (W / 2) + UP * kal; k1 = o + ax * (L - W / 2) + bx * (W / 2) + UP * kal
    polac(S, g, mat, [c[0], c[1], k1, k0]); polac(S, g, mat, [c[2], c[3], k0, k1])
    for a_, b_, k_ in ((c[1], c[2], k1), (c[3], c[0], k0)):
        tri = [a_, b_, k_]; nn = nrm(np.cross(b_ - a_, k_ - a_))
        if nn[1] < 0: tri = [b_, a_, k_]; nn = -nn
        S.tri_list(g, mat, tri, nn, nrm(b_ - a_), [(0, 0), (float(np.linalg.norm(b_ - a_)), 0), (float(np.linalg.norm(b_ - a_)) / 2, kal)], None, [0, 1, 2])
    for f in (.3, .7):
        S.box(g, "pw_komin", o + ax * (L * f) + bx * (W * .5) + UP * (kal - 1.4), ax, UP, bx, .55, 2.1, .55)
    return o, ax, bx, L, W


# ------------------------------------------------------------------------------------------------ 21: pawilon i hotel
def pawilon(C, k_nr, S, g):
    """Pawilon Stary Port 21 (IMG_2998, 3001): grafitowa blacha na rąbek, ~7,4 m; w dole niskie okna, nad nimi wysokie szyby."""
    Hh = H["pawilon"]
    for us, F in C.seg:
        L = F.L
        n = max(1, int(L // 2.4)); osie = [L * (i + .5) / n for i in range(n)]
        dol = [box(u - .75, .35, u + .75, 1.5) for u in osie]; gora = [box(u - .8, 2.3, u + .8, 6.6) for u in osie]
        F.sciana("sp_grafit", -.4, Hh, dol + gora)
        for q in dol + gora: F.okno(q, k_nr, gl=.25, mat_ramy="mo_rama_grafit", slupki=[], rygle=[]); k_nr += 1
        for u in np.arange(.25, L, .5): F.relief("mo_rama_grafit", box(u - .02, -.4, u + .02, Hh).difference(unary_union(dol + gora).buffer(.05)), .03)
        F.relief("sp_grafit", box(-.1, Hh - .3, L + .1, Hh), .08)
    return k_nr


def hotel(S, g, P, k_nr):
    """Podstawa z cegły (2 kondygnacje, okna pasami), wieża z niebieskiego szkła: siatka słupków co 1,5 m, poziome pasy
    co kondygnację (3,1 m), na dachu attyka."""
    from shapely.geometry.polygon import orient
    Hb = H["hotel"]; Ht = H_HOTEL_WIEZA
    Q = orient(P, 1.0); pts = list(Q.exterior.coords)
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        if math.hypot(x1 - x0, z1 - z0) < .3: continue
        F = lico(S, g, P, (x0, z0), (x1, z1)); L = F.L
        n = max(1, int(L // 1.6)); osie = [L * (i + .5) / n for i in range(n)]
        otw = [box(u - .5, .3, u + .5, 3.2) for u in osie[::2]] + [box(u - .45, 4.1, u + .45, 6.8) for u in osie]
        F.sciana("sp_cegla_hotel", 0, Hb, otw)
        for q in otw: F.okno(q, k_nr, gl=.12, mat_ramy="mo_rama_grafit"); k_nr += 1
        F.sciana("sp_szklo_hotel", Hb, Ht)
        for u in np.arange(0, L + .01, 1.5):
            F.relief("mo_rama_grafit", box(u - .035, Hb, u + .035, Ht), .06)
        for v in np.arange(Hb, Ht, 3.1):
            F.relief("mo_rama_grafit", box(0, v - .05, L, v + .05), .06)
        F.relief("mo_rama_grafit", box(0, Ht - .5, L, Ht), .08)
    dach(S, g, P, Ht)
    F = lico(S, g, P, LICA["hotel_zach"][0], LICA["hotel_zach"][1])         # szyld od ulicy Stary Port (IMG_3001)
    SZ.szyld(F, "sp_szyld_hotel", F.L * .45, F.L * .45 + 3.2, 5.2, 6.3)
    c = F.P(F.L * .45 - 1.0, 5.75, .08)                                   # okrągłe logo
    S.rura(g, "mo_litery_zlote", c, c + F.n * .05, .5, seg=16, kapsle=True)
    return k_nr


# ------------------------------------------------------------------------------------------------ całość
def zbuduj(S, polys, Hf=None, inne=()):
    """polys: {osm: Polygon}; Hf: pole wysokości (teren_wys.Pole) — każdy budynek stoi na wysokości gruntu przed licem
    (ulica Stary Port niżej niż Jagiellońska; z tyłu ściana schodzi pod wyższy grunt). Zwraca {klucz: Polygon}."""
    from kit import Siatka
    k_nr = 0; bryly = {}
    for k in OSM:
        if OSM[k] not in polys: continue
        P = polys[OSM[k]]; g = "stary_port_" + k; T = Siatka()
        C_ = lambda nazwa: Ciag(T, g, P, LICA[nazwa])
        lica_tu = []
        if k == "sp3":
            k_nr = sp3(C_("sp3"), k_nr, T, g); lica_tu = ["sp3"]
        elif k == "sp7":
            k_nr = sp7(C_("sp7"), k_nr, T, g); lica_tu = ["sp7"]
        elif k == "apart":
            k_nr = apart(C_("apart"), k_nr, T, g); k_nr = apart(C_("apart_pocztowa"), k_nr, T, g, pocztowa=True); lica_tu = ["apart", "apart_pocztowa"]
        elif k == "poczta":
            k_nr = poczta_stary_port(C_("poczta"), k_nr, T, g)
            k_nr = poczta_front(C_("poczta_rog"), k_nr, T, g, szczyty=False, lukarny=False)
            k_nr = poczta_front(C_("poczta_naroznik"), k_nr, T, g, szczyty=False, lukarny=False)
            k_nr = poczta_front(C_("poczta_pocztowa"), k_nr, T, g, szczyty=True, zegar=True)
            lica_tu = ["poczta", "poczta_rog", "poczta_naroznik", "poczta_pocztowa"]
            sas = [q for q in inne if q.distance(Point(57.7, -124.1)) < 15.0]
            if sas:                                                     # brama dziedzińca między Pocztą a sąsiadem
                from shapely.ops import nearest_points
                p0 = Point(57.7, -124.1); p1 = nearest_points(min(sas, key=lambda q: q.distance(p0)), p0)[0]
                if 2.5 < p0.distance(p1) < 15.0:
                    brama_poczty(T, g, (p0.x, p0.y), (p1.x, p1.y))
        elif k == "sp13":
            k_nr = spichrz13(T, g, P, k_nr)
        elif k == "sp15":
            k_nr = sp15(T, g, P, k_nr); lica_tu = ["sp15", "sp15_zach"]
        elif k == "sp17":
            k_nr = sp17(C_("sp17"), k_nr, T, g); lica_tu = ["sp17"]
        elif k == "sp19":
            k_nr = sp19(C_("sp19"), k_nr, T, g); k_nr = sp19(C_("sp19_wsch"), k_nr, T, g, slepa=True); lica_tu = ["sp19", "sp19_wsch"]
        elif k == "pawilon":
            k_nr = pawilon(C_("pawilon"), k_nr, T, g); k_nr = pawilon(C_("pawilon_wsch"), k_nr, T, g); lica_tu = ["pawilon", "pawilon_wsch"]
        elif k == "pawilon_hotelu":
            k_nr = pawilon(C_("pawilon_hotelu"), k_nr, T, g); dach(T, g, P, H[k])
        elif k == "hotel":
            k_nr = hotel(T, g, P, k_nr)
        mat_r = {"sp3": "sp_krem3", "sp7": "sp_krem7", "apart": "sp_apart", "poczta": "sp_cegla_poczta", "sp15": "sp_scoria", "sp17": "sp_szary17", "sp19": "sp_cegla19", "pawilon": "sp_grafit"}
        if lica_tu:
            pary = []
            for nz in lica_tu:
                pp = _snap(P, LICA[nz]); pary += list(zip(pp, pp[1:]))
            sas_ = [(q, 99.0) for q in inne if q.distance(P) < .8]
            k_nr = reszta_scian(T, g, P, pary, H[k], k_nr, [], unary_union([q for q, _ in sas_]) if sas_ else None, mat=mat_r[k], okna=True, gz=H[k] - .9, mat_gz="sp_gzyms" if k not in ("poczta", "pawilon", "sp15") else ("mo_rama_grafit" if k == "sp15" else mat_r[k]))
            if k in ("sp3", "sp7", "apart"):
                dach_spadzisty(Ciag(T, g, P, LICA[lica_tu[0]]).seg[0][1], P, H[k], kal=3.8, D_max=12.0, mat="sp_dach_kamienica")
            elif k == "sp17":
                dach_spadzisty(Ciag(T, g, P, LICA["sp17"]).seg[0][1], P, H[k], kal=3.4, D_max=12.0, mat="lupek")
            elif k == "poczta":
                dach(T, g, P, PO_GZ, mat="sp_dach_poczta")
                F = Ciag(T, g, P, LICA["poczta"]).seg[0][1]
                dach_spadzisty(F, P, PO_GZ, kal=PO_KAL, D_max=PO_D, mat="sp_dach_poczta")
                for us_, Fp in Ciag(T, g, P, LICA["poczta_pocztowa"]).seg:
                    if Fp.L > 8: dach_spadzisty(Fp, P, PO_GZ, kal=PO_KAL, D_max=PO_D, mat="sp_dach_poczta")
                # latarnia-dzwonnica na dachu przy końcu wschodnim (IMG_2985): kwadratowa, łukowe otwory, ostrosłupowy hełm
                c = F.P(F.L - 12.0, PO_GZ + PO_KAL - .6, -PO_D / 2)
                T.box(g, "sp_cegla_poczta", c - F.t * 1.5 + F.n * 1.5, F.t, UP, -F.n, 3.0, 1.2, 3.0)
                for k2 in range(4):
                    a_ = k2 * math.pi / 2; dd = F.t * math.cos(a_) + F.n * math.sin(a_); dp = np.cross(UP, dd)
                    for s2 in (-1, 1):
                        T.box(g, "sp_cegla_poczta", c + dd * 1.35 + dp * (s2 * 1.35) - dd * .15 - dp * .15 + UP * 1.2, dd, UP, dp, .3, 2.6, .3)
                    T.box(g, "sp_glazura", c + dd * 1.4 - dp * 1.5 + UP * 3.8, dp, UP, -dd, 3.0, .3, .2)
                stozek(T, g, "sp_dach_poczta", c + UP * 4.1, c + UP * 6.6, 2.1, .08, seg=4)
                stozek(T, g, "sp_glazura", c + UP * 6.6, c + UP * 7.4, .05, .01, seg=4)
            elif k == "sp19":
                dach(T, g, P, H[k], mat="papa")
            elif k == "pawilon":
                dach(T, g, P, H[k])
        # wysokość: grunt przed licem (najniższy punkt pod linią frontu)
        y0 = 0.0
        if Hf is not None:
            front = LICA[{"sp13": "sp13", "sp15": "sp15", "hotel": "hotel"}.get(k, k if k in LICA else lica_tu[0])]
            ln = LineString(front)
            xs = [ln.interpolate(f, normalized=True) for f in np.linspace(0, 1, 9)]
            y0 = float(min(Hf(np.array([p.x for p in xs]), np.array([p.y for p in xs]))))
        for key, c in T.cz.items():
            v = np.array(c["v"]); v[:, 1] += y0
            d = S._c(*key); b0 = len(d["v"])
            d["v"] += [tuple(p) for p in v]
            for f in ("n", "t", "uv", "uv1"): d[f] += c[f]
            d["i"] += [b0 + q for q in c["i"]]
        bryly[k.upper()] = P
    return bryly


BRAK_ZDJEC = ["Bernardyńska 15 — Centrum Rozliczeniowe Poczty (w139276444)",
              "Stary Port 19 od podwórza (w139276464)", "budynek przy Bernardyńskiej (w381947447, w381947446, w139276450)",
              "podwórza Jagiellońskiej 8–12 (w139277561, w139277565, w139277568 i mniejsze)"]
