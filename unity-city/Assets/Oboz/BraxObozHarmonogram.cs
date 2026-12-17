using System;
using P = BraxLigaTabela.Proba;

// Pure camp calendar. Athlete slots stay stable across activities and saves.
public static class BraxObozHarmonogram
{
    public const int Zawodnikow = 10, ZadaniaTreningowe = 5, SerieBiegu = 3;
    static readonly P[] Obwod = { P.Kettle, P.Porecze, P.Brzuszki, P.Rower, P.Fale,
        P.Stopien, P.Rozgrzewka };
    // Only the controlled athlete has input, a partner for pads and access
    // to the single measured treadmill. NPCs keep their physical circuits.
    // Two stations before lunch, two after. The shared lap is always first.
    static readonly P[,] StacjeGracza = {
        { P.Kettle, P.Porecze, P.Brzuszki, P.Rower },
        { P.Bieznia, P.Tarcze, P.Drazek, P.Skakanka },
        { P.Lina, P.Uniki, P.Rower, P.Fale },
        { P.Skakanka, P.Wyciskanie, P.Stopien, P.Tarcze },
        { P.Rozgrzewka, P.Uniki, P.Bieznia, P.Drazek }
    };

    [Serializable] public sealed class StartBiegu
    {
        public int uczestnik, pas;
        public StartBiegu(int uczestnik, int pas) { this.uczestnik = uczestnik; this.pas = pas; }
    }
    [Serializable] public sealed class Para
    {
        public int zawodnikA, zawodnikB, dzien, numer;
        public Para(int a, int b, int dzien, int numer)
        { zawodnikA = a; zawodnikB = b; this.dzien = dzien; this.numer = numer; }
    }

    public static int LiczbaZadan(int dzien) => dzien >= 1 && dzien <= 5 ? 5 : dzien <= 7 && dzien >= 6 ? 1 : 0;
    public static P Zadanie(int kto, int dzien, int indeks, bool sterowany = false)
    {
        if (kto < 0 || kto >= Zawodnikow || indeks < 0 || indeks >= LiczbaZadan(dzien)) return P.Plan;
        if (indeks == 0) return P.Petla;
        if (sterowany) return StacjeGracza[dzien - 1, indeks - 1];
        return Obwod[(kto * 2 + (dzien - 1) * 4 + indeks - 1) % Obwod.Length];
    }
    public static P[] Zadania(int kto, int dzien, bool sterowany = false)
    {
        if (kto < 0 || kto >= Zawodnikow) return new P[0];
        var proby = new P[LiczbaZadan(dzien)];
        for (int i = 0; i < proby.Length; i++) proby[i] = Zadanie(kto, dzien, i, sterowany);
        return proby;
    }
    public static int IndeksZadania(int kto, int dzien, P proba, bool sterowany = false)
    {
        for (int i = 0; i < LiczbaZadan(dzien); i++) if (Zadanie(kto, dzien, i, sterowany) == proba) return i;
        return -1;
    }
    public static StartBiegu[] SeriaBiegu(int dzien, int seria)
    {
        if (dzien < 1 || dzien > 7 || seria < 0 || seria >= SerieBiegu) return new StartBiegu[0];
        int n = seria == 2 ? 2 : 4;
        var start = new StartBiegu[n];
        for (int i = 0; i < n; i++)
            start[i] = new StartBiegu(((dzien - 1) * 3 + seria * 4 + i) % Zawodnikow, (i + 2 * (dzien - 1)) % 4);
        return start;
    }

    // Each group runs once, works on footwork once and shadowboxes once.
    // These warmups are never posted as daily scores or equipment results.
    public enum RolaSerii { Brak, Tor, Nogi, Cien }
    public static RolaSerii Rola(int dzien,int seria,int kto)
    {
        if(dzien<1||dzien>7||seria<0||seria>=SerieBiegu||kto<0||kto>=Zawodnikow)return RolaSerii.Brak;
        int numer=(kto+Zawodnikow-((dzien-1)*3)%Zawodnikow)%Zawodnikow;
        int grupa=numer/4;
        if(grupa==seria)return RolaSerii.Tor;
        return grupa==(seria+1)%SerieBiegu?RolaSerii.Nogi:RolaSerii.Cien;
    }

    // Nine distinct round-robin rounds, then a repeat of round one. Nobody has
    // two opponents at once or fights the same opponent twice on one day.
    public static Para[] ParySparingu(int dzien, int numer)
    {
        if (dzien < 1 || dzien > 5 || numer < 0 || numer > 1) return new Para[0];
        int runda = ((dzien - 1) * 2 + numer) % 9;
        var pary = new Para[5];
        for (int i = 0; i < pary.Length; i++)
        {
            int a = i == 0 ? 0 : 1 + (i - 1 + runda) % 9;
            int b = 1 + (8 - i + runda) % 9;
            pary[i] = new Para(a, b, dzien, numer);
        }
        return pary;
    }
    public static int PartnerSparingu(int kto, int dzien, int numer)
    {
        if (kto < 0 || kto >= Zawodnikow || dzien < 1 || dzien > 5 || numer < 0 || numer > 1) return -1;
        int runda = ((dzien - 1) * 2 + numer) % 9;
        int pozycja = kto == 0 ? 0 : 1 + (kto - 1 - runda + 9) % 9;
        int przeciwna = 9 - pozycja;
        return przeciwna == 0 ? 0 : 1 + (przeciwna - 1 + runda) % 9;
    }
}
