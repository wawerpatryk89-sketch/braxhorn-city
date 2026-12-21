"""Zapis postępu miasta (BraxPostep + postep_miasta.py + workflow) — testy bez Unity i bez sieci."""
import io
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import unittest

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(ROOT / "unity-tools" / "claude"))
import etap_r1
import postep_miasta as pm  # noqa: E402
import android_build_cache as abc  # noqa: E402

ASSETS = ROOT / "unity-city" / "Assets"
KLUCZ = "miasto-android-0123456789abcdef"


def zrob_postep(projekt, klucz=KLUCZ, zapis=3, scena=True, stat=True, meta=True):
    kat = projekt / "Assets/PlayableGenerated/Postep"
    z = kat / f"z{zapis:03d}"
    z.mkdir(parents=True, exist_ok=True)
    if scena:
        (z / "BraxhornCity_postep.unity").write_text("%YAML 1.1\n")
        if meta:
            (z / "BraxhornCity_postep.unity.meta").write_text("guid: 1\n")
    if stat:
        (z / "statyczne.bin").write_bytes(b"BPS1....")
    (kat / "postep.json").write_text(json.dumps(dict(
        klucz=klucz, rejon="miasto", zapis=zapis, przebieg=1, kroki=["a", "b"],
        katalog=f"Assets/PlayableGenerated/Postep/z{zapis:03d}",
        scena=f"Assets/PlayableGenerated/Postep/z{zapis:03d}/BraxhornCity_postep.unity")))


class Sprawdz(unittest.TestCase):
    def test_przejscie_na_nowy_runner_wymaga_postepu(self):
        with tempfile.TemporaryDirectory() as d:
            projekt = Path(d)
            zrob_postep(projekt)
            znacznik = projekt / "numer-postepu.txt"
            znacznik.write_text("3")
            self.assertEqual(etap_r1.nastepny(projekt, KLUCZ, "2:1", "3", znacznik), "3:2")
            etap_r1.wznow(projekt, KLUCZ, "3:2", False)
            for start in ("3:2", "2:2", "swiat"):
                with self.subTest(start=start), self.assertRaises(ValueError):
                    etap_r1.nastepny(projekt, KLUCZ, start, "3", znacznik)
            with self.assertRaises(ValueError):
                etap_r1.nastepny(projekt, KLUCZ, "", "2", znacznik)
            with self.assertRaises(ValueError):
                etap_r1.wznow(projekt, KLUCZ, "4:2", False)
            with self.assertRaises(ValueError):
                etap_r1.wznow(projekt, "inny-klucz", "3:2", False)
            with self.assertRaises((OSError, ValueError)):
                etap_r1.wznow(projekt, KLUCZ, "swiat", False)

    def test_kompletny(self):
        with tempfile.TemporaryDirectory() as d:
            zrob_postep(Path(d))
            self.assertEqual(pm.sprawdz(d, KLUCZ), (3, 2))

    def test_inny_klucz_brak_sceny_stanu_meta(self):
        for kw, klucz in ((dict(), "miasto-android-INNYKLUCZ00"), (dict(scena=False), KLUCZ), (dict(stat=False), KLUCZ), (dict(meta=False), KLUCZ)):
            with tempfile.TemporaryDirectory() as d:
                zrob_postep(Path(d), **kw)
                with self.assertRaises((ValueError, OSError)):
                    pm.sprawdz(d, klucz)

    def test_sciezka_poza_postepem(self):
        with tempfile.TemporaryDirectory() as d:
            zrob_postep(Path(d))
            p = Path(d) / pm.STAN
            s = json.loads(p.read_text()); s["scena"] = "Assets/../../etc/passwd"; p.write_text(json.dumps(s))
            with self.assertRaises(ValueError):
                pm.sprawdz(d, KLUCZ)


class Pakowanie(unittest.TestCase):
    def test_migawka_w_obie_strony(self):
        """Migawka (układ jak build/postep/z<N>) → tar świata → przywrócenie do projektu z checkoutem: zapis jest kompletny,
        pliki z checkoutu (ProjectSettings) nie są nadpisywane, .meta zasobów źródłowych wracają."""
        with tempfile.TemporaryDirectory() as d:
            stage, proj = Path(d) / "z003", Path(d) / "projekt"
            zrob_postep(stage)
            (stage / "Assets/PlayableGenerated/ClaudeRegion/Meshes").mkdir(parents=True)
            (stage / "Assets/PlayableGenerated/ClaudeRegion/Meshes/postep003_00000.asset").write_text("mesh")
            (stage / "Assets/Source/Claude/PolyHaven/x").mkdir(parents=True)
            (stage / "Assets/Source/Claude/PolyHaven/x/diffuse.jpg.meta").write_text("guid: 2\n")
            (stage / "ProjectSettings").mkdir()
            (stage / "ProjectSettings/ProjectSettings.asset").write_text("z migawki")
            (proj / "ProjectSettings").mkdir(parents=True)
            (proj / "ProjectSettings/ProjectSettings.asset").write_text("z checkoutu")
            buf = io.BytesIO()
            abc.pack(stage, buf, pm.SCOPE, KLUCZ, world_only=True)
            buf.seek(0)
            self.assertTrue(abc.restore(proj, buf, pm.SCOPE, KLUCZ, world_only=True))
            self.assertEqual(pm.sprawdz(proj, KLUCZ)[0], 3)
            self.assertEqual((proj / "ProjectSettings/ProjectSettings.asset").read_text(), "z checkoutu")
            self.assertTrue((proj / "Assets/Source/Claude/PolyHaven/x/diffuse.jpg.meta").is_file())
            self.assertTrue((proj / "Assets/PlayableGenerated/ClaudeRegion/Meshes/postep003_00000.asset").is_file())

    def test_inny_zakres_odrzucony(self):
        with tempfile.TemporaryDirectory() as d:
            stage = Path(d) / "z001"; zrob_postep(stage, zapis=1)
            buf = io.BytesIO(); abc.pack(stage, buf, pm.SCOPE, KLUCZ, world_only=True); buf.seek(0)
            with self.assertRaises(ValueError):
                abc.restore(Path(d) / "p", buf, "6000.0.58f2-Android-miasto", KLUCZ, world_only=True)

    @unittest.skipUnless(shutil.which("zstd") and shutil.which("openssl"), "zstd/openssl")
    def test_szyfrowanie(self):
        with tempfile.TemporaryDirectory() as d:
            stage = Path(d) / "z002"; zrob_postep(stage, zapis=2)
            os.environ["KLUCZ"] = "test-haslo"
            try:
                a = Path(d) / "a.enc"
                self.assertGreater(pm.spakuj(stage, KLUCZ, a), 0)
                proj = Path(d) / "proj"; proj.mkdir()
                dec = subprocess.run("openssl enc -d -aes-256-cbc -pbkdf2 -in '%s' -pass env:KLUCZ | zstd -d -q" % a, shell=True, capture_output=True, check=True).stdout
                self.assertTrue(abc.restore(proj, io.BytesIO(dec), pm.SCOPE, KLUCZ, world_only=True))
                self.assertEqual(pm.sprawdz(proj, KLUCZ)[0], 2)
            finally:
                del os.environ["KLUCZ"]


class Wysylacz(unittest.TestCase):
    def test_najnowsza_migawka_tylko_gotowa(self):
        with tempfile.TemporaryDirectory() as d:
            k = Path(d)
            for n in (1, 2, 4):
                (k / f"z{n:03d}").mkdir()
            for n in (1, 2):
                (k / f"z{n:03d}.gotowe").write_text("x")
            (k / "z005.tmp").mkdir()   # w trakcie tworzenia — bez znacznika
            self.assertEqual(pm.najnowsza(k)[0], 2)
            (k / "z004.gotowe").write_text("x")
            self.assertEqual(pm.najnowsza(k)[0], 4)

    def test_indeks_i_czesci(self):
        s = dict(klucz=KLUCZ, zapis=2, sha256="a" * 64, bytes=10, parts=[dict(name="postep-1-1-" + "b" * 12 + "-0000.enc", bytes=10, sha256="c" * 64)])
        pm.sprawdz_snapshot(s)
        for zly in (dict(s, bytes=11), dict(s, klucz="x"), dict(s, parts=[dict(s["parts"][0], name="../x.enc")])):
            with self.assertRaises(ValueError):
                pm.sprawdz_snapshot(zly)
        self.assertTrue(pm.tag_wydania("refs/heads/a").startswith("unity-ci-postep-miasto-"))
        self.assertNotEqual(pm.tag_wydania("refs/heads/a"), pm.tag_wydania("refs/heads/b"))


def czytaj(rel):
    return (ASSETS / rel).read_text(encoding="utf-8")


class KodUnity(unittest.TestCase):
    def test_kroki_rejonu_z_zapisem(self):
        s = czytaj("Editor/Claude/Region/BraxRegion.cs")
        step = s[s.index("static void Step(string name, Action action, bool koniecEtapu"):]
        step = step[:step.index("\n    }\n")]
        self.assertLess(step.index("BraxPostep.Pomin(name)"), step.index("BraxPostep.PrzedKrokiem(name)"))
        self.assertLess(step.index("BraxPostep.PrzedKrokiem(name)"), step.index("action()"))
        self.assertIn("if (BraxPostep.Zatrzymano) return;", step)
        self.assertLess(step.index("action()"), step.index("BraxPostep.PoKroku(name, koniecEtapu)"))
        # kontynuacja nie zeruje raportu i losowania
        self.assertRegex(s, r"if \(!BraxPostep\.Wznowienie\)\s*\{\s*Rep = new Report\(\);\s*Rnd = new System\.Random\(20261030\);")
        # przed ogonem rejonu strażnik z zapasem na obróbkę miasta
        self.assertIn("BraxPostep.PrzedKrokiem(\"(po krokach rejonu", s)
        variants = [s]
        if "BraxBydgoszcz.OsiedleGeometria(root)" in s:
            # #209: te same dwa końcowe kroki są w rozłącznych gałęziach if/else.
            before, split = s.split("if (BraxPostep.Aktywny)", 1)
            staged, rest = split.split("\n            else\n            {", 1)
            single, after = rest.split("\n            }", 1)
            self.assertIn("BraxBydgoszcz.OsiedleGeometria(root)", staged)
            self.assertIn("BraxBydgoszcz.Apply(root)", single)
            variants = [before + branch + after for branch in (staged, single)]
        for variant in variants:
            names = re.findall(r'Step\("([^"]+)"', variant)
            self.assertEqual(len(names), len(set(names)), "nazwy kroków muszą być jednoznaczne w każdym przebiegu")

    def test_ogon_renowacji_i_miasta(self):
        r = czytaj("Editor/CityRebuild/BraxCityRebuild.cs")
        ogon = r[r.index("public static void Ogon()"):]
        self.assertLess(ogon.index("BraxRegion.Apply(world,root);"), ogon.index("if(BraxPostep.Zatrzymano)return;"))
        self.assertLess(ogon.index("if(BraxPostep.Zatrzymano)return;"), ogon.index("BraxR1MorzeMistrzow.ZastosujMorze(root)"))
        self.assertEqual(r.count("BraxRegion.Apply(world,root);"), 1)
        c = czytaj("Editor/BraxCityBuild.cs")
        self.assertIn("public static void KontynuujMiasto(BraxGymPlayer player,bool renovation)", c)
        self.assertLess(c.index("reports.Add(new AreaReport"), c.index("BraxCityRebuild.Apply(world,root.transform,physics)"))
        self.assertIn("if(!BraxPostep.Zatrzymano)PoMiescie(player,renovation);", c)

    def test_build_kontynuacja_i_sprzatanie(self):
        g = czytaj("Editor/BraxGymBuild.cs")
        bi = g[g.index("private static void BuildInternal("):g.index("static void BuildZPostepu(")]
        self.assertLess(bi.index("BraxRejonBuildu.ZPamieci(target"), bi.index("BraxPostep.JestPostep()"))
        self.assertLess(bi.index("BraxPostep.JestPostep()"), bi.index("BraxPostep.Start(postepMozliwy)"))
        self.assertLess(bi.index("BraxPostep.Start(postepMozliwy)"), bi.index("EditorSceneManager.NewScene"))
        self.assertLess(bi.index("BraxPostepRefs.Ustaw("), bi.index("BraxCityBuild.AttachCity("))
        self.assertLess(bi.index("BraxCityBuild.AttachCity("), bi.index("BraxPostep.KoniecPrzebiegu(rejon,t0)"))
        self.assertIn("OgonBuildu(scene,gym,solids,runtime,", bi)
        self.assertIn("static void OgonBuildu(", g)
        self.assertEqual(g.count("BraxPostep.Sprzatnij()"), 2)
        for m in re.finditer(r"BraxPostep\.Sprzatnij\(\)", g):
            self.assertIn("ZapiszZnacznik", g[max(0, m.start() - 200):m.start()], "sprzątanie postępu dopiero po znaczniku gotowego świata")

    def test_wznowienie_przed_siatkami(self):
        g = czytaj("Editor/BraxGymBuild.cs")
        etap = g[g.index("static void BuildZPostepu("):g.index("static void PrzygotujPrzedSiatkami(")]
        after_market = "const string PoMarkecie" in etap
        guard = " && !BraxPostep.Pomin(PoMarkecie)" if after_market else ""
        self.assertIn("if(!BraxPostep.Pomin(BraxPostep.PoOprawach)" + guard + ") BraxCityBuild.KontynuujMiasto", etap)
        ogon = g[g.index("static void OgonBuildu("):]
        granice = ["if(!BraxPostep.Pomin(BraxPostep.PoOprawach))", "PrzygotujPrzedSiatkami("]
        if after_market:
            granice += ["PoKroku(PoMarkecie, true)", "BraxPostep.KoniecPrzebiegu(", "return;",
                        "KontrolePoMarkecie(scene,fullCity,osiedle)"]
        if "const string PoSzybachR1" in etap:
            self.assertIn("if(!BraxPostep.Pomin(PoSzybachR1))", ogon[:ogon.index("KontrolePoMarkecie(")])
            # #221 had 18 GiB headroom and skipped the old 16 GiB gate.
            region = ogon.split("KontrolePoMarkecie(scene,fullCity,osiedle)", 1)[1].split("PoKroku(PoSzybachR1, true)", 1)[0]
            self.assertNotIn("WolneGB", region)
            self.assertEqual(region.count("if("), 1)
            self.assertIn("if(fullCity && !osiedle && !sceneOnly && BraxPostep.Aktywny)", region)
            granice += ["PoKroku(PoSzybachR1, true)",
                        "BraxPostep.KoniecPrzebiegu(", "return;", "OprawyPoKontrolachR1(scene,fullCity,osiedle)"]
        granice += ["BraxPostep.OddzielSiatki()", "BraxPostep.KoniecPrzebiegu(", "return;", "BraxClaudeSiatki.Apply("]
        offset = 0
        for marker in granice:
            offset = ogon.index(marker, offset) + len(marker)
        self.assertIn("BraxRejonBuildu.EtapamiR1", g)
        self.assertIn("PoKroku(PoOprawach, true)", czytaj("Editor/Claude/BraxPostep.cs"))

    def test_oddzielne_etapy_szyb_i_lamp(self):
        g = czytaj("Editor/BraxGymBuild.cs")
        if "const string PoSzybachR1" not in g:
            self.assertIn("PoOprawach", g)
            return
        ogon = g.split("static void OgonBuildu(", 1)[1]
        sekcja = ogon.split("if(!BraxPostep.Pomin(PoSzybachR1))", 1)[1].split("OprawyPoKontrolachR1(", 1)[0]
        self.assertEqual(sekcja.count("PoKroku(PoSzybachR1, true)"), 1)
        self.assertIn("if(!BraxPostep.Zatrzymano) throw", sekcja)
        self.assertIn("return;", sekcja)
        lampy = czytaj("Editor/Claude/BraxClaudeBezSwiecenia.cs")
        self.assertIn("finally { AssetDatabase.StopAssetEditing(); }", lampy)
        self.assertIn("if (etapR1) ZapiszKopieR1(kopie);", lampy)
        self.assertLess(lampy.index("RozpocznijZapisR1"), lampy.index("r.GetSharedMaterials"))
        self.assertLess(lampy.index("SaveAssetIfDirty"), lampy.index("ZakonczZapisR1"))

    def test_zapis_postepu(self):
        p = czytaj("Editor/Claude/BraxPostep.cs")
        z = p[p.index("public static bool Zapisz(string dlaczego)"):p.index("static int UtrwalSiatki(")]
        order = ["BraxPostepStatyczne.Przygotuj()", "UtrwalSiatki(scene", "AssetDatabase.SaveAssets()", "EditorSceneManager.SaveScene(scene, sciezka, true)",
                 "BraxPostepStatyczne.Zapisz(migawka", "File.Move(tmp, PlikStanu)", "Migawka(nr)"]
        idx = [z.index(o) for o in order]
        self.assertEqual(idx, sorted(idx), "kolejność zapisu: stan → siatki → zasoby → kopia sceny → opis obiektów → wskaźnik → migawka CI")
        self.assertIn("StopPonizejGB", p); self.assertIn("/sys/fs/cgroup/memory.max", p); self.assertIn("MemAvailable", p)
        self.assertIn("etap-postep.txt", p)
        s = czytaj("Editor/Claude/BraxPostepStatyczne.cs")
        for w in ("\"BraxPostep\"", "\"BraxRejonBuildu\""):
            self.assertIn(w, s)
        self.assertIn("GlobalObjectId.GetGlobalObjectIdsSlow", s)
        self.assertIn("GlobalObjectId.GlobalObjectIdentifiersToObjectsSlow", s)
        r = czytaj("Editor/BraxRejonBuildu.cs")
        self.assertIn("public static double MinutDoTerminu()", r)

    def test_bydgoszcz_siatki_razem(self):
        b = czytaj("Editor/Claude/Region/BraxBydgoszcz.cs")
        w = b[b.index("static void Wczytaj(Transform cityRoot"):]
        w = w[:w.index("int barier = Bezpiecznie(")]
        kolejnosc = [w.index(x) for x in ("var rekordy = BraxR1StadionDane.Rekordy(daneBYD, ns, sciezka)",
            "if (mieszkania) rekordy = BraxR1BlokiDane.Polacz(rekordy, sciezka)",
            "foreach (var r in rekordy)", "AssetDatabase.StartAssetEditing();")]
        self.assertEqual(kolejnosc, sorted(kolejnosc))
        if "sealed class EtapBydgoszczy" in b:
            self.assertIn("grupy = grupy, mieszkania = mieszkania", w)
            self.assertIn("var grupy = etap.grupy; bool mieszkania = etap.mieszkania;", w)
        petla = w[kolejnosc[2]:kolejnosc[3]]
        self.assertNotIn("BraxZapisAssetu.Utworz(mesh", petla, "siatki Bydgoszczy zapisywane razem po pętli, nie po jednej")
        self.assertIn("doZapisu.Add(new KeyValuePair<Mesh, string>(mesh", petla)
        self.assertLess(w.index("AssetDatabase.StartAssetEditing();"), w.index("BraxZapisAssetu.Utworz(kv.Key, kv.Value)"))
        self.assertIn("finally { AssetDatabase.StopAssetEditing(); }", w)


try:
    import yaml
except ImportError:  # pragma: no cover
    yaml = None


@unittest.skipIf(yaml is None, "PyYAML")
class Workflow(unittest.TestCase):
    def test_encrypted_world_handoff_requires_exact_bytes(self):
        handoff = next(s for s in self.steps if s.get("id") == "world_handoff")
        upload = next(s for s in self.steps if s.get("id") == "world_artifact")
        self.assertEqual(upload["with"]["compression-level"], 0)
        self.assertEqual(len(upload["with"]["path"].splitlines()), 2)
        name = upload["with"]["name"]
        for pattern, value in (("github.run_id", "220"), ("github.run_attempt", "2"), ("github.sha", "a"*40)):
            name = name.replace("${{ " + pattern + " }}", value)
        # Użyj identycznego skryptu pobrania, ale bez dotykania zdalnego repozytorium.
        fake = """
gh() {
    if [ "$1" = api ]; then
      case "$*" in
        *artifacts?per_page=100*)
          python3 -c 'import json,os; a=dict(name=os.environ["EXPECTED_NAME"], expired=os.environ["CASE"]=="expired", digest="sha256:"+"f"*64, size_in_bytes=9); print(json.dumps(dict(artifacts=[a]*(2 if os.environ["CASE"]=="duplicate" else 1))))';;
        *head_sha*) printf 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\n';;
        *) echo 2;;
      esac
      return
    fi
    test "$1 $2 $3" = 'run download 220'
    test "$7" = "$EXPECTED_NAME"
    out="$9/city-world.tar.zst.enc"
    printf '%s' encrypted > "$out"
    sha256sum "$out" | cut -d' ' -f1 > "$out.sha256"
    case "$CASE" in
      corrupt) printf x >> "$out";;
      missing) rm "$out";;
      checksum) printf bad > "$out.sha256";;
      link) mv "$out" "$out.src"; ln -s "$out.src" "$out";;
    esac
}
"""
        for case in ("exact", "corrupt", "missing", "checksum", "link", "cross-sha", "wrong-run", "expired", "duplicate"):
            with self.subTest(case=case), tempfile.TemporaryDirectory() as folder:
                env = dict(os.environ, RUNNER_TEMP=folder, GITHUB_OUTPUT=folder+"/out", CASE=case,
                           GITHUB_REPOSITORY="fixture/repo", EXPECTED_NAME=name,
                           PREVIOUS="221" if case == "wrong-run" else "220",
                           GITHUB_SHA=("b" if case == "cross-sha" else "a")*40)
                proc = subprocess.run(["bash", "-c", fake + handoff["run"]], cwd=folder, env=env, capture_output=True)
                accepted = case == "exact"
                self.assertEqual(proc.returncode == 0, accepted, proc.stderr)
                self.assertEqual(Path(folder, "city-world.tar.zst.enc").exists(), accepted)
                self.assertEqual(Path(folder, "out").exists(), accepted)

    def test_numer_wyslanego_zapisu_w_bash(self):
        step = next(s["run"] for s in self.steps if s.get("id") == "postep_save")
        start = step.index("if [ -f build/Android/etap-postep.txt ]; then")
        check = step[start:step.index("sudo rm -rf build/postep", start)]
        for nr, wyslany, ok in [(12, 12, True), (12, 11, False), (12, None, False),
                               (0, 0, False), (None, 2, False), ("abc", "abc", False)]:
            with self.subTest(nr=nr, wyslany=wyslany), tempfile.TemporaryDirectory() as d:
                a = Path(d) / "build/Android"
                a.mkdir(parents=True)
                (a / "etap-postep.txt").touch()
                if nr is not None:
                    (a / "numer-postepu.txt").write_text(str(nr))
                if wyslany is not None:
                    p = Path(d) / "postep/postep-wyslany.json"
                    p.parent.mkdir()
                    p.write_text(json.dumps({"wyslany": wyslany}))
                proc = subprocess.run(["bash", "-e", "-c", check], cwd=d, capture_output=True,
                                      env=dict(os.environ, RUNNER_TEMP=d))
                self.assertEqual(proc.returncode == 0, ok, proc.stderr)

    def setUp(self):
        d = yaml.safe_load((ROOT / ".github/workflows/claude-region-build.yml").read_text())
        self.steps = d["jobs"]["android-apk"]["steps"]
        self.names = [s.get("name", "") for s in self.steps]

    def idx(self, frag):
        m = [i for i, n in enumerate(self.names) if frag in n]
        self.assertEqual(len(m), 1, frag)
        return m[0]

    def test_kolejnosc(self):
        world = self.idx("Przywroc sprawdzony checkpoint miasta")
        odczyt = self.idx("Zapis postepu miasta - odczyt")
        wysylacz = self.idx("Wysylacz zapisow postepu w tle")
        unity = self.idx("Kompilacja aplikacji Android (APK)")
        etap = self.idx("Etap 1 z 2")
        ostatni = self.idx("Zapis postepu - ostatnia migawka")
        lib = self.idx("Pamiec Library Unity dla Androida - pelny zapis z Bee")
        self.assertTrue(world < odczyt < wysylacz < unity < etap < ostatni < lib)
        s = self.steps
        self.assertIn("steps.world_restore.outputs.restored != 'true'", s[odczyt]["if"])
        self.assertIn("always()", s[ostatni]["if"])
        self.assertIn("pilnuj", s[wysylacz]["run"]); self.assertIn("nohup", s[wysylacz]["run"])
        self.assertIn("6000.0.58f2-Android-miasto-postep", s[odczyt]["run"])
        self.assertIn("etap-postep.txt", s[etap]["run"])
        apk = self.idx("Wgraj APK do ukrytego wydania")
        self.assertIn("steps.etap.outputs.postep != 'true'", s[apk]["if"])
        swap = self.idx("Plik wymiany 10 GB")
        self.assertIn("oom_score_adj", s[swap]["run"])


if __name__ == "__main__":
    unittest.main()
