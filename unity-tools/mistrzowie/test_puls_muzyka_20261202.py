"""MIASTO MISTRZÓW - PULS, 2.12.2026 04:04-04:23 (owner): "W miasto R1 na Starym Rynku na balkonie jest set. Puść go w tej
dyskotece obecnie. I pamiętaj o oświetleniu, lasery i ta kula. Dokładnie to samo 1:1 z miasta R1 z dyskoteki"; 04:06 of the
big subs by the stage "One nie powinny stać? ... te wielkie"; 04:22 "Lasery krążą po całym parkiecie ... mrugają tak samo
dokładnie ... tak jak jest miasto R1"; 04:23 "żeby te membrany chodziły ... jak bas leci".

Checks: the set's encrypted pack is here (CI stages it, nothing in clear), the hall plays it streamed with its beat map, the
light show is R1's newest (the ball from code, the PAR LED cans and the strobes, the thin lasers in short flashes, the
distance from the hall's middle) and follows the music, the lasers land on the dance floor, the big subs stand.
"""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPuls.cs").read_text(encoding="utf-8")
EF = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPulsEfekty.cs").read_text(encoding="utf-8")
RT = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsPulsSwiatla.cs").read_text(encoding="utf-8")
PACK = ROOT / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-balkon-dj-01"


class PulsMuzyka(unittest.TestCase):
    def test_the_sets_pack_is_here_encrypted(self):
        m = json.loads((PACK / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "bydgoszcz_balkon_dj")
        self.assertIn("bydgoszcz_balkon_dj/chometowo_club_mix_2003_cd1.ogg", m["files"])
        self.assertIn("bydgoszcz_balkon_dj/uderzenia.json", m["files"])
        for n in ("part-000.cms", "recipient.crt", "recipient.pem.enc"):
            self.assertTrue((PACK / n).is_file(), n)
        # the same recipient as the region's other packs: the build's KLUCZ opens it (install_sklep_modele stages every
        # braxhorn-sklep-* pack to Assets/Source/Prywatne/Miasto/<target>)
        inny = json.loads((ROOT / "unity-city/Prywatne/braxhorn-sklep-basen-01/manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["recipientCertificateSha256"], inny["recipientCertificateSha256"])
        inst = (ROOT / "unity-tools/sklep/install_sklep_modele.py").read_text(encoding="utf-8")
        self.assertIn('packs.glob("braxhorn-sklep-*")', inst)
        # the repository is public: the music never in clear
        self.assertEqual(list((ROOT / "unity-city").rglob("chometowo_club_mix*.ogg")), [])

    def test_the_hall_plays_the_set_streamed_with_its_beat_map(self):
        self.assertIn('SetDj = "Assets/Source/Prywatne/Miasto/bydgoszcz_balkon_dj/chometowo_club_mix_2003_cd1.ogg"', EF)
        self.assertIn('SetDjMapa = "Assets/Source/Prywatne/Miasto/bydgoszcz_balkon_dj/uderzenia.json"', EF)
        self.assertIn("SetDjBpm = 139.7f", EF)
        imp = EF[EF.index("public static AudioClip SetZBalkonu("):EF.index("public static float[] MapaUderzen(")]
        for t in ("st.loadType = AudioClipLoadType.Streaming;", "st.compressionFormat = AudioCompressionFormat.Vorbis;", "st.quality = .3f;",
                  "imp.loadInBackground = true;", "mapa = MapaUderzen(SetDjMapa);"):
            self.assertIn(t, imp)
        self.assertIn('j.IndexOf("\\"uderzenia\\"", StringComparison.Ordinal)', EF)
        nag = SRC[SRC.index("static void Naglosnienie("):SRC.index("static void Stos(")]
        # 8.12 (owner 21:12 "Tu masz muzykę, którą musimy dać do pulsa ... za każdym razem jak się wejdzie, to leci inna"): the
        # set stays in the hall's list, after his tracks (test_puls_muzyka_playlista_20261208)
        self.assertIn("var lista = BraxChampionsPulsEfekty.Playlista();", nag)
        self.assertIn("var set = SetZBalkonu(out var mapa);", EF)
        self.assertIn("if (!klip && File.Exists(MuzykaPlik))", nag)                 # without the pack: the old loop
        self.assertIn("muzykaSali = g.gameObject;", nag)
        self.assertIn("mz.utwor = klip;", nag)
        # the cones keep reading the same source (BraxChampionsMembrany: the AudioSource's spectrum)
        self.assertIn("mem.muzyka = mz;", nag)
        mem = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsMembrany.cs").read_text(encoding="utf-8")
        self.assertIn("muzyka.GetComponent<AudioSource>()", mem); self.assertIn("GetSpectrumData(", mem)

    def test_the_lights_follow_the_music(self):
        self.assertIn("public sealed class BraxChampionsPulsSwiatla : MonoBehaviour", RT)
        meta = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsPulsSwiatla.cs.meta").read_text(encoding="utf-8")
        self.assertRegex(meta, r"guid: [0-9a-f]{32}")
        for t in ("public GameObject muzyka;", "public float[] mapa;", "public float bpmMapy = 139.7f;", "float beat = Beat();",
                  "zrodlo = muzyka.GetComponent<AudioSource>();", "return Uderzenie(zrodlo.time,",
                  "while (hi - lo > 1) { int m = (lo + hi) >> 1; if (mapa[m] <= t) lo = m; else hi = m; }"):
            self.assertIn(t, RT)
        # without the music: R1's fixed tempo
        self.assertIn("if (!zrodlo || !zrodlo.clip || !zrodlo.isPlaying) return czas * bpm / 60f;", RT)
        self.assertIn("ef.muzyka = muzyka; ef.mapa = mapa; ef.bpmMapy = SetDjBpm;", EF)
        self.assertIn("pary.Select(v => v * K).ToArray(), stroby.Select(v => v * K).ToArray(), P(20f, .8f, 16.5f) * K, czern, parkietu.ToArray(), muzykaSali, mapaSetu, K);", SRC)

    def test_r1s_newest_show_one_to_one(self):
        # R1's runtime (branch claude/miasto-opus-20261031, 10-11.11) copied whole: lasers dark but for short flashes,
        # the cans' three patterns, the strobes' three flashes, the distance from the hall's middle
        for t in ("bool on = takt % 3 == 2 && (ud + i) % 2 == 0 && fb < .12f;", "if (strobo[i]) on = ud == 7 && (fb * 6f) % 1f < .3f;",
                  'BraxStrob.Wiazki(migacze[i], "soczewka świecąca")', 'BraxStrob.Wiazki(lasery[i], "wachlarz", "promie", "wiązk", "laser beam")',
                  "var c = maSrodekSali ? srodekSali : transform.position;", "float yaw = Mathf.Sin(czas * tempo * 2.1f + f) * 38f;"):
            self.assertIn(t, RT)
        # R1's own files stay R1's: PULS uses its copy
        self.assertNotIn("BraxNovaEfekty>()", EF)
        self.assertIn("ef.srodekSali = sala.center; ef.maSrodekSali = true;", EF)       # the show starts (R1 11.11's cause)
        self.assertIn("ef.kula = piv; ef.obrotyNaMinute = 12f;", EF)
        # the ball from code as R1's: 18 bands x 36 facets, a 16 x 1 palette that is also the emission
        kula = EF[EF.index("static void KulaZLusterek("):EF.index("public static Material ParkietLed(")]
        for t in ("const int pasy = 18, fasety = 36;", 'lustra.SetTexture("_EmissionMap", paleta);', "ti.filterMode = FilterMode.Point;",
                  "Mathf.Lerp(t0, t1, .05f)", "r * .985f"):
            self.assertIn(t, kula)
        self.assertEqual(kula[kula.index("Color[] pal ="):kula.index("};", kula.index("Color[] pal ="))].count("new Color("), 16)   # R1's palette
        self.assertNotIn('"disco_ball.glb"', EF)
        # the blinkers: sixteen PAR LED cans on the ring, two strobes on the stage's truss, R1's can and lens names
        pary = re.search(r"var pary = new\[\] \{([^}]*)\}", SRC).group(1)
        self.assertEqual(len(pary.split(",")), 16)
        self.assertEqual(SRC[SRC.index("var stroby = new[]"):].split(";")[0].count("P("), 2)
        for t in ('"Migacz: soczewka świecąca"', '"Migacz: soczewka zgaszona"', '"PAR LED", .1f', '"stroboskop", .13f', "c * 3.2f"):
            self.assertIn(t, EF)

    def test_the_lasers_sweep_the_dance_floor(self):
        las = EF[EF.index("// ---- the lasers:"):EF.index("// ---- the moving heads")]
        self.assertIn('m.SetFloat("_Moc", 1.3f)', las)                               # R1's thin, dim beams
        self.assertIn(".006f * K, .028f * dlLasera / 12f * K", las)
        # tilted to land 6 m past the floor's middle (R1's 18 degrees from 4 m; this ring is 12.3 m up)
        self.assertIn("daleko = kier.magnitude + 6f * K, pochyl = Mathf.Atan2(wys, daleko) * Mathf.Rad2Deg;", las)
        self.assertIn("Quaternion.Euler(pochyl, 0f, 0f)", las)
        self.assertNotIn("Quaternion.Euler(18f, 0f, 0f)", las)
        # with the ring's numbers: about 40 degrees, the fan reaching the floor
        import math
        wys, daleko = 12.3, 5.5 * 1.5 + 6.0
        self.assertTrue(35.0 < math.degrees(math.atan2(wys, daleko)) < 45.0)

    def test_the_big_subs_stand(self):
        self.assertIn("const int Glowna = 0, Sub = 1, Gora = 2, SubPion = 3;", SRC)
        self.assertIn("typ == SubPion ? .74f", SRC); self.assertIn("typ == SubPion ? 1.3f", SRC)
        pion = SRC[SRC.index("else if (typ == SubPion)"):SRC.index("else if (typ == Sub)")]
        self.assertIn("foreach (float cv in new[] { -.305f, .305f }) Otwor(G21, 0f, cv, .30f, .65f, 0);", pion)   # one over the other
        nag = SRC[SRC.index("static void Naglosnienie("):SRC.index("static void Stos(")]
        self.assertIn("Kolumna(b, SubPion, stopa + new Vector3(dx * s, (.015f + .65f + k * 1.3f) * s, 0f), 180f, 0f, s);", nag)
        self.assertIn("new Vector3(1.5f * s, 2.63f * s, 1f * s) * K", nag)          # its collider: 2.2 x 3.9 m
        self.assertNotIn("Kolumna(b, Sub, stopa + new Vector3(dx * s", nag)


if __name__ == "__main__":
    unittest.main()
