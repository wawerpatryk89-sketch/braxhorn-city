using System;

// Logika wspólna dla Unity i dla rejestratora ścieżki dźwiękowej w Blenderze.
// Indeksy 0..3 to kaski: czerwony, niebieski, biały i żółty.
// Zegar jest monotoniczny, w sekundach czasu symulacji. Wszystkie odległości w metrach.
namespace Braxhorn.R1.Zuzel
{
 public sealed class R1Relacja
 {
    public enum Etap { Dojazd, Wyscig, Upadek, Przerwany, Wyniki, Koniec }
    public Etap Stan {get;private set;}
    public int WyprzedzeniaLidera {get;private set;}
    public int ZawodnikNaMiejscu(int miejsce) {return order[miejsce-1];}
    public double Meta(int kask) {return crossing[kask];}
    public double WolnyOd {get;private set;}
    public int OstatniKask {get;private set;}
    public int OstatniRywal {get;private set;}
    public int OstatnieMiejsce {get;private set;}
    public int Przejazdy {get;private set;}
    readonly Func<string,double> duration;
    readonly double length;
    readonly int laps;
    readonly int[] order={0,1,2,3}, stable={0,1,2,3}, candidate={0,1,2,3};
    readonly double[] since=new double[4], crossing=new double[4], last=new double[4], gapAt=new double[4];
    readonly int[] announced={0,1,2,3};
    readonly int[] history=new int[4];
    double lastT,start,free,leaderChanged,fallTime,redTime,impactTime,waitUntil;
    int stage,result,lapCalled,shown,lastPlace,segment,stopStep;
    bool airborne,impact,red,havePrevious,firstCall;
    string stopKey;
    public R1Relacja(double lapMeters,int lapCount,Func<string,double> lengthSeconds)
    {
        if(lapMeters<50 || lapCount<1 || lengthSeconds==null)throw new ArgumentException("Brak danych toru lub nagrań.");
        length=lapMeters;laps=lapCount;duration=lengthSeconds;Reset();
    }
    public void Reset()
    {
        Stan=Etap.Dojazd;start=lastT=leaderChanged=free=waitUntil=WolnyOd=-1e6;
        firstCall=havePrevious=airborne=impact=red=false;shown=stage=result=WyprzedzeniaLidera=stopStep=0;segment=-1;lapCalled=1;
        OstatniKask=OstatniRywal=OstatnieMiejsce=-1;lastPlace=-1;
        for(int n=0;n<4;n++){
            order[n]=candidate[n]=stable[n]=announced[n]=n;last[n]=since[n]=gapAt[n]=history[n]=0;
            crossing[n]=double.PositiveInfinity;
        }
    }
    string Say(double t,string k,double gap=.18)
    {
        double d=duration(k);
        if(!(d>0) || double.IsInfinity(d))throw new InvalidOperationException("Brak nagrania "+k);
        WolnyOd=t+d;free=WolnyOd+gap;waitUntil=t+d+.64;
        return k;
    }
    public string Pole(double t,int pole)
    {
        if(pole<0||pole>=4 || (shown&(1<<pole))!=0 || Stan!=Etap.Dojazd || t<WolnyOd)return null;
        shown|=1<<pole;return Say(t,"i"+pole);
    }
    public string Gotowi(double t,bool uwaga)
    {
        if(Stan!=Etap.Dojazd || t<WolnyOd || stage>=(uwaga?2:1))return null;
        stage=uwaga?2:1;return Say(t,uwaga?"warn":"gate",.05);
    }
    public string Start(double t)
    {
        if(Stan!=Etap.Dojazd)return null;
        Stan=Etap.Wyscig;start=t;Przejazdy++;return Say(t,Przejazdy%2==1?"go":"go2",.21);
    }
    public string Upadek(double t,int kask)
    {
        if(Stan!=Etap.Wyscig || kask<0 || kask>=4)return null;
        Stan=Etap.Upadek;fallTime=t;OstatniKask=kask;return Say(t,"alarm"+kask,.09);
    }
    public void KontaktZBanda(double t,bool wybicie=false)
    {
        if((Stan==Etap.Upadek || Stan==Etap.Przerwany) && t>=fallTime && !impact){impact=true;impactTime=t;airborne=wybicie;}
    }
    public string Przerwij(double t,bool tasma=false)
    {
        if(Stan==Etap.Przerwany || Stan==Etap.Wyniki || Stan==Etap.Koniec)return null;
        red=true;redTime=t;if(stopStep==2)stopStep=1;stopKey=tasma?"tape":"stopred";
        if(Stan==Etap.Upadek) {Stan=Etap.Przerwany;return null;}
        Stan=Etap.Koniec;return Say(t,tasma?"tape":"red");
    }
    public string Reakcja(double t)
    {
        if((Stan!=Etap.Upadek && Stan!=Etap.Przerwany) || t<free)return null;
        if(stopStep==0 && impact && t>=impactTime){stopStep=1;return Say(t,airborne?"up":"hit",.18);}
        if(stopStep<=1 && red && t>=redTime){stopStep=2;return Say(t,stopKey,.21);}
        if(stopStep==2){stopStep=3;Stan=Etap.Koniec;return Say(t,"wait");}
        if(!red && stopStep<2 && t>=fallTime+4.5){stopStep=2;return Say(t,"wait");}
        return null;
    }
    bool Faster(int i,int j,double[] a)
    {
        if(crossing[i]!=crossing[j])return crossing[i]<crossing[j];
        return double.IsInfinity(crossing[i]) && a[i]>a[j]+1e-8;
    }
    void Ranking(double t,double[] m)
    {
        double line=length*laps;
        for(int i=0;i<4;i++){
            if(double.IsInfinity(crossing[i]) && havePrevious && last[i]<line && m[i]>=line)
                crossing[i]=lastT+(t-lastT)*(line-last[i])/(m[i]-last[i]);
            last[i]=m[i];
        }
        for(int i=1;i<4;i++){
            int v=order[i],j=i;while(j>0 && Faster(v,order[j-1],m)){order[j]=order[j-1];j--;}order[j]=v;
        }
        if(!havePrevious || (!firstCall && t-start<.72)){
            for(int i=0;i<4;i++){candidate[i]=stable[i]=announced[i]=order[i];since[i]=t;}
        }
        havePrevious=true;lastT=t;
        // Nie uznajemy pojedynczej klatki z przewagą o milimetry za manewr.
        bool changed=false;
        for(int i=0;i<4;i++){
            int n=order[i];if(candidate[i]!=n){candidate[i]=n;since[i]=t;}
            if(n==stable[i])continue;
            double dwell=t-since[i],adv=Math.Abs(m[n]-m[stable[i]]);
            if(dwell>=(i<2?.16:.36) && (adv>.105 || dwell>=(i<2?.31:.48)))changed=true;
        }
        if(changed){
            // Sąsiednie zamiany zatwierdzaj niezależnie. Walka o 3. miejsce nie zmienia lidera.
            for(int i=0;i<3;i++){
                int n=candidate[i];if(n==stable[i])continue;
                double dwell=t-since[i],adv=Math.Abs(m[n]-m[stable[i]]);
                if(dwell<(i==0?.16:.36) || (adv<=.105 && dwell<(i==0?.31:.48)))continue;
                int pos=Array.IndexOf(stable,n);if(pos<=i)continue;
                int old=stable[i];for(int a=pos;a>i;a--)stable[a]=stable[a-1];stable[i]=n;
                if(i==0){WyprzedzeniaLidera++;leaderChanged=t;}
                gapAt[i]=t;lastPlace=i;OstatniKask=n;OstatniRywal=old;OstatnieMiejsce=i+1;
            }
        }
    }
    string Results(double t)
    {
        if(result==0){Stan=Etap.Wyniki;
            if(Math.Abs(crossing[order[0]]-crossing[order[1]])<1e-6){Stan=Etap.Koniec;return Say(t,"level");}
            result=1;return Say(t,"victory"+order[0],.32);
        }
        if(t<free)return null;
        if(result<4){
            int n=order[result];if(double.IsInfinity(crossing[n]))return null;
            if(Math.Abs(crossing[n]-crossing[order[result-1]])<1e-6){Stan=Etap.Koniec;return Say(t,"photo");}
            string place=result==1?"second":result==2?"third":"fourth";result++;
            return Say(t,place+n,.29);
        }
        Stan=Etap.Koniec;
        if(crossing[order[1]]-crossing[order[0]]<.30)return Say(t,"finishgap");
        return null;
    }
    void Remember(){for(int i=0;i<4;i++)announced[i]=stable[i];}
    public string Krok(double t,double[] m)
    {
        if(Stan==Etap.Upadek || Stan==Etap.Przerwany)return Reakcja(t);
        if(Stan!=Etap.Wyscig && Stan!=Etap.Wyniki)return null;
        if(t<start || (havePrevious && t<=lastT))return null;
        if(m==null||m.Length!=4)throw new ArgumentException("Potrzeba czterech pozycji.");
        for(int i=0;i<4;i++)if(double.IsNaN(m[i])||double.IsInfinity(m[i]))return null;
        Ranking(t,m);
        if(!double.IsInfinity(crossing[order[0]]))return Results(t);
        if(t<free)return null;
        int a=stable[0],b=stable[1],c=stable[2],d=stable[3];double delta=m[a]-m[b];
        double z=Math.Max(0,m[order[0]]/length);int lap=1+(int)z;double frac=z-(lap-1);
        if(!firstCall && t-start>=1.03){
            firstCall=true;Remember();history[a]++;
            return Say(t,delta<.04?"close2":(Przejazdy%2==1?"first":"startwin")+a,.18);
        }
        if(!firstCall || order[0]!=a)return null;
        if(announced[0]!=a){
            int prev=announced[0];Remember();history[a]++;
            OstatniKask=a;OstatniRywal=prev;OstatnieMiejsce=1;
            string action=history[a]==1?"pass":WyprzedzeniaLidera%3==2?"revenge":history[a]%2==0?"overtake":"take";
            if(t-leaderChanged>1.75)return Say(t,"lead"+a);
            return Say(t,action+a+prev,.095);
        }
        for(int k=1;k<=2;k++){
            if(announced[k]==stable[k])continue;
            int prev=announced[k],n=stable[k];Remember();
            if(lastPlace==k && order[k]==n && t-gapAt[k]<1.12 && t-start>1.5){
                OstatniKask=n;OstatniRywal=prev;OstatnieMiejsce=k+1;
                return Say(t,(k==2?"p3":"pass")+n+prev);
            }
            break;
        }
        if(lap>lapCalled){
            lapCalled=lap;segment=0;
            return Say(t,lap==laps?"last"+a:lap==2?"lap2":lap==3?"lap3":"lap",.12);
        }
        if(t<waitUntil || frac>.975 || lap>laps)return null;
        int index=frac<.15?0:frac<.32?1:frac<.51?2:frac<.70?3:frac<.835?4:5;
        if(index<=segment || (lap==1 && index==3 && frac<.57) || (lap==laps && index==5 && frac<.89))return null;
        segment=index;
        string k0=null;
        if(lap==laps){
            if(index==1)k0=delta<7?"pursue"+b:"hold"+a;
            if(index==2)k0=m[c]-m[d]<3.5?"fight":"third"+c;
            if(index==3)k0=delta>5?"hold"+a:"ahead"+a+b;
            if(index==4)k0="finalturn";
            if(index==5 && frac<.919)k0="dash";
        }else if(lap==1){
            if(index==1 && t-start<4.15)k0="turn";
            if(index==2)k0=delta<5?"press"+b+a:"hold"+a;
            if(index==3 && frac>.55)k0=delta<1.45?"close":"behind"+b;
            if(index==4)k0=delta<3?"defend"+a:"lead"+a;
            if(index==5 && frac<.885)k0="keep"+a;
        }else if(lap==2){
            if(index==1 && t-leaderChanged>2.7)k0="press"+b+a;
            if(index==2)k0=WyprzedzeniaLidera>=2?"yes":"hold"+a;
            if(index==3 && t-leaderChanged>2.7)k0="ahead"+a+b;
            if(index==4)k0=delta<1.25?"close2":"press"+b+a;
        }else{
            if(index==1)k0=delta<4.5?"behind"+b:"lead"+a;
            if(index==2)k0=delta<2?"near"+b:"press"+b+a;
            if(index==3)k0=delta<1.5?"close":m[b]-m[c]>6?"pair":"lead"+a;
            if(index==4)k0=m[c]-m[d]<3.5?"press"+d+c:"third"+c;
            if(index==5 && frac<.895)k0="keep"+a;
        }
        if(k0!=null)return Say(t,k0,.15);
        return null;
    }
 }
}
