using System;
using UnityEngine;

using P = BraxLigaTabela.Proba;

// Five training days, followed by two match days. Save the day and all
// standings together, including the last completed camp for comparison.
public static class BraxObozPlan
{
    public enum Zadanie { Bieg, Worki, Technika, Sila, Sparing, Sen, Zajecia }
    public static readonly string[] Nazwy = { "BIEG 400 M", "WORKI", "TECHNIKA W RINGU", "SIŁA · 2 STANOWISKA", "SPARINGI", "ODPOCZYNEK / SEN", "ZADANIA DNIA" };
    public static readonly Zadanie[] Kolejnosc={Zadanie.Bieg,Zadanie.Worki,Zadanie.Technika,Zadanie.Sila,Zadanie.Zajecia,Zadanie.Sparing,Zadanie.Sen};
    static readonly string[] Dni={"START · TECHNIKA I SPRAWNOŚĆ","TEMPO I SIŁA","WYTRZYMAŁOŚĆ","MOC I KOORDYNACJA","PRZYGOTOWANIE DO TURNIEJU","TURNIEJ · PIERWSZE RUNDY","TURNIEJ · ROZSTRZYGNIĘCIE"};
    public const int DniObozu = 7, DzienTurnieju = 6;
    public const string Klucz = "braxhorn_oboz_plan_v1";
    public const float MetryBiegu = 400f;
    public const int WorekTrafien = 30, WorekKopniec = 6, WorekCombo = 3, NyxaTrafien = 15, NyxaObron = 5, Stanowisk = 2;

    [Serializable] class Dane
    {
        public int wersja = 2, oboz = 1, dzien = 1;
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
                    if(z!=null&&(z.wersja==1||z.wersja==2)&&z.dzien>=1&&z.dzien<=DniObozu)
                    {
                        bool stary=z.wersja==1;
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
                        z.liga?.UaktualnijSklad(false);z.poprzednia?.UaktualnijSklad(false,true);
                        z.wersja=2;d=z;
                        if(stary){PlayerPrefs.SetString(Klucz,JsonUtility.ToJson(d));PlayerPrefs.Save();}
                    }
                }
                catch (Exception e) { Debug.LogWarning("BRAXHORN_OBOZ_PLAN zapis nieczytelny, nowy obóz: " + e.Message); }
            }
            return d;
        }
    }

    public static BraxLigaTabela Liga
    {
        get
        {
            if(D.liga==null || !D.liga.Poprawna)D.liga=new BraxLigaTabela{edycja=D.oboz};
            return D.liga;
        }
    }
    public static BraxLigaTabela Poprzednia=>D.poprzednia!=null && D.poprzednia.Poprawna?D.poprzednia:null;
    public static string ZmianaSkladu=>D.zmianaSkladu??"";
    public static bool MoznaWybrac=>Dzien==1&&D.worek==0&&D.nyxaTraf==0&&D.nyxaObr==0&&D.stanowiska==0&&D.bieg<MetryBiegu&&
        !Array.Exists(Liga.wyniki,x=>x!=0)&&Liga.sparingi[Liga.zawodnik]==0;
    public static string Gracz=>BraxLigaTabela.Imiona[Liga.zawodnik];
    public static string Rywal=>BraxLigaTabela.Imiona[Liga.partner];
    public static bool WerdyktyCzekaja=>DzienTurniejowy&&!D.turniejRozegrany&&!D.werdyktyPrzyjete&&Liga.rozegrane==0;
    public static bool DzisWalki=>DzienTurniejowy&&!WerdyktyCzekaja&&!TurniejRozegrany&&!Liga.DzisKoniec(Dzien);
    public static string NastepnaWalka=>DzisWalki?"WALKA "+(Liga.rozegrane+1)+"/"+Liga.LiczbaWalk+" · "+BraxLigaTabela.Imiona[Liga.Nastepny]:
        WerdyktyCzekaja?"WERDYKTY TRENINGU · PODEJDŹ DO TABLICY":TurniejRozegrany?OstatniWynik:"KONIEC WALK DNIA · ŚPIJ W DOMKU";
    public static string Podpis(string t)=>t.Replace("BRAXHORN","{B}").Replace("NYXĄ","{R}").Replace("NYXA","{R}").Replace("BRAX",Gracz).Replace("{R}",Rywal).Replace("{B}","BRAXHORN");
    public static int Oboz => D.oboz;
    public static int Dzien => D.dzien;
    public static bool DzienTurniejowy => D.dzien >= DzienTurnieju;
    public static bool DzienSparingu => !DzienTurniejowy;
    public static string NazwaDnia=>Dni[Dzien-1];
    public static int WymaganeSparingi=>BraxLigaTabela.CelSparingow(Dzien);
    public static int SparingiDzis=>Liga.SparingiDzis(Liga.zawodnik,Dzien);
    public static bool ZadaniaDniaWykonane=>!DzienTurniejowy&&Zrobione(Zadanie.Bieg)&&Zrobione(Zadanie.Worki)&&
        Zrobione(Zadanie.Technika)&&Zrobione(Zadanie.Sila)&&Zrobione(Zadanie.Zajecia);
    public static bool MoznaSparowac=>DzienSparingu&&ZadaniaDniaWykonane;
    public static bool DzienUkonczony=>DzienTurniejowy?!WerdyktyCzekaja&&!DzisWalki:ZadaniaDniaWykonane&&SparingiDzis>=WymaganeSparingi;
    public static bool ProbaDnia(P p)=>p>=0&&p<P.Sparing&&p!=P.Worki&&p!=P.Technika&&BraxLigaTabela.Termin[(int)p]==Dzien;
    public static int ZajeciaWymagane {get{int n=0;for(int p=0;p<(int)P.Sparing;p++)if(ProbaDnia((P)p))n++;return n;}}
    public static int ZajeciaWykonane {get{int n=0;var t=Liga;for(int p=0;p<(int)P.Sparing;p++)if(ProbaDnia((P)p)&&t.UkonczylProbe(t.zawodnik,(P)p,Dzien))n++;return n;}}
    public static string OpisZajec
    {
        get
        {
            string s="";var t=Liga;
            for(int p=0;p<(int)P.Sparing;p++)if(ProbaDnia((P)p))
            {if(s.Length>0)s+=" · ";s+=(t.UkonczylProbe(t.zawodnik,(P)p,Dzien)?"✓ ":"")+BraxLigaTabela.Nazwy[p].Split('·')[0].Trim();}
            return s;
        }
    }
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
        var x = D;
        switch (z)
        {
            case Zadanie.Bieg: return x.bieg >= MetryBiegu;
            case Zadanie.Worki: return x.worek >= WorekTrafien && x.worekKop >= WorekKopniec && x.worekCombo >= WorekCombo;
            case Zadanie.Technika: return x.nyxaTraf >= NyxaTrafien && x.nyxaObr >= NyxaObron;
            case Zadanie.Sila: return x.stanowiska >= Stanowisk;
            case Zadanie.Sparing: return DzienSparingu&&SparingiDzis>=WymaganeSparingi;
            case Zadanie.Zajecia: return !DzienTurniejowy&&ZajeciaWykonane>=ZajeciaWymagane;
            default: return false;
        }
    }

    /// <summary>Zadania dzisiejszego dnia (bez snu); w dniu turnieju — żadnych, tylko turniej.</summary>
    public static bool Dzisiaj(Zadanie z) => !DzienTurniejowy && (z != Zadanie.Sparing || DzienSparingu) && z != Zadanie.Sen;

    public static string Postep(Zadanie z)
    {
        var x = D;
        switch (z)
        {
            case Zadanie.Bieg: return Mathf.FloorToInt(Mathf.Min(x.bieg, MetryBiegu)) + " / " + MetryBiegu.ToString("0") + " m";
            case Zadanie.Worki: return Mathf.Min(x.worek, WorekTrafien) + "/" + WorekTrafien + " · kopnięcia " + Mathf.Min(x.worekKop, WorekKopniec) + "/" + WorekKopniec + " · combo " + Mathf.Min(x.worekCombo, WorekCombo) + "/" + WorekCombo;
            case Zadanie.Technika: return "trafienia " + Mathf.Min(x.nyxaTraf, NyxaTrafien) + "/" + NyxaTrafien + " · obrony " + Mathf.Min(x.nyxaObr, NyxaObron) + "/" + NyxaObron;
            case Zadanie.Sila: return Mathf.Min(x.stanowiska, Stanowisk) + " / " + Stanowisk;
            case Zadanie.Sparing: return SparingiDzis+" / "+WymaganeSparingi+(ZadaniaDniaWykonane?" · ring / arena":" · po zadaniach");
            case Zadanie.Zajecia: return ZajeciaWykonane+" / "+ZajeciaWymagane+" · wykaz poniżej";
            default: return DzienUkonczony?"koniec dnia":"regeneracja · ten sam dzień";
        }
    }

    public static int DzisZrobione { get { int n = 0; foreach (Zadanie z in Enum.GetValues(typeof(Zadanie))) if (Dzisiaj(z) && Zrobione(z)) n++; return n; } }
    public static int DzisMozliwe { get { int n = 0; foreach (Zadanie z in Enum.GetValues(typeof(Zadanie))) if (Dzisiaj(z)) n++; return n; } }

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
        PostepLigi(P.Worki,Mathf.Min(1f,D.worek/(float)WorekTrafien)+Mathf.Min(1f,D.worekKop/(float)WorekKopniec)+Mathf.Min(1f,D.worekCombo/(float)WorekCombo),3);
        if (!przed && Zrobione(Zadanie.Worki)) Zaliczone(Zadanie.Worki); else Zapisz();
    }
    public static void Nyxa(bool trafienie, bool obrona)
    {
        if (DzienTurniejowy) return;
        bool przed = Zrobione(Zadanie.Technika);
        if (trafienie) D.nyxaTraf++; if (obrona) D.nyxaObr++;
        PostepLigi(P.Technika,Mathf.Min(1f,D.nyxaTraf/(float)NyxaTrafien)+Mathf.Min(1f,D.nyxaObr/(float)NyxaObron),2);
        if (!przed && Zrobione(Zadanie.Technika)) { BraxStatystyki.Dodaj(BraxStatystyki.Stat.Technika, 4f); Zaliczone(Zadanie.Technika); } else Zapisz();
    }
    static void PostepLigi(P p,float suma,int n)
    {
        Liga.Wynik(Liga.zawodnik,p,Mathf.RoundToInt(100*suma/n),Dzien);
    }
    public static void Zmierz(P p,int wartosc,int czas=0)
    {
        if(DzienTurniejowy||wartosc<0||(wartosc==0&&p!=P.LinaPara))return;
        var t=Liga;
        t.Wynik(t.zawodnik,p,wartosc,Dzien,czas);
        t.Uzupelnij(p,Dzien);
        Zapisz(true);
    }
    static BraxObozTorBiegu sprint,petla;
    public static void ZarejestrujTor(BraxObozTorBiegu tor)
    {
        if(tor.Sprint)sprint=tor;else petla=tor;
    }
    static void BiegiRywali(int dzien)
    {
        P p=dzien==BraxLigaTabela.Termin[(int)P.Sprint]?P.Sprint:P.Petla;
        if(dzien!=BraxLigaTabela.Termin[(int)p])return;
        var tor=p==P.Sprint?sprint:petla;
        if(tor==null)return;
        var t=Liga;
        for(int i=0;i<t.N;i++)
        {
            if(i==t.zawodnik||t.Surowy(i,p)>0)continue;
            double czas=BraxObozProbaBiegowa.WynikAI(tor,BraxLigaTabela.Tempo(i));
            if(czas>0)t.Wynik(i,p,(int)Math.Round(czas*100),dzien);
        }
    }
    public static void Wyscig(BraxObozProbaBiegowa bieg)
    {
        if(DzienTurniejowy || bieg.Gracz.Meta<0)return;
        var t=Liga;
        var p=bieg.Tor.Sprint?P.Sprint:P.Petla;
        foreach(var starter in bieg.Starterzy)
            if(!starter.WynikZapisany&&starter.Uczestnik>=0&&starter.Uczestnik<t.N&&starter.Meta>0)
            {
                t.Wynik(starter.Uczestnik,p,(int)Math.Round(starter.Meta*100),Dzien);
                starter.WynikZapisany=true;
            }
        Zapisz(true);
    }
    public static void Stanowisko(float wynik,P proba)
    {
        if (DzienTurniejowy || wynik < .5f || (D.stacje&(1<<(int)proba))!=0) return;
        D.stacje|=1<<(int)proba;
        bool przed = Zrobione(Zadanie.Sila); D.stanowiska++;
        if (!przed && Zrobione(Zadanie.Sila)) Zaliczone(Zadanie.Sila); else Zapisz();
    }
    public static bool Sparing(int wynik,int dzien,int numer,int rundyA=-1,int rundyB=-1)
    {
        if(dzien!=Dzien||!MoznaSparowac||!Liga.Sparing(dzien,wynik,numer,rundyA,rundyB))return false;
        D.sparing=Zrobione(Zadanie.Sparing);
        if(D.sparing)Zaliczone(Zadanie.Sparing);else Zapisz(true);
        return true;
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
        if(WerdyktyCzekaja)return "NAJPIERW WERDYKTY TRENINGU · TABLICA PRZY PLACU ZBIÓRKI";
        if (DzisWalki) return "DZIEŃ TURNIEJU — NAJPIERW TURNIEJ NA ARENIE";
        if(!DzienTurniejowy&&!DzienUkonczony)
            return "ODPOCZYNEK · ENERGIA 100 · "+(ZadaniaDniaWykonane?"SPARINGI "+SparingiDzis+"/"+WymaganeSparingi:"DOKOŃCZ PLAN DNIA "+DzisZrobione+"/"+DzisMozliwe);
        string wynik;
        if (DzienTurniejowy && D.turniejRozegrany)
        {
            int nr = D.oboz + 1; int z = D.zlote, s = D.srebrne, p = D.punktyUmiejetnosci; string ost = D.ostatniWynik;
            d = new Dane { poprzednia=Liga, braz=D.braz, oboz = nr, zlote = z, srebrne = s, punktyUmiejetnosci = p, ostatniWynik = ost };
            wynik = "NOWY OBÓZ NR " + nr + " · DZIEŃ 1";
        }
        else
        {
            int zrob = DzisZrobione, moz = DzisMozliwe;
            Liga.KoniecDnia(Dzien,zrob,moz);
            D.stacje=0;
            D.zrobione += zrob; D.mozliwe += moz; D.dzien++;
            D.bieg = 0; D.worek = D.worekKop = D.worekCombo = D.nyxaTraf = D.nyxaObr = D.stanowiska = 0; D.sparing = false;
            if(Dzien==DzienTurnieju)PrzygotujWerdykty();
            if(DzienTurniejowy && Liga.Nastepny>=0)Liga.partner=Liga.Nastepny;
            wynik = DzienTurniejowy ? "DZIEŃ "+Dzien+" · "+NastepnaWalka : "PLAN "+zrob+"/"+moz+" · DZIEŃ "+Dzien+"/"+DniObozu;
        }
        Zapisz(true);
        return wynik;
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
    public static string Turniej(int przeciwnik,int gracz,int rywal)
    {
        var t=Liga;
        if(!DzisWalki || !t.Runda(Dzien,przeciwnik,gracz,rywal))return "WYNIK JUŻ ROZLICZONY";
        if(t.rozegrane<t.LiczbaWalk)
        {
            Zapisz(true);
            return "TURNIEJ · "+t.Opis(t.zawodnik,P.Walki)+" · "+NastepnaWalka;
        }
        int r=t.Miejsce(t.zawodnik,P.Walki);
        D.turniejRozegrany=true;D.wynikTurnieju = r;
        int punkty=r==1?3:r==2?2:r==3?1:0;
        if(r==1)D.zlote++;else if(r==2)D.srebrne++;else if(r==3)D.braz++;
        D.punktyUmiejetnosci+=punkty;
        D.ostatniWynik="WALKI · "+r+". "+(r==1?"ZŁOTO":r==2?"SREBRO":r==3?"BRĄZ":"MIEJSCE")+
            " · OBÓZ · "+t.Generalna(t.zawodnik)+". ("+t.Suma(t.zawodnik)+" pkt)";
        BraxStatystyki.Dodaj(BraxStatystyki.Stat.Odpornosc,r==1?4f:3f);
        Zapisz(true);
        return D.ostatniWynik+" · +"+punkty+" PKT UMIEJĘTNOŚCI";
    }

    public static void ZapiszTeraz() { if (d != null) Zapisz(true); }
    // Na dysk tylko przy zaliczeniu, śnie, turnieju i pauzie aplikacji — nie przy każdym ciosie w worek.
    static void Zapisz(bool dysk = false) { PlayerPrefs.SetString(Klucz, JsonUtility.ToJson(D)); if (dysk) PlayerPrefs.Save(); Zmiana?.Invoke(); }
}
