#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// KONTROLA OBRAZÓW WERSJI WINDOWS. Wydanie 16 (24.12.2026) wyszło bez tekstur postaci, bez tekstur restauracji i bez obrazu startowego: paczki rozpakowane drugi raz
// zgubiły ustawienia importu, Unity wczytało każdy obraz jako kostkę (cubemap), a materiały zostały z pustym miejscem po teksturze. Budowa przechodziła bez błędu.
//   Przed — zanim zacznie się pakowanie: żaden obraz wersji Windows nie jest kostką, żaden materiał nie stracił tekstury, ustawienia modeli są na miejscu;
//   Po    — z raportu Unity: tekstury spakowanych materiałów naprawdę są w grze.
// Sprawdzane są tylko ścieżki i rodzaje, nic nie jest wczytywane do pamięci.
public static class BraxWindowsObrazy
{
    static readonly string[] Foldery = { "Assets/Windows/Modele", "Assets/PlayableGenerated/Mistrzowie/Zycie" };
    static bool Obraz(string p) { string e = Path.GetExtension(p).ToLowerInvariant(); return e == ".jpg" || e == ".jpeg" || e == ".png" || e == ".tga"; }
    static bool Nasz(string p) => Foldery.Any(f => p.StartsWith(f + "/", StringComparison.Ordinal));
    // próba końcówki (BraxWindowsKoncowka) nie ma paczek z postaciami: tam liczą się tylko rodzaje obrazów i to, że raport Unity podaje spakowane pliki
    public static bool BezPaczek;
    static IEnumerable<string> Znajdz(string co, params string[] gdzie) { var k = gdzie.Where(AssetDatabase.IsValidFolder).ToArray(); return k.Length == 0 ? Enumerable.Empty<string>() : AssetDatabase.FindAssets(co, k).Select(AssetDatabase.GUIDToAssetPath).Distinct(); }
    static IEnumerable<string> Tekstury(string material) => AssetDatabase.GetDependencies(material, false).Where(Obraz);

    public static void Przed()
    {
        var zle = new List<string>(); int obrazow = 0, materialow = 0;
        foreach (var f in Directory.GetFiles("Assets/Windows", "*.*", SearchOption.AllDirectories))
        {
            string p = f.Replace('\\', '/'); bool fbx = p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase); if (!Obraz(p) && !fbx) continue;
            // sam GUID w .meta = ustawienia zgubione (obrazy _tekstury_glb_m dostają je przy każdym imporcie od BraxChampionsGlbOsobno)
            if (!p.Contains(BraxChampionsGlbOsobno.Folder) && File.ReadLines(p + ".meta").Take(4).Count() < 4) { zle.Add("bez ustawień " + p); continue; }
            if (fbx) continue; obrazow++; var r = AssetDatabase.GetMainAssetTypeAtPath(p); if (r != typeof(Texture2D)) zle.Add((r == null ? "nie wczytany " : r.Name + " zamiast obrazu ") + p);
        }
        foreach (var m in Znajdz("t:Material", Foldery)) { materialow++; foreach (var t in Tekstury(m)) if (!typeof(Texture).IsAssignableFrom(AssetDatabase.GetMainAssetTypeAtPath(t) ?? typeof(object)) || AssetDatabase.GetMainAssetTypeAtPath(t) == typeof(Cubemap)) zle.Add("materiał " + m + " bez tekstury " + t); }
        var kostki = Znajdz("t:Cubemap", "Assets").Where(Obraz).ToArray(); Debug.Log("BRAX_OBRAZY kostek z plików obrazów w całym projekcie: " + kostki.Length + (kostki.Length > 0 ? " · " + string.Join(", ", kostki.Take(60)) : ""));
        Debug.Log("BRAX_OBRAZY przed pakowaniem: obrazów " + obrazow + ", materiałów " + materialow + ", usterek " + zle.Count); if (zle.Count > 0) throw new InvalidDataException("BRAX_OBRAZY zgubione obrazy (" + zle.Count + "): " + string.Join(" | ", zle.Take(20)));
        if (!BezPaczek && (obrazow < 500 || materialow < 150)) throw new InvalidDataException("BRAX_OBRAZY za mało obrazów (" + obrazow + ") albo materiałów (" + materialow + ") wersji Windows");
    }

    public static void Po(BuildReport r)
    {
        var w = new HashSet<string>(r.packedAssets.SelectMany(p => p.contents).Select(c => c.sourceAssetPath)); var mat = w.Where(p => p.EndsWith(".mat", StringComparison.Ordinal) && Nasz(p)).ToArray();
        var potrzebne = mat.SelectMany(Tekstury).Distinct().ToArray(); var brak = potrzebne.Where(t => !w.Contains(t)).ToArray(); int postaci = w.Count(p => p.StartsWith("Assets/Windows/Modele/Zycie/Postacie/", StringComparison.Ordinal) && Obraz(p));
        Debug.Log("BRAX_OBRAZY w grze: materiałów " + mat.Length + ", ich tekstur " + (potrzebne.Length - brak.Length) + " z " + potrzebne.Length + ", w tym postaci " + postaci + (brak.Length > 0 ? " · brak: " + string.Join(", ", brak.Take(20)) : ""));
        int aut = w.Count(p => p.StartsWith("Assets/Windows/ObrazyAut/", StringComparison.Ordinal)); Debug.Log("BRAX_OBRAZY raport Unity: plików " + w.Count + ", obrazów aut " + aut);
        if (BezPaczek) { if (aut < 50) throw new InvalidDataException("BRAX_OBRAZY raport Unity nie podaje spakowanych obrazów: " + aut); return; }
        if (w.Count == 0) { Debug.LogWarning("BRAX_OBRAZY raport Unity jest pusty, kontroli po pakowaniu nie ma"); return; }
        // materiał może trzymać teksturę, której jego cieniowanie nie używa, a Unity takiej nie pakuje: pojedyncze braki to wpis w dzienniku, masowe to usterka
        if (brak.Length > potrzebne.Length / 5 || postaci < 150) throw new InvalidDataException("BRAX_OBRAZY gra odrzucona: tekstur postaci " + postaci + ", brakuje " + brak.Length + " z " + potrzebne.Length);
    }
}
#endif
