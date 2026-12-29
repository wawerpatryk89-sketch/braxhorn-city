// CO ZAJMUJE PAMIĘĆ (29.12.2026, 18:51: Shadow ma 16 GB, a Unity z miastem zajmowało 23–25 GB i karta 17 GB z 15; komputer dobierał z dysku i klatki spadały z 47 do 9).
// Pilot: „pamiec” → pilot/pamiec.txt: rodzaje rzeczy, liczniki silnika i 60 największych plików.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

public static class BraxPamiec
{
    static readonly string[] Liczniki = { "Total Used Memory", "Total Reserved Memory", "GC Used Memory", "GC Reserved Memory", "Gfx Used Memory", "Gfx Reserved Memory", "Audio Used Memory", "Video Used Memory", "Profiler Used Memory", "System Used Memory", "Texture Memory", "Mesh Memory", "Material Memory", "AnimationClip Memory", "Asset Count", "GameObject Count", "Scene Object Count", "Object Count" };
    public static string Spis()
    {
        var b = new StringBuilder(); foreach (var l in Liczniki) using (var r = ProfilerRecorder.StartNew(ProfilerCategory.Memory, l)) if (r.Valid) b.Append(l).Append(": ").Append(l.EndsWith("Memory") ? (r.CurrentValue >> 20) + " MB" : r.CurrentValue.ToString()).Append('\n');
        var rodz = new Dictionary<string, (long b, int n)>(); var plik = new Dictionary<string, (long b, int n, string t)>(); var scena = new Dictionary<string, long>();
        foreach (var o in Resources.FindObjectsOfTypeAll<Object>())
        {
            long m; try { m = Profiler.GetRuntimeMemorySizeLong(o); } catch { continue; } string t = o.GetType().Name; rodz.TryGetValue(t, out var r); rodz[t] = (r.b + m, r.n + 1); if (m < 200000) continue; string p = AssetDatabase.GetAssetPath(o); if (p == "") p = "(w pamięci) " + t + " " + o.name; plik.TryGetValue(p, out var f); plik[p] = (f.b + m, f.n + 1, t);
            string k = p.StartsWith("Assets/") ? string.Join("/", p.Split('/').Take(3)) + " " + t : t + " (w pamięci)"; scena.TryGetValue(k, out var q); scena[k] = q + m;
        }
        b.Append("--- rodzaje\n"); foreach (var r in rodz.OrderByDescending(x => x.Value.b).Take(24)) b.Append(r.Value.b >> 20).Append(" MB | ").Append(r.Value.n).Append(" szt. | ").Append(r.Key).Append('\n');
        b.Append("--- katalogi\n"); foreach (var r in scena.OrderByDescending(x => x.Value).Take(50)) b.Append(r.Value >> 20).Append(" MB | ").Append(r.Key).Append('\n');
        b.Append("--- pliki\n"); foreach (var r in plik.OrderByDescending(x => x.Value.b).Take(60)) b.Append(r.Value.b >> 20).Append(" MB | ").Append(r.Value.n).Append(" | ").Append(r.Key).Append('\n');
        int czyt = 0; long cz = 0; foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) if (m.isReadable) { czyt++; cz += Profiler.GetRuntimeMemorySizeLong(m); } b.Append("siatki do odczytu: ").Append(czyt).Append(", ").Append(cz >> 20).Append(" MB\n"); var kol = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include); b.Append("kolizji z siatek: ").Append(kol.Length).Append(", trójkątów ").Append(kol.Where(x => x.sharedMesh).Select(x => x.sharedMesh).Distinct().Sum(x => { long n = 0; for (int i = 0; i < x.subMeshCount; i++) n += x.GetIndexCount(i) / 3; return n; }) / 1000).Append("k\n");
        Tekstury(b); File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", "pamiec.txt")), b.ToString()); return string.Join(", ", rodz.OrderByDescending(x => x.Value.b).Take(6).Select(x => x.Key + " " + (x.Value.b >> 20) + " MB"));
    }

    // ile tekstury naprawdę zajmują na karcie (poziomy już wczytane), osobno te, których Unity nie potrafi zmniejszać z odległością
    static long Bajty(Texture2D t, int od) { long m = 0; for (int i = od; i < t.mipmapCount; i++) m += UnityEngine.Experimental.Rendering.GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1, t.width >> i), Mathf.Max(1, t.height >> i), t.graphicsFormat); return m; }
    static void Tekstury(StringBuilder b)
    {
        b.Append("--- tekstury: liczone razem ").Append(Texture.totalTextureMemory >> 20).Append(" MB, chciane ").Append(Texture.desiredTextureMemory >> 20).Append(", teraz ").Append(Texture.currentTextureMemory >> 20).Append(", cel ").Append(Texture.targetTextureMemory >> 20).Append(", bez doczytywania ").Append(Texture.nonStreamingTextureMemory >> 20).Append(" MB w ").Append(Texture.nonStreamingTextureCount).Append(" szt., z doczytywaniem ").Append(Texture.streamingTextureCount).Append(" szt.\n");
        var kat = new Dictionary<string, (long teraz, long pelne, int n)>(); var kon = new Dictionary<string, (long b, int n)>();
        foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>())
        {
            string p = AssetDatabase.GetAssetPath(t); if (p == "") continue; long pe = Bajty(t, 0), te = t.streamingMipmaps ? Bajty(t, Mathf.Clamp(t.loadedMipmapLevel, 0, t.mipmapCount - 1)) : pe; string k = (t.streamingMipmaps ? "doczytywane | " : "STAŁE | ") + string.Join("/", p.Split('/').Take(3)); kat.TryGetValue(k, out var q); kat[k] = (q.teraz + te, q.pelne + pe, q.n + 1);
            if (!t.streamingMipmaps) { string f = t.graphicsFormat + " " + t.width + "×" + t.height + " " + Path.GetExtension(p); kon.TryGetValue(f, out var z); kon[f] = (z.b + pe, z.n + 1); }
        }
        foreach (var r in kat.OrderByDescending(x => x.Value.teraz).Take(45)) b.Append(r.Value.teraz >> 20).Append(" MB teraz | ").Append(r.Value.pelne >> 20).Append(" MB pełne | ").Append(r.Value.n).Append(" | ").Append(r.Key).Append('\n');
        b.Append("--- stałe według rodzaju\n"); foreach (var r in kon.OrderByDescending(x => x.Value.b).Take(20)) b.Append(r.Value.b >> 20).Append(" MB | ").Append(r.Value.n).Append(" | ").Append(r.Key).Append('\n');
    }
    // co na to Windows: prawdziwe zajęcie karty, pamięci i pliku wymiany (tylko odczyt)
    public static string Komputer()
    {
        string plik = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", "komputer.txt")); int ja = System.Diagnostics.Process.GetCurrentProcess().Id;
        var li = new[] { "\\GPU Process Memory(pid_" + ja + "*)\\Dedicated Usage", "\\GPU Process Memory(pid_" + ja + "*)\\Shared Usage", "\\GPU Adapter Memory(*)\\Dedicated Usage", "\\GPU Adapter Memory(*)\\Shared Usage", "\\Memory\\Available MBytes", "\\Memory\\Committed Bytes", "\\Memory\\Commit Limit", "\\Memory\\Pages Input/sec", "\\Paging File(_Total)\\% Usage", "\\Process(Unity*)\\Working Set", "\\Process(Unity*)\\Private Bytes", "\\Processor(_Total)\\% Processor Time" };
        var p = new System.Diagnostics.Process(); p.StartInfo = new System.Diagnostics.ProcessStartInfo("typeperf", string.Join(" ", li.Select(x => "\"" + x + "\"")) + " -sc 6 -si 1") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true }; p.Start();
        System.Threading.Tasks.Task.Run(() => { try { string t = p.StandardOutput.ReadToEnd(); var l = t.Split('\n').Where(x => x.StartsWith("\"")).Select(x => x.Trim().Trim('"').Split(new[] { "\",\"" }, StringSplitOptions.None)).ToList(); var b = new StringBuilder(DateTime.Now.ToString("HH:mm:ss") + "\n"); if (l.Count > 1) for (int i = 1; i < l[0].Length; i++) { b.Append(l[0][i]).Append(": "); foreach (var r in l.Skip(1)) if (i < r.Length && double.TryParse(r[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) b.Append(v > 1e7 ? (v / 1048576).ToString("F0") + " MB" : v.ToString("F0")).Append("  "); b.Append('\n'); } else b.Append(t); File.WriteAllText(plik, b.ToString()); } catch (Exception e) { File.WriteAllText(plik, e.ToString()); } }); return "wynik za 8 s w komputer.txt";
    }
}
