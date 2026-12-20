// BRAXHORN MM127. Single local player. No Unity dependency in these rules.
using System;
using System.Globalization;

public sealed class BraxMetroBilet
{
    public const int Cena = 4;
    public const int Sekundy = 20 * 60;
    public const string Klucz = "braxhorn_mm_metro_v2_kupiono_utc";
    public enum Wynik { Kupiono, JuzAktywny, BrakSrodkow, PozaZasiegiem, Zajety }
    long od = -1;
    bool zajety;

    public void Wczytaj(string tekst, long teraz)
    {
        long t;
        od = long.TryParse(tekst, NumberStyles.None, CultureInfo.InvariantCulture, out t)
            && t > 0 && t <= teraz && teraz - t < Sekundy ? t : -1;
    }
    public int Pozostalo(long teraz)
    {
        if (od < 0 || teraz < od || teraz - od >= Sekundy) return 0;
        return Sekundy - (int)(teraz - od);
    }
    public bool Wazny(long teraz) { return Pozostalo(teraz) > 0; }
    public Wynik Kup(bool przyAutomacie, long teraz, Func<long,string,bool> zaplac, Action<string> zapisz)
    {
        if (!przyAutomacie || teraz <= 0) return Wynik.PozaZasiegiem;
        if (zajety) return Wynik.Zajety;
        if (Wazny(teraz)) return Wynik.JuzAktywny;
        zajety = true;
        try {
            if (!zaplac(Cena, "Metro · 20 min")) return Wynik.BrakSrodkow;
            od = teraz;
            zapisz(od.ToString(CultureInfo.InvariantCulture));
            return Wynik.Kupiono;
        } finally { zajety = false; }
    }
    // Model local X/Z, four real machines, only on their public front side.
    public static int Automat(float x, float y, float z)
    {
        if (Math.Abs(y + 4.60f) > .70f) return -1;
        int j = x > 69.2f ? 1 : 0;
        float dx = x - (68.4f + 1.6f*j);
        int h = z < 28.25f ? 0 : 2;
        float dz = h == 0 ? z - 24.8f : 31.7f - z;
        return dz >= .13f && dx*dx + dz*dz <= 1.75f*1.75f ? h+j : -1;
    }
}

public sealed class BraxMetroPrzejscie
{
    // Positive X = ticket hall, negative X = paid side. Latch only while crossing.
    public enum Kierunek { Zamkniete, Wejscie, Wyjscie }
    public Kierunek Stan { get; private set; }
    bool wSrodku;
    public bool Odmowa { get; private set; }
    public bool Ocen(float x, float bok, float pion, bool wazny)
    {
        Odmowa = false;
        if (Math.Abs(pion) > 1.55f || Math.Abs(bok) > .80f || Math.Abs(x) > 2.55f) {
            Stan = Kierunek.Zamkniete;
            wSrodku = false;
            return false;
        }
        if (Stan == Kierunek.Wyjscie) {
            if (x >= .51f) { Stan = Kierunek.Zamkniete; wSrodku = false; return false; }
            return true;
        }
        if (Stan == Kierunek.Wejscie) {
            if (x < -.51f) { Stan = Kierunek.Wyjscie; wSrodku = false; return true; }
            if (x <= .43f && (wazny || wSrodku)) wSrodku = true;
            if (x > .52f) wSrodku = false;
            if (wazny || wSrodku) return true;
            Stan = Kierunek.Zamkniete;
        }
        if (x < -.05f) { Stan = Kierunek.Wyjscie; return true; }
        if (wazny) { Stan = Kierunek.Wejscie; return true; }
        Odmowa = true;
        return false;
    }
}
