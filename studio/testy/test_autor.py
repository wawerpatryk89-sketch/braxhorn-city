"""Bez sieci, głosów, dodatkowych programów ani danych prywatnych."""
from pathlib import Path
import csv, io, unittest, tempfile, zipfile
import studio as s
import silnik

class Autor(unittest.TestCase):
    def setUp(self):
        temp=tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.project=Path(temp.name).resolve()
        self.root=self.project/"autor";self.dst=self.project/"cel"
        for place in (self.root,self.dst):
            place.mkdir()
            (place/"postacie.csv").write_bytes((s.ROOT/"postacie.csv").read_bytes())
            s.init(place)
        self.lines=[("Brax",'Test, „a”. "B".',"brax_001.wav"),("Nyxa","Próba.","nyxa_001.wav")]
        self.timeline=[("teksty","Brax","brax_001.wav",0,0),("teksty","Nyxa","nyxa_001.wav",450,-2)]
        self.save()
    def save(self):
        (self.root/"teksty.csv").write_bytes(s.csv_data(s.DIALOG,self.lines))
        (self.root/"scena.csv").write_bytes(s.csv_data(s.EVENT,self.timeline))
    def test_complete_transfer(self):
        s.init(self.root)
        self.assertEqual(len(s.roster(self.root)),161)
        s.export(self.root)
        with zipfile.ZipFile(self.root/"Do_Sound.zip") as z:
            self.assertEqual(sorted(z.namelist()),["scena.csv","teksty.csv"])
        with self.assertRaises(ValueError):s.import_set(self.dst,self.root/"Do_Sound.zip")
        s.import_set(self.dst,self.root/"Do_Sound.zip",True)
        self.assertEqual(s.validate(self.root),s.validate(self.dst))
        self.assertEqual(len(list(self.dst.glob("Poprzednie-*"))),1)
        s.import_set(self.dst,self.root/"Do_Sound.zip")
        self.assertEqual(len(list(self.dst.glob("Poprzednie-*"))),1)
        self.assertEqual(s.validate(self.dst)[0]["brax_001.wav"][1],self.lines[0][1])
    def test_no_private_profile(self):
        self.assertEqual(len(s.validate(self.root)[0]),2)
        with self.assertRaises(ValueError):silnik.jobs("teksty",self.root)
    def test_no_double_name(self):
        self.lines.append(("Brax","Próba.","BRAX_001.WAV"))
        self.save()
        with self.assertRaises(ValueError):s.export(self.root)
        self.assertFalse((self.root/"Do_Sound.zip").exists())
    def test_wrong_role(self):
        self.timeline[0]=("teksty","Nyxa","brax_001.wav",100,0)
        self.save()
        with self.assertRaises(ValueError):s.validate(self.root)
    def test_overlapping(self):
        self.timeline[1]=("teksty","Nyxa","nyxa_001.wav",0,-3)
        self.save()
        self.assertEqual(len(s.validate(self.root)[1]),2)
    def test_unknown_character(self):
        self.lines.append(("X","Próba.","test.wav"))
        self.save()
        with self.assertRaises(ValueError):s.validate(self.root)
    def test_zip_only_csv(self):
        with zipfile.ZipFile(self.root/"Do_Sound.zip","w") as z:z.writestr("../plik.txt",b"test")
        with self.assertRaises(ValueError):s.import_set(self.dst,self.root/"Do_Sound.zip",True)
        self.assertFalse((self.project/"plik.txt").exists())
    def test_in_progress(self):
        s.export(self.root)
        lock=self.dst/"Stan"/"teksty"/"test.lock"
        lock.parent.mkdir(parents=True);lock.write_text("{}")
        with self.assertRaises(ValueError):s.import_set(self.dst,self.root/"Do_Sound.zip",True)
        self.assertEqual(len(s.validate(self.dst)[0]),0)
if __name__=="__main__":unittest.main()
