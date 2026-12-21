using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

// R1 #239. Paleta BYD2 jest wspólna. Czytamy tylko zmienione rekordy
// Bartodziejów. Istniejący czytnik nadal dostarcza wszystkie 105 siatek toru.
internal static class BraxR1BlokiDane
{
    static readonly string[] Sumy = {
        "8d9210e881d6f193048babf25c4f1e09fe7d5015875d9074867cabdd8b31df45",
        "530d9d13e165c688bfbcc18a13be539691337bff7e73df71bbd1c076fd94b896",
        "8d7492af739cfe197d1a040658262c35df1e8cd32f53e0fee06cf4d4b0afe226",
        "9b9f16459f30b264a04edea58dea0f61c7b5c979372244e3a915750183f78256",
        "0ff5ca5b878306db9134b6481f84a724eedc9562690f743eff36b98d81b06a9d",
        "726ea3485061547fd9a38484118b2ae59abd5289d611802cdbc69b5a4fb7ca2d",
        "fe92eb0c4a5a24cb8e4d944ac3f2fc9c8b352e23c66a21629d1a82963ae63c5b",
    };
    static string Czesc(string path, int i) =>
        Path.Combine(Path.GetDirectoryName(path), "bloki_" + (i + 1).ToString("D2") + ".bin");

    internal static bool Dostepne(string path)
    {
        try
        {
            if (!BraxR1StadionDane.BazaSportowej(path)) return false;
            for (int i = 0; i < Sumy.Length; ++i)
            {
                string f = Czesc(path, i);
                if (!File.Exists(f) || !BraxR1StadionDane.Zgodny(f, Sumy[i])) return false;
            }
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    // Dodatnia liczba przekazuje kolejne rekordy, ujemna pomija zastąpione.
    // Po zerze jest jeden pełny rekord BYD2. Odbiorca zużywa go przed MoveNext.
    internal static IEnumerable<BinaryReader> Polacz(IEnumerable<BinaryReader> baza, string path)
    {
        var bufor = new byte[65536];
        int razem = 0;
        using (var wejscie = baza.GetEnumerator())
        {
            for (int i = 0; i < Sumy.Length; ++i)
            using (var r = new BinaryReader(new BufferedStream(
                new GZipStream(File.OpenRead(Czesc(path, i)), CompressionMode.Decompress), 256 * 1024)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "R1BD")
                    throw new InvalidDataException("Format danych Bartodziejów");
                int liczba = r.ReadInt32();
                for (int j = 0; j < liczba; ++j)
                {
                    int ile = r.ReadInt32();
                    if (ile == 0) { razem++; yield return r; continue; }
                    for (int k = 0; k < Math.Abs(ile); ++k)
                    {
                        if (!wejscie.MoveNext()) throw new EndOfStreamException("Niepełna baza Bartodziejów");
                        if (ile < 0) BraxR1StadionDane.PominRekord(wejscie.Current, bufor);
                        else { razem++; yield return wejscie.Current; }
                    }
                }
                if (r.BaseStream.ReadByte() != -1) throw new InvalidDataException("Nadmiar danych Bartodziejów");
            }
            if (wejscie.MoveNext() || razem != 2554)
                throw new InvalidDataException("Niezgodna liczba siatek Bartodziejów");
        }
    }
}
