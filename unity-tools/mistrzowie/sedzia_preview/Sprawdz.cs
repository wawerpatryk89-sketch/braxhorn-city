// dotnet run --project unity-tools/mistrzowie/sedzia_preview
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Plan = BraxPlanSedziego;
using Gala = BraxChampionsGala;

static class Sprawdz
{
    static void Wymagaj(bool ok, string blad)
    {
        if (!ok) throw new InvalidDataException(blad);
    }

    static void Main()
    {
        for (int a = 1; a <= 2; a++)
        {
            string plik = Path.Combine(AppContext.BaseDirectory, "A" + a, "Clips.json");
            using var json = JsonDocument.Parse(File.ReadAllText(plik));
            var klipy = json.RootElement.GetProperty("clips").EnumerateArray()
                .ToDictionary(k => k.GetProperty("name").GetString());
            int walki = 0, wznowienia = 0, czerwony = 0, niebieski = 0, inne = 0;
            for (int tydzien = 0; tydzien < 100; ++tydzien)
            {
                var dzien = new DateTime(2026, 12, a == 1 ? 18 : 20, 20, 0, 0).AddDays(7 * tydzien);
                var karta = Gala.Biezaca(dzien, out int faza);
                Wymagaj(faza == 1 && Plan.Prowadzi(a, karta) && !Plan.Prowadzi(3 - a, karta), "Arena");
                Wymagaj(Plan.Ostatnia(a, dzien).start == dzien.AddDays(-7), "Wyciek wyniku przed końcem gali");
                Wymagaj(Plan.Ostatnia(a, dzien.AddSeconds(karta.Koniec + 8)) == karta, "Brak powtórki");
                foreach (var w in karta.walki)
                {
                    walki++;
                    void Sygnal(double t, string nazwa)
                    {
                        Wymagaj(Plan.Gest(a, w, t, out double od) == nazwa, nazwa);
                        Wymagaj(Math.Abs(t - od - klipy[nazwa].GetProperty("signal").GetDouble()) < .0001, "Synchronizacja " + nazwa);
                    }
                    Sygnal(w.start, "Fight");
                    for (int r = 1; r < w.wynik.runda; r++)
                    {
                        double t = w.start + r * (Gala.Runda + Gala.PrzerwaRundy);
                        Sygnal(t - Gala.PrzerwaRundy, "Break");
                        Sygnal(t, "Resume");
                        wznowienia++;
                    }
                    Sygnal(w.koniec, "End");
                    Wymagaj(Plan.NaMacie(karta, w.koniec + Plan.PoWalce) == null, "Przerwa między walkami");
                    string wynik = Plan.Gest(a, w, w.koniec + 2.51, out _);
                    string oczekiwany = Gala.OpisWyniku(w).Contains(" DECYZJĘ JEDNOGŁOŚNĄ")
                        ? (w.wynik.zwyciezca == 0 ? "Red" : "Blue") : "Winner";
                    Wymagaj(wynik == oczekiwany, "Werdykt");
                    if (wynik == "Red") czerwony++;
                    else if (wynik == "Blue") niebieski++;
                    else inne++;

                    string poprzedni = null;
                    double ostatni = 0;
                    for (double t = w.start - Plan.Zapowiedz; t < w.koniec + Plan.PoWalce; t += .05)
                    {
                        var g = Plan.Gest(a, w, t, out double od);
                        Wymagaj(Plan.NaMacie(karta, t) == w && od <= t, "Zła walka");
                        Wymagaj(g != "Welcome" || w.Wieczoru, "Zapowiedź walki wieczoru");
                        Wymagaj(g != wynik || t >= w.koniec, "Przedwczesny werdykt");
                        Wymagaj(g != "Warning" && g != "Time", "Brak faulu i pauzy w karcie");
                        if (poprzedni == g) continue;
                        if (poprzedni != null && poprzedni != "Watch")
                            Wymagaj(od - ostatni >= klipy[poprzedni].GetProperty("seconds").GetDouble(), "Urwany gest " + poprzedni);
                        poprzedni = g;
                        ostatni = od;
                    }
                }
            }
            Wymagaj(czerwony > 0 && niebieski > 0 && inne > 0 && wznowienia > 0, "Pokrycie");
            Console.WriteLine($"A{a} PASS  walki={walki}, wznowienia={wznowienia}, Red={czerwony}, Blue={niebieski}, Winner={inne}");
        }
    }
}
