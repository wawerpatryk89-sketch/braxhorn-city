using System;
using System.Collections.Generic;
using P=BraxLigaTabela.Proba;

// Pure view of the saved camp journal. Rendering never creates a score.
public static class BraxObozWidokTablicy
{
    public const int Wiersze=10, Kategorie=30;
    public sealed class Widok
    {
        public readonly string[,] pola=new string[Wiersze,5];
        public readonly int[] uczestnicy=new int[Wiersze];
        public string zasob,tytul,liderDnia,liderTygodnia;
        public int kolumny,strony=1,strona;
        public bool symulacja;
        public Widok(){for(int i=0;i<Wiersze;i++){uczestnicy[i]=-1;for(int j=0;j<5;j++)pola[i,j]="";}}
    }
    public static bool Pary(int kategoria)=>kategoria>=BraxLigaTabela.Nazwy.Length;
    public static BraxLigaTabela.Proba Proba(int kategoria)=>kategoria==28?BraxLigaTabela.Proba.Sparing:
        kategoria==29?BraxLigaTabela.Proba.Walki:(BraxLigaTabela.Proba)Math.Max(0,Math.Min(27,kategoria));
    // Only completed, recorded attempts qualify. An empty page in a manual
    // archive remains accessible, but is never part of the evening programme.
    public static bool MaDane(BraxLigaTabela t,int kategoria,int dzien)
    {
        if(t?.historia==null||dzien<1||dzien>7||kategoria<0||kategoria>=Kategorie)return false;
        var p=Proba(kategoria);
        foreach(var w in t.historia)
        {
            if(w==null||w.dzien!=dzien||w.proba!=p||w.zawodnik<0||w.zawodnik>=t.N)continue;
            if((p==P.Sparing||p==P.Walki)&&(w.partner<0||w.partner>=t.N||w.partner==w.zawodnik))continue;
            return true;
        }
        return false;
    }
    public static int[] KategorieDnia(BraxLigaTabela t,int dzien)
    {
        var lista=new List<int>();
        for(int k=0;k<BraxLigaTabela.Nazwy.Length;k++)if(MaDane(t,k,dzien))lista.Add(k);
        return lista.ToArray();
    }
    // The league awards points for weekly places, never for a sum invented
    // by the display. The separate lap column comes from this day's journal.
    public static Widok Generalna(BraxLigaTabela t,int dzien)
    {
        if(t==null)throw new ArgumentNullException(nameof(t));
        if(dzien<1||dzien>7)throw new ArgumentOutOfRangeException(nameof(dzien));
        var v=new Widok{kolumny=4,zasob="Generalna",tytul="KLASYFIKACJA TYGODNIA",
            liderDnia=t.Lider(P.Petla,dzien),liderTygodnia=t.Lider(P.Petla)};
        var miejsca=new int[t.N];var kolejnosc=new int[t.N];
        for(int i=0;i<t.N;i++){kolejnosc[i]=i;miejsca[i]=t.Generalna(i);}
        Array.Sort(kolejnosc,(a,b)=>miejsca[a]!=miejsca[b]?miejsca[a].CompareTo(miejsca[b]):a.CompareTo(b));
        for(int r=0;r<t.N;r++)
        {
            int i=kolejnosc[r];v.uczestnicy[r]=i;
            bool sym=false,symBieg=false,sklasyfikowany=false;
            for(int k=0;k<BraxLigaTabela.Nazwy.Length&&!sklasyfikowany;k++)sklasyfikowany=t.MaWynik(i,(P)k);
            if(t.historia!=null)foreach(var w in t.historia)
            {
                if(!w.symulacja||(w.zawodnik!=i&&w.partner!=i))continue;
                sym=true;if(w.proba==P.Petla&&w.dzien==dzien)symBieg=true;
            }
            v.symulacja|=sym;
            v.pola[r,0]=sklasyfikowany?miejsca[i].ToString():"—";
            v.pola[r,1]=t.Imie(i);
            v.pola[r,2]=t.WynikDnia(i,P.Petla,dzien,out int x,out int czas)?t.Formatuj(P.Petla,x,czas)+(symBieg?" *":""):"—";
            v.pola[r,3]=sklasyfikowany?t.Suma(i)+" pkt"+(sym?" *":""):"—";
        }
        return v;
    }
    public static Widok Czytaj(BraxLigaTabela t,int kategoria,int dzien,int strona=0,bool miejscaDnia=false)
    {
        if(t==null)throw new ArgumentNullException(nameof(t));
        if(kategoria<0||kategoria>=Kategorie)throw new ArgumentOutOfRangeException(nameof(kategoria));
        if(dzien<0||dzien>7)throw new ArgumentOutOfRangeException(nameof(dzien));
        var p=Proba(kategoria);bool pary=Pary(kategoria);
        var v=new Widok{kolumny=pary?5:4,zasob=pary?(kategoria==28?"SparingPary":"TurniejPary"):p.ToString(),
            tytul=BraxLigaTabela.Nazwy[(int)p]+(pary?" · PARY":""),
            liderDnia=dzien>0?t.Lider(p,dzien):"CAŁY TYDZIEŃ",liderTygodnia=t.Lider(p)};
        if(pary)
        {
            var wpisy=new List<BraxLigaTabela.Wpis>();
            if(t.historia!=null)foreach(var w in t.historia)
                if(w.proba==p&&w.partner>=0&&w.partner<t.N&&w.zawodnik>=0&&w.zawodnik<t.N&&(dzien==0||w.dzien==dzien))wpisy.Add(w);
            // Chronological pages retain the order in which the saved bouts ended.
            wpisy.Sort((a,b)=>a.numer.CompareTo(b.numer));
            v.strony=Math.Max(1,(wpisy.Count+Wiersze-1)/Wiersze);v.strona=Math.Max(0,Math.Min(v.strony-1,strona));
            for(int i=0;i<Wiersze&&v.strona*Wiersze+i<wpisy.Count;i++)
            {
                var w=wpisy[v.strona*Wiersze+i];v.uczestnicy[i]=w.zawodnik;v.symulacja|=w.symulacja;
                v.pola[i,0]=w.dzien+" / "+Math.Max(1,w.runda);
                v.pola[i,1]=t.Imie(w.zawodnik);v.pola[i,2]=t.Imie(w.partner);
                v.pola[i,3]=w.rundyA>=0&&w.rundyB>=0?w.rundyA+":"+w.rundyB:"";
                v.pola[i,4]=(w.wynik<0?"REMIS":t.Imie(w.wynik==0?w.zawodnik:w.partner))+(w.symulacja?" *":"");
            }
            return v;
        }
        var dzienne=miejscaDnia&&dzien>0?t.MiejscaDnia(p,dzien):null;
        var order=new int[t.N];for(int i=0;i<t.N;i++)order[i]=i;
        Array.Sort(order,(a,b)=>{
            if(dzienne!=null)
            {
                int ra=dzienne[a]==0?int.MaxValue:dzienne[a],rb=dzienne[b]==0?int.MaxValue:dzienne[b];
                return ra!=rb?ra.CompareTo(rb):a.CompareTo(b);
            }
            bool ma=t.MaWynik(a,p),mb=t.MaWynik(b,p);
            if(ma!=mb)return ma?-1:1;
            int cmp=ma?t.Porownaj(b,a,p):0;return cmp!=0?cmp:a.CompareTo(b);
        });
        for(int r=0;r<Math.Min(Wiersze,t.N);r++)
        {
            int i=order[r];v.uczestnicy[r]=i;
            bool tydzien=t.MaWynik(i,p),dzienMa=t.WynikDnia(i,p,dzien,out int x,out int czas);
            v.pola[r,0]=dzienne!=null?(dzienMa?dzienne[i].ToString():"—"):tydzien?t.Miejsce(i,p).ToString():"";
            v.pola[r,1]=t.Imie(i);
            v.pola[r,2]=dzienMa?t.Formatuj(p,x,czas):dzienne!=null?"—":"";
            v.pola[r,3]=tydzien?t.Opis(i,p):dzienne!=null?"—":"";
            if(t.historia==null)continue;
            bool symDzien=false,symTydzien=false;
            foreach(var w in t.historia)
            {
                if(w.proba!=p||(w.zawodnik!=i&&w.partner!=i)||!w.symulacja)continue;
                symTydzien=true;if(w.dzien==dzien)symDzien=true;
            }
            if(symDzien&&dzienMa)v.pola[r,2]+=" *";
            if(symTydzien&&tydzien)v.pola[r,3]+=" *";
            v.symulacja|=symTydzien;
        }
        return v;
    }
}
