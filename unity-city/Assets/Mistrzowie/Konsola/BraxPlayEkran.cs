using System;

// MIASTO MISTRZÓW - BRAXHORN PLAY (10.12.2026 owner 05:15 "zrób zajebistą konsolę ... na telewizorze się będzie odpalała ta
// menu, jak włączysz konsolę. Wybierasz grę i się od razu gra załącza"). The console's screen: 960 x 540 pixels drawn by the
// console's own code (no Unity in it: the same code makes the TV's picture in the game and the previews outside it). Pixels
// as Unity's Color32 in memory (R, G, B, A bytes = 0xAABBGGRR), rows from the top. Filled shapes with soft (anti-aliased)
// edges where it shows (circles, round rectangles, polygons by 4 sub-rows), alpha blending, additive glows, images with
// their alpha, scaled and tinted (fonts, icons). A clip rectangle and a shake offset for the games.
public sealed class BraxPlayEkran
{
    public const int W = 960, H = 540;
    public readonly uint[] px = new uint[W * H];
    int cx0, cy0, cx1 = W, cy1 = H;                    // the clip rectangle
    public float ox, oy;                               // the shake: everything drawn moves by it

    public static uint C(int r, int g, int b, int a = 255) => (uint)(Mathf8(r) | Mathf8(g) << 8 | Mathf8(b) << 16 | Mathf8(a) << 24);
    public static uint Hex(uint rgb, int a = 255) => C((int)(rgb >> 16 & 255), (int)(rgb >> 8 & 255), (int)(rgb & 255), a);
    public static uint Alfa(uint c, float a) => (c & 0x00FFFFFFu) | (uint)Mathf8((int)((c >> 24) * a)) << 24;
    public static uint Mieszaj(uint a, uint b, float t)
    {
        t = t < 0f ? 0f : t > 1f ? 1f : t;
        int r = (int)((a & 255) + ((b & 255) - (float)(a & 255)) * t), g = (int)((a >> 8 & 255) + ((b >> 8 & 255) - (float)(a >> 8 & 255)) * t);
        int bl = (int)((a >> 16 & 255) + ((b >> 16 & 255) - (float)(a >> 16 & 255)) * t), al = (int)((a >> 24) + ((b >> 24) - (float)(a >> 24)) * t);
        return C(r, g, bl, al);
    }
    public static uint Jasniej(uint c, float k) => C((int)((c & 255) * k), (int)((c >> 8 & 255) * k), (int)((c >> 16 & 255) * k), (int)(c >> 24));
    static int Mathf8(int v) => v < 0 ? 0 : v > 255 ? 255 : v;

    public void Klip(int x, int y, int w, int h) { cx0 = Math.Max(0, x); cy0 = Math.Max(0, y); cx1 = Math.Min(W, x + w); cy1 = Math.Min(H, y + h); }
    public void BezKlipu() { cx0 = 0; cy0 = 0; cx1 = W; cy1 = H; }

    public void Czysc(uint c) { for (int i = 0; i < px.Length; i++) px[i] = c; }

    // one pixel, blended by its alpha times a (0..1)
    void Pix(int i, uint c, int a)
    {
        if (a >= 255) { px[i] = c | 0xFF000000u; return; }
        if (a <= 0) return;
        uint d = px[i];
        int dr = (int)(d & 255), dg = (int)(d >> 8 & 255), db = (int)(d >> 16 & 255);
        int r = (int)(c & 255), g = (int)(c >> 8 & 255), b = (int)(c >> 16 & 255);
        px[i] = (uint)(dr + ((r - dr) * a >> 8) | (dg + ((g - dg) * a >> 8)) << 8 | (db + ((b - db) * a >> 8)) << 16) | 0xFF000000u;
    }
    void PixDodaj(int i, uint c, int a)
    {
        if (a <= 0) return;
        uint d = px[i];
        int r = (int)(d & 255) + ((int)(c & 255) * a >> 8), g = (int)(d >> 8 & 255) + ((int)(c >> 8 & 255) * a >> 8), b = (int)(d >> 16 & 255) + ((int)(c >> 16 & 255) * a >> 8);
        px[i] = (uint)(Math.Min(255, r) | Math.Min(255, g) << 8 | Math.Min(255, b) << 16) | 0xFF000000u;
    }

    // ---------------------------------------------------------------- rectangles
    public void Prost(float x, float y, float w, float h, uint c)
    {
        int a = (int)(c >> 24); if (a == 0 || w <= 0 || h <= 0) return;
        x += ox; y += oy;
        int x0 = Math.Max(cx0, (int)Math.Floor(x)), x1 = Math.Min(cx1, (int)Math.Ceiling(x + w)), y0 = Math.Max(cy0, (int)Math.Floor(y)), y1 = Math.Min(cy1, (int)Math.Ceiling(y + h));
        for (int yy = y0; yy < y1; yy++) { int i = yy * W + x0; for (int xx = x0; xx < x1; xx++, i++) Pix(i, c, a); }
    }
    public void ProstDodaj(float x, float y, float w, float h, uint c)
    {
        int a = (int)(c >> 24); x += ox; y += oy;
        int x0 = Math.Max(cx0, (int)Math.Floor(x)), x1 = Math.Min(cx1, (int)Math.Ceiling(x + w)), y0 = Math.Max(cy0, (int)Math.Floor(y)), y1 = Math.Min(cy1, (int)Math.Ceiling(y + h));
        for (int yy = y0; yy < y1; yy++) { int i = yy * W + x0; for (int xx = x0; xx < x1; xx++, i++) PixDodaj(i, c, a); }
    }
    /// <summary>A vertical gradient from c0 at the top to c1 at the bottom.</summary>
    public void GradientV(float x, float y, float w, float h, uint c0, uint c1)
    {
        x += ox; y += oy;
        int x0 = Math.Max(cx0, (int)Math.Floor(x)), x1 = Math.Min(cx1, (int)Math.Ceiling(x + w)), y0 = Math.Max(cy0, (int)Math.Floor(y)), y1 = Math.Min(cy1, (int)Math.Ceiling(y + h));
        for (int yy = y0; yy < y1; yy++)
        {
            uint c = Mieszaj(c0, c1, (yy + .5f - y) / h); int a = (int)(c >> 24);
            int i = yy * W + x0; for (int xx = x0; xx < x1; xx++, i++) Pix(i, c, a);
        }
    }
    public void GradientH(float x, float y, float w, float h, uint c0, uint c1)
    {
        x += ox; y += oy;
        int x0 = Math.Max(cx0, (int)Math.Floor(x)), x1 = Math.Min(cx1, (int)Math.Ceiling(x + w)), y0 = Math.Max(cy0, (int)Math.Floor(y)), y1 = Math.Min(cy1, (int)Math.Ceiling(y + h));
        for (int xx = x0; xx < x1; xx++)
        {
            uint c = Mieszaj(c0, c1, (xx + .5f - x) / w); int a = (int)(c >> 24);
            for (int yy = y0; yy < y1; yy++) Pix(yy * W + xx, c, a);
        }
    }

    /// <summary>A rectangle with rounded corners (radius r), soft-edged; ramka &gt; 0: only its border that thick.</summary>
    public void Zaokr(float x, float y, float w, float h, float r, uint c, float ramka = 0f)
    {
        int a = (int)(c >> 24); if (a == 0 || w <= 0 || h <= 0) return;
        x += ox; y += oy; r = Math.Min(r, Math.Min(w, h) * .5f);
        int x0 = Math.Max(cx0, (int)Math.Floor(x)), x1 = Math.Min(cx1, (int)Math.Ceiling(x + w)), y0 = Math.Max(cy0, (int)Math.Floor(y)), y1 = Math.Min(cy1, (int)Math.Ceiling(y + h));
        float hx = w * .5f, hy = h * .5f, mx = x + hx, my = y + hy;
        for (int yy = y0; yy < y1; yy++)
        {
            float py = Math.Abs(yy + .5f - my) - (hy - r);
            int i = yy * W + x0;
            for (int xx = x0; xx < x1; xx++, i++)
            {
                float pxx = Math.Abs(xx + .5f - mx) - (hx - r);
                float d = (pxx > 0f && py > 0f) ? (float)Math.Sqrt(pxx * pxx + py * py) - r : Math.Max(pxx, py) - r;   // signed distance to the edge
                float k = Math.Min(1f, Math.Max(0f, .5f - d));
                if (ramka > 0f) k = Math.Min(k, Math.Min(1f, Math.Max(0f, d + ramka + .5f)));
                if (k > 0f) Pix(i, c, (int)(a * k));
            }
        }
    }
    /// <summary>A soft glow round a rounded rectangle (its edge out to `zasieg` px), added (light).</summary>
    public void Poswiata(float x, float y, float w, float h, float r, float zasieg, uint c)
    {
        int a = (int)(c >> 24); x += ox; y += oy;
        int x0 = Math.Max(cx0, (int)Math.Floor(x - zasieg)), x1 = Math.Min(cx1, (int)Math.Ceiling(x + w + zasieg)), y0 = Math.Max(cy0, (int)Math.Floor(y - zasieg)), y1 = Math.Min(cy1, (int)Math.Ceiling(y + h + zasieg));
        float hx = w * .5f, hy = h * .5f, mx = x + hx, my = y + hy;
        for (int yy = y0; yy < y1; yy++)
        {
            float py = Math.Abs(yy + .5f - my) - (hy - r); int i = yy * W + x0;
            for (int xx = x0; xx < x1; xx++, i++)
            {
                float pxx = Math.Abs(xx + .5f - mx) - (hx - r);
                float d = (pxx > 0f && py > 0f) ? (float)Math.Sqrt(pxx * pxx + py * py) - r : Math.Max(pxx, py) - r;
                if (d <= 0f || d >= zasieg) continue;
                float k = 1f - d / zasieg; PixDodaj(i, c, (int)(a * k * k));
            }
        }
    }

    /// <summary>A trapezoid with horizontal top and bottom (a road's piece): its bottom row y1 centred on xa, half width hw1,
    /// its top row y2 on xb, hw2 (y2 &lt; y1); its slanted sides soft.</summary>
    public void Trapez(float xa, float y1, float hw1, float xb, float y2, float hw2, uint c)
    {
        int a = (int)(c >> 24); if (a == 0 || y1 <= y2) return;
        xa += ox; xb += ox; y1 += oy; y2 += oy;
        int ya = Math.Max(cy0, (int)Math.Floor(y2)), yb = Math.Min(cy1, (int)Math.Ceiling(y1));
        float dh = y1 - y2;
        for (int yy = ya; yy < yb; yy++)
        {
            float t = (yy + .5f - y2) / dh; if (t < 0f) t = 0f; if (t > 1f) t = 1f;
            float cx = xb + (xa - xb) * t, hw = hw2 + (hw1 - hw2) * t, xl = cx - hw, xr = cx + hw;
            float pokr = Math.Min(1f, Math.Min(yy + 1f, y1) - Math.Max((float)yy, y2));      // the top / bottom row's share
            int l = Math.Max(cx0, (int)Math.Floor(xl)), r = Math.Min(cx1, (int)Math.Ceiling(xr));
            int i = yy * W + l;
            for (int xx = l; xx < r; xx++, i++)
            {
                float k = Math.Min(1f, Math.Min(xx + 1f, xr) - Math.Max((float)xx, xl)); if (k <= 0f) continue;
                Pix(i, c, (int)(a * k * pokr));
            }
        }
    }

    // ---------------------------------------------------------------- round things
    public void Kolo(float cx, float cy, float r, uint c) => Elipsa(cx, cy, r, r, c);
    public void Elipsa(float cx, float cy, float rx, float ry, uint c)
    {
        int a = (int)(c >> 24); if (a == 0 || rx <= 0 || ry <= 0) return;
        cx += ox; cy += oy;
        int x0 = Math.Max(cx0, (int)Math.Floor(cx - rx - 1)), x1 = Math.Min(cx1, (int)Math.Ceiling(cx + rx + 1)), y0 = Math.Max(cy0, (int)Math.Floor(cy - ry - 1)), y1 = Math.Min(cy1, (int)Math.Ceiling(cy + ry + 1));
        float sk = Math.Min(rx, ry);
        for (int yy = y0; yy < y1; yy++)
        {
            float dy = (yy + .5f - cy) / ry; int i = yy * W + x0;
            for (int xx = x0; xx < x1; xx++, i++)
            {
                float dx = (xx + .5f - cx) / rx; float d = ((float)Math.Sqrt(dx * dx + dy * dy) - 1f) * sk;
                float k = Math.Min(1f, Math.Max(0f, .5f - d)); if (k > 0f) Pix(i, c, (int)(a * k));
            }
        }
    }
    /// <summary>A light: a radial falloff added round (cx, cy) out to r.</summary>
    public void Blask(float cx, float cy, float r, uint c, float sx = 1f, float sy = 1f)
    {
        int a = (int)(c >> 24); cx += ox; cy += oy;
        float rx = r * sx, ry = r * sy;
        int x0 = Math.Max(cx0, (int)(cx - rx)), x1 = Math.Min(cx1, (int)(cx + rx) + 1), y0 = Math.Max(cy0, (int)(cy - ry)), y1 = Math.Min(cy1, (int)(cy + ry) + 1);
        for (int yy = y0; yy < y1; yy++)
        {
            float dy = (yy + .5f - cy) / ry; int i = yy * W + x0;
            for (int xx = x0; xx < x1; xx++, i++)
            {
                float dx = (xx + .5f - cx) / rx; float d2 = dx * dx + dy * dy; if (d2 >= 1f) continue;
                float k = 1f - (float)Math.Sqrt(d2); PixDodaj(i, c, (int)(a * k * k));
            }
        }
    }

    // ---------------------------------------------------------------- polygons (4 sub-rows a pixel row: soft top and bottom
    // edges and sloped sides), lines as thin polygons
    readonly float[] krzyz = new float[64];
    readonly float[] pokrycie = new float[W + 2];
    public void Wielokat(float[] xs, float[] ys, int n, uint c)
    {
        int a = (int)(c >> 24); if (a == 0 || n < 3) return;
        float ymin = float.MaxValue, ymax = float.MinValue, xmin = float.MaxValue, xmax = float.MinValue;
        for (int k = 0; k < n; k++) { float yy = ys[k] + oy, xx = xs[k] + ox; if (yy < ymin) ymin = yy; if (yy > ymax) ymax = yy; if (xx < xmin) xmin = xx; if (xx > xmax) xmax = xx; }
        int y0 = Math.Max(cy0, (int)Math.Floor(ymin)), y1 = Math.Min(cy1, (int)Math.Ceiling(ymax));
        int bx0 = Math.Max(cx0, (int)Math.Floor(xmin)), bx1 = Math.Min(cx1, (int)Math.Ceiling(xmax) + 1);
        if (bx1 <= bx0) return;
        for (int yy = y0; yy < y1; yy++)
        {
            Array.Clear(pokrycie, bx0, bx1 - bx0 + 1);
            for (int s = 0; s < 4; s++)
            {
                float sy = yy + (s + .5f) * .25f; int m = 0;
                for (int k = 0, j = n - 1; k < n; j = k++)
                {
                    float ya = ys[j] + oy, yb = ys[k] + oy;
                    if ((ya <= sy && yb > sy) || (yb <= sy && ya > sy))
                    {
                        float xa = xs[j] + ox, xb = xs[k] + ox;
                        if (m < krzyz.Length) krzyz[m++] = xa + (sy - ya) / (yb - ya) * (xb - xa);
                    }
                }
                Array.Sort(krzyz, 0, m);
                for (int q = 0; q + 1 < m; q += 2)
                {
                    float l = Math.Max(bx0, krzyz[q]), r = Math.Min(bx1, krzyz[q + 1]); if (r <= l) continue;
                    int li = (int)l, ri = (int)r;
                    if (li == ri) { pokrycie[li - bx0] += (r - l) * .25f; continue; }
                    pokrycie[li - bx0] += (li + 1 - l) * .25f;
                    for (int xx = li + 1; xx < ri; xx++) pokrycie[xx - bx0] += .25f;
                    if (ri < bx1) pokrycie[ri - bx0] += (r - ri) * .25f;
                }
            }
            int i = yy * W + bx0;
            for (int xx = bx0; xx < bx1; xx++, i++) { float k = pokrycie[xx - bx0]; if (k > .002f) Pix(i, c, (int)(a * Math.Min(1f, k))); }
        }
    }
    readonly float[] wx = new float[8], wy = new float[8];
    public void Trojkat(float x0, float y0, float x1, float y1, float x2, float y2, uint c)
    { wx[0] = x0; wy[0] = y0; wx[1] = x1; wy[1] = y1; wx[2] = x2; wy[2] = y2; Wielokat(wx, wy, 3, c); }
    public void Czworokat(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, uint c)
    { wx[0] = x0; wy[0] = y0; wx[1] = x1; wy[1] = y1; wx[2] = x2; wy[2] = y2; wx[3] = x3; wy[3] = y3; Wielokat(wx, wy, 4, c); }
    /// <summary>A line from (x0, y0) to (x1, y1), w px thick; okragle: round ends.</summary>
    public void Linia(float x0, float y0, float x1, float y1, float w, uint c, bool okragle = false)
    {
        float dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy);
        if (l < .01f) { Kolo(x0, y0, w * .5f, c); return; }
        float nx = -dy / l * w * .5f, ny = dx / l * w * .5f;
        Czworokat(x0 + nx, y0 + ny, x1 + nx, y1 + ny, x1 - nx, y1 - ny, x0 - nx, y0 - ny, c);
        if (okragle) { Kolo(x0, y0, w * .5f, c); Kolo(x1, y1, w * .5f, c); }
    }
    /// <summary>A limb: a tapered round-ended segment from (x0, y0) radius r0 to (x1, y1) radius r1.</summary>
    public void Konczyna(float x0, float y0, float r0, float x1, float y1, float r1, uint c)
    {
        float dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy);
        if (l > .01f) { float nx = -dy / l, ny = dx / l; Czworokat(x0 + nx * r0, y0 + ny * r0, x1 + nx * r1, y1 + ny * r1, x1 - nx * r1, y1 - ny * r1, x0 - nx * r0, y0 - ny * r0, c); }
        Kolo(x0, y0, r0, c); Kolo(x1, y1, r1, c);
    }

    // ---------------------------------------------------------------- images
    /// <summary>An image at (x, y) at its size, by its alpha times `alfa`.</summary>
    public void Obraz(BraxPlayObraz o, float x, float y, float alfa = 1f)
    {
        if (o == null) return;
        int ix = (int)Math.Round(x + ox), iy = (int)Math.Round(y + oy), ka = (int)(alfa * 256f);
        int x0 = Math.Max(cx0, ix), x1 = Math.Min(cx1, ix + o.w), y0 = Math.Max(cy0, iy), y1 = Math.Min(cy1, iy + o.h);
        for (int yy = y0; yy < y1; yy++)
        {
            int i = yy * W + x0, j = (yy - iy) * o.w + (x0 - ix);
            for (int xx = x0; xx < x1; xx++, i++, j++) { uint s = o.p[j]; Pix(i, s, (int)(s >> 24) * ka >> 8); }
        }
    }
    /// <summary>A part (sx, sy, sw, sh) of an image drawn into (x, y, w, h): bilinear, by its alpha times `alfa`, tinted
    /// (multiplied) by `barwa`; maska: the image's alpha only, in the colour `barwa` (fonts, icons); lustro: mirrored.</summary>
    public void ObrazSkala(BraxPlayObraz o, float sx, float sy, float sw, float sh, float x, float y, float w, float h,
                           float alfa = 1f, uint barwa = 0xFFFFFFFFu, bool maska = false, bool lustro = false, bool dodaj = false)
    {
        if (o == null || w <= 0f || h <= 0f) return;
        x += ox; y += oy;
        int x0 = Math.Max(cx0, (int)Math.Floor(x)), x1 = Math.Min(cx1, (int)Math.Ceiling(x + w)), y0 = Math.Max(cy0, (int)Math.Floor(y)), y1 = Math.Min(cy1, (int)Math.Ceiling(y + h));
        float kx = sw / w, ky = sh / h; float ab = (barwa >> 24) / 255f * alfa;
        if (o.ostry && kx < .45f && ky < .45f && !maska && !dodaj && barwa == 0xFFFFFFFFu)
        {
            // magnified over 2 x: nearest (each source pixel a block; far cheaper on the phone)
            int ka = (int)(alfa * 256f);
            for (int yy = y0; yy < y1; yy++)
            {
                int vy = Math.Max(0, Math.Min(o.h - 1, (int)(sy + (yy + .5f - y) * ky))); int i = yy * W + x0, rz = vy * o.w;
                for (int xx = x0; xx < x1; xx++, i++)
                {
                    float u = lustro ? sx + sw - (xx + .5f - x) * kx : sx + (xx + .5f - x) * kx;
                    uint p = o.p[rz + Math.Max(0, Math.Min(o.w - 1, (int)u))]; Pix(i, p, (int)(p >> 24) * ka >> 8);
                }
            }
            return;
        }
        int br = (int)(barwa & 255), bg = (int)(barwa >> 8 & 255), bb = (int)(barwa >> 16 & 255);
        for (int yy = y0; yy < y1; yy++)
        {
            float v = sy + (yy + .5f - y) * ky - .5f; int vy = (int)Math.Floor(v); float fy = v - vy;
            int vy0 = Math.Max(0, Math.Min(o.h - 1, vy)), vy1 = Math.Max(0, Math.Min(o.h - 1, vy + 1));
            int i = yy * W + x0;
            for (int xx = x0; xx < x1; xx++, i++)
            {
                float u = lustro ? sx + sw - (xx + .5f - x) * kx - .5f : sx + (xx + .5f - x) * kx - .5f;
                int ux = (int)Math.Floor(u); float fx = u - ux;
                int ux0 = Math.Max(0, Math.Min(o.w - 1, ux)), ux1 = Math.Max(0, Math.Min(o.w - 1, ux + 1));
                uint p00 = o.p[vy0 * o.w + ux0], p10 = o.p[vy0 * o.w + ux1], p01 = o.p[vy1 * o.w + ux0], p11 = o.p[vy1 * o.w + ux1];
                float w00 = (1 - fx) * (1 - fy), w10 = fx * (1 - fy), w01 = (1 - fx) * fy, w11 = fx * fy;
                float a00 = (p00 >> 24) * w00, a10 = (p10 >> 24) * w10, a01 = (p01 >> 24) * w01, a11 = (p11 >> 24) * w11;
                float a = a00 + a10 + a01 + a11; if (a < .5f) continue;
                int alfaP = (int)(a * ab);
                if (maska) { uint c = (uint)(br | bg << 8 | bb << 16); if (dodaj) PixDodaj(i, c, alfaP); else Pix(i, c, alfaP); continue; }
                float r = ((p00 & 255) * a00 + (p10 & 255) * a10 + (p01 & 255) * a01 + (p11 & 255) * a11) / a;
                float g = ((p00 >> 8 & 255) * a00 + (p10 >> 8 & 255) * a10 + (p01 >> 8 & 255) * a01 + (p11 >> 8 & 255) * a11) / a;
                float b = ((p00 >> 16 & 255) * a00 + (p10 >> 16 & 255) * a10 + (p01 >> 16 & 255) * a01 + (p11 >> 16 & 255) * a11) / a;
                uint cc = (uint)((int)(r * br / 255f) | (int)(g * bg / 255f) << 8 | (int)(b * bb / 255f) << 16);
                if (dodaj) PixDodaj(i, cc, alfaP); else Pix(i, cc, alfaP);
            }
        }
    }
    public void ObrazW(BraxPlayObraz o, float x, float y, float w, float h, float alfa = 1f) { if (o != null) ObrazSkala(o, 0, 0, o.w, o.h, x, y, w, h, alfa); }

    // ---------------------------------------------------------------- whole-screen effects
    /// <summary>Darken the whole screen (pauses, overlays): its colour times (1 - k) towards c.</summary>
    public void Przyciemnij(float k, uint c = 0xFF000000u)
    {
        int a = (int)(k * 255f); if (a <= 0) return;
        for (int i = 0; i < px.Length; i++) Pix(i, c, a);
    }
    /// <summary>Scanlines and a vignette, faint (a TV's picture).</summary>
    public void Winieta(float sila)
    {
        for (int yy = 0; yy < H; yy++)
        {
            float dy = (yy - H * .5f) / (H * .5f);
            for (int xx = 0; xx < W; xx += 1)
            {
                float dx = (xx - W * .5f) / (W * .5f); float k = (dx * dx + dy * dy) * .5f * sila;
                if (k > .02f) Pix(yy * W + xx, 0xFF000000u, (int)(Math.Min(1f, k) * 255f));
            }
        }
    }
}
