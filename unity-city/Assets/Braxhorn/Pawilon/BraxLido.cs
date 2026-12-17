using System;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.Lido
{
    [DisallowMultipleComponent]
    public sealed class BraxLido : MonoBehaviour
    {
        [Serializable] public sealed class Station
        {
            public string id,kind;
            public float[] pos,target,inside,nozzle,leafCenter,leafSize;
            public float yaw;
        }
        [Serializable] public sealed class Box { public string id; public float[] center,size; public float yaw; }
        [Serializable] public sealed class Layout { public Station[] stations;public Box[] boxes; }
        sealed class Binding
        {
            public Station Data;
            public Transform Door;
            public Quaternion Closed;
            public GameObject Water;
            public BoxCollider Barrier,Leaf;
            public Vector3 Front,Inside,Center,Size,WaterPos;
            public float Motion,Distance;
            public Zone Zone;
            public Status State;
            public string Label;
            public bool Locker=>Data.kind=="locker";
            public bool AlongX=>Size.x>Size.z;
            public float Depth(Vector3 rel)=>AlongX?rel.z:rel.x;
            public float Width(Vector3 rel)=>AlongX?rel.x:rel.z;
        }
        public TextAsset montaz;
        public Transform player;
        public string userId="demo";
        public bool showPanel=true;
        public event Action<string,string> ChangeRequested;
        public ILidoService Service {get;private set;}
        public bool Ready {get;private set;}
        public string Nearest => current?.Data.id;
        public string Message {get;private set;}="";
        readonly List<Binding> all=new List<Binding>(),near=new List<Binding>();
        GameObject shell;
        Binding current,manual;
        string activeUser;
        double hideAt;
        static double Now=>Time.realtimeSinceStartupAsDouble;
        static Vector3 V(float[] a)=>new Vector3(a[0],a[1],a[2]);
        static float Planar(Vector3 a)=>a.x*a.x+a.z*a.z;
        static int Compare(Binding a,Binding b)
        {
            int c=a.Distance.CompareTo(b.Distance);
            return c!=0?c:string.CompareOrdinal(a.Data.id,b.Data.id);
        }
        public void Connect(ILidoService service)
        {
            if(service==null)throw new ArgumentNullException(nameof(service));
            Disconnect();Service=service;
        }
        void Start(){if(!Ready)Bind();}
        BoxCollider Block(string key,Vector3 center,Vector3 size,float yaw=0)
        {
            var go=new GameObject(key);go.layer=gameObject.layer;
            go.transform.SetParent(shell.transform,false);
            go.transform.localPosition=center;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var b=go.AddComponent<BoxCollider>();b.size=size;b.enabled=true;return b;
        }
        // Root remains in building coordinates even if the import child requires 180 degrees.
        public bool Bind()
        {
            if(Ready)return true;
            if(!montaz){Debug.LogError("Brak Montaz.json.",this);return false;}
            var data=JsonUtility.FromJson<Layout>(montaz.text);
            var nodes=GetComponentsInChildren<Transform>(true);
            Transform Find(string key)
            {
                foreach(var t in nodes)if(t.name==key)return t;
                return null;
            }
            foreach(var t in nodes)if(t.name.StartsWith("Strumien_",StringComparison.Ordinal))t.gameObject.SetActive(false);
            var ids=new HashSet<string>();
            var staged=new List<Binding>();
            foreach(var s in data.stations)
            {
                var door=Find(s.id);
                if(!door||!ids.Add(s.id)||(transform.InverseTransformPoint(door.position)-V(s.pos)).sqrMagnitude>.0025f)
                {Debug.LogError("Sprawdź węzeł, skalę i obrót importu dla "+s.id,this);return false;}
                var stream=s.kind=="shower"?Find("Strumien_"+s.id.Substring(s.id.Length-2)):null;
                var b=new Binding{Data=s,Door=door,Closed=door.localRotation,Front=V(s.target),Inside=V(s.inside),
                    Water=stream?stream.gameObject:null,Center=V(s.pos)+V(s.leafCenter),Size=V(s.leafSize),Label=s.id.Replace('_',' ')};
                if(stream)b.WaterPos=stream.localPosition;
                staged.Add(b);
            }
            if(staged.Count!=56){Debug.LogError("Oczekiwano 56 stanowisk.",this);return false;}
            if(Service==null)Service=new LidoTrial();
            shell=new GameObject("Lido_Kolizje");shell.transform.SetParent(transform,false);
            foreach(var box in data.boxes)Block("Mur_"+box.id,V(box.center),V(box.size),box.yaw);
            foreach(var b in staged)
            {
                b.Leaf=b.Door.gameObject.AddComponent<BoxCollider>();b.Leaf.enabled=true;
                b.Leaf.center=b.Door.InverseTransformPoint(transform.TransformPoint(b.Center));b.Leaf.size=b.Size;
                if(!b.Locker)
                {
                    b.Barrier=Block("Dostep_"+b.Data.id,b.Center,b.Size);
                    b.Barrier.enabled=false;
                }
                all.Add(b);
            }
            Ready=true;return true;
        }
        internal BraxLidoGarderoba Garderoba;
        internal bool WPrzebieralni(Transform who,string id,out long version)
        {
            version=-1;
            var b=current;
            if(!Ready||!isActiveAndEnabled||!showPanel||!who||who!=player||activeUser!=userId||
               b==null||b.Data.id!=id||b.Data.kind!="changing"||b.Motion!=0||
               Locate(b,transform.InverseTransformPoint(who.position))!=Zone.Inside)return false;
            var s=Service.Read(userId,id,Now);
            version=s.Version;
            return s.Mine&&s.Phase==Phase.Locked&&version==b.State.Version;
        }
        void Disconnect()
        {
            if(Garderoba)Garderoba.Zamknij();
            if(activeUser!=null)Service?.Depart(activeUser,Now);
            activeUser=null;manual=current=null;near.Clear();
            foreach(var b in all)if(b.Water)b.Water.SetActive(false);
        }
        void OnDisable()
        {
            Disconnect();
            foreach(var b in all)
            {
                if(b.Door)b.Door.localRotation=b.Closed;
                b.Motion=0;
                if(b.Barrier)b.Barrier.enabled=false;
            }
        }
        void OnDestroy()
        {
            if(shell)Destroy(shell);
            foreach(var b in all)if(b.Leaf)Destroy(b.Leaf);
        }
        static Zone Locate(Binding b,Vector3 p)
        {
            var to=p-b.Front;
            b.Distance=Planar(to);
            if(Math.Abs(to.y)>2.25f)return Zone.Away;
            var rel=p-b.Center;
            if(b.Depth(b.Front-b.Center)*b.Depth(rel)<0)
            {
                if(!b.Locker && Math.Abs(b.Width(rel))<(b.Data.kind=="shower"?1.06f:.99f) && Math.Abs(b.Depth(rel))<2.53f)
                {
                    b.Distance=Planar(p-b.Inside);return Zone.Inside;
                }
                return Zone.Away;
            }
            if(!b.Locker && Planar(rel)<.67f*.67f)return Zone.Outside;
            return b.Distance<.95f*.95f?Zone.Outside:Zone.Away;
        }
        static bool InSwing(Binding b,Vector3 p)
        {
            if(!b.Locker&&b.Zone==Zone.Outside)return Math.Abs(b.Depth(p-b.Center))<.40f;
            float radius=Math.Max(b.Size.x,b.Size.z)+(b.Locker?.25f:.27f);
            return Planar(p-V(b.Data.pos))<radius*radius;
        }
        void Update()
        {
            if(!Ready)return;
            string who=player&&!string.IsNullOrWhiteSpace(userId)?userId:null;
            if(who!=activeUser){Disconnect();activeUser=who;}
            var p=player?transform.InverseTransformPoint(player.position):default;
            near.Clear();Binding cabin=null;
            double now=Now;
            if(now>hideAt)Message="";
            foreach(var b in all)
            {
                string id=b.Data.id;
                b.Zone=who==null?Zone.Away:Locate(b,p);
                var state=Service.Read(who,id,now);
                if(state.Mine)
                {
                    bool lost=b.Zone==Zone.Away&&(!b.Locker||state.Open);
                    bool outside=b.Zone==Zone.Outside&&!b.Locker;
                    if(lost||(outside&&state.Phase==Phase.Locked))
                    {
                        Service.Try(who,id,state.Version,Zone.Away,Operation.Leave,now,out _);
                        state=Service.Read(who,id,now);
                    }
                    else if(outside&&state.Phase==Phase.Leaving&&!InSwing(b,p))
                    {
                        Service.Try(who,id,state.Version,Zone.Outside,Operation.Release,now,out _);
                        state=Service.Read(who,id,now);
                    }
                }
                b.State=state;
                if(b.Zone==Zone.Outside || (b.Zone==Zone.Inside&&state.Mine))near.Add(b);
                if(!b.Locker&&state.Mine&&b.Zone==Zone.Inside)cabin=b;
                if(who==null||b.Zone==Zone.Away||!InSwing(b,p))
                    b.Motion=Mathf.MoveTowards(b.Motion,state.Open?1f:0f,Time.deltaTime*2.15f);
                b.Door.localRotation=b.Closed*Quaternion.Euler(0,b.Data.yaw*Mathf.SmoothStep(0,1,b.Motion),0);
                if(b.Water&&b.Water.activeSelf!=(state.Seconds>0))b.Water.SetActive(state.Seconds>0);
                if(b.Water&&state.Seconds>0)b.Water.transform.localPosition=b.WaterPos+new Vector3(0,-.032f*(float)((now*12)%1),0);
                if(b.Barrier)b.Barrier.enabled=!state.Mine&&(state.Open||b.Motion>0);
            }
            near.Sort(Compare);
            if(!near.Contains(manual))manual=null;
            if(cabin!=null){near.Clear();near.Add(cabin);manual=null;}
            current=manual??(near.Count>0?near[0]:null);
        }
        public void Next()
        {
            if(near.Count==0)return;
            current=manual=near[(near.IndexOf(current)+1)%near.Count];Message="";
        }
        public bool Act(Operation op)
        {
            var b=current;
            if(!Ready||b==null||!player||activeUser!=userId||!isActiveAndEnabled)return false;
            var p=transform.InverseTransformPoint(player.position);
            var zone=Locate(b,p);
            if(zone==Zone.Away||zone!=b.Zone||op==Operation.Leave)return false;
            if((b.State.Open&&b.Motion<1)||(!b.State.Open&&b.Motion>0))return false;
            if((op==Operation.Lock||op==Operation.Unlock||op==Operation.Take||op==Operation.Release)&&InSwing(b,p))
            {Message=zone==Zone.Inside?"Wejdź głębiej do kabiny.":"Odsuń się od drzwi.";hideAt=Now+2;return false;}
            bool ok=Service.Try(userId,b.Data.id,b.State.Version,zone,op,Now,out string info);
            Message=info;hideAt=Now+2.6;
            if(!ok)return false;
            b.State=Service.Read(userId,b.Data.id,Now);
            if(b.Water)b.Water.SetActive(b.State.Seconds>0);
            manual=op==Operation.Release?null:b;
            if(op==Operation.Change)
            {
                if(ChangeRequested!=null)ChangeRequested(userId,b.Data.id);
                else Message="Podłącz garderobę gracza.";
            }
            return true;
        }
        GUIStyle style;
        static readonly Color Navy=new Color32(9,44,48,248),Gold=new Color32(248,196,114,255),
            Teal=new Color32(28,93,96,255),Ivory=new Color32(252,244,223,255);
        static void Fill(Rect rect,Color color)
        {
            GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Text(Rect r,string label,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {
            style.fontSize=size;style.normal.textColor=color;style.alignment=align;
            GUI.Label(r,label,style);
        }
        bool Button(Rect r,string title,bool bright=false)
        {
            Fill(r,bright?Gold:Teal);
            Text(r,title,17,bright?Navy:Ivory,TextAnchor.MiddleCenter);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void OnGUI()
        {
            if(!showPanel||current==null||!player||activeUser!=userId)return;
            var safe=Screen.safeArea;
            float k=Mathf.Min(safe.width/538f,safe.height/380f);
            if(k<=0)return;
            var c=GUI.color;var m=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x+safe.width*.5f-259*k,Screen.height-safe.y-139*k,0),
                Quaternion.identity,new Vector3(k,k,1));
            if(style==null)style=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,clipping=TextClipping.Clip,richText=false};
            Fill(new Rect(0,0,518,129),Navy);
            Fill(new Rect(0,0,518,3),Gold);
            if(Garderoba&&Garderoba.Otwarta())
            {
                Text(new Rect(15,7,370,31),"Strój sportowy  /  kolor wstawek",19,Ivory);
                Text(new Rect(15,35,355,25),"Wybierz wariant stroju Braxa",15,Gold);
                if(Button(new Rect(372,11,134,47),"Anuluj"))Garderoba.Zamknij();
                else if(Button(new Rect(12,66,68,51),"‹"))Garderoba.Dalej(-1);
                else if(Button(new Rect(264,66,68,51),"›"))Garderoba.Dalej(1);
                else if(Button(new Rect(340,66,166,51),"Załóż",true)&&Garderoba.Zastosuj())
                {Message="Wstawki stroju • "+Garderoba.Nazwa;hideAt=Now+2.6;}
                Text(new Rect(84,66,176,51),Garderoba.Nazwa,18,Ivory,TextAnchor.MiddleCenter);
                GUI.matrix=m;GUI.color=c;
                return;
            }
            var b=current;var s=b.State;
            string state=s.Phase==Phase.Free?"Wolne":!s.Mine?"Zajęte":s.Phase==Phase.Locked?"Zamknięte":s.Phase==Phase.Leaving?"Wyjdź z kabiny":"Otwarte";
            Text(new Rect(15,7,355,31),b.Label+"   /   "+state,19,Ivory);
            string hint=b.Locker?(s.Bag?"Torba w szafce":(V(b.Data.pos).y>1.24f?"Górna szafka":"Dolna szafka")):
                b.Zone==Zone.Outside?"Wejdź po otwarciu drzwi":"Strefa prywatna";
            if(s.Seconds>0)hint="Woda płynie  •  "+s.Seconds+" s";
            Text(new Rect(15,35,355,25),Message!=""?Message:hint,15,Gold);
            if(near.Count>1&&Button(new Rect(372,11,134,47),"Następne ›"))Next();
            else
            {
                bool ActionAt(float x,float width,string title,Operation op,bool bold=false)
                {
                    if(!Button(new Rect(x,66,width,51),title,bold))return false;
                    Act(op);return true;
                }
                if((s.Open&&b.Motion<1)||(!s.Open&&b.Motion>0))Text(new Rect(16,66,480,51),"Poczekaj na drzwi…",18,Ivory);
                else if(s.Phase==Phase.Free)ActionAt(12,494,b.Locker?"Zajmij i otwórz":"Otwórz dla siebie",Operation.Take,true);
                else if(!s.Mine)Text(new Rect(16,66,480,51),"Wybierz wolne miejsce",18,Ivory);
                else if(b.Locker)
                {
                    if(!s.Open)ActionAt(12,494,"Otwórz swoją szafkę",Operation.Unlock,true);
                    else if(!ActionAt(12,173,s.Bag?"Odbierz torbę":"Schowaj torbę",s.Bag?Operation.Collect:Operation.Deposit))
                    {
                        if(!ActionAt(193,154,"Zamknij",Operation.Lock,true)&&!s.Bag)ActionAt(355,151,"Zwolnij",Operation.Release);
                    }
                }
                else if(b.Zone==Zone.Outside)ActionAt(12,494,"Zwolnij kabinę",Operation.Release);
                else if(s.Phase==Phase.Open)ActionAt(12,494,"Zamknij na zamek",Operation.Lock,true);
                else if(s.Phase==Phase.Leaving)Text(new Rect(16,66,480,51),"Wyjdź na korytarz",18,Ivory);
                else
                {
                    bool shower=b.Data.kind=="shower",water=s.Seconds>0;
                    if(!ActionAt(12,252,shower?(water?"Zakręć wodę":"Odkręć wodę"):"Zmień strój",
                        shower?(water?Operation.WaterOff:Operation.WaterOn):Operation.Change,true))
                        ActionAt(272,234,"Otwórz i wyjdź",Operation.Unlock);
                }
            }
            GUI.matrix=m;GUI.color=c;
        }
    }
}
