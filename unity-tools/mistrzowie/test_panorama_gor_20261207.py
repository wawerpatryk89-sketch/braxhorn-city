"""Właściciel 7.12: „I tak samo panoramę. Panoramę tak też do nas zabrać, bo tamtą usunąć pizdu i tą zabrać, bo tu u nas
się nie nadaje panorama do niczego.”

Panorama Osiedla (zdjęcie 360° „Alps Field”) jako góry wokół Miasta Mistrzów: wycinek lądu w teksturze
(panorama_miasta.py), nowy shader nieba (to samo niebo co dotąd + góry), stare góry 3D usunięte z dalekiego lądu.
Testy czytają źródła i liczą na sztucznym zdjęciu — bez Unity i bez pobierania.
"""
import json
import math
import pathlib
import re
import tempfile
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city" / "Assets" / "Editor" / "Mistrzowie"
SHADER = ROOT / "unity-city" / "Assets" / "Mistrzowie" / "ChampionsNieboPanorama.shader"

try:
    import numpy as np
    from PIL import Image
    import panorama_miasta as pm
except Exception:                                                     # pragma: no cover - środowisko bez numpy/Pillow
    np = None
    pm = None


def text(p):
    return pathlib.Path(p).read_text(encoding="utf-8")


def const(src, name):
    m = re.search(r"\b" + name + r"\s*=\s*(-?[\d.]+)f?\b", src)
    assert m, name
    return float(m.group(1))


class PanoramaSources(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.pan = text(ED / "BraxChampionsPanorama.cs")
        cls.horizon = text(ED / "BraxChampionsHorizon.cs")
        cls.explorer = text(ED / "BraxChampionsExplorer.cs")
        cls.sky = text(ED / "BraxChampionsSky.cs")
        cls.shader = text(SHADER)
        cls.script = text(ROOT / "unity-tools" / "mistrzowie" / "panorama_miasta.py")
        cls.workflow = text(ROOT / ".github" / "workflows" / "mistrzowie-apk.yml")

    def test_the_old_3d_mountains_are_gone_when_the_photo_is_there(self):
        self.assertIn("float mountains = BraxChampionsPanorama.ZeZdjecia ? 0f : 1300f * MathF.Pow(ridge, 1.55f) * Smooth(1700, 7500, d);", self.horizon)
        # the near land (coast, headlands, low hills) stays exactly as it was
        self.assertIn("float hills = 75f * Fbm(x / 1100f + 3.1f, z / 1100f - 7.7f) * Smooth(60, 1200, d);", self.horizon)
        self.assertIn("float h = -.25f + (2.2f + hills + mountains) * Smooth(0, 260, dc);", self.horizon)
        # the ridges only began 1700 nominal metres from the region: nothing built next to the region changes its ground
        self.assertGreater(1700, 600)

    def test_the_sky_is_made_before_the_far_land_and_falls_back_to_the_plain_sky(self):
        a = self.explorer.index("var hdrSky = BraxChampionsSky.Create();")
        b = self.explorer.index("var skyGory = hdrSky ? BraxChampionsPanorama.Create(hdrSky) : null;")
        c = self.explorer.index("if (hdrSky) RenderSettings.skybox = skyGory ? skyGory : hdrSky;")
        d = self.explorer.index("BraxChampionsHorizon.Generate();")
        self.assertTrue(a < b < c < d)
        # the strip decides whether the 3D ridges go: no mountains in the sky -> they stay
        self.assertIn("string gory = GoryZeZdjecia(m);\n        zeZdjecia = gory != null;", self.pan)
        self.assertIn("zeZdjecia = false;\n        if (!hdrSky) return null;", self.pan)
        self.assertGreaterEqual(self.pan.count('BraxBuildQuality.Warn("DO POPRAWKI CHAMPIONS_PANORAMA_'), 5)
        self.assertNotIn("throw", self.pan)                                 # the game builds without the panorama

    def test_the_owner_s_sky_is_kept_with_the_numbers_of_unity_s_panoramic_skybox(self):
        self.assertIn('public const string Slug = "sunflowers_puresky";', self.sky)       # the sky chosen on 17.11 stays
        for line in ('_Tint ("Tint Color", Color) = (.5, .5, .5, .5)', '[Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0',
                     "half3 c = DecodeHDR(tex, _MainTex_HDR);", "c = c * _Tint.rgb * unity_ColorSpaceDouble.rgb;", "return c * _Exposure;",
                     "float3 rotated = RotateAroundYInDegrees(v.vertex.xyz, _Rotation);", "o.vertex = UnityObjectToClipPos(rotated);",
                     "return float2(0.5, 1.0) - sphereCoords;", '"Queue"="Background"', "Cull Off ZWrite Off"):
            self.assertIn(line, self.shader)
        for line in ('m.SetTexture("_MainTex", hdrSky.GetTexture("_MainTex"));', 'm.SetFloat("_Exposure", hdrSky.GetFloat("_Exposure"));',
                     'm.SetFloat("_Rotation", hdrSky.GetFloat("_Rotation"));'):
            self.assertIn(line, self.pan)
        # the Estate's and R1's files are only read, never included or changed from here
        self.assertNotIn("Assets/Claude", self.shader)
        self.assertNotIn("#include \"Osiedle", self.shader)

    def test_every_property_the_build_sets_exists_in_the_shader(self):
        props = set(re.findall(r"^\s*(?:\[[^\]]+\]\s*)*(_\w+)\s*\(", self.shader, re.M))
        used = set(re.findall(r'm\.Set(?:Texture|Float|Vector|Color)\("(_\w+)"', self.pan))
        self.assertEqual(used - props, set())
        self.assertEqual(props - used, set())
        self.assertIn('public const string ShaderName = "Braxhorn/ChampionsNieboPanorama";', self.pan)
        self.assertIn('Shader "Braxhorn/ChampionsNieboPanorama"', self.shader)

    def test_the_strip_and_the_build_agree(self):
        self.assertIn('public const string Gory = "Assets/Source/Mistrzowie/Sky/panorama_gory.png";', self.pan)
        self.assertIn('public const string Opis = "Assets/Source/Mistrzowie/Sky/panorama_gory.json";', self.pan)
        self.assertIn('PNG, JSON = ROOT / "panorama_gory.png", ROOT / "panorama_gory.json"', self.script)
        self.assertIn('"unity-city" / "Assets" / "Source" / "Mistrzowie" / "Sky"', self.script)
        self.assertEqual(const(self.pan, "Wersja"), const(self.script, "WERSJA"))
        self.assertIn("m.SetVector(\"_GoryZakres\", new Vector4(info.azymut_od, info.azymut_szer, info.elewacja_dol, info.elewacja_gora));", self.pan)
        # the shader reads the strip the way the script writes it: u = azimuth from the start over the width, v = elevation
        self.assertIn("float az = atan2(p.x, p.z) * (180.0 / UNITY_PI);", self.shader)
        self.assertIn("float u = frac((az - _GoryZakres.x) / 360.0) * (360.0 / _GoryZakres.y);", self.shader)
        self.assertIn("float v = (el - _GoryZakres.z) / (_GoryZakres.w - _GoryZakres.z);", self.shader)
        self.assertIn("g.a *= step(u, 1.0) * step(v, 1.0);", self.shader)
        # the texture is downloaded and made in CI, never committed (the repository is public: only CC0 sources fetched)
        self.assertIn("unity-city/Assets/Source/Mistrzowie/Sky/", text(ROOT / ".gitignore"))

    def test_the_camera_is_always_inside_the_cylinder_and_under_the_far_plane(self):
        radius = const(self.pan, "Promien")
        k = 2.33 / 1.80
        cx, cz = const(self.horizon, "CentreX"), const(self.horizon, "CentreZ")
        far_corner = max(math.hypot(x - cx, z - cz) for x in (0, 1200) for z in (-500, 1000)) * k
        self.assertLess(far_corner * 3, radius)                              # even a flight well outside the region stays inside
        self.assertIn("m.SetVector(\"_GorySrodek\", new Vector4(BraxChampionsHorizon.CentreX * k, PoziomHoryzontu, BraxChampionsHorizon.CentreZ * k, 0f));", self.pan)
        # the mountains pale into the colour the far land and the sea end in
        self.assertIn('m.SetColor("_MglaKolor", BraxChampionsHorizon.Fog);', self.pan)
        self.assertIn("g.a = max(g.a, 1 - smoothstep(-0.12, 0.0, el));", self.shader)

    def test_the_sun_is_drawn_where_the_light_comes_from_and_the_clouds_drift(self):
        # owner 7.12 21:50: "A my tam słońce w ogóle mamy? Gdzieś za chmurami jest?", "chmury się zmieniają ... bo się przesuwają"
        for line in ("float cs = dot(normalize(i.kierunek), normalize(_WorldSpaceLightPos0.xyz));",
                     "half tarcza = smoothstep(cos(rr * 1.35), cos(rr), cs) * (1 - chmura);",
                     "o.texcoord = RotateAroundYInDegrees(v.vertex.xyz, -(_ChmuryFaza + fmod(_Time.y * _Chmury, 360.0)));",
                     "half zamiana = smoothstep(_SlonceZdjecia.w, _SlonceZdjecia.w + .22, dot(d, _SlonceZdjecia.xyz));",
                     "c = lerp(c, Niebo(float3(-d.x, d.y, -d.z)), zamiana);"):
            self.assertIn(line, self.shader)
        # the mountains and the horizon do not drift: they are worked out from the world direction
        self.assertIn("float3 dir = normalize(i.kierunek);", self.shader)
        # the photo's own sun, as BraxChampionsSky measured it, is the one taken out of the drifting sky
        self.assertIn("equirect u .600, elevation 43.0 deg", self.sky)
        self.assertEqual((const(self.pan, "SlonceU"), const(self.pan, "SlonceElewacja")), (.6005, 43.0))
        self.assertIn("float dl = (.5f - SlonceU) * 2f * Mathf.PI, el = SlonceElewacja * Mathf.Deg2Rad;", self.pan)
        self.assertIn("return new Vector3(Mathf.Cos(dl) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(dl) * Mathf.Cos(el));", self.pan)
        # the glow of the photo's sun is replaced well beyond its bright part (30 degrees full, gone by 50)
        w = math.cos(math.radians(const(self.pan, "SlonceZamiana")))
        self.assertAlmostEqual(math.degrees(math.acos(w + .22)), 30.3, delta=.5)
        # slow: once round the sky in 60-120 minutes
        self.assertTrue(60 <= 360 / const(self.pan, "Chmury") / 60 <= 120)
        # the start of the drift comes from the real clock, the way since the level's load taken off
        niebo = text(ROOT / "unity-city" / "Assets" / "Mistrzowie" / "BraxChampionsNiebo.cs")
        self.assertIn("(float)((utc - Poczatek).TotalSeconds * stopniNaSekunde % 360.0)", niebo)
        self.assertIn("m.SetFloat(Faza, Mathf.Repeat(Obrot(DateTime.UtcNow, v) - Time.timeSinceLevelLoad * v, 360f));", niebo)
        self.assertIn("if (skyGory) rig.gameObject.AddComponent<BraxChampionsNiebo>();", self.explorer)
        self.assertRegex(text(ROOT / "unity-city" / "Assets" / "Mistrzowie" / "BraxChampionsNiebo.cs.meta"), r"guid: [0-9a-f]{32}\n")

    def test_the_workflow_makes_the_strip_and_a_failed_download_does_not_stop_the_build(self):
        line = next(l for l in self.workflow.splitlines() if "panorama_miasta.py" in l and "python3" in l)
        self.assertIn("python3 unity-tools/mistrzowie/panorama_miasta.py || echo \"::warning::", line)
        self.assertLess(self.workflow.index("python3 unity-tools/mistrzowie/prepare_assets.py"), self.workflow.index(line))


@unittest.skipIf(pm is None, "numpy / Pillow not installed")
class PanoramaStrip(unittest.TestCase):
    def test_the_strip_is_the_land_side_between_the_two_coasts(self):
        # the open sea seen from the city's centre: between the two headlands of BraxChampionsHorizon.Coast
        def coast(x):
            s = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (v - a) / (b - a))))
            if x <= 0:
                t = -x
                return -150 - 1500 * s(300, 6000, t) - s(0, 900, t) * (90 * math.sin(t / 640) + 45 * math.sin(t / 210 + 1.3))
            t = x - 1200
            return -150 - 2600 * s(400, 8000, t) - s(0, 900, t) * (110 * math.sin(t / 760 + .4) + 50 * math.sin(t / 260 + 2.1))
        az = lambda x: math.degrees(math.atan2(x - 600, coast(x) - 250)) % 360
        west = [az(x) for x in (-1500, -3000, -6000, -9000)]
        east = [az(x) for x in (2700, 4200, 7200, 10000)]
        end = (pm.AZ0 + pm.SZER) % 360
        # the mountains are already down to nothing where the coast is, and stand full a little inland
        self.assertLess(pm.AZ0, min(west)); self.assertGreater(pm.AZ0 + 2 + pm.ZEJSCIE, max(west))
        self.assertGreater(end, max(east)); self.assertLess(end - 2 - pm.ZEJSCIE, min(east))
        s = pm.skala_kolumn()
        self.assertEqual(float(s[0]), 0.0); self.assertEqual(float(s[-1]), 0.0)
        self.assertEqual(float(s[pm.W // 2]), 1.0)
        self.assertGreater((s == 1).mean(), .75)
        # the photo's sun and the city's sun are on the same side (over the sea)
        self.assertLess(abs((pm.SLONCE_ZDJECIA + pm.OBROT) % 360 - pm.SLONCE_MIASTA), 30)
        self.assertEqual((pm.W, pm.H), (4096, 512))

    def test_a_made_up_photo_gives_the_right_mask(self):
        # equirect 2048 x 1024: deep blue sky, a grey "range" 12 degrees high all round, green ground below the horizon
        ew, eh = 2048, 1024
        eq = np.zeros((eh, ew, 3), np.uint8)
        eq[:] = (70, 130, 215)
        row = lambda el: int((90 - el) / 180 * eh)
        eq[row(12):row(0)] = (95, 100, 90)
        eq[row(0):] = (80, 140, 60)
        with tempfile.TemporaryDirectory() as d:
            png, js = pathlib.Path(d) / "g.png", pathlib.Path(d) / "g.json"
            info = pm.build(Image.fromarray(eq), png, js, "test")
            out = np.asarray(Image.open(png))
            self.assertEqual(json.loads(js.read_text(encoding="utf-8"))["wersja"], pm.WERSJA)
        self.assertEqual(out.shape, (pm.H, pm.W, 4))
        self.assertAlmostEqual(info["linia_max_st"], 12.0, delta=.4)
        r = lambda el: int((pm.EL1 - el) / (pm.EL1 - pm.EL0) * pm.H)
        mid = pm.W // 2
        self.assertEqual(int(out[r(20), mid, 3]), 0)                          # sky above the range
        self.assertEqual(int(out[r(6), mid, 3]), 255)                         # the range
        self.assertTrue((out[r(-.2):, :, 3] == 255).all())                    # below the horizon always ground
        self.assertTrue((out[:r(.3), :8, 3] == 0).all())                      # at both coasts nothing over the horizon
        self.assertTrue((out[:r(.3), -8:, 3] == 0).all())
        # half way down the west slope the range is half as high
        col = int(np.argmin(np.abs(pm.skala_kolumn()[: pm.W // 4] - .5)))
        self.assertEqual(int(out[r(9), col, 3]), 0); self.assertEqual(int(out[r(3), col, 3]), 255)
        # no blue fringe: the transparent pixels over the ridge carry the ground's colour, not the photo's sky
        self.assertLess(int(out[r(20), mid, 2]), 130)


if __name__ == "__main__":
    unittest.main()
