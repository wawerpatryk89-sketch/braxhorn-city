// BRAXHORN / Miasto Mistrzów. Runtime home interaction bridge for imported villas.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.Coast
{
    public interface IBraxhornHomeActions
    {
        bool TryBegin(BraxhornHome.Use use);
        bool TryAction(BraxhornHome.Use use, string action);
        void End(BraxhornHome.Use use, bool cancelled);
    }

    [DisallowMultipleComponent]
    public sealed class BraxhornHome : MonoBehaviour
    {
        [Serializable] public sealed class Definition { public Point[] points; }
        [Serializable] public sealed class Point
        {
            public string id, kind, label, node;
            public float x,y,z,yaw,ax,ay,az;
            public Vector3 Approach { get { return new Vector3(x,y,z); } }
            public Vector3 Anchor { get { return new Vector3(ax,ay,az); } }
        }
        public sealed class Use
        {
            public readonly BraxhornHome home;
            public readonly Point point;
            public readonly Transform player;
            internal readonly MonoBehaviour sink;
            public Vector3 Approach { get { return home.transform.TransformPoint(point.Approach); } }
            public Vector3 Anchor { get { return home.transform.TransformPoint(point.Anchor); } }
            public Quaternion Facing { get { return home.transform.rotation * Quaternion.AngleAxis(point.yaw,Vector3.up); } }
            internal Use(BraxhornHome h, Point p, Transform a, MonoBehaviour receiver)
            { home=h; point=p; player=a; sink=receiver; }
        }
        public enum MusicCommand { Play, Pause, Next, Volume, Stop }
        public enum Problem { None, NotReady, UnknownPoint, InvalidPlayer, TooFar, Occupied,
            MissingBinding, Rejected, MissingNode, MissingClip, InvalidValue, NotUsing }

        public TextAsset configuration;
        public bool initializeOnStart = true;
        [Tooltip("Game-side MonoBehaviour implementing IBraxhornHomeActions.")]
        public MonoBehaviour actionReceiver;
        public BraxhornVilla villa;
        public Transform observer;
        public AudioClip[] tracks;
        [Range(0f,1f)] public float initialVolume = .4f;
        [Min(1f)] public float soundRange = 15f;
        [Min(.1f)] public float reach = 1.55f;
        [Min(.1f)] public float verticalTolerance = 1.2f;
        [Min(.1f)] public float lampRange = 5.5f;
        [Min(1f)] public float lampDistance = 11f;
        [Range(1,4)] public int maxLights = 2;

        public bool Ready { get; private set; }
        public Problem LastProblem { get; private set; }
        public IEnumerable<Point> Points { get { return points.Values; } }
        readonly Dictionary<string,Point> points = new Dictionary<string,Point>();
        readonly Dictionary<string,GameObject> streams = new Dictionary<string,GameObject>();
        readonly Dictionary<string,Use> busy = new Dictionary<string,Use>();
        readonly Dictionary<Transform,Use> current = new Dictionary<Transform,Use>();
        readonly List<Use> stale = new List<Use>();
        readonly List<GameObject> owned = new List<GameObject>();
        readonly Dictionary<string,Light> lamps = new Dictionary<string,Light>();
        readonly HashSet<string> switched = new HashSet<string>();
        readonly List<string> visible = new List<string>();
        readonly WaitForSeconds interval = new WaitForSeconds(.2f);
        readonly HashSet<Transform> finishing = new HashSet<Transform>();
        Transform lastPlayer;
        AudioSource source;
        string speaker;
        int track=-1;
        bool paused, monitoring, closing;
        float WorldScale { get { return Mathf.Abs(transform.lossyScale.x); } }

        void Start() { if (initializeOnStart && !Ready && configuration) Initialize(configuration); }
        bool Fail(Problem reason) { LastProblem=reason; return false; }
        bool Ok() { LastProblem=Problem.None; return true; }
        static bool Finite(float f) { return !float.IsNaN(f) && !float.IsInfinity(f); }

        public bool Initialize(TextAsset data)
        {
            if (Ready) return data==configuration ? Ok() : Fail(Problem.InvalidValue);
            if (!data) return Fail(Problem.NotReady);
            Definition d;
            try { d=JsonUtility.FromJson<Definition>(data.text); }
            catch (Exception) { return Fail(Problem.InvalidValue); }
            if (d==null || d.points==null || d.points.Length==0) return Fail(Problem.InvalidValue);
            var nodes=new Dictionary<string,Transform>();
            foreach(Transform t in GetComponentsInChildren<Transform>(true))
                if(t!=transform) nodes[t.name]=nodes.ContainsKey(t.name)?null:t;
            var ids=new HashSet<string>();
            var water=new HashSet<string>();
            foreach(Point p in d.points)
            {
                if(p==null || string.IsNullOrEmpty(p.id) || !ids.Add(p.id) || string.IsNullOrEmpty(p.kind)
                    || !Finite(p.x) || !Finite(p.y) || !Finite(p.z) || !Finite(p.yaw)
                    || !Finite(p.ax) || !Finite(p.ay) || !Finite(p.az)) return Fail(Problem.InvalidValue);
                if(p.kind=="Tap" || p.kind=="Shower" || p.kind=="Bath")
                {
                    Transform n;
                    if(string.IsNullOrEmpty(p.node) || !nodes.TryGetValue(p.node,out n) || !n || !water.Add(p.node))
                        return Fail(Problem.MissingNode);
                }
                if(p.kind=="Door" && string.IsNullOrEmpty(p.node))return Fail(Problem.MissingNode);
            }
            foreach(Point p in d.points)
            {
                points.Add(p.id,p);
                if(p.kind=="Tap" || p.kind=="Shower" || p.kind=="Bath")
                {
                    var stream=nodes[p.node].gameObject;
                    stream.SetActive(false);
                    streams.Add(p.id,stream);
                }
            }
            if(!villa) villa=GetComponent<BraxhornVilla>();
            configuration=data; Ready=true;
            return Ok();
        }
        public bool TryGetPoint(string id,out Point point)
        {
            point=null;
            return !string.IsNullOrEmpty(id) && points.TryGetValue(id,out point);
        }
        static string Key(Point p) { return string.IsNullOrEmpty(p.node) ? "id/"+p.id : "node/"+p.node; }
        public bool IsBusy(string id)
        {
            Point p;
            return TryGetPoint(id,out p) && busy.ContainsKey(Key(p));
        }
        public bool TryGetUse(Transform player,out Use use)
        {
            use=null;
            return player && current.TryGetValue(player,out use);
        }
        bool InRange(Transform player,Point point,float radius)
        {
            Vector3 d=transform.InverseTransformPoint(player.position)-point.Approach;
            return Mathf.Abs(d.y)<=verticalTolerance && d.x*d.x+d.z*d.z<=radius*radius;
        }
        public bool TryNearest(Transform player,out string id)
        {
            id=null;
            if(!Ready || !isActiveAndEnabled || !player || !player.gameObject.activeInHierarchy)return false;
            Vector3 pos=transform.InverseTransformPoint(player.position);
            float min=float.PositiveInfinity;
            foreach(Point p in points.Values)
            {
                Vector3 d=pos-p.Approach;
                float r=d.x*d.x+d.z*d.z;
                if(Mathf.Abs(d.y)>verticalTolerance || r>reach*reach || r>=min)continue;
                min=r;id=p.id;
            }
            return id!=null;
        }
        bool CanReach(string id,Transform player,out Point p)
        {
            p=null;
            if(!Ready || !isActiveAndEnabled || closing)return Fail(Problem.NotReady);
            if(!TryGetPoint(id,out p))return Fail(Problem.UnknownPoint);
            if(!player || !player.gameObject.activeInHierarchy)return Fail(Problem.InvalidPlayer);
            if(!InRange(player,p,reach))return Fail(Problem.TooFar);
            return true;
        }
        public bool TryUse(string id, Transform player)
        {
            Point p;
            if(!CanReach(id,player,out p))return false;
            Use prev;
            if(current.TryGetValue(player,out prev))
            {
                if(p.kind=="Tap" && prev.point==p)return Exit(player);
                return Fail(Problem.Occupied);
            }
            if(busy.ContainsKey(Key(p)) || finishing.Contains(player))return Fail(Problem.Occupied);
            switch(p.kind)
            {
                case "Music":
                    return TryMusic(id,player,source && source.isPlaying && speaker==id?MusicCommand.Pause:MusicCommand.Play);
                case "Light":
                    lastPlayer=player;
                    if(!switched.Remove(id))switched.Add(id);
                    RefreshLights();Monitor();
                    return Ok();
                case "Door":
                    float open;
                    if(!villa || !villa.TryGetPosition(p.node,out open))return Fail(Problem.MissingBinding);
                    return (open<.5f?villa.Open(p.node):villa.Close(p.node))?Ok():Fail(Problem.Rejected);
            }
            var receiver=p.kind=="Tap" ? null : actionReceiver;
            if(p.kind!="Tap" && (!receiver || !receiver.isActiveAndEnabled || !(receiver is IBraxhornHomeActions)))
                return Fail(Problem.MissingBinding);
            GameObject water;
            if(streams.TryGetValue(p.id,out water) && !water)return Fail(Problem.MissingNode);
            var use=new Use(this,p,player,receiver);
            current.Add(player,use);busy.Add(Key(p),use);
            bool accept=!receiver;
            if(receiver)
            {
                try { accept=((IBraxhornHomeActions)receiver).TryBegin(use); }
                catch(Exception ex){ Debug.LogException(ex,this); }
            }
            Use after;
            if(!current.TryGetValue(player,out after) || after!=use)
                return accept?Ok():Fail(Problem.Rejected);
            if(!accept)
            {
                current.Remove(player);busy.Remove(Key(p));
                return Fail(Problem.Rejected);
            }
            if(water)water.SetActive(true);
            Monitor();
            return Ok();
        }

        public bool TryAction(Transform player,string action)
        {
            Use use;
            if(!TryGetUse(player,out use))return Fail(Problem.NotUsing);
            if(string.IsNullOrEmpty(action))return Fail(Problem.InvalidValue);
            if(!use.sink || !use.sink.isActiveAndEnabled)return Fail(Problem.MissingBinding);
            try {return ((IBraxhornHomeActions)use.sink).TryAction(use,action)?Ok():Fail(Problem.Rejected);}
            catch(Exception ex){Debug.LogException(ex,this);Cancel(player);return Fail(Problem.Rejected);}
        }
        public bool Exit(Transform player){return Finish(player,false);}
        public bool Cancel(Transform player){return Finish(player,true);}
        bool Finish(Transform actor,bool cancelled)
        {
            Use use;
            if(ReferenceEquals(actor,null) || !current.TryGetValue(actor,out use))return Fail(Problem.NotUsing);
            current.Remove(actor);
            GameObject water;
            if(streams.TryGetValue(use.point.id,out water) && water)water.SetActive(false);
            finishing.Add(actor);
            bool ok=true;
            try
            {
                if(use.sink)((IBraxhornHomeActions)use.sink).End(use,cancelled);
            }
            catch(Exception ex){Debug.LogException(ex,this);ok=false;}
            finally {finishing.Remove(actor);busy.Remove(Key(use.point));}
            return ok?Ok():Fail(Problem.Rejected);
        }

        GameObject Helper(string name,Vector3 anchor)
        {
            var go=new GameObject(name);
            go.layer=gameObject.layer;
            go.transform.SetParent(transform,false);
            go.transform.localPosition=anchor;
            owned.Add(go);
            return go;
        }
        public bool TryMusic(string id,Transform player,MusicCommand cmd,float value=0f)
        {
            Point p;
            if(!CanReach(id,player,out p))return false;
            if(p.kind!="Music")return Fail(Problem.UnknownPoint);
            if(current.ContainsKey(player))return Fail(Problem.Occupied);
            if(cmd==MusicCommand.Pause || cmd==MusicCommand.Stop)
            {
                if(!source || speaker!=id)return Fail(Problem.NotReady);
                if(cmd==MusicCommand.Stop){source.Stop();paused=false;}
                else
                {
                    if(!source.isPlaying)return Fail(Problem.NotReady);
                    source.Pause();paused=true;
                }
                return Ok();
            }
            if(cmd==MusicCommand.Volume)
            {
                if(!Finite(value))return Fail(Problem.InvalidValue);
                initialVolume=Mathf.Clamp01(value);
                if(source)source.volume=initialVolume;
                return Ok();
            }
            if(cmd!=MusicCommand.Play && cmd!=MusicCommand.Next)return Fail(Problem.InvalidValue);
            if(tracks==null || tracks.Length==0)return Fail(Problem.MissingClip);
            int index=track<0?0:(track+(cmd==MusicCommand.Next?1:0))%tracks.Length;
            int count=0;
            while(!tracks[index] || tracks[index].loadState==AudioDataLoadState.Failed)
            {
                if(++count>=tracks.Length)return Fail(Problem.MissingClip);
                index=(index+1)%tracks.Length;
            }
            if(!source)
            {
                source=Helper("BHV_Speaker",p.Anchor).AddComponent<AudioSource>();
                source.playOnAwake=false; source.loop=true; source.spatialBlend=1; source.dopplerLevel=0;
                source.rolloffMode=AudioRolloffMode.Linear;
                source.minDistance=1.2f*WorldScale;
                source.maxDistance=Mathf.Max(soundRange,1.5f)*WorldScale;
                source.volume=Mathf.Clamp01(initialVolume);
            }
            source.transform.localPosition=p.Anchor;speaker=id;
            if(cmd==MusicCommand.Play && source.clip==tracks[index])
            {
                if(paused)source.UnPause();
                else if(!source.isPlaying)source.Play();
            }
            else {source.clip=tracks[index];source.Play();}
            paused=false;track=index;
            return Ok();
        }

        void RefreshLights()
        {
            Transform eye=observer?observer:lastPlayer;
            visible.Clear();
            if(eye && eye.gameObject.activeInHierarchy)
            {
                Vector3 pos=transform.InverseTransformPoint(eye.position);
                int budget=Mathf.Clamp(maxLights,1,4);
                for(int i=0;i<budget;i++)
                {
                    float best=lampDistance*lampDistance;
                    string selected=null;
                    foreach(string id in switched)
                    {
                        if(visible.Contains(id))continue;
                        Point p=points[id];
                        if(Mathf.Abs(p.y-pos.y)>2.3f)continue;
                        float distance=(p.Anchor-pos).sqrMagnitude;
                        if(distance<=best){best=distance;selected=id;}
                    }
                    if(selected==null)break;
                    visible.Add(selected);
                    if(!lamps.ContainsKey(selected))
                    {
                        var lamp=Helper("BHV_Lamp_"+selected,points[selected].Anchor).AddComponent<Light>();
                        lamp.type=LightType.Point;
                        lamp.shadows=LightShadows.None;
                        lamp.range=lampRange*WorldScale;
                        lamp.intensity=1.24f;
                        lamp.color=new Color(1,.88f,.72f);
                        lamps.Add(selected,lamp);
                    }
                }
            }
            foreach(var kv in lamps)if(kv.Value)kv.Value.enabled=visible.Contains(kv.Key);
        }
        void Monitor(){ if(!monitoring && isActiveAndEnabled)StartCoroutine(Watch()); }
        IEnumerator Watch()
        {
            monitoring=true;
            while(current.Count>0 || switched.Count>0)
            {
                yield return interval;
                stale.Clear();
                foreach(Use u in current.Values)
                    if(!u.player || !u.player.gameObject.activeInHierarchy ||
                        (u.point.kind=="Tap" ? !InRange(u.player,u.point,reach+.3f) :
                            !u.sink || !u.sink.isActiveAndEnabled))stale.Add(u);
                for(int i=0;i<stale.Count;i++)Cancel(stale[i].player);
                if(switched.Count>0)RefreshLights();
            }
            stale.Clear();monitoring=false;
        }
        void OnDisable()
        {
            closing=true; StopAllCoroutines();monitoring=false;
            var rest=new List<Transform>(current.Keys);
            foreach(var actor in rest)Cancel(actor);
            switched.Clear();RefreshLights();stale.Clear();
            if(source)source.Stop();
            paused=false;closing=false;
        }
        void OnDestroy(){foreach(var go in owned)if(go)Destroy(go);}
    }
}
