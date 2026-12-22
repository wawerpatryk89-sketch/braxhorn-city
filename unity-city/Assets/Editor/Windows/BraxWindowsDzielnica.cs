#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Nowy budynek w już podzielonym mieście: ta sama droga co u wykonawcy (Wydziel: własna scena, kopia z daleka, sprawdzenie odwołań),
// tylko dla jednego korzenia dodanego po podziale. Druga część jego klasy — plik wykonawcy bez zmian.
public static partial class BraxChampionsPodzial
{
    public static void DodajBudynek(Scene main, Transform korzen, string scena, float wczytaj, float zwolnij, int trojkatyZDaleka)
    {
        var holder = All<BraxChampionsObszary>(main).Single();
        if (holder.obszary.Any(o => o.scena == scena)) throw new InvalidOperationException("Dzielnica już istnieje: " + scena);
        long daleko = 0;
        var o2 = Wydziel(main, Strefa(scena, korzen.name, wczytaj, zwolnij, trojkatyZDaleka), new List<Transform> { korzen }, new List<(GameObject z, GameObject d, string co)>(), ref daleko);
        if (o2 == null) throw new InvalidOperationException("Budynek nie trafił do własnej sceny: " + scena + " (powód w dzienniku: A1_PODZIAL_SKIPPED)");
        holder.obszary = holder.obszary.Append(o2).ToArray(); EditorUtility.SetDirty(holder);
        Debug.Log("BRAX_WINDOWS dzielnica " + scena + " granice " + o2.granice.min.ToString("F0") + ".." + o2.granice.max.ToString("F0") + " kopia z daleka " + daleko + " trójkątów");
    }
}

public static class BraxWindowsDzialka
{
    /// <summary>prostokąt w metrach świata gry (x, z)</summary>
    static bool W(Rect[] r, float x, float z) { foreach (var a in r) if (a.Contains(new Vector2(x, z))) return true; return false; }

    /// <summary>Trawa 3D nie rośnie przez posadzkę: komórki 25 cm pod nowym budynkiem gasną w danych trawnika.</summary>
    public static int Trawa(Scene main, Rect[] teren)
    {
        int zgaszone = 0;
        foreach (var t in main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BraxChampionsTrawa3D>(true)))
        {
            var d = t.dane; if (!d) continue;
            var bity = new List<byte>(d.bity); float k = d.Komorka; bool zmiana = false;
            for (int l = 0; l < d.Latek; l++)
            {
                int ka = d.latkaKawalek[l]; float bx = d.x0 + ka % d.nx * d.kawalek, bz = d.z0 + ka / d.nx * d.kawalek; bool dotyka = false;
                foreach (var r in teren) if (bx < r.xMax && bx + d.kawalek > r.xMin && bz < r.yMax && bz + d.kawalek > r.yMin) dotyka = true;
                if (!dotyka) continue;
                int o = d.latkaBity[l];
                if (o < 0) { o = bity.Count; for (int i = 0; i < BraxChampionsTrawa3DDane.BajtowLatki; i++) bity.Add(255); d.latkaBity[l] = o; }
                for (int cz = 0; cz < BraxChampionsTrawa3DDane.Komorek; cz++)
                    for (int cx = 0; cx < BraxChampionsTrawa3DDane.Komorek; cx++)
                    {
                        if (!W(teren, bx + (cx + .5f) * k, bz + (cz + .5f) * k)) continue;
                        int b = cz * BraxChampionsTrawa3DDane.Komorek + cx, i = o + (b >> 3); byte m = (byte)(1 << (b & 7));
                        if ((bity[i] & m) == 0) continue; bity[i] = (byte)(bity[i] & ~m); zgaszone++; zmiana = true;
                    }
            }
            if (!zmiana) continue; d.bity = bity.ToArray(); EditorUtility.SetDirty(d);
        }
        Debug.Log("BRAX_WINDOWS trawa pod budynkiem: zgaszone komórki " + zgaszone);
        return zgaszone;
    }

    /// <summary>Drzewa, krzewy i ławki stojące w całości na wolnej działce ustępują budynkowi. Drogi, chodniki i to, co wystaje poza działkę, zostaje i trafia do spisu.</summary>
    public static void Zwolnij(Scene main, Rect[] teren, string nazwa)
    {
        var spis = new List<string>(); var usun = new HashSet<Transform>(); int wystaje = 0;
        Rect Poszerz(Rect r, float m) => Rect.MinMaxRect(r.xMin - m, r.yMin - m, r.xMax + m, r.yMax + m);
        bool Miesci(Bounds b) { foreach (var r0 in teren) { var r = Poszerz(r0, .6f); if (b.min.x >= r.xMin && b.max.x <= r.xMax && b.min.z >= r.yMin && b.max.z <= r.yMax) return true; } return false; }
        bool Dotyka(Bounds b) { foreach (var r in teren) if (b.min.x < r.xMax && b.max.x > r.xMin && b.min.z < r.yMax && b.max.z > r.yMin) return true; return false; }
        Bounds? Obrys(Transform t) { Bounds? b = null; foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (b == null) b = r.bounds; else { var c = b.Value; c.Encapsulate(r.bounds); b = c; } } return b; }
        foreach (var r in main.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)))
        {
            var b = r.bounds; if (!Dotyka(b) || b.max.y < .3f) continue;                               // płaskie: trawnik, chodnik, droga
            if (r.GetComponentInParent<BraxGymPlayer>(true) || r.GetComponentInParent<BraxChampionsObszarZDaleka>(true)) continue;
            if (!Miesci(b))
            {
                if (b.size.x < 60f && b.size.z < 60f && b.center.y > .3f) { wystaje++; spis.Add("ZOSTAJE (wystaje poza działkę) " + Sciezka(r.transform) + " " + b.ToString("F1")); }
                continue;
            }
            var t = r.transform;                                                                          // cały przedmiot, nie jedna jego siatka
            while (t.parent && Obrys(t.parent) is Bounds pb && Miesci(pb)) t = t.parent;
            usun.Add(t);
        }
        foreach (var t in usun.Where(x => x).ToArray())
        {
            if (!t) continue;
            var poza = PrefabUtility.GetOutermostPrefabInstanceRoot(t.gameObject);
            if (poza && poza != t.gameObject) PrefabUtility.UnpackPrefabInstance(poza, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            spis.Add("USUNIĘTE z działki " + Sciezka(t)); UnityEngine.Object.DestroyImmediate(t.gameObject);
        }
        Directory.CreateDirectory("../mistrzowie-evidence");
        File.WriteAllLines("../mistrzowie-evidence/dzialka-" + nazwa + ".txt", spis);
        Debug.Log("BRAX_WINDOWS działka " + nazwa + ": usunięte " + usun.Count + ", wystające " + wystaje + "\n" + string.Join("\n", spis.Take(60)));
    }
    static string Sciezka(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
#endif
