"""Real encrypted source and shader, isolated CMS round-trip. No Unity or private key."""
import hashlib
import io
import json
import math
from pathlib import Path
import re
import struct
import subprocess
import sys
import tarfile
import tempfile
import unittest
from unittest.mock import patch

TOOLS = Path(__file__).resolve().parents[1]
ROOT = TOOLS.parents[1]
EDITOR = ROOT / "unity-city/Assets/Editor/Oboz"
RUNTIME = ROOT / "unity-city/Assets/Oboz"
sys.path.insert(0, str(TOOLS))
import campfire_assets as fire


class BeachFire(unittest.TestCase):
    def test_same_owner_pack_shader_and_flicker_as_beach(self):
        index, cipher = fire.verified_pack()
        self.assertEqual(cipher.stat().st_size, 1034816)
        self.assertEqual(index["files"][fire.SHEET],
                         "1d5d18306e1b854645663b84a7f61cd348245dde7763f182548c22d4baef32be")
        self.assertIn(index["recipientCertificateSha256"], (TOOLS/"dining_assets.py").read_text())
        self.assertEqual(index["recipientCertificateSha256"],
                         json.loads((TOOLS/"motion-candidates.json").read_text())["certificateSha256"])
        self.assertIn('campfire_assets.restore(cert, key, assets.PRIVATE / "Ognisko")',
                      (TOOLS/"motion_candidates.py").read_text())
        self.assertFalse(any(p.suffix in {".gif", ".png"} for p in fire.PACK.iterdir()))
        # Compare the actual Git object IDs at 8cbdff56. Permit CRLF on Windows.
        for path, blob in (("ChampionsOgnisko.shader","7daa6457ae2fe69b33c26602cb743cb72bf45195"),
                           ("BraxChampionsOgniskoMigotanie.cs","a86f2c12dd9d85bf3c9667c679c26f8d604db742")):
            raw = (RUNTIME/path).read_bytes().replace(b"\r\n", b"\n")
            self.assertEqual(hashlib.sha1(b"blob %d\0" % len(raw)+raw).hexdigest(), blob)

    def test_uv_dimensions_loop_and_visible_rotation_bounds(self):
        source = (EDITOR/"BraxObozEnvironment.cs").read_text()
        s = source[source.index("static void CampfireFromOriginalRocks()"):source.index("static void AssemblyGroundWithSchedule()")]
        for line in ('SetTexture("_Klatki",frames)', 'SetFloat("_Klatek",12f)', 'SetFloat("_Fps",10f)',
                     'SetFloat("_Kolumny",4f)', 'SetFloat("_Wiersze",3f)', 'SetFloat("_Moc",1.15f)',
                     'SetFloat("_Krycie",.92f)', "width=1.52f*K,height=1.96f*K",
                     "new Vector3(width,height,width)", "shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off",
                     "CampfireFloor(camp,Vector3.zero,out var hit)", "flame.position=hit.point+Vector3.up*(.04f*K)"):
            self.assertIn(line, s)
        self.assertNotIn("ParticleSystem", s)
        self.assertIn("BraxObozEnvironment.ValidateCampfire", (EDITOR/"BraxObozValidation.cs").read_text())
        self.assertIn("blaskOgniska.moc=mocOgniska*(1f-dzien)", (RUNTIME/"BraxObozPoraDnia.cs").read_text())
        values = {k:float(v) for k,v in re.findall(r'SetFloat\("_(\w+)",([.\d]+)f\)', s)}
        cols, rows = int(values["Kolumny"]), int(values["Wiersze"])
        frames, fps = int(values["Klatek"]), int(values["Fps"])
        self.assertEqual((960//cols,960//rows),(240,320))
        self.assertAlmostEqual(frames/fps, 1.2)
        shader = (RUNTIME/"ChampionsOgnisko.shader").read_text()
        self.assertIn("k1 = fmod(k0 + 1, _Klatek)", shader)
        self.assertIn("float4 c = lerp(tex2D(_Klatki", shader)
        # A half-frame sample must blend neighbours at every point, including
        # the wrap from bottom right to top left, without skipping a cell.
        pairs = []
        for i in range(frames):
            base = math.floor((i+.5)/fps*fps) % frames
            pairs.append((divmod(base,cols),divmod((base+1)%frames,cols)))
        self.assertEqual(len({a for a,b in pairs}),cols*rows)
        self.assertEqual(pairs[-1],((rows-1,cols-1),(0,0)))
        for angle in range(360):
            for u in (0, 1):
                half = 1.52*1.294/2
                x = (u-.5)*2*half
                self.assertLessEqual(abs(math.sin(math.radians(angle))*x), half)
                self.assertLessEqual(abs(math.cos(math.radians(angle))*x), half)
        importer = (EDITOR/"BraxObozOgniskoImport.cs").read_text()
        for token in ("GetPostprocessOrder() => 200", "t.alphaIsTransparency = false",
                      "TextureImporterNPOTScale.None", "ASTC_5x5", "t.streamingMipmaps = false",
                      "t.mipmapEnabled = true", "TextureWrapMode.Clamp", "FilterMode.Trilinear"):
            self.assertIn(token, importer)

    def test_isolated_real_cms_only_stages_sheet_and_preserves_meta(self):
        # Disposable test recipient. Never asks for the game's production secret.
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            key, cert = root/"demo.pem", root/"demo.crt"
            target, archive, cipher = root/"dest", root/"demo.tar", root/"part-000.cms"
            subprocess.run(["openssl","req","-x509","-newkey","rsa:2048","-nodes","-days","1",
                            "-keyout",str(key),"-out",str(cert),"-subj","/CN=Offline fire test"],
                           capture_output=True, check=True)
            header = b"\x89PNG\r\n\x1a\n\0\0\0\rIHDR"+struct.pack(">IIBB",960,960,8,6)
            files = {fire.SHEET:header, fire.SOURCE:b"source GIF is not a Unity input"}
            with tarfile.open(archive,"w") as stream:
                for name, buf in files.items():
                    item = tarfile.TarInfo(name)
                    item.size = len(buf)
                    stream.addfile(item,io.BytesIO(buf))
            subprocess.run(["openssl","cms","-encrypt","-binary","-aes256","-outform","DER",
                            "-in",str(archive),"-out",str(cipher),str(cert)], check=True, capture_output=True)
            sha = fire.sha(cipher.read_bytes())
            index = {"files":{name:fire.sha(buf) for name,buf in files.items()},
                     "cmsSha256":sha, "tarSha256":fire.sha(archive.read_bytes()),
                     "recipientCertificateSha256":fire.sha(cert.read_bytes()),
                     "parts":[{"name":cipher.name,"bytes":cipher.stat().st_size,"sha256":sha}]}
            raw = json.dumps(index).encode()
            (root/"manifest.json").write_bytes(raw)
            with patch.object(fire, "PACK", root), patch.object(fire, "MANIFEST_SHA", fire.sha(raw)):
                fire.restore(cert,key,target)
                self.assertEqual({p.name for p in target.iterdir()}, {"ogien_klatki.png","ogien_klatki.png.meta"})
                self.assertEqual((target/"ogien_klatki.png").read_bytes(),header)
                meta = target/"ogien_klatki.png.meta"
                meta.write_bytes(b"existing guid")
                fire.restore(cert,key,target)
                self.assertEqual(meta.read_bytes(), b"existing guid")
                cipher.write_bytes(b"bad")
                with self.assertRaises(ValueError):
                    fire.restore(cert,key,target)
                self.assertEqual((target/"ogien_klatki.png").read_bytes(),header)


if __name__ == "__main__":
    unittest.main()
