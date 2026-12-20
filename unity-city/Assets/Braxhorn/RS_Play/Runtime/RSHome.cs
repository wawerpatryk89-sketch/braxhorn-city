using System;
using System.Collections.Generic;
using UnityEngine;
namespace Braxhorn.RS
{
    // Registered with the city action button. The actor can be assigned explicitly with Bind.
    [DisallowMultipleComponent]
    public sealed class RSHome : MonoBehaviour, IBraxInterakcja
    {
        public bool sora, perla, onice;
        public Slide Door(int i) { return RSPlan.Door(i,perla || onice); }
        public Transform playerFeet;
        public Camera view;
        public BraxGymPlayer player;
        public float safeRadius = .42f;
        public BraxTelewizor cityTV;
        public AudioClip slide, click, ready, splash, stream, motor, crackle;
        public Material waterJet, stripe;
        public Renderer architecture, tv, pool, bath, fire, pit, belt, wheel, hob, grill;
        public Rigidbody[] doors;
        public Light[] roomLights;
        // The basis lives in prefab local space, including the reflection.
        public Vector3 origin, across, deep, vertical;
        public event Action<string,bool> Changed;
        public event Action<string,float> Finished;
        public event Action<bool> PoolChanged;
        public bool InPool { get; private set; }
        public string Selection { get { return focus==null ? "" : focus.id; } }
        public string Activity { get { return active==null ? "" : active.id; } }
        public float ActivitySeconds { get { return active==null ? 0f : Time.time-active.since; } }
        public bool HasPose { get { return active!=null; } }
        public Vector3 Eye { get { return active==null ? transform.position : W(active.eye); } }
        public Vector3 LookAt { get { return active==null ? transform.position : W(active.look); } }

        enum Kind { Door, Light, Burner, Fire, Heat, Water, Bath, Flush, Coffee, Rest, Sport }
        sealed class Site
        {
            public Kind kind;
            public string id, label;
            public Vector3 pin, eye, look;
            public float radius, since, duration;
            public int i;
            public bool on;
            public AudioSource sound;
            public Renderer mesh;
            public Light light;
            public GameObject jet;
            public Transform moving;
            public BraxSeat seat;
        }
        readonly List<Site> sites = new List<Site>();
        readonly Site[] panels = new Site[5];
        readonly float[] t = new float[5];
        readonly Collider[] overlap = new Collider[24];
        readonly RaycastHit[] hits = new RaycastHit[16];
        Site active, focus;
        BraxSeat occupied;
        Vector3 lastFeet;
        bool valid;
        float nextLook;
        MaterialPropertyBlock props;
        int[] lamps;
        Vector3 wheelCentre, wheelAxis;
        Vector3 bathRest;
        Quaternion turn0;
        Vector3 wheelPos0;
        float level=1, angle, lockout, toastUntil;
        string toast;
        bool near, lit=true;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly int Uv = Shader.PropertyToID("_MainTex_ST");
        static readonly int Tint = Shader.PropertyToID("_Color");
        public Vector3 W(Vector3 p) { return transform.TransformPoint(origin+across*p.x+deep*p.y+vertical*p.z); }
        public Vector3 W(float x,float y,float z) { return W(new Vector3(x,y,z)); }
        public Vector3 Plan(Vector3 p)
        {
            Vector3 v=transform.InverseTransformPoint(p)-origin;
            return new Vector3(Vector3.Dot(v,across)/across.sqrMagnitude,
                               Vector3.Dot(v,deep)/deep.sqrMagnitude,
                               Vector3.Dot(v,vertical)/vertical.sqrMagnitude);
        }
        public void Bind(Transform feet,Camera camera)
        {
            playerFeet=feet;
            view=camera;
            player=feet ? feet.GetComponentInParent<BraxGymPlayer>() : null;
        }
        Site Place(string id,string text,Kind kind,Vector3 at,float range=1.55f,float duration=0,Renderer mesh=null)
        {
            var site = new Site { id=id,label=text,kind=kind,pin=at,radius=range,duration=duration,mesh=mesh };
            sites.Add(site);
            return site;
        }
        Site Pose(string id,string text,Vector3 pin,Vector3 eye,Vector3 look,bool sport=false)
        {
            Site a=Place(id,text,sport?Kind.Sport:Kind.Rest,pin,sport?1.38f:1.65f);
            a.eye=eye; a.look=look;
            if(!sport)
            {
                var obj=Child(text+" • "+id,W(pin));
                obj.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(W(look)-W(eye), transform.up),transform.up);
                a.seat=obj.AddComponent<BraxSeat>();
                a.seat.lie=id.StartsWith("bed") || id.StartsWith("sun");
                a.seat.label=a.seat.lie?"ODPOCZYNEK":"SOFA";
                a.seat.surfaceY=obj.transform.position.y;
                // The generic city's nearest-seat search ignores floor height. Only register the occupied seat.
                a.seat.enabled=false;
            }
            return a;
        }
        static Vector3 P(float x,float y,float z) { return new Vector3(x,y,z); }
        void Awake()
        {
            if (doors==null || doors.Length!=5 || !tv || !pool || !bath || !architecture || !wheel || !belt ||
                !fire || !pit || !grill || !hob || !cityTV || !waterJet || !stripe ||
                across.sqrMagnitude<.01f || deep.sqrMagnitude<.01f || vertical.sqrMagnitude<.01f)
            {
                Debug.LogError("RS • Niepełny prefab. Sprawdź import i konfigurację.",this);
                enabled=false;
                return;
            }
            props=new MaterialPropertyBlock();
            float sceneUnit=transform.TransformVector(vertical).magnitude;
            cityTV.zasieg=14f*sceneUnit;
            cityTV.zasiegPrzycisku=3.2f*sceneUnit;
            for(int i=0;i<doors.Length;i++)
            {
                Slide d=Door(i);
                Vector3 close=Panel(d,1);
                panels[i]=Place("door"+(i+1),"Drzwi",Kind.Door,close,1.79f);
                panels[i].i=i;
                t[i]=1;
                doors[i].position=W(close);
            }
            Place("light","Światło",Kind.Light,P(1.13f,4.85f,4.85f),2f).on=true;
            Place("fire","Kominek",Kind.Fire,P(2.47f,2.14f,4.28f),2.15f,0,fire).on=true;
            Place("pit","Palenisko",Kind.Fire,P(-4.29f,6.94f,7.76f),2.1f,0,pit).on=true;
            Place("grill","Grill",Kind.Heat,P(-1.03f,8.12f,8.27f),1.84f,35,grill);
            Place("hob","Płyta grzewcza",Kind.Burner,P(-7.84f,6.31f,4.62f),1.55f,30,hob);
            Place("coffee","Zaparz kawę",Kind.Coffee,P(-7.64f,7.57f,4.8f),1.38f,5);
            Place("wc1","Spłucz",Kind.Flush,P(5.46f,10.03f,4.35f),1.45f,2.4f);
            Place("wc2","Spłucz",Kind.Flush,P(-4.53f,10.03f,4.35f),1.45f,2.4f);
            Tap("sink","Kran w kuchni",P(-5.97f,8.28f,4.88f),.18f);
            Tap("tap1","Umywalka",P(5.086f,6.95f,4.678f),.24f);
            Tap("tap2","Umywalka",P(5.086f,7.9f,4.678f),.24f);
            Tap("tap3","Umywalka",P(-4.57f,8.19f,4.678f),.24f);
            Tap("shower1","Prysznic",P(7.47f,9.6f,5.8f),2.07f,true);
            Tap("shower2","Prysznic",P(-3.54f,9.734f,5.8f),2.07f,true);
            var tub=Place("bath","Wanna",Kind.Bath,P(7.41f,7.29f,4.39f),1.75f);
            tub.on=true;
            tub.jet=Jets(P(7.792f,7.304f,4.676f),.72f,false);
            bathRest=bath.transform.localPosition;
            float bedX=perla || onice ? 5.98f : 5.85f;
            Pose("bed1","Połóż się",P(bedX-.01f,2.56f,4.36f),P(bedX,3.13f,4.77f),P(bedX,0,5.65f));
            Pose("bed2","Połóż się",P(-1.16f,8.2f,4.35f),P(-2.02f,8.1f,4.79f),P(.44f,8.1f,5.64f));
            Pose("sofa","Usiądź",P(-1.26f,2.08f,4.12f),P(-1.29f,2.16f,4.97f),P(2.69f,2.14f,5.36f));
            if(onice) Pose("balcony","Usiądź",P(-5.97f,-.99f,4.09f),P(-5.97f,-1.01f,4.97f),P(-5.97f,-9,4.95f));
            else Pose("balcony","Usiądź",P(.22f,-.99f,4.09f),P(.36f,-1.01f,4.97f),P(0,-9,4.95f));
            Pose("lounge","Usiądź",P(-4.2f,8.23f,7.69f),P(-4.43f,8.21f,8.55f),P(-4.28f,5.14f,8.33f));
            float[] xs=onice ? new[]{2.26f,3.71f,5.17f} : new[]{2.46f,3.73f,5.81f,7.09f};
            for(int i=0;i<xs.Length;i++)
            {
                float y=sora ? .84f : onice ? -.64f : -.29f;
                Pose("sun"+i,"Połóż się na leżaku",P(xs[i],y,7.75f),P(xs[i],y+.41f,8.33f),P(xs[i],-7,8.36f));
            }
            Pose("run","Bieżnia",P(3.47f,1.59f,1.15f),P(3.47f,1.86f,2.01f),P(3.47f,.21f,1.49f),true);
            Pose("ride","Rower treningowy",P(2.09f,1.58f,1.05f),P(2.09f,1.82f,1.88f),P(2.09f,.09f,1.38f),true);
            Pose("weights","Ćwicz z hantlami",P(-.84f,1.84f,1.1f),P(.05f,1.78f,1.62f),P(-1.32f,1.89f,1.26f),true);
            wheelCentre=wheel.transform.TransformPoint(wheel.GetComponent<MeshFilter>().sharedMesh.bounds.center);
            wheelAxis=transform.TransformVector(across).normalized;
            wheelPos0=wheel.transform.position;
            turn0=wheel.transform.rotation;
            var slots=new List<int>();
            var materials=architecture.sharedMaterials;
            for(int i=0;i<materials.Length;i++)
                if (materials[i] && materials[i].IsKeywordEnabled("_EMISSION")) slots.Add(i);
            lamps=slots.ToArray();
            valid=true;
            foreach(Site a in sites)
            {
                if(a.kind==Kind.Fire || a.mesh==hob || a.mesh==grill)
                {
                    var lightObject=Child("Blask "+a.id,W(a.pin)+transform.up*.15f);
                    a.light=lightObject.AddComponent<Light>();
                    a.light.type=LightType.Point;
                    a.light.shadows=LightShadows.None;
                    a.light.color=new Color(1f,.4f,.14f);
                    a.light.range=2.4f;
                    a.light.enabled=false;
                }
                if(a.kind==Kind.Fire) SetLoop(a,crackle,.13f,false);
            }
        }
        Vector3 Panel(Slide d,float a)
        {
            return P(d.x,d.y,d.z)+(d.side?Vector3.up:Vector3.right)*(d.delta*a);
        }
        GameObject Child(string title,Vector3 point)
        {
            GameObject g=new GameObject(title);
            g.transform.SetParent(transform,false);
            g.transform.position=point;
            return g;
        }
        void Tap(string id,string text,Vector3 at,float length,bool shower=false)
        {
            Site a=Place(id,text,Kind.Water,shower?at-P(0,0,.85f):at,shower?1.62f:1.26f,shower?80:22);
            a.jet=Jets(at,length,shower);
        }
        GameObject Jets(Vector3 at,float length,bool shower)
        {
            var g=Child("Strumień",W(at));
            g.SetActive(false);
            int count=shower?12:1;
            for(int j=0;j<count;j++)
            {
                float phi=j*2.39996f;
                float r=shower?.036f*Mathf.Sqrt(j):0;
                Vector3 v=P(Mathf.Cos(phi)*r,Mathf.Sin(phi)*r,0);
                var line=Child("Woda",W(at+v)).AddComponent<LineRenderer>();
                line.transform.SetParent(g.transform,true);
                line.useWorldSpace=false;
                line.positionCount=2;
                line.SetPosition(0,Vector3.zero);
                line.SetPosition(1,line.transform.InverseTransformPoint(W(at+v*1.65f-P(0,0,length))));
                line.startWidth=shower?.006f:.016f;
                line.endWidth=shower?.003f:.011f;
                line.sharedMaterial=waterJet;
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows=false;
            }
            return g;
        }
        void SetLoop(Site a,AudioClip sound,float volume,bool play)
        {
            if(!a.sound)
            {
                var src=Child("Dźwięk "+a.id,W(a.pin)).AddComponent<AudioSource>();
                src.playOnAwake=false;
                src.minDistance=.72f; src.maxDistance=10;
                src.rolloffMode=AudioRolloffMode.Linear; src.spatialBlend=1f;
                a.sound=src;
            }
            a.sound.clip=sound;
            a.sound.volume=volume;
            a.sound.loop=true;
            if(play) a.sound.Play();
        }
        void Blip(Site a,AudioClip sound,float volume=.45f)
        {
            if(!sound || !near)return;
            if(!a.sound) SetLoop(a,null,1,false);
            a.sound.PlayOneShot(sound,volume);
        }
        void Show(string what,float seconds=1.95f) { toast=what; toastUntil=Time.time+seconds; }
        void Lights(bool on)
        {
            lit=on;
            foreach(int j in lamps)
            {
                props.Clear();
                props.SetColor(Emission,Color.black);
                props.SetColor(Tint,new Color(.48f,.44f,.4f));
                architecture.SetPropertyBlock(on?null:props,j);
            }
            foreach(Light l in roomLights) if(l)l.enabled=near&&on;
        }
        void Switch(Site a,bool on)
        {
            if(a.on==on) return;
            bool wasActive=a==active;
            float elapsed=Time.time-a.since;
            a.on=on; a.since=Time.time;
            if(!on && a.sound)a.sound.Stop();
            switch(a.kind)
            {
                case Kind.Door: Blip(a,slide,.64f); break;
                case Kind.Light: Lights(on); Blip(a,click); break;
                case Kind.Fire:
                    a.mesh.gameObject.SetActive(on);
                    if(on) SetLoop(a,crackle,.13f,true);
                    break;
                case Kind.Burner:
                case Kind.Heat:
                    props.Clear();
                    props.SetColor(Emission,new Color(1.85f,.19f,.018f));
                    a.mesh.SetPropertyBlock(on?props:null);
                    Blip(a,click); break;
                case Kind.Water:
                    a.jet.SetActive(on);
                    if(on) SetLoop(a,stream,.32f,true); break;
                case Kind.Bath:
                    a.jet.SetActive(on);
                    SetLoop(a,stream,.24f,true); break;
                case Kind.Flush:
                    if(on) SetLoop(a,stream,.52f,true); break;
                case Kind.Coffee:
                    if(on)SetLoop(a,motor,.45f,true); break;
                case Kind.Rest:
                    if(on && player && player.body && !player.seat)
                    {
                        occupied=a.seat;
                        occupied.enabled=true;
                        occupied.Use(player);
                        if(occupied.Occupied) active=a;
                        else { a.on=false; occupied.enabled=false; occupied=null; return; }
                    }
                    else if(!on && wasActive)
                    {
                        if(occupied){ if(occupied.Occupied)occupied.Leave(); occupied.enabled=false; }
                        occupied=null;
                        active=null;
                        Finished?.Invoke(a.id,elapsed);
                    }
                    else { a.on=false; return; }
                    break;
                case Kind.Sport:
                    if(on)
                    {
                        active=a;
                        if(a.kind==Kind.Sport && a.id!="weights")
                            SetLoop(a,motor,.26f,true);
                        if(a.id=="run") BeltStart(a);
                    }
                    else if(wasActive)
                    {
                        active=null;
                        if(a.moving) a.moving.gameObject.SetActive(false);
                        Show(a.label+"   ·   "+Mathf.FloorToInt(elapsed)+" s");
                        Finished?.Invoke(a.id,elapsed);
                    }
                    break;
            }
            Changed?.Invoke(a.id,on);
        }
        void BeltStart(Site a)
        {
            if(!a.moving)
            {
                var obj=Child("Znacznik pasa",W(3.478f,1.1f,.345f));
                var mark=obj.AddComponent<LineRenderer>();
                mark.sharedMaterial=stripe;
                mark.positionCount=2;
                mark.useWorldSpace=false;
                mark.SetPosition(0,-across*.32f);
                mark.SetPosition(1,across*.32f);
                mark.startWidth=mark.endWidth=.017f;
                a.moving=obj.transform;
            }
            a.moving.gameObject.SetActive(true);
        }
        void OnEnable() { if(valid) BraxInterakcje.Dodaj(this); }
        void OnDisable()
        {
            BraxInterakcje.Usun(this);
            if(!valid)return;
            if(active!=null)Switch(active,false);
            if(InPool) Water(false);
            SetNear(false);
            foreach(Site a in sites)
            {
                if(a.on && a.duration>0) Switch(a,false);
                if(a.sound)a.sound.Stop();
                if(a.jet)a.jet.SetActive(false);
            }
        }
        void SetNear(bool value)
        {
            if(near==value)return;
            near=value;
            foreach(Light l in roomLights) if(l)l.enabled=value&&lit;
            foreach(Site a in sites)
            {
                if(a.light)a.light.enabled=value&&a.on;
                if(!a.sound)continue;
                if(!value)a.sound.Stop();
                else if(a.on && a.sound.clip && a.sound.loop && (a.kind==Kind.Fire || a.duration>0))a.sound.Play();
            }
        }
        void Water(bool wet)
        {
            InPool=wet;
            if(player)
            {
                if(wet)player.EnterSwimmingZone(GetInstanceID(),W(0,0,sora?8.269f:8.086f).y);
                else player.ExitSwimmingZone(GetInstanceID());
            }
            if(near && splash && isActiveAndEnabled) AudioSource.PlayClipAtPoint(splash,lastFeet,.6f);
            PoolChanged?.Invoke(wet);
        }
        bool InWay(int i)
        {
            Slide d=Door(i);
            if(playerFeet)
            {
                var p=Plan(playerFeet.position);
                if(d.Occupied(p.x,p.y,p.z,safeRadius))return true;
            }
            Vector3 mid=W(Panel(d,.5f));
            float unit=transform.TransformVector(vertical).magnitude;
            float span=(d.width+Mathf.Abs(d.delta))*.5f;
            var half=d.side?new Vector3(.09f,1.19f,span):new Vector3(span,1.19f,.09f);
            int count=Physics.OverlapBoxNonAlloc(mid,half*unit,overlap,
                Quaternion.LookRotation(transform.TransformVector(deep),transform.up),~0,QueryTriggerInteraction.Ignore);
            if(count==overlap.Length)return true;
            for(int k=0;k<count;k++)
            {
                var c=overlap[k];
                if(!c || c.transform.IsChildOf(transform))continue;
                if(c is CharacterController || c.attachedRigidbody || c.GetComponentInParent<BraxGymPlayer>())return true;
            }
            return false;
        }
        void FixedUpdate()
        {
            for(int i=0;i<t.Length;i++)
            {
                Site a=panels[i];
                if((a.on&&t[i]<=0)||(!a.on&&t[i]>=1))continue;
                bool closing=!a.on;
                bool blocked=closing && InWay(i);
                if(blocked)Switch(a,true);
                t[i]=RSPlan.Step(t[i],closing,blocked,Time.fixedDeltaTime);
                doors[i].MovePosition(W(Panel(Door(i),RSPlan.Ease(t[i]))));
            }
        }
        bool Visible(Vector3 eye,Site a)
        {
            Vector3 ray=W(a.pin)-eye;
            float distance=ray.magnitude;
            if(distance<.38f)return true;
            float tolerance=(a.kind==Kind.Rest||a.kind==Kind.Sport)?.7f:.35f;
            if(distance<=tolerance)return true;
            int n=Physics.RaycastNonAlloc(eye,ray/distance,hits,distance-tolerance,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)
            {
                var h=hits[i];
                if(!h.collider || h.collider is CharacterController)continue;
                if(a.kind==Kind.Door && h.rigidbody==doors[a.i])continue;
                if(player && h.transform.IsChildOf(player.transform))continue;
                return false;
            }
            return true;
        }
        Site Pick(Vector3 feet)
        {
            if(active!=null)return active;
            if(!valid || !player || !player.body || player.seat)return null;
            if((transform.position-feet).sqrMagnitude>1600)return null;
            Vector3 p=Plan(feet);
            Vector3 eye=W(p+P(0,0,1.42f));
            Vector3 sight=view?view.transform.forward:player.transform.forward;
            float best=100;
            Site target=null;
            foreach(Site a in sites)
            {
                Vector3 diff=a.pin-p;
                if(diff.z<-.46f || diff.z>2.22f)continue;
                float r=diff.x*diff.x+diff.y*diff.y;
                if(r>a.radius*a.radius)continue;
                Vector3 aim=(W(a.pin)-eye).normalized;
                float dot=Vector3.Dot(aim,sight);
                float cost=Mathf.Sqrt(r)/a.radius-dot*.84f+(a.kind==Kind.Door&&!a.on?-.21f:0f);
                if(cost>=best || !Visible(eye,a))continue;
                best=cost;target=a;
            }
            // City TV is registered separately and owns the AKCJA flow, including the live broadcast.
            if(cityTV && cityTV.isActiveAndEnabled && Vector3.Dot(sight,(cityTV.Srodek-eye).normalized)>.82f &&
                !string.IsNullOrEmpty(cityTV.Kontekst(feet)))return null;
            return target;
        }
        public string Kontekst(Vector3 gracz)
        {
            focus=Pick(gracz);
            if(focus==null)return "";
            Site a=focus;
            switch(a.kind)
            {
                case Kind.Door:return a.on?"ZAMKNIJ DRZWI":"OTWÓRZ DRZWI";
                case Kind.Bath:return a.on?"OPRÓŻNIJ WANNĘ":"NAPEŁNIJ WANNĘ";
                case Kind.Rest:return a.on?"WSTAŃ":a.label.ToUpperInvariant();
                case Kind.Sport:return a.on?"ZAKOŃCZ TRENING":"TRENUJ · "+a.label.ToUpperInvariant();
                case Kind.Flush:
                case Kind.Coffee:return a.on?"PRZERWIJ":a.label.ToUpperInvariant();
                default:return (a.on?"WYŁĄCZ · ":"WŁĄCZ · ")+a.label.ToUpperInvariant();
            }
        }
        public bool Wykonaj(Vector3 gracz)
        {
            Site a=Pick(gracz);
            if(a==null || Time.timeScale<=0)return false;
            if(Time.time<lockout)return true;
            lockout=Time.time+.25f;
            if(a.kind==Kind.Door && a.on && InWay(a.i)) { Show("Odsuń się od drzwi"); return true; }
            Switch(a,!a.on);
            return true;
        }
        void Update()
        {
            if(Time.unscaledTime>=nextLook)
            {
                nextLook=Time.unscaledTime+.85f;
#if UNITY_2023_1_OR_NEWER
                if(!player) player=UnityEngine.Object.FindAnyObjectByType<BraxGymPlayer>();
#else
                if(!player) player=UnityEngine.Object.FindObjectOfType<BraxGymPlayer>();
#endif
                if(player && !playerFeet)playerFeet=player.transform;
                if(!view)view=Camera.main;
            }
            if(playerFeet)lastFeet=playerFeet.position;
            SetNear(playerFeet && (lastFeet-transform.position).sqrMagnitude<1600);
            if(!near)
            {
                if(InPool) Water(false);
                if(active!=null)Switch(active,false);
                foreach(Site a in sites)
                    if(a.on && a.duration>0 && Time.time-a.since>a.duration) Switch(a,false);
                return;
            }
            Vector3 p=Plan(lastFeet);
            bool wet=RSPlan.Wet(sora,p.x,p.y,p.z,onice);
            if(InPool!=wet)Water(wet);
            if(active!=null && active.kind==Kind.Rest && (!occupied || !occupied.Occupied))Switch(active,false);
            if(active!=null && active.kind==Kind.Sport && (active.pin-p).sqrMagnitude>8f)Switch(active,false);
            float now=Time.time;
            foreach(Site a in sites)
            {
                if(a.light)
                {
                    a.light.enabled=a.on;
                    if(a.on)a.light.intensity=a.kind==Kind.Fire?1.22f+.22f*Mathf.Sin(now*8)+.15f*Mathf.Cos(now*17):.88f;
                }
                if(a.kind==Kind.Bath)
                {
                    float end=a.on?1:0;
                    if(level!=end)
                    {
                        level=Mathf.MoveTowards(level,end,Time.deltaTime*.16f);
                        bath.gameObject.SetActive(level>.025f);
                        bath.transform.localPosition=bathRest+bath.transform.parent.InverseTransformVector(transform.TransformVector(vertical)*((level-1)*.34f));
                        if(level==end){a.jet.SetActive(false);if(a.sound)a.sound.Stop();}
                    }
                }
                if(!a.on)continue;
                if(a.duration>0 && now-a.since>=a.duration)
                {
                    Switch(a,false);
                    if(a.kind==Kind.Coffee || a.kind==Kind.Heat || a.kind==Kind.Burner)
                    {
                        Blip(a,ready);
                        if((p-a.pin).sqrMagnitude<8f)
                        {
                            if(a.kind==Kind.Coffee && player && !player.seat)BraxPose.Get(player).Drink();
                            Show(a.kind==Kind.Coffee?"Kawa gotowa":"Koniec grzania");
                        }
                    }
                }
            }
            props.Clear();
            props.SetVector(Uv,new Vector4(1,1,Mathf.Repeat(.031f*now,1),Mathf.Repeat(.017f*now,1)));
            pool.SetPropertyBlock(props);
            if(active!=null && active.kind==Kind.Sport)
            {
                if(active.id=="ride")
                {
                    angle=Mathf.Repeat(angle+Time.deltaTime*330,360);
                    Quaternion q=Quaternion.AngleAxis(angle,wheelAxis);
                    wheel.transform.SetPositionAndRotation(wheelCentre+q*(wheelPos0-wheelCentre),q*turn0);
                }
                if(active.id=="run")
                    active.moving.position=W(3.478f,.82f+Mathf.Repeat((now-active.since)*2.6f,1.61f),.345f);
            }
        }
        void OnGUI()
        {
            if(!near || (toastUntil<=Time.time && (active==null || active.kind!=Kind.Sport)))return;
            string line=null;
            if(toastUntil>Time.time)line=toast;
            else if(active!=null && active.kind==Kind.Sport)
            {
                int sec=(int)ActivitySeconds;
                line=active.label+"  ·  "+(sec/60).ToString("00")+":"+(sec%60).ToString("00");
            }
            if(line==null)return;
            int size=Mathf.Clamp(Screen.height/34,14,34);
            var style=new GUIStyle(GUI.skin.box){fontSize=size,alignment=TextAnchor.MiddleCenter};
            float w=Mathf.Min(.9f*Screen.width,16*size);
            GUI.Box(new Rect((Screen.width-w)*.5f,.18f*Screen.height,w,2*size),line,style);
        }
    }
}
