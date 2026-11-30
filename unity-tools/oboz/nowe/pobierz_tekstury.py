"""OBÓZ — pobiera tekstury Poly Haven z palety (kolor, normalna GL, szorstkość) i liczy średnią barwę koloru.

Użycie: python3 pobierz_tekstury.py <katalog_wyjścia> [rozdzielczość=2k]
Do podglądu wystarcza 2k; gra pobiera źródła 4K osobno (zasada właściciela 23.11: źródło zawsze 4K, telefon przez import).
srednie.json: średnia liniowa barwa każdej tekstury koloru — podgląd i gra przemnażają teksturę do barwy z palety.
"""
import json
import sys
import urllib.request
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import paleta  # noqa: E402

UA = {"User-Agent": "BraxhornCity-Oboz/1.0 (github.com/wawerpatryk89-sketch/braxhorn-city)"}


def otworz(url, t=120):
    return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=t)


def main():
    out = Path(sys.argv[1]); res = sys.argv[2] if len(sys.argv) > 2 else "2k"
    out.mkdir(parents=True, exist_ok=True)
    sr_plik = out / "srednie.json"
    sr = json.loads(sr_plik.read_text()) if sr_plik.exists() else {}
    for slug in paleta.tekstury():
        pliki = json.loads(otworz("https://api.polyhaven.com/files/" + slug, 60).read())
        for kind, klucze in (("diff", ("Diffuse", "diffuse", "col_1", "coll1")), ("nor", ("nor_gl",)), ("rough", ("Rough", "rough"))):
            cel = out / f"{slug}_{kind}.jpg"
            if cel.exists():
                continue
            src = next((pliki[k] for k in klucze if k in pliki), None)
            if not src:
                print("BRAK", slug, kind); continue
            wariant = src.get(res) or src.get("2k") or src.get("1k")
            plik = wariant.get("jpg") or wariant.get("png")
            dane = otworz(plik["url"]).read()
            if plik["url"].endswith(".png"):
                Image.open(__import__("io").BytesIO(dane)).convert("RGB").save(cel, quality=92)
            else:
                cel.write_bytes(dane)
        if slug not in sr and (out / f"{slug}_diff.jpg").exists():
            a = np.asarray(Image.open(out / f"{slug}_diff.jpg").convert("RGB").resize((256, 256)), np.float32) / 255
            sr[slug] = (a ** 2.2).reshape(-1, 3).mean(0).round(5).tolist()
        print("OK", slug)
    sr_plik.write_text(json.dumps(sr))


if __name__ == "__main__":
    main()
