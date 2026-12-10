"""MIASTO MISTRZÓW — flagi miasta (właściciel 9.12.2026 19:47: „I tam jak są jakieś flagi, pamiętaj, każda flaga ma powiewać, bo
tam widziałem gdzieś są flagi sztywne”): flaga na maszcie powiewa w shaderze wierzchołków (ten sam co flagi przed areną),
bandera BRAXHORN z premium napisem Montserrat i splotem Poly Haven."""
import struct
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
F = (ED / "BraxChampionsFlagi.cs").read_text(encoding="utf-8")
IMP = (ED / "BraxChampionsFlagiTextureImport.cs").read_text(encoding="utf-8")
SRC = ROOT / "unity-city/Assets/Source/Mistrzowie/Flagi"


class Flagi(unittest.TestCase):
    def test_powiewa_w_shaderze(self):
        self.assertIn('const string Template="Assets/Editor/Mistrzowie/BraxChampionsFlag.shader";', F)
        self.assertIn('PlayerName="Shader \\"Braxhorn/MistrzowieFlagiMobile\\""', F)
        # build 48413931155: never into the buildings' folder (BraxChampionsBuildings.Generate refuses to start when it exists)
        self.assertIn('ShaderPath="Assets/PlayableGenerated/Mistrzowie/Flagi/MistrzowieFlagi.shader"', F)
        self.assertNotIn("PlayableGenerated/Mistrzowie/Buildings", F)
        sh = (ED / "BraxChampionsFlag.shader").read_text(encoding="utf-8")
        self.assertIn("float2 wave : TEXCOORD1;", sh)
        self.assertIn("mesh.SetUVs(1,uv2);", F)
        self.assertIn("uv2.Add(new Vector2(u,.55f+.45f*tt));", F)                          # the hoist still, the fly waves
        self.assertIn('m.SetFloat("_WaveAmp",amp);', F)
        self.assertIn("go.transform.localScale=Vector3.one*width*unit;", F)                 # the size is the scale: one mesh per proportion
        self.assertIn("Quaternion.LookRotation(Vector3.Cross(fly,Vector3.up),Vector3.up)", F)
        self.assertNotIn("TextMesh", F)
        self.assertNotIn("AddComponent<Animator>", F)                                     # no script, no CPU per frame

    def test_brak_obrazu_to_do_poprawki(self):
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI FLAGA_BRAK_OBRAZU: "+picture', F)

    def test_bandera(self):
        png = (SRC / "braxhorn_bandera.png").read_bytes()
        self.assertEqual(png[:8], b"\x89PNG\r\n\x1a\n")
        w, h = struct.unpack(">II", png[16:24])
        self.assertEqual((w, h), (1536, 1024))                                              # 3:2
        cr = (SRC / "CREDITS.md").read_text(encoding="utf-8")
        self.assertIn("Poly Haven — Stretch Poplin", cr); self.assertIn("Montserrat SemiBold", cr)
        gen = (ROOT / "unity-tools/mistrzowie/flagi/make_flagi.py").read_text(encoding="utf-8")
        self.assertIn('FONT = ROOT / "unity-tools/mistrzowie/fonts/Montserrat-SemiBold-latin.ttf"', gen)
        self.assertNotIn("LegacyRuntime", gen)

    def test_import(self):
        self.assertIn("public const string Folder = BraxChampionsFlagi.Folder;", IMP)
        self.assertIn("t.wrapMode = UnityEngine.TextureWrapMode.Clamp;", IMP)
        self.assertIn("android.format = TextureImporterFormat.ASTC_6x6;", IMP)
        for f in ("BraxChampionsFlagi.cs.meta", "BraxChampionsFlagiTextureImport.cs.meta"):
            self.assertTrue((ED / f).exists(), f)


class Riva(unittest.TestCase):
    """19:47 „Tak, zrób Braxhorn ... nie żadnej ten. Znaczy Riva ... każda flaga ma powiewać”; 21:17 kolory i tapicerka"""
    H = (ED / "BraxChampionsHarbour.cs").read_text(encoding="utf-8")

    def test_braxhorn_zamiast_obcych_znakow(self):
        self.assertIn('static readonly HashSet<string> RivaZnaki=new HashSet<string>{"configcars","Extrude","Extrude_1","Extrude_2","Extrude_3","Extrude_4"};', self.H)
        self.assertIn("RivaPawez=new Vector3(0f,.60f,-.80f),RivaBurta=new Vector3(.918f,.326f,-.227f);", self.H)
        self.assertIn('FaceText(root,"Riva: BRAXHORN na pawęży","BRAXHORN",c,RivaPawez,', self.H)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI RIVA_ZNAKI:', self.H)

    def test_flaga_braxhorn_powiewa(self):
        self.assertIn('BraxChampionsFlagi.NaMaszcie(root,"Riva: bandera BRAXHORN na rufie (powiewa)",BraxChampionsFlagi.Braxhorn,', self.H)
        i = self.H.index('BraxChampionsFlagi.NaMaszcie(root,"Riva: bandera')
        self.assertLess(i, self.H.index("foreach(var r in fr)r.enabled=false;", i))           # the old one off only when the new flies
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI RIVA_FLAGA:', self.H)

    def test_kolory_jak_na_zdjeciach(self):
        ob = (ROOT / "unity-tools/mistrzowie/wypozyczalnia/obrazy_lodzi.py").read_text(encoding="utf-8")
        for w, (d, p, t) in {"mahon": ("1f,1f,1f", ".30f,.03f,.05f", ".90f,.84f,.72f"), "heban": (".36f,.30f,.27f", ".86f,.86f,.84f", ".55f,.07f,.06f"),
                             "jasna": ("1.5f,1.42f,1.3f", ".04f,.07f,.18f", ".88f,.88f,.86f")}.items():
            self.assertIn('{"%s",(new Color(%s),new Color(%s),new Color(%s))}' % (w, d, p, t), self.H)
            num = lambda x: ", ".join(v.rstrip("f").replace("1f", "1") for v in x.split(","))
            self.assertIn('"%s": ((%s), (%s), (%s))' % (w, num(d), num(p), num(t)), ob)
        self.assertIn('RIVA_NORMALNE = {"configcars": (0, .80, .60), "burta": (.918, .227, .326)}', ob)


if __name__ == "__main__":
    unittest.main()
