"""MIASTO MISTRZÓW - the sea has a bottom and you can swim in it (owner 2.12.2026 04:05: "u Ciebie woda w morzu ... jest tafla,
taka kurwa pasek ... A pod spodem nie ma nic? Dlaczego tak zrobiłeś, jak tak nie chciałem?").

The cause: the sea was one sheet whose shader only paints the bed; under it nothing (the wet sand ends 13 cm under the water,
the quay walls 3.2 m under it), a player walking in fell through. Checks: the bed (the field's own heights, a collider), the
harbour dredged, the quay walls down to the bed, the swimming zones (no zone over wading water), the far sea's floor, the
sheet's underside (VFACE), every sea wired in (the city, the far sea, the island, the seafront), never under the safety net.
The geometry itself is checked on the real beach by morze_sim --dno (DNO_SIM OK).
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
DNO = (ED / "BraxChampionsDnoMorza.cs").read_text(encoding="utf-8")
SH = (ROOT / "unity-city/Assets/Mistrzowie/ChampionsMorze.shader").read_text(encoding="utf-8")


def stala(nazwa):
    return float(re.search(r"const float " + nazwa + r" = (-?[0-9.]+)f;", DNO).group(1))


class DnoMorza(unittest.TestCase):
    def test_the_bed_is_the_fields_own_and_safe(self):
        self.assertEqual(stala("Pod"), .15)                     # under the sand where the sand lies: the beach stays on top
        self.assertEqual(stala("Najnizej"), -18.5)              # the safety net returns the player below -20: a dive stops first
        self.assertEqual(stala("DalekoY"), -18.6)               # the far floor under the fields' deepest beds, no z-fight
        self.assertGreater(stala("Najnizej"), -20.0)
        siatka = DNO[DNO.index("public static Dno Siatka("):DNO.index("public static Func<int, int, int, int, bool> WodaPola(")]
        for t in ("float y = pole.dno[tz * pole.w + tx] - Pod;", "wys[j * (nx + 1) + i] = Mathf.Max(y, Najnizej);",
                  "dno.t.Add(a); dno.t.Add(b); dno.t.Add(c); dno.t.Add(a); dno.t.Add(c); dno.t.Add(d);",
                  "gleboko = hi + Pod < pole.sea - Brodzenie;", "y1 = pole.sea + NadWoda"):
            self.assertIn(t, siatka)
        self.assertEqual(stala("Brodzenie"), .8)                # shallower: the player wades on the bed
        self.assertIn("o.AddComponent<MeshCollider>().sharedMesh = mesh;", DNO)   # it is walked on
        self.assertIn("r.sharedMaterial = piasek;", DNO)                          # the beach's own sand (Poly Haven Aerial Sand)

    def test_the_harbour_and_its_quay_walls(self):
        self.assertEqual(stala("Port"), 10.0)
        self.assertIn("Mathf.Lerp(y, Mathf.Min(y, sea - Port), Smooth(hx - 10f, hx + 30f, x))", DNO)
        f = DNO[DNO.index("public static void Fartuch("):DNO.index("public static float DnoW(")]
        self.assertIn("Math.Abs(n.y) / dl > .5f", f)          # upright faces only: a closed box's bottom is not a wall
        self.assertIn("tr.Add(s + 1); tr.Add(s); tr.Add(s + 3); tr.Add(s + 1); tr.Add(s + 3); tr.Add(s + 2);", f)
        self.assertIn('if (m.role == "quay_wall")', DNO)

    def test_swimming_in_the_sea(self):
        st = DNO[DNO.index("public static void Strefy("):DNO.index("public static Material Piasek(")]
        for t in ("bc.isTrigger = true;", "g.AddComponent<BraxChampionsPoolSwimVolume>();", "s.waterSurface = tafla;",
                  "tafla.position = new Vector3(0f, sea, 0f);"):
            self.assertIn(t, st)
        # the zone gives the dive and the veil (the region's) - the shared player's code is not changed
        vol = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsPoolSwimVolume.cs").read_text(encoding="utf-8")
        self.assertIn("BraxChampionsPodWoda.Strefy.Add(this)", vol)
        self.assertNotIn("BraxChampionsDnoMorza", (ROOT / "unity-city/Assets/BraxGymPlayer.cs").read_text(encoding="utf-8"))

    def test_every_sea_is_wired(self):
        fnd = (ED / "BraxChampionsFoundation.cs").read_text(encoding="utf-8")
        self.assertIn('Optional("dno morza i pływanie (miasto)",()=>BraxChampionsDnoMorza.Miasto(root,BraxChampionsPlaza.PoleMiasta,d.meshes,seaLevel,', fnd)
        hor = (ED / "BraxChampionsHorizon.cs").read_text(encoding="utf-8")
        self.assertIn("BraxChampionsDnoMorza.Dalekie(root.transform, q, SeaLevel * k)", hor)
        self.assertIn('BraxChampionsDnoMorza.Willa(g, "WILLA 2 | dno morza i pływanie", pole, sea * K, "dno_morza_wyspa")', (ED / "BraxChampionsWyspaMorze.cs").read_text(encoding="utf-8"))
        self.assertIn('BraxChampionsDnoMorza.Willa(g, "WILLA 3 | dno morza i pływanie", pole, sea * K, "dno_morza_nabrzeze")', (ED / "BraxChampionsNabrzezeMorze.cs").read_text(encoding="utf-8"))
        # the city's field is made from the sand only: its sea is where the sea's meshes lie
        self.assertIn('if (m.role == "sea" || m.role == "sand_wet") wodne.Add((m.positions, m.triangles));', DNO)
        # the far sea: a floor (a quad, a box collider) and a zone over each of its rectangles
        dal = DNO[DNO.index("public static void Dalekie("):]
        self.assertIn("new Vector3(x0, DalekoY, z0)", dal); self.assertIn("bc.size = new Vector3(x1 - x0, 1f, z1 - z0);", dal)
        self.assertIn("y1 = sea + NadWoda", dal)
        # the morze_sim check of the real geometry exists
        sim = (ROOT / "unity-tools/mistrzowie/morze_sim/Program.cs").read_text(encoding="utf-8")
        self.assertIn('if (args.Length > 0 && args[0] == "--dno") return Dno(args);', sim)
        self.assertIn("BraxChampionsDnoMorza.cs", (ROOT / "unity-tools/mistrzowie/morze_sim/morze_sim.csproj").read_text(encoding="utf-8"))

    def test_the_sheet_seen_from_below(self):
        self.assertIn("Cull Off", SH); self.assertNotIn("Cull Back", SH)
        self.assertIn("half4 frag(v2f i, float facing : VFACE) : SV_Target", SH)
        spod = SH[SH.index("if (facing < 0)"):SH.index("float2 f = Pole(w, 0);")]
        for t in ("float okno = smoothstep(.62, .70, cz", "_Gleboka.rgb", "Niebo(", "UNITY_APPLY_FOG(i.fogCoord, u);", "return u;"):
            self.assertIn(t, spod)

    def test_under_the_sea_the_water_is_all_round(self):
        # 04:47 "woda ma być wodą, kurwa, a nie tylko naniesiona na górę. Jak zanurkujesz, ma być woda"
        pw = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsPodWoda.cs").read_text(encoding="utf-8")
        for t in ('pod = true; morze = z.basinId == "morze"; break;', "Morze(pod && morze, cam);",
                  "RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = morzeKolor; RenderSettings.fogDensity = morzeGestosc;",
                  "cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = morzeKolor;",
                  "RenderSettings.fog = fogByl; RenderSettings.fogColor = fogKolor; RenderSettings.fogDensity = fogGest; RenderSettings.fogMode = fogTryb;",
                  "tloKam.clearFlags = clearByl; tloKam.backgroundColor = tloByl;", "c.a *= .5f;"):
            self.assertIn(t, pw)
        self.assertIn("Morze(false, null);", pw)                                   # out of the water (or switched off): as it was
        self.assertIn('s.basinId = "morze";', DNO)
        self.assertIn("var pw = g.AddComponent<BraxChampionsPodWoda>(); pw.ekran = Zaslona();", DNO)   # the sea has it without the aquapark
        # the fog is the region's own mode (its shader variants are built): the horizon's fog is ExponentialSquared too
        self.assertIn("FogMode.ExponentialSquared", (ED / "BraxChampionsHorizon.cs").read_text(encoding="utf-8"))
        # the sand under the water: red lost with depth, the caustics on it; above the water unchanged
        pia = (ROOT / "unity-city/Assets/Mistrzowie/ChampionsPiasek.shader").read_text(encoding="utf-8")
        pod = pia[pia.index("float gl = max(-h, 0);"):]
        for t in ("if (gl > 0)", "exp(-gl * float3(.30, .085, .055))", "min(c1, c2)", "o.Emission = o.Albedo * caus * 1.3 * podW;"):
            self.assertIn(t, pod)


if __name__ == "__main__":
    unittest.main()
