using System.Collections.Generic;
using UnityEngine;

internal static class BraxR1SzybyUV
{
    static readonly int[] Quad = { 0, 1, 2, 0, 2, 3 };

    // W BYD2 każdy bok ma własne wierzchołki. Porównujemy pozycje dokładnie,
    // tak aby nie zespolić dwóch sąsiednich szyb przez tolerancję odległości.
    static bool Zamknieta(Vector3[] v, Vector3[] n, int start)
    {
        var rogi = new Dictionary<Vector3, int>();
        var krawedzie = new HashSet<(Vector3 a, Vector3 b)>();
        Vector3 srodek = Vector3.zero;
        for (int j = start; j < start + 24; j++)
        {
            rogi.TryGetValue(v[j], out int ile);
            rogi[v[j]] = ile + 1;
            srodek += v[j] - v[start];
        }
        if (rogi.Count != 8) return false;
        foreach (int ile in rogi.Values) if (ile != 3) return false;
        srodek = v[start] + srodek / 24f;
        for (int f = start; f < start + 24; f += 4)
        {
            var a = v[f + 1] - v[f];
            var b = v[f + 2] - v[f];
            var c = v[f + 3] - v[f];
            var normalna = Vector3.Cross(a, b).normalized;
            if (Vector3.Dot(normalna, Vector3.Cross(b, c).normalized) < .999f ||
                Vector3.Dot(normalna, v[f] - srodek) <= 0f) return false;
            for (int j = 0; j < 4; j++)
            {
                if (Vector3.Dot(normalna, n[f + j]) < .999f ||
                    !krawedzie.Add((v[f + j], v[f + (j + 1) % 4]))) return false;
            }
        }
        foreach (var e in krawedzie) if (!krawedzie.Contains((e.b, e.a))) return false;
        return true;
    }

    // Wysokość i szerokość w metrach z ogolny.py i stadion.py.
    // Szkło leżało dokładnie na tylnej powierzchni profili 6, 7 i 8 cm.
    static bool WProfilu(Vector3[] v, Vector3[] n, int f, float k, bool klub)
    {
        if (Mathf.Abs(n[f].y) > .001f) return false;
        Vector3 d = (v[f + 2] - v[f]) / k;
        float y = Mathf.Min(v[f].y, v[f + 2].y) / k;
        float h = Mathf.Abs(d.y);
        float w = Mathf.Abs(Vector3.Dot(d, Vector3.Cross(n[f], Vector3.up)));
        bool Blisko(float a, float b) => Mathf.Abs(a - b) < .003f;
        if (klub)
        {
            if (!(Blisko(y, 1f) || Blisko(y, 5f)) || !Blisko(h, 1.6f) ||
                !(Blisko(w, 1.8f) || Blisko(w, 1.6f))) return false;
        }
        else if (!Blisko(y, .27f) || !Blisko(h, 10.6234f) || !Blisko(w, 11.6648f)) return false;
        for (int j = 0; j < 4; j++)
        {
            var bok = (v[f + (j + 1) % 4] - v[f + j]) / k;
            if (Vector3.Dot(n[f], n[f + j]) < .999f || Mathf.Abs(Vector3.Dot(n[f], bok)) > .003f ||
                !(Blisko(Mathf.Abs(bok.y), h) && Blisko(bok.magnitude, h) ||
                  Blisko(bok.y, 0f) && Blisko(bok.magnitude, w))) return false;
        }
        return true;
    }

    internal static void Tafle(Mesh mesh, string g, string mn, Vector3[] v, Vector3[] n, int[] idx, float k)
    {
        bool klub = g == "stadion#0" && mn == "st_szklo";
        if (!klub && !(g == "o1#0" && (mn == "mk_szyba" || mn == "market_szyba"))) return;
        if (v.Length % 4 != 0 || idx.Length != v.Length / 4 * 6 || k <= 0f) return;
        for (int i = 0; i < idx.Length; i++)
            if (idx[i] != i / 6 * 4 + Quad[i % 6]) return;

        // Alfa 0 oznacza wyłącznie pominięcie tylnej ściany w shaderze.
        // RGB i przezroczystość materiału pozostają bez zmian.
        if (mn == "mk_szyba")
        {
            var kolory = new Color32[v.Length];
            for (int i = 0; i < v.Length; i++) kolory[i] = new Color32(255, 255, 255, 255);
            for (int f = 0; f + 24 <= v.Length; f += 24)
                if (Zamknieta(v, n, f))
                    for (int j = f; j < f + 24; j++) kolory[j].a = 0;
            mesh.colors32 = kolory;
            return;
        }

        bool przesunieto = false;
        for (int f = 0; f < v.Length; f += 4)
        {
            if (!WProfilu(v, n, f, k, klub)) continue;
            Vector3 delta = n[f] * (.03f * k);
            for (int j = f; j < f + 4; j++) v[j] += delta;
            przesunieto = true;
        }
        if (przesunieto) { mesh.vertices = v; mesh.RecalculateBounds(); }
    }

    // Tylko materiał okna z pokojem. UV2.x = numer pokoju + położenie,
    // UV2.y = numer kondygnacji + wysokość. Nie wolno skalować całego atlasu.
    internal static int Popraw(Vector3[] v, Vector3[] n, Vector2[] uv2, int[] idx)
    {
        if (idx.Length == 0) return 0;
        if (idx.Length == 6 && PustyProstokat(v, n, uv2)) return v.Length;

        bool[] zmien = null;
        bool[] trojkatDoZmiany = null;
        for (int i = 0; i < idx.Length; i += 3)
        {
            int a = idx[i], b = idx[i + 1], c = idx[i + 2];
            if (Mathf.Abs(n[a].y) >= .001f) continue;
            Vector2 s = uv2[b] - uv2[a], t = uv2[c] - uv2[a];
            float det = s.x * t.y - s.y * t.x;
            if (Mathf.Abs(det) < 1e-7f) continue;
            Vector3 p = v[b] - v[a], q = v[c] - v[a];
            var du = (p * t.y - q * s.y) * Mathf.Sign(det);
            var dv = (q * s.x - p * t.x) * Mathf.Sign(det);
            if (Vector3.Dot(Vector3.Cross(n[a], Vector3.up), du) >= -.99f * du.magnitude ||
                dv.y <= .99f * dv.magnitude) continue;
            float pok = Mathf.Floor(uv2[a].x);
            bool wewnatrz = true;
            for (int j = i; j < i + 3; j++)
            {
                float u = uv2[idx[j]].x - pok;
                if (u <= .001f || u >= .999f) wewnatrz = false;
            }
            if (!wewnatrz) continue;
            if (zmien == null) { zmien = new bool[v.Length]; trojkatDoZmiany = new bool[idx.Length / 3]; }
            zmien[a] = zmien[b] = zmien[c] = true;
            trojkatDoZmiany[i / 3] = true;
        }
        if (zmien == null) return 0;
        // Odmowa korekty całej partii przy wspólnym wierzchołku z inną płaszczyzną.
        for (int i = 0; i < idx.Length; i++)
            if (!trojkatDoZmiany[i / 3] && zmien[idx[i]]) return 0;

        int liczba = 0;
        for (int i = 0; i < uv2.Length; i++)
        {
            if (!zmien[i]) continue;
            float pok = Mathf.Floor(uv2[i].x);
            uv2[i].x = pok + (1f - (uv2[i].x - pok));
            liczba++;
        }
        return liczba;
    }

    // Dwa pojedyncze okna w BYD2 są bez przypisanego rozkładu pokoju.
    // Zachowujemy pokój 0, piętro 0 i margines przed krawędziami ścian.
    static bool PustyProstokat(Vector3[] v, Vector3[] n, Vector2[] uv2)
    {
        if ((v.Length != 4 && v.Length != 6) || Mathf.Abs(n[0].y) >= .001f) return false;
        var t = Vector3.Cross(n[0], Vector3.up).normalized;
        float x0 = 0, x1 = 0, y0 = 0, y1 = 0;
        for (int i = 0; i < v.Length; i++)
        {
            if (uv2[i].x != 0 || uv2[i].y != 0 || Vector3.Dot(n[i], n[0]) < .999f) return false;
            var d = v[i] - v[0];
            if (Mathf.Abs(Vector3.Dot(d, n[0])) > .001f) return false;
            float x = Vector3.Dot(t, d);
            x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
            y0 = Mathf.Min(y0, d.y); y1 = Mathf.Max(y1, d.y);
        }
        if (x1 - x0 < .01f || y1 - y0 < .01f) return false;
        int rogi = 0;
        for (int i = 0; i < v.Length; i++)
        {
            var d = v[i] - v[0];
            float x = Vector3.Dot(t, d);
            if (Mathf.Min(x - x0, x1 - x) > .001f || Mathf.Min(d.y - y0, y1 - d.y) > .001f) return false;
            rogi |= 1 << ((x - x0 < .001f ? 0 : 1) + (d.y - y0 < .001f ? 0 : 2));
        }
        if (rogi != 15) return false;
        for (int i = 0; i < v.Length; i++)
        {
            var d = v[i] - v[0];
            uv2[i] = new Vector2(.1f + .8f * (Vector3.Dot(t, d) - x0) / (x1 - x0),
                                 .1f + .8f * (d.y - y0) / (y1 - y0));
        }
        return true;
    }
}
