using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elektrocieplownia
{
    /// <summary>Źródło pary. Ustaw obiekt w wylocie komina, chłodni albo nieszczelnego zaworu.</summary>
    [DefaultExecutionOrder(50)]
    public class SteamPlume : MonoBehaviour
    {
        public static readonly List<SteamPlume> All = new List<SteamPlume>();

        public Material material;

        [Header("Wylot")]
        public float nozzleRadius = 4f;
        public float exitSpeed = 12f;
        public float buoyancy = 4f;

        [Header("Kłęby")]
        [Tooltip("Ile kłębów na sekundę. Największy wpływ na koszt renderowania.")]
        public float rate = 10f;
        public float lifetime = 26f;
        public float startSize = 9f;
        public float growth = 6f;
        [Range(0, 1)] public float opacity = .55f;

        [Header("Ruch")]
        [Tooltip("Jak szybko para przejmuje prędkość wiatru [1/s].")]
        public float entrainment = .5f;
        public float turbulence = 1.2f;
        public float spread = .22f;

        [Header("Sterowanie")]
        [Range(0, 3)] public float output = 1f;
        public bool prewarm = true;

        SteamSim sim;
        Mesh mesh; GameObject holder;
        Vector3[] verts; Vector4[] uv; Vector2[] uv2; Color[] cols; int[] order; float[] keys;
        float shownOutput;
        Camera cam;
        readonly List<ObstacleLights.Lamp> lamps = new List<ObstacleLights.Lamp>();

        void OnEnable()
        {
            All.Add(this);
            int cap = Mathf.Clamp(Mathf.CeilToInt(rate * lifetime * 2.6f) + 16, 32, 4000);
            sim = new SteamSim(cap, (uint)(Mathf.Abs(transform.position.x * 73f + transform.position.y * 19f + transform.position.z * 31f) + 7f));
            Push(); shownOutput = output;
            if (prewarm && output > 0f) { Vector3 p = transform.position, w = Wind(); sim.EmissionScale = output; sim.Prewarm(lifetime * 1.2f, p.x, p.y, p.z, w.x, w.z); }

            verts = new Vector3[cap * 4]; uv = new Vector4[cap * 4]; uv2 = new Vector2[cap * 4]; cols = new Color[cap * 4]; order = new int[cap]; keys = new float[cap];
            var idx = new int[cap * 6];
            for (int i = 0; i < cap; i++) { int v = i * 4, k = i * 6; idx[k] = v; idx[k + 1] = v + 1; idx[k + 2] = v + 2; idx[k + 3] = v; idx[k + 4] = v + 2; idx[k + 5] = v + 3; }
            mesh = new Mesh { name = "Para", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.MarkDynamic();
            mesh.vertices = verts; mesh.triangles = idx;
            holder = new GameObject("Para: " + name) { hideFlags = HideFlags.DontSave };
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = holder.AddComponent<MeshRenderer>(); r.sharedMaterial = material; r.receiveShadows = false; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        void OnDisable()
        {
            All.Remove(this);
            if (holder) Destroy(holder);
            if (mesh) Destroy(mesh);
        }

        void Push()
        {
            float k = Mathf.Max(.01f, transform.lossyScale.y);      // zakład przeskalowany na mapie: para rośnie razem z nim
            sim.NozzleRadius = nozzleRadius * k; sim.ExitSpeed = exitSpeed * k; sim.Buoyancy = buoyancy * k; sim.Rate = rate; sim.Lifetime = lifetime; sim.StartSize = startSize * k;
            sim.Growth = growth; sim.Opacity = opacity; sim.Entrainment = entrainment; sim.Turbulence = turbulence * k; sim.Spread = spread;
        }

        static Vector3 Wind() { return PlantWind.Instance ? PlantWind.Instance.Velocity : Vector3.zero; }

        /// <summary>0 = zakręcone, 1 = normalnie, do 3 = awaryjny upust.</summary>
        public void SetOutput(float value) { output = Mathf.Clamp(value, 0f, 3f); }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f);
            Vector3 p = transform.position, w = Wind();
            shownOutput = Mathf.MoveTowards(shownOutput, output, dt * .8f);
            Push(); sim.EmissionScale = shownOutput; sim.ExitSpeed *= Mathf.Lerp(.7f, 1.3f, shownOutput / 2f);
            sim.Step(dt, p.x, p.y, p.z, w.x, w.z);
            Draw(p);
        }

        void Draw(Vector3 origin)
        {
            if (!cam || !cam.isActiveAndEnabled) cam = Camera.main;
            Vector3 eye = cam ? cam.transform.position : origin, fwd = cam ? cam.transform.forward : Vector3.forward;
            int n = sim.Count; var P = sim.Puffs;
            for (int i = 0; i < n; i++) { order[i] = i; keys[i] = -((P[i].x - eye.x) * fwd.x + (P[i].y - eye.y) * fwd.y + (P[i].z - eye.z) * fwd.z); }
            Array.Sort(keys, order, 0, n);

            Vector3 sun = PlantNight.SunDirection; float yard = PlantNight.YardGlow;
            lamps.Clear(); ObstacleLights.Collect(origin, 60f, lamps);
            Vector3 lo = origin, hi = origin;
            for (int j = 0; j < n; j++)
            {
                ref SteamSim.Puff q = ref P[order[j]];
                var c = new Vector3(q.x, q.y, q.z); float h = q.size * .5f, cs = Mathf.Cos(q.rot), sn = Mathf.Sin(q.rot);
                lo = Vector3.Min(lo, c - Vector3.one * q.size); hi = Vector3.Max(hi, c + Vector3.one * q.size);
                float shade = .62f + .38f * (q.ox * sun.x + q.oy * sun.y + q.oz * sun.z), red = 0f;
                for (int k = 0; k < lamps.Count; k++) red += lamps[k].level * 130f / (40f + (lamps[k].position - c).sqrMagnitude);
                var col = new Color(shade, Mathf.Min(red, 4f) * .25f, yard * Mathf.Exp(-Mathf.Max(0f, q.y) / 55f), q.alpha);
                float u0 = (q.sprite & 3) * .25f, v0 = (q.sprite >> 2) * .25f; int v = j * 4;
                Corner(v, c, -h, -h, cs, sn, u0, v0, col); Corner(v + 1, c, -h, h, cs, sn, u0, v0 + .25f, col);
                Corner(v + 2, c, h, h, cs, sn, u0 + .25f, v0 + .25f, col); Corner(v + 3, c, h, -h, cs, sn, u0 + .25f, v0, col);
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uv); mesh.SetUVs(1, uv2); mesh.SetColors(cols);
            mesh.SetSubMesh(0, new UnityEngine.Rendering.SubMeshDescriptor(0, n * 6) { firstVertex = 0, vertexCount = n * 4, bounds = new Bounds((lo + hi) * .5f, hi - lo) }, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices);
            mesh.bounds = new Bounds((lo + hi) * .5f, hi - lo);
        }

        void Corner(int i, Vector3 c, float x, float y, float cs, float sn, float u, float v, Color col)
        {
            verts[i] = c; uv[i] = new Vector4(u, v, x * cs - y * sn, x * sn + y * cs); uv2[i] = new Vector2(cs, sn); cols[i] = col;
        }

        /// <summary>Ile pary jest między dwoma punktami (0..1), licząc wszystkie źródła. Użyj w polu widzenia strażnika.</summary>
        public static float Occlusion(Vector3 from, Vector3 to)
        {
            float through = 1f;
            for (int i = 0; i < All.Count; i++) through *= 1f - All[i].sim.Occlusion(from.x, from.y, from.z, to.x, to.y, to.z);
            return 1f - through;
        }

        /// <summary>Gęstość osłony wokół punktu, np. gracza (0..1).</summary>
        public static float CoverAt(Vector3 point) { return Occlusion(point - Vector3.up * .3f, point + Vector3.up * .3f); }
    }
}
