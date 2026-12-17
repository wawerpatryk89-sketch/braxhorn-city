"""Miasto Mistrzów: real ATV audio and standing footboard IK during a jump.
Static preflight; visual/audible Unity verification is still required.
"""
import pathlib
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
A = ROOT / "unity-city" / "Assets"
KLAD = (A / "Mistrzowie/BraxChampionsKlad.cs").read_text(encoding="utf-8")
POSE = (A / "Claude/BraxPose.cs").read_text(encoding="utf-8")
BUILDER = (A / "Editor/Mistrzowie/BraxChampionsKlady.cs").read_text(encoding="utf-8")
TRACK = (A / "Editor/Mistrzowie/BraxChampionsTorKladow.cs").read_text(encoding="utf-8")


class AudioQuada(unittest.TestCase):
    def test_authentic_quad_recordings_are_embedded_ogg(self):
        for name in ("klad_silnik_wolne.ogg", "klad_silnik_jazda.ogg"):
            f = A / "Source/Mistrzowie/Audio/Klad" / name
            self.assertGreater(f.stat().st_size, 20000)
            self.assertEqual(f.read_bytes()[:4], b"OggS")

    def test_builder_never_silently_emits_a_quad_without_sound(self):
        self.assertIn("klad.KonfigurujDzwiek(wolne, jazda);", BUILDER)
        self.assertIn("if (!wolne || !jazda) throw new InvalidOperationException", TRACK)
        self.assertIn("BRAX_KLAD_AUDIO_BRAK", TRACK)
        for name in ("klad_silnik_wolne.ogg", "klad_silnik_jazda.ogg"):
            self.assertIn(name, TRACK)

    def test_idle_drive_crossfade_starts_on_all_entry_paths(self):
        self.assertIn("public void KonfigurujDzwiek(AudioClip wolny, AudioClip jazdaQuad)", KLAD)
        self.assertIn("Dzwiek();\n        if (!silnikWolne || !silnikJazda)", KLAD)
        self.assertIn("Dzwiek(); // rivals must also make engine noise", KLAD)
        self.assertIn("if (!wolne) { wolne = gameObject.AddComponent<AudioSource>();", KLAD)
        self.assertIn("if (!jazda) { jazda = gameObject.AddComponent<AudioSource>();", KLAD)
        self.assertIn("if (gracz || Rywal)", KLAD)
        self.assertIn("if (!NaZiemi && gaz > 0f)", KLAD)
        self.assertIn("wolne.Stop(); if (jazda) jazda.Stop()", KLAD)

    def test_rider_stands_during_jump_and_landing(self):
        self.assertIn("Postawa(dt);", KLAD)
        self.assertIn("if (!ziemia) return 1f;", KLAD)
        self.assertIn("Mathf.SmoothStep(0f, 1f, najazd)", KLAD)
        self.assertIn("StojNaKladzie(pochyl, osadzenie, wyprostWLocie);", KLAD)
        self.assertIn("StopyNaPodestach(podestL, podestP);", KLAD)
        self.assertIn("float wLocie = Mathf.Clamp01(wyprostWLocie);", POSE)
        self.assertIn(".93f + .035f*wLocie", POSE)
        self.assertIn("Zegnij(lUp, lLeg, lFoot, lewa,", POSE)
        self.assertIn("Zegnij(rUp, rLeg, rFoot, prawa,", POSE)
        self.assertIn("Zegnij(lArm, lFore, lHand, uchwytL,", POSE)
        self.assertIn("Zegnij(rArm, rFore, rHand, uchwytP,", POSE)


if __name__ == "__main__":
    unittest.main()
