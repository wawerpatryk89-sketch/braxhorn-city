using System;
using System.Collections.Generic;
using UnityEngine;

// MIASTO MISTRZÓW — GALE BRAXHORN NA ARENIE (właściciel 5.12: „gale, jak będą się odbywać na arenach, to w każdym telewizorze
// mają być oglądane i w kinie o odpowiednich godzinach, mechanikę można stworzyć tak samo [jak] losowanie Lotto”,
// „bukmacherkę dokończ”, „zakłady bez zawodników — stworzyć system”). Czysta logika (bez Unity w środku poza Mathf):
//  - TERMINARZ: gala w każdy PIĄTEK i NIEDZIELĘ o 20:00 według zegara telefonu (środa i sobota to losowania LOTOTO); 15 min
//    przed galą studio zapowiada kartę walk, po niej dwie godziny wyników;
//  - KARTA WALK: pięć walk (walka wieczoru na 5 rund, pozostałe na 3), zawodnicy ligi BRAXHORN — imię, nazwisko, ksywka,
//    kategoria wagowa, bilans, styl (stójka / parter / wszechstronny) i siła 60–95; ta sama karta na każdym telefonie
//    (z daty gali, jak losowanie);
//  - WYNIK: liczony z tej samej daty — kto wygra (prawdopodobieństwo z różnicy siły, krzywa logistyczna), czy przez nokaut,
//    poddanie czy decyzję (wg stylu), w której rundzie i minucie, liczba ciosów znaczących w każdej rundzie, nokdauny;
//  - KURSY: z tych samych prawdopodobieństw z marżą bukmachera 7 % (jak prawdziwe kursy), zaokrąglone do 0,05;
//  - CZAS TRANSMISJI: runda trwa 60 s gry (na zegarze transmisji 5:00), 30 s przerwy między walkami — cała gala ok. 20 min.
public static class BraxChampionsGala
{
    public const int Godzina = 20, Walk = 5;
    public const float Runda = 60f, PrzerwaRundy = 10f, PrzerwaWalki = 30f, Zapowiedz = 15f * 60f, Wyniki = 2f * 3600f;
    public const float Marza = .07f;
    public static readonly DayOfWeek[] Dni = { DayOfWeek.Friday, DayOfWeek.Sunday };
    public static readonly string[] Metody = { "KO/TKO", "PODDANIE", "DECYZJA" };
    public static readonly string[] Style = { "STÓJKA", "PARTER", "WSZECHSTRONNY" };
    public static readonly string[] Kategorie = { "MUSZA", "KOGUCIA", "PIÓRKOWA", "LEKKA", "PÓŁŚREDNIA", "ŚREDNIA", "PÓŁCIĘŻKA", "CIĘŻKA" };

    static readonly string[] Imiona = { "KAMIL", "MATEUSZ", "PATRYK", "DAWID", "SZYMON", "KACPER", "BARTOSZ", "ADRIAN", "DAMIAN", "ŁUKASZ",
        "MICHAŁ", "PIOTR", "TOMASZ", "MARCIN", "KRZYSZTOF", "SEBASTIAN", "MARIUSZ", "PAWEŁ", "RAFAŁ", "OSKAR", "IGOR", "WIKTOR", "MAKSYMILIAN", "FILIP" };
    static readonly string[] Nazwiska = { "KOWALSKI", "NOWAK", "WIŚNIEWSKI", "WÓJCIK", "KAMIŃSKI", "LEWANDOWSKI", "ZIELIŃSKI", "SZYMAŃSKI",
        "WOŹNIAK", "DĄBROWSKI", "KOZŁOWSKI", "JANKOWSKI", "MAZUR", "KWIATKOWSKI", "KRAWCZYK", "PIOTROWSKI", "GRABOWSKI", "NOWAKOWSKI",
        "PAWŁOWSKI", "MICHALSKI", "ADAMCZYK", "DUDEK", "ZAJĄC", "WIECZOREK", "JABŁOŃSKI", "KRÓL", "MAJEWSKI", "OLSZEWSKI", "STĘPIEŃ", "JAWORSKI" };
    static readonly string[] Ksywki = { "MŁOT", "WILK", "SKAŁA", "BESTIA", "CYKLON", "KAT", "TYTAN", "ORZEŁ", "PITBULL", "SNAJPER",
        "BULDOG", "GRANIT", "KOBRA", "ŻELAZNY", "HURAGAN", "DIABEŁ", "BYK", "SOKÓŁ", "NIEDŹWIEDŹ", "TORNADO" };

    public sealed class Zawodnik
    {
        public string imie, nazwisko, ksywka; public int sila, styl, wygrane, przegrane, wiek;
        public string Nazwa => imie + " „" + ksywka + "” " + nazwisko;
        public string Krotko => nazwisko;
        public string Bilans => wygrane + "-" + przegrane;
    }
    public sealed class Wynik
    {
        public int zwyciezca, metoda, runda; public float czas;      // czas: seconds into its round (game time, 0..Runda)
        public int[][] ciosy;                                         // [round][fighter] significant strikes
        public int[][] nokdauny;                                      // [round][fighter] knockdowns scored
        public int[] sedziowie = new int[3];                          // a decision: the judges' cards for the winner (e.g. 29, 29, 30)
        public int[] sedziowieP = new int[3];
    }
    public sealed class Walka
    {
        public int nr, kategoria, rundy; public Zawodnik a, b; public float pA;
        public float[] pMetoda = new float[6];                       // A by KO, SUB, DEC, B by KO, SUB, DEC
        public Wynik wynik; public float start, koniec;               // seconds from the gala's start
        public bool Wieczoru => nr == Walk - 1;
    }
    public sealed class Karta { public int id; public DateTime start; public Walka[] walki = new Walka[Walk]; public float Koniec => walki[Walk - 1].koniec; }

    // ---------------- the schedule ----------------
    public static int Id(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;
    public static DateTime Data(int id) => new DateTime(id / 10000, id / 100 % 100, id % 100, Godzina, 0, 0);
    static bool Dzien(DateTime d) => Array.IndexOf(Dni, d.DayOfWeek) >= 0;

    /// <summary>The gala on the air now or the last one whose results are still shown (start <= now < start + its length + Wyniki),
    /// else the next one. trwa: -1 before (the gala to come), 0 the pre-show, 1 live, 2 results.</summary>
    public static Karta Biezaca(DateTime now, out int trwa)
    {
        for (int k = -1; k <= 7; k++)
        {
            var d = now.Date.AddDays(k); if (!Dzien(d)) continue;
            var karta = KartaGali(Id(d)); var s = karta.start; double t = (now - s).TotalSeconds;
            if (t >= karta.Koniec + Wyniki) continue;                              // long over
            if (t >= karta.Koniec) { trwa = 2; return karta; }
            if (t >= 0) { trwa = 1; return karta; }
            trwa = t >= -Zapowiedz ? 0 : -1; return karta;
        }
        trwa = -1; return KartaGali(Id(now.Date));
    }

    /// <summary>The next gala that has not started yet (bets are taken until its start).</summary>
    public static Karta DoZakladow(DateTime now)
    {
        for (int k = 0; k <= 8; k++)
        {
            var d = now.Date.AddDays(k); if (!Dzien(d)) continue;
            if (Data(Id(d)) > now) return KartaGali(Id(d));
        }
        return KartaGali(Id(now.Date.AddDays(1)));
    }
    /// <summary>Is the gala over (every result known)?</summary>
    public static bool Rozstrzygnieta(int id, DateTime now) { var k = KartaGali(id); return (now - k.start).TotalSeconds >= k.Koniec; }

    // ---------------- the card ----------------
    static readonly Dictionary<int, Karta> pamiec = new Dictionary<int, Karta>();
    public static Karta KartaGali(int id)
    {
        if (pamiec.TryGetValue(id, out var k)) return k;
        var los = new System.Random(id * 7919 + 17);
        k = new Karta { id = id, start = Data(id) };
        float t = 0f;
        for (int i = 0; i < Walk; i++)
        {
            bool wieczoru = i == Walk - 1;
            var w = new Walka { nr = i, kategoria = los.Next(Kategorie.Length), rundy = wieczoru ? 5 : 3 };
            int baza = wieczoru ? 84 : 70 + i * 3;
            w.a = Nowy(los, baza); w.b = Nowy(los, baza);
            w.pA = 1f / (1f + Mathf.Exp(-(w.a.sila - w.b.sila) / 7f));
            Metody6(w);
            w.start = t;
            w.wynik = Symuluj(w, new System.Random(id * 104729 + i * 31 + 5));
            w.koniec = t + (w.wynik.runda - 1) * (Runda + PrzerwaRundy) + w.wynik.czas;
            t = w.koniec + PrzerwaWalki;
            k.walki[i] = w;
        }
        pamiec[id] = k;
        return k;
    }

    static Zawodnik Nowy(System.Random los, int baza)
    {
        var z = new Zawodnik
        {
            imie = Imiona[los.Next(Imiona.Length)], nazwisko = Nazwiska[los.Next(Nazwiska.Length)], ksywka = Ksywki[los.Next(Ksywki.Length)],
            sila = Mathf.Clamp(baza + los.Next(-8, 10), 60, 95), styl = los.Next(3), wiek = 21 + los.Next(16)
        };
        z.wygrane = 4 + (z.sila - 55) / 3 + los.Next(6); z.przegrane = los.Next(Mathf.Max(1, 9 - (z.sila - 60) / 5));
        return z;
    }

    // how a fighter of a style wins: [KO, SUB, DEC]
    static float[] Sposob(int styl) => styl == 0 ? new[] { .55f, .07f, .38f } : styl == 1 ? new[] { .18f, .47f, .35f } : new[] { .33f, .25f, .42f };

    static void Metody6(Walka w)
    {
        var sa = Sposob(w.a.styl); var sb = Sposob(w.b.styl);
        float dyst = w.rundy == 5 ? 1.15f : 1f;                     // a longer fight ends early more often
        for (int m = 0; m < 3; m++)
        {
            float ka = m < 2 ? sa[m] * dyst : sa[m]; float kb = m < 2 ? sb[m] * dyst : sb[m];
            w.pMetoda[m] = w.pA * ka; w.pMetoda[3 + m] = (1f - w.pA) * kb;
        }
        float suma = 0f; foreach (var p in w.pMetoda) suma += p;
        for (int m = 0; m < 6; m++) w.pMetoda[m] /= suma;
    }

    // the fight, round by round, from its own seed
    static Wynik Symuluj(Walka w, System.Random los)
    {
        var x = new Wynik { ciosy = new int[w.rundy][], nokdauny = new int[w.rundy][] };
        double u = los.NextDouble(), acc = 0; int wybor = 5;
        for (int m = 0; m < 6; m++) { acc += w.pMetoda[m]; if (u < acc) { wybor = m; break; } }
        x.zwyciezca = wybor < 3 ? 0 : 1; x.metoda = wybor % 3;
        if (x.metoda == 2) { x.runda = w.rundy; x.czas = Runda; }
        else
        {
            // an early finish: more often in the first rounds
            double r = los.NextDouble(); int runda = 1;
            for (int i = 1; i <= w.rundy; i++) { if (r < .42 || i == w.rundy) { runda = i; break; } r = (r - .42) / .58; }
            x.runda = runda; x.czas = 6f + (float)los.NextDouble() * (Runda - 8f);
        }
        var zw = x.zwyciezca == 0 ? w.a : w.b; var pr = x.zwyciezca == 0 ? w.b : w.a;
        for (int i = 0; i < w.rundy; i++)
        {
            x.ciosy[i] = new int[2]; x.nokdauny[i] = new int[2];
            if (i >= x.runda) continue;
            float czesc = i == x.runda - 1 ? x.czas / Runda : 1f;
            int wz = Mathf.RoundToInt((14 + los.Next(16) + (zw.sila - 70) / 3) * czesc), wp = Mathf.RoundToInt((9 + los.Next(14) + (pr.sila - 70) / 3) * czesc);
            x.ciosy[i][x.zwyciezca] = Mathf.Max(0, wz); x.ciosy[i][1 - x.zwyciezca] = Mathf.Max(0, wp);
            if (x.metoda == 0 && i == x.runda - 1) x.nokdauny[i][x.zwyciezca] = 1 + (los.NextDouble() < .3 ? 1 : 0);
            else if (los.NextDouble() < .08) x.nokdauny[i][los.Next(2)] = 1;
        }
        if (x.metoda == 2)
        {
            int max = 10 * w.rundy;
            for (int s = 0; s < 3; s++)
            {
                bool niejednoglosna = los.NextDouble() < .12 && s == 2;
                int przewaga = 1 + los.Next(Mathf.Max(1, w.rundy / 2 + 1));
                x.sedziowie[s] = niejednoglosna ? max - przewaga : max - (los.NextDouble() < .3 ? 1 : 0);
                x.sedziowieP[s] = niejednoglosna ? max - przewaga + (los.Next(2) + 1) : x.sedziowie[s] - przewaga;
            }
        }
        return x;
    }

    // ---------------- the odds ----------------
    // types: 0 A wins, 1 B wins, 2..4 A by KO / SUB / DEC, 5..7 B by KO / SUB / DEC
    public const int Typow = 8;
    public static float Prawdopodobienstwo(Walka w, int typ) => typ == 0 ? w.pA : typ == 1 ? 1f - w.pA : w.pMetoda[typ - 2];
    public static float Kurs(Walka w, int typ)
    {
        float p = Mathf.Clamp(Prawdopodobienstwo(w, typ), .005f, .995f);
        float k = 1f / (p * (1f + Marza));
        return Mathf.Max(1.05f, Mathf.Round(k * 20f) / 20f);
    }
    public static bool Trafiony(Walka w, int typ)
    {
        var x = w.wynik;
        if (typ == 0) return x.zwyciezca == 0;
        if (typ == 1) return x.zwyciezca == 1;
        int kto = typ < 5 ? 0 : 1, m = (typ - 2) % 3;
        return x.zwyciezca == kto && x.metoda == m;
    }
    public static string NazwaTypu(Walka w, int typ)
    {
        if (typ == 0) return w.a.Krotko + " WYGRA";
        if (typ == 1) return w.b.Krotko + " WYGRA";
        var z = typ < 5 ? w.a : w.b; return z.Krotko + " PRZEZ " + Metody[(typ - 2) % 3];
    }
    /// <summary>The result's words: "KOWALSKI PRZEZ KO/TKO · R2 3:41" (the round's minutes shown as a real 5-minute round).</summary>
    public static string OpisWyniku(Walka w)
    {
        var x = w.wynik; var z = x.zwyciezca == 0 ? w.a : w.b;
        if (x.metoda == 2)
        {
            bool jedn = x.sedziowie[0] > x.sedziowieP[0] && x.sedziowie[1] > x.sedziowieP[1] && x.sedziowie[2] > x.sedziowieP[2];
            return z.Krotko + " PRZEZ DECYZJĘ " + (jedn ? "JEDNOGŁOŚNĄ" : "NIEJEDNOGŁOŚNĄ") + " (" + x.sedziowie[0] + "-" + x.sedziowieP[0] + ", " + x.sedziowie[1] + "-" + x.sedziowieP[1] + ", " + x.sedziowie[2] + "-" + x.sedziowieP[2] + ")";
        }
        return z.Krotko + " PRZEZ " + Metody[x.metoda] + " · R" + x.runda + " " + Zegar(x.czas);
    }
    /// <summary>Game seconds of a round as the broadcast's round clock (a real round is 5:00).</summary>
    public static string Zegar(float sek)
    {
        int s = Mathf.Clamp(Mathf.RoundToInt(sek / Runda * 300f), 0, 300);
        return (s / 60) + ":" + (s % 60).ToString("00");
    }

    // ---------------- the live moment ----------------
    /// <summary>Where the gala is t seconds after its start: the fight (-1 before the first / after the last), its round
    /// (1..), seconds into the round (or the break), whether between rounds or between fights.</summary>
    public static void Chwila(Karta k, float t, out int walka, out int runda, out float wRundzie, out bool przerwa)
    {
        walka = -1; runda = 0; wRundzie = 0f; przerwa = false;
        if (t < 0f) return;
        for (int i = 0; i < Walk; i++)
        {
            var w = k.walki[i];
            if (t < w.start) { walka = i; przerwa = true; return; }
            if (t <= w.koniec)
            {
                walka = i; float d = t - w.start; float okres = Runda + PrzerwaRundy;
                runda = Mathf.Min(w.wynik.runda, 1 + (int)(d / okres)); float r = d - (runda - 1) * okres;
                if (r > Runda) { przerwa = true; wRundzie = r - Runda; } else wRundzie = r;
                return;
            }
        }
        walka = Walk;   // after the last fight
    }
}
