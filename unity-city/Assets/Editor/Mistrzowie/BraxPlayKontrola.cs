using System;
using System.IO;
using System.Linq;
using B = BraxPlayWejscie;

public static class BraxPlayKontrola
{
    static void Wymagaj(bool ok, string co)
    {
        if (!ok) throw new InvalidDataException("MISTRZOWIE_KONSOLA_BŁĄD " + co);
    }

    public static void Sprawdz(string folder)
    {
        using (var film = File.OpenRead(Path.Combine(folder, "start.mp4")))
        {
            film.Position = 4;
            Wymagaj(film.Length > 1024 && film.ReadByte() == 'f' && film.ReadByte() == 't' &&
                film.ReadByte() == 'y' && film.ReadByte() == 'p', "intro MP4");
        }
        var dane = File.ReadAllBytes(Path.Combine(folder, "wlasciciel.dat"));
        Wymagaj(dane.Length > 0, "dane właściciela");
        Silniki(File.ReadAllBytes(Path.Combine(folder, "publiczne.dat")), dane);
    }

    public static void Silniki(byte[] publiczne, byte[] prywatne)
    {
        var gry = new[] { typeof(BraxPlayNightRiders), typeof(BraxPlayFighter), typeof(BraxPlaySpeedway),
            typeof(BraxPlayPowerboat), typeof(BraxPlayStreetLegends) };
        Wymagaj(BraxPlaySystem.Klucze.Length == gry.Length && BraxPlaySystem.Tytuly.Length == gry.Length, "lista gier");
        var s = new BraxPlaySystem();
        Wymagaj(BraxPlayDane.Wczytaj(publiczne, s) > 0 && s.czcionki.Count > 0, "grafika i czcionki");
        if (prywatne != null)
        {
            Wymagaj(BraxPlayDane.Wczytaj(prywatne, s) > 0, "grafika właściciela");
            foreach (string k in BraxPlaySystem.Klucze)
                Wymagaj(s.obrazy.ContainsKey("okladka_" + k), "brak okładki " + k);
        }
        var pcm = new float[4096];
        void Klatki(int n, int klawisz = 0) { for (int j=0; j<n; j++) s.Klatka(1f/30, klawisz, 0, 0); }
        void Nacisnij(int b) { Klatki(1, b); Klatki(1); }
        void Stan(string stan) => Wymagaj(s.StanTestu == stan, "oczekiwano " + stan + ", stan " + s.StanTestu);
        s.Wlacz(); Klatki(135); Stan("Menu"); s.Rysuj();
        for (int i=0; i<gry.Length; i++)
        {
            if (i > 0) Nacisnij(B.Prawo);
            Nacisnij(B.A); Stan("Ladowanie"); s.Rysuj(); Klatki(52); Stan("Gra");
            var gra = s.GraTestu;
            string tytul = BraxPlaySystem.Tytuly[i];
            Wymagaj(gra != null && gra.GetType() == gry[i] && s.ostatniaGra == i, "niewłaściwa gra " + tytul);
            Klatki(136, B.A); s.Rysuj();
            Wymagaj(s.ekran.px.Any(p => p != s.ekran.px[0]), "pusty obraz " + tytul);
            s.dzwiek.Mieszaj(pcm, pcm.Length);
            Wymagaj(pcm.Any(x => Math.Abs(x) > .001f) && pcm.All(x => !float.IsInfinity(x) && !float.IsNaN(x)), "dźwięk " + tytul);
            float czas = gra.czas;
            Nacisnij(B.Start); Stan("Pauza"); Klatki(3); Wymagaj(gra.czas == czas, "pauza " + tytul);
            Nacisnij(B.Start); Stan("Gra"); Klatki(3); Wymagaj(gra.czas > czas, "wznowienie " + tytul);
            Nacisnij(B.Start); Nacisnij(B.Dol); Nacisnij(B.Dol); Nacisnij(B.A); Stan("Menu");
            var odczyt = new BraxPlaySystem();
            odczyt.Wczytaj(s.Zapis());
            Wymagaj(odczyt.ostatniaGra == i, "zapis " + tytul);
        }
        s.Wylacz(); Stan("Wylaczona");
    }
}
