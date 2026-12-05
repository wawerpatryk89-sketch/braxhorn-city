"""Miasto Mistrzów uses the original Brax for every water action."""
import hashlib
import json
from pathlib import Path
import unittest

import plywanie_brax
from test_jacht_poklady_20261205 import deck

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "unity-city/Assets"
PACK = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-plywanie-20261205"


class Swimming(unittest.TestCase):
    def test_owner_package_and_originals(self):
        manifest = json.loads((PACK / "manifest.json").read_text())
        self.assertEqual(set(manifest["files"]),
                         {v + ".fbx" for v in plywanie_brax.CLIPS.values()}
                         | {"Climbing Ladder (1).fbx", "BraxWater.tracks"})
        self.assertEqual(hashlib.sha256((PACK / "part-000.cms").read_bytes()).hexdigest(),
                         manifest["cmsSha256"])
        self.assertEqual(hashlib.sha256((PACK / "recipient.crt").read_bytes()).hexdigest(),
                         manifest["recipientCertificateSha256"])

    def test_original_player_and_inputs(self):
        explorer = (ASSETS / "Editor/Mistrzowie/BraxChampionsExplorer.cs").read_text()
        runtime = (ASSETS / "Mistrzowie/BraxChampionsWater.cs").read_text()
        player = (ASSETS / "BraxGymPlayer.cs").read_text()
        self.assertIn("BraxChampionsBrax.Create(player.transform, body)", explorer)
        self.assertIn("player.AddComponent<BraxChampionsWater>()", explorer)
        self.assertNotIn("PatrykBohater(", explorer)
        for name in plywanie_brax.CLIPS:
            self.assertIn('"' + name + '"', runtime)
        self.assertIn('waterMotion.TryAction(key)', player)
        self.assertIn('waterMotion.Step(dt)', player)
        self.assertIn('waterMotion.Prompt()', player)

    def test_ladder_and_pull_up_land_on_original_platform(self):
        for x in (-1.15, 1.15):
            for z in (-20.10 + .08, -20.10 + .50 / 1.2944):
                height = deck(x, z, .989)
                self.assertIsNotNone(height)
                self.assertAlmostEqual(height, .989, delta=.025)
