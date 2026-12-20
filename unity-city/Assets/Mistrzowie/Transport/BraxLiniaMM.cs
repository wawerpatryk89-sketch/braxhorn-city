using System;
using UnityEngine;

// One controller for the complete train. Each rigid section follows the chord
// between its own two articulation points. No per-frame lookup of geometry.
[DefaultExecutionOrder(-220),DisallowMultipleComponent]
public sealed class BraxLiniaMM : MonoBehaviour
{
    [Serializable] public struct Part {
        public Transform node;
        public float start,end,centre;
        public bool passenger;
    }
    [Serializable] public struct Leaf {
        public Transform node;
        public Vector3 rest,travel;
        public bool bridge;
        public float centre;
    }
    [Serializable] public struct Cue {
        public float seconds;
        public AudioClip clip;
        public Vector3 point;
        public bool platform;
        public float volume;
    }
    public Part[] parts;
    public Leaf[] leaves;
    public Transform[] centrum,plaza;
    public Vector3[] line;
    public float[] metres;
    public BraxKursMM.Postoj[] stops;
    public Cue[] cues;
    public bool metro;
    public AudioSource voice,effects,announcer,hum;
    public AudioClip rolling,idle;
    float time,seek;
    BraxGymPlayer player;
    const float K=2.33f/1.8f;
    Vector3 At(float d) {
        int lo=0,hi=metres.Length-1;
        if(!metro) d=Mathf.Repeat(d,metres[hi]);
        while(hi>lo+1) {int mid=(lo+hi)/2;if(metres[mid]<=d)lo=mid;else hi=mid;}
        return Vector3.Lerp(line[lo],line[hi],Mathf.InverseLerp(metres[lo],metres[hi],d));
    }
    static void Display(Transform[] set,bool active) {
        if(set==null)return;
        foreach(var t in set)if(t && t.gameObject.activeSelf!=active)t.gameObject.SetActive(active);
    }
    public void Position(BraxKursMM.Stan pose) {
        foreach(var part in parts) {
            Vector3 a=At(pose.droga+part.start*K),b=At(pose.droga+part.end*K);
            part.node.SetPositionAndRotation(At(pose.droga+part.centre*K),
                Quaternion.Euler(0,-Mathf.Atan2(b.z-a.z,b.x-a.x)*Mathf.Rad2Deg,0));
        }
        foreach(var l in leaves) {
            Vector3 v=l.travel;
            v.x*=pose.drzwi;v.z*=l.bridge?pose.stopien:pose.wysuw;
            l.node.localPosition=l.rest+v;
        }
        Display(centrum,!pose.powrot);Display(plaza,pose.powrot);
    }
    void Start() {
        Position(BraxKursMM.Sample(stops,0,metro));
        if(hum&&idle){hum.clip=idle;hum.loop=true;hum.Play();}
    }
    Transform Onboard(Vector3 p) {
        foreach(var part in parts) {
            if(!part.passenger)continue;
            Vector3 q=part.node.InverseTransformPoint(p);
            float floor=metro?1.1f:.345f;
            if(q.y<floor-.18f||q.y>floor+1.65f||Mathf.Abs(q.z)>(metro?1.25f:1.17f))continue;
            if(q.x>=part.start-part.centre-.25f && q.x<=part.end-part.centre+.25f)return part.node;
        }
        return null;
    }
    bool Blocked(Vector3 p) {
        foreach(var l in leaves) {
            if(l.bridge)continue;
            Vector3 q=l.node.parent.InverseTransformPoint(p);
            float floor=metro?1.1f:.345f;
            if(Mathf.Abs(q.x-l.centre)<(metro?1f:.9f)&&Mathf.Abs(q.z-1.18f)<.36f&&
                q.y>floor-.30f && q.y<floor+1.6f)return true;
        }
        return false;
    }
    void Update() {
        if(Time.deltaTime<=0)return;
        if(!player && Time.unscaledTime>=seek){
#if UNITY_2023_1_OR_NEWER
            player=UnityEngine.Object.FindFirstObjectByType<BraxGymPlayer>();
#else
            player=UnityEngine.Object.FindObjectOfType<BraxGymPlayer>();
#endif
            seek=Time.unscaledTime+1;
        }
        if(player&&player.Wstrzymany)return;
        float period=stops[stops.Length-1].odjazd;
        float next=Mathf.Repeat(time+Mathf.Min(Time.deltaTime,.25f),period);
        var now=BraxKursMM.Sample(stops,time,metro);
        var pose=BraxKursMM.Sample(stops,next,metro);
        bool walk=player&&player.ready&&!player.Martwy&&player.body&&player.body.enabled&&!player.seat&&!player.vessel;
        var point=walk?player.body.transform.position:Vector3.zero;
        if(walk&&pose.drzwi<now.drzwi&&Blocked(point))return;
        Transform ride=walk?Onboard(point):null;
        Vector3 local=ride?ride.InverseTransformPoint(point):Vector3.zero;
        if(now.droga!=pose.droga||now.drzwi!=pose.drzwi||now.wysuw!=pose.wysuw||
           now.stopien!=pose.stopien||now.powrot!=pose.powrot) {
            Position(pose);
            if(ride) {
                Physics.SyncTransforms();
                Vector3 shift=ride.TransformPoint(local)-point;
                if(shift.sqrMagnitude>.0000001f)player.body.Move(shift);
            }
        }
        if(hum&&rolling&&idle && (pose.jedzie!=now.jedzie||!hum.isPlaying)){
            hum.clip=pose.jedzie?rolling:idle;hum.Play();
        }
        if(cues!=null)foreach(var cue in cues){
            if(!cue.clip||!BraxKursMM.Crossed(time,next,cue.seconds))continue;
            var source=cue.platform?announcer:cue.clip.name.StartsWith("PL_",StringComparison.Ordinal)?voice:effects;
            if(!source)continue;
            if(cue.platform)source.transform.position=cue.point;
            if(source!=effects)source.Stop();
            source.PlayOneShot(cue.clip,cue.volume);
        }
        time=next;
    }
}
