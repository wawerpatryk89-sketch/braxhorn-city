using System;

// Positions and speeds are in source metres. Only the scene adapter applies K.
// Arc length is measured on the exact polygon used to build the tartan.
public sealed class BraxObozTorBiegu
{
    public const int Pasy=4;
    public readonly bool Sprint;
    public readonly double Dystans, Szerokosc;
    readonly double[,] x,z,droga;
    readonly int n;
    public readonly struct Punkt
    {
        public readonly double X,Z,Kat;
        public Punkt(double x,double z,double kat){X=x;Z=z;Kat=kat;}
    }

    public BraxObozTorBiegu(bool sprint,double a,double b,double srodekZ,double pas,int odcinki)
    {
        Sprint=sprint;Szerokosc=pas;n=sprint?1:odcinki;
        if(pas<=0 || b<=0 || (!sprint && (n<16 || a<=0)))throw new ArgumentException("Wymiary toru");
        x=new double[Pasy,n+1];z=new double[Pasy,n+1];droga=new double[Pasy,n+1];
        for(int p=0;p<Pasy;p++)
        for(int i=0;i<=n;i++)
        {
            double r=(p+.5)*pas,t=i*2*Math.PI/n;
            x[p,i]=sprint?a+r-Pasy*pas*.5:(a+r)*Math.Cos(t);
            z[p,i]=srodekZ+(sprint?(i-.5)*b:(b+r)*Math.Sin(t));
            if(i==0)continue;
            double dx=x[p,i]-x[p,i-1], dz=z[p,i]-z[p,i-1];
            droga[p,i]=droga[p,i-1]+Math.Sqrt(dx*dx+dz*dz);
        }
        Dystans=droga[0,n];
    }
    public double Wyrownanie(int pas)=>droga[pas,n]-Dystans;
    public Punkt Pozycja(int pas,double metry)
    {
        return NaPasie(pas,Wyrownanie(pas)+Math.Max(0,Math.Min(Dystans,metry)));
    }
    // All lanes meet the same finish line, even though their starts are staggered.
    public Punkt PoMecie(int pas,double metry)
    {
        if(Sprint)return Pozycja(pas,Dystans);
        return NaPasie(pas,Math.Max(0,Math.Min(metry,droga[pas,n])));
    }
    Punkt NaPasie(int pas,double s)
    {
        int lo=0,hi=n;
        while(hi-lo>1){int k=(lo+hi)/2;if(droga[pas,k]<s)lo=k;else hi=k;}
        double f=(s-droga[pas,lo])/(droga[pas,hi]-droga[pas,lo]);
        double X=x[pas,lo]+(x[pas,hi]-x[pas,lo])*f;
        double Z=z[pas,lo]+(z[pas,hi]-z[pas,lo])*f;
        // Smooth the tangent through vertices without rounding off the racing line.
        if(Sprint)return new Punkt(X,Z,0);
        int w=lo==0?n-1:lo-1, e=hi==n?1:hi+1;
        double tx=(x[pas,hi]-x[pas,w])*(1-f)+(x[pas,e]-x[pas,lo])*f;
        double tz=(z[pas,hi]-z[pas,w])*(1-f)+(z[pas,e]-z[pas,lo])*f;
        return new Punkt(X,Z,Math.Atan2(tx,tz)*180/Math.PI);
    }
}

public sealed class BraxObozProbaBiegowa
{
    public sealed class Biegacz
    {
        public readonly int Uczestnik,Pas;
        public double Metry, Predkosc, Rezerwa=1, Meta=-1, Reakcja=-1;
        public bool Wyczerpany,WynikZapisany;
        public double PredkoscNaMecie;
        // Presentation only. The stopwatch and measured distance stay locked.
        public double Wyhamuj(double odMety,out double predkosc)
        {
            const double hamowanie=3.2;
            double t=Math.Max(0,Math.Min(odMety,PredkoscNaMecie/hamowanie));
            predkosc=Math.Max(0,PredkoscNaMecie-hamowanie*t);
            return t*(PredkoscNaMecie+predkosc)*.5;
        }
        public int Forma=90;
        public Biegacz(int uczestnik=-1,int pas=0){Uczestnik=uczestnik;Pas=pas;}
    }
    public readonly Biegacz[] Starterzy;
    public readonly int IndeksGracza;
    public bool MaGracza=>IndeksGracza>=0;
    public Biegacz Gracz=>Starterzy[Math.Max(0,IndeksGracza)];
    public Biegacz Rywal=>Starterzy[1];
    public readonly BraxObozTorBiegu Tor;
    public double Czas {get;private set;}
    // The light and the audible signal use the same clock as the first legal step.
    public int FazaStartu=>Czas>=-1e-8?0:Math.Min(3,(int)Math.Ceiling(-Czas-1e-8));
    double stabilnie;
    public bool NaLinii(int ustawieni,double dt)
    {
        if(ustawieni!=Starterzy.Length){stabilnie=0;return false;}
        stabilnie+=Math.Max(0,Math.Min(dt,.1));
        return stabilnie>=.55-1e-8;
    }
    public bool Falstart {get;private set;}
    public bool Naprzemiennie=>!Tor.Sprint;
    public int PoprawneKroki=>rytm.Kroki;
    public int NastepnaStrona=>rytm.NastepnaStrona;
    public bool Koniec
    {
        get {foreach(var b in Starterzy)if(b.Meta<0)return false;return true;}
    }
    public bool Limit=>Czas>(Tor.Sprint?50:210) && !Koniec;
    public const double Krok=1.0/120, MinimalnyOdstep=BraxObozRytmKrokow.MinimalnyOdstep;
    double reszta;
    readonly BraxObozRytmKrokow rytm=new BraxObozRytmKrokow();
    public int FormaRywala {get=>Rywal.Forma;set=>Rywal.Forma=value;}
    public double RytmNaSekunde=>rytm.Tempo(Czas);
    public static double WynikAI(BraxObozTorBiegu tor,int forma)
    {
        var p=new BraxObozProbaBiegowa(tor,3){FormaRywala=forma};
        while(p.Rywal.Meta<0 && !p.Limit)p.Aktualizuj(.25,0);
        return p.Rywal.Meta;
    }
    public BraxObozProbaBiegowa(BraxObozTorBiegu tor,double oczekiwanie,int[] uczestnicy=null,int[] pasy=null,int indeksGracza=0)
    {
        Tor=tor??throw new ArgumentNullException(nameof(tor));
        int count=uczestnicy==null?(tor.Sprint?2:BraxObozTorBiegu.Pasy):uczestnicy.Length;
        if(count<2||count>BraxObozTorBiegu.Pasy)throw new ArgumentException("Liczba starterów musi odpowiadać istniejącym pasom");
        if(indeksGracza < -1 || indeksGracza>=count)throw new ArgumentOutOfRangeException(nameof(indeksGracza));
        if(pasy!=null&&pasy.Length!=count)throw new ArgumentException("Każdy starter wymaga własnego pasa");
        IndeksGracza=indeksGracza;
        Starterzy=new Biegacz[count];
        for(int i=0;i<count;i++)
        {
            if(uczestnicy!=null)
                for(int j=0;j<i;j++)if(uczestnicy[j]==uczestnicy[i])throw new ArgumentException("Powtórzony starter");
            int pas=pasy==null?i:pasy[i];
            if(pas<0||pas>=BraxObozTorBiegu.Pasy)throw new ArgumentOutOfRangeException(nameof(pasy));
            for(int j=0;j<i;j++)if(Starterzy[j].Pas==pas)throw new ArgumentException("Powtórzony pas");
            Starterzy[i]=new Biegacz(uczestnicy==null?-1:uczestnicy[i],pas);
        }
        Czas=-Math.Max(2.5,oczekiwanie);
    }
    // Called only on a fresh press/release click or KeyDown, never while held.
    // Repeating one side does not refresh cadence or change the required side.
    public bool Impuls(int strona)
    {
        if(!MaGracza||!Naprzemiennie||strona<0||strona>1||Gracz.Meta>=0||Koniec||Limit)return false;
        if(Czas< -1e-8)
        {
            if(Czas>=-1.25)Falstart=true;
            return false;
        }
        if(Czas<(Falstart?.65:0)-1e-8)return false;
        return rytm.Nacisnij(strona,Czas);
    }
    public void WyzerujRytm()=>rytm.WyczyscRytm();
    public void Aktualizuj(double dt,double wychylenie)
    {
        if(!(dt>0)||double.IsNaN(wychylenie)||Koniec||Limit)return;
        reszta+=Math.Min(.25,dt);
        double joystick=Math.Max(0,Math.Min(1,(wychylenie-.10)/.90));
        while(reszta+1e-10>=Krok && !Koniec && !Limit)
        {
            reszta-=Krok;
            if(MaGracza&&!Naprzemiennie&&Czas>=-1.25&&Czas< -1e-8&&joystick>.18)Falstart=true;
            if(Czas>=-1e-8)
            {
                double rytm=RytmNaSekunde;
                double gaz=Naprzemiennie?(rytm>0?Math.Min(1,.18+.18*rytm):0):joystick;
                if(MaGracza)Biegnij(Gracz,Czas<(Falstart?.65:0)-1e-8?0:gaz);
                for(int i=0;i<Starterzy.Length;i++)
                {
                    if(i==IndeksGracza)continue;
                    var rywal=Starterzy[i];double zostalo=Tor.Dystans-rywal.Metry;
                    double tempo=Tor.Sprint?.98:zostalo<79?.97:.82+.017*Math.Sin(Czas*.31+i*.7);
                    double roznica=(rywal.Forma-90)*.003;
                    Biegnij(rywal,Czas<.245-roznica+(i-1)*.018?0:Math.Min(1,tempo+roznica));
                }
            }
            Czas+=Krok;
        }
    }
    void Biegnij(Biegacz b,double gaz)
    {
        if(b.Meta>=0)return;
        if(gaz>.02&&b.Reakcja<0)b.Reakcja=Math.Max(0,Czas);
        if(Tor.Sprint)
        {
            double koszt=Math.Max(0,gaz-.8)*.29;
            double odpoczynek=Math.Max(0,.78-gaz)*.15;
            b.Rezerwa=Math.Max(0,Math.Min(1,b.Rezerwa+(odpoczynek-koszt)*Krok));
            if(b.Rezerwa<=0)b.Wyczerpany=true;
            if(b.Rezerwa>=.18)b.Wyczerpany=false;
        }
        // The oval is a cadence task. Faster correct alternation always raises
        // target speed; no hidden 82% throttle or exhaustion penalty reverses it.
        double cel=6.4*Math.Min(gaz,b.Wyczerpany?.57:1);
        double stara=b.Predkosc;
        b.Predkosc+=Math.Max(-7.2*Krok,Math.Min(cel-stara,5.4*Krok));
        double ds=(b.Predkosc+stara)*.5*Krok;
        if(b.Metry+ds>=Tor.Dystans&&ds>0)
        {
            b.Meta=Czas+Krok*(Tor.Dystans-b.Metry)/ds;
            b.PredkoscNaMecie=stara+(b.Predkosc-stara)*(Tor.Dystans-b.Metry)/ds;
            b.Metry=Tor.Dystans;b.Predkosc=0;
        }
        else b.Metry+=ds;
    }
}
