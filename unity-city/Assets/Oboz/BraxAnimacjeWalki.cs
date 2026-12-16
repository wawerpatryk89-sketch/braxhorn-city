using System;

// Clip presentation only. Measured keys (seconds on screen, seconds in the
// source clip) from the pinned v271 performances of Brax and Nyxa. The source
// poses are never resampled or edited. No world motion, inputs or hit rules.
internal static class BraxAnimacjeWalki
{
    internal static bool UsesTProfile(string id) => id=="PITBULL" || id=="BULDOG" || id=="GORYL";

    internal readonly struct Timing
    {
        public readonly float Duration;
        readonly float t1, source1, t2, source2;

        public Timing(float duration, float t1=0, float source1=0, float t2=0, float source2=0)
        {
            Duration=duration;
            this.t1=t1;
            this.source1=source1;
            this.t2=t2>0?t2:t1;
            this.source2=t2>0?source2:source1;
        }

        public float Sample(float elapsed, float length)
        {
            if(elapsed<=0f)return 0f;
            if(elapsed>=Duration)return length;
            if(elapsed<t1)return source1*elapsed/t1;
            if(elapsed<t2)return source1+(source2-source1)*(elapsed-t1)/(t2-t1);
            return source2+(length-source2)*(elapsed-t2)/(Duration-t2);
        }
    }

    // Only authored changes of pace need intermediate keys. Paired clips
    // share the attacker's timeline, even if their file lengths differ.
    public static Timing For(string fighter, string id, float length)
    {
        // The City boxer keeps the original 30 fps timing of all his clips.
        // Arena's presentation remaps must not accelerate a different take.
        if(fighter=="BOKSER"||UsesTProfile(fighter))return new Timing(length);
        if(fighter=="BRAX")
        {
            switch(id)
            {
                case "IDLE": return new Timing(2.24242427f);
                case "APPROACH": return new Timing(1.04404598f);
                case "WALK_FORWARD": return new Timing(1.04404598f);
                case "WALK_BACK": return new Timing(0.57971015f);
                case "RUN": return new Timing(0.66062664f);
                case "LIGHT_PUNCH": return new Timing(0.74578916f, 0.2f, 0.39689925f, 0.36578916f, 0.76072355f);
                case "HEAVY_PUNCH": return new Timing(0.89184555f, 0.36f, 0.96000004f, 0.39184555f, 1.02620694f);
                case "LIGHT_PUNCH_CLOSE": return new Timing(0.74578916f, 0.2f, 0.39689925f, 0.36578916f, 0.76072355f);
                case "DOUBLE_PUNCH": return new Timing(0.51428571f);
                case "UPPERCUT": return new Timing(0.77303649f);
                case "LIGHT_KICK": return new Timing(0.71848004f, 0.3f, 0.56666667f, 0.33848004f, 0.63333333f);
                case "HEAVY_KICK": return new Timing(1.01920635f, 0.42f, 0.61666667f, 0.51920635f, 0.8f);
                case "ENERGY_SPECIAL": return new Timing(0.98124097f);
                case "LEAN": return new Timing(1.06060602f);
                case "GETUP": return new Timing(0.91666666f);
                case "COMBO": return new Timing(2.70212139f, 0.64919757f, 0.68165745f);
                case "BACKFLIP": return new Timing(1.37485976f);
                case "FALL": return new Timing(0.90909091f);
                case "GT_RearArchDrop_vs_NYXA": return new Timing(2.58666665f);
                case "GT_PunchSlam_vs_NYXA": return new Timing(2.05555556f);
                case "GT_ClinchKnee_vs_NYXA": return new Timing(1.73333337f);
            }
        }
        if(fighter=="NYXA")
        {
            switch(id)
            {
                case "IDLE": return new Timing(3.3030304f);
                case "APPROACH": return new Timing(0.84967136f);
                case "WALK_FORWARD": return new Timing(0.81613618f);
                case "WALK_BACK": return new Timing(0.61455259f);
                case "RUN": return new Timing(0.49937581f);
                case "LIGHT_PUNCH": return new Timing(0.62028986f, 0.2f, 0.23333333f, 0.33043478f, 0.38333333f);
                case "HEAVY_PUNCH": return new Timing(0.90750916f, 0.26862027f, 0.18333333f, 0.41147741f, 0.33333333f);
                case "ELBOW": return new Timing(1.12029383f);
                case "CLINCH_KNEE": return new Timing(1.24885215f);
                case "LIGHT_KICK": return new Timing(0.72284375f, 0.3f, 0.64329898f, 0.34284375f, 0.70927836f);
                case "HEAVY_KICK": return new Timing(0.93040404f, 0.39f, 0.7f, 0.43040404f, 0.76666667f);
                case "LEAN": return new Timing(1.35353536f);
                case "GETUP": return new Timing(2.16450208f);
                case "COMBO": return new Timing(2.80308484f, 0.61808434f, 0.64898856f);
                case "QUICK_BACK": return new Timing(0.36363636f);
                case "FALL": return new Timing(1.75619835f);
                case "PAIR207_NYXA_Armbreak": return new Timing(2.22988505f);
                case "PAIR207_NYXA_ClimbCrush": return new Timing(1.42528729f);
                case "PAIR210_NYXA_DropBack": return new Timing(1.21839077f);
            }
        }
        switch(id)
        {
            case "KO": return new Timing(1.42424242f);
            case "KO_HOLD": return new Timing(0.90909091f);
            case "LAND": return new Timing(0.19480519f);
            case "DOWN": return new Timing(0.27272727f);
            case "FLY": return new Timing(1.42424242f);
            case "FLY_LAND": return new Timing(0.40404039f);
            case "FLY_DOWN": return new Timing(0.31818182f);
            case "CLINCH_HOLD": return new Timing(0.36363636f);
            default: return new Timing(length);
        }
    }

    // Four original variations for each region, with both orientations.
    // Keep counters on the receiving rig, never in the shared style.
    static readonly string[][] variants = BuildReactions();
    static string[][] BuildReactions()
    {
        var names=new string[8][];
        string[] head={"HEAD_HIT","HIT_ON_SIDE_OF_HEAD","BIG_HIT_TO_HEAD","HEAD_HIT_1_"};
        string[] body={"HIT_TO_BODY","RIB_HIT","HIT_ON_SIDE_OF_BODY","KIDNEY_HIT"};
        for(int i=0;i<names.Length;i++)
        {
            string type=(i&4)==0?"HIT_NORMAL_":"HIT_COMBO_";
            string[] group=(i&2)==0?body:head;
            string suffix=(i&1)==0?"":"_MIRROR";
            names[i]=Array.ConvertAll(group,name=>type+name+suffix);
        }
        return names;
    }

    internal static readonly string[] BoxerHead={"HIT_HEAD","HIT_HEAD_RIGHT","HIT_HEAD_HEAVY"};
    internal static readonly string[] BoxerBody={"HIT_BODY","HIT_BODY_SIDE","HIT_BODY_HEAVY"};
    internal static readonly string[] PitbullHead={"HitHead","HitHeadAlt","HitHeavy","ComboFinisherRecoil"};
    internal static readonly string[] PitbullBody={"HitBody","HeavyHitRecoil"};
    public static bool Complete(string fighter,Func<string,bool> has)
    {
        if(fighter=="BOKSER")
        {
            foreach(var name in BoxerHead)if(!has(name))return false;
            foreach(var name in BoxerBody)if(!has(name))return false;
            return true;
        }
        if(UsesTProfile(fighter))
        {
            foreach(var name in PitbullHead)if(!has(name))return false;
            foreach(var name in PitbullBody)if(!has(name))return false;
            return true;
        }
        foreach(var group in variants)
            foreach(var name in group)
                if(!has(name))return false;
        return true;
    }

    internal sealed class Reactions
    {
        readonly int[] next=new int[variants.Length];
        readonly string[] ownHead,ownBody;
        public Reactions(string[] head=null,string[] body=null)
        {
            ownHead=head!=null&&head.Length>0?head:null;
            ownBody=body!=null&&body.Length>0?body:null;
        }
        public string Select(bool combo, bool head, bool mirror)
        {
            var own=head?ownHead:ownBody;
            if(own!=null)
            {
                // These are distinct source takes, not fabricated mirrored
                // versions. The receiver owns its own variation counters.
                int region=head?1:0;
                string action=own[next[region]%own.Length];
                next[region]=(next[region]+1)%own.Length;
                return action;
            }
            int i=(combo?4:0)+(head?2:0)+(mirror?1:0);
            var group=variants[i];
            var id=group[next[i]];
            next[i]=(next[i]+1)%group.Length;
            return id;
        }
    }
}
