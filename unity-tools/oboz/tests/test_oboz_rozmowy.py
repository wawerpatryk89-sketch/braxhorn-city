"""Verify real, reusable recordings for the League briefing and its replies.

This checks the audio assets referenced by the runtime catalogue. It does not
claim a Unity playback/acting or lip-sync test.
"""
import json
from pathlib import Path
import re
import struct
import unittest

ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / 'unity-city/Assets/Oboz'


class CampConversationRecordings(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = (ASSETS / 'BraxObozRozmowy.cs').read_text(encoding='utf8')
        cls.banks = {
            p.parent.name: {r['tekst']: ASSETS / 'Glosy' / r['plik']
                            for r in json.loads(p.read_text())['pozycje']}
            for p in (ASSETS / 'Glosy').glob('*/spis.json')}

    def array(self, name):
        body = re.search(r'\b' + name + r' = \{(.*?)\};', self.source, re.S)
        self.assertIsNotNone(body, name)
        return re.findall(r'"([^"]+)"', body.group(1))

    def recording(self, bank, text):
        self.assertIn(text, self.banks[bank], (bank, text))
        path = self.banks[bank][text]
        self.assertTrue(path.is_file(), path)
        self.assertTrue(Path(str(path) + '.meta').is_file(), path)
        raw = path.read_bytes()
        self.assertEqual(raw[:4], b'OggS', path)
        last = raw.rfind(b'OggS')
        ident = raw.find(b'\x01vorbis')
        self.assertGreaterEqual(ident, 0, path)
        sample_rate = struct.unpack_from('<I', raw, ident + 12)[0]
        samples = struct.unpack_from('<q', raw, last + 6)[0]
        duration = samples / sample_rate
        self.assertGreater(duration, .3, (bank, text))
        self.assertLess(duration, 18, (bank, text))

    def test_every_briefing_instruction_and_reply_has_real_audio(self):
        for name, bank in [('OgolnePolecenia', 'TRENER'),
                           ('OdpowiedziMezczyzn', 'BRAX'),
                           ('OdpowiedziKobiet', 'NYXA')]:
            for line in self.array(name):
                with self.subTest(bank=bank, line=line):
                    self.recording(bank, line)

    def test_shared_lines_do_not_say_another_athletes_name(self):
        roster = (ASSETS / 'BraxLigaTabela.cs').read_text(encoding='utf8')
        ids = re.findall(r'"([A-Z]+)"', re.search(r'Id=\{([^}]+)\}', roster)[1])
        for name in ['OgolnePolecenia', 'OdpowiedziMezczyzn', 'OdpowiedziKobiet']:
            for line in self.array(name):
                for athlete in ids:
                    self.assertNotRegex(line, r'\b' + athlete + r'\b')

    def test_conversation_question_and_reply_are_recorded_for_both_profiles(self):
        for bank, lines in {
            'BRAX': ['NASTĘPNA RUNDA?', 'LECIMY!', 'TERAZ ZROBIĘ TO PORZĄDNIE.'],
            'NYXA': ['TO WSZYSTKO, NA CO CIĘ STAĆ?', 'JESTEM GOTOWA!', 'NIE CIESZ SIĘ ZA BARDZO.'],
            'TRENER': ['HEJ, MISTRZOWIE! DO MNIE, ROBOTA CZEKA!',
                       'ODPOCZYNEK TO TEŻ TRENING. DO DOMKU, SPAĆ'],
        }.items():
            for line in lines:
                with self.subTest(bank=bank, line=line):
                    self.recording(bank, line)


if __name__ == '__main__':
    unittest.main()
