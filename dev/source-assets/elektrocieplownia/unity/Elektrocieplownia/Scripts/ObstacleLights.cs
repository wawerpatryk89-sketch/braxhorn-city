using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elektrocieplownia
{
    /// <summary>Czerwone światła przeszkodowe: błyskowe na szczytach, stałe na poziomach pośrednich.</summary>
    [DefaultExecutionOrder(20)]
    public class ObstacleLights : MonoBehaviour
    {
        [Serializable] public class Lamp
        {
            public Transform point; public bool flashing; public Light light;
            [NonSerialized] public float level; [NonSerialized] public Vector3 position;
        }

        public static readonly List<ObstacleLights> All = new List<ObstacleLights>();

        public Material glowMaterial;
        public List<Lamp> lamps = new List<Lamp>();
        [Tooltip("Błyski na minutę, wszystkie synchronicznie.")]
        [Range(20, 60)] public float flashesPerMinute = 40f;
        public float glowSize = 8f;
        [ColorUsage(false, true)] public Color color = new Color(1f, .045f, .02f) * 3.5f;
        public float lightIntensity = 3f;
        [Tooltip("Zasilanie. Misja może je odciąć.")]
        public bool powered = true;

        Mesh mesh; GameObject holder; Color[] cols; float power;

        void OnEnable()
        {
            All.Add(this); power = powered ? 1f : 0f;
            int n = lamps.Count; var v = new Vector3[n * 4]; var uv = new Vector4[n * 4]; var idx = new int[n * 6]; cols = new Color[n * 4];
            for (int i = 0; i < n; i++)
            {
                lamps[i].position = lamps[i].point.position; float s = glowSize * (lamps[i].flashing ? 1f : .55f);
                for (int k = 0; k < 4; k++) { float x = k == 1 || k == 2 ? 1 : 0, y = k >= 2 ? 1 : 0; v[i * 4 + k] = lamps[i].position; uv[i * 4 + k] = new Vector4(x, y, s, lamps[i].flashing ? 1f : .6f); }
                int a = i * 4, b = i * 6; idx[b] = a; idx[b + 1] = a + 2; idx[b + 2] = a + 1; idx[b + 3] = a; idx[b + 4] = a + 3; idx[b + 5] = a + 2;
            }
            mesh = new Mesh { name = "Światła przeszkodowe" }; mesh.vertices = v; mesh.SetUVs(0, uv); mesh.triangles = idx; mesh.RecalculateBounds();
            var bo = mesh.bounds; bo.Expand(200f); mesh.bounds = bo;
            holder = new GameObject("Poświata świateł") { hideFlags = HideFlags.DontSave };
            holder.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = holder.AddComponent<MeshRenderer>(); r.sharedMaterial = glowMaterial; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        void OnDisable() { All.Remove(this); if (holder) Destroy(holder); if (mesh) Destroy(mesh); }

        public void SetPower(bool on) { powered = on; }

        public static float Flash(float phase)
        {
            float up = Mathf.Clamp01(phase / .07f), down = Mathf.Clamp01((phase - .38f) / .2f);
            return up * up * (3 - 2 * up) * (1f - down * down * (3 - 2 * down));
        }

        void Update()
        {
            power = Mathf.MoveTowards(power, powered ? 1f : 0f, Time.deltaTime * 2.5f);
            float night = PlantNight.Night * power, flash = Flash(Mathf.Repeat(Time.time * flashesPerMinute / 60f, 1f));
            for (int i = 0; i < lamps.Count; i++)
            {
                Lamp l = lamps[i]; l.level = night * (l.flashing ? flash : .6f);
                Color c = color * l.level; c.a = 1f; for (int k = 0; k < 4; k++) cols[i * 4 + k] = c;
                if (l.light) { l.light.intensity = lightIntensity * l.level; l.light.enabled = l.level > .01f; }
            }
            mesh.SetColors(cols);
        }

        /// <summary>Lampy w promieniu od punktu. Para używa ich, żeby złapać czerwony blask.</summary>
        public static void Collect(Vector3 p, float radius, List<Lamp> result)
        {
            for (int i = 0; i < All.Count; i++) { var l = All[i].lamps; for (int k = 0; k < l.Count; k++) if (l[k].level > .01f && (l[k].position - p).sqrMagnitude < radius * radius) result.Add(l[k]); }
        }
    }
}
