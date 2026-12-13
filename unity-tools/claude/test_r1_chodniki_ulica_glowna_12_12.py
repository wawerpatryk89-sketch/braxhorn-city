"""Kontrole źródłowe UV i materiałów ulicy głównej oraz Dworcowej w R1."""
import re
import unittest
from pathlib import Path


EDITOR = Path(__file__).resolve().parents[2] / "unity-city/Assets/Editor"


def kod(plik):
    tekst = (EDITOR / plik).read_text(encoding="utf-8")
    return re.sub(r"\s+", "", re.sub(r"//[^\n]*|/\*[\s\S]*?\*/", "", tekst))


ULICA = kod("CityRebuild/BraxCityGround.cs")
DWORZEC = kod("Claude/Region/BraxMiastoDworzec.cs")


class ChodnikiR1(unittest.TestCase):
    def test_wspolny_skan_dla_obu_grup_kamieni_i_jezdni(self):
        self.assertIn("boolr1=BraxRegion.Enabled;", ULICA)
        self.assertIn("pavement=r1?BraxMiastoDrogi.Chodnik():null;", ULICA)
        self.assertIn("pavementVariation=pavement;if(!pavement){", ULICA)
        self.assertIn("asphalt=r1?BraxMiastoDrogi.Wspolny():null;if(!asphalt){", ULICA)
        self.assertIn('Pavers(root,side+"hand-laidfullstonepavers",light,pavement)', ULICA)
        self.assertIn('Pavers(root,side+"naturalstonevariation",dark,pavementVariation)', ULICA)

    def test_uv_gory_i_bokow_bez_powtornego_skalowania(self):
        self.assertIn("worldPavingUV=pavement!=null;", ULICA)
        self.assertIn("newVector3(w,thickness,d),worldPavingUV?1f:1.8f", ULICA)
        p = ULICA.split("staticvoidPavers(", 1)[1].split("staticvoidCobblestone(", 1)[0]
        self.assertIn("if(!worldPavingUV)return;", p)
        self.assertIn("varp=vertices[i];varn=normals[i];", p)
        self.assertIn("uv[i]=Mathf.Abs(n.y)>.7f?newVector2(p.x,p.z)"
                      ":Mathf.Abs(n.x)>Mathf.Abs(n.z)?newVector2(p.z,p.y):newVector2(p.x,p.y);", p)
        self.assertIn("mesh.uv=uv;mesh.RecalculateTangents();", p)

    def test_przejscia_i_fugi_pozostaja_wyciete(self):
        self.assertIn("varcrossingCutouts=BraxCitySystemsBuild.CrossingCurbCuts;", ULICA)
        self.assertIn("surfaceY-thickness-.004f,joints,crossingCutouts", ULICA)
        self.assertIn("if(crossingCutouts.Any(c=>c.Overlaps(cell,true)))continue;", ULICA)
        self.assertIn("floatw=x1-x0-gap,d=endZ-z-gap;", ULICA)

    def test_dworzec_zachowuje_odrebny_granit_placu(self):
        self.assertIn("chodnik=BraxMiastoDrogi.Chodnik();if(!chodnik)chodnik=T(", DWORZEC)
        self.assertIn("asfalt=BraxMiastoDrogi.Wspolny();if(!asfalt)asfalt=T(", DWORZEC)
        self.assertIn('plyty=T("płytyplacu(granit)"', DWORZEC)


if __name__ == "__main__":
    unittest.main()
