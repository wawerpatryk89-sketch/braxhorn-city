#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// Naprawa lic liter w bryłach (26.12.2026): obrys litery bierze się z krawędzi wspólnych ze ściankami bocznymi, a lico wypełnia się od nowa. Rusza tylko te litery, w których
// suma trójkątów nie zgadza się z powierzchnią obrysu (zalane oczka, zachodzące trójkąty); zdrowe zostają co do trójkąta.
public static class BraxLiteryRdzen
{
    public sealed class Wynik { public List<int> indeksy; public List<(int wzor, Vector3 poz)> nowe = new List<(int, Vector3)>(); public int naprawione, zdrowe, pominiete; }
    sealed class Pl { public Vector3 n; public float d; public List<int> t = new List<int>(); }

    /// <param name="v">wierzchołki całej siatki</param><param name="czesci">indeksy wszystkich części siatki</param><param name="k">która część to napis</param><param name="skala">ile metrów ma jednostka siatki</param>
    public static Wynik Napraw(Vector3[] v, List<int[]> czesci, int k, float skala)
    {
        float tol = .0003f / skala, siatka = .00012f / skala; var w = new Wynik { indeksy = new List<int>(czesci[k]) };
        // punkty w tym samym miejscu dostają jeden numer
        var nr = new int[v.Length]; var kub = new Dictionary<(int, int, int), List<int>>(); var pkt = new List<Vector3>(); for (int i = 0; i < v.Length; i++)
        {
            var p = v[i]; int x = Mathf.FloorToInt(p.x / siatka), y = Mathf.FloorToInt(p.y / siatka), z = Mathf.FloorToInt(p.z / siatka), jest = -1; for (int a = -1; a < 2 && jest < 0; a++) for (int b = -1; b < 2 && jest < 0; b++) for (int c = -1; c < 2 && jest < 0; c++) if (kub.TryGetValue((x + a, y + b, z + c), out var l)) foreach (int q in l) if ((pkt[q] - p).sqrMagnitude < siatka * siatka) { jest = q; break; }
            if (jest < 0) { jest = pkt.Count; pkt.Add(p); if (!kub.TryGetValue((x, y, z), out var l)) kub[(x, y, z)] = l = new List<int>(); l.Add(jest); } nr[i] = jest;
        }
        // wszystkie trójkąty siatki (ścianki bywają w innej części niż lico)
        var tA = new List<int>(); var tB = new List<int>(); var tC = new List<int>(); var nT = new List<Vector3>(); var naszOd = 0; int nasz = 0; for (int s = 0; s < czesci.Count; s++) { if (s == k) naszOd = tA.Count; var ix = czesci[s]; for (int i = 0; i + 2 < ix.Length; i += 3) { tA.Add(nr[ix[i]]); tB.Add(nr[ix[i + 1]]); tC.Add(nr[ix[i + 2]]); var c = Vector3.Cross(pkt[nr[ix[i + 1]]] - pkt[nr[ix[i]]], pkt[nr[ix[i + 2]]] - pkt[nr[ix[i]]]); float m = c.magnitude; nT.Add(m > siatka * siatka * .05f ? c * (1f / m) : Vector3.zero); } if (s == k) nasz = tA.Count - naszOd; }
        // płaszczyzny: zaczynają największe trójkąty; małe (szum współrzędnych psuje im normalną) trafiają tam, gdzie leżą wszystkie trzy ich punkty
        float PoleT(int i) => Vector3.Cross(pkt[tB[i]] - pkt[tA[i]], pkt[tC[i]] - pkt[tA[i]]).magnitude; var kol = new List<int>(); var wlk = new Dictionary<int, float>(); for (int i = naszOd; i < naszOd + nasz; i++) if (nT[i].sqrMagnitude > .5f) { kol.Add(i); wlk[i] = PoleT(i); } kol.Sort((x, y) => wlk[y].CompareTo(wlk[x])); float drobny = .00002f / (skala * skala);
        var pl = new List<Pl>(); foreach (int i in kol) { var n = nT[i]; Pl q = null; float prog = wlk[i] < drobny ? .99f : .9995f; foreach (var x in pl) if (Vector3.Dot(x.n, n) > prog && Mathf.Abs(Vector3.Dot(x.n, pkt[tA[i]]) - x.d) < tol && Mathf.Abs(Vector3.Dot(x.n, pkt[tB[i]]) - x.d) < tol && Mathf.Abs(Vector3.Dot(x.n, pkt[tC[i]]) - x.d) < tol) { q = x; break; } if (q == null) pl.Add(q = new Pl { n = n, d = Vector3.Dot(n, (pkt[tA[i]] + pkt[tB[i]] + pkt[tC[i]]) * (1f / 3f)) }); q.t.Add(i); }
        // krawędź → trójkąty, żeby szybko znaleźć ścianki
        var kr = new Dictionary<long, List<int>>(); void Kr(int a, int b, int t) { if (a == b) return; long q = a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a; if (!kr.TryGetValue(q, out var l)) kr[q] = l = new List<int>(2); l.Add(t); } for (int i = 0; i < tA.Count; i++) { Kr(tA[i], tB[i], i); Kr(tB[i], tC[i], i); Kr(tC[i], tA[i], i); }
        var usun = new HashSet<int>(); var dodaj = new List<int>(); var doda = new Dictionary<(int, int), int>(); int plNr = -1;
        foreach (var P in pl)
        {
            plNr++; if (P.t.Count < 4) continue; bool Na(int q) => Mathf.Abs(Vector3.Dot(P.n, pkt[q]) - P.d) < tol;
            var sas = new Dictionary<int, HashSet<int>>(); void Sas(int a, int b) { if (!sas.TryGetValue(a, out var l)) sas[a] = l = new HashSet<int>(); l.Add(b); }
            foreach (var e in kr) { int a = (int)(e.Key >> 32), b = (int)(e.Key & 0xffffffff); if (!Na(a) || !Na(b)) continue; foreach (int t in e.Value) if (nT[t].sqrMagnitude > .5f && Mathf.Abs(Vector3.Dot(nT[t], P.n)) < .8f) { Sas(a, b); Sas(b, a); break; } }
            if (sas.Count < 3) continue; var petle = new List<List<int>>(); var doPetli = new Dictionary<int, int>(); var byl = new HashSet<int>(); int zepsute = 0;
            foreach (int start in new List<int>(sas.Keys))
            {
                if (byl.Contains(start)) continue; var kom = new List<int> { start }; byl.Add(start); bool ok = true; for (int i = 0; i < kom.Count; i++) { if (sas[kom[i]].Count != 2) ok = false; foreach (int q in sas[kom[i]]) if (byl.Add(q)) kom.Add(q); } if (!ok || kom.Count < 3) { zepsute++; continue; }
                var o = new List<int> { start }; int pop = -1, ter = start; while (true) { int na = -1; foreach (int q in sas[ter]) if (q != pop) { na = q; break; } if (na < 0 || na == start) break; o.Add(na); pop = ter; ter = na; if (o.Count > kom.Count) break; } if (o.Count != kom.Count) { zepsute++; continue; } foreach (int q in o) doPetli[q] = petle.Count; petle.Add(o);
            }
            w.pominiete += zepsute; if (petle.Count == 0) continue;
            // na płasko: u × s = n
            var u = Vector3.Cross(Mathf.Abs(P.n.y) < .9f ? new Vector3(0f, 1f, 0f) : new Vector3(1f, 0f, 0f), P.n); u = u * (1f / u.magnitude); var sv = Vector3.Cross(P.n, u); var p2 = new List<Vector2>(); var glob = new List<int>(); var lok = new Dictionary<int, int>(); var sr = pkt[petle[0][0]]; int L(int q) { if (!lok.TryGetValue(q, out int x)) { lok[q] = x = p2.Count; glob.Add(q); var r = pkt[q] - sr; p2.Add(new Vector2(Vector3.Dot(r, u) * skala, Vector3.Dot(r, sv) * skala)); } return x; }
            var pet = new List<List<int>>(); foreach (var o in petle) { var x = new List<int>(); foreach (int q in o) x.Add(L(q)); pet.Add(x); } int m = pet.Count; var gl = new int[m]; var ro = new int[m]; var ab = new float[m]; for (int i = 0; i < m; i++) { ab[i] = Mathf.Abs(BraxTrojkaty.Pole(p2, pet[i])); ro[i] = -1; }
            for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) if (i != j && ab[j] > ab[i] && BraxTrojkaty.Wewnatrz(p2, pet[j], (p2[pet[i][0]] + p2[pet[i][1]]) * .5f)) { gl[i]++; if (ro[i] < 0 || ab[j] < ab[ro[i]]) ro[i] = j; }
            int Obszar(int petla) => gl[petla] % 2 == 0 ? petla : ro[petla];
            var wO = new Dictionary<int, List<int>>(); foreach (int t in P.t) { int a = doPetli.TryGetValue(tA[t], out int x) ? Obszar(x) : -1, b = doPetli.TryGetValue(tB[t], out x) ? Obszar(x) : -1, c = doPetli.TryGetValue(tC[t], out x) ? Obszar(x) : -1; if (a < 0 || a != b || b != c) continue; if (!wO.TryGetValue(a, out var l)) wO[a] = l = new List<int>(); l.Add(t); }
            // drzazgi: trójkąty bez powierzchni albo z rozjechaną normalną, rozpięte na tych samych literach
            var drz = new Dictionary<int, List<int>>(); var wP = new HashSet<int>(P.t); for (int t = naszOd; t < naszOd + nasz; t++) { if (wP.Contains(t) || nT[t].sqrMagnitude > .5f && Vector3.Dot(nT[t], P.n) < .5f) continue; if (!doPetli.TryGetValue(tA[t], out int x) || !doPetli.TryGetValue(tB[t], out int y) || !doPetli.TryGetValue(tC[t], out int q) || Obszar(x) != Obszar(y) || Obszar(y) != Obszar(q)) continue; if (!drz.TryGetValue(Obszar(x), out var l)) drz[Obszar(x)] = l = new List<int>(); l.Add(t); }
            for (int o = 0; o < m; o++)
            {
                if (gl[o] % 2 != 0 || !wO.TryGetValue(o, out var tu)) continue; var kom = new List<List<int>> { pet[o] }; float cel = ab[o]; for (int j = 0; j < m; j++) if (ro[j] == o && gl[j] % 2 == 1) { kom.Add(pet[j]); cel -= ab[j]; }
                float suma = 0f; foreach (int t in tu) suma += Vector3.Cross(pkt[tB[t]] - pkt[tA[t]], pkt[tC[t]] - pkt[tA[t]]).magnitude * .5f * skala * skala; if (cel < 1e-9f || Mathf.Abs(suma - cel) <= cel * .02f) { w.zdrowe++; continue; }
                var nw = BraxTrojkaty.Wypelnij(p2, kom, out float pole); if (nw == null) { w.pominiete++; continue; } float wyszlo = 0f; for (int i = 0; i < nw.Count; i += 3) { Vector2 a = p2[nw[i]], b = p2[nw[i + 1]], c = p2[nw[i + 2]]; wyszlo += Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) * .5f; } if (Mathf.Abs(wyszlo - pole) > pole * .004f) { w.pominiete++; continue; }
                // te same wierzchołki co w starym licu (mają jego normalne), brakujące dostają kopię
                var ma = new Dictionary<int, int>(); int wz = -1; foreach (int t in P.t) for (int c = 0; c < 3; c++) { int wi = czesci[k][(t - naszOd) * 3 + c]; if (!ma.ContainsKey(nr[wi])) ma[nr[wi]] = wi; if (wz < 0) wz = wi; } foreach (int t in tu) usun.Add(t - naszOd); if (drz.TryGetValue(o, out var dr)) foreach (int t in dr) usun.Add(t - naszOd);
                foreach (int q in nw) { int g = glob[q]; if (!ma.TryGetValue(g, out int wi)) { if (!doda.TryGetValue((plNr, g), out wi)) { wi = v.Length + w.nowe.Count; doda[(plNr, g)] = wi; w.nowe.Add((wz, pkt[g])); } ma[g] = wi; } dodaj.Add(wi); } w.naprawione++;
            }
        }
        if (w.naprawione > 0) { var st = czesci[k]; w.indeksy.Clear(); for (int i = 0; i + 2 < st.Length; i += 3) if (!usun.Contains(i / 3)) { w.indeksy.Add(st[i]); w.indeksy.Add(st[i + 1]); w.indeksy.Add(st[i + 2]); } w.indeksy.AddRange(dodaj); }
        return w;
    }
}
#endif
