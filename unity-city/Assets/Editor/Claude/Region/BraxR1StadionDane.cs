using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

// Osiedle i stadion mają wspólną paletę BYD2. Podczas importu w edytorze
// czytamy siatki stadionu w miejsce poprzednich, bez drugiej kopii dzielnicy
// w pamięci i bez wczytywania plików binarnych w grze na telefonie.
internal static class BraxR1StadionDane
{
    const string Baza = "f7cf627463729d187fc58221e98a8ffb0c3b2b850c77c2b1641bfaba8a40a9ca";
    const string Stadion = "3290fbe7d534f57d10c2395c2b320c2808ca5b60e34aed838676c09b76f009c5";

    static bool Zgodny(string path, string hash)
    {
        using var sha = SHA256.Create();
        using var f = File.OpenRead(path);
        return string.Equals(BitConverter.ToString(sha.ComputeHash(f)).Replace("-", ""),
                             hash, StringComparison.OrdinalIgnoreCase);
    }

    static void Pomin(BinaryReader r, long ile, byte[] bufor)
    {
        while (ile > 0)
        {
            int n = r.Read(bufor, 0, (int)Math.Min(ile, bufor.Length));
            if (n < 1) throw new EndOfStreamException("Niepełny rekord BYD2");
            ile -= n;
        }
    }

    // Konsument czyta kolejny pełny rekord z przekazanego czytnika.
    // Po ponownym wygenerowaniu całego osiedla przez stadion.py nowa baza
    // już zawiera właściwą geometrię i ma pierwszeństwo nad osobnym plikiem.
    internal static IEnumerable<BinaryReader> Rekordy(BinaryReader baza, int liczba, string path)
    {
        if (Path.GetFileName(path) != "osiedle.bin" || !Zgodny(path, Baza))
        {
            for (int i = 0; i < liczba; i++) yield return baza;
            yield break;
        }
        // Tylko dla sprawdzonej bajt po bajcie wersji źródłowej.
        // 2219 grup przed stadionem, następnie 109 grup, potem 223 grupy.
        const int pierwszy = 2219, stare = 109;
        string plik = Path.Combine(Path.GetDirectoryName(path), "stadion_r1.bin");
        if (liczba != 2551 || !File.Exists(plik) || !Zgodny(plik, Stadion))
        {
            UnityEngine.Debug.LogWarning("DO POPRAWKI R1 brak poprawnego pliku Sportowej. Użyto bazowego osiedla.");
            for (int i = 0; i < liczba; i++) yield return baza;
            yield break;
        }
        var bufor = new byte[65536];
        for (int i = 0; i < pierwszy; i++) yield return baza;
        using (var st = new BinaryReader(new BufferedStream(
            new GZipStream(File.OpenRead(plik), CompressionMode.Decompress), 256 * 1024)))
        {
            if (Encoding.ASCII.GetString(st.ReadBytes(4)) != "BYD2")
                throw new InvalidDataException("Format stadionu");
            Pomin(st, st.ReadInt32(), bufor);
            int nowe = st.ReadInt32();
            for (int i = 0; i < nowe; i++) yield return st;
            if (st.BaseStream.ReadByte() != -1) throw new InvalidDataException("Nadmiarowe dane stadionu");
        }
        for (int i = 0; i < stare; i++)
        {
            Pomin(baza, baza.ReadInt32(), bufor);
            Pomin(baza, baza.ReadInt32(), bufor);
            int nv = baza.ReadInt32(), ni = baza.ReadInt32();
            Pomin(baza, 56L * nv + 4L * ni, bufor);
        }
        for (int i = pierwszy + stare; i < liczba; i++) yield return baza;
    }
}
