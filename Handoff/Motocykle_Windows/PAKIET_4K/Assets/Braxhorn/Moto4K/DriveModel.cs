using UnityEngine;

namespace Braxhorn.Moto4K
{
    // Arcade bicycle model on a level circuit. Speeds in m/s, angle in radians.
    // Tuning data belongs to the test scene, not to the vehicle prefabs.
    public struct DriveModel
    {
        public float speedMax, thrust, idle, limit, wheelbase, lockDeg, grip, mass;
        public float frontZ, rearZ, frontRadius, rearRadius;
        public float revs, shift, steering, roll, fork, yaw, longitudinal, lateral, gas;
        public int gear, gears;
        public void Setup(int bike)
        {
            frontZ=.722f; rearZ=-.722f; frontRadius=.303f; rearRadius=.322f;
            lockDeg=25.0f; gears=6; gear=1; grip=8.7f;
            shift=steering=roll=fork=yaw=longitudinal=lateral=gas=revs=0;
            switch(bike)
            {
                case 0: speedMax=69; thrust=8.9f; idle=1350; limit=11150; mass=272; break;
                case 1: speedMax=72; thrust=9.1f; idle=1350; limit=11800; mass=286; break;
                case 2: speedMax=78; thrust=9.6f; idle=1450; limit=14500; mass=269; break;
                case 3: speedMax=49; thrust=5.5f; idle=850; limit=5600; mass=391;
                    frontZ=.991f;rearZ=-.935f;frontRadius=.3715f;rearRadius=.326f;
                    grip=5.65f;lockDeg=18.0f;gears=5;break;
                case 4: speedMax=52; thrust=6.0f; idle=850; limit=5500; mass=376;
                    frontZ=.958f;rearZ=-.958f;frontRadius=.377f;rearRadius=.355f;
                    grip=5.9f;gears=5;break;
                case 5: speedMax=79; thrust=9.7f; idle=1400; limit=14000; mass=275;lockDeg=13;
                    frontZ=.732f;rearZ=-.734f;frontRadius=.30f;rearRadius=.33f;break;
                default: speedMax=81; thrust=9.85f; idle=1450; limit=13350; mass=270;lockDeg=24;break;
            }
            wheelbase=frontZ-rearZ;
        }
        public float RedSpeed(int g)
        {
            return speedMax*(.286f+.728f*(g-1)/(gears-1));
        }
        public void Step(float dt, bool on, bool grounded, float velocity, float slip,
                         float demand, float turn, float braking)
        {
            if(dt<=0) return;
            float v=Mathf.Max(0,velocity);
            float brake=Mathf.Clamp01(braking);
            gas=on && brake<.05f?Mathf.Clamp01(demand):0;
            steering=Mathf.MoveTowards(steering,Mathf.Clamp(turn,-1,1),dt*3.6f);
            shift=Mathf.Max(0,shift-dt);
            if(shift<=0)
            {
                if(gear<gears && v>RedSpeed(gear)*.942f){gear++;shift=.096f;}
                else if(gear>1 && v<RedSpeed(gear-1)*.718f){gear--;shift=.075f;}
            }
            float ratio=v/RedSpeed(gear);
            float rpm=Mathf.Clamp01(Mathf.Max(ratio,.153f*gas));
            revs=on?Mathf.Lerp(idle,limit,rpm):0;
            float cappedSteer=Mathf.Min(lockDeg*Mathf.Deg2Rad,Mathf.Atan(grip*wheelbase/Mathf.Max(1,v*v)));
            float radians=steering*cappedSteer;
            fork=radians*Mathf.Rad2Deg/lockDeg;
            float traction=grounded?1.0f:0.0f;
            float corner=traction*v*v*Mathf.Tan(radians)/wheelbase;
            float usable=Mathf.Sqrt(Mathf.Max(0,1-.88f*(corner/grip)*(corner/grip)));
            float decel=brake*10.6f+.22f+.014f*v+.00123f*v*v+(1-gas)*.78f;
            float torque=gas*thrust*(1-.062f*(gear-1))*(shift>0 ? .12f : 1.0f)*Mathf.Clamp01((1.02f-ratio)*18);
            float push=Mathf.Max(-v/dt,(torque-decel)*usable);
            longitudinal=traction*(velocity<0?Mathf.Min(-velocity/dt,8):push);
            lateral=traction*Mathf.Clamp(-slip*13,-grip,grip);
            yaw=corner/Mathf.Max(.1f,v);
            roll=Mathf.MoveTowards(roll,-Mathf.Atan(corner/9.81f)*Mathf.Rad2Deg,dt*109);
        }
    }
}
