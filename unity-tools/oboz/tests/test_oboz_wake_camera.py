"""Check the projected near plane against the authored cabin and dawn settings."""
from pathlib import Path
import math
import re
import unittest


ASSETS = Path(__file__).resolve().parents[3] / "unity-city/Assets"


def source(path):
    return "".join((ASSETS / path).read_text(encoding="utf-8").split())


class WakeCamera(unittest.TestCase):
    def test_front_and_reverse_shots_test_the_lens_and_sight_line(self):
        director = source("Oboz/BraxObozTrenerDzien.cs")
        camera = director.split("staticboolKadrPobudki(", 1)[1].split("boolUjecieDomku()", 1)[0]
        self.assertIn("NearPlaneRadius(Mathf.Max(.30f,kamera.nearClipPlane)", camera)
        self.assertIn("proba<3", camera)
        self.assertIn("inti=(strona+proba)%3", camera)
        self.assertIn("strona=i;", camera)
        self.assertIn("LigaDnia.OdcinekDnia(indeks)>=3||odProgu<=-2.35f",director)
        self.assertIn("if(widokZGanku){pozaDomkiem=true;",director)
        self.assertIn("i==0?0f:i==1?.54f:-.54f", camera)
        self.assertIn("oko+prawo*(bok*K)", camera)
        cursor = camera.index("Physics.CheckSphere(")
        self.assertLess(cursor, camera.index("Physics.Raycast("))
        self.assertLess(camera.index("Physics.Raycast("), camera.index("SetPositionAndRotation("))
        self.assertIn("KadrPobudki(kamera,front,focus,prawo,refstronaGanku)", director)
        self.assertIn("KadrPobudki(kamera,pozycja,cel,prawo,refstronaWnetrza)", director)
        self.assertIn("OswietlDomek();KameraDnia();Budzik();", director)

    def test_corners_clear_the_lowest_beam_throughout_the_interior_shots(self):
        director = source("Oboz/BraxObozTrenerDzien.cs")
        roof = source("Editor/Oboz/BraxObozCampus.cs")
        self.assertIn("MetalRoof(trim,7.1f,9.1f,2.85f,1.15f", roof)
        self.assertIn("newVector3(0,eave-.18f,z),newVector3(width,.24f,.14f)", roof)
        self.assertIn("P(0,.16f,-3.15f)", source("Editor/Oboz/BraxObozEnvironment.cs"))
        scale = float(re.search(r"publicconstfloatK=([0-9.]+)f", source("Oboz/BraxObozTrener.cs"))[1])
        first, last = re.search(r"podloga.y\+Mathf.Lerp\(([.0-9]+)f,([.0-9]+)f,siad\)\*K", director).groups()
        reverse = float(re.search(r"pozycja.y=podloga.y\+([.0-9]+)f\*K", director)[1])
        high_eye = .16 + max(float(first), float(last), reverse)
        low_edge = 2.85 - .18 - .24 / 2
        for aspect in (16 / 9, 1136 / 512, 20 / 9, 21 / 9):
            half = .30 * math.tan(math.radians(58 / 2))
            radius = math.sqrt(.30**2 + half**2 + (aspect * half)**2)
            self.assertGreater(low_edge - high_eye - radius / scale, .46)

    def test_rejected_bed_shot_never_switches_to_outdoor_orbit(self):
        director = source("Oboz/BraxObozTrenerDzien.cs")
        interior = director.split("boolKadrWnetrza(", 1)[1].split("boolUjecieDomku()", 1)[0]
        self.assertIn("KadrPobudki(kamera,rezerwa,cel", interior)
        self.assertNotIn("returnfalse;", interior)
        self.assertNotIn("kadrDnia.Show(", interior)
        self.assertEqual(director.count("returnKadrWnetrza("), 2)
        review = source("Editor/Oboz/BraxObozDayReview.cs")
        self.assertIn("InsideCabinHeight(cam.transform.position.y,bed.przejscie.position.y,radius,K)", review)
        self.assertLess(review.index("InsideCabinHeight("), review.index("if(!everyFrame&&Time.time<nextMeshTime)"))

    def test_exit_after_scene_camera_is_destroyed(self):
        restore = source("BraxGymPlayer.cs").split("voidPrzywrocKamereObozu()", 1)[1]
        self.assertLess(restore.index("if(!view)return;"), restore.index("view.orthographic="))

    def test_lamp_is_local_and_repeated_activation_preserves_its_original_state(self):
        director = source("Oboz/BraxObozTrenerDzien.cs")
        lamp = director.split("voidOswietlDomek()", 1)[1].split("staticboolKadrPobudki(", 1)[0]
        self.assertLess(lamp.index("PrzywrocLampe();"), lamp.index("lampaDomku=punkt.source"))
        self.assertIn("domek.GetComponentsInChildren<BraxObozLocalLight>(true)", lamp)
        self.assertIn("lampaDomku.renderMode=LightRenderMode.ForcePixel", lamp)
        for key, value in (("range", "zasiegLampy"), ("intensity", "mocLampy"),
                           ("renderMode", "trybLampy"), ("enabled", "wlaczonaLampa")):
            self.assertIn("lampaDomku." + key + "=" + value, lamp)
        dawn = source("Oboz/BraxObozPoraDnia.cs")
        self.assertIn("Mathf.InverseLerp(4.5f,5f,Godzina)", dawn)
        self.assertIn("1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(5f,7f,Godzina))", dawn)
        self.assertIn("Mathf.Lerp(.16f,1f,dzien)+.47f*swit", dawn)
        self.assertIn("Mathf.Lerp(.035f,1f,dzien)+.26f*swit", dawn)
        self.assertIn("Mathf.Lerp(.035f,1f,dzien)+.30f*swit", dawn)
