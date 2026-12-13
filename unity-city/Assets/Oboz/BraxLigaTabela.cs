using System;
using System.Collections.Generic;

// Serialized with the day and the medals in a single PlayerPrefs record.
// Each athlete has one stable slot. Staff and outfit variants have no slots.
[Serializable]
public sealed class BraxLigaTabela
{
    public static readonly string[] Id={"BRAX","NYXA","VEXA","KROV","BEAR","NINA","DANNY","BOKSER","PITBULL","DEMON"};
    public static readonly string[] Imiona={"BRAX","NYXA","VEXA","KROV","MIŚ","NINA","DANNY","BOKSER","PITBULL","AZRAK"};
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
        public bool symulacja;
    }
    // Completed attempts and every resolved pairing, persisted in the same
    // transaction as the day/table. Training hit counters are not fake attempts.
    public List<Wpis> historia=new List<Wpis>();
    public int poprzedniDzien;
    public int N=>sklad?.Length??Id.Length;
    public int LiczbaWalk=>N-1;
    public int LimitDnia(int dzien)=>dzien<6?0:dzien==6?N/2:LiczbaWalk;
    public bool DzisKoniec(int dzien)=>rozegrane>=LimitDnia(dzien);
    public int Nastepny=>rozegrane>=LiczbaWalk?-1:(zawodnik+1+rozegrane)%N;
    public bool Poprawna=>N>=2&&N<=Limit&&N%2==0&&zawodnik>=0&&zawodnik<N&&partner>=0&&partner<N&&zawodnik!=partner&&
        rozegrane>=0&&rozegrane<=LiczbaWalk&&wyniki?.Length==Nazwy.Length*Limit&&dni?.Length==wyniki.Length&&
        czasy?.Length==Limit&&mecze?.Length==Limit*Limit&&wygrane?.Length==Limit&&remisy?.Length==Limit&&
        przegrane?.Length==Limit&&bilans?.Length==Limit&&zadania?.Length==Limit&&sparingi?.Length==Limit&&sparingiDrugie?.Length==Limit&&forma?.Length==Limit;
    public static int CelSparingow(int dzien)=>dzien>=1&&dzien<=5?(dzien==3||dzien==4?2:1):0;
    public int SparingiDzis(int kto,int dzien)
    {
        if(kto<0||kto>=N||dzien<1||dzien>5)return 0;
        int mask=1<<(dzien-1);
        return ((sparingi[kto]&mask)!=0?1:0)+((sparingiDrugie[kto]&mask)!=0?1:0);
    }
    public bool UkonczylProbe(int kto,Proba p,int dzien)=>kto>=0&&kto<N&&p>=0&&p<Proba.Sparing&&dzien>=1&&dzien<=5&&
        (dni[(int)p*Limit+kto]&(1<<(dzien-1)))!=0;
    public string Imie(int kto)=>sklad!=null&&kto<sklad.Length&&sklad[kto]!=Id[kto]?sklad[kto]:Imiona[kto];

    // Preserve historical identities and all unaffected training records. A new
    // athlete must never inherit Boss's scores or his already played matches.
    public bool UaktualnijSklad(bool staryZapis,bool archiwum=false)
    {
        if(historia==null)historia=new List<Wpis>();
        if(sparingiDrugie==null||sparingiDrugie.Length!=Limit)sparingiDrugie=new int[Limit];
        if(staryZapis)sklad=(string[])StarySklad.Clone();
        else if(sklad==null||sklad.Length<2||sklad.Length>Limit)sklad=(string[])Id.Clone();
        if(archiwum)return false;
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
    bool Udzial(int kto,Proba p)
    {
        if(p==Proba.Walki)return wygrane[kto]+remisy[kto]+przegrane[kto]>0;
        if(p==Proba.Sparing)return sparingi[kto]!=0||sparingiDrugie[kto]!=0;
        return Surowy(kto,p)>0||dni[(int)p*Limit+kto]!=0;
    }
    public bool MaWynik(int kto,Proba p)=>kto>=0&&kto<N&&p>=0&&p<=Proba.Walki&&Udzial(kto,p);
    public bool Wynik(int kto,Proba p,int wartosc,int dzien,int czas=0,bool symulacja=false)
    {
        if(kto<0||kto>=N||dzien<1||dzien>5||p<0||p>=Proba.Sparing||wartosc<0||(wartosc==0&&p!=Proba.LinaPara)||(p==Proba.Drazek&&czas<=0))return false;
        int i=(int)p*Limit+kto,stary=wyniki[i];
        if(Procent(p))wartosc=Math.Min(100,wartosc);
        if(historia==null)historia=new List<Wpis>();
        if(p!=Proba.Worki&&p!=Proba.Technika||wartosc==100&&!historia.Exists(w=>w.dzien==dzien&&w.zawodnik==kto&&w.proba==p&&w.wartosc==100))
            DodajWpis(new Wpis{dzien=dzien,zawodnik=kto,proba=p,wartosc=wartosc,czas=czas,symulacja=symulacja});
        dni[i]|=1<<(dzien-1);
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
    public bool WynikDnia(int kto,Proba p,int dzien,out int wartosc,out int czas)
    {
        wartosc=czas=0;bool jest=false;
        if(historia==null)return false;
        foreach(var w in historia)
        {
            if(w.dzien!=dzien||w.proba!=p)continue;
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
    public string Lider(Proba p,int dzien=0)
    {
        int best=-1,v=0,tm=0,bd=0,wd=0;var rowni=new List<int>();
        for(int i=0;i<N;i++)
        {
            int x=0,t=0,b=0,w=0;bool jest;
            if(dzien>0)jest=WynikDnia(i,p,dzien,out x,out t);
            else {jest=Udzial(i,p);x=Surowy(i,p);t=czasy[i];}
            if(!jest)continue;
            if(p==Proba.Walki&&dzien>0)BilansWalkDnia(i,dzien,out b,out w);
            // The weekly leader uses exactly the same tie-breaks as the table.
            // A selected day uses only bouts recorded on that day.
            int cmp=best<0?1:p==Proba.Walki&&dzien==0?Porownaj(i,best,p):NaCzas(p)?v.CompareTo(x):x.CompareTo(v);
            if(cmp==0&&p==Proba.Drazek)cmp=tm.CompareTo(t);
            if(cmp==0&&p==Proba.Walki&&dzien>0)
            {cmp=b.CompareTo(bd);if(cmp==0)cmp=w.CompareTo(wd);}
            if(cmp>0){best=i;v=x;tm=t;bd=b;wd=w;rowni.Clear();rowni.Add(i);}
            else if(cmp==0)rowni.Add(i);
        }
        if(best<0)return "BRAK UKOŃCZONEJ PRÓBY";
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
        int x=Surowy(i,p);
        if(!Udzial(i,p))return "—";
        if(p==Proba.Walki)return wygrane[i]+"–"+remisy[i]+"–"+przegrane[i]+"   "+x+" pkt";
        if(p==Proba.Drazek)return x+" ×   "+(czasy[i]/100f).ToString("0.00")+" s";
        if(NaCzas(p)||p==Proba.Bieznia)return (x/100f).ToString("0.00")+" s";
        return x+(Procent(p)?"%":p==Proba.Sparing?" pkt":"");
    }
    public int Porownaj(int a,int b,Proba p)
    {
        int x=Surowy(a,p),y=Surowy(b,p);
        if(x!=y)return NaCzas(p)&&x>0&&y>0?y.CompareTo(x):x.CompareTo(y);
        if(p==Proba.Drazek)return czasy[b].CompareTo(czasy[a]);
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
    public void KoniecDnia(int dzien,int zrobione,int mozliwe)
    {
        if(dzien<1||dzien>5||poprzedniDzien>=dzien)return;
        for(int r=0;r<CelSparingow(dzien);r++)ParySparingu(dzien,r,false,-1);
        for(int k=0;k<Termin.Length;k++)if(Termin[k]==dzien)Uzupelnij((Proba)k,dzien);
        for(int i=0;i<N;i++)
        {
            int n=zrobione;
            if(i!=zawodnik)
            {
                n=0;
                for(int j=0;j<mozliwe;j++)if(Los(i,100+dzien,j)<Styl[i,j%3])n++;
            }
            forma[i]+=n;
            zadania[i]+=mozliwe;
            if(zadania[i]>0)wyniki[(int)Proba.Plan*Limit+i]=100*forma[i]/zadania[i];
            DodajWpis(new Wpis{dzien=dzien,zawodnik=i,proba=Proba.Plan,wartosc=mozliwe>0?100*n/mozliwe:0,symulacja=i!=zawodnik});
        }
        poprzedniDzien=dzien;
    }
    public bool Sparing(int dzien,int wynik,int numer=-1,int rundyA=-1,int rundyB=-1)
    {
        int n=SparingiDzis(zawodnik,dzien);
        if(numer<0)numer=n;
        if(dzien<1||dzien>5||wynik< -1||wynik>1||dzien<=poprzedniDzien||numer!=n||n>=CelSparingow(dzien)||
            SparingiDzis(partner,dzien)!=n)return false;
        ParySparingu(dzien,n,true,wynik,rundyA,rundyB);
        return true;
    }
    void ParySparingu(int dzien,int numer,bool gra,int wynik,int rundyA=-1,int rundyB=-1)
    {
        int mask=1<<(dzien-1);
        int[] rundy=numer==0?sparingi:sparingiDrugie;
        if((rundy[zawodnik]&mask)!=0)return;
        void Para(int a,int b,int rezultat)
        {
            rundy[a]|=mask;rundy[b]|=mask;
            wyniki[(int)Proba.Sparing*Limit+a]+=rezultat<0?1:rezultat==0?3:0;
            wyniki[(int)Proba.Sparing*Limit+b]+=rezultat<0?1:rezultat==1?3:0;
            bool symulacja=a!=zawodnik&&b!=zawodnik;
            int x=symulacja?(rezultat<0?1:rezultat==0?2:Los(a,b,600+dzien+numer)%2):rundyA;
            int y=symulacja?(rezultat<0?1:rezultat==1?2:Los(b,a,600+dzien+numer)%2):rundyB;
            DodajWpis(new Wpis{dzien=dzien,zawodnik=a,partner=b,proba=Proba.Sparing,runda=numer+1,
                wynik=rezultat,wartosc=rezultat<0?1:rezultat==0?3:0,czas=rezultat<0?1:rezultat==1?3:0,
                rundyA=x,rundyB=y,symulacja=symulacja});
        }
        if(gra)Para(zawodnik,partner,wynik);
        int lewy=-1;
        for(int j=0;j<N;j++)
        {
            int i=(j+dzien+numer*3)%N;
            if(i==zawodnik||(rundy[i]&mask)!=0)continue;
            if(lewy<0){lewy=i;continue;}
            int diff=Styl[lewy,1]-Styl[i,1]+Los(lewy,i,450+dzien+31*numer)-50;
            Para(lewy,i,Math.Abs(diff)<4?-1:diff>0?0:1);
            lewy=-1;
        }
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
    // Circle schedule. One real bout and N/2 - 1 simulated bouts per round.
    // NPC results are committed only when the player's match was completed.
    public bool Runda(int dzien,int przeciwnik,int a,int b)
    {
        if(dzien<6||dzien>7||DzisKoniec(dzien)||przeciwnik!=Nastepny||mecze[zawodnik*Limit+przeciwnik]!=0||
           Math.Min(a,b)<0||Math.Max(a,b)>2||a+b>3)return false;
        ZapiszPare(zawodnik,przeciwnik,a,b,dzien);
        for(int j=1;j<N/2;j++)
        {
            int l=(zawodnik+1+(rozegrane+j)%(N-1))%N;
            int r=(zawodnik+1+(rozegrane-j+N-1)%(N-1))%N;
            int x=0,y=0;
            for(int q=0;q<3&&x<2&&y<2;q++)
            {
                int roznica=Styl[l,q]-Styl[r,q]+forma[l]-forma[r]+Los(l,r,q)-50;
                if(roznica>3)x++;else if(roznica< -3)y++;
            }
            ZapiszPare(l,r,x,y,dzien);
        }
        rozegrane++;return true;
    }
}
