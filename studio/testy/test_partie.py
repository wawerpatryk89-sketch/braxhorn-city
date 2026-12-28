"""Kontrola partii na lokalnych danych technicznych. Bez syntezy i usług zewnętrznych."""
import json
import tempfile
import unittest
import wave
from pathlib import Path
import glosy
import partie
import studio

class Partie(unittest.TestCase):
    def setUp(self):
        t=tempfile.TemporaryDirectory()
        self.addCleanup(t.cleanup)
        self.d=Path(t.name).resolve()
        (self.d/'glosy.csv').write_bytes(studio.csv_data(['postać','voice_id','opis głosu'],
                [('TestA','voice_test_aaaa','test'),('TestB','voice_test_bbbb','test')]))
        (self.d/'interpretacja.json').write_text('{}')
        self.rows=[('TestA' if i%2 else 'TestB',f'Próba numer {i}.',f'{i:03d}.wav') for i in range(14)]
        self.write()
    def write(self):
        (self.d/'teksty.csv').write_bytes(studio.csv_data(studio.DIALOG,self.rows))
    def order(self):
        return partie.reserve(partie.plan(self.d,True)['wiersze'][0]['job'],self.d)
    def audio(self,data,gap=True,omit=False):
        src=self.d/'tech.wav'
        raw=bytearray(round(data['sound']['seconds']*48000)*2)
        for i,row in enumerate(data['sound']['transcript']):
            if i and omit:continue
            a,b=[round(row[k]*48000) for k in ('start','end')]
            raw[2*a:2*b]=(int(4500*(-1)**i).to_bytes(2,'little',signed=True))*(b-a)
        if not gap:raw=b'\x00\x10'*(len(raw)//2)
        with wave.open(str(src),'wb') as w:
            w.setparams((1,2,48000,0,'NONE','not compressed'))
            w.writeframes(raw)
        return src
    def test_roles_and_timing(self):
        p=partie.plan(self.d)
        self.assertEqual(p['zlecenia'],2)
        self.assertEqual(sum(x['kwestie'] for x in p['wiersze']),14)
        for actor in ('TestB','TestA'):
            req=self.order();self.assertEqual(actor,req['postać'])
            rows=req['sound']['transcript']
            self.assertEqual([x['text'] for x in rows],[x[1] for x in self.rows if x[0]==actor])
            self.assertLessEqual(req['sound']['seconds'],30)
            self.assertTrue(all(b['start']-a['end']>.8 for a,b in zip(rows,rows[1:])))
        self.assertEqual(partie.plan(self.d)['zlecenia'],0)
    def test_single(self):
        self.rows=self.rows[:1];self.write()
        j=glosy.jobs(root=self.d)[0]
        self.assertEqual(len(j.args['transcript']),1)
        self.assertEqual(self.order()['sound']['seconds'],j.win)
        self.assertLess(j.win,5)
    def test_cap(self):
        self.rows=[('TestA',f'Kontrola numer {i}.',str(i)) for i in range(85)]
        self.write();p=partie.plan(self.d)
        self.assertTrue(1<p['zlecenia']<85)
        self.assertTrue(all(0<x['sekundy']<=30 for x in p['wiersze']))
        self.assertEqual(sum(x['kwestie'] for x in p['wiersze']),85)
        self.rows=[('TestA','Zdanie. '*90,'jeden')]
        self.write()
        with self.assertRaises(ValueError):partie.plan(self.d)
    def test_cuts_and_receipts(self):
        for _ in range(2):
            data=self.order();src=self.audio(data)
            result=partie.receive(data['job'],src,True,self.d)
            for i,n in enumerate(result['pliki']):
                with wave.open(str(self.d/'Nagrania'/n)) as w:
                    self.assertEqual((w.getframerate(),w.getsampwidth(),w.getnchannels()),(48000,2,1))
                    w.setpos(w.getnframes()//2)
                    self.assertGreater(int.from_bytes(w.readframes(1),'little',signed=True)*(-1)**i,3000)
        self.assertEqual(partie.plan(self.d)['stan'],{'pomin':14})
        self.rows[3]=('TestA','Korekta.','003.wav');self.write()
        self.assertEqual(self.order()['pliki'],['003.wav'])
    def test_duplicate(self):
        self.rows=[('TestA','Raz.','aa'),('TestA','Dwa.','bb'),('TestA','Raz.','cc')]
        self.write();d=self.order()
        self.assertEqual(len(d['sound']['transcript']),2)
        partie.receive(d['job'],self.audio(d),True,self.d)
        self.assertEqual((self.d/'Nagrania/aa.wav').read_bytes(),(self.d/'Nagrania/cc.wav').read_bytes())
    def test_no_repeat(self):
        d=self.order()
        with self.assertRaises(ValueError):partie.reserve(d['job'],self.d)
        with self.assertRaises(ValueError):partie.receive(d['job'],self.audio(d),False,self.d)
        self.rows[0]=('TestB','Zmiana.','000.wav');self.write()
        with self.assertRaises(ValueError):partie.receive(d['job'],self.audio(d),True,self.d)
    def test_preflight(self):
        d=self.order()
        for gap,omit in [(False,False),(True,True)]:
            with self.assertRaises(ValueError):partie.receive(d['job'],self.audio(d,gap,omit),True,self.d)
            self.assertFalse((self.d/'Nagrania').exists())
        self.assertEqual(partie.plan(self.d)['stan']['w_toku'],7)
    def test_recover(self):
        d=self.order();src=self.audio(d)
        self.rows.reverse();self.write()
        j=partie.recover(d['job'],self.d)[0]
        glosy.save(j,src,heard=True)
        self.assertEqual(len(partie.receive(d['job'],src,True,self.d)['pliki']),6)
        self.assertEqual(partie.plan(self.d)['stan']['pomin'],7)
if __name__=='__main__':unittest.main()
