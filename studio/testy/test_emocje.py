"""Emocje i tempo pojedynczych kwestii. Bez syntezy."""
import json, tempfile, unittest
from pathlib import Path
import partie, silnik, studio

class Emocje(unittest.TestCase):
    def setUp(self):
        t=tempfile.TemporaryDirectory();self.addCleanup(t.cleanup);self.d=Path(t.name).resolve()
        (self.d/'glosy.csv').write_bytes(studio.csv_data(['postać','voice_id','opis głosu'],[('Brax','voice_test_aaaa','t'),('Krov','voice_test_bbbb','t')]))
        (self.d/'interpretacja.json').write_text(json.dumps({'Brax':{'tempo':1.0,'gra':'Deep, steady fighter. '+'Long detail. '*30}}))
        (self.d/'postacie.csv').write_text('postać\nBrax\nKrov\n',encoding='utf8')
        self.rows=[('Brax','Powtórz to. Śmiało.','a.wav'),('Brax','Powtórz to. Śmiało, no.','b.wav'),('Krov','Nie dotykaj mnie.','c.wav')]
        self.emo=[('a.wav','wsciekle','1.22'),('b.wav','spokojnie','1.0'),('c.wav','zimna_zlosc','0.9')]
        self.save()
    def save(self):
        (self.d/'teksty.csv').write_bytes(studio.csv_data(studio.DIALOG,self.rows))
        (self.d/'emocje.csv').write_bytes(studio.csv_data(studio.EMOTION,self.emo))
    def length(self,j):
        r=j.args['transcript'][0];return r['end']-r['start']
    def test_tempo_i_gra(self):
        a,b,c=silnik.jobs(root=self.d)
        self.assertLess(self.length(a),self.length(b))
        self.assertIn('Furious',a.args['caption']['description']);self.assertIn('Cold contained',c.args['caption']['description'])
        self.assertNotIn('Deep, steady fighter',a.args['caption']['description'])
        self.assertTrue(all(len(j.direction['gra'])<=460 for j in (a,b,c)))
        self.assertEqual(a.args['voice_id'],b.args['voice_id'])
        self.assertEqual(a.args['transcript'][0]['text'],self.rows[0][1])
    def test_tempo_roli_bez_polecen_z_innej_sceny(self):
        role={'gra':'Laugh through the whole line.', 'tempo':1.1}
        cue=silnik.perform(role, ('strach',1.16,'Hushed and afraid.'))
        self.assertEqual(cue['tempo'],1.276)
        self.assertNotIn('Laugh',cue['gra'])
        self.assertIn('afraid',cue['gra'])
        self.assertEqual(silnik.perform(role,None),role)
        self.assertEqual(silnik.perform(role,('zlosc',1.3,'Angry.'))['tempo'],1.35)
    def test_pelne_zdania_z_oddechem_i_czasami(self):
        self.emo[:2]=[(x,'zdyszany_spokoj','0.95') for x in ('a.wav','b.wav')]
        self.save()
        a,b,_=silnik.jobs(root=self.d)
        windows=partie.slots([a,b])
        rows=partie.payload([a,b])['transcript']
        self.assertEqual(len(rows),4)
        for i,(start,end,group) in enumerate(windows):
            j=group[0]
            parts=rows[i*2:i*2+2]
            self.assertEqual(' '.join(p['text'].split('] ')[-1] for p in parts),j.line)
            self.assertEqual(parts[0]['start'],round(start+.26,2))
            self.assertLessEqual(parts[0]['end'],parts[1]['start'])
            self.assertLess(parts[-1]['end'],end)
        self.assertGreater(rows[2]['start']-rows[1]['end'],.8)
        self.assertEqual(len(a.args['transcript']),2)
    def test_wahanie_bez_slow(self):
        rows=silnik.segments('...',1,'wahanie')
        self.assertEqual(len(rows),1)
        self.assertRegex(rows[0]['text'],r'^\[[^\]]+\]$')
    def test_rozne_tempo_tego_samego_tekstu(self):
        self.rows[1]=('Brax',self.rows[0][1],'b.wav')
        self.emo[:2]=[('a.wav','spokojnie','0.8'),('b.wav','spokojnie','1.2')]
        self.save()
        a,b,_=silnik.jobs(root=self.d)
        self.assertEqual(len(partie.slots([a,b])),2)
    def test_blokada_nakladania_fragmentow(self):
        a=silnik.jobs(root=self.d)[0]
        a.args['transcript'].append(dict(start=.3,end=.5,text='A'))
        with self.assertRaises(ValueError):partie.payload([a])
    def test_jedna_emocja_na_partie(self):
        self.assertEqual(partie.plan(self.d)['zlecenia'],3)
    def test_bez_emocji_bez_zmian(self):
        (self.d/'emocje.csv').unlink()
        x=silnik.jobs(root=self.d)
        self.assertEqual(x[2].args['caption']['description'],silnik.prompt('voice_test_bbbb','Nie dotykaj mnie.')[1]['caption']['description'])
    def test_bledy(self):
        for zle in (('a.wav','nieznana','1'),('a.wav','zart','2.5'),('brak.wav','zart','1')):
            self.emo=[zle];self.save()
            with self.assertRaises(ValueError):studio.validate(self.d);silnik.jobs(root=self.d)
    def test_paczka(self):
        (self.d/'scena.csv').write_bytes(studio.csv_data(studio.EVENT,[]))
        studio.export(self.d);t=tempfile.TemporaryDirectory();self.addCleanup(t.cleanup);x=Path(t.name).resolve()
        (x/'postacie.csv').write_bytes((self.d/'postacie.csv').read_bytes())
        studio.import_set(x,self.d/'Do_Sound.zip')
        self.assertEqual((x/'emocje.csv').read_bytes(),(self.d/'emocje.csv').read_bytes())
if __name__=='__main__':unittest.main()
