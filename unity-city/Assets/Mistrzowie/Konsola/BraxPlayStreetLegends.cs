using System;

// MIASTO MISTRZÓW - BRAXHORN PLAY: STREET LEGENDS (being made: owner 05:15 "stwórz te gry pod to"). Until it is, its card says so.
public sealed class BraxPlayStreetLegends : BraxPlayGra
{
    public override void Zacznij() { }
    public override void Krok(float dt, BraxPlayWejscie w) { if (w.Wcisnal(BraxPlayWejscie.A) || w.Wcisnal(BraxPlayWejscie.B)) { Koniec = true; Opis = "W PRZYGOTOWANIU"; } }
    public override void Rysuj(BraxPlayEkran e)
    {
        e.GradientV(0, 0, BraxPlayEkran.W, BraxPlayEkran.H, BraxPlayEkran.C(10, 12, 20), BraxPlayEkran.C(30, 10, 20));
        var f = sys.F("bi72"); var m = sys.F("sb22");
        if (f != null) f.PiszCien(e, "STREET LEGENDS", 480, 200, 0xFFFFFFFFu, 1f, 0);
        if (m != null) m.Pisz(e, "GRA W PRZYGOTOWANIU  •  A / B  WRÓĆ", 480, 300, BraxPlayEkran.C(180, 186, 200), 1f, 0);
    }
}
