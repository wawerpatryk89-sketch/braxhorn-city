using System;
using System.Collections.Generic;

// Serialized with the day and the medals in a single PlayerPrefs record.
// Each athlete has one stable slot. Staff and outfit variants have no slots.
[Serializable]
public sealed class BraxLigaTabela
{
    public static readonly string[] Id={"BRAX","NYXA","VEXA","KROV","BULDOG","NINA","DANNY","BOKSER","PITBULL","GORYL"};
    public static readonly string[] Imiona={"BRAX","NYXA","VEXA","KROV","BULDOG","NINA","DANNY","BOKSER","PITBULL","GORYL"};
    static readonly string[] StarySklad={"BRAX","NYXA","VEXA","KROV","BEAR","NINA","DANNY","BOSS"};
    public string[] sklad=(string[])Id.Clone();
    public enum Proba
    {
        Sprint,Petla,Bieznia,Rower,Drazek,Lina,Skakanka,Tarcze,Uniki,Worki,Technika,
        Wyciskanie,Hantle,Kettle,Sanie,Opona,Bale,LinaPara,Porecze,Fale,Skrzynie,Plotki,
        Stopien,Brzuszki,Rozgrzewka,Sparing,Plan,Walki
    }
    public static readonly string[] Nazwy={
        "100 M","OKRĄŻENIE","BIEŻNIA · W TEMPIE","ROWER · OPÓR × OBROTY","PODCIĄGANIE","LINA · 3 WEJŚCIA",
        "SKAKANKA · SERIA","TARCZE","GRUSZKI · UNIKI","WORKI · CEL DNIA","RING · TECHNIKA",
        "ŁAWKA · KG × POWT.","HANTLE · KG × POWT.","KETTLEBELL · KG × POWT.","SANIE · CYKLE × OBC.",
        "OPONA","BALE","PRZECIĄGANIE LINY","PORĘCZE","LINY FALOWE","SKRZYNIE","DRABINKA I PŁOTKI",
        "STOPNIE","BRZUSZKI","ROZGRZEWKA","SPARINGI","PLAN · WYKONANIE","TURNIEJ · WALKI"};
    // Dni wyznaczają termin próby rywali. Własny wynik można poprawić do końca dnia 5.
    public static readonly int[] Termin={1,3,2,4,1,5,3,1,2,1,1,2,4,5,3,2,4,5,3,1,4,3,5,4,1,2,1,6};
    public const int Limit=10;
    public int zawodnik,partner=1,rozegrane,edycja;
    public int[] wyniki=new int[Limit*Nazwy.Length], dni=new int[Limit*Nazwy.Length], czasy=new int[Limit];
    public int[] wygrane=new int[Limit],remisy=new int[Limit],przegrane=new int[Limit],bilans=new int[Limit];
    // 0 = nierozstrzygnięta, 1 = porażka, 2 = remis, 3 = wygrana.
    public int[] mecze=new int[Limit*Limit];
    public int[] zadania=new int[Limit], sparingi=new int[Limit], sparingiDrugie=new int[Limit];
    public int[] forma=new int[Limit];
    [Serializable] public sealed class Wpis
    {
        public int numer,dzien,zawodnik,partner=-1,wartosc,czas,runda,wynik=-2,rundyA=-1,rundyB=-1;
        public Proba proba;
        public bool symulacja,nieukonczona;
    }
    // Measured attempts include complete repetitions of interrupted sets.
    // Only the separate day mask grants completion of a scheduled exercise.
    public List<Wpis> historia=new List<Wpis>();
    public int poprzedniDzien;
    public int N=>sklad?.Length??Id.Length;
    // Format 1 remains readable for already started historical tournaments.
    // 2 = historical groups/playoffs. New camps use the full league
    // schedule with one meeting per pair and a definitive medal order.
    public const int LigaBezRewanzow = 3;
    public int formatTurnieju = 2;
    public bool KazdyZKazdym => formatTurnieju == LigaBezRewanzow;
    [Serializable] public sealed class MeczTurnieju
    {
        public int id, zawodnikA, zawodnikB, dzien, etap;
        public int rundyA = -1, rundyB = -1;
        public bool rozegrany, symulacja;
    }
    public List<MeczTurnieju> terminarzTurnieju = new List<MeczTurnieju>();
    public int[] miejscaTurnieju = new int[Limit];
    public int LiczbaWalk => formatTurnieju == 1 || KazdyZKazdym ? N - 1 : GrupyZakonczone ? 4 + (MiejsceWGrupie(zawodnik) <= 2 ? 2 : 1) : 6;
    public int LimitDnia(int dzien) => dzien < 6 ? 0 : formatTurnieju == 1 || KazdyZKazdym ? (dzien == 6 ? N / 2 : LiczbaWalk) : dzien == 6 ? 4 : LiczbaWalk;
    public bool DzisKoniec(int dzien)
    {
        if (dzien < 6 || dzien > 7) return false;
        PrzygotujTurniej();
        if (formatTurnieju == 2 && dzien == 7 && !GrupyZakonczone) return false;
        foreach (var m in terminarzTurnieju) if (m.dzien == dzien && !m.rozegrany) return false;
        return dzien == 6 || TurniejZakonczony;
    }
    public int Nastepny
    {
        get
        {
            if (formatTurnieju == 1) return rozegrane >= LiczbaWalk ? -1 : (zawodnik + 1 + rozegrane) % N;
            PrzygotujTurniej();
            foreach (var m in terminarzTurnieju)
                if (!m.rozegrany && (m.zawodnikA == zawodnik || m.zawodnikB == zawodnik))
                    return m.zawodnikA == zawodnik ? m.zawodnikB : m.zawodnikA;
            return -1;
        }
    }
    public bool Poprawna=>N>=2&&N<=Limit&&N%2==0&&zawodnik>=0&&zawodnik<N&&partner>=0&&partner<N&&zawodnik!=partner&&
        rozegrane>=0&&rozegrane<=N-1&&wyniki?.Length==Nazwy.Length*Limit&&dni?.Length==wyniki.Length&&
        czasy?.Length==Limit&&mecze?.Length==Limit*Limit&&wygrane?.Length==Limit&&remisy?.Length==Limit&&
        przegrane?.Length==Limit&&bilans?.Length==Limit&&zadania?.Length==Limit&&sparingi?.Length==Limit&&sparingiDrugie?.Length==Limit&&forma?.Length==Limit;
    public static int CelSparingow(int dzien)=>dzien>=1&&dzien<=5?2:0;
    public int SparingiDzis(int kto,int dzien)
    {
        if(kto<0||kto>=N||dzien<1||dzien>5)return 0;
        int mask=1<<(dzien-1);
        return ((sparingi[kto]&mask)!=0?1:0)+((sparingiDrugie[kto]&mask)!=0?1:0);
    }
    public bool UkonczylProbe(int kto,Proba p,int dzien)=>kto>=0&&kto<N&&p>=0&&p<Proba.Sparing&&dzien>=1&&dzien<=7&&
        (dni[(int)p*Limit+kto]&(1<<(dzien-1)))!=0;
    public string Imie(int kto)=>sklad!=null&&kto<sklad.Length&&sklad[kto]!=Id[kto]?sklad[kto]:Imiona[kto];

    // In the ten-slot #86 draw both sides of a fixture share the same round.
    // Substitutes take over those slots together, including pending matches.
    // Never apply this rule to an unrelated lineup or an archived season.
    internal bool SkladPrzedZastepstwami
    {
        get
        {
            if(sklad==null||sklad.Length!=Limit||sklad[4]!="BEAR"||sklad[9]!="DEMON")return false;
            for(int i=0;i<Limit;i++)if(i!=4&&i!=9&&sklad[i]!=Id[i])return false;
            return true;
        }
    }

    // Preserve historical identities and all unaffected training records. A new
    // athlete must never inherit Boss's scores or his already played matches.
    public bool UaktualnijSklad(bool staryZapis,bool archiwum=false)
    {
        if(historia==null)historia=new List<Wpis>();
        if(sparingiDrugie==null||sparingiDrugie.Length!=Limit)sparingiDrugie=new int[Limit];
        if(staryZapis)sklad=(string[])StarySklad.Clone();
        else if(sklad==null||sklad.Length<2||sklad.Length>Limit)sklad=(string[])Id.Clone();
        if(archiwum)return false;
        if(SkladPrzedZastepstwami)
        {
            sklad=(string[])Id.Clone();
            return true;
        }
        bool zmieniony=sklad.Length!=Id.Length;
        if(zmieniony)
        {
            var nowy=(string[])Id.Clone();Array.Copy(sklad,nowy,Math.Min(sklad.Length,nowy.Length));sklad=nowy;
        }
        for(int i=0;i<N;i++)
        {
            if(sklad[i]==Id[i])continue;
            if(wyniki==null||dni==null||wyniki.Length!=Limit*Nazwy.Length||dni.Length!=wyniki.Length)continue;
            for(int p=0;p<Nazwy.Length;p++){wyniki[p*Limit+i]=0;dni[p*Limit+i]=0;}
            if(czasy?.Length==Limit)czasy[i]=0;
            if(forma?.Length==Limit)forma[i]=0;
            if(zadania?.Length==Limit)zadania[i]=0;
            if(sparingi?.Length==Limit)sparingi[i]=0;
            sparingiDrugie[i]=0;sklad[i]=Id[i];zmieniony=true;
            historia.RemoveAll(w=>w.zawodnik==i||w.partner==i);
        }
        if(zmieniony&&rozegrane>0)
        {
            rozegrane=0;mecze=new int[Limit*Limit];
            wygrane=new int[Limit];remisy=new int[Limit];przegrane=new int[Limit];bilans=new int[Limit];
            for(int i=0;i<N;i++)wyniki[(int)Proba.Walki*Limit+i]=0;
            // Restarted fixtures invalidate every old tournament bout, including
            // unchanged athletes' pairings. Archives returned before this reset.
            historia.RemoveAll(w=>w.proba==Proba.Walki);
        }
        return zmieniony;
    }
    public int Surowy(int kto,Proba p)=>wyniki[(int)p*Limit+kto];
    public static bool NaCzas(Proba p)=>p==Proba.Sprint||p==Proba.Petla||p==Proba.Lina;
    public static bool Procent(Proba p)=>p==Proba.Tarcze||p==Proba.Uniki||p==Proba.Worki||p==Proba.Technika||
        (p>=Proba.Opona&&p<=Proba.Rozgrzewka)||p==Proba.Plan;
    // Raw personal records include interrupted sets. Only completed attempts
    // enter the standings. Keep old saves without a journal on their raw scores.
    [NonSerialized] int liczbaWpisow = -1;
    [NonSerialized] Wpis[] pelne;
    [NonSerialized] bool[] przerwane;
    int WynikTygodnia(int kto,Proba p,out int czas)
    {
        czas=p==Proba.Drazek?czasy[kto]:0;
        if(p>=Proba.Sparing||historia==null)return Surowy(kto,p);
        if(liczbaWpisow!=historia.Count)
        {
            if(pelne==null){pelne=new Wpis[wyniki.Length];przerwane=new bool[wyniki.Length];}
            Array.Clear(pelne,0,pelne.Length);Array.Clear(przerwane,0,przerwane.Length);
            foreach(var w in historia)
            {
                if(w==null||w.zawodnik<0||w.zawodnik>=N||w.proba<0||w.proba>=Proba.Sparing)continue;
                int i=(int)w.proba*Limit+w.zawodnik;
                if(w.nieukonczona){przerwane[i]=true;continue;}
                var best=pelne[i];
                if(best==null||(NaCzas(w.proba)?w.wartosc<best.wartosc:w.wartosc>best.wartosc)||
                   w.proba==Proba.Drazek&&w.wartosc==best.wartosc&&w.czas<best.czas)pelne[i]=w;
            }
            liczbaWpisow=historia.Count;
        }
        int indeks=(int)p*Limit+kto;
        if(!przerwane[indeks])return Surowy(kto,p);
        czas=pelne[indeks]?.czas??0;
        return pelne[indeks]?.wartosc??0;
    }
    bool Udzial(int kto,Proba p)
    {
        if(p==Proba.Walki)return wygrane[kto]+remisy[kto]+przegrane[kto]>0;
        if(p==Proba.Sparing)return sparingi[kto]!=0||sparingiDrugie[kto]!=0;
        // These two counters are saved after each hit. Only a completed
        // session enters the journal and can be ranked for the day or week.
        if(p==Proba.Worki||p==Proba.Technika)return dni[(int)p*Limit+kto]!=0;
        return WynikTygodnia(kto,p,out _)>0||dni[(int)p*Limit+kto]!=0;
    }
    public bool MaWynik(int kto,Proba p)=>kto>=0&&kto<N&&p>=0&&p<=Proba.Walki&&Udzial(kto,p);
    public bool Wynik(int kto,Proba p,int wartosc,int dzien,int czas=0,bool symulacja=false,bool ukonczono=true)
    {
        if(kto<0||kto>=N||dzien<1||dzien>(p==Proba.Petla?7:5)||p<0||p>=Proba.Sparing||wartosc<0||(wartosc==0&&p!=Proba.LinaPara)||(p==Proba.Drazek&&czas<=0))return false;
        int i=(int)p*Limit+kto,stary=wyniki[i];
        if(Procent(p))wartosc=Math.Min(100,wartosc);
        if(historia==null)historia=new List<Wpis>();
        if(p!=Proba.Worki&&p!=Proba.Technika||wartosc==100&&!historia.Exists(w=>w.dzien==dzien&&w.zawodnik==kto&&w.proba==p&&w.wartosc==100))
            DodajWpis(new Wpis{dzien=dzien,zawodnik=kto,proba=p,wartosc=wartosc,czas=czas,symulacja=symulacja,nieukonczona=!ukonczono});
        if (ukonczono && (p != Proba.Worki && p != Proba.Technika || wartosc >= 100)) dni[i] |= 1 << (dzien - 1);
        if(stary>0 && (NaCzas(p)?stary<=wartosc:stary>=wartosc) &&
            !(p==Proba.Drazek&&stary==wartosc&&czas>0&&czas<czasy[kto]))return false;
        if(p==Proba.Drazek)czasy[kto]=czas;
        wyniki[i]=wartosc;
        return true;
    }
    void DodajWpis(Wpis wpis)
    {
        if(historia==null)historia=new List<Wpis>();
        wpis.numer=historia.Count==0?1:historia[historia.Count-1].numer+1;
        historia.Add(wpis);
    }
    public bool WynikDnia(int kto,Proba p,int dzien,out int wartosc,out int czas,bool tylkoUkonczone=false)
    {
        wartosc=czas=0;bool jest=false;
        if(historia==null)return false;
        foreach(var w in historia)
        {
            if(w.dzien!=dzien||w.proba!=p||tylkoUkonczone&&w.nieukonczona)continue;
            if(p==Proba.Sparing||p==Proba.Walki)
            {
                if(w.zawodnik==kto){wartosc+=p==Proba.Sparing?w.wartosc:w.wynik<0?1:w.wynik==0?3:0;jest=true;}
                else if(w.partner==kto){wartosc+=p==Proba.Sparing?w.czas:w.wynik<0?1:w.wynik==1?3:0;jest=true;}
            }
            else if(w.zawodnik==kto&&(!jest||(NaCzas(p)?w.wartosc<wartosc:w.wartosc>wartosc)||
                p==Proba.Drazek&&w.wartosc==wartosc&&w.czas<czas))
            {wartosc=w.wartosc;czas=w.czas;jest=true;}
        }
        return jest;
    }
    public string Formatuj(Proba p,int wartosc,int czas=0)
    {
        if(p==Proba.Drazek)return wartosc+" × · "+(czas/100f).ToString("0.00")+" s";
        if(NaCzas(p)||p==Proba.Bieznia)return (wartosc/100f).ToString("0.00")+" s";
        return wartosc+(Procent(p)?"%":p==Proba.Sparing||p==Proba.Walki?" pkt":"");
    }
    // Zero means no finished attempt. Tied scores share a place, with the
    // same tie-breaks for the spoken verdict and the ten physical rows.
    public int[] MiejscaDnia(Proba p,int dzien)
    {
        var wynik=new int[N];var czas=new int[N];var jest=new bool[N];
        var roznica=new int[N];var zwyciestwa=new int[N];var miejsca=new int[N];
        for(int i=0;i<N;i++)
        {
            jest[i]=(p>=Proba.Sparing||UkonczylProbe(i,p,dzien))&&
                WynikDnia(i,p,dzien,out wynik[i],out czas[i],true);
            if(jest[i]&&p==Proba.Walki)BilansWalkDnia(i,dzien,out roznica[i],out zwyciestwa[i]);
        }
        bool Lepszy(int a,int b)
        {
            if(wynik[a]!=wynik[b])return NaCzas(p)?wynik[a]<wynik[b]:wynik[a]>wynik[b];
            if(p==Proba.Drazek)return czas[a]<czas[b];
            return p==Proba.Walki&&(roznica[a]!=roznica[b]?roznica[a]>roznica[b]:zwyciestwa[a]>zwyciestwa[b]);
        }
        for(int i=0;i<N;i++)if(jest[i])
        {
            miejsca[i]=1;
            for(int j=0;j<N;j++)if(jest[j]&&Lepszy(j,i))miejsca[i]++;
        }
        return miejsca;
    }
    List<int> Liderzy(Proba p,int dzien)
    {
        var rowni=new List<int>();
        if(dzien<0||dzien>7||p<Proba.Sprint||p>Proba.Walki)return rowni;
        var miejsca=dzien==0?null:MiejscaDnia(p,dzien);
        for(int i=0;i<N;i++)if((miejsca==null?Miejsce(i,p):miejsca[i])==1)rowni.Add(i);
        return rowni;
    }
    public int LiderJednoznaczny(Proba p,int dzien)
    {
        var rowni=Liderzy(p,dzien);
        return rowni.Count==0?-1:rowni.Count==1?rowni[0]:-2;
    }
    public string Lider(Proba p,int dzien=0)
    {
        var rowni=Liderzy(p,dzien);
        if(rowni.Count==0)return "BRAK UKOŃCZONEJ PRÓBY";
        int v,tm;
        if(dzien>0)WynikDnia(rowni[0],p,dzien,out v,out tm,true);
        else v=WynikTygodnia(rowni[0],p,out tm);
        var names=new string[rowni.Count];for(int i=0;i<rowni.Count;i++)names[i]=Imie(rowni[i]);
        return string.Join(" / ",names)+(names.Length>1?" · EX AEQUO":"")+"\n"+Formatuj(p,v,tm);
    }
    void BilansWalkDnia(int kto,int dzien,out int bilansDnia,out int wygraneDnia)
    {
        bilansDnia=wygraneDnia=0;if(historia==null)return;
        foreach(var w in historia)
        {
            if(w.proba!=Proba.Walki||w.dzien!=dzien||(w.zawodnik!=kto&&w.partner!=kto))continue;
            bool a=w.zawodnik==kto;
            if(w.rundyA>=0&&w.rundyB>=0)bilansDnia+=a?w.rundyA-w.rundyB:w.rundyB-w.rundyA;
            if(w.wynik==(a?0:1))wygraneDnia++;
        }
    }
    public string OpisSparingu(Wpis w)
    {
        if(w==null||w.proba!=Proba.Sparing||w.zawodnik<0||w.partner<0)return "";
        string verdict=w.wynik<0?"REMIS":"WYGRYWA "+Imie(w.wynik==0?w.zawodnik:w.partner);
        return Imie(w.zawodnik)+" — "+Imie(w.partner)+" · "+verdict+(w.symulacja?" (SYMULACJA)":"");
    }
    public string Opis(int i,Proba p)
    {
        int x=WynikTygodnia(i,p,out int czas);
        if(!Udzial(i,p))return "—";
        if(p==Proba.Walki)return wygrane[i]+"–"+remisy[i]+"–"+przegrane[i]+"   "+x+" pkt";
        if(p==Proba.Drazek)return x+" ×   "+(czas/100f).ToString("0.00")+" s";
        if(NaCzas(p)||p==Proba.Bieznia)return (x/100f).ToString("0.00")+" s";
        return x+(Procent(p)?"%":p==Proba.Sparing?" pkt":"");
    }
    public int Porownaj(int a,int b,Proba p)
    {
        if (p == Proba.Walki && (formatTurnieju == 2 || KazdyZKazdym) && TurniejZakonczony)
            return miejscaTurnieju[b].CompareTo(miejscaTurnieju[a]);
        int x=WynikTygodnia(a,p,out int ta),y=WynikTygodnia(b,p,out int tb);
        if(x!=y)return NaCzas(p)&&x>0&&y>0?y.CompareTo(x):x.CompareTo(y);
        if(p==Proba.Drazek)return tb.CompareTo(ta);
        if(p==Proba.Walki)
        {
            int diff=bilans[a].CompareTo(bilans[b]);
            if(diff!=0)return diff;
            return wygrane[a].CompareTo(wygrane[b]);
        }
        return 0;
    }
    public int Miejsce(int kto,Proba p)
    {
        if (p == Proba.Walki && (formatTurnieju == 2 || KazdyZKazdym) && TurniejZakonczony) return miejscaTurnieju[kto];
        if(!Udzial(kto,p))return 0;
        int r=1;
        for(int i=0;i<N;i++)if(i!=kto&&Udzial(i,p)&&Porownaj(i,kto,p)>0)r++;
        return r;
    }
    public int Punkty(int kto,Proba p)
    {
        var r=Miejsce(kto,p);
        if(r==0)return 0;
        return (N+1-r)*(p==Proba.Walki?5:1);
    }
    public int Suma(int kto)
    {
        int suma=0;
        for(int i=0;i<Nazwy.Length;i++)suma+=Punkty(kto,(Proba)i);
        return suma;
    }
    public int Generalna(int kto)
    {
        int s=Suma(kto),r=1;
        for(int i=0;i<N;i++)
        {
            if(i==kto)continue;
            int t=Suma(i);
            if(t>s || (s==t&&Porownaj(i,kto,Proba.Walki)>0))r++;
        }
        return r;
    }

    // Speed, accuracy and strength are independent game balance parameters.
    static readonly int[,] Styl={{79,81,92},{92,90,72},{94,85,73},{81,84,90},{70,76,97},{93,94,68},{88,89,81},{85,91,84},{86,88,91},{78,82,94}};
    public static int Tempo(int i)=>Styl[i,0];
    int Los(int a,int b,int c)
    {
        uint n=unchecked((uint)(edycja*104729+a*65537+b*7919+c*113));
        n^=n>>16;n=unchecked(n*0x7feb352du);n^=n>>15;
        return (int)(n%100);
    }
    public void Uzupelnij(Proba p,int dzien)
    {
        if(dzien<1||dzien>5||p==Proba.Walki||p==Proba.Sprint||p==Proba.Petla||p==Proba.Sparing||p==Proba.Plan)return;
        if(p==Proba.LinaPara)
        {
            int lewy=-1;
            for(int i=0;i<N;i++)
            {
                if(i==zawodnik||Udzial(i,p))continue;
                if(lewy<0){lewy=i;continue;}
                int wynik=50+(Styl[lewy,2]-Styl[i,2])+(Los(lewy,i,dzien)-50)/3;
                Wynik(lewy,p,wynik,dzien,0,true);Wynik(i,p,100-wynik,dzien,0,true);
                lewy=-1;
            }
            // A bye if the player did not enter.
            return;
        }
        int typ=p<=Proba.Rower||p==Proba.Skakanka||p==Proba.Plotki?0:p>=Proba.Wyciskanie&&p<=Proba.Porecze||p==Proba.Lina||p==Proba.Drazek?2:1;
        for(int i=0;i<N;i++)
        {
            if(i==zawodnik || Udzial(i,p))continue;
            int cel=Styl[i,typ],n=0;
            for(int j=0;j<20;j++)if(Los(i,(int)p,j)<cel)n++;
            int v=n*5,t=0;
            switch(p)
            {
                case Proba.Drazek:v=Math.Max(1,n-10);t=v*(175+Los(i,8,19));break;
                case Proba.Lina:v=1400+(20-n)*185+Los(i,4,19);break;
                case Proba.Skakanka:v=3+Math.Max(0,n-9)*2;break;
                case Proba.Bieznia:v=200*n+Los(i,5,20);break;
                case Proba.Wyciskanie:v=(cel>88?60:40)*Math.Max(1,n*8/20);break;
                case Proba.Hantle:v=(cel>88?12:6)*Math.Max(1,n/2);break;
                case Proba.Kettle:v=(cel>88?16:12)*Math.Max(1,n*12/20);break;
                case Proba.Sanie:v=(cel>88?60:40)*Math.Max(1,n*12/20);break;
                case Proba.Rower:v=(cel>88?4:3)*Math.Max(1,n*18/20);break;
            }
            Wynik(i,p,v,dzien,t,true);
        }
    }
    // Absent in existing saves (zero). Never rewrite a day already underway.
    public int stacjeGraczaOdDnia;
    bool PlanSterowanego(int kto, int dzien) =>
        kto == zawodnik && stacjeGraczaOdDnia > 0 && dzien >= stacjeGraczaOdDnia;
    public Proba ZadanieDnia(int kto, int dzien, int indeks) =>
        BraxObozHarmonogram.Zadanie(kto, dzien, indeks, PlanSterowanego(kto, dzien));
    public Proba[] ZadaniaDnia(int kto, int dzien) =>
        BraxObozHarmonogram.Zadania(kto, dzien, PlanSterowanego(kto, dzien));
    public int IndeksZadania(int kto, int dzien, Proba proba) =>
        BraxObozHarmonogram.IndeksZadania(kto, dzien, proba, PlanSterowanego(kto, dzien));
    public int ZadaniaWykonane(int kto, int dzien)
    {
        int n = 0;
        for (int j = 0; j < BraxObozHarmonogram.LiczbaZadan(dzien); j++)
            if (UkonczylProbe(kto, ZadanieDnia(kto, dzien, j), dzien)) n++;
        return n;
    }
    public bool WszyscyZadaniaWykonane(int dzien)
    {
        int n = BraxObozHarmonogram.LiczbaZadan(dzien);
        if (n == 0) return false;
        for (int i = 0; i < N; i++) if (ZadaniaWykonane(i, dzien) != n) return false;
        return true;
    }
    public bool WszyscyPoSparingach(int dzien)
    {
        if (CelSparingow(dzien) == 0) return false;
        for (int i = 0; i < N; i++) if (SparingiDzis(i, dzien) < CelSparingow(dzien)) return false;
        return true;
    }
    public void KoniecDnia(int dzien,int zrobione,int mozliwe)
    {
        if(dzien<1||dzien>5||poprzedniDzien>=dzien)return;
        for(int i=0;i<N;i++)
        {
            int n = ZadaniaWykonane(i, dzien) + SparingiDzis(i, dzien);
            int cel = BraxObozHarmonogram.LiczbaZadan(dzien) + CelSparingow(dzien);
            forma[i] += n; zadania[i] += cel;
            if(zadania[i]>0)wyniki[(int)Proba.Plan*Limit+i]=100*forma[i]/zadania[i];
            DodajWpis(new Wpis{dzien=dzien,zawodnik=i,proba=Proba.Plan,wartosc=100*n/cel,symulacja=false});
        }
        poprzedniDzien=dzien;
    }
    public List<BraxObozHarmonogram.Para> PozostaleSparingi(int dzien)
    {
        var wynik = new List<BraxObozHarmonogram.Para>();
        for (int r = 0; r < CelSparingow(dzien); r++)
            foreach (var para in BraxObozHarmonogram.ParySparingu(dzien, r))
                if (SparingiDzis(para.zawodnikA, dzien) <= r && SparingiDzis(para.zawodnikB, dzien) <= r) wynik.Add(para);
        return wynik;
    }
    public bool Sparing(int dzien,int wynik,int numer=-1,int rundyA=-1,int rundyB=-1)
    {
        if (numer < 0) numer = SparingiDzis(zawodnik, dzien);
        return ZapiszSparing(zawodnik, partner, dzien, numer, wynik, rundyA, rundyB);
    }
    // One finished bout, one write. Never invent the other athletes' results.
    public bool ZapiszSparing(int a, int b, int dzien, int numer, int wynik, int rundyA, int rundyB, bool symulacja = false)
    {
        if (a < 0 || b < 0 || a >= N || b >= N || a == b || dzien < 1 || dzien > 5 ||
            numer < 0 || numer >= CelSparingow(dzien) || dzien <= poprzedniDzien || wynik < -1 || wynik > 1 ||
            BraxObozHarmonogram.PartnerSparingu(a, dzien, numer) != b ||
            SparingiDzis(a, dzien) != numer || SparingiDzis(b, dzien) != numer ||
            symulacja && (a == zawodnik || b == zawodnik)) return false;
        if (rundyA >= 0 || rundyB >= 0)
        {
            if (Math.Min(rundyA, rundyB) < 0 || Math.Max(rundyA, rundyB) > 2 || rundyA + rundyB > 3 ||
                (rundyA == rundyB ? -1 : rundyA > rundyB ? 0 : 1) != wynik) return false;
        }
        int mask = 1 << (dzien - 1);
        int[] rundy = numer == 0 ? sparingi : sparingiDrugie;
        rundy[a] |= mask; rundy[b] |= mask;
        int x = wynik < 0 ? 1 : wynik == 0 ? 3 : 0, y = wynik < 0 ? 1 : wynik == 1 ? 3 : 0;
        wyniki[(int)Proba.Sparing * Limit + a] += x;
        wyniki[(int)Proba.Sparing * Limit + b] += y;
        DodajWpis(new Wpis { dzien = dzien, zawodnik = a, partner = b, proba = Proba.Sparing, runda = numer + 1,
            wynik = wynik, wartosc = x, czas = y, rundyA = rundyA, rundyB = rundyB, symulacja = symulacja });
        return true;
    }
    public int Grupa(int kto) => kto >= 0 && kto < N ? kto % 2 : -1;
    public bool GrupyZakonczone
    {
        get
        {
            if (formatTurnieju != 2 || terminarzTurnieju == null || terminarzTurnieju.Count < 20) return false;
            for (int i = 0; i < 20; i++) if (!terminarzTurnieju[i].rozegrany) return false;
            return true;
        }
    }
    public bool TurniejZakonczony
    {
        get
        {
            if (formatTurnieju == 1)
            {
                if (terminarzTurnieju == null || terminarzTurnieju.Count == 0) return rozegrane >= N - 1;
                if (terminarzTurnieju.Count != N * (N - 1) / 2) return false;
                foreach (var m in terminarzTurnieju) if (!m.rozegrany) return false;
                return true;
            }
            if (KazdyZKazdym)
            {
                if(terminarzTurnieju==null||terminarzTurnieju.Count!=N*(N-1)/2||miejscaTurnieju?.Length!=N)return false;
                for(int i=0;i<N;i++)if(miejscaTurnieju[i]<1||miejscaTurnieju[i]>N)return false;
                foreach(var m in terminarzTurnieju)if(!m.rozegrany)return false;
                return true;
            }
            if (!GrupyZakonczone || terminarzTurnieju.Count != 27 || miejscaTurnieju == null || miejscaTurnieju.Length != Limit) return false;
            foreach (var m in terminarzTurnieju) if (!m.rozegrany) return false;
            for (int i = 0; i < N; i++) if (miejscaTurnieju[i] < 1 || miejscaTurnieju[i] > N) return false;
            return true;
        }
    }
    void DodajMecz(int a, int b, int dzien, int etap)
    {
        terminarzTurnieju.Add(new MeczTurnieju { id = terminarzTurnieju.Count, zawodnikA = a, zawodnikB = b, dzien = dzien, etap = etap });
    }
    public void PrzygotujTurniej()
    {
        if (formatTurnieju != 1 && (N != Limit || formatTurnieju != 2 && !KazdyZKazdym)) return;
        if (terminarzTurnieju == null) terminarzTurnieju = new List<MeczTurnieju>();
        if (miejscaTurnieju == null || miejscaTurnieju.Length != Limit) miejscaTurnieju = new int[Limit];
        if (formatTurnieju == 1 || KazdyZKazdym)
        {
            if (terminarzTurnieju.Count != 0) return;
            for (int r = 0; r < N - 1; r++)
                for (int j = 0; j < N / 2; j++)
                {
                    int a = j == 0 ? zawodnik : (zawodnik + 1 + (r + j) % (N - 1)) % N;
                    int b = j == 0 ? (zawodnik + 1 + r) % N : (zawodnik + 1 + (r - j + N - 1) % (N - 1)) % N;
                    int dzien = r < N / 2 ? 6 : 7;
                    int etap = dzien == 6 ? (r < Math.Max(1, N / 2 - 2) ? 1 : 2) : (r < N / 2 + Math.Max(1, N - 1 - N / 2 - 2) ? 3 : 4);
                    DodajMecz(a, b, dzien, etap);
                    var mecz = terminarzTurnieju[terminarzTurnieju.Count - 1];
                    if(KazdyZKazdym)continue;
                    // Migrate completed pairings without creating another result.
                    mecz.rozegrany = mecze[a * Limit + b] != 0;
                    if (historia != null) foreach (var w in historia)
                        if (w.proba == Proba.Walki && (w.zawodnik == a && w.partner == b || w.zawodnik == b && w.partner == a))
                        {
                            bool odwrotnie = w.zawodnik != a;
                            mecz.rundyA = odwrotnie ? w.rundyB : w.rundyA;
                            mecz.rundyB = odwrotnie ? w.rundyA : w.rundyB;
                            mecz.symulacja = w.symulacja; mecz.rozegrany = true; break;
                        }
                }
            return;
        }
        if (terminarzTurnieju.Count == 0)
        {
            // Each five-person group is two edge-disjoint cycles: two bouts per
            // athlete before lunch, two after lunch, every group pairing once.
            for (int blok = 0; blok < 2; blok++)
                for (int grupa = 0; grupa < 2; grupa++)
                    for (int j = 0; j < 5; j++)
                    {
                        int a = (j * (blok + 1)) % 5, b = ((j + 1) * (blok + 1)) % 5;
                        DodajMecz(a * 2 + grupa, b * 2 + grupa, 6, blok + 1);
                    }
        }
        if (GrupyZakonczone && terminarzTurnieju.Count == 20)
        {
            var a = KolejnoscGrupy(0); var b = KolejnoscGrupy(1);
            DodajMecz(a[0], b[1], 7, 3); // semifinal 1
            DodajMecz(b[0], a[1], 7, 3); // semifinal 2
            DodajMecz(a[4], b[4], 7, 3); // 9th / 10th
            DodajMecz(a[3], b[3], 7, 3); // 7th / 8th
            DodajMecz(a[2], b[2], 7, 4); // 5th / 6th
        }
        if (terminarzTurnieju.Count == 25 && terminarzTurnieju[20].rozegrany && terminarzTurnieju[21].rozegrany)
        {
            var a = terminarzTurnieju[20]; var b = terminarzTurnieju[21];
            DodajMecz(Przegrany(a), Przegrany(b), 7, 4); // bronze
            DodajMecz(Zwyciezca(a), Zwyciezca(b), 7, 4); // final
        }
    }
    static int Zwyciezca(MeczTurnieju m) => m.rundyA > m.rundyB ? m.zawodnikA : m.zawodnikB;
    static int Przegrany(MeczTurnieju m) => m.rundyA > m.rundyB ? m.zawodnikB : m.zawodnikA;
    void WynikGrupy(int kto, out int punkty, out int roznica, out int zwyciestwa)
    {
        punkty = roznica = zwyciestwa = 0;
        if (terminarzTurnieju == null) return;
        foreach (var m in terminarzTurnieju)
        {
            if (m.dzien != 6 || !m.rozegrany || m.zawodnikA != kto && m.zawodnikB != kto) continue;
            int x = m.zawodnikA == kto ? m.rundyA : m.rundyB, y = m.zawodnikA == kto ? m.rundyB : m.rundyA;
            punkty += x > y ? 3 : x == y ? 1 : 0; roznica += x - y; if (x > y) zwyciestwa++;
        }
    }
    int PorownajGrupe(int a, int b)
    {
        WynikGrupy(a, out int pa, out int ba, out int wa); WynikGrupy(b, out int pb, out int bb, out int wb);
        int c = pb.CompareTo(pa); if (c != 0) return c;
        c = bb.CompareTo(ba); if (c != 0) return c;
        c = wb.CompareTo(wa); if (c != 0) return c;
        // Final tie-break is the fixed roster seed, disclosed in the HUD. A
        // deterministic total order cannot create tied playoff qualifications.
        return a.CompareTo(b);
    }
    public int[] KolejnoscGrupy(int grupa)
    {
        if (grupa < 0 || grupa > 1 || N != 10) return new int[0];
        var ids = new int[5]; for (int i = 0; i < 5; i++) ids[i] = i * 2 + grupa;
        Array.Sort(ids, PorownajGrupe); return ids;
    }
    public int MiejsceWGrupie(int kto)
    {
        var ids = KolejnoscGrupy(Grupa(kto));
        for (int i = 0; i < ids.Length; i++) if (ids[i] == kto) return i + 1;
        return 0;
    }
    public bool BlokTurniejuZakonczony(int dzien, int blok)
    {
        PrzygotujTurniej();
        int etap = dzien == 6 ? blok + 1 : dzien == 7 ? blok + 3 : -1;
        bool jest = false;
        foreach (var m in terminarzTurnieju) if (m.dzien == dzien && m.etap == etap)
        { jest = true; if (!m.rozegrany) return false; }
        return jest && (dzien != 7 || blok != 1 || TurniejZakonczony);
    }
    public List<MeczTurnieju> PozostaleWalki(int dzien)
    {
        PrzygotujTurniej();
        var wynik = new List<MeczTurnieju>();
        foreach (var m in terminarzTurnieju) if (m.dzien == dzien && !m.rozegrany) wynik.Add(m);
        return wynik;
    }
    public MeczTurnieju NastepnyMeczGracza(int dzien)
    {
        PrzygotujTurniej();
        foreach (var m in terminarzTurnieju)
            if (m.dzien == dzien && !m.rozegrany && (m.zawodnikA == zawodnik || m.zawodnikB == zawodnik)) return m;
        return null;
    }
    public bool ZapiszWalke(int id, int rundyA, int rundyB, bool symulacja = false)
    {
        PrzygotujTurniej();
        if (id < 0 || id >= terminarzTurnieju.Count || Math.Min(rundyA, rundyB) < 0 ||
            Math.Max(rundyA, rundyB) > 2 || rundyA + rundyB > 3) return false;
        var m = terminarzTurnieju[id];
        if (m.rozegrany || formatTurnieju == 2 && m.dzien == 7 && (rundyA == rundyB || !GrupyZakonczone) ||
            symulacja && (m.zawodnikA == zawodnik || m.zawodnikB == zawodnik)) return false;
        if ((formatTurnieju == 1 || KazdyZKazdym) && m.dzien == 7 && !DzisKoniec(6)) return false;
        if (m.etap == 2 && !BlokTurniejuZakonczony(6, 0) || m.etap == 4 && !BlokTurniejuZakonczony(7, 0)) return false;
        m.rundyA = rundyA; m.rundyB = rundyB; m.symulacja = symulacja; m.rozegrany = true;
        ZapiszPare(m.zawodnikA, m.zawodnikB, rundyA, rundyB, m.dzien);
        var wpis = historia[historia.Count - 1]; wpis.symulacja = symulacja; wpis.runda = id + 1;
        if (m.zawodnikA == zawodnik || m.zawodnikB == zawodnik) rozegrane++;
        int miejsce = formatTurnieju != 2 ? 0 : id == 22 ? 9 : id == 23 ? 7 : id == 24 ? 5 : id == 25 ? 3 : id == 26 ? 1 : 0;
        if (miejsce > 0) { miejscaTurnieju[Zwyciezca(m)] = miejsce; miejscaTurnieju[Przegrany(m)] = miejsce + 1; }
        PrzygotujTurniej();
        if(KazdyZKazdym && m.dzien==7 && terminarzTurnieju.TrueForAll(w=>w.rozegrany))
        {
            // Sort on accumulated points, round difference and wins before
            // publishing any place. Seed breaks only an exact three-way tie.
            int[] order=new int[N];
            for(int i=0;i<N;i++)order[i]=i;
            Array.Sort(order,(a,b)=>{
                int c=Porownaj(b,a,Proba.Walki);
                return c!=0?c:a.CompareTo(b);
            });
            for(int i=0;i<N;i++)miejscaTurnieju[order[i]]=i+1;
        }
        return true;
    }
    void ZapiszPare(int a,int b,int x,int y,int dzien)
    {
        int s=x.CompareTo(y);
        mecze[a*Limit+b]=2+s;mecze[b*Limit+a]=2-s;
        bilans[a]+=x-y;bilans[b]+=y-x;
        if(s==0){remisy[a]++;remisy[b]++;}
        else {wygrane[s>0?a:b]++;przegrane[s>0?b:a]++;}
        foreach(int i in new[]{a,b})wyniki[(int)Proba.Walki*Limit+i]=3*wygrane[i]+remisy[i];
        DodajWpis(new Wpis{dzien=dzien,zawodnik=a,partner=b,proba=Proba.Walki,runda=rozegrane+1,
            wartosc=x,czas=y,rundyA=x,rundyB=y,wynik=s==0?-1:s>0?0:1,symulacja=a!=zawodnik&&b!=zawodnik});
    }
    // Compatibility entry point: one measured player bout, never a batch of
    // manufactured NPC results. Legacy fixtures are migrated above.
    public bool Runda(int dzien, int przeciwnik, int a, int b)
    {
        foreach (var m in PozostaleWalki(dzien))
            if (m.zawodnikA == zawodnik && m.zawodnikB == przeciwnik) return ZapiszWalke(m.id, a, b);
            else if (m.zawodnikB == zawodnik && m.zawodnikA == przeciwnik) return ZapiszWalke(m.id, b, a);
        return false;
    }
}
