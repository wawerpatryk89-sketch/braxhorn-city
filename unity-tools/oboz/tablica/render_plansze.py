#!/usr/bin/env python3
"""Exact 16:9 board artwork: generated discipline photo + ten empty data rows.

Only the decorative artwork is baked. Nicknames, dates, places and results are
drawn by BraxObozTablica from the persisted League record, never in the image.
"""
import argparse
import base64
import json
from pathlib import Path
from xml.sax.saxutils import escape

import cairosvg

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
OUT = ROOT / "unity-city/Assets/Resources/Oboz/TablicaPlansze"
WIDTH, HEIGHT, ROWS = 3840, 2160, 10
TABLE_X, TABLE_Y, HEADER_H, ROW_H = 1120, 380, 150, 132
COLS = (1120, 1300, 2230, 2950, 3696)
PROFILES = [
    ("Sprint", "SPRINT", "100 METRÓW", "Czas na mecie", "Krótszy czas jest lepszy"),
    ("Petla", "OKRĄŻENIE", "WYŚCIG NA CZTERY TORY", "Czas pełnego okrążenia", "Krótszy czas jest lepszy"),
    ("Bieznia", "BIEŻNIA", "UTRZYMANIE TEMPA", "Czas w poprawnym tempie", "Dłuższy czas jest lepszy"),
    ("Rower", "ROWER", "OPÓR I OBROTY", "Opór × pełne obroty", "Wyższy wynik jest lepszy"),
    ("Drazek", "PODCIĄGANIE", "DRĄŻEK", "Pełne powtórzenia i czas", "Przy remisie liczy się czas"),
    ("Lina", "LINA", "TRZY WEJŚCIA", "Czas trzech wejść", "Krótszy czas jest lepszy"),
    ("Skakanka", "SKAKANKA", "RYTM I KOORDYNACJA", "Najdłuższa poprawna seria", "Więcej skoków jest lepsze"),
    ("Tarcze", "TARCZE", "CZTERY CIOSY", "Skuteczność 12 poleceń", "Wyższy procent jest lepszy"),
    ("Uniki", "UNIKI", "GRUSZKI TRENINGOWE", "Skuteczność uników", "Wyższy procent jest lepszy"),
    ("Worki", "WORKI", "CIOSY I KOMBINACJE", "Wykonanie celu dnia", "Pełny cel daje 100%"),
    ("Technika", "TECHNIKA", "TRENING W RINGU", "Trafienia i poprawne obrony", "Pełny cel daje 100%"),
    ("Wyciskanie", "WYCISKANIE", "ŁAWKA", "Ciężar × powtórzenia", "Wyższy wynik jest lepszy"),
    ("Hantle", "HANTLE", "TRENING SIŁOWY", "Ciężar × powtórzenia", "Wyższy wynik jest lepszy"),
    ("Kettle", "KETTLEBELL", "TRENING SIŁOWY", "Ciężar × powtórzenia", "Wyższy wynik jest lepszy"),
    ("Sanie", "SANIE", "PCHANIE OBCIĄŻENIA", "Obciążenie × pełne cykle", "Wyższy wynik jest lepszy"),
    ("Opona", "OPONA", "PRZETACZANIE", "Skuteczność pełnej serii", "Wyższy procent jest lepszy"),
    ("Bale", "BALE", "PRZENOSZENIE", "Skuteczność pełnej serii", "Wyższy procent jest lepszy"),
    ("LinaPara", "PRZECIĄGANIE", "LINY W PARACH", "Wynik rywalizacji w parze", "Wyższy procent jest lepszy"),
    ("Porecze", "PORĘCZE", "PEŁNE POWTÓRZENIA", "Skuteczność pełnej serii", "Wyższy procent jest lepszy"),
    ("Fale", "LINY FALOWE", "RYTM I SIŁA", "Skuteczność pełnej serii", "Wyższy procent jest lepszy"),
    ("Skrzynie", "SKRZYNIE", "SKOKI", "Skuteczność pełnej serii", "Wyższy procent jest lepszy"),
    ("Plotki", "DRABINKA", "I PŁOTKI", "Skuteczność pełnej serii", "Wyższy procent jest lepszy"),
    ("Stopien", "STOPNIE", "NAPRZEMIENNE WEJŚCIA", "Skuteczność pełnej serii", "Wyższy procent jest lepszy"),
    ("Brzuszki", "BRZUSZKI", "PEŁNE POWTÓRZENIA", "Skuteczność pełnej serii", "Wyższy procent jest lepszy"),
    ("Rozgrzewka", "ROZGRZEWKA", "PRZYGOTOWANIE DO TRENINGU", "Skuteczność pełnej serii", "Wyższy procent jest lepszy"),
    ("Sparing", "SPARINGI", "KLASYFIKACJA UCZESTNIKÓW", "Wygrana 3 · remis 1 · porażka 0", "Punkty dnia i całego tygodnia"),
    ("Plan", "PLAN OBOZU", "WYKONANIE ZADAŃ", "Procent zadań wykonanych", "Wyższy procent jest lepszy"),
    ("Walki", "TURNIEJ", "KOŃCOWA KLASYFIKACJA", "Wygrana 3 · remis 1 · porażka 0", "Dalej bilans rund i wygrane"),
    ("SparingPary", "SPARINGI", "PARY I REZULTATY", "Pełna historia rozegranych par", "Dzień · runda · wynik · zwycięzca"),
    ("TurniejPary", "TURNIEJ", "PARY I REZULTATY", "Historia wszystkich walk", "Dzień · runda · wynik · zwycięzca"),
]


def text(x, y, value, size=48, fill="#f2f1e9", weight=400, anchor="start"):
    return f'<text x="{x}" y="{y}" font-size="{size}" font-weight="{weight}" fill="{fill}" text-anchor="{anchor}">{escape(value)}</text>'


def render(profile):
    key, title, subtitle, measure, rule = profile
    pairs = key.endswith("Pary")
    photo_key = "Rozgrzewka" if key == "Plan" else "Sparing" if key == "SparingPary" else "Walki" if key == "TurniejPary" else key
    photo = HERE / "ilustracje" / f"{photo_key}.png"
    if not photo.is_file():
        raise FileNotFoundError(f"Missing actual category illustration: {photo}")
    encoded = base64.b64encode(photo.read_bytes()).decode()
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="{WIDTH}" height="{HEIGHT}" viewBox="0 0 {WIDTH} {HEIGHT}">',
         '<defs><linearGradient id="bg" x2="0" y2="1"><stop stop-color="#1a2028"/><stop offset="1" stop-color="#090d12"/></linearGradient><clipPath id="photo"><rect x="144" y="602" width="816" height="816" rx="24"/></clipPath></defs>',
         '<g font-family="DejaVu Sans, sans-serif">',
         '<rect width="3840" height="2160" fill="url(#bg)"/>',
         '<rect x="48" y="48" width="3744" height="2064" rx="32" fill="none" stroke="#b29a6d" stroke-width="3"/>',
         '<rect x="96" y="108" width="9" height="142" fill="#d5b875"/>',
         text(144, 202, "BRAXHORN", 112, weight=700), text(960, 202, "CAMP", 112, "#d5b875", 700),
         text(3696, 166, "TABLICA OSIĄGNIĘĆ", 36, "#a5aeb7", 600, "end"),
         text(3696, 224, "10 UCZESTNIKÓW  /  7 DNI OBOZU", 32, "#d5b875", 500, "end"),
         '<path d="M144 296 H3696" stroke="#39404a" stroke-width="2"/>',
         text(144, 448, title, 70, weight=700), text(144, 514, subtitle, 30, "#d5b875", 500),
         f'<image x="144" y="602" width="816" height="816" preserveAspectRatio="xMidYMid slice" clip-path="url(#photo)" xlink:href="data:image/png;base64,{encoded}"/>',
         '<rect x="144" y="602" width="816" height="816" rx="24" fill="none" stroke="#6c5a3d" stroke-width="3"/>',
         text(144, 1532, "JAK CZYTAĆ WYNIK", 32, "#d5b875", 700),
         text(144, 1600, measure, 32), text(144, 1658, rule, 32, "#a5aeb7"),
         text(144, 1790, "Wyniki dopisywane po ukończeniu.", 30, "#9ba6b2"),
         text(144, 1840, "Brak próby pozostawia puste pole.", 30, "#9ba6b2"),
         '<rect x="1120" y="380" width="2576" height="1470" rx="18" fill="#111821" stroke="#45505d" stroke-width="2"/>',
         '<path d="M1120 530 H3696" stroke="#b29a6d" stroke-width="3"/>']
    if pairs:
        columns=(1120,1390,2080,2770,3120,3696)
        headings=((1255,"DZ. / R."),(1735,"ZAWODNIK A"),(2425,"ZAWODNIK B"),(2945,"WYNIK"),(3408,"ZWYCIĘZCA"))
    else:
        columns=COLS
        headings=((1210,"M."),(1765,"KSYWKA / UCZESTNIK"),(2590,"WYNIK DNIA"),(3323,"WYNIK TYGODNIA"))
    for x,label in headings:
        s.append(text(x,470,label,35,"#d5b875",700,"middle"))
    for i in range(ROWS):
        y=530+i*ROW_H
        if i%2==0:s.append(f'<rect x="1122" y="{y+2}" width="2572" height="{ROW_H-3}" fill="#18222e"/>')
        s.append(f'<path d="M1120 {y+ROW_H} H3696" stroke="#354150" stroke-width="2"/>')
    for x in columns[1:-1]:s.append(f'<path d="M{x} 380 V1850" stroke="#354150" stroke-width="2"/>')
    s += [text(144,2010,"WYBIERZ KATEGORIĘ I DZIEŃ PRZY TABLICY",32,"#c8d0d6",500),
          text(3696,2010,"BRAXHORN CAMP  ·  WYNIKI UCZESTNIKÓW",30,"#8c99a6",400,"end"),"</g></svg>"]
    OUT.mkdir(parents=True,exist_ok=True)
    output=OUT/f"{key}.png"
    cairosvg.svg2png(bytestring="".join(s).encode(),write_to=str(output))
    return output


def main():
    parser=argparse.ArgumentParser();parser.add_argument("--only",nargs="*");args=parser.parse_args()
    results=[]
    for p in PROFILES:
        if args.only and p[0] not in args.only:continue
        results.append(str(render(p).relative_to(ROOT)))
    (HERE/"layout.json").write_text(json.dumps({"width":WIDTH,"height":HEIGHT,"rows":ROWS,
        "table":{"x":TABLE_X,"y":TABLE_Y,"header":HEADER_H,"rowHeight":ROW_H,"columns":COLS},
        "profiles":[{"id":p[0],"title":p[1],"subtitle":p[2]} for p in PROFILES]},ensure_ascii=False,indent=2)+"\n")
    print(json.dumps({"rendered":results,"size":[WIDTH,HEIGHT],"rows":ROWS},ensure_ascii=False))


if __name__=="__main__":main()
