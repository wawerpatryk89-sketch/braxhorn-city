// KREW PRZY ZDOBYCZY (właściciel 27.12.2026, 00:29: „hieny zjadły zebrę, a ona leży jak niezaatakowana, nie ma krwi”).
// Pod zabitym zwierzęciem rozlewa się plama: rośnie kilkanaście sekund, potem schnie i brunatnieje, znika razem z padliną. Leży na ziemi (siatka dopasowana do terenu).
// Rany na samym modelu to robota wykonawcy (zlecenie), tu jest tylko ziemia.
using UnityEngine;

public sealed class Krew : MonoBehaviour
{
    static Shader sh; static readonly int Rozlana = Shader.PropertyToID("_Rozlana"), Mokro = Shader.PropertyToID("_Mokro"), Alfa = Shader.PropertyToID("_Alfa"), Ziarno = Shader.PropertyToID("_Ziarno");
    Material m; float od, zyje;

    /// <summary>plama o średnicy „rozmiar” metrów w miejscu „gdzie”, na „jakDlugo” sekund</summary>
    public static void Rozlej(Vector3 gdzie, float rozmiar, float jakDlugo)
    {
        if (!sh) sh = Shader.Find("Braxhorn/WyspaKrew"); if (!sh || !Application.isPlaying) return;
        var g = new GameObject("krew"); var k = g.AddComponent<Krew>(); k.zyje = jakDlugo; k.od = Time.time; var t = g.transform; t.SetPositionAndRotation(gdzie, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        const int N = 11; var v = new Vector3[N * N]; var uv = new Vector2[N * N]; var tr = new int[(N - 1) * (N - 1) * 6]; int j = 0;
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { int i = y * N + x; float u = x / (N - 1f), w = y / (N - 1f); var s = t.TransformPoint(new Vector3((u - .5f) * rozmiar, 0f, (w - .5f) * rozmiar)); s.y = Ziemia(s, gdzie.y) + .025f; v[i] = t.InverseTransformPoint(s); uv[i] = new Vector2(u, w); if (x < N - 1 && y < N - 1) { tr[j++] = i; tr[j++] = i + N; tr[j++] = i + 1; tr[j++] = i + 1; tr[j++] = i + N; tr[j++] = i + N + 1; } }
        var me = new Mesh { name = "krew" }; me.vertices = v; me.uv = uv; me.triangles = tr; me.RecalculateBounds(); g.AddComponent<MeshFilter>().sharedMesh = me;
        var r = g.AddComponent<MeshRenderer>(); k.m = new Material(sh) { name = "krew" }; k.m.SetFloat(Ziarno, Random.Range(0f, 50f)); k.m.SetFloat(Rozlana, .2f); r.sharedMaterial = k.m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
    }
    static ParticleSystem ps; static Material mk;
    /// <summary>krople krwi z rany: lecą w stronę „kier”, spadają i znikają; siła 0..2</summary>
    public static void Sprysk(Vector3 p, Vector3 kier, float sila)
    {
        if (!Application.isPlaying) return; if (!ps)
        {
            var g = new GameObject("krew krople"); ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 1.25f; m.maxParticles = 700; m.startLifetime = .8f; var e = ps.emission; e.enabled = false; var s = ps.shape; s.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); var sh2 = Shader.Find("Universal Render Pipeline/Particles/Unlit"); if (!sh2) sh2 = Shader.Find("Sprites/Default");
            var tx = new Texture2D(32, 32, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave }; for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float dx = (x - 15.5f) / 15.5f, dy = (y - 15.5f) / 15.5f, d = Mathf.Sqrt(dx * dx + dy * dy); tx.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((.95f - d) * 5f))); } tx.Apply();
            mk = new Material(sh2) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000 }; mk.SetFloat("_Surface", 1f); mk.SetFloat("_Blend", 0f); mk.SetFloat("_SrcBlend", 5f); mk.SetFloat("_DstBlend", 10f); mk.SetFloat("_ZWrite", 0f); mk.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mk.SetTexture("_BaseMap", tx); mk.mainTexture = tx; mk.SetColor("_BaseColor", Color.white); r.sharedMaterial = mk; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .035f; r.lengthScale = 1.2f; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        int n = Mathf.RoundToInt(46f * Mathf.Clamp(sila, .2f, 2f)); float jas = Mathf.Lerp(.25f, 1f, Mathf.Clamp01(RenderSettings.ambientIntensity)); for (int i = 0; i < n; i++) { float z = Random.value; var v = (kier.normalized * Random.Range(.8f, 4.2f) + Random.insideUnitSphere * 1.7f + Vector3.up * Random.Range(.3f, 2f)) * (.6f + .5f * sila); float ja = Random.Range(.6f, 1f) * jas; ps.Emit(new ParticleSystem.EmitParams { position = p + Random.insideUnitSphere * .12f, velocity = v, startSize = Mathf.Lerp(.014f, .075f, z * z * z), startLifetime = Random.Range(.45f, 1.0f), startColor = new Color(.30f * ja, .012f * ja, .010f * ja, .95f) }, 1); }
    }
    static float Ziemia(Vector3 p, float gdy) { var t = Terrain.activeTerrain; if (t) return t.SampleHeight(p) + t.transform.position.y; RaycastHit h; return Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out h, 5f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : gdy; }

    void Update()
    {
        float t = Time.time - od; if (t > zyje) { Destroy(gameObject); return; }
        m.SetFloat(Rozlana, Mathf.Lerp(.2f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 16f), 2f)));      // szybko na początku, potem coraz wolniej
        m.SetFloat(Mokro, 1f - Mathf.Clamp01((t - 25f) / 80f)); m.SetFloat(Alfa, .93f * Mathf.Clamp01((zyje - t) / 8f));
    }
    void OnDestroy() { if (m) Destroy(m); var f = GetComponent<MeshFilter>(); if (f && f.sharedMesh) Destroy(f.sharedMesh); }
}
