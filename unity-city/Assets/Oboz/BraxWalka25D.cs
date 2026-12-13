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
        public Pair(string actor, string other,string down=null)
        {
            Actor=actor; Other=other; Down=down??(other+"_DOWN235");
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
            if(!BraxAnimacjeWalki.Complete(Id,own))return false;
            foreach(var id in Required)if(!own(id))return false;
            foreach(var m in Attacks)if(!own(m.Clip))return false;
            // A different opponent need not own this style's paired receiver.
            // The concrete pair is checked before starting a grab, not before
            // allowing the two genuine fighters to spar at all.
            foreach(var pair in Throws)if(!own(pair.Actor))return false;
            return own(Retreat)&&own(Combo.Clip)&&(Special==null||own(Special.Clip))&&(Close==null||own(Close.Clip));
        }
    }
    static readonly string[] Required={
        "IDLE","BLOCK","BLOCK_LOW","RUN","WALK_FORWARD","WALK_BACK","LEAN",
        "APPROACH","AUTO_JOY","AUTO_ANGER","AUTO_TAUNT",
        "FALL","LAND","DOWN","GETUP","KO","KO_HOLD","WIN_ROUND","WIN_MATCH","LOSE_MATCH",
        "FLY","FLY_LAND","FLY_DOWN"
    };
    // Bone order matches the physical probes on a fighter, regardless of side.
    public static readonly string[] Bones={"LeftHandMiddle1","RightHandMiddle1","LeftToeBase","RightToeBase",
        "LeftForeArm","RightForeArm","LeftLeg","RightLeg","Head"};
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
    // Source-time contact peaks. Each rig resolves its own animations.
    static readonly Style VEXA=new Style("VEXA","QUICK_BACK",new[]{
            new Move("LIGHT_PUNCH",5,0.85f,S(1,0.65f)),
            new Move("HEAVY_PUNCH",11,0.74f,S(0,0.417f)),
            new Move("LIGHT_KICK",9,1.1f,S(3,0.675f)),
            new Move("HEAVY_KICK",12,1.12f,S(2,0.992f)),
            new Move("SPIN_KICK",8,0.86f,S(2,1.283f)),
            new Move("FLYING_KICK",10,1.02f,S(2,0.433f))
        },new Move("COMBO",4,.82f,S(0,0.566f),S(2,1.33f),S(2,2.029f),S(2,2.91f),S(1,3.443f)),new Pair[]{
            new Pair("PAIR227_VEXA_RollFlip","PAIR227_VEXA_RollFlip_React","PAIR227_VEXA_RollFlip_React_DOWN235"),
            new Pair("PAIR227_VEXA_SpinOver","PAIR227_VEXA_SpinOver_React","PAIR227_VEXA_SpinOver_React_DOWN235"),
            new Pair("PAIR227_VEXA_TumbleLaunch","PAIR227_VEXA_TumbleLaunch_React","PAIR227_VEXA_TumbleLaunch_React_DOWN235"),
        });
    static readonly Style KROV=new Style("KROV","QUICK_BACK",new[]{
            new Move("LIGHT_PUNCH",5,0.81f,S(0,0.433f),S(1,0.70f)),
            new Move("HEAVY_PUNCH",11,0.83f,S(1,1.158f)),
            new Move("LIGHT_KICK",9,1.06f,S(3,0.643f)),
            new Move("HEAVY_KICK",12,0.98f,S(3,1.358f)),
            new Move("ELBOW",8,0.61f,S(5,0.767f)),
            new Move("UPPERCUT",10,0.76f,S(0,0.461f))
        },new Move("COMBO",4,.82f,S(3,0.398f),S(5,0.962f),S(0,1.46f),S(0,2.057f),S(1,2.737f)),new Pair[]{
            new Pair("PAIR236_KROV_BackLift","PAIR236_KROV_BackLift_React","PAIR236_KROV_BackLift_React_DOWN236"),
            new Pair("PAIR236_KROV_BackThrow","PAIR236_KROV_BackThrow_React","PAIR236_KROV_BackThrow_React_DOWN236"),
            new Pair("PAIR236_KROV_BackSlam","PAIR236_KROV_BackSlam_React","PAIR236_KROV_BackSlam_React_DOWN236"),
        });
    static readonly Style NINA=new Style("NINA","BACK_ROLL",new[]{
            new Move("LIGHT_PUNCH",5,0.8f,S(0,0.567f)),
            new Move("HEAVY_PUNCH",11,0.80f,S(0,3.95f)),
            new Move("LIGHT_KICK",9,1.05f,S(3,0.533f)),
            new Move("HEAVY_KICK",12,0.93f,S(3,0.7f)),
            new Move("CRESCENT_KICK",8,0.72f,S(3,1.235f)),
            new Move("SPIN_KICK",10,0.88f,S(2,1.283f))
        },new Move("COMBO",4,.82f,S(3,0.32f),S(3,0.723f),S(2,1.564f),S(3,1.98f),S(2,2.89f)),new Pair[]{
            new Pair("PAIR227_NINA_RollOver","PAIR227_NINA_RollOver_React","PAIR227_NINA_RollOver_React_DOWN235"),
            new Pair("PAIR227_NINA_ClimbRoll","PAIR227_NINA_ClimbRoll_React","PAIR227_NINA_ClimbRoll_React_DOWN235"),
            new Pair("PAIR227_NINA_RollToss","PAIR227_NINA_RollToss_React","PAIR227_NINA_RollToss_React_DOWN235"),
        });
    static readonly Style DANNY=new Style("DANNY","QUICK_BACK",new[]{
            new Move("LIGHT_PUNCH",5,0.89f,S(0,0.46f)),
            new Move("HEAVY_PUNCH",11,0.84f,S(1,0.383f)),
            new Move("LIGHT_KICK",9,1.1f,S(3,0.6f)),
            new Move("HEAVY_KICK",12,1.1f,S(2,1.406f)),
            new Move("HOOK",8,0.66f,S(0,0.867f)),
            new Move("SIDE_KICK",10,1.12f,S(3,0.667f))
        },new Move("COMBO",4,.82f,S(3,0.366f),S(3,0.92f),S(1,1.811f),S(0,2.426f),S(0,3.058f)),new Pair[]{
            new Pair("PAIR227_DANNY_KneeKick","PAIR227_DANNY_KneeKick_React","PAIR227_DANNY_KneeKick_React_DOWN235"),
            new Pair("PAIR227_DANNY_GroundSlaps","PAIR227_DANNY_GroundSlaps_React","PAIR227_DANNY_GroundSlaps_React_DOWN235"),
            new Pair("PAIR227_DANNY_FaceSlam","PAIR227_DANNY_FaceSlam_React","PAIR227_DANNY_FaceSlam_React_DOWN235"),
        });
    static readonly Style BEAR=new Style("BEAR","QUICK_BACK",new[]{
            new Move("LIGHT_PUNCH",5,0.88f,S(0,0.233f),S(1,0.50f)),
            new Move("HEAVY_PUNCH",11,0.71f,S(5,0.7f)),
            new Move("LIGHT_KICK",9,1f,S(3,0.567f)),
            new Move("HEAVY_KICK",12,0.62f,S(7,0.59f)),
            new Move("SHOULDER",8,1.02f,S(0,0.28f)),
            new Move("UPPERCUT",10,0.90f,S(1,0.4f))
        },new Move("COMBO",4,.82f,S(3,0.415f),S(5,1.246f),S(0,2.076f),S(1,2.56f),S(1,2.97f)),new Pair[]{
            new Pair("PAIR254_BEAR_BackClimb","PAIR254_BEAR_BackClimb_React","PAIR254_BEAR_BackClimb_React_DOWN"),
            new Pair("PAIR254_BEAR_HipSweep","PAIR254_BEAR_HipSweep_React","PAIR254_BEAR_HipSweep_React_DOWN"),
            new Pair("PAIR254_BEAR_KneeOver","PAIR254_BEAR_KneeOver_React","PAIR254_BEAR_KneeOver_React_DOWN"),
        });
    // Original City Liga boxer. Peaks measured on his own 30 fps skeleton
    // after the same bounded pelvis translation used by the contact solver.
    // The supplied eight-punch Combo and seven-strike Super Combo stay intact.
    static readonly Style BOKSER=new Style("BOKSER","WALK_BACK",new[]{
            new Move("ATTACK_01",5,.90f,S(0,.4f)),
            new Move("ATTACK_02",11,.86f,S(1,1.133333f)),
            new Move("ATTACK_05",9,1.18f,S(3,.666667f)),
            new Move("ATTACK_06",12,1.20f,S(2,1.1f)),
            new Move("ATTACK_03",8,.70f,S(0,.866667f)),
            new Move("ATTACK_04",10,.62f,S(6,1f))
        },new Move("COMBO",3,.80f,S(0,.366667f),S(0,.633333f),S(1,.933333f),S(1,1.233333f),
            S(0,1.633333f),S(1,1.866667f),S(0,2.133333f),S(1,2.366667f)),
        Array.Empty<Pair>(),new Move("ENERGY_SPECIAL",4,1.05f,S(0,.266667f),S(3,.833333f),
            S(0,1.833333f),S(1,2.066667f),S(3,2.5f),S(0,3.033333f),S(2,3.6f)));
    // Actual db87aab0 native rig with the separately pinned T motion profile.
    // Body Jab Cross contains both punches; the two left kicks remain distinct
    // source takes. No clip is renamed to pretend it is the Brax fighting style.
    static readonly Style PITBULL=new Style("PITBULL","WALK_BACK",new[]{
            new Move("Jab",5,.93f,S(0,.4f)),
            new Move("Cross",6,.83f,S(0,.366667f),S(1,.6f)),
            new Move("SideKick",9,1.20f,S(2,.666667f)),
            new Move("RoundhouseKick",12,1.26f,S(2,1.1f)),
            new Move("Hook",8,.72f,S(0,.874405f)),
            new Move("Knee",10,.72f,S(7,.860294f))
        },new Move("COMBO",5,.78f,S(0,.628535f),S(1,.860101f),S(0,1.091667f),S(1,1.323232f)),
        Array.Empty<Pair>(),new Move("ENERGY_SPECIAL",10,.94f,S(0,.403448f),S(1,.638793f)));
    // AZRAK is DEMON, an actual league member in the original v271 roster.
    // His historical SHOULDER key contains Headbutt: sample the real head,
    // including the head contact in his original five-group combination.
    static readonly Style DEMON=new Style("DEMON","QUICK_BACK",new[]{
            new Move("LIGHT_PUNCH",5,.91f,S(1,.359615f)),
            new Move("HEAVY_PUNCH",11,.78f,S(1,1.157761f)),
            new Move("LIGHT_KICK",9,1.08f,S(3,.643229f)),
            new Move("HEAVY_KICK",12,1.04f,S(2,1.008786f)),
            new Move("SHOULDER",8,.62f,S(8,.75f)),
            new Move("UPPERCUT",10,.85f,S(1,.433333f))
        },new Move("COMBO",4,.82f,S(2,.499319f),S(8,1.081858f),S(1,1.697685f),S(2,2.846118f),S(1,3.445301f)),
        new[]{new Pair("PAIR227_DEMON_KickStomp","PAIR227_DEMON_KickStomp_React","PAIR227_DEMON_KickStomp_React_DOWN235"),
              new Pair("PAIR227_DEMON_ChestSlam","PAIR227_DEMON_ChestSlam_React","PAIR227_DEMON_ChestSlam_React_DOWN235")});
    public static Style For(string id)
    {
        switch(id)
        {
            case "BRAX":return Brax;
            case "NYXA":return Nyxa;
            case "VEXA": return VEXA;
            case "KROV": return KROV;
            case "NINA": return NINA;
            case "DANNY": return DANNY;
            case "BEAR": return BEAR;
            case "BOKSER": return BOKSER;
            case "PITBULL": return PITBULL;
            case "DEMON": return DEMON;
            default:return null;
        }
    }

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
