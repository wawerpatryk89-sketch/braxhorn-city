"""Dwie dyskoteki i pięć basenów P&M. Dane obrysów zmierzone w oryginalnych GLB."""
import math
import re
import unittest
from pathlib import Path

ASSETS = Path(__file__).resolve().parents[2] / "unity-city/Assets"
ED, RT = ASSETS / "Editor/Mistrzowie", ASSETS / "Mistrzowie"
W = (ED / "BraxChampionsHarbourWycieczkowce02.cs").read_text(encoding="utf-8")
R = (ED / "BraxChampionsHarbourRozrywka.cs").read_text(encoding="utf-8")
D = (RT / "BraxDJStatku.cs").read_text(encoding="utf-8")
T = (RT / "BraxTaniecStatku.cs").read_text(encoding="utf-8")
B = (RT / "BraxBasenStatku.cs").read_text(encoding="utf-8")
K = 2.33 / 1.8


class Rozrywka(unittest.TestCase):
    def test_obydwa_poklady(self):
        self.assertIn('("divina","P&M DIVINA",0,true)', W)
        self.assertIn('("aurelia","P&M AURELIA",1,true)', W)
        self.assertNotIn("if(maDyskoteke&&prof.dyskoteka", W)
        self.assertIn("new Vector3(0,16.12f,-13.65f):new Vector3(0,26.27f,-19.5f)", W)
        skala = float(re.search(r"skala=podDachem\?([.0-9]+)f:", W)[1])
        self.assertIn("d.localScale=Vector3.one*skala", W)
        self.assertIn("GameObjectUtility.SetStaticEditorFlags(t.gameObject,0)", W)
        # Free half-width, half-length, height, and minimum headroom under the mirror ball.
        for k, rx, rz, h, ball in ((1, 3.15, 3.50, 4.58, 3.3), (skala, 2.30, 2.26, 2.91, 3.8)):
            self.assertLess((3.05 + .07) * k, rx)
            self.assertLess((2.95 + .42) * k, rz)
            self.assertLess((4.5 + .03) * k, h)
            self.assertGreater((ball - .3 - .144) * k, 1.8 + .2)

    def test_dj_i_zmiana_utworu(self):
        self.assertIn("BraxChampionsPulsEfekty.Playlista()", W)
        self.assertIn("dj.utwory=lista.Select(", W)
        self.assertIn("DJ · ZMIEŃ UTWÓR", D)
        self.assertIn("zrodlo.clip = u.klip;", D)
        self.assertIn("klub.mapa = u.mapa;", D)
        self.assertIn("klub.bpm = klub.bpmMapy", D)
        self.assertIn("zrodlo.clip.length - .1f", D)
        self.assertNotIn("static int numer", D)
        self.assertIn("dj.PrzyPulpicie(p)", T)
        # The button is reachable on the stage in front of the booth even for the smaller floor.
        self.assertGreater(.91 * .63 - .42 * .63, .35 / K)
        self.assertLess(abs(-2.95 + .91 - .5), 2.7)

    def test_taniec_do_rytmu(self):
        for s in ("TAŃCZ", "PRZESTAŃ TAŃCZYĆ", "BraxChampionsPulsSwiatla.Uderzenie(",
                  'g.clips.IsPlaying("Idle")', "Przywroc();", "Koniec();",
                  "Quaternion.FromToRotation", "Vector3.ProjectOnPlane", "but.rotation = obrot;"):
            self.assertIn(s, T)
        self.assertNotIn("body.enabled =", T)
        self.assertNotIn("gracz.transform.position =", T)
        # During the sixteen beat phrase the loaded foot stays down while the unloaded foot lifts.
        lifts = [0, 0]
        for i in range(16 * 64):
            balance = math.sin(math.pi * i / 64)
            left, right = [max(0., -s * balance) ** 2 * .10 for s in (-1, 1)]
            self.assertEqual(left * right, 0)
            lifts[0] += left > .09999
            lifts[1] += right > .09999
        self.assertEqual(lifts, [8, 8])

    def test_rejs(self):
        self.assertIn("klub.srodek = transform.TransformPoint(", D)
        self.assertIn("muzyka.wnetrze.center = transform.TransformPoint(sala)", D)
        self.assertIn("muzyka.glosniki[i] = transform.TransformPoint(glosniki[i])", D)
        self.assertIn("transform.TransformPoint(poczatek)", T)
        self.assertIn("strefa.transform.TransformPoint(wodaLokalnie)", B)
        self.assertIn("punkt.wodaLokalnie = cel", R)
        self.assertIn("drabinka.transform.SetParent(root, false)", R)

    def test_piec_basenow_z_wejsciem_i_drabinka(self):
        self.assertIn("UzbrojBasenyStatku(root,model)", W)
        self.assertIn("AddComponent<BraxChampionsBrzegBasenu>()", R)
        self.assertIn("drabinka.drabinka = true", R)
        self.assertIn("g.EnterSwimmingZone(strefa.GetInstanceID(), strefa.waterSurface.position.y)", B)
        self.assertIn("WEJDŹ DO JACUZZI", B)
        self.assertIn("WYJDŹ Z BASENU", B)
        self.assertIn("g.TravelTo(cel,", B)
        # Local Z maps to X in the original GLB minus half the total fore-aft offset.
        # Water bounds, rim, deck, ladder's aft and forward ends.
        pools = {
            8.05: (3.625, 9.075, 26.9425, 26.25, 19.705 - 2.95, 20.525 - 2.95),
            -27.95: (2.775, 3.525, 26.9425, 26.25, -21.845 - 2.95, -21.025 - 2.95),
            -45.65: (3.185, 4.635, 5.8975, 5.90, -38.846 - 2.60, -38.074 - 2.60),
            -29.10: (2.085, 2.735, 13.3575, 12.70, -24.196 - 2.60, -23.424 - 2.60),
            -1.60: (1.835, 2.185, 16.7575, 16.10, 2.754 - 2.60, 3.526 - 2.60),
        }
        anchors = re.findall(r'Basen\("[^"]+", ([-.0-9]+)f, new Vector3\(([.0-9]+)f, ([.0-9]+)f, ([-.0-9]+)f\), ([.0-9]+)f, ([.0-9]+)f, ([.0-9]+)f, ([.0-9]+)f', R)
        self.assertEqual(len(anchors), 5)
        for anchor in anchors:
            z, x, y, pz, mx, mz, measured, floor = map(float, anchor)
            rx, rz, surface, deck, ladder0, ladder1 = pools.pop(z)
            self.assertEqual((mx, mz, measured), (rx, rz, surface))
            self.assertGreater(measured - floor, .5)
            self.assertGreater(max(abs(x) - rx, abs(pz - z) - rz), 1.)
            self.assertLess(abs(y - deck), .04)
            grip_z = z + rz - .18
            self.assertLess(ladder0, grip_z)
            self.assertLess(grip_z, ladder1)
            self.assertGreater((grip_z + 1.30 - ladder1) * K, .35)
            grip_y = min((surface + .16) * K, y * K + .56)
            self.assertLess(abs(grip_y - deck * K), .65)  # BraxChampionsBrzegBasenu.Lad
            tx = min(max(x, -rx + 1.07), rx - 1.07)
            tz = min(max(pz, z - rz + 1.07), z + rz - 1.07)
            self.assertLess(math.hypot(tx - x, tz - pz) + 1.7, 5.5)
        self.assertFalse(pools)

    def test_meta(self):
        guids = set()
        for folder, name in ((ED, "BraxChampionsHarbourRozrywka"), (RT, "BraxDJStatku"),
                             (RT, "BraxTaniecStatku"), (RT, "BraxBasenStatku")):
            meta = (folder / (name + ".cs.meta")).read_text(encoding="utf-8")
            guids.add(re.search(r"^guid: ([a-f0-9]{32})$", meta, re.M)[1])
        self.assertEqual(len(guids), 4)
