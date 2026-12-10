"""MIASTO R1 — żużel: koła do motorów właściciela, numery, park maszyn; linoskoczek większy.

8.12.2026, 23:49 właściciel: „Trzeba dorobić koła do nich, profesjonalne, z prawdziwych tekstur, z dużym bieżnikiem… każdy ma
swój numerek… Z przodu robisz mu numerek”; 23:50: „po 30 000 trójkątów ma każda rzecz i tak ma być… Zachowujemy 4K na
komputer, a 2K wchodzi do gry… na telefon”; 9.12, 00:00: „4 motory starczą, a ten złoty kask to nie dawaj go”; 00:03:
„motory mają być… zapełnione w parku maszyn i numerację im porobić z przodu… w żużlu bez hamulca jeżdżą”;
00:06: „ten posąg… co wisi, to trochę większego bym zrobił”.
"""
import io
import math
import json
import struct
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
Z = R / "unity-city/Assets/Source/Claude/Zuzel"
sys.path.insert(0, str(T)); sys.path.insert(0, str(T / "zuzel")); sys.path.insert(0, str(T / "osiedle_bdg"))


def glb_json(p):
    d = Path(p).read_bytes(); jl = struct.unpack_from("<I", d, 12)[0]
    return json.loads(d[20:20 + jl]), d[20 + jl + 8:]


class Kola(unittest.TestCase):
    def test_wymiary_jak_w_zuzlu(self):
        import kola as K
        Bf, Rf, wf = K.kolo(False); Br, Rr, wr = K.kolo(True); s = K.SKALA_DO_MODELI
        # przód 2.75-23, tył 3.75-19 (opona żużlowa), ×0,96 żeby koło mieściło się pod błotnikiem modeli
        self.assertAlmostEqual(Rf, (23 * .0254 / 2 + 2.75 * .0254) * s, places=4); self.assertAlmostEqual(Rr, (19 * .0254 / 2 + 3.75 * .0254) * s, places=4)
        self.assertAlmostEqual(wf, 2.75 * .0254 * s, places=4); self.assertAlmostEqual(wr, 3.75 * .0254 * s, places=4)
        self.assertGreater(Rf, Rr); self.assertGreater(wr, wf)                         # przednie większe i węższe od tylnego
        for B in (Bf, Br):
            self.assertTrue(4000 < B.trojkatow() < 9000, B.trojkatow())
            self.assertTrue({"guma", "obrecz", "piasta", "szprychy"} <= set(B.cz))
            for m, c in B.cz.items():                                                # przód każdego trójkąta zgodny z normalnymi
                v = np.array(c["v"]); n = np.array(c["n"]); t = np.array(c["i"]).reshape(-1, 3)
                g = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); sn = n[t[:, 0]] + n[t[:, 1]] + n[t[:, 2]]
                self.assertEqual(int(((g * sn).sum(1) <= 0).sum()), 0, m)
        # zębatka napędu tylko z tyłu, po prawej stronie motoru (−Z koła); żadnych hamulców
        self.assertIn("zebatka", Br.cz); self.assertNotIn("zebatka", Bf.cz)
        self.assertLess(float(np.array(Br.cz["zebatka"]["v"])[:, 2].max()), 0)
        for B in (Bf, Br): self.assertFalse(any("hamul" in m or "tarcza_h" in m for m in B.cz))
        # duży bieżnik: klocki wystają 1 cm z tyłu (0,6 cm z przodu) ponad koronę opony
        guma = np.array(Br.cz["guma"]["v"]); r = np.hypot(guma[:, 0], guma[:, 1])
        self.assertAlmostEqual(float(r.max()), Rr, places=3)
        src = (T / "zuzel/kola.py").read_text(encoding="utf-8")
        self.assertIn("if tyl: d_obr, szer, n_rz, wys_kl = 19 * CAL, 3.75 * CAL, 46, .010", src)

    def test_tekstury_ze_skanow(self):
        import kola as K
        self.assertEqual({v[0] for v in K.MATERIALY.values()}, {"rubber_tiles", "metal_plate_02", "metal_plate_02_jasny"})
        fr = (T / "fetch_region.py").read_text(encoding="utf-8")
        for skan in ("rubber_tiles", "metal_plate_02"): self.assertIn('"' + skan + '"', fr)
        # UV opony mieszczą się w jednej gumowej płycie skanu (bez spoin płyt na oponie)
        B, _, _ = K.kolo(True); uv = np.array(B.cz["guma"]["uv"]); u0, u1, v0, v1 = K.UV_GUMA
        self.assertTrue(uv[:, 0].min() >= u0 - 1e-6 and uv[:, 0].max() <= u1 + 1e-6 and uv[:, 1].min() >= v0 - 1e-6 and uv[:, 1].max() <= v1 + 1e-6)

    def test_pliki_kol_w_repo(self):
        ust = json.loads((Z / "zuzel_ustawienie.json").read_text(encoding="utf-8"))
        self.assertEqual(ust["druzyny"], ["czerwony", "niebieski", "zielony", "zolty"])
        self.assertEqual(ust["kola"]["przod"]["opona"], "2.75-23"); self.assertEqual(ust["kola"]["tyl"]["opona"], "3.75-19")
        numery = []
        for kol in ust["druzyny"]:
            j, b = glb_json(Z / ("zuzel_kola_%s.glb" % kol))
            self.assertEqual(sorted(n["name"] for n in j["nodes"]), ["kolo_przod", "kolo_tyl", "os_skretu", "tablica_numer"])     # tylko moje części, bez modelu właściciela
            self.assertTrue(all("matrix" in n for n in j["nodes"]))
            self.assertLess((Z / ("zuzel_kola_%s.glb" % kol)).stat().st_size, 3_500_000)
            m = ust["motory"][kol]; numery += m["numery"]
            self.assertEqual(len(m["numery"]), 5)
            # 9.12: przód wyprostowany — przednie koło na wprost; w modelu Meshy kierownica była skręcona ok. 60°, widelec 35–50°
            self.assertTrue(abs(m["skret_stopnie"]) < .5 and 4 < m["pochylenie_stopnie"] < 7, m)
            self.assertTrue(-70 < m["skret_w_modelu_stopnie"]["kierownica"] < -50 and -55 < m["skret_w_modelu_stopnie"]["widelec"] < -30, m)
            os_ = np.array(m["os_skretu"]); self.assertTrue(15 < math.degrees(math.acos(os_[1])) < 25, os_)   # główka pochylona jak w motocyklu
            self.assertLess(abs(m["tablica"][2] - m["os_przod"][2]), .01)                                          # tabliczka na środku przodu
            # przednie koło między goleniami widelca (z przodu, nisko), tylne przy końcu wahacza
            self.assertTrue(m["os_przod"][0] < -.6 and m["os_tyl"][0] > .75 and m["os_przod"][1] < -.3)
            self.assertNotEqual(m["kask"], "zloty")
        self.assertEqual(sorted(numery), list(range(1, 21)))
        self.assertEqual(ust["motory"]["zolty"]["kask"], "pomaranczowy")                # żółtego kasku nie ma; złoty poszedł do Miasta Mistrzów
        obrazy = [(Z / "numery" / ("nr_%02d.png" % n)).read_bytes() for n in range(1, 21)]
        self.assertEqual(len(set(obrazy)), 20)
        from PIL import Image
        self.assertEqual(Image.open(io.BytesIO(obrazy[6])).size, (512, 396))
        # jawnie w repo tylko moje koła, numery i liczby — żadnego modelu właściciela
        jawne = subprocess.run(["git", "-C", str(R), "ls-files", "unity-city/Assets/Source/Claude/Zuzel"], capture_output=True, text=True).stdout.split()
        self.assertTrue(jawne); self.assertFalse([f for f in jawne if "motor_" in f or "kask_" in f or "Meshy" in f])


class Wlasciciela(unittest.TestCase):
    def test_wersja_2k_nie_zmienia_siatki(self):
        import motory as M
        from PIL import Image
        with tempfile.TemporaryDirectory() as tmp:
            tmp = Path(tmp)
            o = io.BytesIO(); Image.new("RGB", (4096, 4096), (200, 30, 30)).save(o, "PNG"); png = o.getvalue()
            v = np.array([[0, 0, 0], [1, 0, 0], [0, 1, 0]], "<f4").tobytes(); i = np.array([0, 1, 2], "<u4").tobytes()
            buf = v + i + png
            j = {"asset": {"version": "2.0"}, "buffers": [{"byteLength": len(buf)}],
                 "bufferViews": [{"buffer": 0, "byteOffset": 0, "byteLength": len(v)}, {"buffer": 0, "byteOffset": len(v), "byteLength": len(i)},
                                 {"buffer": 0, "byteOffset": len(v) + len(i), "byteLength": len(png)}],
                 "accessors": [{"bufferView": 0, "componentType": 5126, "count": 3, "type": "VEC3"}, {"bufferView": 1, "componentType": 5125, "count": 3, "type": "SCALAR"}],
                 "meshes": [{"primitives": [{"attributes": {"POSITION": 0}, "indices": 1}]}], "images": [{"bufferView": 2, "mimeType": "image/png"}]}
            js = json.dumps(j).encode(); js += b" " * (-len(js) % 4); bb = buf + b"\x00" * (-len(buf) % 4)
            (tmp / "a.glb").write_bytes(struct.pack("<4sII", b"glTF", 2, 28 + len(js) + len(bb)) + struct.pack("<I4s", len(js), b"JSON") + js + struct.pack("<I4s", len(bb), b"BIN\x00") + bb)
            self.assertEqual(M.glb_2k(tmp / "a.glb", tmp / "b.glb"), 1)
            j2, b2 = glb_json(tmp / "b.glb")
            w = lambda k: bytes(b2[j2["bufferViews"][k]["byteOffset"]:j2["bufferViews"][k]["byteOffset"] + j2["bufferViews"][k]["byteLength"]])
            self.assertEqual(w(0), v); self.assertEqual(w(1), i)                         # siatka bajt w bajt ta sama
            self.assertEqual(Image.open(io.BytesIO(w(2))).size, (2048, 2048))
            self.assertEqual(j2["meshes"], j["meshes"]); self.assertEqual(j2["accessors"], j["accessors"])

    def test_paczka_prywatna(self):
        from repo_pliki import w_repo
        pk = R / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-zuzel-01"
        man = json.loads((pk / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(man["target"], "bydgoszcz_zuzel")
        do_gry = sorted(f for f in man["files"] if f.startswith("bydgoszcz_zuzel/") and f.endswith(".glb"))
        self.assertEqual(do_gry, ["bydgoszcz_zuzel/kask_czerwony.glb", "bydgoszcz_zuzel/kask_niebieski.glb", "bydgoszcz_zuzel/kask_pomaranczowy.glb", "bydgoszcz_zuzel/kask_zielony.glb",
                                  "bydgoszcz_zuzel/motor_czerwony.glb", "bydgoszcz_zuzel/motor_niebieski.glb", "bydgoszcz_zuzel/motor_zielony.glb", "bydgoszcz_zuzel/motor_zolty.glb"])
        oryg = [f for f in man["files"] if f.startswith("oryginal/") and f.endswith(".glb")]
        self.assertEqual(len(oryg), 8)                                                   # 4K zostaje (na komputer)
        self.assertFalse([f for f in man["files"] if "Golden" in f or "Racing_Bike_20261206" in f])   # złoty kask i piąty motor nie wchodzą
        for cz in man["parts"]: self.assertTrue(w_repo(pk / cz["name"]), cz["name"])
        self.assertTrue(w_repo(pk / "recipient.crt") and w_repo(pk / "recipient.pem.enc"))
        # złoty kask: osobna paczka dla Miasta Mistrzów
        zl = json.loads((R / "unity-city/Prywatne/braxhorn-mistrzowie-kask-zloty-01/manifest.json").read_text(encoding="utf-8"))
        self.assertTrue(any("Golden_Bull_Rider" in f for f in zl["files"]))
        jawne = subprocess.run(["git", "-C", str(R), "ls-files", "*Meshy_AI*", "unity-city/Assets/Source/Prywatne"], capture_output=True, text=True).stdout
        self.assertEqual(jawne.strip(), "")


class ParkMaszyn(unittest.TestCase):
    def test_motory_w_boksach(self):
        p = json.loads((T / "osiedle_bdg/gen/osiedle_punkty.json").read_text(encoding="utf-8"))
        m = p["zuzel_motory"]; ust = json.loads((Z / "zuzel_ustawienie.json").read_text(encoding="utf-8"))
        self.assertEqual(len(m), 20)                                                     # 20 otwartych boksów = 4 drużyny × (4 + rezerwowy)
        self.assertEqual([w[5] for w in m], [k for k in ust["druzyny"] for _ in range(5)])
        self.assertEqual(sorted(w[6] for w in m), list(range(1, 21)))
        for k in ust["druzyny"]: self.assertEqual([w[6] for w in m if w[5] == k], ust["motory"][k]["numery"])
        xy = np.array([[w[0], w[1]] for w in m]); kier = np.array([[w[2], w[3]] for w in m])
        self.assertTrue(np.allclose(np.hypot(kier[:, 0], kier[:, 1]), 1, atol=1e-3))
        odl = np.hypot(*(xy[1:] - xy[:-1]).T)
        self.assertTrue((odl > 3.3).all() and (odl < 7.0).all(), odl.round(2).tolist())   # boks 3,4 m; zamknięte boksy pomijane
        self.assertEqual(list(p)[-4:], ["zuzel_motory", "zuzel_tor", "zuzel_kaski", "glosniki"])     # na końcu pliku (parsery C# czytają listy po kluczu; 10.12: kolumny na masztach)
        import stadion
        self.assertEqual(stadion.zuzel_numery(3), [13, 14, 15, 16, 20])

    def test_kaski_na_stolach(self):
        p = json.loads((T / "osiedle_bdg/gen/osiedle_punkty.json").read_text(encoding="utf-8"))
        k, m = p["zuzel_kaski"], p["zuzel_motory"]; ust = json.loads((Z / "zuzel_ustawienie.json").read_text(encoding="utf-8"))
        self.assertEqual(len(k), 20)                                                     # kask każdego zawodnika w jego boksie
        for kask, motor in zip(k, m):
            self.assertEqual(kask[5], ust["motory"][motor[5]]["kask"])                   # kolor drużyny (żółci mają pomarańczowy)
            self.assertNotEqual(kask[5], "zloty"); self.assertEqual(kask[4], .91)        # na blacie stołu
            self.assertTrue(1.5 < np.hypot(kask[0] - motor[0], kask[1] - motor[1]) < 4.0)   # stół w głębi boksu, motor bliżej bramy
            self.assertEqual(kask[2:4], motor[2:4])                                      # daszkiem do placu, jak motor
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxR1Zuzel.cs").read_text(encoding="utf-8")
        self.assertIn('var model = BraxMiastoAssety.Model(Paczka, "kask_" + kolor);', cs)
        self.assertIn("public const float KaskDlugosc = .36f;", cs); self.assertIn("o.transform.localScale *= KaskDlugosc * K / naj;", cs)
        self.assertIn("blat.y - b.min.y", cs)                                            # spodem na blacie, bez względu na punkt zerowy modelu
        # każdy motor i kask ma własny zasięg rysowania (20 motorów po ok. 43 tys. trójkątów nie rysuje się z całego stadionu)
        self.assertIn("Zasieg(vg, .03f);", cs); self.assertIn("Zasieg(o, .012f);", cs)
        b = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertIn('Bezpiecznie(przedrostek + " żużel kaski", () => BraxR1Zuzel.Kaski(root, Swiat, punkty));', b)
        self.assertIn('if (!g || g.name.StartsWith("teren") || g.GetComponent<LODGroup>()', b)   # Zasiegi pomija obiekty z własnym LODGroup

    def test_gra_sklada_motor(self):
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxR1Zuzel.cs").read_text(encoding="utf-8")
        self.assertIn('public const string Paczka = "bydgoszcz_zuzel";', cs); self.assertIn('public const string Katalog = "Assets/Source/Claude/Zuzel/";', cs)
        self.assertIn('BraxMiastoAssety.Model(Paczka, "motor_" + kolor)', cs); self.assertIn('Katalog + "zuzel_kola_" + kolor + ".glb"', cs)
        # oba koła na posadzce: różnica wysokości środków = różnica promieni
        self.assertIn("float sin = Mathf.Clamp((rp - rt) / d.magnitude, -.5f, .5f);", cs)
        self.assertIn("Quaternion q1 = Quaternion.FromToRotation(d.normalized, cel);", cs)
        self.assertIn('Katalog + "numery/nr_" + numer.ToString("00") + ".png"', cs)
        self.assertIn('Znajdz(k.transform, "tablica_numer")', cs)
        # każdy motor jest pojazdem gracza w trybie żużlowym; siodło i uchwyty z pomiaru czterech modeli (rozrzut do 8 cm)
        self.assertIn("v.lad = true; v.zuzel = true; v.zuzelNumer = numer; v.zuzelKolor = kolor;", cs)
        self.assertIn("v.stopka = 0f;", cs); self.assertIn("g.transform.SetParent(vg.transform, true);", cs)
        import re
        wek = lambda n: [float(x) for x in re.search(n + r" = new Vector3\(([^)]*)\)", cs).group(1).replace("f", "").split(",")]
        ust_ = json.loads((Z / "zuzel_ustawienie.json").read_text(encoding="utf-8"))
        for nazwa_cs, klucz in (("Siodlo", "siodlo"), ("UchwytPrawy", "uchwyt_prawy"), ("UchwytLewy", "uchwyt_lewy")):
            x, y, z = wek(nazwa_cs)                                                   # C#: [w prawo, w górę, do przodu]
            for kol_, m_ in ust_["motory"].items():
                f_, u_, r_ = m_["jezdziec"][klucz]                                   # pomiar: [do przodu, w górę, w prawo]
                self.assertLess(max(abs(x - r_), abs(y - u_), abs(z - f_)), .08, (nazwa_cs, kol_))
        self.assertGreater(wek("UchwytPrawy")[0], 0); self.assertLess(wek("UchwytLewy")[0], 0)
        b = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertIn('Bezpiecznie(przedrostek + " żużel", () => BraxR1Zuzel.Postaw(root, Swiat, punkty));', b)
        # ta sama matematyka w liczbach: motor z pliku ustawień staje na obu kołach
        ust = json.loads((Z / "zuzel_ustawienie.json").read_text(encoding="utf-8"))
        for kol, m in ust["motory"].items():
            cp, ct = np.array(m["os_przod"]), np.array(m["os_tyl"]); rp, rt = m["promien_przod"], m["promien_tyl"]
            d = cp - ct; s = (rp - rt) / np.linalg.norm(d)
            dp = np.array([d[0], 0, d[2]]); cel = dp / np.linalg.norm(dp) * np.sqrt(1 - s * s) + np.array([0, s, 0])
            self.assertAlmostEqual(float(cel[1] * np.linalg.norm(d)), rp - rt, places=6)


class Linoskoczek(unittest.TestCase):
    def test_wiekszy(self):
        p = json.loads((T / "rynek_bdg/gen/rynek_punkty.json").read_text(encoding="utf-8"))
        l = [m for m in p["modele"] if m[1] == "linoskoczek"]
        self.assertEqual(len(l), 1); self.assertEqual(len(l[0]), 8); self.assertEqual(l[0][7], 1.6)
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertIn("float skalaM = pola.Length > 7 && float.TryParse(pola[7], fs, ci, out float sk) && sk > .1f ? Mathf.Clamp(sk, .25f, 4f) : 1f;", cs)
        self.assertIn('swiat(x, y, z), yaw, skalaM, true, true);', cs)
        # pozostałe figury (pomnik, studzienka) bez zmian: 6 pól, skala 1
        self.assertTrue(all(len(m) == 6 for m in p["modele"] if m[1] != "linoskoczek"))


if __name__ == "__main__":
    unittest.main()
