using System;

namespace Braxhorn.Arcade
{
    public enum MachineId { A, B, C }
    public enum Phase { Idle, Lowering, Armed, Counting, Missed, Complete }

    // Game clock is supplied by the caller, in seconds. No Unity dependencies.
    public sealed class BoxerRound
    {
        public const double Drop = .65, Window = 8.0, Period = 1.44, Count = .9;
        public const double RockTime = .56, Landing = .230;
        public const float Folded = 78f;
        const double Epsilon = 1e-9;
        public static string RecordKey(MachineId id)
        {
            if (id < MachineId.A || id > MachineId.C) throw new ArgumentOutOfRangeException(nameof(id));
            return "BRAXHORN.Arcade.Boxer.v1." + id;
        }

        public static int Sanitize(int n) => Math.Min(999, Math.Max(0,n));
        // Mask, bit 0 = top A, 1 = upper right B, 2 = lower right C,
        // 3 = bottom D, 4 = lower left E, 5 = upper left F, 6 = middle G.
        static readonly int[] Digits = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
        public static int Mask(int value, int place)
        {
            if ((uint)place > 2) throw new ArgumentOutOfRangeException(nameof(place));
            return Digits[Sanitize(value) / (place == 0 ? 100 : place == 1 ? 10 : 1) % 10];
        }

        static double Unit(double v) => Math.Max(0, Math.Min(1,v));
        static double Ease(double v) { v=Unit(v); return v*v*(3-2*v); }
        public static double Gauge(double elapsed)
        {
            double cycles = elapsed / Period;
            return Unit(1 - Math.Abs(2 * (cycles-Math.Floor(cycles)) - 1));
        }
        public static int Score(double elapsed) => 1 + (int)Math.Floor(998*Gauge(elapsed)+.5+1e-8);

        // Absolute time, never accumulated frame deltas. All response curves are local to this round.
        public double Power => Unit(Points/999.0);
        public double Lift => Ease((Points-700)/299.0);
        public double Contact => .260 - .160*Power;
        public double SinceHit { get; private set; }
        public bool AtStop => Points>0 && SinceHit+Epsilon>=Contact;
        public bool AtFloor => Points>700 && SinceHit+Epsilon>=Contact+Landing;
        public float ImpactVolume => (float)(.50+.50*Power);
        public float ReboundVolume => (float)(.46+.54*Power);
        public float LandingVolume => (float)(.78*Lift);
        public float CabinetAngle
        {
            get
            {
                double s=SinceHit-Contact;
                if (Points==0 || s<=Epsilon || s+Epsilon>=RockTime) return 0;
                double r=Unit(s/Landing), q=Unit((s-Landing)/.100);
                double bounce=4*r*(1-r)+.145*4*q*(1-q);
                double fade=1-s/RockTime;
                double vibration=(.035+.205*Power)*Math.Abs(Math.Sin(2*Math.PI*9*s))*Math.Exp(-7*s)*fade*fade;
                return (float)(1.60*Lift*bounce+vibration);
            }
        }

        public Phase State { get; private set; }
        public int Record { get; private set; }
        public int Points { get; private set; }
        public int Visible { get; private set; }
        public double Meter { get; private set; }
        public double Remaining { get; private set; }
        public float Angle { get; private set; } = Folded;
        public bool NewRecord { get; private set; }
        public bool CanStart => State == Phase.Idle || State == Phase.Complete;
        double clock = double.NegativeInfinity, openAt, hitAt;
        public BoxerRound(int record=0) { Record=Sanitize(record); }

        public bool Begin(double now)
        {
            if (!Advance(now) || !CanStart) return false;
            openAt=now+Drop;
            State=Phase.Lowering;
            Angle=Folded;
            Visible=Points=0;
            SinceHit=0;
            Meter=0;
            Remaining=Window;
            NewRecord=false;
            return true;
        }

        public bool Hit(double now)
        {
            if (!Advance(now) || State!=Phase.Armed) return false;
            hitAt=now;
            Points=Score(Math.Max(0,now-openAt));
            State=Phase.Counting;
            Remaining=0;
            return true;
        }

        public bool Advance(double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now) || now<clock) return false;
            clock=now;
            if (CanStart) return true;
            if (State==Phase.Counting)
            {
                double after=now-hitAt;
                SinceHit=after;
                double u=Unit(after/Contact);
                Angle=AtStop ? Folded : (float)(Folded*(1.32*u-.32*u*u));
                Visible=(int)Math.Floor(Points*Unit(after/Count));
                if (after+Epsilon>=Count)
                {
                    Visible=Points;
                    NewRecord=Points>Record;
                    if (NewRecord) Record=Points;
                    State=Phase.Complete;
                }
                return true;
            }
            double t=now-openAt;
            if(t < -Epsilon)
            {
                Angle=(float)(Folded*Ease(-t/Drop));
                return true;
            }
            if(t < Window-Epsilon)
            {
                State=Phase.Armed;
                Remaining=Window-Math.Max(0,t);
                Meter=Gauge(Math.Max(0,t));
                Angle=0;
                return true;
            }
            Remaining=Meter=0;
            Angle=(float)(Folded*Ease((t-Window)/Drop));
            State=t+Epsilon<Window+Drop ? Phase.Missed : Phase.Complete;
            return true;
        }
    }
}
