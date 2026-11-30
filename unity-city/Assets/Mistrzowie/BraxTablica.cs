using System.Text;
using UnityEngine;

// MIASTO MISTRZÓW - the registration plate with the player's nick (owner 30.11.2026 17:51 "tablica rejestracyjna z nickiem
// gracza też będzie dobra. To akceptuję na pewno"). The plate of our cars (the white Polish plate, the blue PL band) without
// its characters and the plate's letters (bold, black) come from the owner's car pack (pojazdy_salon_01/tablica.bytes,
// unity-tools/mistrzowie/salon/przygotuj_auta_salonu.py); here the nick is set on it: upper case, Polish letters to their
// Latin ones, what a plate cannot carry left out, at most 9 characters, centred in the characters' field and narrowed when
// long. The result is an ordinary texture the car's plate material takes (a property block: the material is shared).
public static class BraxTablica
{
    public const string ZapisNick = "brax_gracz_nick";
    public const int MaxZnakow = 9;

    /// <summary>The player's nick as he typed it (empty: none yet).</summary>
    public static string Nick
    {
        get => PlayerPrefs.GetString(ZapisNick, "");
        set { PlayerPrefs.SetString(ZapisNick, Normalizuj(value)); PlayerPrefs.Save(); }
    }

    /// <summary>What a plate can carry: A-Z, 0-9, a space and a dash; Polish letters to their Latin ones.</summary>
    public static string Normalizuj(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder();
        foreach (char c0 in s.ToUpperInvariant())
        {
            char c = c0;
            switch (c) { case 'Ą': c = 'A'; break; case 'Ć': c = 'C'; break; case 'Ę': c = 'E'; break; case 'Ł': c = 'L'; break;
                         case 'Ń': c = 'N'; break; case 'Ó': c = 'O'; break; case 'Ś': c = 'S'; break; case 'Ź': case 'Ż': c = 'Z'; break; case '_': c = '-'; break; }
            if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || (c == ' ' && sb.Length > 0 && sb[sb.Length - 1] != ' ')) sb.Append(c);
            if (sb.Length >= MaxZnakow) break;
        }
        return sb.ToString().Trim();
    }

    static int U16(byte[] d, int o) => d[o] | (d[o + 1] << 8);

    /// <summary>The plate with this text (the data: magic BXTB, the plate's size, the characters' field, the letters' height,
    /// their count; per letter its code and width; the blank plate RGB bottom-up; the letters' coverage, each width x height
    /// bottom-up). Null if the data is not a plate.</summary>
    public static Texture2D Zrob(byte[] d, string tekst)
    {
        if (d == null || d.Length < 20 || d[0] != 'B' || d[1] != 'X' || d[2] != 'T' || d[3] != 'B') return null;
        int W = U16(d, 4), H = U16(d, 6), x0 = U16(d, 8), x1 = U16(d, 10), y0 = U16(d, 12), y1 = U16(d, 14), ch = U16(d, 16), n = U16(d, 18);
        int o = 20;
        var kody = new char[n]; var szer = new int[n]; var start = new int[n];
        for (int i = 0; i < n; i++) { kody[i] = (char)U16(d, o); szer[i] = U16(d, o + 2); o += 4; }
        int tlo = o; o += W * H * 3;
        for (int i = 0; i < n; i++) { start[i] = o; o += szer[i] * ch; }
        if (o > d.Length) return null;
        var px = new Color32[W * H];
        for (int i = 0; i < W * H; i++) px[i] = new Color32(d[tlo + 3 * i], d[tlo + 3 * i + 1], d[tlo + 3 * i + 2], 255);
        // the letters: their total width (a space = half a letter), narrowed to the field, centred
        string t = Normalizuj(tekst);
        int odstep = Mathf.Max(2, ch / 14), sp = ch / 3, suma = 0;
        var idx = new int[t.Length];
        for (int k = 0; k < t.Length; k++)
        {
            idx[k] = -1;
            for (int i = 0; i < n; i++) if (kody[i] == t[k]) { idx[k] = i; break; }
            suma += (idx[k] >= 0 ? szer[idx[k]] : sp) + (k > 0 ? odstep : 0);
        }
        int pole = x1 - x0, wys = y1 - y0;
        float sx = suma > pole ? pole / (float)suma : 1f, sy = wys / (float)ch;
        float x = x0 + (pole - suma * sx) * .5f;
        var tusz = new Color32(24, 24, 27, 255);
        for (int k = 0; k < t.Length; k++)
        {
            if (k > 0) x += odstep * sx;
            int g = idx[k];
            if (g < 0) { x += sp * sx; continue; }
            int w = szer[g], gw = Mathf.Max(1, Mathf.RoundToInt(w * sx));
            for (int yy = 0; yy < wys; yy++)
            {
                int gy = Mathf.Min(ch - 1, (int)(yy / sy));
                for (int xx = 0; xx < gw; xx++)
                {
                    int gx = Mathf.Min(w - 1, (int)(xx / sx));
                    float a = d[start[g] + gy * w + gx] / 255f;
                    if (a <= 0f) continue;
                    int px0 = Mathf.RoundToInt(x) + xx, py0 = y0 + yy;
                    if (px0 < 0 || px0 >= W) continue;
                    var c = px[py0 * W + px0];
                    px[py0 * W + px0] = Color32.Lerp(c, tusz, a);
                }
            }
            x += w * sx;
        }
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "BRAXHORN tablica " + t, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        tex.SetPixels32(px); tex.Apply(true, true);                                // (mip-mapped, then no CPU copy kept)
        return tex;
    }
}
