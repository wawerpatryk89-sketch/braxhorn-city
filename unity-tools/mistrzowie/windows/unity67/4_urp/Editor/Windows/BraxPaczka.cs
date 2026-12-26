// WGRYWANIE PACZKI: Claude kładzie BRAXHORN\pilot\paczka.zip (same pliki tekstowe do Assets), to menu rozpakowuje ją do kopii ProjektURP.
// Zapisuje tylko w Assets, tylko pliki różniące się od obecnych. usun.txt w paczce może wskazać do usunięcia wyłącznie pliki z Assets/Windows.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class BraxPaczka
{
    static string nazwa = "paczka"; static string Zip => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", nazwa + ".zip"));
    /// <summary>„wgraj zwierz2”: paczka o innej nazwie, wgrana wcześniej, żeby nie czekać</summary>
    public static string Wgraj(string n) { if (!System.Text.RegularExpressions.Regex.IsMatch(n, "^[a-z0-9_-]{2,30}$")) return "zła nazwa"; nazwa = n; try { if (!File.Exists(Zip)) return "nie ma " + n + ".zip"; Wgraj(); return "ok"; } finally { nazwa = "paczka"; } }

    [MenuItem("MIASTO MISTRZÓW/8. Wgraj paczkę Claude'a", false, 8)]
    public static void Wgraj()
    {
        if (!Path.GetFileName(Path.GetDirectoryName(Application.dataPath)).Contains("URP")) { Debug.LogError("BRAX_PACZKA tylko w kopii ProjektURP"); return; }
        if (!File.Exists(Zip)) { Debug.LogWarning("BRAX_PACZKA brak " + Zip); return; }
        string baza = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar; int nowe = 0, zmienione = 0, takie = 0, usuniete = 0; string[] wolno = { ".cs", ".shader", ".hlsl", ".cginc", ".uss", ".uxml", ".txt", ".json", ".meta", ".jpg", ".png", ".wav", ".ogg", ".compute", ".bytes", ".glb", ".csv" };
        using (var z = ZipFile.OpenRead(Zip)) foreach (var e in z.Entries)
        {
            if (e.FullName.EndsWith("/")) continue; byte[] d; using (var s = e.Open()) using (var m = new MemoryStream()) { s.CopyTo(m); d = m.ToArray(); }
            if (e.FullName == "usun.txt") { foreach (var l in System.Text.Encoding.UTF8.GetString(d).Split('\n').Select(x => x.Trim()).Where(x => x.StartsWith("Assets/Windows/") && !x.Contains(".."))) if (AssetDatabase.DeleteAsset(l)) usuniete++; continue; }
            string cel = Path.GetFullPath(Path.Combine(baza, e.FullName)); if (!cel.StartsWith(baza, StringComparison.OrdinalIgnoreCase) || !wolno.Contains(Path.GetExtension(cel).ToLowerInvariant())) { Debug.LogError("BRAX_PACZKA pomijam " + e.FullName); continue; }
            bool jest = File.Exists(cel); if (jest && File.ReadAllBytes(cel).AsSpan().SequenceEqual(d)) { takie++; continue; } Directory.CreateDirectory(Path.GetDirectoryName(cel)); File.WriteAllBytes(cel, d); if (jest) zmienione++; else nowe++;
        }
        Debug.Log("BRAX_PACZKA nowe " + nowe + ", zmienione " + zmienione + ", bez zmian " + takie + ", usunięte " + usuniete); AssetDatabase.Refresh();
    }
}
