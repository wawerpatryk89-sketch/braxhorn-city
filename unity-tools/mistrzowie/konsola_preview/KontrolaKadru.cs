// dotnet run -- --sprawdz-kadr ../../../unity-city/Assets/StreamingAssets/Mistrzowie/Konsola/publiczne.dat
using System;
using System.IO;
using System.Numerics;

// Projekcja narożników TV w Willi 1 oraz próby konsoli bez Unity.
static class KontrolaKadru
{
    static void Wymagaj(bool ok, string opis)
    {
        if (!ok) throw new InvalidDataException(opis);
    }

    public static int Sprawdz(string dane)
    {
        int ile = 0;
        var tv = new Vector3(-4.505f, 2.2f, -6.4f);
        const float szer = 85f * .0254f * .8716f, wys = 85f * .0254f * .4903f;
        var formaty = new[] { (1024,768), (1280,720), (1920,1080), (2160,1080),
                              (2340,1080), (2400,1080), (2520,1080), (1080,1920) };
        for (int i = 0; i < 5; i++)
        foreach (float h in new[] { .58f, .78f, .97f })
        foreach (var (w, dh) in formaty)
        foreach (int wariant in new[] { 0, 1, 2 })
        foreach (bool gra in new[] { false, true })
        foreach (bool napis in new[] { false, true })
        {
            var siedzenie = i == 4 ? new Vector3(-2.6f, .45f, -8.7f)
                : new Vector3(-.5f, .472f, -6.4f + (i - 1.5f) * .69f);
            var przod = i == 4 ? Vector3.Normalize(new Vector3(-1.98f, 0, 2.3f)) : -Vector3.UnitX;
            var oko = siedzenie + Vector3.UnitY * h - .05f * przod;
            float bias = .09f * wys * Math.Clamp((Vector3.Normalize(oko-tv).X - .65f) / .29f, 0f, 1f);
            var f = Vector3.Normalize(tv - oko - Vector3.UnitY * bias);
            var r = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, f));
            var u = Vector3.Cross(f, r);
            var ramka = new BraxPlayKadr();
            var rogi = new Vector3[4];
            for (int j = 0; j < 4; j++)
            {
                var v = tv - oko + new Vector3(0f, (j % 2 - .5f) * wys, (j / 2 - .5f) * szer);
                rogi[j] = new Vector3(Vector3.Dot(v,r), Vector3.Dot(v,u), Vector3.Dot(v,f));
                ramka.Dodaj(rogi[j].X, rogi[j].Y, rogi[j].Z);
            }
            float a = (float)w / dh, s = Math.Min(w,dh), sx = s/w, sy = s/dh;
            float bok = wariant == 0 ? 0 : .05f;
            float nad = (wariant == 2 ? .04f : 0) + (.0924f + (napis ? .112f : 0)) * sy;
            float pod = wariant == 0 ? 0 : .032f;
            float tan = ramka.Tangens(a,bok,nad,pod,sx,sy,gra,napis);
            float kat = Math.Clamp(2f * MathF.Atan(tan) * 180 / MathF.PI, 18, 150);
            tan = MathF.Tan(kat * MathF.PI / 360f);
            float dol = 0, gora = 1, brzeg = 1;
            foreach (var p in rogi)
            {
                float x = .5f + .5f * p.X / (p.Z * a * tan), y = .5f - .5f * p.Y / (p.Z * tan);
                gora = Math.Min(gora,y); dol = Math.Max(dol,y);
                brzeg = Math.Min(brzeg,Math.Min(x,1-x));
            }
            Wymagaj(brzeg > bok && gora > nad, "TV poza kadrem");
            if (gra)
            {
                Wymagaj(dol < 1-pod-.22f*sy, "Dolna ramka");
                Wymagaj(brzeg > bok+.336f*sx || dol < 1-pod-.336f*sy, "TV pod przyciskami");
                foreach (float rozmiar in new[] { .5f, 1f, 2f })
                {
                    float ez = .06f*rozmiar, ey = .05f*rozmiar;
                    BraxPlayKadr.Pad(tan,a,.1f,1.29444f,.105f*rozmiar,ey,ez,out float z,out float y);
                    Wymagaj(z-ez > .1f && .5f-.5f*(y+ey)/((z+ez)*tan) > dol, "Pad zasłania TV");
                }
                if (i == 4 && w == 2400 && h == .78f && wariant == 0 && !napis)
                    Console.WriteLine($"Fotel 20/9, TV od {gora:P1} do {dol:P1} wysokości, FOV {kat:F2}");
            }
            else Wymagaj(dol < 1-pod-(napis ? .28f : .212f)*sy, "TV pod pilotem");
            ile++;
        }
        Console.WriteLine($"OK {ile} kadrów");
        var plik = File.ReadAllBytes(dane);
        for (int i = 0; i < 5; i++)
        {
            var sys = new BraxPlaySystem();
            BraxPlayDane.Wczytaj(plik, sys);
            void Krok(int klatki, int klawisz = 0)
            {
                for (int k = 0; k < klatki; k++) sys.Klatka(1f/30, klawisz, 0, 0);
                sys.Rysuj();
            }
            sys.Wlacz(); Krok(150);
            Wymagaj(sys.StanTestu == "Menu", "Start");
            for (int k = 0; k < i; k++) { Krok(1, BraxPlayWejscie.Prawo); Krok(5); }
            Krok(1,BraxPlayWejscie.A); Krok(60);
            Wymagaj(sys.StanTestu == "Gra" && sys.ostatniaGra == i, "Wybór gry");
            Krok(1,BraxPlayWejscie.Start); Krok(5);
            Wymagaj(sys.StanTestu == "Pauza", "Pauza");
            Krok(1,BraxPlayWejscie.Start); Krok(5);
            Wymagaj(sys.StanTestu == "Gra", "Wznowienie");
            sys.Wylacz();
            Wymagaj(!sys.Wlaczona, "Wyłączenie");
            Console.WriteLine("OK " + BraxPlaySystem.Tytuly[i]);
        }
        return 0;
    }
}
