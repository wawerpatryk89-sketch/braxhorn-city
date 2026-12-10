using System;

// MIASTO MISTRZÓW - BRAXHORN PLAY: one game on the console (owner 05:15 "Wybierasz grę i się od razu gra załącza ... I stwórz te
// gry pod to"). The console (BraxPlaySystem) starts it with the chosen difficulty, steps it 60 times a second with the pad,
// asks it to draw itself and reads when it is over, its score, whether it was won and its line for the results screen. The
// pause and the results are the console's. Each game: its own file (BraxPlayNightRiders, ...).
public abstract class BraxPlayGra
{
    public BraxPlaySystem sys;
    public BraxPlayEkran ekran => sys.ekran;
    public BraxPlayDzwiek dzwiek => sys.dzwiek;

    public bool Koniec;             // over: the console shows the results
    public bool Wygrana;            // won (a medal)
    public int Wynik;               // its score (the rankings)
    public string Opis = "";        // the results' line ("1. MIEJSCE · 2:41.3")
    public int Medal;               // 0 none, 1 bronze, 2 silver, 3 gold
    public int trudnosc;            // 0 easy, 1 normal, 2 hard
    public float czas;              // seconds played

    public abstract void Zacznij();
    public abstract void Krok(float dt, BraxPlayWejscie w);
    public abstract void Rysuj(BraxPlayEkran e);
    public virtual void Wyjdz() { dzwiek.Cisza(); }

    // ---- helpers for every game
    uint los = 0x9E3779B9u;
    public void Ziarno(uint s) { los = s == 0 ? 1u : s; }
    public float Los() { los ^= los << 13; los ^= los >> 17; los ^= los << 5; return (los & 0xFFFFFF) / 16777216f; }
    public float Los(float a, float b) => a + (b - a) * Los();
    public static float Ogr(float v, float a, float b) => v < a ? a : v > b ? b : v;
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;
    public static float Wygladz(float t) { t = Ogr(t, 0f, 1f); return t * t * (3f - 2f * t); }
    public static string Czas(float t)
    {
        if (t < 0f) t = 0f; int m = (int)(t / 60f); float s = t - m * 60f;
        return m + ":" + s.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
