import json
import struct
from io import BytesIO
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest import TestCase
from PIL import Image

from odchudzanie_modeli import CH_BIN, CH_JSON, GLB_MAGIC
from r1_kontrola_map import inspect_sources


class KontrolaMap(TestCase):
    def test_prawdziwe_wymiary_progu_i_brak_zapisu(self):
        with TemporaryDirectory() as temp:
            root = Path(temp)
            folder = root / "Source/Claude/Library"
            folder.mkdir(parents=True)
            p = folder / "obiekt.glb"
            buf = BytesIO()
            Image.new("RGB", (2047, 32)).save(buf, format="PNG")
            raw = buf.getvalue()
            doc = json.dumps({"images": [{"bufferView": 0}],
                              "bufferViews": [{"byteLength": len(raw)}]}).encode()
            doc += b" " * (-len(doc) % 4)
            raw += b"\0" * (-len(raw) % 4)
            data = struct.pack("<III", GLB_MAGIC, 2, 28 + len(doc) + len(raw))
            for block, tag in ((doc, CH_JSON), (raw, CH_BIN)):
                data += struct.pack("<II", len(block), tag) + block
            p.write_bytes(data)
            tex = folder / "_tekstury_glb"
            tex.mkdir()
            for w in [512, 2048, 4096]:
                Image.new("RGB", (16, w)).save(tex / f"{w}.png")
            res = inspect_sources(root)
            self.assertEqual(res["longEdge"], {512: 1, 2047: 1, 2048: 1, 4096: 1})
            self.assertEqual(len(res["below2K"]), 2)
            self.assertFalse(res["ok"])
            self.assertEqual(p.read_bytes(), data)
            p.unlink()
            (tex / "512.png").unlink()
            self.assertTrue(inspect_sources(root)["ok"])
            (tex / "2048.png").write_bytes(b"invalid")
            self.assertEqual(len(inspect_sources(root)["unreadable"]), 1)
            self.assertFalse(inspect_sources(root)["ok"])

    def test_brak_danych_nie_potwierdza_2k(self):
        with TemporaryDirectory() as temp:
            self.assertFalse(inspect_sources(Path(temp))["ok"])

    def test_postacie_r1_bez_obcinania_i_bez_powiekszania(self):
        import os
        import runpy
        from unittest.mock import patch
        script = Path(__file__).with_name("fetch_rocketbox.py")
        with TemporaryDirectory() as temp, patch.dict(os.environ, GITHUB_REF_NAME="claude/miasto-opus-20261031",
                                                       GITHUB_JOB="android-apk", GITHUB_EVENT_PATH=""):
            code = runpy.run_path(str(script))
            self.assertEqual((code["KOLOR"], code["NORMALNA"]), (4096, 4096))
            src, dst = Path(temp) / "body.tga", Path(temp) / "body.png"
            for width in (512, 2048, 4096):
                Image.new("RGBA", (width, 32), (40, 30, 20, 75)).save(src)
                code["png"](src, dst, code["KOLOR"], True)
                with Image.open(dst) as im:
                    self.assertEqual(im.size, (width, 32))
                    self.assertEqual(im.getpixel((0, 0)), (40, 30, 20, 75))
            os.environ["GITHUB_REF_NAME"] = "claude/region-20261030"
            code = runpy.run_path(str(script))
            self.assertEqual((code["KOLOR"], code["NORMALNA"]), (1024, 512))
