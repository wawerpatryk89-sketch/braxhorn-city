#if BRAX_WINDOWS
using UnityEngine;
using UnityEngine.Rendering;

// OGNISKO W UKRYTEJ WIOSCE: plomienie, dym i iskry (Resources/Wyspa/Ogien.shader), migoczace swiatlo i trzask drewna. Deszcz je przygasza. Dziala tylko, gdy gracz jest w poblizu.
public sealed class BraxOgienMM : MonoBehaviour
{
    public float skala = 1f, zasieg = 9f; public bool pochodnia, swiatlo = true; AudioSource gl; static AudioClip trzask; Light sw; Material mat; MeshRenderer mr; float moc = 1f; static Mesh siatka, mala;
    static Mesh Siatka(bool duza)
    {
        if (duza ? siatka : mala) return duza ? siatka : mala; var v = new System.Collections.Generic.List<Vector3>(); var u = new System.Collections.Generic.List<Vector4>(); var t = new System.Collections.Generic.List<int>(); void Q(Vector3 p, float nr, float ro) { int b = v.Count; for (int i = 0; i < 4; i++) { v.Add(p); u.Add(new Vector4(i % 2 * 2 - 1, i / 2, nr, ro)); } t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
        int je = duza ? 9 : 3; for (int i = 0; i < je; i++) { float a = i * 2.4f, r = (i == 0 ? 0f : .10f + .17f * ((i * .618f) % 1f)) * (duza ? 1f : .5f); Q(new Vector3(Mathf.Cos(a) * r, .02f, Mathf.Sin(a) * r), i * .371f + .1f, 0f); } if (duza) for (int i = 0; i < 14; i++) Q(Vector3.zero, i / 14f, 1f); for (int i = 0; i < (duza ? 26 : 5); i++) Q(Vector3.zero, i * .0379f + .013f, 2f);
        var m = new Mesh { name = "ogien", hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.bounds = duza ? new Bounds(new Vector3(0f, 5f, 0f), new Vector3(12f, 14f, 12f)) : new Bounds(new Vector3(0f, .8f, 0f), new Vector3(2f, 3f, 2f)); if (duza) siatka = m; else mala = m; return m;
    }
    void OnEnable()
    {
        var sh = Resources.Load<Shader>("Wyspa/Ogien"); if (!sh) { enabled = false; return; } mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; var g = new GameObject("plomienie") { hideFlags = HideFlags.DontSave }; g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = Siatka(!pochodnia); mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = LightProbeUsage.BlendProbes;
        var l = new GameObject("swiatlo ognia") { hideFlags = HideFlags.DontSave }; l.transform.SetParent(transform, false); l.transform.localPosition = Vector3.up * .75f; sw = l.AddComponent<Light>(); sw.type = LightType.Point; sw.color = new Color(1f, .50f, .19f); sw.shadows = pochodnia ? LightShadows.None : LightShadows.Soft; sw.shadowStrength = .8f; if (pochodnia) return;
        gl = gameObject.AddComponent<AudioSource>(); gl.clip = Trzask(); gl.loop = true; gl.spatialBlend = 1f; gl.rolloffMode = AudioRolloffMode.Linear; gl.minDistance = 1.5f; gl.maxDistance = 26f; gl.dopplerLevel = 0f; gl.volume = 0f; gl.playOnAwake = false;
    }
    void Update()
    {
        var k = Camera.main; if (!k || !mat) return; float d = Vector3.Distance(k.transform.position, transform.position); bool blisko = d < 160f; if (!blisko) { mr.enabled = sw.enabled = false; if (gl && gl.isPlaying) gl.Stop(); return; } float t = Time.time; float cel = Mathf.Lerp(1f, .35f, BraxPogodaMM.Mokro) * (pochodnia ? Mathf.InverseLerp(.12f, .45f, Shader.GetGlobalVector("_BraxNiebo").y) : 1f); /* pochodnie zapalaja dopiero o zmierzchu */ moc = Mathf.MoveTowards(moc, cel, Time.deltaTime * .25f); mr.enabled = moc > .02f; sw.enabled = swiatlo && moc > .02f && d < 70f; if (gl) { if (d < 27f && !gl.isPlaying) gl.Play(); gl.volume = .55f * moc; } var w = Shader.GetGlobalVector("_BraxWiatr");
        mat.SetVector("_Ogien", new Vector4(moc, skala * transform.lossyScale.x, Mathf.Clamp(w.z, -1f, 1f) * .7f, Mathf.Clamp(w.w, -1f, 1f) * .7f)); float m = .78f + .22f * Mathf.PerlinNoise(t * 7.3f, 3.1f) + .18f * (Mathf.PerlinNoise(t * 17f, 9.7f) - .5f); sw.range = zasieg * transform.lossyScale.x; float noc = Mathf.InverseLerp(.05f, .6f, Shader.GetGlobalVector("_BraxNiebo").y); sw.intensity = Mathf.Lerp(.55f, 3.4f, noc) * m * moc * skala * transform.lossyScale.x; sw.range *= Mathf.Lerp(.45f, 1f, noc); sw.transform.localPosition = new Vector3((Mathf.PerlinNoise(t * 5f, 0f) - .5f) * .12f, .72f + .08f * m, (Mathf.PerlinNoise(0f, t * 5f) - .5f) * .12f);
    }
    // trzask drewna i szum plomienia, policzone raz: cichy szum i losowe pekniecia zywicy
    static AudioClip Trzask()
    {
        if (trzask) return trzask; const int f = 32000, n = f * 9; var d = new float[n]; var r = new System.Random(41); float a = 0f, b = 0f, c = 0f; for (int i = 0; i < n; i++) { float w = (float)r.NextDouble() * 2f - 1f; a += (w - a) * .035f; b += (a - b) * .06f; c += (w - c) * .30f; float t = i / (float)f, fala = .7f + .3f * Mathf.Sin(t * 6.2832f * 3f / 9f) * Mathf.Sin(t * 6.2832f * 7f / 9f + 1f); d[i] = b * 1.7f * fala + (c - a) * .012f; }
        for (int k = 0; k < 74; k++) { int s = r.Next(n - 4000); float g = .06f + .5f * Mathf.Pow((float)r.NextDouble(), 3f), za = 90f + 900f * (float)r.NextDouble(), h = 900f + 3600f * (float)r.NextDouble(); for (int i = 0; i < 3600; i++) { float e = Mathf.Exp(-i / za); if (e < .002f) break; d[s + i] += g * e * ((float)r.NextDouble() * 2f - 1f) * .7f + g * e * .4f * Mathf.Sin(i * h * 6.2832f / f); } }
        for (int i = 0; i < 1600; i++) { float q = i / 1600f; d[i] *= q; d[n - 1 - i] *= q; } for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -.95f, .95f); trzask = AudioClip.Create("ognisko", n, 1, f, false); trzask.SetData(d, 0); return trzask;
    }
    void OnDisable() { if (gl) Destroy(gl); if (mr) Destroy(mr.gameObject); if (sw) Destroy(sw.gameObject); if (mat) Destroy(mat); }
}
#endif
