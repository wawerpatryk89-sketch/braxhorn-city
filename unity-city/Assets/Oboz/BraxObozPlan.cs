using System;
using UnityEngine;

using P = BraxLigaTabela.Proba;

// Five training days, followed by two match days. Save the day and all
// standings together, including the last completed camp for comparison.
public static class BraxObozPlan
{
    public enum Zadanie { Bieg, Worki, Technika, Sila, Sparing, Sen, Zajecia }
    public enum Posilek { Sniadanie, Obiad, Kolacja }
    public static readonly string[] Nazwy = { "OKRĄŻENIE TORU", "WORKI", "TECHNIKA W RINGU", "SIŁA · 2 STANOWISKA", "SPARINGI", "ODPOCZYNEK / SEN", "ZADANIA DNIA" };
    public static readonly Zadanie[] Kolejnosc={Zadanie.Bieg,Zadanie.Worki,Zadanie.Technika,Zadanie.Sila,Zadanie.Zajecia,Zadanie.Sparing,Zadanie.Sen};
    static readonly string[] Dni={"START · TECHNIKA I SPRAWNOŚĆ","TEMPO I SIŁA","WYTRZYMAŁOŚĆ","MOC I KOORDYNACJA","PRZYGOTOWANIE DO TURNIEJU","TURNIEJ · PIERWSZE RUNDY","TURNIEJ · ROZSTRZYGNIĘCIE"};
    public const int DniObozu = 7, DzienTurnieju = 6;
    public const string Klucz = "braxhorn_oboz_plan_v1";
    public const string KopiaPlanu = Klucz + "_poprzedni_punkt";
    internal const string KopiaPrzedZastepstwami = "braxhorn_oboz_plan_przed_zastepstwami_20261216";
    public const float MetryBiegu = 400f;
    public const int WorekTrafien = 30, WorekKopniec = 6, WorekCombo = 3, NyxaTrafien = 15, NyxaObron = 5, Stanowisk = 2;

    [Serializable] class Dane
    {
        public int wersja = 3, oboz = 1, dzien = 1;
        public bool poranekZakonczony, dzienPrzyjety, ogniskoZakonczone;
        public int[] posilki = new int[BraxLigaTabela.Limit];
        public float bieg;
        public int worek, worekKop, worekCombo, nyxaTraf, nyxaObr, stanowiska;
        public bool sparing;
        public BraxLigaTabela liga, poprzednia;
        public int stacje, braz;
        public int zrobione, mozliwe;       // zadania zrobione / możliwe w dniach 1–5 tego obozu (forma)
        public bool turniejRozegrany;
        public int wynikTurnieju;           // miejsce gracza po wszystkich rundach
        public int zlote, srebrne, punktyUmiejetnosci;
        public string ostatniWynik = "";
        public string zmianaSkladu = "";
        public bool werdyktyPrzyjete;
        public string[] werdyktyTreningu;
    }

    public static event Action Zmiana;
    static Dane d;
    static bool blokadaZapisu;
    static Dane D
    {
        get
        {
            if (d != null) return d;
            d = new Dane();
            string raw = PlayerPrefs.GetString(Klucz, "");
            // One previous checkpoint. Do not revive a deleted profile, or
            // replace a save from a newer game with data from this version.
            string poprzedniPunkt = PlayerPrefs.GetString(KopiaPlanu, "");
            blokadaZapisu=false;
            for (int odczyt=0; odczyt<2 && !string.IsNullOrEmpty(raw); odczyt++)
            {
                try
                {
                    var z = JsonUtility.FromJson<Dane>(raw);
                    if(z!=null&&z.wersja>3)
                    {
                        blokadaZapisu=true;
                        Debug.LogWarning("BRAXHORN_OBOZ_PLAN nowsza wersja zapisu, zapis wyłączony");
                        return d;
                    }
                    if(z!=null&&z.wersja>=1&&z.wersja<=3&&z.dzien>=1&&z.dzien<=DniObozu)
                    {
                        int wersja = z.wersja;
                        bool stary=z.wersja==1;
                        if (wersja < 3)
                        {
                            const string kopiaPlanu = "braxhorn_oboz_plan_przed_rytmem_0500_20261213";
                            if (string.IsNullOrEmpty(PlayerPrefs.GetString(kopiaPlanu, ""))) PlayerPrefs.SetString(kopiaPlanu, raw);
                            // A tournament already played under the earlier rules keeps
                            // its fixtures and standings. New camps use one league table.
                            if (z.liga != null) z.liga.formatTurnieju = z.liga.rozegrane > 0 || z.turniejRozegrany ? 1 : 2;
                            if (z.poprzednia != null) z.poprzednia.formatTurnieju = 1;
                        }
                        if(stary)
                        {
                            const string kopia="braxhorn_oboz_plan_przed_skladem_20261213";
                            if(string.IsNullOrEmpty(PlayerPrefs.GetString(kopia,"")))PlayerPrefs.SetString(kopia,raw);
                            z.poprzednia?.UaktualnijSklad(true,true);
                            if(z.turniejRozegrany)
                            {
                                z.liga?.UaktualnijSklad(true,true);
                                z=new Dane{oboz=z.oboz+1,poprzednia=z.liga,zlote=z.zlote,srebrne=z.srebrne,braz=z.braz,
                                    punktyUmiejetnosci=z.punktyUmiejetnosci,ostatniWynik=z.ostatniWynik,
                                    zmianaSkladu="NOWY SKŁAD LIGI · POPRZEDNI OBÓZ W HISTORII"};
                            }
                            else if(z.liga!=null)
                            {
                                bool bossGraczem=z.liga.zawodnik==7;
                                bool trwalTurniej=z.liga.rozegrane>0;
                                if(z.liga.UaktualnijSklad(true))
                                {
                                    z.zmianaSkladu="BOKSER ZASTĘPUJE BOSSA · WŁASNE WYNIKI OD ZERA";
                                    if(bossGraczem)
                                    {z.bieg=0;z.worek=z.worekKop=z.worekCombo=z.nyxaTraf=z.nyxaObr=z.stanowiska=z.stacje=0;z.sparing=false;}
                                    if(trwalTurniej){z.dzien=6;z.wynikTurnieju=0;z.zmianaSkladu+=" · NOWY TERMINARZ TURNIEJU";}
                                }
                            }
                        }
                        bool zastepstwa=z.liga!=null&&z.liga.SkladPrzedZastepstwami;
                        if(zastepstwa)
                        {
                            if(string.IsNullOrEmpty(PlayerPrefs.GetString(KopiaPrzedZastepstwami,"")))
                            {
                                PlayerPrefs.SetString(KopiaPrzedZastepstwami,raw);
                                PlayerPrefs.Save();
                            }
                            z.zmianaSkladu="BULDOG I GORYL PRZEJMUJĄ MIEJSCA W LIDZE · WYNIKI ZACHOWANE";
                            // The day-six verdict cache contains display names. Regenerate
                            // it from the unchanged scores on the next board read.
                            z.werdyktyTreningu=null;
                        }
                        z.liga?.UaktualnijSklad(false);z.poprzednia?.UaktualnijSklad(false,true);
                        if (z.posilki == null || z.posilki.Length != BraxLigaTabela.Limit)
                        {
                            var posilki = new int[BraxLigaTabela.Limit];
                            if (z.posilki != null) Array.Copy(z.posilki, posilki, Math.Min(z.posilki.Length, posilki.Length));
                            z.posilki = posilki;
                        }
                        if (wersja < 3 && z.liga != null && z.dzien <= 5 && z.liga.Poprawna)
                        {
                            // Earlier hit counters set the completion bit after the
                            // first hit. Preserve measurements, but never promote that
                            // partial attempt to a finished daily task during migration.
                            foreach (P proba in new[] { P.Worki, P.Technika })
                                for (int kto = 0; kto < z.liga.N; kto++)
                                {
                                    int osoba = kto;
                                    bool pelny = z.liga.historia.Exists(w => w.dzien == z.dzien && w.zawodnik == osoba && w.proba == proba && w.wartosc >= 100);
                                    if (kto == z.liga.zawodnik) pelny |= proba == P.Worki ? z.worek >= WorekTrafien && z.worekKop >= WorekKopniec && z.worekCombo >= WorekCombo : z.nyxaTraf >= NyxaTrafien && z.nyxaObr >= NyxaObron;
                                    int indeks = (int)proba * BraxLigaTabela.Limit + kto, maska = 1 << (z.dzien - 1);
                                    if (pelny) z.liga.dni[indeks] |= maska; else z.liga.dni[indeks] &= ~maska;
                                }
                        }
                        // Keep every started draw and the previous camp intact.
                        if(z.dzien<6 && z.liga!=null && z.liga.formatTurnieju==2 && z.liga.rozegrane==0 &&
                           !z.liga.historia.Exists(w=>w.proba==P.Walki) && z.liga.terminarzTurnieju?.Exists(m=>m.rozegrany)!=true)
                        {
                            z.liga.terminarzTurnieju?.Clear();
                            z.liga.formatTurnieju=BraxLigaTabela.LigaBezRewanzow;
                        }
                        if(z.liga!=null&&!z.liga.Poprawna)throw new FormatException("Niepełne dane ligi");
                        z.wersja=3;d=z;
                        if(wersja < 3||zastepstwa||odczyt>0){PlayerPrefs.SetString(Klucz,JsonUtility.ToJson(d));PlayerPrefs.Save();}
                        return d;
                    }
                }
                catch (Exception e) when (e is ArgumentException || e is FormatException)
                { Debug.LogWarning("BRAXHORN_OBOZ_PLAN błąd odczytu: " + e.Message); }
                if(odczyt==0&&!string.IsNullOrEmpty(poprzedniPunkt)&&poprzedniPunkt!=raw)
                {
                    Debug.LogWarning("BRAXHORN_OBOZ_PLAN próba odtworzenia poprzedniego punktu");
                    raw=poprzedniPunkt;continue;
                }
                blokadaZapisu=true;
                Debug.LogWarning("BRAXHORN_OBOZ_PLAN nie odczytano planu, ochrona przed nadpisaniem");
                break;
            }
            return d;
        }
    }

    public static BraxLigaTabela Liga
    {
        get
        {
            if(D.liga==null || !D.liga.Poprawna)D.liga=new BraxLigaTabela{formatTurnieju=BraxLigaTabela.LigaBezRewanzow,edycja=D.oboz,stacjeGraczaOdDnia=1};
            return D.liga;
        }
    }
    public static BraxLigaTabela Poprzednia=>D.poprzednia!=null && D.poprzednia.Poprawna?D.poprzednia:null;
    public static string ZmianaSkladu=>D.zmianaSkladu??"";
    public static bool MoznaWybrac=>Dzien==1&&D.worek==0&&D.nyxaTraf==0&&D.nyxaObr==0&&D.stanowiska==0&&D.bieg<MetryBiegu&&
        !Array.Exists(Liga.wyniki,x=>x!=0)&&Liga.sparingi[Liga.zawodnik]==0;
    public static string Gracz=>BraxLigaTabela.Imiona[Liga.zawodnik];
    public static string Rywal=>BraxLigaTabela.Imiona[Liga.partner];
    public static bool WerdyktyCzekaja => DzienTurniejowy && !D.werdyktyPrzyjete && Liga.rozegrane == 0;
    public static bool DzisWalki => DzienTurniejowy && !WerdyktyCzekaja && !TurniejRozegrany && !Liga.DzisKoniec(Dzien);
    public static string NastepnaWalka
    {
        get
        {
            if (WerdyktyCzekaja) return "WERDYKTY TRENINGU · KAMERA POKAŻE TABLICĘ WYNIKÓW";
            if (TurniejRozegrany) return OstatniWynik;
            if (!DzisWalki) return "KONIEC WALK DNIA · TABLICA WYNIKÓW";
            var m = Liga.NastepnyMeczGracza(Dzien);
            int rywal = m == null ? Liga.formatTurnieju == 1 ? Liga.Nastepny : -1 : m.zawodnikA == Liga.zawodnik ? m.zawodnikB : m.zawodnikA;
            return rywal < 0 ? "ARENA GŁÓWNA · WALKI POZOSTAŁYCH ZAWODNIKÓW" :
                (Liga.KazdyZKazdym ? "WALKA " + (Liga.rozegrane+1) + "/" + Liga.LiczbaWalk :
                 Dzien == 6 ? "GRUPA " + (Liga.Grupa(Liga.zawodnik) == 0 ? "A" : "B") : "FAZA FINAŁOWA") + " · " + BraxLigaTabela.Imiona[rywal];
        }
    }
    public static string Podpis(string t)=>t.Replace("BRAXHORN","{B}").Replace("NYXĄ","{R}").Replace("NYXA","{R}").Replace("BRAX",Gracz).Replace("{R}",Rywal).Replace("{B}","BRAXHORN");
    public static int Oboz => D.oboz;
    public static int Dzien => D.dzien;
    public static bool DzienTurniejowy => D.dzien >= DzienTurnieju;
    public static bool DzienSparingu => !DzienTurniejowy;
    public static string NazwaDnia => Dni[Dzien-1];
    public static int WymaganeSparingi => BraxLigaTabela.CelSparingow(Dzien);
    public static int SparingiDzis => Liga.SparingiDzis(Liga.zawodnik,Dzien);
    public static int NastepnySparing => BraxObozHarmonogram.PartnerSparingu(Liga.zawodnik, Dzien, SparingiDzis);
    public static bool PoranekZakonczony => D.poranekZakonczony;
    public static bool TablicaPrzyjeta => D.dzienPrzyjety;
    public static bool OgniskoZakonczone => D.ogniskoZakonczone;
    public static bool OgniskoCzeka => TablicaPrzyjeta && WszyscyPoPosilku(Posilek.Kolacja) && !OgniskoZakonczone;
    public static bool TablicaCzeka => DzienUkonczony && !TablicaPrzyjeta;
    public static P[] Zadania(int kto) => Liga.ZadaniaDnia(kto, Dzien);
    public static BraxObozHarmonogram.StartBiegu[] SeriaBiegu(int dzien, int seria) => BraxObozHarmonogram.SeriaBiegu(dzien, seria);
    public static BraxObozHarmonogram.StartBiegu[] SeriaBiegu(int seria) => SeriaBiegu(Dzien, seria);
    public static int ZadaniaWykonane(int kto) => Liga.ZadaniaWykonane(kto, Dzien);
    public static bool ZadaniaDniaWykonane => ZadaniaWykonane(Liga.zawodnik) == BraxObozHarmonogram.LiczbaZadan(Dzien);
    public static bool WszyscyZadaniaWykonane => Liga.WszyscyZadaniaWykonane(Dzien);
    public static bool WszyscyPoSparingach => Liga.WszyscyPoSparingach(Dzien);
    public static int PierwszaNiepelnaSeria()
    {
        for(int s=0;s<BraxObozHarmonogram.SerieBiegu;s++)
            foreach(var b in SeriaBiegu(s))
                if(!Liga.UkonczylProbe(b.uczestnik,P.Petla,Dzien))return s;
        return -1;
    }
    public static bool WszyscyPoBiegu
    {
        get { for (int i = 0; i < Liga.N; i++) if (!Liga.UkonczylProbe(i, P.Petla, Dzien)) return false; return true; }
    }
    public static bool WszyscyPoPierwszychZadaniach
    {
        get
        {
            if (DzienTurniejowy) return Liga.BlokTurniejuZakonczony(Dzien, 0);
            for (int i = 0; i < Liga.N; i++) for (int j = 0; j < 3; j++)
                if (!Liga.UkonczylProbe(i, Liga.ZadanieDnia(i, Dzien, j), Dzien)) return false;
            return true;
        }
    }
    public static bool MoznaSparowac => DzienSparingu && PoranekZakonczony && WszyscyPoPosilku(Posilek.Obiad) && WszyscyZadaniaWykonane;
    public static bool DzienUkonczony => PoranekZakonczony && WszyscyPoPosilku(Posilek.Obiad) &&
        (DzienTurniejowy ? !WerdyktyCzekaja && Liga.DzisKoniec(Dzien) : WszyscyZadaniaWykonane && Liga.WszyscyPoSparingach(Dzien));
    public static bool ProbaDnia(P p) => ProbaDnia(Liga.zawodnik, p);
    public static bool ProbaDnia(int kto, P p) => Liga.IndeksZadania(kto, Dzien, p) >= 0;
    public static bool MoznaWykonacProbe(int kto, P p)
    {
        if (!PoranekZakonczony || kto < 0 || kto >= Liga.N || TablicaPrzyjeta) return false;
        int indeks = Liga.IndeksZadania(kto, Dzien, p);
        if(indeks<0)return false;
        if(indeks==0)return true;
        if(!WszyscyPoPosilku(indeks<3?Posilek.Sniadanie:Posilek.Obiad))return false;
        for(int j=0;j<indeks;j++)
            if(!Liga.UkonczylProbe(kto,Liga.ZadanieDnia(kto,Dzien,j),Dzien))return false;
        return true;
    }
    // Optional measured player practice remains available after breakfast. It
    // cannot satisfy a different assigned task or bypass its lunch checkpoint.
    public static bool MoznaZapisacProbe(int kto, P proba) => MoznaWykonacProbe(kto, proba) ||
        kto == Liga.zawodnik && !DzienTurniejowy && PoranekZakonczony && !TablicaPrzyjeta &&
        proba >= P.Sprint && proba < P.Sparing && !ProbaDnia(kto, proba) && WszyscyPoPosilku(Posilek.Sniadanie);

    // Uprawnienie sprawdzamy przy wejściu i wyjściu. Próba rozpoczęta
    // poza planem nie stanie się punktowana, gdy w międzyczasie minie posiłek.
    public struct ProbaTreningowa
    {
        readonly int oboz,dzien,zawodnik;
        readonly P konkurencja;
        public ProbaTreningowa(P proba)
        {
            konkurencja=proba;
            zawodnik=Liga.zawodnik;
            oboz=Oboz;
            dzien=MoznaZapisacProbe(zawodnik,proba)?Dzien:0;
        }
        public bool Punktowana=>dzien>0 && oboz==Oboz && dzien==Dzien && zawodnik==Liga.zawodnik &&
            MoznaZapisacProbe(zawodnik,konkurencja);
    }
    public static int ZajeciaWymagane => BraxObozHarmonogram.LiczbaZadan(Dzien);
    // Pierwsza brakująca stacja, o ile nie czekamy na posiłek ani na resztę grupy.
    public static int ZadanieDoPrzypomnienia(int kto)
    {
        if (DzienTurniejowy || kto < 0 || kto >= Liga.N || !WszyscyPoBiegu) return -1;
        for (int j = 1; j < ZajeciaWymagane; j++)
        {
            var p = Liga.ZadanieDnia(kto, Dzien, j);
            if (!Liga.UkonczylProbe(kto, p, Dzien)) return MoznaWykonacProbe(kto, p) ? j : -1;
        }
        return -1;
    }
    public static int ZajeciaWykonane => ZadaniaWykonane(Liga.zawodnik);
    public static string OpisZajec
    {
        get
        {
            string s = "";
            for (int j = 0; j < ZajeciaWymagane; j++)
            {
                var p = Liga.ZadanieDnia(Liga.zawodnik, Dzien, j);
                if (s.Length > 0) s += " · ";
                s += (Liga.UkonczylProbe(Liga.zawodnik, p, Dzien) ? "✓ " : "") + BraxLigaTabela.Nazwy[(int)p].Split('·')[0].Trim();
            }
            return s;
        }
    }
    public static bool PosilekZjedzony(int kto, Posilek typ) => kto >= 0 && kto < Liga.N && typ >= Posilek.Sniadanie && typ <= Posilek.Kolacja && (D.posilki[kto] & (1 << (int)typ)) != 0;
    public static bool WszyscyPoPosilku(Posilek typ)
    {
        for (int i = 0; i < Liga.N; i++) if (!PosilekZjedzony(i, typ)) return false;
        return true;
    }
    public static bool MoznaJesc(Posilek typ) => PoranekZakonczony && (typ == Posilek.Sniadanie ? WszyscyPoBiegu :
        typ == Posilek.Obiad ? WszyscyPoPosilku(Posilek.Sniadanie) && WszyscyPoPierwszychZadaniach :
        typ == Posilek.Kolacja && TablicaPrzyjeta);
    public static bool ZjedzPosilek(int kto, Posilek typ)
    {
        if (kto < 0 || kto >= Liga.N || !MoznaJesc(typ) || PosilekZjedzony(kto, typ)) return false;
        D.posilki[kto] |= 1 << (int)typ; Zapisz(true); return true;
    }
    public static bool ZakonczPoranek()
    {
        if (PoranekZakonczony) return false;
        D.poranekZakonczony = true; Zapisz(true); return true;
    }
    // Właściciel 18.12: obóz zaczyna się od przyjazdu autokaru. Zapis dnia 1 z wcześniejszej wersji
    // (odprawa za nami, dzień nieprzyjęty) raz wraca przed odprawę; wyniki zadań zostają, stan sprzed
    // zmiany zostaje w osobnej kopii.
    public const string KopiaPrzedPrzyjazdem = "braxhorn_oboz_plan_przed_przyjazdem_20261219";
    public static bool CofnijPoranekDoPrzyjazdu()
    {
        if (blokadaZapisu || Dzien != 1 || !PoranekZakonczony || TablicaPrzyjeta) return false;
        string raw = PlayerPrefs.GetString(Klucz, "");
        if (!string.IsNullOrEmpty(raw) && string.IsNullOrEmpty(PlayerPrefs.GetString(KopiaPrzedPrzyjazdem, "")))
            PlayerPrefs.SetString(KopiaPrzedPrzyjazdem, raw);
        D.poranekZakonczony = false; Zapisz(true); return true;
    }
    public static bool ZatwierdzDzien()
    {
        if (!TablicaCzeka) return false;
        Liga.KoniecDnia(Dzien, DzisZrobione, DzisMozliwe);
        D.dzienPrzyjety = true; Zapisz(true); return true;
    }
    public static bool ZakonczOgnisko()
    {
        if (!OgniskoCzeka) return false;
        D.ogniskoZakonczone = true; Zapisz(true); return true;
    }
    public static bool MoznaWalke(BraxLigaTabela.MeczTurnieju mecz) => mecz != null && DzisWalki && mecz.dzien == Dzien &&
        PoranekZakonczony && WszyscyPoPosilku(mecz.etap == 1 || mecz.etap == 3 ? Posilek.Sniadanie : Posilek.Obiad) && !mecz.rozegrany;
    public static string EtapDnia => !PoranekZakonczony ? Dzien == 1 ? "08:30 · ZBIÓRKA U TRENERA" : "05:00 · POBUDKA I ZBIÓRKA" : !WszyscyPoBiegu ? "PORANNY BIEG · SERIE 4 + 4 + 2" :
        !WszyscyPoPosilku(Posilek.Sniadanie) ? "ŚNIADANIE" : WerdyktyCzekaja ? "WERDYKTY TRENINGU · KAMERA POKAŻE TABLICĘ WYNIKÓW" :
        !WszyscyPoPierwszychZadaniach ? DzienTurniejowy ? "TURNIEJ · PIERWSZY BLOK" : "PIERWSZE DWA ZADANIA" :
        !WszyscyPoPosilku(Posilek.Obiad) ? "OBIAD" : !DzienUkonczony ? DzienTurniejowy ? "TURNIEJ · DRUGI BLOK" : !WszyscyZadaniaWykonane ? "DWA ZADANIA PO OBIADZIE" : "DWA SPARINGI KAŻDEGO ZAWODNIKA" :
        !TablicaPrzyjeta ? "WYNIKI DNIA · POKAZ NA TABLICY" : !WszyscyPoPosilku(Posilek.Kolacja) ? "KOLACJA" : !OgniskoZakonczone ? "NOCNE OGNISKO · PRZEMOWA TRENERA" : "DOMKI · SEN DO 05:00";
    public static int Zlote => D.zlote;
    public static int Brazowe=>D.braz;
    public static int Srebrne => D.srebrne;
    public static int PunktyUmiejetnosci => D.punktyUmiejetnosci;
    public static string OstatniWynik => D.ostatniWynik ?? "";
    public static bool TurniejRozegrany => D.turniejRozegrany;
    public static int WynikTurnieju => !D.turniejRozegrany ? 0 : D.wynikTurnieju != 0 ? D.wynikTurnieju
        : (D.ostatniWynik ?? "").Contains("1. MIEJSCE") ? 1 : 2;      // zapis sprzed 1.12 bez pola wyniku

    public static bool Zrobione(Zadanie z)
    {
        switch (z)
        {
            case Zadanie.Bieg: return Liga.UkonczylProbe(Liga.zawodnik, P.Petla, Dzien);
            case Zadanie.Worki: return Liga.UkonczylProbe(Liga.zawodnik, P.Worki, Dzien);
            case Zadanie.Technika: return Liga.UkonczylProbe(Liga.zawodnik, P.Technika, Dzien);
            case Zadanie.Sila: return D.stanowiska >= Stanowisk;
            case Zadanie.Sparing: return DzienSparingu && SparingiDzis >= WymaganeSparingi;
            case Zadanie.Zajecia: return ZadaniaDniaWykonane;
            default: return false;
        }
    }
    public static bool Dzisiaj(Zadanie z) => z == Zadanie.Bieg || !DzienTurniejowy &&
        (z == Zadanie.Worki && ProbaDnia(P.Worki) || z == Zadanie.Technika && ProbaDnia(P.Technika) || z == Zadanie.Sparing || z == Zadanie.Zajecia);
    public static string Postep(Zadanie z)
    {
        switch (z)
        {
            case Zadanie.Bieg: return Zrobione(z) ? "UKOŃCZONE OKRĄŻENIE" : "PEŁNE OKRĄŻENIE · WŁASNY PAS";
            case Zadanie.Worki: return Mathf.Min(D.worek, WorekTrafien) + "/" + WorekTrafien + " · kopnięcia " + Mathf.Min(D.worekKop, WorekKopniec) + "/" + WorekKopniec + " · combo " + Mathf.Min(D.worekCombo, WorekCombo) + "/" + WorekCombo;
            case Zadanie.Technika: return "trafienia " + Mathf.Min(D.nyxaTraf, NyxaTrafien) + "/" + NyxaTrafien + " · obrony " + Mathf.Min(D.nyxaObr, NyxaObron) + "/" + NyxaObron;
            case Zadanie.Sparing: return SparingiDzis + " / " + WymaganeSparingi + (MoznaSparowac ? " · ring / arena" : " · po zadaniach całej dziesiątki");
            case Zadanie.Zajecia: return ZajeciaWykonane + " / " + ZajeciaWymagane;
            default: return EtapDnia;
        }
    }
    public static string PostepProby(int kto, P proba)
    {
        if (Liga.WynikDnia(kto, proba, Dzien, out int wynik, out int czas, true)) return Liga.Formatuj(proba, wynik, czas);
        if (kto == Liga.zawodnik && ProbaDnia(kto, proba))
        {
            if (proba == P.Bieznia) return "10 S W TEMPIE";
            if (proba == P.Skakanka) return "SERIA 12";
            if (proba == P.Drazek) return "PEŁNA SERIA";
            if (proba == P.Tarcze) return "12 POLECEŃ";
            if (proba == P.Uniki) return "12 UNIKÓW";
            if (proba == P.Lina) return "3 WEJŚCIA";
        }
        if (kto == Liga.zawodnik && proba == P.Worki) return Postep(Zadanie.Worki);
        if (kto == Liga.zawodnik && proba == P.Technika) return Postep(Zadanie.Technika);
        return Liga.UkonczylProbe(kto, proba, Dzien) ? "UKOŃCZONE" : "DO WYKONANIA";
    }
    public static int DzisZrobione => ZajeciaWykonane + (DzienTurniejowy ? 0 : SparingiDzis);
    public static int DzisMozliwe => ZajeciaWymagane + WymaganeSparingi;

    /// <summary>Forma 0–1: zadania zrobione w dniach 1–5 (do dziś) + średnia statystyk.</summary>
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
        // Free walking/running cannot stand in for a measured lap on the track.
        if (!MoznaWykonacProbe(Liga.zawodnik, P.Petla) || metry <= 0f) return;
        D.bieg += metry;
    }
    public static void Worek(bool kop, bool combo)
    {
        if (!MoznaZapisacProbe(Liga.zawodnik, P.Worki)) return;
        bool przed = Zrobione(Zadanie.Worki);
        D.worek++; if (kop) D.worekKop++; if (combo) D.worekCombo++;
        PostepLigi(P.Worki, Mathf.Min(1f, D.worek/(float)WorekTrafien) + Mathf.Min(1f, D.worekKop/(float)WorekKopniec) + Mathf.Min(1f, D.worekCombo/(float)WorekCombo), 3);
        if (!przed && Zrobione(Zadanie.Worki)) Zaliczone(Zadanie.Worki); else Zapisz();
    }
    public static void Nyxa(bool trafienie, bool obrona)
    {
        if (!MoznaZapisacProbe(Liga.zawodnik, P.Technika)) return;
        bool przed = Zrobione(Zadanie.Technika);
        if (trafienie) D.nyxaTraf++; if (obrona) D.nyxaObr++;
        PostepLigi(P.Technika, Mathf.Min(1f, D.nyxaTraf/(float)NyxaTrafien) + Mathf.Min(1f, D.nyxaObr/(float)NyxaObron), 2);
        if (!przed && Zrobione(Zadanie.Technika)) { BraxStatystyki.Dodaj(BraxStatystyki.Stat.Technika, 4f); Zaliczone(Zadanie.Technika); } else Zapisz();
    }
    static void PostepLigi(P p, float suma, int n) => Liga.Wynik(Liga.zawodnik, p, Mathf.RoundToInt(100*suma/n), Dzien);
    public static bool ZapiszProbe(int kto, P proba, int wartosc, int czas = 0, bool symulacja = false)
    {
        if (!MoznaZapisacProbe(kto, proba) || wartosc < 0 || wartosc == 0 && proba != P.LinaPara ||
            proba == P.Drazek && czas <= 0 || symulacja && kto == Liga.zawodnik) return false;
        // Short practice remains in the journal, but cannot unlock the next
        // station. Treadmill values count hundredths in the target zone.
        bool pelna = kto != Liga.zawodnik ||
            ((proba != P.Bieznia || wartosc >= 1000) && (proba != P.Skakanka || wartosc >= 12));
        Liga.Wynik(kto, proba, wartosc, Dzien, czas, symulacja, pelna);
        Zapisz(true); return true;
    }
    public static bool ZapiszProbeCzesciowa(P proba, int wartosc, int czas = 0)
    {
        int kto = Liga.zawodnik;
        if (wartosc <= 0 || !MoznaZapisacProbe(kto, proba) ||
            (proba != P.Wyciskanie && proba != P.Hantle && proba != P.Kettle &&
             proba != P.Sanie && proba != P.Rower && !(proba == P.Drazek && czas > 0))) return false;
        // The score counts only complete cycles. It can improve the record
        // without opening the next block or undoing an earlier complete set.
        Liga.Wynik(kto, proba, wartosc, Dzien, czas, ukonczono: false);
        Zapisz(true); return true;
    }
    public static void Zmierz(P p, int wartosc, int czas = 0) => ZapiszProbe(Liga.zawodnik, p, wartosc, czas);
    static BraxObozTorBiegu sprint,petla;
    public static void ZarejestrujTor(BraxObozTorBiegu tor)
    {
        if(tor.Sprint)sprint=tor;else petla=tor;
    }
    public static void Wyscig(BraxObozProbaBiegowa bieg)
    {
        if (bieg == null) return;
        var p = bieg.Tor.Sprint ? P.Sprint : P.Petla;
        // Sprints are optional player practice. Only the assigned opponent
        // physically running in lane two can also post a measured time.
        if (bieg.Tor.Sprint && (!bieg.MaGracza || bieg.IndeksGracza != 0 || bieg.Starterzy.Length != 2 ||
            bieg.Gracz.Uczestnik != Liga.zawodnik || bieg.Rywal.Uczestnik != Liga.partner ||
            !MoznaZapisacProbe(Liga.zawodnik, P.Sprint))) return;
        foreach (var starter in bieg.Starterzy)
        {
            if (starter.WynikZapisany || !(starter.Meta > 0)) continue;
            int czas = (int)Math.Round(starter.Meta * 100);
            if (czas <= 0) continue;
            if (bieg.Tor.Sprint && starter == bieg.Rywal)
            {
                Liga.Wynik(Liga.partner, P.Sprint, czas, Dzien);
                Zapisz(true);
                starter.WynikZapisany = true;
            }
            else if (ZapiszProbe(starter.Uczestnik, p, czas)) starter.WynikZapisany = true;
        }
    }
    public static void Stanowisko(float wynik, P proba)
    {
        if (!MoznaWykonacProbe(Liga.zawodnik, proba) || wynik < .5f || (D.stacje & (1 << (int)proba)) != 0) return;
        D.stacje |= 1 << (int)proba; D.stanowiska++; Zapisz();
    }
    public static bool Sparing(int wynik, int dzien, int numer, int rundyA = -1, int rundyB = -1) =>
        ZapiszSparing(Liga.zawodnik, Liga.partner, dzien, numer, wynik, rundyA, rundyB);
    public static bool ZapiszSparing(int a, int b, int dzien, int numer, int wynik, int rundyA, int rundyB, bool symulacja = false)
    {
        if (dzien != Dzien || !MoznaSparowac || !Liga.ZapiszSparing(a, b, dzien, numer, wynik, rundyA, rundyB, symulacja)) return false;
        D.sparing = Zrobione(Zadanie.Sparing); Zapisz(true); return true;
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
        if (!DzienUkonczony) return "ODPOCZYNEK · " + EtapDnia;
        if (!TablicaPrzyjeta) return "NAJPIERW POKAZ WYNIKÓW DNIA NA TABLICY";
        if (!WszyscyPoPosilku(Posilek.Kolacja)) return "NAJPIERW KOLACJA CAŁEJ DZIESIĄTKI";
        if (!OgniskoZakonczone) return "NAJPIERW NOCNE OGNISKO I PRZEMOWA TRENERA";
        string wynik;
        if (Dzien == DniObozu && D.turniejRozegrany)
        {
            var archiwum = Liga;
            d = new Dane { liga = new BraxLigaTabela { formatTurnieju = BraxLigaTabela.LigaBezRewanzow, edycja = D.oboz + 1, stacjeGraczaOdDnia = 1, zawodnik = archiwum.zawodnik, partner = (archiwum.zawodnik + 1) % BraxLigaTabela.Limit },
                poprzednia = archiwum, oboz = D.oboz + 1, braz = D.braz, zlote = D.zlote, srebrne = D.srebrne,
                punktyUmiejetnosci = D.punktyUmiejetnosci, ostatniWynik = D.ostatniWynik };
            wynik = "NOWY OBÓZ NR " + D.oboz + " · DZIEŃ 1 · 05:00";
        }
        else
        {
            if (!DzienTurniejowy) { D.zrobione += DzisZrobione; D.mozliwe += DzisMozliwe; }
            D.dzien++;
            if (Liga.stacjeGraczaOdDnia == 0) Liga.stacjeGraczaOdDnia = D.dzien;
            D.stacje = 0; D.bieg = 0; D.worek = D.worekKop = D.worekCombo = D.nyxaTraf = D.nyxaObr = D.stanowiska = 0;
            D.sparing = D.poranekZakonczony = D.dzienPrzyjety = D.ogniskoZakonczone = false;
            D.posilki = new int[BraxLigaTabela.Limit];
            if (Dzien == DzienTurnieju) { PrzygotujWerdykty(); D.werdyktyPrzyjete = true; }
            if (DzienTurniejowy && Liga.Nastepny >= 0) Liga.partner = Liga.Nastepny;
            wynik = "DZIEŃ " + Dzien + "/" + DniObozu + " · 05:00 · POBUDKA";
        }
        Zapisz(true); return wynik;
    }

    static void PrzygotujWerdykty()
    {
        if(D.werdyktyTreningu!=null&&D.werdyktyTreningu.Length==(int)P.Walki)return;
        D.werdyktyTreningu=new string[(int)P.Walki];
        for(int p=0;p<D.werdyktyTreningu.Length;p++)D.werdyktyTreningu[p]=Liga.Lider((P)p);
    }
    public static string Werdykt(P p)
    {
        if(p<0||p>=P.Walki)return "";
        if(!DzienTurniejowy)return Liga.Lider(p);
        PrzygotujWerdykty();return D.werdyktyTreningu[(int)p];
    }
    public static bool ZatwierdzWerdykty()
    {
        if(!WerdyktyCzekaja)return false;
        PrzygotujWerdykty();D.werdyktyPrzyjete=true;Zapisz(true);
        BraxSport.Pokaz("WERDYKTY ZAPISANE · ROZPOCZYNAMY TURNIEJ",4f);
        return true;
    }

    /// <summary>Wynik meczu w turnieju ligowym. Zwraca komunikat.</summary>
    public static string Turniej(int przeciwnik, int gracz, int rywal)
    {
        var t = Liga;
        var m = t.NastepnyMeczGracza(Dzien);
        if (m == null || (m.zawodnikA == t.zawodnik ? m.zawodnikB : m.zawodnikA) != przeciwnik) return "WYNIK NIEPRZYJĘTY";
        bool zapisano = m.zawodnikA == t.zawodnik ? ZapiszWalke(m.id, gracz, rywal) : ZapiszWalke(m.id, rywal, gracz);
        return zapisano ? TurniejRozegrany ? OstatniWynik : NastepnaWalka :
            t.formatTurnieju==2 && Dzien==7 && gracz==rywal ? "WYNIK NIEPRZYJĘTY · FAZA FINAŁOWA WYMAGA ROZSTRZYGNIĘCIA" : "WYNIK NIEPRZYJĘTY";
    }
    public static bool ZapiszWalke(int id, int rundyA, int rundyB, bool symulacja = false)
    {
        var t = Liga; t.PrzygotujTurniej();
        if (id < 0 || id >= t.terminarzTurnieju.Count || !MoznaWalke(t.terminarzTurnieju[id]) || !t.ZapiszWalke(id, rundyA, rundyB, symulacja)) return false;
        RozliczTurniej(); Zapisz(true); return true;
    }
    static void RozliczTurniej()
    {
        var t = Liga;
        if (D.turniejRozegrany || !t.TurniejZakonczony) return;
        int r = t.Miejsce(t.zawodnik, P.Walki);
        D.turniejRozegrany = true; D.wynikTurnieju = r;
        int punkty = r == 1 ? 3 : r == 2 ? 2 : r == 3 ? 1 : 0;
        if (r == 1) D.zlote++; else if (r == 2) D.srebrne++; else if (r == 3) D.braz++;
        D.punktyUmiejetnosci += punkty;
        D.ostatniWynik = "TURNIEJ · " + r + ". " + (r == 1 ? "ZŁOTO" : r == 2 ? "SREBRO" : r == 3 ? "BRĄZ" : "MIEJSCE") +
            " · OBÓZ · " + t.Generalna(t.zawodnik) + ". (" + t.Suma(t.zawodnik) + " pkt)";
        BraxStatystyki.Dodaj(BraxStatystyki.Stat.Odpornosc, r == 1 ? 4f : 3f);
    }

    public static void ZapiszTeraz() { if (d != null) Zapisz(true); }
    // Na dysk tylko przy zaliczeniu, śnie, turnieju i pauzie aplikacji — nie przy każdym ciosie w worek.
    static void Zapisz(bool dysk = false)
    {
        var plan=D;
        if(!blokadaZapisu)
        {
            string nowy=JsonUtility.ToJson(plan);
            if(dysk)
            {
                string stary=PlayerPrefs.GetString(Klucz,"");
                if(!string.IsNullOrEmpty(stary)&&stary!=nowy)PlayerPrefs.SetString(KopiaPlanu,stary);
            }
            PlayerPrefs.SetString(Klucz,nowy);
            if(dysk)PlayerPrefs.Save();
        }
        Zmiana?.Invoke();
    }
}
