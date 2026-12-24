// Aparat do zdjęć gotowej gry (tylko na maszynie próbnej, nigdy w wydaniu): dochodzi do kopii gry jako osobna biblioteka, przenosi gracza w miejsca z listy,
// czeka, aż wczyta się dzielnica, i zapisuje obraz z kamery gry.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.SceneManagement;
public static class BraxAparat
{
    const float K = 2.33f / 1.8f; static string kat; static float t0 = -1f, faza0; static int etap, nr, klatek; static BraxGymPlayer g; static Camera cam; static readonly List<Zdj> lista = new List<Zdj>(); static bool wlaczony; static float ostatni;
    sealed class Zdj { public string n; public Vector3 gracz; public Func<(Vector3, Vector3)?> kadr; public bool interfejs; public float yaw; }
    static Vector3 M(float x, float y, float z) => new Vector3(x, y, z) * K;
    static void L(string s) { Debug.Log("BRAX_APARAT " + s); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Wlacz()
    {
        kat = Environment.GetEnvironmentVariable("BRAX_APARAT_DIR"); if (string.IsNullOrEmpty(kat) || wlaczony) return; wlaczony = true; Directory.CreateDirectory(kat);
        var o = new GameObject("Aparat"); UnityEngine.Object.DontDestroyOnLoad(o); o.AddComponent<BraxAparatKlatki>(); L("włączony " + (o.GetComponent<BraxAparatKlatki>() ? "z klatkami" : "BEZ klatek"));
    }

    internal static void Klatka() { try { Krok(); } catch (Exception e) { L("BŁĄD etap " + etap + " zdjęcie " + nr + ": " + e); if (etap == 3) Dalej(); else if (Time.realtimeSinceStartup > 1500f) Application.Quit(3); } }

    static void Krok()
    {
        float t = Time.realtimeSinceStartup; klatek++; if (t - ostatni > 20f) { ostatni = t; L("czas " + t.ToString("F0") + " klatka " + klatek + " etap " + etap + " scena " + SceneManager.GetActiveScene().name + " dzielnice " + BraxChampionsObszary.Wczytane + "/" + BraxChampionsObszary.Razem + " wczytuje " + BraxChampionsObszary.Laduje); }
        if (etap == 0)      // ekran startowy: START, gdy nikt nie wcisnął
        {
            var s = UnityEngine.Object.FindAnyObjectByType<BraxStart>(); if (s && t > 25f) { var f = typeof(BraxStart).GetField("ekranStartowy", BindingFlags.NonPublic | BindingFlags.Instance); if ((bool)f.GetValue(s)) { f.SetValue(s, false); L("START"); } }
            g = UnityEngine.Object.FindAnyObjectByType<BraxGymPlayer>(); if (g && g.view && g.isActiveAndEnabled) { if (t0 < 0f) { t0 = t; klatek = 0; } if (t - t0 > 45f && klatek > 12 && BraxChampionsObszary.Laduje == 0) { cam = g.view; Lista(); etap = 1; faza0 = t; Ekran("00-po-wejsciu"); L("miasto gotowe po " + t.ToString("F0") + " s, zdjęć " + lista.Count); } }
            return;
        }
        if (etap == 1) { if (t - faza0 < 6f) return; try { BraxGrafika.Ustaw(BraxGrafika.Tryb.Wysoka); } catch (Exception e) { L("grafika: " + e.Message); } nr = -1; Dalej(); return; }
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

    static readonly List<Behaviour> wylaczone = new List<Behaviour>();
    static void Kamery(bool on) { if (on) { foreach (var b in wylaczone) if (b) b.enabled = true; wylaczone.Clear(); return; } foreach (var b in cam.GetComponents<MonoBehaviour>()) if (b.enabled && b.GetType().Name == "BraxClaudeKamera") { b.enabled = false; wylaczone.Add(b); } }

    static void Dalej()
    {
        g.enabled = true; Kamery(true); nr++; klatek = 0; faza0 = Time.realtimeSinceStartup; if (nr >= lista.Count) { etap = 9; L("KONIEC"); File.WriteAllText(Path.Combine(kat, "koniec.txt"), "ok"); Application.Quit(0); return; }
        var z = lista[nr]; var p = z.gracz; if (Physics.Raycast(p + Vector3.up * 2.2f * K, Vector3.down, out var h, 12f * K, ~0, QueryTriggerInteraction.Ignore)) p = h.point + Vector3.up * .05f; g.TravelTo(p, z.yaw); etap = 2; L("miejsce " + z.n + " " + (p / K).ToString("F1"));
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
        const int W = 1920, H = 1080; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var st = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = st; var a = RenderTexture.active; RenderTexture.active = rt;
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

    static void Lista()
    {
        void D(string n, Vector3 gracz, Func<(Vector3, Vector3)?> k, float yaw = 180f) => lista.Add(new Zdj { n = n, gracz = gracz, kadr = k, yaw = yaw }); void E(string n, Vector3 gracz, float yaw) => lista.Add(new Zdj { n = n, gracz = gracz, interfejs = true, yaw = yaw });
        // kasyno T11: środek działki 495, 465; sala x ±37,8, z od -27,8 do 27,6, posadzka .215
        Vector3 C(float x, float y, float z) => M(495f + x, y, 465f + z); var ks = C(0f, .4f, -14f);
        E("01-kasyno-gra", ks, 180f); D("02-kasyno-sala", ks, Stale(C(-1f, 3f, -19.5f), C(0f, 1.3f, 14f))); D("03-kasyno-stoly", ks, Stale(C(-30f, 3.2f, -17f), C(8f, .8f, 10f))); D("04-kasyno-z-konca", ks, Stale(C(27f, 3f, 20f), C(-10f, 1f, -8f))); D("05-kasyno-automat", ks, Wnetrze(462f, 442f, 528f, 488f)); D("06-kasyno-automat-2", ks, Wnetrze(462f, 442f, 528f, 488f, 1));
        // promenada
        var pr = M(560f, .4f, -136f); E("10-promenada-gra", pr, 90f); D("11-promenada", pr, Stale(M(520f, 2.1f, -139f), M(620f, 1.4f, -130f))); D("12-promenada-morze", pr, Stale(M(545f, 4.5f, -127f), M(590f, -.5f, -215f))); D("13-promenada-sklepy", M(320f, .4f, -136f), Stale(M(275f, 2.1f, -141f), M(345f, 2f, -122f))); D("14-promenada-port", M(850f, .4f, -138f), Stale(M(800f, 3f, -141f), M(900f, 1.5f, -128f)));
        // nowe w tej wersji: Centrum Fitness V5, restauracja Marina, samolot
        var fi = M(1030f, .5f, 380f); D("20-fitness-z-zewnatrz", fi, Zewn(990f, 364f, 1070f, 397f, 10f)); D("21-fitness-z-drugiej-strony", fi, Zewn(990f, 364f, 1070f, 397f, 10f, 1)); D("22-fitness-srodek", fi, Wnetrze(992f, 365f, 1068f, 396f)); D("23-fitness-srodek-2", fi, Wnetrze(992f, 365f, 1068f, 396f, 1)); D("24-fitness-srodek-3", fi, Wnetrze(992f, 365f, 1068f, 396f, 2)); E("25-fitness-gra", fi, 90f);
        Vector3 R(float x, float y, float z) => M(862f + x, y + .2f, -104f + z); var re = R(-4f, .3f, -2f); D("30-marina-taras", re, Stale(R(-22f, 5f, -30f), R(2f, 3f, 0f))); D("31-marina-sala", re, Stale(R(-4.2f, 1.9f, -3.4f), R(-12f, 1.2f, .6f))); D("32-marina-sala-2", re, Wnetrze(840f, -110f, 884f, -96f)); D("33-marina-sala-3", re, Wnetrze(840f, -110f, 884f, -96f, 1)); D("34-marina-z-zewnatrz", re, Zewn(838f, -117f, 886f, -94f, 7f)); E("35-marina-gra", re, 90f);
        D("40-samolot", pr, () => { var s = UnityEngine.Object.FindAnyObjectByType<BraxSamolot>(); if (!s || !s.samolot) return null; var p = s.samolot.position; return (p + s.samolot.right * 26f * K * .6f - s.samolot.forward * 24f * K * .6f - Vector3.up * 9f * K * .6f, p - s.samolot.forward * 16f * K * .6f); });
    }
}
public sealed class BraxAparatKlatki : MonoBehaviour
{
    void Update() { BraxAparat.Klatka(); }
    System.Collections.IEnumerator Start() { var k = new WaitForEndOfFrame(); while (true) { yield return k; BraxAparat.KoniecKlatki(); } }
}
