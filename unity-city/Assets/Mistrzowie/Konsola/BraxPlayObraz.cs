using System;

// MIASTO MISTRZÓW - BRAXHORN PLAY: an image for the console's screen (BraxPlayEkran): w x h pixels as Unity's Color32 in memory
// (0xAABBGGRR), rows from the top. Made from a Unity texture's pixels by the console in the game (BraxPlayKonsola: its rows
// come from the bottom) or from raw RGBA by the previews.
public sealed class BraxPlayObraz
{
    public readonly int w, h;
    public readonly uint[] p;
    public bool ostry;              // magnified: each pixel a sharp block (buildings' windows), not blended
    public BraxPlayObraz(int w, int h) { this.w = w; this.h = h; p = new uint[w * h]; }
    public BraxPlayObraz(int w, int h, uint[] p) { this.w = w; this.h = h; this.p = p; }

    /// <summary>From RGBA bytes, rows from the top (odwroc: rows from the bottom, as Unity's textures).</summary>
    public static BraxPlayObraz ZRgba(int w, int h, byte[] rgba, bool odwroc)
    {
        var o = new BraxPlayObraz(w, h);
        for (int y = 0; y < h; y++)
        {
            int zr = (odwroc ? h - 1 - y : y) * w * 4, d = y * w;
            for (int x = 0; x < w; x++, zr += 4) o.p[d + x] = (uint)(rgba[zr] | rgba[zr + 1] << 8 | rgba[zr + 2] << 16 | rgba[zr + 3] << 24);
        }
        return o;
    }
}
