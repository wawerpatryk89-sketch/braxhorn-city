using System;
using UnityEngine;
using System.Collections.Generic;

namespace Braxhorn.YachtClub
{
    [Serializable] public sealed class Layout
    {
        public Shape[] boxes;
        public Leaf[] doors;
        public Marker[] anchors;
        public float doorClipSeconds;
    }
    [Serializable] public sealed class Shape { public string id,kind; public float[] center,size; }
    [Serializable] public sealed class Marker { public string id,category; public float[] position,forward; }
    [Serializable] public sealed class Leaf
    {
        public string node;
        public float[] closed,open,localColliderCenter,localColliderSize;
    }

    // All coordinates are in the nominal local space of the parent: entrance toward -Z.
    public sealed class OfficeFittings
    {
        sealed class Slider { public Transform node; public Vector3 atRest,axis; }
        readonly Transform root;
        readonly List<Slider> moving=new List<Slider>();
        readonly List<Renderer>[] screens={new List<Renderer>(),new List<Renderer>(),new List<Renderer>(),new List<Renderer>()};
        readonly Transform[] panelNodes=new Transform[4];
        readonly Vector3[] spots=new Vector3[6];
        readonly string[] bound=new string[4];
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly Layout layout;
        readonly List<Transform> solids=new List<Transform>();
        static readonly string[] keys={"PC_L","PC_P","Kiosk_L","Kiosk_P"};
        static readonly string[] points={"Klient_L","Klient_P","Kiosk_L","Kiosk_P","Obsluga_L","Obsluga_P"};
        static readonly string[] maps={"_MainTex","_BaseMap","_BaseColorTexture","baseColorTexture","_EmissionMap","emissiveTexture","_EmissiveColorMap","_EmissiveTexture"};
        float fraction;
        bool wasAtDoor;
        static Vector3 V(float[] a){return new Vector3(a[0],a[1],a[2]);}
        public OfficeFittings(Transform root,Layout data,bool addBoxes)
        {
            this.root=root;layout=data;
            var all=root.GetComponentsInChildren<Transform>(true);
            foreach(var m in data.anchors)
            {
                int n=Array.IndexOf(points,m.id);
                if(n>=0) spots[n]=V(m.position);
            }
            foreach(var t in all)
            {
                int n=Array.IndexOf(keys,t.name);
                if(n>=0)
                {
                    panelNodes[n]=t;
                    var sub=t.GetComponentsInChildren<Renderer>(true);
                    foreach(var s in sub) if(!screens[n].Contains(s))screens[n].Add(s);
                }
                foreach(var d in layout.doors)
                {
                    if(t.name!=d.node || !t.parent)continue;
                    Vector3 a=root.InverseTransformPoint(t.position);
                    if((a-V(d.closed)).sqrMagnitude>.01f)
                    {
                        Debug.LogError("BRAXHORN • Sprawdź skalę, obrót i początek modelu. Oczekiwano "+d.node+" przy "+V(d.closed)+", jest "+a,root);
                        continue;
                    }
                    moving.Add(new Slider{node=t,atRest=t.localPosition,axis=t.parent.InverseTransformVector(root.TransformVector(V(d.open)-V(d.closed)))});
                }
            }
            for(int i=0;i<4;i++)
                if(!panelNodes[i]||screens[i].Count==0)Debug.LogWarning("BRAXHORN • Sprawdź nazwę wyświetlacza "+keys[i],root);
            if(moving.Count<2){Debug.LogWarning("BRAXHORN • Brak obu skrzydeł. Sprawdź zgodność osi przed dodaniem kolizji.",root);return;}
            if(!addBoxes)return;
            foreach(var s in data.boxes)
            {
                if(s.kind=="trigger"||s.kind=="safetyTrigger")continue;
                AddBox(s.id,V(s.center),V(s.size));
            }
            foreach(var d in data.doors)
            {
                var t=AddBox("Kolizja_"+d.node,V(d.closed),V(d.localColliderSize));
                t.GetComponent<BoxCollider>().center=V(d.localColliderCenter);
                moving.Add(new Slider{node=t,atRest=t.localPosition,axis=V(d.open)-V(d.closed)});
            }
        }
        Transform AddBox(string label,Vector3 pos,Vector3 size)
        {
            var t=new GameObject("YC_"+label).transform;
            t.SetParent(root,false);t.localPosition=pos;t.gameObject.layer=root.gameObject.layer;
            t.gameObject.AddComponent<BoxCollider>().size=size;solids.Add(t);return t;
        }
        public void Remove()
        {
            foreach(var s in moving)if(s.node)s.node.localPosition=s.atRest;
            foreach(var n in solids)if(n)UnityEngine.Object.Destroy(n.gameObject);
            foreach(var group in screens)foreach(var r in group)if(r)r.SetPropertyBlock(null);
        }
        public Texture2D speedsterMahon,gtHeban;
        public void Display(int station,string id)
        {
            if(station<0||station>=4||bound[station]==id)return;
            var img=id=="L04"?speedsterMahon:id=="L09"?gtHeban:Resources.Load<Texture2D>("BHYacht/Fotografie/"+id);
            if(img==null)return;
            foreach(var r in screens[station])
            {
                if(!r||!r.sharedMaterial)continue;
                var mat=r.sharedMaterial;
                r.GetPropertyBlock(block);
                foreach(var name in maps)if(mat.HasProperty(name))block.SetTexture(name,img);
                var all=mat.GetTexturePropertyNames();
                foreach(var name in all)
                {
                    string k=name.ToLowerInvariant();
                    if(k.Contains("basecolor")||k.Contains("emissive")||k.Contains("albedo"))block.SetTexture(name,img);
                }
                r.SetPropertyBlock(block);
            }
            bound[station]=id;
        }
        public int Closest(Vector3 world)
        {
            Vector3 p=root.InverseTransformPoint(world);
            if(p.y<-.8f||p.y>2.65f||Mathf.Abs(p.x)>4.5f||p.z< -4.28f||p.z>3.9f)return -1;
            int found=-1;float best=1.35f*1.35f;
            for(int i=0;i<spots.Length;i++)
            {
                var d=p-spots[i];float r=d.x*d.x+d.z*d.z;
                if(r<best){best=r;found=i>3?i-4:i;}
            }
            return found;
        }
        public void Step(Vector3 world,bool otherInDoor,float dt)
        {
            var p=root.InverseTransformPoint(world);
            bool inDoor=otherInDoor || (p.y>-.75f && p.y<3f && Mathf.Abs(p.z+4.53f)<2.175f && Mathf.Abs(p.x)<1.74f);
            if(!inDoor&&!wasAtDoor&&fraction<=0)return;
            wasAtDoor=inDoor;
            float next=Mathf.MoveTowards(fraction,inDoor?1:0,dt/Mathf.Max(.1f,layout.doorClipSeconds));
            if(next==fraction)return;
            fraction=next;float t=next*next*(3-2*next);
            foreach(var s in moving)if(s.node)s.node.localPosition=s.atRest+s.axis*t;
        }
    }
}
