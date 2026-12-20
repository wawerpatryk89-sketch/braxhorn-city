"""Zgodność W01/W02, danych pokładów i wejść używanych też przez T11."""
from pathlib import Path
import hashlib, json, re, unittest

R=Path(__file__).resolve().parents[2]/'unity-city'
V6=R/'Assets/Braxhorn/FlotaV6'
ED=R/'Assets/Editor/Mistrzowie'
PACK='braxhorn-mistrzowie-poklady-v71-20261220'
MODELS={'W01':'PM_DIVINA','W02':'PM_AURELIA'}
def read(p):
    return p.read_text(encoding='utf-8-sig')

class Poklady(unittest.TestCase):
    def test_oryginalne_statki_i_manifest(self):
        base=json.loads(read(R/'Prywatne/braxhorn-mistrzowie-montaz-1712/manifest.json'))['files']
        ships=json.loads(read(Path(__file__).with_name('flota_v6.json')))['ships']
        self.assertEqual({a['id']:a['model'] for a in ships if a['id'] in MODELS},MODELS)
        for a in ships:
            if a['id'] in MODELS:
                self.assertEqual(a['sha256'],base['Assets/Braxhorn/FlotaV6/'+a['model']+'.glb'])
        m=json.loads(read(R/'Prywatne'/PACK/'manifest.json'))
        self.assertEqual(set(m['files']),{'Assets/Braxhorn/FlotaV6/MM127/'+v+'.bytes' for v in MODELS.values()})
        for part in m['parts']:
            b=(R/'Prywatne'/PACK/part['name']).read_bytes()
            self.assertEqual(len(b),part['size'])
            self.assertEqual(hashlib.sha256(b).hexdigest(),part['sha256'])
        ids=set()
        for n,digest in m['files'].items():
            gid=re.search(r'^guid: ([0-9a-f]{32})$',read(R/(n+'.meta')),re.M).group(1)
            self.assertNotIn(gid,ids)
            ids.add(gid)
            if (R/n).is_file():
                self.assertEqual(hashlib.sha256((R/n).read_bytes()).hexdigest(),digest)
        self.assertIn(PACK,read(Path(__file__).with_name('montaz_wlasciciela.py')))

    def test_przypisanie_danych_tylko_do_wycieczkowcow(self):
        ed=read(ED/'BraxChampionsFlotaV6.cs')
        assign=ed.index('kit.planPokladowV7=')
        self.assertLess(ed.index('if(bay.kind=="cruise_ship")'), assign)
        self.assertLess(assign,ed.index('if(bay.kind!="yacht")'))
        self.assertIn('if(!kit.planPokladowV7)',ed)
        kit=read(V6/'BraxShipKit.cs')
        self.assertIn('BraxPokladyV7.Install(this)',kit)
        self.assertIn('if(!fitted && addSurfaceColliders)',kit)
        deck=read(V6/'BraxPokladyV7.cs')
        self.assertNotIn('Resources.Load',deck)
        self.assertLess(deck.index('kit.planPokladowV7'),deck.index('BraxPlanPokladow.Read('))
        self.assertIn('owner.Rollback()',deck)
        self.assertIn('SolidCount!=9',deck)
        self.assertIn('if(div)frame.gameObject.AddComponent<BraxPingPongV7>',deck)

    def test_powrot_do_kabiny_i_niezalezne_dojscia_t11(self):
        seat=read(R/'Assets/Claude/BraxSeat.cs')
        self.assertIn('if (s.approach)',seat)
        self.assertIn('s.approach.position - p',seat)
        self.assertIn('if (s.pokladV7)',seat)
        self.assertIn('pokladV7.InverseTransformPoint(before)',seat)
        self.assertIn('pokladV7.TransformPoint(miejsceV7) : before',seat)
        self.assertIn('seat.pokladV7=transform',read(V6/'BraxPokladyV7.cs'))
        self.assertIn('LadowanieV7',read(R/'Assets/Mistrzowie/BraxRejsStatku.cs'))
        odbior=read(ED/'BraxOdbiorV7.cs')
        self.assertIn('v.RoomCount==(div?28:15)',odbior)
        self.assertIn('ships.Length==2',odbior)
        self.assertIn('kit.planPokladowV7.name == kit.model',odbior)
        self.assertIn('seen.Count == 2',odbior)
        self.assertEqual(read(ED/'BraxChampionsBuild.cs').count('BraxOdbiorV7.SprawdzZapis(scene);'),2)

if __name__=='__main__':
    unittest.main()
