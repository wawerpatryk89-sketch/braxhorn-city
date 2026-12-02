using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>18.11.2026: #47 and #49 lost their runner mid-generation with nothing in the log. In a batch-mode build this
/// logs, every two minutes from a background timer, the machine's available memory and free swap (/proc/meminfo, the
/// host's inside the container), the project disk's free space and Unity's own resident memory - one line
/// "BRAX_RES ...", so the last lines before any death say what ran out. Off in the interactive editor.</summary>
[InitializeOnLoad]
static class BraxChampionsZasoby
{
    static System.Threading.Timer timer;

    static BraxChampionsZasoby()
    {
        if (!Application.isBatchMode) return;
        try
        {
            timer = new System.Threading.Timer(_ => Log(), null, 0, 120000);
            AssemblyReloadEvents.beforeAssemblyReload += () => { try { timer?.Dispose(); timer = null; } catch { } };
            EditorApplication.quitting += () => { try { timer?.Dispose(); timer = null; } catch { } };
        }
        catch (Exception e) { Debug.Log("BRAX_RES off: " + e.Message); }
    }

    /// <summary>2.12.2026, build 71 (run 46806194023): the runner lost communication at 08:24 after the log stopped at 07:32:22
    /// in the hotel T03's generation - the machine was swapping 10 GB (BRAX_RES 07:32:10: 2.7 GB of RAM and 5.9 GB of swap
    /// left, Unity 12.4 GB) and hung; build 69 had passed the same place with even less (0.6 GB + 4.8 GB). The world is at
    /// the edge of the runner's 15 GB: memory is given back between the generation's steps.
    ///   pelne = false: the managed heap only (GC) - safe anywhere, the generators' leftover lists and arrays reused by the
    ///     next step instead of growing the process;
    ///   pelne = true: also the assets no longer referenced by the scene or by static fields (UnloadUnusedAssetsImmediate)
    ///     after AssetDatabase.SaveAssets - only where no generator is running (its locals could hold in-memory objects).
    /// One line "BRAX_RES zwolnij ..." with Unity's resident memory before and after.</summary>
    public static void Zwolnij(string etap, bool pelne)
    {
        try
        {
            long przed = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576L;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            if (pelne) { AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); }
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long po = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576L;
            Debug.Log("BRAX_RES zwolnij " + etap + (pelne ? " (zasoby + GC)" : " (GC)") + " unity_rss=" + przed + "M -> " + po + "M w " + sw.Elapsed.TotalSeconds.ToString("F1") + " s");
        }
        catch (Exception e) { Debug.Log("BRAX_RES zwolnij " + etap + " n/a: " + e.Message); }
    }

    static void Log()
    {
        try
        {
            string mem = "?", swap = "?";
            if (File.Exists("/proc/meminfo"))
                foreach (var l in File.ReadAllLines("/proc/meminfo"))
                {
                    if (l.StartsWith("MemAvailable:")) mem = l.Substring(13).Trim();
                    else if (l.StartsWith("SwapFree:")) swap = l.Substring(9).Trim();
                }
            long disk = new DriveInfo(Path.GetFullPath(".")).AvailableFreeSpace / 1073741824L;
            long rss = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576L;
            // 2.12: Unity's own pages in swap (#72 ended with 11 GB resident and the swap 23 GB fuller - this says how much is Unity's)
            string uswap = "?";
            if (File.Exists("/proc/self/status"))
                foreach (var l in File.ReadAllLines("/proc/self/status"))
                    if (l.StartsWith("VmSwap:")) { uswap = l.Substring(7).Trim(); break; }
            Debug.Log("BRAX_RES " + DateTime.UtcNow.ToString("HH:mm:ss") + " mem_avail=" + mem + " swap_free=" + swap + " disk_free=" + disk + "G unity_rss=" + rss + "M unity_swap=" + uswap);
        }
        catch (Exception e) { Debug.Log("BRAX_RES n/a: " + e.Message); }
    }
}
