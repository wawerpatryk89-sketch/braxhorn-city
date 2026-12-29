#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// PRACA W UNITY BEZ BUDOWANIA (zasada właściciela 25.12.2026 20:11: „pracujemy pod Unity i tam sprawdzamy grę”).
// Menu MIASTO MISTRZÓW: „Przygotuj” raz ustawia projekt do grania w edytorze, „GRAJ” włącza grę od ekranu startowego.
// PILOT: katalog BRAXHORN\pilot obok projektu. Claude zapisuje tam polecenie z krótkiej, stałej listy (odswiez, przygotuj, graj, wejdz, stop, zdjecie, pora, idz, kamera, miejsca, cecha, obraz, odbite, rozowe, profil, pogoda, mat, aa, wgraj, ustawienia, swiatlo, stan),
// a edytor odpowiada w wynik.txt i dziennik.txt. Wyłącznik: menu MIASTO MISTRZÓW → Pilot Claude’a.
[InitializeOnLoad]
public static class BraxWindowsPraca
{
    const string Start = "Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Start.unity", M = "MIASTO MISTRZÓW/", Pil = M + "Pilot Claude’a";
    public static string Katalog => Kat;
    static string Kat => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot"));
    static string ostatnie = ""; static double nast; static readonly object zamek = new object(); static readonly List<string> bufor = new List<string>(); static bool Pilot { get => EditorPrefs.GetBool("BraxPilot", true); set => EditorPrefs.SetBool("BraxPilot", value); }

    static BraxWindowsPraca()
    {
        ostatnie = EditorPrefs.GetString("BraxPilotOstatnie", ""); EditorApplication.update -= Tick; EditorApplication.update += Tick; Application.logMessageReceivedThreaded -= Dziennik; Application.logMessageReceivedThreaded += Dziennik;
        EditorApplication.playModeStateChanged += s => Dopisz("TRYB " + s); foreach (var x in SessionState.GetString("BraxPilotKolejka", "").Split('\n')) if (x != "") Kolejka.Enqueue(x); SessionState.EraseString("BraxPilotKolejka"); AssemblyReloadEvents.beforeAssemblyReload += () => SessionState.SetString("BraxPilotKolejka", string.Join("\n", Kolejka)); EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.playModeStartScene == null && File.Exists(Start)) EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Start); };
    }

    // pomiar fasad: na jakiej wysokości i co ile metrów są krawędzie szyb (z tego robimy piętra i pokoje za szkłem)
    static string Okna()
    {
        var b = new System.Text.StringBuilder(); int n = 0; foreach (var s in BraxNocMM.Szyby())
        {
            using var md = MeshUtility.AcquireReadOnlyMeshData(s.m); var d = md[0]; var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v); var op = d.GetSubMesh(s.sub); var ix = new Unity.Collections.NativeArray<int>(op.indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(ix, s.sub, true); var m = s.sklejona ? Matrix4x4.identity : s.r.localToWorldMatrix;
            var ys = new Dictionary<int, float>(); var ps = new Dictionary<(int, int), float>(); for (int i = 0; i + 2 < ix.Length; i += 3) for (int q = 0; q < 3; q++)
            {
                Vector3 a = m.MultiplyPoint3x4(v[ix[i + q]]), c = m.MultiplyPoint3x4(v[ix[i + (q + 1) % 3]]); float poz = new Vector2(a.x - c.x, a.z - c.z).magnitude, pio = Mathf.Abs(a.y - c.y);
                if (pio < .01f && poz > .2f) { int k = Mathf.RoundToInt(a.y * 100f); ys[k] = (ys.TryGetValue(k, out float x) ? x : 0f) + poz; } else if (poz < .01f && pio > .3f) { var k = (Mathf.RoundToInt(a.x * 100f), Mathf.RoundToInt(a.z * 100f)); ps[k] = (ps.TryGetValue(k, out float x) ? x : 0f) + pio; }
            }
            var o = s.r.bounds; b.Append("# ").Append(s.r.name).Append(" | ").Append(s.m.name).Append(" | ").Append(s.r.sharedMaterials.Length > s.sub ? s.r.sharedMaterials[Mathf.Min(s.sub, s.r.sharedMaterials.Length - 1)]?.name : "?").Append(" | ").Append(s.r.gameObject.scene.name).Append(" | ").Append(o.min).Append(o.max).Append(" | trójkątów ").Append(ix.Length / 3).AppendLine();
            b.Append("y ").AppendLine(string.Join(" ", ys.OrderBy(x => x.Key).Where(x => x.Value > 1f).Take(400).Select(x => x.Key + ":" + x.Value.ToString("0")))); b.Append("p ").AppendLine(string.Join(" ", ps.OrderByDescending(x => x.Value).Take(300).Select(x => x.Key.Item1 + "," + x.Key.Item2 + ":" + x.Value.ToString("0")))); n++; v.Dispose(); ix.Dispose();
        }
        File.WriteAllText(Path.Combine(Kat, "okna.txt"), b.ToString()); return "fasad " + n;
    }

    [MenuItem(M + "1. Przygotuj projekt do grania", priority = 1)]
    public static void Przygotuj()
    {
        foreach (var f in new[] { "Assets/Resources/BraxContentBase.json", "Assets/Resources/BraxContentDane.json", "Assets/StreamingAssets/BraxContent" }) if (AssetDatabase.AssetPathExists(f)) AssetDatabase.DeleteAsset(f);
        BraxWindowsBuild.Pad(); if (AssetImporter.GetAtPath("Assets/Windows/Plugins/x86_64/SDL2.dll") is PluginImporter sdl) { sdl.SetCompatibleWithEditor(true); sdl.SetEditorData("OS", "Windows"); sdl.SetEditorData("CPU", "x86_64"); sdl.SaveAndReimport(); }      // pad także w edytorze
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64) Debug.LogWarning("BRAX_PRACA platforma projektu to " + EditorUserBuildSettings.activeBuildTarget);
        PlayerSettings.runInBackground = true; PlayerSettings.colorSpace = ColorSpace.Linear; EditorSettings.spritePackerMode = SpritePackerMode.Disabled;
        int q0 = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.streamingMipmapsActive = true; QualitySettings.streamingMipmapsMemoryBudget = 7168; QualitySettings.streamingMipmapsMaxLevelReduction = 2; QualitySettings.streamingMipmapsAddAllCameras = true; QualitySettings.lodBias = 3.4f; QualitySettings.antiAliasing = 4; } QualitySettings.SetQualityLevel(q0, false);
        if (!File.Exists(Start))
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var cam = new GameObject("Kamera ekranu startowego").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0; cam.allowHDR = false; cam.allowMSAA = false;
            new GameObject("BRAXHORN ekran startowy").AddComponent<BraxStart>(); EditorSceneManager.SaveScene(s, Start);
        }
        var sceny = new[] { Start, BraxChampionsExplorer.ScenePath }.Concat(BraxChampionsPodzial.Sceny()).ToArray(); EditorBuildSettings.scenes = sceny.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Start); AssetDatabase.SaveAssets(); EditorPrefs.SetBool("BraxPrzygotowane", true); Debug.Log("BRAX_PRACA gotowe do grania, scen " + sceny.Length);
    }
    [MenuItem(M + "2. GRAJ  (Play)", priority = 2)] public static void Graj() { if (!File.Exists(Start) || EditorBuildSettings.scenes.Length < 10) Przygotuj(); EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Start); EditorApplication.isPlaying = true; }
    [MenuItem(M + "3. STOP", priority = 3)] public static void Stop() => EditorApplication.isPlaying = false;
    [MenuItem(M + "4. Pokaż ekran wczytywania (próba)", priority = 4)] public static void Proba() { if (!Application.isPlaying) Debug.LogWarning("BRAX_PRACA najpierw 2. GRAJ, a na ekranie startowym 4. Pokaż"); else if (!BraxInterfejs.Proba()) Debug.LogWarning("BRAX_PRACA próba działa z ekranu startowego"); }
    [MenuItem(Pil, priority = 20)] static void Przelacz() => Pilot = !Pilot; [MenuItem(Pil, true)] static bool PrzelaczStan() { Menu.SetChecked(Pil, Pilot); return true; }

    // ---------------- pilot ----------------
    static void Dziennik(string t, string slad, LogType typ)
    {
        if (typ == LogType.Log && !t.StartsWith("BRAX")) return; string l = DateTime.Now.ToString("HH:mm:ss ") + typ + " " + t; if (typ == LogType.Exception || typ == LogType.Error || typ == LogType.Assert) l += "\n    " + string.Join("\n    ", (slad ?? "").Split('\n').Take(5)); lock (zamek) if (bufor.Count < 400) bufor.Add(l);
    }
    static void Dopisz(string l) { lock (zamek) bufor.Add(DateTime.Now.ToString("HH:mm:ss ") + l); }
    static void Tick()
    {
        if (!Pilot || EditorApplication.timeSinceStartup < nast) return; nast = EditorApplication.timeSinceStartup + 1.0;
        try
        {
            Directory.CreateDirectory(Kat); string dz = Path.Combine(Kat, "dziennik.txt"); lock (zamek) if (bufor.Count > 0) { if (File.Exists(dz) && new FileInfo(dz).Length > 4000000) File.Delete(dz); File.AppendAllLines(dz, bufor); bufor.Clear(); }
            string p = Path.Combine(Kat, "polecenie.txt"); if (!File.Exists(p) || EditorApplication.isCompiling) return; string t = File.ReadAllText(p).Trim(); if (t == "" || t == ostatnie) return; ostatnie = t; EditorPrefs.SetString("BraxPilotOstatnie", t);
            var linie = t.Split('\n').Select(x => x.Trim()).Where(x => x != "").ToArray(); string nr = linie[0]; if (linie.Length > 1 && linie[1] == "odnowa") { Kolejka.Clear(); czekajDo = 0; } foreach (var l in linie.Skip(1)) if (l != "odnowa") Kolejka.Enqueue(nr + "|" + l);
        }
        catch (IOException) { }
        finally { if (Kolejka.Count > 0 && EditorApplication.timeSinceStartup >= czekajDo && (!BraxFilmMM.Trwa || Kolejka.Peek().Contains("|film stop"))) { var x = Kolejka.Dequeue(); string w; try { w = Wykonaj(x.Substring(x.IndexOf('|') + 1)); } catch (Exception e) { w = "BŁĄD " + e.Message + " @ " + string.Join(" < ", (e.StackTrace ?? "").Split('\n').Take(5).Select(l => l.Trim())); } File.AppendAllText(Path.Combine(Kat, "wynik.txt"), DateTime.Now.ToString("HH:mm:ss ") + x + " → " + w + "\n"); } }
    }
    // Zamknięta paczka od kolegi (wyspa, arena, postać) z GitHuba do BRAXHORN\\paczki\\<nazwa>. Tylko gałęzie tego repozytorium, tylko stałe skrypty z folderu „pobieranie”; klucz.xml zostaje na komputerze.
    // Otwartą paczkę przenosi z BRAXHORN\\paczki\\<nazwa> do Assets. Niczego nie nadpisuje: gdy taki plik już jest, zatrzymuje się przed zmianą.
    static string Wstaw(string nazwa)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; if (!System.Text.RegularExpressions.Regex.IsMatch(nazwa, "^[a-z0-9-]{2,40}$")) return "zła nazwa"; string zr = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "paczki", nazwa)); if (!Directory.Exists(zr)) return "nie ma " + zr;
        if (Directory.Exists(Path.Combine(zr, "Assets"))) zr = Path.Combine(zr, "Assets"); string baza = Path.GetFullPath(Application.dataPath); // bez źródeł Blendera (foldery z ~), bez GLB, gdy ta sama postać jest w FBX, i bez cudzych skryptów
        var pliki = Directory.GetFiles(zr, "*", SearchOption.AllDirectories).Where(f => !f.Contains("~" + Path.DirectorySeparatorChar) && !f.EndsWith(".cs") && !(f.EndsWith(".glb") && Directory.GetFiles(Path.GetDirectoryName(f), "*.fbx").Length > 0)).ToArray(); var jest = pliki.Where(f => File.Exists(Path.Combine(baza, f.Substring(zr.Length + 1)))).ToList(); if (jest.Count > 0) return "już są w projekcie, nic nie ruszam: " + jest.Count + ", np. " + jest[0].Substring(zr.Length + 1);
        long b = 0; foreach (var f in pliki) { string cel = Path.Combine(baza, f.Substring(zr.Length + 1)); Directory.CreateDirectory(Path.GetDirectoryName(cel)); File.Copy(f, cel); b += new FileInfo(cel).Length; } AssetDatabase.Refresh(); return "plików " + pliki.Length + ", " + (b >> 20) + " MB";
    }
    // model zwierzęcia prosto z gałęzi kolegi (tylko jego folder i tylko plik GLB)
    static string NoweZwierze(string n)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; if (!System.Text.RegularExpressions.Regex.IsMatch(n, "^[A-Za-z]{2,24}$")) return "zła nazwa"; string cel = Path.Combine(Application.dataPath, "Zwierzeta", n, n + ".glb"); if (!Directory.Exists(Path.GetDirectoryName(cel))) return "najpierw wgraj skrypty " + n;
        using (var h = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromMinutes(4) }) { var d = h.GetByteArrayAsync("https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/miasto-zwierzeta/Assets/Zwierzeta/" + n + "/" + n + ".glb").GetAwaiter().GetResult(); if (d.Length < 100000 || d[0] != 'g' || d[1] != 'l') return "to nie jest model"; if (File.Exists(cel) && new FileInfo(cel).Length == d.Length) return "już jest taki sam"; int map = Mapy(d, Path.Combine(Path.GetDirectoryName(cel), "Tekstury")); File.WriteAllBytes(cel, d); AssetDatabase.Refresh(); return n + " " + (d.Length >> 20) + " MB, map " + map; }
    }
    // mapy z środka pliku GLB obok jako PNG: z samego GLB Unity bierze je bez kompresji (300 MB na zwierzę), z folderu Tekstury skompresowane
    [Serializable] sealed class GlbObraz { public string name = ""; public int bufferView = -1; } [Serializable] sealed class GlbWidok { public int byteOffset = 0, byteLength = 0; } [Serializable] sealed class GlbOpis { public GlbObraz[] images = null; public GlbWidok[] bufferViews = null; }
    static int Mapy(byte[] b, string kat)
    {
        int n = BitConverter.ToInt32(b, 12), dane = 28 + n, ile = 0; var j = JsonUtility.FromJson<GlbOpis>(System.Text.Encoding.UTF8.GetString(b, 20, n)); if (j == null || j.images == null) return 0; Directory.CreateDirectory(kat);
        foreach (var o in j.images) { if (o.bufferView < 0 || !System.Text.RegularExpressions.Regex.IsMatch(o.name ?? "", "^[A-Za-z0-9_-]{2,60}$")) continue; var v = j.bufferViews[o.bufferView]; if (dane + v.byteOffset + v.byteLength > b.Length || b[dane + v.byteOffset + 1] != 'P') continue; var c = new byte[v.byteLength]; Buffer.BlockCopy(b, dane + v.byteOffset, c, 0, c.Length); File.WriteAllBytes(Path.Combine(kat, o.name + ".png"), c); ile++; } return ile;
    }
    static string Pobierz(string galaz, string nazwa)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(nazwa, "^[a-z0-9-]{2,40}$") || !System.Text.RegularExpressions.Regex.IsMatch(galaz, "^[a-z0-9/-]{2,80}(/[A-Za-z]{2,30})?$")) return "zła nazwa";
        string br = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..")), pob = Path.Combine(br, "pobieranie"), cel = Path.Combine(br, "paczki", nazwa); if (Directory.Exists(cel)) return "już jest w " + cel; Directory.CreateDirectory(Path.Combine(br, "paczki")); bool stary = galaz.Contains("/"); // starszy format (spakuj.py): galaz to „gałąź/Folder”
        string arg = stary ? "-File \"" + Path.Combine(pob, "pobierz.ps1") + "\" -Zrodlo \"https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/" + galaz + "\" -Cel \"" + cel + "\" -Pobrane \"" + Path.Combine(pob, "pobrane_" + nazwa) + "\"" : "-File \"" + Path.Combine(pob, "pobierz_paczke.ps1") + "\" -Galaz " + galaz + " -Nazwa " + nazwa;
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass " + arg) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = pob }); return "pobieram do " + cel;
    }
    static readonly Queue<string> Kolejka = new Queue<string>(); static double czekajDo; static Action zwMetoda;
    static void Pole(BraxGymPlayer g, string n, float v) => typeof(BraxGymPlayer).GetField(n, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(g, v);
    // materiały, których shader nie działa na URP (rysują się na różowo), z miejscem, gdzie stoją
    static string Rozowe()
    {
        var b = new System.Text.StringBuilder(); var bylo = new HashSet<Material>(); foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>()) foreach (var m in r.sharedMaterials)
        {
            if (!m) { if (r.enabled && r.bounds.size.magnitude > 4f) b.AppendLine("BRAK MATERIAŁU | " + r.name + " | " + r.transform.root.name + " | " + r.bounds.center.ToString("F0")); continue; }
            if (!bylo.Add(m)) continue; string tag = m.GetTag("RenderPipeline", false, ""), lm = m.shader.name; bool zly = !m.shader.isSupported || lm.StartsWith("Hidden/InternalError") || lm == "Standard" || lm.StartsWith("Standard (") || lm.StartsWith("Legacy") || lm.StartsWith("Nature/") || ShaderUtil.ShaderHasError(m.shader);
            if (zly) b.AppendLine(lm + " | " + m.name + " | " + AssetDatabase.GetAssetPath(m) + " | " + r.name + " | " + r.transform.root.name + " | " + r.bounds.center.ToString("F0") + " | " + r.bounds.size.ToString("F0"));
        }
        File.WriteAllText(Path.Combine(Kat, "rozowe.txt"), b.ToString()); return "materiałów " + bylo.Count + ", złych linii " + b.ToString().Split('\n').Length;
    }
    // co zjada czas procesora: suma własnego czasu każdej funkcji z ostatnich klatek
    static string Profil()
    {
        UnityEngine.Profiling.Profiler.enabled = false; UnityEditorInternal.ProfilerDriver.enabled = false; int k = UnityEditorInternal.ProfilerDriver.lastFrameIndex, p = Mathf.Max(UnityEditorInternal.ProfilerDriver.firstFrameIndex, k - 40), n = 0; var w = new Dictionary<string, float>(); var c = new Dictionary<string, float>(); float razem = 0f;
        for (int f = p; f <= k; f++) using (var v = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(f, 0, UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime, false))
        {
            if (v == null || !v.valid) continue; n++; razem += v.frameTimeMs; var stos = new Stack<int>(); stos.Push(v.GetRootItemID()); var dz = new List<int>();
            while (stos.Count > 0) { int id = stos.Pop(); string na = v.GetItemName(id); w.TryGetValue(na, out float x); w[na] = x + v.GetItemColumnDataAsFloat(id, UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime); c.TryGetValue(na, out x); c[na] = x + v.GetItemColumnDataAsFloat(id, UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime); if (v.HasItemChildren(id)) { v.GetItemChildren(id, dz); foreach (var d in dz) stos.Push(d); } }
        }
        var rw = new Dictionary<string, float>(); float rr = 0f; int rn = 0; for (int f = p; f <= k; f++) for (int th = 1; th < 40; th++) using (var v = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(f, th, UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime, false)) { if (v == null || !v.valid) break; if (v.threadName != "Render Thread") continue; rn++; var stos = new Stack<int>(); stos.Push(v.GetRootItemID()); var dz = new List<int>(); while (stos.Count > 0) { int id = stos.Pop(); string na = v.GetItemName(id); float t = v.GetItemColumnDataAsFloat(id, UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime); rw.TryGetValue(na, out float x); rw[na] = x + t; if (!na.Contains("Idle") && !na.Contains("Wait") && !na.Contains("Semaphore")) rr += t; if (v.HasItemChildren(id)) { v.GetItemChildren(id, dz); foreach (var d in dz) stos.Push(d); } } break; }
        if (n == 0) return "brak klatek"; var b = new System.Text.StringBuilder("klatek " + n + ", średnio " + (razem / n).ToString("F1") + " ms\n--- własny czas\n"); foreach (var x in w.OrderByDescending(x => x.Value).Take(45)) b.AppendLine((x.Value / n).ToString("F2") + " ms | " + x.Key); b.AppendLine("--- razem z podrzędnymi"); foreach (var x in c.OrderByDescending(x => x.Value).Take(60)) b.AppendLine((x.Value / n).ToString("F2") + " ms | " + x.Key);
        if (rn > 0) { b.AppendLine("--- wątek rysowania, praca " + (rr / rn).ToString("F1") + " ms"); foreach (var x in rw.OrderByDescending(x => x.Value).Take(30)) b.AppendLine((x.Value / rn).ToString("F2") + " ms | " + x.Key); } File.WriteAllText(Path.Combine(Kat, "profil.txt"), b.ToString()); return "średnio " + (razem / n).ToString("F1") + " ms, wątek rysowania " + (rn > 0 ? (rr / rn).ToString("F1") : "?") + " ms";
    }
    // kto poza Unity używa karty graficznej: licznik Windows (tylko odczyt), wynik po ok. 4 s w kto_karta.txt
    static string KtoKarta()
    {
        var p = new System.Diagnostics.Process(); p.StartInfo = new System.Diagnostics.ProcessStartInfo("typeperf", "\"\\GPU Engine(*)\\Utilization Percentage\" -sc 3 -si 1") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true }; p.EnableRaisingEvents = true; p.Start(); string kat = Kat; int ja = System.Diagnostics.Process.GetCurrentProcess().Id;
        System.Threading.Tasks.Task.Run(() =>
        {
            string t = p.StandardOutput.ReadToEnd(); var l = t.Split('\n').Where(x => x.StartsWith("\"")).ToList(); var b = new System.Text.StringBuilder("Unity to pid " + ja + "\n"); if (l.Count > 1) { var n = l[0].Split(new[] { "\",\"" }, StringSplitOptions.None); var w = new Dictionary<string, float>(); foreach (var r in l.Skip(1)) { var c = r.Split(new[] { "\",\"" }, StringSplitOptions.None); for (int i = 1; i < c.Length && i < n.Length; i++) { var m = System.Text.RegularExpressions.Regex.Match(n[i], @"pid_(\d+)_.*engtype_([^)]*)"); if (!m.Success || !float.TryParse(c[i].Trim('"', '\r', ' '), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) || v <= 0f) continue; string k = m.Groups[1].Value + " " + m.Groups[2].Value; w.TryGetValue(k, out float q); w[k] = q + v / (l.Count - 1); } } foreach (var q in w.OrderByDescending(x => x.Value).Take(25)) { string na = "?"; try { na = System.Diagnostics.Process.GetProcessById(int.Parse(q.Key.Split(' ')[0])).ProcessName; } catch { } b.AppendLine(q.Value.ToString("F1") + " % " + na + " " + q.Key); } } else b.Append(t); File.WriteAllText(Path.Combine(kat, "kto_karta.txt"), b.ToString());
        }); return "mierzę, wynik w kto_karta.txt";
    }
    // po „profil 1”: co dzieje się w wątku rysowania między nazwanymi miejscami (dziury dłuższe niż 0,4 ms), z trzech ostatnich klatek
    static string Luki()
    {
        UnityEngine.Profiling.Profiler.enabled = false; UnityEditorInternal.ProfilerDriver.enabled = false; int k = UnityEditorInternal.ProfilerDriver.lastFrameIndex; var b = new System.Text.StringBuilder();
        for (int f = k - 3; f < k; f++) for (int th = 0; th < 40; th++) using (var v = UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(f, th))
        {
            if (v == null || !v.valid) break; if (v.threadName != "Render Thread") continue; b.AppendLine("== klatka " + f + " " + v.frameTimeMs.ToString("F1") + " ms, próbek " + v.sampleCount); int n = v.sampleCount; double kon = -1; string byl = "początek"; double zero = v.frameStartTimeMs;
            for (int i = 1; i < n; i++) { if (v.GetSampleChildrenCount(i) > 0) { string na = v.GetSampleName(i); double s0 = v.GetSampleStartTimeMs(i) - zero; if (v.GetSampleTimeMs(i) > .4f) b.AppendLine("   [" + s0.ToString("F1") + "] " + na + " " + v.GetSampleTimeMs(i).ToString("F1") + " ms, w środku " + v.GetSampleChildrenCount(i)); if (kon >= 0 && s0 - kon > .4) b.AppendLine("  DZIURA " + (s0 - kon).ToString("F1") + " ms po „" + byl + "”, przed „" + na + "”"); if (s0 > kon) { kon = s0; byl = na; } continue; } string nz = v.GetSampleName(i); double s = v.GetSampleStartTimeMs(i) - zero, d = v.GetSampleTimeMs(i); if (kon >= 0 && s - kon > .4) b.AppendLine("  DZIURA " + (s - kon).ToString("F1") + " ms po „" + byl + "”, przed „" + nz + "” [" + s.ToString("F1") + "]"); if (d > .4) b.AppendLine("  [" + s.ToString("F1") + "] " + nz + " " + d.ToString("F1") + " ms"); if (s + d > kon) { kon = s + d; byl = nz; } }
            break;
        }
        File.WriteAllText(Path.Combine(Kat, "luki.txt"), b.ToString()); return "zapisane luki.txt, znaków " + b.Length;
    }
    // spis budynków i miejsc z położeniem, żeby pilot wiedział, dokąd iść
    static void Miejsca()
    {
        var b = new System.Text.StringBuilder(); for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) foreach (var r in UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).GetRootGameObjects()) { Miejsce(b, r.transform, 0); }
        File.WriteAllText(Path.Combine(Kat, "miejsca.txt"), b.ToString());
    }
    static void Miejsce(System.Text.StringBuilder b, Transform t, int p)
    {
        var rs = t.GetComponentsInChildren<Renderer>(false); if (rs.Length == 0) return; var o = rs[0].bounds; foreach (var r in rs) o.Encapsulate(r.bounds); if (o.size.magnitude < 6f) return;
        b.AppendLine(new string(' ', p * 2) + t.name + " | " + o.center.ToString("F0") + " | " + o.size.ToString("F0") + " | siatek " + rs.Length); if (p < 2) foreach (Transform d in t) Miejsce(b, d, p + 1);
    }
    static float L(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static string Wykonaj(string l)
    {
        var c = l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); var g = Application.isPlaying ? BraxChampionsGry.Gracz : null;
        switch (c[0])
        {
            case "odswiez": AssetDatabase.Refresh(); return "ok";
            case "przygotuj": Przygotuj(); return "ok";
            case "graj": Graj(); return "ok";
            case "stop": Stop(); return "ok";
            case "wgraj": if (c.Length > 1) return BraxPaczka.Wgraj(c[1]); BraxPaczka.Wgraj(); return "ok";
            case "ustawienia": BraxURP.Ustawienia(); return "ok";
            case "swiatlo": BraxURP.Raport(); return "ok";
            case "wejdz": return Application.isPlaying && BraxInterfejs.Wejdz() ? "ok" : "najpierw ekran startowy";
            case "proba": return Application.isPlaying && BraxInterfejs.Proba() ? "ok" : "najpierw graj i ekran startowy";
            case "czekaj": czekajDo = EditorApplication.timeSinceStartup + Mathf.Clamp(L(c[1]), 0f, 300f); return "ok";
            case "zdjecie": { string n = new string(c[1].Where(q => char.IsLetterOrDigit(q) || q == '_' || q == '-').ToArray()); ScreenCapture.CaptureScreenshot(Path.Combine(Kat, n + ".png")); return "ok"; }
            case "pora": BraxChampionsNiebo.UstawZegar = L(c[1]); return "ok";
            case "idz": if (!g) return "nie ma gracza"; g.TravelTo(new Vector3(L(c[1]), L(c[2]), L(c[3])), c.Length > 4 ? L(c[4]) : 0f); return "ok";
            case "kamera": if (!g) return "nie ma gracza"; Pole(g, "yaw", L(c[1])); if (c.Length > 2) Pole(g, "pitch", L(c[2])); if (c.Length > 3) Pole(g, "distance", L(c[3])); return "ok";
            case "cecha": return BraxURP.Cecha(c[1], c[2] == "1");
            case "aa": { var u = Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); u.antialiasing = (UnityEngine.Rendering.Universal.AntialiasingMode)(int)L(c[1]); return "wygładzanie " + u.antialiasing; }
            case "miejsca": Miejsca(); return "ok";
            case "wyspy": return BraxWyspy.Przenies(c.Length < 2 || c[1] != "proba");
            case "migotanie": return BraxMigotanie.Wykonaj(c.Length > 1 && c[1] == "napraw");
            case "litery": return c.Length > 1 && c[1] == "napraw" ? BraxLitery.Napraw() : BraxMigotanie.Litery();
            case "otworz": { var q = AssetDatabase.FindAssets(c[1] + " t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(x => Path.GetFileNameWithoutExtension(x) == c[1]); return EditorSceneManager.OpenScene(q, OpenSceneMode.Single).path; }
            case "zwierze": { // zwierze <nazwa> <metry przed kamerą> [w bok] [metoda, np. Jedz]; tylko w Play, znika po Stop
                if (!Application.isPlaying) return "najpierw graj"; var q = AssetDatabase.FindAssets(c[1] + " t:Prefab", new[] { "Assets/Zwierzeta" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(x => Path.GetFileNameWithoutExtension(x) == c[1]); if (q == null) return "nie ma prefabu " + c[1];
                var ka = Camera.main.transform; var pr = Vector3.ProjectOnPlane(ka.forward, Vector3.up).normalized; var bo = Vector3.Cross(Vector3.up, pr); var m = ka.position + pr * L(c[2]) + bo * (c.Length > 3 ? L(c[3]) : 0f); float y = float.MinValue; foreach (var h in Physics.RaycastAll(m + Vector3.up * 1f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore)) y = Mathf.Max(y, h.point.y); if (y < -1e6f) return "nie ma ziemi w " + m;
                var o = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(q), new Vector3(m.x, y, m.z), Quaternion.LookRotation(bo)); o.name = c[1] + "_proba"; if (c.Length > 4) { var z = o.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == c[1]); z.GetType().GetField("samodzielne").SetValue(z, false); zwMetoda = () => { if (z) { if (c[4] == "Idz" || c[4] == "Biegnij") z.SendMessage(c[4], z.transform.position + z.transform.forward * 25f); else if (c[4] == "Jedz") z.SendMessage(c[4], 9); else if (c[4] == "Spij") z.SendMessage(c[4], 60f); else z.SendMessage(c[4]); } }; EditorApplication.delayCall += () => zwMetoda(); }
                return c[1] + " w " + o.transform.position.ToString("F1"); }
            case "stado": { // stado <nazwa> <ile> <metry przed kamerą>; tylko w Play, do obejrzenia
                if (!Application.isPlaying) return "najpierw graj"; var qSta = AssetDatabase.FindAssets(c[1] + " t:Prefab", new[] { "Assets/Zwierzeta" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(x => Path.GetFileNameWithoutExtension(x) == c[1]); if (qSta == null) return "nie ma prefabu " + c[1]; var kaSta = Camera.main.transform; var prSta = Vector3.ProjectOnPlane(kaSta.forward, Vector3.up).normalized; var mSta = kaSta.position + prSta * L(c[3]); var gSta = new GameObject("Stado " + c[1]); var stSta = gSta.AddComponent<Stado>(); stSta.wzor = AssetDatabase.LoadAssetAtPath<GameObject>(qSta); stSta.ile = (int)L(c[2]); if (!stSta.Grunt(mSta, out var grSta)) grSta = mSta; gSta.transform.position = grSta; return "stado " + c[1] + " " + c[2] + " w " + grSta.ToString("F1"); }
            case "wejscie": return !Application.isPlaying ? "najpierw graj" : !BraxWejscieMM.Jest ? "brak BraxWejscieMM" : BraxWejscieMM.Jest.Proba(c.Length > 1 ? c[1] : "krov");
            case "nagraj": BraxNagranieMM.Zrzut = () => ScreenCapture.CaptureScreenshotAsTexture(); return c.Length > 1 && c[1] == "stop" ? BraxNagranieMM.Koniec() : BraxNagranieMM.Zacznij(Path.Combine(Kat, new string(c[1].Where(q => char.IsLetterOrDigit(q) || q == '_' || q == '-').ToArray()) + ".mp4"), c.Length > 3 ? (int)L(c[3]) : 720, 30, c.Length > 2 ? L(c[2]) : 60f);
            // film <nazwa> [proba|pelny|4k] | film stop | film wynik: ujęcia reklamy z pilot\\film_<nazwa>.txt; następne polecenia czekają, aż ujęcie się skończy
            case "film": return c.Length < 2 ? BraxFilmMM.Wynik : c[1] == "stop" ? BraxFilmMM.Stop() : c[1] == "wynik" ? BraxFilmMM.Wynik : BraxFilmMM.Zacznij(new string(c[1].Where(q => char.IsLetterOrDigit(q) || q == '_' || q == '-').ToArray()), c.Length > 2 ? c[2] : "pelny", Kat);
            case "bramka": return BraxBramka.Wytnij();
            case "statki": return BraxStatki.Krok(c.Length > 1 ? c[1] : "stan", c.Length > 2 ? c[2] : "statek");
            case "r1": return BraxMiastoR1.Krok(c.Length > 1 ? c[1] : "spis");
            case "zwyspa": return BraxWyspaZw.Krok(c.Length > 1 ? string.Join(" ", c.Skip(1)) : "spis");
            case "sprawdz": return c.Length > 1 && c[1] == "sedzia" ? BraxProba.Sedzia() : c.Length > 1 && c[1] == "napraw" ? BraxProba.Napraw() : BraxProba.Brax();
            case "trybuny": return BraxTrybuny.Zapiecz(c.Length > 1 ? (int)L(c[1]) : 12);
            case "nowezwierze": return NoweZwierze(c[1]);
            case "pracownik": return BraxNowaPostac.Pracownik();
            case "postac": return BraxNowaPostac.Wstaw(c[1]);
            case "pozy": return BraxNowaPostac.Pozy(c[1]);
            case "wstaw": return Wstaw(c[1]);
            case "pobierz": return Pobierz(c[1], c[2]);
            case "prefaby": return EditorApplication.ExecuteMenuItem("Zwierzeta/Zbuduj prefaby") ? "ok" : "nie ma tego menu";
            case "klipy": return ZwierzetaPrefab.Doklej();
            case "popraw": return BraxPoprawki.Wykonaj();
            case "restart": if (EditorApplication.isPlaying) return "najpierw stop"; EditorApplication.OpenProject(Path.GetDirectoryName(Application.dataPath)); return "Unity wstaje od nowa";
            case "zapisz": return BraxWyspy.Zapisz();
            case "przesun": return BraxWyspy.Przesun(string.Join(" ", c.Skip(4)), new Vector3(L(c[1]), L(c[2]), L(c[3])));
            case "przesunz": return BraxWyspy.Przesun(string.Join(" ", c.Skip(5)), new Vector3(L(c[1]), L(c[2]), L(c[3])), L(c[4]));
            case "pamiec": return BraxPamiec.Spis();
            case "kepki": return BraxKepkiMM.Polecenie(c.Length > 1 ? c[1] : "");
            case "komputer": return BraxPamiec.Komputer();
            case "ile": if (c.Length > 5 && c[1] == "kto") return BraxIle.Kto(new Vector3(L(c[2]), L(c[3]), L(c[4])), L(c[5])); return BraxIle.Start(c.Length > 1 ? c[1] : "");
            case "scena": return BraxWyspy.Otworz().path;
            case "obiekty": return BraxSpis.Obiekty(L(c[1]), L(c[2]), L(c[3]), c.Length > 4 ? c[4] : "obiekty");
            case "widok": return BraxSpis.Widok(c);
            case "eksport": return BraxSpis.Eksport(l.Substring(8).Trim());
            case "ekranpc": return c.Length < 3 ? BraxEkran.EkranPc(-1, -1) : BraxEkran.EkranPc((int)L(c[1]), (int)L(c[2]));
            case "ekran": BraxEkran.Pelny = c[1] == "1"; return BraxEkran.Ustaw();
            case "pogoda": BraxPogodaMM.Ustaw((BraxPogodaMM.Stan)(int)L(c[1])); return BraxPogodaMM.Teraz + ", liści na wietrze " + BraxMaterialyURP.Lisci;
            case "piorun": BraxPogodaMM.Piorun(c.Length > 1 ? L(c[1]) : 0f); return "ok";
            case "ruch": BraxGymPlayer.Proba = new Vector2(L(c[1]), L(c[2])); BraxGymPlayer.ProbaDo = Time.time + L(c[3]); return "ok";
            case "plaza": if (!g) return "nie ma gracza"; { var b = BraxMorzeFale.Plaza; g.TravelTo(b + new Vector3(c.Length > 1 ? L(c[1]) : 0f, 1.2f, c.Length > 2 ? L(c[2]) : 0f), 0f); return "plaża " + b; }
            case "okna": return Okna();
            case "dzwiek": { var b = new System.Text.StringBuilder(); foreach (var a in UnityEngine.Object.FindObjectsByType<AudioSource>()) if (a.isPlaying) b.Append(a.name).Append(' ').Append(a.clip ? a.clip.name : "?").Append(' ').Append(a.volume.ToString("0.00")).Append("; "); return "słuch " + AudioListener.volume.ToString("0.00") + " pauza " + AudioListener.pause + " wyciszone " + EditorUtility.audioMasterMute + " | natura: " + BraxNaturaMM.Opis() + " | kroki: " + BraxKrokiMM.Opis() + " | " + b; }
            case "mat": { var b = new System.Text.StringBuilder(); var bylo = new HashSet<Material>(); foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>()) foreach (var m in r.sharedMaterials) if (m && bylo.Add(m) && (m.name + " " + r.name).IndexOf(c[1], StringComparison.OrdinalIgnoreCase) >= 0) b.AppendLine(m.shader.name + " | " + m.name + " | " + r.name + " | " + r.transform.root.name); File.WriteAllText(Path.Combine(Kat, "mat.txt"), b.ToString()); return "materiałów " + b.ToString().Split('\n').Length; }
            case "rozowe": return Rozowe();
            case "kopia": return BraxKopia.Rob(c.Length > 1 ? c[1] : "rob");
            case "profil": if (c[1] == "1" || c[1] == "2") { UnityEditorInternal.ProfilerDriver.ClearAllFrames(); UnityEditorInternal.ProfilerDriver.profileEditor = c[1] == "2"; UnityEditorInternal.ProfilerDriver.enabled = true; UnityEngine.Profiling.Profiler.enabled = true; return "mierzę"; } return Profil();
            case "luki": return Luki();
            case "kto": return KtoKarta();
            case "obraz": return BraxURP.Strojenie(c[1], L(c[2]));
            case "odbite": return BraxSwiatloURP.WybierzOdbicia(L(c[1]), (int)L(c[2]));
            case "stan": return (1f / Mathf.Max(.0001f, Time.smoothDeltaTime)).ToString("F0") + " kl/s, gra " + Application.isPlaying + ", kompiluje " + EditorApplication.isCompiling + ", błędy skryptów " + EditorUtility.scriptCompilationFailed + (g ? ", gracz " + g.transform.position.ToString("F1") : "") + ", RAM " + (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() >> 20) + " MB, tekstury " + (Texture.currentTextureMemory >> 20) + " MB, karta: zajęte " + (Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "Gfx Used Memory").CurrentValue >> 20) + " MB z " + SystemInfo.graphicsMemorySize + ", chce " + (Texture.desiredTextureMemory >> 20) + " MB tekstur, limit " + QualitySettings.streamingMipmapsMemoryBudget.ToString("F0") + ", siatki " + (Resources.FindObjectsOfTypeAll<Mesh>().Sum(q => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(q)) >> 20) + " MB, obrazy pomocnicze " + (Resources.FindObjectsOfTypeAll<RenderTexture>().Sum(q => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(q)) >> 20) + " MB, " + SystemInfo.graphicsDeviceName;
            default: return "nie znam polecenia";
        }
    }
}
#endif
