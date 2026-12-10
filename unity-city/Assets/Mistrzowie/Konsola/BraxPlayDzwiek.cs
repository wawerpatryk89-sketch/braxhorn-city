using System;

// MIASTO MISTRZÓW - BRAXHORN PLAY: the console's sound - every sound made by its own code (no recordings: synthesised, as an old
// console's chip but fuller), mixed here into one stream: the console in the game plays it from the TV (BraxPlayKonsola:
// OnAudioFilterRead, the TV's AudioSource places it in the room), the previews write it to their video. Effects (Graj: a
// sound by its number, its volume and pitch), loops whose pitch and volume the game sets each step (Petla: engines, the
// crowd, waves) and the music (Muzyka: the menu's and each game's own track, generated once). Thread-safe: the audio thread
// mixes (Mieszaj) while the game's thread starts sounds.
public sealed class BraxPlayDzwiek
{
    public const int Czest = 22050;
    // the effects
    public const int UiRuch = 0, UiOk = 1, UiWstecz = 2, Start = 3, Odliczanie = 4, OdliczanieStart = 5, Nitro = 6, Kolizja = 7, Meta = 8,
                     Cios = 9, CiosMocny = 10, Blok = 11, Gong = 12, Plusk = 13, Punkt = 14, Porazka = 15, Kopniecie = 16, Pisk = 17, Wlaczenie = 18;
    // the loops
    public const int PetlaSilnik = 0, PetlaSilnik2 = 1, PetlaTlum = 2, PetlaWoda = 3, PetlaSilnikMoto = 4;
    // the music
    public const int MuzykaMenu = 0, MuzykaWyscig = 1, MuzykaWalka = 2, MuzykaUlica = 3, MuzykaWoda = 4;

    readonly float[][] efekty = new float[19][];
    readonly float[][] petle = new float[5][];
    readonly float[][] muzyki = new float[5][];
    sealed class Glos { public float[] s; public double poz; public float glos, ton; public bool zajety; }
    readonly Glos[] glosy = new Glos[16];
    readonly double[] petlaPoz = new double[5];
    readonly float[] petlaGlos = new float[5], petlaTon = new float[5], petlaGlosTeraz = new float[5];
    int muzyka = -1; double muzykaPoz; float muzykaGlos = .55f, muzykaGlosTeraz;
    public float glosnoscOgolna = .9f, glosnoscMuzyki = .6f, glosnoscEfektow = 1f;
    readonly object zamek = new object();
    uint los = 0x2545F491u;

    public BraxPlayDzwiek()
    {
        for (int i = 0; i < glosy.Length; i++) glosy[i] = new Glos();
        Generuj();
    }

    // ---------------------------------------------------------------- the game's side
    public void Graj(int nr, float glos = 1f, float ton = 1f)
    {
        if (nr < 0 || nr >= efekty.Length || efekty[nr] == null) return;
        lock (zamek)
        {
            Glos g = null; foreach (var x in glosy) if (!x.zajety) { g = x; break; }
            if (g == null) { g = glosy[0]; foreach (var x in glosy) if (x.poz > g.poz) g = x; }   // the oldest gives way
            g.s = efekty[nr]; g.poz = 0; g.glos = glos; g.ton = ton; g.zajety = true;
        }
    }
    /// <summary>A loop's volume (0: silent) and pitch, set every step by the game.</summary>
    public void Petla(int nr, float glos, float ton) { if (nr >= 0 && nr < petle.Length) { petlaGlos[nr] = glos; petlaTon[nr] = Math.Max(.2f, ton); } }
    public void Cisza() { lock (zamek) { for (int i = 0; i < petlaGlos.Length; i++) petlaGlos[i] = 0f; foreach (var g in glosy) g.zajety = false; } }
    public void Muzyka(int nr, float glos = .55f)
    {
        if (nr >= 0 && nr < muzyki.Length && muzyki[nr] == null) { var u = Utwor(Tempa[nr], nr, 16); lock (zamek) muzyki[nr] = u; }
        lock (zamek) { if (nr != muzyka) { muzyka = nr; muzykaPoz = 0; muzykaGlosTeraz = 0f; } muzykaGlos = glos; }
    }

    // ---------------------------------------------------------------- the audio thread's side: mono at Czest, `n` samples
    public void Mieszaj(float[] wyj, int n)
    {
        lock (zamek)
        {
            for (int i = 0; i < n; i++)
            {
                float s = 0f;
                foreach (var g in glosy)
                {
                    if (!g.zajety) continue;
                    int k = (int)g.poz; if (k >= g.s.Length - 1) { g.zajety = false; continue; }
                    float f = (float)(g.poz - k); s += (g.s[k] + (g.s[k + 1] - g.s[k]) * f) * g.glos * glosnoscEfektow;
                    g.poz += g.ton;
                }
                for (int p = 0; p < petle.Length; p++)
                {
                    petlaGlosTeraz[p] += (petlaGlos[p] - petlaGlosTeraz[p]) * .0015f;
                    if (petlaGlosTeraz[p] < .001f || petle[p] == null) continue;
                    var t = petle[p]; int k = (int)petlaPoz[p]; float f = (float)(petlaPoz[p] - k);
                    s += (t[k] + (t[(k + 1) % t.Length] - t[k]) * f) * petlaGlosTeraz[p] * glosnoscEfektow;
                    petlaPoz[p] += petlaTon[p]; if (petlaPoz[p] >= t.Length) petlaPoz[p] -= t.Length;
                }
                if (muzyka >= 0 && muzyki[muzyka] != null)
                {
                    muzykaGlosTeraz += (muzykaGlos - muzykaGlosTeraz) * .0008f;
                    var mz = muzyki[muzyka]; s += mz[(int)muzykaPoz] * muzykaGlosTeraz * glosnoscMuzyki;
                    muzykaPoz += 1; if (muzykaPoz >= mz.Length) muzykaPoz = 0;
                }
                s *= glosnoscOgolna;
                float m = Math.Abs(s);                                                        // soft-clipped over 0.8
                wyj[i] = m < .8f ? s : Math.Sign(s) * (.8f + .2f * (float)Math.Tanh((m - .8f) / .2f));
            }
        }
    }

    // ---------------------------------------------------------------- synthesis
    float Szum() { los ^= los << 13; los ^= los >> 17; los ^= los << 5; return (los & 0xFFFFFF) / 8388608f - 1f; }
    static float Sin(double t) => (float)Math.Sin(t * Math.PI * 2);
    static float Pila(double t) => (float)(2 * (t - Math.Floor(t + .5)));
    static float Kwadrat(double t) => (t - Math.Floor(t)) < .5 ? .7f : -.7f;
    static float Obw(float t, float atak, float dl) => t < atak ? t / atak : (float)Math.Exp(-(t - atak) / Math.Max(1e-4f, dl));

    float[] Nowy(float sek) => new float[(int)(sek * Czest)];

    void Generuj()
    {
        // ui: a short soft tick, a two-note chime, a falling blip
        efekty[UiRuch] = Ton(.07f, 1760, 1760, .18f, .02f, 0);
        efekty[UiOk] = Mix(Ton(.12f, 988, 988, .25f, .06f, 0), Opoz(Ton(.22f, 1480, 1480, .25f, .09f, 0), .06f));
        efekty[UiWstecz] = Ton(.14f, 880, 520, .22f, .06f, 0);
        efekty[Start] = Mix(Swist(.9f, 200, 2400, .45f), Opoz(Mix(Ton(.6f, 523, 523, .2f, .3f, 1), Ton(.6f, 784, 784, .16f, .3f, 1)), .35f));
        efekty[Wlaczenie] = Mix(Ton(1.6f, 110, 110, .3f, .8f, 1), Mix(Opoz(Ton(1.2f, 220, 220, .18f, .7f, 1), .15f), Opoz(Ton(1.0f, 330, 330, .14f, .6f, 1), .3f)));
        efekty[Odliczanie] = Ton(.25f, 660, 660, .3f, .12f, 2);
        efekty[OdliczanieStart] = Ton(.6f, 1320, 1320, .32f, .35f, 2);
        efekty[Nitro] = Swist(1.1f, 300, 1800, .5f);
        efekty[Kolizja] = Uderzenie(.7f, .9f, 90, .35f);
        efekty[Meta] = Fanfara();
        efekty[Cios] = Uderzenie(.16f, .7f, 140, .05f);
        efekty[CiosMocny] = Uderzenie(.32f, 1f, 70, .12f);
        efekty[Blok] = Mix(Uderzenie(.1f, .35f, 260, .03f), Ton(.08f, 1200, 900, .08f, .03f, 0));
        efekty[Kopniecie] = Mix(Swist(.12f, 2200, 600, .25f), Opoz(Uderzenie(.2f, .8f, 110, .07f), .06f));
        efekty[Gong] = Dzwon();
        efekty[Plusk] = SzumPasmo(.5f, .6f, .25f, .18f);
        efekty[Punkt] = Mix(Ton(.08f, 1318, 1318, .22f, .05f, 1), Opoz(Ton(.18f, 1976, 1976, .22f, .1f, 1), .07f));
        efekty[Porazka] = Mix(Ton(.35f, 392, 392, .25f, .2f, 1), Mix(Opoz(Ton(.35f, 330, 330, .25f, .2f, 1), .3f), Opoz(Ton(.8f, 262, 262, .25f, .5f, 1), .6f)));
        efekty[Pisk] = Pisk_();
        // the loops (each a whole number of its waves, seamless)
        petle[PetlaSilnik] = Silnik(55, .9f, 6);
        petle[PetlaSilnik2] = Silnik(48, .7f, 4);
        petle[PetlaSilnikMoto] = Silnik(62, 1f, 1);
        petle[PetlaTlum] = Tlum();
        petle[PetlaWoda] = Fale();
        // the music: made when first played (Muzyka), 16 bars each
    }
    static readonly float[] Tempa = { 96, 128, 110, 118, 124 };

    float[] Ton(float sek, float f0, float f1, float glos, float dl, int ksztalt)
    {
        var s = Nowy(sek); double faza = 0;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Czest, k = t / sek; float f = f0 + (f1 - f0) * k; faza += f / Czest;
            float w = ksztalt == 0 ? Sin(faza) : ksztalt == 1 ? (Sin(faza) * .7f + Sin(faza * 2) * .2f + Sin(faza * 3) * .1f) : Kwadrat(faza) * .6f;
            s[i] = w * glos * Obw(t, .004f, dl);
        }
        return s;
    }
    float[] Swist(float sek, float f0, float f1, float glos)
    {
        var s = Nowy(sek); float lp = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Czest, k = t / sek, f = f0 + (f1 - f0) * k, a = Math.Min(1f, f / 6000f);
            lp += (Szum() - lp) * a; s[i] = lp * glos * (float)Math.Sin(Math.PI * k);
        }
        return s;
    }
    float[] Uderzenie(float sek, float glos, float f, float dl)
    {
        var s = Nowy(sek); double faza = 0; float lp = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Czest; faza += f * (1f + 2f * (float)Math.Exp(-t * 40)) / Czest;
            lp += (Szum() - lp) * .35f;
            s[i] = (Sin(faza) * .8f * Obw(t, .001f, dl) + lp * Obw(t, .0005f, dl * .4f)) * glos;
        }
        return s;
    }
    float[] SzumPasmo(float sek, float glos, float jasnosc, float dl)
    {
        var s = Nowy(sek); float lp = 0f;
        for (int i = 0; i < s.Length; i++) { float t = i / (float)Czest; lp += (Szum() - lp) * jasnosc; s[i] = lp * glos * Obw(t, .01f, dl); }
        return s;
    }
    float[] Pisk_()
    {
        var s = Nowy(.6f); double faza = 0; float lp = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Czest; faza += (1900 + 300 * Sin(t * 23)) / Czest; lp += (Szum() - lp) * .5f;
            s[i] = (Sin(faza) * .15f + lp * .2f) * (float)Math.Sin(Math.PI * t / .6f);
        }
        return s;
    }
    float[] Dzwon()
    {
        var s = Nowy(2.2f);
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Czest;
            s[i] = (Sin(t * 520) * .5f + Sin(t * 1376) * .25f + Sin(t * 2341) * .15f + Sin(t * 3312) * .08f) * .45f * Obw(t, .002f, .7f);
        }
        return s;
    }
    float[] Fanfara()
    {
        float[] nuty = { 523, 659, 784, 1046 }; var s = Nowy(1.6f);
        for (int n = 0; n < nuty.Length; n++)
        {
            int od = (int)(n * .13f * Czest); double faza = 0;
            for (int i = od; i < s.Length; i++)
            {
                float t = (i - od) / (float)Czest; faza += nuty[n] / Czest;
                s[i] += (Pila(faza) * .25f + Sin(faza) * .3f) * .32f * Obw(t, .01f, n == nuty.Length - 1 ? .6f : .18f);
            }
        }
        return s;
    }
    /// <summary>An engine: a fundamental f, its firing pulse and harmonics, a little rasp - one second, seamless.</summary>
    float[] Silnik(float f, float chrop, int harmon)
    {
        var s = Nowy(1f); float lp = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            double t = i / (double)Czest; float w = 0f;
            for (int h = 1; h <= 4 + harmon; h++) w += Sin(t * f * h) / h * (h % 2 == 0 ? .7f : 1f);
            float puls = (float)Math.Pow(Math.Max(0, Math.Sin(t * f * Math.PI)), 6);
            lp += (Szum() - lp) * .25f;
            s[i] = (w * .22f + puls * .35f * chrop + lp * .08f * chrop) * .55f;
        }
        return s;
    }
    float[] Tlum()
    {
        var s = Nowy(4f); float a = 0f, b = 0f;
        for (int i = 0; i < s.Length; i++) { a += (Szum() - a) * .08f; b += (Szum() - b) * .3f; float t = i / (float)Czest; s[i] = (a * .6f + b * .15f) * (.7f + .3f * Sin(t * .5)) * .5f; }
        return Petlowe(s);
    }
    float[] Fale()
    {
        var s = Nowy(4f); float a = 0f;
        for (int i = 0; i < s.Length; i++) { a += (Szum() - a) * .12f; float t = i / (float)Czest; s[i] = a * (.5f + .5f * Math.Abs(Sin(t * .25))) * .45f; }
        return Petlowe(s);
    }
    static float[] Petlowe(float[] s)
    {
        int n = Czest / 10;                                       // a tenth of a second cross-faded into the start
        for (int i = 0; i < n; i++) { float k = i / (float)n; s[i] = s[i] * k + s[s.Length - n + i] * (1 - k); }
        Array.Resize(ref s, s.Length - n);
        return s;
    }
    float[] Mix(float[] a, float[] b)
    {
        var s = new float[Math.Max(a.Length, b.Length)];
        for (int i = 0; i < s.Length; i++) s[i] = (i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f);
        return s;
    }
    float[] Opoz(float[] a, float sek)
    {
        int d = (int)(sek * Czest); var s = new float[a.Length + d]; Array.Copy(a, 0, s, d, a.Length); return s;
    }

    /// <summary>A track: `takty` bars at `bpm`; styl 0 the menu (a slow synthwave pad and arpeggio), 1 racing (driving bass,
    /// four on the floor), 2 fighting (heavy drums, minor riff), 3 the street (funky bass, claps), 4 the sea (bright, open).</summary>
    float[] Utwor(float bpm, int styl, int takty)
    {
        float krok = 60f / bpm / 4f;                                   // a 16th
        int n16 = takty * 16; var s = new float[(int)(n16 * krok * Czest)];
        // chords (root of each 2 bars): minor progressions
        int[][] prog = { new[] { 57, 53, 60, 55 }, new[] { 52, 48, 55, 50 }, new[] { 50, 46, 53, 48 }, new[] { 55, 51, 58, 53 }, new[] { 57, 52, 53, 55 } };
        var akordy = prog[styl % prog.Length];
        float F(int midi) => (float)(440.0 * Math.Pow(2, (midi - 69) / 12.0));
        for (int k = 0; k < n16; k++)
        {
            int takt = k / 16, w16 = k % 16; int root = akordy[(takt / 2) % akordy.Length];
            int start = (int)(k * krok * Czest);
            bool stopa = styl == 0 ? w16 % 8 == 0 : styl == 2 ? (w16 == 0 || w16 == 6 || w16 == 8 || w16 == 11) : w16 % 4 == 0;
            bool werbel = styl == 0 ? w16 == 8 : (w16 == 4 || w16 == 12);
            bool hh = styl == 0 ? w16 % 4 == 2 : styl == 3 ? w16 % 2 == 0 : w16 % 2 == 1 || styl == 1;
            if (stopa) Dodaj(s, start, Stopa());
            if (werbel) Dodaj(s, start, styl == 3 ? Klask() : Werbel());
            if (hh) Dodaj(s, start, Talerz(w16 % 4 == 2 ? .09f : .05f));
            // the bass: 8ths on the root (racing / sea: driving 16ths with the octave)
            bool bas = styl == 1 || styl == 4 ? true : styl == 3 ? (w16 % 3 == 0 || w16 == 14) : w16 % 2 == 0;
            if (bas && takt >= (styl == 0 ? 4 : 0))
            {
                int nuta = root - 24 + ((styl == 1 || styl == 4) && w16 % 2 == 1 ? 12 : 0) + (styl == 3 && w16 == 14 ? 7 : 0);
                Dodaj(s, start, Bas(F(nuta), krok * (styl == 0 ? 1.8f : .9f), styl == 2 ? .22f : .17f));
            }
            // the arpeggio / lead
            int[] arp = { 0, 3, 7, 12, 7, 3, 10, 7 };
            if (styl != 2 && (w16 % 2 == 0 || styl == 1) && takt >= (styl == 0 ? 2 : 8))
                Dodaj(s, start, Arp(F(root + 12 + arp[(k / (styl == 1 ? 1 : 2)) % arp.Length]), krok * 1.6f, styl == 0 ? .06f : .05f));
            if (styl == 2 && w16 % 4 == 0 && takt >= 4)
                Dodaj(s, start, Bas(F(root - 12 + (w16 == 12 ? 3 : 0)), krok * 3.5f, .12f, true));
            // the pad: each 2 bars, the minor chord, slow
            if (w16 == 0 && takt % 2 == 0)
                foreach (int iv in new[] { 0, 3, 7 }) Dodaj(s, start, Pad(F(root + iv), krok * 32, styl == 0 ? .05f : .03f));
        }
        float max = 0f; foreach (float v in s) max = Math.Max(max, Math.Abs(v));
        if (max > .9f) for (int i = 0; i < s.Length; i++) s[i] *= .9f / max;
        return s;
    }
    static void Dodaj(float[] s, int od, float[] dzwiek) { for (int i = 0; i < dzwiek.Length && od + i < s.Length; i++) s[od + i] += dzwiek[i]; }
    float[] Stopa()
    {
        var s = Nowy(.3f); double faza = 0;
        for (int i = 0; i < s.Length; i++) { float t = i / (float)Czest; faza += (45 + 110 * Math.Exp(-t * 30)) / Czest; s[i] = Sin(faza) * .55f * Obw(t, .001f, .12f); }
        return s;
    }
    float[] Werbel()
    {
        var s = Nowy(.25f); float lp = 0f;
        for (int i = 0; i < s.Length; i++) { float t = i / (float)Czest; lp += (Szum() - lp) * .6f; s[i] = (lp * .3f * Obw(t, .001f, .07f) + Sin(t * 190) * .15f * Obw(t, .001f, .04f)); }
        return s;
    }
    float[] Klask()
    {
        var s = Nowy(.22f); float lp = 0f;
        for (int i = 0; i < s.Length; i++) { float t = i / (float)Czest; lp += (Szum() - lp) * .7f; float e = Obw(t, .001f, .012f) + Obw(Math.Max(0, t - .012f), .001f, .012f) * .8f + Obw(Math.Max(0, t - .024f), .001f, .06f); s[i] = lp * .22f * e; }
        return s;
    }
    float[] Talerz(float glos)
    {
        var s = Nowy(.08f); float hp = 0f, prev = 0f;
        for (int i = 0; i < s.Length; i++) { float t = i / (float)Czest, x = Szum(); hp = .7f * (hp + x - prev); prev = x; s[i] = hp * glos * Obw(t, .0005f, .02f); }
        return s;
    }
    float[] Bas(float f, float sek, float glos, bool brud = false)
    {
        var s = Nowy(sek); double faza = 0; float lp = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Czest; faza += f / Czest; float w = Pila(faza) * .6f + Sin(faza) * .6f;
            if (brud) w = (float)Math.Tanh(w * 2.5f);
            lp += (w - lp) * .18f; s[i] = lp * glos * Obw(t, .005f, sek * .6f) * Math.Min(1f, (sek - t) * 60f);
        }
        return s;
    }
    float[] Arp(float f, float sek, float glos)
    {
        var s = Nowy(sek); double faza = 0;
        for (int i = 0; i < s.Length; i++) { float t = i / (float)Czest; faza += f / Czest; s[i] = (Kwadrat(faza) * .4f + Pila(faza * 1.005) * .4f) * glos * Obw(t, .003f, sek * .35f); }
        return s;
    }
    float[] Pad(float f, float sek, float glos)
    {
        var s = Nowy(sek); double f1 = 0, f2 = 0;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Czest; f1 += f * 1.003 / Czest; f2 += f * .997 / Czest;
            float env = Math.Min(1f, t / .8f) * Math.Min(1f, (sek - t) / .8f);
            s[i] = (Pila(f1) + Pila(f2)) * .5f * glos * env;
        }
        return s;
    }
}
