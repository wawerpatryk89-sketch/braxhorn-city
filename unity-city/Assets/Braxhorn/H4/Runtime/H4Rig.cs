using UnityEngine;
namespace Braxhorn.H4
{
    [DisallowMultipleComponent]
    public sealed class H4Rig : MonoBehaviour
    {
        public const float K = 1.294f;
        public readonly Motion motion = new Motion();
        public bool Ready { get; private set; }
        public Transform operatorSeat;
        Transform[] bones, wheels;
        float degrees;
        public static Vector3 Point(Joint j) => new Vector3(j.x,j.z,j.y);
        public static Quaternion Turn(Joint j) => Quaternion.Euler(-j.tilt*Mathf.Rad2Deg,-j.turn*Mathf.Rad2Deg,-j.roll*Mathf.Rad2Deg);
        public bool Bind()
        {
            if(Ready) return true;
            motion.Sample(Pickup.Reference,0);
            bones = new Transform[motion.Count];
            for(int i=0;i<bones.Length;i++)
            {
                bones[i]=transform.Find(motion.parts[i].id);
                if(!bones[i]) return false;
            }
            wheels = new Transform[6];
            for(int i=0;i<6;i++)
            {
                wheels[i]=transform.Find((i<3?"WheelL":"WheelR")+(i%3));
                if(!wheels[i])return false;
            }
            Ready=true;
            Apply(Pickup.Reference,0);
            return true;
        }
        void Awake(){ if(!Bind())Debug.LogError("H4 • Niekompletna hierarchia żurawia",this); }
        public void Roll(float metres,float steer)
        {
            if(!Ready || !motion.RoadSafe)return;
            degrees=(degrees+metres/.46f*Mathf.Rad2Deg)%360;
            for(int i=0;i<wheels.Length;i++)
                wheels[i].localRotation=Quaternion.Euler(0,i%3==0?steer:0,0)*Quaternion.Euler(degrees,0,0);
        }
        public void Apply(Pickup p,float t)
        {
            if(!Ready)return;
            motion.Sample(p,t);
            for(int i=0;i<bones.Length;i++)
            {
                Joint q=motion.parts[i];
                bones[i].localPosition=Point(q);bones[i].localRotation=Turn(q);
            }
        }
    }
}
