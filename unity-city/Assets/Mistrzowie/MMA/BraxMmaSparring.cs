using System;

// Sportowa runda punktowana. Brak obrażeń poza wynikiem rundy.
public sealed class BraxMmaSparring
{
    public enum Phase { Off, Wait, Punch, Guard, Dodge, Stagger }
    public const int Jab=1, Cross=2, Hook=3, Uppercut=4, FrontKick=5, LowKick=6;
    public static readonly string[] Names={"GARDA","LEWY PROSTY","PRAWY PROSTY","SIERPOWY","PODBRÓDKOWY","KOPNIĘCIE FRONTALNE","NISKIE KOPNIĘCIE"};
    // Zawodnicy różnią się preferencją, reakcją i tempem.
    static readonly int[,] Cards={
        {1,2,1,3,5,4,6,2},{2,1,3,2,4,5,1,6},{5,1,6,5,2,3,6,4},
        {3,4,2,1,4,6,5,3},{6,2,1,5,6,3,4,1},{1,3,2,5,4,6,3,2},{4,6,2,3,1,4,5,2}
    };
    static readonly float[] Pace={.94f,.89f,.96f,1.04f,.86f,.88f,1.09f};
    public int Id{get;private set;}
    public int Move{get;private set;}
    public Phase Stage{get;private set;}
    public bool Active{get{return Stage!=Phase.Off;}}
    public int Score{get;private set;}
    public int Rival{get;private set;}
    public int Dodges{get;private set;}
    public int Covers{get;private set;}
    public float Left{get;private set;}
    public float Progress{get{return duration>.0001f?Math.Min(1,elapsed/duration):0;}}
    // Odczyt ze skóry siedmiu postaci w klatce kontaktu. Wartości w mm, por. Zasieg.csv.
    static readonly short[,] Ranges={
        {1137,1094,966,980,1186,1246},
        {1111,1074,946,962,1148,1196},
        {1055,1019,900,914,1089,1136},
        {1124,1082,954,969,1172,1230},
        {1068,1030,912,924,1116,1167},
        {1101,1063,939,952,1140,1193},
        {1172,1127,992,1007,1223,1284},
    };
    static readonly short[,] Lateral={
        {-155,-41,-7,-7,-15,-119},
        {-160,-36,-21,-12,-7,-130},
        {-146,-36,-9,-10,-8,-106},
        {-155,-42,-11,-9,-16,-119},
        {-145,-37,-7,-8,-12,-110},
        {-153,-37,-10,-10,-8,-112},
        {-160,-46,-8,-8,-18,-137},
    };
    public float NextIdeal{get{return Ranges[Id,Cards[Id,turn%8]-1]*.001f;}}
    public float Ideal{get{return Stage==Phase.Punch?Ranges[Id,Move-1]*.001f:NextIdeal;}}
    public float Side{get{return Stage==Phase.Punch?Lateral[Id,Move-1]*.001f:0;}}
    public float HitTime{get{return Stage==Phase.Punch?Math.Max(0,duration*.50f-elapsed):0;}}
    public bool Blocked{get{return block>0;}}
    public string Message{get;private set;}
    public bool JustHit{get;private set;}
    public bool JustMissed{get;private set;}
    public bool JustBlocked{get;private set;}
    public int Hits{get;private set;}
    public float MotionPhase{get{return Stage==Phase.Punch&&(JustHit||JustMissed||JustBlocked)?.5f:Progress;}}
    float duration,elapsed,block,cooldown,recover,hold,flash;
    int turn,tries;bool counter,struck;
    void Play(Phase phase,int clip,float seconds)
    {
        Stage=phase;Move=clip;duration=seconds;elapsed=0;struck=false;
    }
    void Say(string msg){Message=msg;flash=.52f;}
    public bool Start(int id,int seconds)
    {
        if(Active||seconds<1||id<0||id>6)return false;
        Id=id;Left=seconds;Score=Rival=Dodges=Covers=tries=turn=Hits=0;
        hold=block=cooldown=recover=flash=0;counter=struck=JustHit=JustMissed=JustBlocked=false;
        Play(Phase.Wait,0,1.3f);Say("START");return true;
    }
    public void Stop(){Stage=Phase.Off;Move=0;block=0;counter=false;JustHit=JustMissed=JustBlocked=false;}
    public bool Cover()
    {
        if(!Active||cooldown>0||recover>0)return false;
        block=.374f;cooldown=.427f;Say("GARDA");return true;
    }
    public bool Strike(float distance,float facing,bool kick)
    {
        if(!Active||recover>0||Blocked||facing<.55f||distance>(kick?1.16f:1.015f)||distance<.23f)return false;
        float width=kick?.36f:.316f;
        if(distance*distance*(1-facing*facing)>width*width)return false;
        recover=kick?.42f:.28f;tries++;
        if(Stage==Phase.Dodge||Stage==Phase.Guard)return false;
        bool opening=Stage==Phase.Wait&&elapsed>.13f;
        bool early=Stage==Phase.Punch&&Progress<.265f;
        if((opening||early)&&((tries*3+turn+Id*2)%7)<(Id==4?4:3))
        {
            bool duck=(tries+Id)%2==0;
            if(duck)Dodges++;else Covers++;
            Play(duck?Phase.Dodge:Phase.Guard,duck?7+tries%2:9,(duck?.55f:.438f)*Pace[Id]);
            counter=true;Say(duck?"UNIK RYWALA":"BLOK RYWALA");return false;
        }
        bool punish=Stage==Phase.Punch&&Progress>=.48f&&Progress<.85f;
        if(Stage==Phase.Stagger&&Progress<.74f)return false;
        int n=punish?2:1;Score+=n;Hits++;counter=false;
        Play(Phase.Stagger,kick?11:10,(kick?.56f:.44f)*Pace[Id]);
        Say(punish?"KONTRA +2":"TRAFIENIE +1");return true;
    }
    void Attack()
    {
        int k=Cards[Id,turn++%8];
        Play(Phase.Punch,k,Pace[Id]*(k>=5?1.112f:k==1?.697f:k==3?.826f:.744f)*(counter?.84f:1));
        Say(counter?"KONTRA":"");counter=false;
    }
    public void Tick(float dt,float distance,float facing,float offset)
    {
        JustHit=JustMissed=JustBlocked=false;
        if(!Active||dt<=0)return;
        // Mniejsze kroki zachowują pojedynczy kontakt przy niskiej liczbie klatek.
        while(dt>.000001f&&Active)
        {
            float d=Math.Min(.025f,dt);dt-=d;Left=Math.Max(0,Left-d);
            if(Left<=0){Stop();break;}
            elapsed+=d;block-=d;cooldown-=d;recover-=d;hold-=d;flash-=d;
            if(flash<=0)Message="";
            if(Stage==Phase.Wait)
            {
                if(elapsed>=duration&&distance<1.098f)Attack();
                continue;
            }
            if(Stage==Phase.Punch&&!struck&&Progress>=.5f)
            {
                struck=true;float reach=Ideal+.066f;
                float width=Move==Hook||Move==LowKick?.295f:.235f;
                if(distance>reach||Math.Abs(offset)>width||distance<.46f){JustMissed=true;Say("POZA ZASIĘGIEM");}
                else if(block>0&&facing>.35f){JustBlocked=true;Say("BLOK");}
                else {Rival++;JustHit=true;Say("PUNKT RYWALA");}
            }
            if(elapsed>=duration&&!(JustHit||JustMissed||JustBlocked))
            {
                if((counter||Stage==Phase.Punch&&turn%4==1&&turn%8!=0)&&distance<1.118f)Attack();
                else Play(Phase.Wait,0,Pace[Id]*(.365f+(turn%3)*.137f));
            }
        }
    }
}
