#!/usr/bin/env python3
"""OBÓZ — MIMIKA TWARZY dla Braxa, Nyxy i trenera (właściciel 2.12.2026, 03:17–03:20: „ma zrobić mimikę twarzy całej
trójce … i uzębieniem”; „jak nie ma, to zrób”).

Bez własnej kopii wspólnego potoku (ZASADY 6.0: atlas mimiki, usta, powieki i zęby robi WYŁĄCZNIE
`unity-tools/claude/osiedle_twarz.py` z `main`). Ten skrypt:
  • wczytuje osiedle_twarz.py z main bez zmian (moduł Blendera `bpy` podstawiony atrapą — używane są tylko jego
    funkcje liczące na tablicach: front_image, expression, skaluj_twarz, png),
  • robi to samo co osiedle_twarz.add_face (te same wzory, ta sama kolejność), ale na siatce podanej jako tablice —
    postacie Areny nie są w FBX, tylko w eksporcie Areny (model.bytes), a Blender nie jest tu potrzebny,
  • zapisuje: Mimika.png (atlas 8 faz powiek i ust, jak w potoku) i twarz.bin (na każdy wierzchołek: UV2 do atlasu,
    przesunięcie żuchwy BraxJaw i zaokrąglenia warg BraxRound w przestrzeni siatki źródłowej).

Punkty oczu i ust (FACES) dla brax i nyxa — z pokoju prób (18.11, odczytane z rzutu twarzy). Trener — PUNKTY_TRENERA
niżej, odczytane z rzutu jego twarzy 2.12.2026.

    python3 twarz_postaci.py arena <SourceData/BRAX> brax <wyjście> <osiedle_twarz.py z main>
"""
from __future__ import annotations

import importlib.util
import json
import struct
import sys
import types
from pathlib import Path

import numpy as np

# Z pokoju prób (gałąź claude/pokoj-prob-postaci, osiedle_twarz.py, 18.11) — skala 256, jak reszta tabeli FACES.
FACES_DODATKOWE = {
    "brax": ([(89, 123, 11, 6, 0), (178, 123, 11, 6, 0)], (133, 210, 33, 0, 8, 0)),
    "nyxa": ([(97, 123, 11, 5, 0), (172, 123, 11, 5, 0)], (132, 184, 27, 0, 7, 0)),
}
PRZESUNIECIE_RZUTU = {"brax": 0.14, "nyxa": 0.30}
MAGIA = b"BXT1"


def wspolny_modul(sciezka: Path):
    """osiedle_twarz.py z main, bez zmian; `bpy` podstawiony atrapą (żadna użyta tu funkcja go nie woła)."""
    if "bpy" not in sys.modules:
        sys.modules["bpy"] = types.ModuleType("bpy")
    spec = importlib.util.spec_from_file_location("osiedle_twarz_main", sciezka)
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    for nazwa in ("front_image", "expression", "skaluj_twarz", "png", "SIZE", "S", "LEVELS", "FACES"):
        if not hasattr(m, nazwa):
            raise SystemExit("osiedle_twarz.py z main nie ma " + nazwa + " — potok się zmienił, sprawdź")
    return m


def osie(kosci: dict) -> np.ndarray:
    """Jak osiedle_ruch: góra = Neck − Hips, bok = LeftArm − RightArm (lewa strona postaci), przód = bok × góra."""
    up = kosci["Neck"] - kosci["Hips"]; up = up / np.linalg.norm(up)
    side = kosci["LeftArm"] - kosci["RightArm"]; side = side - up * (up @ side); side /= np.linalg.norm(side)
    return np.column_stack((side, up, np.cross(side, up)))


def policz(m, aktor: str, P: np.ndarray, tris: np.ndarray, uv: np.ndarray, kolor: np.ndarray, kosci: dict,
           pins=None, przesuniecie=None):
    """To samo co osiedle_twarz.add_face, na tablicach. P — pozycje w świecie (poza spoczynkowa), uv — na wierzchołek,
    kolor — obraz RGB 0..1 z wierszem 0 NA DOLE (jak piksele Blendera), tris — trójkąty (indeksy wierzchołków).
    Zwraca: atlas RGBA, UV2 na róg trójkąta (T,3,2), BraxJaw i BraxRound na wierzchołek (przesunięcia w świecie)."""
    SIZE, S = m.SIZE, m.S
    axes = osie(kosci)
    body = P @ axes
    span = np.ptp(body[:, 1]) * 0.175
    head = kosci["Head"] @ axes
    sh = PRZESUNIECIE_RZUTU.get(aktor, 0.0) if przesuniecie is None else przesuniecie
    cx, cy = head[0], body[:, 1].max() - span * (0.48 + sh)
    eyes, mouth = m.skaluj_twarz(*(pins or m.FACES.get(aktor) or FACES_DODATKOWE[aktor]))
    midpoint = ((sum(e[1] for e in eyes) / len(eyes) if eyes else mouth[1] - 58 * S) + mouth[1]) / 2
    shift = SIZE / 2 - midpoint
    points = np.column_stack(((body[:, 0] - cx) / span + 0.5, 0.5 - (body[:, 1] - cy) / span, body[:, 2] / span))
    points[:, :2] *= SIZE
    front, depth = m.front_image(points, tris, uv[tris], kolor)
    ix, iy = np.clip(points[:, :2].astype(int), 0, SIZE - 1).T
    visible = (points[:, 2] > depth[iy, ix] - 0.13) & (points[:, 2] > (head[2] / span - 0.02))
    coordinates = np.column_stack((points[:, 0] / SIZE, 1 - (points[:, 1] + shift) / SIZE))
    uv2 = np.full((len(tris), 3, 2), -2, np.float32)
    caly = visible[tris].all(axis=1)
    uv2[caly] = coordinates[tris[caly]]
    levels = [m.expression(front, eyes, mouth, t / (m.LEVELS - 1), not mouth[-1]) for t in range(m.LEVELS)]
    atlas = np.zeros((SIZE * 2, SIZE * 4, 4), np.uint8)
    for i, rgba in enumerate(levels):
        yy = np.arange(SIZE) - shift
        shifted = m.sample(rgba.astype(float), *np.meshgrid(np.arange(SIZE), yy))
        atlas[(i // 4) * SIZE:(i // 4 + 1) * SIZE, (i % 4) * SIZE:(i % 4 + 1) * SIZE] = np.uint8(shifted)
    mx, my, width, corner, opening, _ = mouth
    dx = abs(points[:, 0] - mx) / width
    line = my + corner * np.minimum(dx ** 2, 1)
    along = np.clip((points[:, 1] - line) / (10 * S), 0, 1) * np.clip((line + 58 * S - points[:, 1]) / (27 * S), 0, 1)
    across = np.clip((1.8 - dx) / 0.9, 0, 1)
    face_depth = np.clip((body[:, 2] - head[2]) / (span * 0.14), 0, 1)
    weight = along * across * face_depth
    movement = (-axes[:, 1] * 0.82 - axes[:, 2] * 0.27) * span * opening / SIZE
    jaw = weight[:, None] * movement[None, :]
    lip_band = np.clip(1 - abs(points[:, 1] - line) / (opening + 6 * S), 0, 1)
    lip_band *= np.clip(1 - (dx / 1.35) ** 2, 0, 1) * face_depth
    inward = -(points[:, 0] - mx) * span / SIZE * 0.22
    rnd = (inward[:, None] * axes[:, 0] + span * 0.009 * axes[:, 2]) * lip_band[:, None]
    if weight.max() < 0.5 or not np.any(atlas[:, :, 3]):
        raise ValueError(aktor + " missing jaw or face coverage")
    raport = dict(aktor=aktor, span=float(span), przesuniecie=sh, oczy=[list(map(float, e)) for e in eyes],
                  usta=list(map(float, mouth)), shift=float(shift), widocznych_trojkatow=int(caly.sum()),
                  trojkatow=int(len(tris)), szczeka_max=float(weight.max()), wierzcholkow_szczeki=int((weight > .05).sum()))
    return atlas, uv2, jaw, rnd, front, raport


def zapisz_bin(sciezka: Path, uv2_wierzcholek: np.ndarray, jaw: np.ndarray, rnd: np.ndarray):
    """twarz.bin: 'BXT1', liczba wierzchołków (int32), potem na wierzchołek 8 × float32: UV2 (2), BraxJaw (3), BraxRound (3)."""
    n = len(uv2_wierzcholek)
    dane = np.concatenate([uv2_wierzcholek, jaw, rnd], axis=1).astype("<f4")
    sciezka.write_bytes(MAGIA + struct.pack("<i", n) + dane.tobytes())


def arena(kat: Path, aktor: str, wyjscie: Path, wspolny: Path, pins=None, atlas_nazwa: str = "Mimika.png", podglad: bool = True):
    """Postać z eksportu Areny (model.bytes): siatki bez indeksów, więc UV2 na róg = UV2 na wierzchołek."""
    sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tarcze"))
    import arena_rig
    from PIL import Image
    m = wspolny_modul(wspolny)
    if pins is None:
        pk = json.loads((Path(__file__).with_name("punkty.json")).read_text("utf-8")).get(aktor)
        if pk:
            pins = ([tuple(e) for e in pk["oczy"]], tuple(pk["usta"])); PRZESUNIECIE_RZUTU[aktor] = pk["przesuniecie"]
    p = arena_rig.Postac(str(kat))
    sw = p.swiat(p.lokal())
    kosci = {n: p.pozycja(sw, n) for n in ("Hips", "Neck", "LeftArm", "RightArm", "Head")}
    siatki = [me for me in p.model["meshes"] if me["bones"]]
    if len(siatki) != 1:
        raise SystemExit(aktor + ": oczekiwano jednej siatki ze skórą, jest " + str(len(siatki)))
    me = siatki[0]; A = me["attributes"]
    if me.get("index"):
        raise SystemExit(aktor + ": siatka z indeksami — ten tor zakłada wierzchołek = róg trójkąta")
    P0 = np.array(A["position"]["array"], np.float64).reshape(-1, 3)
    uv = np.array(A["uv"]["array"], np.float64).reshape(-1, 2)
    bind = arena_rig.m4(me["bindMatrix"])
    kosciM = np.stack([sw[b] @ arena_rig.m4(inv) for b, inv in zip(me["bones"], me["inverses"])])
    idx = np.concatenate([np.array(A["skinIndex"]["array"]).reshape(-1, 4), np.array(A["skinIndex2"]["array"]).reshape(-1, 4)], 1).astype(int)
    wag = np.concatenate([np.array(A["skinWeight"]["array"]).reshape(-1, 4), np.array(A["skinWeight2"]["array"]).reshape(-1, 4)], 1)
    wag = wag / np.maximum(wag.sum(1, keepdims=True), 1e-9)
    Ph = np.c_[P0, np.ones(len(P0))] @ bind.T
    Sk = np.einsum("vk,vkij->vij", wag, kosciM[idx])
    P = np.einsum("vij,vj->vi", Sk, Ph)[:, :3]
    tris = np.arange(len(P)).reshape(-1, 3)
    obraz = np.asarray(Image.open(kat / "color.png").convert("RGB"), np.float32) / 255.0
    kolor = np.ascontiguousarray(obraz[::-1])          # wiersz 0 na dole, jak piksele Blendera
    atlas, uv2, jaw, rnd, front, raport = policz(m, aktor, P, tris, uv, kolor, kosci, pins)
    # przesunięcia ze świata (poza spoczynkowa) do przestrzeni siatki źródłowej: w pozie spoczynkowej skóra = bind·Sk
    M3 = np.einsum("vij,jk->vik", Sk[:, :3, :3], bind[:3, :3])
    jawL = np.linalg.solve(M3, jaw[:, :, None])[:, :, 0]
    rndL = np.linalg.solve(M3, rnd[:, :, None])[:, :, 0]
    wyjscie.mkdir(parents=True, exist_ok=True)
    m.png(wyjscie / atlas_nazwa, atlas.copy())
    zapisz_bin(wyjscie / "twarz.bin", uv2.reshape(-1, 2), jawL, rndL)
    if podglad:
        np.save(wyjscie / "front.npy", front)
    raport["wierzcholkow"] = int(len(P))
    (wyjscie / "twarz.json").write_text(json.dumps(raport, ensure_ascii=False, indent=1))
    print("BRAXHORN_OBOZ_TWARZ " + json.dumps(raport, ensure_ascii=False))
    return raport


if __name__ == "__main__":
    if len(sys.argv) >= 6 and sys.argv[1] == "arena":
        # w buildzie (szósty argument „unity”): atlas jako mimika_color.png — import obozu (BraxObozImport) daje sRGB
        # tylko plikom z „color” w nazwie; bez podglądu front.npy w katalogu Assets
        unity = len(sys.argv) > 6 and sys.argv[6] == "unity"
        arena(Path(sys.argv[2]), sys.argv[3], Path(sys.argv[4]), Path(sys.argv[5]),
              atlas_nazwa="mimika_color.png" if unity else "Mimika.png", podglad=not unity)
    else:
        print(__doc__); sys.exit(2)
