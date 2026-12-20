using System;

// Distances are in scene units. The loop includes the final arrival.
// At Plaża the two end holds meet across the wrap with open doors.
public static class BraxKursMM
{
    [Serializable] public struct Postoj {
        public float przyjazd, odjazd, droga;
        public int stacja;
    }
    public struct Stan {
        public float droga, drzwi, wysuw, stopien;
        public bool powrot, jedzie;
        public int przystanek;
    }
    static float Clip(float t) => Math.Max(0f,Math.Min(1f,t));
    static float Ease(float t){t=Clip(t);return t*t*(3-2*t);}
    static float Travel(float t) {
        t=Clip(t);
        if(t<.2f)return t*t/.32f;
        if(t>.8f)return 1f-(1f-t)*(1f-t)/.32f;
        return (t-.1f)/.8f;
    }
    public static Stan Sample(Postoj[] stops,float time,bool metro) {
        int last=stops.Length-1;
        float cycle=stops[last].odjazd;
        time%=cycle; if(time<0)time+=cycle;
        int i=0;while(i<last && time>=stops[i+1].przyjazd)i++;
        var here=stops[i];
        var pose=new Stan{droga=here.droga,przystanek=here.stacja,powrot=metro&&time>=cycle*.5f};
        if(time>here.odjazd && i<last) {
            var next=stops[i+1];float f=Travel((time-here.odjazd)/(next.przyjazd-here.odjazd));
            pose.droga+=(next.droga-here.droga)*f;pose.jedzie=true;pose.przystanek=0;
            return pose;
        }
        float since=time-here.przyjazd,until=here.odjazd-time;
        if(metro&&i==0)since+=25;
        if(metro&&i==last)until+=25;
        float end=metro? (i==0||i==last?6.88f:6.96f):3.30f;
        pose.drzwi=Math.Min(Ease((since-1f)/1.5f),Ease((until-end+1.5f)/1.5f));
        pose.wysuw=Math.Min(Ease((since-.68f)/.32f),Ease((until-end+2.14f)/.64f));
        pose.stopien=Math.Min(Ease((since-.44f)/.64f),Ease((until-end+2.14f)/.64f));
        return pose;
    }
    public static bool Crossed(float from,float to,float at) =>
        from<=to ? at>from && at<=to : at>from || at<=to;
}
