using UnityEngine;
using System;

[Serializable]
public sealed class BraxMmaMotion
{
    public float[] time;
    public Vector3[] pos;
    public Quaternion[] rot;
}

[Serializable]
public sealed class BraxMmaActor
{
    public string title,role;
    public Transform node;
    public Transform[] bones;
    public SkinnedMeshRenderer body;
    public Vector3 home;
    public float heading,period;
    public BraxMmaMotion[] clips;
    [NonSerialized] public float last,cycle;
    [NonSerialized] public int activeClip;
    [NonSerialized] public bool initialized;
    [NonSerialized] Vector3[] former,points;
    [NonSerialized] Quaternion[] turns;
    [NonSerialized] float blend;
    // Kolejność kości w zestawie 22. Rodzice są liczeni przed dziećmi.
    static readonly int[] chain={9,6,3,8,18,15,12,17,19,20,21,7,2,4,5,10,0,16,11,13,14};
    static readonly int[] parent={1,9,6,3,1,18,15,12,1,19,20,21,7,2,4,21,10,21,16,11,13};
    public void Home()
    {
        node.localPosition=home;node.localRotation=Quaternion.Euler(0,heading,0);
        initialized=false;last=-100;cycle=0;activeClip=0;blend=0;Sample(0,0);
    }
    struct Pair
    {
        public int p,q;
        public float u;
        public Pair(BraxMmaMotion c,float t,int count)
        {
            int lo=0,hi=c.time.Length-1;
            while(hi-lo>1){int k=(lo+hi)/2;if(c.time[k]<=t)lo=k;else hi=k;}
            u=Mathf.Clamp01((t-c.time[lo])/(c.time[hi]-c.time[lo]));
            p=lo*count;q=hi*count;
        }
        public Vector3 Pos(BraxMmaMotion c,int i){return Vector3.Lerp(c.pos[p+i],c.pos[q+i],u);}
        public Quaternion Rot(BraxMmaMotion c,int i){return Quaternion.Slerp(c.rot[p+i],c.rot[q+i],u);}
    }
    public void Sample(int n,float t,float dt=-1)
    {
        Pose(n,t,dt<0?Time.deltaTime:dt,-1);
    }
    public void Gait(float phase,float run,float dt)
    {
        Pose(run>=.5f?18:17,phase,dt,Mathf.Clamp01(run));
    }
    static bool Leg(int i){return i==1||i==3||i==6||i==8||i==9||i==12||i==15||i==17||i==18;}
    void Pose(int n,float t,float dt,float run)
    {
        int count=bones.Length;
        bool fighter=count==22;
        if(fighter&&former==null)
        {
            former=new Vector3[count];points=new Vector3[count];turns=new Quaternion[count];
        }
        bool moving=run>=0;
        bool stride=moving&&(activeClip==17||activeClip==18);
        if(fighter&&!stride&&activeClip!=n&&Application.isPlaying)
        {
            blend=1;
            for(int j=0;j<count;j++){former[j]=bones[j].localPosition;turns[j]=bones[j].localRotation;}
        }
        if(fighter&&blend>0)blend=Mathf.Max(0,blend-dt/(n==11||n==12?.065f:n==25?.245f:n>=17?.165f:.125f));
        float fade=blend*blend*(3-2*blend);
        bool stance=fighter&&(n==19||n==24||n==25);
        var c=clips[moving&&run<1?17:n];
        var src=new Pair(c,t,count);int p=src.p;
        // Chód i bieg mają tę samą fazę podparcia. Zmiana prędkości nie resetuje kroku.
        // Przy zatrzymaniu rozstaw nóg pochodzi z gardy R8, tułów z A55/A63.
        var other=stance?clips[1]:run>0&&run<1?clips[18]:null;
        var dst=other==null?default(Pair):new Pair(other,stance?(n==19?t:n==25?0:t*.15f):t,count);
        Vector3 hipOffset=stance?dst.Pos(other,1)-src.Pos(c,1):Vector3.zero;
        for(int i=0;i<count;i++)
        {
            Vector3 at=src.Pos(c,i);Quaternion rot=src.Rot(c,i);
            if(stance)
            {
                if(Leg(i)){at=dst.Pos(other,i);rot=dst.Rot(other,i);}
                else at+=hipOffset;
            }
            else if(other!=null)
            {
                at=Vector3.Lerp(at,dst.Pos(other,i),run);
                rot=Quaternion.Slerp(rot,dst.Rot(other,i),run);
            }
            if(fighter)points[i]=fade>0?Vector3.Lerp(at,former[i],fade):at;
            else bones[i].localPosition=at;
            bones[i].localRotation=fade>0?Quaternion.Slerp(rot,turns[i],fade):rot;
        }
        if(fighter)
        {
            // Osie bind pose w eksporcie są równoległe do układu lokalnego postaci.
            // Kierunek po interpolacji zachowuje odległość pomiędzy sąsiednimi stawami.
            int hip=parent[0];bones[hip].localPosition=points[hip];
            for(int j=0;j<chain.Length;j++)
            {
                int k=chain[j],r=parent[j];var from=c.pos[p+k]-c.pos[p+r];
                var axis=points[k]-points[r];
                if(axis.sqrMagnitude<.0000001f)axis=from;
                bones[k].localPosition=bones[r].localPosition+axis.normalized*from.magnitude;
            }
        }
        activeClip=n;
    }
    public void Face(float jaw,float round,float wide,float blink,float brow,float smile,float fists=0)
    {
        body.SetBlendShapeWeight(0,100*jaw);body.SetBlendShapeWeight(1,100*round);
        body.SetBlendShapeWeight(2,100*wide);body.SetBlendShapeWeight(3,100*blink);
        body.SetBlendShapeWeight(4,100*brow);body.SetBlendShapeWeight(5,100*smile);
        if(clips.Length==6)body.SetBlendShapeWeight(6,100*fists);
    }
}

[Serializable]
public sealed class BraxMmaPhrase
{
    public string id,body;
    public int who,option;
    public float seconds;
    public float[] jaw,oo,wide;
}
[Serializable]
public sealed class BraxMmaScript
{
    public BraxMmaPhrase[] lines;
    public BraxMmaPhrase Get(int who,int option)
    {
        foreach(var p in lines)if(p.who==who&&p.option==option)return p;
        return null;
    }
}
