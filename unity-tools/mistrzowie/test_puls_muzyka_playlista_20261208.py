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
        # the hall's list: his four short tracks, then the set from R1's balcony (the one the hall had)
        i, j = EF.index("foreach (var u in l.utwory)"), EF.index("var set = SetZBalkonu(out var mapa);")
        self.assertLess(i, j)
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
        # his tracks first, then the balcony's set (the music the hall had) - nothing taken away
        i, j = EF.index("foreach (var u in l.utwory)"), EF.index("var set = SetZBalkonu(out var mapa);")
        self.assertLess(i, j)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI PULS_MUZYKA: brak muzyki właściciela', EF)

    def test_podpieta_do_muzyki_sali(self):
        self.assertIn("var lista = BraxChampionsPulsEfekty.Playlista();", PULS)
        self.assertIn("var pl = g.gameObject.AddComponent<BraxChampionsPulsPlaylista>();", PULS)
        self.assertIn("pl.mapy = mapy.ToArray(); pl.mapaOd = od.ToArray(); pl.mapaIle = ile.ToArray();", PULS)
        self.assertLess(PULS.index("var mz = g.gameObject.AddComponent<BraxClaudeMuzyka>();"), PULS.index("var pl = g.gameObject.AddComponent<BraxChampionsPulsPlaylista>();"))

    def test_zasady_odtwarzania(self):
        self.assertIn("if (teraz && !wSrodku && !pierwszy) Ustaw(Nastepny(), true);", RT)                # every entry: the next
        self.assertIn("int Nastepny() => (biezacy + 1) % utwory.Length;", RT)                             # round and round
        self.assertIn("if (t >= L - .15f || t + 5f < ostatniCzas) { Ustaw(Nastepny(), true); return; }", RT)   # the end: the next
        self.assertIn("if (biezacy < 0) biezacy = (PlayerPrefs.GetInt(Klucz, -1) + 1) % n;", RT)        # a new game: the next
        self.assertIn("swiatla.mapa = mapyUtworow[biezacy];", RT)
        self.assertIn("src.Stop(); src.clip = klip; src.time = 0f;", RT)
        self.assertIn("ostatniCzas = 0f;", RT)                                                            # no second switch
        self.assertNotIn("UnityEditor", RT)
        meta = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsPulsPlaylista.cs.meta").read_text(encoding="utf-8")
        self.assertRegex(meta, r"guid: [0-9a-f]{32}")

    def test_symulacja(self):
        """the component's rules walked: 6 tracks (5 his + the set), Brax goes in, out, in; the tracks end"""
        n, biez, w_srodku, pierwszy, ostatni = 5, -1, False, True, 0.0      # 8.12 21:28: 4 his short tracks + the balcony's set
        zapis = 2                                                   # PlayerPrefs: the last game ended on track 3
        biez = (zapis + 1) % n
        slyszane = [biez]

        def ustaw(i):
            nonlocal biez, ostatni
            biez = i % n; ostatni = 0.0; slyszane.append(biez)
        # (inside?, the source's time, the clip's length)
        kroki = [(False, 10, 300), (True, 11, 300), (True, 100, 300), (False, 150, 300), (False, 160, 300), (True, 161, 300),
                 (True, 299.9, 300), (True, 3, 240), (True, 239.9, 240), (True, 1, 3745)]
        for wewn, t, L in kroki:
            if wewn and not w_srodku and not pierwszy: ustaw(biez + 1)
            w_srodku, pierwszy = wewn, False
            if t >= L - .15 or t + 5 < ostatni: ustaw(biez + 1); continue
            ostatni = t
        self.assertEqual(slyszane, [3, 4, 0, 1, 2])                 # start, entry, entry, end, end - each a different track
        self.assertEqual(len(set(slyszane)), len(slyszane))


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
