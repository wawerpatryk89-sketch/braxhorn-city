using UnityEngine;

namespace Osiedle
{
    /// <summary>Prawdziwe lustro: druga kamera renderuje odbicie dokładnie w ramce lustra.
    /// Lokalne osie obiektu: X w prawo, Y w górę, Z od lustra w stronę pokoju.</summary>
    public class Lustro : MonoBehaviour
    {
        public Vector2 wymiary = Vector2.one; public Renderer tafla; public int rozdzielczosc = 768; public float zasieg = 7f;
        Camera kam; RenderTexture rt; MaterialPropertyBlock b;
        static readonly int A = Shader.PropertyToID("_BaseMap"), B = Shader.PropertyToID("_MainTex"), C = Shader.PropertyToID("_UnlitColorMap");

        void Start() { b = new MaterialPropertyBlock(); tafla.enabled = false; }

        void Wlacz()
        {
            var g = new GameObject("Kamera lustra"); g.transform.SetParent(transform, false); kam = g.AddComponent<Camera>();
            float pr = wymiary.x / wymiary.y; int w = pr > 1f ? rozdzielczosc : Mathf.RoundToInt(rozdzielczosc * pr), h = pr > 1f ? Mathf.RoundToInt(rozdzielczosc / pr) : rozdzielczosc;
            rt = new RenderTexture(Mathf.Max(64, w), Mathf.Max(64, h), 24); kam.targetTexture = rt; kam.nearClipPlane = 0.05f; kam.farClipPlane = 60f; kam.depth = -10;
            b.SetTexture(A, rt); b.SetTexture(B, rt); b.SetTexture(C, rt); tafla.SetPropertyBlock(b);
        }

        void LateUpdate()
        {
            var g = Camera.main; if (g == null) return;
            Vector3 o = Quaternion.Inverse(transform.rotation) * (g.transform.position - transform.position); // pozycja oka względem lustra, w metrach
            bool on = o.z > 0.02f && o.magnitude < zasieg;
            if (tafla.enabled != on) { tafla.enabled = on; if (on && kam == null) Wlacz(); if (kam != null) kam.enabled = on; }
            if (!on) return;
            // oko odbite za taflą patrzy na pokój przez ramkę lustra; bliska płaszczyzna leży dokładnie na tafli
            kam.transform.position = transform.position + transform.rotation * new Vector3(o.x, o.y, -o.z);
            kam.transform.rotation = transform.rotation;
            float n = Mathf.Max(o.z, 0.02f), hw = wymiary.x * 0.5f, hh = wymiary.y * 0.5f, f = n + kam.farClipPlane;
            kam.projectionMatrix = Matrix4x4.Frustum(-hw - o.x, hw - o.x, -hh - o.y, hh - o.y, n, f);
        }

        void OnDestroy() { if (rt != null) rt.Release(); }
    }
}
