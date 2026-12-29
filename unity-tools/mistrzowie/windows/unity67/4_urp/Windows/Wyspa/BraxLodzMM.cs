#if BRAX_WINDOWS
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

// ŁODZIE PŁYWAJĄ PO KANAŁACH I LAGUNIE (właściciel 28.12.2026, 17:49: „stateczki miało gdzieś po wyspie pływać, po tych rzekach”). Trasa jest policzona na prawdziwym dnie wyspy (najmniej 2–3 m wody pod burtą).
// Sternik stoi przy silniku, wycieczka siedzi na ławkach: to ci sami ludzie co na trybunach, z nagranymi ruchami właściciela. Fala za rufą, prawdziwy silnik (nagranie CC0).
[DisallowMultipleComponent]
public sealed class BraxLodzMM : MonoBehaviour
{
    public string trasa = "mala"; public float start, predkosc = 2.5f, K = 1.2944444f; public int ziarno = 1; public Vector3 poczatek; public Material piana; public Transform sruba;
    static Dictionary<string, Vector2[]> trasy; static readonly List<BraxLodzMM> wszystkie = new List<BraxLodzMM>(); static BraxTrybunyDane ludzie;
    struct Osoba { public int model, ruch; public Vector3 miejsce; public float kat, faza, skala; public Color barwa; public bool siedzi; }
    Vector2[] p; float[] dl; float s, v, kat, katV; Osoba[] kto; ParticleSystem fala; AudioSource silnik; MaterialPropertyBlock blok; readonly Matrix4x4[] m = new Matrix4x4[1]; readonly Vector4[] r1 = new Vector4[1], br = new Vector4[1]; Renderer[] rend;
    static readonly int IdR = Shader.PropertyToID("_Ruch"), IdS = Shader.PropertyToID("_Stary"), IdB = Shader.PropertyToID("_Barwa");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zeruj() { trasy = null; wszystkie.Clear(); ludzie = null; }

    static Vector2[] Trasa(string n)
    {
        if (trasy == null) { trasy = new Dictionary<string, Vector2[]>(); var t = Resources.Load<TextAsset>("Wyspa/lodzie_trasy"); if (t) foreach (var l in t.text.Split('\n')) { int d = l.IndexOf(':'); if (d < 1) continue; var c = l.Substring(d + 1).Trim().Split(' '); var q = new Vector2[c.Length]; for (int i = 0; i < c.Length; i++) { var f = c[i].Split(','); q[i] = new Vector2(float.Parse(f[0], CultureInfo.InvariantCulture), float.Parse(f[1], CultureInfo.InvariantCulture)); } trasy[l.Substring(0, d)] = q; } }
        return trasy.TryGetValue(n, out var w) ? w : null;
    }
    void OnEnable()
    {
        wszystkie.Add(this); p = Trasa(trasa); if (p == null || p.Length < 8) { enabled = false; return; } dl = new float[p.Length + 1]; for (int i = 0; i < p.Length; i++) dl[i + 1] = dl[i] + (p[(i + 1) % p.Length] - p[i]).magnitude; s = start * dl[p.Length]; v = predkosc; rend = GetComponentsInChildren<Renderer>(); kat = Kierunek(s); Zaloga(); Fala(); Glos(); Ustaw(0f);
    }
    void OnDisable() { wszystkie.Remove(this); }
    Vector2 P(float d) { float L = dl[p.Length]; d = Mathf.Repeat(d, L); int a = System.Array.BinarySearch(dl, d); if (a < 0) a = ~a - 1; a = Mathf.Clamp(a, 0, p.Length - 1); return Vector2.Lerp(p[a], p[(a + 1) % p.Length], (d - dl[a]) / Mathf.Max(1e-3f, dl[a + 1] - dl[a])); }
    float Kierunek(float d) { var q = P(d + 4.5f) - P(d - 3f); return Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg; }

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0f) return; float skret = Mathf.Abs(Mathf.DeltaAngle(Kierunek(s), Kierunek(s + 9f))), cel = predkosc * Mathf.Lerp(1f, .5f, Mathf.InverseLerp(12f, 60f, skret));
        // nie wpływa na łódź przed sobą i nie taranuje pływaka
        var tu = transform.position; var przod = transform.forward; foreach (var o in wszystkie) if (o != this) { var d = o.transform.position - tu; d.y = 0f; float od = d.magnitude / K; if (od < 24f && Vector3.Dot(d, przod) > od * K * .45f) cel = Mathf.Min(cel, od < 13f ? 0f : predkosc * (od - 13f) / 11f); }
        var g = BraxChampionsGry.Gracz; if (g && g.Swimming) { var d = g.transform.position - tu; d.y = 0f; float od = d.magnitude / K; if (od < 16f && Vector3.Dot(d, przod) > 0f) cel = Mathf.Min(cel, od < 8f ? 0f : .7f); }
        v = Mathf.MoveTowards(v, cel, dt * (cel < v ? 1.1f : .45f)); s += v * dt; Ustaw(dt);
        var k = Camera.main; if (!k) return; float dal = (k.transform.position - transform.position).magnitude / K; if (sruba) sruba.Rotate(0f, 0f, 900f * dt * Mathf.Clamp01(v), Space.Self);
        if (silnik) { silnik.volume = Mathf.Lerp(.35f, .8f, Mathf.Clamp01(v / 2.5f)); silnik.pitch = Mathf.Lerp(.82f, 1.06f, Mathf.Clamp01(v / 2.8f)) * (1f + .012f * Mathf.Sin(Time.time * 1.7f + ziarno)); bool ma = dal < 190f; if (ma != silnik.isPlaying) { if (ma) silnik.Play(); else silnik.Stop(); } }
        if (fala) { var e = fala.emission; e.rateOverTimeMultiplier = dal < 220f ? 26f * Mathf.Clamp01(v / 1.5f) : 0f; } if (dal < 170f) Rysuj();
    }
    void Ustaw(float dt)
    {
        var q = P(s); float t = Time.time + ziarno * 3.7f, ck = Kierunek(s); float st = kat; kat = dt > 0f ? Mathf.SmoothDampAngle(kat, ck, ref katV, .55f) : ck; float zw = dt > 0f ? Mathf.Clamp(Mathf.DeltaAngle(st, kat) / dt, -30f, 30f) : 0f, fa = Mathf.Lerp(1f, 1.7f, Mathf.Clamp01(BraxPogodaMM.Wiatr));
        float y = .035f * Mathf.Sin(t * 1.15f) + .02f * Mathf.Sin(t * 2.3f + 1f); transform.SetPositionAndRotation(poczatek + new Vector3(q.x, y * fa + .03f, q.y) * K, Quaternion.Euler(-1.1f * Mathf.Clamp01(v / 2.5f) + .7f * fa * Mathf.Sin(t * 1.3f), kat, 1.1f * fa * Mathf.Sin(t * .93f + .6f) - zw * .10f));
    }

    /// <summary>do sprawdzania: stawia gracza na brzegu tam, gdzie ta łódź zaraz przepłynie</summary>
    public static string Podejdz(int nr)
    {
        var g = BraxChampionsGry.Gracz; if (!g || nr < 0 || nr >= wszystkie.Count) return "łodzi " + wszystkie.Count; var l = wszystkie[nr];
        for (float d = 16f; d < 160f; d += 4f) for (int b = -1; b <= 1; b += 2) for (float o = 5f; o < 15f; o += 1.5f)
        {
            var a = l.P(l.s + d); float k = l.Kierunek(l.s + d) * Mathf.Deg2Rad; var q = a + new Vector2(Mathf.Cos(k), -Mathf.Sin(k)) * (o * b); var w = l.poczatek + new Vector3(q.x, 0f, q.y) * l.K; if (!Physics.Raycast(w + Vector3.up * 30f, Vector3.down, out var h, 60f, ~(1 << 2), QueryTriggerInteraction.Ignore) || h.point.y < l.poczatek.y + .25f || h.point.y > l.poczatek.y + 5f || h.normal.y < .85f || !(h.collider is TerrainCollider)) continue;
            var ku = l.poczatek + new Vector3(a.x, 0f, a.y) * l.K - h.point; float yaw = Mathf.Atan2(-ku.x, -ku.z) * Mathf.Rad2Deg; g.TravelTo(h.point + Vector3.up * .2f, yaw); return l.name + ", za " + (d / Mathf.Max(.5f, l.v)).ToString("F0") + " s, brzeg " + o.ToString("F0") + " m, prędkość " + l.v.ToString("F1") + ", ludzi " + (l.kto != null ? l.kto.Length : 0) + ", silnik " + (l.silnik ? l.silnik.isPlaying ? "gra" : "cicho" : "brak") + ", piana " + (l.fala ? l.fala.particleCount : -1);
        }
        return l.name + ": nie ma brzegu w pobliżu";
    }
    // ---------------- ludzie ----------------
    void Zaloga()
    {
        if (!ludzie) ludzie = Resources.Load<BraxTrybunyDane>("Arena/Trybuny"); if (!ludzie || ludzie.modele.Length == 0) return; blok = new MaterialPropertyBlock(); var los = new System.Random(ziarno * 977 + 5); float R() => (float)los.NextDouble(); var l = new List<Osoba>(); int ost = -1;
        Osoba Daj(Vector3 mi, float ka, bool siedzi, params string[] ruchy) { int mo; do mo = los.Next(ludzie.modele.Length); while (mo == ost && ludzie.modele.Length > 1); ost = mo; var ru = ludzie.modele[mo].ruchy; int nr = -1; string chce = ruchy[los.Next(ruchy.Length)]; for (int i = 0; i < ru.Length; i++) if (ru[i].nazwa == chce) nr = i; for (int i = 0; i < ru.Length && nr < 0; i++) if (ru[i].siedzi == siedzi) nr = i; float j = .86f + R() * .2f; return new Osoba { model = mo, ruch = Mathf.Max(0, nr), miejsce = mi, kat = ka, faza = R(), skala = .96f + R() * .07f, barwa = new Color(j, j, j), siedzi = siedzi }; }
        l.Add(Daj(new Vector3(-.34f, -.08f, -3.05f), 6f, false, "Oglada")); foreach (float z in new[] { -2.33f, -1.34f, -.34f, .66f, 1.62f }) foreach (float x in new[] { -.36f, .36f }) if (R() < .62f) l.Add(Daj(new Vector3(x + (R() - .5f) * .06f, .31f, z), (R() - .5f) * 34f, true, "Siedzi", "SiedziMowi", "SiedziMowi", "SiedziPije", "Siedzi")); kto = l.ToArray();
    }
    void Rysuj()
    {
        if (kto == null) return; bool wid = false; foreach (var r in rend) if (r && r.isVisible) { wid = true; break; } if (!wid) return; var b = new Bounds(transform.position + Vector3.up * K, Vector3.one * 16f * K); var k = Camera.main.transform.position; bool blisko = (k - transform.position).sqrMagnitude < 26f * 26f * K * K;
        for (int i = 0; i < kto.Length; i++)
        {
            ref var o = ref kto[i]; var mo = ludzie.modele[o.model]; var ru = mo.ruchy[o.ruch]; var q = transform.rotation * Quaternion.Euler(0f, o.kat, 0f); var w = transform.TransformPoint(Vector3.zero) + transform.rotation * (o.miejsce * K); if (o.siedzi) w += transform.up * (.085f * K - ru.biodra.y * o.skala) - q * new Vector3(ru.biodra.x, 0f, ru.biodra.z) * o.skala;
            var si = blisko || !mo.daleko ? mo.blisko : mo.daleko; if (!si) continue; m[0] = Matrix4x4.TRS(w, q, Vector3.one * o.skala); r1[0] = new Vector4(ru.start, ru.klatek, ru.fps, o.faza); br[0] = new Vector4(o.barwa.r, o.barwa.g, o.barwa.b, 1f); blok.Clear(); blok.SetVectorArray(IdR, r1); blok.SetVectorArray(IdS, r1); blok.SetVectorArray(IdB, br);
            for (int j = 0; j < si.subMeshCount && j < mo.mat.Length; j++) if (mo.mat[j]) Graphics.RenderMeshInstanced(new RenderParams(mo.mat[j]) { matProps = blok, worldBounds = b, shadowCastingMode = blisko ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, layer = 0 }, si, j, m, 1);
        }
    }

    // ---------------- piana za rufą i silnik ----------------
    void Fala() { fala = Slad(transform, piana, K); }
    /// <summary>ślad piany za rufą, wspólny dla łodzi w ruchu i łodzi gracza</summary>
    public static ParticleSystem Slad(Transform lodz, Material piana, float K)
    {
        if (!piana) return null; ParticleSystem fala; var go = new GameObject("fala za rufą"); go.transform.SetParent(lodz, false); go.transform.localPosition = new Vector3(0f, .02f, -6.6f) * K; go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); fala = go.AddComponent<ParticleSystem>(); fala.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var a = fala.main; a.loop = true; a.simulationSpace = ParticleSystemSimulationSpace.World; a.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 4.2f); a.startSize = new ParticleSystem.MinMaxCurve(.7f * K, 1.3f * K); a.startSpeed = new ParticleSystem.MinMaxCurve(.15f * K, .5f * K); a.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); a.maxParticles = 160; a.startColor = new Color(1f, 1f, 1f, .5f);
        var e = fala.emission; e.rateOverTime = 26f; var sh = fala.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(.9f, .02f, .5f) * K; sh.randomDirectionAmount = .25f; var tx = fala.textureSheetAnimation; tx.enabled = true; tx.numTilesX = 4; tx.numTilesY = 4; tx.startFrame = new ParticleSystem.MinMaxCurve(0f, .999f); tx.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        var kl = fala.colorOverLifetime; kl.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(.0f, 0f), new GradientAlphaKey(.85f, .08f), new GradientAlphaKey(.35f, .5f), new GradientAlphaKey(0f, 1f) }); kl.color = g; var ro = fala.sizeOverLifetime; ro.enabled = true; ro.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .6f, 1f, 2.1f));
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = piana; r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 3f; fala.Play(); return fala;
    }
    void Glos() { silnik = Silnik(transform, K, ziarno); }
    public static AudioSource Silnik(Transform lodz, float K, int ziarno)
    {
        var c = Resources.Load<AudioClip>("DzwiekMM/lodz_silnik"); if (!c) return null; AudioSource silnik; var go = new GameObject("silnik"); go.transform.SetParent(lodz, false); go.transform.localPosition = new Vector3(0f, .8f, -4.2f) * K; silnik = go.AddComponent<AudioSource>(); silnik.clip = c; silnik.loop = true; silnik.playOnAwake = false; silnik.spatialBlend = 1f; silnik.dopplerLevel = .4f; silnik.rolloffMode = AudioRolloffMode.Logarithmic; silnik.minDistance = 5f * K; silnik.maxDistance = 190f * K; silnik.priority = 110; silnik.time = (ziarno * 3.1f) % Mathf.Max(1f, c.length); return silnik;
    }
}
#endif
