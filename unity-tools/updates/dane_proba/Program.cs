using System; using System.Collections.Generic; using System.IO; using System.Linq;
static class P
{
    static int bledy;
    static void Ok(bool w, string co) { Console.WriteLine((w ? "OK   " : "BŁĄD ") + co); if (!w) bledy++; }
    static bool Rzuca(Action a) { try { a(); return false; } catch (InvalidDataException) { return true; } }
    static int Main(string[] a)
    {
        string t = a[0], src = Path.Combine(t, "src"), outd = Path.Combine(t, "out"), kat = Path.Combine(t, "gra");
        Directory.CreateDirectory(src); Directory.CreateDirectory(outd);
        var rnd = new Random(7); var rozm = new long[] { 700, 300, 900, 50, 1200, 400, 10 };   // kB; limit 1000 kB
        var pliki = new List<BraxDanePlik>();
        for (int i = 0; i < rozm.Length; i++)
        {
            string n = "paczka-" + i + "_0123456789abcdef0123456789abcdef.bundle"; var b = new byte[rozm[i] * 1000]; rnd.NextBytes(b);
            File.WriteAllBytes(Path.Combine(src, n), b);
            pliki.Add(new BraxDanePlik { name = n, bytes = b.Length, sha256 = BraxContentDanePaczka.Sha(Path.Combine(src, n)) });
        }
        var czesc = new int[pliki.Count]; int ile = BraxContentDanePaczka.Podziel(pliki.Select(f => f.bytes).ToList(), 1000 * 1000, czesc);
        Ok(ile == 3 && czesc.SequenceEqual(new[] { 1, 1, 2, 2, 0, 3, 3 }), "podział: " + string.Join(",", czesc) + " części=" + ile + " (plik 1200 kB ponad limit zostaje w APK)");
        var zewn = new List<BraxDanePlik>(); for (int i = 0; i < pliki.Count; i++) if (czesc[i] > 0) { pliki[i].part = czesc[i]; zewn.Add(pliki[i]); }
        ile = zewn.Max(f => f.part);
        var spis = new BraxDaneSpis { baseId = "mistrzowie-0123456789abcdef0123456789abcdef", files = zewn.ToArray(), parts = new BraxDaneCzesc[ile] };
        for (int c = 1; c <= ile; c++)
        {
            string z = Path.Combine(outd, "dane-" + c + "z" + ile + ".zip");
            BraxContentDanePaczka.Zapisz(z, zewn.Where(f => f.part == c).Select(f => new KeyValuePair<string, string>(f.name, Path.Combine(src, f.name))));
            spis.parts[c - 1] = new BraxDaneCzesc { name = Path.GetFileName(z), bytes = new FileInfo(z).Length, sha256 = BraxContentDanePaczka.Sha(z) };
            Ok(new FileInfo(z).Length < 1000 * 1000 + 4000, "plik danych " + c + ": " + new FileInfo(z).Length + " B (bez kompresji, poniżej limitu z nagłówkami)");
        }
        BraxContentDanePaczka.Sprawdz(spis);
        Ok(BraxContentDanePaczka.Brakujace(spis, kat).SequenceEqual(new[] { 1, 2, 3 }), "przed importem brakuje 1,2,3");
        long post = 0; int nr = BraxContentDanePaczka.Wypakuj(Path.Combine(outd, "dane-2z3.zip"), kat, spis, n => post += n);
        Ok(nr == 2 && post == 950000, "część 2 wypakowana, postęp " + post + " B");
        Ok(BraxContentDanePaczka.Brakujace(spis, kat).SequenceEqual(new[] { 1, 3 }), "po części 2 brakuje 1,3");
        // a damaged data file: one byte changed inside
        string zly = Path.Combine(outd, "zly.zip"); var bz = File.ReadAllBytes(Path.Combine(outd, "dane-1z3.zip")); bz[5000] ^= 0x55; File.WriteAllBytes(zly, bz);
        Ok(Rzuca(() => BraxContentDanePaczka.Wypakuj(zly, kat, spis)), "uszkodzony plik danych odrzucony");
        Ok(!Directory.GetFiles(kat, "*.tmp").Any() && BraxContentDanePaczka.Brakujace(spis, kat).Contains(1), "po odrzuceniu nic połowicznego nie zostało, część 1 dalej brakuje");
        // a ZIP of something else
        string obcy = Path.Combine(outd, "obcy.zip"); File.WriteAllText(Path.Combine(src, "x.txt"), "x");
        BraxContentDanePaczka.Zapisz(obcy, new[] { new KeyValuePair<string, string>("x.txt", Path.Combine(src, "x.txt")) });
        Ok(BraxContentDanePaczka.KtoraCzesc(obcy, spis) == 0 && Rzuca(() => BraxContentDanePaczka.Wypakuj(obcy, kat, spis)), "obcy ZIP odrzucony");
        BraxContentDanePaczka.Wypakuj(Path.Combine(outd, "dane-1z3.zip"), kat, spis); BraxContentDanePaczka.Wypakuj(Path.Combine(outd, "dane-3z3.zip"), kat, spis);
        Ok(BraxContentDanePaczka.Brakujace(spis, kat).Count == 0, "po wszystkich częściach nic nie brakuje");
        Ok(zewn.All(f => BraxContentDanePaczka.Sha(Path.Combine(kat, f.name)) == f.sha256), "każdy wypakowany plik ma sumę jak w spisie");
        post = 0; BraxContentDanePaczka.Wypakuj(Path.Combine(outd, "dane-1z3.zip"), kat, spis, n => post += n);
        Ok(post == 1000000, "ponowny import tej samej części nic nie psuje");
        // a file cut short on the phone is seen as missing
        using (var f = new FileStream(Path.Combine(kat, zewn[0].name), FileMode.Open)) f.SetLength(100);
        Ok(BraxContentDanePaczka.Brakujace(spis, kat).SequenceEqual(new[] { 1 }), "ucięty plik w telefonie = część 1 znowu brakuje");
        Console.WriteLine(bledy == 0 ? "WYNIK: wszystko OK" : "WYNIK: błędów " + bledy); return bledy;
    }
}
