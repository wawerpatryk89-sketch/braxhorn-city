"""Weryfikacja konfiguracji nowych samochodów i montażu spotów dla telewizorów."""
from pathlib import Path
import hashlib
import json
import re
import tempfile
import unittest

from prestige_tv import SPOTS, stage

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'unity-city/Assets'
RUNTIME = ASSETS / 'Mistrzowie'
MANIFEST = Path('Prywatne/braxhorn-mistrzowie-prestige-1712/manifest.json')


class SalonNapedyTV(unittest.TestCase):
    def test_steering_and_rolling(self):
        sale = (RUNTIME / 'BraxChampionsSalonSprzedaz.cs').read_text(encoding='utf-8')
        driving = (RUNTIME / 'BraxChampionsCar.cs').read_text(encoding='utf-8')
        self.assertIn('pliki[i] == "E7" || pliki[i] == "GT4"', sale)
        self.assertIn('Quaternion.LookRotation(new Vector3(.9758183f, -.2185833f, 0f)', sale)
        self.assertIn('os.localPosition = t.localPosition;', sale)
        self.assertIn('t.SetParent(os, true);', sale)
        self.assertIn('car.kierownicaModelu = os;', sale)
        self.assertIn('promienToczenia * Mathf.Max(.01f, worldScale)', driving)
        self.assertIn('if (pliki[i] == "E7") car.promienToczenia = .397f;', sale)
        self.assertIn('if (pliki[i] == "GT4") car.promienToczenia = .358f;', sale)

    def test_catalogue_and_auction_gate(self):
        watch = (RUNTIME / 'BraxChampionsOgladanie.cs').read_text(encoding='utf-8')
        tv = (ASSETS / 'BraxhornWideo/BraxTelewizor.cs').read_text(encoding='utf-8')
        self.assertIn('if (zLicytacja) filmy.Add("tv_07_s9_edition_one.mp4");', watch)
        self.assertEqual(set(re.findall(r'"(tv_\w+\.mp4)"', watch)), set(SPOTS.values()))
        self.assertIn('UstawProgramTv(aktywny ? licytacja : zwykly)', watch)
        self.assertIn('if (naAntenie) return;', tv)
        self.assertIn('s.bledy >= tv.Lista.Length', tv)
        self.assertIn('string[] Lista => pion ? BraxWideo.Pion : programTv;', tv)
        self.assertIn('tv.Zwolnij();', tv)
        files = json.loads((ROOT / 'unity-city' / MANIFEST).read_text(encoding='utf-8'))['files']
        self.assertTrue(all('Assets/Braxhorn/Prestige/TV/' + key in files for key in SPOTS))

    def test_staging_is_repeatable_and_rejects_bad_bytes(self):
        with tempfile.TemporaryDirectory() as temp:
            p = Path(temp)
            hashes = {}
            for key in SPOTS:
                source = 'Assets/Braxhorn/Prestige/TV/' + key
                (p / source).parent.mkdir(parents=True, exist_ok=True)
                data = key.encode()
                (p / source).write_bytes(data)
                hashes[source] = hashlib.sha256(data).hexdigest()
            (p / MANIFEST).parent.mkdir(parents=True)
            (p / MANIFEST).write_text(json.dumps({'files': hashes}), encoding='utf-8')
            stage(p)
            stage(p)
            (p / source).write_bytes(b'bad')
            with self.assertRaises(ValueError):
                stage(p)
            out = p / 'Assets/StreamingAssets/BraxhornWideo/tv'
            self.assertEqual(set(f.name for f in out.iterdir()), set(SPOTS.values()))
            for key, target in SPOTS.items():
                self.assertEqual((out / target).read_bytes(), key.encode())
