"""Dzień, tło, import powierzchni i granice R1. Kontrola bez uruchamiania silnika."""
import json
import re
import gzip
import struct
import unittest
from pathlib import Path
from math import hypot, atan2, degrees, sqrt
import numpy as np
import shapely as sh
from PIL import Image
from test_r1_kamienice_12_12 import dane
from osiedle_bdg import paleta

T = Path(__file__).resolve().parent
ROOT = T.parents[1]
A = ROOT / "unity-city/Assets"
REG = A / "Editor/Claude/Region"
S = A / "Claude/Shaders"
BYD = (REG / "BraxBydgoszcz.cs").read_text(encoding="utf-8")
PBR = (A / "CityRebuild/Shaders/CityStaticPBR.shader").read_text(encoding="utf-8")


def naglowek(k):
    with gzip.open(T / (k + "_bdg/gen/" + k + ".bin")) as f:
        assert f.read(4) == b"BYD2"
        return json.loads(f.read(struct.unpack("<I", f.read(4))[0]))["materialy"]


class R1Swiatlo(unittest.TestCase):
    def test_slonce_hdr_i_odbicia(self):
        h = (S / "BraxR1HDR.cginc").read_text(encoding="utf-8")
        self.assertIn("100.8 - _BraxR1Horyzont.y", h)
        lon = degrees(atan2(-.42, -.45)) + 100.8
        self.assertLess(abs(lon - (0.5 - .6005)*360), .1)
        for shader in ("SzkloFasady", "BydgoszczOkno", "R1ChampionsMorze"):
            self.assertIn("R1NieboHDR(", (S / (shader+".shader")).read_text(encoding="utf-8"))
        self.assertIn("R1NieboHDR(R,mip)", PBR)
        self.assertIn("float rough = R1Szorstkosc(_Roughness, odl)", PBR)
        self.assertIn("float mip = R1MipSzkla(R, rough)", PBR)
        self.assertIn("saturate(rough) * 6.0", (S / "BraxR1Szklo.cginc").read_text(encoding="utf-8"))
        self.assertIn("R1Blik(R, N, rough", PBR)
        self.assertIn("BraxR1Niebo.Przypisz(o)", (REG/"BraxR1Obraz.cs").read_text(encoding="utf-8"))
        imp = (REG/"BraxR1Niebo.cs").read_text(encoding="utf-8")
        self.assertIn("ASTC_HDR_6x6", imp)
        self.assertIn("ASTC_4x4", imp)
        self.assertIn("imp.sRGBTexture = !hdr", imp)
        self.assertIn("imp.mipmapEnabled = hdr", imp)

    def test_pasmo_po_stronie_ladu(self):
        h = (S / "BraxR1HDR.cginc").read_text(encoding="utf-8")
        self.assertIn("az-160.0", h)
        self.assertIn("360.0/222.0", h)
        for az in range(41,135):
            for par in (-11,0,11):
                self.assertGreater((az+par-160)%360,222)

    def test_styczne_na_gpu_telefonu(self):
        self.assertIn("float3 tF = dyPerp", PBR)
        self.assertIn("float3 bF = dyPerp", PBR)
        self.assertIn("dot(prostopadla,prostopadla)", PBR)
        self.assertIn("dot(tF,tF),dot(bF,bF)), 1.0", PBR)
        self.assertEqual(np.float16(1e-8),0)
        for skala in (0.,1.e-8,1.e-4,1.,1.e5):
            t = np.asarray([skala,0.,0.],dtype=np.float32)
            b = np.asarray([0.,-skala,0.],dtype=np.float32)
            mx = np.abs([t,b]).max()
            if mx:
                t /= mx
                b /= mx
            w = 1/sqrt(max(float(t@t),float(b@b),1.))
            self.assertTrue(np.isfinite(np.float16(t*w)).all())
            self.assertEqual(float(t[0]*w),float(skala>0))

    def test_plik_lisci_znaku_i_drugie_uv(self):
        folder = A/"Source/Claude/Bydgoszcz"
        for k in ("osiedle","rynek"):
            m = naglowek(k)
            self.assertEqual(m["zywoplot"]["wlasna"], "zywoplot_lisc.png")
            for n,d in m.items():
                if d.get("wlasna"):
                    self.assertIn(d["wlasna"], BYD)
                    with Image.open(folder/d["wlasna"]) as img:
                        self.assertGreaterEqual(img.width,1024)
                        img.verify()
        self.assertEqual(m["znak_tabl"]["nakl"], "znak_tabl_rower.png")
        self.assertIn("Naklejki + d.nakl",BYD)
        self.assertIn("d.brud_uv2 = d.brud", BYD)
        with gzip.open(T/"osiedle_bdg/gen/osiedle.bin") as f:
            m,siatki = dane(f)
            sprawdzone = set()
            for g,n,v,i in siatki:
                if not n.startswith(("pole_a_","pole_b_","szczyt4_")) or not len(i):
                    continue
                self.assertTrue((folder/m[n]["brud"]).is_file(),n)
                uv=v[:,12:14]
                self.assertTrue(np.all(np.ptp(uv,axis=0)>.01),n)
                sprawdzone.add(n)
        self.assertGreaterEqual(len(sprawdzone),24)

    def test_barwy_rynku(self):
        m = naglowek("rynek")
        kod=(REG/"BraxR1Barwa.cs").read_text(encoding="utf-8")
        skany={n:list(map(float,(r,g,b))) for n,r,g,b in re.findall(
            r'"(\w+)", new Color\(([.0-9]+)f, ([.0-9]+)f, ([.0-9]+)f\)',kod)}
        nazwy=re.findall(r'"(\w+)"',kod.split('HashSet<string> Rynek')[1].split('};')[0])
        self.assertFalse({"rynek_plyty","pz_plyty","rynek_bruk"} & set(nazwy))
        for n in nazwy:
            self.assertTrue(all(x==1 for x in m[n]["tint"]))
            skan=m[n]["tex"]
            self.assertEqual(skany[skan],list(paleta.SREDNIE[skan]))
        self.assertIn("BraxR1Barwa.DetalRynku",BYD)
        self.assertIn("BraxCityMaterials.BliskaKopiaR1(",(REG/"BraxRegionFawela.cs").read_text(encoding="utf-8"))

    def test_granice_rynku_i_tramwaj(self):
        kod = (A/"Claude/Runtime/BraxMiastoGranice.cs").read_text(encoding="utf-8")
        rects = [sh.box(*[float(x.strip().rstrip("f")) for x in r.split(",")]) for r in
                 re.findall(r"TloRynku\(([-.0-9f, ]+)\)",kod)]
        obrys=sh.union_all(rects)
        self.assertEqual(obrys.area,4136)
        k=T/"rynek_bdg/gen"
        tram=json.loads((k/"rynek_tramwaj_t2.json").read_text(encoding="utf-8"))["p"]
        linia=sh.LineString([((x+328.5)/1.294,(z-1481.35)/1.294) for x,z in zip(tram[::3],tram[2::3])])
        self.assertGreater(linia.distance(obrys),25)
        with gzip.open(k/"rynek.bin") as f:
            for g,m,v,i in dane(f)[1]:
                if not len(i) or (g.startswith("teren") and m=="trawa"):continue
                p=v[:,[0,2]]
                for r in rects:
                    a,b,c,d=r.bounds
                    if p[:,0].min()>c+2 or p[:,0].max()<a-2 or p[:,1].min()>d+2 or p[:,1].max()<b-2:continue
                    troj=p[i]
                    self.assertFalse(np.any(sh.intersects(sh.polygons(troj),r.buffer(2))), (g,m))
        self.assertIn("sha.ComputeHash(wejscie)",BYD)
        self.assertIn("rynek_dziedzince.bin",BYD)

    def test_wysoka_jakosc_bez_odrzucania_duzego_apk(self):
        w=(ROOT/".github/workflows/claude-region-build.yml").read_text(encoding="utf-8")
        self.assertLess(w.index("id: r1_paczka"),w.index("bytes >= 2147483648"))
        self.assertIn("steps.r1_paczka.outputs.artifact-url",w)
        self.assertIn("test -n \"$R1_LINK\"",w)
        self.assertEqual(w.count("python3 unity-tools/claude/r1_panorama_hdr.py"),3)
        self.assertEqual(w.count("python3 unity-tools/claude/rynek_bdg/dziedzince.py"),3)
