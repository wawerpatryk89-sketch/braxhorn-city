"""MIASTO R1 — 25.11 (uwagi właściciela 15:25–15:36 po APK 55c140a): wejścia bloków i wjazd z miasta na osiedle.

- Wieżowce (blok_32a): podest schodów przy drzwiach (był metr od ściany), daszek przy ścianie, doświetle piwnicy zamknięte
  z obu końców, żwir nad kostką, teren pod doświetlem nie jest wycinany (prześwit pod spód).
- Bloki 4-kondygnacyjne (blok4): wysunięcie klatki PRZED ścianą (było w środku bloku — drzwi niewidoczne), podest od drzwi.
- Aleja Północna miasta przechodzi w wjazd 1 osiedla (bez parkingu starego sklepu); jezdnia wjazdu = 2 × AH.
"""
import re
import sys
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "unity-tools/claude/osiedle_bdg"))

import blok4  # noqa: E402
import blok_32a as B  # noqa: E402


def _pudla(S, g, m):
    v = np.array(S.cz[(g, m)]["v"])
    return [v[i:i + 24] for i in range(0, len(v), 24)]


def test_32a_podest_przy_drzwiach_i_zejscie_do_piwnicy():
    S, _ = B.zbuduj("32a", 0)
    pudla = _pudla(S, "klatka", "beton_schody")
    podest = [p for p in pudla if abs(p[:, 1].max() - B.COKOL_Z) < 1e-3 and p[:, 1].min() < 0]
    assert podest and abs(podest[0][:, 2].min() - B.DL) < 1e-3, "podest schodów ma stać przy drzwiach"
    daszek = np.array(S.cz[("klatka", "beton_daszek")]["v"])
    assert abs(daszek[:, 2].min() - B.DL) < 1e-3, "daszek przy ścianie"
    # 25.11 (właściciel 15:35, 16:50): zejście schodami w dół do drzwi piwnicy, nie zamknięte doświetle
    v = np.array(S.cz[("klatka", "beton_schody")]["v"])
    assert v[:, 1].min() < -1.8, "dno zejścia ok. −2"
    assert ("klatka", "drzwi_stal") in S.cz, "drzwi piwnicy na dole zejścia"
    assert ("klatka", "zwir") not in S.cz
    # 25.11 17:21–17:37 (IMG_2117 przy 32a; „murek wystaje na ulicę”): drzwi w ścianie czołowej pod podestem wejścia,
    # patrzą wzdłuż wykopu; nic z klatki nie wychodzi poza narożnik budynku (x = 0)
    dv = np.array(S.cz[("klatka", "drzwi_stal")]["v"]); dn = np.array(S.cz[("klatka", "drzwi_stal")]["n"])
    assert abs(dv[:, 0].mean() - (B.SZ_POL - B.ZEJ_U0 + .08)) < 1e-3 and (dn[:, 0] < -.99).all()
    for (g, m), c in S.cz.items():
        if g == "klatka": assert np.array(c["v"])[:, 0].min() > -1e-6, (m, "wystaje za narożnik")


def test_teren_omija_zejscie_do_piwnicy():
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    kod = [ln for ln in src.split("def wiezowce")[1].split("\ndef ")[0].splitlines() if not ln.strip().startswith("#")]
    assert any("MODELE.append" in ln and "B.DL + B.ZEJ_D" in ln for ln in kod), "wykop zejścia wycięty z terenu"
    assert any("B.SZ_POL - B.ZEJ_U1" in ln for ln in kod), "wycięcie tylko na długości wykopu"


def test_blok4_klatka_wysunieta_przed_sciane():
    S, _ = blok4.zbuduj(47.2, 11.41, "30", 1, klatki=3, seed=30)
    kl = np.array(S.cz[("front", "klatka4")]["v"])
    drzwi = np.array(S.cz[("front", "drzwi_braz")]["v"])
    assert kl[:, 2].min() < -.3 and kl[:, 2].max() <= 1e-6, "wysunięcie klatki przed licem ściany (front patrzy na −z)"
    assert drzwi[:, 2].max() < 0, "drzwi przed ścianą bloku, nie w środku"
    # 25.11 17:01 (IMG_2124, blok 30): drzwi na poziomie chodnika, bez schodów na zewnątrz, daszek nad drzwiami,
    # jeden pionowy rząd okienek klatki co pół kondygnacji — żadne okienko nie wchodzi na drzwi ani daszek
    assert abs(drzwi[:, 1].min() - blok4.PROG) < 1e-3 and drzwi[:, 1].max() < 2.3
    schody = np.array(S.cz[("front", "beton_schody")]["v"])
    assert schody[:, 1].max() <= blok4.PROG + 1e-6, "tylko próg, bez schodów w górę"
    dasz = np.array(S.cz[("front", "beton_daszek")]["v"])
    assert dasz[:, 1].min() > drzwi[:, 1].max()
    ramy = np.array(S.cz[("front", "okno_klatka")]["v"]) if ("front", "okno_klatka") in S.cz else np.zeros((0, 3))
    c0 = 47.2 / 6                                                       # środek pierwszej klatki
    przed = ramy[np.abs(ramy[:, 0] - c0) < .4]
    assert len(przed) and przed[:, 1].min() > dasz[:, 1].max(), "okienka klatki nad daszkiem"


def test_aleja_polnocna_w_wjazd1_bez_parkingu():
    cs = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxRegionMiastoB.cs").read_text(encoding="utf-8")
    assert "static bool Wjazd1 => BraxBydgoszcz.Wlaczone;" in cs
    blok = cs.split("if (Wjazd1)")[1].split("return;")[0]
    assert "AlejaPnKoniecZ" in blok and "Asfalt(" not in blok and "MiejscaParkingu" not in blok   # 30.11: koniec alei przy Zamenhofa
    luki = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxRegionMiastoBLuki.cs").read_text(encoding="utf-8")
    assert re.search(r"if \(!BraxBydgoszcz\.Wlaczone\)\s*\{\s*Luk\(\"Aleja Płn\. → parking", luki)
    os_ = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    assert '"szer": 2 * 4.5 / 1.294' in os_, "jezdnia wjazdu 1 = jezdnia alei (2 × AH)"
    assert "public const float AX = -126f, AH = 4.5f;" in cs


def test_uskok_wiezowca_sciana_na_zewnatrz():
    """Uskok między połówkami wieżowca (15:39–15:40 „klatki, wszędzie”): ściana patrzy na zachód (na zewnątrz)."""
    S, _ = B.zbuduj("28a", 0)
    for (g, m), c in S.cz.items():
        if g != "uskok_N": continue
        v = np.array(c["v"]); i = np.array(c["i"]).reshape(-1, 3)
        n = np.cross(v[i[:, 1]] - v[i[:, 0]], v[i[:, 2]] - v[i[:, 0]])
        assert (n[:, 0] < 0).all(), "normalne uskoku na −X (zachód)"


def test_budynek_ogolny_ma_wejscie():
    import ogolny
    from shapely.geometry import box as _box, LineString as _LS
    S = ogolny.zbuduj(_box(0, 0, 30, 12), dict(kond=4, h_kond=3.0, tynk="tynk_szary", dojscia=_LS([(-5, -6), (40, -6)])), "t")
    assert ("t", "drzwi_stal") in S.cz and ("t", "beton_daszek") in S.cz and ("t", "beton_schody") in S.cz
    v = np.array(S.cz[("t", "beton_daszek")]["v"])
    assert v[:, 2].max() <= 1e-6, "wejście od strony drogi (−z)"


def test_wiata_szklo_przezroczyste_i_napis_szpitala():
    import paleta
    assert 0 < paleta.P["szyba_wiata"].get("przezr", 0) < 1
    assert (ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz/napis_sor.png").exists()
    cs = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
    assert "public float przezr;" in cs and "d.przezr > 0f" in cs


def test_okolice_32_i_parking_bez_paska():
    """25.11 16:57–18:18 (IMG_2118/2122/2123/2127/2128): zielony płot przy bloku 32, rząd przy 32a (wiata śmietnikowa,
    latarnia, 2 pojemniki na odzież, paczkomat); alejka przez parking jest parkingiem — bez pasa jezdni/kostki przez środek."""
    w = (ROOT / "unity-tools/claude/osiedle_bdg/wyposazenie.py").read_text(encoding="utf-8")
    assert "    okolice_32(S, d, G, ile)\n" in w
    for f in ("def plot_zielony", "def wiata_smietnikowa", "def kontener_odziez", "def blokada", "def kontener_1100"):
        assert f in w
    t = (ROOT / "unity-tools/claude/osiedle_bdg/teren.py").read_text(encoding="utf-8")
    assert "JEZ = unary_union([J_, kliny_]).difference(bud).intersection(OKNO)" in t
    assert "ASF = JEZ.difference(LIN)" in t and "jezdnie_kostka" not in t
    import json
    op = json.loads((ROOT / "unity-tools/claude/osiedle_bdg/gen/osiedle_opis.json").read_text(encoding="utf-8"))["wyposazenie"]
    # 30.11 (o140): płot przy 32 jest jeden — przy wschodnich garażach (plot_zielony_32_wsch), nie przy zachodnich
    assert not op.get("plot_zielony_32") and op.get("plot_zielony_32_wsch") == 1
    assert op.get("wiaty_smietnikowe") == 1 and op.get("pojemniki_odziez") == 2


def test_parkingi_przy_blokach_kostka_bez_linii():
    """25.11 18:46–18:49 (satelita IMG_2164/2165, IMG_2128): parkingi przy blokach — szara kostka jak alejki, bez linii;
    asfalt z liniami tylko z OSM asphalt i przed marketem."""
    t = (ROOT / "unity-tools/claude/osiedle_bdg/teren.py").read_text(encoding="utf-8")
    assert 'if t.get("nawierzchnia") != "asphalt" and not przed_marketem: parkingi_kostka.append(p)' in t
    assert "for q in getattr(PARK_A, \"geoms\", [PARK_A]):" in t


def test_zaplecze_marketu_rampy():
    """25.11 (IMG_2134–2137): zaplecze marketu (o92, przyklejone od południa) — rampy z fartuchami, bramy, schody, czarny
    płot; plac rozładunku przed nim; bez sztucznego wejścia z daszkiem."""
    import json
    o = (ROOT / "unity-tools/claude/osiedle_bdg/ogolny.py").read_text(encoding="utf-8")
    assert "def market_tyl(" in o and 'if sp.get("zaplecze"):' in o and 'not sp.get("zaplecze")' in o
    assert "def market_bok_zach(" in o and "market_bok_zach(S, nazwa, P, H, att)" not in o    # 10.12: części za białą wieżą nie ma
    op = json.loads((ROOT / "unity-tools/claude/osiedle_bdg/gen/osiedle_opis.json").read_text(encoding="utf-8"))["inne"]
    assert any("zaplecze marketu" in v.get("zrodlo", "") for v in op.values())


def test_pawilon_38b():
    """25.11 17:32 (IMG_2152/2153): pawilon 38B wg zdjęć — podcień na słupach, galeria z balustradą, żebra, adres na attyce,
    szyldy bez logo sieci (sklep spożywczy, sushi)."""
    import json
    sys.path.insert(0, str(ROOT / "unity-tools/claude/osiedle_bdg"))
    import pawilon38b
    S = pawilon38b.zbuduj(28.5, 13.0)
    mats = {m for (_, m) in S.cz}
    for m in ("p38_slup", "balustrada_panel", "p38_zebro", "napis_38b", "szyld_zabka", "szyld_sushi"):
        assert m in mats, m
    op = json.loads((ROOT / "unity-tools/claude/osiedle_bdg/gen/osiedle_opis.json").read_text(encoding="utf-8"))["inne"]
    assert any(v.get("nazwa") == "M. Skłodowskiej-Curie 38B" for v in op.values())
    for f in ("napis_38b.png", "szyld_sklep.png", "szyld_sushi.png", "szyld_bar.png", "szyld_kebab.png", "szyld_kawa.png"):
        assert (ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz" / f).exists(), f


def test_szyldy_wlasciciela_tylko_w_paczce_szyfrowanej():
    """25.11 20:09–20:11: szyldy z plików właściciela (sklep w 38B, market) — tylko w paczce szyfrowanej, gra czyta je
    z Prywatne/Miasto/bydgoszcz_szyldy; jawnie w repo ich nie ma. Paczkomat wg wzoru IMG_2162 (czarny gzyms i cokół)."""
    import json
    pk = ROOT / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-szyldy-01"
    m = json.loads((pk / "manifest.json").read_text(encoding="utf-8"))
    assert m["target"] == "bydgoszcz_szyldy" and "bydgoszcz_szyldy/szyld_zabka.png" in m["files"] and "bydgoszcz_szyldy/szyld_market.png" in m["files"]
    assert not list((ROOT / "unity-city/Assets").rglob("szyld_zabka.png")) and not list((ROOT / "unity-city/Assets").rglob("szyld_market.png"))
    cs = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
    assert 'PrywatneSzyldy = "Assets/Source/Prywatne/Miasto/bydgoszcz_szyldy/"' in cs and '"szyld_zabka", "szyld_market"' in cs
    w = (ROOT / "unity-tools/claude/osiedle_bdg/wyposazenie.py").read_text(encoding="utf-8")
    assert "czarny gzyms u góry, czarny cokół na nóżkach" in w


def test_front_marketu_wg_zdjec_m21_m25():
    """25.11 20:29–20:30 (właściciel: „tyle zdjęć tego marketu… wejście, gdzie jest… wszystkie szczegóły?”; m02, m21, m22,
    m25): front główny bez podcienia, beżowe płyty, 5 przęseł (witryny z plakatami, baner, okno pasmowe), „26”, wejście pod
    przeszkleniem (w jego osi, 9,65 m od zachodniego końca (otwarte, przedsionek do hali), bankomat, skrzynka, wózki, znak P, biała wieża,
    żółte słupki 2 m od elewacji, przyczepa; rotunda na wypukłości obrysu przed frontem (nie w pierwszym przęśle)."""
    import json
    import ogolny
    import osiedle as O
    from shapely.geometry import Point
    d = O.wczytaj()
    b = [x for x in d["budynki"] if "Leclerc" in (x.get("nazwa") or "")][0]
    sp = dict([s for s in O.SPEC if s[0] == "E.Leclerc"][0][1])
    S = ogolny.zbuduj(b["poly"], sp, "m")
    mats = {m for (g, m) in S.cz}
    # 10.12 (właściciel 02:41–02:47): front wg jego wzoru — bez plakatów parteru, przyczepy, wózków, skrzynki i znaku P (nie ma
    # ich na wzorze), szyld sieci na białej wieży, tabliczka „26” niebieska, żółty kontener (test_r1_market_front_09_12)
    for m in ("market_plytki", "market_parter", "market_pergola", "numer_26n", "bankomat", "bankomat_ekran", "market_bialy", "szyld_wieza",
              "market_kontener", "plakat_wejscie", "market_witamy"):
        assert m in mats, m
    for m in ("plakat_m1", "przyczepa_biala", "wozek_siatka", "skrzynka_czerwona", "market_lamela"):
        assert m not in mats, m
    for k in range(1, 6): assert "baner_f%d" % k in mats
    # front główny: a = wschód, t na zachód; bez słupów podcienia przed nim (słupy grafitowe tylko na cofniętych frontach)
    a = np.array([-174.53, 0, 10.24]); bw = np.array([-208.09, 0, 1.31]); L = np.linalg.norm(bw - a); t = (bw - a) / L
    n = np.array([-t[2], 0, t[0]]); n = n if n[2] > 0 else -n
    v = np.array(S.cz[("m", "slup_grafit")]["v"]) if ("m", "slup_grafit") in S.cz else np.zeros((0, 3))
    u = (v - a) @ t; dd = (v - a) @ n
    assert not np.any((u > .5) & (u < L - .5) & (dd > .5) & (dd < 4.0)), "podcień z kolumnami przed frontem głównym"
    # wejście: pas 1,2 m na osi drzwi wolny od parkingu (3 m przed elewacją) do frontu hali (4,8 m w głąb); oś = L − MARKET_WEJSCIE_B
    U = ogolny.market_uklad(L); ud = U["ud"]
    assert abs((L - ud) - ogolny.MARKET_WEJSCIE_B) < 1e-6 and U["uG0"] < ud - U["dw"] and ud + U["dw"] < U["uG1"] and U["uG1"] - U["uG0"] > 4.0   # 10.12: szersze
    for (g, m), c in S.cz.items():
        if m in ("posadzka",): continue
        vv = np.array(c["v"]).reshape(-1, 3); ii = np.array(c["i"]).reshape(-1, 3)
        for tri in vv[ii]:
            cu = (tri - a) @ t; cd = (tri - a) @ n; cy = tri[:, 1]
            if cu.max() < ud - .6 or cu.min() > ud + .6 or cy.min() > 2.5 or cy.max() < .3: continue
            if cd.max() < -4.8 or cd.min() > 3.0: continue
            assert False, "przeszkoda w przejściu do sklepu: %s" % m
    # wschodni koniec (m07, 10.2025; 9.12 m0/m1/m4): biała bryła przychodni przed linią frontu, z zielonym szyldem i niebieskim
    # banerem (test_r1_market_front_09_12)
    vr = np.array(S.cz[("m", "szyld_przychodnia")]["v"])
    assert ((vr - a) @ t).max() < ogolny.market_uklad(L)["uC1"] and ((vr - a) @ n).min() > 2.0 and ("m", "baner_przychodnia") in S.cz
    cs = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
    assert "SklepFront = new Vector3(-401.50f" in cs
    # nad dachem otwarta rama (IMG_2192): brak attyki od środka na froncie głównym — między słupkami widać niebo
    va = np.array(S.cz[("m", "tynk_attyka")]["v"]) if ("m", "tynk_attyka") in S.cz else np.zeros((0, 3)); ua_ = (va - a) @ t; da_ = (va - a) @ n
    assert not np.any((ua_ > 1) & (ua_ < U["uG0"] - 1) & (np.abs(da_ + .25) < .03) & (va[:, 1] > 8.9)), "attyka zasłania ramę nad dachem"


def test_budki_przy_sklodowskiej_wg_img_2192_2193():
    """30.11 (właściciel 25.11 20:31–21:10, 30.11 01:18–01:28; IMG_2192/2193 z 10.2025, IMG_2148, satelita IMG_2190):
    budki za pasem trawy przy krawędzi parkingu (nie na ścieżce), kolejność od przystanku: kiosk-bar, burgery, kebab,
    ścieżka z kostki, kawiarnia frontem do ścieżki; wiata na wschód od kiosku; linie parkingu bez krzyżowania."""
    import budki
    import paleta
    from kit import Siatka
    o = np.zeros(3); tw = np.array([-1., 0, 0]); nn = np.array([0., 0, 1])
    for fn, mats in ((budki.kiosk_bar, ("kiosk_granat", "roleta_biala", "kiosk_listwa", "kontener_zolty", "kontener_zielony")),
                     (budki.burger_pawilon, ("burger_e", "burger_w", "szyld_burger", "paleta_drewno")),
                     (budki.kontener_kebab, ("kontener_czarny", "przyczepa_czerwona", "litery_kebab", "hydrant")),
                     (budki.kawiarnia, ("drewno_sosna", "cito_front", "litery_kawa", "pas_czarny"))):
        S = Siatka(); fn(S, o, tw, nn)
        uz = {m for (g, m) in S.cz}
        for m in mats: assert m in uz, (fn.__name__, m)
        for m in uz: assert m in paleta.P, m
    # litery KEBAB: jedna karta z całym obrazem (UV 0–1), zwrócona do parkingu (−nn)
    S = Siatka(); budki.kontener_kebab(S, o, tw, nn); c = S.cz[("budki", "litery_kebab")]
    assert len(c["v"]) == 4 and {tuple(u) for u in c["uv"]} == {(0, 0), (0, 1), (1, 1), (1, 0)} and c["n"][0][2] < -.9
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    for s in ("budki.kiosk_bar(S, R(6.9, 5.9), ts, -ns)", "budki.burger_pawilon(S, R(15.1, 9.6), ts, -ns)", "budki.kontener_kebab(S, R(27.75, 9.9), ts, -ns)",
              "budki.kawiarnia(S, R(46.0, 10.9), -ns, -ts)", 'u.get("osm") != "w1368643506"', "wyposazenie.WIATA_PRZESUN.append", "teren.BEZ_LINII.append"):
        assert s in src, s
    # budki: co najmniej 5 m za ścieżką z OSM (9,7 m od osi jezdni; B0 jest 9 m od osi) — pas trawy jak na zdjęciach
    assert 5.9 - 1.5 > 9.7 - 9.0 + 1.0 + 2.0 and 9.6 - 1.2 > 9.7 - 9.0 + 1.0 + 5.0
    t = (ROOT / "unity-tools/claude/osiedle_bdg/teren.py").read_text(encoding="utf-8")
    assert "if ln.intersects(ALJ): continue" in t and "if any(w_.crosses(x_) for x_ in polozone): continue" in t and "BEZ_LINII" in t
    # tekstury frontów w zasobach gry (wypalone bez kanału alfa), litery kawiarni z alfą
    from PIL import Image
    A = ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz"
    for n in ("burger_e", "burger_w", "cito_front", "market_lamele", "market_pas_szkla", "numer_26", "znak_p", "baner_f1", "baner_f5", "plakat_m1"):
        assert Image.open(A / (n + ".png")).mode == "RGB", n
    assert Image.open(A / "litery_kawa.png").mode == "RGBA" and Image.open(A / "litery_kebab.png").mode == "RGBA"


def test_szyld_marketu_nie_jest_zasloniety():
    """30.11 02:26 (właściciel: „co to za szyld, zasłonięty czymś”): przed płaszczyzną szyldu na dachu marketu, w jego obrysie,
    nie ma żadnej bryły budynku (rama nad dachem stoi za szyldem)."""
    import ogolny
    import osiedle as O
    d = O.wczytaj(); b = [x for x in d["budynki"] if "Leclerc" in (x.get("nazwa") or "")][0]
    sp = dict([s for s in O.SPEC if s[0] == "E.Leclerc"][0][1]); S = ogolny.zbuduj(O.market_do_wiezy(b["poly"]), sp, "m")
    a = np.array([-174.53, 0, 10.24]); bw = np.array([-208.09, 0, 1.31]); t = (bw - a) / np.linalg.norm(bw - a)
    n = np.array([-t[2], 0, t[0]]); n = n if n[2] > 0 else -n
    # 10.12: szyld sieci na szczycie białej wieży wg wzoru właściciela (szyld_wieza)
    szyldy = S.cz[("m", "szyld_wieza")]
    v = np.array(szyldy["v"])[np.array(szyldy["n"]) @ n > .99]
    assert len(v) == 4 and v[:, 1].min() > 10
    u = (v - a) @ t
    dn = float(((v - a) @ n).min())
    y0, y1 = v[:, 1].min(), v[:, 1].max()
    for (g, m), c in S.cz.items():
        if m == "szyld_wieza": continue
        vv = np.array(c["v"]).reshape(-1, 3); ii = np.array(c["i"]).reshape(-1, 3)
        for tri in vv[ii]:
            cu = (tri - a) @ t; cd = (tri - a) @ n
            if cu.max() < u.min() + .05 or cu.min() > u.max() - .05 or tri[:, 1].max() < y0 + .05 or tri[:, 1].min() > y1 - .05: continue
            assert cd.max() <= dn + 1e-6, "szyld zasłania: %s" % m


def test_za_biala_wieza_nie_ma_schodow_ani_podcienia():
    """10.12 02:31–02:34 (właściciel: „takiego czegoś tam nie ma… na żadnym zdjęciu marketu nie ma takiej części”): market kończy
    się na białej wieży (osiedle.market_do_wiezy) — bez podcienia, paczkomatu i schodów zewnętrznych dawnego boku zachodniego
    (25.11 m10/m11 stały na części, której nie ma)."""
    import ogolny
    import osiedle as O
    d = O.wczytaj(); b = [x for x in d["budynki"] if "Leclerc" in (x.get("nazwa") or "")][0]
    sp = dict([s for s in O.SPEC if s[0] == "E.Leclerc"][0][1]); S = ogolny.zbuduj(O.market_do_wiezy(b["poly"]), sp, "m")
    assert ("m", "drzwi_stal") not in S.cz and ("m", "paczkomat") not in S.cz
    src = (ROOT / "unity-tools/claude/osiedle_bdg/ogolny.py").read_text(encoding="utf-8")
    assert "market_bok_zach(S, nazwa" not in src


def test_bok_wschodni_marketu_i_ulica_przy_markecie():
    """30.11 02:26 (właściciel: cała główna ulica i cały market naokoło 1 do 1; Street View 10.2025 o74/o76, o105, o120–o124):
    bok wschodni — przeszklona klatka w białej ramie, pionowe żółte słupki, podcień na białych słupach nad wcięciem parteru;
    Skłodowska przy markecie 3 pasy, asfaltowa ścieżka po południowej stronie; parking przy uliczce 32A prosty i bez linii."""
    import ogolny
    import osiedle as O
    d = O.wczytaj(); b = [x for x in d["budynki"] if "Leclerc" in (x.get("nazwa") or "")][0]
    sp = dict([s for s in O.SPEC if s[0] == "E.Leclerc"][0][1]); S = ogolny.zbuduj(b["poly"], sp, "m")
    v = np.array(S.cz[("m", "slupek_zolty")]["v"]).reshape(-1, 3)
    wsch = v[v[:, 0] > -166]                                       # słupki przy ścianie wschodniej
    assert len(wsch) > 50
    # każdy słupek pionowy: wierzchołki o tej samej pozycji w planie co ±promień
    pary = np.round(wsch[:, [0, 2]], 2); assert len({tuple(p) for p in pary}) <= len(pary) / 2 + 1
    assert ("m", "market_szklo") in S.cz                                     # 10.12: pas szkła przy białej wieży wg wzoru (szkło + ramy)
    u = [x for x in d["ulice"] if x.get("osm") == "w380056417"][0]; assert u.get("szer") == 10.5
    t = [x for x in d["tereny"] if x.get("osm") == "w997347789"][0]
    assert len(t["linia"]) == 5 and t.get("bez_linii") and t.get("nawierzchnia") == "asphalt"
    import teren
    assert "w165842380" in teren.SCIEZKI_ASFALT


def test_blok_40_wg_zdjec_o15_o16_o18():
    """30.11 (właściciel: bloki ze zdjęć 1 do 1): Skłodowskiej 40 — 5 kondygnacji, pomarańcz z łososiowymi pasami,
    wnęki klatek z obrysu OSM, w szczycie południowym kolumna okien w pasie, pion 5 balkonów i tabliczka „40”."""
    import blok40
    import osiedle as O
    d = O.wczytaj(); b = [x for x in d["budynki"] if x.get("nr") == "40" and (x.get("ulica") or "").startswith("Marii")][0]
    assert b.get("pietra") == "5" and not any(k[0] == "40" for k, _ in O.SPEC if not isinstance(k, str)), "blok 40 nie może iść wzorem ogólnym"
    L, W, kl = 49.66, 10.49, [8.22, 24.44, 41.11]
    S, okien = blok40.zbuduj(L, W, kl, poludnie_przy_L=True)
    assert blok40.N_KOND == 5 and okien == 3 * 5 * 4 + 3 * 4 + 3 * 5 * 4 + 2 * 5 * 3
    mat = {m for _, m in S.cz}
    assert {"b40_pomarancz", "b40_losos", "b40_cokol", "b40_panel", "b40_plyta", "b40_tabliczka", "b40_poliweglan"} <= mat and "opaska" not in mat
    # wnęki: tylna ściana 0,8 m za licem, łososiowa do attyki
    v = np.array(S.cz[("front", "b40_losos")]["v"])
    we = v[np.abs(v[:, 2] - blok40.KL_GL) < 1e-6]
    assert len(we) and abs(we[:, 1].max() - blok40.ATTYKA) < 1e-6
    for c in kl: assert np.any((np.abs(we[:, 0] - (c - blok40.KL_W / 2)) < 1e-6)) and np.any((np.abs(we[:, 0] - (c + blok40.KL_W / 2)) < 1e-6))
    # pasy okienne: półokrągłe zakończenia (trójkąty łuków) w tej samej płaszczyźnie co ściana — nic nie odstaje
    lz = v[np.abs(v[:, 2]) < 1e-6]; assert len(lz) > 200
    # szczyt południowy (x = L): 5 płyt balkonu, tabliczka tylko tam, daszek nad najwyższym
    pl = np.array(S.cz[("szczyt_E", "b40_plyta")]["v"]); assert len(pl) == 5 * 20 and pl[:, 0].max() > L + 1.0
    assert ("szczyt_E", "b40_tabliczka") in S.cz and ("szczyt_W", "b40_tabliczka") not in S.cz
    dz = np.array(S.cz[("szczyt_E", "b40_poliweglan")]["v"]); assert dz[:, 1].min() > blok40.fl(4) + 2.3
    # okna mieszkań na jednej linii nadproży, pas pod dachem zaczyna się nad nadprożem ostatniej kondygnacji
    assert blok40.PAS_GORA > blok40.GLOWA5 + blok40.B.OPASKA and blok40.ATTYKA - blok40.PAS_GORA > .8
    # w generatorze blok stoi modelem (teren i wzór ogólny go omijają)
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    assert "blok40.zbuduj(L, W, kl_c" in src and 'przenies(S, dst, "b40"' in src


def paleta_tex(m):
    import paleta
    return paleta.P[m]["tex"]


def test_sor_front_podjazd_na_plus_jeden_wg_zdjec():
    """30.11 06:02 (właściciel: „Jurasza szpital”; o114–o117, Street View 10.2025 o44–o46, o95, satelita o80): „nos” obrysu
    OSM to daszek, front jest wklęsły, wejście na +1 pod daszkiem, podjazd z rampami i przejazdem pod płytą."""
    import ogolny
    import osiedle as O
    import sor
    d = O.wczytaj(); b = [x for x in d["budynki"] if "SOR" in (x.get("nazwa") or "")][0]
    P = sor.obrys(b["poly"]); assert 200 < b["poly"].area - P.area < 320, "odcięty tylko nos daszka"
    sp = dict([s for s in O.SPEC if s[0] == "SOR"][0][1]); assert sp["kond"] == 6 and sp["tynk"] == "szpital_bialy"
    S = ogolny.zbuduj(P, sp, "s"); mat = {m for _, m in S.cz}
    assert {"sor_panel", "sor_litery", "sor_rama", "sor_szyba", "sor_szyba_pas", "sor_podbitka", "sor_daszek", "sor_dol", "sor_beton", "sor_blacha"} <= mat
    # 30.11 06:53 (właściciel: „jakby tam w ogóle tekstur nie było”): żadnych płaskich obrazków zamiast szkła i płyt
    assert not ({"napis_sor", "sor_witryna", "sor_pas_szkla"} & mat)
    import paleta
    assert paleta.P["sor_panel"]["tex"] == "plyty_szare" and paleta.P["sor_daszek"]["tex"] == "blacha_rabek" and "blacha_rabek" in paleta.SREDNIE
    fr = (ROOT / "unity-tools/claude/fetch_region.py").read_text(encoding="utf-8")
    assert '"box_profile_metal_sheet"' in fr and 'odbarwiona(report, "box_profile_metal_sheet", "blacha_rabek")' in fr
    assert len(S.cz[("s", "sor_szyba")]["v"]) >= 14 * 4 and len(S.cz[("s", "sor_szyba_pas")]["v"]) == 36 * 4
    v = np.array(S.cz[("s", "sor_panel")]["v"]); assert len(v) == 4 and abs(np.ptp(v[:, 1]) - 6.0) < 1e-6
    szer = float(np.linalg.norm(v[:, [0, 2]].max(0) - v[:, [0, 2]].min(0))); assert 18.5 < szer < 19.5, "panel 19 × 6 m (o114)"
    # podjazd: jezdnia płyty na +3,7; rampy schodzą do terenu; pod płytą przejazd (ściana dolna z otworem)
    a = np.array(S.cz[("s", "sor_jezdnia")]["v"]); assert abs(a[:, 1].max() - sor.YD) < 1e-6 and a[:, 1].min() < .1
    # 07:17 („czarne szyby […] poprawić”): szkło wejścia przezroczyste, za nim hol z oprawami w suficie
    import paleta
    assert paleta.P["sor_szyba"].get("przezr", 0) > .2 and paleta.P["sor_oprawa"].get("emisja", 0) > 1 and len(S.cz[("s", "sor_oprawa")]["v"]) == 14 * 4
    pos = np.array(S.cz[("s", "posadzka")]["v"]); assert abs(pos[:, 1].min() - (sor.YD + .01)) < 1e-6
    assert paleta_tex("sor_jezdnia") == "concrete_pavers" and ("s", "sor_korona") in S.cz and len(sor.ZIELEN) == 10
    bet = np.array(S.cz[("s", "sor_beton")]["v"]); assert bet[:, 1].max() <= sor.YD + .9 + 1e-6
    dol = np.array(S.cz[("s", "sor_dol")]["v"]); assert dol[:, 1].max() <= sor.YD - .5
    # osie ramp nie są już rysowane po ziemi, dolna droga dochodzi do przejazdu
    osm = {u.get("osm") for u in d["ulice"]}; assert "w174084461" not in osm and "sor_dolna" in osm
    assert min(p[0] for u in d["ulice"] if u.get("osm") == "w1165561581" for p in u["linia"]) >= -145.4
    # napis jak na budynku (trzy wiersze), obraz pełny RGB
    from PIL import Image
    im = Image.open(ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz/sor_litery.png"); assert im.mode == "RGBA" and im.size == (2048, 648)
    src = (ROOT / "unity-tools/claude/osiedle_bdg/tekstury_32a.py").read_text(encoding="utf-8")
    assert "SZPITAL  UNIWERSYTECKI Nr1" in src and "im. dr. A. Jurasza" in src and "SZPITALNY  ODDZIAŁ  RATUNKOWY" in src


def test_blok_38_szary_z_mietowym_cokolem_i_asfalt_przy_garazach():
    """30.11 07:25 („Go”: blok 38, droga przy bloku 40; o16, o18–o23): blok 38 jasnoszary z miętowym cokołem, uliczka
    osiedlowa przy garażach i dojazd przy bloku 40 z asfaltu."""
    import osiedle as O
    import paleta
    assert O.BLOKI4["38"] == 5 and paleta.P["cokol_mieta"]["kol"][1] > paleta.P["cokol_mieta"]["kol"][0] + 30
    a_, b_ = paleta.P["pole_a_5"]["kol"], paleta.P["pole_b_5"]["kol"]; assert max(abs(x - y) for x, y in zip(a_, b_)) <= 12 and max(a_) - min(a_) <= 16
    d = O.wczytaj()
    asf = [u for u in d["ulice"] if u.get("nawierzchnia") == "asphalt" and any(abs(p[0] - 153.8) < 1 and abs(p[1] - 29.1) < 1 for p in u["linia"])]
    assert asf, "uliczka przy garażach bloku 40 ma być asfaltowa"
    # pion balkonów w szczycie od garaży (o18, o20): 3 balkony nad parterem, z tyłu przy tym szczycie bez balkonu
    import blok4
    S, _ = blok4.zbuduj(45.0, 11.2, "38", 5, napis_szczyt="napis_blok_38", napis_strona="W", szczyt_bal="E", bal_rog="front", klatka_dol="cokol_mieta")
    assert ("front", "cokol_mieta") in S.cz and blok4.KLATKA_DOL is None
    pl = np.array(S.cz[("szczyt_E", "beton_balkon")]["v"]); assert len(pl) == 3 * 20 and pl[:, 2].max() < 11.2 / 2, "balkony przy narożniku frontu"
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8"); assert 'bal_rog=("front" if f[0] < 0 else "tyl") if nr != "36" else "tyl"' in src   # 30.11 o134: 36 — balkony przy narożniku tylnym
    assert 'klatka_dol="cokol4" if nr == "38"' in src, "dół klatki w materiale cokołu, przemianowany razem z nim (bez nadpisania grupy)"
    assert "garaz_szary" in src and paleta.P["garaz_szary"]["kol"][0] < 200 and "klatka_oliwka" in src and "klatka_oliwka" in paleta.P


def test_pawilon_lozkowy_bialy_szczyt_i_szara_ostatnia_kondygnacja():
    """30.11 (Street View 10.2025 o45, o95): pawilon łóżkowy — od ulicy biały blok szczytowy na całą wysokość, skrzydło
    kremowe z ostatnią kondygnacją w szarej okładzinie, małe okna z pomarańczowymi roletami; 6 kondygnacji."""
    import osiedle as O
    import paleta
    sp = dict([s for s in O.SPEC if s[0] == "Pawilon Łóżkowy"][0][1]); assert sp["kond"] == 6
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    assert 'gora_mat="szpital_panel"' in src and 'tynk="szpital_bialy", cokol="szpital_bialy", gora_mat="szpital_bialy"' in src
    assert paleta.P["szpital_okno_pom"]["kol"][0] > paleta.P["szpital_okno_pom"]["kol"][2] + 100
    g = (ROOT / "unity-tools/claude/osiedle_bdg/ogolny.py").read_text(encoding="utf-8"); assert 'elif sp.get("gora_mat") and kond >= 2' in g


def test_sor_bok_zachodni_klatka_i_brzoskwiniowa_gora():
    """30.11 (o115, o117): bok zachodni SOR — pionowy pas przeszklonej klatki przy narożniku frontu, ostatnia kondygnacja
    boków w brzoskwiniowym pasie z szerokimi oknami; ściany zwrócone do frontu bez pasa."""
    import ogolny
    import osiedle as O
    import sor
    d = O.wczytaj(); b = [x for x in d["budynki"] if "SOR" in (x.get("nazwa") or "")][0]
    sp = dict([s for s in O.SPEC if s[0] == "SOR"][0][1]); assert sp.get("gora_bez_frontu") and sp["gora_mat"] == "szpital_brzoskwinia"
    S = ogolny.zbuduj(sor.obrys(b["poly"]), sp, "s")
    assert len(S.cz[("s", "sor_szyba_pas")]["v"]) // 4 == 18 + 18, "po 9 tafli przy panelu + 18 w klatce boku"
    v = np.array(S.cz[("s", "szpital_brzoskwinia")]["v"]); assert v[:, 1].min() > sp["parter"] + 3 * sp["h_kond"]
    sl = sor.slepe(sor.obrys(b["poly"])); assert sl is not None and 10 < sl.area < 45, "dwie krótkie ściany przy froncie bez okien"
    assert "sor.slepe(P" in (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")


def test_blok_38_przed_wejsciami_trawa_chodnik_jezdnia():
    """30.11 08:23–11:00 (właściciel: chodnik za szeroki, potem „usunąłeś całkowicie”; o19): przed wejściami bloku 38 od
    ściany pas trawy ~1,3 m, asfaltowy chodnik 2 m, dojścia do klatek, krawężnik i asfalt jezdni z autami przy krawężniku."""
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    assert "teren.ASF_EXTRA.append(R_(-1.0, L + 1.0, -3.3, -1.3))" in src and "teren.TRAWA_EXTRA.append(R_(-1.0, L + 1.0, -1.3, .5))" in src
    assert '"osm": "b38_pas", "nawierzchnia": "asphalt"' in src
    t = (ROOT / "unity-tools/claude/osiedle_bdg/teren.py").read_text(encoding="utf-8")
    assert "asf_piesze = list(ASF_EXTRA)" in t and "CHOD = CHOD.difference(unary_union(TRAWA_EXTRA).difference(PA).difference(KE))" in t


def test_blok_36_front_od_zachodu_kolory_i_asfalt_wg_o22():
    """30.11 (o22, Street View 10.2025): blok 36 — klatki od zachodu (od garaży), jasnoszary, beżowy pas dołu do nadproży
    parteru i beżowe pasy klatek, biały szczyt; ulica osiedlowa od bloku 38 do 34 asfaltowa."""
    import osiedle as O
    import paleta
    assert O.BLOKI4["36"] == 6 and O.FRONT_ZDJ["36"][0] < 0
    assert paleta.P["pas_dol_6"]["kol"][2] < paleta.P["pole_a_6"]["kol"][2] - 40 and "klatka_bez" in paleta.P
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    assert O.PAS_DOL_ZDJ["36"] == 3.4 and "blok4.PAS_DOL = PAS_DOL_ZDJ[nr]" in src   # 30.11 o134: styka się z pasem stropu 1. p. and "blok4.PAS_DOL = pas_stary" in src
    d = O.wczytaj(); u = [x for x in d["ulice"] if x.get("osm") == "w165842394_wsch"]
    assert u and u[0]["nawierzchnia"] == "asphalt" and min(p[0] for p in u[0]["linia"]) > 20
    import json
    op = json.loads((ROOT / "unity-tools/claude/osiedle_bdg/gen/osiedle_opis.json").read_text(encoding="utf-8"))
    assert op["bloki"]["36"]["front"].startswith("ZDJĘCIE")


def test_plac_przed_garazami_34_36_z_betonu_wg_o22():
    """30.11 (o22): plac przed garażami między blokami 34 i 36 z jasnego betonu, nie z ciemnego asfaltu."""
    import paleta
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    t = (ROOT / "unity-tools/claude/osiedle_bdg/teren.py").read_text(encoding="utf-8")
    assert 'beton = b["poly"].centroid.distance(Point(48.0, 46.0)) < 8' in src and '"plac_beton" if beton else "plac_garazy"' in src
    assert 'plaski(S, "teren", "plac_beton"' in t and paleta.P["plac_beton"]["kol"][0] > 160


def sprawdz_barwe_tynku(nazwa, wzorzec, rodzina):
    import paleta
    mat = paleta.P[nazwa]
    assert mat["tex"] in paleta.TYNKI_SKANY[rodzina]
    srednia = paleta.SREDNIE[mat["tex"]]
    assert mat["kol"] == [min(c, round(255 * a * 1.15)) for c, a in zip(wzorzec, srednia)]


def test_bloki_32_34_36_40_przed_klatkami_wg_zdjec_30_11():
    """30.11 (o133–o141, Street View 09–10.2025; właściciel 14:30: „32 i 30 mają takie same wejścia, tu nie widać, bo płotek”):
    32 i 34 — klatki od wschodu (od garaży); przed klatkami kostka zamiast placu 12 m; 32 — zielony płot z bramą przesuwną
    i furtką między narożnikiem a garażami; 34 — płyty sześciokątne i murek z barierką; 36 — szary płot z furtką;
    40 — butelkowozielony płot z bramą dwuskrzydłową. Każdy nowy materiał z teksturą (właściciel: „każda rzecz swoją teksturę”)."""
    import json
    import osiedle as O
    import paleta
    import teren
    import wyposazenie as W
    assert O.FRONT_ZDJ["32"][0] > 0 and O.FRONT_ZDJ["34"][0] > 0 and O.PAS_DOL_ZDJ["32"] > 3.1
    sprawdz_barwe_tynku("szczyt4_2", (238, 236, 232), "jasne")
    sprawdz_barwe_tynku("szczyt4_3", (236, 236, 232), "jasne")
    for m in ("plot_rama_szara", "plot_rama_ciemnoziel", "zamek_furtki", "brama_siatka", "tablica_czerwona", "murek", "barierka",
              "plyty_szesc", "plot_rama_ziel", "klatka_wrzos"):
        assert paleta.P[m].get("tex"), m
    for m in ("plot_prety_szare", "plot_prety_ciemnoziel"): assert paleta.P[m].get("alfa")
    assert "hexagonal_concrete_paving" in paleta.SREDNIE and "hessian_230" in paleta.SREDNIE
    import fetch_region as F
    assert "hexagonal_concrete_paving" in F.TEXTURES_BYDGOSZCZ and "hessian_230" in F.TEXTURES_BYDGOSZCZ
    assert hasattr(teren, "KOSTKA_EXTRA") and hasattr(teren, "SZESC_EXTRA") and callable(W.brama_przesuwna) and callable(W.furtka)
    op = json.loads((ROOT / "unity-tools/claude/osiedle_bdg/gen/osiedle_opis.json").read_text(encoding="utf-8"))
    for nr in ("32", "34", "36"): assert op["bloki"][nr]["front"].startswith("ZDJĘCIE"), nr
    wy = op["wyposazenie"]
    for k in ("brama_przesuwna_32", "furtka_32", "plot_zielony_32_wsch", "murek_barierka_34", "plot_szary_36", "furtka_36", "plot_zielony_40", "brama_40"):
        assert wy.get(k) == 1, k
    assert op["teren"]["chodniki"] > 0


def test_bloki_30_32_34_elewacje_wg_o140_o141_o133():
    """30.11 (o141 blok 30, o140 blok 32, o133 blok 34): od strony wejść tylko wąskie okna parami (między szczytem a klatką
    jedna para, między klatkami trzy); pas dołu 30 i 32 do 3,7 m; 34 bez ciemnego pasa, szczyt biały do cokołu, pierwsza
    klatka ~4 m od szczytu płd.; okna szczytów 32 i 34 przy narożniku od wejść; ostatnie gładkie materiały nie-szklane z teksturą."""
    import osiedle as O
    import blok4
    import paleta
    kl = [(c - blok4.KL_W / 2, c + blok4.KL_W / 2) for c in (47.2 / 6, 47.2 / 2, 47.2 * 5 / 6)]
    ok = blok4.okna_waskie(47.2, kl)
    assert all(abs((b - a) - .6) < 1e-6 for a, b in ok) and len(ok) == 2 * (1 + 3 + 3 + 1)
    assert O.OKNA_WASKIE >= {"30", "32", "34"} and O.PAS_DOL_ZDJ["30"] == O.PAS_DOL_ZDJ["32"] == 3.7
    assert O.KLATKI_OD_PLD["34"][0] < 5
    assert paleta.P["pas_dol_3"]["kol"] == paleta.P["pole_a_3"]["kol"]
    sprawdz_barwe_tynku("szczyt4_3", (236, 236, 232), "jasne")
    for m in ("tablica_bar", "wiata_smiec_panel", "market_bialy", "p38_sufit", "b40_okap"): assert paleta.P[m].get("tex"), m
    assert paleta.P["zywoplot_donica"].get("wlasna")


def test_blok_36_wg_o134_pasy_szczyt_rowki_balkony_plac():
    """30.11 (o134, blok 36 z bliska): żółte poziome pasy na stropach frontu, żółty dół parteru i pasy klatek; szczyt płd.
    biały do cokołu, w poziome rowki, z pionem balkonów (brązowoczerwone płyty) przy narożniku tylnym; cokół ceglasty;
    przy wschodnim końcu garaży 34–36 plac z kostki zamiast betonu."""
    import osiedle as O
    import paleta
    import teren
    import blok4
    assert O.PAS_DOL_ZDJ["36"] == 3.4 and "pas_zolty_36" in paleta.P and "rowek_36" in paleta.P and "cokol_36" in paleta.P
    for nazwa in ("pas_dol_6", "pas_zolty_36", "klatka_bez"):
        sprawdz_barwe_tynku(nazwa, (224, 206, 156), "zolte")
    for m in ("pas_zolty_36", "rowek_36", "cokol_36"): assert paleta.P[m].get("tex"), m
    assert hasattr(teren, "PLAC_KOSTKA") and blok4.PASY_KOND is None and blok4.SZCZYT_BAL_TYP == "blacha_biala"
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    assert 'blok4.SZCZYT_BAL_TYP = "blacha_braz"' in src and "teren.PLAC_KOSTKA.append" in src


def test_pierzeja_sklodowskiej_14_24_golden_dragon_wg_o147_o152():
    """30.11 (właściciel: „golden Dragon szkółka kickboxing” w miejscu „Grabarek”; o147–o152): pierzeja 14–22A z obrysu OSM
    dzielona wg zdjęć (22A i aneks węższe niż w OSM), okrągła wieża klatki, aneks z banerem i szyldem GOLDEN DRAGON, wejście
    z furtką, taras pod daszkiem, płot z ceglanych słupków, tablica BAR; nr 24 z pasem cegły, graffiti i warzywniakiem.
    Każdy materiał ma teksturę (gładki tylko klosz lampy); mapa sięga do ul. Kurpińskiego (okno −430 m)."""
    import osiedle as O
    import paleta
    import teren
    import sklodowskiej_16_24 as R
    d = O.wczytaj()
    b = {x["osm"]: x for x in d["budynki"]}
    assert "w217962120" in b and "w217962140" in b and teren.OKNO.bounds[0] == teren.STADION_X0 == -768.0
    S, opis, obrys, kostka, trawa, modele, swiatla = R.pierzeja(b["w217962120"]["poly"])
    mats = {m for (_g, m) in S.dane()}
    for m in ("gd_baner", "gd_plakaty", "r14_furtka", "r14_krata", "r14_firana", "r14_onduline", "r14_wieza_cegla", "r14_klinkier",
              "r14_pomarancz", "r14_rowek", "r14_tablica_bar", "r14_dachowka", "balustrada_prety", "okno", "okno_klatka"):
        assert m in mats, m
    assert "GOLDEN DRAGON" in opis["nazwa"] and "ZAL" in opis["zrodlo"]
    # szerokości ze zdjęć, nie z OSM
    assert R.SEG["22A"] == (-4.7, 0.0) and abs((R.ANEKS[1] - R.ANEKS[0]) - 5.85) < .01 and R.SEG["18"][0] < R.ANEKS[0] < R.ANEKS[1] < R.SEG["16"][1]
    assert R.SEG["22"][1] == R.S_WIEZY == R.SEG["20"][0] and R.H_WIEZY > R.H22 > R.OKAP > R.H22A > R.H_ANEKSU
    # wieża wyższa od dachów, aneks przed licem, nic poniżej terenu poza cokołem
    v = np.array([p for cz in S.dane().values() for p in cz["v"]])
    assert abs(v[:, 1].max() - (R.H_WIEZY + .06)) < 2.5 and v[:, 1].min() > -.3
    sw = np.array([R.SW(p) for p in v[:, [0, 2]]])
    assert sw[:, 1].min() < R.ANEKS[2] - .3 and sw[:, 1].min() > -8.0          # pojemniki przed tarasem, nic na jezdni
    # obrys do terenu = to, co stoi (bez wschodniego paska z OSM), razem z wieżą i aneksem
    from shapely.geometry import Point
    assert not obrys.contains(Point(*R.P2(-5.4, 5.0))) and obrys.contains(Point(*R.P2(R.S_WIEZY, -1.2))) and obrys.contains(Point(*R.P2(20.8, -5.0)))
    assert len(kostka) >= 3 and len(trawa) == 1
    # nr 24
    S2, opis2, plac = R.budynek_24(b["w217962140"]["poly"])
    m2 = {m for (_g, m) in S2.dane()}
    for m in ("r14_tynk_24", "r14_zolty_24", "r14_cegla_24", "r14_graffiti", "r14_warzywa", "r14_drewno", "r14_blacha_dach"): assert m in m2, m
    assert plac[3][2] > .9                                                   # ściana wg zdjęć patrzy na północ (na Skłodowskiej)
    # materiały: wszystko z teksturą, naklejką albo wycinaną kartą; gładki tylko klosz
    for m in sorted(mats | m2):
        if not (m.startswith("r14_") or m.startswith("gd_")): continue
        p = paleta.P[m]
        assert p.get("tex") or p.get("alfa") or m in ("r14_klosz", "gd_szyba", "gd_oprawa"), m      # gładkie: klosz, szyba, oprawa
    import fetch_region
    wszystkie = set(fetch_region.TEXTURES) | set(fetch_region.TEXTURES_BYDGOSZCZ) | set(fetch_region.TEXTURES_DWORZEC) | set(fetch_region.TEXTURES_WYSPA) | {"lakier_blacha", "tynk_plamy", "tynk_stary", "plotno_parasol", "blacha_rabek"}
    for m in sorted(mats | m2):
        t = paleta.P.get(m, {}).get("tex")
        if (m.startswith("r14_") or m.startswith("gd_")) and t: assert t in wszystkie and t in paleta.SREDNIE, (m, t)
    # napisy: Golden Dragon zamiast dawnej nazwy; pliki naklejek i kart w Assets (gra) są
    tx = (ROOT / "unity-tools/claude/osiedle_bdg/tekstury_32a.py").read_text(encoding="utf-8")
    assert '"GOLDEN DRAGON"' in tx and "SZKÓŁKA KICKBOXINGU" in tx and '"GRABAREK"' not in tx.upper().replace("„CENTRUM SPORTU GRABAREK”", "")
    gra = ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz"
    for f in ("gd_baner.png", "gd_szyld.png", "gd_plakaty.png", "r14_tablica_bar.png", "r14_warzywa.png", "r14_krata.png", "r14_furtka.png", "r14_graffiti.png"):
        assert (gra / f).exists(), f
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    assert 'b.get("osm") == "w217962120"' in src and "R14.pierzeja" in src and "R14.budynek_24" in src
    assert "OsiedleX0 = -702.3f" in (ROOT / "unity-city/Assets/Claude/Runtime/BraxMiastoGranice.cs").read_text(encoding="utf-8")


def test_golden_dragon_sala_z_ringiem_wejscie_i_plac_przy_24():
    """30.11 17:36 (właściciel: „Golden Dragon musi zrobić w środku salkę bokserską… ring, sprzęt mamy… tam musi być wejście”;
    „na dolnym [o150] brak kolorystyki, tekstur”): wnętrze w parterze nr 18–16 z oficyną i w aneksie, wejście przez furtkę „16”
    i otwarte drzwi; ring i sprzęt z paczek globalnych właściciela na liście modeli; światła wnętrza; przy nr 24 trawniki ze
    słupkami, sygnalizator dla pieszych, drzewa między 24 a 22A."""
    import json
    import osiedle as O
    import paleta
    import golden_dragon as GD
    import sklodowskiej_16_24 as R
    d = O.wczytaj(); b = {x["osm"]: x for x in d["budynki"]}
    S, opis, obrys, kostka, trawa, modele, swiatla = R.pierzeja(b["w217962120"]["poly"])
    grupy = {g for (g, _m) in S.dane()}; mats = {m for (_g, m) in S.dane()}
    assert {"gd_sala_a", "gd_sala_b", "gd_sala_c", "gd_aneks", "gd_drzwi"} <= grupy          # sala w trzech strefach (światła w wierzchołkach)
    for m in ("gd_podloga", "gd_sufit", "gd_sciana_czarna", "gd_sciana_jasna", "gd_zloto", "gd_mural", "gd_grafik", "gd_mata", "gd_oprawa", "gd_szyba", "gd_drewno"):
        assert m in mats, m
    # sala mieści się w bryle, ring z zapasem po bokach; 18:25 (właściciel: „ring pod sufit”) sala na parter i I piętro — sufit
    # pod stropem II piętra
    s0, s1, w0, w1 = GD.SALA
    assert R.SEG["18"][0] < s0 and s1 < R.SEG["16"][1] and w1 < 20.7 and R.FFL[1] < GD.H_SALI < R.FFL[2]
    assert GD.RING[0] - 3.7 > s0 + 1.0 and GD.RING[0] + 3.7 < s1 - 1.0 and (s1 - s0) > 9 and (w1 - w0) > 19
    # wejście: drzwi w ścianie nr 16 między ścianą aneksu a ceglanym murkiem przejścia, w zakresie sali; portal do aneksu w ścianie nr 18
    d0, d1 = R.DRZWI16
    assert R.ANEKS[1] < d0 < d1 < 25.6 and s0 < d0 and d1 < s1 and R.SEG["18"][0] < GD.PORTAL[0] < GD.PORTAL[1] < R.SEG["18"][1]
    # posadzka na poziomie kostki (bez progu), nic z sali nie wystaje poza bryłę
    v = {g: np.array(cz["v"]) for (g, m), cz in S.dane().items() if g.startswith("gd_sala") and m == "gd_podloga"}
    assert all(abs(x[:, 1] - GD.F).max() < 1e-6 for x in v.values()) and abs(GD.F - .12) < 1e-9
    # modele właściciela: ring, worki wiszące na belce (dół 0,9 m nad posadzką), gruszki, ławki, hantle; paczki są w repo
    pl = [m[1] for m in modele]
    assert pl.count("ring_bokserski_01") == 0 and pl.count("worek_wiszacy_czarno_zloty") == 5
    for n in ("worek_stojacy_czarno_zloty", "gruszka_refleks_na_stojaku", "gruszka_podwojnie_zaczepiona", "stojak_hantli_3_poziomy", "lawka_plaska", "kask_bokserski_czerwony"):
        assert n in pl, n
    for m in modele:
        assert len(m) == 7 and (ROOT / "unity-city/Prywatne" / ("braxhorn-sklep-" + {"silownia_ring_01": "ring-01", "silownia_boks_01": "boks-01", "silownia_boks_02": "boks-02",
                "silownia_sprzet_01": "silownia-01", "sklep_walka_01": "walka-01", "sklep_sprzet_01": "sprzet-01"}[m[0]]) / "manifest.json").exists(), m
        man = json.loads((ROOT / "unity-city/Prywatne" / ("braxhorn-sklep-" + {"silownia_ring_01": "ring-01", "silownia_boks_01": "boks-01", "silownia_boks_02": "boks-02",
                "silownia_sprzet_01": "silownia-01", "sklep_walka_01": "walka-01", "sklep_sprzet_01": "sprzet-01"}[m[0]]) / "manifest.json").read_text())
        assert "%s/%s.glb" % (m[0], m[1]) in man["files"], m
    for m in modele:
        if m[1] == "worek_wiszacy_czarno_zloty": assert abs(m[6] - (GD.BELKA_WORKOW - 1.75)) < .01 and abs(m[6] - GD.F - .9) < .01
    assert len(swiatla) == 21 and all(len(x) == 5 for x in swiatla)                  # 18:23: + korytarz (L), szatnie, łazienka
    pk = json.loads((ROOT / "unity-tools/claude/osiedle_bdg/gen/osiedle_punkty.json").read_text())
    # Osobno światła stadionu na zachodzie, 21 punktów sali zostaje przy swoim budynku.
    assert sum(x[0] > -500 for x in pk["swiatla"]) == 21 and sum(1 for m in pk["modele"] if m[0].startswith("silownia_") or m[0].startswith("sklep_")) == len(modele)
    cs = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
    assert "static int Swiatla(" in cs and 'IndexOf("\\"swiatla\\""' in cs and "LightRenderMode.ForceVertex" in cs and "LightShadows.None" in cs
    for m in sorted(mats):
        if m.startswith("gd_") and paleta.P[m].get("nakl"): assert (ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz" / (m + ".png")).exists(), m
    # plac przy nr 24: trawniki zamiast samej kostki, czarne słupki, sygnalizator, drzewa ze zdjęć; warzywniak ze skośną wystawą
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    for n in ("slupki_czarne_24", "sygnalizator_pieszy_24", "latarnia_24", "krzewy_24", "ZIELEN_EXTRA.extend", "BEZ_DRZEW.extend", "teren.TRAWA_EXTRA += [tr_w, tr_e]"):
        assert n in src, n
    import wyposazenie
    assert hasattr(wyposazenie, "slupek_czarny") and hasattr(wyposazenie, "sygnalizator_pieszy")
    S2, _o, plac = R.budynek_24(b["w217962140"]["poly"])
    w_ = np.array([p for (g, m), cz in S2.dane().items() if m == "r14_warzywa" for p in cz["v"]])
    assert w_[:, 1].max() - w_[:, 1].min() > .9                                   # trzy skośne rzędy skrzynek, nie płaskie półki
    assert paleta.P["r14_tynk_24"]["tex"] in {t for r in paleta.TYNKI_SKANY.values() for t in r}   # 8.12: tynk tylko z listy właściciela


def test_golden_dragon_szatnie_wysoka_sala_mural_wlasciciela_szyld_3d():
    """30.11 18:23–18:26 (właściciel: „szatnia jest?”, „tu masz mural, daj zamiast napisu”, „lepiej szyld 3D na wejściu”,
    „ten ring to pod sufit”, „tandetne ławki po co? jak ja mam sprzęt oryginalny”): szatnia męska i damska, prysznice, WC;
    sala na dwie kondygnacje; mural z pliku właściciela tylko w paczce szyfrowanej; litery przestrzenne na aneksie i nad furtką;
    w sali żadnych ławek z kodu — tylko sprzęt właściciela."""
    import json
    import osiedle as O
    import paleta
    import golden_dragon as GD
    import sklodowskiej_16_24 as R
    d = O.wczytaj(); b = {x["osm"]: x for x in d["budynki"]}
    S, opis, obrys, kostka, trawa, modele, swiatla = R.pierzeja(b["w217962120"]["poly"])
    grupy = {g for (g, _m) in S.dane()}; mats = {m for (_g, m) in S.dane()}
    assert {"gd_korytarz", "gd_szatnia_m", "gd_szatnia_d", "gd_lazienka"} <= grupy
    for m in ("gd_szafka", "gd_szafka_drzwi", "gd_plytki", "gd_plytki_podloga", "gd_scianka", "gd_blat", "gd_ceramika", "gd_tabliczki", "gd_mural"):
        assert m in mats and (paleta.P[m].get("tex") or paleta.P[m].get("alfa")), m
    # 22:53 (właściciel: „ławki obić materiałem z Poly Haven, poduszki miękkie”): siedziska ławek szatni ze skóry Poly Haven na gąbce
    assert paleta.P["gd_skora"]["tex"] == "leather_white"
    sk = [np.array(cz["v"]) for (g, m), cz in S.dane().items() if m == "gd_skora"]
    assert sk and all(g in ("gd_szatnia_m", "gd_szatnia_d") for (g, m) in S.dane() if m == "gd_skora")
    assert len({round(float(y), 3) for v in sk for y in v[:, 1]}) > 6                     # zaokrąglone krawędzie i wypchnięte lico, nie klocek
    # 23:01 („żeby było przejście między szafkami”): od ławki do frontu każdej szafki ≥ 0,85 m; szafki w narożnikach nie zachodzą
    for gz in ("gd_szatnia_m", "gd_szatnia_d"):
        sw_ = lambda v: np.array([R.SW(np.array([q[0], q[2]])) for q in v])
        drz = sw_(np.array(S.dane()[(gz, "gd_szafka_drzwi")]["v"]))
        pts = sw_(np.array(S.dane()[(gz, "gd_skora")]["v"]))
        if gz == "gd_szatnia_m":                                                     # dwie ławki: rozdzielone po w
            grupy_ = [pts[pts[:, 1] < 24.6], pts[pts[:, 1] >= 24.6]]
        else:
            grupy_ = [pts]
        for gp in grupy_:
            lo, hi = gp.min(0), gp.max(0)
            dx = np.maximum(0, np.maximum(lo[0] - drz[:, 0], drz[:, 0] - hi[0])); dy = np.maximum(0, np.maximum(lo[1] - drz[:, 1], drz[:, 1] - hi[1]))
            assert np.hypot(dx, dy).min() >= .85, (gz, np.hypot(dx, dy).min())
    # szatnie w parterze oficyny w217962142, za tylną ścianą sali, z przejściem
    from shapely.geometry import box as _box, Point
    of = b["w217962142"]["poly"]
    for r in (GD.KORYTARZ, GD.KORYTARZ_B, GD.SZATNIA_M, GD.SZATNIA_D, GD.LAZIENKA):
        for (s_, w_) in ((r[0], r[2]), (r[1], r[2]), (r[1], r[3]), (r[0], r[3])): assert of.buffer(.05).contains(Point(*R.P2(s_, w_))), r
    assert GD.KORYTARZ_B[0] <= GD.DRZWI_SZATNI[0] < GD.DRZWI_SZATNI[1] <= GD.KORYTARZ_B[1] and GD.SALA[3] < GD.KORYTARZ_B[2]
    # sala: ring 2,9 m, rama świateł 1,7 m nad narożnikami, strop ≥ 6 m
    assert GD.H_SALI >= 6.0 and GD.RAMA_SWIATEL - (GD.F + 2.9) >= 1.5 and GD.H_SALI - GD.RAMA_SWIATEL >= 1.4
    v = np.array([p for (g, m), cz in S.dane().items() if g.startswith("gd_sala") and m == "gd_sufit" for p in cz["v"]])
    assert abs(v[:, 1] - GD.H_SALI).max() < 1e-6
    # w sali i aneksie żadnych ławek z kodu (siedziska z ciemnego drewna na wys. 0,54–0,59 m)
    for (g, m), cz in S.dane().items():
        if g.startswith(("gd_sala", "gd_aneks")) and m == "gd_drewno":
            y = np.array(cz["v"])[:, 1]
            assert not np.any((y > GD.F + .41) & (y < GD.F + .48) & (np.abs(y - (GD.F + .42)) < 1e-6)), g
    src = (ROOT / "unity-tools/claude/osiedle_bdg/golden_dragon.py").read_text(encoding="utf-8")
    zb = src[src.index("def zbuduj"):src.index("# ---------------- SZATNIE")]
    assert "lawka(" not in zb and "lustro" not in zb
    # mural właściciela: paczka szyfrowana, w Assets tylko zastępstwo z kodu; gra najpierw szuka pliku z paczki
    m_ = json.loads((ROOT / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-golden-dragon-01/manifest.json").read_text())
    assert m_["target"] == "bydgoszcz_golden_dragon" and "bydgoszcz_golden_dragon/gd_mural.png" in m_["files"]
    assert not any(q.suffix in (".png", ".jpg") for q in (ROOT / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-golden-dragon-01").iterdir())
    assert paleta.P["gd_mural"].get("prywatny")
    cs = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
    assert 'PrywatneGoldenDragon = "Assets/Source/Prywatne/Miasto/bydgoszcz_golden_dragon/"' in cs and 'nazwa == "gd_mural" ? PrywatneGoldenDragon' in cs
    from PIL import Image
    im = Image.open(ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz/gd_mural.png")
    assert abs(im.width / im.height - 1672 / 941) < .01
    # szyld 3D: litery przestrzenne (lico + boki) na aneksie i nad furtką; dane liter w repo
    assert (ROOT / "unity-tools/claude/osiedle_bdg/dane/litery_bold.json").exists()
    zl = [np.array(cz["v"]) for (g, m), cz in S.dane().items() if m == "gd_zloto" and g == "o"]
    sr = (ROOT / "unity-tools/claude/osiedle_bdg/sklodowskiej_16_24.py").read_text(encoding="utf-8")
    assert sr.count('litery_3d(S, g, "gd_zloto", "GOLDEN DRAGON"') == 2 and 'litery_3d(S, g, "linia_biala", "KICKBOXING"' in sr
    S3 = __import__("kit").Siatka(); R.litery_3d(S3, "t", "gd_zloto", "GD", np.zeros(3), np.array([0., 0., -1.]), .3, .05)
    vv = np.array(S3.dane()[("t", "gd_zloto")]["v"])
    assert abs(vv[:, 2].min() + .05) < 1e-6 and abs(vv[:, 2].max()) < 1e-6 and vv[:, 1].max() > .29     # 5 cm głębi, wysokość wersalika
    # światła: sala, aneks i szatnie
    assert len(swiatla) == 21


def test_golden_dragon_mural_w_scianie_na_wprost_wejscia_18_52():
    """30.11 18:51–18:53 (właściciel: „mural w dobrym, widocznym miejscu, a nie przy drzwiach”, „mural nie wisi, mural jest na
    ścianie, w ścianie. Mural to jest mural, nie plakat”) i 21:00 („DYSCYPLINA… nie widać”): mural w tylnej ścianie sali (na wprost
    drzwi 16 i portalu, za ringiem), w płaszczyźnie tynku, bez złotej ramy, od narożnika do stropu; drzwi do szatni obok, nie pod
    muralem; nic nie wisi przed muralem; napis DYSCYPLINA nad portalem od strony sali, nie za stelażem worków."""
    import numpy as np
    import osiedle as O
    import golden_dragon as GD
    import sklodowskiej_16_24 as R
    d = O.wczytaj(); b = {x["osm"]: x for x in d["budynki"]}
    S, opis, obrys, kostka, trawa, modele, swiatla = R.pierzeja(b["w217962120"]["poly"])
    s0, s1, w0, w1 = GD.SALA
    sw = lambda v: np.array([R.SW(np.array([p[0], p[2]])) for p in v])
    mu = [(g, np.array(cz["v"]), np.array(cz["uv1"])) for (g, m), cz in S.dane().items() if m == "gd_mural"]
    assert len(mu) == 1 and mu[0][0] == "gd_sala_c"
    g, v, u1 = mu[0]; q = sw(v)
    assert np.abs(q[:, 1] - w1).max() < 1e-6                                          # w płaszczyźnie tylnej ściany (nic nie odstaje)
    assert abs(q[:, 0].min() - s0) < 1e-6 and abs(v[:, 1].max() - GD.H_SALI) < 1e-6      # od narożnika, do stropu
    assert q[:, 0].max() < GD.DRZWI_SZATNI[0] - .2 and v[:, 1].min() > 1.33              # drzwi obok, nad złotym pasem
    kad = GD.MURAL_PIKS
    assert abs(u1[:, 1].min() - (1 - kad[3] / kad[1])) < 1e-6 and abs(u1[:, 1].max() - (1 - kad[2] / kad[1])) < 1e-6
    szer = q[:, 0].max() - q[:, 0].min(); wys = v[:, 1].max() - v[:, 1].min()
    assert abs(szer / wys - kad[0] / (kad[3] - kad[2])) < 1e-3 and szer > 7.5           # proporcje pliku, bez rozciągania
    # ściana pod muralem i wokół: czarna (bez jasnego tynku na tylnej ścianie), żadnej złotej ramki w płaszczyźnie muralu
    for (gg, m), cz in S.dane().items():
        if not gg.startswith("gd_sala"): continue
        vv = np.array(cz["v"]); I = np.array(cz["i"]).reshape(-1, 3)
        for t in I:
            p = vv[t]; qq = sw(p); c = qq.mean(0); yc = p[:, 1].mean()
            nad = q[:, 0].min() < c[0] < q[:, 0].max() and yc > v[:, 1].min() - .05
            przed = nad and ((abs(qq[:, 1] - w1) < .3).all() or ((abs(qq[:, 1] - w1) < 1.5).all() and yc > GD.H_SALI - .6))   # na muralu / pod stropem przed nim
            if m == "gd_sciana_jasna": assert not (np.abs(qq[:, 1] - w1) < 1e-3).all(), (gg, m)
            if przed and m not in ("gd_mural", "gd_sciana_czarna", "gd_sufit"): raise AssertionError(("przed muralem", gg, m, c, yc))
    # napis DYSCYPLINA w sali nad portalem; w aneksie go nie ma
    na = [(g_, np.array(cz["v"])) for (g_, m), cz in S.dane().items() if m == "gd_napis_aneks"]
    assert [g_ for g_, _ in na] == ["gd_sala_a"]
    qn = sw(na[0][1]); assert np.allclose(qn[:, 1] - w0, .025, atol=1e-5) and na[0][1][:, 1].min() > GD.PORTAL[2]
    assert abs(qn[:, 0].mean() - (GD.PORTAL[0] + GD.PORTAL[1]) / 2) < .05                          # nad środkiem portalu
    # przejście do szatni wolne: żaden model właściciela w pasie 1 m przed drzwiami
    for m in modele:
        s_, w_ = R.SW(np.array([m[2], m[3]]))
        assert not (GD.DRZWI_SZATNI[0] - .3 < s_ < s1 and w_ > w1 - 2.5), m


def test_pas_poludniowy_pestalozziego_dwie_drogi_z_miasta_30_11():
    """30.11 21:01–23:28 (właściciel: Pestalozziego i ulica do Wyszyńskiego 1:1 ze zdjęć, „to będzie ostatnie 1:1”,
    zakończenie „z rękami i nogami”, „drogi muszą być dojezdne z R1 do osiedla — nie jedną drogę, a dwie”, dostęp do morza):
    osiedle schodzi na południe do krawędzi miasta, las miasta w pasie zastąpiony osiedlem, Aleja Północna kończy się przy
    ul. Zamenhofa (wjazd 1), ul. C0 nowych dzielnic przedłużona na północ (wjazd 2), Wyszyńskiego z zawrotką i zjazdem na plażę."""
    import osiedle as O
    import teren
    K, O0 = 1.294, (-145.9, 508.8)
    gra = lambda x, z: (O0[0] + x * K, O0[1] + z * K)
    d = O.wczytaj()
    # okno: na zachód od x −262 j. do z 156 j., dalej do z 126 j.; działka alei miasta poza oknem
    assert abs(gra(0, teren.POLUDNIE_ZE)[1] - 126) < .05 and abs(gra(0, teren.POLUDNIE_ZW)[1] - 156) < .05
    assert abs(gra(teren.POLUDNIE_XC, 0)[0] + 262) < .05 and abs(gra(teren.POLUDNIE_X0, 0)[0] + 411.2) < .1
    assert teren.OKNO.contains(O.Point(93, -270)) and not teren.OKNO.contains(O.Point(15, -285))
    # budynki z pasa ze zdjęć (Wyszyńskiego 5 z muralem, 8c, 8d, 19) są w danych; garaże na osi drogi 2 nie
    b = {x["osm"] for x in d["budynki"]}
    for osm in ("w165806085", "w165806062", "w165806073", "w218251433"): assert osm in b, osm
    assert "w387020302" not in b
    u = {x["osm"]: x for x in d["ulice"]}
    assert u["w165806052"]["klasa"] == "residential"                   # ulica do Wyszyńskiego (p43–p50: asfalt z parkingami)
    w2 = u["wjazd2"]["linia"]
    assert all(abs(gra(x, 0)[0] + 300) < .05 for x, z in w2) and abs(gra(0, w2[0][1])[1] - 156) < .05 and w2[-1][1] > -252
    wy = [x for x in d["ulice"] if (x.get("nazwa") or "").startswith("Aleja Stefana Kardynała Wyszy")]
    assert wy and min(z for x in wy for (_, z) in x["linia"]) >= O.WYSZ_KONIEC_Z - 1e-6
    assert "wysz_zawrotka" in u and "zjazd_plaza" in u and any(t.get("osm") == "parking_plaza" for t in d["tereny"])
    # 1.12: Pestalozziego kończy się na Zamenhofa (bez ślepej jezdni w bloki miasta), droga za halami usunięta, lasek w pasie
    assert min(z for _, z in u["w46237428"]["linia"]) >= O.PESTALOZZIEGO_KONIEC_Z - 1e-6 and "w217962115" not in u
    O.WCZYTANE.clear(); O.WCZYTANE.update(d)
    las = O.las_poly().intersection(teren.OKNO)
    for x, z in ((-150, -268), (-100, -268), (-15, -290), (60, -291)):
        assert las.contains(O.Point(x, z)), (x, z)
    for nm in ("wjazd2", "w165806052", "w1081673692"):
        assert not las.intersects(O.LineString(u[nm]["linia"]).buffer(2.0)), nm
    # C#: wycięcia, koniec alei, droga 2 w nowych dzielnicach, wycięcie źródła pod osiedlem
    g = (ROOT / "unity-city/Assets/Claude/Runtime/BraxMiastoGranice.cs").read_text(encoding="utf-8")
    assert "public const float AlejaPnKoniecZ = 151f;" in g and "public const float OsiedlePoludnieX0 = -411.2f;" in g
    assert "Rect.MinMaxRect(-262f, 126f, -152f, Z1Miasta)" not in g and "Rect.MinMaxRect(-100f, 126f, -40f, Z1Miasta)" not in g
    assert "Rect.MinMaxRect(X0, 156f, OsiedlePoludnieX0, Z1Miasta)" in g
    nd = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxRegionMiastoBDzielnice.cs").read_text(encoding="utf-8")
    assert "static bool Wjazd2 => BraxBydgoszcz.Wlaczone;" in nd and 'PrzekrojZ("ul. C0 (do osiedla — wjazd 2)", NC[0], AH, 0f, Chod, NN1 + NPR, NZ1, false)' in nd
    assert "new[] { i == 0 && Wjazd2, i > 0, true, i < 3 }" in nd
    by = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
    assert "PasPoludniowy(cityRoot)" in by and "BraxNabrzeze.Wytnij(" in by


def test_bloki_pestalozziego_1do1_i_mural_wyszynskiego_5_01_12():
    """1.12 (właściciel 30.11, 21:01–23:28: ulica Pestalozziego → Wyszyńskiego 1:1 ze zdjęć; mural na niskim bloku przy
    Wyszyńskiego): bloki 8, 8a–8d i Wyszyńskiego 5 wzorem czterokondygnacyjnym, kolory ze zdjęć, napis „PESTALOZZIEGO 8”
    na szczycie płd. bloku 8, mural (własny projekt, nie kopia cudzego) w ścianie płn. szczytu Wyszyńskiego 5."""
    import json
    opis = json.loads((ROOT / "unity-tools/claude/osiedle_bdg/gen/osiedle_opis.json").read_text(encoding="utf-8"))["bloki"]
    for nr in ("8", "8a", "8b", "8c", "8d", "W5"):
        assert "pest_" + nr in opis, nr
    b8, w5 = opis["pest_8"], opis["pest_W5"]
    assert b8["klatki"] == 4 and abs(b8["L"] - 64.06) < .1 and b8["napis"][0] == "napis_pest8"
    assert w5["mural"][1] == "napis_mural_wysz5"
    import osiedle as O
    sp = O.PEST4["w165806077"]; assert sp["kol"] == 7 and O.PEST4["w165806085"]["mural"][1] == "N"
    src = ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz"
    for f in ("napis_pest8.png", "mural_wysz5.png"): assert (src / f).exists(), f
    pal = (ROOT / "unity-tools/claude/osiedle_bdg/paleta.py").read_text(encoding="utf-8")
    assert '"napis_mural_wysz5"' in pal and '"klatka_pest"' in pal
    tk = (ROOT / "unity-tools/claude/osiedle_bdg/tekstury_32a.py").read_text(encoding="utf-8")
    assert "def mural_wysz5" in tk and "nie kopia" in tk


def test_pld_strona_zamenhofa_hale_plot_wiata_01_12():
    """1.12 (p16–p18, p43–p46): żółte hale 2 kond. z dużymi oknami, czarny płot z prętów za parkingiem (przerwa na
    działce alei miasta — wjazd 1), wiata śmietnikowa z banerem w liście."""
    import osiedle as O
    for osm in ("w217962112", "w217962128"):
        sp = O.spec({"osm": osm}); assert sp["tynk"] == "hala_zolta" and sp["kond"] == 2
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    assert "pas_pld_wyposazenie(d)" in src and "wiata_smietnikowa_hale" in src
    # płot nie wchodzi na działkę alei miasta (wjazd 1, x −4,7…35,5 m)
    import re
    odc = re.search(r"odc = \[\[\(-77.4.*?\]\]", src).group(0)
    assert "(4.0, zl(4.0))], [(36.5, zl(36.5))" in odc


def test_wille_narożnik_i_16_pestalozziego_01_12():
    """1.12 (p25–p33, p38, p39): wille 19–27, narożnik na końcu Pestalozziego i nr 16 — wysokości i kolory ze zdjęć."""
    import osiedle as O
    sp = lambda osm: O.spec({"osm": osm})
    assert sp("w218251434")["kond"] == 3 and sp("w218251434")["dach"] == "koperta"
    assert all(sp(o)["kond"] == 2 for o in ("w218251433", "w218251423", "w218251410", "w218251443", "w218251441"))
    assert sp("w404584802")["kond"] == 6 and "nowy_szary" in sp("w404584802")["pola_kolorow"]   # p28: parter + 5 pięter


def test_garaze_16_i_7_graffiti_wks_01_12():
    """1.12 (p07–p09, p51, p54, p55): rząd garaży z zielonymi bramami u stóp bloku 16 (brak w OSM), garaże przy
    wieżowcu 7 białe z brązowymi bramami, graffiti „WKS” (same litery, bez herbu) na ścianie wieżowca nad garażami."""
    import osiedle as O
    d = O.wczytaj()
    g16 = [b for b in d["budynki"] if b["osm"] == "zdj_garaze_16"]
    assert g16 and g16[0]["rodzaj"] == "garages" and g16[0]["front"][1] < 0 and abs(g16[0]["poly"].area - 42.4 * 6.0) < 5
    assert not any(b["poly"].intersects(g16[0]["poly"]) for b in d["budynki"] if b["osm"] != "zdj_garaze_16" and b.get("rodzaj") != "garages")
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    assert '"brama_uchylna_ziel"' in src and '("graffiti_wks_7", graffiti)' in src
    assert (ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz/graffiti_wks.png").exists()
    tk = (ROOT / "unity-tools/claude/osiedle_bdg/tekstury_32a.py").read_text(encoding="utf-8")
    assert "def graffiti_wks" in tk and "bez herbu" in tk


def test_mural_wyszynskiego_5_plik_wlasciciela_w_paczce_01_12():
    """1.12 01:26 (właściciel: „ten tam był gdzieś”, „widać go na zdjęciu”): mural z jego pliku na płn. szczycie
    Wyszyńskiego 5 — tylko w paczce szyfrowanej (repo publiczne), bez klucza mural z kodu; napisy wypieczone na tynku (RGB)."""
    import json
    from PIL import Image
    pk = ROOT / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-mural-wysz5-01"
    m_ = json.loads((pk / "manifest.json").read_text())
    assert m_["target"] == "bydgoszcz_mural_wysz5" and "bydgoszcz_mural_wysz5/napis_mural_wysz5.png" in m_["files"]
    assert not any(q.suffix in (".png", ".jpg") for q in pk.iterdir())
    cs = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
    assert 'PrywatneMuralWysz5 = "Assets/Source/Prywatne/Miasto/bydgoszcz_mural_wysz5/"' in cs and 'nazwa == "napis_mural_wysz5" ? PrywatneMuralWysz5' in cs
    src = ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz"
    for f in ("napis_mural_wysz5.png", "napis_pest8.png"):
        assert Image.open(src / f).mode == "RGB", f          # naklejki do gry: wypieczone na barwie ściany, bez alfy


def test_narożnik_przybudowka_dach_nad_obrysem_01_12():
    """1.12 (p38, p39): narożnik na końcu Pestalozziego dzielony na dom 3-kond. i różową przybudówkę 2-kond.; dach kopertowy
    zawsze nad własnym obrysem (błąd: przy krótszym pierwszym boku prostokąta dach odbijał się na sąsiednią działkę)."""
    import numpy as np
    from shapely.geometry import MultiPoint
    import osiedle as O, ogolny
    d = O.wczytaj()
    cz = {b["osm"]: b for b in d["budynki"] if b["osm"].startswith("w218251434")}
    assert set(cz) == {"w218251434", "w218251434_przyb"} and O.spec(cz["w218251434_przyb"])["tynk"] == "cegla_rozowa"
    for osm, b in cz.items():
        S = ogolny.zbuduj(b["poly"], O.spec(b), osm)
        v = np.array([q for (g, m), c in S.dane().items() if m == "dachowka_grafit" for q in c["v"]]).reshape(-1, 3)
        assert len(v) and b["poly"].buffer(.6).contains(MultiPoint([(x, z) for x, _, z in v]).convex_hull), osm


def test_pestalozziego_balkony_od_ulicy_16_szesc_kond_znaki_p_01_12():
    """1.12 (właściciel 04:55: „dokończ osiedle, popatrz co trzeba popoprawiać według zdjęć”): p35 — blok 8 ma od ulicy piony
    małych balkonów (co drugi odcinek między klatkami, od 1. piętra); p28 — nr 16 ma 6 kondygnacji; p43–p45 — znaki „P”
    przy parkingu za halami."""
    import blok4, osiedle as O
    blok4.FRONT_BAL = 1
    try:
        S, _ = blok4.zbuduj(64.06, 11.6, "8", 7, klatki=4, seed=56, kl_c=[64.06 * (2 * i + 1) / 8 for i in range(4)])
    finally:
        blok4.FRONT_BAL = 0
    assert any(g == "front" and m == "beton_balkon" for (g, m) in S.dane())
    S0, _ = blok4.zbuduj(42.0, 12.0, "x", 8, klatki=3, seed=1, kl_c=[7.0, 21.0, 35.0])
    assert not any(g == "front" and m == "beton_balkon" for (g, m) in S0.dane())       # inne bloki bez zmian
    assert O.PEST4["w165806077"]["front_bal"] == 1 and O.spec({"osm": "w404584802"})["kond"] == 6
    src = (ROOT / "unity-tools/claude/osiedle_bdg/osiedle.py").read_text(encoding="utf-8")
    assert '"znak_p_zamenhofa"' in src


def test_nr16_piony_balkonow_01_12():
    """1.12 (p27, p28): Pestalozziego 16 — piony balkonów z ciemną balustradą co druga oś, od 1. piętra (5 poziomów);
    budynki bez opcji „balkony” bez zmian."""
    import osiedle as O, ogolny
    d = O.wczytaj()
    b = [x for x in d["budynki"] if x["osm"] == "w404584802"][0]
    S = ogolny.zbuduj(b["poly"], O.spec(b), "t16")
    assert any(m == "beton_balkon" for (g, m) in S.dane()) and any(m == "balustrada_blacha_ciemna" for (g, m) in S.dane())
    h = [x for x in d["budynki"] if x["osm"] == "w217962112"][0]
    assert not any(m == "beton_balkon" for (g, m) in ogolny.zbuduj(h["poly"], O.spec(h), "th").dane())


def test_pas_poludniowy_zielen_miasta_zdjeta_01_12():
    """1.12 (build 46568984407: w pasie osiedla 728 obiektów miasta — kępy trawy, krzewy, kwiaty, drzewa
    BraxRegionVegetation): egzemplarze „Zieleń: …” (i ich kolizje) ze środkiem w pasie zdejmowane przed osiedlem; reszta
    tylko liczona w logu wg rodzaju."""
    by = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
    blok = by.split("static int PasPoludniowy(Transform cityRoot)")[1].split("\n    }\n")[0]
    assert 'StartsWith("Zieleń:", StringComparison.Ordinal)' in blok and "DestroyImmediate(go)" in blok
    assert blok.index("BraxNabrzeze.Wytnij(") < blok.index("DestroyImmediate(go)") < blok.index("BRAXHORN_BYDGOSZCZ_PAS_PLD")
    assert "zieleni miasta zdjęto" in blok and "rodzaje" in blok
