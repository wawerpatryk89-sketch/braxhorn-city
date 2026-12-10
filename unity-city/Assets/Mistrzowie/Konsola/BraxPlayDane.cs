using System;
using System.IO;
using System.IO.Compression;
using System.Text;

// MIASTO MISTRZÓW - BRAXHORN PLAY: the console's pictures and fonts in one file (unity-tools/mistrzowie/konsola/konsola_pakuj.py):
// publiczne.dat (the fonts, Barlow Condensed under SIL OFL 1.1, and the menu's background - in the repository) and
// wlasciciel.dat (the owner's covers, his menu's header and footer, the cars photographed from his models - only from his
// encrypted pack, staged into StreamingAssets by install_owner_media.py). Read into the console with no Unity call (the
// console in the villa reads it off the main thread; the previews read the same files).
//   "BXPLAY1\0", int32 entries; each: int32 name bytes, name (UTF-8), int32 kind (0 picture RGBA rows from the top,
//   1 text UTF-8), int32 w, int32 h, int32 data bytes, the data raw-deflated.
public static class BraxPlayDane
{
    public static int Wczytaj(byte[] plik, BraxPlaySystem sys)
    {
        if (plik == null || plik.Length < 12 || Encoding.ASCII.GetString(plik, 0, 7) != "BXPLAY1") return 0;
        var teksty = new System.Collections.Generic.Dictionary<string, string>();
        var obrazy = new System.Collections.Generic.Dictionary<string, BraxPlayObraz>();
        using (var r = new BinaryReader(new MemoryStream(plik)))
        {
            r.ReadBytes(8);
            int n = r.ReadInt32();
            for (int k = 0; k < n; k++)
            {
                string nazwa = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                int rodzaj = r.ReadInt32(), w = r.ReadInt32(), h = r.ReadInt32();
                byte[] spak = r.ReadBytes(r.ReadInt32());
                byte[] dane = Rozpakuj(spak, rodzaj == 0 ? w * h * 4 : -1);
                if (rodzaj == 0)
                {
                    var o = new BraxPlayObraz(w, h);
                    Buffer.BlockCopy(dane, 0, o.p, 0, Math.Min(dane.Length, o.p.Length * 4));
                    obrazy[nazwa] = o;
                }
                else teksty[nazwa] = Encoding.UTF8.GetString(dane);
            }
        }
        foreach (var kv in obrazy)
        {
            if (kv.Key.StartsWith("czcionka_") && teksty.TryGetValue(kv.Key + ".txt", out var tab))
                sys.czcionki[kv.Key.Substring(9)] = new BraxPlayCzcionka(kv.Value, tab);
            else sys.obrazy[kv.Key] = kv.Value;
        }
        return obrazy.Count;
    }

    static byte[] Rozpakuj(byte[] spak, int ile)
    {
        using (var z = new DeflateStream(new MemoryStream(spak), CompressionMode.Decompress))
        {
            if (ile >= 0)
            {
                var o = new byte[ile]; int p = 0, c;
                while (p < ile && (c = z.Read(o, p, ile - p)) > 0) p += c;
                return o;
            }
            using (var m = new MemoryStream()) { z.CopyTo(m); return m.ToArray(); }
        }
    }
}
