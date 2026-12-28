#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// DŹWIĘK WYSPY (właściciel 28.12.2026, 15:57: „wodospad musi mieć dźwięk”, „natura też ma dźwięk”). Same prawdziwe nagrania CC0 (spis: Resources/DzwiekMM/ZRODLA.txt).
// Wodospady: trzy nagrania na każdy (ryk przy ścianie wody, szum z kilkudziesięciu metrów, daleki pomruk), głośność i barwa zależą od odległości i wysokości wody.
// Otoczenie: ptaki i owady dżungli tam, gdzie naprawdę rosną drzewa, wiatr w suchej trawie na sawannie, fale tylko blisko morza, plusk brzegu przy jeziorach, świerszcze i żaby w nocy. Pod wodą i w jaskini wszystko jest stłumione.
[DefaultExecutionOrder(280)]
public sealed class BraxNaturaMM : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { var g = new GameObject("BRAXHORN dźwięk natury"); DontDestroyOnLoad(g); g.AddComponent<BraxNaturaMM>(); }
    static BraxNaturaMM jest; public static float Glosnosc = 1f;
    sealed class Tlo { public AudioSource a; public float cel, v; } readonly Dictionary<string, Tlo> tla = new Dictionary<string, Tlo>(); AudioLowPassFilter sluch;
    sealed class Wodospad { public Vector3 gora; public float wys, moc; public readonly AudioSource[] a = new AudioSource[3]; public readonly AudioLowPassFilter[] f = new AudioLowPassFilter[3]; public readonly float[] v = new float[3]; } readonly List<Wodospad> wod = new List<Wodospad>(); bool wyspa; public static float LasTu; float nast, las, morze = 999f, jezioro = 999f, dach, tlumi = 1f; Vector3 brzegJ; Transform kor;

    void Awake() { jest = this; }
    Tlo T(string n, bool trzyD = false)
    {
        if (tla.TryGetValue(n, out var t)) return t; var c = Resources.Load<AudioClip>("DzwiekMM/" + n); if (!c) { tla[n] = null; return null; } var g = new GameObject("natura " + n); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.playOnAwake = false; a.spatialBlend = trzyD ? 1f : 0f; a.volume = 0f; a.priority = 40; a.dopplerLevel = 0f; if (trzyD) Plaski(a); a.time = Random.value * c.length * .9f; return tla[n] = new Tlo { a = a };
    }
    static void Plaski(AudioSource a) { a.rolloffMode = AudioRolloffMode.Custom; a.maxDistance = 6000f; a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Constant(0f, 1f, 1f)); a.dopplerLevel = 0f; }
    void Cel(string n, float v, bool trzyD = false) { if (v < .002f && !tla.ContainsKey(n)) return; var t = T(n, trzyD); if (t != null) t.cel = v; }

    void Wodospady()
    {
        foreach (var w in wod) foreach (var a in w.a) if (a) Destroy(a.gameObject); wod.Clear(); var k = GameObject.Find("Wyspa | tory wody"); if (!k) return; kor = k.transform;
        foreach (Transform t in kor)
        {
            var mf = t.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var w = new Wodospad { gora = t.position, wys = Mathf.Max(8f, mf.sharedMesh.bounds.size.y - 34f * 1.2944f) }; w.moc = Mathf.Clamp(Mathf.Pow(w.wys / 80f, .45f), .45f, 1f); string[] n = { "wodospad_blisko", "wodospad_srodek", "wodospad_daleko" };
            for (int i = 0; i < 3; i++) { var c = Resources.Load<AudioClip>("DzwiekMM/" + n[i]); if (!c) continue; var g = new GameObject("wodospad " + t.name + " " + i); g.transform.SetParent(transform, false); var a = w.a[i] = g.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.playOnAwake = false; a.spatialBlend = 1f; a.volume = 0f; a.priority = 20; a.pitch = .97f + .03f * (wod.Count % 3); Plaski(a); a.time = Random.value * c.length * .9f; w.f[i] = g.AddComponent<AudioLowPassFilter>(); w.f[i].cutoffFrequency = 20000f; } wod.Add(w);
        }
    }
    static float Czas(float h, float a, float b) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, h));

    void Update()
    {
        var k = Camera.main; if (!k) return; bool w = BraxWyspaGra.NaWyspie; if (w && (!wyspa || !kor)) Wodospady(); wyspa = w; var o = k.transform.position; float dt = Time.unscaledDeltaTime;
        if (Time.unscaledTime > nast) { nast = Time.unscaledTime + .3f; if (w) Otoczenie(o); else foreach (var t in tla.Values) if (t != null) t.cel = 0f; }
        bool pod = BraxWyspaPodWoda.Pod; tlumi = Mathf.MoveTowards(tlumi, pod ? .30f : Mathf.Lerp(1f, .35f, dach), dt * 1.5f); float gl = Glosnosc * (Time.timeScale < .01f ? .35f : 1f);
        foreach (var t in tla.Values) { if (t == null) continue; t.v = Mathf.MoveTowards(t.v, t.cel, dt * .45f); Graj(t.a, t.v * tlumi * gl); } if (tla.TryGetValue("brzeg", out var bz) && bz != null) bz.a.transform.position = brzegJ;
        for (int i = 0; i < wod.Count; i++)
        {
            var q = wod[i]; float dol = q.gora.y - q.wys, y = Mathf.Clamp(o.y, dol + 1f, dol + q.wys * .65f); var p = new Vector3(q.gora.x, Mathf.Lerp(dol + 1f, y, .6f), q.gora.z); float d = w ? Vector3.Distance(p, o) : 1e5f, bl = 1f / (1f + Mathf.Pow(d / 26f, 2.1f)), sr = 1f / (1f + Mathf.Pow(d / 75f, 1.9f)) * Mathf.Lerp(.55f, 1f, Mathf.InverseLerp(8f, 50f, d)), da = 1f / (1f + Mathf.Pow(d / 210f, 2.2f)) * Mathf.InverseLerp(1500f, 700f, d) * Mathf.Lerp(.35f, 1f, Mathf.InverseLerp(20f, 160f, d));
            for (int j = 0; j < 3; j++) { var a = q.a[j]; if (!a) continue; float c = (j == 0 ? bl : j == 1 ? sr * .95f : da * .75f) * q.moc; if (d < 1200f * q.moc) q.v[j] = Mathf.Lerp(q.v[j], c, 1f - Mathf.Exp(-dt * 4f)); else q.v[j] = Mathf.MoveTowards(q.v[j], 0f, dt); a.transform.position = p; a.spread = Mathf.Lerp(200f, 25f, Mathf.InverseLerp(6f, 120f, d)); q.f[j].cutoffFrequency = (pod ? 650f : 1f / (1f / 20000f + d / 1.9e6f)) * Mathf.Lerp(1f, .45f, dach); Graj(a, q.v[j] * (pod ? .55f : Mathf.Lerp(1f, .7f, dach)) * gl); }
        }
        if (pod != (sluch && sluch.enabled)) { if (!sluch) { var l = k.GetComponent<AudioListener>(); if (l) { sluch = l.gameObject.GetComponent<AudioLowPassFilter>(); if (!sluch) sluch = l.gameObject.AddComponent<AudioLowPassFilter>(); sluch.cutoffFrequency = 900f; } } if (sluch) sluch.enabled = pod; }
    }
    static void Graj(AudioSource a, float v) { if (!a) return; if (v < .003f) { if (a.isPlaying) a.Pause(); a.volume = 0f; return; } a.volume = Mathf.Clamp01(v); if (!a.isPlaying && !AudioListener.pause) a.Play(); }

    void Otoczenie(Vector3 o)
    {
        float h = Natura.Godzina, dzien = Czas(h, 5.2f, 6.6f) * (1f - Czas(h, 19.4f, 20.8f)), noc = 1f - dzien, wi = Mathf.Clamp01(BraxPogodaMM.Wiatr), de = Mathf.Clamp01(BraxPogodaMM.Deszcz * 1.4f); float cl = BraxKrokiMM.Las(o, 34f); las = Mathf.Lerp(las, cl, .35f); LasTu = las;
        // najbliższe morze: teren poniżej poziomu wody w ośmiu kierunkach
        var t = Terrain.activeTerrain; float m = 999f; if (t) { var p0 = t.transform.position; var sz = t.terrainData.size; bool Woda(Vector3 p) => p.x < p0.x || p.z < p0.z || p.x > p0.x + sz.x || p.z > p0.z + sz.z || t.SampleHeight(p) + p0.y < -2.75f; if (Woda(o)) m = 0f; else for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; for (float d = 12f; d < Mathf.Min(m, 200f); d *= 1.45f) if (Woda(o + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d))) { m = d; break; } } } morze = Mathf.Lerp(Mathf.Min(morze, 400f), m, .5f); float wysoko = Mathf.Max(0f, o.y + 2.59f), dm = Mathf.Sqrt(morze * morze + wysoko * wysoko * .7f), fale = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 165f, dm));
        // brzeg najbliższego jeziora
        jezioro = 999f; if (BraxWyspaJeziora.Jest) { var q = new Vector2(o.x, o.z); foreach (var j in BraxWyspaJeziora.Jest.jeziora) { if (j.brzeg == null || j.brzeg.Length < 3 || Mathf.Abs(o.y - j.tafla) > 14f) continue; if (q.x < j.r.xMin - 30f || q.x > j.r.xMax + 30f || q.y < j.r.yMin - 30f || q.y > j.r.yMax + 30f) continue; var b = j.brzeg; for (int i = 0, k = b.Length - 1; i < b.Length; k = i++) { var e = b[i] - b[k]; float u = Mathf.Clamp01(Vector2.Dot(q - b[k], e) / Mathf.Max(e.sqrMagnitude, 1e-4f)); var c = b[k] + e * u; float d = (q - c).magnitude; if (d < jezioro) { jezioro = d; brzegJ = new Vector3(c.x, j.tafla, c.y); } } } }
        dach = Mathf.MoveTowards(dach, Physics.Raycast(o, Vector3.up, out var hit, 26f, ~(1 << 2), QueryTriggerInteraction.Ignore) && hit.collider is MeshCollider && hit.collider.bounds.size.x > 9f && hit.collider.bounds.size.z > 9f ? 1f : 0f, .34f);
        float cichoP = 1f - de * .8f; Cel("dzungla1", las * dzien * cichoP * .62f); Cel("dzungla2", Mathf.Clamp01(las * 1.6f - .35f) * dzien * cichoP * .55f); Cel("dzungla3", Mathf.Clamp01(.25f + las * .5f) * dzien * cichoP * .34f * (1f - fale * .6f));
        Cel("noc", noc * cichoP * Mathf.Lerp(.35f, .75f, Mathf.Max(las, jezioro < 40f ? .8f : 0f)) * (1f - fale * .5f)); Cel("sawanna", (1f - las) * (1f - fale * .85f) * Mathf.Lerp(.30f, .75f, wi)); Cel("drzewa", las * Mathf.Lerp(.22f, .75f, wi)); Cel("fale", fale * fale * Mathf.Lerp(.55f, .95f, wi)); Cel("brzeg", Mathf.Clamp01(1f - jezioro / 16f) * .55f, true);
    }
    public static string Opis() { var q = jest; if (!q) return "nie ma"; string s = "las " + q.las.ToString("F2") + " morze " + q.morze.ToString("F0") + " jezioro " + q.jezioro.ToString("F0") + " dach " + q.dach.ToString("F1") + " wodospadów " + q.wod.Count + ": "; foreach (var w in q.wod) s += w.v[0].ToString("F2") + "/" + w.v[1].ToString("F2") + "/" + w.v[2].ToString("F2") + " wys " + w.wys.ToString("F0") + "; "; foreach (var t in q.tla) if (t.Value != null && t.Value.v > .002f) s += t.Key + " " + t.Value.v.ToString("F2") + ", "; return s; }
}
#endif
