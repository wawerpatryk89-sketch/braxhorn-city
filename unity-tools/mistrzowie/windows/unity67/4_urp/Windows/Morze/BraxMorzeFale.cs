#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// MORZE PRZY PLAŻY NA KOMPUTERZE: fale z filmu zaakceptowanego przez właściciela 24.12.2026. Woda jest liczona na karcie (Fale.compute) na prawdziwym dnie plaży
// (pole brzegu z materiału morza), fale nadchodzą z otwartego morza, łamią się na płyciźnie i wbiegają na piasek. Z dala od plaży liczenie stoi.
[DefaultExecutionOrder(200)]
public sealed class BraxMorzeFale : MonoBehaviour
{
    const float K = 2.33f / 1.8f, DX = 1f / 6f, Glebokosc = 74f, Lad = 26f, KrokCzasu = 1f / 60f; const int MaxX = 3584;
    // przy dużych falach krok musi być krótszy, bo inaczej rachunek się rozsypuje i woda znika (26.12, 04:44)
    static int Podkroki => Rozkolys > .6f ? 3 : 2;      // oczko siatki 17 cm zamiast 12,5: liczenie fal zabierało karcie do 18 ms na klatkę przy całej plaży (28.12.2026)
    /// <summary>rozkołysanie morza 0..1,35. Rośnie powoli za wiatrem i jeszcze wolniej opada, jak prawdziwe morze (właściciel 26.12, 04:24: „przy normalnej pogodzie delikatne, duże tylko przy wichurze”)</summary>
    public static float Rozkolys { get; private set; } = .15f; static float szaro;
    static float Sila(float r) => Mathf.Lerp(.24f, 2.4f, Mathf.Pow(Mathf.Clamp01((r - .12f) / 1.2f), 1.35f));
    /// <summary>środek plaży z falami, na piasku przy wodzie</summary>
    public static Vector3 Plaza { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { var g = new GameObject("BRAXHORN fale przy plaży"); DontDestroyOnLoad(g); g.AddComponent<BraxMorzeFale>(); }

    ComputeShader cs; Material mat; Mesh siatka; RenderTexture S, S1, S2, P, M, D, Dn, F, Fn, O, O2, W, Z, dno; Texture2D tPiana, tKleb, tSzum, tWir; ComputeBuffer wiatr; int nx, ny; float x0, zLad; Material zrodlo; float nast, zalegly, czas, tlo; int klatka; bool gotowe; Bounds zakres; readonly Vector4[] fale = new Vector4[32]; CommandBuffer _;
    int kStart, kPrym, kA, kB, kKl, kPi, kWa, kWb, kWi;

    void Update()
    {
        float w = BraxPogodaMM.Teraz switch { BraxPogodaMM.Stan.Slonce => .15f, BraxPogodaMM.Stan.Chmury => .28f, BraxPogodaMM.Stan.Mzawka => .24f, BraxPogodaMM.Stan.Ulewa => .52f, BraxPogodaMM.Stan.Wichura => 1f, BraxPogodaMM.Stan.Burza => .95f, BraxPogodaMM.Stan.Huragan => 1.35f, _ => .3f };
        if (BraxWyspaGra.NaWyspie) w = Mathf.Max(w, .44f);      // otwarte morze przy wyspie: fale widać zawsze (właściciel 26.12, 20:53: „morze jest słabe”)
        Rozkolys = Mathf.MoveTowards(Rozkolys, w, Time.deltaTime / (w > Rozkolys ? 32f : 60f)); szaro = Mathf.MoveTowards(szaro, Mathf.Clamp01(BraxPogodaMM.Zachmurzenie * 1.3f - .45f), Time.deltaTime / 20f); Shader.SetGlobalVector("_BraxMorze", new Vector4(Rozkolys, szaro, 0f, 0f));
        if (!gotowe) { if (Time.unscaledTime < nast) return; nast = Time.unscaledTime + 2f; Przygotuj(); return; }
        if (!zrodlo) { Sprzataj(); gotowe = false; return; }
        Calemorze(); var k = Camera.main; if (!k || Time.deltaTime <= 0f || Stoj) return; float d = Mathf.Sqrt(zakres.SqrDistance(k.transform.position)); if (d > 230f) { Shader.SetGlobalVector("_BraxFaleRect", Vector4.zero); return; }
        float cel = Okno(k.transform.position.x); if (Mathf.Abs(cel - x0) > 45f) Przesun(cel);
        GeometryUtility.CalculateFrustumPlanes(k, plaszcz); if (d > 6f && !GeometryUtility.TestPlanesAABB(plaszcz, zakres)) return;      // plaży nie widać: fale czekają
        int naj = d > 60f ? 1 : 3; zalegly = Mathf.Min(zalegly + Time.deltaTime, KrokCzasu * naj); int n = 0; while (zalegly >= KrokCzasu && n < naj) { zalegly -= KrokCzasu; Krok(KrokCzasu); n++; } if (n > 0) Obraz(); Rysuj(k);
    }

    // te same fale wiatru na całym morzu wokół wyspy (ChampionsMorze.shader): liczone także wtedy, gdy plaży nie widać
    int klZ = -9; static readonly int IdZm = Shader.PropertyToID("_BraxZm"), IdPi = Shader.PropertyToID("_BraxPianaT"), IdZj = Shader.PropertyToID("_BraxZmJest");
    void Calemorze()
    {
        bool tu = BraxWyspaGra.NaWyspie && Z && tPiana; Shader.SetGlobalFloat(IdZj, tu ? 1f : 0f); if (!tu) return; Shader.SetGlobalTexture(IdZm, Z); Shader.SetGlobalTexture(IdPi, tPiana); if (Time.deltaTime <= 0f || Time.frameCount - klZ < 2) return;
        czas += Time.deltaTime; cs.SetFloat("_Czas", czas); Wiatry();
    }
    void Wiatry() { cs.SetBuffer(kWi, "_Wiatr", wiatr); cs.SetTexture(kWi, "Z", Z); float[] bok = { 27f, 7.3f, 1.9f }; for (int i = 0; i < 3; i++) { cs.SetInt("_Kaf", i); cs.SetFloat("_Bok", bok[i]); cs.Dispatch(kWi, 64, 64, 1); } Z.GenerateMips(); }

    readonly Plane[] plaszcz = new Plane[6]; public static bool Stoj;
    void Przygotuj()
    {
        cs = Resources.Load<ComputeShader>("MorzeFale/Fale"); var sh = Resources.Load<Shader>("MorzeFale/Woda"); if (!cs || !sh || !sh.isSupported || !SystemInfo.supportsComputeShaders) { Debug.LogWarning("BRAX_MORZE karta nie policzy fal"); enabled = false; return; }
        // plaża miasta: materiał gęstej płycizny; wyspa i nabrzeże zostają przy zwykłym morzu
        var czesci = new List<Renderer>(); Renderer pl = null; foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { var m = r.sharedMaterial; if (!m || m.shader.name != "Braxhorn/ChampionsMorze" || m.name.Contains("wyspa") || m.name.Contains("nabrzeze") || !m.IsKeywordEnabled("_PLYCIZNA")) continue; czesci.Add(r); if (!pl || r.bounds.size.x > pl.bounds.size.x) pl = r; }
        if (!pl) return; zrodlo = pl.sharedMaterial; var b = pl.bounds; float poziom = zrodlo.GetFloat("_Poziom");
        // cała prosta plaża z kawałków, a liczone jest okno do 330 m, które idzie za graczem
        foreach (var r in czesci) if (r.sharedMaterial == zrodlo || r.sharedMaterial.GetTexture("_Brzeg") == zrodlo.GetTexture("_Brzeg")) if (r.bounds.size.z < 45f && Mathf.Abs(r.bounds.center.z - pl.bounds.center.z) < 25f) b.Encapsulate(r.bounds); xOd = b.min.x; xDo = b.max.x;
        nx = Mathf.Min(1280, Mathf.FloorToInt(b.size.x / K / DX / 8f) * 8); ny = Mathf.CeilToInt((Glebokosc + Lad) / DX / 8f) * 8; var km = Camera.main; x0 = Okno(km ? km.transform.position.x : b.center.x); xStart = x0; suw = 0f; zLad = b.max.z + 10f * K;
        kStart = cs.FindKernel("Start"); kPrym = cs.FindKernel("Prym"); kA = cs.FindKernel("KrokA"); kB = cs.FindKernel("KrokB"); kKl = cs.FindKernel("Klatka"); kPi = cs.FindKernel("Piana"); kWa = cs.FindKernel("WalecA"); kWb = cs.FindKernel("WalecB"); kWi = cs.FindKernel("Wiatr");
        S = RT(RenderTextureFormat.ARGBFloat); S1 = RT(RenderTextureFormat.ARGBFloat); S2 = RT(RenderTextureFormat.ARGBFloat); P = RT(RenderTextureFormat.ARGBFloat); M = RT(RenderTextureFormat.ARGBFloat); D = RT(RenderTextureFormat.ARGBFloat); Dn = RT(RenderTextureFormat.ARGBFloat); F = RT(RenderTextureFormat.RGFloat); Fn = RT(RenderTextureFormat.RGFloat); O = RT(RenderTextureFormat.ARGBHalf); O2 = RT(RenderTextureFormat.ARGBHalf); W = RT(RenderTextureFormat.ARGBFloat); dno = RT(RenderTextureFormat.RFloat);
        tPiana = Surowa("piana", 2048, TextureFormat.R8, 1); tKleb = Surowa("klebki", 1024, TextureFormat.R8, 1); tSzum = Surowa("szumy", 512, TextureFormat.RGBAHalf, 8); tWir = Surowa("wiry", 512, TextureFormat.RGHalf, 4); var wi = Resources.Load<TextAsset>("MorzeFale/wiatr"); wiatr = new ComputeBuffer(wi.bytes.Length / 16, 16); wiatr.SetData(wi.bytes); 
        Z = new RenderTexture(512, 512, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { dimension = TextureDimension.Tex2DArray, volumeDepth = 3, enableRandomWrite = true, useMipMap = true, autoGenerateMips = false, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 }; Z.Create();
        mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; tlo = poziom; zakres = new Bounds(); zakres.SetMinMax(new Vector3(x0, poziom - 4f, zLad - ny * DX * K), new Vector3(x0 + nx * DX * K, poziom + 4f, zLad));
        Dno();
        // fale z otwartego morza: okres, kierunek wzdłuż brzegu, amplituda, faza (jak w filmie)
        // osiem fal wzdłuż brzegu i osiem skośnych, krótszych: przy wietrze grzbiety przestają być równymi rzędami i robią się poszarpane
        float[,] sw = { { 7.2f, 0, .150f, .3f }, { 6.5f, 1, .165f, 2.1f }, { 7.8f, -1, .165f, 4f }, { 6.2f, 2, .14f, 1.2f }, { 5.6f, -2, .13f, .4f }, { 8.6f, 0, .08f, 5.1f }, { 4.8f, 3, .07f, 3.3f }, { 4.4f, -3, .06f, 1.9f },
            { 5.9f, 4, .115f, .7f }, { 5.2f, -5, .110f, 2.9f }, { 4.7f, 6, .095f, 4.6f }, { 6.8f, -4, .100f, 1.5f }, { 4.1f, 8, .070f, 5.7f }, { 3.8f, -9, .065f, 3.8f }, { 5.4f, 7, .080f, 2.4f }, { 4.3f, -7, .075f, .1f } }; float h = 2.3f; for (int i = 0; i < 16; i++) { float w = 2f * Mathf.PI / sw[i, 0], q = w / Mathf.Sqrt(9.81f * h); for (int a = 0; a < 20; a++) { float th = (float)System.Math.Tanh(q * h), ch = (float)System.Math.Cosh(Mathf.Min(q * h, 20f)); q -= (9.81f * q * th - w * w) / (9.81f * th + 9.81f * q * h / (ch * ch)); } float kx = 2f * Mathf.PI * sw[i, 1] / 128f; fale[i * 2] = new Vector4(sw[i, 2], w, kx, Mathf.Sqrt(Mathf.Max(q * q - kx * kx, 1e-4f))); fale[i * 2 + 1] = new Vector4(sw[i, 3], 0, 0, 0); }
        Siatka(); cs.SetInts("_N", nx, ny); cs.SetFloat("_DX", DX); cs.SetInt("_JR", ny - (int)(16f / DX)); cs.SetInt("_IleFal", 16); Poczatek(); czas = 20f; gotowe = true;
        Shader.SetGlobalVector("_BraxFaleRect", new Vector4(x0, zLad, 1f / (nx * DX * K), 1f / (ny * DX * K))); Debug.Log("BRAX_MORZE fale na karcie: " + nx + "×" + ny + " komórek, plaża " + (nx * DX * K).ToString("0") + " m, środek x " + (x0 + nx * DX * K * .5f).ToString("0") + ", ląd z " + zLad.ToString("0") + ", poziom " + poziom.ToString("0.00")); Plaza = new Vector3(x0 + nx * DX * K * .5f, poziom, zLad); for (int i = 0; i < 600; i++) Krok(KrokCzasu); Obraz();
    }
    RenderTexture RT(RenderTextureFormat f) { var r = new RenderTexture(nx, ny, 0, f, RenderTextureReadWrite.Linear) { enableRandomWrite = true, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; r.Create(); return r; }
    static Texture2D Surowa(string n, int bok, TextureFormat f, int bajty)
    {
        var a = Resources.Load<TextAsset>("MorzeFale/" + n); var t = new Texture2D(bok, bok, f, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8, hideFlags = HideFlags.HideAndDontSave }; t.SetPixelData(a.bytes, 0); t.Apply(true, false); Resources.UnloadAsset(a); return t;
    }
    float xOd, xDo, xStart, suw;
    // początek okna: gracz na środku, w granicach plaży, co 8 komórek
    float Okno(float x) { float kr = 8f * DX * K, sz = nx * DX * K, o = Mathf.Clamp(x - sz * .5f, xOd, Mathf.Max(xOd, xDo - sz)); return xOd + Mathf.Round((o - xOd) / kr) * kr; }
    // dno z pola brzegu (wysokość w świecie) → metry względem poziomu morza
    void Dno() { var mb = new Material(mat); mb.SetTexture("_Brzeg", zrodlo.GetTexture("_Brzeg")); mb.SetVector("_BrzegRect", zrodlo.GetVector("_BrzegRect")); mb.SetVector("_FRect", new Vector4(x0, zLad, nx * DX * K, ny * DX * K)); mb.SetFloat("_FPoziom", tlo); Graphics.Blit(null, dno, mb, 1); Destroy(mb); }
    void Poczatek() { cs.SetTexture(kStart, "tDno", dno); cs.SetTexture(kStart, "S", S); cs.SetTexture(kStart, "M", M); cs.SetTexture(kStart, "D", D); cs.SetTexture(kStart, "F", F); cs.SetTexture(kStart, "O", O); Licz(kStart); }
    // okno idzie za graczem: to, co wspólne, przepisuje się na nowe miejsce, więc fale przed oczami płyną dalej bez przerwy
    void Przesun(float nowe)
    {
        int d = Mathf.RoundToInt((nowe - x0) / (DX * K)); if (d == 0) return; var stan = new[] { S, M, D, F, O }; var kopie = new RenderTexture[stan.Length]; bool wspolne = Mathf.Abs(d) < nx - 8;
        if (wspolne) for (int i = 0; i < stan.Length; i++) { kopie[i] = RenderTexture.GetTemporary(nx, ny, 0, stan[i].format, RenderTextureReadWrite.Linear); Graphics.CopyTexture(stan[i], kopie[i]); }
        x0 += d * DX * K; suw = (x0 - xStart) / K; Dno(); Poczatek(); int w = nx - Mathf.Abs(d);
        if (wspolne) for (int i = 0; i < stan.Length; i++) { Graphics.CopyTexture(kopie[i], 0, 0, d > 0 ? d : 0, 0, w, ny, stan[i], 0, 0, d > 0 ? 0 : -d, 0); RenderTexture.ReleaseTemporary(kopie[i]); }
        zakres.SetMinMax(new Vector3(x0, tlo - 4f, zLad - ny * DX * K), new Vector3(x0 + nx * DX * K, tlo + 4f, zLad));
    }
    void Licz(int k) => cs.Dispatch(k, (nx + 7) / 8, (ny + 7) / 8, 1);
    void Krok(float dt)
    {
        float amp = Sila(Rozkolys), krzyz = Mathf.Lerp(.35f, 1.15f, Mathf.Clamp01(Rozkolys)); var f = (Vector4[])fale.Clone(); for (int i = 0; i < 16; i++) { if (i >= 8) f[i * 2].x *= krzyz; f[i * 2].x *= amp; f[i * 2 + 1].x += f[i * 2].z * suw; } cs.SetVectorArray("_Fal", f); cs.SetFloat("_DT", dt / Podkroki); cs.SetFloat("_Dtk", dt);
        for (int i = 0; i < Podkroki; i++)
        {
            czas += dt / Podkroki; cs.SetFloat("_Czas", czas); cs.SetTexture(kPrym, "tS", S); cs.SetTexture(kPrym, "P", P); Licz(kPrym); cs.SetTexture(kA, "tS", S); cs.SetTexture(kA, "tP", P); cs.SetTexture(kA, "S1", S1); Licz(kA); cs.SetTexture(kPrym, "tS", S1); Licz(kPrym);
            cs.SetTexture(kB, "tS", S); cs.SetTexture(kB, "tS1", S1); cs.SetTexture(kB, "tP", P); cs.SetTexture(kB, "S2", S2); Licz(kB); (S, S2) = (S2, S);
        }
        cs.SetTexture(kPrym, "tS", S); Licz(kPrym); klatka++; const int ok = 144; cs.SetInt("_Zeruj0", klatka % ok == 0 ? 1 : 0); cs.SetInt("_Zeruj1", klatka % ok == ok / 2 ? 1 : 0);
        cs.SetTexture(kKl, "tP", P); cs.SetTexture(kKl, "M", M); cs.SetTexture(kKl, "tD", D); cs.SetTexture(kKl, "Dn", Dn); Licz(kKl); (D, Dn) = (Dn, D); cs.SetTexture(kPi, "tP", P); cs.SetTexture(kPi, "M", M); cs.SetTexture(kPi, "tF", F); cs.SetTexture(kPi, "Fn", Fn); cs.SetTexture(kPi, "tWir", tWir); Licz(kPi); (F, Fn) = (Fn, F);
    }
    void Obraz()
    {
        cs.SetTexture(kWa, "tP", P); cs.SetTexture(kWa, "tF", F); cs.SetTexture(kWa, "M", M); cs.SetTexture(kWa, "O", O2); Licz(kWa); cs.SetTexture(kWb, "tP", P); cs.SetTexture(kWb, "tO", O2); cs.SetTexture(kWb, "O", O); cs.SetTexture(kWb, "W", W); Licz(kWb);
        Wiatry(); klZ = Time.frameCount;
    }
    // siatka biegunowa wokół kamery: gęsta blisko, rzadka daleko, zawsze w tym samym kierunku co w świecie (bez pływania wierzchołków przy obrocie głowy)
    void Siatka()
    {
        var r = new List<float> { 0f, .5f }; while (r[^1] < 460f) r.Add(r[^1] + Mathf.Max(.06f, Mathf.Min(r[^1] * .012f, 6f))); const int na = 640; var v = new Vector3[r.Count * (na + 1)]; var t = new List<int>(r.Count * na * 6);
        for (int i = 0; i < r.Count; i++) for (int a = 0; a <= na; a++) v[i * (na + 1) + a] = new Vector3(a / (float)na * 2f * Mathf.PI, r[i], 0f); for (int i = 0; i + 1 < r.Count; i++) for (int a = 0; a < na; a++) { int q = i * (na + 1) + a, w = q + na + 1; t.Add(q); t.Add(w); t.Add(q + 1); t.Add(q + 1); t.Add(w); t.Add(w + 1); }
        siatka = new Mesh { name = "fale", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave }; siatka.vertices = v; siatka.SetTriangles(t, 0, false); siatka.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
    }
    void Rysuj(Camera k)
    {
        Shader.SetGlobalVector("_BraxFaleRect", new Vector4(x0, zLad, 1f / (nx * DX * K), 1f / (ny * DX * K)));
        mat.SetTexture("tS", W); mat.SetTexture("tB", dno); mat.SetTexture("tM", O); mat.SetTexture("tF", F); mat.SetTexture("tD", D); mat.SetTexture("tZ", Z); mat.SetTexture("tP", tPiana); mat.SetTexture("tK", tKleb); mat.SetTexture("tN", tSzum); foreach (var n in new[] { "_SkyPanorama", "_Brzeg" }) mat.SetTexture(n, zrodlo.GetTexture(n)); foreach (var n in new[] { "_SkyRotation", "_SkyExposure" }) mat.SetFloat(n, zrodlo.GetFloat(n)); mat.SetVector("_BrzegRect", zrodlo.GetVector("_BrzegRect"));
        float a = (klatka % 144) / 144f; mat.SetFloat("WG", 1f - Mathf.Abs(2f * a - 1f)); mat.SetFloat("T", czas); mat.SetFloat("_FSuw", suw); mat.SetVector("_FRect", new Vector4(x0, zLad, nx * DX * K, ny * DX * K)); mat.SetFloat("_FPoziom", tlo); var p = k.transform.position; mat.SetVector("_FKam", p); mat.SetFloat("_FDx", DX); mat.SetFloat("_FPx", 2f * Mathf.Tan(k.fieldOfView * .5f * Mathf.Deg2Rad) / k.pixelHeight);
        Graphics.DrawMesh(siatka, Matrix4x4.identity, mat, 0, null, 0, null, ShadowCastingMode.Off, true);
    }
    void OnDestroy() => Sprzataj();
    void Sprzataj()
    {
        Shader.SetGlobalFloat(IdZj, 0f); Shader.SetGlobalVector("_BraxFaleRect", Vector4.zero); foreach (var r in new[] { S, S1, S2, P, M, D, Dn, F, Fn, O, O2, W, Z, dno }) if (r) { r.Release(); Destroy(r); } S = S1 = S2 = P = M = D = Dn = F = Fn = O = O2 = W = Z = dno = null; foreach (var t in new[] { tPiana, tKleb, tSzum, tWir }) if (t) Destroy(t); wiatr?.Release(); wiatr = null; if (mat) Destroy(mat); if (siatka) Destroy(siatka);
    }
}
#endif
