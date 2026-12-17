"""The region's 3D grass (owner 23.11 17:59 "tak samo trawa ... zmienić globalnie", 18:00 "żeby ta trawa nie była płaska",
18:37 "długa, nie jest krótka, nie jest płaska", 18:38 "to jest dobra trawa"): Poly Haven Grass Bermuda 01 cards in crossed
clumps over every lawn, near the camera.

The mask and the clumps run on the real lawn in trawa_sim (the Foundation lawn: no coplanar neighbour blocks it, no clump off
its cell or in a trunk, a piece made twice is the same); here the card maker, the wiring and the numbers that must agree."""
import re
import sys
import unittest
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
RT = ROOT / "unity-city/Assets/Mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
TOOLS = ROOT / "unity-tools/mistrzowie"
sys.path.insert(0, str(TOOLS))
import trawa_bermuda  # noqa: E402

SHADER = (RT / "ChampionsTrawaKarta.shader").read_text(encoding="utf-8")
DANE = (RT / "BraxChampionsTrawa3DDane.cs").read_text(encoding="utf-8")
DRAW = (RT / "BraxChampionsTrawa3D.cs").read_text(encoding="utf-8")
MASKA = (ED / "BraxChampionsTrawa3DMaska.cs").read_text(encoding="utf-8")
BUILD = (ED / "BraxChampionsTrawa3DBuild.cs").read_text(encoding="utf-8")
EXPL = (ED / "BraxChampionsExplorer.cs").read_text(encoding="utf-8")
GRASS = (ED / "BraxChampionsGrass.cs").read_text(encoding="utf-8")
PREP = (TOOLS / "prepare_assets.py").read_text(encoding="utf-8")
SIM = (TOOLS / "trawa_sim/trawa_sim.csproj").read_text(encoding="utf-8")


def shader_default(name):
    return float(re.search(name + r' \("[^"]*", (?:Float|Range\([^)]*\))\) = ([\d.]+)', SHADER).group(1))


def const(text, name):
    return float(re.search(r'\b' + name + r' = ([\d.]+)f', text).group(1))


class Karta(unittest.TestCase):
    def test_from_poly_haven_bermuda_4k_checked(self):
        src = (TOOLS / "trawa_bermuda.py").read_text(encoding="utf-8")
        self.assertEqual(trawa_bermuda.SLUG, "grass_bermuda_01")
        self.assertIn("'https://api.polyhaven.com/files/' + SLUG", src)
        self.assertIn("get('4k', {}).get('jpg')", src)
        self.assertIn("hashlib.md5(b).hexdigest() == item['md5']", src)          # the provider's size and MD5
        self.assertEqual(dict(trawa_bermuda.MAPS), {"Diffuse": "diff", "Alpha": "alpha"})
        self.assertNotRegex(src, r"(?m)^\s*(import|from) scipy")                 # the build runner has none
        self.assertEqual((trawa_bermuda.W, trawa_bermuda.H), (2048, 1024))       # a long card: 2 : 1

    def test_prepared_with_the_region_maps(self):
        self.assertIn("import trawa_bermuda", PREP)
        self.assertIn("card=trawa_bermuda.main(DEST,DEST.parent)", PREP)
        self.assertIn("BraxChampionsTrawaKartaImport.Sciezka", BUILD)
        self.assertIn('Sciezka = "Assets/Source/Mistrzowie/Textures/grass_bermuda_01_karta.png"', BUILD)
        self.assertIn('kartaJson = Source + "trawa-karta.json"', BUILD)

    def test_label_finds_separate_plants(self):
        m = np.zeros((12, 12), bool)
        m[1:4, 1:4] = True; m[6:11, 7] = True; m[8, 1] = True
        lab, n = trawa_bermuda.label(m)
        self.assertEqual(n, 3)
        self.assertEqual(len(np.unique(lab[1:4, 1:4])), 1)
        self.assertNotEqual(lab[2, 2], lab[8, 7])

    def test_fill_leaves_no_dark_fringe(self):
        rgb = np.zeros((16, 16, 3), np.float32); al = np.zeros((16, 16), np.float32)
        rgb[4:8, 4:8] = (60, 120, 30); al[4:8, 4:8] = 1
        out = trawa_bermuda.fill(rgb, al)
        self.assertTrue(np.allclose(out[5, 5], (60, 120, 30), atol=1))          # the plant keeps its colour
        self.assertGreater(out[0, 15].min(), 25)                                  # far from it: its colour, not black
        self.assertAlmostEqual(float(out[0, 15][1] / out[0, 15][0]), 2.0, places=1)

    def test_root_shade_measured_like_the_shader(self):
        self.assertEqual(trawa_bermuda.NASADA, shader_default("_Nasada"))
        self.assertEqual(trawa_bermuda.NASADA_PAS, shader_default("_NasadaPas"))
        self.assertIn("public float nasada = .55f, nasada_pas = 1.6f;", BUILD)
        self.assertIn("float nasada = lerp(_Nasada, 1, saturate(IN.uv_MainTex.y * _NasadaPas));", SHADER)
        self.assertIn("info.linear_nasada", BUILD)                                # the tint uses the shaded mean

    def test_imported_without_thinning_far_away(self):
        self.assertIn("t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .5f;", BUILD)
        self.assertIn("t.alphaIsTransparency = true", BUILD)
        self.assertIn("a.format = TextureImporterFormat.ASTC_6x6", BUILD)
        self.assertIn("t.wrapMode = TextureWrapMode.Clamp", BUILD)


class Shader(unittest.TestCase):
    def test_cut_out_lit_as_the_lawn_and_no_shadow_caster(self):
        self.assertIn('Shader "Braxhorn/ChampionsTrawaKarta"', SHADER)
        self.assertIn("alphatest:_Cutoff", SHADER)
        self.assertIn("noforwardadd", SHADER)                                   # no extra pass for each street lamp
        self.assertIn("Cull Off", SHADER)
        self.assertIn("#pragma multi_compile_instancing", SHADER)
        self.assertIn('"Queue"="AlphaTest"', SHADER)
        self.assertIn("FallBack Off", SHADER)                                     # no opaque quads in the depth / shadows
        self.assertNotIn("addshadow", SHADER)
        self.assertNotIn("o.Normal", SHADER)                                      # the clump's up normal: lit as the lawn

    def test_grass_keeps_its_full_height(self):
        self.assertNotIn("v.vertex.xyz *= f;", SHADER)
        self.assertIn("1.0 - smoothstep(poczatek, koniec, d)", SHADER)
        self.assertIn("float2 komorka = floor(IN.uv_MainTex", SHADER)
        self.assertIn("step(prog + .0001, IN.krycie)", SHADER)
        self.assertNotIn("sin(dot(", SHADER)
        self.assertNotIn("v.vertex.y *=", SHADER)

    def test_the_lawns_own_tone(self):
        for p in ("_MacroTile", "_MacroMix", "_MacroMean", "_DryMix", "_DryMean", "_DryThr", "_DryGain", "_Stripe", "_StripeMix"):
            self.assertIn(p, SHADER)
        self.assertIn('foreach (var p in new[] { "_MacroTile", "_MacroMix", "_MacroMean", "_DryMix", "_DryMean", "_DryThr", "_DryGain", "_Stripe", "_StripeMix" })', BUILD)
        self.assertIn('m.SetTexture("_LawnTex", grass.GetTexture("_MainTex"));', BUILD)
        self.assertIn("var cel = BraxChampionsGrass.LawnLinear();", BUILD)
        self.assertIn("var cel=LawnLinear();", GRASS)                             # one lawn green for both


class Rozmiary(unittest.TestCase):
    def test_long_grass_the_owner_chose(self):
        self.assertEqual(const(BUILD, "KartaSzer"), .48)
        self.assertEqual(const(BUILD, "KartaWys"), .24)                          # 24 cm (x .85-1.2 x .85-1.2 in height)
        self.assertEqual(const(BUILD, "Krok"), .22)
        self.assertIn("draw.krok = Krok * K;", BUILD)

    def test_reach_agrees_between_the_shader_the_build_and_the_drawer(self):
        self.assertEqual(const(BUILD, "Zasieg"), shader_default("_Zasieg"))
        self.assertEqual(const(BUILD, "Blisko"), shader_default("_Blisko"))
        self.assertEqual(const(BUILD, "Pas"), shader_default("_Pas"))
        self.assertIn('m.SetFloat("_Zasieg", Zasieg); m.SetFloat("_Blisko", Blisko); m.SetFloat("_Pas", Pas);', BUILD)
        self.assertIn("draw.zasieg = Zasieg;", BUILD)

    def test_data_layout(self):
        self.assertIn("public const int Komorek = 32;", DANE)
        self.assertIn("public const int BajtowLatki = Komorek * Komorek / 8;", DANE)
        self.assertIn("for (int cz = 0; cz < N; cz++) for (int j = 0; j < 4; j++) bity.Add((byte)(l.wynik[cz] >> (8 * j)));", MASKA)
        self.assertIn("return (bity[o + (b >> 3)] & (1 << (b & 7))) != 0;", DANE)


class Rysowanie(unittest.TestCase):
    def test_main_camera_only_no_shadows_batches_of_1023(self):
        self.assertIn("[DefaultExecutionOrder(10000)]", DRAW)
        self.assertIn("Graphics.DrawMeshInstanced(siatka, 0, material, zbior[j], ile[j], mpb[j], ShadowCastingMode.Off, true, gameObject.layer, cam, LightProbeUsage.Off);", DRAW)
        self.assertIn("zbior[i] = new Matrix4x4[1023];", DRAW)
        self.assertIn("if (ile[j] == zbior[j].Length) Wyslij(j, cam);", DRAW)

    def test_bounded_nearest_first(self):
        self.assertIn("int nowe = Mathf.Min(braki.Count, Mathf.Max(1, naKlatke));", DRAW)
        self.assertIn("braki.Sort();", DRAW)
        self.assertIn("int r = d2.CompareTo(b.d2);", DRAW)
        self.assertIn("if (wolne.Count < 96) wolne.Push(f);", DRAW)
        self.assertLess(DRAW.index("Przygotuj(braki[i].klucz, kaw)"), DRAW.index("GeometryUtility.CalculateFrustumPlanes"))

    def test_one_budget_per_piece_not_per_elevation(self):
        self.assertIn("mapa[k] = f; gotowe.Add(f);", DRAW)
        self.assertIn("l < dane.Latek && dane.latkaKawalek[l] == k", DRAW)
        self.assertEqual(DRAW.count("dane.Kepy("), 1)
        self.assertIn("if (pierwsza[k] < 0 || mapa[k] != null) continue;", DRAW)

    def test_automatic_density(self):
        self.assertIn("case BraxGrafika.Tryb.Niska: return Mathf.Min(zasieg, 9f);", DRAW)
        self.assertIn("case BraxGrafika.Tryb.Srednia: return Mathf.Min(zasieg, 12f);", DRAW)
        self.assertIn("if (wolno > 2f) { cel = Mathf.Max(zasiegMin, cel - 3f); wolno = 0f; }", DRAW)
        self.assertIn("biezacyZasieg = Mathf.MoveTowards(biezacyZasieg, cel, 1.5f * Mathf.Min(dt, .1f));", DRAW)
        self.assertIn("mpb[j].SetFloat(IdZasieg, koniec);", DRAW)

    def test_clumps_are_always_the_same(self):
        self.assertNotIn("Random", DANE)
        self.assertNotIn("Time.", DANE)
        self.assertIn("wynik.Add(Matrix4x4.TRS(new Vector3(bx + x, y - .01f, bz + z), Quaternion.Euler(tx, yaw, tz), new Vector3(sc, sc * wys, sc)));", DANE)
        self.assertIn("if (a == b) continue;", DANE)

    def test_no_rotated_copies(self):
        self.assertNotIn("ZrobHoryzont(", DRAW)
        self.assertNotIn("ZrobDaleki(", DRAW)
        self.assertNotIn("Matrix4x4.TRS(", DRAW)
        self.assertIn("f.kepy[indeks[Pula(k, i)]++] = bufor[i]", DRAW)
        self.assertEqual(DRAW.count("Graphics.DrawMeshInstanced("), 1)

    def test_every_root_once(self):
        self.assertIn("return h < 1u ? 0 : h < 2u ? 1 : h < 4u ? 2 : h < 8u ? 3 : h < 16u ? 4 : 5;", DRAW)
        self.assertIn("uint)i)) & 31u;", DRAW)
        buckets = [sum(h>=n for n in (1,2,4,8,16)) for h in range(32)]
        self.assertEqual([buckets.count(j) for j in range(6)], [1,1,2,4,8,16])
        for n in (0,1,31,784,2049):
            groups=np.array([buckets[i%32] for i in range(n)],dtype=int)
            end=np.cumsum(np.bincount(groups,minlength=6))
            cursor=np.r_[0,end[:-1]]
            order=[None]*n
            for i,j in enumerate(groups):
                self.assertIsNone(order[cursor[j]])
                order[cursor[j]]=i
                cursor[j]+=1
            self.assertEqual(sorted(order), list(range(n)))

    def test_monotone_coverage_and_full_height(self):
        self.assertIn("float koniec = Mathf.Lerp(biezacyZasieg, dal, Udzial[j]);", DRAW)
        self.assertIn("(.38f - .07f * j)", DRAW)
        shares = [float(x.strip().rstrip("f")) for x in re.search(r"Udzial = [{]([^}]+)", DRAW).group(1).split(",")]
        self.assertEqual(len(shares),6)
        self.assertEqual(shares,sorted(set(shares),reverse=True))
        for full,far in ((9,36),(7.5,36),(12,60),(15,90),(7.5,90)):
            d = np.linspace(0,far+1,4097)
            for los in (0,.3,.7,1):
                cover=np.zeros_like(d)
                for j,(u,weight) in enumerate(zip(shares,[1,1,2,4,8,16])):
                    end=full+(far-full)*u
                    near=full+(end-full)*(.38-.07*j)
                    a,b=near+.2*(end-near)*los,end-.15*(end-near)*(1-los)
                    self.assertTrue(full<=a<b<=far)
                    t=np.clip((d-a)/(b-a),0,1)
                    cover+=(1-t*t*(3-2*t))*weight/32
                self.assertTrue(np.all(cover[d<=full]==1))
                self.assertTrue(np.all(cover[d>=far]==0))
                self.assertTrue(np.all(np.diff(cover)<=1e-10))
                self.assertLess(np.max(-np.diff(cover)),.014)

    def test_reach_per_mode(self):
        self.assertIn("case BraxGrafika.Tryb.Niska: return 36f;", DRAW)
        self.assertIn("case BraxGrafika.Tryb.Srednia: return 60f;", DRAW)
        self.assertIn("default: return 90f;", DRAW)
        self.assertIn("dal = Mathf.MoveTowards(dal, Horyzont(),", DRAW)
        self.assertIn("x * x + y * y + z * z >= zasieg2[j]", DRAW)

    def test_reserve_and_hysteresis(self):
        self.assertIn("float r = dal + margines + 2f * kaw, zw = r + kaw;", DRAW)
        self.assertIn("mapa[f.klucz] = null;", DRAW)
        self.assertIn("margines = kaw * .71f;",DRAW)
        self.assertGreater(.71,2**-.5)
        self.assertGreater(2*const(BUILD,"Kawalek"),70/15)
        self.assertIn("start * start * (3f - 2f * start)",DRAW)

    def test_ground_shared_and_playing_fields_clear(self):
        self.assertIn('m.shader.name == "Braxhorn/OsiedleTrawa"',BUILD)
        self.assertIn("WspolnePodloze(lawnR, grass, zdjecie);",BUILD)
        self.assertIn("mats[i] = grass;",BUILD)
        self.assertIn("WykluczBoiska(scene, maska)",BUILD)
        self.assertIn("WykluczonaNawierzchnia.IsMatch(m.name)",BUILD)


    def test_rescan_reuses_generated_drawer(self):
        self.assertIn("All<BraxChampionsTrawa3D>(scene).Where(t => t.gameObject.name == nazwaTrawy)",BUILD)
        self.assertIn("var draw = poprzednie.FirstOrDefault();", BUILD)
        self.assertIn("for (int i = 1; i < poprzednie.Count; i++) UnityEngine.Object.DestroyImmediate(poprzednie[i]);", BUILD)

    def test_slope_rows_do_not_skip_filled_cells(self):
        self.assertIn("int od = Mathf.Max(0, (int)(gz * s / kom) - 1);", DANE)
        self.assertIn("int doWiersza = Mathf.Min(Komorek - 1, (int)((gz + 1) * s / kom));", DANE)
        for n in (24,28,32,48):
            s=np.float32(8/n)
            for gz in range(n):
                rows=np.minimum(31,((gz+np.arange(1024,dtype=np.float32)/1024)*s/.25).astype(int))
                self.assertLessEqual(max(0,int(gz*s/.25)-1),rows.min())
                self.assertGreaterEqual(min(31,int((gz+1)*s/.25)),rows.max())

class Maska(unittest.TestCase):
    def test_lawns_and_what_stands_on_them(self):
        self.assertIn('if (m.shader && m.shader.name == "Braxhorn/ChampionsGrass") return !m.HasProperty("_Blade") || m.GetFloat("_Blade") < .5f;', BUILD)
        self.assertIn('m.shader.name == "Braxhorn/OsiedleTrawa"', BUILD)
        self.assertLess(BUILD.index('WykluczonaNawierzchnia.IsMatch(m.name)'), BUILD.index('m.shader.name == "Braxhorn/ChampionsGrass"'))
        self.assertIn('mats[i] = grass;', BUILD)
        self.assertLess(BUILD.index('WspolnePodloze(lawnR, grass, zdjecie)'), BUILD.index('UnityEngine.Object.DestroyImmediate(c);'))
        self.assertLess(BUILD.index('WykluczBoiska(scene, maska)'), BUILD.index('maska.Zakoncz();'))
        if "static bool SamePhoto(" in BUILD:  # ci_czesc2.patch scans the same material slots in batches
            self.assertIn("if (SamePhoto(m, zdjecie)) return true;", BUILD)
            self.assertIn('return field.objectReferenceInstanceIDValue == photo.GetInstanceID();', BUILD)
            self.assertIn('return mat.GetTexture("_MainTex") == photo;', BUILD)
            self.assertIn("lawn = Trawnik(material, zdjecie)", BUILD)
            self.assertIn("if (lawnSlots != null && lawnSlots.Contains(s)) continue;", BUILD)
        else:
            self.assertIn('if (zdjecie && m.HasProperty("_MainTex") && m.GetTexture("_MainTex") == zdjecie) return true;', BUILD)
            self.assertIn("if (s < mats.Length && Trawnik(mats[s], zdjecie)) continue;", BUILD)
        self.assertIn("if (len < 1e-8f || Mathf.Abs(n.y) / len < .95f) continue;", BUILD)   # the lawn's top only
        self.assertIn("players.Any(p => r.transform.IsChildOf(p))", BUILD)          # the player walks through it
        self.assertIn("if (ymax <= minY + .005f || ymin >= maxY + wysokosc) return;", MASKA)
        self.assertIn("if (ymin < l.y + wysokosc && ymax > l.y + .005f) { l.blok[cz] |= maska; any = true; }", MASKA)
        self.assertEqual(const(BUILD, "Przeszkody"), .8)

    def test_soil_rings_read_as_the_lawn_shader_reads_them(self):
        self.assertIn('var rect = grass.GetVector("_MaskRect");', BUILD)
        self.assertIn("gleba.GetPixelBilinear(u, vMaski).r > ZiemiaOd", BUILD)
        self.assertIn("u >= 0f && u <= 1f && vMaski >= 0f && vMaski <= 1f", BUILD)
        self.assertIn("all(uvMaski >= 0.0) && all(uvMaski <= 1.0)", (RT / "ChampionsGrass.shader").read_text(encoding="utf-8"))
        self.assertIn("{ wrapMode = TextureWrapMode.Clamp }", BUILD)

    def test_edge_margin_across_pieces_and_gentle_slopes(self):
        self.assertIn("foreach (var l in lista) if (Math.Abs(l.yq - yq) <= 2) r |= l.trawnik[cz] & ~l.blok[cz];", MASKA)
        self.assertIn("l.wynik[cz] = r & lewy & prawy & dol & gora;", MASKA)

    def test_no_closure_over_out_parameters(self):
        # CS1628 (found by trawa_sim before Unity): the strip's extent is gathered in locals, then returned
        self.assertIn("xmin = lo; xmax = hi;", MASKA)


class Wpiecie(unittest.TestCase):
    def test_built_with_the_exploration_scene_before_it_is_split(self):
        i = EXPL.index("SmallThingsLayers(scene);")
        j = EXPL.index("BraxChampionsTrawa3DBuild.Generate(scene, rig.transform);")
        k = EXPL.index("rig.AddComponent<BraxChampionsWydajnosc>().kamera = camera;")
        self.assertLess(i, j); self.assertLess(j, k)
        if "public static void FinishGrass(Scene scene)" in EXPL:
            phase = EXPL.split("public static void FinishGrass(Scene scene)", 1)[1].split("\n    }", 1)[0]
            generate = phase.index("BraxChampionsTrawa3DBuild.Generate(scene, rig);")
            pause = phase.index("if (BraxChampionsTrawa3DBuild.Paused) return;")
            check = phase.index("All<BraxChampionsTrawa3D>(scene).Length != 1")
            self.assertLess(generate, pause)
            self.assertLess(pause, check)
            self.assertLess(check, phase.index("EditorSceneManager.SaveScene(scene, ScenePath)"))

    def test_replaces_the_old_blades(self):
        self.assertIn("foreach (var c in All<BraxClaudeTrawa>(scene).ToList())", BUILD)
        self.assertIn("UnityEngine.Object.DestroyImmediate(c);", BUILD)

    def test_warns_instead_of_failing(self):
        # missing card or lawn: the build goes on with the flat lawn, named in the log
        self.assertIn('BraxBuildQuality.Warn("A1_TRAWA_3D_MISSING', BUILD)
        self.assertIn('BraxBuildQuality.Warn("A1_TRAWA_3D_EMPTY', BUILD)

    def test_simulator_runs_the_real_code(self):
        self.assertIn('Include="../../../unity-city/Assets/Mistrzowie/BraxChampionsTrawa3DDane.cs"', SIM)
        self.assertIn('Include="../../../unity-city/Assets/Editor/Mistrzowie/BraxChampionsTrawa3DMaska.cs"', SIM)

    def test_new_files_have_their_own_guids(self):
        guids = {}
        for f in ("Mistrzowie/ChampionsTrawaKarta.shader", "Mistrzowie/BraxChampionsTrawa3D.cs", "Mistrzowie/BraxChampionsTrawa3DDane.cs",
                  "Editor/Mistrzowie/BraxChampionsTrawa3DBuild.cs", "Editor/Mistrzowie/BraxChampionsTrawa3DMaska.cs"):
            meta = (ROOT / "unity-city/Assets" / (f + ".meta")).read_text(encoding="utf-8")
            g = re.search(r"guid: ([0-9a-f]{32})", meta).group(1)
            self.assertNotIn(g, guids); guids[g] = f


if __name__ == "__main__":
    unittest.main()
