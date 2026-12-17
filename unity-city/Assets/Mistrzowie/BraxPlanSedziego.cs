using System;
using Gala = BraxChampionsGala;

// Plan jest tylko odczytem istniejącej karty. Nie rozstrzyga walk i nie uruchamia transmisji.
public static class BraxPlanSedziego
{
    public const double Zapowiedz = 22, PoWalce = 7;

    public static bool Prowadzi(int arena, Gala.Karta karta) =>
        arena >= 1 && arena <= Gala.Dni.Length && karta.start.DayOfWeek == Gala.Dni[arena - 1];

    public static Gala.Karta Ostatnia(int arena, DateTime teraz)
    {
        for (int i = 0; i <= 7; ++i)
        {
            var dzien = teraz.Date.AddDays(-i);
            if (dzien.DayOfWeek != Gala.Dni[arena - 1]) continue;
            var karta = Gala.KartaGali(Gala.Id(dzien));
            if ((teraz - karta.start).TotalSeconds >= karta.Koniec + PoWalce) return karta;
        }
        return null;
    }

    public static Gala.Walka NaMacie(Gala.Karta karta, double t)
    {
        foreach (var w in karta.walki)
            if (t >= w.start - Zapowiedz && t < w.koniec + PoWalce) return w;
        return null;
    }

    static string Werdykt(Gala.Wynik x)
    {
        // Nagrania Red i Blue wprost mówią o jednogłośnej decyzji.
        if (x.metoda != 2) return "Winner";
        for (int i = 0; i < 3; ++i)
            if (x.sedziowie[i] <= x.sedziowieP[i]) return "Winner";
        return x.zwyciezca == 0 ? "Red" : "Blue";
    }

    // t jest czasem od początku całej gali. Wyprzedzenia gestów odpowiadają polu signal w Clips.json.
    public static string Gest(int arena, Gala.Walka w, double t, out double od)
    {
        double start = w.start, koniec = w.koniec;
        if (t >= koniec + 2.5) { od = koniec + 2.5; return Werdykt(w.wynik); }
        if (t >= koniec - .22) { od = koniec - .22; return "End"; }
        for (int i = w.wynik.runda - 1; i > 0; --i)
        {
            double runda = start + i * (Gala.Runda + Gala.PrzerwaRundy);
            double przerwa = runda - Gala.PrzerwaRundy;
            double wznowienie = runda - (arena == 2 ? .57 : .425);
            if (t >= runda + 1.4) { od = runda + 1.4; return "Watch"; }
            if (t >= wznowienie) { od = wznowienie; return "Resume"; }
            if (t >= przerwa + 2.2) { od = przerwa + 2.2; return "Corners"; }
            if (t >= przerwa - .21) { od = przerwa - .21; return "Break"; }
        }
        if (t >= start + 1.2) { od = start + 1.2; return "Watch"; }
        if (t >= start - .425) { od = start - .425; return "Fight"; }
        if (t >= start - 3) { od = start - 3; return "ReadyBlue"; }
        if (t >= start - 5) { od = start - 5; return "Ready"; }
        if (t >= start - 9.1) { od = start - 9.1; return "Rules"; }
        if (t >= start - 11.6) { od = start - 11.6; return "Center"; }
        if (t >= start - 14.9) { od = start - 14.9; return "Second"; }
        if (t >= start - 18.4) { od = start - 18.4; return "First"; }
        od = start - Zapowiedz;
        return w.Wieczoru ? "Welcome" : "Watch";
    }
}
