#!/usr/bin/env python3
"""MIASTO R1 — Stary Rynek / Mostowa / Focha / Opera (Bydgoszcz): mapa OpenStreetMap (ODbL, © autorzy OpenStreetMap)
przeliczona na metry od kotwicy (środek kościoła Wniebowzięcia NMP, Gdańska 2). W grze: PunktZerowy (dane/rynek_rzut.json,
gra_a) + metry × K — układ kolegi przesunięty o (+42; +763) j. wg przyjętego planu połączeń (właściciel 23.11, 17:05 / 19:56).
    pobierz_osm.py            (przelicza zapisany dane/rynek_osm_map.xml)
"""
import json
import xml.etree.ElementTree as ET
from pathlib import Path

DANE = Path(__file__).resolve().parent / "dane"
# 7.12: budynki zapisane w OSM jako multipoligon (zewnętrzny obrys staje się zwykłym budynkiem)
BUDYNKI_REL = {"12128244": "Długa 52 / Jana Kazimierza 5 — Wojewódzki Sąd Administracyjny (podkowa)",
               # 9.12: pozostałe budynki-multipoligony, które dotąd były pustym miejscem w mieście (sprawdzone w rynek.glb:
               # nic ponad 5 m w obrysie); r8519501 przy pl. Kościeleckich buduje pl_koscieleckich.py, r9751656 — mostowa.py
               "1807846": "Mostowa 1", "15461959": "Focha 20 (hotel)", "19438137": "Jezuicka 2 (kamienica)",
               "6477591": "3 Maja 6 (hotel)"}


def _sklej(odcinki):
    """Łączy drogi zewnętrznego obrysu w jeden pierścień (końce wspólnymi węzłami)."""
    odc = [list(o) for o in odcinki if o]
    if not odc: return []
    pierscien = odc.pop(0)
    while odc:
        for k, o in enumerate(odc):
            if o[0] == pierscien[-1]: pierscien += o[1:]
            elif o[-1] == pierscien[-1]: pierscien += o[::-1][1:]
            else: continue
            odc.pop(k); break
        else: break
    return pierscien


def _konwertuj(pliki, z_rel=False):
    R = json.loads((DANE / "rynek_rzut.json").read_text())
    la, lo, MLAT, MLON = R["lat_a"], R["lon_a"], R["MLAT"], R["MLON"]
    # 2.12 (właściciel 02:20: „aż do drugiego mostu”): drugi wycinek na wschód — Stary Port 13–21, Most Bernardyński
    # (dane/rynek_osm_wsch.xml, api.openstreetmap.org bbox 18.0040–18.0140 × 53.1195–53.1255, pobrane 2.12.2026);
    # obiekty z pierwszego wycinka mają pierwszeństwo, nowe dopisywane na końcu (kolejność starych bez zmian)
    korzenie = [ET.fromstring((DANE / f).read_bytes()) for f in pliki if (DANE / f).exists()]
    nodes, ntag = {}, {}
    for root in korzenie:
        for e in root.iter("node"):
            if e.get("id") in nodes: continue
            nodes[e.get("id")] = (round((float(e.get("lon")) - lo) * MLON, 2), round((float(e.get("lat")) - la) * MLAT, 2))
            t = {g.get("k"): g.get("v") for g in e.iter("tag")}
            if t: ntag[e.get("id")] = t
    ways = {}
    for root in korzenie:
        for w in root.iter("way"):
            if w.get("id") in ways: continue
            ways[w.get("id")] = ([n.get("ref") for n in w.iter("nd")], {g.get("k"): g.get("v") for g in w.iter("tag")})
    widziane = set()
    root = ET.Element("osm")
    for r_ in korzenie:
        for rel in r_.iter("relation"):
            if rel.get("id") in widziane: continue
            widziane.add(rel.get("id")); root.append(rel)
    bud, ulice, tereny, punkty = [], [], [], []
    for i, (refs, t) in ways.items():
        p = [nodes[r] for r in refs if r in nodes]
        if len(p) < 2: continue
        if ("building" in t or "building:part" in t) and len(p) >= 4:
            bud.append({"osm": "w" + i, "czesc": "building:part" in t, "nr": t.get("addr:housenumber"), "ulica": t.get("addr:street"),
                        "rodzaj": t.get("building") or t.get("building:part"), "pietra": t.get("building:levels"),
                        "pietra_dach": t.get("roof:levels"), "wysokosc": t.get("height"), "min_wys": t.get("min_height"),
                        "dach": t.get("roof:shape"), "kolor": t.get("building:colour"), "kolor_dachu": t.get("roof:colour"),
                        "material": t.get("building:material"), "nazwa": t.get("name"), "zabytek": t.get("historic") or t.get("heritage"),
                        "uzytek": t.get("amenity") or t.get("shop") or t.get("tourism"), "obrys": p})
        elif "highway" in t:
            ulice.append({"osm": "w" + i, "klasa": t["highway"], "nazwa": t.get("name"), "most": t.get("bridge"), "warstwa": t.get("layer"),
                          "nawierzchnia": t.get("surface"), "pasy": t.get("lanes"), "jednokier": t.get("oneway"), "obszar": t.get("area") == "yes",
                          "tory": None, "linia": p})
        elif t.get("railway") in ("tram", "rail"):
            ulice.append({"osm": "w" + i, "klasa": "tory_" + t["railway"], "nazwa": t.get("name"), "most": t.get("bridge"), "linia": p})
        else:
            k = (t.get("waterway") and ("rzeka_" + t["waterway"])) or (t.get("natural") == "water" and "woda") or \
                (t.get("man_made") == "bridge" and "most") or t.get("leisure") or t.get("landuse") or t.get("natural") or \
                t.get("place") or (("ogrodzenie:" + t["barrier"]) if "barrier" in t else None) or t.get("amenity") or t.get("man_made")
            if k: tereny.append({"osm": "w" + i, "rodzaj": k, "nazwa": t.get("name"), "nawierzchnia": t.get("surface"),
                                 "zamkniety": p[0] == p[-1], "linia": p})
    for rel in root.iter("relation"):          # woda i place jako multipoligony (Brda jest relacją)
        t = {g.get("k"): g.get("v") for g in rel.iter("tag")}
        if t.get("type") != "multipolygon": continue
        k = (t.get("natural") == "water" and "woda") or t.get("place") or t.get("landuse") or t.get("leisure") or (("building" in t) and "budynek_rel")
        if not k: continue
        for m in rel.iter("member"):
            if m.get("type") == "way" and m.get("ref") in ways and m.get("role") in ("outer", "inner"):
                p = [nodes[r] for r in ways[m.get("ref")][0] if r in nodes]
                if len(p) >= 2: tereny.append({"osm": "r" + rel.get("id") + "/w" + m.get("ref"), "rodzaj": k, "rola": m.get("role"),
                                               "nazwa": t.get("name"), "zamkniety": p[0] == p[-1], "linia": p, "rel": rel.get("id")})
    for rel in root.iter("relation"):          # 7.12: budynki-multipoligony z listy (np. sąd przy Długiej 52 = Jana Kazimierza 5)
        if not z_rel or rel.get("id") not in BUDYNKI_REL: continue
        t = {g.get("k"): g.get("v") for g in rel.iter("tag")}
        zew = [m.get("ref") for m in rel.iter("member") if m.get("type") == "way" and m.get("role") == "outer" and m.get("ref") in ways]
        refs = _sklej([ways[r][0] for r in zew])
        p = [nodes[r] for r in refs if r in nodes]
        if len(p) >= 4:
            bud.append({"osm": "r" + rel.get("id"), "czesc": False, "nr": t.get("addr:housenumber"), "ulica": t.get("addr:street"),
                        "rodzaj": t.get("building"), "pietra": t.get("building:levels"), "pietra_dach": t.get("roof:levels"),
                        "wysokosc": t.get("height"), "min_wys": t.get("min_height"), "dach": t.get("roof:shape"), "kolor": t.get("building:colour"),
                        "kolor_dachu": t.get("roof:colour"), "material": t.get("building:material"), "nazwa": t.get("name"),
                        "zabytek": t.get("historic") or t.get("heritage"), "uzytek": t.get("amenity") or t.get("office"), "obrys": p})
    for i, t in ntag.items():
        if t.get("natural") == "tree" or t.get("highway") in ("street_lamp",) or t.get("historic") or t.get("tourism") == "artwork" \
                or t.get("amenity") in ("bench", "fountain", "waste_basket") or t.get("barrier") == "bollard":
            punkty.append({"id": i, "tagi": t, "xz": nodes[i]})
    out = {"zrodlo": "OpenStreetMap (ODbL) — © autorzy OpenStreetMap; api.openstreetmap.org, pobrane 23.11.2026",
           "jednostka": "metr; x = wschód, z = północ; (0,0) = kotwica z rynek_rzut.json", "budynki": bud, "ulice": ulice, "tereny": tereny, "punkty": punkty}
    return out


def przelicz():
    """Pierwszy wycinek bez zmian (ta sama kolejność obiektów co 23.11), obiekty drugiego wycinka dopisane na końcu list."""
    out = _konwertuj(["rynek_osm_map.xml"])
    if (DANE / "rynek_osm_wsch.xml").exists():
        oba = _konwertuj(["rynek_osm_map.xml", "rynek_osm_wsch.xml"])
        for k in ("budynki", "ulice", "tereny", "punkty"):
            klucz = "id" if k == "punkty" else "osm"
            byly = {e[klucz] for e in out[k]}
            out[k] = out[k] + [e for e in oba[k] if e[klucz] not in byly]
        out["zrodlo"] += "; wycinek wschodni (Stary Port 13–21, Most Bernardyński) pobrany 2.12.2026"
    if (DANE / "rynek_osm_pld.xml").exists():
        # 7.12: trzeci wycinek — południowa pierzeja Długiej, Pod Blankami, sąd (api.openstreetmap.org bbox 17.9975–18.0046 ×
        # 53.1199–53.12075, pobrane 7.12.2026); stare obiekty bez zmian, nowe dopisane na końcu
        trzy = _konwertuj(["rynek_osm_map.xml", "rynek_osm_wsch.xml", "rynek_osm_pld.xml"], z_rel=True)
        for k in ("budynki", "ulice", "tereny", "punkty"):
            klucz = "id" if k == "punkty" else "osm"
            byly = {e[klucz] for e in out[k]}
            out[k] = out[k] + [e for e in trzy[k] if e[klucz] not in byly]
        out["zrodlo"] += "; wycinek południowy (Długa 52–76, Pod Blankami) pobrany 7.12.2026"
    (DANE / "rynek_osm.json").write_text(json.dumps(out, ensure_ascii=False), encoding="utf-8")
    return out


if __name__ == "__main__":
    o = przelicz()
    print("budynki", len(o["budynki"]), "ulice", len(o["ulice"]), "tereny", len(o["tereny"]), "punkty", len(o["punkty"]))
