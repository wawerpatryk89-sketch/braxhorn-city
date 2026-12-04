"""Scene inventory must fail closed when new gameplay bindings are absent."""
from pathlib import Path
import unittest
A=Path(__file__).resolve().parents[3]/"unity-city/Assets"
class TrainingGate(unittest.TestCase):
    def test_scene_gate_checks_actual_components(self):
        s=(A/"Editor/Oboz/BraxObozSceneAudit.cs").read_text()
        for term in ("CheckTrainingBindings(scene);","BraxObozCwiczenie.Rodzaj.Drazek","BraxObozWahadlo.Tryb.Refleks","found.Length==expected","b.kolizjaGruszki.enabled","treadmills.Length==1","t.monitor","BraxObozTarcze","BRAX_CAMP_TRAINING_BINDINGS FAIL"):
            self.assertIn(term,s)
        self.assertIn("PLAYMODE=NOT_RUN",s)
    def test_treadmill_owns_player_exclusively(self):
        for name in ("BraxObozMiejsceWalki.cs","BraxObozWalka.cs","BraxObozTrainingStation.cs"):
            self.assertIn("BraxObozBieznia.Trwa",(A/"Oboz"/name).read_text())
