// POMIAR DZIELNIC (25.12.2026): ile czasu, pamięci i jak długą przerwę w klatkach daje wczytanie każdej części miasta. Tylko kopia testowa, nic nie zmienia w wydaniu.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.SceneManagement;
public static class BraxAparat
{
    const float K = 2.33f / 1.8f; static string kat; static BraxGymPlayer g; static int etap = -1; static float t0, tScena, naj, szukaj; static int klatek; static bool jazda;
    static void L(string s) => Debug.Log("BRAX_POMIAR " + s);
    static string Pam() => "RAM " + (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20) + " tekstury " + ((long)Texture.currentTextureMemory >> 20) + " MB";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Wlacz()
    {
        kat = Environment.GetEnvironmentVariable("BRAX_APARAT_DIR"); if (string.IsNullOrEmpty(kat)) return; Directory.CreateDirectory(kat); jazda = Environment.GetEnvironmentVariable("BRAX_JAZDA") == "1";
        var o = new GameObject("Aparat"); UnityEngine.Object.DontDestroyOnLoad(o); o.AddComponent<BraxAparatKlatki>(); L("włączony, jazda " + jazda);
        SceneManager.sceneLoaded += (s, m) => { L("scena " + s.name + " po " + (Time.realtimeSinceStartup - tScena).ToString("F1") + " s, obiektów " + s.GetRootGameObjects().Sum(r => r.GetComponentsInChildren<Transform>(true).Length) + ", " + Pam()); tScena = Time.realtimeSinceStartup; };
    }
    static Vector3 cel; static int nr; static float dyst; static readonly List<float> klatki = new List<float>();
    // trasa po ulicach z filmu właściciela: przez całe miasto z prędkością auta (35 m/s), bez fizyki, liczy się tylko wczytywanie
    static readonly Vector3[] trasa = { new Vector3(450, 1, 430), new Vector3(760, 1, 430), new Vector3(1060, 1, 430), new Vector3(1060, 1, 180), new Vector3(760, 1, 60), new Vector3(450, 1, 60), new Vector3(200, 1, 60), new Vector3(200, 1, 430), new Vector3(450, 1, 430) };
    internal static void Klatka()
    {
        if (string.IsNullOrEmpty(kat)) return; float dt = Time.unscaledDeltaTime; klatek++;
        if (etap >= 0) { klatki.Add(dt); naj = Mathf.Max(naj, dt); if (dt > .12f && jazda) L("PRZERWA " + (dt * 1000f).ToString("F0") + " ms, wczytuje " + BraxChampionsObszary.Laduje + ", dzielnic " + BraxChampionsObszary.Wczytane + (g ? ", miejsce " + (g.transform.position / K).ToString("F0") : "")); }
        if (Time.unscaledTime > szukaj) { szukaj = Time.unscaledTime + 15f; L("czas " + Time.unscaledTime.ToString("F0") + " etap " + etap + " klatek " + klatek + " najdłuższa " + (naj * 1000f).ToString("F0") + " ms, dzielnic " + BraxChampionsObszary.Wczytane + "/" + BraxChampionsObszary.Razem + ", " + Pam()); naj = 0f; klatek = 0; }
        if (etap == -1)
        {
            var e = UnityEngine.Object.FindAnyObjectByType<BraxStart>(); if (e && Time.unscaledTime > 8f && !BraxChampionsObszary.Gotowe && t0 == 0f) { t0 = Time.unscaledTime; L("czekam na miasto"); }
            if (!BraxChampionsObszary.Gotowe) return; g = UnityEngine.Object.FindAnyObjectByType<BraxGymPlayer>(); if (!g || !g.ready) return;
            L("miasto gotowe po " + Time.realtimeSinceStartup.ToString("F0") + " s, " + Pam()); etap = 0; t0 = Time.unscaledTime; if (!jazda) BraxChampionsObszary.Wszystko = true; return;
        }
        if (!jazda) { if (etap == 0 && (BraxChampionsObszary.Spokoj && Time.unscaledTime - t0 > 30f)) { etap = 1; L("WSZYSTKO wczytane " + BraxChampionsObszary.Wczytane + ", błędów " + BraxChampionsObszary.Bledy + ", " + Pam()); L("KONIEC"); File.WriteAllText(Path.Combine(kat, "koniec.txt"), "ok"); Application.Quit(); } return; }
        if (Time.unscaledTime - t0 < 5f) return; if (g.body) g.body.enabled = false; foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.cullingMask != 0) c.cullingMask = 0;
        cel = trasa[nr] * K; var p = g.transform.position; cel.y = p.y; float krok = 35f * K * Mathf.Min(dt, .1f); g.transform.position = Vector3.MoveTowards(p, cel, krok); dyst += krok / K;
        if ((g.transform.position - cel).sqrMagnitude < 1f && ++nr >= trasa.Length) { klatki.Sort(); float suma = 0f; foreach (var x in klatki) suma += x; L("JAZDA " + dyst.ToString("F0") + " m w " + suma.ToString("F0") + " s, klatek " + klatki.Count + ", mediana " + (klatki[klatki.Count / 2] * 1000f).ToString("F0") + " ms, 99% " + (klatki[klatki.Count * 99 / 100] * 1000f).ToString("F0") + " ms, najdłuższa " + (klatki[klatki.Count - 1] * 1000f).ToString("F0") + " ms, przerw powyżej 50 ms " + klatki.Count(x => x > .05f) + ", powyżej 120 ms " + klatki.Count(x => x > .12f)); L("KONIEC"); File.WriteAllText(Path.Combine(kat, "koniec.txt"), "ok"); Application.Quit(); nr = 0; kat = null; }
    }
}
public sealed class BraxAparatKlatki : MonoBehaviour { void Update() { BraxAparat.Klatka(); } }
