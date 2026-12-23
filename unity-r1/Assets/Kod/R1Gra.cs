using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Start gry: paczka miasta -> pasek -> Brax na ulicy. Sterowanie dotykiem, ustawienia i licznik w jednym miejscu.
public sealed class R1Gra : MonoBehaviour
{
    sealed class Miejsce { public string n; public float x, z, kat; public Miejsce(string n, float x, float z, float k) { this.n = n; this.x = x; this.z = z; kat = k; } }
    // metry z Blendera (x, y), w grze razy K
    static readonly Miejsce[] Miejsca = { new Miejsce("PORTOWA", 6, 17.7f, 90), new Miejsce("STARY RYNEK", -430, 880, 0), new Miejsce("DŁUGA", -306, 716, 90), new Miejsce("MOSTOWA", -392, 948, 0),
        new Miejsce("ŻABKA 38B", 54, 503, 180), new Miejsce("NOVA SUSHI", 39, 506, 180), new Miejsce("BARTODZIEJE", -90, 415, 0), new Miejsce("STADION", -815, 583, 90), new Miejsce("CENTRUM", -300, 20, 270), new Miejsce("WYSPA", 875, 33, 90) };
    [Serializable] sealed class PMat { public int t; public float[] kol; public float alfa, wyc, szor; }
    [Serializable] sealed class POs { public string plik, nazwa; public float x, y, z; }
    [Serializable] sealed class PSpis { public PMat[] materialy; public POs[] postacie; public int[] boki; }
    const float K = 1.294f; enum Etap { Dane, Wczytywanie, Gra } Etap etap = Etap.Dane;
    string info = "", bladDanych; float pasek; R1Paczka paczka; R1Miasto miasto; R1Gracz gracz; Camera kam, ekran; RenderTexture rt; bool menu, miejscaOtw; Vector2 przew; bool kopiuje;
    PSpis ps; readonly Dictionary<int, R1Postac> npc = new Dictionary<int, R1Postac>(); readonly Dictionary<int, Material> pm = new Dictionary<int, Material>(); readonly Dictionary<int, Texture2D> pt = new Dictionary<int, Texture2D>(); int blisko = -1; string kwestia; float kwestiaDo; int krokMowy;
    float fps = 30, najdl; int zjoy = -1, zkam = -1; Vector2 joy0; readonly StringBuilder dz = new StringBuilder(); string ostatniBlad;
    GUIStyle st, stS, stP, stM; float j;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Startuj() { if (FindAnyObjectByType<R1Gra>()) return; var g = new GameObject("R1 gra"); DontDestroyOnLoad(g); g.AddComponent<R1Gra>(); }
    void Awake()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep; Application.logMessageReceived += (t, s, r) => { if (r == LogType.Exception || r == LogType.Error) { ostatniBlad = t; Zapisz("BŁĄD " + t + "\n" + s); } }; Application.lowMemory += () => { Zapisz("mało pamięci: " + (miasto ? miasto.Pamiec >> 20 : 0) + " MB"); if (R1Ustawienia.BudzetMb > 600) R1Ustawienia.BudzetMb = R1Ustawienia.BudzetMb * 3 / 4; };
        var e = new GameObject("Ekran").AddComponent<Camera>(); DontDestroyOnLoad(e.gameObject); e.cullingMask = 0; e.clearFlags = CameraClearFlags.SolidColor; e.backgroundColor = Color.black; e.depth = 10; e.allowHDR = e.allowMSAA = false; ekran = e; e.gameObject.AddComponent<R1Ekran>().gra = this;
        Swiatlo(); R1Ustawienia.Zastosuj(null); string pop = Path.Combine(Application.persistentDataPath, "r1-dziennik.txt"); try { if (File.Exists(pop)) File.Copy(pop, pop + ".poprzedni", true); File.WriteAllText(pop, ""); } catch { }
        Zapisz("start " + Application.version + " " + SystemInfo.deviceModel + " " + SystemInfo.graphicsDeviceName + " RAM " + SystemInfo.systemMemorySize + " ASTC " + SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_6x6) + " tablice " + SystemInfo.supports2DArrayTextures);
        StartCoroutine(Otworz());
    }
    void Zapisz(string t) { try { File.AppendAllText(Path.Combine(Application.persistentDataPath, "r1-dziennik.txt"), Time.realtimeSinceStartup.ToString("F1") + " " + t + "\n"); } catch { } }
    public RenderTexture Obraz => rt;
    static void Swiatlo()
    {
        Shader.SetGlobalVector("_R1Kier", new Vector4(-.45f, .78f, -.42f, 0).normalized); Shader.SetGlobalColor("_R1Slonce", new Color(1.02f, .97f, .88f)); Shader.SetGlobalColor("_R1Niebo", new Color(.50f, .56f, .64f)); Shader.SetGlobalColor("_R1Ziemia", new Color(.27f, .26f, .24f)); Shader.SetGlobalColor("_R1Lampa", Color.black);
    }

    IEnumerator Otworz()
    {
        yield return null; paczka = R1Paczka.Otworz(out bladDanych);
        if (paczka == null || !paczka.Komplet) { etap = Etap.Dane; yield break; }
        etap = Etap.Wczytywanie; info = "nowe miasto"; pasek = .02f; Zapisz("paczka " + paczka.Id); yield return null;
        var m = new GameObject("Nowe Miasto R1").AddComponent<R1Miasto>(); DontDestroyOnLoad(m.gameObject); miasto = m; var it = m.Start1(paczka, (p, t) => { pasek = p; info = t; });
        while (true) { object cur; try { if (!it.MoveNext()) break; cur = it.Current; } catch (Exception e) { bladDanych = "Miasto nie wczytało się: " + e.Message; Zapisz(e.ToString()); Destroy(m.gameObject); miasto = null; etap = Etap.Dane; yield break; } yield return cur; }
        // Brax
        var tx = Resources.Load<Texture2D>("brax_kolor"); var mat = new Material(Shader.Find("R1/Postac")) { mainTexture = tx }; var g = new GameObject("Brax") { layer = 8 }; DontDestroyOnLoad(g);
        var c = g.AddComponent<CharacterController>(); c.height = 2.25f; c.radius = .35f; c.center = new Vector3(0, 1.125f, 0); c.stepOffset = .4f; c.slopeLimit = 50; c.skinWidth = .035f;
        gracz = g.AddComponent<R1Gracz>(); gracz.cialo = c; gracz.postac = R1Postac.Wczytaj(Resources.Load<TextAsset>("Brax").bytes, _ => mat, g.transform); float sk = 2.25f / gracz.postac.Wysokosc; gracz.postac.transform.localScale = Vector3.one * sk; gracz.postac.gameObject.layer = 8; gracz.postac.Graj("Idle_brax", 0);
        kam = new GameObject("Kamera") { tag = "MainCamera" }.AddComponent<Camera>(); DontDestroyOnLoad(kam.gameObject); kam.gameObject.AddComponent<AudioListener>(); kam.fieldOfView = 58; kam.clearFlags = CameraClearFlags.SolidColor; kam.backgroundColor = new Color(.60f, .71f, .82f); gracz.kamera = kam; miasto.gracz = g.transform; R1Ustawienia.Zastosuj(kam); NowyObraz();
        if (paczka.Jest("postacie.json")) ps = JsonUtility.FromJson<PSpis>(Encoding.UTF8.GetString(paczka.Bajty("postacie.json")));
        pasek = .94f; info = "Portowa"; yield return Idz(Miejsca[0]); etap = Etap.Gra; Zapisz("gra, wczytane " + miasto.Wczytane + ", pamięć miasta " + (miasto.Pamiec >> 20) + " MB, postacie " + (ps != null ? ps.postacie.Length : 0)); StartCoroutine(Obsada()); StartCoroutine(Pomiar());
    }
    IEnumerator Pomiar() { while (true) { yield return new WaitForSecondsRealtime(10); var p = gracz.transform.position; Zapisz($"{fps:F0} kl/s najdłuższa {najdl * 1000:F0} ms pamięć {miasto.Pamiec >> 20} MB kawałków {miasto.Wczytane} kolejka {miasto.WKolejce} poz {p.x:F0} {p.y:F0} {p.z:F0} {miasto.Blad}"); najdl = 0; } }

    IEnumerator Idz(Miejsce c)
    {
        var p = new Vector3(c.x * K, 3, c.z * K); gracz.enabled = false; gracz.Przenies(p, c.kat); float t0 = Time.realtimeSinceStartup;
        yield return null; while (!miasto.GruntGotowy && Time.realtimeSinceStartup - t0 < 25) yield return null; yield return new WaitForFixedUpdate();
        for (float r = 0; r < 14; r += 2)
            for (int k = 0; k < (r == 0 ? 1 : 8); k++)
            {
                var q = p + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * r; var h = Physics.RaycastAll(new Vector3(q.x, 90, q.z), Vector3.down, 130, ~(1 << 8), QueryTriggerInteraction.Ignore); Array.Sort(h, (a, b) => a.point.y.CompareTo(b.point.y));
                foreach (var x in h) if (x.point.y > -5 && x.normal.y > .75f && !Physics.CheckCapsule(x.point + Vector3.up * .55f, x.point + Vector3.up * 2.1f, .36f, ~(1 << 8))) { gracz.Przenies(x.point + Vector3.up * .05f, c.kat); gracz.enabled = true; yield break; }
            }
        gracz.enabled = true;
    }

    // --- obsada: ludzie z Blendera, tylko w pobliżu gracza ---
    Material PMatr(int i)
    {
        if (pm.TryGetValue(i, out var m)) return m; var d = ps.materialy[i]; m = new Material(Shader.Find("R1/Postac")) { color = new Color(d.kol[0], d.kol[1], d.kol[2], 1) }; m.SetFloat("_Wyc", d.wyc > 0 ? .45f : 0); m.SetFloat("_Pol", (1 - d.szor) * .5f);
        if (d.t >= 0) { if (!pt.TryGetValue(d.t, out var t)) { int b = ps.boki[d.t]; t = new Texture2D(b, b, TextureFormat.ASTC_6x6, true, false) { anisoLevel = 2 }; t.LoadRawTextureData(paczka.Bajty("pt" + d.t)); t.Apply(false, true); pt[d.t] = t; } m.mainTexture = t; } pm[i] = m; return m;
    }
    IEnumerator Obsada()
    {
        if (ps == null || ps.postacie == null) yield break;
        while (true)
        {
            var g = gracz.transform.position; blisko = -1; float nb = 3.4f;
            for (int i = 0; i < ps.postacie.Length; i++)
            {
                var o = ps.postacie[i]; var p = new Vector3(o.x, o.y, o.z); float d = Vector3.Distance(p, g);
                if (d < 48 && !npc.ContainsKey(i))
                {
                    try { var x = R1Postac.Wczytaj(paczka.Bajty("p" + i), PMatr, miasto.transform); x.transform.position = p; npc[i] = x; }
                    catch (Exception e) { npc[i] = null; Zapisz("postać " + o.nazwa + ": " + e.Message); }
                    yield return null;
                }
                else if (d > 70 && npc.TryGetValue(i, out var y)) { if (y) { Destroy(y.Skora.sharedMesh); Destroy(y.gameObject); } npc.Remove(i); }
                if (d < nb && npc.TryGetValue(i, out var w) && w && w.Mowa != null && !string.IsNullOrEmpty(w.Mowa.powitanie)) { nb = d; blisko = i; }
            }
            yield return new WaitForSecondsRealtime(.25f);
        }
    }

    public void NowyObraz()
    {
        if (!kam) return; float s = R1Ustawienia.Rozdzielczosc / 100f; int w = Mathf.Max(320, Mathf.RoundToInt(Screen.width * s)) & ~1, h = Mathf.Max(180, Mathf.RoundToInt(Screen.height * s)) & ~1; int aa = Mathf.Max(1, R1Ustawienia.Msaa);
        if (rt && rt.width == w && rt.height == h && rt.antiAliasing == aa) return; var stary = rt; rt = new RenderTexture(w, h, 24, RenderTextureFormat.Default) { antiAliasing = aa, filterMode = FilterMode.Bilinear, name = "R1 obraz" }; rt.Create(); kam.targetTexture = rt; if (stary) { stary.Release(); Destroy(stary); }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime; fps = Mathf.Lerp(fps, 1f / Mathf.Max(.001f, dt), .08f); if (dt > najdl) najdl = dt; if (etap != Etap.Gra) return; NowyObraz(); var r = Vector2.zero;
        foreach (var t in Input.touches)
        {
            var p = t.position;
            if (t.phase == TouchPhase.Began) { if (NaGuziku(p)) continue; if (menu || miejscaOtw) continue; if (p.x < Screen.width * .42f && zjoy < 0) { zjoy = t.fingerId; joy0 = p; } else if (zkam < 0) zkam = t.fingerId; }
            if (t.fingerId == zjoy) { r = Vector2.ClampMagnitude((p - joy0) / (Screen.height * .13f), 1); if (t.phase >= TouchPhase.Ended) { zjoy = -1; r = Vector2.zero; } }
            else if (t.fingerId == zkam) { gracz.Obrot(t.deltaPosition * (1080f / Screen.height)); if (t.phase >= TouchPhase.Ended) zkam = -1; }
        }
        if (Input.touchCount == 0) { zjoy = zkam = -1; r = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")); }
        gracz.ruch = menu ? Vector2.zero : r; if (Input.GetKeyDown(KeyCode.Escape)) menu = !menu;
    }
    Rect Guz(int i) { float H = Screen.height, b = H * .15f; switch (i) { case 0: return new Rect(Screen.width - b * 1.35f, H - b * 1.35f, b, b); case 1: return new Rect(Screen.width - b * 2.5f, H - b * 1.15f, b * .85f, b * .85f); case 2: return new Rect(Screen.width - b * 1.2f, H - b * 2.45f, b * .85f, b * .85f); case 3: return new Rect(Screen.width - b * .95f, H * .03f, b * .75f, b * .6f); case 4: return new Rect(Screen.width - b * 2.6f, H * .03f, b * 1.5f, b * .6f); default: return new Rect(Screen.width * .5f - b * 1.4f, H - b * .85f, b * 2.8f, b * .62f); } }
    bool NaGuziku(Vector2 p) { p.y = Screen.height - p.y; for (int i = 0; i < 6; i++) if (Guz(i).Contains(p) && (i < 5 || blisko >= 0)) return true; return false; }

    public void PoWyborze(string s) { kopiuje = false; if (s.StartsWith("BŁĄD:")) { bladDanych = s.Substring(5); return; } if (s.StartsWith("OK")) { bladDanych = null; if (etap == Etap.Dane) StartCoroutine(Otworz()); else info = "Nowa paczka zapisana. Uruchom grę ponownie."; } }
    void Wybierz()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try { kopiuje = true; using (var w = new AndroidJavaClass("com.braxhorn.r1.R1Wybor")) w.CallStatic("otworz", gameObject.name, R1Paczka.Folder); } catch (Exception e) { kopiuje = false; bladDanych = e.Message; }
#endif
    }
    float kPostep, kNast; string Skopiowane()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (Time.realtimeSinceStartup > kNast) { kNast = Time.realtimeSinceStartup + .5f; try { using (var w = new AndroidJavaClass("com.braxhorn.r1.R1Wybor")) { long a = w.GetStatic<long>("skopiowane"), b = w.GetStatic<long>("calosc"); kPostep = b > 0 ? (float)((double)a / b) : 0; } } catch { } }
#endif
        return kPostep > 0 ? "kopiowanie " + Mathf.RoundToInt(kPostep * 100) + " %" : "";
    }

    void Styl()
    {
        j = Screen.height * .045f; if (st != null && st.fontSize == Mathf.RoundToInt(j)) return;
        st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(j), alignment = TextAnchor.MiddleCenter, wordWrap = true }; st.normal.textColor = Color.white; stS = new GUIStyle(st) { fontSize = Mathf.RoundToInt(j * .62f), alignment = TextAnchor.MiddleLeft }; stP = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(j * .78f), fontStyle = FontStyle.Bold, wordWrap = true }; stM = new GUIStyle(st) { fontSize = Mathf.RoundToInt(j * .8f) };
    }
    static void Tlo(Rect r, Color c) { var s = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = s; }

    void OnGUI()
    {
        Styl(); float W = Screen.width, H = Screen.height;
        if (etap == Etap.Dane)
        {
            Tlo(new Rect(0, 0, W, H), new Color(.04f, .05f, .07f)); GUI.Label(new Rect(W * .1f, H * .08f, W * .8f, j * 2), "BRAXHORN — MIASTO R1", st);
            GUI.Label(new Rect(W * .1f, H * .22f, W * .8f, j * 4), paczka != null && !paczka.Komplet ? "Wczytane pliki miasta: " + paczka.Mam + " z " + paczka.Czesci : "Miasto jest w osobnych plikach .paczka.\nPobierz je i wskaż tutaj. Można zaznaczyć wszystkie naraz.", stM);
            if (kopiuje && Skopiowane() != "") { GUI.Label(new Rect(W * .1f, H * .5f, W * .8f, j * 1.6f), Skopiowane(), stM); Tlo(new Rect(W * .2f, H * .62f, W * .6f, j * .5f), new Color(1, 1, 1, .15f)); Tlo(new Rect(W * .2f, H * .62f, W * .6f * kPostep, j * .5f), new Color(.95f, .72f, .16f)); }
            else if (GUI.Button(new Rect(W * .3f, H * .5f, W * .4f, j * 3), "WYBIERZ PLIKI MIASTA", stP)) Wybierz();
            if (!string.IsNullOrEmpty(bladDanych)) GUI.Label(new Rect(W * .1f, H * .76f, W * .8f, j * 3), bladDanych, stM); return;
        }
        if (etap == Etap.Wczytywanie)
        {
            Tlo(new Rect(0, 0, W, H), new Color(.04f, .05f, .07f)); GUI.Label(new Rect(0, H * .36f, W, j * 2), "MIASTO R1", st); Tlo(new Rect(W * .2f, H * .55f, W * .6f, j * .4f), new Color(1, 1, 1, .15f)); Tlo(new Rect(W * .2f, H * .55f, W * .6f * pasek, j * .4f), new Color(.95f, .72f, .16f)); GUI.Label(new Rect(0, H * .62f, W, j * 1.5f), info, stM); return;
        }
        if (R1Ustawienia.Licznik == 1) { string t = $"{fps:F0} KL./S · miasto {miasto.Pamiec >> 20} / {R1Ustawienia.BudzetMb} MB · czyta {miasto.WKolejce}" + (miasto.GruntGotowy ? "" : " · CZEKAM NA ULICĘ") + (miasto.Blad != null ? " · " + miasto.Blad : ""); GUI.Label(new Rect(j, j * .3f, W * .6f, j), t, stS); }
        if (!string.IsNullOrEmpty(ostatniBlad) && R1Ustawienia.Licznik == 1) GUI.Label(new Rect(j, j * 1.2f, W * .6f, j * 2), ostatniBlad, stS);
        if (menu) { Menu(W, H); return; }
        if (miejscaOtw)
        {
            Tlo(new Rect(W * .1f, H * .1f, W * .8f, H * .8f), new Color(0, 0, 0, .82f)); for (int i = 0; i < Miejsca.Length; i++) if (GUI.Button(new Rect(W * (.13f + .25f * (i % 3)), H * (.16f + .17f * (i / 3)), W * .23f, H * .14f), Miejsca[i].n, stP)) { miejscaOtw = false; StartCoroutine(Idz(Miejsca[i])); }
            if (GUI.Button(new Rect(W * .63f, H * .76f, W * .23f, H * .1f), "ZAMKNIJ", stP)) miejscaOtw = false; return;
        }
        if (GUI.Button(Guz(0), "CIOS", stP)) gracz.Akcja("cios"); if (GUI.Button(Guz(1), "KOP", stP)) gracz.Akcja("kop"); if (GUI.Button(Guz(2), "SKOK", stP)) gracz.Akcja("skok"); if (GUI.Button(Guz(3), "≡", stP)) menu = true; if (GUI.Button(Guz(4), "MIEJSCA", stP)) miejscaOtw = true;
        if (zjoy >= 0) { float r = H * .13f; Tlo(new Rect(joy0.x - r, H - joy0.y - 2, r * 2, 4), new Color(1, 1, 1, .35f)); Tlo(new Rect(joy0.x - 2, H - joy0.y - r, 4, r * 2), new Color(1, 1, 1, .35f)); var p = joy0 + gracz.ruch * r; Tlo(new Rect(p.x - r * .2f, H - p.y - r * .2f, r * .4f, r * .4f), new Color(1, 1, 1, .7f)); }
        if (blisko >= 0 && npc.TryGetValue(blisko, out var o) && o)
        {
            if (GUI.Button(Guz(5), "POGADAJ" + (string.IsNullOrEmpty(o.Mowa.imie) ? "" : " · " + o.Mowa.imie), stP)) { var l = new[] { o.Mowa.powitanie, "Brax: " + o.Mowa.klient, o.Mowa.odpowiedz }; kwestia = l[krokMowy++ % 3]; if (krokMowy % 3 == 2 && string.IsNullOrEmpty(o.Mowa.klient)) krokMowy++; kwestiaDo = Time.time + 5; }
        }
        if (Time.time < kwestiaDo && !string.IsNullOrEmpty(kwestia)) { var r = new Rect(W * .2f, H * .66f, W * .6f, j * 2.4f); Tlo(r, new Color(0, 0, 0, .7f)); GUI.Label(r, kwestia, stM); }
    }

    int Suwak(ref float y, string n, int v, int a, int b, int krok, string jedn, float W) { GUI.Label(new Rect(W * .08f, y, W * .3f, j * 1.2f), n + ": " + v + jedn, stS); float x = GUI.HorizontalSlider(new Rect(W * .4f, y + j * .35f, W * .44f, j), v, a, b); y += j * 1.45f; return Mathf.RoundToInt(x / krok) * krok; }
    void Menu(float W, float H)
    {
        Tlo(new Rect(W * .04f, H * .03f, W * .92f, H * .94f), new Color(.02f, .03f, .05f, .93f)); GUI.Label(new Rect(W * .08f, H * .05f, W * .5f, j * 1.3f), "USTAWIENIA — działają od razu", stS); GUI.skin.horizontalSlider.fixedHeight = j * .5f; GUI.skin.horizontalSliderThumb.fixedHeight = GUI.skin.horizontalSliderThumb.fixedWidth = j * .9f; float y = H * .14f;
        int z = Suwak(ref y, "Zasięg pełnych budynków", R1Ustawienia.Zasieg, 60, 420, 10, " m", W), w = Suwak(ref y, "Zasięg wnętrz", R1Ustawienia.ZasiegWnetrz, 12, 90, 2, " m", W), r = Suwak(ref y, "Rozdzielczość", R1Ustawienia.Rozdzielczosc, 40, 100, 5, " %", W), b = Suwak(ref y, "Pamięć na miasto", R1Ustawienia.BudzetMb, 400, 4000, 100, " MB", W), c = Suwak(ref y, "Czułość kamery", R1Ustawienia.Czulosc, 30, 250, 10, " %", W), d = Suwak(ref y, "Dźwięk", R1Ustawienia.Dzwiek, 0, 100, 5, " %", W);
        if (z != R1Ustawienia.Zasieg) R1Ustawienia.Zasieg = z; if (w != R1Ustawienia.ZasiegWnetrz) R1Ustawienia.ZasiegWnetrz = w; if (r != R1Ustawienia.Rozdzielczosc) R1Ustawienia.Rozdzielczosc = r; if (b != R1Ustawienia.BudzetMb) R1Ustawienia.BudzetMb = b; if (c != R1Ustawienia.Czulosc) R1Ustawienia.Czulosc = c; if (d != R1Ustawienia.Dzwiek) { R1Ustawienia.Dzwiek = d; AudioListener.volume = d / 100f; }
        float x = W * .08f, sz = W * .2f, hh = j * 1.9f; y += j * .3f;
        if (GUI.Button(new Rect(x, y, sz, hh), "KLATKI: " + R1Ustawienia.Klatki, stP)) { R1Ustawienia.Klatki = R1Ustawienia.Klatki == 30 ? 45 : R1Ustawienia.Klatki == 45 ? 60 : 30; R1Ustawienia.Zastosuj(kam); }
        if (GUI.Button(new Rect(x + sz * 1.05f, y, sz, hh), "WYGŁADZANIE: " + (R1Ustawienia.Msaa == 0 ? "NIE" : R1Ustawienia.Msaa + "×"), stP)) { R1Ustawienia.Msaa = R1Ustawienia.Msaa == 0 ? 2 : R1Ustawienia.Msaa == 2 ? 4 : 0; R1Ustawienia.Zastosuj(kam); }
        if (GUI.Button(new Rect(x + sz * 2.1f, y, sz, hh), "TEKSTURY: " + (R1Ustawienia.Tekstury == 0 ? "PEŁNE" : "POŁOWA") + " (od startu)", stP)) R1Ustawienia.Tekstury = 1 - R1Ustawienia.Tekstury;
        if (GUI.Button(new Rect(x + sz * 3.15f, y, sz, hh), "LICZNIK: " + (R1Ustawienia.Licznik == 1 ? "TAK" : "NIE"), stP)) R1Ustawienia.Licznik = 1 - R1Ustawienia.Licznik; y += hh + j * .3f;
        if (GUI.Button(new Rect(x, y, sz, hh), "NOWE PLIKI MIASTA", stP)) Wybierz(); if (GUI.Button(new Rect(x + sz * 1.05f, y, sz, hh), "USTAWIENIA FABRYCZNE", stP)) { R1Ustawienia.Domyslne(); R1Ustawienia.Zastosuj(kam); }
        if (GUI.Button(new Rect(x + sz * 2.1f, y, sz, hh), "NA PORTOWĄ", stP)) { menu = false; StartCoroutine(Idz(Miejsca[0])); } if (GUI.Button(new Rect(x + sz * 3.15f, y, sz, hh), "WRÓĆ DO GRY", stP)) menu = false;
        GUI.Label(new Rect(x, H * .885f, W * .8f, j), "miasto " + miasto.spis.id + " · gra " + Application.version + " · " + SystemInfo.deviceModel + (kopiuje ? " · " + Skopiowane() : ""), stS);
    }
}

public sealed class R1Ekran : MonoBehaviour { public R1Gra gra; void OnPostRender() { if (gra && gra.Obraz) Graphics.Blit(gra.Obraz, (RenderTexture)null); } }
