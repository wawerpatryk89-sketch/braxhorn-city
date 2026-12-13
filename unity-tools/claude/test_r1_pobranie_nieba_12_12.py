"""Próby panoramy R1 na sztucznych danych. Bez sieci i Unity."""
import hashlib
import io
import json
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest import TestCase
from unittest.mock import patch

from PIL import Image
import r1_panorama_hdr as sky


def item(url, b):
    return {"url": url, "size": len(b), "md5": hashlib.md5(b).hexdigest()}


class Niebo(TestCase):
    @classmethod
    def setUpClass(cls):
        # 32 serie po 127 próbek oraz 32 ostatnie próbki na kanał.
        kanal = b"\xff\x80" * 32 + b"\xa0\x80"
        cls.hdr = (b"#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y 2048 +X 4096\n" +
                   (b"\x02\x02\x10\x00" + kanal * 4) * 2048)
        eq = Image.new("RGB", (4096, 2048), (65, 120, 215))
        eq.paste((105, 92, 80), (0, round(78 / 180 * 2048), 4096, 2048))
        zdjecie = io.BytesIO()
        eq.save(zdjecie, format="JPEG", quality=95)
        cls.jpg = zdjecie.getvalue()

    def setUp(self):
        tmp = TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.h, self.p, self.j = (self.root / f.name for f in (sky.HDR, sky.PNG, sky.JSON))
        self.dane = {
            sky.API + sky.NIEBO: json.dumps({"hdri": {"4k": {"hdr": item("hdr", self.hdr)}}}),
            sky.API + sky.SLUG: json.dumps({"tonemapped": item("jpg", self.jpg)}),
            "hdr": self.hdr, "jpg": self.jpg}
        for m in (patch.object(sky, "get", side_effect=self.dane.__getitem__), patch("builtins.print")):
            m.start()
            self.addCleanup(m.stop)

    def test_pelne_pasmo_i_kopia_bez_sieci(self):
        self.assertEqual(0, sky.main(self.root))
        self.assertEqual(self.h.read_bytes(), self.hdr)
        dane = json.loads(self.j.read_text())
        self.assertEqual([dane[k] for k in ("azymut_od", "azymut_szer", "elewacja_dol", "elewacja_gora", "obrot")],
                         [250., 222., -.5, 24.5, 91.])
        self.assertAlmostEqual(dane["linia_max_st"], 12, delta=.4)
        with Image.open(self.p) as p:
            self.assertEqual((p.mode, p.size), ("RGBA", (4096, 512)))
            self.assertEqual(p.getpixel((2048, 360))[3], 255)
            for punkt in ((0, 360), (4095, 360), (2048, 2)):
                self.assertEqual(p.getpixel(punkt)[3], 0)
        del self.dane["jpg"], self.dane["hdr"]
        with patch.object(sky, "build") as ponownie:
            sky.get.reset_mock()
            sky.main(self.root)
            self.assertEqual(sky.get.call_count, 2)
            ponownie.assert_not_called()
        with patch.object(sky, "get", side_effect=OSError("offline")):
            sky.main(self.root)
            self.assertTrue(all(x.is_file() for x in (self.h, self.p, self.j)))
            self.p.write_bytes(self.p.read_bytes()[:-30])
            sky.main(self.root)
            self.assertTrue(self.h.is_file())
            self.assertFalse(self.p.exists())

    def test_odrzuca_urwany_hdr_zly_format_i_wymiary(self):
        for b in (self.hdr[:-1], self.hdr.replace(b"4096", b"2048", 1),
                  self.hdr.replace(b"RADIANCE", b"XXXXXXXX", 1), self.hdr.replace(b"_rgbe", b"_xyze", 1)):
            with self.assertRaises(ValueError):
                sky.sprawdz_hdr(b)

    def test_bledny_transfer_pozostawia_jpg(self):
        tlo = self.root / "kloofendal_8k.jpg"
        tlo.write_bytes(self.jpg)
        for zly in (self.hdr[:-1], self.hdr[:-1] + b"x"):
            self.h.write_bytes(zly)
            self.dane["hdr"] = zly
            self.assertEqual(0, sky.main(self.root))
            self.assertEqual([tlo], list(self.root.iterdir()))
            self.assertEqual(self.jpg, tlo.read_bytes())

    def test_zepsute_zdjecie_nie_niszczy_hdr(self):
        self.dane["jpg"] = self.jpg[:-3]
        sky.main(self.root)
        self.assertEqual({self.h, self.j}, set(self.root.iterdir()))
        self.assertEqual(json.loads(self.j.read_text())["hdr_sha256"], hashlib.sha256(self.hdr).hexdigest())
        self.dane.clear()
        self.assertEqual(0, sky.main(self.root))
        self.assertFalse(self.p.exists())
        self.assertEqual(self.hdr, self.h.read_bytes())
