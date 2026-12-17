"""Owner 30.11 16:21: "żeby te kłady miały swój dźwięk … I żeby były funkcjonalne do toru. Skakanie, takie rzeczy.
I oczywiście dojazd do mety, nie? Do startu. Musi być też zrobiony, nie wiem czy jest."

Static checks: the lane from the paddock down to the start (the road's 6 m and asphalt, its own collider, kerbs, lines,
give-way teeth, the sign, a gap in the stakes and the tape, the ground brought up to it, the slabs' edges without their
30 cm dark band); each quad's own engine voice and the revs climbing in the air; the track's own earth jumps for the tricks.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
RT = ROOT / "unity-city/Assets/Mistrzowie"
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
KLAD = (RT / "BraxChampionsKlad.cs").read_text(encoding="utf-8")


def const(src, name):
    return float(re.search(r"\b" + name + r" = (-?[\d.]+)f", src).group(1))


def body(src, head, end):
    i = src.index(head)
    return src[i:src.index(end, i + len(head))]


class WjazdNaStart(unittest.TestCase):
    def test_built_with_the_track(self):
        zb = body(TOR, "public static Transform Zbuduj(", "W.Zapisz(")
        self.assertIn("WjazdNaTor(g, b);", zb)
        self.assertLess(zb.index("Wjazd(g, b);"), zb.index("WjazdNaTor(g, b);"))
        self.assertLess(zb.index("WjazdNaTor(g, b);"), zb.index("Tyczki(b);"))     # the stakes know the lane

    def test_road_width_west_of_the_club(self):
        self.assertIn("public const float WjazdX0 = -88f, WjazdX1 = WjazdX0 + 2f * DrogaPol;", TOR)
        szer = 2 * const(TOR, "DrogaPol")
        self.assertEqual(szer, 7.0)
        # 16:43 "zero pomyślunku": not at the club's café front - between the BRAXHORN banner (x -101..-95) and the club (-76)
        klub = (ED / "BraxChampionsKlubKladow.cs").read_text(encoding="utf-8")
        bx0 = float(re.search(r"BX0 = (-?[\d.]+)f", klub).group(1))
        x0 = const(TOR, "WjazdX0")
        self.assertGreater(x0, -98 + 3.34)
        self.assertLess(x0 + szer, bx0 - 4)

    def test_lands_in_the_start_zone(self):
        x0 = const(TOR, "WjazdX0")
        xc = x0 + const(TOR, "DrogaPol")
        gate = const(TOR, "BramkaX")
        self.assertLess(x0 + 2 * const(TOR, "DrogaPol"), gate - 3)                           # clear of the gate's pad
        # WYŚCIG offered within 24 m of the gate: the lane's mouth (z ~923) well inside
        self.assertIn("w.strefaStartu = new Vector3(BramkaX, gy, gzc) * K; w.strefaPromien = 24f;", TOR)
        d = ((xc - gate) ** 2 + (923.2 - 915) ** 2) ** .5
        self.assertLess(d, 24 - 6)

    def test_asphalt_with_collider_from_shoulder_to_paddock(self):
        f = body(TOR, "static void WjazdNaTor(", "// the track's markers")
        self.assertIn('"tor_kladow_wjazd_na_tor", v.ToArray(), n.ToArray(), uv.ToArray(), t, asfalt, true);', f)
        self.assertIn("float z0 = WjazdZ0, z1 = PZ0", f)
        self.assertIn("wjazdZ0 = o.z[i] + brzeg; wjazdY0 = Tor(i, Mathf.Sign(o.tx[i]) * brzeg);", TOR)
        self.assertIn("Mathf.Lerp(wjazdY0 + .01f, PaddockY,", TOR)    # from the shoulder's height up to the paddock's

    def test_kerbs_lines_teeth_and_sign(self):
        f = body(TOR, "static void WjazdNaTor(", "// the track's markers")
        self.assertIn("(x0 - kw, x0, z1), (x1, x1 + kw, z1)", f)              # both sides, the track to the paddock
        self.assertIn("y - .45f, y + kh", f)                                  # as deep as the asphalt's skirt
        self.assertIn("foreach (float xl in new[] { x0 + .3f, x1 - .3f })", f)   # the white edges, as the road's
        self.assertIn("Mathf.Repeat(z1 - z, 6f) < 3f", f)                     # the dashed centre, 3 m / 3 m
        self.assertIn("b.Triangle(biel, p0, p2, p1)", f)                       # the give-way teeth
        # no sign (16:39 "A co to jest ten padok? … Te słupy … strasznie", 16:43 "zero pomyślunku")
        self.assertNotIn("Letters3D.Text", f)
        self.assertNotIn("Cylinder(", f)

    def test_signs_without_thin_poles(self):
        # 16:39 "Te słupy … na szyldach, ale strasznie … z tyłu słup, za szyldem … przed albo chuj wie"
        self.assertNotIn("b.Cylinder(stal, new Vector3(px + sx, y, pz), .05f, 1.9f, 8);", TOR)      # the BRAXHORN banner
        self.assertNotIn("b.Cylinder(stal, new Vector3(sx, y, pz + .1f), .06f, 2.45f, 10);", TOR)   # PARK ZAWODNIKÓW
        self.assertIn("foreach (float sx in new[] { px0 - .07f, px1 + .07f }) { b.BoxMinMax(czern,", TOR)

    def test_stakes_and_tape_open_there(self):
        f = body(TOR, "static void Tyczki(", "static void Plot(")
        self.assertIn("DoWjazdu(x, z) < .8f) { lista.Add(przerwa); continue; }", f)

    def test_ground_up_to_the_edges(self):
        g = body(TOR, "public static float Grunt(float x, float z, out float ziemia, bool bunkier)", "public static float Docisk(")
        self.assertIn("float dw = DoWjazdu(x, z);", g)
        self.assertIn("Mathf.Lerp(yw - .06f, h, Smooth(0f, 4f, dw))", g)
        # the paddock's and the car park's slabs: the grass 6 cm under their edges (not the 30 cm dark band)
        self.assertIn("h = dp <= 0f ? PaddockY - .3f : Mathf.Lerp(PaddockY - .06f, h, Smooth(0f, 14f, dp));", g)
        self.assertIn("h = dk <= 0f ? Mathf.Min(h, PaddockY - .3f) : Mathf.Lerp(PaddockY - .06f, h, Smooth(0f, 8f, dk));", g)
        self.assertNotIn("h = Mathf.Lerp(PaddockY - .3f, h, Smooth(0f, 14f, dp));", g)
        # the lane's block before the track's: under the riding surface the track's own rule wins
        self.assertLess(g.index("float dw = DoWjazdu(x, z);"), g.index("if (Najblizszy(x, z, 26f"))

    def test_car_park_kerbs_buried(self):
        w = body(TOR, "static void Wjazd(", "static void WjazdNaTor(")
        self.assertEqual(w.count("PaddockY - .2f, PaddockY + kh"), 2)
        self.assertNotIn("PaddockY - .04f, PaddockY + kh", w)


class DzwiekKladow(unittest.TestCase):
    def test_own_voice_per_model(self):
        s = body(KLAD, "void Silnik()", "\n    }\n")
        self.assertIn("GlosSilnika(wolne, jazda, obroty)",s)
        self.assertIn("idle.pitch = 1f + rpm * .25f",KLAD)
        self.assertIn("drive.pitch = .78f + rpm * .62f",KLAD)
        # 16 actual pairs replace the old hash-based pitch variation.
        builder=(ROOT/"unity-city/Assets/Editor/Mistrzowie/BraxChampionsKlady.cs").read_text(encoding="utf-8")
        self.assertIn('sciezka + "idle.ogg"',builder)
        self.assertIn('sciezka + "drive.ogg"',builder)
        self.assertIn('klad.numerParku = nr;',builder)
        self.assertNotIn("foreach (char c in nazwa)",s)

    def test_audio_files(self):
        import hashlib
        folder=ROOT/'unity-city/Assets/Source/Mistrzowie/Audio/Klad'
        unique=set()
        guids=set()
        for machine in range(1,17):
            for state in ("idle","drive"):
                path=folder/f"qp_{machine:02d}_{state}.ogg"
                data=path.read_bytes()
                self.assertEqual(data[:4],b'OggS')
                self.assertGreater(len(data),15000)
                unique.add(hashlib.sha256(data).hexdigest())
                guids.add(re.search(r'guid: ([0-9a-f]{32})',Path(str(path)+'.meta').read_text()).group(1))
        self.assertEqual((len(unique),len(guids)),(32,32))

    def test_revs_in_the_air(self):
        s = body(KLAD, "void Silnik()", "\n    }\n")
        self.assertIn("if (!NaZiemi && gaz > 0f) cel = Mathf.Max(cel, .6f + .4f * gaz);", s)

    def test_rivals_heard_too(self):
        self.assertIn("if (Rywal) { Kierownica(); Silnik(); }", KLAD)

    def test_recordings_present(self):
        for f in ("klad_silnik_wolne.ogg", "klad_silnik_jazda.ogg"):
            p = ROOT / "unity-city/Assets/Source/Mistrzowie/Audio/Klad" / f
            self.assertTrue(p.is_file(), f)
            self.assertGreater(p.stat().st_size, 20000)


class SkokiNaTorze(unittest.TestCase):
    def test_the_tracks_own_jumps(self):
        przeszkody = body(TOR, "public static readonly Przeszkoda[] Przeszkody =", "};")
        self.assertGreaterEqual(przeszkody.count("Typ.Stol"), 4)        # the table-tops
        self.assertGreaterEqual(przeszkody.count("Typ.Podwojna"), 2)    # the doubles
        self.assertIn("Typ.Schodek", przeszkody)                        # the step-up
        self.assertIn("Typ.Muldy", przeszkody)                          # the whoops

    def test_tricks_scored(self):
        self.assertIn("trik == Trik.Salto ? PunktySalto : PunktyObrot", KLAD)
        self.assertIn("BraxChampionsWynikiKladow.Rodzaj.Skok", KLAD)


if __name__ == "__main__":
    unittest.main()
