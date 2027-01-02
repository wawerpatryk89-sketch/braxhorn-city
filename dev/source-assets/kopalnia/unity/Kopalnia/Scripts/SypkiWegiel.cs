using UnityEngine;

namespace Kopalnia
{
    /// <summary>Widoczny strumień spadających brył węgla. Obiekt stoi w miejscu, z którego leci węgiel; ile: 0 nic, 1 pełny strumień.</summary>
    public class SypkiWegiel : MonoBehaviour
    {
        public Material material; [Range(0, 1)] public float ile; public float brylNaSekunde = 70f, najwieksza = .17f; public Vector2 polowa = new Vector2(.3f, .3f), pchniecie; [Tooltip("O ile niżej leży węgiel, na który to spada [m].")] public float glebokosc = 1.5f; public int liczba = 80; public uint ziarno = 7; public bool cienie = true;
        SypkiStrumien s; Mesh mesh; Vector3[] v, n; GameObject go; bool pusto;
        static readonly Vector3[] Oct = { new Vector3(1f, .1f, 0), new Vector3(0, .9f, .15f), new Vector3(0, 0, 1f), new Vector3(-.9f, 0, .1f), new Vector3(.1f, -.8f, 0), new Vector3(0, .1f, -1f) };
        static readonly int[] Sciany = { 0, 1, 2, 1, 3, 2, 3, 4, 2, 4, 0, 2, 1, 0, 5, 3, 1, 5, 4, 3, 5, 0, 4, 5 };

        void Start()
        {
            s = new SypkiStrumien(liczba, ziarno); v = new Vector3[liczba * 24]; n = new Vector3[v.Length]; var uv = new Vector2[v.Length]; var t = new int[v.Length];
            for (int i = 0; i < v.Length; i++) { t[i] = i; Vector3 o = Oct[Sciany[i % 24]]; uv[i] = new Vector2(o.x + o.z * .5f + i / 24 * .37f, o.y + o.z * .3f + i / 24 * .71f) * .11f; }
            mesh = new Mesh { name = "Spadający węgiel" }; mesh.MarkDynamic(); mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.triangles = t;
            go = new GameObject("Bryły"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = cienie ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; go.SetActive(false); pusto = true;
        }
        void OnDestroy() { if (mesh) Destroy(mesh); }

        void Update()
        {
            if (s == null) return; if (ile <= 0f && s.Live == 0) { if (!pusto) { go.SetActive(false); pusto = true; } return; }
            s.Krok(Mathf.Min(Time.deltaTime, .05f), ile * brylNaSekunde, polowa.x, polowa.y, pchniecie.x, pchniecie.y, -glebokosc, najwieksza); if (pusto) { go.SetActive(true); pusto = false; }
            for (int i = 0; i < s.B.Length; i++)
            {
                var p = s.B[i]; var c = new Vector3(p.x, p.y, p.z); float z = p.live ? p.size * .5f : 0f; int o = i * 24; if (!p.live) { for (int q = 0; q < 24; q++) { v[o + q] = Vector3.zero; n[o + q] = Vector3.up; } continue; }
                Quaternion r = Quaternion.AngleAxis(p.rot * Mathf.Rad2Deg, new Vector3(p.ax, p.ay, p.az));
                for (int q = 0; q < 24; q += 3)
                {
                    Vector3 a = r * (Oct[Sciany[q]] * (z * 1.15f)), b = r * (Oct[Sciany[q + 1]] * (z * .8f)), d = r * (Oct[Sciany[q + 2]] * z), m = Vector3.Cross(b - a, d - a).normalized;
                    v[o + q] = c + a; v[o + q + 1] = c + b; v[o + q + 2] = c + d; n[o + q] = n[o + q + 1] = n[o + q + 2] = m;
                }
            }
            mesh.vertices = v; mesh.normals = n; mesh.bounds = new Bounds(new Vector3(pchniecie.x * .4f, -glebokosc * .5f, pchniecie.y * .4f), new Vector3(3f + polowa.x * 2f, glebokosc + 2f, 3f + polowa.y * 2f));
        }
    }
}
