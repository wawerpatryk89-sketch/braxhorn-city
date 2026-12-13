using System;

// Serialized with the day and the medals in a single PlayerPrefs record.
// Each athlete has one stable slot. Staff and outfit variants have no slots.
[Serializable]
public sealed class BraxLigaTabela
{
    public static readonly string[] Id={"BRAX","NYXA","VEXA","KROV","BEAR","NINA","DANNY","BOSS"};
    public static readonly string[] Imiona={"BRAX","NYXA","VEXA","KROV","MIŚ","NINA","DANNY","BOSS"};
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
    public int[] zadania=new int[Limit], sparingi=new int[Limit];
    public int[] forma=new int[Limit];
    public int poprzedniDzien;
    public int N=>Id.Length;
    public int LiczbaWalk=>N-1;
    public int LimitDnia(int dzien)=>dzien<6?0:dzien==6?N/2:LiczbaWalk;
    public bool DzisKoniec(int dzien)=>rozegrane>=LimitDnia(dzien);
    public int Nastepny=>rozegrane>=LiczbaWalk?-1:(zawodnik+1+rozegrane)%N;
    public bool Poprawna=>zawodnik>=0&&zawodnik<N&&partner>=0&&partner<N&&zawodnik!=partner&&
        rozegrane>=0&&rozegrane<=LiczbaWalk&&wyniki?.Length==Nazwy.Length*Limit&&dni?.Length==wyniki.Length&&
        czasy?.Length==Limit&&mecze?.Length==Limit*Limit&&wygrane?.Length==Limit&&remisy?.Length==Limit&&
        przegrane?.Length==Limit&&bilans?.Length==Limit&&zadania?.Length==Limit&&sparingi?.Length==Limit&&forma?.Length==Limit;
    public int Surowy(int kto,Proba p)=>wyniki[(int)p*Limit+kto];
    public static bool NaCzas(Proba p)=>p==Proba.Sprint||p==Proba.Petla||p==Proba.Lina;
    public static bool Procent(Proba p)=>p==Proba.Tarcze||p==Proba.Uniki||p==Proba.Worki||p==Proba.Technika||
        (p>=Proba.Opona&&p<=Proba.Rozgrzewka)||p==Proba.Plan;
    bool Udzial(int kto,Proba p)
    {
        if(p==Proba.Walki)return wygrane[kto]+remisy[kto]+przegrane[kto]>0;
        if(p==Proba.Sparing)return sparingi[kto]!=0;
        return Surowy(kto,p)>0||dni[(int)p*Limit+kto]!=0;
    }
    public bool Wynik(int kto,Proba p,int wartosc,int dzien,int czas=0)
    {
        if(kto<0||kto>=N||dzien<1||dzien>5||p<0||p>=Proba.Sparing||wartosc<0||(wartosc==0&&p!=Proba.LinaPara)||(p==Proba.Drazek&&czas<=0))return false;
        int i=(int)p*Limit+kto,stary=wyniki[i];
        if(Procent(p))wartosc=Math.Min(100,wartosc);
        dni[i]|=1<<(dzien-1);
        if(stary>0 && (NaCzas(p)?stary<=wartosc:stary>=wartosc) &&
            !(p==Proba.Drazek&&stary==wartosc&&czas>0&&czas<czasy[kto]))return false;
        if(p==Proba.Drazek)czasy[kto]=czas;
        wyniki[i]=wartosc;
        return true;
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
    static readonly int[,] Styl={{79,81,92},{92,90,72},{94,85,73},{81,84,90},{70,76,97},{93,94,68},{88,89,81},{72,77,94}};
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
                Wynik(lewy,p,wynik,dzien);Wynik(i,p,100-wynik,dzien);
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
            Wynik(i,p,v,dzien,t);
        }
    }
    public void KoniecDnia(int dzien,int zrobione,int mozliwe)
    {
        if(dzien<1||dzien>5||poprzedniDzien>=dzien)return;
        if(dzien==2||dzien==4)ParySparingu(dzien,false,-1);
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
        }
        poprzedniDzien=dzien;
    }
    public void Sparing(int dzien,int wynik)
    {
        if((dzien!=2&&dzien!=4)||wynik< -1||wynik>1||dzien<=poprzedniDzien)return;
        ParySparingu(dzien,true,wynik);
    }
    void ParySparingu(int dzien,bool gra,int wynik)
    {
        int mask=1<<(dzien-1);
        if((sparingi[zawodnik]&mask)!=0)return;
        void Para(int a,int b,int rezultat)
        {
            sparingi[a]|=mask;sparingi[b]|=mask;
            wyniki[(int)Proba.Sparing*Limit+a]+=rezultat<0?1:rezultat==0?3:0;
            wyniki[(int)Proba.Sparing*Limit+b]+=rezultat<0?1:rezultat==1?3:0;
        }
        if(gra)Para(zawodnik,partner,wynik);
        int lewy=-1;
        for(int j=0;j<N;j++)
        {
            int i=(j+dzien)%N;
            if(i==zawodnik||(sparingi[i]&mask)!=0)continue;
            if(lewy<0){lewy=i;continue;}
            int diff=Styl[lewy,1]-Styl[i,1]+Los(lewy,i,450+dzien)-50;
            Para(lewy,i,Math.Abs(diff)<4?-1:diff>0?0:1);
            lewy=-1;
        }
    }
    void ZapiszPare(int a,int b,int x,int y)
    {
        int s=x.CompareTo(y);
        mecze[a*Limit+b]=2+s;mecze[b*Limit+a]=2-s;
        bilans[a]+=x-y;bilans[b]+=y-x;
        if(s==0){remisy[a]++;remisy[b]++;}
        else {wygrane[s>0?a:b]++;przegrane[s>0?b:a]++;}
        foreach(int i in new[]{a,b})wyniki[(int)Proba.Walki*Limit+i]=3*wygrane[i]+remisy[i];
    }
    // Circle schedule. One real bout and N/2 - 1 simulated bouts per round.
    // NPC results are committed only when the player's match was completed.
    public bool Runda(int dzien,int przeciwnik,int a,int b)
    {
        if(dzien<6||dzien>7||DzisKoniec(dzien)||przeciwnik!=Nastepny||mecze[zawodnik*Limit+przeciwnik]!=0||
           Math.Min(a,b)<0||Math.Max(a,b)>2||a+b>3)return false;
        ZapiszPare(zawodnik,przeciwnik,a,b);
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
            ZapiszPare(l,r,x,y);
        }
        rozegrane++;return true;
    }
}
