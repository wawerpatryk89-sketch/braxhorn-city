#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// WYSPA ZWIERZĄT od kolegi (paczka „wyspa”, 26.12.2026): składa ją w osobnej scenie z jego plików. Kroki po kolei: „zwyspa spis”, „zwyspa teren”, „zwyspa modele”, „zwyspa rosliny”, „zwyspa morze”; w grze „zwyspa wczytaj”.
// Skala K jak całe miasto. Jego dane są w metrach: x wschód, y góra, z północ, poziom morza 0.
public static class BraxWyspaZw
{
    const string R = "Assets/WyspaZwierzat/", S = R + "Wyspa_Zwierzat.unity"; const float K = 1.2944444f, Bok = 2048f, Dol = -50f, Zakres = 250f; const int N = 4097;
    /// <summary>środek wyspy w świecie gry, daleko od miasta</summary>
    public static readonly Vector3 Poz = new Vector3(700f, -2.59f, -6500f);
    static readonly (string n, float kafel)[] Warstwy = { ("trawa", 2.6f), ("piasek", 2.2f), ("sciolka", 2.4f), ("trawa_sucha", 2.5f), ("ziemia_sucha", 3f), ("skala", 18f), ("droga", 2.4f) };

    static readonly List<(string n, UnityEngine.Profiling.Recorder r)> nagr = new List<(string, UnityEngine.Profiling.Recorder)>(); static readonly Dictionary<string, double> gpuSuma = new Dictionary<string, double>(); static int gpuKlatek, gpuKl;
    static void GpuLicz() { if (Time.frameCount == gpuKl) return; gpuKl = Time.frameCount; gpuKlatek++; foreach (var (n, r) in nagr) { long v = r.gpuElapsedNanoseconds; if (v <= 0) continue; gpuSuma.TryGetValue(n, out var s); gpuSuma[n] = s + v; } }
    // próba drogi: auto samo jedzie po punktach wjazdu, tą samą kierownicą i gazem co gracz
    static readonly List<Vector3> trasa = new List<Vector3>(); static int trasaNr; static float trasaKoniec;
    static void Prowadz()
    {
        var g = Application.isPlaying ? BraxChampionsGry.Gracz : null; var a = g ? g.championsCar : null; if (!a || Time.time > trasaKoniec || trasaNr >= trasa.Count) { EditorApplication.update -= Prowadz; if (g) { BraxGymPlayer.Proba = Vector2.zero; BraxGymPlayer.ProbaDo = Time.time + .2f; } Debug.Log("BRAX_WYSPA próba drogi: punkt " + trasaNr + " z " + trasa.Count + (a ? ", auto " + a.transform.position.ToString("F1") + " " + a.SpeedKph.ToString("F0") + " km/h" : ", bez auta")); return; }
        var d = trasa[trasaNr] - a.transform.position; d.y = 0f; if (d.magnitude < 3.2f * K) { trasaNr++; return; } float k = Vector3.SignedAngle(a.transform.forward, d, Vector3.up); BraxGymPlayer.Proba = new Vector2(Mathf.Clamp(k / 24f, -1f, 1f), a.SpeedKph > 24f ? 0f : .85f); BraxGymPlayer.ProbaDo = Time.time + .3f;
    }

    public static string Krok(string co)
    {
        if (co == "wczytaj") { if (!Application.isPlaying) return "najpierw graj"; if (SceneManager.GetSceneByPath(S).isLoaded) return "już wczytana"; EditorSceneManager.LoadSceneAsyncInPlayMode(S, new LoadSceneParameters(LoadSceneMode.Additive)); return "wczytuję, przystań " + W(new Vector3(-20f, 3.45f, -392f)).ToString("F1"); }
        if (co.StartsWith("t-")) return Proba(co.Substring(2)); if (co == "slady") return BraxMokrzyMM.Opis(); if (co == "rosl") return BraxRoslinyMM.Opis();
        if (co == "wsiadz" || co == "wysiadz") { var g = BraxChampionsGry.Gracz; if (!Application.isPlaying || !g) return "najpierw graj"; if (co == "wysiadz") return g.championsCar ? "wysiadanie " + g.championsCar.Wykonaj(g.transform.position) : "nie siedzi"; var a = Object.FindObjectsByType<BraxChampionsCar>().Where(x => x.doorApproach && x.gameObject.activeInHierarchy).OrderBy(x => (x.transform.position - g.transform.position).sqrMagnitude).FirstOrDefault(); if (!a) return "nie ma auta"; g.TravelTo(a.doorApproach.position + Vector3.up * .3f, a.transform.eulerAngles.y); return a.name + " " + a.transform.position.ToString("F1") + " wsiadanie " + a.Wykonaj(a.doorApproach.position); }
        if (co.StartsWith("co:")) { var q = co.Substring(3).Split(','); float vx = float.Parse(q[0], CultureInfo.InvariantCulture), vy = 1f - float.Parse(q[1], CultureInfo.InvariantCulture); var k = Camera.main; var l = new List<(float d, string o)>(); foreach (var r in Object.FindObjectsByType<Renderer>()) { if (!r.enabled || !r.isVisible) continue; var b = r.bounds; float x0 = 9f, x1 = -9f, y0 = 9f, y1 = -9f; bool za = false; for (int i = 0; i < 8; i++) { var p = k.WorldToViewportPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1))); if (p.z < 0f) za = true; x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); } if (!za && (vx < x0 - .004f || vx > x1 + .004f || vy < y0 || vy > y1)) continue; l.Add((Vector3.Distance(b.center, k.transform.position) , r.name + " < " + (r.transform.parent ? r.transform.parent.name : "-") + " [" + (r.sharedMaterial ? r.sharedMaterial.name + " " + r.sharedMaterial.shader.name : "?") + "] " + b.center.ToString("F0") + " " + b.size.ToString("F0") + (za ? " (obejmuje kamerę)" : ""))); } return "w punkcie " + l.Count + ": " + string.Join("; ", l.OrderBy(x => x.d).Take(40).Select(x => x.d.ToString("F0") + " " + x.o)); }
        if (co == "stada" || co.StartsWith("stado:")) return Stada(co);
        if (co == "akcja" || co == "co-moge") { var g = BraxChampionsGry.Gracz; if (!Application.isPlaying || !g) return "najpierw graj"; var p = g.transform.position; string od = "napis: " + BraxInterakcje.Kontekst(p) + " | " + string.Join("; ", Object.FindObjectsByType<BraxTrapStatku>(FindObjectsInactive.Include).Select(t => t.name + " " + t.transform.position.ToString("F1") + " cel " + t.cel.ToString("F1") + " promień " + t.promien.ToString("F1") + " wys " + t.wysokosc.ToString("F1") + " „" + t.etykieta + "” czynny " + t.isActiveAndEnabled + " statek " + (t.statek ? t.statek.name + " zacumowany " + t.statek.Zacumowany + " włączony " + t.statek.isActiveAndEnabled + " trap " + (t.statek.trap ? t.statek.trap.gameObject.activeInHierarchy.ToString() : "brak") : "brak") + " odp „" + t.Kontekst(p) + "”")); return co == "akcja" ? od + " | wykonane " + BraxInterakcje.Wykonaj(p) : od; }
        if (co == "oknaed") return BraxEkran.Spis();
        if (co == "gpu") { nagr.Clear(); var li = new List<string>(); UnityEngine.Profiling.Sampler.GetNames(li); foreach (var n in li) { var r = UnityEngine.Profiling.Recorder.Get(n); if (r == null || !r.isValid) continue; r.enabled = true; nagr.Add((n, r)); } gpuSuma.Clear(); gpuKlatek = 0; EditorApplication.update -= GpuLicz; EditorApplication.update += GpuLicz; return "mierzę kartę, " + nagr.Count + " miejsc, " + SystemInfo.supportsGpuRecorder; }
        if (co == "gpukoniec") { EditorApplication.update -= GpuLicz; foreach (var (n, r) in nagr) r.enabled = false; return "klatek " + gpuKlatek + ": " + string.Join(", ", gpuSuma.OrderByDescending(x => x.Value).Take(45).Select(x => x.Key + " " + (x.Value / Mathf.Max(1, gpuKlatek) / 1e6).ToString("F2"))); }
        if (co == "wjazd") { var g = BraxChampionsGry.Gracz; if (!g || !g.championsCar) return "nie siedzi w aucie"; var l = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(R + "Dane/wjazd_z_parkingu.json"), @"-?\d+(\.\d+)?").Cast<System.Text.RegularExpressions.Match>().Select(x => float.Parse(x.Value, CultureInfo.InvariantCulture)).ToArray(); trasa.Clear(); for (int i = 0; i + 2 < l.Length; i += 9) trasa.Add(W(new Vector3(l[i], l[i + 1], l[i + 2]))); trasaNr = 0; trasaKoniec = Time.time + 60f; EditorApplication.update -= Prowadz; EditorApplication.update += Prowadz; return "jadę po " + trasa.Count + " punktach"; }
        if (co == "auto") { var g = BraxChampionsGry.Gracz; var a = g ? g.championsCar : null; return a ? a.name + " " + a.transform.position.ToString("F1") + " kąt " + a.transform.eulerAngles.ToString("F0") + " " + a.SpeedKph.ToString("F0") + " km/h" : "nie siedzi w aucie"; }
        if (co == "stoi") { var s0 = SceneManager.GetSceneByPath(S); return "wczytana " + s0.isLoaded + ", korzeni " + (s0.isLoaded ? s0.rootCount : 0); }
        if (co == "prom" || co == "promspis") { if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; return Prom(co == "promspis"); }
        if (co == "niebo") { if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; if (!File.Exists(X)) return "najpierw: zwyspa gra"; var sx = EditorSceneManager.OpenScene(X, OpenSceneMode.Single); SceneManager.SetActiveScene(sx); string wn = BraxWyspaWyglad.Niebo(sx); foreach (var g in sx.GetRootGameObjects().Where(g => g.name == "Wyspa | kolory").ToList()) Object.DestroyImmediate(g); Kolory(sx); EditorSceneManager.SaveScene(sx); AssetDatabase.SaveAssets(); return wn; }
        if (co == "gra" || co == "graj" || co == "koniec") { if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; return co == "gra" ? Gra() : co == "graj" ? Graj() : Koniec(); }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; if (!AssetDatabase.IsValidFolder("Assets/WyspaZwierzat")) return "najpierw: wstaw wyspa"; if (co == "spis") return Spis(); if (co == "barwy") return BraxWyspaWyglad.Barwy2();
        var zegar = System.Diagnostics.Stopwatch.StartNew(); bool nowa = !File.Exists(S); var s = nowa ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive) : EditorSceneManager.OpenScene(S, OpenSceneMode.Additive); string w; var akt = SceneManager.GetActiveScene(); try
        {
            SceneManager.SetActiveScene(s); w = co switch { "teren" => Teren(s), "modele" => Modele(s), "rosliny" => Rosliny(s), "morze" => Morze(s), "trawa" => Trawa(s), "zdjecia" => Zdjecia(), "ziemia" => Ziemia(), "zwierzeta" => Zwierzeta(s), "obrazy" => BraxWyspaWyglad.Obrazy(), "grunt" => BraxWyspaWyglad.Grunt(s), "morze2" => BraxWyspaWyglad.Morze(s), "budowle" => BraxWyspaWyglad.Budowle(s), "pojazdy" => BraxWyspaWyglad.Pojazdy(s), "pomost" => BraxWyspaWyglad.Pomost(s), "czasteczki" => BraxWyspaWyglad.Czasteczki(s), "karta" => BraxWyspaWyglad.Karta(s), "wysokosci" => BraxWyspaWyglad.Wysokosci(s), "znaki" => BraxWyspaWyglad.Znaki(s), "promwejscie" => PromWejscie(s), _ => "nie znam kroku " + co }; SceneManager.SetActiveScene(akt); EditorSceneManager.SaveScene(s, S);
        }
        finally { if (akt.isLoaded) SceneManager.SetActiveScene(akt); EditorSceneManager.CloseScene(s, true); }
        AssetDatabase.SaveAssets(); return w + " (" + (zegar.ElapsedMilliseconds / 1000) + " s)";
    }
    // ---------------- sama wyspa z Braxem, bez miasta (na tym komputerze miasto i wyspa razem nie mieszczą się w pamięci) ----------------
    const string X = R + "Wyspa_Gra.unity"; static string Miasto => AssetDatabase.FindAssets("Mistrzowie_Explore t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(q => Path.GetFileNameWithoutExtension(q) == "Mistrzowie_Explore");
    static string Gra()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "scena " + SceneManager.GetSceneAt(i).name + " ma niezapisane zmiany, najpierw zapisz"; AssetDatabase.DeleteAsset(X); if (!AssetDatabase.CopyAsset(Miasto, X)) return "nie skopiowałem sceny"; var s = EditorSceneManager.OpenScene(X, OpenSceneMode.Single);
        var gr = Object.FindObjectsByType<BraxGymPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(); if (!gr) { EditorSceneManager.OpenScene(Miasto, OpenSceneMode.Single); return "nie ma gracza"; }
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (r.name.Contains("far sea")) r.transform.SetParent(null, true);
        bool Wazne(Transform t) => gr.transform.IsChildOf(t) || gr.view && gr.view.transform.IsChildOf(t) || gr.visual && gr.visual.IsChildOf(t) || t.name.Contains("far sea") || t.GetComponentInChildren<BraxChampionsNiebo>(true) || t.GetComponentInChildren<BraxCityWorld>(true) || t.GetComponentInChildren<Volume>(true) || t.GetComponentsInChildren<Light>(true).Any(l => l.type == LightType.Directional);
        bool Cale(Transform t) => t == gr.transform || gr.view && t == gr.view.transform || gr.visual && t == gr.visual || t.name.Contains("far sea") || t.GetComponent<BraxChampionsNiebo>(); int won = 0; var zost = new List<string>();
        void Przytnij(Transform t) { if (Cale(t)) { zost.Add(t.name); return; } foreach (var c in t.Cast<Transform>().ToList()) if (Wazne(c)) Przytnij(c); else { won++; Object.DestroyImmediate(c.gameObject); } zost.Add(t.name + " [" + string.Join(" ", t.GetComponents<Component>().Where(q => q && !(q is Transform)).Select(q => q.GetType().Name)) + "]"); }
        foreach (var g in s.GetRootGameObjects()) if (PrefabUtility.IsAnyPrefabInstanceRoot(g)) PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); foreach (var g in s.GetRootGameObjects()) if (Wazne(g.transform)) Przytnij(g.transform); else { won++; Object.DestroyImmediate(g); }
        gr.transform.position = W(new Vector3(-20f, 3.6f, -385f)); gr.transform.rotation = Quaternion.identity; gr.initialCameraYaw = 180f; EditorUtility.SetDirty(gr); Kolory(s); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); return "scena gotowa, usuniętych grup " + won + ", zostało: " + string.Join("; ", zost.Take(24));
    }
    // żywe kolory na wyspie (właściciel 26.12, 19:41: „kolory nie są żywe”)
    static void Kolory(Scene s)
    {
        string p = R + "Wyspa_Kolory.asset"; AssetDatabase.DeleteAsset(p); var pr = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(pr, p); T Skl<T>() where T : VolumeComponent { var c = pr.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, pr); return c; }
        Skl<UnityEngine.Rendering.Universal.Tonemapping>().mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.AgX); var k = Skl<UnityEngine.Rendering.Universal.ColorAdjustments>(); k.postExposure.Override(.10f); k.contrast.Override(16f); k.saturation.Override(16f); EditorUtility.SetDirty(pr);
        var g = new GameObject("Wyspa | kolory"); SceneManager.MoveGameObjectToScene(g, s); var v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = 40f; v.sharedProfile = pr;
    }
    static string Graj() { if (!File.Exists(X)) return "najpierw: zwyspa gra"; var s = EditorSceneManager.OpenScene(X, OpenSceneMode.Single); EditorSceneManager.OpenScene(S, OpenSceneMode.Additive); SceneManager.SetActiveScene(s); EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true; return "włączam samą wyspę"; }
    // próby na żywo, gdy terenu w grze nie widać
    static string Proba(string co)
    {
        var t = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(); if (!t) return "nie ma terenu w scenie"; var u = GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset; var k = Camera.main;
        switch (co) { case "inst0": t.drawInstanced = false; break; case "inst1": t.drawInstanced = true; break; case "mat": t.materialTemplate = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")); break; case "grd0": if (u) u.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled; break; case "grd1": if (u) u.gpuResidentDrawerMode = GPUResidentDrawerMode.InstancedDrawing; break; case "wlacz": t.enabled = false; t.enabled = true; t.Flush(); break; case "gl0": BraxWyspaGra.Glebia(false); break; case "gl1": BraxWyspaGra.Glebia(true); break; case "cien0": BraxRoslinyMM.Cienie = false; break; case "cien1": BraxRoslinyMM.Cienie = true; break; case "ros0": BraxRoslinyMM.Obraz = false; break; case "ros1": BraxRoslinyMM.Obraz = true; break; case "traw0": t.detailObjectDistance = 0f; break; case "traw1": t.detailObjectDistance = 90f; break; case "occ0": if (u) u.gpuResidentDrawerEnableOcclusionCullingInCameras = false; break; }
        return co + ": włączony " + t.isActiveAndEnabled + ", rysuje ziemię " + t.drawHeightmap + ", drzewa " + t.drawTreesAndFoliage + ", inst " + t.drawInstanced + ", dane " + (t.terrainData ? t.terrainData.size.ToString("F0") + " drzew " + t.terrainData.treeInstanceCount : "BRAK") + ", materiał " + (t.materialTemplate ? t.materialTemplate.shader.name : "brak") + ", warstwa " + t.gameObject.layer + ", grupa " + t.renderingLayerMask + ", dokładność " + t.heightmapPixelError + ", poz " + t.transform.position.ToString("F0") + " | kamera " + (k ? k.name + " maska " + k.cullingMask + " daleko " + k.farClipPlane.ToString("F0") : "brak") + " | GRD " + (u ? u.gpuResidentDrawerMode.ToString() : "?") + " | jakość " + QualitySettings.names[QualitySettings.GetQualityLevel()] + " nadpisania terenu " + QualitySettings.terrainQualityOverrides + " błąd " + QualitySettings.terrainPixelError;
    }
    // punkt wejścia tuż przed stopą trapu (bez otwierania miasta)
    static string PromWejscie(Scene s)
    {
        var ko = s.GetRootGameObjects().FirstOrDefault(x => x.name == "Wyspa | prom"); var rn = ko ? ko.GetComponentInChildren<BraxRejsStatku>(true) : null; if (!rn || !rn.trap || !rn.wejdz || !rn.zejdz) return "nie ma promu albo trapu"; var t = rn.trap;
        // w mieście trap to płaska kładka z podestu na nabrzeżu do burty; pomost wyspy podestu nie ma, więc kładka schodzi skosem prosto na jego deski, oparta na pomoście (zostaje na lądzie, gdy statek odpływa)
        float dl = 0f; foreach (var r in t.GetComponentsInChildren<MeshFilter>(true)) if (r.sharedMesh) { var q = r.sharedMesh.bounds; for (int i = 0; i < 8; i++) dl = Mathf.Max(dl, t.InverseTransformPoint(r.transform.TransformPoint(q.center + Vector3.Scale(q.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)))).z); }
        if (dl < .5f) return "trap ma dziwną długość " + dl; float x = rn.wejdz.cel.x, deski = W(new Vector3(0f, 3.48f, 0f)).y; var dol = new Vector3(x, deski + .06f, W(new Vector3(0f, 0f, -472.4f)).z); var gora = new Vector3(x, rn.wejdz.cel.y - .02f, rn.wejdz.cel.z + 1.9f); var d = gora - dol; var pi = t.parent && t.parent.name.StartsWith("trap |") ? t.parent : null; if (!pi) { pi = new GameObject("trap | na pomoście").transform; pi.localScale = t.lossyScale; } pi.name = "trap | na pomoście"; float sk = Mathf.Max(.01f, pi.lossyScale.x);
        pi.SetParent(ko.transform, true); pi.SetPositionAndRotation(dol, Quaternion.LookRotation(d.normalized, Vector3.up)); pi.localScale = new Vector3(sk, sk, d.magnitude / dl); t.SetParent(pi, false); t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
        var na = dol + new Vector3(0f, .02f, 1.9f); rn.wejdz.transform.position = na; rn.wejdz.promien = 3.4f; rn.zejdz.cel = na + new Vector3(0f, .05f, 1.2f); if (rn.bramkaKei) rn.bramkaKei.transform.position = dol + new Vector3(0f, .6f, .3f); foreach (var c in new Component[] { rn.wejdz, rn.zejdz, rn, t, pi }) EditorUtility.SetDirty(c); return "trap od " + dol.ToString("F1") + " do " + gora.ToString("F1") + ", długość " + d.magnitude.ToString("F1") + " (model " + dl.ToString("F1") + "), wejście " + na.ToString("F1");
    }
    // prom przy nabrzeżu wyspy (właściciel 26.12, 20:16): statek P&M AURELIA z miasta, burtą z trapem do pomostu; po wczytaniu nowego wycieczkowca kolegi podmienić
    static string Prom(bool spis)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "scena " + SceneManager.GetSceneAt(i).name + " ma niezapisane zmiany"; var m = EditorSceneManager.OpenScene(Miasto, OpenSceneMode.Single); try
        {
            var kan = m.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name.Contains("AURELIA") && !t.name.Contains("DIVINA")).ToList(); string op = string.Join("; ", kan.Take(12).Select(t => t.name + " < " + (t.parent ? t.parent.name : "-") + " siatek " + t.GetComponentsInChildren<MeshRenderer>(true).Length + " poz " + t.position.ToString("F0") + " obrót " + t.eulerAngles.y.ToString("F0") + " [" + string.Join(" ", t.GetComponents<MonoBehaviour>().Where(q => q).Select(q => q.GetType().Name)) + "]")); var st = kan.OrderByDescending(t => t.GetComponentsInChildren<MeshRenderer>(true).Length).FirstOrDefault(); if (spis || !st) return "kandydaci: " + op;
            var s = EditorSceneManager.OpenScene(S, OpenSceneMode.Additive); foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | prom").ToList()) Object.DestroyImmediate(x); SceneManager.SetActiveScene(s); var ko = new GameObject("Wyspa | prom"); SceneManager.MoveGameObjectToScene(ko, s); var g = Object.Instantiate(st.gameObject); g.name = st.name; g.transform.SetPositionAndRotation(st.position, st.rotation); g.transform.localScale = st.lossyScale; SceneManager.MoveGameObjectToScene(g, s); g.transform.SetParent(ko.transform, true); g.SetActive(true);
            // kadłub obrócony o ćwierć: w mieście nabrzeże jest po wschodniej stronie statku, tutaj po północnej
            Bounds Ob() { var b = new Bounds(); bool a = false; foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) { if (!r.enabled || r.bounds.size.magnitude > 400f) continue; if (!a) { b = r.bounds; a = true; } else b.Encapsulate(r.bounds); } return b; } var b0 = Ob(); g.transform.RotateAround(b0.center, Vector3.up, -90f); var b1 = Ob(); var cel = W(new Vector3(-20f, 0f, -480.6f)); g.transform.position += new Vector3(cel.x - b1.center.x, 0f, cel.z - b1.max.z); var b2 = Ob();
            // wejście, zejście i trap: w mieście prowadziły na tamto nabrzeże, tutaj na pomost
            string opT = ""; var rs = st.GetComponent<BraxRejsStatku>(); var rn = g.GetComponent<BraxRejsStatku>(); if (rs && rn)
            {
                Vector3 Prz(Vector3 w) => g.transform.TransformPoint(st.InverseTransformPoint(w)); float ob = Mathf.DeltaAngle(st.eulerAngles.y, g.transform.eulerAngles.y); rn.port = g.transform.position; float gora = W(new Vector3(0f, 3.48f, 0f)).y; opT = ", metrów " + rs.metrow.ToString("F2") + " wejście " + (rs.wejdz ? rs.wejdz.transform.position.ToString("F1") + " cel " + rs.wejdz.cel.ToString("F1") + " w statku " + rs.wejdz.transform.IsChildOf(st) : "brak") + ", zejście " + (rs.zejdz ? rs.zejdz.transform.position.ToString("F1") + " cel " + rs.zejdz.cel.ToString("F1") + " w statku " + rs.zejdz.transform.IsChildOf(st) : "brak");
                // trap i bramka burty stoją w mieście obok statku, nie w nim: bez kopii statek myśli, że nie jest zacumowany, i nie wpuszcza na pokład (22:02)
                Transform Kopia(Transform z) { if (!z || z.IsChildOf(st)) return null; var q = Object.Instantiate(z.gameObject); q.name = z.name; q.SetActive(z.gameObject.activeSelf); q.transform.SetPositionAndRotation(Prz(z.position), g.transform.rotation * Quaternion.Inverse(st.rotation) * z.rotation); q.transform.localScale = z.lossyScale; SceneManager.MoveGameObjectToScene(q, s); q.transform.SetParent(g.transform, true); return q.transform; }
                var kt = Kopia(rs.trap); if (kt) rn.trap = kt; var kb = rs.bramkaBurty ? Kopia(rs.bramkaBurty.transform) : null; if (kb) rn.bramkaBurty = kb.gameObject; opT += ", trap osobno " + (bool)kt + " (w mieście pod: " + (rs.trap && rs.trap.parent ? rs.trap.parent.name : "-") + "), bramka burty osobno " + (bool)kb;
                if (rs.wejdz && rs.zejdz)
                {
                    var na = Prz(rs.zejdz.cel); if (rs.trap) na.x = Prz(rs.trap.position).x; float keja = rs.zejdz.cel.y; na.y = gora + .05f; na.z = Mathf.Max(na.z, W(new Vector3(0f, 0f, -471.2f)).z); if (rn.wejdz && rn.wejdz.transform.IsChildOf(g.transform)) Object.DestroyImmediate(rn.wejdz.gameObject); var we = new GameObject("Wejście na prom"); we.transform.SetParent(ko.transform, false); we.transform.position = na; var wt = we.AddComponent<BraxTrapStatku>(); wt.statek = rn; wt.etykieta = rs.wejdz.etykieta; wt.cel = Prz(rs.wejdz.cel); wt.celKierunek = rs.wejdz.celKierunek + ob; wt.promien = Mathf.Max(3.2f, rs.wejdz.promien); wt.wysokosc = Mathf.Max(2.6f, rs.wejdz.wysokosc); rn.wejdz = wt;
                    BraxTrapStatku ze = rn.zejdz && rn.zejdz.transform.IsChildOf(g.transform) ? rn.zejdz : null; if (!ze) { var zo = new GameObject("Zejście na pomost"); zo.transform.SetParent(g.transform, false); zo.transform.position = Prz(rs.zejdz.transform.position); ze = zo.AddComponent<BraxTrapStatku>(); ze.etykieta = rs.zejdz.etykieta; ze.promien = rs.zejdz.promien; ze.wysokosc = rs.zejdz.wysokosc; } ze.statek = rn; ze.cel = na + new Vector3(0f, .05f, 1.2f); ze.celKierunek = 0f; rn.zejdz = ze;
                    if (!rn.bramkaKei || !rn.bramkaKei.transform.IsChildOf(ko.transform)) { var br = new GameObject("bramka na pomoście"); br.transform.SetParent(ko.transform, false); br.transform.position = na + Vector3.up * .6f; var bc = br.AddComponent<BoxCollider>(); bc.size = new Vector3(3f, 1.2f, .2f); br.SetActive(false); rn.bramkaKei = br; }
                    if (rn.trap) { var tr = rn.trap; float dl = 0f; foreach (var r in tr.GetComponentsInChildren<MeshFilter>(true)) if (r.sharedMesh) { var q = r.sharedMesh.bounds; for (int i = 0; i < 8; i++) dl = Mathf.Max(dl, tr.InverseTransformPoint(r.transform.TransformPoint(q.center + Vector3.Scale(q.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)))).z); } dl *= tr.lossyScale.z; float ka = Mathf.Asin(Mathf.Clamp((gora - keja) / Mathf.Max(dl, 1f), -.5f, .5f)) * Mathf.Rad2Deg; var pi = new GameObject("trap | podniesienie do pomostu").transform; pi.SetParent(tr.parent, false); pi.localPosition = tr.localPosition; pi.localRotation = tr.localRotation * Quaternion.Euler(-ka, 0f, 0f); pi.localScale = tr.localScale; tr.SetParent(pi, false); tr.localPosition = Vector3.zero; tr.localRotation = Quaternion.identity; tr.localScale = Vector3.one; opT += ", trap " + dl.ToString("F1") + " j. od " + tr.position.ToString("F1") + ", podniesiony o " + ka.ToString("F1") + "° (keja " + keja.ToString("F2") + ", pomost " + gora.ToString("F2") + ")"; }
                    opT += ", wchodzi się z " + na.ToString("F1") + " na " + wt.cel.ToString("F1");
                }
            }
            SceneManager.SetActiveScene(m); EditorSceneManager.SaveScene(s, S); return "statek " + st.name + ", obrys przed " + b0.size.ToString("F0") + ", teraz od " + b2.min.ToString("F1") + " do " + b2.max.ToString("F1") + opT;
        }
        finally { EditorSceneManager.OpenScene(X, OpenSceneMode.Single); }
    }
    static string Koniec() { EditorSceneManager.OpenScene(Miasto, OpenSceneMode.Single); return "otwarte miasto"; }
    static Vector3 W(Vector3 m) => Poz + m * K;
    static Transform Grupa(Scene s, string n, bool odNowa) { var g = s.GetRootGameObjects().FirstOrDefault(x => x.name == n); if (g && odNowa) { Object.DestroyImmediate(g); g = null; } if (!g) { g = new GameObject(n); SceneManager.MoveGameObjectToScene(g, s); } return g.transform; }

    static string Spis()
    {
        var l = new List<string>(); foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var m = r.sharedMaterial; if (m && m.shader.name.Contains("Morze") && r.bounds.size.x > 300f) l.Add(r.name + " " + m.name + " od " + r.bounds.min.ToString("F0") + " do " + r.bounds.max.ToString("F0")); }
        var z = AssetDatabase.LoadAssetAtPath<GameObject>(R + "Modele/budowle/1_przystan.glb"); string o = "przystań nie wczytana"; if (z) { var b = Obrys(z.transform); o = "przystań w pliku: środek " + b.center.ToString("F0") + " (ma być ok. -20, 5, -440)"; }
        return o + " | morza: " + string.Join("; ", l.Take(14));
    }
    static Bounds Obrys(Transform t) { var b = new Bounds(); bool j = false; foreach (var r in t.GetComponentsInChildren<MeshFilter>(true)) { if (!r.sharedMesh) continue; var q = r.sharedMesh.bounds; foreach (var u in new[] { q.min, q.max, new Vector3(q.min.x, q.min.y, q.max.z), new Vector3(q.max.x, q.max.y, q.min.z) }) { var p = r.transform.TransformPoint(u); if (!j) { b = new Bounds(p, Vector3.zero); j = true; } else b.Encapsulate(p); } } return b; }
    static Quaternion Obrot() { var z = AssetDatabase.LoadAssetAtPath<GameObject>(R + "Modele/budowle/1_przystan.glb"); return z && Obrys(z.transform).center.z > 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity; }
    static Texture2D Obraz(string p) { if (!File.Exists(R + p)) return null; var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); t.LoadImage(File.ReadAllBytes(R + p)); return t; }

    // ---------------- teren ----------------
    static string Teren(Scene s)
    {
        string ta = R + "Teren/WyspaTeren.asset"; AssetDatabase.DeleteAsset(ta); var d = new TerrainData { heightmapResolution = N, alphamapResolution = 2048, baseMapResolution = 1024 }; d.size = new Vector3(Bok, Zakres, Bok) * K; d.SetDetailResolution(2048, 32); AssetDatabase.CreateAsset(d, ta);
        var raw = File.ReadAllBytes(R + "Teren/wysokosc_4097_16bit.raw"); if (raw.Length != N * N * 2) return "zły rozmiar mapy wysokości " + raw.Length; const int Pas = 256; for (int z0 = 0; z0 < N; z0 += Pas) { int ile = Mathf.Min(Pas, N - z0); var h = new float[ile, N]; for (int z = 0; z < ile; z++) for (int x = 0; x < N; x++) { int i = ((z0 + z) * N + x) * 2; h[z, x] = (raw[i] | (raw[i + 1] << 8)) / 65535f; } d.SetHeightsDelayLOD(0, z0, h); } d.SyncHeightmap();
        int dziur = 0; var ot = Obraz("Teren/dziury_4096.png"); if (ot) { var p = ot.GetPixels32(); int r = d.holesResolution, w = ot.width; var pe = new bool[r, r]; for (int z = 0; z < r; z++) for (int x = 0; x < r; x++) if (!(pe[z, x] = p[z * w / r * w + x * w / r].r > 127)) dziur++; d.SetHoles(0, 0, pe); Object.DestroyImmediate(ot); }
        var tl = new List<TerrainLayer>(); foreach (var (n, kafel) in Warstwy)
        {
            string p = R + "Teren/warstwy/" + n; Typ(p + "_normalna.jpg", true); Typ(p + "_kolor.jpg", false); var w = new TerrainLayer { diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(p + "_kolor.jpg"), normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(p + "_normalna.jpg"), tileSize = Vector2.one * kafel * K, smoothness = .08f, metallic = 0f, normalScale = 1f }; AssetDatabase.DeleteAsset(p + ".terrainlayer"); AssetDatabase.CreateAsset(w, p + ".terrainlayer"); tl.Add(w);
        }
        d.terrainLayers = tl.ToArray(); int a = d.alphamapResolution, L = Warstwy.Length; var ma = new float[a, a, L]; for (int k = 0; k < L; k++) { var m = Obraz("Teren/maski_dokladne/" + Warstwy[k].n + ".png"); if (!m) continue; var p = m.GetPixels32(); int w = m.width, hh = m.height; for (int z = 0; z < a; z++) for (int x = 0; x < a; x++) ma[z, x, k] = p[Mathf.Min(hh - 1, z * hh / a) * w + Mathf.Min(w - 1, x * w / a)].r / 255f; Object.DestroyImmediate(m); }
        for (int z = 0; z < a; z++) for (int x = 0; x < a; x++) { float su = 0f; for (int k = 0; k < L; k++) su += ma[z, x, k]; if (su < 1e-3f) { ma[z, x, 1] = 1f; continue; } for (int k = 0; k < L; k++) ma[z, x, k] /= su; } d.SetAlphamaps(0, 0, ma);
        Grupa(s, "Wyspa | teren", true).gameObject.SetActive(true); var stary = s.GetRootGameObjects().FirstOrDefault(x => x.name == "Wyspa | teren"); Object.DestroyImmediate(stary); var go = Terrain.CreateTerrainGameObject(d); go.name = "Wyspa | teren"; SceneManager.MoveGameObjectToScene(go, s); go.transform.position = Poz + new Vector3(-Bok * .5f, Dol, -Bok * .5f) * K;
        var t = go.GetComponent<Terrain>(); t.drawInstanced = true; t.heightmapPixelError = 4f; t.treeDistance = 1500f; t.treeBillboardDistance = 1500f; t.detailObjectDistance = 90f; t.detailObjectDensity = 1f; var mt = GraphicsSettings.currentRenderPipeline ? GraphicsSettings.currentRenderPipeline.defaultTerrainMaterial : null; if (mt) t.materialTemplate = mt; EditorUtility.SetDirty(d);
        return "teren " + d.size.ToString("F0") + ", dziur " + dziur + ", warstw " + tl.Count + ", materiał " + (mt ? mt.name : "brak") + ", wysokość na pomoście " + (t.SampleHeight(W(new Vector3(-20f, 0f, -392f))) + go.transform.position.y).ToString("F1");
    }
    // piasek i ziemia świeciły jak mokre: obrazy nie mają przezroczystości, a shader brał ją za połysk
    static string Ziemia() { int n = 0; foreach (var (nz, _) in Warstwy) { var w = AssetDatabase.LoadAssetAtPath<TerrainLayer>(R + "Teren/warstwy/" + nz + ".terrainlayer"); if (!w) continue; w.smoothness = 0f; w.metallic = 0f; w.specular = Color.black; w.diffuseRemapMin = Vector4.zero; w.diffuseRemapMax = new Vector4(1f, 1f, 1f, 0f); var so = new SerializedObject(w); var q = so.FindProperty("m_SmoothnessSource"); if (q != null) { q.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); } EditorUtility.SetDirty(w); n++; } return "warstw bez połysku " + n; }
    static void Typ(string p, bool relief) { if (!(AssetImporter.GetAtPath(p) is TextureImporter i)) return; var c = relief ? TextureImporterType.NormalMap : TextureImporterType.Default; if (i.textureType == c && i.maxTextureSize == 2048) return; i.textureType = c; i.maxTextureSize = 2048; i.anisoLevel = 8; i.SaveAndReimport(); }

    // ---------------- modele i kolizje ----------------
    static string Modele(Scene s)
    {
        var kor = Grupa(s, "Wyspa | modele", true); kor.position = Poz; kor.localScale = Vector3.one * K; var ob = Obrot(); int ile = 0, lod = 0, kol = 0, nieCzyt = 0; var wy = new List<string>();
        foreach (var kat in new[] { "Modele/skaly", "Modele/budowle", "Modele/woda" }) foreach (var f in Directory.GetFiles(R + kat, "*.glb").OrderBy(x => x)) { var g = Wstaw(f, kor, ob); if (!g) { wy.Add("brak " + f); continue; } ile++; lod += Lod(g.transform, null); }
        var kk = new GameObject("kolizje").transform; kk.SetParent(kor, false); foreach (var f in Directory.GetFiles(R + "Kolizje", "*.glb")) { if (f.Contains("pojazdy")) continue; var g = Wstaw(f, kk, ob); if (!g) { wy.Add("brak " + f); continue; } foreach (var m in g.GetComponentsInChildren<MeshFilter>(true)) { if (!m.sharedMesh) continue; if (!m.sharedMesh.isReadable) nieCzyt++; m.gameObject.AddComponent<MeshCollider>().sharedMesh = m.sharedMesh; var r = m.GetComponent<MeshRenderer>(); if (r) r.enabled = false; kol++; } }
        var b = Obrys(kor); return "modeli " + ile + ", grup LOD " + lod + ", kolizji " + kol + (nieCzyt > 0 ? " (nieczytelnych " + nieCzyt + ")" : "") + ", obrót " + ob.eulerAngles.y + ", obrys " + (b.center - Poz).ToString("F0") + " " + b.size.ToString("F0") + (wy.Count > 0 ? " | " + string.Join(", ", wy) : "");
    }
    static GameObject Wstaw(string f, Transform kor, Quaternion ob) { var z = AssetDatabase.LoadAssetAtPath<GameObject>(f.Replace('\\', '/')); if (!z) return null; var g = (GameObject)PrefabUtility.InstantiatePrefab(z, kor); g.transform.localPosition = Vector3.zero; g.transform.localRotation = ob * z.transform.localRotation; return g; }
    // obiekt, który ma dzieci …_LOD0, …_LOD1, dostaje LODGroup; „odl” to jego odległości w metrach (dla roślin z rosliny_spis.json)
    static int Lod(Transform kor, float[] odl)
    {
        int ile = 0; foreach (var t in kor.GetComponentsInChildren<Transform>(true))
        {
            var d = new SortedDictionary<int, List<Renderer>>(); foreach (Transform c in t) { int i = c.name.LastIndexOf("_LOD"); if (i < 0 || !int.TryParse(c.name.Substring(i + 4), out int nr)) continue; if (!d.ContainsKey(nr)) d[nr] = new List<Renderer>(); d[nr].AddRange(c.GetComponentsInChildren<Renderer>(true)); } if (d.Count < 2) continue;
            var g = t.GetComponent<LODGroup>(); if (!g) g = t.gameObject.AddComponent<LODGroup>(); var pr = new[] { .30f, .10f, .006f }; var ll = d.Select((p, i) => new LOD(pr[Mathf.Min(i, 2)], p.Value.ToArray())).ToArray(); g.SetLODs(ll); g.RecalculateBounds(); if (odl != null) { float po = .95f; for (int i = 0; i < ll.Length; i++) { float h = Mathf.Clamp(g.size / (odl[Mathf.Min(i, odl.Length - 1)] * 1.1547f), .0008f, po - .002f); ll[i].screenRelativeTransitionHeight = h; po = h; } g.SetLODs(ll); } ile++;
        }
        return ile;
    }

    // ---------------- rośliny jako drzewa terenu ----------------
    [Serializable] sealed class Pien { public float promien = 0f, wysokosc = 0f; }
    static string Rosliny(Scene s)
    {
        var te = s.GetRootGameObjects().Select(g => g.GetComponent<Terrain>()).FirstOrDefault(t => t); if (!te) return "najpierw teren"; var inv = CultureInfo.InvariantCulture; string spis = File.ReadAllText(R + "Dane/rosliny_spis.json"); var w = File.ReadAllLines(R + "Dane/rozmieszczenie_roslin.csv").Skip(1).Select(l => l.Split(';')).Where(l => l.Length == 6).ToList(); foreach (var k in new[] { "Prefaby", "Prefaby/Mat" }) if (!AssetDatabase.IsValidFolder(R + k)) AssetDatabase.CreateFolder(k == "Prefaby" ? "Assets/WyspaZwierzat" : R + "Prefaby", k == "Prefaby" ? "Prefaby" : "Mat");
        var proto = new List<TreePrototype>(); var nr = new Dictionary<string, int>(); var brak = new List<string>(); int pni = 0; foreach (var n in w.Select(l => l[0]).Distinct()) { var pf = Roslina(n, spis, ref pni); if (!pf) { brak.Add(n); continue; } nr[n] = proto.Count; proto.Add(new TreePrototype { prefab = pf, bendFactor = 0f }); }
        var d = te.terrainData; d.SetTreeInstances(new TreeInstance[0], false); d.treePrototypes = proto.ToArray(); d.RefreshPrototypes(); float F(string x) => float.Parse(x, inv); var li = new List<TreeInstance>(w.Count); foreach (var l in w) { if (!nr.TryGetValue(l[0], out int i)) continue; float sk = F(l[5]) * K; li.Add(new TreeInstance { prototypeIndex = i, position = new Vector3((F(l[1]) + Bok * .5f) / Bok, (F(l[2]) - Dol) / Zakres, (F(l[3]) + Bok * .5f) / Bok), rotation = F(l[4]) * Mathf.Deg2Rad, heightScale = sk, widthScale = sk, color = Color.white, lightmapColor = Color.white }); }
        d.SetTreeInstances(li.ToArray(), false); EditorUtility.SetDirty(d); return "roślin " + li.Count + ", rodzajów " + proto.Count + ", z pniem do zderzeń " + pni + (brak.Count > 0 ? ", brak: " + string.Join(", ", brak) : "");
    }
    static GameObject Roslina(string n, string spis, ref int pni)
    {
        var glb = AssetDatabase.LoadAssetAtPath<GameObject>(R + "Modele/rosliny/" + n + ".glb"); if (!glb) return null; var ko = Object.Instantiate(glb); ko.name = n; try
        {
            var k = ko.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.Find(n + "_LOD0")); if (!k) return null; k.SetParent(null, true); k.name = n; k.position = Vector3.zero; if (k.gameObject != ko) Object.DestroyImmediate(ko); ko = k.gameObject;
            int a = spis.IndexOf("\"" + n + "\""); string op = a < 0 ? "" : spis.Substring(a, Mathf.Min(420, spis.Length - a)); float[] Lista(string klucz) { int i = op.IndexOf(klucz); if (i < 0) return null; int x = op.IndexOf('[', i), y = op.IndexOf(']', x); return op.Substring(x + 1, y - x - 1).Split(',').Select(q => float.Parse(q.Trim(), CultureInfo.InvariantCulture)).ToArray(); } float Liczba(string klucz) { int i = op.IndexOf("\"" + klucz + "\""); if (i < 0) return 0f; int x = op.IndexOf(':', i) + 1, y = op.IndexOfAny(new[] { ',', '}' }, x); return float.TryParse(op.Substring(x, y - x).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0f; }
            { var od = Lista("odleglosci_LOD_m"); if (od != null && od.Length > 0 && (n.StartsWith("dz_") || n.StartsWith("palma") || n.StartsWith("akacja") || n.StartsWith("baobab") || n.StartsWith("namorzyn"))) od[od.Length - 1] = 1700f; Lod(ko.transform, od); } int kon = op.IndexOf("}, \""); if (kon > 0) op = op.Substring(0, kon + 1); float pr = Liczba("promien"), wy = Liczba("wysokosc"); if (pr > .02f && wy > .3f) { var c = ko.AddComponent<CapsuleCollider>(); c.radius = pr; c.height = Mathf.Max(wy, pr * 2f); c.center = Vector3.up * c.height * .5f; pni++; }
            BraxWyspaWyglad.Ubierz(ko, n);
            return PrefabUtility.SaveAsPrefabAsset(ko, R + "Prefaby/" + n + ".prefab");
        }
        finally { if (ko) Object.DestroyImmediate(ko); }
    }

    // ---------------- trawa i podszyt z map gęstości ----------------
    static string Trawa(Scene s)
    {
        var te = s.GetRootGameObjects().Select(g => g.GetComponent<Terrain>()).FirstOrDefault(t => t); if (!te) return "najpierw teren"; var d = te.terrainData; var zest = new (string mapa, string[] m, float ile)[] { ("trawa_zielona", new[] { "trawa_zielona_1", "trawa_zielona_2" }, 2.2f), ("trawa_sucha", new[] { "trawa_sucha_1", "trawa_sucha_2" }, 1.8f), ("paprocie_niskie", new[] { "s_paprotka_01", "s_paprotka_03" }, .8f), ("podszyt", new[] { "s_podszyt_05", "s_podszyt_11" }, .8f) };
        var pp = new List<DetailPrototype>(); var mapy = new List<int[,]>(); var los = new System.Random(5); int r = d.detailResolution; foreach (var (mapa, m, ile) in zest)
        {
            var o = Obraz("Teren/gestosc_" + mapa + "_2048.png"); if (!o) continue; var px = o.GetPixels32(); foreach (var n in m)
            {
                GameObject pf = null; if (!pf) { var glb = AssetDatabase.LoadAssetAtPath<GameObject>(R + "Modele/rosliny/" + n + ".glb"); if (!glb) continue; var l0 = glb.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(q => q.name.Contains("_LOD1")) ?? glb.GetComponentsInChildren<MeshFilter>(true).First(); var g = new GameObject("det_" + n); g.AddComponent<MeshFilter>().sharedMesh = l0.sharedMesh; var mm = l0.GetComponent<MeshRenderer>().sharedMaterials; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterials = mm; mr.shadowCastingMode = ShadowCastingMode.Off; BraxWyspaWyglad.Ubierz(g, n); pf = PrefabUtility.SaveAsPrefabAsset(g, R + "Prefaby/det_" + n + ".prefab"); Object.DestroyImmediate(g); }
                pp.Add(new DetailPrototype { prototype = pf, usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit, minWidth = .8f * K, maxWidth = 1.25f * K, minHeight = .8f * K, maxHeight = 1.25f * K, noiseSpread = .2f, healthyColor = Color.white, dryColor = Color.white }); var t = new int[r, r]; for (int z = 0; z < r; z++) for (int x = 0; x < r; x++) { float g = px[z * o.height / r * o.width + x * o.width / r].r / 255f * ile / m.Length; t[z, x] = (int)g + (los.NextDouble() < g - (int)g ? 1 : 0); } mapy.Add(t);
            }
            Object.DestroyImmediate(o);
        }
        d.SetDetailScatterMode(DetailScatterMode.InstanceCountMode); d.detailPrototypes = pp.ToArray(); for (int i = 0; i < mapy.Count; i++) d.SetDetailLayer(0, 0, i, mapy[i]); EditorUtility.SetDirty(d); return "trawy rodzajów " + pp.Count;
    }

    // ---------------- zdjęcia kontrolne bez włączania gry ----------------
    static string Zdjecia()
    {
        var g = new GameObject("kamera próbna"); var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); try
        {
            var k = g.AddComponent<Camera>(); k.enabled = false; k.nearClipPlane = .1f; k.farClipPlane = 9000f; k.fieldOfView = 55f; k.targetTexture = rt; var u = g.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); u.renderPostProcessing = true; u.requiresDepthTexture = true; u.requiresColorTexture = true;
            var pk = new (string n, Vector3 a, Vector3 b)[] { ("statek", new Vector3(-90f, 26f, -640f), new Vector3(10f, 24f, -200f)), ("pomost", new Vector3(-20f, 5.6f, -400f), new Vector3(-10f, 9f, -250f)), ("gora", new Vector3(620f, 330f, -820f), new Vector3(0f, 40f, 0f)), ("lwy", new Vector3(-300f, 22f, -60f), new Vector3(-350f, 8f, 20f)), ("ladowisko", new Vector3(-352f, 5.2f, -226f), new Vector3(-300f, 12f, -120f)), ("glab", new Vector3(-196f, 40f, -120f), new Vector3(60f, 40f, 160f)) };
            var kad = new List<string>(); foreach (var (n, a, b) in pk) { g.transform.position = W(a); g.transform.LookAt(W(b)); for (int i = 0; i < 6; i++) k.Render(); var pr = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); RenderTexture.active = pr; File.WriteAllBytes(Path.Combine(BraxWindowsPraca.Katalog, "wz_" + n + ".jpg"), t.EncodeToJPG(88)); Object.DestroyImmediate(t); kad.Add(n); } k.targetTexture = null; return "zdjęcia " + string.Join(", ", kad);
        }
        finally { Object.DestroyImmediate(g); Object.DestroyImmediate(rt); }
    }

    // ---------------- zwierzęta w miejscach wyznaczonych przez kolegę, stadami ----------------
    [Serializable] sealed class ZPunkt { public float x = 0f, y = 0f, z = 0f, obrot_y = 0f; } [Serializable] sealed class ZGat { public string gatunek = "", typ = ""; public ZPunkt[] punkty = null; } [Serializable] sealed class ZPlik { public ZGat[] zwierzeta = null; }
    // gatunek u kolegi → prefab, ile sztuk w stadzie, ile młodych, jak szeroko, po jakim terenie wędruje
    static readonly (string gat, string pf, int ile, int mlode, float rozrzut, float teren)[] Kto = { ("slon", "Slon", 6, 2, 12f, 70f), ("zebra", "Zebra", 12, 3, 14f, 90f), ("zyrafa", "Zyrafa", 6, 2, 14f, 80f), ("hiena", "Hiena", 5, 0, 7f, 80f), ("tygrys", "Tygrys", 2, 0, 8f, 45f), ("krokodyl", "Krokodyl", 5, 0, 9f, 25f), ("malpa", "Malpa", 10, 3, 9f, 50f) };
    static string Zwierzeta(Scene s)
    {
        var kor = Grupa(s, "Wyspa | zwierzęta", true); var d = JsonUtility.FromJson<ZPlik>(File.ReadAllText(R + "Dane/zwierzeta_punkty.json")); if (d == null || d.zwierzeta == null) return "nie czytam miejsc zwierząt"; var wy = new List<string>(); var mod = s.GetRootGameObjects().FirstOrDefault(g => g.name == "Wyspa | modele"); var wody = mod ? mod.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("woda_") && r.bounds.size.y < 1.5f * K).Select(r => r.bounds).ToArray() : new Bounds[0];
        int blizej = 0; var droga = new List<Vector3>(); { var ms = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(R + "Dane/nawigacja_drogi_unity.json"), @"\[\s*(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)\s*\]"); for (int i = 0; i < ms.Count && i < 2600; i += 6) { float F(int k) => float.Parse(ms[i].Groups[k].Value, CultureInfo.InvariantCulture); droga.Add(new Vector3(F(1), F(2), F(3))); } }
        foreach (var (gat, pf, ile, mlode, rozrzut, teren) in Kto)
        {
            var wz = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Zwierzeta/" + pf + "/" + pf + ".prefab"); if (!wz) { wy.Add("brak prefabu " + pf); continue; } var pun = d.zwierzeta.Where(q => q.gatunek == gat || q.gatunek.StartsWith(gat + " ")).SelectMany(q => q.punkty ?? new ZPunkt[0]).Select(p => new Vector3(p.x, p.y, p.z)).ToList(); int st = 0;
            while (pun.Count > 0) { var sr = pun[0]; var gr = pun.Where(p => (p - sr).magnitude < 130f).ToList(); pun.RemoveAll(p => gr.Contains(p)); sr = gr.Aggregate(Vector3.zero, (a, b) => a + b) / gr.Count; var naj = gr.OrderBy(p => (p - sr).sqrMagnitude).First(); var g = new GameObject("Stado | " + pf + " " + (++st)); g.transform.SetParent(kor, false); g.transform.position = W(naj);
                // stada mają być widać z jeepa (właściciel 26.12, 21:22): te dalekie podchodzą na ok. 30 m od drogi, krokodyle zostają przy wodzie
                if (pf != "Krokodyl" && droga.Count > 0) { var dr = droga.OrderBy(q => (q.x - naj.x) * (q.x - naj.x) + (q.z - naj.z) * (q.z - naj.z)).First(); var od = new Vector3(naj.x - dr.x, 0f, naj.z - dr.z); if (od.magnitude > 34f) { var cel = dr + od.normalized * 30f; var tr = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).FirstOrDefault(x => x); var pw = W(new Vector3(cel.x, 0f, cel.z)); if (tr) { pw.y = tr.SampleHeight(pw) + tr.transform.position.y; if (pw.y > Poz.y + 1.5f && !wody.Any(w => pw.x > w.min.x && pw.x < w.max.x && pw.z > w.min.z && pw.z < w.max.z && w.max.y > pw.y - .2f)) { g.transform.position = pw; blizej++; } } } }
                var c = g.AddComponent<Stado>(); c.wzor = wz; c.ile = Mathf.Min(ile, Mathf.Max(2, gr.Count + 2)); c.mlode = Mathf.Min(mlode, c.ile / 3); c.rozrzut = rozrzut * K; c.teren = teren * K; c.skala = K; c.zasieg = 380f; float po = Poz.y; foreach (var b in wody) { var q = b; q.Expand(new Vector3(120f, 0f, 120f)); if (g.transform.position.x > q.min.x && g.transform.position.x < q.max.x && g.transform.position.z > q.min.z && g.transform.position.z < q.max.z && Mathf.Abs(b.max.y - g.transform.position.y) < 14f) po = Mathf.Max(po, b.max.y); } c.poziomWody = po; if (st >= 3) break; }
            wy.Add(pf + " stad " + st);
        }
        return string.Join(", ", wy) + ", wód " + wody.Length + ", bliżej drogi " + blizej + " (punktów drogi " + droga.Count + ")";
    }

    // spis stad w grze; „stado:N” stawia gracza na drodze najbliżej stada i obraca kamerę na zwierzęta (tylko do moich sprawdzianów)
    static List<Vector3> Droga() { var droga = new List<Vector3>(); var ms = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(R + "Dane/nawigacja_drogi_unity.json"), @"\[\s*(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)\s*\]"); for (int i = 0; i < ms.Count && i < 2600; i += 3) { float F(int k) => float.Parse(ms[i].Groups[k].Value, CultureInfo.InvariantCulture); droga.Add(W(new Vector3(F(1), F(2), F(3)))); } return droga; }
    static string Stada(string co)
    {
        if (!Application.isPlaying) return "najpierw graj"; var wsz = Object.FindObjectsByType<Stado>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(x => x.name).ToArray(); var g = BraxChampionsGry.Gracz; if (!g) return "nie ma gracza"; var dr = Droga();
        Vector3 Srodek(Stado q) { var z = q.Sztuki.Where(x => x).Select(x => x.transform.position).ToList(); return z.Count > 0 ? z.Aggregate(Vector3.zero, (a, b) => a + b) / z.Count : q.transform.position; }
        if (co.StartsWith("stado:"))
        {
            int nr = int.Parse(co.Substring(6)); if (nr < 0 || nr >= wsz.Length) return "nie ma stada " + nr; var c = Srodek(wsz[nr]); var d = dr.OrderBy(q => (q.x - c.x) * (q.x - c.x) + (q.z - c.z) * (q.z - c.z)).First(); var k = c - d; k.y = 0f; float yaw = Mathf.Atan2(-k.x, -k.z) * Mathf.Rad2Deg; var pp = d + Vector3.up * 1.5f; RaycastHit h; if (Physics.Raycast(d + Vector3.up * 40f, Vector3.down, out h, 90f, ~0, QueryTriggerInteraction.Ignore)) pp = h.point + Vector3.up * .3f; g.TravelTo(pp, yaw);
            var t = g.GetType(); foreach (var (n, w) in new[] { ("yaw", yaw), ("pitch", 5f), ("distance", 6f) }) { var f = t.GetField(n, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public); if (f != null) f.SetValue(g, w); } return wsz[nr].name + ", z drogi " + d.ToString("F0") + " do stada " + k.magnitude.ToString("F0") + " j., kierunek " + yaw.ToString("F0");
        }
        return string.Join(" | ", wsz.Select((q, i) => { var c = Srodek(q); float od = dr.Min(x => Mathf.Sqrt((x.x - c.x) * (x.x - c.x) + (x.z - c.z) * (x.z - c.z))); var zy = q.Sztuki.Where(x => x).ToList(); var re = zy.SelectMany(x => x.GetComponentsInChildren<Renderer>()).ToList(); return i + " " + q.name.Replace("Stado | ", "") + " " + c.ToString("F0") + " od drogi " + od.ToString("F0") + " sztuk " + zy.Count + "/" + q.ile + " czynnych " + zy.Count(x => x.gameObject.activeInHierarchy) + " widać " + re.Count(r => r.isVisible) + "/" + re.Count + (zy.Count > 0 && re.Count > 0 ? " wys " + re.Max(r => r.bounds.size.y).ToString("F1") + " nad ziemią " + (re.Min(r => r.bounds.min.y) - c.y).ToString("F1") : ""); }));
    }

    // ---------------- morze wokół wyspy ----------------
    static string Morze(Scene s)
    {
        Material zr = null; float naj = 0f; bool jest = false; foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var m = r.sharedMaterial; if (!m || r.gameObject.scene == s || !m.shader.name.Contains("Morze") || m.IsKeywordEnabled("_PLYCIZNA")) continue; var b = r.bounds; if (b.size.x * b.size.z > naj) { naj = b.size.x * b.size.z; zr = m; } if (b.min.x < Poz.x - 1300f && b.max.x > Poz.x + 1300f && b.min.z < Poz.z - 1300f && b.max.z > Poz.z + 1300f) jest = true; }
        var k = Grupa(s, "Wyspa | morze", true); if (jest) return "morze miasta sięga pod wyspę, nic nie dokładam"; if (!zr) return "nie widzę materiału morza w otwartej scenie";
        const int n = 160; const float bok = 9000f; var v = new Vector3[(n + 1) * (n + 1)]; var u = new Vector2[v.Length]; var no = new Vector3[v.Length]; var tr = new int[n * n * 6]; for (int z = 0, i = 0; z <= n; z++) for (int x = 0; x <= n; x++, i++) { v[i] = new Vector3((x / (float)n - .5f) * bok, 0f, (z / (float)n - .5f) * bok); u[i] = new Vector2(x / (float)n, z / (float)n); no[i] = Vector3.up; } for (int z = 0, t = 0; z < n; z++) for (int x = 0; x < n; x++) { int i = z * (n + 1) + x; tr[t++] = i; tr[t++] = i + n + 1; tr[t++] = i + 1; tr[t++] = i + 1; tr[t++] = i + n + 1; tr[t++] = i + n + 2; }
        var me = new Mesh { name = "morze wyspy", indexFormat = IndexFormat.UInt32, vertices = v, uv = u, normals = no, triangles = tr }; me.RecalculateTangents(); me.RecalculateBounds(); string p = R + "morze_wyspy.asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(me, p); k.position = Poz; k.gameObject.AddComponent<MeshFilter>().sharedMesh = me; var mr = k.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = zr; mr.shadowCastingMode = ShadowCastingMode.Off; return "morze z materiału " + zr.name + " / " + zr.shader.name;
    }
}
#endif
