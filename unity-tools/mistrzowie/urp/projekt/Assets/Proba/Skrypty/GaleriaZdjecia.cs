using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

// PRÓBA URP: zdjęcia galerii robione na GitHubie z działającej aplikacji (właściciel 24.12.2026: „Zrób zdjęcia tej galerii, pokaż, czy wygląda jak powinna").
// Rusza tylko z parametrem „-zdjecia <katalog>"; na telefonie nigdy. Kamera, światło, Brax i pracownicy są te same co w aplikacji.
[DefaultExecutionOrder(12000)]
public sealed class GaleriaZdjecia : MonoBehaviour
{
    static string katalog; static bool krotko; static readonly string[] Krotkie = { "03_", "06_", "12_", "17_", "20_" }; Vector3 oko, cel; float kat = 55f; bool wolna; Camera kam; BraxGymPlayer gracz; GaleriaSwiatlo swiatlo; float K; Vector3 srodek; readonly List<string[]> dane = new List<string[]>(); StreamWriter spis;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Start0()
    {
        var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-zdjecia"); if (i < 0 || i + 1 >= a.Length) return;
        katalog = a[i + 1]; krotko = Array.IndexOf(a, "-krotko") >= 0; Directory.CreateDirectory(katalog); new GameObject("Zdjęcia").AddComponent<GaleriaZdjecia>();
    }

    static float L(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    Vector3 P(float x, float y, float z) => srodek + new Vector3(x, y, z) * K;
    void LateUpdate() { if (!wolna || !kam) return; kam.transform.position = oko; kam.transform.LookAt(cel); kam.fieldOfView = kat; kam.nearClipPlane = .1f; }

    IEnumerator Start()
    {
        Application.runInBackground = true; Application.targetFrameRate = -1; foreach (var l in Resources.Load<TextAsset>("proba-punkty").text.Split('\n')) dane.Add(l.Trim().Split('|'));
        K = L(dane.First(f => f[0] == "K")[1]); var c = dane.First(f => f[0] == "C"); srodek = new Vector3(L(c[1]), 0f, L(c[2])) * K; gracz = FindAnyObjectByType<BraxGymPlayer>(); swiatlo = FindAnyObjectByType<GaleriaSwiatlo>(); kam = gracz.view; spis = new StreamWriter(Path.Combine(katalog, "spis.txt")) { AutoFlush = true };
        spis.WriteLine(SystemInfo.graphicsDeviceType + " | " + SystemInfo.graphicsDeviceName + " | " + QualitySettings.renderPipeline); BraxGrafika.Ustaw(BraxGrafika.Tryb.Wysoka, "zdjęcia"); BraxUstawienia.Licznik = false;
        float t0 = Time.realtimeSinceStartup; while (!swiatlo.gotowe) yield return null; spis.WriteLine("odbicia gotowe " + swiatlo.zrobioneSondy + " po " + (Time.realtimeSinceStartup - t0).ToString("F0") + " s");

        // tak widzi gracz: kamera z gry za plecami Braxa
        yield return Gra("01_plac_start", 0f, 3f, 66f, 0f); yield return Gra("02_wejscie", 0f, 2.2f, 47f, 0f); yield return Gra("03_atrium_brax", 0f, 2.2f, 24f, 0f); yield return Gra("04_pietro_brax", -10.4f, 8.2f, 20f, -20f);
        // przegląd
        yield return Widok("05_fasada", P(-34f, 7f, 104f), P(4f, 9f, 55f), 60f); yield return Widok("06_atrium_sufit", P(0f, 2.1f, 38f), P(0f, 9f, 6f), 68f); yield return Widok("07_atrium_z_pietra", P(-9.3f, 8.1f, 24f), P(6f, 4.5f, -8f), 66f);
        yield return Widok("08_podloga_szklana", P(-5.5f, 2.6f, 15f), P(1f, .4f, 6f), 60f); yield return Widok("09_pasaz_wschod", P(15f, 2f, 34f), P(42f, 2.2f, 34f), 62f); yield return Widok("10_restauracje", P(0f, 2.4f, -27f), P(-6f, 2f, -47f), 66f); yield return Widok("11_kino_hol", P(-52f, 2.2f, 39f), P(-74f, 2.4f, 41f), 66f);
        foreach (var (n, sklep) in new[] { ("12", "MODA NOVA"), ("13", "SOBCZAK MEBLE"), ("14", "BRAXHORN ELECTRONICS"), ("15", "JUBILER SREBRO"), ("16", "PERFUMERIA AURA") }) yield return Sklep(n, sklep);
        // postacie z bliska
        foreach (var (n, id) in new[] { ("17", "oliwia"), ("18", "adam"), ("19", "klaudia") })
        {
            var o = FindObjectsByType<BraxCialo>(FindObjectsSortMode.None).FirstOrDefault(q => q.model.StartsWith("g_" + id)); if (!o) { spis.WriteLine("nie ma " + id); continue; } var p = o.transform.position; var f = Wolny(p + Vector3.up * 1.45f * K, o.transform.forward, 1.9f * K);
            yield return Widok(n + "_pracownik_" + id, p + Vector3.up * 1.55f * K + f * 1.75f * K, p + Vector3.up * 1.22f * K, 42f);
        }
        gracz.TravelTo(Ziemia(P(0f, 2.2f, 30f)), 180f); yield return null; { var p = gracz.visual.position; var f = gracz.visual.forward; yield return Widok("20_brax_z_przodu", p + Vector3.up * 1.6f * K + f * 2.1f * K + gracz.visual.right * .5f * K, p + Vector3.up * 1.15f * K, 42f); }
        BraxGrafika.Ustaw(BraxGrafika.Tryb.Niska, "zdjęcia"); yield return null; yield return null; yield return Gra("21_atrium_NISKA", 0f, 2.2f, 24f, 0f); yield return Widok("22_atrium_sufit_NISKA", P(0f, 2.1f, 38f), P(0f, 9f, 6f), 68f);
        spis.WriteLine("KONIEC"); spis.Close(); Application.Quit(0);
    }

    Vector3 Ziemia(Vector3 p) => Physics.Raycast(p, Vector3.down, out var h, 12f * K, ~(1 << 8), QueryTriggerInteraction.Ignore) ? h.point + Vector3.up * .04f : p;
    // kierunek najbliższy podanemu, w którym jest wolne miejsce na kamerę
    Vector3 Wolny(Vector3 z, Vector3 przod, float ile)
    {
        Vector3 naj = przod; float dl = -1f; foreach (float a in new[] { 0f, 20f, -20f, 40f, -40f, 60f, -60f }) { var d = Quaternion.Euler(0f, a, 0f) * przod; float r = Physics.Raycast(z, d, out var h, ile, ~(1 << 8), QueryTriggerInteraction.Ignore) ? h.distance : ile; if (r > dl + .05f) { dl = r; naj = d; } if (r >= ile) break; }
        return naj;
    }
    IEnumerator Gra(string nazwa, float x, float y, float z, float yaw) { wolna = false; gracz.TravelTo(Ziemia(P(x, y, z)), yaw); yield return Zrob(nazwa); }
    IEnumerator Widok(string nazwa, Vector3 skad, Vector3 dokad, float fov) { gracz.TravelTo(Ziemia(P(0f, 3f, 74f)), 180f); oko = skad; cel = dokad; kat = fov; wolna = true; yield return Zrob(nazwa); wolna = false; kam.fieldOfView = 55f; }

    // sklep: kamera staje przy ścianie, z której widać najwięcej
    IEnumerator Sklep(string nr, string nazwa)
    {
        var f = dane.FirstOrDefault(q => q[0] == "S" && q[1] == nazwa); if (f == null) { spis.WriteLine("nie ma sklepu " + nazwa); yield break; } float x0 = L(f[4]), x1 = L(f[5]), z0 = L(f[6]), z1 = L(f[7]), y = f[3] == "0" ? .32f : 6.32f; var s = P((x0 + x1) * .5f, y + 1.15f, (z0 + z1) * .5f);
        Vector3 naj = s; float ocena = -1f; for (int i = 0; i < 12; i++)
        {
            float a = i / 12f * Mathf.PI * 2f; var p = P((x0 + x1) * .5f + Mathf.Cos(a) * ((x1 - x0) * .5f - .9f), y + 1.75f, (z0 + z1) * .5f + Mathf.Sin(a) * ((z1 - z0) * .5f - .9f)); if (Physics.CheckSphere(p, .25f, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue; var d = (s - p); d.y = 0f; d.Normalize(); float o = 0f;
            for (int k = -4; k <= 4; k++) { var r = Quaternion.Euler(8f, 0f, 0f) * Vector3.forward; r = Quaternion.LookRotation(d) * Quaternion.Euler(5f, k * 8f, 0f) * Vector3.forward; o += Mathf.Min(14f * K, Physics.Raycast(p, r, out var h, 14f * K, ~(1 << 8), QueryTriggerInteraction.Ignore) ? h.distance : 14f * K); }
            if (o > ocena) { ocena = o; naj = p; }
        }
        yield return Widok(nr + "_sklep_" + nazwa.Replace(' ', '_'), naj, s, 70f);
    }

    IEnumerator Zrob(string nazwa)
    {
        if (krotko && !Krotkie.Any(q => nazwa.StartsWith(q, StringComparison.Ordinal))) yield break;
        for (int i = 0; i < 5; i++) yield return null; yield return new WaitForEndOfFrame(); var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); t.Apply(); var px = t.GetPixels32(); double j = 0; int roz = 0, czarne = 0, biale = 0; for (int i = 0; i < px.Length; i += 7) { var q = px[i]; double w = (.2126 * q.r + .7152 * q.g + .0722 * q.b) / 255.0; j += w; if (w < .02) czarne++; if (w > .98) biale++; if (q.r > 235 && q.b > 235 && q.g < 25) roz++; }
        double n = px.Length / 7.0; File.WriteAllBytes(Path.Combine(katalog, nazwa + ".png"), t.EncodeToPNG()); Destroy(t);
        spis.WriteLine(nazwa + " | jasność " + (j / n).ToString("F3", CultureInfo.InvariantCulture) + " | czarne " + (100 * czarne / n).ToString("F1", CultureInfo.InvariantCulture) + "% | przepalone " + (100 * biale / n).ToString("F1", CultureInfo.InvariantCulture) + "% | różowe " + (100 * roz / n).ToString("F2", CultureInfo.InvariantCulture) + "% | lamp " + swiatlo.lampy.Count(l => l.enabled) + " | klatka " + Time.unscaledDeltaTime.ToString("F1", CultureInfo.InvariantCulture) + " s");
    }
}
