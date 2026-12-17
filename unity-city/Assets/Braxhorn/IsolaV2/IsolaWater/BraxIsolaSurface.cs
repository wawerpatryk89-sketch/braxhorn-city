using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BRAXHORN.Isola
{
    // One collider publishes contacts. The city swim volumes are independent siblings.
    public sealed class BraxIsolaSurface : MonoBehaviour
    {
        struct Track
        {
            public Vector2 p;
            public float seen, emitted;
        }

        static readonly int[] Waves={
            Shader.PropertyToID("_WaveA"),Shader.PropertyToID("_WaveB"),
            Shader.PropertyToID("_WaveC"),Shader.PropertyToID("_WaveD")
        };
        readonly Dictionary<int,Track> actors=new Dictionary<int,Track>(8);
        readonly List<int> expired=new List<int>(8);
        BraxIsolaWater owner;
        Mesh grid;
        Material surface;
        Vector2 halfSpan;
        static readonly int PulseTime = Shader.PropertyToID("_PulseTime");
        int next;
        float animatedUntil;
        bool spa;
        public float Depth { get; private set; }

        internal void Setup(BraxIsolaWater source, bool hotTub, Vector2 half, float depth)
        {
            owner=source;
            halfSpan=half;
            spa=hotTub;
            Depth=depth;
            grid=BuildMesh();
            gameObject.AddComponent<MeshFilter>().sharedMesh=grid;
            surface=new Material(source.waterShader) { name=spa?"ISOLA • Spa":"ISOLA • Piscina" };
            surface.SetFloat("_Spa",spa?1f:0f);
            foreach (int w in Waves) surface.SetVector(w,new Vector4(0,0,-100f,0));
            var target=gameObject.AddComponent<MeshRenderer>();
            target.sharedMaterial=surface;
            target.shadowCastingMode=ShadowCastingMode.Off;
            target.receiveShadows=false;
            // The trigger is a broad phase. Contains() tests the actual rounded silhouette.
            var trigger=gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger=true;
            trigger.center=new Vector3(0,-depth*.5f,0);
            trigger.size=new Vector3(half.x*2f,depth+.09f,half.y*2f);
            var rigid=gameObject.AddComponent<Rigidbody>();
            rigid.useGravity=false;
            rigid.isKinematic=true;
        }

        Mesh BuildMesh()
        {
            var points=new List<Vector3>();
            var triangles=new List<int>();
            void Tri(int i,int j,int k)
            {
                triangles.Add(i); triangles.Add(j); triangles.Add(k);
            }
            if (!spa)
            {
                const int cols=96, rows=40;
                const float round=2.088f;
                for (int j=0;j<=rows;j++)
                {
                    float z=halfSpan.y*(2f*j/rows-1f);
                    float q=Mathf.Max(0f,Mathf.Abs(z)-halfSpan.y+round);
                    float span=halfSpan.x-round+Mathf.Sqrt(Mathf.Max(0,round*round-q*q));
                    for (int i=0;i<=cols;i++)
                    {
                        int a=points.Count;
                        points.Add(new Vector3(span*(2f*i/cols-1f),0,z));
                        if (j==0 || i==0) continue;
                        int b=a-cols-1;
                        Tri(b-1,a-1,a);
                        Tri(b-1,a,b);
                    }
                }
            }
            else
            {
                const int segments=56, rings=10;
                points.Add(Vector3.zero);
                for (int r=1;r<=rings;r++)
                    for (int i=0;i<segments;i++)
                    {
                        float t=i*(Mathf.PI*2f/segments);
                        int j=1+(r-1)*segments+i;
                        int k=1+(r-1)*segments+(i+1)%segments;
                        points.Add(new Vector3(halfSpan.x*Mathf.Cos(t),0,halfSpan.y*Mathf.Sin(t))*((float)r/rings));
                        if (r==1) Tri(0,k,j);
                        else
                        {
                            Tri(j-segments,k,j);
                            Tri(j-segments,k-segments,k);
                        }
                    }
            }
            var result=new Mesh { name="ISOLA • Superficie" };
            result.SetVertices(points);
            result.SetTriangles(triangles,0);
            result.bounds=new Bounds(Vector3.zero,new Vector3(halfSpan.x*2,.12f,halfSpan.y*2));
            result.UploadMeshData(true);
            return result;
        }

        bool Contains(Vector2 p)
        {
            if (spa) return p.sqrMagnitude<=halfSpan.x*halfSpan.x;
            float u=Mathf.Abs(p.x);
            float v=Mathf.Abs(p.y);
            if (Mathf.Sign(transform.localPosition.z)*p.y < -4.20f) return false;
            // The four sunbed plinths are solid islands in the basin.
            if (Mathf.Abs(Mathf.Sign(transform.localPosition.z)*p.y+2.52f)<=1.73f &&
                (Mathf.Abs(u-6.77f)<=.965f || Mathf.Abs(u-9.06f)<=.965f)) return false;
            float x=Mathf.Max(0,u-halfSpan.x+2.088f);
            float z=Mathf.Max(0,v-halfSpan.y+2.088f);
            return x*x+z*z<=2.088f*2.088f;
        }

        Vector3 Position(Vector2 p) => transform.TransformPoint(new Vector3(p.x,0,p.y));

        public bool Splash(Vector3 world, float strength=1f)
        {
            if (!isActiveAndEnabled || !surface) return false;
            Vector3 local=transform.InverseTransformPoint(world);
            Vector2 p=new Vector2(local.x,local.z);
            if (!Contains(p)) return false;
            surface.SetVector(Waves[next],new Vector4(p.x,p.y,Time.time,Mathf.Clamp01(strength)));
            surface.SetFloat(PulseTime,Time.time);
            animatedUntil=Time.time+2.4f;
            next=(next+1)%Waves.Length;
            return true;
        }

        void LateUpdate()
        {
            // All pulses use the C# clock, even if this island is loaded additively.
            if (animatedUntil>0f && surface)
            {
                surface.SetFloat(PulseTime,Time.time);
                if (Time.time>=animatedUntil) animatedUntil=0f;
            }
        }

        void OnTriggerEnter(Collider other) => OnTriggerStay(other);

        void OnTriggerStay(Collider other)
        {
            if (!isActiveAndEnabled || !surface || other.isTrigger) return;
            Rigidbody body=other.attachedRigidbody;
            CharacterController controller=other as CharacterController;
            if (!body && !controller) return;
            var bounds=other.bounds;
            var pos=transform.InverseTransformPoint(bounds.center);
            float extentY=bounds.extents.y/transform.lossyScale.y;
            if (pos.y-extentY>.018f || pos.y+extentY<-.14f) return;
            Vector2 p=new Vector2(pos.x,pos.z);
            if (!Contains(p)) return;
            int key=body?body.GetInstanceID():controller.GetInstanceID();
            float now=Time.fixedTime;
            if (!actors.TryGetValue(key,out Track track))
            {
                track.p=p; track.emitted=now;
                Splash(Position(p));
                owner.Contact(Position(p),spa,true);
            }
            else if (now-track.emitted>=.16f && (track.p-p).sqrMagnitude>.0225f)
            {
                track.emitted=now;
                track.p=p;
                Splash(Position(p),.48f);
            }
            track.seen=now;
            actors[key]=track;
        }

        void FixedUpdate()
        {
            if (actors.Count==0) return;
            // No dependency on an Exit message when an actor is pooled or disabled.
            float cutoff=Time.fixedTime-Mathf.Max(.12f,2.5f*Time.fixedDeltaTime);
            expired.Clear();
            foreach (var entry in actors) if (entry.Value.seen<cutoff) expired.Add(entry.Key);
            foreach (int id in expired)
            {
                var p=Position(actors[id].p);
                actors.Remove(id);
                Splash(p,.62f);
                owner.Contact(p,spa,false);
            }
        }

        void OnDestroy()
        {
            if (grid) Destroy(grid);
            if (surface) Destroy(surface);
        }
    }
}
