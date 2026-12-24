// Aparat do zdjęć gotowej gry (tylko na maszynie próbnej, nigdy w wydaniu): dochodzi do kopii gry jako osobna biblioteka, przenosi gracza w miejsca z listy,
// czeka, aż wczyta się dzielnica, i zapisuje obraz z kamery gry.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.SceneManagement;
public static class BraxAparat
{
    const float K = 2.33f / 1.8f; static string kat; static float t0 = -1f, faza0; static int etap, nr, klatek; static BraxGymPlayer g; static Camera cam; static readonly List<Zdj> lista = new List<Zdj>(); static bool wlaczony; static float ostatni;
    sealed class Zdj { public string n; public Vector3 gracz; public Func<(Vector3, Vector3)?> kadr; public bool interfejs, wysoka; public float yaw; }
    static Vector3 M(float x, float y, float z) => new Vector3(x, y, z) * K;
    static void L(string s) { Debug.Log("BRAX_APARAT " + s); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Wlacz()
    {
        kat = Environment.GetEnvironmentVariable("BRAX_APARAT_DIR"); if (string.IsNullOrEmpty(kat) || wlaczony) return; wlaczony = true; Directory.CreateDirectory(kat);
        var o = new GameObject("Aparat"); UnityEngine.Object.DontDestroyOnLoad(o); o.AddComponent<BraxAparatKlatki>(); L("włączony " + (o.GetComponent<BraxAparatKlatki>() ? "z klatkami" : "BEZ klatek"));
    }

    internal static void Klatka() { try { Krok(); } catch (Exception e) { L("BŁĄD etap " + etap + " zdjęcie " + nr + ": " + e); if (etap == 3) Dalej(); else if (Time.realtimeSinceStartup > 1500f) Application.Quit(3); } }

    // lampa w kandelach w wydanej grze = usterka (BraxWindowsLampy ma ją poprawić przy pakowaniu)
    static int scen; static void Lampy()
    {
        if (SceneManager.sceneCount == scen) return; scen = SceneManager.sceneCount;
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { if (l.type == LightType.Directional || l.intensity < 100f && l.range < 1000f) continue; string s = l.name; for (var q = l.transform.parent; q; q = q.parent) s = q.name + "/" + s; L("LAMPA OLBRZYM " + l.gameObject.scene.name + " " + s + " " + (l.transform.position / K).ToString("F0") + " moc " + l.intensity.ToString("F0")); }
    }

    static void Krok()
    {
        Lampy();
        float t = Time.realtimeSinceStartup; klatek++; if (t - ostatni > 20f) { ostatni = t; L("czas " + t.ToString("F0") + " klatka " + klatek + " etap " + etap + " scena " + SceneManager.GetActiveScene().name + " dzielnice " + BraxChampionsObszary.Wczytane + "/" + BraxChampionsObszary.Razem + " wczytuje " + BraxChampionsObszary.Laduje); }
        if (etap == 0)      // ekran startowy: START, gdy nikt nie wcisnął
        {
            var s = UnityEngine.Object.FindAnyObjectByType<BraxStart>(); if (s && t > 25f) { var f = typeof(BraxStart).GetField("ekranStartowy", BindingFlags.NonPublic | BindingFlags.Instance); if ((bool)f.GetValue(s)) { f.SetValue(s, false); L("START"); } }
            g = UnityEngine.Object.FindAnyObjectByType<BraxGymPlayer>(); if (g && g.view && g.isActiveAndEnabled) { if (t0 < 0f) { t0 = t; klatek = 0; } if (t - t0 > 45f && klatek > 12 && BraxChampionsObszary.Laduje == 0) { cam = g.view; Lista(); etap = 1; faza0 = t; Ekran("00-po-wejsciu"); L("miasto gotowe po " + t.ToString("F0") + " s, zdjęć " + lista.Count); } }
            return;
        }
        if (etap == 1) { if (t - faza0 < 6f) return; Poludnie(); nr = -1; Dalej(); return; }
        if (etap == 2)      // gracz przeniesiony, dzielnica się wczytuje
        {
            float ile = t - faza0; if (ile < 9f || klatek < 8 || (!(BraxChampionsObszary.Spokoj && BraxChampionsObszary.Laduje == 0) && ile < 150f)) return; etap = 3; faza0 = t; klatek = 0;
            var z = lista[nr]; if (!z.interfejs) { g.enabled = false; Kamery(false); }
            return;
        }
        if (etap == 3)
        {
            var z = lista[nr]; if (z.interfejs) { if (klatek < 4) return; Ekran(z.n); L("zdjęcie " + z.n + " (ekran gry)"); etap = 4; klatek = 0; return; }
            var k = z.kadr(); if (k == null) { L("bez kadru " + z.n); Dalej(); return; } cam.transform.position = k.Value.Item1; cam.transform.LookAt(k.Value.Item2); if (klatek < 5) return; Obraz(z.n); Dalej(); return;
        }
        if (etap == 4 && klatek > 4) Dalej();
    }

    static void Poludnie() { var n = UnityEngine.Object.FindAnyObjectByType<BraxChampionsNiebo>(); if (n) typeof(BraxChampionsNiebo).GetField("czas", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(n, 1500.0); }

    // ---- BADANIE JASNOŚCI: skąd bierze się biały obraz (24.12.2026) ----
    static IEnumerator<bool> badanie; static string C(Color c) => c.r.ToString("G3") + "/" + c.g.ToString("G3") + "/" + c.b.ToString("G3");
    // obraz prosto z kamery (bez napisów); jasność liczę już poza grą, bo wydana gra nie ma funkcji czytania pojedynczych punktów
    static int pomiar; static void Pomiar(string co)
    {
        const int W = 480, H = 270; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var st = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = st; var a = RenderTexture.active; RenderTexture.active = rt;
        var x = new Texture2D(W, H, TextureFormat.RGB24, false); x.ReadPixels(new Rect(0, 0, W, H), 0, 0, false); x.Apply(); RenderTexture.active = a; string n = "b" + (pomiar++).ToString("00") + "-" + co.Replace(' ', '-'); File.WriteAllBytes(Path.Combine(kat, n + ".jpg"), x.EncodeToJPG(90)); UnityEngine.Object.Destroy(x); rt.Release(); UnityEngine.Object.Destroy(rt); L("POMIAR " + n);
    }
    static string V(Vector4 v) => v.x.ToString("G3") + "," + v.y.ToString("G3") + "," + v.z.ToString("G3") + "," + v.w.ToString("G3");
    static IEnumerator<bool> Badanie()
    {
        foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) L("KAMERA " + c.name + " włączona " + c.isActiveAndEnabled + " cel " + (c.targetTexture ? c.targetTexture.name : "ekran") + " skrypty " + string.Join(",", c.GetComponents<MonoBehaviour>().Select(m => m.GetType().Name + (m.enabled ? "" : "-"))));
        var sl = RenderSettings.sun; L("SŁOŃCE " + (sl ? sl.name + " moc " + sl.intensity.ToString("G4") + " barwa " + C(sl.color) + " kierunek " + sl.transform.forward.ToString("F2") : "brak") + " OTOCZENIE niebo " + C(RenderSettings.ambientSkyColor) + " horyzont " + C(RenderSettings.ambientEquatorColor) + " grunt " + C(RenderSettings.ambientGroundColor) + " mgła " + RenderSettings.fog + " " + C(RenderSettings.fogColor));
        var lampy = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(q => q.isActiveAndEnabled).OrderBy(q => (q.transform.position - g.transform.position).sqrMagnitude).ToArray(); L("LAMPY włączone " + lampy.Length);
        foreach (var q in lampy.Take(14)) L("LAMPA " + q.name + " " + q.type+ " moc " + q.intensity.ToString("G4") + " zasięg " + q.range.ToString("G4") + " barwa " + C(q.color) + " odległość " + ((q.transform.position - g.transform.position).magnitude / K).ToString("F1") + " m");
        yield return true;
        var kol = cam.GetComponent<BraxClaudeKolor>(); if (kol) L("KOLOR kadru: nasycenie " + kol.nasycenie + " kontrast " + kol.kontrast + " shader " + (kol.shader ? kol.shader.name + " " + kol.shader.isSupported : "brak"));
        Pomiar("jak w grze"); yield return true; if (kol) kol.enabled = false; Pomiar("bez koloru kadru"); yield return true;
        var zgaszone = lampy.Where(q => q && q != sl).ToArray(); foreach (var q in zgaszone) if (q) q.enabled = false; Pomiar("bez lamp"); yield return true; if (sl) sl.enabled = false; Pomiar("bez lamp i słońca"); yield return true;
        var (a1, a2, a3) = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor); RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = RenderSettings.ambientGroundColor = Color.black; Pomiar("bez lamp słońca i otoczenia"); yield return true;
        RenderSettings.ambientSkyColor = a1; RenderSettings.ambientEquatorColor = a2; RenderSettings.ambientGroundColor = a3; if (sl) sl.enabled = true; foreach (var q in zgaszone) if (q) q.enabled = true; bool fog = RenderSettings.fog; RenderSettings.fog = false; Pomiar("bez mgły"); yield return true; RenderSettings.fog = fog;
        // z czego jest to, na co patrzy kamera
        var widziane = new List<Renderer>(); foreach (var (px, py) in new[] { (.5f, .08f), (.2f, .2f), (.5f, .3f), (.3f, .75f), (.75f, .85f) })
        {
            var r = cam.ScreenPointToRay(new Vector3(px * cam.pixelRect.width, py * cam.pixelRect.height, 0f)); Renderer naj = null; float d = 1e9f; foreach (var q in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (q.isVisible && q.bounds.IntersectRay(r, out float dd) && dd > 0f && dd < d && q.bounds.size.magnitude < 400f) { d = dd; naj = q; }
            if (naj && !widziane.Contains(naj)) widziane.Add(naj);
        }
        foreach (var r in widziane.Take(4)) { Opisz(r); yield return true; }
        // jeden składnik na raz, na wszystkich widocznych materiałach miasta
        var mats = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(q => q.isVisible).SelectMany(q => q.sharedMaterials).Where(m => m).Distinct().ToArray(); L("MATERIAŁY widoczne " + mats.Length + ": " + string.Join(", ", mats.Select(m => m.shader.name).Distinct().Select(q => q + " " + mats.Count(m => m.shader.name == q))));
        void F(string n, float w, string co) { int id = Shader.PropertyToID(n); var st = mats.Where(m => m.HasProperty(id)).Select(m => (m, m.GetFloat(id))).ToArray(); foreach (var (m, _) in st) m.SetFloat(id, w); Pomiar(co); foreach (var (m, q) in st) m.SetFloat(id, q); }
        void T(string n, Texture w, string co) { int id = Shader.PropertyToID(n); var st = mats.Where(m => m.HasProperty(id)).Select(m => (m, m.GetTexture(id))).ToArray(); foreach (var (m, _) in st) m.SetTexture(id, w); Pomiar(co); foreach (var (m, q) in st) m.SetTexture(id, q); }
        F("_SunIntensity", 0f, "słońce miasta 0"); yield return true; F("_AmbientIntensity", 0f, "niebo miasta 0"); yield return true; F("_ReflectionStrength", 0f, "odbicia 0"); yield return true; F("_VertexTint", 0f, "bez barwy wierzchołków"); yield return true; F("_BumpScale", 0f, "bez wypukłości"); yield return true;
        T("_MainTex", Texture2D.whiteTexture, "barwa biała"); yield return true; T("_ARM", Texture2D.whiteTexture, "chropowatość 1"); yield return true;
        var idS = Shader.PropertyToID("_ChampionsSwiatlo"); Shader.SetGlobalVector(idS, Vector4.zero); Pomiar("bez mnożnika światła"); var cs = UnityEngine.Object.FindAnyObjectByType<BraxChampionsSwiatlo>(); if (cs) { Shader.SetGlobalVector(idS, new Vector4(cs.slonce, cs.otoczenie, 0f, 0f)); L("MNOŻNIK światła " + cs.slonce + " " + cs.otoczenie); } yield return true;
        Shader.SetGlobalVector(Shader.PropertyToID("_MM127Slonce"), Vector4.zero); Pomiar("bez zegara"); yield return true;
        if (kol) kol.enabled = true; L("BADANIE gotowe");
    }
    static void Opisz(Renderer r)
    {
        var f = r.GetComponent<MeshFilter>(); var s = f ? f.sharedMesh : null; L("OBIEKT " + r.name + " siatka " + (s ? s.name + " wierzchołków " + s.vertexCount + " czytelna " + s.isReadable : "brak"));
        foreach (var m in r.sharedMaterials.Where(m => m).Take(2))
        {
            string o = "  materiał " + m.name + " shader " + m.shader.name + " słowa " + string.Join(" ", m.shaderKeywords); foreach (var n in new[] { "_SunIntensity", "_AmbientIntensity", "_ReflectionStrength", "_Roughness", "_Metallic", "_VertexTint", "_NormalEncoding", "_BumpScale", "_UseARMForAO", "_OcclusionStrength" }) if (m.HasProperty(n)) o += " " + n + "=" + m.GetFloat(n).ToString("G3");
            foreach (var n in new[] { "_Color", "_EmissionColor", "_SunColor", "_SkyColor", "_GroundColor", "_MainTex_ST", "_BumpMap_ST" }) if (m.HasProperty(n)) o += " " + n + "=" + V(m.GetVector(n));
            foreach (var n in new[] { "_MainTex", "_BumpMap", "_ARM", "_OcclusionMap", "_EmissionMap" }) if (m.HasProperty(n)) { var t = m.GetTexture(n) as Texture2D; o += " " + n + "=" + (t ? t.name + " " + t.width + "x" + t.height + " mip " + t.mipmapCount : "brak"); } L(o);
        }
    }

    static readonly List<Behaviour> wylaczone = new List<Behaviour>();
    static void Kamery(bool on) { if (on) { foreach (var b in wylaczone) if (b) b.enabled = true; wylaczone.Clear(); return; } foreach (var b in cam.GetComponents<MonoBehaviour>()) if (b.enabled && b.GetType().Name == "BraxClaudeKamera") { b.enabled = false; wylaczone.Add(b); } }

    static void Dalej()
    {
        g.enabled = true; Kamery(true); nr++; klatek = 0; faza0 = Time.realtimeSinceStartup; if (nr >= lista.Count) { etap = 9; L("KONIEC"); File.WriteAllText(Path.Combine(kat, "koniec.txt"), "ok"); Application.Quit(0); return; }
        var z = lista[nr]; if (z.wysoka && BraxGrafika.Aktualny != BraxGrafika.Tryb.Wysoka) { BraxGrafika.Ustaw(BraxGrafika.Tryb.Wysoka); L("grafika WYSOKA"); } var p = z.gracz; if (Physics.Raycast(p + Vector3.up * 2.2f * K, Vector3.down, out var h, 12f * K, ~0, QueryTriggerInteraction.Ignore)) p = h.point + Vector3.up * .05f; g.TravelTo(p, z.yaw); etap = 2; L("miejsce " + z.n + " " + (p / K).ToString("F1"));
    }

    // cały ekran gracza (z napisami gry) czytany na końcu klatki
    static string ekran; static void Ekran(string n) { ekran = n; }
    internal static void KoniecKlatki()
    {
        if (ekran == null) return; string n = ekran; ekran = null; int W = Screen.width, H = Screen.height; var x = new Texture2D(W, H, TextureFormat.RGB24, false); RenderTexture.active = null; x.ReadPixels(new Rect(0, 0, W, H), 0, 0, false); x.Apply();
        File.WriteAllBytes(Path.Combine(kat, n + ".jpg"), x.EncodeToJPG(88)); UnityEngine.Object.Destroy(x); L("ekran " + n);
    }

    static void Obraz(string n)
    {
        const int W = 1600, H = 900; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 2 }; var st = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = st; var a = RenderTexture.active; RenderTexture.active = rt;
        var x = new Texture2D(W, H, TextureFormat.RGB24, false); x.ReadPixels(new Rect(0, 0, W, H), 0, 0, false); x.Apply(); RenderTexture.active = a; File.WriteAllBytes(Path.Combine(kat, n + ".jpg"), x.EncodeToJPG(88)); UnityEngine.Object.Destroy(x); rt.Release(); UnityEngine.Object.Destroy(rt); L("zdjęcie " + n + " z " + (cam.transform.position / K).ToString("F1"));
    }

    // ---- kadry ----
    static float Wolne(Vector3 a, Vector3 k, float max) => Physics.Raycast(a, k, out var h, max, ~0, QueryTriggerInteraction.Ignore) ? h.distance : max;
    static float Ziemia(float x, float z, float od) => Physics.Raycast(M(x, od, z), Vector3.down, out var h, (od + 8f) * K, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : .16f * K;
    // z zewnątrz: z tej strony, z której budynek widać najlepiej
    static Func<(Vector3, Vector3)?> Zewn(float x0, float z0, float x1, float z1, float wys, int ktory = 0) => () =>
    {
        float cx = (x0 + x1) * .5f, cz = (z0 + z1) * .5f, r = Mathf.Max(x1 - x0, z1 - z0) * .5f; var l = new List<(float, Vector3)>(); var cel = M(cx, wys * .45f, cz);
        for (int i = 0; i < 24; i++) foreach (float d in new[] { r * 1.35f + 14f, r * 1.1f + 9f }) foreach (float h in new[] { 2.2f, 7f })
        {
            float a = i * 15f * .0174532925f, x = cx + Mathf.Sin(a) * d, z = cz + Mathf.Cos(a) * d; float y = Ziemia(x, z, 1.8f); var p = new Vector3(x * K, y + h * K, z * K); if (Physics.CheckSphere(p, .8f * K, ~0, QueryTriggerInteraction.Ignore)) continue; float ok = 0f; int n = 0;
            foreach (float u in new[] { -.8f, -.4f, 0f, .4f, .8f }) foreach (float v in new[] { .2f, .6f }) { var c = new Vector3(cx * K, y + wys * v * K, cz * K) + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.right * u * r * .7f * K; var dir = c - p; float w = Wolne(p, dir.normalized, dir.magnitude); ok += Mathf.Clamp01(w / (dir.magnitude - r * K * 1.05f)); n++; }
            l.Add((ok / n + (h < 3f ? .06f : 0f), p));
        }
        if (l.Count == 0) return null; var s = l.OrderByDescending(q => q.Item1).ToList(); var w1 = s[0]; if (ktory == 1) { var in2 = s.FirstOrDefault(q => Vector3.Angle(q.Item2 - cel, w1.Item2 - cel) > 70f && q.Item1 > .6f); if (in2.Item1 > 0f) w1 = in2; } return (w1.Item2, cel);
    };
    // w środku: punkt i kierunek z najdłuższym widokiem
    static Func<(Vector3, Vector3)?> Wnetrze(float x0, float z0, float x1, float z1, int ktory = 0) => () =>
    {
        var l = new List<(float, Vector3, Vector3)>(); float y0 = g.transform.position.y; for (int i = 1; i < 10; i++) for (int j = 1; j < 7; j++)
        {
            var p = new Vector3(Mathf.Lerp(x0, x1, i / 10f) * K, y0 + 2.1f * K, Mathf.Lerp(z0, z1, j / 7f) * K); if (Physics.CheckSphere(p, .45f * K, ~0, QueryTriggerInteraction.Ignore) || Wolne(p, Vector3.down, 4f * K) > 3.6f * K) continue;
            for (int a = 0; a < 24; a++) { float s = 0f, mn = 99f; for (int q = -3; q <= 3; q++) { float w = Wolne(p, Quaternion.Euler(6f, a * 15f + q * 8f, 0f) * Vector3.forward, 26f * K) / K; s += w; mn = Mathf.Min(mn, w); } l.Add((s / 7f + mn * .7f, p, p + Quaternion.Euler(5f, a * 15f, 0f) * Vector3.forward * 10f * K)); }
        }
        if (l.Count == 0) return null; var o = l.OrderByDescending(q => q.Item1).ToList(); var w1 = o[0]; for (int k = 0; k < ktory; k++) { var n = o.FirstOrDefault(q => (q.Item2 - w1.Item2).magnitude > 9f * K && Vector3.Angle(q.Item3 - q.Item2, w1.Item3 - w1.Item2) > 60f); if (n.Item1 > 0f) w1 = n; } return (w1.Item2, w1.Item3);
    };
    static Func<(Vector3, Vector3)?> Stale(Vector3 a, Vector3 b) => () => (a, b);

    // z bliska, od przodu: czy postacie właściciela mają swoje tekstury
    static Func<(Vector3, Vector3)?> Postac(int ktora) => () =>
    {
        var l = UnityEngine.Object.FindObjectsByType<BraxOsoba>(FindObjectsSortMode.None).Where(o => o.gameObject.activeInHierarchy && o.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.enabled)).OrderBy(o => (o.transform.position - g.transform.position).sqrMagnitude).ToList();
        if (l.Count <= ktora) return null; var o1 = l[ktora]; var b = o1.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.enabled).bounds; var cel = b.center + Vector3.up * .25f * K; L("postać " + o1.name + " " + ((o1.transform.position - g.transform.position).magnitude / K).ToString("F0") + " m, materiały " + string.Join(",", o1.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.enabled).sharedMaterials.Where(m => m).Select(m => m.name + (m.mainTexture ? "" : " BEZ TEKSTURY"))));
        var naj = cel + o1.transform.forward * 2.3f * K + Vector3.up * .15f * K; float bw = -1f; for (int a = -3; a <= 3; a++) { var k = Quaternion.Euler(0f, a * 20f, 0f) * o1.transform.forward; float w = Wolne(cel + k * .5f * K, k, 1.9f * K) - Mathf.Abs(a) * .02f; if (w > bw) { bw = w; naj = cel + k * 2.3f * K + Vector3.up * .15f * K; } } return (naj, cel);
    };

    static void Lista()
    {
        void D(string n, Vector3 gracz, Func<(Vector3, Vector3)?> k, float yaw = 180f) => lista.Add(new Zdj { n = n, gracz = gracz, kadr = k, yaw = yaw }); void E(string n, Vector3 gracz, float yaw) => lista.Add(new Zdj { n = n, gracz = gracz, interfejs = true, yaw = yaw });
        // kasyno T11: środek działki 495, 465; sala x ±37,8, z od -27,8 do 27,6, posadzka .215
        Vector3 C(float x, float y, float z) => M(495f + x, y, 465f + z); var ks = C(0f, .4f, -14f);
        E("01-kasyno-gra", ks, 180f); D("02-kasyno-sala", ks, Stale(C(-1f, 3f, -19.5f), C(0f, 1.3f, 14f))); D("03-kasyno-stoly", ks, Stale(C(-30f, 3.2f, -17f), C(8f, .8f, 10f))); D("04-kasyno-z-konca", ks, Stale(C(18f, 3f, 17f), C(-14f, 1f, -10f))); D("05-kasyno-automat", ks, Wnetrze(462f, 442f, 528f, 488f)); D("06-kasyno-automat-2", ks, Wnetrze(462f, 442f, 528f, 488f, 1));
        for (int i = 0; i < 3; i++) D("5" + i + "-postac-kasyno", ks, Postac(i));
        // promenada
        var pr = M(560f, .4f, -136f); E("10-promenada-gra", pr, 90f); D("11-promenada", pr, Stale(M(520f, 2.1f, -139f), M(620f, 1.4f, -130f))); D("12-promenada-morze", pr, Stale(M(545f, 4.5f, -127f), M(590f, -.5f, -215f))); D("13-promenada-sklepy", M(320f, .4f, -136f), Stale(M(275f, 2.1f, -141f), M(345f, 2f, -122f))); D("14-promenada-port", M(850f, .4f, -138f), Stale(M(800f, 3f, -141f), M(900f, 1.5f, -128f)));
        for (int i = 0; i < 4; i++) D("5" + (3 + i) + "-postac-promenada", pr, Postac(i));
        // nowe w tej wersji: Centrum Fitness V5, restauracja Marina, samolot
        var fi = M(1030f, .5f, 380f); D("20-fitness-z-zewnatrz", fi, Zewn(990f, 364f, 1070f, 397f, 10f)); D("21-fitness-z-drugiej-strony", fi, Zewn(990f, 364f, 1070f, 397f, 10f, 1)); D("22-fitness-srodek", fi, Wnetrze(992f, 365f, 1068f, 396f)); D("23-fitness-srodek-2", fi, Wnetrze(992f, 365f, 1068f, 396f, 1)); D("24-fitness-srodek-3", fi, Wnetrze(992f, 365f, 1068f, 396f, 2)); E("25-fitness-gra", fi, 90f);
        Vector3 R(float x, float y, float z) => M(862f + x, y + .2f, -104f + z); var re = R(-4f, .3f, -2f); D("30-marina-taras", re, Stale(R(-22f, 5f, -30f), R(2f, 3f, 0f))); D("31-marina-sala", re, Stale(R(-4.2f, 1.9f, -3.4f), R(-12f, 1.2f, .6f))); D("32-marina-sala-2", re, Wnetrze(840f, -110f, 884f, -96f)); D("33-marina-sala-3", re, Wnetrze(840f, -110f, 884f, -96f, 1)); D("34-marina-z-zewnatrz", re, Zewn(838f, -117f, 886f, -94f, 7f)); E("35-marina-gra", re, 90f);
        D("40-samolot", pr, () => { var s = UnityEngine.Object.FindAnyObjectByType<BraxSamolot>(); if (!s || !s.samolot) return null; var p = s.samolot.position; return (p + s.samolot.right * 26f * K * .6f - s.samolot.forward * 24f * K * .6f - Vector3.up * 9f * K * .6f, p - s.samolot.forward * 16f * K * .6f); });
        // do kontroli wydania wystarczą po jednym z każdego miejsca; na końcu te same na WYSOKIEJ
        var zostaje = new[] { "02", "10", "12", "25", "31", "40" }; lista.RemoveAll(q => !zostaje.Contains(q.n.Substring(0, 2))); int ile = lista.Count;
        for (int i = 0; i < ile; i++) { var q = lista[i]; if (!q.n.StartsWith("40")) lista.Add(new Zdj { n = "9" + q.n + "-wysoka", gracz = q.gracz, kadr = q.kadr, interfejs = q.interfejs, yaw = q.yaw, wysoka = true }); }
    }
}
public sealed class BraxAparatKlatki : MonoBehaviour
{
    void Update() { BraxAparat.Klatka(); }
    System.Collections.IEnumerator Start() { var k = new WaitForEndOfFrame(); while (true) { yield return k; BraxAparat.KoniecKlatki(); } }
}
