using System.Collections.Generic;
using UnityEngine;

// CHLUP (owner 8.12.2026 02:14: "jak się zjeżdża ze zjeżdżalni do wody, to musi być chlup"): the splash where a body hits
// the water - seen (BraxChampionsFontannaKlatka.Chlup: a column, a crown of drops, rings on the surface; the fountains' own
// water streaks and material) and heard (the hit, the water closing, the drops falling back: made by the game itself, no
// recording). One object per place that splashes; it draws nothing and costs nothing until Chlup() is called, and goes
// quiet again ChlupCzas later.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class BraxChampionsPlusk : MonoBehaviour
{
    public Material woda;                    // the fountains' water streak material (a copy gets the streak atlas)
    public float unit = 1.2944f;             // game units a metre
    public float sila = 1f;                  // 1 = a person off a slide
    public float glosnosc = .9f, slychac = 40f;

    Mesh mesh; Material mw; MeshRenderer rend; AudioSource glos;
    float t0 = -99f; Vector3 kier = Vector3.forward; int ziarno;
    readonly List<Vector3> V = new List<Vector3>(512), N = new List<Vector3>(512);
    readonly List<Vector2> U = new List<Vector2>(512); readonly List<Color> C = new List<Color>(512);
    readonly List<int> T0 = new List<int>(1024);
    static Texture2D atlas; static AudioClip klip;

    void Awake()
    {
        rend = GetComponent<MeshRenderer>(); rend.enabled = false;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rend.receiveShadows = false;
    }

    /// <summary>The splash at a point of the water's surface (world), thrown on along kierunek (the way the body came).</summary>
    public void Chlup(Vector3 naTafli, Vector3 kierunek)
    {
        if (!rend) Awake();
        if (!mesh)
        {
            mesh = new Mesh { name = "chlup — rozbryzg wody" }; mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            if (!atlas)
            {
                atlas = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "chlup atlas" };
                atlas.SetPixels32(BraxChampionsFontannaKlatka.Atlas()); atlas.Apply(false, true);
            }
            mw = BraxChampionsFontanna.Kopia(woda, atlas, new Color(.92f, .96f, 1f, 1f));
            rend.sharedMaterial = mw;
        }
        // drawn in the world's own measure, whatever the parent's scale
        var s = transform.parent ? transform.parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(1f / Mathf.Max(.001f, Mathf.Abs(s.x)), 1f / Mathf.Max(.001f, Mathf.Abs(s.y)), 1f / Mathf.Max(.001f, Mathf.Abs(s.z)));
        transform.SetPositionAndRotation(naTafli, Quaternion.identity);
        mesh.bounds = new Bounds(Vector3.up * (1.2f * unit * sila), Vector3.one * (9f * unit * sila));
        kier = kierunek; t0 = Time.time; ziarno++; rend.enabled = true; enabled = true;
        if (!glos)
        {
            glos = gameObject.AddComponent<AudioSource>(); glos.playOnAwake = false; glos.loop = false; glos.dopplerLevel = 0f;
            glos.spatialBlend = .6f; glos.rolloffMode = AudioRolloffMode.Linear; glos.minDistance = 5f * unit; glos.maxDistance = slychac * unit;
        }
        glos.pitch = .94f + .12f * ((ziarno * 37) % 10) / 10f;
        glos.PlayOneShot(Klip(), glosnosc);
    }

    void LateUpdate()
    {
        if (!mesh) { enabled = false; return; }
        float t = Time.time - t0;
        if (!BraxChampionsFontannaKlatka.Chlup(kier, sila, unit, 9.81f * unit, .026f * unit, t, ziarno, V, N, U, C, T0) && t > .1f)
        {
            mesh.Clear(false); rend.enabled = false; enabled = false; return;
        }
        var b = mesh.bounds;
        mesh.Clear(false);
        mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetUVs(0, U); mesh.SetColors(C); mesh.SetTriangles(T0, 0, false);
        mesh.bounds = b;
    }

    void OnDestroy()
    {
        if (mw) Destroy(mw);
        if (mesh) Destroy(mesh);
    }

    // the sound of it: the water thrown open (a broad burst that dulls as it falls back), the body's thump under it, then
    // the drops coming down and the air let go (short rising blips)
    public const int SR = 22050; public const float KlipCzas = 1.15f;
    static AudioClip Klip()
    {
        if (klip) return klip;
        int n = (int)(SR * KlipCzas); var x = new float[n]; var r = new System.Random(8122026);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, w = (float)(r.NextDouble() * 2.0 - 1.0);
            float k = Mathf.Lerp(.62f, .07f, Mathf.Clamp01(t / .5f));                       // bright at the hit, dull after
            lp += k * (w - lp); lp2 += k * (lp - lp2);
            float e = Mathf.Min(1f, t * 180f) * (Mathf.Exp(-t * 6.5f) + .35f * Mathf.Exp(-t * 2.4f)) * Mathf.Min(1f, (KlipCzas - t) * 14f);
            x[i] = lp2 * e * 2.2f + Mathf.Sin(2f * Mathf.PI * 85f * t) * Mathf.Exp(-t * 16f) * .7f;
        }
        for (int b = 0; b < 16; b++)
        {
            float tb = .22f + (float)r.NextDouble() * .75f, f0 = 350f + (float)r.NextDouble() * 900f, a = .10f + (float)r.NextDouble() * .12f;
            int i0 = (int)(tb * SR), m = (int)(.035f * SR); float ph = 0f;
            for (int i = 0; i < m && i0 + i < n; i++) { float u = i / (float)m; ph += 2f * Mathf.PI * f0 * (1f + .9f * u) / SR; x[i0 + i] += Mathf.Sin(ph) * a * Mathf.Sin(Mathf.PI * u); }
        }
        float mx = 0f; for (int i = 0; i < n; i++) mx = Mathf.Max(mx, Mathf.Abs(x[i]));
        if (mx > 0f) for (int i = 0; i < n; i++) x[i] *= .85f / mx;
        klip = AudioClip.Create("chlup", n, 1, SR, false); klip.SetData(x, 0);
        return klip;
    }
}
