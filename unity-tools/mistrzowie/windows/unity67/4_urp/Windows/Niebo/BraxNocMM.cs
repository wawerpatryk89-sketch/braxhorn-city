#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// NOC NA KOMPUTERZE (właściciel 25.12: „nie ma oświetlenia, światła rysują się przede mną, budynki się nie świecą, samochody nie mają świateł”).
// Wszystkie latarnie wczytanego miasta trafiają do jednej siatki, z której shadery miasta liczą światło na każdym pikselu (BraxNoc.cginc), więc ulica świeci
// aż po horyzont. Lampy Unity zostają dla ludzi i aut (Standard / glTF), po pikselu. Do tego poświaty lamp, reflektory aut i światła w oknach fasad.
[DefaultExecutionOrder(-150)]
public sealed class BraxNocMM : MonoBehaviour
{
    const float Kratka = 16f; const int Bok = 160, MaxLamp = 16384, NaKratke = 12, MaxAut = 160;
    static readonly Vector2 Start0 = new Vector2(-760f, -900f);
    static BraxNocMM inst; static readonly Dictionary<BraxChampionsLatarnie, Light[]> grupy = new Dictionary<BraxChampionsLatarnie, Light[]>(); static bool zmiana = true;
    /// <summary>0 = dzień, 1 = pełna noc (lampy rozjaśniają się o zmierzchu)</summary>
    public static float Moc { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Zeruj() { inst = null; grupy.Clear(); zmiana = true; Moc = 0f; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { var g = new GameObject("BRAXHORN noc i pogoda"); DontDestroyOnLoad(g); inst = g.AddComponent<BraxNocMM>(); g.AddComponent<BraxPogodaMM>(); }

    public static void Dodaj(BraxChampionsLatarnie l)
    {
        var s = new List<Light>(); foreach (var g in l.swiatla) if (g) foreach (var x in g.GetComponentsInChildren<Light>(true)) if (x.type != LightType.Directional) { x.renderMode = LightRenderMode.ForcePixel; BraxLampyURP.TylkoLudzie(x); s.Add(x); }
        grupy[l] = s.ToArray(); zmiana = true;
    }
    public static void Usun(BraxChampionsLatarnie l) { if (grupy.Remove(l)) zmiana = true; }

    Texture2D tLampy, tSiatka; Color[] dLampy, dSiatka; int ileLamp; Mesh poswiaty, swiatlaAut; Material mPoswiata, mOkna; float nast, nastAuta, nastOkna;
    readonly Vector4[] rPoz = new Vector4[24], rKier = new Vector4[24];
    static readonly int IdLampy = Shader.PropertyToID("_BraxLampy"), IdSiatka = Shader.PropertyToID("_BraxSiatka"), IdPar = Shader.PropertyToID("_BraxSiatkaPar"), IdMoc = Shader.PropertyToID("_BraxLampyMoc"),
        IdRP = Shader.PropertyToID("_BraxReflPoz"), IdRK = Shader.PropertyToID("_BraxReflKier"), IdRI = Shader.PropertyToID("_BraxReflIle");

    void Awake()
    {
        tLampy = Tex(1024, MaxLamp / 512); tSiatka = Tex(Bok * 3, Bok); dLampy = new Color[tLampy.width * tLampy.height]; dSiatka = new Color[tSiatka.width * tSiatka.height];
        poswiaty = Siatka("poświaty latarni"); swiatlaAut = Siatka("światła aut"); swiatlaAut.MarkDynamic();
        var s = Resources.Load<Shader>("Niebo/Poswiata"); if (s && s.isSupported) mPoswiata = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; else Debug.LogWarning("BRAX_NOC brak shadera poświat");
        s = Resources.Load<Shader>("Niebo/Okna"); if (s && s.isSupported) mOkna = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; else Debug.LogWarning("BRAX_NOC brak shadera okien");
    }
    void OnDestroy() { Shader.SetGlobalVector(IdPar, Vector4.zero); Shader.SetGlobalFloat(IdMoc, 0f); Shader.SetGlobalFloat(IdRI, 0f); Destroy(tLampy); Destroy(tSiatka); Destroy(poswiaty); Destroy(swiatlaAut); if (mPoswiata) Destroy(mPoswiata); if (mOkna) Destroy(mOkna); }
    static Texture2D Tex(int w, int h) => new Texture2D(w, h, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
    static Mesh Siatka(string n) => new Mesh { name = n, indexFormat = IndexFormat.UInt32, bounds = new Bounds(Vector3.zero, Vector3.one * 40000f), hideFlags = HideFlags.HideAndDontSave };

    void LateUpdate()
    {
        // lampy zapalają się płynnie o zmierzchu, a podczas burzy także w dzień
        float zegar = BraxChampionsNiebo.Zegar, d = BraxChampionsNiebo.DlugoscDnia, n = BraxChampionsNiebo.DlugoscNocy;
        float cel = zegar >= d ? Mathf.Clamp01((zegar - d + 45f) / 60f) * Mathf.Clamp01((d + n + 30f - zegar) / 60f) : Mathf.Clamp01((zegar - d + 45f) / 60f) + Mathf.Clamp01((30f - zegar) / 60f);
        cel = Mathf.Max(cel, Mathf.Clamp01((BraxPogodaMM.Zachmurzenie - .85f) * 5f) * .7f);
        Moc = Mathf.MoveTowards(Moc, Mathf.Clamp01(cel), Time.unscaledDeltaTime * .8f); Shader.SetGlobalFloat(IdMoc, Moc * 1.25f);
        if (zmiana && Time.unscaledTime > nast) { nast = Time.unscaledTime + .4f; zmiana = false; Zbuduj(); }
        var k = Camera.main; if (!k) return;
        Tyly.Clear(); if (Moc > .01f || BraxPogodaMM.Mokro > .2f) Auta(k);
        if (Moc > .01f) { if (mPoswiata) { mPoswiata.SetFloat("_Moc", Moc); Rysuj(poswiaty); if (swiatlaAut.vertexCount > 0) Rysuj(swiatlaAut); } } else Shader.SetGlobalFloat(IdRI, 0f);
        Okna(k);
    }
    void Rysuj(Mesh m) { if (m.vertexCount > 0) Graphics.DrawMesh(m, Matrix4x4.identity, mPoswiata, 0, null, 0, null, ShadowCastingMode.Off, false); }

    // ---------------- latarnie ----------------
    readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector4> u = new List<Vector4>(); readonly List<int> t = new List<int>();
    void Kwadrat(Vector3 p, Color kolor, float r, float piksel, Vector3 kier)
    {
        int i = v.Count; for (int q = 0; q < 4; q++) { v.Add(p); c.Add(kolor); u.Add(new Vector4((q & 1) * 2 - 1, (q >> 1) * 2 - 1, r, piksel)); norm.Add(kier); } t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i + 2); t.Add(i + 1); t.Add(i + 3);
    }
    readonly List<Vector3> norm = new List<Vector3>();
    void Wpisz(Mesh m) { m.Clear(false); m.indexFormat = IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(norm); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0, false); m.bounds = new Bounds(Vector3.zero, Vector3.one * 40000f); v.Clear(); norm.Clear(); c.Clear(); u.Clear(); t.Clear(); }
    void Zbuduj()
    {
        ileLamp = 0; var martwe = new List<BraxChampionsLatarnie>(); var kub = new List<int>[Bok * Bok]; var poz = new List<Vector4>();
        foreach (var para in grupy)
        {
            if (!para.Key) { martwe.Add(para.Key); continue; }
            foreach (var l in para.Value)
            {
                if (!l || ileLamp >= MaxLamp) continue; var p = l.transform.position; float r = l.range; var kol = l.color.linear * l.intensity; if (l.useColorTemperature) kol *= Mathf.CorrelatedColorTemperatureToRGB(l.colorTemperature);
                int o = (ileLamp >> 9) * 1024 + (ileLamp & 511) * 2; dLampy[o] = new Color(p.x, p.y, p.z, r); dLampy[o + 1] = new Color(kol.r, kol.g, kol.b, 0f); poz.Add(new Vector4(p.x, p.y, p.z, r));
                int x0 = Mathf.FloorToInt((p.x - r - Start0.x) / Kratka), x1 = Mathf.FloorToInt((p.x + r - Start0.x) / Kratka), z0 = Mathf.FloorToInt((p.z - r - Start0.y) / Kratka), z1 = Mathf.FloorToInt((p.z + r - Start0.y) / Kratka);
                for (int z = Mathf.Max(0, z0); z <= Mathf.Min(Bok - 1, z1); z++) for (int x = Mathf.Max(0, x0); x <= Mathf.Min(Bok - 1, x1); x++) (kub[z * Bok + x] ??= new List<int>()).Add(ileLamp);
                Kwadrat(p + Vector3.up * .05f, new Color(kol.r, kol.g, kol.b, 1f), .85f, 1.6f, Vector3.zero); ileLamp++;
            }
        }
        foreach (var m in martwe) grupy.Remove(m);
        System.Array.Clear(dSiatka, 0, dSiatka.Length); int pelne = 0;
        for (int i = 0; i < kub.Length; i++)
        {
            var l = kub[i]; if (l == null) continue;
            if (l.Count > NaKratke) { pelne++; float sx = Start0.x + (i % Bok + .5f) * Kratka, sz = Start0.y + (i / Bok + .5f) * Kratka; l.Sort((a, b) => Odl(poz[a], sx, sz).CompareTo(Odl(poz[b], sx, sz))); }
            for (int q = 0; q < Mathf.Min(NaKratke, l.Count); q++) { int o = i / Bok * Bok * 3 + i % Bok * 3 + q / 4; dSiatka[o][q % 4] = l[q] + 1; }
        }
        tLampy.SetPixels(dLampy); tLampy.Apply(false); tSiatka.SetPixels(dSiatka); tSiatka.Apply(false); Wpisz(poswiaty);
        Shader.SetGlobalTexture(IdLampy, tLampy); Shader.SetGlobalTexture(IdSiatka, tSiatka); Shader.SetGlobalVector(IdPar, new Vector4(Start0.x, Start0.y, 1f / Kratka, ileLamp > 0 ? Bok : 0));
        Debug.Log("BRAX_NOC latarnie w siatce: " + ileLamp + ", grup " + grupy.Count + ", pełnych kratek " + pelne);
    }
    static float Odl(Vector4 p, float x, float z) { float d = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z); return d / (p.w * p.w); }

    // ---------------- światła aut ----------------
    /// <summary>tylne koła jadących aut: skąd leci woda spod kół (BraxMokrzyMM)</summary>
    public struct Tyl { public Vector3 l, p, przod; public float ziemia, szyb; } public static readonly List<Tyl> Tyly = new List<Tyl>();
    sealed class Auto { public float szyb, dol; public Transform t; public Vector3 lp, pp, lt, pt; public Light swiatlo; public Vector3 bylo; public float hamuje; public bool jedzie; }
    readonly List<Auto> auta = new List<Auto>(); readonly HashSet<Transform> znane = new HashSet<Transform>(); readonly List<(float d, Auto a)> blisko = new List<(float, Auto)>(); Light[] dlaLudzi;
    void Szukaj()
    {
        auta.RemoveAll(a => !a.t); znane.RemoveWhere(x => !x); var p = BraxPojazdyMM.Jest;
        if (p) foreach (var w in p.wozy) if (w != null && w.t) Zmierz(w.t, w.dl, w.szer);
        foreach (var x in FindObjectsByType<BraxChampionsCar>(FindObjectsSortMode.None)) Zmierz(x.transform, 0f, 0f);
    }
    // reflektory: przód bryły nadwozia na wysokości ok. 0,68 m; +z auta to przód (tak samo jadą BraxUlice i BraxChampionsCar)
    void Zmierz(Transform q, float dl, float szer)
    {
        if (auta.Count >= MaxAut || !znane.Add(q)) return; bool jest = false; var b = new Bounds();
        foreach (var r in q.GetComponentsInChildren<MeshRenderer>(true))
        {
            var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh || !r.enabled) continue; var m = q.worldToLocalMatrix * r.transform.localToWorldMatrix; var e = f.sharedMesh.bounds;
            for (int i = 0; i < 8; i++) { var w = m.MultiplyPoint3x4(e.center + Vector3.Scale(e.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))); if (!jest) { b = new Bounds(w, Vector3.zero); jest = true; } else b.Encapsulate(w); }
        }
        if (!jest) return; float s = Mathf.Max(.01f, q.lossyScale.y), h = b.min.y + Mathf.Clamp(b.size.y * .44f, .5f / s, 1.05f / s), x = b.extents.x * .72f; if (szer > 0f) x = Mathf.Min(x, szer * .5f * .78f / Mathf.Max(.01f, q.lossyScale.x));
        float zp = b.max.z - .10f / s, zt = b.min.z + .02f / s; if (dl > 0f) { float pol = dl * .5f / s; zp = Mathf.Min(zp, b.center.z + pol + .3f); zt = Mathf.Max(zt, b.center.z - pol - .3f); }
        float cx = b.center.x; auta.Add(new Auto { dol = b.min.y, t = q, lp = new Vector3(cx - x, h, zp), pp = new Vector3(cx + x, h, zp), lt = new Vector3(cx - x, h * 1.12f, zt), pt = new Vector3(cx + x, h * 1.12f, zt), bylo = q.position });
    }
    void Auta(Camera k)
    {
        if (Time.unscaledTime > nastAuta) { nastAuta = Time.unscaledTime + 3f; Szukaj(); } var o = k.transform.position; blisko.Clear(); float dt = Mathf.Max(1e-4f, Time.deltaTime);
        foreach (var a in auta)
        {
            if (!a.t || !a.t.gameObject.activeInHierarchy) continue; var p = a.t.position; float v0 = Vector3.Distance(p, a.bylo) / dt; a.bylo = p; a.szyb = Mathf.Lerp(a.szyb, v0 < 80f ? v0 : 0f, 1f - Mathf.Exp(-dt * 6f)); bool byl = a.jedzie; if (v0 < 80f) { if (v0 > .4f) { a.jedzie = true; a.hamuje = 0f; } else { a.hamuje += dt; if (a.hamuje > 25f) a.jedzie = false; } }
            var g = BraxChampionsGry.Gracz; bool gracz = g && g.championsCar && a.t == g.championsCar.transform; if (gracz) a.jedzie = true; if (!a.jedzie) continue; if (a.szyb > 2f && Tyly.Count < 40) { Vector3 tl = a.t.TransformPoint(a.lt), tp = a.t.TransformPoint(a.pt); Tyly.Add(new Tyl { l = tl, p = tp, przod = a.t.forward, ziemia = a.t.TransformPoint(new Vector3(0f, a.dol, 0f)).y, szyb = a.szyb }); } if (Moc <= .01f) continue;
            float od = Vector3.Distance(p, o); blisko.Add((gracz ? -1f : od, a)); if (od > 900f) continue; var f = a.t.forward; var bialy = new Color(2.6f, 2.5f, 2.3f) * Moc; var czer = new Color(1.9f, .10f, .05f) * (a.hamuje > 0f ? 1.6f : .8f) * Moc;
            Kwadrat(a.t.TransformPoint(a.lp), bialy, .34f, 2.0f, f); Kwadrat(a.t.TransformPoint(a.pp), bialy, .34f, 2.0f, f); Kwadrat(a.t.TransformPoint(a.lt), czer, .24f, 1.6f, -f); Kwadrat(a.t.TransformPoint(a.pt), czer, .24f, 1.6f, -f);
        }
        if (v.Count > 0) Wpisz(swiatlaAut); else if (swiatlaAut.vertexCount > 0) swiatlaAut.Clear(false);
        blisko.Sort((a, b) => a.d.CompareTo(b.d)); int n = 0;
        for (int i = 0; i < blisko.Count && n < 24; i++) { var a = blisko[i].a; if (blisko[i].d > 260f) break; var f = (a.t.forward + Vector3.down * .085f).normalized; rPoz[n] = Poz(a.t.TransformPoint((a.lp + a.pp) * .5f)); rKier[n] = new Vector4(f.x, f.y, f.z, 7.5f * Moc); n++; }
        Shader.SetGlobalVectorArray(IdRP, rPoz); Shader.SetGlobalVectorArray(IdRK, rKier); Shader.SetGlobalFloat(IdRI, n);
        // dwa najbliższe auta oświetlają też ludzi (materiały Standard nie czytają siatki)
        if (dlaLudzi == null) { dlaLudzi = new Light[2]; for (int i = 0; i < 2; i++) { var g = new GameObject("reflektor auta " + i); g.transform.SetParent(transform, false); var l = g.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 64f; l.innerSpotAngle = 32f; l.range = 42f; l.color = new Color(1f, .95f, .86f); l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; BraxLampyURP.TylkoLudzie(l); dlaLudzi[i] = l; } }
        for (int i = 0; i < 2; i++) { var l = dlaLudzi[i]; bool jest = i < n; if (l.enabled != jest) l.enabled = jest; if (jest) { l.transform.SetPositionAndRotation(rPoz[i], Quaternion.LookRotation(rKier[i])); l.intensity = 2.4f * Moc; } }
    }
    static Vector4 Poz(Vector3 p) => new Vector4(p.x, p.y, p.z, 46f);

    // ---------------- światła w oknach fasad ----------------
    // Szkło fasad ma dziesiątki różnych materiałów, więc światło pokoi idzie drugim, dodającym rysunkiem tej samej siatki. Zakres dobierają nazwy materiałów miasta.
    public static readonly string[] Fasady = { "tower sky glass", "d2_glass_facade", "apt_facade_glass", "facade_glass", "willa_szyba", "T11_clear_glass", "klub_szklo_okna", "BH_glass", "Przeszklenie • fasada", "okna_z_pokojami", "wawer_obora_okna", "kasyno_szklo", "e1_clear_glass" };
    sealed class Szyba { public MaterialPropertyBlock b; public Renderer r; public Mesh m; public int sub; public bool sklejona; }
    readonly List<Szyba> szyby = new List<Szyba>(); readonly Dictionary<Material, bool> czyFasada = new Dictionary<Material, bool>(); readonly List<Material> mats = new List<Material>(); int ileScen = -1;
    void Okna(Camera k)
    {
        if (!mOkna) return; int sc = 0; for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isLoaded) sc++;
        if (Time.unscaledTime > nastOkna && (sc != ileScen)) { nastOkna = Time.unscaledTime + 4f; ileScen = sc; ZbierzSzyby(); }
        if (Moc <= .01f) return; mOkna.SetFloat("_Moc", Moc);
        foreach (var s in szyby)
        {
            if (s.b == null || !s.r || !s.r.enabled || !s.r.isVisible) continue; var rp = new RenderParams(mOkna) { matProps = s.b, layer = s.r.gameObject.layer, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = s.r.bounds };
            Graphics.RenderMesh(rp, s.m, s.sub, s.sklejona ? Matrix4x4.identity : s.r.localToWorldMatrix);
        }
    }
    // piętra zmierzone na siatkach budynków (Resources/Niebo/pietra.txt): materiał|dół,góra,czy hol. Budynki spoza spisu nie dostają sztucznego światła, mają własne wnętrza.
    Texture2D tPietra; Dictionary<string, MaterialPropertyBlock> pietra;
    MaterialPropertyBlock Pietra(string mat)
    {
        if (pietra == null)
        {
            pietra = new Dictionary<string, MaterialPropertyBlock>(); var ta = Resources.Load<TextAsset>("Niebo/pietra"); if (!ta) { Debug.LogWarning("BRAX_NOC brak spisu pięter"); return null; }
            const int sz = 7200; const float naMetr = 20f; var l = ta.text.Split('\n'); tPietra = new Texture2D(sz, l.Length, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; var d = new Color[sz * l.Length]; var inv = System.Globalization.CultureInfo.InvariantCulture;
            for (int w = 0; w < l.Length; w++)
            {
                var c2 = l[w].Trim().Split('|'); if (c2.Length < 2) continue; int nr = 1; foreach (var x in c2[1].Split(' ')) { var q = x.Split(','); float a = float.Parse(q[0], inv), b = float.Parse(q[1], inv), hol = float.Parse(q[2], inv); for (int i = Mathf.CeilToInt(a * naMetr); i <= Mathf.FloorToInt(b * naMetr) && i < sz; i++) d[w * sz + i] = new Color(a, b, nr, hol); nr++; }
                var bl = new MaterialPropertyBlock(); bl.SetTexture("_Pietra", tPietra); bl.SetVector("_PietraPar", new Vector4(w, naMetr, sz, c2[0].StartsWith("apt") ? 4.6f : 3.85f)); pietra[c2[0]] = bl;
            }
            tPietra.SetPixels(d); tPietra.Apply(false);
        }
        foreach (var p in pietra) if (mat.StartsWith(p.Key, System.StringComparison.OrdinalIgnoreCase)) return p.Value; return null;
    }
    /// <summary>szyby fasad: do pomiaru pięter w edytorze</summary>
    public static IEnumerable<(Renderer r, Mesh m, int sub, bool sklejona)> Szyby() { if (inst) foreach (var x in inst.szyby) if (x.r) yield return (x.r, x.m, x.sub, x.sklejona); }
    readonly HashSet<UnityEngine.SceneManagement.Scene> przejrzane = new HashSet<UnityEngine.SceneManagement.Scene>(); readonly List<MeshRenderer> noweSiatki = new List<MeshRenderer>(), buforSiatek = new List<MeshRenderer>();
    void ZbierzSzyby()
    {
        // 29.12.2026: tylko sceny, których jeszcze nie było; wcześniej każda nowa dzielnica przeglądała 44 tysiące rzeczy i auto na chwilę stawało
        szyby.RemoveAll(x => !x.r); przejrzane.RemoveWhere(x => !x.isLoaded); noweSiatki.Clear(); for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) { var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); if (!sc.isLoaded || !przejrzane.Add(sc)) continue; foreach (var g in sc.GetRootGameObjects()) { g.GetComponentsInChildren(false, buforSiatek); noweSiatki.AddRange(buforSiatek); } }
        foreach (var r in noweSiatki)
        {
            r.GetSharedMaterials(mats); MeshFilter f = null;
            for (int i = 0; i < mats.Count; i++)
            {
                var m = mats[i]; if (!m) continue; if (!czyFasada.TryGetValue(m, out bool tak)) { string n = m.name; tak = false; foreach (var w in Fasady) if (n.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0) { tak = !n.Contains("spandrel"); break; } czyFasada[m] = tak; }
                if (!tak) continue; if (!f) f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) break; int sub = i + (r.isPartOfStaticBatch ? r.subMeshStartIndex : 0); if (sub < f.sharedMesh.subMeshCount) szyby.Add(new Szyba { b = Pietra(m.name), r = r, m = f.sharedMesh, sub = sub, sklejona = r.isPartOfStaticBatch });
            }
        }
        Debug.Log("BRAX_NOC okna fasad: " + szyby.Count);
    }
}
#endif
