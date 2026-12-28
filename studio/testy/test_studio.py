"""Testy lokalne. Nie wywołują Sound ani innych usług."""
import csv
import json
from pathlib import Path
import shutil
from tempfile import TemporaryDirectory
import unittest
import wave
import glosy as g

@unittest.skipUnless((g.ROOT/"glosy.csv").exists() and (g.ROOT/"Probki"/"01_Brax.wav").exists(), "Wymaga odszyfrowanej paczki studia")
class Studio(unittest.TestCase):
    def setUp(self):
        self.tmp=TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.d=Path(self.tmp.name).resolve()
        for f in ("glosy.csv","gra.json","interpretacja.json","teksty.csv"):
            shutil.copyfile(g.ROOT/f,self.d/f)
        self.demo=g.ROOT/"Probki"/"01_Brax.wav"
        self.initial=[("Brax",g.SAMPLE,"alpha.wav"), ("Nyxa",g.SAMPLE,"beta.wav")]
        self.write(self.initial)
    def write(self, rows, sep=","):
        with (self.d/"teksty.csv").open("w",encoding="utf-8-sig",newline="") as f:
            w=csv.writer(f,delimiter=sep)
            w.writerow(["postać","tekst","nazwa pliku"])
            w.writerows(rows)
    def jobs(self):
        return g.jobs("teksty",self.d)
    def put(self,j,src=None):
        g.prepare(j)
        return g.save(j,src or self.demo,heard=True)
    def test_12_distinct_and_correct(self):
        table=g.role_table(g.ROOT)
        self.assertGreaterEqual(len(table),12)
        self.assertEqual(len({row[1] for row in table.values()}),len(table))
        for j in g.jobs("probki"):
            self.assertEqual(j.args["voice_id"],table[g.key(j.role)][1])
            self.assertEqual(j.args["caption"]["language"],"Polish")
            self.assertEqual([t["text"] for t in j.args["transcript"]],[g.SAMPLE]*len(j.args["transcript"]))
            self.assertEqual(j.status(),"pomin")
    def test_reorder_and_change_one(self):
        a,b=self.jobs()
        self.put(a)
        self.put(b,g.ROOT/"Probki"/"02_Nyxa.wav")
        self.assertEqual([j.status() for j in self.jobs()],["pomin","pomin"])
        self.assertNotIn("sound",g.prepare(a))
        self.write(self.initial[::-1])
        self.assertTrue(all(j.status()=="pomin" for j in self.jobs()))
        self.write([self.initial[0],("Nyxa","Jeszcze chwilę.","beta.wav")])
        self.assertEqual([j.status() for j in self.jobs()],["pomin","nagrywaj"])
    def test_voice_reassignment(self):
        a,b=self.jobs()
        self.put(a)
        self.put(b,g.ROOT/"Probki"/"02_Nyxa.wav")
        path=self.d/"glosy.csv"
        s=path.read_text(encoding="utf8").replace(a.voice,"voice_teststub")
        path.write_text(s,encoding="utf8")
        self.assertEqual([j.status() for j in self.jobs()],["nagrywaj","pomin"])
    def test_polish_and_quotes(self):
        txt='Słyszysz, co mówił? „Już cię znam”. "Żółć".'
        self.write([("sĘdZiA",txt,"sędzia_01")],";")
        j=self.jobs()[0]
        self.assertEqual(j.name,"sędzia_01.wav")
        self.assertTrue(all(t["text"]==txt for t in j.args["transcript"]))
        self.assertEqual(j.args["transcript_mode"],"transcript")
        self.assertNotIn(txt,j.args["caption"]["description"])
    def test_missing_voice_and_no_directions(self):
        for vals in [("Brak","Cześć","a"),("Brax","[muzyka]","a"),("Brax","  ","a")]:
            self.write([vals])
            with self.assertRaises(ValueError):self.jobs()
    def test_duplicate_filename(self):
        self.write([self.initial[0],("Krov","Dziękuję","ALPHA.WAV")])
        with self.assertRaises(ValueError):self.jobs()
    def test_traversal_and_windows(self):
        for n in ("LPT1.wav","nul","..","../x","/tmp/x","x.mp3","a\\b.wav","b:asd","C:/abc.wav","COM2.wav","abc.WAV "):
            with self.subTest(name=n):
                with self.assertRaises(ValueError):g.filename(n,"Test")
    def test_duplicate_voice(self):
        a,b=self.jobs()
        path=self.d/"glosy.csv"
        path.write_text(path.read_text(encoding="utf8").replace(a.voice,b.voice),encoding="utf8")
        with self.assertRaises(ValueError):self.jobs()
    def test_status_and_receipt(self):
        j=self.jobs()[0]
        self.put(j)
        with wave.open(str(j.target),"rb") as w:
            self.assertEqual((w.getframerate(),w.getnchannels(),w.getsampwidth()),(48000,1,2))
        j.target.write_bytes(b'changed')
        self.assertEqual(j.status(),"sprawdz_plik")
        with self.assertRaises(ValueError):g.prepare(j)
        j.target.unlink()
        self.assertEqual(j.status(),"nagrywaj")
    def test_lock_and_correction(self):
        j=self.jobs()[0]
        req=g.prepare(j)
        self.assertEqual(j.status(),"w_toku")
        with self.assertRaises(ValueError):g.prepare(j)
        correction=g.prepare(j,1)
        self.assertEqual(req["sound"]["voice_id"],correction["sound"]["voice_id"])
        with self.assertRaises(ValueError):g.prepare(j,1)
        with self.assertRaises(ValueError):g.save(j,self.demo)
        g.save(j,self.demo,heard=True,selected=0)
        self.assertEqual(j.status(),"pomin")
    def test_interrupted(self):
        j=self.jobs()[0]
        g.prepare(j)
        data=json.loads(j.lock.read_text(encoding="utf8"));data["stan"]="niepotwierdzone"
        g.write_receipt(j.lock,data)
        self.assertEqual(j.status(),"niepotwierdzone")
        with self.assertRaises(ValueError):g.prepare(j)
        with self.assertRaises(ValueError):g.prepare(j,1)
    def test_csv_changed_during_render(self):
        j=self.jobs()[0]
        g.prepare(j)
        self.write([("Brax","Zmiana","alpha.wav")])
        self.assertEqual(self.jobs()[0].status(),"zmiana_w_toku")
        with self.assertRaises(ValueError):g.save(j,self.demo,heard=True)
        self.assertFalse(j.target.exists())
    def test_silence_and_no_overwrite(self):
        j=self.jobs()[0]
        blank=self.d/"blank.wav"
        with wave.open(str(blank),"wb") as w:
            w.setparams((1,2,48000,0,'NONE','not compressed'))
            w.writeframes(bytes(96000))
        with self.assertRaises(ValueError):self.put(j,blank)
        self.assertFalse(j.target.exists())
        self.assertFalse(j.receipt.exists())
        self.assertEqual(j.status(),"w_toku")
    def test_100_profiles_and_1000_rows(self):
        # Synthetic placeholder IDs for parser performance only, no synthesis.
        with (self.d/"glosy.csv").open("a",encoding="utf8",newline="") as f:
            w=csv.writer(f)
            for i in range(88):w.writerow((f'Rola{i}',f'voice_stub_{i:03d}','test'))
        self.write([(f'Rola{i%88}',g.SAMPLE,f'kwestia_{i:04d}') for i in range(1000)])
        self.assertTrue(len(g.role_table(self.d))>=100)
        self.assertEqual(len({j.code for j in self.jobs()}),1000)
    def test_next_ready(self):
        from unittest.mock import patch
        examples=self.jobs()
        with patch.object(g,"jobs",return_value=examples):
            self.assertEqual(g.next_ready("teksty")["wiersze"][0]["plik"],"alpha.wav")
            self.assertEqual(g.next_ready("teksty",examples[1].code)["wiersze"][0]["plik"],"beta.wav")
            with self.assertRaises(ValueError):g.next_ready("teksty","0"*64)
    def test_long_text(self):
        self.write([("Brax","Test. "*900,"za_dlugi.wav")])
        with self.assertRaises(ValueError):self.jobs()
if __name__=="__main__":unittest.main()
