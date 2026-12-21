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
        // One dynamic mesh for the vehicle. A parked H4 allocates no smoke buffers.
        struct Puff
        {
            public Vector3 origin, velocity;
            public float born, lifetime, diameter, opacity, cos, sin;
        }
        const int PerPipe = 55;
        Puff[] puffs;
        int live;
        float flow;
        Mesh plumeMesh;
        MeshRenderer plumeRenderer;
        Vector3[] vertices;
        Vector2[] uv;
        Color32[] colors;
        int[] triangles;
        Camera eye;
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
        void PreparePlumes()
        {
            int n=sedan ? 2*PerPipe : PerPipe;
            puffs=new Puff[n];
            vertices=new Vector3[4*n]; uv=new Vector2[4*n];
            colors=new Color32[4*n]; triangles=new int[6*n];
            for(int i=0;i<n;i++)
            {
                int v=4*i,t=6*i;
                uv[v]=Vector2.zero;uv[v+1]=Vector2.up;uv[v+2]=Vector2.one;uv[v+3]=Vector2.right;
                triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;
                triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;
            }
            var outlet=new GameObject("Wydech H4");
            outlet.transform.SetParent(transform,false);
            plumeMesh=new Mesh { name="H4 • spaliny" };
            plumeMesh.MarkDynamic();
            outlet.AddComponent<MeshFilter>().sharedMesh=plumeMesh;
            plumeRenderer=outlet.AddComponent<MeshRenderer>();
            plumeRenderer.enabled=false;
            plumeRenderer.sharedMaterial=exhaustMaterial;
            plumeRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            plumeRenderer.receiveShadows=false;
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
            last=transform.position;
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
            flow=0;
            if(!clear)return; // On ignition off let the last clouds drift and fade.
            live=0;
            if(plumeRenderer)plumeRenderer.enabled=false;
        }

        void Plumes(float dt)
        {
            float h=power.Exhaust;
            if(h<=0 || !exhaustMaterial)return;
            flow+=dt*(16+9*h);
            int count=Mathf.FloorToInt(flow);
            if(count==0)return;
            flow-=count;
            if(puffs==null)PreparePlumes();
            float k=transform.lossyScale.x;
            for(int pipe=0;pipe<(sedan?2:1);pipe++)
            {
                var at=transform.TransformPoint(sedan
                    ? new Vector3(pipe==0?-.592f:.592f,.244f,-2.36f)
                    : new Vector3(-.987f,.193f,-4.43f));
                for(int i=0;i<count && live<puffs.Length;i++)
                {
                    Vector3 velocity=new Vector3(Random.Range(-.106f,.14f),Random.Range(.13f,.256f),-.53f-h*.49f);
                    float diameter=k*Random.Range(.71f,1.11f), lifetime=Random.Range(1.09f,1.57f);
                    float angle=Random.Range(0f,2f*Mathf.PI);
                    puffs[live++]=new Puff {
                        origin=at,velocity=transform.rotation*velocity*k,
                        born=Time.time,lifetime=lifetime,diameter=diameter,opacity=.245f*h,
                        sin=Mathf.Sin(angle),cos=Mathf.Cos(angle)
                    };
                }
            }
        }

        static float Fade(float t)
        {
            if(t<.055f)return Mathf.Lerp(.61f,.95f,t/.055f);
            if(t<.44f)return Mathf.Lerp(.95f,.24f,(t-.055f)/.385f);
            return Mathf.Lerp(.24f,0,(t-.44f)/.56f);
        }

        void LateUpdate()
        {
            if(live==0)return;
            float now=Time.time;
            int keep=0;
            for(int i=0;i<live;i++)
                if(now-puffs[i].born<puffs[i].lifetime)puffs[keep++]=puffs[i];
            live=keep;
            if(!eye || !eye.isActiveAndEnabled)eye=Camera.main;
            if(live==0 || !eye){plumeRenderer.enabled=false;return;}

            // The smoke stays in world space when the truck moves or turns.
            var local=transform.worldToLocalMatrix;
            var right=local.MultiplyVector(eye.transform.right);
            var up=local.MultiplyVector(eye.transform.up);
            for(int i=0;i<live;i++)
            {
                var p=puffs[i];
                float age=now-p.born,t=age/p.lifetime;
                float radius=.5f*p.diameter*Mathf.Lerp(.15f,1f,t);
                var center=local.MultiplyPoint3x4(p.origin+p.velocity*age);
                var x=(right*p.cos+up*p.sin)*radius;
                var y=(up*p.cos-right*p.sin)*radius;
                int v=4*i;
                vertices[v]=center-x-y;vertices[v+1]=center-x+y;
                vertices[v+2]=center+x+y;vertices[v+3]=center+x-y;
                Color32 c=new Color(.83f,.874f,.911f,p.opacity*Fade(t));
                colors[v]=colors[v+1]=colors[v+2]=colors[v+3]=c;
            }
            plumeMesh.Clear();
            plumeMesh.SetVertices(vertices,0,4*live);
            plumeMesh.SetColors(colors,0,4*live);
            plumeMesh.SetUVs(0,uv,0,4*live);
            plumeMesh.SetTriangles(triangles,0,6*live,0,true);
            plumeRenderer.enabled=true;
        }

        void OnDestroy()
        {
            if(plumeMesh)Destroy(plumeMesh);
            if(plumeRenderer)Destroy(plumeRenderer.gameObject);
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
