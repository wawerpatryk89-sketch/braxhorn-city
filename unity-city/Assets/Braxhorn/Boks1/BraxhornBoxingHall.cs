using System;
using System.Collections.Generic;
using UnityEngine;

// Gra przyjmuje sesję wyłącznie po udanym uruchomieniu własnej mechaniki.
public interface IBraxBoxingActions
{
    bool TryBegin(BraxhornBoxingHall.Use use);
    void End(BraxhornBoxingHall.Use use, bool cancelled);
}

[DisallowMultipleComponent]
public sealed class BraxhornBoxingHall : MonoBehaviour
{
    [Serializable] public class Box { public string node; public float x,y,z,sx,sy,sz,yaw; }
    [Serializable] public class Move { public string node,id; public float dx,dy,dz; }
    [Serializable] public class Rope { public string node; public float ax,az,bx,bz,nx,nz,radius; public float[] levels; }
    [Serializable] public class Bag { public string node,upperCord,lowerCord; public float top,bottom,radius,inset; }
    [Serializable] public class Point
    {
        public string id,kind,label,node,node2;
        public float x,y,z,yaw,ax,ay,az;
        public Vector3 Feet { get { return new Vector3(x,y,z); } }
        public Vector3 Anchor { get { return new Vector3(ax,ay,az); } }
    }
    [Serializable] public class Config { public Box[] boxes; public Move[] moves; public Rope[] ropes; public Bag[] bags; public Point[] points; }
    [Serializable] class Door
    {
        public Rigidbody body;
        public Vector3 origin,slide;
    }
    [Serializable] class Cord
    {
        public Transform t;
        public Vector3 axis,scale;
        public Quaternion rotation;
        public void Init(Transform cord, Transform ball)
        {
            t=cord; axis=ball.position-t.position; rotation=t.rotation; scale=t.localScale;
        }
        public void Follow(Vector3 point,float inset,Quaternion swing)
        {
            Vector3 dir=point-swing*(axis.normalized*inset)-t.position;
            t.rotation=Quaternion.FromToRotation(axis,dir)*rotation;
            Vector3 s=scale;
            s.y*=Mathf.Max(.01f,dir.magnitude)/Mathf.Max(.01f,axis.magnitude-inset);
            t.localScale=s;
        }
    }
    [Serializable] class Elastic
    {
        public Transform ball;
        public Vector3 origin;
        public Quaternion rest;
        public Cord upper=new Cord(), lower=new Cord();
        public float inset,length;
        public void Follow()
        {
            var swing=ball.rotation*Quaternion.Inverse(rest);
            Vector3 v=swing*Vector3.down;
            v.y=0;
            Vector3 next=origin+v*length;
            if ((ball.position-next).sqrMagnitude<1e-10f) return;
            ball.position=next;
            upper.Follow(next,inset,swing);
            lower.Follow(next,inset,swing);
        }
    }

    [SerializeField,HideInInspector] TextAsset source;
    [SerializeField,HideInInspector] Door[] doors;
    [SerializeField,HideInInspector] Elastic[] elastic;
    [SerializeField,HideInInspector] Boks1Lina[] sides;
    [SerializeField,HideInInspector] Transform[] previews;
    [SerializeField,HideInInspector] Vector3 threshold;
    [SerializeField,HideInInspector] BoksRoundTimer timer;
    public BoksRoundTimer Timer {get{return timer;}}
    public MonoBehaviour actions;
    [Min(.1f)] public float reach=1.2f;
    [Min(.2f)] public float slideSeconds=.65f;
    public bool automatic=true;
    [NonSerialized] public Transform walker;
    public Point[] Points { get; private set; }
    public bool Ready { get { return Points!=null; } }
    public float DoorFraction {get; private set;}
    bool open;
    float findAfter;
    readonly Dictionary<string,Transform> nodes=new Dictionary<string,Transform>();
    readonly Dictionary<string,Point> points=new Dictionary<string,Point>();
    readonly List<Use> sessions=new List<Use>();
    static void Check(bool ok,string detail) { if(!ok) throw new ArgumentException(detail); }
    Transform Node(string key)
    {
        Transform t;
        Check(!string.IsNullOrEmpty(key) && nodes.ContainsKey(key),"Brak węzła "+key);
        t=nodes[key]; Check(t!=null,"Powtórzony węzeł "+key); return t;
    }
    void Awake() { if (source && !Ready) Initialize(source); }
    bool started;
    void Start() { started=true; if(Ready) ColourRopes(); }
    public bool Initialize(TextAsset json)
    {
        if(Ready) return source==json;
        try
        {
            Check(json && (!source || source==json),"Niewłaściwy JSON");
            Config d=JsonUtility.FromJson<Config>(json.text);
            Check(d!=null && d.boxes!=null && d.points!=null && d.moves.Length==2 &&
                  d.bags.Length==16 && d.ropes.Length==8,"Brakuje danych BOKS1");
            Vector3 scale=transform.lossyScale;
            float k=scale.x;
            Check(k>0 && Mathf.Abs(k-scale.y)<.0001f && Mathf.Abs(k-scale.z)<.0001f &&
                  Vector3.Dot(transform.up,Vector3.up)>.99999f,"Pozioma podstawa i jednolita skala");
            nodes.Clear(); points.Clear();
            foreach(var t in GetComponentsInChildren<Transform>(true))
                nodes[t.name]=nodes.ContainsKey(t.name)?null:t;
            foreach(var p in d.points)
            {
                Check(!string.IsNullOrEmpty(p.id) && !string.IsNullOrEmpty(p.kind),"Pusty punkt");
                points.Add(p.id,p);
                if(p.kind=="Pads" || p.kind=="Bag") Node(p.node);
                if(p.kind=="Pads" && !string.IsNullOrEmpty(p.node2)) Node(p.node2);
            }
            if (!source)
            {
                var names=new HashSet<string>();
                foreach(var m in d.moves)
                    Check(names.Add(m.node) && Node(m.node) && m.id=="Door" &&
                         new Vector3(m.dx,m.dy,m.dz).sqrMagnitude>0,"Drzwi "+m.node);
                foreach(var b in d.boxes)
                    Check(b.sx>0 && b.sy>0 && b.sz>0 && (string.IsNullOrEmpty(b.node)||Node(b.node)),"Box "+b.node);
                foreach(var r in d.ropes)
                    Check(names.Add(r.node) && Node(r.node).GetComponentInChildren<Renderer>(true) && r.radius>0 &&
                          r.levels.Length==4 && r.levels[3]>r.levels[0],"Liny "+r.node);
                int doubleEnds=0;
                foreach(var b in d.bags)
                {
                    Check(names.Add(b.node) && Node(b.node) && b.radius>0 && b.bottom>b.top,"Worek "+b.node);
                    if(!string.IsNullOrEmpty(b.upperCord)||!string.IsNullOrEmpty(b.lowerCord))
                    {
                        Check(Node(b.upperCord) && Node(b.lowerCord),"Gumy "+b.node);
                        doubleEnds++;
                    }
                }
                Check(doubleEnds==3,"Oczekiwano trzech podwójnych gum");
                if(nodes.ContainsKey("TimerFace"))
                {
                    var face=Node("TimerFace");
                    Material led=null;
                    foreach(var r in GetComponentsInChildren<Renderer>(true))
                    {
                        foreach(var m in r.sharedMaterials)
                            if(m && m.name.IndexOf("M_light",StringComparison.OrdinalIgnoreCase)>=0){led=m;break;}
                        if(led)break;
                    }
                    Check(led,"Brak M_light do zegara rund");
                    timer=face.gameObject.AddComponent<BoksRoundTimer>();timer.lightMaterial=led;
                }
                Build(d,k);
                source=json;
            }
            else Check(doors.Length==2 && sides.Length==8 && elastic.Length==3,"Niepełny zapis montażu");
            Points=d.points;
            return true;
        }
        catch(Exception e) { Debug.LogError("BOKS1. "+e.Message,this); return false; }
    }
    GameObject Child(Transform parent,string title,Vector3 center,Quaternion rot)
    {
        var go=new GameObject(title); go.layer=gameObject.layer;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=center; go.transform.localRotation=rot;
        return go;
    }
    void Build(Config d,float k)
    {
        doors=new Door[d.moves.Length];
        for(int i=0;i<doors.Length;i++)
        {
            var m=d.moves[i]; var t=Node(m.node);
            var rb=t.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic=true; rb.useGravity=false;
            doors[i]=new Door {body=rb,origin=t.localPosition,slide=new Vector3(m.dx,m.dy,m.dz)};
            threshold+=transform.InverseTransformPoint(t.position)*.5f;
        }
        int id=0;
        foreach(var b in d.boxes)
        {
            var parent=string.IsNullOrEmpty(b.node)?transform:Node(b.node);
            var go=Child(parent,"B1 "+(++id),new Vector3(b.x,b.y,b.z),Quaternion.AngleAxis(b.yaw,Vector3.up));
            go.AddComponent<BoxCollider>().size=new Vector3(b.sx,b.sy,b.sz);
        }
        var list=new List<Elastic>();
        foreach(var b in d.bags)
        {
            var t=Node(b.node);
            var c=t.gameObject.AddComponent<CapsuleCollider>();
            c.radius=b.radius;
            c.height=Mathf.Max(2*b.radius,b.bottom-b.top);
            c.center=Vector3.down*((b.top+b.bottom)*.5f);
            var bag=t.gameObject.AddComponent<BraxWorek>();
            bag.gora=b.top*k; bag.dol=b.bottom*k; bag.promien=b.radius*k;
            bag.dlugosc=Mathf.Max(.5f,(bag.gora+bag.dol)*.5f);
            if(b.radius<.18f) {bag.silaCiosu=1.85f;bag.silaKopu=2.35f;bag.tlumienie=2.5f;}
            if(!string.IsNullOrEmpty(b.upperCord))
            {
                var e=new Elastic {ball=t,rest=t.rotation,origin=t.position,inset=b.inset*k,length=.48f*k};
                e.upper.Init(Node(b.upperCord),t); e.lower.Init(Node(b.lowerCord),t); list.Add(e);
            }
        }
        elastic=list.ToArray();
        sides=new Boks1Lina[8]; previews=new Transform[8];
        for(int i=0;i<sides.Length;i++)
        {
            var r=d.ropes[i];
            var preview=previews[i]=Node(r.node);
            var src=preview.GetComponentsInChildren<Renderer>(true);
            var go=new GameObject("B1 live "+r.node);
            go.SetActive(false);
            // Boks1Lina zapisuje pozycje wierzchołków bezpośrednio we współrzędnych świata.
            go.transform.SetParent(transform,true); go.layer=gameObject.layer;
            var mr=go.AddComponent<MeshRenderer>(); mr.sharedMaterial=src[0].sharedMaterial;
            var side=sides[i]=go.AddComponent<Boks1Lina>();
            var a=new Vector3(r.ax,0,r.az);var b=new Vector3(r.bx,0,r.bz);
            var n=new Vector3(r.nx,0,r.nz).normalized;
            side.a=transform.TransformPoint(a); side.a.y=0;
            side.b=transform.TransformPoint(b); side.b.y=0;
            side.naZewnatrz=transform.TransformDirection(n);
            side.promien=r.radius*k; side.maksUgiecie=.20f*k;
            side.wysokosci=new float[4];
            for(int j=0;j<4;j++) side.wysokosci[j]=transform.TransformPoint(Vector3.up*r.levels[j]).y;
            var mid=(a+b)*.5f+n*.24f+Vector3.up*((r.levels[0]+r.levels[3])*.5f);
            Child(transform,"kolizja lin "+r.node,mid,Quaternion.LookRotation(n)).AddComponent<BoxCollider>().size=
                new Vector3((b-a).magnitude+.48f,r.levels[3]-r.levels[0]+.4f,.08f);
            foreach(var renderer in src) renderer.enabled=false;
            go.SetActive(true);
            if(!Application.isPlaying) side.Zbuduj();
        }
        if(!Application.isPlaying || started) ColourRopes();
    }
    // Zachowanie pasów kolorów z BOKS1. Boks1Lina aktualizuje same pozycje wierzchołków.
    void ColourRopes()
    {
        for(int i=0;i<sides.Length;i++)
        {
            var side=sides[i]; var mesh=side.GetComponent<MeshFilter>().sharedMesh;
            if(!mesh || mesh.subMeshCount!=1) continue;
            Material white=null,red=null,blue=null;
            foreach(var original in previews[i].GetComponentsInChildren<Renderer>(true))
            foreach(var m in original.sharedMaterials)
            {
                if(!m) continue;
                var name=m.name.ToLowerInvariant();
                if(name.Contains("snow")) white=m;
                if(name.Contains("scarlet")) red=m;
                if(name.Contains("cobalt")) blue=m;
            }
            if(!white || !blue) continue;
            var tris=mesh.triangles;
            int perLevel=side.odcinki*side.boki*6;
            if(tris.Length<4*perLevel) continue;
            var groups=new List<int>[] {new List<int>(),new List<int>(),new List<int>()};
            bool first=previews[i].name.Contains("Ring01");
            for(int j=0;j<tris.Length;j++)
            {
                int level=j/perLevel;
                groups[level==0||(!first && level==2)?1:(first && level==3 && red?2:0)].Add(tris[j]);
            }
            mesh.subMeshCount=groups[2].Count>0?3:2;
            for(int j=0;j<mesh.subMeshCount;j++) mesh.SetTriangles(groups[j],j,false);
            side.GetComponent<MeshRenderer>().sharedMaterials=mesh.subMeshCount==3?
                new []{white,blue,red}:new []{white,blue};
        }
    }
    // Odwołania do postaci są wyłącznie runtime. Podział sceny nie wiąże hali z graczem.
    sealed class Fighter
    {
        public Transform actor;
        public CapsuleCollider explicitBody;
        CharacterController controller;
        CapsuleCollider capsule;
        public bool Bind(Transform root,CapsuleCollider chosen)
        {
            if(ReferenceEquals(actor,root) && ReferenceEquals(explicitBody,chosen))return false;
            actor=root;explicitBody=chosen;
            controller=actor?actor.GetComponent<CharacterController>():null;
            capsule=chosen?chosen:(actor?actor.GetComponent<CapsuleCollider>():null);
            return true;
        }
        public Boks1Lina.Body Read()
        {
            var d=new Boks1Lina.Body();
            if(!actor || !actor.gameObject.activeInHierarchy)return d;
            Transform t=null; Vector3 localCenter=Vector3.up*0f; float r=0,h=0;
            if(capsule && capsule.enabled && capsule.gameObject.activeInHierarchy && (explicitBody || !controller || !controller.enabled))
            {
                t=capsule.transform;
                localCenter=capsule.center;r=capsule.radius;h=capsule.height;
                if(capsule.direction!=1 || Mathf.Abs(t.up.y)<.99f)
                {
                    // Dla pochyłej lub poziomej kapsuły uwzględnij rzeczywistą wysokość obrysu.
                    var bb=capsule.bounds;
                    d.center=bb.center; d.radius=Mathf.Min(bb.extents.x,bb.extents.z);
                    d.bottom=bb.min.y; d.top=bb.max.y;
                    return d;
                }
            }
            else if(controller && controller.enabled && controller.gameObject.activeInHierarchy)
            {
                t=controller.transform;
                localCenter=controller.center;r=controller.radius;h=controller.height;
            }
            if(t)
            {
                Vector3 s=t.lossyScale;
                d.radius=r*Mathf.Max(Mathf.Abs(s.x),Mathf.Abs(s.z));
                d.center=t.TransformPoint(localCenter);
                float half=Mathf.Max(d.radius,h*Mathf.Abs(s.y)*.5f);
                d.bottom=d.center.y-half;d.top=d.center.y+half;
            }
            else
            {
                // Brak aktywnego kontrolera. Korzeń ma być na poziomie stóp.
                d.radius=.35f;d.center=actor.position;
                d.bottom=d.center.y;d.top=d.bottom+2.25f;
            }
            return d;
        }
    }
    readonly Fighter firstFighter=new Fighter(),secondFighter=new Fighter();
    bool customFirst;
    public void SetRingFighters(Transform first,Transform second,
        CapsuleCollider firstCapsule=null,CapsuleCollider secondCapsule=null)
    {
        customFirst=first!=null;
        Transform primary=customFirst?first:walker;
        if(primary==second) second=null;
        bool changed=firstFighter.Bind(primary,primary?firstCapsule:null);
        changed|=secondFighter.Bind(second,second?secondCapsule:null);
        if(changed)ResetRopes();
    }
    void ResetRopes()
    {
        if(sides!=null)foreach(var side in sides)if(side)side.Wyprostuj();
    }
    void UpdateRopes()
    {
        if(customFirst && !firstFighter.actor)customFirst=false;
        bool changed=false;
        Transform automaticActor=walker?walker:null;
        if(!customFirst && !ReferenceEquals(firstFighter.actor,automaticActor))
            changed=firstFighter.Bind(automaticActor,null);
        if(!secondFighter.actor || secondFighter.actor==firstFighter.actor)
            changed|=secondFighter.Bind(null,null);
        if(changed)ResetRopes();
        var one=firstFighter.Read();
        var two=secondFighter.Read();
        float dt=Time.deltaTime;
        foreach(var side in sides)side.Krok(one,two,dt);
    }
    public void SetDoor(bool opened) { open=opened; }
    void FixedUpdate()
    {
        if(!Ready) return;
        if ((automatic || !customFirst) && !walker && Time.unscaledTime>=findAfter)
        {
            findAfter=Time.unscaledTime+2;
#if UNITY_2023_1_OR_NEWER
            var p=FindAnyObjectByType<BraxGymPlayer>();
#else
            var p=FindObjectOfType<BraxGymPlayer>();
#endif
            if(p) walker=p.transform;
        }
        if(automatic && walker)
        {
            var delta=transform.InverseTransformPoint(walker.position)-threshold;
            bool by=Mathf.Abs(delta.y)<2.9f && Mathf.Abs(delta.x)<2.4f;
            if(by && Mathf.Abs(delta.z)<3.3f) open=true;
            else if(!by || Mathf.Abs(delta.z)>4.1f) open=false;
        }
        var goal=open?1f:0f;
        if(DoorFraction==goal) return;
        DoorFraction=Mathf.MoveTowards(DoorFraction,goal,Time.fixedDeltaTime/Mathf.Max(.2f,slideSeconds));
        foreach(var d in doors)
        {
            var local=d.origin+d.slide*Mathf.SmoothStep(0,1,DoorFraction);
            d.body.MovePosition(d.body.transform.parent.TransformPoint(local));
        }
    }

    internal class Held
    {
        internal Transform item,socket;
        Vector3 position;
        Quaternion rotation;
        internal Held(Transform t,Transform target)
        {
            item=t; socket=target; position=t.localPosition; rotation=t.localRotation;
        }
        internal bool Follow()
        {
            if(!item || !socket || !socket.gameObject.activeInHierarchy) return false;
            item.SetPositionAndRotation(socket.position,socket.rotation); return true;
        }
        internal void Return()
        {
            if(!item) return;
            item.localPosition=position; item.localRotation=rotation;
        }
    }
    public sealed class Use
    {
        public readonly BraxhornBoxingHall Hall;
        public readonly Transform Player;
        public readonly Point Point;
        public Point Mat {get; internal set;}
        public Vector3 Approach { get { return Hall.transform.TransformPoint(Point.Feet); } }
        public Vector3 Target { get { return Hall.transform.TransformPoint(Point.Anchor); } }
        public Quaternion Facing { get { return Hall.transform.rotation*Quaternion.AngleAxis(Point.yaw,Vector3.up); } }
        internal readonly MonoBehaviour receiver;
        internal bool accepted;
        internal Held first,second;
        internal Use(BraxhornBoxingHall hall,Point point,Transform actor)
        { Hall=hall; Point=point; Player=actor; receiver=hall.actions; }
        // Gniazda zawierają korektę obrotu i przesunięcia pod istniejącą animację.
        public bool Equip(Transform socket,Transform other=null)
        {
            if(Point.kind!="Pads" || first!=null || !Hall.sessions.Contains(this) || !socket) return false;
            bool pair=!string.IsNullOrEmpty(Point.node2);
            if(pair && (!other || other==socket)) return false;
            first=new Held(Hall.Node(Point.node),socket);
            if(pair) second=new Held(Hall.Node(Point.node2),other);
            return Follow();
        }
        internal bool Follow() {return first!=null && first.Follow() && (second==null || second.Follow());}
        internal bool Reserves(string node)
        {return Point.kind=="Pads" && !string.IsNullOrEmpty(node) && (Point.node==node || Point.node2==node);}
    }
    bool Near(Point p,Transform who)
    {
        var delta=transform.InverseTransformPoint(who.position)-p.Feet;
        return delta.sqrMagnitude<=reach*reach;
    }
    public Use Current(Transform actor)
    {
        foreach(var u in sessions) if(u.Player==actor) return u;
        return null;
    }
    public bool IsBusy(string id)
    {
        foreach(var u in sessions) if(u.Point.id==id || (u.Mat!=null && u.Mat.id==id)) return true;
        return false;
    }
    public bool TryUse(string id,Transform actor)
    {
        Point point;
        if(!Ready || !isActiveAndEnabled || !actor || !actor.gameObject.activeInHierarchy ||
           string.IsNullOrEmpty(id) || !points.TryGetValue(id,out point) || !Near(point,actor)) return false;
        if(point.kind=="Door") {SetDoor(true);return true;}
        if(point.kind=="Timer" && timer && timer.isActiveAndEnabled) {timer.Toggle();return true;}
        if(!actions || !actions.isActiveAndEnabled || !(actions is IBraxBoxingActions) || IsBusy(id)) return false;
        var held=Current(actor);
        if(held!=null)
        {
            var mat=held.receiver as IBraxBoxingMat;
            if(point.kind!="Mat" || held.Point.kind!="Pads" || !held.accepted || held.Mat!=null || mat==null) return false;
            held.Mat=point;
            try { if(mat.TryStartMat(held)) return sessions.Contains(held); }
            catch(Exception e) {Debug.LogException(e,this);}
            held.Mat=null;
            return false;
        }
        if(point.kind=="Pads")
            foreach(var u in sessions) if(u.Reserves(point.node) || u.Reserves(point.node2)) return false;
        var use=new Use(this,point,actor);
        sessions.Add(use);
        try
        {
            bool ok=((IBraxBoxingActions)use.receiver).TryBegin(use);
            if(!sessions.Contains(use)) return false;
            use.accepted=ok;
            if(ok && (point.kind!="Pads" || use.Follow())) return true;
        }
        catch(Exception e) {Debug.LogException(e,this);}
        Release(use,true); return false;
    }
    public bool ReturnPads(Transform actor)
    {
        var u=Current(actor);
        return u!=null && u.Point.kind=="Pads" && actor && Near(u.Point,actor) && Release(u,false);
    }
    public bool Exit(Transform actor) {return Release(Current(actor),false);}
    public bool Cancel(Transform actor) {return Release(Current(actor),true);}
    bool Release(Use u,bool cancelled)
    {
        if(u==null || !sessions.Remove(u)) return false;
        if(u.first!=null) u.first.Return();
        if(u.second!=null) u.second.Return();
        if(u.accepted && u.receiver)
            try {((IBraxBoxingActions)u.receiver).End(u,cancelled);}
            catch(Exception e) {Debug.LogException(e,this);}
        return true;
    }
    void LateUpdate()
    {
        if(!Ready) return;
        UpdateRopes();
        foreach(var e in elastic) e.Follow();
        for(int i=sessions.Count-1;i>=0;i--)
        {
            if(i>=sessions.Count) continue;
            var u=sessions[i];
            if(!u.Player || !u.Player.gameObject.activeInHierarchy || !u.receiver || !u.receiver.isActiveAndEnabled ||
               (u.Point.kind=="Pads" && !u.Follow())) Release(u,true);
        }
    }
    void OnDisable()
    {
        while(sessions.Count>0) Release(sessions[sessions.Count-1],true);
        customFirst=false;firstFighter.Bind(null,null);secondFighter.Bind(null,null);
        ResetRopes();
    }
}

public interface IBraxBoxingMat
{
    bool TryStartMat(BraxhornBoxingHall.Use equipped);
}
