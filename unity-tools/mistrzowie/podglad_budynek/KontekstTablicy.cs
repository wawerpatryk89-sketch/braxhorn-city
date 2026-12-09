// The TOP 10 board's ACCEPTANCE PREVIEW (9.12): its picture from the game's own layout (BraxChampionsTablicaUklad, compiled as
// it is) - every frame's shapes, texts and the owner's picture's push in written out (klatki.jsonl), painted by
// tablica_klatki.py with the same numbers and the game's own letter atlas (build_tablica_atlas.py: Montserrat SemiBold) and
// the owner's picture (9.12 10:51); and the board itself in the
// paddock, its frame, legs and screen copied LINE FOR LINE from BraxChampionsTorKladow.TablicaTop (the screen shows the page
// painted). The rows are an example (the rivals' real names and paints; the times and the days made up).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using U = BraxChampionsTablicaUklad;

public static class KontekstTablicy
{
    static float K => BraxClaudeOsiedle.K;
    public const float TopX = -142f, TopZ = 888f, TopW = 9.6f, TopH = 4.8f, TopNad = 5.1f, TopObrot = 25f;        // BraxChampionsTorKladow (TopZ = TablicaZ)
    public static readonly List<string[]>[] Przyklad =
    {
        new List<string[]>
        {
            W("2:11.4", "SZYMON", "POMARAŃCZOWY", "08.12"), W("2:13.0", "TY", "LIMONKOWY", "09.12"), W("2:14.8", "KAMIL", "FIOLETOWY", "08.12"),
            W("2:16.2", "WOJTEK", "NIEBIESKI", "09.12"), W("2:17.9", "TY", "CZERWONY", "07.12"), W("2:19.5", "DAMIAN", "BIAŁY", "08.12"),
            W("2:21.0", "SZYMON", "POMARAŃCZOWY", "07.12"), W("2:22.6", "KAMIL", "FIOLETOWY", "07.12"), W("2:25.3", "WOJTEK", "NIEBIESKI", "06.12"),
            W("2:28.1", "DAMIAN", "BIAŁY", "06.12"),
        },
        new List<string[]>
        {
            W("1:04.2", "TY", "LIMONKOWY", "09.12"), W("1:05.7", "TY", "LIMONKOWY", "09.12"), W("1:06.9", "TY", "CZERWONY", "08.12"),
            W("1:08.3", "TY", "POMARAŃCZOWY", "08.12"), W("1:09.0", "TY", "CZERWONY", "07.12"), W("1:11.6", "TY", "NIEBIESKI", "06.12"),
        },
        new List<string[]>(),
    };
    static string[] W(string w, string kto, string klad, string data) => new[] { "", w, kto, klad, data };

    static string F(float f) => f.ToString("0.###", CultureInfo.InvariantCulture);
    static string Kol(Color c) => "[" + F(c.r) + "," + F(c.g) + "," + F(c.b) + "," + F(c.a) + "]";
    static string Js(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    /// <summary>Every frame from od to do (s, across the pages: each 8 s) at fps: its page, its shapes, its texts.</summary>
    public static int Klatki(string plik, float fps, float od, float doo, bool zdjecie, bool szablony)
    {
        var k = new List<U.Ksztalt>(); var n = new List<U.Napis>(); int ile = 0;
        using (var w = new StreamWriter(plik, false, new UTF8Encoding(false)))
            for (float t = od; t < doo - 1e-4f; t += 1f / fps)
            {
                int strona = (int)(t / U.Okres) % 3; float tt = t - (int)(t / U.Okres) * U.Okres;
                var wiersze = new List<string[]>();
                for (int i = 0; i < Przyklad[strona].Count; i++) { var r = (string[])Przyklad[strona][i].Clone(); r[0] = (i + 1) + "."; wiersze.Add(r); }
                U.Strona(k, n, strona, 3, wiersze, tt, zdjecie, szablony);
                var sb = new StringBuilder();
                sb.Append("{\"t\":").Append(F(t)).Append(",\"strona\":").Append(strona);
                if (szablony) sb.Append(",\"szablon\":[").Append(strona).Append(',').Append((strona + 2) % 3).Append(',').Append(F(t < U.Okres ? 1f : U.Przenikanie(tt))).Append(']');
                else if (zdjecie) sb.Append(",\"zdjecie\":[").Append(F(U.Zblizenie(tt))).Append(',').Append(F(U.ZdjecieSrodekX)).Append(',').Append(F(U.ZdjecieSrodekY)).Append(']');
                sb.Append(",\"k\":[");
                for (int i = 0; i < k.Count; i++)
                {
                    var s = k[i]; if (i > 0) sb.Append(',');
                    sb.Append('[').Append(F(s.x0)).Append(',').Append(F(s.y0)).Append(',').Append(F(s.x1)).Append(',').Append(F(s.y1)).Append(',').Append(F(s.r)).Append(',')
                      .Append(s.kolo ? 1 : 0).Append(',').Append(s.poziomo ? 1 : 0).Append(',').Append(Kol(s.a)).Append(',').Append(Kol(s.b)).Append(',')
                      .Append(F(s.skosL)).Append(',').Append(F(s.skosP)).Append(']');
                }
                sb.Append("],\"n\":[");
                for (int i = 0; i < n.Count; i++)
                {
                    var s = n[i]; if (i > 0) sb.Append(',');
                    sb.Append('[').Append(Js(s.s)).Append(',').Append(F(s.x)).Append(',').Append(F(s.y)).Append(',').Append(F(s.cap)).Append(',').Append(F(s.odstep)).Append(',')
                      .Append((int)s.wyr).Append(',').Append(Kol(s.c)).Append(',').Append(F(s.maxSzer)).Append(',').Append(F(s.pochyl)).Append(']');
                }
                sb.Append("]}");
                w.WriteLine(sb.ToString()); ile++;
            }
        return ile;
    }

    /// <summary>The board (BraxChampionsTorKladow.TablicaTop, its lines; 9.12 11:18 in the infield across the start straight from
    /// the grandstand, facing north): the black frame, the two steel legs, the screen (here: the page painted, '@ekran'). The
    /// track round it is not here - its context renders come from tor_preview (do_blendera.py).</summary>
    public static void Tablica()
    {
        var czern = BraxChampionsFoundation.LibraryMetal("tor_kladow_czern", new Color(.13f, .13f, .14f));
        var stal = BraxChampionsFoundation.LibraryMetal("tor_kladow_stal", new Color(.62f, .64f, .67f));
        var b = new BraxChampionsMeshBatch();
        float y = BraxChampionsTorKladow.Grunt(TopX, TopZ), yb = y + TopNad, yt = yb + TopH, hw = TopW * .5f;
        var obrot = Quaternion.Euler(0f, TopObrot, 0f);
        Vector3 P(float lx, float py, float lz) => new Vector3(TopX, py, TopZ) + obrot * new Vector3(lx, 0f, lz);
        b.Box(czern, P(0f, (yb + yt) * .5f, -.05f), new Vector3(TopW + .6f, TopH + .6f, .4f), obrot);
        foreach (float lx in new[] { -3f, 3f })
        {
            b.Cylinder(stal, P(lx, y - .4f, -.05f), .16f, TopNad + .2f, 12);
        }
        var ekran = new Material { name = "tablica_top_ekran", slug = "@ekran", tile = 1f, color = Color.white, roughness = .35f };
        var be = new BraxChampionsMeshBatch();
        // seen from its front (looking at it) its left is its east end: u 0 there
        be.QuadUV(ekran, P(hw, yb, .18f), P(hw, yt, .18f), P(-hw, yt, .18f), P(-hw, yb, .18f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
        b.Build(null, "TOR DO KŁADÓW | tablica TOP 10 (rama, nogi)", "", true, K);
        be.Build(null, "TOR DO KŁADÓW | tablica TOP 10", "", false, K);
    }
}
