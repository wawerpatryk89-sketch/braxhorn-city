using System;

// MIASTO R1 — SILNIK ŻUŻLOWY Z SYNTEZY (10.12.2026; właściciel 08:12–08:14: „dźwięki speedwayów masz zrobione prawidłowo?…
// możesz robić prawidłowo”, „on stworzył sam ten dźwięk, więc Ty też możesz… do Twojego realistycznego”, „jeszcze lepszy”).
// Wzór z rzeczywistości: jednocylindrowy czterosuw 500 cm³ na metanolu (JAWA / GM), jeden bieg, bez hamulca, ok. 2 200 obr./min na
// wolnych i do ok. 13 000 obr./min na prostej; tłumik wg FIM, ale nadal bardzo głośny, chropowaty „brap”; zapłon co 2 obroty →
// częstotliwość zapłonów = obroty / 120 (18 Hz na wolnych, ~105 Hz przy pełnych). Na wolnych nierówna praca (jednocylindrowiec
// „kuleje”), na odpuszczonym gazie strzały w wydechu (metanol dopala się w tłumiku), w ślizgu koło buksuje i obroty skaczą.
// Budowa (bez nagrań i licencji): przy każdym zapłonie impuls ciśnienia + szum spalin → rezonanse wydechu (4 formanty, przesuwają
// się lekko z obrotami) + chropowatość metanolu (szum spalin przez filtr górnoprzepustowy) → nasycenie (miękkie przesterowanie,
// mocniejsze na gazie) → filtr DC. Bez UnityEngine — ten sam kod gra w grze (BraxSilnikZuzel, OnAudioFilterRead) i renderuje
// próbkę do odsłuchu (unity-tools/claude/zuzel/silnik_probka).
public sealed class BraxSilnikZuzelSynth
{
    // rezonator dwubiegunowy (pasmowy, RBJ, wzmocnienie szczytu = 1)
    sealed class Rez
    {
        float b0, b2, a1, a2, x1, x2, y1, y2;
        public void Ustaw(float f, float q, float sr)
        {
            double w = 2 * Math.PI * Math.Min(f, sr * .45f) / sr, al = Math.Sin(w) / (2 * q), a0 = 1 + al;
            b0 = (float)(al / a0); b2 = (float)(-al / a0); a1 = (float)(-2 * Math.Cos(w) / a0); a2 = (float)((1 - al) / a0);
        }
        public float Krok(float x)
        {
            float y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    readonly float sr, aHp, aLpN, aLpP, aLpW, aNis;
    readonly Random rnd;
    readonly Rez f1 = new Rez(), f2 = new Rez(), f3 = new Rez(), f4 = new Rez(), popF = new Rez();
    double faza, fazaLanc;
    float rpm = 2200f, gazS, jitter = 1f;
    float sPoprz, lpP1, lpP2, lpW, lpNis, envP, envN, envPop, hpPrev, hpOut, lpN, dcX, dcY, ostatniRpmFiltrow = -1f;
    public float ObrotyCel = 2200f, Gaz;                 // ustawia gra (wątek główny); czyta wątek audio
    public float Glosnosc = 1f;
    public float Obroty => rpm;

    public BraxSilnikZuzelSynth(float sampleRate, int ziarno = 2026)
    {
        sr = Math.Max(8000f, sampleRate);
        rnd = new Random(ziarno);
        aHp = (float)Math.Exp(-2 * Math.PI * 1500.0 / sr);          // górnoprzepustowy ~1,5 kHz (chrypa)
        aLpN = 1f - (float)Math.Exp(-2 * Math.PI * 4500.0 / sr);    // szum spalin do ~4,5 kHz
        aLpP = 1f - (float)Math.Exp(-2 * Math.PI * 2200.0 / sr);    // impuls ciśnienia wygładzony (fala w rurze, nie trzask)
        aLpW = 1f - (float)Math.Exp(-2 * Math.PI * 6500.0 / sr);    // wyjście bez syczenia powyżej ~6,5 kHz
        aNis = 1f - (float)Math.Exp(-2 * Math.PI * 220.0 / sr);     // półka: mniej samego dudnienia poniżej ~220 Hz (ryk, nie buczenie)
        Filtry(rpm);
        popF.Ustaw(950f, 1.2f, sr);
    }

    void Filtry(float r)
    {
        // rury wydechowe żużlówki są krótkie i szerokie: dudnienie ~150–220 Hz, główna barwa ~520–640 Hz, chropowatość 1,3–1,7 kHz,
        // „ostrze” ~3 kHz; formanty lekko w górę z obrotami (gorętsze spaliny = szybszy dźwięk w rurze)
        float k = Math.Min(1f, Math.Max(0f, (r - 2000f) / 11000f));
        f1.Ustaw(140f + 80f * k, 1.4f, sr);
        f2.Ustaw(500f + 140f * k, 2.4f, sr);
        f3.Ustaw(1250f + 450f * k, 3.0f, sr);
        f4.Ustaw(2900f + 400f * k, 2.2f, sr);
        ostatniRpmFiltrow = r;
    }

    float Szum() => (float)(rnd.NextDouble() * 2.0 - 1.0);

    /// <summary>Wypełnia bufor (przeplatane kanały) dźwiękiem silnika. Wołane z wątku audio.</summary>
    /// mnoz = true: próbka × wartość w buforze (nośnik 1,0 — gdy silnik audio podał już tłumienie i panoramę 3D, zostają).
    public void Generuj(float[] data, int kanaly, bool mnoz = false)
    {
        if (data == null || kanaly < 1) return;
        float cel = Math.Max(1600f, Math.Min(13800f, ObrotyCel)), gaz = Math.Max(0f, Math.Min(1f, Gaz));
        float wGore = 1f - (float)Math.Exp(-1.0 / (sr * .07)), wDol = 1f - (float)Math.Exp(-1.0 / (sr * .28));
        float wGaz = 1f - (float)Math.Exp(-1.0 / (sr * .05));
        float tauP = (float)Math.Exp(-1.0 / (sr * .0016)), tauPop = (float)Math.Exp(-1.0 / (sr * .0011));
        int n = data.Length / kanaly;
        for (int i = 0; i < n; i++)
        {
            rpm += (cel - rpm) * (cel > rpm ? wGore : wDol);
            gazS += (gaz - gazS) * wGaz;
            if (Math.Abs(rpm - ostatniRpmFiltrow) > 120f) Filtry(rpm);
            float fz = rpm / 120f;                                       // zapłony na sekundę (czterosuw, 1 cylinder)
            // nierówność pracy: na wolnych duża (jednocylindrowiec), na pełnym gazie mała
            // właściciel 08:29 („harczenie słychać”): na obrotach praca równa (nierówność tylko na wolnych), bez charczenia
            float nier = .30f * (1f - Math.Min(1f, (rpm - 2000f) / 5000f)) + .04f + .06f * (1f - gazS);
            faza += fz * jitter / sr;
            if (faza >= 1.0)
            {
                faza -= 1.0;
                jitter = 1f + Szum() * .03f * nier;
                bool wypadniecie = gazS < .15f && rpm < 3200f && rnd.NextDouble() < .05;   // na wolnych czasem nie zapali
                float a = wypadniecie ? .15f : (.55f + .55f * gazS) * (1f + Szum() * nier * .5f);
                envP = a; envN = a * (.55f + .75f * gazS);
            }
            envP *= tauP;
            float tauN = (float)Math.Exp(-1.0 / (sr * (.0035f + .004f * gazS)));
            envN *= tauN;
            // szum spalin (lekko dolnoprzepustowy) — część trafia w rezonanse, część idzie wprost przez górnoprzepustowy (chrypa metanolu)
            lpN += (Szum() - lpN) * aLpN;
            // impuls ciśnienia: wygładzony dwoma filtrami (kształt fali w rurze — dudnienie i harmoniczne zapłonów, bez trzasku)
            lpP1 += (envP - lpP1) * aLpP; lpP2 += (lpP1 - lpP2) * aLpP;
            float pobudzenie = lpP2 * 3.2f + lpN * envN * .05f;
            // formanty równolegle ze zmiennym znakiem: między sąsiednimi rezonansami fazy się nie znoszą (bez „dziury” w paśmie)
            // „ryk”: na gazie mocniej górne rezonanse rury (1,3–1,7 i ~3 kHz), mniej samego dudnienia
            float s = f1.Krok(pobudzenie) * .75f - f2.Krok(pobudzenie) * 1.5f + f3.Krok(pobudzenie) * (1.0f + 1.0f * gazS) - f4.Krok(pobudzenie) * (.35f + .55f * gazS);
            s += lpP2 * (.7f - .35f * gazS);                                                // dudnienie wprost (podstawa i niskie harmoniczne zapłonów)
            float surowy = lpN * envN;
            hpOut = aHp * (hpOut + surowy - hpPrev); hpPrev = surowy;         // górnoprzepustowy ~1,5 kHz
            s += hpOut * (.03f + .05f * gazS);                               // chrypa metanolu
            // napęd łańcucha i rozrząd: cichy wysoki ton z obrotami (słychać przy pełnych obrotach z bliska)
            fazaLanc += rpm / 60f * 3.1f / sr; if (fazaLanc > 1.0) fazaLanc -= 1.0;
            s += (float)Math.Sin(2 * Math.PI * fazaLanc) * .012f * Math.Max(0f, (rpm - 6000f) / 7000f);
            // strzały w wydechu: odpuszczony gaz przy wysokich obrotach (metanol dopala się w tłumiku)
            if (gazS < .12f && rpm > 3600f && rnd.NextDouble() < (rpm - 3600f) / 9000f * 9.0 / sr)
                envPop = .7f + (float)rnd.NextDouble() * .9f;
            if (envPop > 1e-4f)
            {
                envPop *= tauPop;
                float trzask = Szum() * envPop + envPop * .6f;
                s += popF.Krok(trzask) * 1.6f + trzask * .25f;
            }
            // nasycenie: na gazie mocniej przesterowany, „brudny” dźwięk
            // nasycenie niesymetryczne (jak przesterowana rura): parzyste harmoniczne = „ryk”, nie samo „bzyczenie”
            // właściciel 08:31 („takie harczenie delikatne w tle”): przester liczony 4× gęściej i uśredniony — bez odbić częstotliwości
            // (aliasing daje cichy, chropowaty szum między harmonicznymi)
            float naped = 1.5f + 3.2f * gazS, bias = .25f * gazS, y = 0f;
            for (int k = 1; k <= 4; k++)
            {
                float xs = (sPoprz + (s - sPoprz) * (k * .25f)) * naped + bias;
                y += xs / (1f + Math.Abs(xs));
            }
            y = y * .25f - bias / (1f + bias);
            sPoprz = s;
            lpNis += (y - lpNis) * aNis; y -= lpNis * .55f;                // −7 dB poniżej ~220 Hz
            lpW += (y - lpW) * aLpW;
            // filtr DC
            float d = lpW - dcX + .995f * dcY; dcX = lpW; dcY = d;
            float glos = Glosnosc * (.42f + .38f * gazS) * (.75f + .25f * Math.Min(1f, rpm / 11000f));
            float o = d * glos;
            for (int c = 0; c < kanaly; c++) { int j = i * kanaly + c; data[j] = mnoz ? o * data[j] : o; }
        }
    }
}
