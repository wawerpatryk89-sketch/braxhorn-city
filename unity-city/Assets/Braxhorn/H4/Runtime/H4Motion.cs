using System;
using static System.Math;

// Metry, radiany. Układ modelu: X w prawo, Y do przodu, Z w górę.
// Jedna kinematyka dla modelu w Blenderze, demonstratora i prefabu.
namespace Braxhorn.H4
{
    [Serializable]
    public struct Pickup
    {
        public float side, along, height, yaw, wheelbase, trackFront, trackRear, radiusFront, radiusRear;
        public static Pickup Reference => new Pickup { side = 3.40f, along = Motion.BedY,
            wheelbase = 2.74f, trackFront = 1.59f, trackRear = 1.59f, radiusFront = .335f, radiusRear = .335f };
        static bool Between(float n, float lo, float hi) => n >= lo && n <= hi;
        public bool Fits => Between(Abs(side), 3.05f, 3.85f) && Abs(along - Motion.BedY) <= .22001f
            && Abs(height) <= .12f && Abs(yaw) <= .08727f && Between(wheelbase, 2.32f, 3.06f)
            && Between(trackFront, 1.39f, 1.78f) && Between(trackRear, 1.39f, 1.78f)
            && Between(radiusFront, .27f, .40f) && Between(radiusRear, .27f, .40f);
    }

    public struct Joint
    {
        public string id;
        public float x, y, z, turn, tilt, roll, sx, sy, sz;
        public Joint(string name, double x, double y, double z, double turn = 0, double tilt = 0,
            double roll = 0, double sx = 1, double sy = 1, double sz = 1)
        {
            id = name; this.x = (float)x; this.y = (float)y; this.z = (float)z;
            this.turn = (float)turn; this.tilt = (float)tilt; this.roll = (float)roll;
            this.sx = (float)sx; this.sy = (float)sy; this.sz = (float)sz;
        }
    }

    public sealed class Motion
    {
        public const float BedY = -1.50f, Deck = 1.06f, End = 18.5f, LockedAt = 10.1f;
        public readonly Joint[] parts = new Joint[48];
        public int Count { get; private set; }
        public Joint Cargo { get; private set; }
        public bool Latched { get; private set; }
        public bool Stabilized { get; private set; }
        public bool RoadSafe { get; private set; }
        public float JawGap { get; private set; }
        static readonly string[] beam={"ArmLF","ArmRF","ArmLR","ArmRR"};
        static readonly string[] foot={"PadLF","PadRF","PadLR","PadRR"};
        static readonly string[] leg={"LegLF","LegRF","LegLR","LegRR"};
        static readonly string[] shoeA={"ToeLF","ToeRF","ToeLR","ToeRR"};
        static readonly string[] shoeB={"HeelLF","HeelRF","HeelLR","HeelRR"};
        static double S(double t, double a, double b)
        {
            double q = Max(0, Min(1,(t-a)/(b-a)));
            return q*q*(3-2*q);
        }
        void Add(Joint j) { parts[Count++] = j; }
        public static double Grip(double r) => Sqrt((r+.045)*(r+.045)-(r-.060)*(r-.060));

        public void Sample(Pickup p, float seconds)
        {
            Count = 0;
            double t = Max(0,Min(End,seconds));
            RoadSafe = t == 0 || t == End;
            Latched = t >= LockedAt;
            double outrig = S(t,0,.98)*(1-S(t,17.52,End)), down = S(t,.98,1.65)*(1-S(t,16.85,17.52));
            Stabilized = down >= .999999;
            double travel = S(t,3.05,5.95)*(1-S(t,12.25,15.25));
            double up = S(t,1.7,3.05)*(1-S(t,15.25,16.8));
            double air = S(t,1.8,3.05)*(1-S(t,6,8.48))+S(t,10.22,12.20)*(1-S(t,15.27,16.8));
            double street = S(t,6,8.48)*(1-S(t,10.22,12.20));
            double z = Deck + (1.89-Deck)*air + (p.height-Deck)*street;
            double x = travel*p.side, y = BedY + travel*(p.along-BedY), yaw = travel*p.yaw;
            double ca=Cos(yaw), sa=Sin(yaw);
            double spread=S(t,3.35,5.85)*(1-S(t,8.52,9.25));
            double open=S(t,2.1,3.02)*(1-S(t,9.3,10.03));
            double size=S(t,2.2,5.85);
            double wb=2.74+size*(p.wheelbase-2.74);
            Cargo = Latched ? new Joint("Car",x,y,z,yaw) : new Joint("Car",p.side,p.along,p.height,p.yaw);
            for (int i=0;i<4;i++)
            {
                int sign=i%2==0?-1:1;
                double ax=sign*(1.105+.715*outrig), ay=i<2?1.84:-3.995;
                Add(new Joint(beam[i],ax,ay,.66));
                Add(new Joint(foot[i],ax,ay,.285*(1-down)));
            }
            double heading=Atan2(x,1.84-y), dx=Sin(heading), dy=-Cos(heading);
            double run=Sqrt(x*x+(y-1.84)*(y-1.84));
            double a=(43+29*up)*PI/180, k=1.93*Cos(a), high=2.35+1.93*Sin(a);
            double ez=z+2.455, reach=run-k, delta=ez-high, b=Atan2(delta,reach);
            double len=Sqrt(reach*reach+delta*delta);
            Add(new Joint("Turret",0,1.84,2.35,heading));
            Add(new Joint("Main",0,1.84,2.35,heading,-a));
            double px=dx*k, py=1.84+dy*k;
            Add(new Joint("Elbow",px,py,high,heading,-b));
            double shift=(len-1.76)/2;
            Add(new Joint("Telescope",px+dx*shift*Cos(b),py+dy*shift*Cos(b),high+shift*Sin(b),heading,-b));
            Add(new Joint("Jib",x,y,ez,heading,-b));
            double cx=1.30*Cos(a)-.36, cz=1.30*Sin(a)+.77;
            double stroke=Sqrt(cx*cx+cz*cz);
            Add(new Joint("Ram",dx*.36,1.84+dy*.36,1.58,heading,-Atan2(cz,cx)));
            Add(new Joint("Piston",dx*(cx+.36),1.84+dy*(cx+.36),cz+1.58,heading,-Atan2(cz,cx)));
            Add(new Joint("Head",x,y,z+1.91,yaw));
            for(int i=0;i<4;i++)
            {
                int sign=i%2==0?-1:1, axle=i<2?1:-1;
                double cy=wb*.5*axle;
                if(i%2==0) Add(new Joint(i==0?"YokeF":"YokeR",x-sa*cy,y+ca*cy,z+1.91,yaw));
                double track=i<2?p.trackFront:p.trackRear;
                double r=.335+size*((i<2?p.radiusFront:p.radiusRear)-.335);
                double lx=sign*(1.115+size*(Max(1.09,track*.5+.32)-1.115)+.445*spread);
                double wx=x+ca*lx-sa*cy, wy=y+sa*lx+ca*cy;
                double d=Grip(r)+(0.46-Grip(r))*open;
                JawGap=(float)d;
                Add(new Joint(leg[i],wx,wy,z,yaw));
                Add(new Joint(shoeA[i],wx-sa*d,wy+ca*d,z+.060,yaw));
                Add(new Joint(shoeB[i],wx+sa*d,wy-ca*d,z+.060,yaw));
            }
        }
    }
}
