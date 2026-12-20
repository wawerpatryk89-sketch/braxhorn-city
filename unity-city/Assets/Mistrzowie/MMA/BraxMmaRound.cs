using System;

// Logika zawodnika niezależna od widoku, animacji i liczby klatek.
public sealed class BraxMmaRound
{
    public enum Exercise { None, Main, Technique, Ground, Heavy, Speed, Dummy, Bench, Dumbbells, Kettles }
    public Exercise Mode {get; private set;}
    public int Points {get; private set;}
    public int Fails {get; private set;}
    public int Chain {get; private set;}
    public int BestChain {get; private set;}
    public int Focus {get; private set;}
    public int Seconds {get; private set;}
    public int Energy {get; private set;} = 100;
    public float Left {get; private set;}
    public int Next {get; private set;}
    public bool Active {get {return Mode != Exercise.None;}}
    public bool Weight {get {return Mode==Exercise.Bench || Mode==Exercise.Dumbbells || Mode==Exercise.Kettles;}}
    public bool Swing {get {return Mode==Exercise.Heavy || Mode==Exercise.Speed || Mode==Exercise.Dummy;}}
    public float Elapsed {get {return Seconds-Left;}}
    public bool Window
    {
        get {
            float delay=Mode==Exercise.Bench ? 2.4f : 1.8f;
            float phase=Elapsed%delay;
            return phase>=delay*.375f && phase<=delay*.79f;
        }
    }
    public bool Kick
    {
        get {
            if(Mode==Exercise.Speed) return false;
            if(Mode==Exercise.Technique) return Next%2==1;
            if(Focus==1) return false;
            if(Focus==2) return true;
            return Next%5==2||Next%5==4;
        }
    }
    float lastTime, nextDeadline;
    int lastCycle;
    public void Restore(int n) {Energy=Math.Min(100,Energy+Math.Max(0,n));}
    public bool Begin(Exercise type,int seconds,int focus)
    {
        if(Active||type==Exercise.None||seconds<1||Energy<=0)return false;
        Mode=type;Seconds=seconds;Left=seconds;Focus=focus;
        BestChain=Points=Chain=Fails=Next=0;
        lastTime=-2;lastCycle=-1;nextDeadline=5;
        return true;
    }
    public void Stop(){Mode=Exercise.None;Left=0;}
    public bool Tick(float dt)
    {
        if(!Active||dt<=0)return false;
        Left=Math.Max(0,Left-dt);
        if(Left<=0||Energy==0){Stop();return true;}
        if(!Weight&&Elapsed>=nextDeadline) {Chain=0;Fails++;nextDeadline=Elapsed+5;}
        return false;
    }
    bool Score(bool ok)
    {
        if(!Active||Energy==0||Elapsed-lastTime<.26f)return false;
        lastTime=Elapsed;
        if(!ok){Chain=0;Fails++;return false;}
        Points++;Chain++;BestChain=Math.Max(Chain,BestChain);Next++;
        nextDeadline=Elapsed+5;Energy=Math.Max(0,Energy-(Weight?2:1));return true;
    }
    public bool Strike(bool kick,bool target)
    {
        if(!Active||Weight||Mode==Exercise.Ground||!target)return false;
        return Score(Kick==kick);
    }
    public bool Rep()
    {
        if(!Weight)return false;
        int cycle=(int)(Elapsed/(Mode==Exercise.Bench?2.4f:1.8f));
        if(cycle==lastCycle)return false;
        bool hit=Score(Window);
        if(hit)lastCycle=cycle;
        return hit;
    }
    // Cztery strefy maty względem jej środka. Zmiana dopiero po wejściu w cel.
    public bool Position(float dx,float dz)
    {
        if(Mode!=Exercise.Ground)return false;
        float x=Next%4==0?2.8f:Next%4==2?-2.8f:0;
        float z=Next%4==1?2.8f:Next%4==3?-2.8f:0;
        return (dx-x)*(dx-x)+(dz-z)*(dz-z)<=1.21f && Score(true);
    }
    public static bool InReach(float dx,float dz,float fx,float fz,bool kick)
    {
        float d2=dx*dx+dz*dz;
        float range=kick?1.85f:1.55f;
        return d2>.004f && d2<range*range && dx*fx+dz*fz > .45f*Math.Sqrt(d2);
    }
}
