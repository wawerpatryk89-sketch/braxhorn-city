// MIASTO R1 — AUDYT TEKSTUR CAŁEJ SCENY MIASTA (7.12.2026). Właściciel z gry: „te budynki nie mają tekstur”, „połowa budynku ma
// teksturę, a połowa nie”, „każdy budynek ma mieć teksturę, powtarzam setny raz”, 18:20: „tam nie ma tekstur… z kartonu domki”.
// Jeden przebieg po gotowej scenie (tylko odczyt, niczego nie zmienia): każdy widoczny renderer większy niż 2 m i każdy jego
// materiał. Materiał BEZ mapy koloru (_MainTex pusta) albo z mapą mniejszą niż 256 px to „bez tekstury” — z wyjątkiem szkła,
// świecących opraw, wody, nieba, liści i okien z pokojem (shader okna). Wynik w logu BRAXHORN_BEZ_TEKSTURY: suma powierzchni
// (m², przybliżenie z obrysu) per grupa sceny (3 pierwsze poziomy hierarchii) i materiał, malejąco — lista do poprawek.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BraxAudytTekstur
{
    static readonly string[] Wyjatki = { "szk", "glass", "szyb", "okno", "window", "woda", "water", "niebo", "sky", "lisc", "liść", "leaf",
                                         "emisj", "swiec", "świec", "lamp", "klosz", "neon", "ekran", "screen", "lustro", "mirror", "cień", "cien",
                                         "shadow", "laser", "atrapa", "z daleka", "panoram", "horyzont", "kolizj" };

    static bool Wyjatek(Material m)
    {
        string n = (m.name + " " + (m.shader ? m.shader.name : "")).ToLowerInvariant();
        if (Wyjatki.Any(n.Contains)) return true;
        if (m.renderQueue >= 3000) return true;                                     // przezroczyste
        if (m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION")) return true;
        return false;
    }

    static string Grupa(Transform t)
    {
        var lan = new List<string>();
        for (var q = t; q; q = q.parent) lan.Add(q.name);
        lan.Reverse();
        return string.Join(" / ", lan.Take(3));
    }

    public static void Wykonaj(Scene scena)
    {
        var suma = new Dictionary<string, float>(); var ile = new Dictionary<string, int>();
        int rend = 0, matOk = 0, matBez = 0, matMala = 0;
        foreach (var root in scena.GetRootGameObjects())
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!r.enabled) continue;
                var b = r.bounds; float mx = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (mx < 2f) continue;
                rend++;
                var ms = r.sharedMaterials; if (ms == null || ms.Length == 0) continue;
                float pole = 2f * (b.size.x * b.size.y + b.size.y * b.size.z + b.size.x * b.size.z) / (6f * ms.Length);   // ~ widoczna część na materiał
                foreach (var m in ms)
                {
                    if (!m || Wyjatek(m)) continue;
                    Texture t = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    string stan;
                    if (!t) { stan = "BEZ TEKSTURY"; matBez++; }
                    else if (t.width < 256) { stan = "mała " + t.width + "px"; matMala++; }
                    else { matOk++; continue; }
                    string k = Grupa(r.transform) + " | " + m.name + " | " + (m.shader ? m.shader.name : "?") + " | " + stan;
                    suma.TryGetValue(k, out var s); suma[k] = s + pole;
                    ile.TryGetValue(k, out var c); ile[k] = c + 1;
                }
            }
        var lista = suma.OrderByDescending(p => p.Value).ToList();
        Debug.Log("BRAXHORN_BEZ_TEKSTURY renderery>2m=" + rend + " materiały_z_teksturą=" + matOk + " bez_tekstury=" + matBez + " mała_tekstura=" + matMala +
                  " pozycji=" + lista.Count + " razem≈" + lista.Sum(p => p.Value).ToString("F0") + " m²");
        foreach (var p in lista.Take(120))
            Debug.Log("BRAXHORN_BEZ_TEKSTURY " + p.Value.ToString("F0").PadLeft(7) + " m² ×" + ile[p.Key] + " | " + p.Key);
        BraxRegion.Note("audyt tekstur: bez tekstury " + matBez + ", mała " + matMala + ", z teksturą " + matOk + " (renderery > 2 m: " + rend + ")");
    }
}
