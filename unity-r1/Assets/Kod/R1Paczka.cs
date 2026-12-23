using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

// Paczki nowego Miasta R1 (unity-tools/r1/pakuj.py): 'R1PK' + spis + dane. Czytane wprost z pliku, bez rozpakowywania.
public sealed class R1Paczka
{
    [Serializable] sealed class Naglowek { public string id; public int czesc, z; public string[] n; public long[] p, d; }
    struct Miejsce { public string plik; public long poz, ile; }
    readonly Dictionary<string, Miejsce> spis = new Dictionary<string, Miejsce>();
    public string Id { get; private set; }
    public int Czesci { get; private set; }
    public int Mam { get; private set; }
    public bool Komplet => Czesci > 0 && Mam == Czesci;

    public static string Folder => Path.Combine(Application.persistentDataPath, "miasto");

    static Naglowek Czytaj(string plik, out long poczatek)
    {
        using (var f = File.OpenRead(plik))
        {
            var g = new byte[8]; long baza = 0; var lz = new byte[30];
            // plik z GitHuba przychodzi jako .zip bez kompresji: czytamy paczkę wprost ze środka
            if (f.Read(lz, 0, 30) == 30 && lz[0] == 'P' && lz[1] == 'K' && lz[2] == 3) { if (BitConverter.ToUInt16(lz, 8) != 0) throw new InvalidDataException("Rozpakuj najpierw plik .zip."); baza = 30 + BitConverter.ToUInt16(lz, 26) + BitConverter.ToUInt16(lz, 28); }
            f.Position = baza;
            if (f.Read(g, 0, 8) != 8 || Encoding.ASCII.GetString(g, 0, 4) != "R1PK") throw new InvalidDataException("To nie jest paczka Miasta R1.");
            int n = BitConverter.ToInt32(g, 4);
            if (n < 2 || n > 64 << 20) throw new InvalidDataException("Uszkodzona paczka.");
            var h = new byte[n]; int r = 0, k;
            while (r < n && (k = f.Read(h, r, n - r)) > 0) r += k;
            poczatek = baza + 8 + n;
            var w = JsonUtility.FromJson<Naglowek>(Encoding.UTF8.GetString(h));
            long koniec = poczatek; for (int i = 0; i < w.n.Length; i++) koniec = Math.Max(koniec, poczatek + w.p[i] + w.d[i]);
            if (f.Length < koniec) throw new InvalidDataException("Paczka jest niepełna. Pobierz ją jeszcze raz.");
            return w;
        }
    }

    /// <summary>Najnowszy komplet paczek w folderze gry; null gdy nie ma żadnej.</summary>
    public static R1Paczka Otworz(out string blad)
    {
        blad = null; Directory.CreateDirectory(Folder);
        R1Paczka naj = null; DateTime kiedy = DateTime.MinValue;
        var grupy = new Dictionary<string, R1Paczka>();
        foreach (var plik in Directory.GetFiles(Folder, "*.paczka"))
        {
            try
            {
                var h = Czytaj(plik, out long p0);
                if (!grupy.TryGetValue(h.id, out var g)) grupy[h.id] = g = new R1Paczka { Id = h.id, Czesci = h.z };
                if (!g.spis.ContainsKey("#" + h.czesc)) { g.Mam++; g.spis["#" + h.czesc] = default; }
                for (int i = 0; i < h.n.Length; i++) g.spis[h.n[i]] = new Miejsce { plik = plik, poz = p0 + h.p[i], ile = h.d[i] };
                var t = File.GetLastWriteTimeUtc(plik);
                if (naj == null || (g.Komplet && !naj.Komplet) || (g.Komplet == naj.Komplet && t > kiedy)) { naj = g; kiedy = t; }
            }
            catch (Exception e) { blad = Path.GetFileName(plik) + ": " + e.Message; Debug.LogWarning("R1 " + blad); }
        }
        return naj;
    }

    public bool Jest(string nazwa) => spis.ContainsKey(nazwa);

    /// <summary>Surowe bajty (z dowolnego wątku).</summary>
    public byte[] Bajty(string nazwa, long pomin = 0)
    {
        var m = spis[nazwa]; var b = new byte[m.ile - pomin];
        using (var f = new FileStream(m.plik, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
        {
            f.Position = m.poz + pomin; int r = 0, k;
            while (r < b.Length && (k = f.Read(b, r, b.Length - r)) > 0) r += k;
            if (r != b.Length) throw new EndOfStreamException(nazwa);
        }
        return b;
    }

    /// <summary>Sektor: 4 bajty długości + zlib.</summary>
    public byte[] Rozpakuj(string nazwa)
    {
        var b = Bajty(nazwa); int n = BitConverter.ToInt32(b, 0); var w = new byte[n];
        using (var s = new DeflateStream(new MemoryStream(b, 6, b.Length - 6), CompressionMode.Decompress))
        { int r = 0, k; while (r < n && (k = s.Read(w, r, n - r)) > 0) r += k; if (r != n) throw new EndOfStreamException(nazwa); }
        return w;
    }
}
