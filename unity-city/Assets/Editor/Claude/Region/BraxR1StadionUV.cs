using System;
using UnityEngine;

// BYD2 ma UV w metrach. Siatka.quad domyślnie zaczyna każdy panel od (0, 0).
// Po przeliczeniu na skalę gry łączymy wyłącznie UV0 materiałów budowlanych.
// Oświetlenie, szyldy, numeracja, szyby i pasy toru zachowują swoje kanały.
internal static class BraxR1StadionUV
{
    // OS_B i OS_A ze stadion.py, zgodne z zuzel_tor w osiedle_punkty.json.
    static readonly Vector3 Wschod = new Vector3(.999172f, 0f, .040682f);
    static readonly Vector3 Poludnie = new Vector3(.040682f, 0f, -.999172f);

    internal static int Popraw(string grupa, string mat, Vector3[] v, Vector3[] n, Vector2[] uv, Vector3 srodek, int[] idx)
    {
        if (!grupa.StartsWith("stadion#", StringComparison.Ordinal) || v.Length == 0) return 0;
        switch (mat)
        {
            case "st_dach":
            case "st_dach_spod":
                return Dach(v, uv, srodek, mat == "st_dach_spod");
            case "st_front_szary":
            case "st_front_tryb":
            case "st_wejscie_czerw":
            case "st_beton_trybuny":
            case "st_schody":
                return LukTrybun(v, n, uv, srodek, idx);
            case "st_park_sciana":
            case "st_tynk_klub":
            case "st_pawilon":
            case "st_hol":
                break;
            default:
                return 0;
        }

        int ile = 0;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = v[i] - srodek;
            float w = Vector3.Dot(p, Wschod), s = Vector3.Dot(p, Poludnie);
            if (mat == "st_hol" || (mat == "st_pawilon" && Mathf.Abs(n[i].y) > .999f))
                uv[i] = new Vector2(w, s);
            else
            {
                if (Mathf.Abs(n[i].y) > .001f) continue;
                // Rzut tylko na ściany równoległe do osi stadionu.
                if (Mathf.Abs(Vector3.Dot(n[i], Wschod)) > .995f) uv[i] = new Vector2(s, p.y);
                else if (Mathf.Abs(Vector3.Dot(n[i], Poludnie)) > .995f) uv[i] = new Vector2(w, p.y);
                else continue;
            }
            ile++;
        }
        return ile;
    }

    // dach_lukowy: żebra biegną w poprzek trybuny, połacie mają tu 6% spadku.
    // Wzdłuż trybuny wyznaczamy długość łuku paraboli z rzeczywistej rozpiętości
    // i strzałki dachu. Obie strony blachy mają tę samą podziałkę.
    static int Dach(Vector3[] v, Vector2[] uv, Vector3 srodek, bool spod)
    {
        const float spadek = .06f;
        float s0 = float.PositiveInfinity, s1 = float.NegativeInfinity;
        float y0 = float.PositiveInfinity, y1 = float.NegativeInfinity;
        foreach (Vector3 punkt in v)
        {
            Vector3 p = punkt - srodek;
            float s = Vector3.Dot(p, Poludnie);
            float y = p.y + spadek * Vector3.Dot(p, Wschod);
            s0 = Mathf.Min(s0, s); s1 = Mathf.Max(s1, s);
            y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
        }
        if (s1 - s0 < .01f) return 0;
        float k = 8f * (y1 - y0) / ((s1 - s0) * (s1 - s0));
        float kierunek = (spod ? -1f : 1f) * Mathf.Sqrt(1f + spadek * spadek);
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = v[i] - srodek;
            float x = Vector3.Dot(p, Poludnie) - .5f * (s0 + s1);
            float t = k * x, r = Mathf.Sqrt(1f + t * t);
            float luk = k < .00001f ? x : .5f * (x * r + Mathf.Log(t + r) / k);
            uv[i] = new Vector2(kierunek * Vector3.Dot(p, Wschod), luk);
        }
        return v.Length;
    }

    // Fronty i podstopnice powstają wzdłuż obrysu z kolejnych pionowych
    // czworokątów. Sumujemy długości odcinków wzdłuż łuku. Na tej samej
    // siatce są też poziome trójkąty Delaunaya, pręty i łuki o gładkich
    // normalnych. Zachowują dotychczasowe UV.
    static int LukTrybun(Vector3[] v, Vector3[] n, Vector2[] uv, Vector3 srodek, int[] idx)
    {
        Vector3 koniec = Vector3.zero;
        float u = 0f;
        int ile = 0;
        for (int j = 0; j + 5 < idx.Length; j += 3)
        {
            int i = idx[j];
            if (idx[j + 1] != i + 1 || idx[j + 2] != i + 2 ||
                idx[j + 3] != i || idx[j + 4] != i + 2 || idx[j + 5] != i + 3) continue;
            j += 3;
            if (Mathf.Abs(n[i].y) > .001f ||
                n[i] != n[i + 1] || n[i] != n[i + 2] || n[i] != n[i + 3]) continue;
            Vector3 a = v[i] - srodek, b = v[i + 2] - srodek;
            a.y = b.y = 0f;
            float dlugosc = (b - a).magnitude;
            if (dlugosc < .0001f) continue;
            if ((a - koniec).sqrMagnitude > .03f * .03f) u = 0f;
            Vector3 os = (b - a) / dlugosc;
            for (int k = i; k < i + 4; k++)
            {
                Vector3 p = v[k] - srodek;
                uv[k] = new Vector2(u + Vector3.Dot(p - a, os), p.y);
            }
            u += dlugosc;
            koniec = b;
            ile += 4;
        }
        return ile;
    }
}
