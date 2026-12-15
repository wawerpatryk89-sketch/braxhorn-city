"""Właściciel 8.12.2026 20:18: "Alkochol w puls i wszędzie gdzie jest ma być ten mój prawdziwy !", "Tak jak chyba w osiedlu
jest na imprezie". Butelki z jego biblioteki (osiedle_wnetrza / bar_butelki_helyeouka - te z baru dyskoteki Osiedla) stoją
wszędzie, gdzie region pokazuje alkohol; butelki z kodu i z Poly Haven zostają tylko, gdy jego paczki nie ma - i build to mówi."""
import math
import re
import unittest
from pathlib import Path

A = Path(__file__).resolve().parents[2] / "unity-city/Assets/Editor"
M = A / "Mistrzowie"


def src(n):
    return (M / n).read_text(encoding="utf-8")


ALK = src("BraxChampionsAlkohol.cs")
PULS = src("BraxChampionsPuls.cs")


class Wspolne(unittest.TestCase):
    def test_ten_sam_model_co_w_dyskotece_osiedla_i_w_puls(self):
        self.assertIn('public const string Biblioteka = "osiedle_wnetrza", Model = "bar_butelki_helyeouka";', ALK)
        self.assertIn('BraxMiastoAssety.Model(R.Biblioteka, "bar_butelki_helyeouka")', PULS)
        rek = src("BraxChampionsRekwizyt.cs")
        self.assertRegex(rek, r'Biblioteka\s*=\s*"osiedle_wnetrza"')
        # only what the library gives: nothing loaded from anywhere else, nothing made up in this file
        for zle in ("AssetDatabase.LoadAssetAtPath", "new Mesh", "Cylinder(", "Lathe(", "PrimitiveType"):
            self.assertNotIn(zle, ALK)

    def test_brak_paczki_mowi_o_tym_build_i_nic_nie_udaje(self):
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI ALKOHOL_BRAK: " + miejsce', ALK)
        self.assertEqual(ALK.count("if (!Zmierz()) { Brak(miejsce); return 0; }"), 1)
        self.assertEqual(ALK.count("if (!Zmierz()) { Brak(miejsce); return false; }"), 2)
        self.assertNotIn("throw ", ALK)                                  # bottles never stop the city's build
        self.assertIn('Debug.Log("MISTRZOWIE_ALKOHOL_WLASCICIELA zestawy="', ALK)
        self.assertIn('BraxChampionsFoundation.Optional("alkohol właściciela: podsumowanie", BraxChampionsAlkohol.Podsumuj);', src("BraxChampionsExplorer.cs"))

    def test_ustawienie_zestawu(self):
        # in the parent's own measure: the set's bottom-middle lands on p, its long side along the run
        self.assertIn("o.transform.localPosition = p - q * new Vector3(b0.center.x, b0.min.y, b0.center.z) * s;", ALK)
        self.assertIn("o.transform.localRotation = q * src.transform.localRotation;", ALK)
        self.assertIn("o.transform.localScale = src.transform.localScale * s;", ALK)
        self.assertIn("float yaw = longX ? Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;", ALK)
        # Unity: Euler(0, yaw, 0) turns +x to (cos, 0, -sin) and +z to (sin, 0, cos)
        for dx, dz in ((1, 0), (0, 1), (-1, 0), (.6, -.8)):
            yaw = math.atan2(-dz, dx)
            self.assertAlmostEqual(math.cos(yaw), dx, places=6); self.assertAlmostEqual(-math.sin(yaw), dz, places=6)
            yaw = math.atan2(dx, dz)
            self.assertAlmostEqual(math.sin(yaw), dx, places=6); self.assertAlmostEqual(math.cos(yaw), dz, places=6)
        # indoors: no shadow pass; 8.12 21:09 not static (no batch of all copies: one model in memory), instanced
        self.assertIn("BraxMiastoAssety.Przygotuj(o, false, false);", ALK)
        self.assertNotIn("BraxMiastoAssety.Przygotuj(o, true, false);", ALK)

    def test_pojedyncza_butelka_jak_w_osiedlu(self):
        # the estate's bar takes single bottles out of the set by its parts (BraxOsiedleAssety.Czesci)
        self.assertIn("var cz = Czesci(o); var ta = cz[((ktora % cz.Count) + cz.Count) % cz.Count];", ALK)
        self.assertIn("foreach (var c in cz) if (c != ta) UnityEngine.Object.DestroyImmediate(c.gameObject);", ALK)
        self.assertIn("if (czesci < 2)", ALK)                               # a set that is one mesh is never passed off as a bottle
        self.assertIn("DO POPRAWKI ALKOHOL_POJEDYNCZA", ALK)


class Puls(unittest.TestCase):
    def test_wszystkie_bary_jego(self):
        budzet = int(re.search(r"public const int ButelkiBudzet = (\d+);", PULS).group(1))
        # build 94: 160 sets stood, three bars (104, 104, 148 sets) fell back to turned bottles; a set is 1 862 triangles
        self.assertGreaterEqual(budzet, (160 + 104 + 104 + 148) * 1862)
        m = re.search(r"static void StawButelki\(.*?\n    \}", PULS, re.S).group(0)
        self.assertIn("int co = TrojkatyButelek + potrzeba * butelkiTri <= Budzet ? 1 : 2;", m)
        self.assertIn("foreach (var r in runy) if (ButelkiWlasciciela(r.a, r.e, wys, co) == 0) r.kod();", m)
        # the turned bottles (r.kod) for a whole bar only when his are not here at all
        i = m.index("if (!jego && !brakZgloszony)")
        self.assertIn("foreach (var r in runy) r.kod();", m[i:])
        self.assertNotIn("turned bottles there", PULS)
        self.assertIn("for (int i = 0; i < n; i += Mathf.Max(1, co), stoi++)", PULS)


class Miejsca(unittest.TestCase):
    def test_kasyno_salon_vip(self):
        s = src("BraxChampionsKasynoSalonVip.cs")
        self.assertIn("BraxChampionsAlkohol.Wzdluz(reg, centre - Vector3.right * 1.70f", s)
        self.assertIn('BottleHeight(VipButelkaWys), "KASYNO salon VIP | bar"', s)
        self.assertIn("foreach (float py in DisplayDecks)", s)
        self.assertIn("reg.SetParent(g, false)", s)
        self.assertNotIn("i < 16 && jego == 0", s)
        wys = float(re.search(r"VipButelkaWys = ([\d.]+)f", s).group(1))
        self.assertLess(wys, .42 - .012 - .05)                              # under the next glass shelf (42 cm apart)
        self.assertIn("go.transform.localScale = Vector3.one; go.transform.localPosition = at;", s)   # g: nominal metres

    def test_willa_sciana_wina(self):
        s = src("BraxChampionsWille.cs")
        self.assertIn('if (BraxChampionsAlkohol.Wzdluz(g, new Vector3(wx0 + .3f, sy, wz0 + .12f), new Vector3(wx0 + .3f, sy, wz1 - .12f), WinoButelkaWys, tag + " | ściana wina") > 0) continue;', s)
        self.assertLess(float(re.search(r"WinoButelkaWys = ([\d.]+)f", s).group(1)), .35 - .02)
        self.assertIn("g.localScale = Vector3.one * K;", s)                 # the villa's frame is scaled after it is built

    def test_hotel_lobby_bar(self):
        s = src("BraxChampionsHotelSobczakT03.cs")
        self.assertIn('BraxChampionsAlkohol.Wzdluz(podiumInside,new Vector3(-xw+.17f,yy+.04f,-16.3f),new Vector3(-xw+.17f,yy+.04f,-6.2f),LobbyBarButelkaWys,"HOTEL lobby bar");', s)
        self.assertLess(float(re.search(r"LobbyBarButelkaWys=([\d.]+)f", s).group(1)), .55 - .04 - .05)

    def test_jacht_salon_aut_cabana(self):
        j, a, v = src("BraxChampionsJachtWnetrze.cs"), src("BraxChampionsSalonAuto.cs"), src("BraxChampionsAquaparkVip.cs")
        self.assertIn('if (!BraxChampionsAlkohol.Zestaw(rzeczy, new Vector3(2.78f, F + .50f, -4.05f) * K, Vector3.forward, JachtButelkaWys * K, "JACHT salon | kredens"))', j)
        self.assertIn('if (BraxChampionsAlkohol.Zestaw(korzen, new Vector3(gx + .16f, gy, bz + .42f) * K, Vector3.right, SalonVipButelkaWys * K, "SALON AUTO salon VIP | bar")) continue;', a)
        self.assertIn('if (!BraxChampionsAlkohol.Butelka(models, (t + Vector3.up * .58f) * K, .33f * K, Cabanas, Cabanas * 47f, "AQUAPARK cabana VIP | kubełek z lodem"))', v)
        # these three builders place their props at nominal x K (R.Postaw / BraxChampionsModel.Postaw)
        rek = src("BraxChampionsRekwizyt.cs")
        self.assertIn("go.transform.localPosition = p * K;", rek)
        # what stood there stays as the fallback, right after the call
        self.assertIn('for (int i = 0; i < 4; i++) Model(R.Butelka(i), "wino",', j)
        self.assertIn('Model(R.Butelka(rzad + gr * 2 + k), "salon VIP: butelka", gx + k * .16f, gy, bz + .42f,', a)
        self.assertIn("m.Lathe(blackGloss, t + Vector3.up * .58f,", v)

    def test_bary_ktore_juz_mialy_jego(self):
        self.assertIn('BraxMiastoAssety.Model(OwnerPack,"bar_polki_butelki_windupbird")', src("BraxChampionsE1Premium.cs"))
        self.assertIn('"bar_butelki_helyeouka"', src("BraxChampionsE1Premium.cs"))
        self.assertIn('BraxMiastoAssety.Model("osiedle_wnetrza","bar_polki_butelki_windupbird")', src("BraxChampionsWiezowce.cs"))


class Blisko(unittest.TestCase):
    """Właściciel 8.12 21:09: "butelki możesz zrobić tak, że się wczytują, akurat jak się jest blisko przy nich, tak żeby się
    pokazały, a tamtych nie widać"; 21:11: "No, bo są 2 bary na przykład, tak?" - one shelf's bottles are one group drawn
    only within 12 m of Brax."""
    RT = (A.parent / "Mistrzowie/BraxChampionsBlisko.cs").read_text(encoding="utf-8")

    def test_kazde_wywolanie_to_grupa_z_bliska(self):
        self.assertIn("public const float BliskoZasieg = 12f, BliskoZapas = 2f;", ALK)
        self.assertEqual(ALK.count("Blisko(parent, miejsce)"), 3)                # Wzdluz, Zestaw, Butelka
        self.assertIn('var b = g.gameObject.AddComponent<BraxChampionsBlisko>(); b.zasieg = BliskoZasieg; b.zapas = BliskoZapas;', ALK)
        self.assertIn("g.SetParent(parent, false); g.localPosition = Vector3.zero; g.localRotation = Quaternion.identity; g.localScale = Vector3.one;", ALK)
        self.assertIn("g.GetComponent<BraxChampionsBlisko>().rendery = rs; Grup++;", ALK)
        self.assertIn("GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);", ALK)
        self.assertIn("if (m && !m.enableInstancing) { m.enableInstancing = true; EditorUtility.SetDirty(m); }", ALK)
        self.assertIn("#pragma multi_compile_instancing", (A.parent / "CityRebuild/Shaders/CityStaticPBR.shader").read_text(encoding="utf-8"))

    def test_puls_polka_po_polce(self):
        self.assertIn('var grupa = BraxChampionsAlkohol.Blisko(korzen, "PULS | bar, półka " + (++PolekButelek));', PULS)
        self.assertIn("var o = (GameObject)UnityEngine.Object.Instantiate(butelkiSrc, grupa, false);", PULS)
        self.assertIn("BraxChampionsAlkohol.NaBlisko(o);", PULS)
        self.assertIn("BraxChampionsAlkohol.Zamknij(grupa);", PULS)
        self.assertNotIn("Przygotuj(o, true, false);          // 8.12", PULS)
        # the two long bars stand at the hall's two side walls: PW plan units apart x Skala x K - far past 12 m + 2 m
        pw = float(re.search(r"PW = ([0-9.]+)f", PULS).group(1)); sk = float(re.search(r"Skala = ([0-9.]+)f;", PULS).group(1))
        self.assertGreater((pw - 2 * 1.2) * sk * 2.33 / 1.80, 14 * 4)

    def test_komponent(self):
        self.assertIn("public sealed class BraxChampionsBlisko : MonoBehaviour", self.RT)
        self.assertIn("Pokaz(false);                                   // hidden until the first look finds Brax near", self.RT)
        self.assertIn("if (!widac && d2 <= zasieg * zasieg) Pokaz(true);", self.RT)
        self.assertIn("else if (widac && d2 > (zasieg + zapas) * (zasieg + zapas)) Pokaz(false);", self.RT)
        self.assertIn("if (p == null) { if (!widac) Pokaz(true); return; }", self.RT)          # nobody to measure from: drawn
        self.assertIn("gracz = FindAnyObjectByType<BraxGymPlayer>();", self.RT)
        meta = (A.parent / "Mistrzowie/BraxChampionsBlisko.cs.meta").read_text(encoding="utf-8")
        self.assertRegex(meta, r"guid: [0-9a-f]{32}")
        # the hysteresis, walked: in at 12 m, out past 14 m
        widac, stany = False, []
        for d in (20, 13, 12, 13.5, 14.2, 12.5, 11):
            if not widac and d <= 12: widac = True
            elif widac and d > 14: widac = False
            stany.append(widac)
        self.assertEqual(stany, [False, False, True, True, False, False, True])


if __name__ == "__main__":
    unittest.main()
