using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

// MIASTO MISTRZÓW - BRAXHORN PLAY outside Unity: the console's own code (Assets/Mistrzowie/Konsola) run here, its pad played by a
// script, its picture (30 frames a second) and its sound written to a video - a preview of the very code the game runs (not
// the phone). Its pictures from DIR (raw RGBA: konsola_preview.py), fonts likewise.
//   dotnet run -c Release -- DIR OUT.mp4 SCRIPT
// SCRIPT lines: "t buttons" (t seconds; buttons: A B X Y S(start) U D L R, '-' none) - held from t until the next line.
static class Program
{
    static BraxPlayObraz Wczytaj(string p)
    {
        var b = File.ReadAllBytes(p); int w = BitConverter.ToInt32(b, 0), h = BitConverter.ToInt32(b, 4);
        var rgba = new byte[w * h * 4]; Array.Copy(b, 8, rgba, 0, rgba.Length);
        return BraxPlayObraz.ZRgba(w, h, rgba, false);
    }
    static int Przyciski(string s)
    {
        int m = 0;
        foreach (char c in s)
            m |= c == 'A' ? BraxPlayWejscie.A : c == 'B' ? BraxPlayWejscie.B : c == 'X' ? BraxPlayWejscie.X : c == 'Y' ? BraxPlayWejscie.Y :
                 c == 'S' ? BraxPlayWejscie.Start : c == 'U' ? BraxPlayWejscie.Gora : c == 'D' ? BraxPlayWejscie.Dol : c == 'L' ? BraxPlayWejscie.Lewo : c == 'R' ? BraxPlayWejscie.Prawo : 0;
        return m;
    }
    static int Main(string[] a)
    {
        if (a.Length == 2 && a[0] == "--sprawdz-kadr") return KontrolaKadru.Sprawdz(a[1]);
        string dir = a[0], wyj = a[1]; var skrypt = new List<(float t, string b)>();
        foreach (var l in File.ReadAllLines(a[2])) { var t = l.Trim().Split(' '); if (t.Length >= 2 && !l.StartsWith("#")) skrypt.Add((float.Parse(t[0], System.Globalization.CultureInfo.InvariantCulture), t[1])); }
        float koniec = skrypt[skrypt.Count - 1].t;
        var sys = new BraxPlaySystem();
        foreach (var p in Directory.GetFiles(dir, "*.rgba"))
        {
            string n = Path.GetFileNameWithoutExtension(p);
            if (n.StartsWith("czcionka_")) sys.czcionki[n.Substring(9)] = new BraxPlayCzcionka(Wczytaj(p), File.ReadAllText(Path.ChangeExtension(p, ".txt")));
            else sys.obrazy[n] = Wczytaj(p);
        }
        foreach (var p in Directory.GetFiles(dir, "*.dat")) Console.WriteLine("dane " + Path.GetFileName(p) + " " + BraxPlayDane.Wczytaj(File.ReadAllBytes(p), sys));
        Console.WriteLine("obrazy " + sys.obrazy.Count + " czcionki " + sys.czcionki.Count);
        string tmpV = wyj + ".video.raw", tmpA = wyj + ".wav";
        var fv = File.Create(tmpV); var audio = new List<float>();
        var bufor = new byte[BraxPlayEkran.W * BraxPlayEkran.H * 4]; var probki = new float[BraxPlayDzwiek.Czest / 30 + 2];
        if (a.Length > 3) sys.filmStartu = float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture);
        sys.Wlacz();
        int klatek = (int)(koniec * 30), k = 0; var sw = Stopwatch.StartNew(); double rys = 0;
        for (int f = 0; f < klatek; f++)
        {
            float t = f / 30f;
            while (k + 1 < skrypt.Count && skrypt[k + 1].t <= t) k++;
            sys.demo = skrypt[k].b.Contains("P");
            sys.Klatka(1f / 30f, Przyciski(skrypt[k].b), 0f, 0f);
            var r0 = sw.Elapsed.TotalMilliseconds; sys.Rysuj(); rys += sw.Elapsed.TotalMilliseconds - r0;
            Buffer.BlockCopy(sys.ekran.px, 0, bufor, 0, bufor.Length);
            fv.Write(bufor, 0, bufor.Length);
            int n = (int)((f + 1) * (BraxPlayDzwiek.Czest / 30.0)) - (int)(f * (BraxPlayDzwiek.Czest / 30.0));
            sys.dzwiek.Mieszaj(probki, n); for (int i = 0; i < n; i++) audio.Add(probki[i]);
        }
        fv.Close();
        // the game's own state at the end (the previews' check: collisions, place, damage)
        var pole = typeof(BraxPlaySystem).GetField("gra", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var gra = pole?.GetValue(sys);
        if (gra != null)
            foreach (var n in new[] { "kolizje", "pozycja", "uszkodzenie", "okrazenie", "Wynik", "Opis" })
            {
                var f = gra.GetType().GetField(n, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (f != null) Console.WriteLine("GRA " + n + " = " + f.GetValue(gra));
            }
        Console.WriteLine("klatek " + klatek + " rysowanie srednio " + (rys / klatek).ToString("F1") + " ms, calosc " + sw.Elapsed.TotalSeconds.ToString("F1") + " s");
        using (var fa = new BinaryWriter(File.Create(tmpA)))
        {
            int n = audio.Count; fa.Write("RIFF".ToCharArray()); fa.Write(36 + n * 2); fa.Write("WAVEfmt ".ToCharArray()); fa.Write(16); fa.Write((short)1); fa.Write((short)1);
            fa.Write(BraxPlayDzwiek.Czest); fa.Write(BraxPlayDzwiek.Czest * 2); fa.Write((short)2); fa.Write((short)16); fa.Write("data".ToCharArray()); fa.Write(n * 2);
            foreach (var s in audio) fa.Write((short)(Math.Max(-1f, Math.Min(1f, s)) * 32000));
        }
        var ps = Process.Start("ffmpeg", "-y -loglevel error -f rawvideo -pix_fmt rgba -s " + BraxPlayEkran.W + "x" + BraxPlayEkran.H + " -r 30 -i \"" + tmpV + "\" -i \"" + tmpA + "\" -c:v libx264 -preset veryfast -crf 20 -pix_fmt yuv420p -c:a aac -b:a 128k -shortest \"" + wyj + "\"");
        ps.WaitForExit(); File.Delete(tmpV);
        Console.WriteLine("FILM " + wyj + " rc=" + ps.ExitCode);
        return ps.ExitCode;
    }
}
