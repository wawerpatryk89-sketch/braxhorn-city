"""MIASTO R1 — park przed Urzędem Miasta: prawdziwe drzewa 3D zamiast rysowanych kart.

8.12.2026, 22:50 właściciel: „te twoje drzewa to są do wywalenia… Daj tam jakieś inne drzewa, normalne, prawdziwe”;
23:01: „Chodziło o drzewa koło tego urzędu.”

Sprawdzane: karty drzew i krzewów zniknęły z siatki parku, w ich miejscach są punkty modeli 3D (drzewa z paczki
właściciela, krzewy z biblioteki), gra umie je postawić (i ma zamiennik 3D bez paczki), paczka rozpakowuje się w CI
bezpiecznie i nic z licencji Asset Store nie trafia jawnie do repo.
"""
import gzip
import io
import json
import struct
import subprocess
import sys
import tarfile
import tempfile
import unittest
from collections import Counter
from pathlib import Path

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path.insert(0, str(T)); sys.path.insert(0, str(T / "osiedle_bdg")); sys.path.insert(0, str(T / "rynek_bdg"))

KARTY = ("pz_ros_sliwa", "pz_ros_swierk", "pz_ros_cis", "pz_ros_tuja", "pz_ros_rodo", "pz_ros_jalowiec")


def siatki_bin(sciezka):
    d = gzip.open(sciezka, "rb").read()
    n, = struct.unpack_from("<i", d, 4); o = 8 + n
    ns, = struct.unpack_from("<i", d, o); o += 4
    wyn = []
    for _ in range(ns):
        nazwy = []
        for _k in range(2):
            l, = struct.unpack_from("<i", d, o); o += 4
            nazwy.append(d[o:o + l].decode("utf-8")); o += l
        nv, ni = struct.unpack_from("<ii", d, o); o += 8 + nv * 56 + ni * 4
        wyn.append((nazwy[0], nazwy[1], nv))
    return wyn


class ParkUrzeduBezKart(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.siatki = siatki_bin(T / "rynek_bdg/gen/rynek.bin")
        cls.punkty = json.loads((T / "rynek_bdg/gen/rynek_punkty.json").read_text(encoding="utf-8"))

    def test_kart_drzew_nie_ma_w_parku(self):
        park = [(g, m) for g, m, nv in self.siatki if g.split("#")[0] == "zachod_park" and nv > 0]
        self.assertTrue(park, "park przed urzędem jest w siatce")
        for g, m in park:
            self.assertNotIn(m, KARTY, "rysowana karta rośliny w parku urzędu")
            self.assertNotEqual(m, "pz_kora", "pień z rury od karty")
        # w kodzie generatora drzewo() nie woła już kart dla drzew i krzewów
        src = (T / "rynek_bdg/pierzeja_zach.py").read_text(encoding="utf-8")
        a = src.index("def drzewo(S, g, rodzaj"); b = src.index("def murek(")
        cialo = src[a:b]
        for k in KARTY: self.assertNotIn('"' + k + '"', cialo)
        self.assertIn('ROSLINY_3D = {"sliwa": "wl_brzoza", "swierk": "wl_swierk", "cis": "wl_cis", "tuja": "wl_tuja", "rodo": "krzew_rodo", "jalowiec": "krzew_niski"}', src)

    def test_punkty_drzew_3d(self):
        dr = self.punkty["drzewa"]
        nowe = [p for p in dr if str(p[2]).startswith(("wl_", "krzew_"))]
        typy = Counter(p[2] for p in nowe)
        # sadzonki z planu parku (IMG_2716, 2720–2734), które leżą w ogrodach: 7 śliw → brzozy (po jednej dużej w kępie),
        # 3 świerki, cis, tuja; 2 kępy rododendronów po 3 krzewy; jałowce (kępy i szpaler alejki) po 3 niskie krzewy
        self.assertEqual(typy["wl_brzoza"] + typy["wl_brzoza_duza"], 7, typy)
        self.assertEqual(typy["wl_brzoza_duza"], 2); self.assertEqual(typy["wl_brzoza"], 5)
        self.assertEqual((typy["wl_swierk"], typy["wl_cis"]), (3, 1), typy); self.assertGreaterEqual(typy["wl_tuja"], 1)
        self.assertEqual(typy["krzew_rodo"], 6, typy)
        self.assertTrue(typy["krzew_niski"] >= 12 and typy["krzew_niski"] % 3 == 0, typy)
        for p in nowe:
            self.assertEqual(len(p), 6, p)                                   # x, z, typ, y0, wysokość, szerokość
            x, z, typ, y0, h, szer = p
            self.assertTrue(-256 < x < -216 and -282 < z < -214, p)          # park przed urzędem (zachód Rynku)
            self.assertAlmostEqual(y0, .12)
            zakres = {"wl_brzoza": (6, 8), "wl_brzoza_duza": (10, 11), "wl_swierk": (8, 10), "wl_tuja": (4.5, 6), "wl_cis": (6, 7),
                      "krzew_rodo": (1.7, 2.9), "krzew_niski": (.8, 1.7)}[typ]
            self.assertTrue(zakres[0] <= h <= zakres[1], p)
            self.assertEqual(szer, {"wl_tuja": .6, "wl_cis": 1.6}.get(typ, 1.0))
        # reszta drzew Starego Miasta bez zmian (te same typy co przed 8.12)
        stare = Counter(p[2] for p in dr if not str(p[2]).startswith(("wl_", "krzew_")))
        self.assertEqual(set(stare), {"srednie", "duze", "iglaste", "mlode"})
        # 9.12: jezdnie z korytarza między domami (drogi_korytarz.py) zmieniają pasy chodników — liczba drzew ulicznych ±
        self.assertTrue(170 <= sum(stare.values()) <= 195, sum(stare.values()))
        # punkty z wysokością nie tracą pól przy zapisie (rynek.py obcinał wpisy do 4 pól)
        self.assertIn('punkty["drzewa"] = [list(p_) if len(p_) > 3 else', (T / "rynek_bdg/rynek.py").read_text(encoding="utf-8"))

    def test_gra_stawia_modele_3d(self):
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertIn('bool zPunktu = typ.StartsWith("wl_", StringComparison.Ordinal);', cs)
        self.assertIn("var d = BraxR1DrzewaWlasciciela.Posadz(root, typWl, pos, hWl, yaw, szer);", cs)
        # bez paczki: model 3D z biblioteki, nie karta
        self.assertIn('if (zPunktu) typ = BraxR1DrzewaWlasciciela.ToBrzoza(typ) ? "mlode" : "iglaste";', cs)
        # 8.12, 23:49 („Drzewa mają być realistyczne… realne, proste”): każde drzewo z punktów to model właściciela,
        # dawne (korona z kart-gałązek) tylko jako zamiennik bez paczki
        self.assertIn("string typWl = zPunktu ? typ : BraxR1DrzewaWlasciciela.Zamiast(typ, licz);", cs)
        dw0 = (R / "unity-city/Assets/Editor/Claude/Region/BraxR1DrzewaWlasciciela.cs").read_text(encoding="utf-8")
        for t, wl in (("duze", '"wl_brzoza_duza"'), ("srednie", '"wl_brzoza"'), ("mlode", '"wl_brzoza"'), ("iglaste", '(nr & 1) == 0 ? "wl_swierk_wysoki" : "wl_swierk"')):
            self.assertIn('case "%s": return %s;' % (t, wl), dw0)
        self.assertIn('typ == "duze" ? 13f : typ == "srednie" ? 9f : typ == "mlode" ? 5.5f', dw0)
        self.assertIn('BraxRegion.Model("shrub_03", "shrub_01", "park_shrub")', cs); self.assertIn('BraxRegion.Model("shrub_02", "shrub_04", "park_shrub")', cs)
        self.assertIn("BraxR1DrzewaWlasciciela.Sprzataj();", cs)
        self.assertIn("float h = hPole > 0f ? hPole :", cs)
        dw = (R / "unity-city/Assets/Editor/Claude/Region/BraxR1DrzewaWlasciciela.cs").read_text(encoding="utf-8")
        for t, plik in (("wl_swierk", "PF Conifer Medium BOTD"), ("wl_tuja", "PF Conifer Small BOTD"), ("wl_cis", "PF Conifer Medium BOTD"),
                        ("wl_brzoza", "birch_medium_001"), ("wl_brzoza_duza", "birch_big_002")):
            self.assertIn('case "%s": return "%s";' % (t, plik), dw)
        self.assertIn('public const string Katalog = "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/";', dw)
        self.assertIn('public const string BrzozyKatalog = "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/";', dw)
        self.assertIn('public static int OdPoziomu(string plik) => plik == "birch_big_002" ? 2 : 0;', dw)     # duża brzoza od 19 tys. trójkątów
        self.assertIn("BraxBydgoszcz.ZakopanieDrzewa", dw)                                                 # pień 25 cm w gruncie
        self.assertIn("GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);", dw)
        self.assertIn("if (kv.Value && !EditorUtility.IsPersistent(kv.Value)) Object.DestroyImmediate(kv.Value);", dw)
        sh = (R / "unity-city/Assets/Claude/Shaders/R1Drzewo.shader").read_text(encoding="utf-8")
        self.assertIn('Shader "Braxhorn/R1Drzewo"', sh); self.assertIn("Cull Off", sh); self.assertIn("alphatest:_Cutoff addshadow", sh)
        self.assertIn('public const string ShaderDrzewa = "Braxhorn/R1Drzewo";', dw)
        # ścieżki w C# = ścieżki wymagane po rozpakowaniu paczki
        import r1_drzewa_wlasciciela as D
        self.assertTrue(any(w.endswith("Prefabs/PF Conifer Medium BOTD.prefab") for w in D.WYMAGANE))
        self.assertTrue(any(w.endswith("birch_medium_001/birch_medium_001.fbx") for w in D.WYMAGANE))


def _unitypackage(sciezka, wpisy, dodatki=()):
    """wpisy: [(guid, pathname, treść albo None dla folderu)]; dodatki: surowe (nazwa, TarInfo-typ, cel/treść)."""
    with tarfile.open(sciezka, "w:gz") as t:
        def plik(nazwa, dane):
            i = tarfile.TarInfo(nazwa); i.size = len(dane); t.addfile(i, io.BytesIO(dane))
        for guid, pathname, tresc in wpisy:
            plik(guid + "/pathname", pathname.encode("utf-8"))
            plik(guid + "/asset.meta", ("guid: " + guid + "\n").encode())
            if tresc is not None: plik(guid + "/asset", tresc)
        for nazwa, typ, cel in dodatki:
            i = tarfile.TarInfo(nazwa)
            if typ == "sym": i.type = tarfile.SYMTYPE; i.linkname = cel; t.addfile(i)
            else: i.size = len(cel); t.addfile(i, io.BytesIO(cel))


class PaczkaDrzew(unittest.TestCase):
    def test_rozpakowanie_bezpieczne_i_wybiorcze(self):
        import r1_drzewa_wlasciciela as D
        g = lambda n: "%032x" % n
        with tempfile.TemporaryDirectory() as tmp:
            tmp = Path(tmp); cel = tmp / "unity"
            _unitypackage(tmp / "a.unitypackage", [
                (g(1), "Assets/Forst", None),
                (g(2), "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer Medium BOTD.prefab", b"prefab"),
                (g(3), "Assets/Forst/CTI Runtime Components/CTI Runtime Components BIRP/Scripts/CTI_CustomWind.cs", b"class X{}"),
                (g(4), "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Demo/Demo.unity", b"scene"),
                (g(5), "Assets/Forst/Conifers [BOTD]/Conifers_URP.unitypackage", b"zagn"),
                (g(6), "Assets/Forst/CTI Runtime Components/CTI Runtime Components BIRP/Shaders/CTI_Internal-DeferredShading.shader", b"sh"),
                (g(7), "Assets/../../wyjscie.txt", b"zle"),
                (g(8), "/etc/zle", b"zle"),
                (g(9), "ProjectSettings/ProjectSettings.asset", b"zle"),
                (g(10), "Assets/Forst/CTI Runtime Components/CTI Runtime Components BIRP/Shaders/CTI_LOD_Leaves_301.shader", b"shader"),
            ], dodatki=[("../ucieczka", "plik", b"zle"), (g(11) + "/asset", "sym", "/etc/passwd"), ("abc/asset", "plik", b"zle")])
            pl, fo, pom = D.wypakuj_unitypackage(tmp / "a.unitypackage", cel, pomin=D.POMIN_IGLAKI)
            jest = sorted(str(p.relative_to(cel)) for p in cel.rglob("*") if p.is_file())
            self.assertEqual(jest, [
                "Assets/Forst.meta",
                "Assets/Forst/CTI Runtime Components/CTI Runtime Components BIRP/Shaders/CTI_LOD_Leaves_301.shader",
                "Assets/Forst/CTI Runtime Components/CTI Runtime Components BIRP/Shaders/CTI_LOD_Leaves_301.shader.meta",
                "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer Medium BOTD.prefab",
                "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer Medium BOTD.prefab.meta"])
            self.assertEqual((pl, fo), (2, 1)); self.assertGreaterEqual(pom, 6)
            self.assertFalse((tmp / "wyjscie.txt").exists()); self.assertFalse((tmp / "ucieczka").exists())
            # R3DWorks: tylko drzewa i trzcina, bez materiałów URP i skryptów
            _unitypackage(tmp / "b.unitypackage", [
                (g(21), "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/birch_medium_001/birch_medium_001.fbx", b"fbx"),
                (g(22), "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/birch_medium_001/birch_medium_001.fbm/birch_medium_001_Color.png", b"png"),
                (g(23), "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/birch_medium_001/birch_medium_001.fbm/birch_medium_001_Mat.mat", b"mat"),
                (g(24), "Assets/R3DWorks/Free/URP_RiversidePlants/Shaders/R3DWindyTree.shadergraph", b"sg"),
                (g(25), "Assets/R3DWorks/Free/URP_RiversidePlants/Settings/URP_RiversideRenderPipelineAsset.asset", b"urp"),
                (g(26), "Assets/R3DWorks/Free/URP_RiversidePlants/Plants/fbx/CommonReed.fbx", b"fbx"),
                (g(27), "Assets/R3DWorks/Free/URP_RiversidePlants/Plants/fbx/DandelionOnlyLeaves.fbx", b"fbx"),
                (g(28), "Assets/TutorialInfo/Readme.cs", b"cs"),
            ])
            cel2 = tmp / "unity2"
            D.wypakuj_unitypackage(tmp / "b.unitypackage", cel2, pomin=D.POMIN_R3D, tylko=D.BIERZ_R3D)
            jest = sorted(str(p.relative_to(cel2)) for p in cel2.rglob("*") if p.is_file() and not p.name.endswith(".meta"))
            self.assertEqual(jest, [
                "Assets/R3DWorks/Free/URP_RiversidePlants/Plants/fbx/CommonReed.fbx",
                "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/birch_medium_001/birch_medium_001.fbm/birch_medium_001_Color.png",
                "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/birch_medium_001/birch_medium_001.fbx"])

    def test_sciezki(self):
        import r1_drzewa_wlasciciela as D
        for zla in ("", "/Assets/x", "Assets", "Assets/../x", "..\\x", "Assets\\x", "Library/x", "Assets/./x", "Assets/a\nb"):
            self.assertFalse(D.bezpieczna(zla), zla)
        self.assertTrue(D.bezpieczna("Assets/Forst/Conifers [BOTD]/Sources/Conifer Tall/SM Conifer Tall LOD0.asset"))
        # shadery CTI, które podmieniają wbudowane shadery Unity, nie wchodzą do projektu
        for p in ("Assets/Forst/CTI Runtime Components/CTI Runtime Components BIRP/Resources/CTI_Internal-DeferredShading.shader",
                  "Assets/Forst/CTI Runtime Components/CTI Runtime Components BIRP/Resources/CTI_Camera-DepthNormalTexture.shader",
                  "Assets/Forst/CTI Runtime Components/CTI Runtime Components BIRP/Shaders/CTI_Debug.shader"):
            self.assertFalse(D.bierz(p, D.POMIN_IGLAKI), p)

    def test_bez_klucza_build_idzie_dalej(self):
        r = subprocess.run([sys.executable, str(T / "r1_drzewa_wlasciciela.py")], capture_output=True, text=True, env={"PATH": "/usr/bin:/bin"})
        self.assertEqual(r.returncode, 0, r.stderr)
        self.assertIn("BRAXHORN_R1_DRZEWA brak KLUCZA", r.stdout)
        self.assertFalse((R / "unity-city/Assets/Forst").exists()); self.assertFalse((R / "unity-city/Assets/R3DWorks").exists())

    def test_paczka_i_repo(self):
        pk = R / "unity-city/Prywatne/braxhorn-assetstore-roslinnosc-01"
        man = json.loads((pk / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(sorted(k for k in man["pliki"] if k.endswith(".unitypackage")),
                         ["drzewa_Forst_Conifers_BOTD.unitypackage", "r3d_R3DWorks_Free_Riverside_Plants.unitypackage"])
        # części paczki: na dysku albo w indeksie gita (szybkie testy CI pobierają repo bez plików .cms — repo_pliki.w_repo)
        from repo_pliki import w_repo
        for cz in man["czesci"]: self.assertTrue(w_repo(pk / cz["name"]), cz["name"])
        # klucz do paczki: ten sam zaszyfrowany plik co w pozostałych paczkach (jeden certyfikat odbiorcy)
        wzor = R / "unity-city/Prywatne/braxhorn-sklep-banery-r1-01"
        self.assertEqual((pk / "recipient.pem.enc").read_bytes(), (wzor / "recipient.pem.enc").read_bytes())
        self.assertEqual((pk / "recipient.crt").read_bytes(), (wzor / "recipient.crt").read_bytes())
        # licencja Asset Store: nic jawnego w repo
        gi = (R / ".gitignore").read_text(encoding="utf-8")
        for w in ("unity-city/Assets/Forst/", "unity-city/Assets/Forst.meta", "unity-city/Assets/R3DWorks/", "unity-city/Assets/R3DWorks.meta"):
            self.assertIn(w + "\n", gi)
        w_gicie = subprocess.run(["git", "-C", str(R), "ls-files", "unity-city/Assets/Forst", "unity-city/Assets/R3DWorks"], capture_output=True, text=True).stdout
        self.assertEqual(w_gicie.strip(), "")
        jawne = subprocess.run(["git", "-C", str(R), "ls-files", "*.unitypackage", "*.fbm/*"], capture_output=True, text=True).stdout
        self.assertEqual(jawne.strip(), "")

    def test_krok_ci(self):
        import re
        txt = (R / ".github/workflows/claude-region-build.yml").read_text(encoding="utf-8")
        # build tylko ręcznie — krok niczego nie wyzwala
        naglowek = txt.split("\njobs:\n", 1)[0]
        self.assertRegex(naglowek, r"(?m)^'?on'?:\n  workflow_dispatch:")
        self.assertNotRegex(naglowek, r"(?m)^  (push|pull_request|pull_request_target|schedule|workflow_run|repository_dispatch):")
        cz = re.split(r"(?m)^  ([A-Za-z0-9_-]+):\n", txt.split("\njobs:\n", 1)[1])
        jobs = dict(zip(cz[1::2], cz[2::2]))
        krok = "      run: python3 unity-tools/claude/r1_drzewa_wlasciciela.py\n"
        for job in ("combined-unity6", "android-apk", "scene-only-unity6"):
            cialo = jobs[job]
            self.assertEqual(cialo.count(krok), 1, job)
            i = cialo.index(krok)
            self.assertIn("      env:\n        KLUCZ: ${{ secrets.BRAXHORN_KEYSTORE_PASS }}\n", cialo[i - 120:i])
            self.assertLess(i, cialo.index("rejon_buildu.py"), job)             # przed kluczem rejonu i przed Unity
        for job, cialo in jobs.items():
            if job not in ("combined-unity6", "android-apk", "scene-only-unity6"): self.assertNotIn(krok, cialo)

if __name__ == "__main__":
    unittest.main()
