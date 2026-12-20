using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Braxhorn.Marina
{
    // One instance per cruise ship. Never attaches to the eleven yachts.
    [DisallowMultipleComponent]
    public sealed class BraxPokladyV7 : MonoBehaviour
    {
        sealed class Cabin
        {
            public Transform door;
            public BraxSeat bed;
            public Vector3 origin, slide;
            public float width, t;
            public bool royal, open;
        }
        readonly List<Cabin> rooms = new List<Cabin>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly List<MeshRenderer> replaced = new List<MeshRenderer>();
        readonly Dictionary<string,Material> finish = new Dictionary<string,Material>();
        Transform frame;
        Mesh slab;
        float nextDoorCheck;
        bool installed;
        MeshCollider cameraShell;
        Mesh previousShell;
        Rigidbody addedBody;
        BraxRejsStatku ship;
        float nap;
        public int RoomCount => rooms.Count;
        public int SolidCount {get;private set;}
        static Transform Child(Transform par,string label)
        {
            var obj=new GameObject(label);
            obj.layer=par.gameObject.layer;
            obj.transform.SetParent(par,false);
            return obj.transform;
        }
        internal static bool Install(BraxShipKit kit)
        {
            if(!kit.vessel || (kit.model!="PM_DIVINA" && kit.model!="PM_AURELIA"))return false;
            var rejs=kit.vessel.GetComponent<BraxRejsStatku>();
            if(!rejs || rejs.metrow<=0 || rejs.kodYachtClub!=(kit.model=="PM_DIVINA"?"W01":"W02"))return false;
            var existing=kit.vessel.GetComponent<BraxPokladyV7>();
            if(existing)return existing.installed;
            BraxPokladyV7 owner=null;
            try
            {
                var blob=kit.planPokladowV7;
                if(!blob)throw new FileNotFoundException("MM127/"+kit.model);
                var plan=BraxPlanPokladow.Read(blob.bytes,kit.model=="PM_DIVINA");
                var body=kit.vessel.GetComponentInParent<Rigidbody>();
                if(body && !body.isKinematic)throw new InvalidOperationException("V7 wymaga ruchu kinematycznego.");
                owner=kit.vessel.gameObject.AddComponent<BraxPokladyV7>();
                owner.Build(kit,plan,rejs,body);
                return true;
            }
            catch(Exception ex)
            {
                if(owner){owner.Rollback();Destroy(owner);}
                Debug.LogError("MM127 POKŁADY V7 • wracam do V6 • "+kit.model+" • "+ex.Message,kit);
                return false;
            }
        }
        static Vector3 Point(float[] q,int i)=>new Vector3(q[i],q[i+1],q[i+2]);
        Mesh Geometry(BraxPlanPokladow.Section p,bool solid)
        {
            var m=new Mesh {name=p.name};
            owned.Add(m);
            var vertices=new Vector3[p.xyz.Length/3];
            for(int j=0;j<vertices.Length;j++)vertices[j]=Point(p.xyz,3*j);
            if(vertices.Length>65534)m.indexFormat=IndexFormat.UInt32;
            m.vertices=vertices;m.triangles=p.indices;m.RecalculateBounds();
            if(!solid)
            {
                var coord=new Vector2[vertices.Length];
                for(int k=0;k<vertices.Length;k+=3)
                {
                    Vector3 n=Vector3.Cross(vertices[k+1]-vertices[k],vertices[k+2]-vertices[k]);
                    int dominant=Mathf.Abs(n.x)>Mathf.Abs(n.z)?0:2;
                    if(Mathf.Abs(n.y)>Mathf.Abs(n[dominant]))dominant=1;
                    for(int j=k;j<k+3;j++)
                    {
                        Vector3 x=vertices[j];
                        coord[j]=new Vector2(dominant==0?x.z:x.x,dominant==1?x.z:x.y)/1.6f;
                    }
                }
                m.uv=coord;m.RecalculateNormals();m.RecalculateTangents();
            }
            return m;
        }
        void Style(string id,Material basis,Color color,float metal,float smooth,bool light=false)
        {
            var m=new Material(basis){name="PM V7 "+id};
            owned.Add(m);
            if(m.HasProperty("_MainTex"))m.SetTexture("_MainTex",null);
            if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",null);
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);
            if(m.HasProperty("_Color"))m.SetColor("_Color",color);
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal);
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",smooth);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);
            if(light && m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*2.7f);}
            finish.Add(id,m);
        }
        static void RendererOn(Transform host,Mesh m,Material material)
        {
            if(!material)throw new InvalidOperationException("Brak materiału "+m.name);
            host.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            var renderer=host.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.On;
        }
        void Build(BraxShipKit kit,BraxPlanPokladow.Plan data,BraxRejsStatku rejs,Rigidbody body)
        {
            ship=rejs;
            var renderers=new Dictionary<string,MeshRenderer>(StringComparer.Ordinal);
            Material ivory=null,oak=null;
            foreach(var r in kit.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderers[r.name]=r;
                if(r.name.EndsWith("__Ivory",StringComparison.Ordinal) && r.sharedMaterial)ivory=r.sharedMaterial;
                if(r.name.EndsWith("__Walnut",StringComparison.Ordinal) && r.sharedMaterial)oak=r.sharedMaterial;
            }
            if(!ivory || !oak)throw new InvalidOperationException("Nie rozpoznano materiałów modelu V6.");
            foreach(var p in data.sections)
                if(p.name.StartsWith("R ",StringComparison.Ordinal)&&!renderers.ContainsKey(p.name.Substring(2)))
                    throw new InvalidOperationException("Brak elementu "+p.name);
            bool div=kit.model=="PM_DIVINA";
            finish.Add("Oak",oak);
            Style("Brass",ivory,new Color(.89f,.69f,.40f),.76f,.77f);
            Style("Milk",ivory,new Color(.99f,.94f,.82f),.12f,.62f);
            Style("Ocean",ivory,div?new Color(.066f,.23f,.294f):new Color(.16f,.27f,.26f),.18f,.74f);
            Style("Grip",ivory,new Color(.11f,.12f,.17f),.03f,.18f);
            Style("Velvet",ivory,div?new Color(.12f,.36f,.45f):new Color(.60f,.22f,.211f),0,.24f);
            Style("Glow",ivory,new Color(1,.83f,.55f),0,.64f,true);
            frame=Child(transform,"MM127 | Pokłady V7");
            frame.localScale=Vector3.one*rejs.metrow;
            frame.gameObject.SetActive(false);
            Mesh walls=null, decks=null;
            foreach(var p in data.sections)
            {
                bool solid=char.IsDigit(p.name[0]);
                var shape=Geometry(p,solid);
                Transform unit=Child(frame,p.name);
                if(solid)
                {
                    unit.gameObject.AddComponent<MeshCollider>().sharedMesh=shape; SolidCount++;
                    if(p.name.StartsWith("03 ",StringComparison.Ordinal))walls=shape;
                    if(p.name.StartsWith("02 ",StringComparison.Ordinal))decks=shape;
                }
                else if(p.name[0]=='R')
                {
                    var r=renderers[p.name.Substring(2)];
                    RendererOn(unit,shape,r.sharedMaterial);
                    if(r.enabled)replaced.Add(r);
                }
                else RendererOn(unit,shape,finish[p.name.Substring(2)]);
            }
            if(!walls || !decks || SolidCount!=9)throw new InvalidOperationException("Brak ciągłej geometrii.");
            // Use one procedural panel mesh for all sliding doors. No colliders on decorative trim.
            slab=PanelMesh();
            foreach(var p in data.rooms)CabinOnShip(p,div);
            foreach(var c in GetComponentsInChildren<MeshCollider>(true))
                if(c.name.StartsWith("MM | kamera | stropy",StringComparison.Ordinal)){cameraShell=c;previousShell=c.sharedMesh;break;}
            if(!body)
            {
                addedBody=gameObject.AddComponent<Rigidbody>();
                addedBody.isKinematic=true;addedBody.useGravity=false;
            }
            foreach(var r in replaced)r.enabled=false;
            // Keep the separate camera mask in its original layer. Bake vertices into its own frame.
            if(cameraShell)
            {
                var copy=new Mesh {name="V7 | Kamera, ściany i stropy",indexFormat=IndexFormat.UInt32};owned.Add(copy);
                Matrix4x4 mat=cameraShell.transform.worldToLocalMatrix*frame.localToWorldMatrix;
                copy.CombineMeshes(new[] {new CombineInstance{mesh=decks,transform=mat},
                    new CombineInstance{mesh=walls,transform=mat}},true,true);
                copy.RecalculateBounds();cameraShell.sharedMesh=copy;
            }
            foreach(var seat in GetComponentsInChildren<BraxSeat>(true))seat.pokladV7=transform;
            installed=true;frame.gameObject.SetActive(true);
            if(div)frame.gameObject.AddComponent<BraxPingPongV7>().Init(rejs,finish["Milk"],finish["Ocean"]);
            Physics.SyncTransforms();
            Debug.Log("MM127_POKLADY_OK "+kit.model+" • "+rooms.Count+" kabin • "+SolidCount+" grup kolizji");
        }
        Mesh PanelMesh()
        {
            var m=new Mesh {name="V7 | Skrzydło"};
            var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            foreach(var n in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back,Vector3.down,Vector3.up})
            {
                Vector3 u=Vector3.Cross(Mathf.Abs(n.y)>.9f?Vector3.right:Vector3.up,n);
                Vector3 y=Vector3.Cross(n,u);
                int o=v.Count;
                foreach(var xy in new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up})
                { v.Add(.5f*n+u*(xy.x-.5f)+y*(xy.y-.5f));uv.Add(xy); }
                ix.AddRange(new[]{o,o+1,o+2,o,o+2,o+3});
            }
            m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(ix,0);m.RecalculateNormals();m.RecalculateTangents();owned.Add(m);return m;
        }
        Transform Piece(Transform parent,string name,Vector3 pos,Vector3 size)
        {
            var t=Child(parent,name);t.localPosition=pos;t.localScale=size;RendererOn(t,slab,finish[name]);return t;
        }
        void CabinOnShip(BraxPlanPokladow.Room q,bool div)
        {
            bool royal=q.number==401;
            float w=royal?1.714f:(div?.93f:1.006f);
            var pos=Point(q.frame,3);var d=Child(frame,"KABINA "+q.number);d.localPosition=pos;
            if(royal)d.localRotation=Quaternion.Euler(0,90,0);
            var panel=Piece(d,"Oak",new Vector3(0,1.076f,0),new Vector3(.069f,2.127f,w));
            panel.gameObject.AddComponent<BoxCollider>();
            foreach(int j in new[]{-1,1})
            {
                Piece(d,"Brass",new Vector3(0,1.079f,j*w*.391f),new Vector3(.076f,2.109f,.021f));
                Piece(d,"Ocean",new Vector3(j*.035f,1.138f,0),new Vector3(.009f,1.886f,w*.69f));
            }
            var spot=Child(frame,"SEN "+q.number);
            spot.localPosition=Point(q.frame,0)+Vector3.forward*(.90f-.90f/ship.metrow);
            var bed=spot.gameObject.AddComponent<BraxSeat>();bed.lie=true;bed.surfaceY=spot.position.y;
            bed.label="KABINA "+q.number+"  ·  "+ship.nazwa;
            bed.pokladV7=transform;bed.progV7=Point(q.frame,0)+new Vector3(0,-.55f,1.6f);
            rooms.Add(new Cabin {door=d,origin=pos,slide=(royal?Vector3.right:div?Vector3.back:Vector3.forward)*(w+.086f),width=w,royal=royal,bed=bed});
        }
        void Update()
        {
            if(!installed)return;
            var g=BraxChampionsGry.Gracz;
            if(!g||!g.ready||g.Wstrzymany)return;
            Vector3 p=frame.InverseTransformPoint(g.transform.position);
            bool check=Time.time>=nextDoorCheck;
            if(check)nextDoorCheck=Time.time+.055f;
            bool asleep=false;
            foreach(var r in rooms)
            {
                if(check)
                {
                    var rel=p-r.origin;
                    r.open=BraxPlanPokladow.Open(r.royal?rel.z:rel.x,r.royal?rel.x:rel.z,rel.y,r.width*.5f,r.open);
                }
                if(g.seat==r.bed){asleep=true;r.open=false;}
                float t=Mathf.MoveTowards(r.t,r.open?1f:0f,Time.deltaTime*3.9f);
                if(t==r.t)continue;
                r.t=t;r.door.localPosition=r.origin+r.slide*Mathf.SmoothStep(0,1,t);
            }
            nap=asleep?nap+Time.deltaTime:0;
        }
        void OnGUI()
        {
            if(nap<=0)return;
            var g=BraxChampionsGry.Gracz;
            if(!g || g.Wstrzymany || !g.seat || !g.seat.lie || g.seat.pokladV7!=transform)return;
            var old=GUI.color;
            GUI.color=new Color(.01f,.025f,.055f,.87f*Mathf.SmoothStep(0,1,(nap-1f)/3f));
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=old;
            var safe=Screen.safeArea;
            float h=Mathf.Clamp(safe.height*.089f,48,96),width=Mathf.Min(440,safe.width*.75f);
            var rect=new Rect(safe.center.x-width*.5f,Screen.height-safe.yMin-h*1.65f,width,h);
            if(GUI.Button(rect,"OBUDŹ SIĘ   •   "+g.seat.label)){g.seat.Leave();nap=0;}
        }
        void OnDisable()
        {
            if(!installed)return;
            foreach(var r in rooms)if(r.bed && r.bed.Occupied)r.bed.Leave();
            nap=0;
        }
        void Rollback()
        {
            if(frame){frame.gameObject.SetActive(false);Destroy(frame);}
            if(cameraShell)cameraShell.sharedMesh=previousShell;
            foreach(var r in replaced)if(r)r.enabled=true;
            foreach(var seat in GetComponentsInChildren<BraxSeat>(true))
                if(seat.pokladV7==transform)seat.pokladV7=null;
            if(addedBody)Destroy(addedBody);
            installed=false;
        }
        void OnDestroy()
        {
            foreach(var obj in owned)if(obj)Destroy(obj);
        }
    }
}
