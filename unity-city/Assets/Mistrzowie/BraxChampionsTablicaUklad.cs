using System.Collections.Generic;
using UnityEngine;

// THE TOP 10 BOARD'S PICTURE (owner 9.12.2026: the board premium - no pixels, its picture generated sharp, animated; 04:24
// "Takiej jakości wymagam wszędzie"): what the paddock's screen shows at a moment of a page, as a broadcast's results board
// shows it. Pure layout (no Unity objects): the board (BraxChampionsTablicaTop) draws it with meshes and the region's premium
// typeface (Montserrat SemiBold from its atlas: owner 10.11 "Globalnie zakaz tanich napisów"), the acceptance preview with the
// same numbers and the same atlas. A canvas of 1920 x 960 (y down) on the 9.6 x 4.8 m screen (5 mm a point):
//   - the header: a dark band, a gold bar at its left, BRAXHORN over TOR KŁADÓW; TOP 10 in gold on the right over the page's
//     kind (WYŚCIG, OKRĄŻENIE, SKOK); three page marks in its middle; a gold line under it;
//   - the columns' captions (MIEJSCE, CZAS / PUNKTY, ZAWODNIK, KŁAD, DATA);
//   - ten rows on alternate dark stripes: the place (a gold, silver, bronze medal for the first three, a slate badge for the
//     rest), the value (the first's in gold), who (TY green, his row lit green, breathing - not when all are his: the laps),
//     his quad's colour as a chip and
//     its name, the day; an empty list: BRAK WYNIKÓW / BRAK SKOKÓW and what to do;
//   - the motion, every page (8 s): the rows come in from the right one after another (65 ms apart, 0.5 s each, easing out),
//     the kind's name rises into place, a light sweeps across the header; at the page's end the rows leave to the left.
// With the owner's own board pictures (9.12 10:59 - 11:00) his picture is the board and only the data is laid on it (below:
// StronaSzablonu); with his photo alone (10:51) the rows keep a dark glass panel on the left and his rider the right.
public static class BraxChampionsTablicaUklad
{
    public const float W = 1920f, H = 960f, Okres = 8f;
    public const int Wierszy = 10;
    public const float Kapitaliki = .70f;            // a capital's height in ems: Montserrat SemiBold (TablicaAtlas.json: cap)
    public enum Wyr { Lewo, Prawo, Srodek }

    /// <summary>A shape: a rectangle (its corners rounded by r) or a circle (kolo: in the box), its colour from top to bottom
    /// (poziomo: from left to right); skosL / skosP lean its left / right edge (x more by that for each point up from its
    /// middle - the owner's board's rows lean so).</summary>
    public struct Ksztalt { public float x0, y0, x1, y1, r, skosL, skosP; public Color a, b; public bool kolo, poziomo; }
    /// <summary>A text: its capitals' middle at y, cap its capitals' height, odstep extra space between the letters (of the
    /// font's size); maxSzer: never wider (smaller letters when it would be); pochyl: its letters leaned (x per point up).</summary>
    public struct Napis { public string s; public float x, y, cap, odstep, maxSzer, pochyl; public Wyr wyr; public Color c; }

    // the palette (sRGB)
    public static readonly Color Tlo0 = Rgb(11, 16, 32), Tlo1 = Rgb(5, 7, 12), Pas0 = Rgb(22, 29, 47), Pas1 = Rgb(12, 18, 32),
        Zloto0 = Rgb(255, 214, 92), Zloto1 = Rgb(226, 160, 22), Bialy = Rgb(244, 247, 255), Podpis = Rgb(125, 138, 166),
        Wiersz0 = Rgb(18, 26, 43), Wiersz1 = Rgb(14, 21, 36), Odznaka = Rgb(31, 41, 64), Zielony = Rgb(67, 240, 138), ZielonyTlo = Rgb(30, 127, 69),
        Szary = Rgb(138, 150, 176), Jasny = Rgb(200, 208, 224), Ciemny = Rgb(26, 18, 6), Kropka = Rgb(54, 64, 90);
    static readonly Color[] Medal0 = { Rgb(255, 217, 102), Rgb(240, 244, 248), Rgb(240, 168, 104) }, Medal1 = { Rgb(224, 162, 26), Rgb(168, 178, 190), Rgb(176, 102, 42) };
    static Color Rgb(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f, 1f);
    static Color A(Color c, float a) { c.a *= Mathf.Clamp01(a); return c; }

    public static readonly string[] Tytuly = { "WYŚCIG", "OKRĄŻENIE", "SKOK" };
    /// <summary>A quad's paint (as the fleet's labels say it) on the chip.</summary>
    public static Color Lakier(string k)
    {
        switch ((k ?? "").Trim().ToUpperInvariant())
        {
            case "CZERWONY": return Rgb(214, 32, 38);
            case "NIEBIESKI": return Rgb(28, 94, 214);
            case "BIAŁY": return Rgb(236, 238, 242);
            case "LIMONKOWY": return Rgb(150, 220, 30);
            case "POMARAŃCZOWY": return Rgb(255, 120, 18);
            case "FIOLETOWY": return Rgb(130, 60, 200);
            case "CZARNY": return Rgb(24, 24, 28);
            case "ŻÓŁTY": return Rgb(255, 208, 20);
            case "ZIELONY": return Rgb(30, 160, 70);
            default: return Rgb(110, 118, 136);
        }
    }

    static float Wy(float x) { x = Mathf.Clamp01(x); float u = 1f - x; return 1f - u * u * u; }   // ease out
    static float We(float x) { x = Mathf.Clamp01(x); return x * x * x; }                           // ease in
    /// <summary>A row's coming in (0..1) and leaving (0..1) at t into the page.</summary>
    public static float Wejscie(int i, float t) => Wy((t - .25f - .065f * i) / .5f);
    public static float Wyjscie(int i, float t) => We((t - (Okres - .75f) - .035f * i) / .4f);
    public static float Wiersz(int i) => 206f + i * 74f;                                               // a row's top
    /// <summary>The columns: the place's middle, the value, who, the quad's chip and its name, the day (its right edge), the
    /// rows' right edge, the big and the small letters' capitals. Whole width on the dark ground; with the owner's picture the
    /// rows keep the left 1230 points (a dark glass panel) and his rider has the right third to himself.</summary>
    public struct Kolumny { public float miejsce, wartosc, kto, chip, klad, data, prawo, cap, capMaly; }
    public static readonly Kolumny Pelne = new Kolumny { miejsce = 88f, wartosc = 250f, kto = 600f, chip = 1010f, klad = 1058f, data = 1880f, prawo = 1896f, cap = 32f, capMaly = 24f };
    public static readonly Kolumny Panel = new Kolumny { miejsce = 76f, wartosc = 140f, kto = 400f, chip = 690f, klad = 730f, data = 1206f, prawo = 1230f, cap = 30f, capMaly = 21f };

    static void P(List<Ksztalt> k, float x0, float y0, float x1, float y1, Color a, Color b, float r = 0f, bool poziomo = false) =>
        k.Add(new Ksztalt { x0 = x0, y0 = y0, x1 = x1, y1 = y1, a = a, b = b, r = r, poziomo = poziomo });
    static void O(List<Ksztalt> k, float cx, float cy, float r, Color a, Color b) =>
        k.Add(new Ksztalt { x0 = cx - r, y0 = cy - r, x1 = cx + r, y1 = cy + r, a = a, b = b, r = r, kolo = true });
    static void T(List<Napis> n, string s, float x, float y, float cap, Wyr w, Color c, float odstep = 0f, float maxSzer = 0f, float pochyl = 0f)
    {
        if (string.IsNullOrEmpty(s) || c.a <= .002f) return;
        n.Add(new Napis { s = s, x = x, y = y, cap = cap, wyr = w, c = c, odstep = odstep, maxSzer = maxSzer, pochyl = pochyl });
    }

    /// <summary>The owner's picture behind it all (9.12 10:51, a rider on a quad in a pine wood): drawn whole on the screen, a
    /// slow push in over each page (1.00 - 1.06, toward a point right of the middle, where the rider is).</summary>
    public static float Zblizenie(float t) => 1f + .06f * Mathf.Clamp01(t / Okres);
    public const float ZdjecieSrodekX = .62f, ZdjecieSrodekY = .45f;

    /// <summary>The page strona (of stron) t seconds after it turned: its shapes in the order they are painted, its texts over
    /// them. wiersze: the place, the value, who, the quad, the day (none: the empty board). zdjecie: the owner's picture is
    /// behind (the ground then darkens it - most on the left, where the rows' names stand - and the stripes let it through).</summary>
    public static void Strona(List<Ksztalt> k, List<Napis> n, int strona, int stron, IList<string[]> wiersze, float t, bool zdjecie = false, bool szablon = false)
    {
        k.Clear(); n.Clear();
        if (szablon) { StronaSzablonu(k, n, strona, wiersze, t); return; }
        float pas = zdjecie ? .82f : 1f, wier = zdjecie ? .70f : 1f;
        var kol = zdjecie ? Panel : Pelne;
        // the ground and the header (with his picture: the rows' glass panel on the left fading into it, a soft shade low on
        // the right; his rider clear)
        if (zdjecie)
        {
            P(k, 0f, 150f, kol.prawo + 20f, H, A(Tlo1, .84f), A(Tlo1, .90f));
            P(k, kol.prawo + 20f, 150f, kol.prawo + 300f, H, A(Tlo1, .84f), A(Tlo1, 0f), 0f, true);
            P(k, kol.prawo + 20f, H * .62f, W, H, A(Tlo1, 0f), A(Tlo1, .45f));
        }
        else P(k, 0f, 0f, W, H, Tlo0, Tlo1);
        P(k, 0f, 0f, W, 150f, A(Pas0, pas), A(Pas1, pas));
        P(k, 0f, 0f, 14f, 150f, Zloto0, Zloto1);
        // the light across the header (0.4 - 1.5 s): a band 300 wide, clear - white 18 % - clear
        float sw = (t - .4f) / 1.1f;
        if (sw > 0f && sw < 1f)
        {
            float cx = -300f + (W + 600f) * sw, l = Mathf.Max(14f, cx - 150f), m = Mathf.Clamp(cx, 14f, W), r = Mathf.Min(W, cx + 150f);
            var bl = A(Color.white, 0f); var bp = A(Color.white, .18f);
            if (m > l) P(k, l, 0f, m, 150f, Lerp(bl, bp, (l - (cx - 150f)) / 150f), Lerp(bl, bp, (m - (cx - 150f)) / 150f), 0f, true);
            if (r > m) P(k, m, 0f, r, 150f, Lerp(bp, bl, (m - cx) / 150f), Lerp(bp, bl, (r - cx) / 150f), 0f, true);
        }
        P(k, 0f, 150f, W, 154f, Zloto1, A(Zloto1, 0f), 0f, true);
        // the page's marks
        for (int s = 0; s < stron; s++)
        {
            float x = W * .5f - (stron - 1) * 22f + s * 44f, w = s == strona ? 16f : 6f;
            P(k, x - w, 122f, x + w, 130f, s == strona ? Zloto0 : Kropka, s == strona ? Zloto1 : Kropka, 4f);
        }
        T(n, "BRAXHORN", 48f, 50f, 24f, Wyr.Lewo, Zloto0, .32f);
        T(n, "TOR KŁADÓW", 48f, 100f, 40f, Wyr.Lewo, Bialy, .04f);
        T(n, "TOP 10", 1880f, 58f, 56f, Wyr.Prawo, Zloto0, .02f);
        float wk = Wy(t / .45f), wo = Wyjscie(-2, t);
        T(n, strona >= 0 && strona < Tytuly.Length ? Tytuly[strona] : "", 1880f, 116f + 14f * (1f - wk) - 10f * wo, 28f, Wyr.Prawo, A(Bialy, wk * (1f - wo)), .22f);
        // the columns' captions
        T(n, zdjecie ? "MSC." : "MIEJSCE", kol.miejsce, 182f, 16f, Wyr.Srodek, Podpis, .16f);
        T(n, strona == 2 ? "PUNKTY" : "CZAS", kol.wartosc, 182f, 18f, Wyr.Lewo, Podpis, .18f);
        T(n, "ZAWODNIK", kol.kto, 182f, 18f, Wyr.Lewo, Podpis, .18f);
        T(n, "KŁAD", kol.chip, 182f, 18f, Wyr.Lewo, Podpis, .18f);
        T(n, "DATA", kol.data, 182f, 18f, Wyr.Prawo, Podpis, .18f);
        // the rows
        if (wiersze == null || wiersze.Count == 0)
        {
            float a = Wejscie(0, t) * (1f - Wyjscie(0, t));
            float sx = (24f + kol.prawo) * .5f;
            T(n, strona == 2 ? "BRAK SKOKÓW" : "BRAK WYNIKÓW", sx, 520f, 56f, Wyr.Srodek, A(Bialy, a), .06f);
            T(n, strona == 2 ? "SKACZ!" : "JEDŹ!", sx, 610f, 38f, Wyr.Srodek, A(Zloto0, Wejscie(1, t) * (1f - Wyjscie(1, t))), .12f);
            return;
        }
        bool inni = false;                                              // all the player's (the laps): no row lit above the rest
        foreach (var w in wiersze) if (w != null && w.Length > 2 && w[2] != "TY") inni = true;
        for (int i = 0; i < wiersze.Count && i < Wierszy; i++)
        {
            var w = wiersze[i]; if (w == null || w.Length < 5) continue;
            float we = Wejscie(i, t), wy = Wyjscie(i, t), a = we * (1f - wy);
            if (a <= .002f) continue;
            float dx = 140f * (1f - we) - 180f * wy, y0 = Wiersz(i), y1 = y0 + 70f, ym = (y0 + y1) * .5f;
            bool gracz = w[2] == "TY", ty = gracz && inni;
            P(k, 24f + dx, y0, kol.prawo + dx, y1, A(i % 2 == 0 ? Wiersz0 : Wiersz1, a * wier), A(i % 2 == 0 ? Wiersz0 : Wiersz1, a * wier), 10f);
            if (ty)
            {
                float d = .30f + .12f * Mathf.Sin(t * 2f * Mathf.PI);
                P(k, 24f + dx, y0, kol.prawo + dx, y1, A(ZielonyTlo, d * a), A(ZielonyTlo, d * .6f * a), 10f);
                P(k, 24f + dx, y0 + 8f, 32f + dx, y1 - 8f, A(Zielony, a), A(Zielony, a), 3f);
            }
            float mx = kol.miejsce + dx;
            if (i < 3)
            {
                O(k, mx, ym, 27f, A(Medal0[i], a), A(Medal1[i], a));
                T(n, (i + 1).ToString(), mx, ym, 26f, Wyr.Srodek, A(Ciemny, a));
            }
            else
            {
                P(k, mx - 27f, ym - 25f, mx + 27f, ym + 25f, A(Odznaka, a), A(Odznaka, a), 8f);
                T(n, (i + 1).ToString(), mx, ym, 24f, Wyr.Srodek, A(Bialy, a));
            }
            var c = gracz ? Zielony : Bialy;
            T(n, w[1], kol.wartosc + dx, ym, kol.cap, Wyr.Lewo, A(i == 0 && !gracz ? Zloto0 : c, a), .02f);
            T(n, w[2], kol.kto + dx, ym, kol.cap, Wyr.Lewo, A(c, a), .03f);
            if (w[3].Length > 0)
            {
                P(k, kol.chip + dx, ym - 13f, kol.chip + 26f + dx, ym + 13f, A(Lakier(w[3]), a), A(Ciemniej(Lakier(w[3]), .78f), a), 6f);
                T(n, w[3], kol.klad + dx, ym, kol.capMaly, Wyr.Lewo, A(Jasny, a), .05f);
            }
            T(n, w[4], kol.data + dx, ym, kol.capMaly, Wyr.Prawo, A(Szary, a), .04f);
        }
    }

    // ---------------------------------------------------------------- the owner's board (9.12 10:59 / 11:00)
    // His three pictures of the whole board - BRAXHORN · TOR KŁADÓW over TOP 10 – WYŚCIG / OKRĄŻENIE / SKOK, the captions bar
    // (MIEJSCE, CZAS or PUNKTY, ZAWODNIK, KŁAD, DATA), ten empty rows leaning right with the medals and the numbers, his rider on
    // the right - 1774 x 887 each, their grid the same to a pixel (measured: the rows' borders, the cells' dividers). His
    // picture is the board; on it only what changes: the value, who, the quad (its paint's chip and name), the day - each in
    // its cell's middle, leaned as his lettering (12 deg), never wider than its cell; his row lit green, breathing.
    public const float SzS = W / 1774f;                                   // his picture's point on the canvas
    public static readonly float[] SzGora = { 256f, 319f, 383f, 446f, 505f, 560f, 615f, 670f, 725f, 780f };
    public static readonly float[] SzDol = { 310f, 374f, 438f, 497f, 553f, 608f, 663f, 718f, 773f, 829f };
    public static readonly float[] SzKol = { 241f, 447f, 817f, 1043f, 1250f };   // the dividers, the rows' right end (at their middle)
    public const float SzSkos = .29f, Pochyl = .21f;                     // his rows' ends lean; his letters lean
    /// <summary>His next page's picture fading in over the last one (0.45 s).</summary>
    public static float Przenikanie(float t) => Wy(t / .45f);

    static void StronaSzablonu(List<Ksztalt> k, List<Napis> n, int strona, IList<string[]> wiersze, float t)
    {
        float S = SzS;
        // the light across his title (0.4 - 1.5 s): a band 300 wide over the top, clear - white 13 % - clear
        float sw = (t - .4f) / 1.1f;
        if (sw > 0f && sw < 1f)
        {
            float cx = -300f + (W + 600f) * sw, l = Mathf.Max(0f, cx - 150f), m = Mathf.Clamp(cx, 0f, W), r = Mathf.Min(W, cx + 150f);
            var bl = A(Color.white, 0f); var bp = A(Color.white, .13f);
            if (m > l) P(k, l, 0f, m, 185f, Lerp(bl, bp, (l - (cx - 150f)) / 150f), Lerp(bl, bp, (m - (cx - 150f)) / 150f), 0f, true);
            if (r > m) P(k, m, 0f, r, 185f, Lerp(bp, bl, (m - cx) / 150f), Lerp(bp, bl, (r - cx) / 150f), 0f, true);
        }
        float c0 = SzKol[0] * S, c1 = SzKol[1] * S, c2 = SzKol[2] * S, c3 = SzKol[3] * S, c4 = SzKol[4] * S;
        if (wiersze == null || wiersze.Count == 0)
        {
            float a = Wejscie(0, t) * (1f - Wyjscie(0, t)), sx = (c0 + c4) * .5f;
            k.Add(new Ksztalt { x0 = c0 + 80f, y0 = 470f, x1 = c4 - 80f, y1 = 680f, a = A(Tlo1, .86f * a), b = A(Tlo1, .92f * a), r = 14f });
            T(n, strona == 2 ? "BRAK SKOKÓW" : "BRAK WYNIKÓW", sx, 545f, 48f, Wyr.Srodek, A(Bialy, a), .06f, 0f, Pochyl);
            T(n, strona == 2 ? "SKACZ!" : "JEDŹ!", sx, 620f, 34f, Wyr.Srodek, A(Zloto0, Wejscie(1, t) * (1f - Wyjscie(1, t))), .12f, 0f, Pochyl);
            return;
        }
        bool inni = false;
        foreach (var w in wiersze) if (w != null && w.Length > 2 && w[2] != "TY") inni = true;
        for (int i = 0; i < wiersze.Count && i < Wierszy; i++)
        {
            var w = wiersze[i]; if (w == null || w.Length < 5) continue;
            float we = Wejscie(i, t), wy = Wyjscie(i, t), a = we * (1f - wy);
            if (a <= .002f) continue;
            float dx = 36f * (1f - we) - 36f * wy, y0 = SzGora[i] * S, y1 = SzDol[i] * S, ym = (y0 + y1) * .5f;
            bool gracz = w[2] == "TY";
            if (gracz && inni)
            {
                float d = .26f + .10f * Mathf.Sin(t * 2f * Mathf.PI);
                k.Add(new Ksztalt { x0 = c0 + 3f, y0 = y0 + 3f, x1 = c4 - 3f, y1 = y1 - 3f, skosP = SzSkos, a = A(ZielonyTlo, d * a), b = A(ZielonyTlo, d * .7f * a) });
            }
            var c = gracz ? Zielony : Bialy;
            T(n, w[1], (c0 + c1) * .5f + dx, ym, 24f, Wyr.Srodek, A(i == 0 && !gracz ? Zloto0 : c, a), .03f, c1 - c0 - 30f, Pochyl);
            T(n, w[2], (c1 + c2) * .5f + dx, ym, 24f, Wyr.Srodek, A(c, a), .05f, c2 - c1 - 30f, Pochyl);
            if (w[3].Length > 0)
            {
                k.Add(new Ksztalt { x0 = c2 + 16f + dx, y0 = ym - 11f, x1 = c2 + 38f + dx, y1 = ym + 11f, r = 4f, a = A(Lakier(w[3]), a), b = A(Ciemniej(Lakier(w[3]), .78f), a) });
                T(n, w[3], (c2 + 46f + c3 - 10f) * .5f + dx, ym, 16f, Wyr.Srodek, A(Jasny, a), .06f, c3 - c2 - 62f, Pochyl);
            }
            T(n, w[4], (c3 + c4) * .5f + dx, ym, 20f, Wyr.Srodek, A(Jasny, a), .06f, c4 - c3 - 40f, Pochyl);
        }
    }

    static Color Lerp(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));
    static Color Ciemniej(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a);
}
