"""R1: eksport ucięty limitem czasu zachowuje tekstury i kończy się na następnej maszynie (#238, #255)."""
import json
import os
from pathlib import Path
import subprocess
import tempfile
import time
import unittest
from unittest.mock import patch

import yaml

import r1_zrodla
import unity_cache

ROOT = Path(__file__).resolve().parents[2]
NOWE = "d" * 40


def porownanie(**zmiany):
    return dict(dict(status="ahead", merge_base_commit={"sha": r1_zrodla.BAZA_SHA},
                     files=[{"filename": r1_zrodla.WORKFLOW}]), **zmiany)


class WersjaSwiata(unittest.TestCase):
    baza = {"run_id": r1_zrodla.BAZA_RUN, "sha": r1_zrodla.BAZA_SHA}

    def test_poprawka_workflow_eksportuje_swiat_254(self):
        r1_zrodla.potwierdz_sha(self.baza, NOWE, "eksport", lambda _: porownanie())

    def test_inna_zmiana_etap_lub_przebieg_sa_odrzucane(self):
        for diff in (porownanie(files=[{"filename": "unity-city/Assets/Editor/BraxGymBuild.cs"}]),
                     porownanie(files=[{"filename": r1_zrodla.WORKFLOW, "previous_filename": "unity-city/x.cs"}]),
                     porownanie(status="diverged"), porownanie(files=[]),
                     porownanie(merge_base_commit={"sha": "e" * 40})):
            with self.subTest(diff=diff), self.assertRaises(ValueError):
                r1_zrodla.potwierdz_sha(self.baza, NOWE, "eksport", lambda _: diff)
        for wznow in ("", "swiat", "import", "3:9"):
            with self.subTest(wznow=wznow), self.assertRaises(ValueError):
                r1_zrodla.potwierdz_sha(self.baza, NOWE, wznow, lambda _: porownanie())
        for inny in (dict(self.baza, run_id="1"), dict(self.baza, sha="e" * 40)):
            with self.subTest(inny=inny), self.assertRaises(ValueError):
                r1_zrodla.potwierdz_sha(inny, NOWE, "eksport", lambda _: porownanie())

    def test_library_ma_profil_swiata_a_nie_poprawki(self):
        with tempfile.TemporaryDirectory() as tmp:
            def profil(**env):
                with patch.dict(os.environ, dict({"R1_SERIA": "41", "R1_SHA_BAZY": ""}, **env)):
                    return unity_cache.profile(tmp, "miasto", "6000.0.58f2")
            stary = profil(GITHUB_SHA=r1_zrodla.BAZA_SHA)
            self.assertEqual(stary, profil(GITHUB_SHA=NOWE, R1_SHA_BAZY=r1_zrodla.BAZA_SHA))
            self.assertNotEqual(stary, profil(GITHUB_SHA=NOWE))


class LimitEksportu(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.jobs = yaml.safe_load((ROOT / r1_zrodla.WORKFLOW).read_text(encoding="utf-8"))["jobs"]
        cls.lista = cls.jobs["android-apk"]["steps"]
        cls.kroki = {s["id"]: s for s in cls.lista if "id" in s}

    def uruchom(self, run, tmp, programy, **env):
        for nazwa, tresc in programy.items():
            plik = Path(tmp) / nazwa
            plik.write_text(tresc, encoding="utf-8")
            plik.chmod(0o755)
        return subprocess.run(["bash", "-e", "-c", run], cwd=tmp, check=True, capture_output=True, text=True,
                              env=dict(os.environ, PATH=str(tmp) + os.pathsep + os.environ["PATH"], **env))

    def test_tylko_limit_czasu_a_nie_blad_kompilacji_pozwala_zapisac_eksport(self):
        teraz = int(time.time())
        for termin, limit, zapis in ((teraz - 60, True, True), (teraz + 3600, False, True),   # #255, #257
                                     (teraz + 268 * 60, False, False), (None, False, False)):  # szybki błąd
            with self.subTest(termin=termin), tempfile.TemporaryDirectory() as tmp:
                (Path(tmp) / "unity-city").mkdir()
                if termin:
                    (Path(tmp) / "unity-city/rejon-ci.txt").write_text(f"rejon=miasto\ntermin={termin}\n")
                wynik = Path(tmp) / "out"
                wynik.touch()
                self.uruchom(self.kroki["kontener"]["run"], tmp, {"docker": "#!/bin/sh\nexit 0\n"},
                             GITHUB_OUTPUT=str(wynik), MINUTY="274")
                self.assertEqual("limit=true" in wynik.read_text(), limit)
                self.assertEqual("zapis=true" in wynik.read_text(), zapis)

    def test_zapis_library_poprzedza_jedno_dokonczenie(self):
        pack, dalej = self.kroki["library_pack"]["if"], self.kroki["eksport_limit"]["if"]
        self.assertIn("(inputs.wznow != 'eksport' || steps.kontener.outputs.zapis == 'true')", pack)
        for warunek in ("inputs.ponowienie != 'tak'", "steps.kontener.outputs.limit == 'true'",
                        "steps.library_pack.outputs.saved == 'true'", "steps.durable_upload.outputs.saved == 'true'"):
            self.assertIn(warunek, dalej)
        kolejnosc = [s.get("id") for s in self.lista]
        self.assertEqual(sorted(("kontener", "library_pack", "durable_upload", "eksport_limit"), key=kolejnosc.index),
                         ["kontener", "library_pack", "durable_upload", "eksport_limit"])

    def test_ponowna_proba_tylko_po_awarii_narzedzia(self):
        kod = (ROOT / "unity-tools/updates/r1-checkpoint-257.patch").read_text(encoding="utf-8")
        self.assertEqual(kod.count("+                r=BuildPipeline.BuildPlayer(opcje);"), 1)
        for warunek in ("osobnyGradle&&", "BuildResult.Failed", "MinutDoTerminu()>=35", 'Contains("Segmentation fault")'):
            self.assertIn(warunek, kod)
        self.assertEqual([l for l in kod.splitlines() if l.startswith("+++ ")],
                         ["+++ b/unity-city/Assets/Editor/BraxGymBuild.cs"])

    def test_czas_na_zapis_po_limicie(self):
        with tempfile.TemporaryDirectory() as tmp:
            (Path(tmp) / "unity-city").mkdir()
            (Path(tmp) / "unity-city/rejon-ci.txt").write_text("rejon=miasto\n")
            wynik = Path(tmp) / "out"
            run = self.kroki["czas_unity"]["run"].replace("${{ steps.rejon.outputs.rejon }}", "miasto")
            self.uruchom(run, tmp, {}, GITHUB_OUTPUT=str(wynik), R1_MIASTO="true", R1_EKSPORT="true",
                         LIMIT_ZADANIA_MIN="355", LIMIT_KROKU_MIN="285", ZAPISY_MIN="40", RESZTA_MIN="130",
                         START_ZADANIA=str(int(time.time()) - 41 * 60))
            minuty = int(wynik.read_text().split("minutes=")[1])
            self.assertGreaterEqual(355 - 41 - minuty, 45)   # tyle zostaje na Library po ucięciu Unity
            self.assertGreaterEqual(minuty, 255)             # dość na pełną drugą kompresję (~250 min)

    def test_dokonczenie_bierze_swiat_z_pierwotnego_przebiegu(self):
        job = self.jobs["kontynuacja-r1"]
        self.assertIn("inputs.zapis_zrodel || github.run_id", job["steps"][0]["env"]["ZRODLA"])
        gh = ("#!/usr/bin/env python3\nimport json, os, sys\na=sys.argv[1:]\n"
              "if a[0] == 'api': print(os.environ['GITHUB_SHA'] if any('/git/ref/' in x for x in a) else '0')\n"
              "else: open(os.environ['ARGS_FILE'], 'w').write(json.dumps(a))\n")
        with tempfile.TemporaryDirectory() as tmp:
            args = Path(tmp) / "args.json"
            self.uruchom(job["steps"][0]["run"], tmp, {"gh": gh}, ARGS_FILE=str(args), GITHUB_SHA=NOWE,
                         GITHUB_REPOSITORY=r1_zrodla.REPOSITORY, GITHUB_REF_NAME=r1_zrodla.BRANCH,
                         GITHUB_RUN_ID="77", WZNOW="eksport", SERIA="50821395492",
                         ZRODLA=r1_zrodla.BAZA_RUN, PONOWIENIE="tak")
            wyslane = json.loads(args.read_text())
        for pole in ("zapis_zrodel=" + r1_zrodla.BAZA_RUN, "wznow=eksport", "ponowienie=tak", "zrodlo=" + NOWE):
            self.assertIn(pole, wyslane)


if __name__ == "__main__":
    unittest.main()
