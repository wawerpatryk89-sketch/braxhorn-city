using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;

// BRAXHORN 10.12.2026, one mechanism for every region, nothing of a region inside (owner 17:16 "będziemy jeszcze więksi ważyć bo dojdzie fabuła ludzie auta itd a na jakości nie
// tracimy"; 17:19 "Jeżeli tak jest ok to tak" on: a small APK, the game's data in files beside it). Android installs no APK
// over 4 GiB, so the world's bundles leave the APK: the build cuts them into data files of
// under 2 GB each (plain ZIPs, nothing compressed twice: the bundles are LZ4 already), the game unpacks them once into its
// own folder and loads them from there. This file is the part with no Unity in it (checked outside Unity as it is):
// the list, what a data file must hold, unpacking with every file's SHA-256, what is still missing.
[Serializable] public sealed class BraxDanePlik
{
    public string name, sha256;
    public long bytes;
    public int part;                       // the data file it travels in, from 1
}

[Serializable] public sealed class BraxDaneCzesc
{
    public string name, sha256;            // the data file's own name and SHA-256 (shown and checked by the build's delivery)
    public long bytes;
}

[Serializable] public sealed class BraxDaneSpis
{
    public int format = 1;
    public string baseId;
    public BraxDaneCzesc[] parts;
    public BraxDanePlik[] files;
}

public static class BraxContentDanePaczka
{
    public const long LimitCzesci = 1900L * 1000 * 1000;      // a release asset on GitHub holds under 2 GiB

    public static string Sha(string path)
    {
        using (var input = File.OpenRead(path))
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "").ToLowerInvariant();
    }

    static bool Nazwa(string n) => !string.IsNullOrEmpty(n) && n.Length <= 181 && n.IndexOf("..", StringComparison.Ordinal) < 0 &&
        n.All(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '.' || c == '-');

    public static void Sprawdz(BraxDaneSpis s)
    {
        if (s == null || s.format != 1 || !Nazwa(s.baseId) || s.parts == null || s.parts.Length == 0 || s.files == null || s.files.Length == 0)
            throw new InvalidDataException("Nieprawidłowy spis danych gry.");
        var nazwy = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in s.files)
            if (f == null || !Nazwa(f.name) || !f.name.EndsWith(".bundle", StringComparison.Ordinal) || !nazwy.Add(f.name) || f.bytes < 0 ||
                f.sha256 == null || f.sha256.Length != 64 || f.part < 1 || f.part > s.parts.Length)
                throw new InvalidDataException("Nieprawidłowy plik w spisie danych gry.");
    }

    /// <summary>How the files go into data files: in the order of their names, a new data file when the next one would
    /// cross the limit; a file bigger than the limit gets 0 (it stays in the APK). Returns the number of data files.</summary>
    public static int Podziel(IList<long> bajty, long limit, int[] czesc)
    {
        int n = 0; long w = 0;
        for (int i = 0; i < bajty.Count; i++)
        {
            if (bajty[i] > limit) { czesc[i] = 0; continue; }
            if (n == 0 || w + bajty[i] > limit) { n++; w = 0; }
            czesc[i] = n; w += bajty[i];
        }
        return n;
    }

    public static bool Jest(BraxDanePlik f, string katalog)
    {
        var info = new FileInfo(Path.Combine(katalog, f.name));
        return info.Exists && info.Length == f.bytes;
    }

    /// <summary>The data files (their numbers) of which something is still not unpacked.</summary>
    public static List<int> Brakujace(BraxDaneSpis s, string katalog)
    {
        var brak = new SortedSet<int>();
        foreach (var f in s.files) if (!Jest(f, katalog)) brak.Add(f.part);
        return brak.ToList();
    }

    public static long BajtyGotowe(BraxDaneSpis s, string katalog) => s.files.Where(f => Jest(f, katalog)).Sum(f => f.bytes);

    /// <summary>Which data file a ZIP is (by what it holds); 0 = not a data file of this game's version.</summary>
    public static int KtoraCzesc(string zip, BraxDaneSpis s)
    {
        var poNazwie = s.files.ToDictionary(f => f.name);
        using (var archiwum = ZipFile.OpenRead(zip))
        {
            int czesc = 0;
            foreach (var e in archiwum.Entries)
            {
                if (!poNazwie.TryGetValue(e.FullName, out var f) || e.Length != f.bytes) return 0;
                if (czesc == 0) czesc = f.part; else if (czesc != f.part) return 0;
            }
            return czesc;
        }
    }

    /// <summary>One data file unpacked into the game's folder: every file written beside its place first, its size and
    /// SHA-256 checked, only then put in place - a cut-off import leaves only what is whole. Returns its number.</summary>
    public static int Wypakuj(string zip, string katalog, BraxDaneSpis s, Action<long> postep = null)
    {
        Sprawdz(s);
        int czesc = KtoraCzesc(zip, s);
        if (czesc == 0) throw new InvalidDataException("To nie jest plik danych tej wersji gry.");
        var poNazwie = s.files.ToDictionary(f => f.name);
        Directory.CreateDirectory(katalog);
        using (var archiwum = ZipFile.OpenRead(zip))
        using (var sha = SHA256.Create())
        {
            var bufor = new byte[1 << 20];
            foreach (var e in archiwum.Entries)
            {
                var f = poNazwie[e.FullName];
                string cel = Path.Combine(katalog, f.name), tmp = cel + ".tmp";
                if (Jest(f, katalog)) { postep?.Invoke(f.bytes); continue; }
                sha.Initialize(); long razem = 0; int n;
                using (var wej = e.Open())
                using (var wyj = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                {
                    while ((n = wej.Read(bufor, 0, bufor.Length)) > 0)
                    {
                        razem += n;
                        if (razem > f.bytes) throw new InvalidDataException("Za długi plik: " + f.name);
                        sha.TransformBlock(bufor, 0, n, null, 0); wyj.Write(bufor, 0, n); postep?.Invoke(n);
                    }
                    wyj.Flush(true);
                }
                sha.TransformFinalBlock(bufor, 0, 0);
                string suma = BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant();
                if (razem != f.bytes || suma != f.sha256) { File.Delete(tmp); throw new InvalidDataException("Uszkodzony plik danych: " + f.name); }
                if (File.Exists(cel)) File.Delete(cel);
                File.Move(tmp, cel);
            }
        }
        return czesc;
    }

    /// <summary>The build's side: the files of one data file written into a plain ZIP (stored, not compressed).</summary>
    public static void Zapisz(string zip, IEnumerable<KeyValuePair<string, string>> nazwaISciezka)
    {
        if (File.Exists(zip)) File.Delete(zip);
        using (var plik = new FileStream(zip, FileMode.CreateNew))
        using (var archiwum = new ZipArchive(plik, ZipArchiveMode.Create))
            foreach (var p in nazwaISciezka)
            {
                var e = archiwum.CreateEntry(p.Key, CompressionLevel.NoCompression);
                using (var wej = File.OpenRead(p.Value))
                using (var wyj = e.Open())
                    wej.CopyTo(wyj, 1 << 20);
            }
    }
}
