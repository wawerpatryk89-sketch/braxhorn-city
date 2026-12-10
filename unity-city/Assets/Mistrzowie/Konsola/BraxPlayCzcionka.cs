using System;
using System.Collections.Generic;
using System.Globalization;

// MIASTO MISTRZÓW - BRAXHORN PLAY: a font for the console's screen - Barlow Condensed (SIL OFL 1.1) rasterised by
// unity-tools/mistrzowie/konsola/konsola_grafika.py into an atlas (white glyphs, their alpha) and its glyph table
// ("code x y w h left top advance" a line, after a first line with the size, the ascent and the descent). Drawn as an alpha
// mask in any colour (BraxPlayEkran.ObrazSkala), at its size or scaled.
public sealed class BraxPlayCzcionka
{
    struct Glif { public int x, y, w, h, l, t; public float adv; }
    readonly Dictionary<int, Glif> glify = new Dictionary<int, Glif>();
    public readonly BraxPlayObraz atlas;
    public readonly int rozmiar, ascent, descent;

    public BraxPlayCzcionka(BraxPlayObraz atlas, string tabela)
    {
        this.atlas = atlas;
        var linie = tabela.Replace("\r", "").Split('\n');
        var naglowek = linie[0].Split(' ');
        for (int i = 0; i + 1 < naglowek.Length; i++)
        {
            if (naglowek[i] == "ascent") ascent = int.Parse(naglowek[i + 1], CultureInfo.InvariantCulture);
            if (naglowek[i] == "descent") descent = int.Parse(naglowek[i + 1], CultureInfo.InvariantCulture);
        }
        rozmiar = naglowek.Length > 3 ? int.Parse(naglowek[3], CultureInfo.InvariantCulture) : ascent;
        for (int i = 1; i < linie.Length; i++)
        {
            var t = linie[i].Split(' '); if (t.Length < 8) continue;
            glify[int.Parse(t[0], CultureInfo.InvariantCulture)] = new Glif
            {
                x = int.Parse(t[1], CultureInfo.InvariantCulture), y = int.Parse(t[2], CultureInfo.InvariantCulture),
                w = int.Parse(t[3], CultureInfo.InvariantCulture), h = int.Parse(t[4], CultureInfo.InvariantCulture),
                l = int.Parse(t[5], CultureInfo.InvariantCulture), t = int.Parse(t[6], CultureInfo.InvariantCulture),
                adv = float.Parse(t[7], CultureInfo.InvariantCulture)
            };
        }
    }

    /// <summary>The width of a text at the font's size times skala (rozstaw: extra px between letters).</summary>
    public float Szerokosc(string s, float skala = 1f, float rozstaw = 0f)
    {
        float w = 0f;
        foreach (char ch in s) w += (glify.TryGetValue(ch, out var g) ? g.adv : rozmiar * .3f) * skala + rozstaw;
        return w - (s.Length > 0 ? rozstaw : 0f);
    }

    /// <summary>A text with its top at y: wyr -1 left of x, 0 centred on x, 1 right of x.</summary>
    public float Pisz(BraxPlayEkran e, string s, float x, float y, uint barwa, float skala = 1f, int wyr = -1, float rozstaw = 0f, bool dodaj = false)
    {
        if (string.IsNullOrEmpty(s)) return 0f;
        float w = Szerokosc(s, skala, rozstaw);
        if (wyr == 0) x -= w * .5f; else if (wyr > 0) x -= w;
        float px = x;
        foreach (char ch in s)
        {
            if (glify.TryGetValue(ch, out var g))
            {
                if (ch != ' ') e.ObrazSkala(atlas, g.x, g.y, g.w, g.h, px + g.l * skala, y + g.t * skala, g.w * skala, g.h * skala, 1f, barwa, true, false, dodaj);
                px += g.adv * skala + rozstaw;
            }
            else px += rozmiar * .3f * skala + rozstaw;
        }
        return w;
    }

    /// <summary>A text with a dark shadow under it (cien px down and right).</summary>
    public float PiszCien(BraxPlayEkran e, string s, float x, float y, uint barwa, float skala = 1f, int wyr = -1, float cien = 2f, uint cienBarwa = 0xC0000000u, float rozstaw = 0f)
    {
        Pisz(e, s, x + cien, y + cien, cienBarwa, skala, wyr, rozstaw);
        return Pisz(e, s, x, y, barwa, skala, wyr, rozstaw);
    }
}
