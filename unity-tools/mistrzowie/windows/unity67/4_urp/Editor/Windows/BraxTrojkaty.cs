#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// Wypełnia obrys litery trójkątami, z oczkami w A, B, R, 0, 8. Obrysy to zamknięte pętle punktów; co jest dziurą, wychodzi z zagnieżdżenia.
public static class BraxTrojkaty
{
    static float Kr(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    public static float Pole(IList<Vector2> p, List<int> t) { double s = 0; for (int i = 0, j = t.Count - 1; i < t.Count; j = i++) s += (double)p[t[j]].x * p[t[i]].y - (double)p[t[i]].x * p[t[j]].y; return (float)(s * .5); }
    public static bool Wewnatrz(IList<Vector2> p, List<int> t, Vector2 q) { bool w = false; for (int i = 0, j = t.Count - 1; i < t.Count; j = i++) { Vector2 a = p[t[i]], b = p[t[j]]; if ((a.y > q.y) != (b.y > q.y) && q.x < (b.x - a.x) * (q.y - a.y) / (b.y - a.y) + a.x) w = !w; } return w; }
    static bool Przecina(Vector2 a, Vector2 b, Vector2 c, Vector2 d) { float o1 = Kr(a, b, c), o2 = Kr(a, b, d), o3 = Kr(c, d, a), o4 = Kr(c, d, b); return ((o1 > 0 && o2 < 0) || (o1 < 0 && o2 > 0)) && ((o3 > 0 && o4 < 0) || (o3 < 0 && o4 > 0)); }
    static bool WTrojkacie(Vector2 a, Vector2 b, Vector2 c, Vector2 q, float e) => Kr(a, b, q) >= -e && Kr(b, c, q) >= -e && Kr(c, a, q) >= -e;

    /// <summary>Trójkąty (numery punktów, przeciwnie do zegara) albo null, gdy obrys jest uszkodzony. pole: ile powierzchni powinno wyjść.</summary>
    public static List<int> Wypelnij(IList<Vector2> p, List<List<int>> petle, out float pole)
    {
        pole = 0f; var wyn = new List<int>(); int n = petle.Count; var glebokosc = new int[n]; var rodzic = new int[n]; var ab = new float[n]; for (int i = 0; i < n; i++) { ab[i] = Mathf.Abs(Pole(p, petle[i])); rodzic[i] = -1; }
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (i != j && ab[j] > ab[i] && Wewnatrz(p, petle[j], (p[petle[i][0]] + p[petle[i][1]]) * .5f)) { glebokosc[i]++; if (rodzic[i] < 0 || ab[j] < ab[rodzic[i]]) rodzic[i] = j; }
        for (int i = 0; i < n; i++)
        {
            if (glebokosc[i] % 2 != 0) { pole -= ab[i]; continue; } pole += ab[i]; var ob = new List<int>(petle[i]); if (Pole(p, ob) < 0f) ob.Reverse(); var dz = new List<List<int>>(); for (int j = 0; j < n; j++) if (rodzic[j] == i && glebokosc[j] % 2 == 1) { var d = new List<int>(petle[j]); if (Pole(p, d) > 0f) d.Reverse(); dz.Add(d); }
            dz.Sort((x, y) => Prawy(p, y).CompareTo(Prawy(p, x))); for (int k = 0; k < dz.Count; k++) if (!Most(p, ob, dz, k)) return null;
            if (!Uszy(p, ob, wyn)) return null;
        }
        return wyn;
    }
    static float Prawy(IList<Vector2> p, List<int> t) { float x = float.MinValue; foreach (int i in t) x = Mathf.Max(x, p[i].x); return x; }
    // łączy dziurę z obrysem najkrótszym mostkiem, który niczego nie przecina
    static bool Most(IList<Vector2> p, List<int> ob, List<List<int>> dz, int nr)
    {
        var d = dz[nr]; var pary = new List<(float o, int a, int b)>(); for (int a = 0; a < ob.Count; a++) for (int b = 0; b < d.Count; b++) pary.Add(((p[ob[a]] - p[d[b]]).sqrMagnitude, a, b)); pary.Sort((x, y) => x.o.CompareTo(y.o));
        foreach (var q in pary)
        {
            Vector2 A = p[ob[q.a]], B = p[d[q.b]]; Vector2 po = p[ob[(q.a + ob.Count - 1) % ob.Count]], na = p[ob[(q.a + 1) % ob.Count]]; bool wypukly = Kr(po, A, na) >= 0f, l1 = Kr(po, A, B) > 0f, l2 = Kr(A, na, B) > 0f; if (wypukly ? !(l1 && l2) : !(l1 || l2)) continue;
            bool zle = false; for (int k = 0; k < ob.Count && !zle; k++) zle = Przecina(A, B, p[ob[k]], p[ob[(k + 1) % ob.Count]]); for (int m = nr; m < dz.Count && !zle; m++) for (int k = 0; k < dz[m].Count && !zle; k++) zle = Przecina(A, B, p[dz[m][k]], p[dz[m][(k + 1) % dz[m].Count]]); if (zle) continue;
            var w = new List<int>(); for (int k = 0; k < d.Count; k++) w.Add(d[(q.b + k) % d.Count]); w.Add(d[q.b]); w.Add(ob[q.a]); ob.InsertRange(q.a + 1, w); return true;
        }
        return false;
    }
    static bool Uszy(IList<Vector2> p, List<int> ob, List<int> wyn)
    {
        var t = new List<int>(ob); float skala = Mathf.Abs(Pole(p, ob)); int proby = 0;
        while (t.Count > 3)
        {
            int naj = -1; float jak = -1f; int luz = -1; for (int i = 0; i < t.Count; i++)
            {
                int ia = t[(i + t.Count - 1) % t.Count], ib = t[i], ic = t[(i + 1) % t.Count]; Vector2 a = p[ia], b = p[ib], c = p[ic]; float k = Kr(a, b, c); if (Mathf.Abs(k) <= skala * 1e-7f || (a - c).sqrMagnitude < 1e-14f) { luz = i; continue; } if (k < 0f) continue;
                bool zle = false; for (int j = 0; j < t.Count && !zle; j++) { int q = t[j]; if (q == ia || q == ib || q == ic) continue; Vector2 v = p[q]; if ((v - a).sqrMagnitude < 1e-14f || (v - b).sqrMagnitude < 1e-14f || (v - c).sqrMagnitude < 1e-14f) continue; zle = WTrojkacie(a, b, c, v, 0f); } if (zle) continue;
                float dl = Mathf.Max((a - b).sqrMagnitude, Mathf.Max((b - c).sqrMagnitude, (c - a).sqrMagnitude)), ks = k / dl; if (ks > jak) { jak = ks; naj = i; }
            }
            if (naj < 0) { if (luz < 0) return false; t.RemoveAt(luz); if (++proby > ob.Count) return false; continue; }
            wyn.Add(t[(naj + t.Count - 1) % t.Count]); wyn.Add(t[naj]); wyn.Add(t[(naj + 1) % t.Count]); t.RemoveAt(naj);
        }
        if (t.Count == 3 && Kr(p[t[0]], p[t[1]], p[t[2]]) > 0f) wyn.AddRange(t); return true;
    }
}
#endif
