#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// SIEĆ DRÓG PIESZYCH. Miasto ma półtora kilometra, a jedno wyszukanie drogi na siatce Unity zwiedza ograniczoną liczbę pól i dalej oddaje drogę urwaną.
// Montaż (BraxWindowsSiec) stawia węzły na chodnikach, placach i alejkach i sprawdza każde połączenie prawdziwą drogą po siatce. Tutaj droga daleka powstaje
// z węzłów, a siatka liczy tylko krótkie odcinki: dojście do pierwszego węzła i zejście z ostatniego. Jezdnia kosztuje, więc przechodzi się na skrzyżowaniach.
[Serializable] public sealed class BraxSiec
{
    public Vector3[] wezly = new Vector3[0]; public int[] od = new int[0], cel = new int[0], rogOd = new int[0]; public float[] koszt = new float[0]; public Vector3[] rogi = new Vector3[0];
    /// <summary>pary punktów (skąd, dokąd): krótkie połączenia tam, gdzie siatkę przerywa stopień albo szczelina</summary>
    public Vector3[] lacza = new Vector3[0]; public float K = 1.2944444f;
    public bool Jest => wezly != null && wezly.Length > 1 && od.Length == wezly.Length + 1;
    [NonSerialized] float[] g; [NonSerialized] int[] skad, znak; [NonSerialized] int nr; [NonSerialized] NavMeshPath sciezka;
    [NonSerialized] readonly List<Vector3> pocz = new List<Vector3>(), kon = new List<Vector3>(); [NonSerialized] readonly List<(float f, int n)> kopiec = new List<(float, int)>(); [NonSerialized] readonly List<int> lista = new List<int>();

    public static List<NavMeshLinkInstance> Wlacz(BraxSiec s)
    {
        var w = new List<NavMeshLinkInstance>(); if (s == null || s.lacza == null) return w; int ag = NavMesh.GetSettingsByIndex(0).agentTypeID;
        for (int i = 0; i + 1 < s.lacza.Length; i += 2) w.Add(NavMesh.AddLink(new NavMeshLinkData { startPosition = s.lacza[i], endPosition = s.lacza[i + 1], width = 1.1f * s.K, bidirectional = true, area = 0, costModifier = -1f, agentTypeID = ag })); return w;
    }
    static float Dl(Vector3[] c) { float d = 0f; for (int i = 1; i < c.Length; i++) d += Vector3.Distance(c[i - 1], c[i]); return d; }

    /// <summary>Węzeł, do którego da się dojść z punktu: najpierw te leżące po drodze do celu.</summary>
    int Wezel(Vector3 p, Vector3 dokad, List<Vector3> droga)
    {
        droga.Clear(); sciezka ??= new NavMeshPath(); int zap = -1; float zapDl = 1e9f; Vector3[] zapC = null;
        foreach (float zasieg in new[] { 48f * K, 130f * K })
        {
            var b = new int[5]; var o = new float[5]; for (int i = 0; i < 5; i++) { b[i] = -1; o[i] = 1e9f; }
            for (int i = 0; i < wezly.Length; i++)
            {
                var d = wezly[i] - p; float l = d.sqrMagnitude; if (l > zasieg * zasieg) continue; float f = Mathf.Sqrt(l) * 1.2f + Mathf.Abs(d.y) * 3f + Vector3.Distance(wezly[i], dokad); if (f >= o[4]) continue;
                int k = 4; while (k > 0 && o[k - 1] > f) { o[k] = o[k - 1]; b[k] = b[k - 1]; k--; } o[k] = f; b[k] = i;
            }
            foreach (int i in b)
            {
                if (i < 0 || !NavMesh.CalculatePath(p, wezly[i], NavMesh.AllAreas, sciezka) || sciezka.status != NavMeshPathStatus.PathComplete) continue; var c = sciezka.corners; float l = Dl(c);
                if (l < Vector3.Distance(p, wezly[i]) * 2.2f + 12f * K) { droga.AddRange(c); return i; } if (l < zapDl) { zapDl = l; zap = i; zapC = c; }
            }
            if (zap >= 0) { droga.AddRange(zapC); return zap; }
        }
        return -1;
    }
    /// <summary>Czy punkt jest połączony z miastem.</summary>
    public bool Polaczony(Vector3 p) => Jest && Wezel(p, p, pocz) >= 0;

    void Wloz(float f, int n) { kopiec.Add((f, n)); int i = kopiec.Count - 1; while (i > 0) { int r = (i - 1) / 2; if (kopiec[r].f <= kopiec[i].f) break; (kopiec[r], kopiec[i]) = (kopiec[i], kopiec[r]); i = r; } }
    int Wyjmij() { int w = kopiec[0].n, k = kopiec.Count - 1; kopiec[0] = kopiec[k]; kopiec.RemoveAt(k); int i = 0; while (true) { int l = 2 * i + 1; if (l >= k) break; if (l + 1 < k && kopiec[l + 1].f < kopiec[l].f) l++; if (kopiec[i].f <= kopiec[l].f) break; (kopiec[l], kopiec[i]) = (kopiec[i], kopiec[l]); i = l; } return w; }

    /// <summary>Droga przez miasto: rogi od punktu a do punktu b. Fałsz, gdy któregoś końca nie ma w sieci.</summary>
    public bool Trasa(Vector3 a, Vector3 b, List<Vector3> w)
    {
        if (!Jest) return false; int s = Wezel(a, b, pocz); if (s < 0) return false; int e = Wezel(b, wezly[s], kon); if (e < 0) return false;
        int n = wezly.Length; if (g == null || g.Length != n) { g = new float[n]; skad = new int[n]; znak = new int[n]; nr = 0; } nr += 2; kopiec.Clear(); g[s] = 0f; skad[s] = -1; znak[s] = nr; Wloz(0f, s); bool jest = false; var cp = wezly[e];
        while (kopiec.Count > 0)
        {
            int u = Wyjmij(); if (u == e) { jest = true; break; } if (znak[u] == nr + 1) continue; znak[u] = nr + 1;      // nr = otwarty, nr + 1 = zamknięty
            for (int k = od[u]; k < od[u + 1]; k++) { int v = cel[k]; if (znak[v] == nr + 1) continue; float c = g[u] + koszt[k]; if (znak[v] == nr && c >= g[v]) continue; znak[v] = nr; g[v] = c; skad[v] = k; Wloz(c + Vector3.Distance(wezly[v], cp), v); }
        }
        if (!jest) return false; lista.Clear(); for (int u = e; u != s;) { int k = skad[u]; lista.Add(k); u = Poczatek(k); } w.AddRange(pocz);
        for (int i = lista.Count - 1; i >= 0; i--) { int k = lista[i]; for (int r = rogOd[k]; r < rogOd[k + 1]; r++) w.Add(rogi[r]); w.Add(wezly[cel[k]]); } for (int i = kon.Count - 2; i >= 0; i--) w.Add(kon[i]); return true;
    }
    int Poczatek(int k) { int a = 0, b = wezly.Length; while (b - a > 1) { int m = (a + b) / 2; if (od[m] <= k) a = m; else b = m; } return a; }
}
#endif
