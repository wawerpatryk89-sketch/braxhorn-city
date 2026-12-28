#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// MOKRZY LUDZIE I CHLAPANIE (właściciel 26.12, 03:48–03:49: „Brax musi być mokry, ludzie też, spływać woda po nich; jak idzie, to też musi chlapać”).
// Każdy moknie osobno: na deszczu w ok. 20 s, pod dachem przestaje i powoli schnie. Wodę rysuje BraxWarstwaWody na dowolnym materiale postaci.
// Krok w mokre: krople spod buta, w kałuży więcej i krąg na wodzie. Auta: woda i mgiełka spod tylnych kół, tym więcej, im szybciej.
public sealed class BraxMokrzyMM : MonoBehaviour
{
    /// <summary>czy ktokolwiek w pobliżu jest mokry (bez tego dodatkowy rysunek nie kosztuje nic)</summary>
    public static bool Aktywne { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zeruj() { Aktywne = false; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { var g = new GameObject("BRAXHORN mokrzy ludzie"); DontDestroyOnLoad(g); g.AddComponent<BraxMokrzyMM>(); }

    sealed class Stopa { public Transform t; public float y, v; public bool leci, opada; }
    sealed class Osoba { public Transform t; public readonly List<SkinnedMeshRenderer> r = new List<SkinnedMeshRenderer>(); public float mokro, wpisane = -1f; public Vector3 bylo, kier; public float szyb; public Stopa lewa, prawa; public bool gracz; }
    readonly Dictionary<Transform, Osoba> osoby = new Dictionary<Transform, Osoba>(); readonly List<Transform> martwe = new List<Transform>(); MaterialPropertyBlock mpb; float nastSpis, nastMokro, bylMokro; static readonly int IdM = Shader.PropertyToID("_BraxMokrosc");

    // krople w locie, kręgi na wodzie i mgiełka spod kół: jedna siatka na wszystko
    struct Kropla { public Vector3 p, v; public float zycie, dl, wiel; public byte rodzaj; }
    const int Max = 5200; readonly Kropla[] kr = new Kropla[Max]; int ileKr, nastKr; Mesh siatka; Material mat; readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector4> u = new List<Vector4>(); readonly List<int> tr = new List<int>();
    BraxSladyMapa slady; bool plaza; float morze = -2.59f; AudioClip[] kroki; AudioSource[] glosy; int nastGlos, ostKrok = -1; readonly System.Random los = new System.Random(); float L() => (float)los.NextDouble(); float S() => L() * 2f - 1f;

    void Awake()
    {
        jest = this; mpb = new MaterialPropertyBlock(); slady = new BraxSladyMapa(); siatka = new Mesh { name = "chlapanie", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave }; siatka.MarkDynamic();
        var s = Resources.Load<Shader>("Niebo/Deszcz"); if (s && s.isSupported) { mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3027 }; mat.EnableKeyword("CHLAP"); }
        var k = new List<AudioClip>(); for (int i = 1; i <= 8; i++) { var c = Resources.Load<AudioClip>("Niebo/Dzwiek/krok" + i); if (c) k.Add(c); } kroki = k.ToArray();
        glosy = new AudioSource[4]; for (int i = 0; i < 4; i++) { var g = new GameObject("krok w wodzie " + i); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = 2.5f; a.maxDistance = 30f; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0f; glosy[i] = a; }
    }
    void OnDestroy() { Aktywne = false; slady?.Zwolnij(); Destroy(siatka); if (mat) Destroy(mat); }

    void Update()
    {
        var k = Camera.main; if (!k) return; var o = k.transform.position; float dt = Time.deltaTime; bool pada = BraxPogodaMM.Deszcz > .02f, mokro = BraxPogodaMM.Mokro > .25f;
        if (Time.unscaledTime > nastSpis) { nastSpis = Time.unscaledTime + (pada || Aktywne || mokro || plaza || BraxWyspaGra.NaWyspie ? 2.5f : 4f); Spis(o); }
        if (Time.unscaledTime > nastMokro) { float d = Mathf.Min(1f, Time.unscaledTime - bylMokro); bylMokro = Time.unscaledTime; nastMokro = Time.unscaledTime + .25f; Mokniecie(d, o); }
        var gr = BraxChampionsGry.Gracz; if (gr) { if (Time.unscaledTime > nastPlaza) { nastPlaza = Time.unscaledTime + .5f; plaza = Piasek(gr.transform.position, out _) || plaza && (gr.transform.position - ostPiasek).sqrMagnitude < 60f * 60f; if (Piasek(gr.transform.position, out var pk)) ostPiasek = pk; } }
        if (dt > 0f) { Kroki(dt, o); if (mokro) Kola(dt, o); if (gr && gr.championsCar && BraxWyspaGra.NaWyspie) KolaWoda(gr.championsCar, dt); if (gr) Plywanie(gr, dt); if (gr && (plaza || BraxWyspaGra.NaWyspie)) KolaPiasek(gr, dt); Lot(dt); if (gr) slady.Klatka(gr.transform.position, plaza || BraxWyspaGra.NaWyspie, BraxPogodaMM.Wiatr); }
    }
    // PRAWDZIWE BRYZGI (właściciel 28.12.2026, 22:10–22:11: „te bryzgi są takie mało realistyczne”): zamiast pojedynczych kresek strzępy wody i rozprysk z tych samych obrazów co wodospad, ze światłem i cieniem,
    // więc widać je też na jasnej płyciźnie. Strzępy lecą po łuku na boki i do przodu, rozprysk rośnie i opada w miejscu stopy.
    ParticleSystem psS, psP; float nastPs;
    bool Bryzgi()
    {
        if (psS && psP) return true; if (Time.unscaledTime < nastPs) return false; nastPs = Time.unscaledTime + 3f; var zr = GameObject.Find("Wyspa | piana wodospadów"); if (!zr) return false; Material a = null, b = null; foreach (var r in zr.GetComponentsInChildren<ParticleSystemRenderer>(true)) { if (!a && r.name.EndsWith(" krople")) a = r.sharedMaterial; if (!b && r.name.EndsWith(" plusk")) b = r.sharedMaterial; } if (!a || !b) return false;
        ParticleSystem Zrob(string n, Material m0, float al, bool lec) { var g = new GameObject(n); g.transform.SetParent(transform, false); var ps = g.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = ps.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 900; m.gravityModifier = lec ? 1f : 0f; var e = ps.emission; e.enabled = false; var sh = ps.shape; sh.enabled = false; var tx = ps.textureSheetAnimation; tx.enabled = true; tx.numTilesX = 4; tx.numTilesY = 4; if (lec) { tx.startFrame = new ParticleSystem.MinMaxCurve(0f, .999f); tx.frameOverTime = new ParticleSystem.MinMaxCurve(0f); }
            var kl = ps.colorOverLifetime; kl.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, lec ? new[] { new GradientAlphaKey(.2f, 0f), new GradientAlphaKey(1f, .08f), new GradientAlphaKey(.85f, .5f), new GradientAlphaKey(0f, 1f) } : new[] { new GradientAlphaKey(.9f, 0f), new GradientAlphaKey(.8f, .5f), new GradientAlphaKey(0f, 1f) }); kl.color = gr; var ro = ps.sizeOverLifetime; ro.enabled = true; ro.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, lec ? .45f : .8f, 1f, lec ? 1.35f : 1.1f));
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = new Material(m0) { hideFlags = HideFlags.HideAndDontSave, renderQueue = 3029 }; r.sharedMaterial.SetFloat("_Alfa", al); r.sharedMaterial.SetFloat("_Miekko", .10f); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.sortMode = ParticleSystemSortMode.Distance; r.maxParticleSize = 2f; if (lec) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .045f; r.lengthScale = 1.15f; } else { r.renderMode = ParticleSystemRenderMode.Billboard; r.pivot = new Vector3(0f, .34f, 0f); } ps.Play(); return ps; }
        psS = Zrob("bryzgi strzępy", a, .95f, true); psP = Zrob("bryzgi rozprysk", b, .70f, false); return true;
    }
    /// <summary>uderzenie w wodę: p na lustrze, k kierunek ruchu, moc 0–1, skala w metrach</summary>
    void Rozbryzg(Vector3 p, Vector3 k, float moc, float skala)
    {
        if (!Bryzgi()) return; var e = new ParticleSystem.EmitParams(); int ile = (int)Mathf.Lerp(7f, 24f, moc); for (int i = 0; i < ile; i++) { float a = i * 6.2832f / ile + S() * .35f, w = Mathf.Lerp(.7f, 2.1f, L()) * (.55f + .75f * moc) * skala; e.position = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (.12f * skala) + Vector3.up * .05f; e.velocity = new Vector3(Mathf.Cos(a) * w, Mathf.Lerp(1.1f, 3.3f, L()) * (.5f + .7f * moc) * Mathf.Sqrt(skala), Mathf.Sin(a) * w) + k * (Mathf.Lerp(.2f, 2.4f, L()) * moc); e.startLifetime = Mathf.Lerp(.38f, .72f, L()); e.startSize = Mathf.Lerp(.12f, .40f, L() * L()) * (.6f + .7f * moc) * skala; e.rotation = 0f; psS.Emit(e, 1); }
        if (skala < 1.35f) return; /* rozprysk z obrazka tylko przy skoku i spod kół: przy bucie wyglądał jak biała kostka (film 28.12.2026, 22:49) */
        e = new ParticleSystem.EmitParams { position = p + k * (.08f * skala), velocity = k * (.35f * moc), startLifetime = Mathf.Lerp(.42f, .62f, moc), startSize = Mathf.Lerp(.55f, 1.35f, moc) * skala }; psP.Emit(e, 1); if (moc > .45f) { e.position = p + k * (.34f * skala); e.startSize *= .8f; e.startLifetime *= 1.15f; psP.Emit(e, 1); }
    }

    /// <summary>skok do wody: słup wody, strzępy na boki, kręgi i dźwięk</summary>
    public static void Wskok(Vector3 p, Vector3 k, float moc) { var j = jest; if (!j) return; float ta = p.y; if (BraxWyspaGra.NaWyspie && BraxWyspaGra.Woda(p, out float t2)) ta = t2; p.y = ta + .04f; j.Rozbryzg(p, k * .5f, 1f, 1.5f + 1.3f * moc); j.Rozbryzg(p + k * .5f, -k * .2f, .8f, 1.2f + moc); j.Rozbryzg(p, Vector3.zero, .7f, 2f + 1.4f * moc); for (int i = 0; i < 5; i++) j.Dodaj(p, Vector3.zero, 1.3f + i * .35f, 1.1f + i * .55f, 1); int n = (int)(260f + 260f * moc); for (int i = 0; i < n; i++) { float a = j.L() * 6.2832f, w = Mathf.Lerp(.4f, 2.6f, j.L()); j.Dodaj(p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * .35f, new Vector3(Mathf.Cos(a) * w, Mathf.Lerp(1.5f, 6.2f, j.L() * j.L()) * (.6f + .6f * moc), Mathf.Sin(a) * w), 1.3f, Mathf.Lerp(.010f, .034f, j.L() * j.L()), (byte)(j.L() < .6f ? 4 : 0)); } }

    // pływanie: krople spod dłoni, piana po kopnięciu, kręgi i smuga za barkami (właściciel 28.12.2026, 21:54)
    Transform plW, plL, plP, plSL, plSP, plKl; Vector3 bL, bP, bSL, bSP, bCi; float nastKrag;
    void Plywanie(BraxGymPlayer g, float dt)
    {
        if (!g.Swimming || !g.visual || dt <= 0f) { bL = bP = bSL = bSP = Vector3.zero; return; } if (plW != g.visual) { plW = g.visual; foreach (var t in g.visual.GetComponentsInChildren<Transform>(true)) { var n = t.name; if (n.EndsWith("LeftHand")) plL = t; else if (n.EndsWith("RightHand")) plP = t; else if (n.EndsWith("LeftFoot")) plSL = t; else if (n.EndsWith("RightFoot")) plSP = t; else if (n.EndsWith("Spine2") || n.EndsWith("Chest")) plKl = t; } } if (!plL || !plP) return;
        float ta = g.TaflaPlywania + .02f; var ci = g.transform.position; var v = bCi == Vector3.zero ? Vector3.zero : (ci - bCi) / dt; v.y = 0f; bCi = ci; float sz = Mathf.Min(v.magnitude, 6f); Konczyna(plL, ref bL, ta, dt, 1f); Konczyna(plP, ref bP, ta, dt, 1f); if (plSL) Konczyna(plSL, ref bSL, ta, dt, 1.5f); if (plSP) Konczyna(plSP, ref bSP, ta, dt, 1.5f);
        var kl = plKl ? plKl.position : ci; if (Mathf.Abs(kl.y - ta) > .9f) return; var kp = new Vector3(kl.x, ta, kl.z); if (Time.time > nastKrag) { nastKrag = Time.time + Mathf.Lerp(.75f, .22f, sz / 2.6f); Dodaj(kp, Vector3.zero, 1.9f, .75f + .22f * sz, 1); if (sz > .5f) { var bok = g.transform.right * .42f; Dodaj(kp + bok, g.transform.right * .35f, 1.5f, .42f, 1); Dodaj(kp - bok, -g.transform.right * .35f, 1.5f, .42f, 1); } }
        if (sz > .7f) { int ile = L() < sz * dt * 26f ? 2 : 0; for (int i = 0; i < ile; i++) Dodaj(kp + g.transform.forward * .30f + g.transform.right * (S() * .34f), g.transform.forward * (sz * .5f) + g.transform.right * (S() * .8f) + Vector3.up * Mathf.Lerp(.4f, 1.3f, L()), .5f, Mathf.Lerp(.006f, .018f, L() * L()), (byte)(L() < .4f ? 4 : 0)); }
    }
    void Konczyna(Transform t, ref Vector3 b, float ta, float dt, float sila)
    {
        var p = t.position; if (b == Vector3.zero) { b = p; return; } var v = (p - b) / dt; float y0 = b.y - ta, y1 = p.y - ta, m = v.magnitude; b = p; if (m > 14f || m < 1.1f) return; bool przez = y0 * y1 < 0f; if (!przez && (y1 > .10f || y1 < -.34f)) return; float moc = Mathf.InverseLerp(1.1f, 6f, m) * sila; var po = new Vector3(p.x, ta, p.z); float bl = przez ? 1f : Mathf.Clamp01(1f + y1 / .34f);
        int ile = przez ? (int)(10f + 34f * moc) : L() < bl * moc * dt * 70f ? 3 : 0; var kr = v; kr.y = 0f; kr = kr.sqrMagnitude > .01f ? kr.normalized : Vector3.zero; for (int i = 0; i < ile; i++) { float a = L() * 6.2832f; Dodaj(po + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * .09f, new Vector3(Mathf.Cos(a) * .9f, Mathf.Lerp(.8f, 3.1f, L() * L()) * (.5f + .6f * moc), Mathf.Sin(a) * .9f) + kr * (moc * 1.1f), .75f, Mathf.Lerp(.007f, .026f, L() * L()), (byte)(L() < .45f ? 4 : 0)); }
        if (przez) { Rozbryzg(po, kr, Mathf.Clamp01(moc), .75f); Dodaj(po, Vector3.zero, 1.1f, .34f + .3f * moc, 1); } else if (L() < bl * moc * dt * 5f) Dodaj(po, Vector3.zero, 1.2f, .5f, 1);
    }
    // auto przez kałużę, bród i brzeg: fontanny spod kół, tym wyższe, im szybciej
    void KolaWoda(BraxChampionsCar c, float dt)
    {
        float sz = Mathf.Abs(c.Speed); if (sz < 1.2f || c.Spada) return; float m = Mathf.InverseLerp(1.2f, 15f, sz); var t = c.transform; var bok = t.right; var prz = t.forward * Mathf.Sign(c.Speed);
        if (c.rollingWheels != null) foreach (var w in c.rollingWheels)
        {
            if (!w) continue; var p = w.position; float b = t.InverseTransformPoint(p).x < 0f ? -1f : 1f; if (!Grunt(p + Vector3.up * .8f, 3f, t, out var h)) continue; p = h.point; bool wo = BraxWyspaGra.Woda(p, out float ta) && ta - p.y > -.02f && ta - p.y < 1.1f; if (!wo) { if (!BraxKaluzeMM.Jest(p, .3f)) continue; ta = p.y + .02f; } float gl = Mathf.Clamp01((ta - p.y) / .35f), ile = Mathf.Lerp(70f, 420f, m) * (.45f + .55f * gl) * dt; var po = new Vector3(p.x, ta + .03f, p.z);
            for (float q = ile; q > 0f; q -= 1f) { if (q < 1f && L() > q) break; Dodaj(po + bok * (S() * .16f) + prz * (S() * .3f), bok * (b * Mathf.Lerp(.8f, 4.6f, L()) * (.4f + m)) + Vector3.up * (Mathf.Lerp(.8f, 4.4f, L() * L()) * (.45f + m)) + prz * (sz * .22f * L()), 1.05f, Mathf.Lerp(.010f, .045f, L() * L()), (byte)(L() < .5f ? 4 : 0)); }
            if (L() < dt * (10f + 26f * m)) Dodaj(po + bok * (b * .3f), bok * (b * (.8f + 1.8f * m)) + Vector3.up * (.7f + 1.1f * m) + prz * (sz * .15f), .75f, Mathf.Lerp(.22f, .55f, m), 2); if (L() < dt * 9f) Dodaj(po, Vector3.zero, 1.2f, .7f + .5f * m, 1); if (L() < dt * (9f + 13f * m)) Rozbryzg(po, bok * (b * .8f) + prz * .25f, m, 1.5f + .7f * gl);
        }
    }
    float nastPlaza; Vector3 ostPiasek;
    /// <summary>dla pilota: co jest pod nogami gracza i czy ślady działają</summary>
    public static string Opis() { var g = BraxChampionsGry.Gracz; if (!jest || !g) return "nie działa"; var p = g.transform.position; bool a = Physics.Raycast(p + Vector3.up * .6f, Vector3.down, out var h, 1.8f, ~(1 << 2), QueryTriggerInteraction.Ignore); var par = Shader.GetGlobalVector("_BraxSladyPar"); string os = ""; { var rt = Shader.GetGlobalTexture("_BraxSladyMapa") as RenderTexture; if (!rt) os = "mapy brak, "; else { var st = RenderTexture.active; RenderTexture.active = rt; var t2 = new Texture2D(rt.width, rt.height, TextureFormat.RGHalf, false, true); t2.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false); RenderTexture.active = st; var px = t2.GetPixelData<ushort>(0); int gl = 0; float mx = 0f; for (int i = 0; i < px.Length; i += 2) { float w = Mathf.HalfToFloat(px[i]); if (w > .2f) gl++; if (w > mx) mx = w; } Destroy(t2); os = "na mapie wgniecionych " + gl + ", najgłębiej " + mx.ToString("F2") + ", "; } } foreach (var o in jest.osoby) if (o.Value.gracz) os += (o.Key ? o.Key.name : "?") + " noga " + (o.Value.lewa != null && o.Value.lewa.t ? o.Value.lewa.t.name + " " + (o.Value.lewa.t.position.y - p.y).ToString("F2") : "brak") + "; "; return "plaża " + jest.plaza + ", pod nogami " + (a ? h.collider.name + " " + h.collider.GetType().Name : "nic") + ", piasek " + Piasek(p, out _) + ", mapa " + par + ", gracz: " + os + "odcisków dotąd " + krokow + ", opon " + opon + ", ostatni krok na: " + ostGrunt; }
    // wyspa zwierząt to teren Unity: ślady tylko tam, gdzie jego mapa ma piasek (druga warstwa)
    static bool PiasekTerenu(RaycastHit h) { var t = h.collider.GetComponent<Terrain>(); if (!t) return false; var d = t.terrainData; var q = h.point - t.transform.position; int a = d.alphamapResolution, x = Mathf.Clamp((int)(q.x / d.size.x * a), 0, a - 1), z = Mathf.Clamp((int)(q.z / d.size.z * a), 0, a - 1); return d.alphamapLayers > 1 && d.GetAlphamaps(x, z, 1, 1)[0, 0, 1] > .45f; }
    static bool Piasek(Vector3 p, out Vector3 punkt)
    {
        punkt = p; if (!Physics.Raycast(p + Vector3.up * .6f, Vector3.down, out var h, 1.8f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return false; var n = h.collider.name; if (n.StartsWith("Wyspa | teren")) { if (!PiasekTerenu(h)) return false; } else if (!n.StartsWith("Plaża: teren") && !n.StartsWith("Wyspa: teren")) return false; punkt = h.point; return true;
    }
    void Spis(Vector3 o)
    {
        foreach (var p in osoby) if (!p.Key) martwe.Add(p.Key); foreach (var m in martwe) osoby.Remove(m); martwe.Clear(); var g = BraxChampionsGry.Gracz;
        foreach (var r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
        {
            if (!r.enabled || (r.bounds.center - o).sqrMagnitude > 45f * 45f) continue; bool gr = g && r.transform.IsChildOf(g.transform); Transform t = null;
            if (gr) t = g.visual ? g.visual : g.transform; else { var a = r.GetComponentInParent<Animator>(); if (a) t = a.transform; else { var b = r.GetComponentInParent<Animation>(); t = b ? b.transform : r.transform.parent ? r.transform.parent : r.transform; } }
            if (!osoby.TryGetValue(t, out var os)) { os = new Osoba { t = t, bylo = t.position, gracz = gr }; os.lewa = Noga(r, "left", "_l", ".l"); os.prawa = Noga(r, "right", "_r", ".r"); osoby[t] = os; }
            if (!os.r.Contains(r)) { os.r.Add(r); os.wpisane = -1f; }
        }
    }
    static Stopa Noga(SkinnedMeshRenderer r, string bok, string kon1, string kon2)
    {
        Transform naj = null; foreach (var b in r.bones) { if (!b) continue; string x = b.name.ToLowerInvariant(); if (!x.Contains("foot") && !x.Contains("ankle") && !x.Contains("stopa")) continue; if (x.Contains(bok) || x.EndsWith(kon1) || x.EndsWith(kon2) || (bok == "left" ? x.StartsWith("l_") || x.Contains("lfoot") : x.StartsWith("r_") || x.Contains("rfoot"))) { naj = b; break; } }
        return naj ? new Stopa { t = naj, y = naj.position.y } : null;
    }
    void Mokniecie(float d, Vector3 o)
    {
        bool akt = false; float deszcz = BraxPogodaMM.Deszcz; foreach (var p in osoby)
        {
            var os = p.Value; if (!os.t) continue; bool naDeszczu = BraxPogodaMM.Pada(os.t.position + Vector3.up * 1.9f);
            os.mokro = Mathf.Clamp01(os.mokro + (naDeszczu ? d * Mathf.Lerp(.012f, .055f, deszcz) : deszcz > .02f ? -d / 90f : -d / 70f)); if (os.mokro > .02f) akt = true; if (Mathf.Abs(os.mokro - os.wpisane) < .015f) continue; os.wpisane = os.mokro; bool jest = os.mokro > .02f;
            foreach (var r in os.r) { if (!r) continue; r.GetPropertyBlock(mpb); mpb.SetFloat(IdM, os.mokro); r.SetPropertyBlock(mpb); r.renderingLayerMask = jest ? r.renderingLayerMask | BraxWarstwaWody.Mokre : r.renderingLayerMask & ~BraxWarstwaWody.Mokre; }
        }
        Aktywne = akt;
    }
    // ---------------- kroki ----------------
    void Kroki(float dt, Vector3 o)
    {
        foreach (var p in osoby)
        {
            var os = p.Value; if (!os.t || !os.t.gameObject.activeInHierarchy) continue; var q = os.t.position; var ruch = q - os.bylo; os.bylo = q; float sz = new Vector2(ruch.x, ruch.z).magnitude / dt; if (sz > 14f) continue; if (sz > .3f) os.kier = Vector3.Lerp(os.kier, new Vector3(ruch.x, 0f, ruch.z).normalized, .2f); os.szyb = Mathf.Lerp(os.szyb, sz, 1f - Mathf.Exp(-dt * 8f));
            if ((q - o).sqrMagnitude > 24f * 24f) continue; Krok(os, os.lewa, dt); Krok(os, os.prawa, dt);
        }
    }
    void Krok(Osoba os, Stopa s, float dt)
    {
        if (s == null || !s.t) return; var p = s.t.position; float vy = (p.y - s.y) / dt; s.y = p.y; s.v = Mathf.Lerp(s.v, vy, .6f); if (s.v > .25f || vy > .5f) { if (!s.leci) s.opada = false; s.leci = true; } if (s.leci && vy < -.25f) s.opada = true; if (!s.leci || !s.opada || vy < -.22f || os.szyb < .5f) return; if (!Grunt(p + Vector3.up * .5f, 1.4f, os.t, out var gr) || p.y - gr.point.y > .40f) return; s.leci = s.opada = false; var pp = gr.point; BraxKrokiMM.Krok(pp, gr, os.szyb, os.gracz); int rodz = plaza || BraxWyspaGra.NaWyspie ? Podloze(gr) : 0; if (rodz == 1) krokow++; ostGrunt = gr.collider.name + " " + rodz;
        // BRODZENIE (właściciel 28.12.2026, 19:14: „jak idę do morza i przy brzegu biegnę, woda powinna pryskać”): morze, jeziora i rzeka; fala podchodzi wyżej niż spokojna tafla, więc liczy się też pas nad nią
        bool wo = false; float ta = morze; if (BraxWyspaGra.NaWyspie) wo = BraxWyspaGra.Woda(pp, out ta); else wo = plaza; float gl = ta + (ta <= morze + .02f ? .13f : .02f) - pp.y; if ((!wo || gl <= 0f) && BraxKaluzeMM.Jest(pp)) { wo = true; ta = pp.y + .012f; gl = .11f; } if (wo && gl > 0f && gl < 1.75f)
        {
            float mb = Mathf.InverseLerp(.8f, 6.5f, os.szyb), pl = Mathf.Clamp01(gl / .25f) * Mathf.InverseLerp(1.7f, .7f, gl); var po = new Vector3(pp.x, Mathf.Max(ta, pp.y) + .03f, pp.z); var kr = os.kier.sqrMagnitude > .01f ? os.kier : os.t.forward; int il = (int)(Mathf.Lerp(26f, 150f, mb) * (.45f + .55f * pl) * (os.gracz ? 1f : .5f));
            for (int i = 0; i < il; i++) { float a = L() * 6.2832f, w = Mathf.Lerp(.35f, 1.5f, L()) * (.6f + 1.5f * mb); Dodaj(po + new Vector3(Mathf.Cos(a) * .13f, 0f, Mathf.Sin(a) * .13f), new Vector3(Mathf.Cos(a) * w, Mathf.Lerp(.7f, 3.4f, L() * L()) * (.55f + .85f * mb), Mathf.Sin(a) * w) + kr * (Mathf.Lerp(-.2f, 2.3f, L()) * mb), .95f, Mathf.Lerp(.008f, .031f, L() * L()), (byte)(L() < .30f + .3f * mb ? 4 : 0)); }
            Rozbryzg(po, kr, mb * (.35f + .65f * pl), os.gracz ? 1.15f : .85f);
            // korona wody wokół buta i smuga do przodu: w biegu wysoka po kolano (właściciel 28.12.2026, 21:17: „nie może być chodzić po wodzie, jakby nic nie było”)
            int kor = (int)((os.gracz ? 34f : 14f) * (.3f + mb)); for (int i = 0; i < kor; i++) { float a = i * 6.2832f / kor + L() * .3f, wg = Mathf.Lerp(1.6f, 3.6f, mb) * (.55f + .45f * L()); Dodaj(po + new Vector3(Mathf.Cos(a) * .17f, .01f, Mathf.Sin(a) * .17f), new Vector3(Mathf.Cos(a) * .9f, wg, Mathf.Sin(a) * .9f) + kr * (mb * 1.5f), .9f, Mathf.Lerp(.012f, .040f, L() * L()), (byte)(L() < .5f ? 4 : 0)); }
            for (int i = 0; i < 2 + (int)(4.9f * mb); i++) Dodaj(po + new Vector3(S() * .15f, .08f, S() * .15f) + kr * (.15f * i), kr * (os.szyb * .25f) + Vector3.up * Mathf.Lerp(.4f, 1.1f, mb), Mathf.Lerp(.35f, .7f, mb), Mathf.Lerp(.10f, .26f, mb) * (.5f + .5f * pl), 2); Dodaj(po, Vector3.zero, .8f, .30f + .25f * mb, 1); Dodaj(po + kr * .1f, Vector3.zero, 1.15f, .55f + .4f * mb, 1); if (gl > .10f) return;
        }
        if (rodz == 2 && BraxPogodaMM.Mokro < .25f) { float mp = Mathf.InverseLerp(2f, 7f, os.szyb); int kz = (int)Mathf.Lerp(4f, 22f, mp); /* piasek i drobny żużel sypie się spod buta do tyłu (właściciel 28.12.2026, 18:37) */ var tyl0 = os.kier.sqrMagnitude > .01f ? -os.kier : -os.t.forward; for (int i = 0; i < kz; i++) { float a = L() * 6.2832f, w = Mathf.Lerp(.2f, .9f, L()) * (.5f + mp); Dodaj(pp + new Vector3(Mathf.Cos(a) * .07f, .015f, Mathf.Sin(a) * .11f), new Vector3(Mathf.Cos(a) * w, Mathf.Lerp(.4f, 1.7f, L()) * (.4f + mp * .7f), Mathf.Sin(a) * w) + tyl0 * ((.3f + 1.6f * mp) * L()), .6f, Mathf.Lerp(.0025f, .0075f, L() * L()), 3); } if (L() < .35f + .5f * mp) BraxKurzMM.Kurz(pp + Vector3.up * .05f, os.kier * (os.szyb * .08f) + Vector3.up * .22f, Mathf.Lerp(.7f, 1.5f, mp), .07f, Mathf.Lerp(.22f, .55f, mp), Mathf.Lerp(.08f, .20f, mp), 0); }
        if (rodz == 2) slady.Stopa(pp, os.szyb > .3f && os.kier.sqrMagnitude > .01f ? os.kier : os.t.forward, Mathf.Lerp(.55f, 1f, BraxPogodaMM.Mokro), s == os.lewa ? -1f : 1f, os.gracz ? 1.62f : 1f);      // na twardej drodze delikatny odcisk, w błocie wyraźny (właściciel 28.12.2026, 18:37)
        if (rodz == 1)
        {
            // mokry piasek jest przy wodzie i w deszczu: ubija się i trzyma odcisk; suchy osypuje się i pryska spod buta
            float mk = Mathf.Max(Mathf.InverseLerp(morze + .75f, morze + .30f, pp.y), BraxPogodaMM.Mokro), m2 = Mathf.InverseLerp(.8f, 6f, os.szyb); var pr = os.szyb > .3f && os.kier.sqrMagnitude > .01f ? os.kier : os.t.forward; if (pp.y < morze - .04f) return;
            slady.Stopa(pp, pr, mk, s == os.lewa ? -1f : 1f, os.gracz ? 1.62f : 1f); int il = (int)(Mathf.Lerp(5f, 26f, m2) * Mathf.Lerp(1f, .15f, mk)); for (int i = 0; i < il; i++) { float a = L() * 6.2832f, w = Mathf.Lerp(.15f, .7f, L()) * (.6f + m2); Dodaj(pp + new Vector3(Mathf.Cos(a) * .05f, .01f, Mathf.Sin(a) * .09f), new Vector3(Mathf.Cos(a) * w, Mathf.Lerp(.3f, 1.3f, L()) * (.5f + m2 * .7f), Mathf.Sin(a) * w) - pr * (.5f + m2 * 1.5f) * L(), .5f, Mathf.Lerp(.0018f, .0045f, L()), 3); }
            if (BraxPogodaMM.Deszcz < .2f) return;
        }
        if (!BraxPogodaMM.MokraZiemia(p)) return; float moc = Mathf.InverseLerp(.8f, 6f, os.szyb), kal = BraxWyspaGra.NaWyspie ? 0f : BraxPogodaMM.Kaluza(p) * BraxPogodaMM.Mokro; var ziemia = new Vector3(p.x, os.t.position.y + .015f, p.z); var przod = os.t.forward;
        int ile = (int)Mathf.Lerp(7f, 24f, moc) + (int)(kal * 26f); for (int i = 0; i < ile; i++) { float a = L() * 6.2832f, w = Mathf.Lerp(.5f, 1.5f, L()) * (1f + moc * 1.1f + kal * .7f); Dodaj(ziemia + new Vector3(Mathf.Cos(a) * .07f, 0f, Mathf.Sin(a) * .13f), new Vector3(Mathf.Cos(a) * w * .8f, Mathf.Lerp(.7f, 2.0f, L()) * (.7f + moc * .8f + kal * .4f), Mathf.Sin(a) * w * .8f) + przod * (moc * .8f), .55f, Mathf.Lerp(.004f, .011f, L() * L()), 0); }
        /* krąg robi się tylko na wodzie: w trawie i na bruku bez kałuży zostawały białe kółka (właściciel 26.12, 23:49) */ if (kal > .3f) Dodaj(ziemia, Vector3.zero, .55f, .16f + .22f * kal + .08f * moc, 1); if (kal > .3f) Dodaj(ziemia, Vector3.zero, .85f, .42f, 1);
        if (kroki.Length > 0) { int n = los.Next(kroki.Length); if (n == ostKrok) n = (n + 1) % kroki.Length; ostKrok = n; var g = glosy[nastGlos++ % glosy.Length]; g.transform.position = ziemia; g.pitch = .92f + .18f * L(); g.PlayOneShot(kroki[n], (os.gracz ? .55f : .30f) * (.45f + .35f * moc + .35f * kal)); }
    }
    static readonly RaycastHit[] traf = new RaycastHit[12];
    /// <summary>pierwszy grunt pod punktem; ciała postaci i aut się nie liczą (promień spod kolana trafiał w samego gracza i odcisk przepadał)</summary>
    static bool Grunt(Vector3 od, float ile, Transform kto, out RaycastHit h)
    {
        int n = Physics.RaycastNonAlloc(od, Vector3.down, traf, ile, ~(1 << 2), QueryTriggerInteraction.Ignore); h = default; float naj = 1e9f; bool jest = false; for (int i = 0; i < n; i++) { var c = traf[i].collider; if (traf[i].distance >= naj || c is CharacterController || c is CapsuleCollider || c.attachedRigidbody || kto && (c.transform.IsChildOf(kto) || kto.IsChildOf(c.transform))) continue; naj = traf[i].distance; h = traf[i]; jest = true; } return jest;
    }
    static string ostGrunt = "-"; static int krokow, opon; float droga, sumaDrogi; int ktore;
    /// <summary>co jest pod butem albo kołem: 1 piasek, 2 ruda sucha ziemia, 0 reszta</summary>
    static int Podloze(RaycastHit h)
    {
        var n = h.collider.name; if (n.StartsWith("Plaża: teren") || n.StartsWith("Wyspa: teren")) return 1; if (!n.StartsWith("Wyspa | teren")) return 0; var t = h.collider.GetComponent<Terrain>(); if (!t) return 0; var d = t.terrainData; var q = h.point - t.transform.position; int a = d.alphamapResolution, x = Mathf.Clamp((int)(q.x / d.size.x * a), 0, a - 1), z = Mathf.Clamp((int)(q.z / d.size.z * a), 0, a - 1); var m = d.GetAlphamaps(x, z, 1, 1); if (d.alphamapLayers > 1 && m[0, 0, 1] > .45f) return 1; int naj = 0; for (int i = 1; i < d.alphamapLayers; i++) if (m[0, 0, i] > m[0, 0, naj]) naj = i; string w = d.terrainLayers[naj] ? d.terrainLayers[naj].name : ""; return w.Contains("later") || w.Contains("droga") || w.Contains("sucha") || w.Contains("sawan") || w.Contains("ziemia") ? 2 : 0;
    }
    // jeep po piasku i rudej ziemi: opony zostawiają ślad, spod kół leci piasek i kurz
    void KolaPiasek(BraxGymPlayer g, float dt)
    {
        var c = g.championsCar; if (!c || c.rollingWheels == null || c.rollingWheels.Length == 0) return; float sz = Mathf.Abs(c.Speed); if (sz < .4f || sz > 90f) return; droga += sz * dt; float dlugo = droga; bool odcisk = droga > .30f; if (odcisk) { sumaDrogi += droga; droga = 0f; } float m = Mathf.InverseLerp(1.5f, 22f, sz); var f = c.transform.forward * Mathf.Sign(c.Speed); int kol = 0;
        foreach (var w in c.rollingWheels)
        {
            if (!w) continue; bool tyl = Vector3.Dot(w.position - c.transform.position, c.transform.forward) < 0f; kol++; if (!Grunt(w.position + Vector3.up * .3f, 2.2f, c.transform, out var h)) continue; int r = Podloze(h); if (r == 0) continue; float mk = Mathf.Max(Mathf.InverseLerp(morze + .75f, morze + .30f, h.point.y), BraxPogodaMM.Mokro); if (h.point.y < morze - .04f) continue;
            if (odcisk) { /* ślad opony z bieżnikiem, ciągły: na piasku głęboki, na ziemi i drodze płytki (właściciel 28.12.2026, 18:31) */ int il = Mathf.Clamp(Mathf.CeilToInt(dlugo / .7f), 1, 6); for (int i = 0; i < il; i++) { float wst = dlugo * i / il; slady.Stopa(h.point - f * wst, c.transform.forward, mk, 2f + Mathf.Repeat((sumaDrogi - wst) * Mathf.Sign(c.Speed) / .15f, 1f), 1.25f); } opon++; }
            if (mk < .5f) { int kk = Mathf.Min(kol, dlugKol.Length) - 1; float poslizg = Mathf.Clamp01(Mathf.Abs(sz - bylaSz) / Mathf.Max(dt, .001f) / 9f); BraxKurzMM.Kolo(h.point, f, sz, poslizg * (1f - mk), tyl, r == 1 ? 1 : 0, dt * (1f - mk), ref dlugKol[kk]); }
        }
        bylaSz = sz;
    }
    readonly float[] dlugKol = new float[8]; float bylaSz;
    // ---------------- auta ----------------
    void Kola(float dt, Vector3 o)
    {
        var a = BraxNocMM.Tyly; for (int i = 0; i < a.Count; i++)
        {
            var w = a[i]; if (w.szyb < 3f || (w.l - o).sqrMagnitude > 70f * 70f || !BraxPogodaMM.MokraZiemia(w.l)) continue; float m = Mathf.InverseLerp(3f, 28f, w.szyb), ile = Mathf.Lerp(25f, 190f, m) * dt; int n1 = (int)ile + (L() < ile - (int)ile ? 1 : 0);
            for (int q = 0; q < n1; q++) { var p = q % 2 == 0 ? w.l : w.p; p.y = w.ziemia + .06f; p += new Vector3(S() * .10f, L() * .15f, S() * .10f); var bok = Vector3.Cross(Vector3.up, w.przod) * S(); Dodaj(p, w.przod * (w.szyb * .45f) + bok * (.5f + 1.6f * m) + Vector3.up * Mathf.Lerp(.6f, 2.6f, L()) * (.5f + m), .5f, Mathf.Lerp(.004f, .010f, L()), 0); }
            float mg = Mathf.Lerp(3f, 26f, m) * dt; if (L() < mg) { var p = L() < .5f ? w.l : w.p; p.y = w.ziemia + .15f; Dodaj(p, w.przod * (w.szyb * .30f) + Vector3.up * .5f, Mathf.Lerp(.5f, 1.3f, m), Mathf.Lerp(.22f, .5f, m), 2); }
        }
    }
    static BraxMokrzyMM jest;
    /// <summary>jedna kropla (0), mgiełka (2) albo kłaczek piany (4) z innego miejsca gry, na przykład z myjni</summary>
    /// <summary>gracz oblany wodą z bliska (słoń, wąż strażacki): od razu cały mokry, potem schnie jak po deszczu</summary>
    public static void Oblej() { if (jest) foreach (var o in jest.osoby.Values) if (o.gracz) o.mokro = 1f; }
    public static void Struga(Vector3 p, Vector3 pr, float zycie, float wiel, byte rodzaj) { if (jest) jest.Dodaj(p, pr, zycie, wiel, rodzaj); }
    void Dodaj(Vector3 p, Vector3 pr, float zycie, float wiel, byte rodzaj) { kr[nastKr] = new Kropla { p = p, v = pr, zycie = zycie, dl = zycie, wiel = wiel, rodzaj = rodzaj }; nastKr = (nastKr + 1) % Max; if (ileKr < Max) ileKr++; }
    void Lot(float dt)
    {
        v.Clear(); n.Clear(); u.Clear(); tr.Clear(); int zywe = 0;
        for (int i = 0; i < ileKr; i++)
        {
            ref var q = ref kr[i]; if (q.zycie <= 0f) continue; q.zycie -= dt; if (q.zycie <= 0f) continue; zywe++; if (q.rodzaj == 0 || q.rodzaj == 3 || q.rodzaj == 4) q.v.y -= 9.81f * dt; else if (q.rodzaj == 2 || q.rodzaj >= 5) q.v *= Mathf.Exp(-dt * 2.2f); q.p += q.v * dt; float w = 1f - q.zycie / q.dl;
            int b = v.Count; for (int c = 0; c < 4; c++) { v.Add(q.p); n.Add(q.rodzaj == 0 || q.rodzaj == 3 || q.rodzaj == 4 ? q.v : Vector3.zero); u.Add(new Vector4((c & 1) * 2 - 1, (c >> 1) * 2 - 1, q.wiel, q.rodzaj + Mathf.Clamp(w, 0f, .999f))); } tr.Add(b); tr.Add(b + 1); tr.Add(b + 2); tr.Add(b + 2); tr.Add(b + 1); tr.Add(b + 3);
        }
        if (zywe == 0) { ileKr = nastKr = 0; return; } if (!mat) return; siatka.Clear(false); siatka.indexFormat = IndexFormat.UInt32; siatka.SetVertices(v); siatka.SetNormals(n); siatka.SetUVs(0, u); siatka.SetTriangles(tr, 0, false); siatka.bounds = new Bounds(Vector3.zero, Vector3.one * 40000f);
        if (!BraxWyspaPodWoda.Pod) Graphics.DrawMesh(siatka, Matrix4x4.identity, mat, 0, null, 0, null, ShadowCastingMode.Off, false);      // pod wodą krople nie lecą
    }
}
#endif
