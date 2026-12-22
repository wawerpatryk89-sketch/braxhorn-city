#if BRAX_WINDOWS
// BRAXHORN H4. Driver for the imported GLB. Distance in native metres.
// The game owns the avatar, its pose, input, timing and workout rules.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Braxhorn.FitnessV5
{
    [DisallowMultipleComponent]
    public sealed class H4Fitness : MonoBehaviour
    {
        [Serializable] public class Point { public string id,parent; public Vector3 p; }
        [Serializable] public class Spec
        {
            public string id,kind,title;
            public string[] parts;
            public Point[] points;
            public Vector3 mount,approach;
            public float yaw,distance;
        }
        [Serializable] public class Index { public Spec[] stations; }
        [Serializable] public class Box
        {
            public string name;
            public float x,y,z,sx,sy,sz,yaw;
        }
        [Serializable] public class Shapes { public Box[] boxes; }
        public TextAsset stationsJson,collidersJson;
        public bool buildColliders=true;
        public bool includeApproachPath=true;
        public bool initializeOnStart=true;
        readonly Dictionary<string,H4Driver> all=new Dictionary<string,H4Driver>();
        readonly Dictionary<Transform,H4Driver> busy=new Dictionary<Transform,H4Driver>();
        readonly List<Transform> finished=new List<Transform>();
        Transform geometry;
        public IEnumerable<H4Driver> Stations {get {return all.Values;}}
        public H4Driver Get(string id) { H4Driver d;return id!=null && all.TryGetValue(id,out d)?d:null; }
        public event Action<H4Driver,Transform,bool> Occupancy;
        public event Action<H4Driver,float> Sampled;
        void Start(){if(initializeOnStart && !geometry) Initialize();}
        public void Initialize()
        {
            if(geometry)return;
            if(!stationsJson || (buildColliders && !collidersJson))throw new InvalidOperationException("H4: assign both JSON TextAssets.");
            Transform root=transform;
            if(!root.Find("Bench_01")){
                root=null;
                foreach(var p in transform.GetComponentsInChildren<Transform>(true))
                    if(p.Find("Bench_01") && p.Find("InclinePress_01") && p.Find("Run_01")){root=p;break;}
            }
            if(!root)throw new InvalidOperationException("H4: missing GLB hierarchy. Keep the original nodes and local axes.");
            var index=JsonUtility.FromJson<Index>(stationsJson.text);
            if(index==null || index.stations==null || index.stations.Length!=119)throw new InvalidOperationException("H4: wrong station manifest.");
            var tmp=new Dictionary<string,H4Driver>();
            foreach(var spec in index.stations)
            {
                var node=root.Find(spec.id);
                if(!node)throw new InvalidOperationException("H4: missing "+spec.id);
                tmp.Add(spec.id,new H4Driver(spec,node));
            }
            var path=root.Find("H4_Link");
            if(path)path.gameObject.SetActive(includeApproachPath);
            if(buildColliders){
                var boxes=JsonUtility.FromJson<Shapes>(collidersJson.text);
                if(boxes==null || boxes.boxes==null || boxes.boxes.Length==0)throw new InvalidOperationException("H4: missing collider data.");
                var container=new GameObject("H4_Physics").transform;
                container.SetParent(root,false);
                foreach(var b in boxes.boxes){
                    if(!includeApproachPath && b.name=="H4_Link")continue;
                    H4Driver station;tmp.TryGetValue(b.name,out station);
                    var go=new GameObject("Hull_"+b.name);
                    go.layer=root.gameObject.layer;
                    go.transform.SetParent(container,false);
                    go.transform.localPosition=new Vector3(b.x,b.y,b.z);
                    go.transform.localRotation=Quaternion.Euler(0,b.yaw,0);
                    var col=go.AddComponent<BoxCollider>();
                    col.size=new Vector3(b.sx,b.sy,b.sz);
                    if(station!=null)station.Blockers.Add(col);
                }
            }
            geometry=root;
            foreach(var kv in tmp)all.Add(kv.Key,kv.Value);
        }
        public H4Driver Nearest(Vector3 world,float metres=1.7f)
        {
            if(!geometry || metres<=0)return null;
            H4Driver best=null;
            float dist=metres*metres;
            var local=geometry.InverseTransformPoint(world);
            foreach(var s in all.Values){
                if(s.User || !s.Root.gameObject.activeInHierarchy)continue;
                float d=(geometry.InverseTransformPoint(s.Approach)-local).sqrMagnitude;
                if(d<=dist){dist=d;best=s;}
            }
            return best;
        }
        // Optional collider list supports characters whose Collider is outside the visible skeleton.
        public bool TryBegin(string id,Transform actor,Collider[] body=null)
        {
            H4Driver s=Get(id);
            if(!isActiveAndEnabled || !actor || s==null || s.User || busy.ContainsKey(actor) || !s.Root.gameObject.activeInHierarchy)return false;
            if(busy.ContainsValue(s))return false;
            s.Begin(actor,body??actor.GetComponentsInChildren<Collider>(true));
            busy.Add(actor,s);
            if(Occupancy!=null)Occupancy(s,actor,true);
            return true;
        }
        public bool Sample(Transform actor,float amount)
        {
            H4Driver s;
            if(!actor || !busy.TryGetValue(actor,out s) || float.IsNaN(amount) || float.IsInfinity(amount))return false;
            s.Drive(amount);
            if(Sampled!=null)Sampled(s,amount);
            return true;
        }
        public void End(Transform actor)
        {
            H4Driver s;
            if(ReferenceEquals(actor,null) || !busy.TryGetValue(actor,out s))return;
            busy.Remove(actor);s.Stop();
            if(Occupancy!=null)Occupancy(s,actor,false);
        }
        void LateUpdate()
        {
            if(busy.Count==0)return;
            finished.Clear();
            foreach(var kv in busy)
                if(!kv.Key || !kv.Key.gameObject.activeInHierarchy || !kv.Value.Root || !kv.Value.Root.gameObject.activeInHierarchy)finished.Add(kv.Key);
                else kv.Value.Follow();
            foreach(var a in finished)End(a);
        }
        void OnDisable(){foreach(var a in new List<Transform>(busy.Keys))End(a);}
    }
}

#endif
