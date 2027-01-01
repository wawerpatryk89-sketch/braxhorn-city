using System.Collections.Generic;
using UnityEngine;

namespace Osiedle
{
    /// <summary>Trawnik rysowany instancjami GPU, tylko blisko kamery.</summary>
    public class Trawa : MonoBehaviour
    {
        [System.Serializable] public class Pole { public Vector3 a, b, c, d; public float gestosc = 40f; } // narożniki prostokąta
        public List<Pole> pola = new List<Pole>(); public List<Pole> dziury = new List<Pole>();
        public Mesh[] kepki; public Material material; public float zasieg = 32f, skalaMin = 0.8f, skalaMax = 1.35f; public Quaternion obrotSiatki = Quaternion.identity; public Vector3 skalaSiatki = Vector3.one;
        class Kafel { public Bounds b; public List<Matrix4x4[]>[] m; }
        readonly List<Kafel> kafle = new List<Kafel>(); readonly Plane[] pl = new Plane[6];

        static Rect Obrys(Pole p) { float x0 = Mathf.Min(p.a.x, p.c.x), x1 = Mathf.Max(p.a.x, p.c.x), z0 = Mathf.Min(p.a.z, p.c.z), z1 = Mathf.Max(p.a.z, p.c.z); return Rect.MinMaxRect(x0, z0, x1, z1); }

        void Start()
        {
            var r = new System.Random(5); const float K = 6f; var siatka = new Dictionary<Vector2Int, List<Matrix4x4>[]>(); var h = new List<Rect>(); foreach (var d in dziury) h.Add(Obrys(d));
            foreach (var p in pola)
            {
                Rect o = Obrys(p); int n = Mathf.RoundToInt(o.width * o.height * p.gestosc);
                for (int i = 0; i < n; i++)
                {
                    var q = new Vector2(o.x + (float)r.NextDouble() * o.width, o.y + (float)r.NextDouble() * o.height); bool poza = false;
                    foreach (var d in h) if (d.Contains(q)) { poza = true; break; }
                    if (poza) continue;
                    var k = new Vector2Int(Mathf.FloorToInt(q.x / K), Mathf.FloorToInt(q.y / K)); List<Matrix4x4>[] l;
                    if (!siatka.TryGetValue(k, out l)) { l = new List<Matrix4x4>[kepki.Length]; for (int j = 0; j < l.Length; j++) l[j] = new List<Matrix4x4>(); siatka[k] = l; }
                    float s = Mathf.Lerp(skalaMin, skalaMax, (float)r.NextDouble());
                    l[r.Next(kepki.Length)].Add(Matrix4x4.TRS(new Vector3(q.x, p.a.y, q.y), Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f) * obrotSiatki, skalaSiatki * s));
                }
            }
            foreach (var kv in siatka)
            {
                var c = new Kafel { b = new Bounds(new Vector3((kv.Key.x + 0.5f) * K, 0.1f, (kv.Key.y + 0.5f) * K), new Vector3(K + 1f, 1f, K + 1f)), m = new List<Matrix4x4[]>[kepki.Length] };
                for (int j = 0; j < kepki.Length; j++) { c.m[j] = new List<Matrix4x4[]>(); for (int i = 0; i < kv.Value[j].Count; i += 1023) c.m[j].Add(kv.Value[j].GetRange(i, Mathf.Min(1023, kv.Value[j].Count - i)).ToArray()); }
                kafle.Add(c);
            }
        }

        void Update()
        {
            var k = Camera.main; if (k == null || material == null) return;
            var rp = new RenderParams(material) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = true, worldBounds = new Bounds(k.transform.position, Vector3.one * zasieg * 3f) };
            GeometryUtility.CalculateFrustumPlanes(k, pl); Vector3 p = k.transform.position;
            foreach (var c in kafle)
            {
                float d = Mathf.Sqrt(c.b.SqrDistance(p)); if (d > zasieg || !GeometryUtility.TestPlanesAABB(pl, c.b)) continue;
                int ile = d > zasieg * 0.55f ? Mathf.Max(1, kepki.Length / 2) : kepki.Length; // dalej rzadziej
                for (int j = 0; j < ile; j++) foreach (var m in c.m[j]) Graphics.RenderMeshInstanced(rp, kepki[j], 0, m);
            }
        }
    }
}
