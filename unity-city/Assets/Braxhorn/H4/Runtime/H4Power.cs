using System;
namespace Braxhorn.H4
{
    // Deterministic drive and door state shared by the demo and the game.
    public sealed class H4Power
    {
        public readonly bool sedan;
        public readonly float[] travel={0,0};
        public readonly bool[] opening={false,false};
        public bool Ignition { get; private set; }
        public float Age { get; private set; }
        public float Gas { get; private set; }
        public float StartTime=>sedan?1.22f:1.49f;
        public float Rpm=0;
        public bool Ready=>Ignition && Age>=StartTime && Closed;
        public bool Closed=>!opening[0]&&!opening[1]&&travel[0]==0&&travel[1]==0;
        public float Exhaust=>!Ignition||Age<(sedan?.625f:.813f)?0:.37f+.56f*Gas+(Age<StartTime?.54f:0);
        public H4Power(bool isSedan){sedan=isSedan;}
        public bool Switch(bool on,bool working,bool reserved)
        {
            if(on==Ignition||(!on&&working)||(on&&reserved))return false;
            Ignition=on;Age=Gas=Rpm=0;return true;
        }
        public bool Door(int i,bool open,bool working)
        {
            if(sedan||i<0||i>1||(working&&open)||opening[i]==open)return false;
            opening[i]=open;return true;
        }
        public float Candidate(int i,float dt)=>opening[i]?Math.Min(1,travel[i]+dt/1.065f):Math.Max(0,travel[i]-dt/.875f);
        public static float Angle(int index,float fraction)=>(index==0?70:-70)*fraction*fraction*(3-2*fraction);
        public void Advance(float dt,float demand)
        {
            if(!Ignition)return;
            Age+=dt;demand=Math.Max(0,Math.Min(1,demand));
            Gas+=(demand-Gas)*(1-(float)Math.Exp(-dt*(demand>Gas?4.65:2.99)));
            Rpm=((sedan?840:660)+(sedan?2160:900)*Gas)*Math.Min(1,Age/(StartTime-.21f));
        }
    }
}
