using System;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.Plaza
{
    [DisallowMultipleComponent]
    public sealed partial class BraxPlaza : MonoBehaviour
    {
        [Serializable] public sealed class Anchor { public string id,kind; public float[] pos; public float yaw; }
        [Serializable] public sealed class Volume { public string id; public float[] center,size; public float yaw; }
        [Serializable] public sealed class Motion
        {
            public string name,kind,axis;
            public float[] pos;
            public float amount,seconds;
        }
        [Serializable] public sealed class Layout
        {
            public string id;
            public Anchor[] anchors;
            public Volume[] boxes;
            public Motion[] motions;
        }
        [Serializable] public sealed class Guest
        {
            public string id="demo";
            public Transform root;
            public Animator animator;
            public Behaviour[] pauseWhileSeated=Array.Empty<Behaviour>();
            public bool local=true;
        }
        sealed class Moving
        {
            public Motion data;
            public Transform node;
            public Vector3 axis,offsetAxis,start;
            public Quaternion rotation;
            public float wheel,tilt,goal;
            public bool enabled=true;
            public double clock;
        }
        sealed class Point
        {
            public Anchor data;
            public Transform node;
            public Moving moving,back;
            public Guest guest;
            public string token,account;
            public Vector3 oldPos;
            public Quaternion oldRotation;
            public CharacterController controller;
            public bool controllerEnabled;
            public readonly List<Behaviour> paused=new List<Behaviour>();
            public bool assigned,blend;
        }

        public TextAsset layout;
        public string instanceId;
        public Guest[] guests={new Guest()};
        public bool showPanel=true,demoMode=true,moveGuests=true;
        public float reach=2.25f;
        public string backParameter="Oparcie";
        public string sitState="Siedzenie",lieState="Lezenie",standState="Postoj",danceState="Taniec",djState="DJ";
        public Transform[] route=Array.Empty<Transform>();
        public bool loopRoute=true;
        public Transform vendor,vendorHead;
        public Animator vendorAnimator;
        public float vendorYaw=180,walkSpeed=1.05f,cartReach=2.7f;
        public AudioSource music;
        public bool startMusic=true;
        public bool dziennySet;
        bool wyciszony,przerwa,bladKlipu;
        float kolejnaProba,poziom=-1;
        public event Action<PlazaRequest> Requested;
        public event Action<PlazaRequest> Cancelled;
        public event Action<Guest,string,Transform,bool> PoseChanged;
        public event Action<Guest,Transform> PhotoRequested;
        public event Action<Guest,Transform,float> BackChanged;
        public event Action<Transform,Transform> VendorHands;
        public string Model {get;private set;}
        public bool Ready {get;private set;}
        public IPlazaService Service {get;private set;}
        public string Nearest => focus?.data.id;
        public Guest Player => selected;
        public PlazaRequest Pending {get;private set;}
        public string Message {get;private set;}="";
        public bool Walking {get;private set;}
        public bool Playing {get;private set;}
        public bool IsCart=>Model=="Wozek";

        static readonly PlazaTrial trial=new PlazaTrial();
        static readonly List<BraxPlaza> views=new List<BraxPlaza>();
        readonly List<Point> points=new List<Point>(),near=new List<Point>();
        readonly Dictionary<string,Moving> drivers=new Dictionary<string,Moving>();
        readonly List<GameObject> generated=new List<GameObject>();
        Point focus,manual,reserved,customer,push,entrance,counter;
        Guest selected,ordering,ignored,serving;
        IBraxGlos voice;
        int waypoint;
        double deadline,hideAt,deliverUntil;
        float score;
        static double Now=>Time.realtimeSinceStartupAsDouble;
        static Vector3 V(float[] v)=>new Vector3(v[0],v[1],v[2]);
        static Vector3 Axis(string key)=>key=="X"?Vector3.right:key=="Y"?Vector3.forward:Vector3.up;
        static bool Valid(Guest g)=>g!=null&&g.root&&g.root.gameObject.activeInHierarchy&&!string.IsNullOrWhiteSpace(g.id);
        static bool Selectable(string k)=>k=="lie"||k=="seat"||k=="swing"||k=="vip"||k=="customer"||k=="photo"||k=="dj"||k=="dance";
        static bool Place(string k)=>k!="customer"&&k!="photo"&&Selectable(k);
        void Start(){if(!Ready)Bind();}
        void OnEnable()
        {
            if(!views.Contains(this))views.Add(this);
            if(Ready&&startMusic&&!dziennySet)SetMusic(true);
        }
        void OnDisable()
        {
            ResetGlance();
            views.Remove(this);CancelPending();
            foreach(var p in points)if(p.guest!=null)Restore(p,true);
            focus=manual=null;selected=serving=ignored=null;
            Walking=false;voice?.StopVoice();
            walkOffset=0;changingPost=false;deliverUntil=0;menuOpen=false;
            if(IsCart){AlignVendor();VendorPose("Postoj");}
            if(dziennySet)ZatrzymajSet();else SetMusic(false);
        }
        void OnDestroy()
        {
            foreach(var g in generated)if(g)Destroy(g);
            foreach(var d in drivers.Values)if(d.node)
            {d.node.localPosition=d.start;d.node.localRotation=d.rotation;}
        }
        public void Connect(IPlazaService backend)
        {
            if(backend==null)throw new ArgumentNullException(nameof(backend));
            if(Pending!=null||points.Exists(p=>p.guest!=null))throw new InvalidOperationException("Zakończ obsługę przed zmianą usługi.");
            Service=backend;
        }
        public Transform GetAnchor(string id)
        {
            foreach(var p in points)if(p.data.id==id)return p.node;
            return null;
        }
        Transform Create(string prefix,string id,Vector3 local,float yaw)
        {
            var go=new GameObject(prefix+id);go.layer=gameObject.layer;generated.Add(go);
            var t=go.transform;t.SetParent(transform,false);t.localPosition=local;t.localRotation=Quaternion.Euler(0,yaw,0);
            if(drivers.TryGetValue(id,out var d))t.SetParent(d.node,true);
            return t;
        }
        bool Fail(string text){Debug.LogError("BRAXHORN Plaza • "+text,this);return false;}
        public bool Bind()
        {
            if(Ready)return true;
            if(!layout)return Fail("Przypisz dane JSON.");
            var spec=JsonUtility.FromJson<Layout>(layout.text);
            if(spec==null||spec.boxes==null||spec.anchors==null||spec.motions==null)return Fail("Niekompletne dane.");
            Model=spec.id;
            if(string.IsNullOrWhiteSpace(instanceId))instanceId=Model+"-"+GetInstanceID();
            if(Service==null)Service=trial;
            var nodes=GetComponentsInChildren<Transform>(true);
            drivers.Clear();
            foreach(var a in spec.motions)
            {
                Transform node=Array.Find(nodes,t=>t.name==a.name);
                if(!node||drivers.ContainsKey(a.name)||(transform.InverseTransformPoint(node.position)-V(a.pos)).sqrMagnitude>.0025f)
                    return Fail("Sprawdź pivot i osie importu • "+a.name);
                var worldAxis=transform.TransformDirection(Axis(a.axis));
                drivers.Add(a.name,new Moving{node=node,data=a,start=node.localPosition,rotation=node.localRotation,
                    axis=node.InverseTransformDirection(worldAxis),offsetAxis=node.parent.InverseTransformDirection(worldAxis)});
            }
            foreach(var b in spec.boxes)
                Create("Kolizja_",b.id,V(b.center),b.yaw).gameObject.AddComponent<BoxCollider>().size=V(b.size);
            foreach(var a in spec.anchors)
            {
                var p=new Point{data=a,node=Create("Punkt_",a.id,V(a.pos),a.yaw)};
                drivers.TryGetValue(a.id,out p.moving);
                if(a.kind=="vip"||a.kind=="seat"||a.kind=="lie")
                {
                    float best=float.MaxValue;
                    foreach(var d in drivers.Values)if(d.data.kind=="tilt")
                    {
                        float distance=(V(a.pos)-V(d.data.pos)).sqrMagnitude;
                        if(distance<best){best=distance;p.back=d;}
                    }
                }
                if(a.kind=="push")push=p;
                if(a.kind=="vendor")counter=p;
                if(a.kind=="customer")customer=p;
                if(a.kind=="enter")entrance=p;
                points.Add(p);
            }
            if(IsCart)
            {
                foreach(var script in GetComponentsInChildren<MonoBehaviour>(true))if(script is IBraxGlos v){voice=v;break;}
                if(!vendor&&vendorAnimator)vendor=vendorAnimator.transform;
                if(vendor)
                {
                    if(!vendorAnimator)vendorAnimator=vendor.GetComponentInChildren<Animator>(true);
                    if(voice==null)foreach(var script in vendor.GetComponentsInChildren<MonoBehaviour>(true))if(script is IBraxGlos v){voice=v;break;}
                }
                BuildWalk();AlignVendor();CalibrateGlance();VendorPose("Postoj");
            }
            Ready=true;
            if(startMusic&&!dziennySet)SetMusic(true);
            return true;
        }
        public void SetMusic(bool enabled)
        {
            if(Model!="Sunset")return;
            if(dziennySet)
            {
                if(!BraxChampionsNiebo.Dzien)return;
                wyciszony=!enabled;
                if(wyciszony)ZatrzymajSet();
                else kolejnaProba=0;
                return;
            }
            if(!music||!music.clip){Playing=false;return;}
            if(enabled){music.loop=true;if(!music.isPlaying)music.Play();}
            else music.Stop();
            Playing=enabled&&music.isPlaying;
        }
        void ZatrzymajSet()
        {
            if(music&&(przerwa||Playing||music.isPlaying))music.Stop();
            Playing=przerwa=false;
            kolejnaProba=0;
        }
        // Jedno źródło na scenie. Poza plażą zwalnia kanał, po powrocie wznawia odtwarzanie.
        void GrajSunset()
        {
            if(!BraxChampionsNiebo.Dzien){wyciszony=false;ZatrzymajSet();return;}
            if(wyciszony||!music||!music.clip||!music.isActiveAndEnabled){ZatrzymajSet();return;}
            var p=BraxChampionsGry.Gracz;
            if(!p){ZatrzymajSet();return;}
            var ucho=p.view?p.view.transform.position:p.transform.position;
            float zasieg=music.maxDistance*(Playing||przerwa?1.06f:1);
            if((ucho-music.transform.position).sqrMagnitude>zasieg*zasieg){ZatrzymajSet();return;}
            if(p.Wstrzymany||Time.timeScale==0||AudioListener.pause)
            {
                if(!przerwa && (music.isPlaying||Playing)){music.Pause();przerwa=true;}
                Playing=false;
                return;
            }
            if(poziom<0)poziom=music.volume;
            music.volume=p.DzwiekMMA?poziom*BraxChampionsNiebo.GlosnoscDJ:0f;
            if(przerwa){music.UnPause();przerwa=false;}
            Playing=music.isPlaying;
            if(Playing||Time.unscaledTime<kolejnaProba)return;
            var clip=music.clip;
            if(clip.loadState==AudioDataLoadState.Loading)return;
            kolejnaProba=Time.unscaledTime+1.5f;
            if(clip.loadState==AudioDataLoadState.Failed)
            {
                if(!bladKlipu)Debug.LogWarning("MM_SUNSET – błąd odczytu "+clip.name,this);
                bladKlipu=true;
                clip.LoadAudioData();
                return;
            }
            bladKlipu=false;
            music.loop=true;
            music.Play();
            Playing=music.isPlaying;
        }
        static void Animate(Animator a,string state)
        {
            if(!a||!a.runtimeAnimatorController||string.IsNullOrEmpty(state))return;
            int hash=Animator.StringToHash(state);
            int full=Animator.StringToHash(a.GetLayerName(0)+"."+state);
            if(a.HasState(0,full))a.CrossFadeInFixedTime(full,.16f,0);
            else if(a.HasState(0,hash))a.CrossFadeInFixedTime(hash,.16f,0);
        }
        string previousPose;
        public string BiezacaPoza => previousPose;
        void VendorPose(string name)
        {
            if(name==previousPose&&name!="Podanie")return;
            previousPose=name;
            if(vendorAnimator&&vendorAnimator.runtimeAnimatorController){Animate(vendorAnimator,name);return;}
            if(!vendor)return;
            var old=vendor.GetComponentInChildren<Animation>(true);
            if(!old||!old.GetClip(name))return;
            old[name].wrapMode=name=="Podanie"?WrapMode.Once:WrapMode.Loop;
            old.CrossFade(name,.15f);
        }
        // Smooth local path around the handle and rear wheel. Sampled arc length keeps the feet in pace.
        const int WalkSamples=48;
        readonly Vector3[] path=new Vector3[WalkSamples+1];
        readonly float[] length=new float[WalkSamples+1];
        float walkOffset;
        bool outbound,changingPost;
        float WalkLength=>length[WalkSamples];
        public bool AtCounter=>!vendor||counter==null||(!changingPost&&walkOffset>=WalkLength);
        void BuildWalk()
        {
            if(push==null||counter==null)return;
            Vector3 start=V(push.data.pos),end=V(counter.data.pos);
            Vector3 first=start+new Vector3(.03f,0,1.08f);
            Vector3 second=end+new Vector3(.82f,0,.02f);
            for(int i=0;i<=WalkSamples;i++)
            {
                float t=(float)i/WalkSamples,s=1f-t;
                path[i]=start*(s*s*s)+first*(3*s*s*t)+second*(3*s*t*t)+end*(t*t*t);
                if(i!=0)length[i]=length[i-1]+Vector3.Distance(path[i-1],path[i]);
            }
        }
        Vector3 WalkPosition(float distance)
        {
            int i=1;
            while(i<WalkSamples&&length[i]<distance)i++;
            float u=(distance-length[i-1])/Math.Max(.00001f,length[i]-length[i-1]);
            return Vector3.Lerp(path[i-1],path[i],u);
        }
        // Zmiana klienta może odwrócić kierunek w połowie drogi. Najpierw zwrot,
        // potem krok. Odwrócenie postaci do lady lub uchwytu następuje po dojściu.
        bool StepVendor()
        {
            if(!vendor||push==null||counter==null||WalkLength<=0)return false;
            if(Time.deltaTime<=0)return false;
            float target=outbound?WalkLength:0;
            float next=Mathf.MoveTowards(walkOffset,target,Time.deltaTime*1.05f);
            bool step=next!=walkOffset;
            Quaternion heading;
            if(step)
            {
                var delta=WalkPosition(next)-WalkPosition(walkOffset);
                if(delta.sqrMagnitude<1e-12f){walkOffset=next;changingPost=true;return false;}
                heading=transform.rotation*Quaternion.LookRotation(delta);
            }
            else heading=(outbound?counter:push).node.rotation;
            var goal=heading*Quaternion.Euler(0,vendorYaw,0);
            vendor.rotation=Quaternion.RotateTowards(vendor.rotation,goal,Time.deltaTime*420);
            changingPost=true;
            if(Quaternion.Angle(vendor.rotation,goal)>4f)return false;
            changingPost=step;
            walkOffset=next;
            return step;
        }
        void AlignVendor()
        {
            if(!vendor||push==null)return;
            if(changingPost)
            {
                vendor.position=transform.TransformPoint(WalkPosition(walkOffset));
                return;
            }
            var offset=Quaternion.Euler(0,vendorYaw,0);
            if(walkOffset<=0)
            {
                vendor.SetPositionAndRotation(push.node.position,push.node.rotation*offset);
                if(VendorHands!=null)VendorHands(GetAnchor("UchwytL"),GetAnchor("UchwytP"));
            }
            else if(AtCounter)
                vendor.SetPositionAndRotation(counter.node.position,counter.node.rotation*offset);
        }
        float Distance(Guest g,Point p)
        {
            var local=transform.InverseTransformPoint(g.root.position);
            float dist=(local-transform.InverseTransformPoint(p.node.position)).sqrMagnitude;
            if(p.data.kind=="lie"&&entrance!=null)dist=Math.Min(dist,(local-V(entrance.data.pos)).sqrMagnitude);
            if(p==customer)dist=Math.Min(dist,local.sqrMagnitude);
            return dist;
        }
        bool InReach(Guest g,Point p)
        {
            if(!Valid(g)||p==null)return false;
            float limit=p==customer?cartReach:reach;
            return Distance(g,p)<=limit*limit;
        }
        float Roll()
        {
            if(waypoint>=route.Length||walkSpeed<=0)return 0;
            var next=route[waypoint];
            if(!next||(next.position-transform.position).sqrMagnitude<.0001f)
            {
                waypoint++;
                if(waypoint>=route.Length&&loopRoute)waypoint=0;
                if(waypoint>=route.Length||!route[waypoint])return 0;
                next=route[waypoint];
            }
            var from=transform.position;
            var direction=next.position-from;direction.y=0;
            if(direction.sqrMagnitude<.000001f)return 0;
            var goal=Quaternion.LookRotation(direction)*Quaternion.Euler(0,90,0);
            transform.rotation=Quaternion.RotateTowards(transform.rotation,goal,Time.deltaTime*135);
            if(Quaternion.Angle(transform.rotation,goal)>4)return 0;
            float k=Math.Abs(transform.lossyScale.x);
            if(k<.001f)return 0;
            transform.position=Vector3.MoveTowards(from,next.position,walkSpeed*k*Time.deltaTime);
            return Vector3.Distance(from,transform.position)/k;
        }
        float Cart()
        {
            // Pausing must not become Chodzi(false), which would cancel the spoken call.
            if(Time.deltaTime<=0)return 0;
            if(ignored!=null&&!InReach(ignored,customer))ignored=null;
            Guest who=serving;
            if(who==ignored||!InReach(who,customer))
            {
                who=null;
                float best=float.MaxValue;
                foreach(var g in guests)if(g!=ignored&&InReach(g,customer))
                {
                    float d=Distance(g,customer);
                    if(d<best){who=g;best=d;}
                }
            }
            bool changed=who!=serving;
            if(changed&&serving!=null){voice?.ZakonczObsluge();CancelPending();menuOpen=false;}
            serving=who;
            outbound=who!=null||deliverUntil>Now;
            bool stepping=StepVendor();
            bool blocked=false;
            foreach(var g in guests)if(Valid(g))
            {
                var v=transform.InverseTransformPoint(g.root.position);
                if(v.x<0&&v.x>-2f&&Math.Abs(v.z)<.87f&&Math.Abs(v.y)<1.8f){blocked=true;break;}
            }
            float metres=outbound||changingPost||walkOffset>0||blocked?0:Roll();
            bool moving=metres>0;
            if(moving!=Walking)
            {
                Walking=moving;voice?.Chodzi(moving);

            }
            if(changed&&who!=null)voice?.RozpocznijObsluge();
            if(deliverUntil<=Now)
                VendorPose(moving?"Pchanie":outbound&&AtCounter?"Obsluga":stepping?"Spacer":"Postoj");
            return metres;
        }
        void Drive(float metres)
        {
            foreach(var m in drivers.Values)
            {
                var data=m.data;
                if(data.kind=="wheel")m.wheel=PlazaMotion.Wheel(m.wheel,metres,data.amount);
                if(m.enabled&&(Model!="Sunset"||Playing))m.clock+=Time.deltaTime;
                m.tilt=Mathf.MoveTowards(m.tilt,m.goal,Time.deltaTime/Math.Max(.12f,data.seconds));
                float value=data.kind=="wheel"?m.wheel:PlazaMotion.Value(data.kind,data.amount,data.seconds,m.clock,m.tilt);
                if(data.kind=="pulse")m.node.localPosition=m.start+m.offsetAxis*value;
                else m.node.localRotation=m.rotation*Quaternion.AngleAxis(value,m.axis);
            }
        }
        // V2. Keep Mixamo's authored axes and vertical motion. Only steer the residual yaw.
        public bool glanceAtPassers=true;
        public bool syncVendorCall=true;
        bool callActive,callReturning,hasDisplayedYaw;
        float callFrom,displayedYaw,returnTime;
        double previousSeconds,entrySeconds;
        const float ReturnDuration=.46f;
        public Transform[] passersBy=Array.Empty<Transform>();
        public float glanceRange=6.4f;
        public Transform GlanceTarget {get;private set;}
        Transform calibratedHead,calibratedVendor,writtenHead,lastPasser;
        Vector3 neutralFace;
        Quaternion clipLocal,writtenLocal;
        float gazeTime,gazeWeight,gazeYaw,gazePause,releaseTime,releaseFrom;
        bool glancing,releasing;
        const float LookIn=.42f,Hold=.48f,LookOut=.54f,Pause=2.7f;

        // Restore only our own last write. A fresh pose from the Animator or another system wins.
        void UnapplyGlance()
        {
            if(writtenHead&&Quaternion.Angle(writtenHead.localRotation,writtenLocal)<.05f)
                writtenHead.localRotation=clipLocal;
            writtenHead=null;
        }
        void ResetGlance()
        {
            UnapplyGlance();
            GlanceTarget=lastPasser=null;
            glancing=releasing=false;
            callActive=callReturning=hasDisplayedYaw=false;
            gazeWeight=gazePause=gazeTime=releaseTime=0;
        }
        // Call on the neutral first frame when binding a replacement skeleton.
        public bool CalibrateGlance()
        {
            ResetGlance();
            calibratedHead=calibratedVendor=null;
            if(!vendor||!vendorHead||vendorHead==vendor||!vendorHead.IsChildOf(vendor))return false;
            var forward=Quaternion.Inverse(Quaternion.Euler(0,vendorYaw,0))*Vector3.forward;
            neutralFace=vendorHead.InverseTransformDirection(vendor.TransformDirection(forward));
            calibratedHead=vendorHead;calibratedVendor=vendor;
            return true;
        }
        static float Heading(Vector3 local)=>(float)(Math.Atan2(local.z,-local.x)*180/Math.PI);
        bool GazePoint(Transform target,bool keep,out float yaw,out float distance)
        {
            yaw=distance=0;
            if(!target||!target.gameObject.activeInHierarchy||target==vendor||target.IsChildOf(vendor))return false;
            var local=transform.InverseTransformPoint(target.position)-transform.InverseTransformPoint(vendorHead.position);
            distance=local.x*local.x+local.z*local.z;
            float limit=glanceRange+(keep?.45f:0f);
            if(limit<=0||distance<.65f*.65f||distance>limit*limit||Math.Abs(local.y)>2.4f)return false;
            yaw=Heading(local);
            return Math.Abs(yaw)<(keep?83f:70f);
        }
        bool StartGlance()
        {
            float nearest=float.MaxValue;
            Transform candidate=null;
            void Consider(Transform t)
            {
                if(t==lastPasser||!GazePoint(t,false,out float angle,out float distance)||distance>=nearest)return;
                candidate=t;nearest=distance;gazeYaw=angle;
            }
            foreach(var g in guests)if(Valid(g))Consider(g.root);
            if(passersBy!=null)foreach(var t in passersBy)Consider(t);
            if(!candidate)return false;
            GlanceTarget=lastPasser=candidate;
            gazeTime=0;glancing=true;releasing=false;
            return true;
        }
        static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*(3f-2f*t);}
        // Frame 96 at 24 fps is (96 - 1) / 24 seconds. The same quintic windows
        // drive the authored yaw, reflected from Blender Z to Unity Y. Local -X faces +Z on a right turn.
        internal static float VendorCallYaw(double clipSeconds)
        {
            double t=95.0/24.0+clipSeconds;
            double Ease(double start,double end)
            {
                double u=Math.Max(0,Math.Min(1,(t-start)/(end-start)));
                return u*u*u*(10+u*(6*u-15));
            }
            double Turn(double start,double land,double hold,double end,double peak)
            {
                double main=Ease(start,land)*(1-Ease(hold,end));
                double settle=Ease(land-.17,hold)*(1-Ease(hold+.12,end));
                return peak*main+Math.Sign(peak)*1.35*settle;
            }
            return (float)(Turn(3.72,4.185,4.39,4.986,18)+Turn(4.485,5.143,5.585,6.386,-21.5));
        }
        bool DriveVoiceYaw(float actual,float dt)
        {
            double seconds=0;
            bool playing=syncVendorCall&&Walking&&voice is IBraxVoiceClock clock&&
                clock.TryGetPlayback(out string id,out seconds)&&id=="Wolanie_01"&&
                seconds>=0&&!double.IsInfinity(seconds);
            if(playing)
            {
                if(!callActive||seconds+.005<previousSeconds)
                {
                    callFrom=hasDisplayedYaw?displayedYaw:actual;
                    // A caller can begin during any locomotion frame, even mid-glance.
                    entrySeconds=seconds<.09?0:seconds;
                    callActive=true;callReturning=false;glancing=releasing=false;
                    GlanceTarget=null;gazeWeight=0;gazePause=.7f;
                }
                previousSeconds=seconds;
                float blend=Smooth((float)((seconds-entrySeconds)/.235));
                float yaw=callFrom+(VendorCallYaw(seconds)-callFrom)*blend;
                WriteHeading(actual,yaw);
                return true;
            }
            if(callActive)
            {
                callActive=false;callReturning=true;
                callFrom=displayedYaw;returnTime=0;
            }
            if(!callReturning)return false;
            returnTime+=dt;
            float release=Smooth(returnTime/ReturnDuration);
            WriteHeading(actual,callFrom+(actual-callFrom)*release);
            if(returnTime>=ReturnDuration)callReturning=false;
            return true;
        }
        void ApplyGlance()
        {
            if(!vendorHead||!vendor)
            {ResetGlance();return;}
            if((vendorHead!=calibratedHead||vendor!=calibratedVendor)&&!CalibrateGlance())return;
            float dt=Math.Max(Time.deltaTime,0);
            // Measure the full face orientation, including neck and torso, in the vendor frame.
            var face=Quaternion.Euler(0,-90f+vendorYaw,0)*vendor.InverseTransformDirection(vendorHead.TransformDirection(neutralFace));
            if(face.x*face.x+face.z*face.z<.1f)return;
            float actual=Heading(face);
            if(Math.Abs(actual)>65f){ResetGlance();return;}
            if(DriveVoiceYaw(actual,dt))return;
            displayedYaw=actual;hasDisplayedYaw=true;
            if(!glanceAtPassers||glanceRange<=0)
            {GlanceTarget=null;glancing=releasing=false;gazeWeight=0;return;}
            gazePause=Math.Max(0,gazePause-dt);
            if(lastPasser&&!GazePoint(lastPasser,true,out _,out _))lastPasser=null;
            if(!glancing&&(!Walking||gazePause>0||!StartGlance()))return;
            gazeTime+=dt;
            if(!releasing)
            {
                if(Walking&&gazeTime<LookIn+Hold&&GazePoint(GlanceTarget,true,out float angle,out _))
                {
                    gazeYaw=Mathf.MoveTowards(gazeYaw,angle,72f*dt);
                    gazeWeight=Smooth(gazeTime/LookIn)*.82f;
                }
                else
                {
                    releasing=true;releaseTime=0;releaseFrom=gazeWeight;
                    GlanceTarget=null;
                }
            }
            if(releasing)
            {
                releaseTime+=dt;
                gazeWeight=releaseFrom*(1f-Smooth(releaseTime/LookOut));
                if(gazeWeight<=0)
                {glancing=releasing=false;gazePause=Pause;return;}
            }
            if(gazeWeight<=0)return;
            float desired=Math.Max(-28f,Math.Min(28f,gazeYaw));
            float delta=Math.Max(-28f,Math.Min(28f,desired-actual))*gazeWeight;
            WriteHeading(actual,actual+delta);
        }
        void WriteHeading(float actual,float desired)
        {
            displayedYaw=desired;hasDisplayedYaw=true;
            float delta=desired-actual;
            if(Math.Abs(delta)<.001f)return;
            clipLocal=vendorHead.localRotation;
            // The extra rotation is world-space around the cart's vertical. Never Euler-write a bone.
            var axis=vendorHead.parent.InverseTransformDirection(transform.TransformDirection(Vector3.up));
            writtenLocal=Quaternion.AngleAxis(delta,axis)*clipLocal;
            writtenHead=vendorHead;
            vendorHead.localRotation=writtenLocal;
        }
        void Update()
        {
            // Muzyka działa także podczas inicjalizacji ruchomych membran i punktów interakcji.
            if(dziennySet)GrajSunset();
            if(!Ready)return;
            if(IsCart)UnapplyGlance();
            if(Now>=hideAt)Message="";
            if(Pending!=null&&(!InReach(ordering,reserved)||Now>=deadline||ordering.id!=Pending.User))CancelPending();
            Drive(IsCart?Cart():0);
            foreach(var p in points)if(p.guest!=null)
            {
                bool held=Service.Holds(instanceId,p.data.id,p.account,p.token);
                if(!held||!Valid(p.guest)||p.account!=p.guest.id)Restore(p,held);
                else if(p.blend&&p.guest.animator)p.guest.animator.SetFloat(backParameter,p.back.tilt);
            }
            Choose();
        }
        void LateUpdate()
        {
            if(!Ready)return;
            if(IsCart)
            {
                AlignVendor();
                ApplyGlance();
            }
            foreach(var p in points)if(p.assigned&&Valid(p.guest))
                p.guest.root.SetPositionAndRotation(p.node.position,p.node.rotation);
        }
        void Choose()
        {
            near.Clear();score=float.MaxValue;
            var before=selected;selected=null;focus=null;
            foreach(var p in points)if(p.guest!=null&&p.guest.local)
            {
                selected=p.guest;focus=p;score=-2;return;
            }
            if(Pending!=null){score=-1;focus=reserved;selected=ordering;return;}
            foreach(var g in guests)
            {
                if(!Valid(g)||!g.local||(IsCart&&serving!=g))continue;
                foreach(var p in points)
                {
                    if(!Selectable(p.data.kind)||!InReach(g,p))continue;
                    float d=Distance(g,p);
                    if(d<score){focus=p;score=d;selected=g;}
                }
            }
            if(before!=selected)manual=null;
            if(!Valid(selected))return;
            foreach(var p in points)if(Selectable(p.data.kind)&&InReach(selected,p))near.Add(p);
            if(near.Contains(manual))focus=manual;else manual=null;
        }
        public void Next()
        {
            if(near.Count<2)return;
            focus=manual=near[(near.IndexOf(focus)+1)%near.Count];Message="";
        }
        void Say(string text){Message=text;hideAt=Now+2.8;}
        bool Accept(Point p,Guest g)
        {
            if(!InReach(g,p)||p.guest!=null||!Service.TryTake(instanceId,p.data.id,g.id,out string token))
            {Say("Miejsce jest zajęte.");return false;}
            p.guest=g;p.account=g.id;p.token=token;return true;
        }
        void Seat(Point p)
        {
            Guest g=p.guest;
            p.oldPos=g.root.position;p.oldRotation=g.root.rotation;
            p.assigned=moveGuests;
            if(p.assigned)
            {
                foreach(var b in g.pauseWhileSeated)if(b&&b.enabled&&b!=this)
                {p.paused.Add(b);b.enabled=false;}
                p.controller=g.root.GetComponent<CharacterController>();
                p.controllerEnabled=p.controller&&p.controller.enabled;
                if(p.controllerEnabled)p.controller.enabled=false;
                g.root.SetPositionAndRotation(p.node.position,p.node.rotation);
            }
            string k=p.data.kind;
            if(p.back!=null&&g.animator&&g.animator.runtimeAnimatorController&&!string.IsNullOrEmpty(backParameter))
            {
                foreach(var parameter in g.animator.parameters)
                {
                    if(parameter.name!=backParameter||parameter.type!=AnimatorControllerParameterType.Float)continue;
                    p.blend=true;g.animator.SetFloat(backParameter,p.back.tilt);break;
                }
            }
            Animate(g.animator,k=="dance"?danceState:k=="dj"?djState:k=="lie"||k=="vip"?lieState:sitState);
            PoseChanged?.Invoke(g,k,p.node,true);
        }
        void Restore(Point p,bool release)
        {
            var g=p.guest;if(g==null)return;
            if(Pending!=null&&reserved==p)
            {
                var request=Pending;Pending=null;reserved=null;ordering=null;
                Cancelled?.Invoke(request);
                if(request.Action==PlazaAction.Rent)
                {
                    if(release)Service.Release(instanceId,p.data.id,p.account,p.token);
                    p.guest=null;p.account=p.token=null;return;
                }
            }
            if(release)Service.Release(instanceId,p.data.id,p.account,p.token);
            p.guest=null;p.account=p.token=null;
            if(p.assigned)
            {
                if(g.root)g.root.SetPositionAndRotation(p.oldPos,p.oldRotation);
                if(p.controllerEnabled&&p.controller)p.controller.enabled=true;
                foreach(var b in p.paused)if(b)b.enabled=true;
                p.paused.Clear();p.assigned=false;
            }
            if(p.blend&&g.animator)g.animator.SetFloat(backParameter,0);
            p.blend=false;
            if(p.moving!=null)p.moving.enabled=true;
            Animate(g.animator,standState);PoseChanged?.Invoke(g,p.data.kind,p.node,false);
        }
        public bool Stand(Guest g)
        {
            foreach(var p in points)if(g!=null&&p.guest==g){Restore(p,true);manual=null;return true;}
            return false;
        }
        public bool Use(Guest guest,string anchorId)
        {
            if(!Ready||!isActiveAndEnabled||Pending!=null)return false;
            var p=points.Find(q=>q.data.id==anchorId);
            if(p==null||!Place(p.data.kind)||!Accept(p,guest))return false;
            if(p.data.kind=="vip")return Ask(PlazaAction.Rent,p,guest);
            Seat(p);return true;
        }
        public bool Adjust(float delta)
        {
            if(focus==null||focus.back==null||selected==null||focus.guest!=selected||Pending!=null)return false;
            var d=focus.back;
            d.goal=Mathf.Clamp01(d.goal+delta);
            BackChanged?.Invoke(selected,focus.node,-d.data.amount*d.goal);return true;
        }
        public bool Folded {get;private set;}
        public bool ToggleCanopy()
        {
            if(focus==null||focus.guest!=selected||selected==null||Pending!=null||Model!="Royal")return false;
            Folded=!Folded;
            foreach(var d in drivers.Values)if(d.data.kind=="canopy")d.goal=Folded?1:0;
            return true;
        }
        public bool AskService()
        {
            if(focus==null||focus.guest!=selected||selected==null||focus.data.kind!="vip")return false;
            return Ask(PlazaAction.Service,focus,selected);
        }
        public bool Order(int index)
        {
            if(!AtCounter){Say("Sprzedawca idzie do lady.");return false;}
            if(Now<deliverUntil){Say("Poczekaj na podanie zamówienia.");return false;}
            if(selected==null||selected!=serving||index<0||index>=PlazaMenu.Items.Count||!InReach(selected,customer))return false;
            return Ask(PlazaAction.Order,customer,selected,PlazaMenu.Items[index]);
        }
        public bool Photo()
        {
            if(focus==null||focus.data.kind!="photo"||!InReach(selected,focus))return false;
            if(PhotoRequested!=null){PhotoRequested(selected,focus.node);return true;}
            Say("Podepnij kamerę w PhotoRequested.");return false;
        }
        bool Ask(PlazaAction action,Point p,Guest g,PlazaItem item=default)
        {
            if(Pending!=null)return false;
            var req=new PlazaRequest(action,g.id,instanceId,p.data.id,item);
            reserved=p;ordering=g;Pending=req;deadline=Now+20;
            if(Requested!=null){Requested(req);return true;}
            return Resolve(req.Id,demoMode);
        }
        public void CancelPending()
        {
            var req=Pending;
            if(req==null)return;
            var p=reserved;
            Pending=null;reserved=null;ordering=null;
            if(req.Action==PlazaAction.Rent)
            {
                Service.Release(instanceId,p.data.id,p.account,p.token);
                p.guest=null;p.account=p.token=null;
            }
            Cancelled?.Invoke(req);Say("Anulowano.");
        }
        public bool Resolve(string requestId,bool approved)
        {
            var req=Pending;
            if(req==null||req.Id!=requestId)return false;
            var p=reserved;
            if(!approved||!InReach(ordering,p)||ordering.id!=req.User||Now>=deadline||
                (req.Action!=PlazaAction.Order&&!Service.Holds(instanceId,p.data.id,p.account,p.token)))
            {CancelPending();return false;}
            Pending=null;reserved=null;ordering=null;
            string prefix=Requested==null?"Demo • ":"";
            if(req.Action==PlazaAction.Rent){Seat(p);Say(prefix+"Miejsce wynajęte.");}
            else if(req.Action==PlazaAction.Service)Say(prefix+"Obsługa wezwana.");
            else
            {
                VendorPose("Podanie");deliverUntil=Now+2.5;
                voice?.PodajZamowienie();Say(prefix+"Podano • "+req.Item.Label);
                menuOpen=false;
            }
            return true;
        }
    }
}
