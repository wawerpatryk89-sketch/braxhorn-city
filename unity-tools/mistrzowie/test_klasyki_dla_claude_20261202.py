"""MIASTO MISTRZÓW - 2.12.2026 (owner 16:44 "Tak, puszczaj"): etap=klasyki opens the owner's classics pack in Actions and
hands it to the executor encrypted for him alone (klasyki/wyjmij_dla_claude.py). Checked here: the round trip (a stand-in
pack encrypted, then opened with the matching private key byte for byte), nothing readable in the output, and the
workflow job isolated - no Unity, no APK, no other job running with it."""
import importlib.util
import os
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WF = (ROOT / ".github/workflows/mistrzowie-apk.yml").read_text(encoding="utf-8")
SKRYPT = ROOT / "unity-tools/mistrzowie/klasyki/wyjmij_dla_claude.py"


def job(name):
    i = WF.index("\n  " + name + ":\n")
    j = re.search(r"\n  [a-z][a-z0-9_-]*:\n", WF[i + 1:])
    return WF[i:i + 1 + j.start()] if j else WF[i:]


class RoundTrip(unittest.TestCase):
    def test_encrypted_for_the_key_and_back(self):
        tmp = Path(tempfile.mkdtemp())
        try:
            priv, pub = tmp / "priv.pem", tmp / "pub.pem"
            subprocess.run(["openssl", "genpkey", "-algorithm", "RSA", "-pkeyopt", "rsa_keygen_bits:2048", "-out", str(priv)], check=True, capture_output=True)
            subprocess.run(["openssl", "pkey", "-in", str(priv), "-pubout", "-out", str(pub)], check=True, capture_output=True)
            pack = tmp / "pack"; (pack / "oryginal").mkdir(parents=True); (pack / "pojazdy_klasyki_01").mkdir()
            (pack / "oryginal/nysa_bus_tripo.glb").write_bytes(os.urandom(70000))
            (pack / "pojazdy_klasyki_01/klasyk_nysa_bus_korpus.glb").write_bytes(b"glTF" + os.urandom(5000))
            spec = importlib.util.spec_from_file_location("wyjmij", SKRYPT); W = importlib.util.module_from_spec(spec)
            sys.path.insert(0, str(SKRYPT.parent)); spec.loader.exec_module(W)
            zrodla = tmp / "zrodla"; (zrodla / "oryginal/sketchfab_muzeum").mkdir(parents=True)
            (zrodla / "oryginal/sketchfab_muzeum/fiat_125p.glb").write_bytes(b"glTF" + os.urandom(9000))
            zrodla2 = tmp / "zrodla2"; (zrodla2 / "oryginal/gpt_wlasciciel").mkdir(parents=True)
            (zrodla2 / "oryginal/gpt_wlasciciel/fiat_125p_gpt.glb").write_bytes(b"glTF" + os.urandom(7000))
            zrodla3 = tmp / "zrodla3"; (zrodla3 / "oryginal/gpt_wlasciciel").mkdir(parents=True)
            (zrodla3 / "oryginal/gpt_wlasciciel/nysa_milicja_gpt.glb").write_bytes(b"glTF" + os.urandom(6000))
            zrodla4 = tmp / "zrodla4"; (zrodla4 / "oryginal/gpt_wlasciciel").mkdir(parents=True)
            (zrodla4 / "oryginal/gpt_wlasciciel/syrena_105_gpt.glb").write_bytes(b"glTF" + os.urandom(5000))
            kopie = {"braxhorn-sklep-klasyki-01": pack, "braxhorn-mistrzowie-stajnia-zrodla-20261202": zrodla,
                     "braxhorn-mistrzowie-stajnia-zrodla-20261202-2": zrodla2, "braxhorn-mistrzowie-stajnia-zrodla-20261202-3": zrodla3,
                     "braxhorn-mistrzowie-stajnia-zrodla-20261202-4": zrodla4}
            wzor = {n: {str(f.relative_to(d)): f.read_bytes() for f in d.rglob("*") if f.is_file()} for n, d in kopie.items()}
            W.PUB = pub; W.M.open_pack = lambda name, t: kopie.get(name); W.LISTA = tmp / "bez-listy.txt"
            self.assertEqual(W.PACKS, tuple(kopie))
            out = tmp / "out"; os.environ["KLUCZ"] = "test"; argv = sys.argv
            try:
                sys.argv = ["x", str(out)]; self.assertEqual(W.main(), 0)
            finally:
                sys.argv = argv; os.environ.pop("KLUCZ", None)
            self.assertEqual(sorted(p.name for p in out.iterdir()), ["klasyki.tar.enc", "klucz.enc", "sha256.txt"])
            blob = (out / "klasyki.tar.enc").read_bytes()
            self.assertTrue(blob.startswith(b"Salted__"))
            self.assertNotIn(b"nysa_bus_tripo", blob)                       # no readable name, no readable byte
            k = tmp / "k"
            subprocess.run(["openssl", "pkeyutl", "-decrypt", "-inkey", str(priv), "-pkeyopt", "rsa_padding_mode:oaep",
                            "-pkeyopt", "rsa_oaep_md:sha256", "-in", str(out / "klucz.enc"), "-out", str(k)], check=True, capture_output=True)
            back = tmp / "back"; back.mkdir()
            dec = subprocess.run(["openssl", "enc", "-d", "-aes-256-cbc", "-pbkdf2", "-iter", "200000", "-md", "sha256", "-pass",
                                  "file:" + str(k), "-in", str(out / "klasyki.tar.enc")], check=True, capture_output=True).stdout
            subprocess.run(["tar", "-x", "-C", str(back)], input=dec, check=True)
            for n, pliki in wzor.items():                                   # both packs, each in its own folder, byte for byte
                self.assertEqual(len(pliki), 2 if n.endswith("klasyki-01") else 1)
                for f, dane in pliki.items():
                    self.assertEqual((back / n / f).read_bytes(), dane)
            # a key that is not the executor's opens nothing
            other = tmp / "other.pem"
            subprocess.run(["openssl", "genpkey", "-algorithm", "RSA", "-pkeyopt", "rsa_keygen_bits:2048", "-out", str(other)], check=True, capture_output=True)
            r = subprocess.run(["openssl", "pkeyutl", "-decrypt", "-inkey", str(other), "-pkeyopt", "rsa_padding_mode:oaep",
                                "-pkeyopt", "rsa_oaep_md:sha256", "-in", str(out / "klucz.enc")], capture_output=True)
            self.assertNotEqual(r.returncode, 0)
        finally:
            shutil.rmtree(tmp)

    def test_public_key_only(self):
        pub = (ROOT / "unity-tools/mistrzowie/klasyki/odbiorca_claude_pub.pem").read_text()
        self.assertTrue(pub.startswith("-----BEGIN PUBLIC KEY-----"))
        for p in (ROOT / "unity-tools/mistrzowie/klasyki").iterdir():
            self.assertNotIn("PRIVATE KEY", p.read_text(errors="ignore") if p.is_file() and p.suffix in (".pem", ".key", ".txt") else "")


class Lista(unittest.TestCase):
    def test_the_list_file_names_real_packs_only(self):
        spec = importlib.util.spec_from_file_location("wyjmij_l", SKRYPT); W = importlib.util.module_from_spec(spec)
        sys.path.insert(0, str(SKRYPT.parent)); spec.loader.exec_module(W)
        n = W.wybrane(); self.assertTrue(n)
        j = job("classics-for-executor")
        for name in n:
            self.assertTrue((ROOT / "unity-city/Prywatne" / name / "manifest.json").exists(), name)
            self.assertIn("unity-city/Prywatne/" + name + "/", j)                     # the job checks the pack out
        self.assertIn("unity-tools/mistrzowie/klasyki/paczki_dla_wykonawcy.txt", j)
        tmp = Path(tempfile.mkdtemp())
        try:
            W.LISTA = tmp / "l.txt"; self.assertEqual(W.wybrane(), W.PACKS)            # no file: the default packs
            W.LISTA.write_text("../x\n"); self.assertRaises(SystemExit, W.wybrane)     # never a path
        finally:
            shutil.rmtree(tmp)


class SourceOnlyPack(unittest.TestCase):
    def test_a_manifest_without_files_opens_and_is_checked_whole(self):
        src = (ROOT / "unity-tools/mistrzowie/install_owner_media.py").read_text(encoding="utf-8")
        body = src[src.index("def open_pack("):src.index("def main(")]
        self.assertNotIn('manifest["files"]', body)                         # KeyError on the sources pack (2.12)
        self.assertIn('manifest.get("files", {})', body)
        self.assertIn('sha256(tar) != manifest["tarSha256"]', body)
        import json
        m = json.loads((ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-stajnia-zrodla-20261202/manifest.json").read_text())
        self.assertNotIn("files", m); self.assertNotIn("target", m); self.assertEqual(len(m["tarSha256"]), 64)

    def test_his_gpt_fiat_kept_as_it_came(self):
        """2.12 21:20: the Fiat 125p he sent (made by GPT) is in the repository, encrypted like every pack of his - a source,
        not a game pack (no target: the shop's installer and CI never stage it)"""
        import hashlib, json
        k = ROOT / "unity-city/Prywatne/braxhorn-sklep-klasyki-01"
        for pack, pliki in (("braxhorn-mistrzowie-stajnia-zrodla-20261202-2", ("oryginal/gpt_wlasciciel/fiat_125p_gpt.glb",)),
                            # 22:05: the Nysa MILICJA and the two 126p, and the Poly Haven textures their interiors were dressed with
                            ("braxhorn-mistrzowie-stajnia-zrodla-20261202-3", ("oryginal/gpt_wlasciciel/nysa_milicja_gpt.glb", "oryginal/gpt_wlasciciel/maluch_126p_classic_gpt.glb",
                                                                               "oryginal/gpt_wlasciciel/maluch_126p_tuning_gpt.glb", "oryginal/polyhaven_1k/leather_white_diff_1k.jpg")),
                            # 22:42-23:13: the Syrena 105, the Polonez Caro Tuning and both Trabant 601 ("Nowe do stajni")
                            ("braxhorn-mistrzowie-stajnia-zrodla-20261202-4", ("oryginal/gpt_wlasciciel/syrena_105_gpt.glb", "oryginal/gpt_wlasciciel/polonez_caro_tuning_gpt.glb",
                                                                               "oryginal/gpt_wlasciciel/trabant_601_tuning_gpt.glb", "oryginal/gpt_wlasciciel/trabant_601_classic_gpt.glb",
                                                                               "oryginal/ZRODLA-4.md"))):
            d = ROOT / "unity-city/Prywatne" / pack
            m = json.loads((d / "manifest.json").read_text(encoding="utf-8"))
            self.assertNotIn("target", m)
            for f in pliki: self.assertIn(f, m["files"])
            self.assertEqual(sorted(p.name for p in d.iterdir()), ["manifest.json"] + [p["name"] for p in m["parts"]] + ["recipient.crt", "recipient.pem.enc"])
            for part in m["parts"]:
                b = (d / part["name"]).read_bytes()
                self.assertEqual(len(b), part["bytes"]); self.assertEqual(hashlib.sha256(b).hexdigest(), part["sha256"])
                self.assertLessEqual(len(b), 100 * 1024 * 1024)                                # GitHub's limit of one file
                self.assertNotIn(b"glTF", b[:4096]); self.assertNotIn(b"gpt_wlasciciel", b)     # nothing readable
            for f in ("recipient.crt", "recipient.pem.enc"): self.assertEqual((d / f).read_bytes(), (k / f).read_bytes())


class Workflow(unittest.TestCase):
    def test_the_choice_and_the_isolation(self):
        self.assertIn("options: [apk, sceny, aktualizacja, biblioteka, klasyki]", WF)
        self.assertIn("inputs.etap != 'biblioteka' && inputs.etap != 'klasyki'", job("exploration-apk"))
        self.assertIn("inputs.etap == 'aktualizacja'", job("champions-content-update"))
        self.assertIn("inputs.recovery_run != ''", job("recover-existing-apk"))
        j = job("classics-for-executor")
        # 8.12.2026 (właściciel 02:25 "co to są za testy, że padają? Trzeba to naprawić"): never on a push either (only when the owner starts it)
        self.assertIn("if: ${{ github.event_name != 'push' && inputs.etap == 'klasyki' && inputs.recovery_run == '' }}", j)
        self.assertNotIn("unity-builder", j)
        self.assertNotIn("BuildPlayer", j)
        for t in ("unity-city/Prywatne/braxhorn-sklep-klasyki-01/", "unity-city/Prywatne/braxhorn-mistrzowie-stajnia-zrodla-20261202/",
                  "unity-city/Prywatne/braxhorn-mistrzowie-stajnia-zrodla-20261202-2/",
                  "unity-city/Prywatne/braxhorn-mistrzowie-stajnia-zrodla-20261202-4/",
                  "unity-tools/mistrzowie/install_owner_media.py",
                  "unity-tools/mistrzowie/klasyki/wyjmij_dla_claude.py", "unity-tools/mistrzowie/klasyki/odbiorca_claude_pub.pem",
                  "KLUCZ: ${{ secrets.BRAXHORN_KEYSTORE_PASS }}", "retention-days: 3", "persist-credentials: false"):
            self.assertIn(t, j)
        # only the encrypted files go up
        self.assertIn("klasyki-dla-claude/klasyki.tar.enc", j)
        self.assertIn("klasyki-dla-claude/klucz.enc", j)
        self.assertIn("(inputs.etap == 'biblioteka' || inputs.etap == 'klasyki') && format('-{0}', inputs.etap) || ''", WF)


if __name__ == "__main__":
    unittest.main()
