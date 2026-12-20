using UnityEngine;
using System;
using System.Collections.Generic;
using E = BraxMmaRound.Exercise;

// Cała akademia zajmuje jedno miejsce w rejestrze interakcji miasta.
public sealed partial class BraxMmaAcademy : MonoBehaviour, IBraxInterakcja
{
    public Transform[] rig;
    public GameObject inside;
    const string SaveKey="Brax.MM127.MMA.v1.";
    static readonly string[] Targets={"bag1","bag2","bag3","bag4","bag5","speed1","speed2","speed3","speed4","speed5","dummy1","dummy2"};
    static readonly string[] Areas={"PRAWO","TYŁ SALI","LEWO","WEJŚCIE"};
    static readonly string[] Programs={"MMA","BOKS","KOPNIĘCIA"};
    static readonly string[] Titles={"","OKTAGON","TECHNIKA","RUSZ NA MATĘ","WOREK","GRUSZKA","MANEKIN","SZTANGA","HANTLE","KETTLE"};
    static readonly string[] Gear={"bez wypożyczenia","rękawice bokserskie","rękawice MMA","ochraniacze piszczeli"};
    static readonly int[] Times={60,180,300};
    enum Use {None,Start,Stop,Rep,Reception,Gear,Drink,Coach,Locker,Water,Sauna,Cold,Bench,Leave}
    struct ActionPoint
    {
        public Use use;public string id,label;public E exercise;public Vector3 pos;
        public ActionPoint(Use u,string text,string key,Vector3 p,E mode=E.None)
        {use=u;id=key;label=text;pos=p;exercise=mode;}
    }
    sealed class Pivot
    {
        public readonly Transform t;
        public readonly Vector3 rest;
        public Vector3 velocity,angle;
        public BraxMmaBag bag;
        public float open;
        public Pivot(Transform tr){t=tr;rest=tr.localPosition;}
    }
    readonly Dictionary<string,Pivot> parts=new Dictionary<string,Pivot>();
    readonly List<string> lockers=new List<string>();
    readonly List<string> wet=new List<string>();
    readonly BraxMmaRound state=new BraxMmaRound();
    BraxGymPlayer player;
    string station="",locker="",stored="",running="",rest="";
    Vector3 origin,returnTo;
    int timeMode=2,program,gear,reserve,best;
    float searchAt,showAt,waterEnd,nextRecovery,nextEffect,sinceLift=10,restTime;
    bool wasNear,valid;
    int upper;
    AudioSource speaker;
    AudioClip[] sounds;
    Renderer originalTime;
    GameObject board;
    Mesh timer,ringMesh;
    GameObject matTarget;
    string moving="";
    int shown=-1;
    readonly List<Vector3> digitV=new List<Vector3>(132);
    readonly List<int> digitI=new List<int>(420);
    static readonly byte[] patterns={63,6,91,79,102,109,125,7,127,111};

    void Awake()
    {
        if(rig==null||rig.Length!=112||!inside){enabled=false;return;}
        foreach(var p in rig)
        {
            if(!p){enabled=false;return;}
            var entry=new Pivot(p);
            if(p.name.StartsWith("bag",StringComparison.Ordinal))entry.bag=new BraxMmaBag(int.Parse(p.name.Substring(3)));
            parts.Add(p.name,entry);
            if(p.name.StartsWith("locker",StringComparison.Ordinal))lockers.Add(p.name);
            if(p.name.StartsWith("tap",StringComparison.Ordinal)||p.name.StartsWith("shower",StringComparison.Ordinal))
            {wet.Add(p.name);p.gameObject.SetActive(false);}
        }
        valid=parts.ContainsKey("score")&&lockers.Count==52&&wet.Count==12;
        if(!valid){enabled=false;return;}
        timeMode=Mathf.Clamp(PlayerPrefs.GetInt(SaveKey+"time",2),0,2);
        program=Mathf.Clamp(PlayerPrefs.GetInt(SaveKey+"plan",0),0,2);
        best=PlayerPrefs.GetInt(SaveKey+"best",0);
        SetDetail(false);
    }
    void OnEnable()
    {
        if(!valid)return;
        BraxInterakcje.Dodaj(this);
        BraxGymPlayer.OnCios+=Hit;
    }
    void OnDisable()
    {
        BraxGymPlayer.OnCios-=Hit;
        if(!valid)return;
        BraxInterakcje.Usun(this);
        Stop(false);Water("");Leave(true);ResetAll();
        if(speaker)speaker.Stop();if(strikeSource)strikeSource.Stop();
    }
    void OnDestroy()
    {
        if(timer)Destroy(timer);
        if(ringMesh)Destroy(ringMesh);
        if(sounds!=null)foreach(var c in sounds)if(c)Destroy(c);
    }
    void ResetAll()
    {
        foreach(var entry in parts)
        {
            var j=entry.Value;if(j.bag!=null)j.bag.Reset();j.open=0;j.angle=j.velocity=Vector3.zero;
            j.t.localPosition=j.rest;j.t.localRotation=Quaternion.identity;
        }
        EndClub();locker="";moving="";sinceLift=10;wasNear=false;SetDetail(false);
    }
    void SetDetail(bool on)
    {
        inside.SetActive(on);
        foreach(var j in rig)
            if(!j.name.StartsWith("front",StringComparison.Ordinal)&&!wet.Contains(j.name))
                j.gameObject.SetActive(on);
    }
    BraxGymPlayer Player()
    {
        if(!player&&Time.unscaledTime>=searchAt)
        {
            searchAt=Time.unscaledTime+1;
            player=FindObjectOfType<BraxGymPlayer>();
        }
        return player;
    }
    bool Free()
    {
        return player&&player.ready&&!player.Martwy&&!player.Wstrzymany&&!player.vessel&&!player.seat&&!player.championsCar&&!player.Swimming;
    }
    static float D(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
    static Vector3 P(float x,float z){return new Vector3(x,.04f,z);}
    static bool Within(Vector3 p,float x,float z,float r){return D(p,P(x,z))<r*r;}
    static bool Cage(Vector3 p,float x,float z,float side)
    {
        float a=Mathf.Abs(p.x-x),c=Mathf.Abs(p.z-z);
        return a<side&&c<side&&a+c<side*1.4142136f;
    }
    ActionPoint Station(Vector3 p)
    {
        if(!valid||!enabled||Mathf.Abs(p.x)>20||p.z<.1f||p.z>30.2f||p.y>3.1f||p.y<-.53f)
            return default(ActionPoint);
        if(!string.IsNullOrEmpty(rest))return new ActionPoint(Use.Leave,"ZAKOŃCZ ODPOCZYNEK",rest,p);
        if(state.Active)
        {
            if(state.Weight)return new ActionPoint(Use.Rep,"POWTÓRZENIE",station,p);
            return new ActionPoint(Use.Stop,"ZAKOŃCZ RUNDĘ",station,p);
        }
        if(running!=""&&D(parts[running].rest,p)<2.6f)return new ActionPoint(Use.Water,"ZAKRĘĆ WODĘ",running,p);
        if(p.z<6.28f)
        {
            if(p.x<-3.64f&&p.x>-9.33f&&p.z>1.44f)return new ActionPoint(Use.Reception,"WYBIERZ CZAS RUNDY","",p);
            if(p.x<-10.71f&&p.z>1.1f)return new ActionPoint(Use.Gear,"WYPOŻYCZ / ZWRÓĆ SPRZĘT","",p);
            if(p.x>14.58f&&p.z>3.23f)return new ActionPoint(Use.Drink,p.x<16.22f?"WODA":p.x<17.83f?"NAPÓJ":"KOKTAJL","",p);
            if(p.x>3.73f&&p.x<13.728f&&p.z>2)return new ActionPoint(Use.Bench,"ODPOCZNIJ W SALONIE","salon",p);
        }
        if(p.z>=24.21f)
        {
            if(p.x>10.06f)return new ActionPoint(Use.Coach,"ZMIEŃ PLAN Z TRENEREM","",p);
            string id=null;float nearest=2.025f;
            foreach(var k in wet)
            {
                float d=D(p,parts[k].rest);
                if(d<nearest){nearest=d;id=k;}
            }
            if(id!=null)return new ActionPoint(Use.Water,id.StartsWith("tap")?"UMYJ RĘCE":"PRYSZNIC",id,parts[id].rest);
            if(p.x>0)
            {
                if(p.x>4.852f&&p.z>27.1f)return new ActionPoint(Use.Sauna,"SAUNA","sauna",p);
                if(Within(p,2.322f,27.25f,1.8f))return new ActionPoint(Use.Cold,"KĄPIEL CHŁODZĄCA","ice",p);
            }
            else
            {
                float x0=p.x<-10?-20:-10;
                if(p.z>28.045f&&p.x<x0+6.64f)
                {
                    int i=Mathf.Clamp(Mathf.RoundToInt((p.x-x0-.446f)/.498f),0,12)*2+(x0<-10?1:27);
                    string key=locker!=""?locker:"locker"+(i+upper);
                    string label=(key==locker?"ZAMKNIJ ":"OTWÓRZ ")+"SZAFKĘ "+key.Substring(6);
                    return new ActionPoint(Use.Locker,label,key,p);
                }
                if(p.x<x0+5.98f&&Mathf.Abs(p.z-27.39f)<1.13f)return new ActionPoint(Use.Bench,"ODPOCZNIJ NA ŁAWCE","bench",p);
            }
        }
        if(Cage(p,0,15.6f,4.485f))return StartPoint(E.Main,"main",P(0,15.6f));
        if(Cage(p,-12.69f,17.9f,2.983f))return StartPoint(E.Technique,"tech",P(-12.69f,17.9f));
        string near=null;float dBest=3.75f;
        foreach(var k in Targets)
        {
            var pos=parts[k].rest;
            float d=D(p,pos);
            if(d<dBest){near=k;dBest=d;}
        }
        if(near!=null)return StartPoint(near.StartsWith("bag")?E.Heavy:near.StartsWith("dummy")?E.Dummy:E.Speed,near,parts[near].rest);
        if(p.x>7.35f&&p.z>12.08f&&p.z<23.233f)return StartPoint(E.Ground,"mat",P(13.414f,17.603f));
        if(p.x<-8.61f&&p.z>6.44f&&p.z<8.533f)
        {
            bool kettle=p.x<-14.9f;
            int i=kettle?Mathf.Clamp(Mathf.RoundToInt((p.x+18.475f)/.531f),0,5):
                p.x<-11.65f?Mathf.Clamp(Mathf.RoundToInt((p.x+13.974f)/.269f),0,7):
                8+Mathf.Clamp(Mathf.RoundToInt((p.x+11.285f)/.269f),0,7);
            string k=(kettle?"bell":"db")+i;
            return StartPoint(kettle?E.Kettles:E.Dumbbells,k,p);
        }
        if(p.x<-10.612f&&p.z>=8.533f&&p.z<12.588f)return StartPoint(E.Bench,p.x<-15.22f?"bar1":"bar2",p);
        return default(ActionPoint);
    }
    static ActionPoint StartPoint(E e,string id,Vector3 p){return new ActionPoint(Use.Start,"TRENUJ • "+Titles[(int)e],id,p,e);}
    public string Kontekst(Vector3 p)
    {
        if(!Player()||!Free())return "";
        var local=transform.InverseTransformPoint(p);return ClubPrompt(local)??Station(local).label??"";
    }
    public bool Wykonaj(Vector3 p)
    {
        if(!Player()||!Free())return false;
        Vector3 loc=transform.InverseTransformPoint(p);
        if(ClubInteract(loc))return true;
        menu=eligible=false;var s=Station(loc);
        switch(s.use)
        {
            case Use.Start:
                station=s.id;origin=s.pos;
                if(!state.Begin(s.exercise,Times[timeMode],gear==1?1:gear==3?2:program))
                {Tell("ODPOCZNIJ LUB NAPIJ SIĘ WODY");return true;}
                if(state.Mode==E.Ground)ShowMatTarget();
                showAt=0;Sound(1);Clock(state.Seconds);Tell(Titles[(int)s.exercise]+"   •   "+ClockText(state.Seconds));break;
            case Use.Leave:Leave(true);Tell("KONIEC ODPOCZYNKU");break;
            case Use.Stop: Stop(true);break;
            case Use.Rep:
                if(state.Rep()){sinceLift=0;moving=station;Sound(2);}
                else Tell("POWTÓRZ W TEMPIE");
                break;
            case Use.Coach:
                program=(program+1)%3;PlayerPrefs.SetInt(SaveKey+"plan",program);
                Tell("PLAN   •   "+Programs[program]+"   /   REKORD "+best);break;
            case Use.Reception:
                timeMode=(timeMode+1)%3;PlayerPrefs.SetInt(SaveKey+"time",timeMode);
                Clock(Times[timeMode]);Tell("RUNDA   "+ClockText(Times[timeMode])+"   /   "+Programs[program]);break;
            case Use.Gear:
                gear=(gear+1)%4;Tell("KLUB   /   "+Gear[gear]);Sound(2);break;
            case Use.Drink:state.Restore(25);Tell(s.label+"   /   ENERGIA "+state.Energy+"%");Sound(2);break;
            case Use.Locker:
                if(locker!=""){locker="";upper=1-upper;Tell("SZAFKA ZAMKNIĘTA");}
                else
                {
                    locker=s.id;
                    if(stored==locker){int temp=gear;gear=reserve;reserve=temp;stored=reserve==0?"":locker;Tell("ODEBRANO   /   "+Gear[gear]);}
                    else if(gear!=0&&stored==""){stored=locker;reserve=gear;gear=0;Tell("ODŁOŻONO   /   "+Gear[reserve]);}
                    else Tell(stored==""?"SZAFKA OTWARTA":"TWÓJ SPRZĘT   /   "+stored.Substring(6));
                }
                Sound(2);break;
            case Use.Water:Water(running==s.id?"":s.id);break;
            case Use.Sauna:case Use.Bench:case Use.Cold:
                returnTo=p;origin=loc;rest=s.id;restTime=0;nextRecovery=0;
                if(rest=="ice")player.TravelTo(transform.TransformPoint(new Vector3(2.322f,.075f,28.765f)));
                Tell(s.label);break;
            default:return false;
        }
        return true;
    }


    static void Tell(string msg){BraxChampionsGry.Pokaz(msg,1.45f);}
    bool Stay(Vector3 p)
    {
        if(state.Mode==E.Main)return Cage(p,0,15.6f,4.654f);
        if(state.Mode==E.Technique)return Cage(p,-12.69f,17.9f,3.17f);
        if(state.Mode==E.Ground)return p.z>11.82f&&p.z<23.38f&&p.x>7.1f;
        return D(origin,p)<(state.Weight?3.88f:6.1f);
    }
    void Stop(bool report)
    {
        if(!state.Active&&!report)return;
        int score=state.Points;
        if(score>best){best=score;PlayerPrefs.SetInt(SaveKey+"best",best);}
        if(matTarget)matTarget.SetActive(false);
        if(moving!=""){parts[moving].t.localPosition=parts[moving].rest;moving="";sinceLift=10;}
        state.Stop();station="";Clock(Times[timeMode]);
        if(report){Sound(1);Tell("WYNIK "+score+"   /   SERIA "+state.BestChain+"   /   BŁĘDY "+state.Fails);}
    }
    void Hit(Vector3 world,Vector3 forward,bool kick)
    {
        if(!wasNear||!Free()||(world-player.transform.position).sqrMagnitude>.16f)return;
        Vector3 p=transform.InverseTransformPoint(world);
        if(Mathf.Abs(p.y)>2.22f)return;
        var f=transform.InverseTransformDirection(forward);
        if(MatchHit(p,f,kick)||talk>=0)return;
        string target=null;float min=4;
        foreach(string k in Targets)
        {
            var d=parts[k].rest-p;
            var heavy=parts[k].bag;
            if(heavy!=null)
            {
                d.x+=heavy.Across(kick);d.z+=heavy.Ahead(kick);
                if(!BraxMmaBag.ContactAt(d.x,d.z,f.x,f.z,kick))continue;
            }
            float ds=d.x*d.x+d.z*d.z;
            if(ds<min&&BraxMmaRound.InReach(d.x,d.z,f.x,f.z,kick)){min=ds;target=k;}
        }
        if(target!=null)
        {
            var joint=parts[target];
            if(joint.bag!=null)
            {
                var d=joint.rest-p;
                d.x+=joint.bag.Across(kick);d.z+=joint.bag.Ahead(kick);
                float strength=joint.bag.Strike(f.x,f.z,kick,Mathf.Sqrt(min),d.x*f.z-d.z*f.x);
                if(strength>0){player.trainingHits++;Effect(kick?"kick":"leather",.59f+.4f*strength);}
                else target=null;
            }
            else
            {
                float amount=target.StartsWith("dummy")?-1:1;
                joint.velocity+=new Vector3(-f.z,0,f.x)*(amount*(kick?151:101));
                player.trainingHits++;Effect(kick?"kick":"jab",.76f);
            }
        }
        if(state.Active&&Stay(p)&&!state.Weight&&state.Mode!=E.Ground)
        {
            bool validContact=state.Swing?station==target:target==null;
            if(state.Strike(kick,validContact)&&!state.Swing)Sound(2);
            showAt=0;
        }
    }
    void Water(string id)
    {
        if(running!="")parts[running].t.gameObject.SetActive(false);
        running=id;
        if(id!="")
        {
            parts[id].t.gameObject.SetActive(true);waterEnd=8;nextRecovery=0;nextEffect=0;
            Tell(id.StartsWith("tap")?"MYCIE RĄK":"PRYSZNIC");
        }
    }
    void Leave(bool back)
    {
        if(rest=="ice"&&back&&player&&!player.Martwy&&D(transform.InverseTransformPoint(player.transform.position),P(2.322f,28.765f))<4)
            player.TravelTo(returnTo);
        rest="";
    }
    void Clock(int t)
    {
        if(!board||shown==t)return;
        shown=t;digitV.Clear();digitI.Clear();
        int[] digits={t/600,t/60%10,t/10%6,t%10};
        for(int i=0;i<4;i++)
        {
            float x=(i<2?-.112f:.112f)+(i-1.5f)*.558f;
            int bits=patterns[digits[i]];
            if((bits&1)!=0)Segment(x,.393f,.383f,.07f);
            if((bits&2)!=0)Segment(x+.191f,.198f,.069f,.351f);
            if((bits&4)!=0)Segment(x+.191f,-.198f,.069f,.351f);
            if((bits&8)!=0)Segment(x,-.393f,.383f,.07f);
            if((bits&16)!=0)Segment(x-.191f,-.198f,.069f,.351f);
            if((bits&32)!=0)Segment(x-.191f,.198f,.069f,.351f);
            if((bits&64)!=0)Segment(x,0,.383f,.066f);
        }
        Segment(0,.145f,.07f,.078f);Segment(0,-.145f,.07f,.078f);
        timer.Clear();timer.SetVertices(digitV);timer.SetTriangles(digitI,0);timer.RecalculateNormals();timer.RecalculateBounds();
    }
    void Segment(float x,float y,float w,float h)
    {
        int i=digitV.Count;w/=2;h/=2;
        digitV.Add(new Vector3(x-w,y-h,-.018f));digitV.Add(new Vector3(x-w,y+h,-.018f));
        digitV.Add(new Vector3(x+w,y+h,-.018f));digitV.Add(new Vector3(x+w,y-h,-.018f));
        digitI.Add(i);digitI.Add(i+1);digitI.Add(i+2);digitI.Add(i);digitI.Add(i+2);digitI.Add(i+3);
    }
    void ShowMatTarget()
    {
        if(!originalTime)return;
        if(!matTarget)
        {
            matTarget=new GameObject("Cel na macie");
            matTarget.transform.SetParent(transform,false);
            var v=new Vector3[72];var tri=new List<int>();
            for(int i=0;i<36;i++)
            {
                float a=i*Mathf.PI/18;
                var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                v[2*i]=d*1.035f;v[2*i+1]=d*1.10f;
                int l=i*2,h=(i+1)%36*2;tri.AddRange(new int[]{l,h,l+1,h,h+1,l+1});
            }
            ringMesh=new Mesh{name="Cel BJJ",vertices=v,triangles=tri.ToArray()};
            ringMesh.RecalculateBounds();ringMesh.RecalculateNormals();
            matTarget.AddComponent<MeshFilter>().sharedMesh=ringMesh;
            matTarget.AddComponent<MeshRenderer>().sharedMaterial=originalTime.sharedMaterial;
        }
        int n=state.Next%4;
        matTarget.transform.localPosition=new Vector3(13.414f+(n==0?2.8f:n==2?-2.8f:0),.088f,17.603f+(n==1?2.8f:n==3?-2.8f:0));
        matTarget.SetActive(true);
    }
    void Display()
    {
        if(board)return;
        var pivot=parts["score"].t;
        originalTime=pivot.GetComponentInChildren<MeshRenderer>(true);
        if(!originalTime)return;
        board=new GameObject("MMA • czas do końca rundy");
        board.transform.SetParent(pivot,false);
        timer=new Mesh{name="Zegar rundy"};
        board.AddComponent<MeshFilter>().sharedMesh=timer;
        board.AddComponent<MeshRenderer>().sharedMaterial=originalTime.sharedMaterial;
        originalTime.enabled=false;Clock(Times[timeMode]);
    }
    static string ClockText(int sec){return (sec/60).ToString("00")+":"+(sec%60).ToString("00");}
    readonly Dictionary<string,AudioClip> effects=new Dictionary<string,AudioClip>();
    AudioSource strikeSource;
    void Effect(string key,float gain)
    {
        if(!player||!player.DzwiekMMA)return;
        if(!effects.TryGetValue(key,out var clip)){clip=Resources.Load<AudioClip>("BraxMMA/"+key);effects.Add(key,clip);}
        if(!clip)return;
        if(!strikeSource){strikeSource=gameObject.AddComponent<AudioSource>();strikeSource.playOnAwake=false;}
        strikeSource.PlayOneShot(clip,Mathf.Clamp01(gain));
    }
    void Sound(int id)
    {
        if(!player||!player.DzwiekMMA)return;
        if(!speaker)
        {
            speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;speaker.volume=.33f;
            sounds=new AudioClip[4];
        }
        if(!sounds[id])
        {
            int sr=22050;int n=(new int[]{5700,21300,2200,8250})[id];
            var pcm=new float[n];var noise=new System.Random(231);
            for(int k=0;k<n;k++)
            {
                float t=(float)k/sr;double rnd=2*noise.NextDouble()-1;
                double a=id==0?(Math.Sin(485*t)+.35*rnd)*Math.Exp(-22*t):
                    id==1?(.56*Math.Sin(4171*t)+.27*Math.Sin(6686*t)+.12*Math.Sin(8922*t))*Math.Exp(-4*t):
                    id==2?(.6*rnd+.35*Math.Sin(1444*t))*Math.Exp(-48*t):rnd*.16*Math.Sin(Math.PI*k/n);
                pcm[k]=(float)a*.68f;
            }
            sounds[id]=AudioClip.Create("MMA "+id,n,1,sr,false);sounds[id].SetData(pcm,0);
        }
        speaker.PlayOneShot(sounds[id]);
    }
    bool Slide(string id,bool open,float distance,float dt)
    {
        var j=parts[id];float v=Mathf.MoveTowards(j.open,open?1:0,dt*2.05f);
        if(v!=j.open){j.open=v;j.t.localPosition=j.rest+Vector3.right*(distance*v);}
        return v>.9f;
    }
    void Swing(string id,bool open,float angle,float dt)
    {
        var j=parts[id];float v=Mathf.MoveTowards(j.open,open?1:0,dt*1.87f);
        if(v!=j.open){j.open=v;j.t.localRotation=Quaternion.Euler(0,v*angle,0);}
    }
    void Doors(Vector3 p,float dt)
    {
        bool front=Mathf.Abs(p.x)<3.24f&&Mathf.Abs(p.z)<3.42f;
        Slide("front1",front,-1.753f,dt);Slide("front2",front,1.753f,dt);
        Slide("room1",Within(p,-14.55f,24,2.76f),-1.53f,dt);
        Slide("room2",Within(p,-5.65f,24,2.76f),-1.53f,dt);
        Slide("room3",Within(p,5.65f,24,2.76f),1.53f,dt);
        Slide("room4",Within(p,14.55f,24,2.76f),1.53f,dt);
        Swing("gate1",Within(p,0,11,3.15f)||Passing(0,11),103.1324f,dt);
        Swing("gate2",Within(p,-12.69f,14.8f,3.15f)||Passing(-12.69f,14.8f),103.1324f,dt);
        Swing("sauna",Within(p,6.976f,27,2.17f),88.74f,dt);
        Swing("wc1",Within(p,-12.13f,25.63f,1.64f),86.4f,dt);
        Swing("wc2",Within(p,-2.13f,25.63f,1.64f),86.4f,dt);
        if(locker!=""&&D(p,parts[locker].rest)>3.7f){locker="";upper=1-upper;}
        foreach(var k in lockers)if(k==locker||parts[k].open>0)Swing(k,k==locker,81.36f,dt);
    }
    void Mechanics(float dt)
    {
        foreach(var k in Targets)
        {
            var j=parts[k];
            if(j.bag!=null)
            {
                int who=k=="bag1"?3:k=="bag4"?4:-1;
                bool active=who>0&&talk!=who&&Roster&&Free()&&station!=k&&!Reserved(who)&&
                    D(people[who].node.localPosition,people[who].home)<.000004f&&
                    Quaternion.Angle(people[who].node.localRotation,Quaternion.Euler(0,people[who].heading,0))<2f;
                j.bag.Step(dt,active);
                j.t.localRotation=Quaternion.Euler(j.bag.X*BraxMmaBag.Deg,0,j.bag.Z*BraxMmaBag.Deg);
                if(j.bag.Impact>0)
                {
                    float attenuation=1/(1+.027f*D(transform.InverseTransformPoint(player.transform.position),j.rest));
                    if(attenuation>.04f)Effect(j.bag.Impact<.5f?"jab":"leather",attenuation*(.27f+.46f*j.bag.Impact));
                }
                continue;
            }
            if(j.velocity.sqrMagnitude+j.angle.sqrMagnitude<.0001f)continue;
            float d=dt;
            while(d>0)
            {
                float step=Mathf.Min(d,1f/90f);
                j.velocity-=j.angle*(step*(k.StartsWith("speed")?170:38));
                j.velocity*=Mathf.Exp(-step*3.52f);
                j.angle=Vector3.ClampMagnitude(j.angle+j.velocity*step,25);d-=step;
            }
            j.t.localRotation=Quaternion.Euler(j.angle);
        }
        if(sinceLift<1.3f)
        {
            sinceLift=Mathf.Min(1.3f,sinceLift+dt);
            if(moving!="")
            {
                var w=parts[moving];
                float d=sinceLift>=1.3f?0:Mathf.Sin(Mathf.PI*sinceLift/1.3f);
                Vector3 travel=moving.StartsWith("bar")?Vector3.up*.349f:
                    moving.StartsWith("bell")?new Vector3(0,1.064f,.327f):new Vector3(0,.466f,.487f);
                w.t.localPosition=w.rest+travel*d;
                if(d==0)moving="";
            }
        }
    }

    void Update()
    {
        if(!Player()){if(wasNear){Stop(false);Water("");Leave(false);ResetAll();}return;}
        var p=transform.InverseTransformPoint(player.transform.position);
        bool near=Mathf.Abs(p.x)<46&&p.z>-31&&p.z<55&&Mathf.Abs(p.y)<18;
        if(!near||!player.ready||player.Martwy)
        {
            if(wasNear){Water("");Leave(false);Stop(false);ResetAll();}
            return;
        }
        if(!wasNear){SetDetail(true);wasNear=true;Display();}
        PauseVoice(player.Wstrzymany);if(player.Wstrzymany)return;
        float dt=Time.deltaTime;if(dt<=0)return;
        Doors(p,dt);Mechanics(dt);
        if(!Free()){EndClub();Water("");Leave(false);Stop(false);return;}
        Activity(p,dt);if(match.Active||talk>=0)return;
        if(running!="")
        {
            waterEnd-=dt;nextEffect-=dt;nextRecovery-=dt;
            if(nextEffect<=0){Sound(3);nextEffect=.346f;}
            if(nextRecovery<=0){state.Restore(2);nextRecovery=1;}
            if(waterEnd<=0||D(p,parts[running].rest)>2.9f)Water("");
        }
        if(rest!="")
        {
            restTime+=dt;nextRecovery-=dt;
            if(nextRecovery<=0){state.Restore(rest=="ice"?9:rest=="sauna"?7:4);nextRecovery=1;}
            if(restTime>15||(rest!="ice"&&D(p,origin)>1.62f)||(rest=="ice"&&!Within(p,2.322f,28.765f,1.21f)))
                Leave(true);
            else if(Time.unscaledTime>=showAt){BraxChampionsGry.Ustaw("REGENERACJA   /   "+state.Energy+"%");showAt=Time.unscaledTime+.19f;}
        }
        if(!state.Active)return;
        if(!Stay(p)){Stop(true);return;}
        if(state.Mode==E.Ground&&state.Position(p.x-origin.x,p.z-origin.z)){ShowMatTarget();Sound(2);showAt=0;}
        if(state.Tick(dt)){Stop(true);return;}
        if(Time.unscaledTime<showAt)return;
        showAt=Time.unscaledTime+.122f;
        int left=Mathf.CeilToInt(state.Left);Clock(left);
        string prompt=state.Weight?(state.Window?"AKCJA":"CZEKAJ"):state.Mode==E.Ground?Areas[state.Next%4]:state.Kick?"KOPNIĘCIE":"CIOS";
        BraxChampionsGry.Ustaw(Titles[(int)state.Mode]+"   "+ClockText(left)+"   /   "+prompt+"   /   "+state.Points+"   /   "+state.Energy+"%");
    }
}
