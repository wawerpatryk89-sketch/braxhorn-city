using System;

namespace Braxhorn.Riva
{
    // SI units. Back first brakes, then lets the rider walk the vehicle backwards.
    public sealed class RivaMotion
    {
        public float Speed { get; private set; }
        public float Steer { get; private set; }
        public float YawRate { get; private set; }
        readonly float maxSpeed, wheelbase;
        float brakeTime;

        public RivaMotion(RivaKind kind,float length)
        {
            maxSpeed=kind==RivaKind.Bicycle?7.5f:6.9f;
            wheelbase=Math.Max(.75f,length);
        }
        public void Brake(){brakeTime=1.05f;}
        public void Stop(){Speed=Steer=YawRate=brakeTime=0;}
        static float Approach(float value,float target,float step)=>
            value+Math.Min(step,Math.Max(-step,target-value));

        public float Step(float throttle,float turn,float dt)
        {
            bool braking=brakeTime>0 || throttle*Speed<0;
            brakeTime=Math.Max(0,brakeTime-dt);
            float target=braking || Math.Abs(throttle)<.10f?0:throttle>0?maxSpeed*throttle:1.25f*throttle;
            Speed=Approach(Speed,target,dt*(braking?7.5f:target==0?1.7f:2.8f));
            // Limit lateral acceleration at speed, but allow a tight low-speed U-turn.
            float limit=(float)Math.Atan(5.6f*wheelbase/Math.Max(.01f,Speed*Speed));
            Steer=Approach(Steer,turn*Math.Min(.62f,limit),dt*2.5f);
            YawRate=Speed*(float)Math.Tan(Steer)/wheelbase;
            return Speed*dt;
        }
    }
}
