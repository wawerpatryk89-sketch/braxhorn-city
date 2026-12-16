using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BRAXHORN — statystyki zawodnika i drzewko ciosów (CIOSY.md, decyzja właściciela 31.10; właściciel 30.11, 23:18:
/// „ktoś wie, że na obozie umiejętności albo zdobywa, albo wytrzymałość, albo jakieś nowe ciosy”).
///
/// Cztery statystyki 0–100 %: Siła (worek, bale, opony), Kondycja (bieg, skakanka, skoki), Technika (tarcze, uniki,
/// sparingi), Odporność (sparingi, sauna). Trening kosztuje Energię; sen w domku odnawia ją do pełna. Przyrost maleje
/// wraz z poziomem (pierwsze punkty łatwo, ostatnie trudno). Nowe ciosy odblokowują progi z CIOSY.md (drzewko Braxa).
/// Zapis: PlayerPrefs (jeden zapis gracza dla całej gry — do przeniesienia do wspólnego rdzenia, gdy powstanie).
/// Walka jeszcze nie czyta odblokowanych ciosów — to następny krok (kontroler walki 2.5D).
/// </summary>
public static class BraxStatystyki
{
    public enum Stat { Sila, Kondycja, Technika, Odpornosc }
    public static readonly string[] Nazwy = { "SIŁA", "KONDYCJA", "TECHNIKA", "ODPORNOŚĆ" };
    public const string Klucz = "braxhorn_statystyki_v1";
    public const float Start = 10f, EnergiaMax = 100f, KosztTreningu = 15f, OdnowaNaMinute = 6f;

    [Serializable] class Dane
    {
        public int wersja = 1;
        public float[] stat = { Start, Start, Start, Start };
        public float energia = EnergiaMax;
        public List<string> ciosy = new List<string>();
        public int sparingiWygrane;
        public int drazekPoziomZaliczony, drazekRekord, drazekDzienNagrody;
        public int skakankaRekord, skakankaNajlepszyWynik;
        public float drazekRekordCzas, linaSekundy, sprintSekundy, petlaSekundy;
        public int drazekDzienWyniku,drazekDzisPowt;
        public float drazekDzisCzas;
        public long zapisanoTicks;
    }

    /// <summary>Próg → cios (CIOSY.md, drzewko Braxa). stat = −1: wszystkie statystyki ≥ próg.</summary>
    public struct Cios { public string id, nazwa; public int stat; public float prog; }
    public static readonly Cios[] Drzewko =
    {
        new Cios { id = "unik", nazwa = "UNIK I SCHYLENIE", stat = (int)Stat.Technika, prog = 20 },
        new Cios { id = "sierpowy", nazwa = "SIERPOWY", stat = (int)Stat.Sila, prog = 25 },
        new Cios { id = "korpus", nazwa = "JAB-CROSS NA KORPUS", stat = (int)Stat.Technika, prog = 40 },
        new Cios { id = "kopniecie_mma", nazwa = "KOPNIĘCIE MMA", stat = (int)Stat.Sila, prog = 50 },
        new Cios { id = "kip_up", nazwa = "KIP-UP (SZYBKIE WSTANIE)", stat = (int)Stat.Odpornosc, prog = 50 },
        new Cios { id = "kombo1", nazwa = "KOMBO 1: JAB–CROSS–HAK", stat = (int)Stat.Technika, prog = 60 },
        new Cios { id = "kolano_lokiec", nazwa = "KOLANO I ŁOKIEĆ (USTAWKI)", stat = (int)Stat.Sila, prog = 75 },
        new Cios { id = "kombo2", nazwa = "KOMBO 2: UNIK–HAK–KOPNIĘCIE", stat = (int)Stat.Technika, prog = 80 },
        new Cios { id = "finisher", nazwa = "FINISHER: RZUT PRZEZ RAMIĘ", stat = -1, prog = 90 },
    };
    public const float ProgEgzaminu = 60f;              // egzamin u trenera: wszystkie statystyki ≥ 60 %

    public static event Action Zmiana;
    static Dane d; static float ostatniaOdnowa = -1f;

    static Dane D
    {
        get
        {
            if (d != null) return d;
            d = new Dane();
            string raw = PlayerPrefs.GetString(Klucz, "");
            if (!string.IsNullOrEmpty(raw))
            {
                try
                {
                    var z = JsonUtility.FromJson<Dane>(raw);
                    if (z != null && z.wersja == 1 && z.stat != null && z.stat.Length == 4) d = z;
                }
                catch (Exception e) { Debug.LogWarning("BRAXHORN_STATYSTYKI zapis nieczytelny, start od nowa: " + e.Message); }
            }
            if (d.ciosy == null) d.ciosy = new List<string>();
            // energia odnawia się także, gdy gra była zamknięta (najwyżej do pełna)
            if (d.zapisanoTicks > 0 && d.zapisanoTicks <= DateTime.MaxValue.Ticks)
            {
                double min = (DateTime.UtcNow - new DateTime(d.zapisanoTicks, DateTimeKind.Utc)).TotalMinutes;
                if (min > 0) d.energia = Mathf.Min(EnergiaMax, d.energia + (float)min * OdnowaNaMinute);
            }
            return d;
        }
    }

    public static float Wartosc(Stat s) => D.stat[(int)s];
    public static float Energia { get { Odnow(); return D.energia; } }
    public static IReadOnlyList<string> Ciosy => D.ciosy;
    public static int SparingiWygrane => D.sparingiWygrane;
    static readonly int[] CeleDrazka={5,8,12,16,20,25};
    static readonly float[] ProgiSilyDrazka={0f,14f,22f,32f,45f,60f};
    static int DzienDrazka=>(BraxObozPlan.Oboz-1)*BraxObozPlan.DniObozu+BraxObozPlan.Dzien;
    public static int PoziomDrazka
    {
        get
        {
            int p=Mathf.Clamp(D.drazekPoziomZaliczony,0,CeleDrazka.Length-1);
            if(D.drazekDzienNagrody==DzienDrazka && D.drazekPoziomZaliczony<CeleDrazka.Length && p>0)p--;
            while(p>0&&Wartosc(Stat.Sila)<ProgiSilyDrazka[p])p--;
            return p;
        }
    }
    public static int CelDrazka=>CeleDrazka[PoziomDrazka];
    public static int RekordDrazka=>D.drazekRekord;
    public static string RekordDrazkaOpis=>D.drazekRekord>0?D.drazekRekord+" powt. · "+D.drazekRekordCzas.ToString("0.0")+" s":"brak";
    public static string DrazekDzis=>D.drazekDzienWyniku==DzienDrazka&&D.drazekDzisPowt>0?D.drazekDzisPowt+" powt. · "+D.drazekDzisCzas.ToString("0.0")+" s":"cel "+CelDrazka+" powt.";
    public static string ZapiszDrazek(int powt,float czas,int poziom,bool ukonczono)
    {
        poziom=Mathf.Clamp(poziom,0,CeleDrazka.Length-1);
        powt=Mathf.Clamp(powt,0,CeleDrazka[poziom]);
        bool rekord=powt>D.drazekRekord||(powt>0&&powt==D.drazekRekord&&czas>0f&&
            (D.drazekRekordCzas<=0f||czas<D.drazekRekordCzas));
        if(rekord){D.drazekRekord=powt;D.drazekRekordCzas=czas;}
        if(D.drazekDzienWyniku!=DzienDrazka){D.drazekDzienWyniku=DzienDrazka;D.drazekDzisPowt=0;D.drazekDzisCzas=0f;}
        if(powt>D.drazekDzisPowt||(powt>0&&powt==D.drazekDzisPowt&&czas>0f&&czas<D.drazekDzisCzas)){D.drazekDzisPowt=powt;D.drazekDzisCzas=czas;}
        string wynik=powt+" POWT. · "+czas.ToString("0.0")+" s";
        if(ukonczono&&powt==CeleDrazka[poziom]&&poziom==D.drazekPoziomZaliczony&&D.drazekDzienNagrody!=DzienDrazka)
        {
            D.drazekPoziomZaliczony++;D.drazekDzienNagrody=DzienDrazka;
            float sila=Dodaj(Stat.Sila,5f);
            wynik+=" · +"+sila.ToString("0.0")+" SIŁA";
        }
        if(rekord)wynik+=" · REKORD";
        Zapisz();Zmiana?.Invoke();return wynik;
    }
    public static float CzasObozu(string tor) => tor=="LINA"?D.linaSekundy:tor=="SPRINT"?D.sprintSekundy:D.petlaSekundy;
    public static bool ZapiszCzasObozu(string tor,float sekundy)
    {
        float stary=CzasObozu(tor);
        if(!(sekundy>0f) || float.IsInfinity(sekundy) || (stary>0f && sekundy>=stary))return false;
        if(tor=="LINA")D.linaSekundy=sekundy;
        else if(tor=="SPRINT")D.sprintSekundy=sekundy;
        else if(tor=="PETLA")D.petlaSekundy=sekundy;
        else return false;
        Zapisz();Zmiana?.Invoke();return true;
    }

    public static int RekordSkakanki=>D.skakankaRekord;
    public static string ZapiszSkakanke(int punkty,int seria)
    {
        punkty=Mathf.Max(0,punkty);seria=Mathf.Clamp(seria,0,punkty);
        bool rekord=seria>D.skakankaRekord;
        D.skakankaRekord=Mathf.Max(D.skakankaRekord,seria);
        D.skakankaNajlepszyWynik=Mathf.Max(D.skakankaNajlepszyWynik,punkty);
        Zapisz();Zmiana?.Invoke();
        return "SKAKANKA · PUNKTY "+punkty+" · NAJLEPSZA SERIA "+seria+(rekord?" · REKORD":"");
    }
    public static bool EgzaminOtwarty
    {
        get { for (int i = 0; i < 4; i++) if (D.stat[i] < ProgEgzaminu) return false; return true; }
    }

    static void Odnow()
    {
        float t = Time.unscaledTime;
        if (ostatniaOdnowa < 0) { ostatniaOdnowa = t; return; }
        float dt = t - ostatniaOdnowa; if (dt < 1f) return;
        ostatniaOdnowa = t;
        D.energia = Mathf.Min(EnergiaMax, D.energia + dt / 60f * OdnowaNaMinute);
    }

    public static bool MaEnergie(float koszt = KosztTreningu) => Energia >= koszt;

    /// <summary>Przyrost z treningu: punkty × wynik minigry (0–1), maleje z poziomem. Zwraca faktyczny przyrost.</summary>
    public static float Dodaj(Stat s, float punkty)
    {
        int i = (int)s; float v = D.stat[i];
        float przyrost = Mathf.Max(0f, punkty) * Mathf.Clamp01(1f - v / 115f);
        D.stat[i] = Mathf.Min(100f, v + przyrost);
        float przyznano = D.stat[i] - v;
        SprawdzCiosy();
        Zapisz(); Zmiana?.Invoke();
        return przyznano;
    }

    public static void ZuzyjEnergie(float ile) { Odnow(); D.energia = Mathf.Max(0f, D.energia - ile); Zapisz(); Zmiana?.Invoke(); }

    public static void Sen()
    {
        D.energia = EnergiaMax; ostatniaOdnowa = Time.unscaledTime;
        Zapisz(); Zmiana?.Invoke();
    }

    /// <summary>
    /// Trafienie w worek obozu: ciosy dają siłę, kopnięcia technikę, każde trafienie trochę kondycji.
    /// Kosztuje 0,6 energii, bez energii worek już nie podnosi statystyk. Zapis co 10 trafień (nie przy każdym ciosie).
    /// </summary>
    public static bool Worek(bool kop)
    {
        if(!BraxObozPlan.MoznaZapisacProbe(BraxObozPlan.Liga.zawodnik,BraxLigaTabela.Proba.Worki))return false;
        const float koszt = .6f;
        Odnow();
        if (D.energia < koszt)
        {
            if (Time.unscaledTime > ostatniKomunikatWorka) { ostatniKomunikatWorka = Time.unscaledTime + 8f; BraxSport.Pokaz("WOREK · ZA MAŁO ENERGII · ŚPIJ W DOMKU", 2.5f); }
            return false;
        }
        D.energia -= koszt;
        int g = kop ? (int)Stat.Technika : (int)Stat.Sila;
        D.stat[g] = Mathf.Min(100f, D.stat[g] + .14f * Mathf.Clamp01(1f - D.stat[g] / 115f));
        int k = (int)Stat.Kondycja;
        D.stat[k] = Mathf.Min(100f, D.stat[k] + .05f * Mathf.Clamp01(1f - D.stat[k] / 115f));
        SprawdzCiosy();
        if (++trafieniaWorka % 10 == 0) Zapisz();
        Zmiana?.Invoke();
        return true;
    }
    static int trafieniaWorka; static float ostatniKomunikatWorka;

    /// <summary>Sparing: wygrana daje technikę i odporność, przegrana głównie odporność (uczy przyjmować ciosy).</summary>
    public static string Sparing(bool wygrana)
    {
        float t = Dodaj(Stat.Technika, wygrana ? 5f : 2f), o = Dodaj(Stat.Odpornosc, wygrana ? 3f : 4f);
        if (wygrana) { D.sparingiWygrane++; Zapisz(); }
        return "+" + t.ToString("0.0") + " TECHNIKA · +" + o.ToString("0.0") + " ODPORNOŚĆ";
    }

    static void SprawdzCiosy()
    {
        foreach (var c in Drzewko)
        {
            if (D.ciosy.Contains(c.id)) continue;
            bool ok;
            if (c.stat < 0) { ok = true; for (int i = 0; i < 4; i++) ok &= D.stat[i] >= c.prog; }
            else ok = D.stat[c.stat] >= c.prog;
            if (!ok) continue;
            D.ciosy.Add(c.id);
            BraxSport.Pokaz("NOWY CIOS: " + c.nazwa, 4f);
        }
    }

    public static string NastepnyCios()
    {
        foreach (var c in Drzewko)
            if (!D.ciosy.Contains(c.id))
                return c.nazwa + " — " + (c.stat < 0 ? "WSZYSTKO" : Nazwy[c.stat]) + " " + c.prog.ToString("0") + "%";
        return "WSZYSTKIE CIOSY OPANOWANE";
    }

    /// <summary>Zapis od razu (pauza/wyjście z gry), żeby trafienia w worek z ostatnich sekund nie przepadły.</summary>
    public static void ZapiszTeraz() { if (d != null) Zapisz(); }

    static void Zapisz()
    {
        D.zapisanoTicks = DateTime.UtcNow.Ticks;
        PlayerPrefs.SetString(Klucz, JsonUtility.ToJson(D)); PlayerPrefs.Save();
    }
}
