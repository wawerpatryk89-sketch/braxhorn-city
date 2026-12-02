"""MIASTO R1 — szyldy w 3D (1.12.2026, 22:28 właściciel: „pijalnia czekolada napisana na murze. No nie, no rób porządnie
[…] w 3D te szyldy”): litery wycięte z konturów czcionki (matplotlib TextPath) i wyciągnięte z lica jak prawdziwe litery
przestrzenne, tablice i kasetony jako bryły z grubością, litery na nich osobno.

Rodzaje (jak na zdjęciach Street View z 06.2025):
  litery   — pojedyncze litery na ścianie (GSM SERWIS, RESTAURACJA, ANTYKWARIAT, ANTYKI, LODY…);
  kaseton  — ciemny lub kolorowy pas nad witryną, litery na nim (Biedronka, MODA, BANK, APTEKA…);
  tablica  — jasna płyta z ramką odsunięta od ściany, litery na niej (PIJALNIA CZEKOLADY).
Wymiary: u w prawo dla patrzącego, v w górę (układ Lico z pierzeja_wsch).
"""
from shapely import affinity
from shapely.geometry import Polygon, box
from shapely.ops import unary_union

FONTY = {"sans": "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
         "serif": "/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf",
         "waski": "/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf",
         "klasyczny": "/usr/share/fonts/truetype/liberation/LiberationSerif-Bold.ttf",
         "kursywa": "/usr/share/fonts/truetype/liberation/LiberationSerif-BoldItalic.ttf"}
_CACHE = {}
LOG = []                                             # kontrola: (klucz, środek xyz, normalna, szer, wys) każdego szyldu

# klucz szyldu: (tekst, czcionka, materiał liter, rodzaj, materiał tła)
SZYLDY = {
    "pt_szyld_bank": ("BANK", "klasyczny", "mo_litery_biale", "kaseton", "pt_nieb_ciemny"),
    "pt_szyld_bank_zloty": ("BANK", "klasyczny", "mo_litery_zlote", "litery", None),
    "pt_szyld_sluch": ("APARATY SŁUCHOWE", "sans", "mo_litery_biale", "kaseton", "pt_czerwony"),
    "pt_szyld_optyk": ("optyk", "sans", "mo_litery_czerwone", "litery", None),
    "pt_szyld_moda": ("MODA", "serif", "mo_litery_biale", "kaseton", "pt_grafit"),
    "pt_szyld_pieczatki": ("PIECZĄTKI", "klasyczny", "mo_litery_zlote", "kaseton", "pt_grafit"),
    "pt_szyld_biuro": ("BIURO PODRÓŻY", "sans", "mo_litery_biale", "kaseton", "pt_nieb_szyld"),
    "mo_szyld_market": ("Biedronka", "sans", "mo_litery_biale", "kaseton", "mo_fascia"),
    "mo_szyld_moda": ("MODA", "serif", "mo_litery_biale", "kaseton", "mo_fascia"),
    "mo_szyld_bank": ("BANK", "klasyczny", "mo_litery_pomar", "kaseton", "mo_fascia"),
    "mo_szyld_piekno": ("SALON PIĘKNA", "sans", "mo_litery_biale", "kaseton", "mo_fascia"),
    "mo_szyld_sushi": ("SUSHI & LOUNGE BAR", "sans", "mo_litery_biale", "kaseton", "mo_fascia"),   # 2 Kręta (IMG_3238, nazwa zmieniona)
    "mo_szyld_parking": ("PARKING PODZIEMNY", "sans", "mo_litery_biale", "kaseton", "mo_fascia"),
    "mo_szyld_gier": ("SALON GIER", "sans", "mo_litery_biale", "kaseton", "mo_fascia"),
    "mo_szyld_kwiaty": ("kwiaciarnia", "serif", "mo_litery_biale", "kaseton", "mo_fascia"),
    "mo_szyld_biura": ("BIURA", "sans", "mo_litery_biale", "kaseton", "mo_fascia"),
    "mo_szyld_delik": ("DELIKATESY", "waski", "mo_litery_biale", "kaseton", "mo_fascia"),
    "mo_szyld_gsm": ("GSM SERWIS", "sans", "mo_litery_niebieskie", "litery", None),
    "mo_szyld_pijalnia": ("Pijalnia Czekolady", "klasyczny", "mo_litery_ciemne", "tablica", "mo_tablica_szara"),
    "mo_szyld_slodycze": ("SŁODKA FABRYKA", "sans", "mo_litery_morskie", "litery", None),
    # 2.12: Stary Port (nazwy firm zmienione — zasada właściciela)
    "sp_szyld_bank": ("BANK", "sans", "mo_litery_zlote", "kaseton", "pt_nieb_ciemny"),
    "sp_szyld_ristorante": ("RISTORANTE", "klasyczny", "mo_litery_zlote", "kaseton", "pt_grafit"),
    "sp_szyld_sklep": ("SKLEP", "sans", "mo_litery_biale", "kaseton", "pt_grafit"),
    "sp_szyld_apart": ("Apartamenty Stary Port", "kursywa", "mo_litery_grafit", "litery", None),
    "sp_szyld_spichrz": ("Spichrz 13", "kursywa", "mo_litery_czerwone", "litery", None),
    "sp_szyld_rest": ("RESTAURACJA", "klasyczny", "mo_litery_biale", "kaseton", "pt_grafit"),
    "sp_szyld_17": ("STARY PORT 17", "sans", "mo_litery_grafit", "litery", None),
    "sp_szyld_hotel": ("HOTEL", "sans", "mo_litery_zlote", "litery", None),
    "gb_szyld_bank": ("BANK", "sans", "mo_litery_biale", "litery", None),           # 2.12: Nowe Spichrze (zmieniona nazwa banku)
    "gb_szyld_bank_male": ("BANK", "sans", "mo_litery_biale", "litery", None),
    "gb_szyld_teatr": ("TEATR", "sans", "mo_litery_biale", "litery", None),           # Teatr Kameralny (nazwa zmieniona)
    "gb_szyld_sowa": ("REZYDENCJA PUSZCZYK", "serif", "mo_litery_ciemne", "litery", None),   # hotel Grodzka 12 (nazwa zmieniona)
    "pd_szyld_pizzeria": ("Pizzeria", "serif", "mo_litery_ciemne", "litery", None),     # Podwale 2 (IMG_3240)
    "kr_szyld_klub": ("Braxjazz", "sans", "mo_litery_biale", "litery", None),           # klub jazzowy Kręta 3 / Podwale 1 (IMG_3238; nazwa zmieniona)
    "kr_szyld_club": ("CLUB", "sans", "mo_litery_czerwone", "litery", None),
    "kr_szyld_wejscie": ("Braxjazz", "kursywa", "mo_litery_biale", "litery", None),     # deska nad wejściem (IMG_3232–3233)
    "kub_szyld": ("KUBRYK", "sans", "pt_litery_savoy", "litery", None),                # pub Podwale 3 (IMG_3221); 22:26 właściciel: nazwa prawdziwa
    "kub_szyld_rok": ("2004", "serif", "pt_litery_savoy", "litery", None),
    "kub_szyld_dol": ("MUSIC BEER SPORT PIZZA", "serif", "pt_litery_savoy", "litery", None),
    "mo_szyld_zabawki": ("SKLEP Z", "sans", "mo_litery_morskie", "litery", None),
    "mo_szyld_zabawki2": ("ZABAWKAMI", "sans", "mo_litery_zolte", "litery", None),
    "mo_szyld_rest": ("RESTAURACJA", "klasyczny", "mo_litery_ciemne", "litery", None),
    "mo_szyld_lody": ("LODY", "klasyczny", "mo_litery_ciemne", "litery", None),
    "mo_szyld_lody_budka": ("Lody", "serif", "mo_litery_zlote", "kaseton", "pz_rama"),
    "pn_szyld_apteka": ("APTEKA", "sans", "mo_litery_biale", "kaseton", "mo_tablica_pomar"),
    "pn_szyld_antykw": ("ANTYKWARIAT", "klasyczny", "mo_litery_ciemne", "litery", None),
    "pn_szyld_antyki": ("ANTYKI", "sans", "mo_litery_biale", "litery", None),
    "pn_szyld_pizza": ("PIZZA", "serif", "mo_litery_biale", "kaseton", "pn_rama_ciemna"),
    "pn_szyld_retro": ("RETRO BAR", "sans", "mo_litery_biale", "kaseton", "pn_rama_ciemna"),
    "pn_szyld_kaw": ("KAWIARNIA", "sans", "mo_litery_kremowe", "kaseton", "pz_rama"),
    # pozostałe pierzeje Rynku (22:28: wszystkie szyldy w 3D)
    "pw_szyld_b1": ("BURGERBUS", "sans", "mo_litery_biale", "kaseton", "pl_czerwien"),
    "pw_szyld_b3": ("ALTOR BANK", "klasyczny", "mo_litery_grafit", "litery", None),
    "pw_szyld_b4": ("ZAFIR KEBAB", "sans", "mo_litery_zlote", "kaseton", "pw_szyld_tlo_braz"),
    "pw_szyld_b6": ("KAWA & BAR", "sans", "mo_litery_zlote", "kaseton", "pw_szyld_tlo_granat"),
    "pw_szyld_b7": ("Chupinos", "serif", "mo_litery_rozowe", "litery", None),
    "pl_szyld_bib": ("BIBLIOTEKA", "klasyczny", "mo_litery_ciemne", "litery", None),
    "pl_szyld_sfinks": ("FARAON", "serif", "mo_litery_zlote", "kaseton", "pl_szyld_tlo"),
    "pl_szyld_burito": ("BURITO", "sans", "mo_litery_biale", "litery", None),
    "pl_szyld_szpak": ("BISTRO", "sans", "mo_litery_grafit", "litery", None),
    "pz_szyld_info": ("INFORMACJA TURYSTYCZNA", "klasyczny", "mo_litery_ciemne", "litery", None),
    "pz_szyld_kat": ("POZYTYWKA", "klasyczny", "mo_litery_miedz", "litery", None),
    "pz_szyld_kat2": ("RESTAURACJA · KAWIARNIA · APARTAMENTY", "klasyczny", "mo_litery_miedz", "litery", None),
    "pz_szyld_kat3": ("W POZYTYWCE", "klasyczny", "mo_litery_czerwone", "tablica", "mo_tablica_kremowa"),
    "pz_szyld_flara": ("flara", "sans", "mo_litery_czerwone", "litery", None),
    "pz_szyld_opt": ("Zakład Optyczny", "klasyczny", "mo_litery_zloto_ciemne", "litery", None),
    "pz_szyld_fryz": ("FRYZJER", "sans", "mo_litery_biale", "kaseton", "mo_fascia"),
    "pz_szyld_biuro": ("BIURO PODRÓŻY", "sans", "mo_litery_kremowe", "kaseton", "pz_rama"),
}


def glify(tekst, font="sans"):
    """Kontury tekstu jako wielokąt (shapely) w jednostkach czcionki o rozmiarze 1 (litery z dziurami: parzystość)."""
    k = (tekst, font)
    if k not in _CACHE:
        from matplotlib.font_manager import FontProperties
        from matplotlib.textpath import TextPath
        tp = TextPath((0, 0), tekst, size=1.0, prop=FontProperties(fname=FONTY[font]))
        g = Polygon()
        for p in tp.to_polygons(closed_only=True):
            if len(p) < 4: continue
            q = Polygon(p).buffer(0)
            if not q.is_empty: g = g.symmetric_difference(q)
        _CACHE[k] = g.buffer(0)
    return _CACHE[k]


def litery(F, tekst, u0, u1, v0, v1, mat, d=.04, w0=0.0, font="sans"):
    """Litery przestrzenne wpasowane w prostokąt (u0…u1, v0…v1) z zachowaniem proporcji, wyśrodkowane, grubość d."""
    g = glify(tekst, font)
    if g.is_empty: return
    x0, y0, x1, y1 = g.bounds
    s = min((u1 - u0) / (x1 - x0), (v1 - v0) / (y1 - y0))
    g = affinity.scale(g, s, s, origin=(x0, y0))
    gx0, gy0, gx1, gy1 = g.bounds
    g = affinity.translate(g, (u0 + u1) / 2 - (gx0 + gx1) / 2, (v0 + v1) / 2 - (gy0 + gy1) / 2)
    g = g.simplify(min(.006, (v1 - v0) * .012), preserve_topology=True)
    F.relief(mat, g, d, w0=w0)


def szyld(F, klucz, u0, u1, v0, v1, w0=0.0, margines=.12, d_tla=.08):
    """Szyld wg SZYLDY: litery na ścianie, kaseton (bryła z grubością + litery) albo tablica z ramką na wspornikach."""
    tekst, font, mat, rodzaj, tlo = SZYLDY[klucz]
    LOG.append((klucz, [round(float(x), 2) for x in F.P((u0 + u1) / 2, (v0 + v1) / 2, w0)], [round(float(x), 3) for x in F.n], round(u1 - u0, 2), round(v1 - v0, 2)))
    if rodzaj == "litery":
        litery(F, tekst, u0, u1, v0, v1, mat, d=.07, w0=w0, font=font)
        return
    if rodzaj == "kaseton":
        F.relief(tlo, box(u0, v0, u1, v1), d_tla, w0=w0)
        h = v1 - v0
        litery(F, tekst, u0 + margines, u1 - margines, v0 + h * .2, v1 - h * .2, mat, d=.03, w0=w0 + d_tla, font=font)
        return
    # tablica: płyta odsunięta 4 cm od ściany, ramka, litery
    F.relief(tlo, box(u0, v0, u1, v1), .05, w0=w0 + .04)
    F.relief(tlo, box(u0, v0, u1, v1).difference(box(u0 + .05, v0 + .05, u1 - .05, v1 - .05)), .03, w0=w0 + .09)
    h = v1 - v0
    litery(F, tekst, u0 + margines + .05, u1 - margines - .05, v0 + h * .22, v1 - h * .22, mat, d=.025, w0=w0 + .09, font=font)
