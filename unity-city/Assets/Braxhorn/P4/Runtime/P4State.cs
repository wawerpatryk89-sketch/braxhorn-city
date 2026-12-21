using System;
namespace Braxhorn.P4
{
    // Geometry is in metres. Convert world distance to local units before Advance.
    public sealed class P4State
    {
        public readonly float[] travel = new float[4];
        public readonly bool[] request = new bool[4];
        public bool signals {get;private set;}
        public int siren {get;private set;}
        public bool hazards,brake;
        public float steer,roll;
        public float speed {get;private set;}
        float phase;
        public bool Closed => travel[0]+travel[1]+travel[2]+travel[3]==0
            && !request[0]&&!request[1]&&!request[2]&&!request[3];
        public int Lights => (signals?(phase<.342f?1:phase>=.418f&&phase<.76f?2:0):0)
            | (hazards&&phase<.399f?4:0) | (brake?8:0);
        public void SetSignals(bool on)
        {
            if(on&&!signals)phase=0;
            signals=on;
            if(!on)siren=0;
        }
        public void SetSiren(int tone)
        {
            if(tone<0||tone>2)throw new ArgumentOutOfRangeException(nameof(tone));
            if(tone!=0)SetSignals(true);
            siren=tone;
        }
        public bool SetDoor(int i,bool open)
        {
            if(i<0||i>3||(open&&Math.Abs(speed)>.24f))return false;
            request[i]=open;return true;
        }
        public void SetSteering(float angle) {steer=Math.Max(-23,Math.Min(23,angle));}
        public float Angle(int i)
        {
            float t=travel[i];
            return (i%2==0?1:-1)*(i<2?65:59)*t*t*(3-2*t);
        }
        public int Advance(float dt,float metres)
        {
            speed=dt>0?metres/dt:0;
            int catches=0;
            phase=(phase+Math.Max(0,dt))%.836f;
            roll=(roll+metres*(180f/(float)Math.PI)/.346f)%360;
            for(int i=0;i<4;i++)
            {
                if(Math.Abs(speed)>.24f)request[i]=false;
                float prior=travel[i];
                travel[i]=Math.Max(0,Math.Min(1,prior+(request[i]?1.07f:-1.34f)*Math.Max(0,dt)));
                if(travel[i]==0&&prior>0)catches|=1<<i;
            }
            return catches;
        }
    }
}
