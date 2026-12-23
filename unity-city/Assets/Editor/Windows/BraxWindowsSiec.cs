#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// Budowa sieci dróg pieszych (BraxSiec) na gotowej siatce chodzenia: węzły na chodnikach wzdłuż ulic i co kilkanaście metrów w parkach, na placach, promenadzie
// i plaży; połączenia tylko tam, gdzie siatka naprawdę przepuszcza. Raport: ile jest osobnych kawałków miasta, jak duże są i gdzie leży najbliższa szczelina.
public static class BraxWindowsSiec
{
    static readonly NavMeshPath sc = new NavMeshPath();
    static bool Droga(Vector3 a, Vector3 b, out Vector3[] rogi, out float dl)
    {
        dl = 0f; rogi = null; if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, sc) || sc.status != NavMeshPathStatus.PathComplete) return false;
        rogi = sc.corners; for (int i = 1; i < rogi.Length; i++) dl += Vector3.Distance(rogi[i - 1], rogi[i]); return true;
    }
    static Vector3 Kres(Vector3 a, Vector3 b) => NavMesh.CalculatePath(a, b, NavMesh.AllAreas, sc) && sc.corners.Length > 0 ? sc.corners[sc.corners.Length - 1] : a;

    public static BraxSiec Zbuduj(float K, Bounds zakres, Action<string> uwaga)
    {
        var zegar = System.Diagnostics.Stopwatch.StartNew(); var w = new List<Vector3>(); var kratki = new Dictionary<(int, int), List<int>>(); float kr = 26f * K; const int BezJezdni = ~(1 << 3); float dawny = NavMesh.GetAreaCost(3); NavMesh.SetAreaCost(3, 14f);
        try
        {
            (int, int) Kr(Vector3 p) => (Mathf.FloorToInt(p.x / kr), Mathf.FloorToInt(p.z / kr));
            IEnumerable<int> Obok(Vector3 p, float r) { var (i, j) = Kr(p); int n = Mathf.CeilToInt(r / kr); for (int a = -n; a <= n; a++) for (int b = -n; b <= n; b++) if (kratki.TryGetValue((i + a, j + b), out var l)) foreach (int k in l) if ((w[k] - p).sqrMagnitude < r * r) yield return k; }
            bool Dodaj(float x, float y, float z, float r, float odstep)
            {
                if (!NavMesh.SamplePosition(new Vector3(x, y, z) * K, out var h, r * K, BezJezdni)) return false; if (Mathf.Abs(h.position.y - y * K) > 2.4f * K) return false; if (Obok(h.position, odstep * K).Any(q => Mathf.Abs(w[q].y - h.position.y) < 2f * K)) return true;
                w.Add(h.position); var k = Kr(h.position); if (!kratki.TryGetValue(k, out var l)) kratki[k] = l = new List<int>(); l.Add(w.Count - 1); return true;
            }
            // chodniki: narożniki skrzyżowań i obie strony każdej ulicy
            var X = BraxUlice.X; var Z = BraxUlice.Z; foreach (float x in X) foreach (float z in Z) foreach (float a in new[] { -13.5f, 13.5f }) foreach (float b in new[] { -13.5f, 13.5f }) Dodaj(x + a, .2f, z + b, 4f, 4f);
            foreach (float x in X) foreach (float a in new[] { -12.6f, 12.6f }) for (int j = 0; j + 1 < Z.Length; j++) { float l = Z[j + 1] - Z[j] - 44f; int n = Mathf.Max(1, Mathf.RoundToInt(l / 24f)); for (int i = 0; i <= n; i++) Dodaj(x + a, .2f, Z[j] + 22f + l * i / n, 3.5f, 7f); }
            foreach (float z in Z) foreach (float a in new[] { -12.6f, 12.6f }) for (int j = 0; j + 1 < X.Length; j++) { float l = X[j + 1] - X[j] - 44f; int n = Mathf.Max(1, Mathf.RoundToInt(l / 24f)); for (int i = 0; i <= n; i++) Dodaj(X[j] + 22f + l * i / n, .2f, z + a, 3.5f, 7f); }
            int naUlicach = w.Count;
            // reszta miasta: tam, gdzie w pobliżu nie ma jeszcze węzła
            var lo = zakres.min / K; var hi = zakres.max / K; foreach (float y in new[] { .2f, 1.7f, 3.6f, -1.6f, 5.6f, 7.8f, 10f, 12.2f, 14.4f }) for (float z = lo.z + 7f; z < hi.z; z += 14f) for (float x = lo.x + 7f; x < hi.x; x += 14f) if ((y < 5f || z > 940f || x > 1140f) && !Obok(new Vector3(x, y, z) * K, 13f * K).Any(q => Mathf.Abs(w[q].y - y * K) < 2f * K)) Dodaj(x, y, z, 6f, 9f);
            if (w.Count < 50) throw new InvalidDataException("sieć dróg: węzłów tylko " + w.Count);

            // połączenia: najbliżsi sąsiedzi, bez nadmiarowych boków trójkątów
            int N = w.Count; var kraw = new List<(int a, int b, float c, Vector3[] r)>(); var ma = new HashSet<(int, int)>(); var ojciec = Enumerable.Range(0, N).ToArray(); int Kor(int i) { while (ojciec[i] != i) i = ojciec[i] = ojciec[ojciec[i]]; return i; }
            bool Polacz(int a, int b, float ileRazy)
            {
                var kl = a < b ? (a, b) : (b, a); if (ma.Contains(kl)) return true; if (!Droga(w[a], w[b], out var r, out float dl) || dl > Vector3.Distance(w[a], w[b]) * ileRazy + 9f * K) return false; float c = 0f;
                for (int i = 1; i < r.Length; i++) { float d = Vector3.Distance(r[i - 1], r[i]); int n = Mathf.Max(1, Mathf.CeilToInt(d / (2.5f * K))); for (int k = 0; k < n; k++) { bool jezdnia = NavMesh.SamplePosition(Vector3.Lerp(r[i - 1], r[i], (k + .5f) / n), out var h, .7f * K, NavMesh.AllAreas) && (h.mask & (1 << 3)) != 0; c += d / n * (jezdnia ? 14f : 1f); } }
                ma.Add(kl); kraw.Add((a, b, c, r)); ojciec[Kor(a)] = Kor(b); return true;
            }
            for (int i = 0; i < N; i++) { var wziete = new List<int>(); foreach (int j in Obok(w[i], 40f * K).Where(q => q != i).OrderBy(q => (w[q] - w[i]).sqrMagnitude).Take(18)) { if (wziete.Count >= 7) break; float d = Vector3.Distance(w[i], w[j]); if (wziete.Any(q => Vector3.Distance(w[q], w[j]) < .72f * d)) continue; if (Polacz(i, j, 1.9f)) wziete.Add(j); } }

            // kawałki miasta: największy jest miastem, duże sąsiednie dołącza krótkie przejście przez stopień albo szczelinę
            var lacza = new List<Vector3>(); var inst = new List<NavMeshLinkInstance>(); int ag = NavMesh.GetSettingsByIndex(0).agentTypeID; List<List<int>> Kawalki() => Enumerable.Range(0, N).GroupBy(Kor).Select(q => q.ToList()).OrderByDescending(q => q.Count).ToList(); string M(Vector3 p) => "(" + (p.x / K).ToString("F0") + ", " + (p.y / K).ToString("F1") + ", " + (p.z / K).ToString("F0") + ")";
            var kaw = Kawalki(); Debug.Log("BRAX_SIEC węzłów " + N + " (przy ulicach " + naUlicach + "), połączeń " + kraw.Count + ", kawałków " + kaw.Count + ": " + string.Join(", ", kaw.Take(14).Select(q => q.Count + " przy " + M(q.Aggregate(Vector3.zero, (s, i) => s + w[i]) / q.Count))));
            for (int proba = 0; proba < 40; proba++)
            {
                kaw = Kawalki(); bool cos = false; foreach (var q in kaw.Skip(1).Where(q => q.Count >= 10))
                {
                    var pary = new List<(float d, int a, int b)>(); var glowny = new HashSet<int>(kaw[0]); foreach (int b in q) foreach (int a in Obok(w[b], 60f * K)) if (glowny.Contains(a)) pary.Add((Vector3.Distance(w[a], w[b]), a, b));
                    float naj = 1e9f; Vector3 na = default, nb = default; int wa = 0, wb = 0; foreach (var (_, a, b) in pary.OrderBy(t => t.d).Take(60)) { var e = Kres(w[a], w[b]); var f = Kres(w[b], e); e = Kres(w[a], f); float d = Vector3.Distance(e, f); if (d < naj) { naj = d; na = e; nb = f; wa = a; wb = b; } }
                    var roz = nb - na; float pion = Mathf.Abs(roz.y); roz.y = 0f; if (naj > 1e8f || roz.magnitude > 2.6f * K || pion > 1.1f * K || Physics.Linecast(na + Vector3.up * 1.5f * K, nb + Vector3.up * 1.5f * K, ~0, QueryTriggerInteraction.Ignore)) continue;
                    lacza.Add(na); lacza.Add(nb); inst.Add(NavMesh.AddLink(new NavMeshLinkData { startPosition = na, endPosition = nb, width = 1.1f * K, bidirectional = true, area = 0, costModifier = -1f, agentTypeID = ag }));
                    bool ok = Polacz(wa, wb, 6f); if (!ok) { float d = Vector3.Distance(w[wa], na) + naj + Vector3.Distance(nb, w[wb]); ma.Add(wa < wb ? (wa, wb) : (wb, wa)); kraw.Add((wa, wb, d, new[] { w[wa], na, nb, w[wb] })); ojciec[Kor(wa)] = Kor(wb); } cos = true; Debug.Log("BRAX_SIEC przejście " + M(na) + " do " + M(nb) + ", dołączone węzły: " + q.Count + (ok ? "" : ", siatka go nie potwierdza")); break;
                }
                if (!cos) break;
            }
            kaw = Kawalki(); foreach (var q in kaw.Skip(1).Where(q => q.Count >= 10).Take(20))
            {
                float naj = 1e9f; Vector3 na = default, nb = default; foreach (int b in q) foreach (int a in kaw[0]) { float d = (w[a] - w[b]).sqrMagnitude; if (d < naj) { naj = d; na = w[a]; nb = w[b]; } } var e = Kres(na, nb); var f = Kres(nb, e);
                Debug.Log("BRAX_SIEC osobny kawałek: węzłów " + q.Count + ", najbliżej miasta " + M(f) + ", miasto kończy się " + M(e) + ", szczelina " + (Vector3.Distance(e, f) / K).ToString("F1") + " m");
            }
            foreach (var l in inst) l.Remove(); int[] nowe = Enumerable.Repeat(-1, N).ToArray(); for (int i = 0; i < kaw[0].Count; i++) nowe[kaw[0][i]] = i; int G = kaw[0].Count; if (G < N * .3f) uwaga("sieć dróg: połączona tylko część miasta, węzłów " + G + " z " + N);
            var s = new BraxSiec { K = K, wezly = kaw[0].Select(i => w[i]).ToArray(), lacza = lacza.ToArray() }; var wych = new List<(int b, float c, Vector3[] r, bool odwr)>[G]; for (int i = 0; i < G; i++) wych[i] = new List<(int, float, Vector3[], bool)>();
            foreach (var (a, b, c, r) in kraw) { int x = nowe[a], y = nowe[b]; if (x < 0 || y < 0) continue; wych[x].Add((y, c, r, false)); wych[y].Add((x, c, r, true)); }
            var od = new List<int> { 0 }; var cel = new List<int>(); var ko = new List<float>(); var ro = new List<int> { 0 }; var rg = new List<Vector3>(); foreach (var l in wych) { foreach (var (b, c, r, odwr) in l) { cel.Add(b); ko.Add(c); for (int i = 1; i + 1 < r.Length; i++) rg.Add(r[odwr ? r.Length - 1 - i : i]); ro.Add(rg.Count); } od.Add(cel.Count); }
            s.od = od.ToArray(); s.cel = cel.ToArray(); s.koszt = ko.ToArray(); s.rogOd = ro.ToArray(); s.rogi = rg.ToArray(); Debug.Log("BRAX_SIEC gotowa: węzłów " + G + ", połączeń " + cel.Count / 2 + ", przejść " + lacza.Count / 2 + ", poza siecią " + (N - G) + ", " + zegar.Elapsed.TotalSeconds.ToString("F0") + " s"); return s;
        }
        finally { NavMesh.SetAreaCost(3, dawny); }
    }
}
#endif
