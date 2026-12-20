using UnityEngine;
namespace Braxhorn.H4
{
    [DisallowMultipleComponent]
    public sealed class H4Equipment : MonoBehaviour
    {
        public bool sedan;
        public AudioClip start, idle, middle, high, stop, doorOpen, doorClose, hydraulic, revLow, rev;
        public Material exhaustMaterial;
        public LayerMask doorObstacles=~0;
        public bool Running=>power!=null && power.Ignition;
        public float Rpm=>power!=null?power.Rpm:0;
        public bool DoorBlocked{get;private set;}
        H4Power power;
        H4Service service;
        H4Cargo cargo;
        Transform[] doors;
        AudioSource[] loops;
        AudioSource ignition, latch, pump, boost;
        bool armed;
        int taps;
        float fadeAfter;
        ParticleSystem[] clouds;
        float[] flow;
        readonly Collider[] near=new Collider[32];
        bool automatic;
        float requested;
        Vector3 last;
        AudioSource Channel(string title,Vector3 position,AudioClip clip,bool repeat)
        {
            var tr=new GameObject(title).transform;
            tr.SetParent(transform,false);tr.localPosition=position;
            var ch=tr.gameObject.AddComponent<AudioSource>();ch.playOnAwake=false;
            ch.clip=clip;ch.spatialBlend=1;ch.dopplerLevel=.32f;ch.loop=repeat;
            ch.rolloffMode=AudioRolloffMode.Logarithmic;
            ch.minDistance=5.8f;ch.maxDistance=62f;ch.volume=repeat?0:.91f;
            return ch;
        }
        ParticleSystem Outlet(int sign)
        {
            var tr=new GameObject("Wydech "+sign).transform;tr.SetParent(transform,false);
            tr.localPosition=sedan?new Vector3(sign*.592f,.244f,-2.36f):new Vector3(-.987f,.193f,-4.43f);
            var ps=tr.gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.playOnAwake=false;main.loop=true;main.maxParticles=55;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.scalingMode=ParticleSystemScalingMode.Shape;
            main.startSpeed=0;main.gravityModifier=0;main.startLifetime=1.37f;
            var emission=ps.emission;emission.enabled=false;
            var shape=ps.shape;shape.enabled=false;
            var size=ps.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.15f,1,1));
            var fade=ps.colorOverLifetime;fade.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.61f,0),new GradientAlphaKey(.95f,.055f),new GradientAlphaKey(.24f,.44f),new GradientAlphaKey(0,1)});
            fade.color=new ParticleSystem.MinMaxGradient(gradient);
            var renderer=tr.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=exhaustMaterial;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;renderer.renderMode=ParticleSystemRenderMode.Billboard;
            return ps;
        }
        void Awake()
        {
            power=new H4Power(sedan);cargo=GetComponent<H4Cargo>();service=GetComponent<H4Service>();
            if(!sedan)doors=new[]{transform.Find("DoorL"),transform.Find("DoorR")};
            Vector3 spot=sedan?new Vector3(0,.65f,.91f):new Vector3(0,.91f,3.04f);
            ignition=Channel("Zapłon",spot,null,false);
            loops=new[]{Channel("Wolne obroty",spot,idle,true),Channel("Praca",spot,middle,true),
                Channel("Obciążenie",spot,high,true)};
            if(!sedan){
                boost=Channel("Przegazowanie",spot,null,false);
                latch=Channel("Zamki",new Vector3(0,1.71f,3.156f),null,false);
                pump=Channel("Pompa",new Vector3(0,1.38f,1.83f),hydraulic,true);
            }
            clouds=sedan?new[]{Outlet(-1),Outlet(1)}:new[]{Outlet(0)};
            flow=new float[clouds.Length];last=transform.position;
        }
        public bool StartMotor()=>Switch(true);
        public bool StopMotor()=>Switch(false);
        public void SetThrottle(float value){requested=Mathf.Clamp01(value);}
        bool Working=>service && service.Busy;
        bool Switch(bool on)
        {
            if(power==null||!isActiveAndEnabled||!power.Switch(on,Working,cargo&&cargo.Reserved))return false;
            armed=true;taps=0;
            if(boost)boost.Stop();
            requested=0;ignition.Stop();ignition.clip=on?start:stop;ignition.Play();
            foreach(var ch in loops)
            {
                if(on){ch.volume=0;ch.Play();}else ch.Stop();
            }
            if(!on)StopPlumes(false);
            return true;
        }
        public bool SetDoor(bool driver,bool open)
        {
            int i=driver?0:1;
            if(power==null||!isActiveAndEnabled||!power.Door(i,open,Working))return false;
            if(open)latch.PlayOneShot(doorOpen);
            return true;
        }
        public bool ToggleDoor(bool driver)=>power!=null && SetDoor(driver,!power.opening[driver?0:1]);
        public bool Authorize()
        {
            if(!isActiveAndEnabled||power==null||sedan)return false;
            automatic=true;SetDoor(true,false);SetDoor(false,false);
            if(!Running)StartMotor();
            return power.Ready;
        }
        bool ClearAt(int i,Quaternion q,Vector3 offset,Vector3 half)
        {
            float k=transform.lossyScale.x;
            Vector3 p=doors[i].position+q*(offset*k);
            int n=Physics.OverlapBoxNonAlloc(p,half*k,near,q,doorObstacles,QueryTriggerInteraction.Ignore);
            if(n>=near.Length)return false;
            for(int j=0;j<n;j++)if(!near[j].transform.IsChildOf(transform))return false;
            return true;
        }
        void FixedUpdate()
        {
            if(sedan||power==null)return;
            DoorBlocked=false;
            for(int i=0;i<2;i++)
            {
                float q=power.Candidate(i,Time.fixedDeltaTime);
                if(q==power.travel[i])continue;
                Quaternion next=Quaternion.Euler(0,H4Power.Angle(i,q),0),world=transform.rotation*next;
                float s=i==0?-1:1;
                if(!ClearAt(i,world,new Vector3(-s*.076f,.25f,-.803f),new Vector3(.149f,.946f,.81f))
                    ||!ClearAt(i,world,new Vector3(s*.207f,.581f,-.125f),new Vector3(.16f,.428f,.13f)))
                {DoorBlocked=true;continue;}
                power.travel[i]=q;doors[i].localRotation=next;
                if(q==0)latch.PlayOneShot(doorClose);
            }
        }
        void StopPlumes(bool clear)
        {
            for(int i=0;i<clouds.Length;i++)
            {
                if(clouds[i])clouds[i].Stop(false,clear?ParticleSystemStopBehavior.StopEmittingAndClear:ParticleSystemStopBehavior.StopEmitting);
                flow[i]=0;
            }
        }
        void Plumes(float dt)
        {
            float h=power.Exhaust;if(h<=0)return;
            float k=transform.lossyScale.x;
            for(int i=0;i<clouds.Length;i++)
            {
                ParticleSystem ps=clouds[i];
                if(!ps.isPlaying)ps.Play(false);
                flow[i]+=dt*(16+9*h);
                while(flow[i]>=1)
                {
                    flow[i]-=1;
                    Vector3 velocity=new Vector3(Random.Range(-.106f,.14f),Random.Range(.13f,.256f),-.53f-h*.49f);
                    var p=new ParticleSystem.EmitParams {
                        position=ps.transform.position,velocity=transform.rotation*velocity*k,
                        startSize=k*Random.Range(.71f,1.11f),startLifetime=Random.Range(1.09f,1.57f),
                        startColor=new Color(.83f,.874f,.911f,.245f*h),rotation=Random.Range(0f,360f)
                    };
                    ps.Emit(p,1);
                }
            }
        }
        // Each pedal press plays one recorded attack. Sustained throttle uses the RPM loops.
        float DieselBed(float demand)
        {
            if(demand<.24f)armed=true;
            if(armed && demand>.54f && power.Age>=1.17f)
            {
                armed=false;
                bool gentle=demand<.79f || taps%2==0;
                taps++;
                boost.Stop();
                boost.clip=gentle?revLow:rev;
                if(!boost.clip)return 1;
                fadeAfter=gentle?.873f:1.13f;
                boost.volume=1;
                boost.Play();
            }
            if(!boost.isPlaying)return 1;
            float t=boost.time;
            float tail=demand>.66f?fadeAfter:boost.clip.length-.36f;
            float mix=Mathf.Clamp01((t-tail)/.29f);
            float gain=1-mix*mix*(3-2*mix);
            boost.volume=Mathf.Min(boost.volume,gain);
            if(gain<=0){boost.Stop();return 1;}
            return 1-.81f*boost.volume*Mathf.Clamp01(t/.165f);
        }
        void Update()
        {
            float dt=Mathf.Min(.12f,Time.deltaTime);
            float speed=Vector3.Distance(last,transform.position)/Mathf.Max(.001f,Time.deltaTime*transform.lossyScale.x);
            last=transform.position;
            bool lift=Working&&(service.State==H4Service.Phase.Loading||service.State==H4Service.Phase.Unloading)&&service.Waiting==null;
            if(cargo&&cargo.Reserved){if(Running)StopMotor();if(cargo.Reserved&&speed>.15f)StopPlumes(true);return;}
            if(automatic&&!Working){automatic=false;StopMotor();}
            if(pump){
                if(lift&&Running){if(!pump.isPlaying)pump.Play();pump.volume=.44f;pump.pitch=1+.09f*Mathf.Sin(Time.time*1.78f);}
                else if(pump.isPlaying)pump.Stop();
            }
            if(!Running)return;
            float demand=Working?(lift?.39f:service.Speed/4.5f):Mathf.Max(requested,sedan?speed/22:0);
            power.Advance(dt,demand);
            float bed=sedan?1:DieselBed(demand);
            float low=sedan?840:660,mid=sedan?1680:1050,top=sedan?3000:1560;
            float hz=Mathf.Max(low,power.Rpm);
            float u=hz<=mid?(hz-low)/(mid-low):1+(hz-mid)/(top-mid);
            for(int j=0;j<3;j++)
            {
                var ch=loops[j];float w=Mathf.Sqrt(Mathf.Clamp01(1-Mathf.Abs(j-u)));
                ch.pitch=sedan?Mathf.Clamp(hz/(j==0?low:j==1?mid:top),.4f,2.95f)
                    :Mathf.Clamp(1+(u-j)*.242f,.742f,1.264f);
                ch.volume=.89f*w*bed*Mathf.Clamp01((power.Age-power.StartTime+.25f)/.22f);
            }
            Plumes(dt);
        }
        void OnDisable()
        {
            if(loops==null)return;
            foreach(var ch in loops)if(ch)ch.Stop();
            if(ignition)ignition.Stop();if(latch)latch.Stop();if(pump)pump.Stop();if(boost)boost.Stop();
            StopPlumes(true);automatic=false;requested=0;
            power=new H4Power(sedan);
            if(doors!=null)foreach(var door in doors)if(door)door.localRotation=Quaternion.identity;
        }
    }
}
