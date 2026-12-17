using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BRAXHORN.Isola
{
    // Attach to the unmerged villa root, not to a renderer or the scene root.
    // A rotated island is OK. All measurements are made in its own metre frame.
    [DisallowMultipleComponent]
    public sealed class BraxIsolaWater : MonoBehaviour
    {
        public Shader waterShader;
        public MeshRenderer pool, poolBed, spa, spaBed, overflow;
        public bool addBasinColliders = true;
        public bool enableCitySwimming = true;

        public event Action<Vector3, bool> Entered;
        public event Action<Vector3, bool> Exited;
        public BraxIsolaSurface Pool { get; private set; }
        public BraxIsolaSurface Spa { get; private set; }

        readonly List<Collider> muted = new List<Collider>();
        readonly List<Collider> solids = new List<Collider>();
        readonly List<MeshRenderer> hidden = new List<MeshRenderer>();
        Transform generated;

        internal void Contact(Vector3 position, bool isSpa, bool entering)
        {
            if (entering) Entered?.Invoke(position, isSpa);
            else Exited?.Invoke(position, isSpa);
        }

        static string Key(string s)
        {
            var b = new StringBuilder();
            foreach (char c in s) if (char.IsLetterOrDigit(c)) b.Append(char.ToLowerInvariant(c));
            return b.ToString();
        }

        public void Resolve()
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                switch (Key(r.name))
                {
                    case "specchioacqua": if (!pool) pool=r; break;
                    case "specchiomosaico": if (!poolBed) poolBed=r; break;
                    case "specchiosfioro": if (!overflow) overflow=r; break;
                    case "termeacqua": if (!spa) spa=r; break;
                    case "termebasamento": if (!spaBed) spaBed=r; break;
                }
            }
        }

        public Bounds ReadBounds(Renderer source)
        {
            var m = transform.worldToLocalMatrix * source.transform.localToWorldMatrix;
            var b = source.localBounds;
            Bounds result = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
            for (int mask=0; mask<8; mask++)
                result.Encapsulate(m.MultiplyPoint3x4(new Vector3(
                    (mask&1)==0 ? b.min.x : b.max.x,
                    (mask&2)==0 ? b.min.y : b.max.y,
                    (mask&4)==0 ? b.min.z : b.max.z)));
            return result;
        }

        static bool Near(float a, float b) => Mathf.Abs(a-b) < .036f;

        public string Problem(bool verifyGpu=true)
        {
            if (!waterShader || (verifyGpu && !waterShader.isSupported)) return "Brak obsługi shadera BRAXHORN/IsolaAcqua.";
            if (!pool || !poolBed) return "Przypisz osobne siatki Specchio Acqua i Specchio Mosaico.";
            foreach (var r in new[] {pool,poolBed,spa,spaBed,overflow})
                if (r && (!r.transform.IsChildOf(transform) || r.transform == transform))
                    return "Wskaż osobne siatki z hierarchii tej willi.";
            Vector3 s = transform.lossyScale;
            if (s.x <= 0 || s.y <= 0 || s.z <= 0 || Mathf.Abs(s.x-s.y)>.001f || Mathf.Abs(s.y-s.z)>.001f ||
                Vector3.Dot(transform.up,Vector3.up)<.9999f)
                return "Wymagane Y do góry i jednorodna dodatnia skala na korzeniu. Ujemne odbicie importera umieść pod nim.";
            var a=ReadBounds(pool);
            var b=ReadBounds(poolBed);
            if (!Near(a.size.x,27.04f) || !Near(a.size.z,10.15f) || !Near(a.center.x,0f) ||
                !Near(Mathf.Abs(a.center.z),15.7f) || !Near(a.max.y,4.9425f) || !Near(b.max.y,3.397f) ||
                !Near(b.center.z,a.center.z) || !Near(b.size.x,27.11f))
                return "Geometria lub układ współrzędnych basenu nie odpowiadają wersji z ośmioma stopniami.";
            if (spa)
            {
                if (!spaBed) return "Brakuje Terme basamento dla jacuzzi.";
                var t=ReadBounds(spa);
                if (!Near(t.size.x,3.566f) || !Near(t.size.z,3.566f) || !Near(t.max.y,5.705f) ||
                    !Near(Mathf.Abs(t.center.x),18.25f) || !Near(t.center.z,1.50f*Mathf.Sign(a.center.z)) ||
                    !Near(ReadBounds(spaBed).max.y,5.212f))
                    return "Sprawdź przypisanie lustra i dna jacuzzi.";
            }
            return null;
        }

        internal static Transform Child(Transform parent, string title, Vector3 position)
        {
            Transform t = new GameObject(title).transform;
            t.SetParent(parent,false);
            t.localPosition=position;
            return t;
        }

        void OnEnable()
        {
            Resolve();
            string issue = Problem();
            if (issue!=null) { Debug.LogError("ISOLA • "+issue,this); enabled=false; return; }
            try
            {
                generated=Child(transform,"ISOLA • Acqua runtime",Vector3.zero);
                generated.gameObject.SetActive(false);
                foreach (var r in new[]{pool,spa,overflow}) if (r)
                {
                    // Never touch colliders on the villa root, the deck or a sibling piece.
                    foreach (var c in r.GetComponents<Collider>()) if (c.enabled && !c.isTrigger)
                    {
                        muted.Add(c);
                        c.enabled=false;
                    }
                }
                if (addBasinColliders) AddSolids();
                Pool=Surface(pool,poolBed,false);
                if (spa) Spa=Surface(spa,spaBed,true);
                if (enableCitySwimming) BraxIsolaMM.Install(generated,Pool,transform.lossyScale.x);
                generated.gameObject.SetActive(true);
            }
            catch (Exception e)
            {
                Debug.LogException(e,this);
                enabled=false;
            }
        }

        BraxIsolaSurface Surface(MeshRenderer source, MeshRenderer bottom, bool isSpa)
        {
            Bounds a=ReadBounds(source);
            var position=new Vector3(a.center.x,a.max.y,a.center.z);
            var t=Child(generated,isSpa?"Terme • Movimento":"Specchio • Movimento",position);
            var surf=t.gameObject.AddComponent<BraxIsolaSurface>();
            surf.Setup(this,isSpa,new Vector2(a.extents.x,a.extents.z),a.max.y-ReadBounds(bottom).max.y);
            if (source.enabled) { hidden.Add(source); source.enabled=false; }
            return surf;
        }

        void AddSolids()
        {
            // Use the actual static shapes. A single AABB on Atollo would seal the stairs.
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                switch (Key(r.name))
                {
                    case "specchiomosaico": case "gradonipiscina": case "atollo":
                    case "pontileteak": case "pianoterra":
                    case "termebasamento": case "termebordo": case "termerivestimento": case "termegradino":
                        break;
                    default: continue;
                }
                var existing = r.GetComponents<Collider>();
                bool hasSolid=false;
                foreach (var c in existing) if (c.enabled && !c.isTrigger) hasSolid=true;
                if (hasSolid) continue;
                var f=r.GetComponent<MeshFilter>();
                if (!f || !f.sharedMesh) throw new InvalidOperationException("Brak statycznej siatki "+r.name);
                var mc=r.gameObject.AddComponent<MeshCollider>();
                solids.Add(mc);
                mc.sharedMesh=f.sharedMesh;
            }
            // A single-sided glass shell alone would let the swimmer pass outwards.
            // Use vertical perimeter segments only, never a horizontal plate.
            var b=ReadBounds(pool);
            float floor=ReadBounds(poolBed).max.y;
            float h=b.max.y+.037f-floor;
            var rim=Child(generated,"Specchio • Boki",new Vector3(b.center.x,floor+h*.5f,b.center.z));
            const float corner=2.10f;
            var points=new List<Vector3>(28);
            for (int k=0;k<4;k++)
                for (int j=0;j<=6;j++)
                {
                    float a=(k+j/6f)*Mathf.PI*.5f;
                    float x=(k==0 || k==3 ? 1:-1)*(13.535f-corner)+corner*Mathf.Cos(a);
                    float z=(k<2 ? 1:-1)*(5.09f-corner)+corner*Mathf.Sin(a);
                    points.Add(new Vector3(x,0,z));
                }
            for (int i=0;i<points.Count;i++)
            {
                Vector3 start=points[i],end=points[(i+1)%points.Count];
                var t=Child(rim,"Bordo",(start+end)*.5f);
                t.localRotation=Quaternion.LookRotation(end-start);
                t.gameObject.AddComponent<BoxCollider>().size=new Vector3(.046f,h,(end-start).magnitude+.014f);
            }
        }

        void OnDisable()
        {
            if (generated)
            {
                generated.gameObject.SetActive(false);
                Destroy(generated.gameObject);
            }
            generated=null;
            Pool=null;
            Spa=null;
            foreach (var r in hidden) if (r) r.enabled=true;
            hidden.Clear();
            foreach (var c in muted) if (c) c.enabled=true;
            muted.Clear();
            foreach (var c in solids) if (c) { c.enabled=false; Destroy(c); }
            solids.Clear();
        }
    }
}
