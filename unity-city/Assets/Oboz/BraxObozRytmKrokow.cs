using System;

// Pure edge-driven cadence, shared by the oval and the treadmill. The caller
// supplies its simulation clock, so pausing never ages or generates a step.
public sealed class BraxObozRytmKrokow
{
    public const double MinimalnyOdstep=.12;
    readonly double[] odstepy=new double[6];
    readonly double rytmPoczatkowy;
    double ostatni=double.NaN;
    int strona=-1,ile,nastepny;
    public int Kroki {get;private set;}
    public int NastepnaStrona=>strona<0?0:1-strona;
    public BraxObozRytmKrokow(double poczatek=2)
    {rytmPoczatkowy=Math.Max(.5,Math.Min(5,poczatek));}
    double Zmierzony
    {
        get
        {
            double suma=0;for(int i=0;i<ile;i++)suma+=odstepy[i];
            return ile>0?ile/suma:rytmPoczatkowy;
        }
    }
    public double Tempo(double czas)
    {
        if(double.IsNaN(ostatni)||double.IsNaN(czas)||double.IsInfinity(czas))return 0;
        double tempo=Zmierzony;
        // Slow walking gets a longer inter-step window; the same tolerance
        // cannot require two taps per second just to remain walking.
        double okno=Math.Max(.65,1.35/tempo);
        double cisza=Math.Max(0,czas-ostatni-okno);
        return tempo*Math.Max(0,1-cisza/Math.Max(.65,okno*.65));
    }
    public bool Nacisnij(int noga,double czas)
    {
        if(noga!=NastepnaStrona||noga<0||noga>1||double.IsNaN(czas)||double.IsInfinity(czas))return false;
        if(!double.IsNaN(ostatni))
        {
            double odstep=czas-ostatni;
            if(odstep<MinimalnyOdstep-1e-8)return false;
            if(odstep>Math.Max(1.3,2.5/Zmierzony)){ile=nastepny=0;}
            else
            {
                odstepy[nastepny]=odstep;nastepny=(nastepny+1)%odstepy.Length;
                ile=Math.Min(ile+1,odstepy.Length);
            }
        }
        ostatni=czas;strona=noga;Kroki++;return true;
    }
    public void WyczyscRytm(){ostatni=double.NaN;strona=-1;ile=nastepny=0;}
    public void Reset(){WyczyscRytm();Kroki=0;}
    public static double PredkoscBiezni(double tempo,double progChodu,double maksimum)
    {
        if(!(maksimum>0)||!(tempo>0))return 0;
        double prog=Math.Min(maksimum,Math.Max(.05,progChodu));
        return tempo<=2.2?prog*tempo/2.2:
            prog+(maksimum-prog)*Math.Min(1,(tempo-2.2)/2.3);
    }
    public static double TempoBiezni(double predkosc,double progChodu,double maksimum)
    {
        if(!(maksimum>0)||!(predkosc>0))return 0;
        double prog=Math.Min(maksimum,Math.Max(.05,progChodu));
        return predkosc<=prog?2.2*predkosc/prog:
            2.2+2.3*Math.Min(1,(predkosc-prog)/Math.Max(.001,maksimum-prog));
    }
}
