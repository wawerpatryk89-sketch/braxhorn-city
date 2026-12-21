using System;
using System.IO;

namespace Braxhorn.R1.Zuzel
{
 // Rzut przodu opony na wspólną linię odniesienia toru ze sceny R1.
 // Metry liczone po torze odniesienia, nie przebieg licznika danego motocykla.
 public sealed class R1Tor
 {
    const int Count=720;
    readonly double[] c=new double[Count*10];
    readonly double[] prev=new double[4], progress=new double[4];
    readonly double zero;
    public double Dlugosc {get;private set;}
    public R1Tor(byte[] profile,double startY)
    {
        if(profile==null || profile.Length!=c.Length*8)throw new InvalidDataException("Nieprawidłowy profil łuków.");
        using(var r=new BinaryReader(new MemoryStream(profile)))
          for(int i=0;i<c.Length;i++)c[i]=r.ReadDouble();
        Dlugosc=c[c.Length-9];if(Dlugosc<300 || Dlugosc>370)throw new InvalidDataException();
        zero=Project(-36.65316,startY);Reset();
    }
    public void Reset(){for(int i=0;i<4;i++){prev[i]=zero;progress[i]=0;}}
    static void Cubic(double[] p,int k,double u,out double v,out double dv,out double ddv)
    {
        double a=p[k+3],b=p[k+2],c1=p[k+1];v=p[k]+u*(c1+u*(b+u*a));
        dv=c1+u*(2*b+u*3*a);ddv=2*b+6*a*u;
    }
    double Wrap(double s){s%=Dlugosc;if(s<0)s+=Dlugosc;return s>=Dlugosc?0:s;}
    double Project(double x,double y)
    {
        int i=0;double low=double.PositiveInfinity;
        for(int j=0;j<Count*10;j+=10){
            double a=c[j+2]-x,b=c[j+6]-y,dist=a*a+b*b;
            if(dist<low){low=dist;i=j;}
        }
        double s=c[i];
        for(int iter=0;iter<4;iter++){
            while(s<c[i]) i=(i+c.Length-10)%c.Length;
            while(s>=c[i+1])i=(i+10)%c.Length;
            double px,py,dx,dy,ax,ay;
            Cubic(c,i+2,s-c[i],out px,out dx,out ax);Cubic(c,i+6,s-c[i],out py,out dy,out ay);
            px-=x;py-=y;
            double h=dx*dx+dy*dy+px*ax+py*ay;if(h<.05)break;
            double ds=(px*dx+py*dy)/h;ds=Math.Max(-1.2,Math.Min(1.2,ds));
            s=Wrap(s-ds);if(Math.Abs(ds)<1e-8)break;
        }
        return s;
    }
    // Używaj dopiero od startu. Cofanie oraz powrót przez linię nie dopisują okrążenia.
    // Przy teleportacji lub restarcie zażądaj ponownego ustawienia czwórki pod taśmą.
    public bool Probka(int i,double x,double y,double maxDelta,out double m)
    {
        m=progress[i];
        if(double.IsNaN(x)||double.IsNaN(y)||Math.Abs(x)>55||Math.Abs(y)>82||maxDelta<=0)return false;
        double s=Project(x,y),delta=s-prev[i];
        if(delta>Dlugosc*.5)delta-=Dlugosc;
        if(delta< -Dlugosc*.5)delta+=Dlugosc;
        if(Math.Abs(delta)>maxDelta)return false;
        prev[i]=s;progress[i]+=delta;m=progress[i];return true;
    }
 }
}
