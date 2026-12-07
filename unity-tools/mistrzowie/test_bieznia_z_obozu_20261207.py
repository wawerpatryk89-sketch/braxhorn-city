"""Właściciel 7.12 22:13: „Weź tam w obozie jest bieżnia i rowerek tam jeszcze wstaw. Tylko ... ta bieżnia ma funkcjonować,
normalnie tablica się wyświetlać, wszystko.”

Bieżnia i rowerek Obozu (części oryginalnego modelu siłowni właściciela) w obu salach bokserskich; bieżnia działa
(BraxChampionsBieznia). Testy czytają źródła i sprawdzają pobieranie na sztucznej paczce — bez Unity i bez sieci.
"""
import hashlib
import io
import json
import pathlib
import re
import tempfile
import unittest
import zipfile

import silownia_wlasciciela as sw

ROOT = pathlib.Path(__file__).resolve().parents[2]
ASSETS = ROOT / "unity-city" / "Assets"
EKRAN_SHA256 = "9dedcf265f1ef2cfb290d776926d023aa295ccd85741840c0d89d2503f737629"          # the camp's approved monitor graphic, copied unchanged


def text(p):
    return pathlib.Path(p).read_text(encoding="utf-8")


def const(src, name):
    m = re.search(r"\b" + name + r"\s*=\s*(-?[\d.]+)f\b", src)
    assert m, name
    return float(m.group(1))


class Bieznia(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.gra = text(ASSETS / "Mistrzowie" / "BraxChampionsBieznia.cs")
        cls.bud = text(ASSETS / "Editor" / "Mistrzowie" / "BraxChampionsSprzetObozu.cs")
        cls.hale = text(ASSETS / "Editor" / "Mistrzowie" / "BraxChampionsHale.cs")
        cls.gracz = text(ASSETS / "BraxGymPlayer.cs")
        cls.boks = text(ASSETS / "Editor" / "Claude" / "BraxClaudeOsiedleBoks.cs")

    def test_the_owner_s_original_model_is_fetched_never_committed(self):
        self.assertEqual(sw.NAME, "oboz_silownia_opony.zip"); self.assertEqual(sw.TAG, "oboz-owner-remodel-20261105")
        self.assertIn('public const string FbxSha256 = "' + sw.FBX_SHA256 + '";', self.bud)
        self.assertIn('public const string Fbx = "Assets/Source/Mistrzowie/SilowniaWlasciciela/gym_environment.fbx";', self.bud)
        self.assertTrue(str(sw.TARGET).replace("\\", "/").endswith("unity-city/Assets/Source/Mistrzowie/SilowniaWlasciciela"))
        self.assertIn("unity-city/Assets/Source/Mistrzowie/SilowniaWlasciciela/", text(ROOT / ".gitignore"))
        self.assertFalse((ASSETS / "Source" / "Mistrzowie" / "SilowniaWlasciciela").exists())      # the repository is public
        wf = text(ROOT / ".github" / "workflows" / "mistrzowie-apk.yml")
        line = next(l for l in wf.splitlines() if "silownia_wlasciciela.py" in l)
        self.assertIn('python3 unity-tools/mistrzowie/silownia_wlasciciela.py || echo "::warning::', line)   # never stops the build
        krok = wf[wf.index("- name: Geometry and source preparation"):wf.index(line)]
        self.assertIn("GH_TOKEN: ${{ github.token }}", krok)
        self.assertIn("contents: write", wf)                                                       # a draft release's files need it

    def test_the_package_is_checked_before_anything_is_written(self):
        fbx, png = b"FBX" * 1000, b"PNG" * 500
        wpisy = [dict(path="OwnerExtras/Gym/gym_environment.fbx", bytes=len(fbx), sha256=hashlib.sha256(fbx).hexdigest()),
                 dict(path="OwnerExtras/Gym/gym_environment.png", bytes=len(png), sha256=hashlib.sha256(png).hexdigest()),
                 dict(path="OwnerExtras/tractor_tire.glb", bytes=4, sha256=hashlib.sha256(b"tire").hexdigest())]
        buf = io.BytesIO()
        with zipfile.ZipFile(buf, "w") as z:
            z.writestr("MANIFEST.json", json.dumps(dict(schema=1, entries=wpisy)))
            z.writestr(wpisy[0]["path"], fbx); z.writestr(wpisy[1]["path"], png); z.writestr(wpisy[2]["path"], b"tire")
        paczka = buf.getvalue()
        stare = (sw.BYTES, sw.SHA256, sw.FBX_SHA256)
        try:
            with tempfile.TemporaryDirectory() as d:
                cel = pathlib.Path(d) / "cel"
                with self.assertRaises(ValueError):                         # not the owner's package: nothing written
                    sw.wypakuj(paczka, cel)
                self.assertFalse(cel.exists())
                sw.BYTES, sw.SHA256, sw.FBX_SHA256 = len(paczka), hashlib.sha256(paczka).hexdigest(), hashlib.sha256(fbx).hexdigest()
                info = sw.wypakuj(paczka, cel)
                self.assertEqual(sorted(p.name for p in cel.iterdir()), ["gym_environment.fbx", "gym_environment.png"])   # only the gym, not the tyre
                self.assertEqual(info["gym_environment.fbx"], len(fbx))
                self.assertTrue(sw.aktualne(cel))
                sw.FBX_SHA256 = "0" * 64
                with self.assertRaises(ValueError):                         # not the measured original
                    sw.wypakuj(paczka, pathlib.Path(d) / "inny")
        finally:
            sw.BYTES, sw.SHA256, sw.FBX_SHA256 = stare
        self.assertEqual((sw.BYTES, len(sw.SHA256), len(sw.FBX_SHA256)), (7298373, 64, 64))

    def test_the_same_parts_and_the_same_screen_graphic_as_in_the_camp(self):
        self.assertIn('public const string Bieznia = "treadmill", Rower = "exercise_bike";', self.bud)
        self.assertIn('public const string Ekran = "Assets/Mistrzowie/BraxhornTreadmillScreen.jpg";', self.bud)
        obraz = ASSETS / "Mistrzowie" / "BraxhornTreadmillScreen.jpg"
        self.assertEqual(hashlib.sha256(obraz.read_bytes()).hexdigest(), EKRAN_SHA256)
        self.assertRegex(text(str(obraz) + ".meta"), r"guid: [0-9a-f]{32}\n")
        # cut out and stood as in the camp: the named part alone, the atlas, its own triangles as the collider, K, on the floor
        for line in ("var trafione = wszystkie.Where(f => f.name == czesc && f.sharedMesh && f.GetComponent<MeshRenderer>()).ToArray();",
                     "kol.convex = false; kol.sharedMesh = trafione[0].sharedMesh;", "model.transform.localScale *= K;",
                     'm.SetFloat("_Glossiness", .28f);', "NaPodloge(model.transform, filtry, spod);"):
            self.assertIn(line, self.bud)
        # the counters sit where the camp's script puts them on the approved graphic
        for line in ("speedText = Label(sc, sr, su, .70f, .47f, .17f);", "timeText = Label(sc, sr, su, .28f, .695f, .072f);",
                     "distanceText = Label(sc, sr, su, .25f, .485f, .072f);", "calorieText = Label(sc, sr, su, .25f, .276f, .072f);",
                     "w = Mathf.Min(w, h * 4f / 3f) * .96f; h = w * .75f;"):
            self.assertIn(line, self.gra + self.bud)
        # no substitutes when the model is missing or is not the original
        self.assertGreaterEqual(self.bud.count('BraxBuildQuality.Warn("DO POPRAWKI SPRZET_OBOZU '), 6)
        self.assertNotIn("CreatePrimitive", self.bud)

    def test_the_treadmill_works_with_the_city_s_own_player(self):
        self.assertIn("public sealed class BraxChampionsBieznia : MonoBehaviour, IBraxInterakcja", self.gra)
        self.assertIn("void OnEnable() { BraxInterakcje.Dodaj(this); }", self.gra)
        for member in ("public bool Wstrzymany => paused;", "public bool Martwy { get; private set; }", "public BraxSeat seat;", "public BraxVessel vessel;",
                       "public BraxChampionsCar championsCar;", "public bool Swimming =>", "public CharacterController body;", "public bool ready;",
                       "public void TravelTo(Vector3 position,float cameraYaw)"):
            self.assertIn(member, self.gracz, member)
        self.assertIn("public static void Pokaz(string tekst, float sekundy = 2f)", text(ASSETS / "Mistrzowie" / "BraxChampionsGry.cs"))
        # the belt carries the runner back by the step he made forward, and keeps him grounded
        self.assertIn("float krok = Vector3.Dot(p - ostatnia, f);", self.gra)
        self.assertIn("if (krok > 1e-5f && gracz.body && gracz.body.enabled) gracz.body.Move(-f * krok + Vector3.down * .02f);", self.gra)
        self.assertIn("void LateUpdate()", self.gra)                                            # after the player's own move of the frame
        # the screen lives: speed, time, distance, calories, the pace fields; the belt's rubber moves
        for line in ('Ustaw(speedText, (beltSpeed * 3.6f).ToString("0.0", inv));', 'Ustaw(distanceText, (metres / 1000f).ToString("0.00", inv));',
                     "Ustaw(calorieText, Mathf.RoundToInt(kcal).ToString());", "beltMat.mainTextureOffset = new Vector2(0f, phase);",
                     'return d.magnitude < Zasieg * K ? "TRENUJ · BIEŻNIA" : "";', 'if (aktywna == this) return "ZEJDŹ Z BIEŻNI";'):
            self.assertIn(line, self.gra)
        # the numbers are seven-segment digits made of fields (the owner's ban of 10.11 on screen-font lettering holds here)
        self.assertNotIn("TextMesh", self.gra)
        seg = [int(v, 16) for v in re.search(r"Segmenty = \{ ([^}]+) \}", self.gra).group(1).split(", ")]
        wzor = {0: "abcdef", 1: "bc", 2: "abged", 3: "abgcd", 4: "fgbc", 5: "afgcd", 6: "afgecd", 7: "abc", 8: "abcdefg", 9: "abfgcd"}
        self.assertEqual(seg, [sum(1 << "abcdefg".index(c) for c in wzor[d]) for d in range(10)])
        # the shaders of the belt and the screen are in the game: two pattern materials saved by the build
        self.assertIn("d.monitor = ekran; d.wzorTekstury = wzorTekstury; d.wzorKoloru = wzorKoloru;", self.bud)
        self.assertIn("var tekstura = wzorTekstury ? wzorTekstury.shader : Shader.Find(\"Unlit/Texture\");", self.gra)
        # the player's fastest run fits the screen's scale
        self.assertGreaterEqual(const(self.gra, "MaksPredkosc") * 1.2, 5.2 / (2.33 / 1.80))
        for path in ("Mistrzowie/BraxChampionsBieznia.cs.meta", "Editor/Mistrzowie/BraxChampionsSprzetObozu.cs.meta"):
            self.assertRegex(text(ASSETS / path), r"guid: [0-9a-f]{32}\n")

    def test_both_stand_on_free_floor_in_each_boxing_hall(self):
        self.assertIn("if (!arena) BraxChampionsSprzetObozu.DoSali(g, przesuniecie, obrot, nazwa);", self.hale)
        bx, bz, rx, rz = (const(self.bud, n) for n in ("BiezniaX", "BiezniaZ", "RowerX", "RowerZ"))
        self.assertEqual(const(self.bud, "PodlogaSali"), .06)
        self.assertIn("const float X0 = 66.18f, X1 = 105.82f, Z0 = 49.18f, Z1 = 78.82f, yF = .06f, yC = 6.8f;", self.boks)
        self.assertIn("const float rx = 86f, rz = 63f, rh = .9f, h = 3f, hl = 2.7f;", self.boks)   # the ring: x 83..89
        self.assertIn("const float sx0 = 96f, sz1 = 61f, pz = 54.45f, px = 100.95f, CY = 3.0f;", self.boks)   # the locker room: up to z 61
        self.assertIn("Top(Plain(\"mata gumowa siłowni\", new Color(.05f, .05f, .055f), .15f), X1 - 3.2f, X1 - .05f, 63.5f, 70.5f, yF + .01f);", self.boks)
        pol_dl, pol_szer = 1.6, .7                                            # half of a treadmill 2.4 x 1.1 m of the world, to be safe
        for x, z in ((bx, bz), (rx, rz)):
            self.assertGreater(x - pol_dl, 89 + 1.5)                           # 1.5 m clear of the ring
            self.assertLess(x + pol_dl, 105.82 - 3.2)                          # short of the mat before the mirror
            self.assertGreater(z - pol_szer, 61.06 + 1.2)                      # clear of the locker room's wall
            self.assertLess(z + pol_szer, 78.82 - 1.5)
        self.assertGreater(abs(bz - rz), 2 * pol_szer + 1.0)                   # a metre between the two
        # facing the mirror (the estate's +x), turned with the hall
        self.assertIn("var doLustra = Quaternion.Euler(0f, obrot, 0f) * Vector3.right;", self.bud)
        self.assertIn("obrotCzesci = Vector3.SignedAngle(przod, doLustra, Vector3.up);", self.bud)


if __name__ == "__main__":
    unittest.main()
