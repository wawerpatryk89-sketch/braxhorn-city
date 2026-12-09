"""MIASTO R1 — skany bez przepalania (9.12.2026, 04:18–04:31 właściciel: „Tutaj nadal tekstur nie ma”, „U ciebie wszystko jest
sztuczne jak zabawka”, „Odstajesz jakością… brak tekstur”, porównanie z bankiem Miasta Mistrzów).

Przyczyna: 444 materiały miały _Color > 1 (ciemny skan rozjaśniany do jasnej barwy, np. biała banda 1,44, krawężnik 2,78).
Jasna połowa skanu wychodziła ponad 1 i ścinała się do gładkiej plamy — faktura znikała. Teraz żaden kanał mnożnika nie
przekracza 1; jasne powierzchnie stoją na jasnych skanach.
"""
import gzip
import json
import struct
import sys
import unittest
from pathlib import Path

T = Path(__file__).resolve().parent
sys.path.insert(0, str(T / "osiedle_bdg"))


def naglowek(p):
    d = gzip.decompress(p.read_bytes()); hl = struct.unpack_from("<i", d, 4)[0]
    return json.loads(d[8:8 + hl])


class BezPrzepalania(unittest.TestCase):
    def test_paleta(self):
        import paleta
        self.assertEqual(paleta.TINT_MAKS, 1.0)
        za_jasne = [k for k, v in paleta.P.items() if v.get("tex") and max(v.get("tint", [0])) > 1.0]
        self.assertEqual(za_jasne, [])
        # tam, gdzie skan jest ciemniejszy od barwy docelowej, zostaje jego własna barwa (nie płaska farba)
        self.assertEqual(paleta.tint({"tex": "painted_plaster_wall", "kol": [255, 255, 255]}), [1.0, 1.0, 1.0])

    def test_pliki_gry(self):
        for p in (T / "osiedle_bdg/gen/osiedle.bin", T / "rynek_bdg/gen/rynek.bin"):
            h = naglowek(p)
            self.assertEqual([k for k, v in h["materialy"].items() if v.get("tex") and max(v.get("tint", [0])) > 1.0], [], p.name)

    def test_stadion_jasne_skany(self):
        import paleta
        P = paleta.P
        self.assertEqual(P["st_banda_biala"]["tex"], "white_planks_clean")       # banda z desek, jak na zdjęciach toru
        self.assertEqual(P["st_banda_granat"]["tex"], "blue_painted_planks")
        self.assertEqual(P["st_kraweznik"]["tex"], "concrete_wall_001")
        self.assertEqual(P["st_banda_dmuch_b"]["tex"], "leather_white")          # poduszki z PCV
        self.assertEqual(P["st_linia_startu"]["tex"], "white_rough_plaster")     # wapno na żużlu
        fr = (T / "fetch_region.py").read_text(encoding="utf-8")
        for skan in ("white_planks_clean", "blue_painted_planks", "concrete_wall_001", "leather_white", "white_rough_plaster"):
            self.assertIn('"%s"' % skan, fr)                                     # build pobiera każdy skan
        for skan in ("blue_painted_planks", "concrete_wall_001", "leather_white", "white_planks_clean"):
            self.assertIn(skan, paleta.SREDNIE)


if __name__ == "__main__":
    unittest.main()
