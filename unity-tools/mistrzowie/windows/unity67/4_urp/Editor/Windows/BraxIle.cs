// ILE CO KOSZTUJE NA KLATKĘ (29.12.2026, właściciel: „klatek ma być 50”, „nic na oko”). Pilot w czasie gry: „ile” → po kolei wyłącza jedną rzecz, mierzy 80 klatek i włącza ją z powrotem;
// wynik w pilot/ile.txt: czas klatki, głównego wątku, wątku rysowania i karty. „ile spis” → ile czego jest w scenie. Obraz w czasie pomiaru mruga, więc tylko gdy właściciel nie gra.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class BraxIle
{
    static string Kat => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot"));
    sealed class P { public string n; public Action nie, tak; }
    static readonly List<P> plan = new List<P>(); static int nr, kl; static double s0, s1, s2, s3; static int ile; static readonly StringBuilder b = new StringBuilder(); static readonly FrameTiming[] ft = new FrameTiming[1]; static int ostatnia; static double bazowy;
    static int Czekaj = 30, Mierz = 80; static float? trzymaj; static MonoBehaviour pad;
    static BraxIle() { EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.ExitingPlayMode) Koniec("przerwane"); }; }
    static void Koniec(string co) { if (plan.Count == 0) return; EditorApplication.update -= Krok; if (nr < plan.Count) try { plan[nr].tak(); } catch (Exception e) { Debug.LogWarning("BRAX_ILE " + e.Message); } plan.Clear(); trzymaj = null; if (pad) pad.enabled = true; pad = null; b.Append(co).Append('\n'); File.WriteAllText(Path.Combine(Kat, "ile.txt"), b.ToString()); Debug.Log("BRAX_ILE " + co); }

    static GameObject Gracz() { var g = Object.FindAnyObjectByType<BraxGymPlayer>(); return g ? g.gameObject : null; }
    static void Zachow<T>(string n, Func<List<T>> kto, Func<T, bool> jest, Action<T, bool> ustaw) where T : Object { List<T> l = null; plan.Add(new P { n = n, nie = () => { l = kto().Where(x => x && jest(x)).ToList(); foreach (var x in l) ustaw(x, false); b.Append("   (").Append(l.Count).Append(" szt.)\n"); }, tak = () => { if (l != null) foreach (var x in l) if (x) ustaw(x, true); l = null; } }); }
    static List<T> Wszystkie<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude).ToList();
    static void Skrypt(string typ) => Zachow<MonoBehaviour>("skrypt " + typ, () => Wszystkie<MonoBehaviour>().Where(x => x.GetType().Name == typ).ToList(), x => x.enabled, (x, t) => x.enabled = t);

    public static string Start(string co)
    {
        if (!Application.isPlaying) return "najpierw graj"; if (co == "spis") return Spis(); if (co == "kto") return Kto(); if (plan.Count > 0) return "już mierzę"; Czekaj = 30; Mierz = 80; if (co == "kierunki") return Kierunki(); if (co.StartsWith("ciezkie")) return Ciezkie(co.Length > 7 ? float.Parse(co.Substring(7)) : 0f); b.Clear(); b.Append("ILE CO KOSZTUJE ").Append(DateTime.Now.ToString("HH:mm:ss")).Append("  (ms na klatkę: całość | główny wątek | wątek rysowania | karta; w nawiasie oszczędność całości)\n");
        void Nic() => plan.Add(new P { n = "WSZYSTKO WŁĄCZONE", nie = () => { }, tak = () => { } }); var gr = Gracz(); bool Jego(Component c) => gr && c.transform.IsChildOf(gr.transform);
        Nic();
        Zachow<SkinnedMeshRenderer>("skóra postaci (bez gracza)", () => Wszystkie<SkinnedMeshRenderer>().Where(x => !Jego(x)).ToList(), x => x.enabled, (x, t) => x.enabled = t);
        Zachow<Animator>("animacje (bez gracza)", () => Wszystkie<Animator>().Where(x => !Jego(x)).ToList(), x => x.enabled, (x, t) => x.enabled = t);
        Zachow<Animation>("animacje stare", () => Wszystkie<Animation>(), x => x.enabled, (x, t) => x.enabled = t);
        { var tryb = SimulationMode.FixedUpdate; plan.Add(new P { n = "fizyka", nie = () => { tryb = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script; }, tak = () => Physics.simulationMode = tryb }); }
        Zachow<Canvas>("ekrany UI", () => Wszystkie<Canvas>(), x => x.enabled, (x, t) => x.enabled = t);
        Nic();
        Zachow<Light>("cień słońca", () => Wszystkie<Light>().Where(x => x.type == LightType.Directional && x.shadows != LightShadows.None).ToList(), x => true, (x, t) => x.shadows = t ? LightShadows.Soft : LightShadows.None);
        Zachow<Light>("lampy", () => Wszystkie<Light>().Where(x => x.type != LightType.Directional).ToList(), x => x.enabled, (x, t) => x.enabled = t);
        foreach (var d in Resources.FindObjectsOfTypeAll<ScriptableRendererData>()) foreach (var f in d.rendererFeatures) { if (!f || !f.isActive) continue; var ff = f; plan.Add(new P { n = "dodatek " + d.name + " / " + f.name, nie = () => ff.SetActive(false), tak = () => ff.SetActive(true) }); }
        // ustawienia rysowania na karcie: małe rzeczy z daleka (procent wysokości ekranu), odrzucanie zasłoniętych, przyciemnienie z samej głębi
        var u = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (u)
        {
            foreach (var pr in new[] { .15f, .3f, .6f, 1.2f }) { float st = 0; plan.Add(new P { n = "małe rzeczy z daleka poniżej " + pr + " % ekranu", nie = () => { st = u.smallMeshScreenPercentage; b.Append(" [było ").Append(st).Append("]"); u.smallMeshScreenPercentage = pr; }, tak = () => u.smallMeshScreenPercentage = st }); }
            plan.Add(new P { n = "BEZ odrzucania zasłoniętych", nie = () => u.gpuResidentDrawerEnableOcclusionCullingInCameras = false, tak = () => u.gpuResidentDrawerEnableOcclusionCullingInCameras = true });
            Nic();
        }
        { float lb = 0; plan.Add(new P { n = "szczegóły LOD 3,4 → 2", nie = () => { lb = QualitySettings.lodBias; QualitySettings.lodBias = 2f; }, tak = () => QualitySettings.lodBias = lb }); }
        { bool sm = false; plan.Add(new P { n = "doczytywanie tekstur", nie = () => { sm = QualitySettings.streamingMipmapsActive; Texture.streamingTextureDiscardUnusedMips = false; QualitySettings.streamingMipmapsActive = false; }, tak = () => QualitySettings.streamingMipmapsActive = sm }); }
        Nic();
        foreach (var t in new[] { "BraxChampionsTrawa3D", "BraxZycie", "BraxTouchControls", "BraxGymPlayer", "BraxChampionsFontanna", "BraxPlaza", "BraxFlagaMM", "BraxChampionsWydajnosc", "BraxChampionsKlad", "BraxBrudMM", "BraxChampionsPoolSwimVolume" }) Skrypt(t);
        // wszystkie własne skrypty, które mają OnGUI (stare okna Unity liczą się dwa razy na klatkę)
        Zachow<MonoBehaviour>("skrypty z OnGUI", () => Wszystkie<MonoBehaviour>().Where(x => x.GetType().GetMethod("OnGUI", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic) != null).ToList(), x => x.enabled && !Jego(x), (x, t) => x.enabled = t);
        Nic();
        foreach (var k in UnityEngine.SceneManagement.SceneManager.GetSceneByName("Mistrzowie_Explore").GetRootGameObjects()) { var kk = k; if (!k.activeInHierarchy || gr && gr.transform.IsChildOf(k.transform)) continue; int nn = k.GetComponentsInChildren<Renderer>().Length; if (nn < 60) continue; Zachow<Renderer>("obraz: " + k.name + " (" + nn + ")", () => kk.GetComponentsInChildren<Renderer>().ToList(), x => x.enabled, (x, t) => x.enabled = t); }
        Zachow<Renderer>("obraz: wszystkie dzielnice", () => Wszystkie<Renderer>().Where(x => x.gameObject.scene.name != "Mistrzowie_Explore" && x.gameObject.scene.name != "DontDestroyOnLoad").ToList(), x => x.enabled, (x, t) => x.enabled = t);
        Nic(); nr = 0; kl = 0; bazowy = 0; ostatnia = Time.frameCount; EditorApplication.update -= Krok; EditorApplication.update += Krok; Wlacz(); return "mierzę " + plan.Count + " rzeczy";
    }
    static void Wlacz() { L("Batches Count"); L("Draw Calls Count"); L("SetPass Calls Count"); L("Triangles Count"); kl = 0; ile = 0; s0 = s1 = s2 = s3 = 0; b.Append(plan[nr].n); try { plan[nr].nie(); } catch (Exception e) { b.Append(" BŁĄD ").Append(e.Message); } }
    static readonly Dictionary<string, Unity.Profiling.ProfilerRecorder> licz = new Dictionary<string, Unity.Profiling.ProfilerRecorder>();
    static long L(string n) { if (!licz.TryGetValue(n, out var r) || !r.Valid) licz[n] = r = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, n, 4); return r.Valid ? r.LastValue : -1; }
    static void Krok()
    {
        if (plan.Count == 0 || Time.frameCount == ostatnia) return; ostatnia = Time.frameCount; kl++; if (trzymaj.HasValue) { var gp = Object.FindAnyObjectByType<BraxGymPlayer>(); if (gp) Kat2(gp).SetValue(gp, trzymaj.Value); } FrameTimingManager.CaptureFrameTimings(); if (kl <= Czekaj) return;
        s0 += Time.unscaledDeltaTime * 1000.0; if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { s1 += ft[0].cpuMainThreadFrameTime; s2 += ft[0].cpuRenderThreadFrameTime; s3 += ft[0].gpuFrameTime; } ile++; if (ile < Mierz) return;
        double c = s0 / ile; bool wsz = plan[nr].n == "WSZYSTKO WŁĄCZONE"; b.Append(": ").Append(c.ToString("F1")).Append(" | ").Append((s1 / ile).ToString("F1")).Append(" | ").Append((s2 / ile).ToString("F1")).Append(" | ").Append((s3 / ile).ToString("F1")).Append("  {paczek ").Append(L("Batches Count")).Append(", zleceń ").Append(L("Draw Calls Count")).Append(", zmian ").Append(L("SetPass Calls Count")).Append(", trójk. ").Append(L("Triangles Count") / 1000000).Append(" mln}"); if (!wsz) b.Append("   (").Append((bazowy - c).ToString("+0.0;-0.0")).Append(')'); else bazowy = c; b.Append('\n');
        try { plan[nr].tak(); } catch (Exception e) { b.Append("   BŁĄD powrotu ").Append(e.Message).Append('\n'); } nr++; if (nr >= plan.Count) { Koniec("koniec"); return; } Wlacz();
    }
    static System.Reflection.FieldInfo Kat2(object g) => g.GetType().GetField("yaw", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
    // jeden kierunek trzymany na sztywno (pad na ten czas nie działa): która część miasta zleca najwięcej
    static string Ciezkie(float kat)
    {
        var g = Object.FindAnyObjectByType<BraxGymPlayer>(); if (!g) return "nie ma gracza"; Czekaj = 14; Mierz = 30; trzymaj = kat; pad = Object.FindAnyObjectByType<BraxTouchControls>(); if (pad) pad.enabled = false; b.Clear(); b.Append("CIĘŻKI KIERUNEK ").Append(kat).Append(" z ").Append(g.transform.position.ToString("F0")).Append(' ').Append(DateTime.Now.ToString("HH:mm:ss")).Append('\n');
        void Nic() => plan.Add(new P { n = "WSZYSTKO WŁĄCZONE", nie = () => { }, tak = () => { } }); bool Jego(Component c) => c.transform.IsChildOf(g.transform); Nic();
        void Pokaz(string n, Func<List<Renderer>> kto) => Zachow<Renderer>(n, () => kto().Where(x => !Jego(x)).ToList(), x => !x.forceRenderingOff, (x, t) => x.forceRenderingOff = !t);
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) { var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); if (sc.name == "Mistrzowie_Explore") continue; Pokaz("scena " + sc.name, () => Wszystkie<Renderer>().Where(x => x.gameObject.scene == sc).ToList()); }
        Pokaz("scena DontDestroyOnLoad", () => Wszystkie<Renderer>().Where(x => x.gameObject.scene.name == "DontDestroyOnLoad").ToList()); Pokaz("skóra postaci", () => Wszystkie<SkinnedMeshRenderer>().Cast<Renderer>().ToList()); Pokaz("rzeczy z LODGroup", () => Wszystkie<LODGroup>().SelectMany(x => x.GetLODs()).SelectMany(x => x.renderers).Where(x => x).Distinct().ToList()); Pokaz("z blokiem ustawień", () => Wszystkie<Renderer>().Where(x => x.HasPropertyBlock()).ToList()); Pokaz("nie-siatki (cząstki, napisy, smugi)", () => Wszystkie<Renderer>().Where(x => !(x is MeshRenderer) && !(x is SkinnedMeshRenderer)).ToList()); Pokaz("niestatyczne siatki", () => Wszystkie<MeshRenderer>().Where(x => !x.gameObject.isStatic).Cast<Renderer>().ToList()); Nic();
        foreach (var k in UnityEngine.SceneManagement.SceneManager.GetSceneByName("Mistrzowie_Explore").GetRootGameObjects()) { var kk = k; if (!k.activeInHierarchy || g.transform.IsChildOf(k.transform)) continue; int nn = k.GetComponentsInChildren<Renderer>().Length; if (nn < 40) continue; Pokaz("korzeń " + k.name + " (" + nn + ")", () => kk.GetComponentsInChildren<Renderer>().ToList()); }
        Skrypt("BraxChampionsTrawa3D"); Skrypt("BraxTrybunyMM"); Skrypt("BraxChampionsRafa"); Skrypt("BraxNocMM"); Skrypt("BraxMokrzyMM"); Skrypt("BraxRoslinyMM"); Nic(); var u = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (u)
        {
            foreach (var pr in new[] { .3f, .8f }) { float st = 0; plan.Add(new P { n = "małe rzeczy poniżej " + pr + " %", nie = () => { st = u.smallMeshScreenPercentage; u.smallMeshScreenPercentage = pr; }, tak = () => u.smallMeshScreenPercentage = st }); }
            plan.Add(new P { n = "BEZ odrzucania zasłoniętych", nie = () => u.gpuResidentDrawerEnableOcclusionCullingInCameras = false, tak = () => u.gpuResidentDrawerEnableOcclusionCullingInCameras = true }); plan.Add(new P { n = "BEZ rysowania na karcie (GRD)", nie = () => u.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled, tak = () => u.gpuResidentDrawerMode = GPUResidentDrawerMode.InstancedDrawing });
        }
        var cechy = Resources.FindObjectsOfTypeAll<ScriptableRendererData>().SelectMany(d => d.rendererFeatures).Where(f => f && f.isActive && (f.GetType().Name.Contains("Reflection") || f.GetType().Name.Contains("Occlusion"))).ToList(); plan.Add(new P { n = "bez odbić i przyciemnienia (bez przebiegu głębi)", nie = () => { foreach (var f in cechy) f.SetActive(false); }, tak = () => { foreach (var f in cechy) f.SetActive(true); } });
        Nic(); nr = 0; bazowy = 0; ostatnia = Time.frameCount; EditorApplication.update -= Krok; EditorApplication.update += Krok; Wlacz(); return "mierzę " + plan.Count + " rzeczy";
    }
    // ten sam punkt, osiem stron świata: gdzie jest najciężej
    static string Kierunki()
    {
        var g = Object.FindAnyObjectByType<BraxGymPlayer>(); var f = g ? Kat2(g) : null; if (f == null) return "nie ma kamery gracza"; b.Clear(); b.Append("KIERUNKI z ").Append(g.transform.position.ToString("F0")).Append(' ').Append(DateTime.Now.ToString("HH:mm:ss")).Append("  (ms: całość | główny | rysowanie | karta)\n"); float y0 = (float)f.GetValue(g);
        for (int i = 0; i < 8; i++) { float y = i * 45f; plan.Add(new P { n = "kąt " + y, nie = () => f.SetValue(g, y), tak = () => f.SetValue(g, y0) }); } nr = 0; ostatnia = Time.frameCount; bazowy = 0; EditorApplication.update -= Krok; EditorApplication.update += Krok; Wlacz(); return "mierzę 8 stron";
    }
    // co jest w kadrze: ile rzeczy, ile RÓŻNYCH par siatka–materiał (tyle zleceń dostaje karta w każdym przebiegu) i z której części miasta. W grze z kamery gracza; bez gry „ile kto x y z kąt”
    public static string Kto(Vector3? skad = null, float kat = 0f)
    {
        var k = Camera.main; Vector3 oko; float pole, kt; Plane[] pl; if (skad.HasValue) { oko = skad.Value; pole = 55f; kt = kat; var rz = Matrix4x4.Perspective(pole, 16f / 9f, .1f, 18000f) * (Matrix4x4.TRS(oko, Quaternion.Euler(4f, kat, 0f), new Vector3(1f, 1f, -1f))).inverse; pl = GeometryUtility.CalculateFrustumPlanes(rz); } else { if (!k) return "nie ma kamery"; oko = k.transform.position; pole = k.fieldOfView; kt = k.transform.eulerAngles.y; pl = GeometryUtility.CalculateFrustumPlanes(k); }
        float wys = 2f * Mathf.Tan(pole * .5f * Mathf.Deg2Rad); var t = new StringBuilder("W KADRZE z ").Append(oko.ToString("F0")).Append(" kąt ").Append(kt.ToString("F0")).Append('\n'); var prog = new[] { .1f, .2f, .4f, .8f, 1.6f, 3.2f, 6.4f, 1000f }; var il = new int[8]; var pary = new HashSet<(Mesh, int, Material)>[8]; for (int i = 0; i < 8; i++) pary[i] = new HashSet<(Mesh, int, Material)>(); var tr = new long[8];
        var kor = new Dictionary<string, G>(); var rodz = new Dictionary<string, G>(); var wszP = new HashSet<(Mesh, int, Material)>(); int rm = 0; var lodP = new Dictionary<LODGroup, HashSet<Renderer>>(); var ma = new HashSet<Renderer>();
        foreach (var lg in Wszystkie<LODGroup>()) { var lods = lg.GetLODs(); float odl = Vector3.Distance(oko, lg.transform.TransformPoint(lg.localReferencePoint)); var ls = lg.transform.lossyScale; float rel = lg.size * Mathf.Max(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z)) / (odl * wys) * QualitySettings.lodBias; int akt = -1; for (int i = 0; i < lods.Length; i++) if (rel >= lods[i].screenRelativeTransitionHeight) { akt = i; break; } var tak = new HashSet<Renderer>(); if (akt >= 0) foreach (var r in lods[akt].renderers) if (r) tak.Add(r); for (int i = 0; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r && !tak.Contains(r)) ma.Add(r); }
        foreach (var r in Wszystkie<MeshRenderer>())
        {
            if (!r.enabled || r.forceRenderingOff || ma.Contains(r) || !GeometryUtility.TestPlanesAABB(pl, r.bounds)) continue; var mf = r.GetComponent<MeshFilter>(); var me = mf ? mf.sharedMesh : null; if (!me) continue; float d = Mathf.Max(1f, Vector3.Distance(oko, r.bounds.center)), pct = r.bounds.size.magnitude / (d * wys) * 100f; int w = Array.FindIndex(prog, x => pct < x); if (w < 0) w = 7; long tt = 0; for (int i = 0; i < me.subMeshCount; i++) tt += me.GetIndexCount(i) / 3; il[w]++; tr[w] += tt; rm++;
            var g1 = r.transform; while (g1.parent && g1.parent.parent) g1 = g1.parent; string kn = r.gameObject.scene.name.Replace("Mistrzowie_", "") + " / " + r.transform.root.name + (g1 != r.transform.root ? " / " + g1.name : ""); string rn = r.GetComponentInParent<LODGroup>() ? "z LODGroup" : r.GetComponentInParent<Rigidbody>() ? "Rigidbody" : r.GetComponentInParent<MonoBehaviour>() ? "skrypt " + r.GetComponentInParent<MonoBehaviour>().GetType().Name : "zwykła"; rn += r.HasPropertyBlock() ? " + blok" : "";
            if (!kor.TryGetValue(kn, out var z)) kor[kn] = z = new G(); if (!rodz.TryGetValue(rn, out var y)) rodz[rn] = y = new G(); z.n++; y.n++; z.tr += tt; y.tr += tt; if (pct < .4f) { z.male++; y.male++; } var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { var q = (me, Mathf.Min(i, me.subMeshCount - 1), ms[i]); wszP.Add(q); pary[w].Add(q); z.p.Add(q); y.p.Add(q); }
        }
        t.Append("razem ").Append(rm).Append(" rzeczy, różnych par siatka–materiał ").Append(wszP.Count).Append(" (tyle zleceń na przebieg)\n"); for (int i = 0; i < 8; i++) t.Append("  poniżej ").Append(prog[i]).Append(" % ekranu: ").Append(il[i]).Append(" rzeczy, zleceń ").Append(pary[i].Count).Append(", trójkątów ").Append(tr[i] / 1000).Append("k\n");
        t.Append("--- rodzaje\n"); foreach (var x in rodz.OrderByDescending(x => x.Value.p.Count).Take(40)) t.Append("  zleceń ").Append(x.Value.p.Count).Append(", rzeczy ").Append(x.Value.n).Append(", małych ").Append(x.Value.male).Append(", ").Append(x.Value.tr / 1000).Append("k trójk. | ").Append(x.Key).Append('\n');
        t.Append("--- miejsca\n"); foreach (var x in kor.OrderByDescending(x => x.Value.p.Count).Take(140)) t.Append("  zleceń ").Append(x.Value.p.Count).Append(", rzeczy ").Append(x.Value.n).Append(", małych ").Append(x.Value.male).Append(", ").Append(x.Value.tr / 1000).Append("k trójk. | ").Append(x.Key).Append('\n'); File.WriteAllText(Path.Combine(Kat, "ile_kto.txt"), t.ToString()); return "w kadrze " + rm + " rzeczy, zleceń " + wszP.Count;
    }
    sealed class G { public int n, male; public long tr; public readonly HashSet<(Mesh, int, Material)> p = new HashSet<(Mesh, int, Material)>(); }
    static string Spis()
    {
        var t = new StringBuilder(); var sm = Wszystkie<SkinnedMeshRenderer>(); t.Append("skóra: ").Append(sm.Count).Append(" czynnych, widać ").Append(sm.Count(x => x.isVisible)).Append(", poza ekranem liczone ").Append(sm.Count(x => x.updateWhenOffscreen)).Append(", kości ").Append(sm.Sum(x => x.bones.Length)).Append(", wierzchołków ").Append(sm.Sum(x => x.sharedMesh ? (long)x.sharedMesh.vertexCount : 0) / 1000).Append("k\n");
        var an = Wszystkie<Animator>(); t.Append("animatory: ").Append(an.Count).Append(", czynne ").Append(an.Count(x => x.enabled)).Append(", zawsze liczone ").Append(an.Count(x => x.enabled && x.cullingMode == AnimatorCullingMode.AlwaysAnimate)).Append('\n');
        var rb = Wszystkie<Rigidbody>(); t.Append("bryły: ").Append(rb.Count).Append(", ruchome ").Append(rb.Count(x => !x.isKinematic)).Append(", nie śpią ").Append(rb.Count(x => !x.IsSleeping())).Append("; kolizji ").Append(Wszystkie<Collider>().Count).Append(", krok fizyki ").Append(Time.fixedDeltaTime).Append(" s\n");
        var r = Wszystkie<Renderer>(); t.Append("rysowane: ").Append(r.Count).Append(", widać ").Append(r.Count(x => x.isVisible)).Append(", rzuca cień ").Append(r.Count(x => x.enabled && x.shadowCastingMode != ShadowCastingMode.Off)).Append("; lampy ").Append(Wszystkie<Light>().Count(x => x.enabled)).Append(", sondy ").Append(Wszystkie<ReflectionProbe>().Count).Append("; rdzeni ").Append(SystemInfo.processorCount).Append(" ").Append(SystemInfo.processorType).Append('\n');
        t.Append("skrypty:\n"); foreach (var g in Wszystkie<MonoBehaviour>().Where(x => x && x.enabled).GroupBy(x => x.GetType()).Where(g => new[] { "Update", "LateUpdate", "FixedUpdate", "OnGUI" }.Any(m => g.Key.GetMethod(m, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic) != null)).OrderByDescending(g => g.Count()).Take(70)) t.Append("  ").Append(g.Count()).Append(" × ").Append(g.Key.Name).Append('\n');
        t.Append("sceny: "); for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) t.Append(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).name).Append(", "); File.WriteAllText(Path.Combine(Kat, "ile_spis.txt"), t.ToString()); return "spis w ile_spis.txt";
    }
}
