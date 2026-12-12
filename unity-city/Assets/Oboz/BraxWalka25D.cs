using System;
using V = System.Numerics.Vector3;

// Reusable fight rules. All distances here are metres in the two fighters' local
// 3D space. Only the host knows the venue, the camera, training or progression.
public static class BraxWalka25D
{
    public enum Button { P1, P2, K1, K2, Combo, Dodge, Retreat, Grab }
    public enum Zone { None, Head, Body, Leg }
    public enum State { Free, Strike, Evade, Hit, Grip, Paired, Falling, Landing, Down, Rising, Out, Result }
    public readonly struct Pair
    {
        public readonly string Actor, Other, Down;
        public Pair(string actor, string other)
        {
            Actor=actor; Other=other; Down=other+"_DOWN235";
        }
    }

    // Turning points measured on the imported 3D bones, in clip seconds.
    // A window only selects the limb to sweep. It cannot award a hit.
    public readonly struct Swing
    {
        public readonly int Bone;
        public readonly float Peak;
        public Swing(int bone,float peak) { Bone=bone; Peak=peak; }
        public bool Open(float t) => t>=Peak-.16f && t<=Peak+.105f;
    }
    public sealed class Move
    {
        public readonly string Clip;
        public readonly Swing[] Swings;
        public readonly float Damage, Distance;
        public readonly int Cost;
        public Move(string clip,float damage,float distance,params Swing[] swings)
        {
            Clip=clip; Damage=damage; Distance=distance; Swings=swings;
            Cost=clip=="COMBO"?100:clip=="ENERGY_SPECIAL"?50:0;
        }
    }
    public sealed class Style
    {
        public readonly string Id, Retreat;
        public readonly Move[] Attacks;
        public readonly Move Combo, Special, Close;
        public readonly Pair[] Throws;
        public Style(string id,string retreat,Move[] attacks,Move combo,Pair[] pairs,Move special=null,Move close=null)
        { Id=id; Retreat=retreat; Attacks=attacks; Combo=combo; Throws=pairs; Special=special; Close=close; }

        public Move Choose(Button key,bool forward,bool guard,float gap)
        {
            if(key==Button.Combo)return guard && Special!=null?Special:Combo;
            if(key==Button.P1&&!forward&&Close!=null&&gap<.74f)return Close;
            if(key==Button.P1||key==Button.P2)return Attacks[(forward?4:0)+(int)key];
            if(key==Button.K1||key==Button.K2)return Attacks[(int)key];
            return null;
        }
        public Move StrikeClip(string clip)
        {
            if(Combo.Clip==clip)return Combo;
            if(Special?.Clip==clip)return Special;
            if(Close?.Clip==clip)return Close;
            foreach(var attack in Attacks)if(attack.Clip==clip)return attack;
            return null;
        }
        public bool Complete(Func<string,bool> own,Func<string,bool> other)
        {
            foreach(var id in Required)
                if(!own(id)||(id.StartsWith("HIT_",StringComparison.Ordinal)&&!own(id+"_MIRROR")))return false;
            foreach(var m in Attacks)if(!own(m.Clip))return false;
            foreach(var pair in Throws)if(!own(pair.Actor)||!other(pair.Other)||!other(pair.Down))return false;
            return own(Retreat)&&own(Combo.Clip)&&(Special==null||own(Special.Clip))&&(Close==null||own(Close.Clip));
        }
    }
    static readonly string[] Required={
        "IDLE","BLOCK","BLOCK_LOW","RUN","WALK_FORWARD","WALK_BACK","LEAN","CLINCH_HOLD",
        "HIT_NORMAL_HEAD_HIT","HIT_NORMAL_HIT_TO_BODY","HIT_NORMAL_RIB_HIT",
        "HIT_COMBO_HEAD_HIT","HIT_COMBO_HIT_TO_BODY","HIT_COMBO_RIB_HIT",
        "FALL","LAND","DOWN","GETUP","KO","KO_HOLD","WIN_ROUND","WIN_MATCH","LOSE_MATCH",
        "FLY","FLY_LAND","FLY_DOWN","GROUND_COMBO_ATTACK","GROUND_COMBO_REACT_A","GROUND_COMBO_DOWN_A"
    };
    // Bone order matches the physical probes on a fighter, regardless of side.
    public static readonly string[] Bones={"LeftHandMiddle1","RightHandMiddle1","LeftToeBase","RightToeBase",
        "LeftForeArm","RightForeArm","LeftLeg","RightLeg"};
    static Swing S(int i,float t)=>new Swing(i,t);
    public static readonly Style Brax=new Style("BRAX","BACKFLIP",new[]{
        new Move("LIGHT_PUNCH",4,.90f,S(0,.43f),S(1,.69f)),
        new Move("HEAVY_PUNCH",11,.88f,S(0,.99f)),
        new Move("LIGHT_KICK",9,1.11f,S(3,.60f)),
        new Move("HEAVY_KICK",12,1.04f,S(3,.69f)),
        new Move("DOUBLE_PUNCH",7,.89f,S(1,.21f)),
        new Move("UPPERCUT",10,.80f,S(0,.78f))
    },new Move("COMBO",4,.84f,S(0,.55f),S(3,1.15f),S(0,1.76f),S(0,2.36f),S(1,2.79f)),
    new[]{
        new Pair("GT_PunchSlam_vs_NYXA","GT_PunchSlam_React"),
        new Pair("GT_ClinchKnee_vs_NYXA","GT_ClinchKnee_React"),
        new Pair("GT_RearArchDrop_vs_NYXA","GT_RearArchDrop_React")
    },new Move("ENERGY_SPECIAL",15,1.05f,S(2,1.30f)),
      new Move("LIGHT_PUNCH_CLOSE",4,.69f,S(0,.43f),S(1,.69f)));
    public static readonly Style Nyxa=new Style("NYXA","QUICK_BACK",new[]{
        new Move("LIGHT_PUNCH",6,.64f,S(0,.32f)),
        new Move("HEAVY_PUNCH",11,.85f,S(1,.25f)),
        new Move("LIGHT_KICK",9,1.22f,S(3,.66f)),
        new Move("HEAVY_KICK",12,1.16f,S(3,.63f)),
        new Move("ELBOW",7,.68f,S(5,.65f)),
        new Move("CLINCH_KNEE",10,.67f,S(7,.67f))
    },new Move("COMBO",4,.76f,S(3,.58f),S(3,1.15f),S(7,1.63f),S(3,2.33f),S(5,2.95f)),
    new[]{
        new Pair("PAIR210_NYXA_DropBack","PAIR210_NYXA_DropBack_React"),
        new Pair("PAIR207_NYXA_Armbreak","PAIR207_NYXA_Armbreak_React"),
        new Pair("PAIR207_NYXA_ClimbCrush","PAIR207_NYXA_ClimbCrush_React")
    });
    public static Style For(string id)=>id=="BRAX"?Brax:id=="NYXA"?Nyxa:null;

    public sealed class Fighter
    {
        public readonly Style Style;
        public float Hp { get; private set; }
        public int Energy { get; private set; }
        public State Phase { get; private set; }
        public Move Attack { get; private set; }
        public Move Queued { get; private set; }
        public int Hits { get; private set; }
        public bool Guard, Low;
        int spent;
        public Fighter(Style style,float hp=100f,bool practice=false)
        {
            Style=style; Hp=Math.Max(1f,Math.Min(100f,hp)); Energy=practice?100:0;
        }
        public bool Free=>Phase==State.Free;
        public bool Targetable=>Free||Phase==State.Evade||Phase==State.Strike||Phase==State.Hit||Phase==State.Grip;
        public void Enter(State phase)
        {
            Phase=phase; Attack=Queued=null; Guard=Low=false; Hits=spent=0;
        }
        public bool Start(Move move)
        {
            if(!Free||move==null||Energy<move.Cost||Hp<=0f)return false;
            Enter(State.Strike); Attack=move; Energy-=move.Cost; return true;
        }
        public bool Queue(Move move,float remaining)
        {
            if(Attack==null||Queued!=null||move==null||move.Cost>Energy||remaining<0f||remaining>.18f)return false;
            Queued=move; return true;
        }
        public bool Available(int n)=>Attack!=null && n>=0 && n<Attack.Swings.Length && (spent&(1<<n))==0;
        public bool Register(int n,bool blocked)
        {
            if(!Available(n))return false;
            spent|=1<<n;
            if(!blocked)
            {
                Hits++;
                if(Attack.Cost==0)Charge(15);
            }
            return true;
        }
        public bool CanFinish=>Attack==Style.Combo&&Hits==Attack.Swings.Length;
        public void Charge(int points)=>Energy=Math.Min(100,Energy+points);
        public void Damage(float points,bool practice)
        {
            Hp=Math.Max(practice?1f:0f,Hp-Math.Max(0f,points));
            Charge(6);
        }
        public bool Blocks(Zone z)=>Guard && (Low?z==Zone.Leg||z==Zone.Body:z==Zone.Head||z==Zone.Body);
    }

    public sealed class Direction
    {
        int last;
        float at;
        public bool Running { get; private set; }
        public void Reset() { last=0; Running=false; }
        public bool Tap(int direction,float time)
        {
            bool twice=direction==last && time>=at && time-at<=.30f;
            Running=twice&&direction>0;
            last=twice?0:direction; at=time;
            return twice&&direction<0;
        }
        public void Release()=>Running=false;
    }

    public static float StopAtOpponent(int side,float x,float other,float gap)
        =>side==0?Math.Min(x,other-gap):Math.Max(x,other+gap);

    static float Clamp01(float x)=>Math.Max(0f,Math.Min(1f,x));
    // Exact distance between two closed 3D segments, including point targets
    // and the parallel case. The first segment spans the previous and current pose.
    public static float Distance(V a,V b,V c,V d)
    {
        V u=b-a,v=d-c,w=a-c;
        float uu=V.Dot(u,u),vv=V.Dot(v,v),uv=V.Dot(u,v),uw=V.Dot(u,w),vw=V.Dot(v,w);
        if(uu<1e-9f)return (w-v*Clamp01(vw/Math.Max(vv,1e-9f))).Length();
        if(vv<1e-9f)return (w+u*Clamp01(-uw/uu)).Length();
        float den=uu*vv-uv*uv;
        float along=den>1e-10f?Clamp01((uv*vw-vv*uw)/den):0f;
        float across=Clamp01((uv*along+vw)/vv);
        along=Clamp01((uv*across-uw)/uu);
        return (w+u*along-v*across).Length();
    }
}
