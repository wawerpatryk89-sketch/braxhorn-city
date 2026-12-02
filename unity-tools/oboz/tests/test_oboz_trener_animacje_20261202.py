"""OBÓZ — trener (właściciel 2.12.2026, 01:08–01:19): paczka z prywatnego szkicu i narzędzie nakładania animacji Mixamo.

Pliki trenera są prywatne (nie ma ich w gicie ani w CI), więc tu pilnowane są: rachunki instalatora na sztucznych
danych, zapis metody nakładania i raport pomiarów z 2.12.
"""
import hashlib
import importlib.util
import json
import struct
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path

R = Path(__file__).resolve().parents[3]
A = R / "unity-tools/oboz/animacje"
spec = importlib.util.spec_from_file_location("owner_trainer_assets", R / "unity-tools/oboz/owner_trainer_assets.py")
T = importlib.util.module_from_spec(spec)
sys.modules["owner_trainer_assets"] = T
spec.loader.exec_module(T)


def png(w, h, tresc=b"x"):
    return T.PNG + struct.pack(">I", 13) + b"IHDR" + struct.pack(">II", w, h) + b"\x08\x06\x00\x00\x00" + b"\0\0\0\0" + tresc + b"\0\0\0\0IEND\xaeB`\x82"


def fbx_z_teksturami(rozmiary=None):
    d = b"Kaydara FBX Binary  \x00"
    for i, (n, (w, h)) in enumerate((rozmiary or T.TEKSTURY).items()):
        d += b"Video::" + n.encode() + b"\x00RelativeFilename\x00" + n.encode() + b"\x00Content\x00" + png(w, h, bytes([65 + i]) * 40)
    return d + b"Geometry"


class Paczka(unittest.TestCase):
    def test_spis_28_plikow_bez_powtorzen(self):
        s = T.spis()
        self.assertEqual(len(s), 28)
        self.assertEqual(len(T.KLIPY), len(set(T.KLIPY)), "powtórzony klip")
        self.assertIn("Model/" + T.MODEL, s)
        for k in ("Idle", "Talk", "Point", "Shout", "FirmInstruction", "Clap", "Disappointed", "Walk"):
            self.assertTrue(any(x.startswith("TrainerCamp_" + k + "_") for x in T.KLIPY), k)

    def test_tekstury_z_fbx_bez_zmiany_bajtow(self):
        t = T.tekstury_z_fbx(fbx_z_teksturami())
        self.assertEqual(set(t), set(T.TEKSTURY))
        for i, n in enumerate(T.TEKSTURY):
            self.assertEqual(t[n], png(2048, 2048, bytes([65 + i]) * 40), n)

    def test_zly_rozmiar_albo_brak_tekstury_zatrzymuje(self):
        zle = dict(T.TEKSTURY); zle["trainer_character_3d_model_normal.png"] = (1024, 1024)
        with self.assertRaises(ValueError):
            T.tekstury_z_fbx(fbx_z_teksturami(zle))
        bez = dict(T.TEKSTURY); del bez["trainer_character_3d_model_metallic.png"]
        with self.assertRaises(ValueError):
            T.tekstury_z_fbx(fbx_z_teksturami(bez))

    def test_obca_paczka_nie_jest_instalowana(self):
        with tempfile.TemporaryDirectory() as tmp:
            z = Path(tmp) / T.NAME
            with zipfile.ZipFile(z, "w") as f:
                f.writestr("Model/" + T.MODEL, fbx_z_teksturami())
            with self.assertRaises(ValueError):
                T.zainstaluj(z, Path(tmp) / "cel")
            self.assertFalse((Path(tmp) / "cel").exists(), "nic nie może zostać zapisane przed sprawdzeniem SHA")

    def test_meta_ma_staly_guid(self):
        with tempfile.TemporaryDirectory() as tmp:
            p = Path(tmp) / "a.fbx"; p.write_bytes(b"x")
            T.meta(p, "animations/trener/a.fbx"); pierwszy = Path(str(p) + ".meta").read_text()
            T.meta(p, "animations/trener/a.fbx")
            self.assertEqual(pierwszy, Path(str(p) + ".meta").read_text())
            self.assertIn(hashlib.md5(b"braxhorn-oboz-trener:animations/trener/a.fbx").hexdigest(), pierwszy)

    def test_prywatne_pliki_poza_gitem_i_brak_paczki_nie_zatrzymuje_buildu(self):
        n = (R / "unity-tools/oboz/owner_trainer_assets.py").read_text("utf-8")
        self.assertIn("unity-city/Assets/Source/Prywatne/Oboz", n)
        self.assertIn('if not wydanie.get("draft")', n)
        self.assertIn("BRAXHORN_OBOZ_TRENER_BRAK", n)
        self.assertIn('return 2 if a.command == "lokalnie" else 0', n)
        ignor = (R / ".gitignore").read_text("utf-8") + (R / "unity-city/.gitignore").read_text("utf-8") if (R / "unity-city/.gitignore").exists() else (R / ".gitignore").read_text("utf-8")
        self.assertIn("Assets/Source/Prywatne", ignor)


class NakladanieMixamo(unittest.TestCase):
    def setUp(self):
        self.h = (A / "naloz_mixamo.html").read_text("utf-8")

    def test_ruch_jest_przenoszony_a_nie_kopiowany(self):
        h = self.h
        self.assertIn("Q_model(t) = Q_klip(t) · T_klip⁻¹ · T_model", h)
        self.assertIn("wq(k.m[n]).multiply(k.T[n].clone().invert()).multiply(C.T[n])", h)
        # poza T obu szkieletów: ręce ±X, nogi −Y
        self.assertIn("[s+'Arm',s+'ForeArm',[x,0,0]]", h)
        self.assertIn("[s+'UpLeg',s+'Leg',[0,-1,0]]", h)
        # żadnych ścieżek pozycji ani skali z klipu na kościach modelu — tylko biodra, przeliczone do wymiarów modelu
        self.assertEqual(h.count(".position.copy("), 2, "pozycję wolno ustawić tylko biodrom (i przy przywracaniu spoczynku klipu)")
        self.assertIn("C.m.Hips.position.copy(C.m.Hips.parent.worldToLocal(ps))", h)
        self.assertNotIn("new THREE.AnimationMixer(model)", h, "klip nie może być odtwarzany wprost na modelu")

    def test_pomiary_obejmuja_dlugosci_kosci_podloze_i_blokade_ciala(self):
        for s in ("dlugoscKosciMm", "kierunekKonczynSt", "podeszwaNadPodlozemCm", "rekaWCieleCm", "getVertexPosition", "ZASADA_BEZ_PRZENIKANIA_POSTACI_20261201"):
            self.assertIn(s, self.h)

    def test_odsuniecie_rak_sprawdza_kazdy_krok_i_nie_udaje_gotowego(self):
        h = self.h
        self.assertIn("rr.clone().cross(d.n)", h)                       # obrót wokół r × n
        self.assertIn("if(n.gl<d.gl-1e-5) d=n; else { r.quaternion.copy(przed)", h)   # krok pogarszający jest cofany
        self.assertIn("bezWygladzaniaCm", h)
        self.assertIn("poCm", h)
        r = (A / "README.md").read_text("utf-8")
        self.assertIn("W TOKU, próg 0,5 cm NIE jest jeszcze spełniony", r)

    def test_raport_trenera_z_2_grudnia(self):
        p = json.loads((A / "trener_pomiary_20261202.json").read_text("utf-8"))
        self.assertEqual(set(p), set(T.KLIPY))
        for k, v in p.items():
            self.assertLessEqual(v["dlugoscKosciMm"], .01, k)          # kości nie są rozciągane
            self.assertLessEqual(v["kierunekKonczynSt"], .1, k)        # kończyny tam, gdzie w klipie
            self.assertEqual(v["wspolne"], 65, k)
            self.assertAlmostEqual(v["podeszwaNadPodlozemCm"][0], 0, delta=.05, msg=k)
        # uczciwy stan: blokada ciała NIE jest jeszcze spełniona — test pilnuje, żeby README tego nie ukrywał
        zle = sorted(k for k, v in p.items() if max(v["rekaWCieleCm"]) > .5)
        r = (A / "README.md").read_text("utf-8")
        self.assertIn("ręka w ciele ponad próg w %d z 27 klipów" % len(zle), r)
        self.assertIn("Nie był jeszcze\n  uruchomiony dla trenera", r)


if __name__ == "__main__":
    unittest.main()
