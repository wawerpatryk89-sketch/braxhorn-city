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
        double s=Wyrownanie(pas)+Math.Max(0,Math.Min(Dystans,metry));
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
        public double Metry, Predkosc, Rezerwa=1, Meta=-1, Reakcja=-1;
        public bool Wyczerpany;
    }
    public readonly Biegacz Gracz=new Biegacz(), Rywal=new Biegacz();
    public readonly BraxObozTorBiegu Tor;
    public double Czas {get;private set;}
    public bool Falstart {get;private set;}
    public bool Koniec=>Gracz.Meta>=0 && Rywal.Meta>=0;
    public bool Limit=>Czas>(Tor.Sprint?50:210) && !Koniec;
    public const double Krok=1.0/120;
    double reszta;
    public int FormaRywala=90;
    public static double WynikAI(BraxObozTorBiegu tor,int forma)
    {
        var p=new BraxObozProbaBiegowa(tor,3){FormaRywala=forma};
        while(p.Rywal.Meta<0 && !p.Limit)p.Aktualizuj(.25,0);
        return p.Rywal.Meta;
    }
    public BraxObozProbaBiegowa(BraxObozTorBiegu tor,double oczekiwanie)
    {Tor=tor;Czas=-Math.Max(2.5,oczekiwanie);}
    public void Aktualizuj(double dt,double wychylenie)
    {
        if(!(dt>0)||double.IsNaN(wychylenie)||Koniec||Limit)return;
        reszta+=Math.Min(.25,dt);
        double gaz=Math.Max(0,Math.Min(1,(wychylenie-.10)/.90));
        while(reszta+1e-10>=Krok && !Koniec && !Limit)
        {
            reszta-=Krok;
            if(Czas>=-1.25 && Czas< -1e-8 && gaz>.18)Falstart=true;
            if(Czas>=-1e-8)
            {
                Biegnij(Gracz,Czas<(Falstart ? .65:0)-1e-8?0:gaz);
                double zostalo=Tor.Dystans-Rywal.Metry;
                double tempo=Tor.Sprint ? .98:(zostalo<79 ? .99:Rywal.Metry<26 ? .89:.759+.023*Math.Sin(Czas*.31));
                double roznica=(FormaRywala-90)*.003;
                Biegnij(Rywal,Czas<.245-roznica?0:Math.Min(1,tempo+roznica));
            }
            Czas+=Krok;
        }
    }
    void Biegnij(Biegacz b,double gaz)
    {
        if(b.Meta>=0)return;
        if(gaz>.02 && b.Reakcja<0)b.Reakcja=Math.Max(0,Czas);
        // A full sprint is sustainable on the straight. The oval rewards
        // steady running, recovery and saving a final acceleration.
        double koszt=Math.Max(0,gaz-.8)*.29;
        double odpoczynek=Math.Max(0,.78-gaz)*.15;
        b.Rezerwa=Math.Max(0,Math.Min(1,b.Rezerwa+(odpoczynek-koszt)*Krok));
        if(b.Rezerwa<=0)b.Wyczerpany=true;
        if(b.Rezerwa>=.18)b.Wyczerpany=false;
        double cel=6.4*Math.Min(gaz,b.Wyczerpany ? .57:1);
        double stara=b.Predkosc;
        b.Predkosc+=Math.Max(-7.2*Krok,Math.Min(cel-stara,5.4*Krok));
        double ds=(b.Predkosc+stara)*.5*Krok;
        if(b.Metry+ds>=Tor.Dystans && ds>0)
        {
            b.Meta=Czas+Krok*(Tor.Dystans-b.Metry)/ds;
            b.Metry=Tor.Dystans;b.Predkosc=0;
        }
        else b.Metry+=ds;
    }
}
