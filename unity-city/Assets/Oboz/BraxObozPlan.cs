using System;
using UnityEngine;

/// <summary>
/// OBÓZ — PLAN OBOZU: 7 DNI, NA KONIEC TURNIEJ (właściciel 1.12, 19:30–19:31: „ten obóz musi być funkcjonalny od razu…
/// czy faktycznie tam jest co robić, że to miało jakiś sens”; „na końcu obozu zawsze będzie jakiś turniej… któryś zdobywa
/// miejsca, potem jakieś umiejętności”).
/// Dzień jak w prawdziwym obozie walki (FightCamp / Sweet Science of Fighting: rano bieg, potem technika na workach i
/// tarczach, siła, sparing 2–3 razy w tygodniu, regeneracja i sen). Każde zadanie odhacza się samo z prawdziwej akcji:
///  1. BIEG — 400 m biegu (licznik z ruchu Braxa)           → kondycja
///  2. WORKI — 30 trafień, w tym 6 kopnięć i 3 ciosy z COMBO  → siła / technika (BraxStatystyki.Worek)
///  3. TECHNIKA Z NYXĄ — trening w ringu: 15 trafień, 5 obron → technika
///  4. SIŁA — 2 stanowiska siłowe (opony, bale, sanie, drążki…) zaliczone minigrą ≥ 50 %
///  5. SPARING (dzień 2, 4, 6) — walka z Nyxą do końca         → technika / odporność (BraxStatystyki.Sparing)
///  6. SEN w domku — koniec dnia, energia do pełna. Niezrobione zadania przepadają — obniżają formę na turniej.
/// Dzień 7: TURNIEJ na arenie turniejowej — dziś finał z Nyxą (do dwóch wygranych rund). Forma z całego obozu = zdrowie
/// Braxa na start (60–100). Wynik: miejsce, medal i punkty umiejętności (wydawanie punktów — następny etap właściciela).
/// Potem nowy obóz od dnia 1 (statystyki zostają). Zapis: PlayerPrefs, jak BraxStatystyki.
/// </summary>
public static class BraxObozPlan
{
    public enum Zadanie { Bieg, Worki, Technika, Sila, Sparing, Sen }
    public static readonly string[] Nazwy = { "BIEG 400 M", "WORKI", "TECHNIKA Z NYXĄ", "SIŁA · 2 STANOWISKA", "SPARING Z NYXĄ", "SEN W DOMKU" };
    public const int DniObozu = 7, DzienTurnieju = 7;
    public const string Klucz = "braxhorn_oboz_plan_v1";
    public const float MetryBiegu = 400f;
    public const int WorekTrafien = 30, WorekKopniec = 6, WorekCombo = 3, NyxaTrafien = 15, NyxaObron = 5, Stanowisk = 2;

    [Serializable] class Dane
    {
        public int wersja = 1, oboz = 1, dzien = 1;
        public float bieg;
        public int worek, worekKop, worekCombo, nyxaTraf, nyxaObr, stanowiska;
        public bool sparing;
        public int zrobione, mozliwe;       // zadania zrobione / możliwe w dniach 1–6 tego obozu (forma)
        public bool turniejRozegrany;
        public int wynikTurnieju;           // 0 = jeszcze nie, 1 = wygrał Brax, 2 = wygrała Nyxa (drabinka w hali)
        public int zlote, srebrne, punktyUmiejetnosci;
        public string ostatniWynik = "";
    }

    public static event Action Zmiana;
    static Dane d;
    static Dane D
    {
        get
        {
            if (d != null) return d;
            d = new Dane();
            string raw = PlayerPrefs.GetString(Klucz, "");
            if (!string.IsNullOrEmpty(raw))
            {
                try { var z = JsonUtility.FromJson<Dane>(raw); if (z != null && z.wersja == 1 && z.dzien >= 1 && z.dzien <= DniObozu) d = z; }
                catch (Exception e) { Debug.LogWarning("BRAXHORN_OBOZ_PLAN zapis nieczytelny, nowy obóz: " + e.Message); }
            }
            return d;
        }
    }

    public static int Oboz => D.oboz;
    public static int Dzien => D.dzien;
    public static bool DzienTurniejowy => D.dzien >= DzienTurnieju;
    public static bool DzienSparingu => !DzienTurniejowy && D.dzien % 2 == 0;
    public static int Zlote => D.zlote;
    public static int Srebrne => D.srebrne;
    public static int PunktyUmiejetnosci => D.punktyUmiejetnosci;
    public static string OstatniWynik => D.ostatniWynik ?? "";
    public static bool TurniejRozegrany => D.turniejRozegrany;
    public static int WynikTurnieju => !D.turniejRozegrany ? 0 : D.wynikTurnieju != 0 ? D.wynikTurnieju
        : (D.ostatniWynik ?? "").Contains("1. MIEJSCE") ? 1 : 2;      // zapis sprzed 1.12 bez pola wyniku

    public static bool Zrobione(Zadanie z)
    {
        var x = D;
        switch (z)
        {
            case Zadanie.Bieg: return x.bieg >= MetryBiegu;
            case Zadanie.Worki: return x.worek >= WorekTrafien && x.worekKop >= WorekKopniec && x.worekCombo >= WorekCombo;
            case Zadanie.Technika: return x.nyxaTraf >= NyxaTrafien && x.nyxaObr >= NyxaObron;
            case Zadanie.Sila: return x.stanowiska >= Stanowisk;
            case Zadanie.Sparing: return x.sparing;
            default: return false;
        }
    }

    /// <summary>Zadania dzisiejszego dnia (bez snu); w dniu turnieju — żadnych, tylko turniej.</summary>
    public static bool Dzisiaj(Zadanie z) => !DzienTurniejowy && z != Zadanie.Sila && (z != Zadanie.Sparing || DzienSparingu) && z != Zadanie.Sen;

    public static string Postep(Zadanie z)
    {
        var x = D;
        switch (z)
        {
            case Zadanie.Bieg: return Mathf.FloorToInt(Mathf.Min(x.bieg, MetryBiegu)) + " / " + MetryBiegu.ToString("0") + " m";
            case Zadanie.Worki: return Mathf.Min(x.worek, WorekTrafien) + "/" + WorekTrafien + " · kopnięcia " + Mathf.Min(x.worekKop, WorekKopniec) + "/" + WorekKopniec + " · combo " + Mathf.Min(x.worekCombo, WorekCombo) + "/" + WorekCombo;
            case Zadanie.Technika: return "trafienia " + Mathf.Min(x.nyxaTraf, NyxaTrafien) + "/" + NyxaTrafien + " · obrony " + Mathf.Min(x.nyxaObr, NyxaObron) + "/" + NyxaObron;
            case Zadanie.Sila: return Mathf.Min(x.stanowiska, Stanowisk) + " / " + Stanowisk;
            case Zadanie.Sparing: return x.sparing ? "stoczony" : "ring lub arena · rozmowa z Nyxą";
            default: return "koniec dnia";
        }
    }

    public static int DzisZrobione { get { int n = 0; foreach (Zadanie z in Enum.GetValues(typeof(Zadanie))) if (Dzisiaj(z) && Zrobione(z)) n++; return n; } }
    public static int DzisMozliwe { get { int n = 0; foreach (Zadanie z in Enum.GetValues(typeof(Zadanie))) if (Dzisiaj(z)) n++; return n; } }

    /// <summary>Forma 0–1: zadania zrobione w dniach 1–6 (do dziś) + średnia statystyk.</summary>
    public static float Forma
    {
        get
        {
            int mozliwe = D.mozliwe + (DzienTurniejowy ? 0 : DzisMozliwe), zrobione = D.zrobione + (DzienTurniejowy ? 0 : DzisZrobione);
            float plan = mozliwe > 0 ? zrobione / (float)mozliwe : 0f;
            float st = 0f; for (int i = 0; i < 4; i++) st += BraxStatystyki.Wartosc((BraxStatystyki.Stat)i);
            return Mathf.Clamp01(plan * .7f + st / 400f * .3f);
        }
    }
    public static float ZdrowieNaTurniej => Mathf.Round(60f + 40f * Forma);

    // ---------------- zdarzenia z gry ----------------
    public static void Bieg(float metry)
    {
        if (DzienTurniejowy || metry <= 0f) return;
        bool przed = Zrobione(Zadanie.Bieg); D.bieg += metry;
        if (!przed && Zrobione(Zadanie.Bieg)) Zaliczone(Zadanie.Bieg);
        else if (Mathf.FloorToInt(D.bieg / 50f) != Mathf.FloorToInt((D.bieg - metry) / 50f)) Zapisz();
    }
    public static void Worek(bool kop, bool combo)
    {
        if (DzienTurniejowy) return;
        bool przed = Zrobione(Zadanie.Worki);
        D.worek++; if (kop) D.worekKop++; if (combo) D.worekCombo++;
        if (!przed && Zrobione(Zadanie.Worki)) Zaliczone(Zadanie.Worki); else Zapisz();
    }
    public static void Nyxa(bool trafienie, bool obrona)
    {
        if (DzienTurniejowy) return;
        bool przed = Zrobione(Zadanie.Technika);
        if (trafienie) D.nyxaTraf++; if (obrona) D.nyxaObr++;
        if (!przed && Zrobione(Zadanie.Technika)) { BraxStatystyki.Dodaj(BraxStatystyki.Stat.Technika, 4f); Zaliczone(Zadanie.Technika); } else Zapisz();
    }
    public static void Stanowisko(float wynik)
    {
        if (DzienTurniejowy || wynik < .5f) return;
        bool przed = Zrobione(Zadanie.Sila); D.stanowiska++;
        if (!przed && Zrobione(Zadanie.Sila)) Zaliczone(Zadanie.Sila); else Zapisz();
    }
    public static void Sparing()
    {
        if (!DzienSparingu || D.sparing) return;
        D.sparing = true; Zaliczone(Zadanie.Sparing);
    }

    static void Zaliczone(Zadanie z)
    {
        if (z == Zadanie.Bieg) BraxStatystyki.Dodaj(BraxStatystyki.Stat.Kondycja, 4f);
        Zapisz(true);
        BraxSport.Pokaz("PLAN DNIA · ZALICZONE: " + Nazwy[(int)z] + " · " + DzisZrobione + "/" + DzisMozliwe, 3.5f);
    }

    /// <summary>Sen w domku: koniec dnia. Zwraca komunikat dla gracza.</summary>
    public static string Sen()
    {
        if (DzienTurniejowy && !D.turniejRozegrany) return "DZIEŃ TURNIEJU — NAJPIERW TURNIEJ NA ARENIE";
        string wynik;
        if (DzienTurniejowy)
        {
            int nr = D.oboz + 1; int z = D.zlote, s = D.srebrne, p = D.punktyUmiejetnosci; string ost = D.ostatniWynik;
            d = new Dane { oboz = nr, zlote = z, srebrne = s, punktyUmiejetnosci = p, ostatniWynik = ost };
            wynik = "NOWY OBÓZ NR " + nr + " · DZIEŃ 1";
        }
        else
        {
            int zrob = DzisZrobione, moz = DzisMozliwe;
            D.zrobione += zrob; D.mozliwe += moz; D.dzien++;
            D.bieg = 0; D.worek = D.worekKop = D.worekCombo = D.nyxaTraf = D.nyxaObr = D.stanowiska = 0; D.sparing = false;
            wynik = "PLAN " + zrob + "/" + moz + " · " + (DzienTurniejowy ? "DZIŚ TURNIEJ!" : "DZIEŃ " + D.dzien + "/" + DniObozu);
        }
        Zapisz(true);
        return wynik;
    }

    /// <summary>Wynik turnieju (finał z Nyxą). Zwraca komunikat.</summary>
    public static string Turniej(bool wygrana)
    {
        if (D.turniejRozegrany) return "";
        D.turniejRozegrany = true; D.wynikTurnieju = wygrana ? 1 : 2;
        int punkty = wygrana ? 3 : 1;
        if (wygrana) D.zlote++; else D.srebrne++;
        D.punktyUmiejetnosci += punkty;
        D.ostatniWynik = "OBÓZ " + D.oboz + ": " + (wygrana ? "1. MIEJSCE · ZŁOTO" : "2. MIEJSCE · SREBRO");
        BraxStatystyki.Dodaj(BraxStatystyki.Stat.Odpornosc, wygrana ? 4f : 3f);
        Zapisz(true);
        return D.ostatniWynik + " · +" + punkty + " PKT UMIEJĘTNOŚCI · ŚPIJ W DOMKU = NOWY OBÓZ";
    }

    public static void ZapiszTeraz() { if (d != null) Zapisz(true); }
    // Na dysk tylko przy zaliczeniu, śnie, turnieju i pauzie aplikacji — nie przy każdym ciosie w worek.
    static void Zapisz(bool dysk = false) { PlayerPrefs.SetString(Klucz, JsonUtility.ToJson(D)); if (dysk) PlayerPrefs.Save(); Zmiana?.Invoke(); }
}
