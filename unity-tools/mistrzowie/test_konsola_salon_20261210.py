"""MIASTO MISTRZÓW - BRAXHORN PLAY in villa 1's living room (owner 10.12.2026 05:14-06:08): the console's engine (pure C#,
Assets/Mistrzowie/Konsola), its data files, the living room's view with the remote and the pad, the villa's placement, the
owner's packs and their staging."""
import json
import re
import struct
import unittest
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
KON = A / "Mistrzowie/Konsola"
SALON = (A / "Mistrzowie/BraxChampionsKonsolaSalon.cs").read_text(encoding="utf-8")
GLOS = (A / "Mistrzowie/BraxKonsolaGlos.cs").read_text(encoding="utf-8")
STAN = (A / "Mistrzowie/BraxChampionsStanowisko.cs").read_text(encoding="utf-8")
WILLE = (A / "Editor/Mistrzowie/BraxChampionsWille.cs").read_text(encoding="utf-8")
MEDIA = (ROOT / "unity-tools/mistrzowie/install_owner_media.py").read_text(encoding="utf-8")
SA = A / "StreamingAssets/Mistrzowie/Konsola"


class Silnik(unittest.TestCase):
    def test_the_engine_is_unity_free(self):
        # the console's code runs on its own thread in the game and in the .NET previews: no UnityEngine in it
        for f in KON.glob("BraxPlay*.cs"):
            self.assertNotIn("using UnityEngine", f.read_text(encoding="utf-8"), f.name)
            self.assertTrue(Path(str(f) + ".meta").exists(), f.name)
        self.assertTrue((A / "Mistrzowie/Konsola.meta").exists())

    def test_five_games_and_their_state(self):
        sys_ = (KON / "BraxPlaySystem.cs").read_text(encoding="utf-8")
        for g in ("BraxPlayNightRiders", "BraxPlayFighter", "BraxPlaySpeedway", "BraxPlayPowerboat", "BraxPlayStreetLegends"):
            self.assertIn("new " + g + "()", sys_)
        f = (KON / "BraxPlayFighter.cs").read_text(encoding="utf-8")
        for t in ("void Nokdaun(", "void Liczenie(", "void Decyzja(", "void SI(", "Rywale =", "void RysujZ(", "static V IK("):
            self.assertIn(t, f)

    def test_the_public_data_file(self):
        b = (SA / "publiczne.dat").read_bytes()
        self.assertEqual(b[:8], b"BXPLAY1\0")
        n = struct.unpack("<i", b[8:12])[0]; p = 12; nazwy = []
        for _ in range(n):
            ln = struct.unpack("<i", b[p:p + 4])[0]; p += 4; nazwa = b[p:p + ln].decode(); p += ln
            rodzaj, w, h, dl = struct.unpack("<iiii", b[p:p + 16]); p += 16
            dane = zlib.decompress(b[p:p + dl], -15); p += dl
            if rodzaj == 0: self.assertEqual(len(dane), w * h * 4, nazwa)
            nazwy.append(nazwa)
        self.assertEqual(p, len(b))
        for f in ("sb14", "sb18", "sb22", "sb28", "sb36", "sb52", "bi28", "bi44", "bi72", "bi110"):
            self.assertIn("czcionka_" + f, nazwy); self.assertIn("czcionka_" + f + ".txt", nazwy)
        self.assertIn("tlo_menu", nazwy)
        # nothing of the owner's in the public file
        self.assertFalse(any(n.startswith(("okladka_", "naglowek", "gracz_", "rywal_", "ruch_")) for n in nazwy))
        self.assertTrue((SA / "czcionki_OFL_BarlowCondensed.txt").exists())
        ign = (SA / ".gitignore").read_text()
        for t in ("wlasciciel.dat", "start.mp4"):
            self.assertIn(t, ign)


class Salon(unittest.TestCase):
    def test_a_seat_view_with_the_remote(self):
        self.assertIn("public sealed class BraxChampionsKonsolaSalon : MonoBehaviour, IBraxStanowisko, IBraxStanowiskoBezKredytu, IBraxStanowiskoBezPanelu", SALON)
        self.assertIn("BraxChampionsStanowisko.Rejestruj(this, s,", SALON)
        for t in ('"TELEWIZJA"', '"NASTĘPNY FILM"', '"KONSOLA\\nBRAXHORN PLAY"', '"WYŁĄCZ"', '"GŁOŚNOŚĆ"'):
            self.assertIn(t, SALON)
        # his eyes in the seat (the hidden body's head), looking at the TV; the view narrows, never moves
        self.assertIn('t.name == "Head"', SALON)
        self.assertIn("Quaternion.LookRotation(d.normalized, Vector3.up)", SALON)
        self.assertIn("kam.fieldOfView = fovTeraz;", SALON)
        self.assertIn("if (kam && fovBylo > 0f) kam.fieldOfView = fovBylo;", SALON)

    def test_the_pad_in_his_hands_and_on_the_screen(self):
        self.assertIn("void PadWRekach()", SALON)
        self.assertIn("kam.transform.rotation * Quaternion.Euler(-52f, 0f, 0f)", SALON)
        for n in ("BX_A", "BX_B", "BX_X", "BX_Y", "BX_START", "BX_Krzyzak", "BX_GalkaL"):
            self.assertIn('"' + n + '"', SALON)
        self.assertIn("Input.GetTouch(t)", SALON)                              # several fingers at once
        self.assertIn("KeyCode.JoystickButton0", SALON)
        self.assertIn("if (bezPanelu) return;", STAN)
        self.assertIn("public interface IBraxStanowiskoBezPanelu", STAN)

    def test_the_console_runs_on_its_own_thread(self):
        self.assertIn('Name = "BRAXHORN PLAY"', SALON)
        self.assertIn("IsBackground = true", SALON)
        self.assertIn("tex.SetPixelData(gotowa, 0)", SALON)
        self.assertIn("lock (zamek) { sys.Klatka(dt, b, osX, osY); sys.Rysuj(); }", SALON)
        self.assertNotIn("Interlocked.Or", SALON)                             # not in Unity's .NET profile

    def test_the_tv_shows_the_intro_then_the_console(self):
        self.assertIn('Sciezka("start.mp4")', SALON)
        self.assertIn("sys.filmStartu = 6.4f", SALON)
        self.assertIn("tv.enabled = false;", SALON)                            # the TV's own player lets go of its screen
        self.assertIn("{ tv.enabled = true; tv.Wylacz(); }", SALON)
        self.assertIn('foreach (var n in new[] { "publiczne.dat", "wlasciciel.dat" })', SALON)
        self.assertIn("UnityWebRequest.Get(", SALON)

    def test_its_sound_from_the_tv(self):
        self.assertIn("void OnAudioFilterRead(float[] dane, int kanaly)", GLOS)
        self.assertIn("a.spatialBlend = 1f;", GLOS)
        self.assertIn("System.Array.Copy(src, zuzyte, src, 0, srcLen - zuzyte)", GLOS)   # streaming: nothing dropped

    def test_villa_one_only(self):
        # The old test passed with the call in the unreachable Wyposazenie(1).
        # Follow the active plan through the living room down to its actual seat registration.
        ed = A / "Editor/Mistrzowie"
        hill = (ed / "BraxChampionsWillaWzgorze.cs").read_text(encoding="utf-8")
        branch = WILLE.split("public static Transform Willa(", 1)[1].split("b.Build(g,", 1)[0]
        self.assertRegex(branch, r"if\s*\(nr == 1\)\s*PlanWzgorze\(\);")
        plan = hill.split("static void PlanWzgorze()", 1)[1].split("\n    }", 1)[0]
        self.assertIn("AWnetrze(c, tag);", plan)
        interior = hill.split("static void AWnetrze(", 1)[1].split("\n    }", 1)[0]
        self.assertIn('BraxKatalog.Tv(c, scianaTv, Vector3.right, 85f', interior)
        self.assertIn("KonsolaWSalonie(tag, scianaTv, miejscaTv);", interior)
        self.assertEqual(sum(p.read_text(encoding="utf-8").count("KonsolaWSalonie(")
                             for p in ed.glob("BraxChampionsWill*.cs")), 2)  # declaration + sole call
        self.assertIn('BraxMiastoAssety.Model("konsola_01", plik)', WILLE)
        for m in ("konsola_braxhorn_play", "pad_braxhorn_play", "pilot_braxhorn_vision"):
            self.assertIn('"' + m + '"', WILLE)
        self.assertIn('"fotel do konsoli"', interior)
        self.assertIn('miejscaTv.Add(W.Siedzisko(p, f, l))', interior)
        self.assertIn('miejscaTv.Add(fotel)', interior)
        self.assertIn('finally { c.seat = zwykleSiedzenie; }', interior)
        self.assertIn('c.telewizorSalonu = t;', WILLE)
        self.assertIn('c.miejscaSalonu = miejsca.ToArray();', WILLE)
        self.assertIn('BraxChampionsStanowisko.Rejestruj(this, s, i)', SALON)
        self.assertIn('GetComponentsInChildren<BraxSeat>(true)', SALON)
        self.assertNotIn('BraxSeat.All', SALON)

    def test_placement_matches_the_real_five_seats_and_hearth(self):
        import math
        hill = (A / "Editor/Mistrzowie/BraxChampionsWillaWzgorze.cs").read_text(encoding="utf-8")
        room = hill.split("static void AWnetrze(", 1)[1].split("KonsolaWSalonie(", 1)[0]
        def vec(prefix):
            values = room.split(prefix + "new Vector3(", 1)[1].split(")", 1)[0]
            return tuple(float(x.strip().rstrip("f")) for x in values.split(","))
        tx, ty, tz = vec("var scianaTv = ")
        tx += .075  # wall mount, BraxKatalog.Tv
        sx, sy, sz = vec("BraxKatalog.Sofa(c, ")
        width = float(re.search(r"BraxKatalog.Sofa\(.*?Vector3.left, ([0-9.]+)f", room).group(1))
        n = round((width - .44) / .78)
        seats = [(sx + .40, sy + .46, sz + (i + .5 - n / 2) * (width - .44) / n) for i in range(n)]
        seats.append(vec("var fotelTv = "))
        self.assertEqual(len(set(seats)), 5)
        for x, y, z in seats:
            self.assertGreater(x, tx)
            self.assertLess(y, ty)
            self.assertTrue(2.5 < math.hypot(x - tx, z - tz) < 4.5)
        mounts = re.findall(r"ModelKonsoli\(.*?new Vector3\(x, lawa, ([-.0-9]+)f\)", WILLE)
        self.assertEqual(len(mounts), 3)
        for z in map(float, mounts):
            self.assertTrue(-5.4 < z < -4.2)
        self.assertNotIn("-8.1f + i * 3.4f", room)  # no seat through the hardware

    def test_resume_buffering_and_failure(self):
        stand = SALON.split("public void Wstal(", 1)[1].split("\n    }", 1)[0]
        self.assertIn("tryb = Tryb.Pilot", stand)
        self.assertIn("Wstrzymaj(true)", stand)
        self.assertIn("czekaNaFilm <= 0f && !sys.FilmTrwa", SALON)
        self.assertIn("if (BezPanelu(i))", SALON)
        self.assertIn("tryb == Tryb.Konsola && wlaczona", SALON)
        self.assertIn("BraxChampionsStanowisko.Gra(this, siedzi)) Konsola()", SALON)
        self.assertIn("WylaczKonsole(); gotowe = false;", SALON)

    def test_build_rechecks_the_serialized_scene(self):
        self.assertIn("SprawdzKonsole(UnityEngine.SceneManagement.Scene scene)", WILLE)
        self.assertIn("GetComponentsInChildren<BraxChampionsKonsolaSalon>(true)", WILLE)
        self.assertIn("k.miejscaSalonu.Length != 5", WILLE)
        self.assertIn("unikalne.Add(s)", WILLE)


class Paczki(unittest.TestCase):
    def test_the_owners_packs(self):
        for nazwa, cel, pliki in (("braxhorn-mistrzowie-konsola-20261210", "Konsola", ("Konsola/wlasciciel.dat", "Konsola/start.mp4", "zrodlo/BRAXHORN_PLAY_START.mov")),
                                  ("braxhorn-sklep-konsola-01", "konsola_01", ("konsola_01/pad_braxhorn_play.glb", "konsola_01/konsola_braxhorn_play.glb", "konsola_01/pilot_braxhorn_vision.glb"))):
            m = json.loads((ROOT / "unity-city/Prywatne" / nazwa / "manifest.json").read_text())
            self.assertEqual(m["target"], cel)
            for f in pliki: self.assertIn(f, m["files"])
            for p in m["parts"]: self.assertTrue((ROOT / "unity-city/Prywatne" / nazwa / p["name"]).exists())

    def test_staged_into_streaming_assets(self):
        self.assertIn('KONSOLA = "braxhorn-mistrzowie-konsola-20261210"', MEDIA)
        self.assertIn('shutil.copy2(f, SA / "Konsola" / f.name)', MEDIA)
        self.assertIn("BRAX_KONSOLA_MISSING", MEDIA)


if __name__ == "__main__":
    unittest.main()
