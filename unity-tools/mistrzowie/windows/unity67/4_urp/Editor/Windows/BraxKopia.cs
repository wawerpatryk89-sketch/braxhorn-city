// KOPIA GRY (właściciel, 26.12.2026, 23:11: Shadow nie chciał się włączyć, a jedyny egzemplarz pracy był na jego dysku): pakuje to, czym ProjektURP różni się od oryginału z GitHuba.
// Paczki leżą w pilot\kopia_NN.zip, Claude zabiera je z komputera, szyfruje i odkłada. Niczego w projekcie nie zmienia.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class BraxKopia
{
    static string Br => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..")); static string Kat => Path.Combine(Br, "pilot");
    static List<FileInfo> Lista()
    {
        string pr = Path.GetFullPath(Path.Combine(Application.dataPath, "..")), or = Path.Combine(Br, "Projekt"); var w = new List<FileInfo>();
        foreach (var k in new[] { "Assets", "ProjectSettings", "Packages" }) foreach (var f in new DirectoryInfo(Path.Combine(pr, k)).EnumerateFiles("*", SearchOption.AllDirectories))
        {
            string wz = f.FullName.Substring(pr.Length + 1), u = wz.Replace('\\', '/'); if (u.StartsWith("Assets/_Recovery") || u.StartsWith("Assets/Zwierzeta/") && (u.EndsWith(".glb") || u.Contains("/Tekstury/") && u.EndsWith(".png"))) continue;   // modele zwierząt są na GitHubie
            var o = new FileInfo(Path.Combine(or, wz)); if (o.Exists && o.Length == f.Length && Math.Abs((o.LastWriteTimeUtc - f.LastWriteTimeUtc).TotalSeconds) < 3) continue; w.Add(f);
        }
        return w;
    }
    static bool Rowne(string a, string b) { using (var x = File.OpenRead(a)) using (var y = File.OpenRead(b)) { var p = new byte[1 << 20]; var q = new byte[1 << 20]; int n; while ((n = x.Read(p, 0, p.Length)) > 0) { int m = 0; while (m < n) { int r = y.Read(q, m, n - m); if (r <= 0) return false; m += r; } if (!p.AsSpan(0, n).SequenceEqual(q.AsSpan(0, n))) return false; } return true; } }
    public static string Rob(string co)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var t0 = EditorApplication.timeSinceStartup; string pr = Path.GetFullPath(Path.Combine(Application.dataPath, "..")), or = Path.Combine(Br, "Projekt"); var l = Lista();
        if (co == "spis") { var g = l.GroupBy(f => { var c = f.FullName.Substring(pr.Length + 1).Split(Path.DirectorySeparatorChar); return c.Length > 3 ? c[0] + "/" + c[1] + "/" + c[2] : c.Length > 2 ? c[0] + "/" + c[1] : c[0]; }).OrderByDescending(x => x.Sum(f => f.Length)); File.WriteAllLines(Path.Combine(Kat, "kopia_spis.txt"), g.Select(x => (x.Sum(f => f.Length) >> 20) + " MB\t" + x.Count() + "\t" + x.Key)); return "plików " + l.Count + ", " + (l.Sum(f => f.Length) >> 20) + " MB"; }
        foreach (var s in Directory.GetFiles(Kat, "kopia_*.zip")) File.Delete(s); int nr = 0, ile = 0, takie = 0; long b = 0; FileStream fs = null; ZipArchive z = null; void Zamknij() { z?.Dispose(); fs?.Dispose(); z = null; fs = null; } string[] gotowe = { ".png", ".jpg", ".glb", ".ogg", ".mp3", ".mp4", ".zip", ".exr" };
        try
        {
            foreach (var f in l)
            {
                string wz = f.FullName.Substring(pr.Length + 1), o = Path.Combine(or, wz); if (File.Exists(o) && new FileInfo(o).Length == f.Length && Rowne(f.FullName, o)) { takie++; continue; }
                if (z == null || fs.Position > 280L << 20) { Zamknij(); fs = File.Create(Path.Combine(Kat, "kopia_" + nr.ToString("00") + ".zip")); nr++; z = new ZipArchive(fs, ZipArchiveMode.Create, true); }
                var e = z.CreateEntry(wz.Replace('\\', '/'), gotowe.Contains(f.Extension.ToLowerInvariant()) ? System.IO.Compression.CompressionLevel.NoCompression : System.IO.Compression.CompressionLevel.Fastest); e.LastWriteTime = f.LastWriteTime; using (var we = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (var wy = e.Open()) we.CopyTo(wy, 1 << 20); ile++; b += f.Length;
            }
        }
        finally { Zamknij(); }
        return "plików " + ile + ", " + (b >> 20) + " MB, bez zmian " + takie + ", paczek " + nr + " po " + string.Join(", ", Directory.GetFiles(Kat, "kopia_*.zip").OrderBy(x => x).Select(x => (new FileInfo(x).Length >> 20) + " MB")) + ", " + (EditorApplication.timeSinceStartup - t0).ToString("F0") + " s";
    }
}
