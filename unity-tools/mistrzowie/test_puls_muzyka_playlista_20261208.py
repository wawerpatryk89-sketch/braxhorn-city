"""Właściciel 8.12.2026 21:12: "Tu masz muzykę, którą musimy dać do pulsa. Wszystko ma być zapętlone, ale żeby nie leciała
tylko jedna muzyka zawsze, nie wiem, za każdym razem jak się wejdzie, to leci inna"; "Jak powiedzmy wejście i wyjście,
przełącza muzykę. Ale jest wszystko razem zapętlone".

Jego 5 utworów (Dj Stone x3, Dj Rally & Dj Crash, HYSTERIA Chomentowo 2003) zaszyfrowane w paczce, rozpakowywane w CI poza
Gitem; w PULS grają NA ZMIANĘ z setem z balkonu: każde wejście do sali = następny utwór od początku, koniec utworu =
następny, lista w kółko, nowa gra zaczyna od kolejnego; światła biją w rytm mapy uderzeń każdego utworu."""
import hashlib
import json
import math
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PACK = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-puls-muzyka-20261208"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
RT = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsPulsPlaylista.cs").read_text(encoding="utf-8")
EF = (ED / "BraxChampionsPulsEfekty.cs").read_text(encoding="utf-8")
PULS = (ED / "BraxChampionsPuls.cs").read_text(encoding="utf-8")
INST = (ROOT / "unity-tools/mistrzowie/install_owner_media.py").read_text(encoding="utf-8")
UTWORY = ("dj_stone_music_dont_stop", "dj_stone_let_the_music_move_your_soul", "dj_stone_unbelievable",
          "dj_rally_dj_crash_technologic_style", "hysteria_bydgoszcz_team_chomentowo_2003")


def sha(b):
    return hashlib.sha256(b).hexdigest()


class Paczka(unittest.TestCase):
    def test_zaszyfrowana_kompletna(self):
        m = json.loads((PACK / "manifest.json").read_text(encoding="utf-8"))
        pliki = set(m["files"])
        for u in UTWORY:
            self.assertIn("muzyka/%s.mp3" % u, pliki); self.assertIn("muzyka/%s.json" % u, pliki)
        self.assertIn("muzyka/lista.json", pliki); self.assertIn("oryginal/zrodlo.txt", pliki)
        self.assertEqual(len(pliki), 12)
        self.assertIn("Tu masz muzykę, którą musimy dać do pulsa", m["source"])
        dj = json.loads((ROOT / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-balkon-dj-01/manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["recipientCertificateSha256"], dj["recipientCertificateSha256"])   # the same certificate as every pack
        self.assertEqual(sha((PACK / "recipient.crt").read_bytes()), m["recipientCertificateSha256"])
        for p in m["parts"]:
            b = (PACK / p["name"]).read_bytes()
            self.assertEqual(len(b), p["bytes"]); self.assertEqual(sha(b), p["sha256"])
            self.assertLessEqual(len(b), 90 * 1024 * 1024)                                     # GitHub: < 100 MB a file
            for jawne in (b"LAME", b"Xing", b"uderzenia", b"Dj Stone", b"HYSTERIA", b"ID3\x03", b"ID3\x04"):
                self.assertNotIn(jawne, b[:4 << 20] + b[-(4 << 20):], jawne)                   # nothing readable in it
        self.assertEqual(b"".join((PACK / p["name"]).read_bytes()[:4] for p in m["parts"][:1])[:1], b"\x30")   # DER: a SEQUENCE

    def test_godzinny_set_hysteria_poza_gra(self):
        """owner 21:28: "ten teraz godzinny set, co Ci wysłałem, to może go wypierdol i zostaw tylko tamte muzyki krótsze";
        "Ten jeden set, co mieliśmy i tamte muzyczki krótsze" - HYSTERIA stays only in the encrypted pack"""
        sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
        import install_owner_media as iom
        self.assertEqual(iom.PULS_MUZYKA_BEZ, ("hysteria_bydgoszcz_team_chomentowo_2003",))
        with tempfile.TemporaryDirectory() as tmp:
            muz, out = Path(tmp) / "pack", Path(tmp) / "out"
            (muz / "muzyka").mkdir(parents=True)
            for u in UTWORY:
                (muz / "muzyka" / (u + ".mp3")).write_bytes(b"x"); (muz / "muzyka" / (u + ".json")).write_text("{}")
            (muz / "muzyka" / "lista.json").write_text(json.dumps({"utwory": [{"plik": u + ".mp3", "mapa": u + ".json", "tytul": u, "bpm": 140, "sekundy": 1} for u in UTWORY]}), encoding="utf-8")
            n, ile = iom.stage_puls_music(muz, out)
            staged = sorted(p.name for p in out.iterdir())
            lista = json.loads((out / "lista.json").read_text(encoding="utf-8"))
        self.assertEqual(ile, 4); self.assertEqual(n, 9)
        self.assertEqual([u["plik"] for u in lista["utwory"]], [u + ".mp3" for u in UTWORY[:4]])
        self.assertFalse(any("hysteria" in f for f in staged), staged)
        self.assertEqual(len(staged), 9)
        # the hall's list (21:33 "Nie, set ma być pierwszy, tak jak był"): the set from R1's balcony FIRST, then his four
        i, j = EF.index("foreach (var u in l.utwory)"), EF.index("var set = SetZBalkonu(out var mapa);")
        self.assertLess(j, i)
        self.assertIn("if (set) wynik.Add(new Utwor { klip = set,", EF)

    def test_w_ci_poza_gitem(self):
        self.assertIn('PULS_MUZYKA = "braxhorn-mistrzowie-puls-muzyka-20261208"', INST)
        self.assertIn('PULS_MUZYKA_DIR = ROOT / "unity-city/Assets/Source/Prywatne/Miasto/puls_muzyka"', INST)
        self.assertIn('muz = open_pack(PULS_MUZYKA, tmp)', INST)
        self.assertIn('n, ile = stage_puls_music(muz, PULS_MUZYKA_DIR)', INST)
        self.assertIn("unity-city/Assets/Source/Prywatne/", (ROOT / ".gitignore").read_text(encoding="utf-8"))
        self.assertIn("unity-city/Prywatne/braxhorn-*/", (ROOT / ".github/workflows/mistrzowie-apk.yml").read_text(encoding="utf-8"))
        self.assertIn("mod.main()", (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8"))


class Playlista(unittest.TestCase):
    def test_wczytanie_w_buildzie(self):
        self.assertIn('public const string MuzykaDir = "Assets/Source/Prywatne/Miasto/puls_muzyka/";', EF)
        self.assertIn("st.loadType = AudioClipLoadType.Streaming; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = .3f;", EF)
        self.assertIn('[Serializable] class UtworListy { public string plik, mapa, tytul; public float bpm, sekundy; }', EF)
        # the balcony's set (the music the hall had) first, then his tracks - nothing taken away
        i, j = EF.index("foreach (var u in l.utwory)"), EF.index("var set = SetZBalkonu(out var mapa);")
        self.assertLess(j, i)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI PULS_MUZYKA: brak muzyki właściciela', EF)

    def test_podpieta_do_muzyki_sali(self):
        self.assertIn("var lista = BraxChampionsPulsEfekty.Playlista();", PULS)
        self.assertIn("var pl = g.gameObject.AddComponent<BraxChampionsPulsPlaylista>();", PULS)
        self.assertIn("pl.mapy = mapy.ToArray(); pl.mapaOd = od.ToArray(); pl.mapaIle = ile.ToArray();", PULS)
        self.assertLess(PULS.index("var mz = g.gameObject.AddComponent<BraxClaudeMuzyka>();"), PULS.index("var pl = g.gameObject.AddComponent<BraxChampionsPulsPlaylista>();"))

    def test_zasady_odtwarzania(self):
        self.assertIn("if (teraz && !wSrodku && !pierwszy && slyszany) Ustaw(Nastepny(), true);", RT)   # every later entry: the next
        self.assertIn("if (teraz) slyszany = true;", RT)
        self.assertIn("slyszany = wSrodku;", RT)                                                          # changed outside: still to hear
        self.assertIn("bool juz = slyszany; Ustaw(biezacy, false); slyszany = juz;", RT)
        self.assertIn("int Nastepny() => (biezacy + 1) % utwory.Length;", RT)                             # round and round
        self.assertIn("if (t >= L - .15f || t + 5f < ostatniCzas) { Ustaw(Nastepny(), true); return; }", RT)   # the end: the next
        self.assertIn("if (biezacy < 0) { biezacy = 0; slyszany = false; }", RT)                         # a game starts with the set
        self.assertNotIn("PlayerPrefs", RT)
        self.assertIn("swiatla.mapa = mapyUtworow[biezacy];", RT)
        self.assertIn("src.Stop(); src.clip = klip; src.time = 0f;", RT)
        self.assertIn("ostatniCzas = 0f;", RT)                                                            # no second switch
        self.assertNotIn("UnityEditor", RT)
        meta = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsPulsPlaylista.cs.meta").read_text(encoding="utf-8")
        self.assertRegex(meta, r"guid: [0-9a-f]{32}")

    def test_symulacja(self):
        """the component's rules walked (21:33 "set ma być pierwszy, tak jak był"): 5 tracks - 0 the balcony's set, 1-4 his;
        Brax comes from outside, goes in, out, in; tracks end"""
        n = 5
        st = {"biez": -1, "slysz": False, "w": False, "pierwszy": True, "ostatni": 0.0}
        grane = []

        def ustaw(i):
            st["biez"] = i % n; st["ostatni"] = 0.0; st["slysz"] = st["w"]; grane.append(st["biez"])

        if st["biez"] < 0: st["biez"], st["slysz"] = 0, False
        juz = st["slysz"]; ustaw(st["biez"]); st["slysz"] = juz

        def krok(wewn, t, L):
            if wewn and not st["w"] and not st["pierwszy"] and st["slysz"]: ustaw(st["biez"] + 1)
            st["w"], st["pierwszy"] = wewn, False
            if wewn: st["slysz"] = True
            if t >= L - .15 or t + 5 < st["ostatni"]: ustaw(st["biez"] + 1); return
            st["ostatni"] = t
        for k in [(False, 10, 4260), (True, 11, 4260), (True, 100, 4260), (False, 150, 4260), (True, 151, 4260),   # in, out, in
                  (True, 372.2, 372.3), (False, 5, 323), (False, 322.9, 323), (True, 1, 239)]:                       # an end inside; one outside
            krok(*k)
        # the set at the start and on the first entry; the second entry his first track; its end the next; outside the
        # next track ended unheard, so walking in plays the one that started then (3), not a skip
        self.assertEqual(grane, [0, 1, 2, 3])
        self.assertEqual(st["biez"], 3)
        # and round: after the last, the set again
        st["biez"] = 4; st["w"] = True; krok(True, 239.0, 239.1)
        self.assertEqual(grane[-1], 0)


class MapaUderzen(unittest.TestCase):
    def test_lista_i_mapy_w_paczce_opisane(self):
        tool = (ROOT / "unity-tools/mistrzowie/puls/mapa_uderzen.py").read_text(encoding="utf-8")
        self.assertIn('json.dump({"bpm": round(bpm_med, 2), "uderzenia": [round(float(v), 3) for v in t]}', tool)
        self.assertIn('if (a < 0) return null;', EF)                                  # MapaUderzen reads the same keys
        self.assertIn('j.IndexOf("\\"uderzenia\\"", StringComparison.Ordinal)', EF)

    @unittest.skipUnless(shutil.which("ffmpeg"), "ffmpeg")
    def test_stopa_140_bpm(self):
        try:
            import numpy as np  # noqa
            import scipy  # noqa
        except ImportError:
            self.skipTest("numpy/scipy")
        import numpy as np
        sr, bpm, sek = 22050, 140.0, 30.0
        t = np.arange(int(sr * sek)) / sr
        x = .02 * np.random.RandomState(5).randn(len(t))
        kicks = np.arange(.25, sek - .1, 60.0 / bpm)
        for k in kicks:
            i = int(k * sr); n = int(.12 * sr); tt = np.arange(n) / sr
            x[i:i + n] += .9 * np.sin(2 * math.pi * (55 + 60 * np.exp(-tt * 40)) * tt) * np.exp(-tt * 18)
        for k in kicks + 30.0 / bpm:                                                 # a hi-hat on the off-beat
            i = int(k * sr); n = int(.03 * sr)
            if i + n < len(x): x[i:i + n] += .3 * np.random.RandomState(int(k * 100)).randn(n) * np.exp(-np.arange(n) / (sr * .008))
        with tempfile.TemporaryDirectory() as tmp:
            wav, js = Path(tmp) / "k.wav", Path(tmp) / "k.json"
            import wave
            with wave.open(str(wav), "w") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes((np.clip(x, -1, 1) * 32000).astype("<i2").tobytes())
            subprocess.run([sys.executable, str(ROOT / "unity-tools/mistrzowie/puls/mapa_uderzen.py"), str(wav), str(js)], check=True, capture_output=True)
            m = json.loads(js.read_text())
        self.assertAlmostEqual(m["bpm"], bpm, delta=.5)
        u = np.array(m["uderzenia"])
        self.assertGreater(len(u), len(kicks) * .9)
        blad = [np.min(np.abs(kicks - v)) for v in u]
        self.assertLess(np.median(blad), .02)                                          # on the kicks, not the hats


if __name__ == "__main__":
    unittest.main()
