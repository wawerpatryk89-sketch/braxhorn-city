#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// SZYBKA PRÓBA W UNITY (kilkanaście minut zamiast półtorej godziny). Sam kod miasta i paczki Windows, bez odtwarzania miasta: pusta plansza wielkości miasta,
// na niej restauracja, wszyscy mieszkańcy, sieć dróg i zdjęcia postaci. Wychwytuje usterki importu i montażu, zanim dojdzie do nich pełny etap.
public static class BraxWindowsProba
{
    static float K => BraxClaudeOsiedle.K; const string Kat = "../mistrzowie-evidence/proba";
    static readonly List<string> bledy = new List<string>();
    static void Krok(string n, Action a) { var zeg = System.Diagnostics.Stopwatch.StartNew(); Debug.Log("BRAX_PROBA START: " + n); try { a(); Debug.Log("BRAX_PROBA gotowe: " + n + " ms=" + zeg.ElapsedMilliseconds); } catch (Exception e) { bledy.Add(n + ": " + e.Message); Debug.LogError("BRAX_PROBA BŁĄD " + n + ": " + e); } finally { ZwolnijAparat(); } }

    public static void Uruchom()
    {
        Directory.CreateDirectory(Kat); PlayerSettings.colorSpace = ColorSpace.Linear; Directory.CreateDirectory("Assets/PlayableGenerated/Mistrzowie/Obszary"); AssetDatabase.Refresh();
        var main = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(main, "Assets/PlayableGenerated/Mistrzowie/Proba.unity"); new GameObject("dzielnice").AddComponent<BraxChampionsObszary>();
        // plansza: miasto i niżej położona promenada za szczeliną z wysokim stopniem, bryły domów, długi mur z jednym przejściem
        void B(string n, float x0, float x1, float y0, float y1, float z0, float z1) { var o = GameObject.CreatePrimitive(PrimitiveType.Cube); o.name = n; o.transform.position = new Vector3(x0 + x1, y0 + y1, z0 + z1) * .5f * K; o.transform.localScale = new Vector3(x1 - x0, y1 - y0, z1 - z0) * K; }
        B("plansza", -205f, 1245f, -.84f, .16f, -118f, 1185f); B("promenada", -205f, 1245f, -1.5f, -.5f, -262f, -118.9f); B("mur A", 200f, 640f, 0f, 3f, 500f, 500.4f); B("mur B", 652f, 1100f, 0f, 3f, 500f, 500.4f);
        foreach (var l in File.ReadAllLines("Assets/Windows/Zycie/Resources/ZycieMM/plan.txt").Where(l => l.StartsWith("M|") && l.Split('|')[2] == "dom")) { var q = l.Split('|')[3].Split(' '); if (q.Length == 4 && float.TryParse(q[0], out _)) B("dom", float.Parse(q[0]), float.Parse(q[2]), 0f, 14f, float.Parse(q[1]), float.Parse(q[3])); }
        var sl = new GameObject("słońce").AddComponent<Light>(); sl.type = LightType.Directional; sl.intensity = 1.15f; sl.color = new Color(1f, .97f, .92f); sl.shadows = LightShadows.Soft; sl.transform.rotation = Quaternion.Euler(42f, 200f, 0f); RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.52f, .55f, .60f);
        Krok("cieniowania", () => { foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Windows" })) { string p = AssetDatabase.GUIDToAssetPath(g); var s = AssetDatabase.LoadAssetAtPath<Shader>(p); if (!s || ShaderUtil.ShaderHasError(s)) throw new InvalidOperationException(p + " " + (s ? string.Join("; ", ShaderUtil.GetShaderMessages(s).Select(m => m.line + ": " + m.message)) : "nie wczytany")); } });
        Krok("restauracja", () => BraxWindowsRestauracja.Wstaw(main));
        Krok("życie miasta", () => BraxWindowsZycie.Wstaw(main));
        var z = main.GetRootGameObjects().Select(g => g.GetComponentInChildren<BraxZycie>(true)).FirstOrDefault(q => q);
        Krok("sieć dróg", () => Siec(z)); Krok("zdjęcia ludzi", () => Ludzie(main, z)); Krok("zdjęcia pracowników galerii", () => Pracownicy(z));
        Krok("zdjęcia restauracji", () => Restauracja(main));      // na końcu: czwarte ujęcie (od ulicy) zawiesiło pierwszą próbę na ponad godzinę
        // bez miasta nie ma Braxa ani paczek aut salonu: te dwa braki są tu spodziewane
        var prawdziwe = bledy.Where(b => !(b.StartsWith("życie miasta: ") && b.Substring(14).Split('|').All(q => q.Contains("Aut tylko") || q.Contains("Nie ma Braxa")))).ToArray(); File.WriteAllLines(Kat + "/wynik.txt", bledy.DefaultIfEmpty("bez usterek"));
        Debug.Log("BRAX_PROBA KONIEC, usterek " + prawdziwe.Length + ": " + string.Join(" || ", prawdziwe)); if (prawdziwe.Length > 0) throw new InvalidOperationException("BRAX_PROBA usterki: " + string.Join(" || ", prawdziwe));
    }

    // tysiąc dróg przez całe miasto: siecią i, dla porównania, jednym wyszukaniem Unity
    static void Siec(BraxZycie z)
    {
        if (!z || z.siec == null || !z.siec.Jest) throw new InvalidDataException("nie ma sieci"); var nav = NavMesh.AddNavMeshData(z.nav); var la = BraxSiec.Wlacz(z.siec); float dawny = NavMesh.GetAreaCost(3); NavMesh.SetAreaCost(3, 14f); try
        {
            var r = new System.Random(4); var p = new List<Vector3>(); while (p.Count < 600) if (NavMesh.SamplePosition(new Vector3(-190f + (float)r.NextDouble() * 1420f, .2f, -250f + (float)r.NextDouble() * 1420f) * K, out var h, 3f * K, NavMesh.AllAreas) && h.position.y < 1f * K) p.Add(h.position);
            int siec = 0, unity = 0; float dlS = 0f, dlP = 0f; var l = new List<Vector3>(); var sc = new NavMeshPath(); var zeg = System.Diagnostics.Stopwatch.StartNew(); double ms = 0; for (int i = 0; i + 1 < p.Count; i += 2) { l.Clear(); zeg.Restart(); bool ok = z.siec.Trasa(p[i], p[i + 1], l); ms += zeg.Elapsed.TotalMilliseconds; if (ok) { siec++; for (int k = 1; k < l.Count; k++) dlS += Vector3.Distance(l[k - 1], l[k]); dlP += Vector3.Distance(p[i], p[i + 1]); } if (NavMesh.CalculatePath(p[i], p[i + 1], NavMesh.AllAreas, sc) && sc.status == NavMeshPathStatus.PathComplete) unity++; }
            Debug.Log("BRAX_PROBA drogi przez miasto: siecią " + siec + " z " + p.Count / 2 + ", jednym wyszukaniem Unity " + unity + ", średnio " + (ms / (p.Count / 2)).ToString("F2") + " ms, wydłużenie " + (dlS / Mathf.Max(1f, dlP)).ToString("F2")); if (siec < p.Count / 2 * .98f) throw new InvalidDataException("sieć znajduje tylko " + siec + " z " + p.Count / 2 + " dróg");
        }
        finally { NavMesh.SetAreaCost(3, dawny); foreach (var q in la) q.Remove(); nav.Remove(); }
    }

    // 56 pracowników z Blendera: z bliska pełna głowa z włosami i uśmiechem, obok oba stroje w ruchu
    static void Pracownicy(BraxZycie z)
    {
        var l = z.osoby.Where(o => o.stPraca >= 0).ToArray(); if (l.Length < 56) throw new InvalidDataException("pracowników " + l.Length); foreach (var o in z.osoby) foreach (var c in o.ciala) c.gameObject.SetActive(false); var zle = new List<string>(); var baza = new Vector3(520f, .16f, 440f) * K; string[] ruchy = { "StoiK2", "Poleca", "ChodLuz", "Tanczy1", "Wita", "TanczySalsa" }; int nr = 0;
        void Poziom(BraxCialo c, int bit) { var t = c.GetComponent<BraxTwarz>(); for (int i = 0; i < t.siatki.Length; i++) { var s = t.siatki[i]; s.enabled = (t.poziomy[i] & bit) != 0; if (s.enabled && t.zasoby[i] != "" && !s.sharedMesh) s.sharedMesh = Resources.Load<Mesh>(t.zasoby[i]); if (s.enabled && !s.sharedMesh) zle.Add(c.model + " bez siatki " + t.zasoby[i]); if (!s.enabled || !s.sharedMesh) continue; foreach (var (n, w) in new[] { ("mouthSmileLeft", 40f), ("mouthSmileRight", 40f), ("cheekSquintLeft", 45f), ("cheekSquintRight", 45f), ("eyeSquintLeft", 16f), ("eyeSquintRight", 16f) }) { int k = s.sharedMesh.GetBlendShapeIndex(n); if (k >= 0) s.SetBlendShapeWeight(k, w); } } }
        for (int g = 0; g < l.Length; g += 8)
        {
            var gr = l.Skip(g).Take(8).ToArray(); var srodek = baza + Vector3.up * 1.5f * K; foreach (var (stroj, plik) in new[] { (true, "praca"), (false, "miasto") })
            {
                for (int i = 0; i < gr.Length; i++) { var o = gr[i]; foreach (var q in o.ciala) q.gameObject.SetActive(false); var c = o.ciala[stroj ? o.stPraca : o.stMiasto]; c.gameObject.SetActive(true); o.transform.SetPositionAndRotation(baza + new Vector3((i - 3.5f) * 1.05f, 0f, 0f) * K, Quaternion.Euler(0f, 180f, 0f)); string r = stroj ? (i % 2 == 0 ? "StoiK2" : "Poleca") : ruchy[2 + nr++ % 4]; if (BraxRuchy.R(r) == null) { zle.Add("brak ruchu " + r); r = "Stoi1"; } c.dokladnosc = 2; c.Graj(r, 0f, 1f, true, .3f); c.Krok(.5f); c.Krok(.02f); Poziom(c, 1); }
                Zdjecie("galeria_" + (g / 8 + 1) + "_" + plik, srodek + new Vector3(0f, -.2f, -8.2f) * K, srodek + Vector3.down * .55f * K, 40f, 2200, 900); if (!stroj) continue; for (int i = 0; i < gr.Length; i += 4) { var p = gr[i].transform.position + new Vector3(1.58f, 1.62f, 0f) * K; Zdjecie("galeria_" + (g / 8 + 1) + "_twarze_" + (i / 4 + 1), p + new Vector3(0f, .02f, -3.1f) * K, p, 26f, 2400, 900); }
            }
            foreach (var o in gr) foreach (var c in o.ciala) { foreach (var s in c.GetComponent<BraxTwarz>().siatki) if (s && !string.IsNullOrEmpty(c.GetComponent<BraxTwarz>().zasoby[Array.IndexOf(c.GetComponent<BraxTwarz>().siatki, s)])) s.sharedMesh = null; c.gameObject.SetActive(false); }
        }
        Resources.UnloadUnusedAssets();
        Debug.Log("BRAX_PROBA pracownicy galerii: " + l.Length + ", uwag " + zle.Count + ": " + string.Join(", ", zle.Distinct().Take(20))); if (zle.Count > 0) throw new InvalidDataException(string.Join(", ", zle.Distinct().Take(8)));
    }

    static Camera aparat;
    static readonly Dictionary<Vector2Int, (RenderTexture rt, Texture2D cpu)> bufory = new Dictionary<Vector2Int, (RenderTexture, Texture2D)>();
    static void ZwolnijAparat()
    {
        if (aparat) { aparat.targetTexture = null; UnityEngine.Object.DestroyImmediate(aparat.gameObject); }
        aparat = null;
        foreach (var b in bufory.Values) { b.rt.Release(); UnityEngine.Object.DestroyImmediate(b.rt); UnityEngine.Object.DestroyImmediate(b.cpu); }
        bufory.Clear();
    }
    static void Zdjecie(string plik, Vector3 skad, Vector3 naCo, float kat, int w = 1600, int h = 900)
    {
        var zeg = System.Diagnostics.Stopwatch.StartNew();
        Debug.Log("BRAX_PROBA FOTO START " + plik + " " + w + "x" + h);
        if (!aparat) { aparat = new GameObject("aparat").AddComponent<Camera>(); aparat.enabled = false; aparat.nearClipPlane = .05f; aparat.farClipPlane = 400f; aparat.clearFlags = CameraClearFlags.SolidColor; aparat.backgroundColor = new Color(.62f, .70f, .78f); aparat.allowHDR = false; aparat.renderingPath = RenderingPath.Forward; }
        var klucz = new Vector2Int(w, h);
        if (!bufory.TryGetValue(klucz, out var b))
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            b = (rt, new Texture2D(w, h, TextureFormat.RGB24, false));
            bufory.Add(klucz, b);
        }
        var poprzedni = RenderTexture.active;
        try
        {
            aparat.transform.position = skad; aparat.transform.LookAt(naCo); aparat.fieldOfView = kat; aparat.targetTexture = b.rt;
            Debug.Log("BRAX_PROBA FOTO RENDER START " + plik);
            aparat.Render(); Debug.Log("BRAX_PROBA FOTO RENDER END " + plik + " ms=" + zeg.ElapsedMilliseconds);
            zeg.Restart(); RenderTexture.active = b.rt; b.cpu.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            Debug.Log("BRAX_PROBA FOTO READ END " + plik + " ms=" + zeg.ElapsedMilliseconds);
            zeg.Restart(); File.WriteAllBytes(Kat + "/" + plik + ".jpg", b.cpu.EncodeToJPG(88));
            Debug.Log("BRAX_PROBA FOTO END " + plik + " encode_write_ms=" + zeg.ElapsedMilliseconds);
        }
        finally { RenderTexture.active = poprzedni; aparat.targetTexture = null; }
    }
    static void Restauracja(Scene main)
    {
        Scene? s = null; if (!main.GetRootGameObjects().Any(g => g.name == BraxWindowsRestauracja.Nazwa)) { var p = Directory.GetFiles("Assets/PlayableGenerated/Mistrzowie", BraxWindowsRestauracja.Scena + ".unity", SearchOption.AllDirectories).FirstOrDefault(); if (p == null) throw new FileNotFoundException("scena restauracji"); s = EditorSceneManager.OpenScene(p.Replace('\\', '/'), OpenSceneMode.Additive); }
        Vector3 P(float x, float y, float z) => new Vector3(862f + x, y + .2f, -104f + z) * K; Zdjecie("restauracja_taras", P(-22f, 5f, -30f), P(2f, 3f, 0f), 50f); Zdjecie("restauracja_sala", P(-4.2f, 1.9f, -3.4f), P(-12f, 1.2f, .6f), 60f); Zdjecie("restauracja_kuchnia", P(-9f, 1.9f, 2.6f), P(-15f, 1.3f, 7f), 60f); Zdjecie("restauracja_bar", P(6f, 1.9f, 2f), P(12f, 1.4f, 7f), 60f); Zdjecie("restauracja_ulica", P(16f, 5f, 26f), P(0f, 3f, 4f), 50f);
        if (s.HasValue) EditorSceneManager.CloseScene(s.Value, true);
    }
    static void Ludzie(Scene main, BraxZycie z)
    {
        if (!z || z.osoby.Length == 0) throw new InvalidDataException("nie ma ludzi"); var root = z.gameObject; root.SetActive(true); string[] ruchy = { "Stoi1", "ChodLuz", "StoiLuz", "ChodK1", "Tanczy1", "Siedzi", "Worek", "Mowi1" }; int nr = 0; var baza = new Vector3(520f, .16f, 420f) * K; var pokaz = new List<BraxCialo>(); var zle = new List<string>();
        foreach (var o in z.osoby) foreach (var c in o.ciala) { bool n = pokaz.Count < 72 && (o.ciala[Mathf.Max(0, o.stMiasto)] == c); c.gameObject.SetActive(n); if (!n) continue; int i = pokaz.Count; o.transform.position = baza + new Vector3((i % 12 - 5.5f) * 1.15f, 0f, (i / 12) * 2.6f) * K; o.transform.rotation = Quaternion.Euler(0f, 180f, 0f); pokaz.Add(c); var r = ruchy[nr++ % ruchy.Length]; if (BraxRuchy.R(r) == null) r = "Stoi1"; c.dokladnosc = 2; c.Graj(r, 0f, 1f, true, .3f); c.Krok(.4f); c.Krok(.02f); var b = c.GlowaPoz.y - o.transform.position.y; if (r != "Siedzi" && (b < .75f * c.wzrost || b > 1.1f * c.wzrost)) zle.Add(o.imie + " " + r + " głowa na " + (b / K).ToString("F2") + " m, wzrost " + (c.wzrost / K).ToString("F2")); }
        for (int rz = 0; rz < 6; rz++) { foreach (var c in pokaz) c.gameObject.SetActive(false); foreach (var c in pokaz.Skip(rz * 12).Take(12)) c.gameObject.SetActive(true); var s = baza + new Vector3(0f, 1f, rz * 2.6f) * K; Zdjecie("ludzie_" + (rz + 1), s + new Vector3(0f, .55f, -9.4f) * K, s, 42f, 2000, 900); Zdjecie("twarze_" + (rz + 1), s + new Vector3(-2.9f, .85f, -2.6f) * K, s + new Vector3(-2.9f, .62f, 0f) * K, 42f, 1600, 800); }
        Debug.Log("BRAX_PROBA ludzie na zdjęciach " + pokaz.Count + ", w złej pozie " + zle.Count + ": " + string.Join(", ", zle.Take(20))); if (zle.Count > pokaz.Count / 6) throw new InvalidDataException("poza zepsuta u " + zle.Count + " z " + pokaz.Count + ": " + string.Join(", ", zle.Take(6)));
    }
}
#endif
