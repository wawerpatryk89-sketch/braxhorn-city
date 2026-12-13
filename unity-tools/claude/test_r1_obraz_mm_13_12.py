"""Kontrakt R1. Sprawdzamy kod docelowy, próby kierunku map i przypadki awarii."""
import hashlib
import io
from pathlib import Path
import unittest
from unittest.mock import patch

from PIL import Image
import fetch_region as f


A = Path(__file__).resolve().parents[2] / 'unity-city/Assets'
PBR = (A/'CityRebuild/Shaders/CityStaticPBR.shader').read_text(encoding='utf-8')
R = (A/'Claude/Runtime/BraxObrazRejonu.cs').read_text(encoding='utf-8')
SKY = (A/'Editor/Claude/Region/BraxR1Niebo.cs').read_text(encoding='utf-8')


class ObrazR1(unittest.TestCase):
    def test_cienie_tylko_na_zewnatrz(self):
        self.assertEqual(R.count('wewnatrz ? Vector4.zero : new Vector4(swiatloSlonce, swiatloNiebo, odbicieNiebaWCieniu, 1f)'), 2)
        self.assertIn('Shader.SetGlobalVector(IdJedno, Vector4.zero)', R.split('void OnDisable()')[1])
        self.assertRegex(PBR, r'przepuszczanie = _ChampionsSwiatlo.w > \.5h\s*'
                         r'\? saturate\(i.baked.x\) \* saturate\(cienSlonca\)\s*'
                         r': min\(saturate\(i.baked.x\), cienSlonca\)')
        self.assertIn('swiatlo.x * nl * przepuszczanie', PBR)
        self.assertIn('R1Widocznosc(i.baked.x, cienSzkla)', PBR)
        cg = (A/'Claude/Shaders/BraxR1Szklo.cginc').read_text(encoding='utf-8')
        self.assertIn('saturate(wypalony) * saturate(dynamiczny)', cg)

    def test_obrot_szkla_i_odleglosc(self):
        szklo = PBR.split('float rough = R1Szorstkosc')[1].split('half pochlanianie')[0]
        self.assertIn('dot(R.xz,R.xz) > 1e-12', szklo)
        self.assertIn('atan2(kier.y, kier.x)', szklo)
        self.assertLess(szklo.index('R1NieboHDR'), szklo.index('_R1MaJPG'))
        self.assertIn('WorkingColour(_SkyColor.rgb)', szklo)
        self.assertIn('panorama * F * (1.0h - .65h * saturate(rough))', PBR)

    def test_pakowanie_nieba_po_odtworzeniu(self):
        imp = (A/'Editor/CityRebuild/Materials/BraxR1PbrImport.cs').read_text(encoding='utf-8')
        self.assertLess(imp.index('BraxR1Niebo.Import'), imp.index('BliskaKopiaR1'))
        self.assertIn('plik != Folder + Niebo && plik != Folder + Gory', SKY)
        self.assertIn('imp.ignoreMipmapLimit = hdr', SKY)
        self.assertIn('imp.streamingMipmaps = false', SKY)
        self.assertIn('nieboHDR.activeMipmapLimit', R)
        kontrola = SKY.split('static Texture2D Odzyskaj')[1].split('public static void Przypisz')[0]
        self.assertNotRegex(kontrola, r'SaveAndReimport|ImportAsset\(|SetDirty|SaveAssets')
        self.assertIn('AssetDatabase.GetAssetPath(teraz) != plik', kontrola)
        self.assertIn('scene.name != "BraxhornCity"', SKY)
        self.assertIn('report.summary.platform != BuildTarget.Android', SKY)

    def test_zestawy_drog_i_zieleni(self):
        skany = set(f.TEXTURES + f.TEXTURES_DWORZEC + f.TEXTURES_WYSPA + f.TEXTURES_BYDGOSZCZ)
        self.assertFalse({'sparse_grass','brown_mud_leaves_01','concrete_pavement_02','asphalt_track',
                          'concrete_wall_001','clean_asphalt'} - skany)
        profil = (A/'Editor/CityRebuild/Materials/BraxCityMaterials.cs').read_text(encoding='utf-8')
        self.assertIn('Osiedle/textures/grass004/', profil)
        self.assertIn('plik == "arm.png"', profil)

    def test_dane_arm_w_liniowym_rgb_i_suma(self):
        dane = io.BytesIO()
        Image.new('RGB', (96, 52), (211, 118, 7)).save(dane, 'PNG')
        b = dane.getvalue()
        item = dict(url='local', size=len(b), md5=hashlib.md5(b).hexdigest())
        with patch.object(f,'get',return_value=b):
            ob = Image.open(io.BytesIO(f._dane_mapy(item, 'png')))
            self.assertEqual(ob.size, (96, 52))
            self.assertLessEqual(max(abs(a-b) for a,b in zip(ob.getpixel((0,0)),(211,118,7))), 2)
            with self.assertRaises(ValueError):
                f._dane_mapy(dict(item, size=len(b)-1), 'png')
            with self.assertRaises(ValueError):
                f._dane_mapy(dict(item, md5='ff'*16), 'png')

    def test_nor_gl_preferuje_2k_z_rezerwa_1k(self):
        src = {'2k':{'exr':{'url':'n2'}},'1k':{'jpg':{'url':'n1'}}}
        with patch.object(f, '_dane_mapy', return_value=b'data') as fn:
            f._wybierz_mape(src,'nor_gl',('2k','1k'),'sparse_grass')
            fn.assert_called_once_with({'url':'n2'},'exr')
        with patch.object(f, '_dane_mapy', side_effect=[ValueError('uszkodzony EXR'), b'ok']), patch('builtins.print'):
            self.assertEqual(f._wybierz_mape(src,'nor_gl',('2k','1k'),'sparse_grass'), b'ok')
