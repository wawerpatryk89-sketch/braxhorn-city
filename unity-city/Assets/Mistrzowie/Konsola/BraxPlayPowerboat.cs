using System;

// MIASTO MISTRZÓW - BRAXHORN PLAY: POWERBOAT (owner 05:15 "stwórz te gry pod to"; its card: "Wyścigi motorówek po zatoce
// Braxhorn. Bramki z boi, fale i skocznie, rywale na wodzie, turbo na prostych. Trzy wyścigi do mistrzostwa zatoki.").
// Offshore boats on the bay at sunset: three races (ZATOKA, PORT, LATARNIA - three courses of buoys round the bay), two laps
// each, four boats. Seen from behind the player's boat (the camera turning with it): the water drawn row by row from a
// picture of waves (scrolling, the sun's path glittering on it, the sky in it far off), the city and its red bridge on the
// horizon; the boats built of 3D faces (a deep-V hull, its deck in the team's colours, the canopy, two outboards) that pitch
// up at speed, lean into turns and fly off the ramps; foam and the rooster tail behind them.
// A gas, B brake, X turbo (its bar refills), the cross / stick steers. Each gate: two big buoys - through them, or two
// seconds added. Points 10-6-3-1 for the places; the bay's champion by the points after three races.
public sealed class BraxPlayPowerboat : BraxPlayGra
{
    const float G = 9.81f, Vmax = 30f, TurboV = 37.5f, Przysp = 8f, Deg = (float)(Math.PI / 180.0), CY = 290f;
    const int Okrazen = 2, Wyscigow = 3, NP = 480;
    static uint C(int r, int g, int b, int a = 255) => BraxPlayEkran.C(r, g, b, a);
    static readonly string[] Trasy = { "ZATOKA", "PORT", "LATARNIA" };
    static readonly float[][] Punkty =
    {
        new float[] { 0, -180, 220, -160, 320, -40, 260, 120, 80, 160, -60, 80, -200, 170, -330, 60, -300, -110, -150, -170 },
        new float[] { 0, -200, 260, -200, 340, -60, 200, 40, 320, 160, 120, 220, -80, 120, -260, 200, -360, 40, -240, -140 },
        new float[] { -40, -220, 200, -180, 160, -40, 340, 40, 260, 200, 40, 140, -120, 230, -320, 120, -260, -40, -340, -180 },
    };

    // ---- the course: a closed spline through the buoys' places, sampled (its length, heading and left normal at each)
    readonly float[] tX = new float[NP], tZ = new float[NP], tS = new float[NP + 1], tNx = new float[NP], tNz = new float[NP]; float dlugosc;
    void Trasa(int nr)
    {
        var p = Punkty[nr]; int n = p.Length / 2, k = 0, per = NP / n;
        for (int i = 0; i < n; i++)
        {
            int a = (i - 1 + n) % n, b = i, c = (i + 1) % n, d = (i + 2) % n;
            for (int q = 0; q < per; q++, k++)
            {
                float t = q / (float)per, t2 = t * t, t3 = t2 * t;
                tX[k] = .5f * (2 * p[2 * b] + (-p[2 * a] + p[2 * c]) * t + (2 * p[2 * a] - 5 * p[2 * b] + 4 * p[2 * c] - p[2 * d]) * t2 + (-p[2 * a] + 3 * p[2 * b] - 3 * p[2 * c] + p[2 * d]) * t3);
                tZ[k] = .5f * (2 * p[2 * b + 1] + (-p[2 * a + 1] + p[2 * c + 1]) * t + (2 * p[2 * a + 1] - 5 * p[2 * b + 1] + 4 * p[2 * c + 1] - p[2 * d + 1]) * t2 + (-p[2 * a + 1] + 3 * p[2 * b + 1] - 3 * p[2 * c + 1] + p[2 * d + 1]) * t3);
            }
        }
        tS[0] = 0f;
        for (int i = 0; i < NP; i++)
        {
            int nx = (i + 1) % NP; float dx = tX[nx] - tX[i], dz = tZ[nx] - tZ[i], l = (float)Math.Sqrt(dx * dx + dz * dz);
            tS[i + 1] = tS[i] + l; tNx[i] = -dz / l; tNz[i] = dx / l;
        }
        dlugosc = tS[NP];
        // the gates (every twelfth of a lap, the start's own skipped), the ramps (three), the side markers
        nBramek = 0;
        for (int g = 1; g < 12; g++) { bS[nBramek] = dlugosc * g / 12f; bOff[nBramek] = Los(-4f, 4f); nBramek++; }
        float[] fr = { .2f + Los(0f, .03f), .5f + Los(0f, .03f), .79f + Los(0f, .03f) };
        for (int r = 0; r < 3; r++) { sS[r] = dlugosc * fr[r] + dlugosc / 24f; sOff[r] = Los(-5f, 5f); }
    }
    int Indeks(float s) { s %= dlugosc; if (s < 0f) s += dlugosc; int lo = 0, hi = NP; while (hi - lo > 1) { int m = (lo + hi) / 2; if (tS[m] <= s) lo = m; else hi = m; } return lo; }
    void Na(float s, float off, out float x, out float z, out float kat)
    {
        s %= dlugosc; if (s < 0f) s += dlugosc;
        int i = Indeks(s), n = (i + 1) % NP; float t = (s - tS[i]) / Math.Max(.01f, tS[i + 1] - tS[i]);
        x = tX[i] + (tX[n] - tX[i]) * t + tNx[i] * off; z = tZ[i] + (tZ[n] - tZ[i]) * t + tNz[i] * off;
        kat = (float)Math.Atan2(tZ[n] - tZ[i], tX[n] - tX[i]);
    }
    readonly float[] bS = new float[12], bOff = new float[12], sS = new float[3], sOff = new float[3]; int nBramek;
    float bramkaBlysk, bramkaZla; int bramkaOst = -1;

    // ---- the boats
    sealed class Lodz
    {
        public string imie; public bool gracz; public uint kad, pok, pas;
        public float x, z, kat, v, vb, y, vy, pochyl, przechyl, gaz, skret, turbo = 50f, turboT, kilw, s, sLok;
        public int idx, okr, nastBramka, ominiete, skoki, miejsce, punkty, wygrane, pozycja; public int[] pkt = { -1, -1, -1 };
        public bool skonczyl; public float meta, kara, tempo, linia, najWyscig;
    }
    readonly Lodz[] b = new Lodz[4];
    readonly int[] kolejnosc = { 0, 1, 2, 3 }, tabela = { 0, 1, 2, 3 };

    enum Faza { Karta, Odliczanie, Wyscig, PoWyscigu, Mistrzostwa }
    Faza faza; float fazaT, czasAnim, wyscigT; int wyscig, naMecie, skokiRazem, mistrzMiejsce; float pierwszaMeta = -1f;
    string komunikat = ""; float komunikatDo; uint komunikatBarwa = 0xFFFFFFFFu;
    void Komunikat(string s, float t, uint c = 0xFFFFFFFFu) { komunikat = s; komunikatDo = czasAnim + t; komunikatBarwa = c; }

    public override void Zacznij()
    {
        Ziarno(777u + (uint)trudnosc * 13u);
        float t = new[] { .9f, .955f, .995f }[trudnosc];
        b[0] = new Lodz { imie = "TY", gracz = true, kad = C(22, 22, 26), pok = C(240, 240, 240), pas = C(240, 184, 40), tempo = 1f, linia = 0f };
        b[1] = new Lodz { imie = "MARLIN", kad = C(200, 30, 40), pok = C(245, 245, 245), pas = C(22, 22, 26), tempo = t, linia = -4.5f };
        b[2] = new Lodz { imie = "REKIN", kad = C(30, 70, 190), pok = C(240, 240, 244), pas = C(240, 240, 244), tempo = t + .01f, linia = 1.5f };
        b[3] = new Lodz { imie = "BARRAKUDA", kad = C(240, 240, 240), pok = C(20, 140, 150), pas = C(255, 120, 30), tempo = t - .01f, linia = 6.5f };
        Fale(); Panorama();
        wyscig = 0; NowyWyscig(); Kolejnosc();
        Kamera(0f, true);
        dzwiek.Muzyka(BraxPlayDzwiek.MuzykaWoda, .3f);
    }
    void NowyWyscig()
    {
        Trasa(wyscig);
        for (int i = 0; i < 4; i++)
        {
            var l = b[i]; float x, z, kat; Na(-14f, -9f + i * 6f, out x, out z, out kat);
            l.x = x; l.z = z; l.kat = kat; l.v = 0f; l.vb = 0f; l.y = 0f; l.vy = 0f; l.turbo = 50f; l.turboT = 0f; l.s = -14f; l.sLok = dlugosc - 14f; l.idx = Indeks(l.sLok);
            l.okr = -1; l.nastBramka = 0; l.ominiete = 0; l.skonczyl = false; l.meta = 0f; l.kara = 0f; l.miejsce = 0; l.pochyl = 0f; l.przechyl = 0f;
        }
        faza = Faza.Karta; fazaT = 0f; wyscigT = 0f; naMecie = 0; pierwszaMeta = -1f; czN = 0; Kolejnosc();
    }

    // ================================================================ the steps
    public override void Krok(float dt, BraxPlayWejscie w)
    {
        fazaT += dt; czasAnim += dt;
        switch (faza)
        {
            case Faza.Karta:
                Dzwieki();
                if (fazaT > .6f && (w.Wcisnal(BraxPlayWejscie.A) || (sys.demo && fazaT > 2.6f))) { faza = Faza.Odliczanie; fazaT = 0f; dzwiek.Graj(BraxPlayDzwiek.UiOk, .7f); }
                break;
            case Faza.Odliczanie:
                Dzwieki();
                if ((int)(fazaT) != (int)(fazaT - dt) && fazaT < 3.5f) dzwiek.Graj(BraxPlayDzwiek.Odliczanie, .8f);
                if (fazaT >= 3f) { faza = Faza.Wyscig; fazaT = 0f; wyscigT = 0f; dzwiek.Graj(BraxPlayDzwiek.OdliczanieStart, .9f); sys.Wibruj(.15f); Komunikat("START!", 1f, C(90, 230, 110)); }
                break;
            case Faza.Wyscig: Plyn(dt, w); break;
            case Faza.PoWyscigu:
                Plyn(dt, w);
                if (fazaT > 1f && (w.Wcisnal(BraxPlayWejscie.A) || (sys.demo && fazaT > 3.4f)))
                {
                    dzwiek.Graj(BraxPlayDzwiek.UiOk, .7f);
                    if (wyscig < Wyscigow - 1) { wyscig++; NowyWyscig(); } else { faza = Faza.Mistrzostwa; fazaT = 0f; KoniecMistrzostw(); }
                }
                break;
            case Faza.Mistrzostwa:
                Dzwieki();
                if (fazaT > 1.2f && (w.Wcisnal(BraxPlayWejscie.A) || (sys.demo && fazaT > 3.6f))) Koniec = true;
                break;
        }
        bramkaBlysk = Math.Max(0f, bramkaBlysk - dt);
        Czastki(dt);
        Kamera(dt, false);
    }

    void Plyn(float dt, BraxPlayWejscie w)
    {
        wyscigT += dt;
        for (int i = 0; i < 4; i++)
        {
            var l = b[i]; float gaz, skret; bool ham, turbo;
            if (l.skonczyl || faza != Faza.Wyscig) { gaz = .35f; ham = false; turbo = false; float c = Cel(l, 30f, l.linia); skret = Ogr(c * 2f, -1f, 1f); }
            else if (l.gracz && !sys.demo) { gaz = w.Trzyma(BraxPlayWejscie.A) ? 1f : 0f; ham = w.Trzyma(BraxPlayWejscie.B); skret = w.Skret; turbo = w.Wcisnal(BraxPlayWejscie.X); }
            else SI(l, out gaz, out skret, out ham, out turbo);
            l.gaz += (gaz - l.gaz) * Math.Min(1f, dt * 8f); l.skret += (skret - l.skret) * Math.Min(1f, dt * 9f);
            if (turbo && l.turbo >= 30f && l.turboT <= 0f) { l.turbo -= 30f; l.turboT = 2.4f; if (l.gracz) { dzwiek.Graj(BraxPlayDzwiek.Nitro, .8f); sys.Wibruj(.15f); } }
            Fizyka(l, ham, dt);
        }
        Zderzenia();
        Kolejnosc();
        Dzwieki();
        if (faza == Faza.Wyscig)
        {
            bool wszyscy = true; foreach (var l in b) if (!l.skonczyl) wszyscy = false;
            if ((b[0].skonczyl && (wszyscy || wyscigT - b[0].meta > 6f)) || (!b[0].skonczyl && pierwszaMeta >= 0f && wyscigT - pierwszaMeta > 30f)) KoniecWyscigu();
        }
    }
    /// <summary>The angle to turn by to the course's point `przod` metres on, `off` to the side (-pi..pi).</summary>
    float Cel(Lodz l, float przod, float off)
    {
        float x, z, k; Na(l.sLok + przod, off, out x, out z, out k);
        float a = (float)Math.Atan2(z - l.z, x - l.x) - l.kat;
        while (a > Math.PI) a -= 6.2832f; while (a < -Math.PI) a += 6.2832f;
        return a;
    }
    void SI(Lodz l, out float gaz, out float skret, out bool ham, out bool turbo)
    {
        float off = l.linia;
        // the next gate or ramp: through its middle
        for (int g = 0; g < nBramek; g++) { float d = bS[g] - l.sLok; if (d > 0f && d < 45f) off = bOff[g] + l.linia * .3f; }
        foreach (var o in b) { if (o == l) continue; float dx = o.x - l.x, dz = o.z - l.z; float przed = dx * (float)Math.Cos(l.kat) + dz * (float)Math.Sin(l.kat); if (przed > 0f && przed < 14f && Math.Abs(-dx * (float)Math.Sin(l.kat) + dz * (float)Math.Cos(l.kat)) < 3.5f) off += o == b[0] ? 4f : 3f; }
        float a = Cel(l, 26f + l.v * .5f, off), dalej = Cel(l, 60f, off);
        skret = Ogr(a * 2.4f, -1f, 1f);
        gaz = Math.Abs(dalej) > .7f && l.v > 22f ? .55f : 1f;
        ham = false;
        turbo = Math.Abs(dalej) < .12f && l.turbo > 55f && Los() < .02f;
        if (wyscigT < .25f + (l.gracz ? .1f : .15f * (2 - trudnosc))) gaz = 0f;
    }

    void Fizyka(Lodz l, bool ham, float dt)
    {
        l.turboT = Math.Max(0f, l.turboT - dt);
        l.turbo = Math.Min(100f, l.turbo + dt * (l.v > 18f ? 5.5f : 2f));
        float off = Odsuniecie(l);
        float vmax = (l.turboT > 0f ? TurboV : Vmax) * (l.gracz && !sys.demo ? 1f : l.tempo) * (Math.Abs(off) > 40f ? .55f : 1f);
        bool woda = l.y <= .02f;
        float acc = woda ? l.gaz * Przysp * (1f - l.v / vmax) - (1f - l.gaz) * (1.2f + .012f * l.v * l.v * .1f) - (ham ? 9f : 0f) - (l.v > vmax ? (l.v - vmax) * 1.5f : 0f) : -.4f;
        l.v = Math.Max(0f, l.v + acc * dt);
        if (woda)
        {
            float skr = l.skret * 1.05f * Ogr(l.v / 11f, .25f, 1f) * (l.v > 26f ? .85f : 1f);
            l.kat += skr * dt;
            l.vb += -l.skret * l.v * .32f * dt;                       // the stern slides out in a turn
            l.vb *= (float)Math.Exp(-2.4f * dt);
        }
        float fx = (float)Math.Cos(l.kat), fz = (float)Math.Sin(l.kat);
        l.x += (fx * l.v - fz * l.vb) * dt; l.z += (fz * l.v + fx * l.vb) * dt;
        // in the air
        if (!woda || l.vy > 0f)
        {
            l.y += l.vy * dt; l.vy -= G * dt;
            if (l.y <= 0f)
            {
                l.y = 0f; float uderz = -l.vy; l.vy = 0f; l.v *= .9f;
                for (int k = 0; k < 26; k++) Czastka(l.x + Los(-2f, 2f), .2f, l.z + Los(-2f, 2f), Los(-3f, 3f) + fx * l.v * .3f, Los(2f, 3f + uderz * .5f), Los(-3f, 3f) + fz * l.v * .3f, Los(.1f, .3f), 0, Los(.7f, 1.2f));
                if (l.gracz) { dzwiek.Graj(BraxPlayDzwiek.Plusk, .8f); sys.Wibruj(.2f); }
            }
        }
        // the ramps
        for (int r = 0; r < 3; r++)
        {
            float d = Przod(sS[r], l.sLok);
            if (d > -2f && d < 0f && woda && l.v > 12f)
            {
                float rx, rz, rk; Na(sS[r], sOff[r], out rx, out rz, out rk);
                float bok = -(l.x - rx) * (float)Math.Sin(rk) + (l.z - rz) * (float)Math.Cos(rk);
                if (Math.Abs(bok) < 3.2f) { l.vy = l.v * .3f; l.y = .05f; l.skoki++; if (l.gracz) { skokiRazem++; if (skokiRazem >= 10) sys.Osiagniecie(3, 2); Komunikat("SKOK!", 1f, C(120, 220, 255)); dzwiek.Graj(BraxPlayDzwiek.Start, .6f, 1.2f); } }
            }
        }
        float celP = woda ? 2.5f + l.v / Vmax * 4f + (l.turboT > 0f ? 2f : 0f) - l.gaz * 1.5f + (float)Math.Sin(czasAnim * 2.3f + l.x * .1f) * 1.2f : Ogr(l.vy * 2.5f, -14f, 14f);
        l.pochyl += (celP - l.pochyl) * Math.Min(1f, dt * 4f);
        l.przechyl += ((woda ? l.skret * 11f * Ogr(l.v / 15f, 0f, 1f) : 0f) + (float)Math.Sin(czasAnim * 1.7f + l.z * .1f) * 1.5f - l.przechyl) * Math.Min(1f, dt * 4f);
        // where it is on the course
        int best = l.idx; float bd = 1e9f;
        for (int k = -12; k <= 24; k++) { int i = (l.idx + k + NP) % NP; float dx = tX[i] - l.x, dz = tZ[i] - l.z, d = dx * dx + dz * dz; if (d < bd) { bd = d; best = i; } }
        float sNowe = tS[best];
        if (best < l.idx - NP / 2) { l.okr++; Okrazenie(l); }
        else if (best > l.idx + NP / 2) l.okr--;
        l.idx = best; l.sLok = sNowe; l.s = l.okr * dlugosc + sNowe;
        // the gates
        if (!l.skonczyl && l.nastBramka < nBramek && l.okr >= 0)
        {
            float d = Przod(bS[l.nastBramka], l.sLok);
            if (d < 0f && d > -30f)
            {
                float gx, gz, gk; Na(bS[l.nastBramka], bOff[l.nastBramka], out gx, out gz, out gk);
                float bok = -(l.x - gx) * (float)Math.Sin(gk) + (l.z - gz) * (float)Math.Cos(gk);
                if (Math.Abs(bok) <= 8f) { if (l.gracz) { bramkaBlysk = .5f; bramkaZla = 0f; bramkaOst = l.nastBramka; dzwiek.Graj(BraxPlayDzwiek.Punkt, .45f, 1.4f); } }
                else { l.ominiete++; l.kara += 2f; if (l.gracz) { bramkaBlysk = .8f; bramkaZla = 1f; bramkaOst = l.nastBramka; Komunikat("OMINIĘTA BRAMKA  +2 S", 1.6f, C(255, 100, 80)); dzwiek.Graj(BraxPlayDzwiek.Porazka, .5f); } }
                l.nastBramka++;
            }
        }
        // the wake: foam on the water, the rooster tail from the props
        if (woda && l.v > 4f)
        {
            l.kilw += dt * (10f + l.v * 1.2f);
            float sx = l.x - fx * 4.6f, sz = l.z - fz * 4.6f;
            while (l.kilw >= 1f)
            {
                l.kilw -= 1f;
                float bok = Los() < .5f ? -1f : 1f;
                Czastka(sx - fz * bok * 1.1f, .05f, sz + fx * bok * 1.1f, -fz * bok * Los(1f, 2.5f), 0f, fx * bok * Los(1f, 2.5f), Los(.5f, .9f), 1, Los(1.6f, 2.6f));
                if (l.gaz > .5f && Los() < .6f) Czastka(sx, .4f, sz, -fx * Los(2f, 6f) + Los(-1f, 1f), Los(3f, 6.5f) * (.5f + l.v / Vmax), -fz * Los(2f, 6f) + Los(-1f, 1f), Los(.08f, .2f), 0, Los(.5f, .9f));
            }
        }
    }
    float Odsuniecie(Lodz l) => (l.x - tX[l.idx]) * tNx[l.idx] + (l.z - tZ[l.idx]) * tNz[l.idx];
    float Przod(float sCel, float sTeraz) { float d = sTeraz - sCel; if (d > dlugosc * .5f) d -= dlugosc; if (d < -dlugosc * .5f) d += dlugosc; return -d; }

    void Okrazenie(Lodz l)
    {
        if (l.okr <= 0 || l.skonczyl) return;      // -1 to 0: the start line crossed, the first lap begins
        if (l.gracz && l.okr == Okrazen - 1) Komunikat("OSTATNIE OKRĄŻENIE", 1.6f, C(255, 210, 70));
        l.nastBramka = 0;
        if (l.okr >= Okrazen)
        {
            l.skonczyl = true; l.meta = wyscigT; l.miejsce = ++naMecie; if (pierwszaMeta < 0f) pierwszaMeta = wyscigT;
            if (l.gracz) { dzwiek.Graj(BraxPlayDzwiek.Meta, .7f); Komunikat("META!", 2f, C(255, 210, 70)); sys.Wibruj(.25f); }
        }
    }
    void Zderzenia()
    {
        for (int i = 0; i < 4; i++)
            for (int k = i + 1; k < 4; k++)
            {
                var a = b[i]; var c = b[k]; float dx = c.x - a.x, dz = c.z - a.z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d > 3.4f || d < .01f || Math.Abs(a.y - c.y) > 1.2f) continue;
                float p = (3.4f - d) * .5f / d; a.x -= dx * p; a.z -= dz * p; c.x += dx * p; c.z += dz * p;
                // the side touch: pushed apart; a hit (one closing on the other) costs speed, once
                float zbl = ((c.x - a.x) * ((float)Math.Cos(a.kat) * a.v - (float)Math.Cos(c.kat) * c.v) + (c.z - a.z) * ((float)Math.Sin(a.kat) * a.v - (float)Math.Sin(c.kat) * c.v)) / d;
                if (zbl > 1.5f) { a.v *= .93f; c.v *= .97f; if (a.gracz || c.gracz) { dzwiek.Graj(BraxPlayDzwiek.Kolizja, .5f, 1.2f); sys.Wibruj(.12f); } }
            }
    }
    void Kolejnosc()
    {
        for (int i = 1; i < 4; i++)
        {
            int k = kolejnosc[i], m = i - 1;
            while (m >= 0 && Przed(b[k], b[kolejnosc[m]])) { kolejnosc[m + 1] = kolejnosc[m]; m--; }
            kolejnosc[m + 1] = k;
        }
        for (int i = 0; i < 4; i++) b[kolejnosc[i]].pozycja = i + 1;
    }
    static bool Przed(Lodz a, Lodz c)
    {
        if (a.skonczyl != c.skonczyl) return a.skonczyl;
        if (a.skonczyl) return a.meta + a.kara < c.meta + c.kara;
        return a.s > c.s;
    }
    void KoniecWyscigu()
    {
        Kolejnosc();
        int[] pk = { 10, 6, 3, 1 };
        for (int m = 0; m < 4; m++)
        {
            var l = b[kolejnosc[m]]; int p = l.skonczyl ? pk[m] : 0; l.pkt[wyscig] = p; l.punkty += p; l.miejsce = m + 1;
            if (m == 0 && l.skonczyl) l.wygrane++;
            if (l.skonczyl && (l.najWyscig <= 0f || l.meta + l.kara < l.najWyscig)) l.najWyscig = l.meta + l.kara;
        }
        var g = b[0];
        if (g.miejsce == 1 && g.skonczyl) sys.Osiagniecie(3, 0);
        if (g.skonczyl && g.ominiete == 0) sys.Osiagniecie(3, 3);
        faza = Faza.PoWyscigu; fazaT = 0f;
    }
    void KoniecMistrzostw()
    {
        for (int i = 0; i < 4; i++) tabela[i] = i;
        for (int i = 1; i < 4; i++) { int k = tabela[i], m = i - 1; while (m >= 0 && Lepszy(b[k], b[tabela[m]])) { tabela[m + 1] = tabela[m]; m--; } tabela[m + 1] = k; }
        for (int i = 0; i < 4; i++) if (tabela[i] == 0) mistrzMiejsce = i + 1;
        var g = b[0];
        Medal = mistrzMiejsce == 1 ? 3 : mistrzMiejsce == 2 ? 2 : mistrzMiejsce == 3 ? 1 : 0; Wygrana = Medal > 0;
        Wynik = g.punkty * 400 + g.wygrane * 500 + (4 - mistrzMiejsce) * 600 + skokiRazem * 40 + (g.najWyscig > 0f ? (int)Math.Max(0f, (200f - g.najWyscig) * 20f) : 0);
        Opis = mistrzMiejsce + ". MIEJSCE  •  " + g.punkty + " PKT  •  SKOKI " + skokiRazem;
        if (g.najWyscig > 0f) sys.CzasNajlepszy(3, g.najWyscig);
        sys.Etap(3, g.wygrane);
        if (mistrzMiejsce == 1) sys.Osiagniecie(3, 1);
    }
    static bool Lepszy(Lodz a, Lodz c) => a.punkty != c.punkty ? a.punkty > c.punkty : a.wygrane > c.wygrane;

    void Dzwieki()
    {
        var g = b[0]; bool jazda = faza == Faza.Wyscig || faza == Faza.PoWyscigu;
        float obr = jazda ? .5f + g.v / Vmax * .95f + (g.turboT > 0f ? .2f : 0f) + (g.y > .3f ? .25f : 0f) : faza == Faza.Odliczanie ? .55f + .25f * Math.Max(0f, (float)Math.Sin(czasAnim * 4f)) : .45f;
        dzwiek.Petla(BraxPlayDzwiek.PetlaSilnik, jazda || faza == Faza.Odliczanie ? .5f : .2f, obr);
        float najb = 1e9f; for (int i = 1; i < 4; i++) { float dx = b[i].x - g.x, dz = b[i].z - g.z; najb = Math.Min(najb, (float)Math.Sqrt(dx * dx + dz * dz)); }
        dzwiek.Petla(BraxPlayDzwiek.PetlaSilnik2, jazda ? Ogr(.4f - najb / 150f, .06f, .4f) : .1f, .7f);
        dzwiek.Petla(BraxPlayDzwiek.PetlaWoda, .25f + Ogr(g.v / Vmax, 0f, 1f) * .35f, .8f + g.v / Vmax * .5f);
    }

    // ================================================================ spray and foam
    const int MaxCz = 900;
    readonly float[] czX = new float[MaxCz], czY = new float[MaxCz], czZ = new float[MaxCz], czVX = new float[MaxCz], czVY = new float[MaxCz], czVZ = new float[MaxCz];
    readonly float[] czZycie = new float[MaxCz], czMax = new float[MaxCz], czR = new float[MaxCz]; readonly byte[] czTyp = new byte[MaxCz]; int czN;
    void Czastka(float x, float y, float z, float vx, float vy, float vz, float r, int typ, float zycie)
    {
        if (czN >= MaxCz) return; int i = czN++;
        czX[i] = x; czY[i] = y; czZ[i] = z; czVX[i] = vx; czVY[i] = vy; czVZ[i] = vz; czR[i] = r; czTyp[i] = (byte)typ; czZycie[i] = czMax[i] = zycie;
    }
    void Czastki(float dt)
    {
        for (int i = 0; i < czN; i++)
        {
            czZycie[i] -= dt;
            if (czTyp[i] == 0) { czVY[i] -= G * dt; czX[i] += czVX[i] * dt; czY[i] += czVY[i] * dt; czZ[i] += czVZ[i] * dt; if (czY[i] < 0f) czZycie[i] = 0f; }
            else { float k = 1f - 1.5f * dt; czVX[i] *= k; czVZ[i] *= k; czX[i] += czVX[i] * dt; czZ[i] += czVZ[i] * dt; czR[i] += dt * .8f; }
            if (czZycie[i] <= 0f)
            {
                int o = --czN;
                czX[i] = czX[o]; czY[i] = czY[o]; czZ[i] = czZ[o]; czVX[i] = czVX[o]; czVY[i] = czVY[o]; czVZ[i] = czVZ[o];
                czZycie[i] = czZycie[o]; czMax[i] = czMax[o]; czR[i] = czR[o]; czTyp[i] = czTyp[o]; i--;
            }
        }
    }

    // ================================================================ the water's picture (tiling waves) and the horizon's
    const int FT = 512;
    readonly byte[][] fala = { new byte[FT * FT], new byte[FT / 2 * FT / 2], new byte[FT / 4 * FT / 4] };
    static float H(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFF) / 65535f; } }
    void Fale()
    {
        var h = new float[FT * FT];
        for (int v = 0; v < FT; v++)
            for (int u = 0; u < FT; u++)
            {
                float a = u * 6.2832f / FT, c = v * 6.2832f / FT;
                h[v * FT + u] = (float)(Math.Sin(a * 3 + c * 2) * .5 + Math.Sin(a * 7 - c * 5 + 1.3) * .3 + Math.Sin(-a * 11 + c * 13 + .7) * .16 + Math.Sin(a * 23 + c * 19 + 2.1) * .08) + (H(u, v) - .5f) * .12f;
            }
        for (int v = 0; v < FT; v++)
            for (int u = 0; u < FT; u++)
            {
                float gu = h[v * FT + (u + 1) % FT] - h[v * FT + (u + FT - 1) % FT], gv = h[((v + 1) % FT) * FT + u] - h[((v + FT - 1) % FT) * FT + u];
                float s = 128f + gu * 210f - gv * 260f; if (h[v * FT + u] > .78f) s += 50f;
                fala[0][v * FT + u] = (byte)Ogr(s, 0f, 255f);
            }
        for (int m = 1; m < 3; m++)
        {
            int n = FT >> m, n2 = n * 2; var a = fala[m - 1]; var c = fala[m];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) c[y * n + x] = (byte)((a[2 * y * n2 + 2 * x] + a[2 * y * n2 + 2 * x + 1] + a[(2 * y + 1) * n2 + 2 * x] + a[(2 * y + 1) * n2 + 2 * x + 1]) >> 2);
        }
    }
    BraxPlayObraz panorama;
    void Panorama()
    {
        var e = ekran; e.BezKlipu(); e.ox = e.oy = 0f;
        for (int i = 0; i < 960 * 170; i++) e.px[i] = 0;
        // the far hills, the city's towers lit by the sunset, the red bridge, the lighthouse's headland
        for (int x = 0; x < 960; x += 2) { float hh = 26f + 14f * (float)Math.Sin(x * .011f) + 8f * (float)Math.Sin(x * .037f + 1f); e.Prost(x, 170 - hh, 2, hh, C(58, 52, 86)); }
        float bx = 40f;
        while (bx < 560f)
        {
            float w = Los(14f, 34f), hh = Los(30f, 120f);
            e.Prost(bx, 170 - hh, w, hh, C(44, 40, 70));
            e.Prost(bx + w - 3, 170 - hh, 3, hh, C(150, 90, 90, 120));
            for (float wy = 170 - hh + 5; wy < 166; wy += 6) for (float wx = bx + 3; wx < bx + w - 4; wx += 5) if (Los() < .22f) e.Prost(wx, wy, 2, 3, C(255, 200, 120, 190));
            bx += w + Los(1f, 7f);
        }
        for (int k = 0; k < 2; k++) { float mx = 640 + k * 190; e.Prost(mx, 50, 7, 120, C(170, 36, 40)); e.Prost(mx - 4, 60, 15, 4, C(170, 36, 40)); }
        for (int s = 0; s <= 24; s++) { float t = s / 24f, x = 640 + t * 190; float y = 54 + (float)Math.Sin(t * Math.PI) * 60f; e.Linia(x + 3, y, x + 3, 132, 1f, C(170, 36, 40, 170)); }
        e.Linia(600, 132, 880, 132, 4f, C(140, 30, 34));
        for (int s = 0; s < 24; s++) { float t0 = s / 24f, t1 = (s + 1) / 24f; e.Linia(643 + t0 * 190, 54 + (float)Math.Sin(t0 * Math.PI) * 60f, 643 + t1 * 190, 54 + (float)Math.Sin(t1 * Math.PI) * 60f, 2f, C(190, 40, 44)); }
        e.Prost(910, 100, 8, 70, C(236, 236, 236)); e.Prost(910, 116, 8, 10, C(200, 30, 36)); e.Prost(910, 140, 8, 10, C(200, 30, 36)); e.Kolo(914, 98, 4f, C(255, 240, 180));
        panorama = new BraxPlayObraz(960, 170);
        Array.Copy(e.px, panorama.p, 960 * 170);
        e.Czysc(0xFF000000u);
    }

    // ================================================================ the camera: behind the boat, turning with it
    float camKat, camX, camZ, camY, camF = 760f, camP = 10.5f;
    float kx, ky, kz, hx, hz, cp, sp, Fk;
    void Kamera(float dt, bool od)
    {
        var g = b[0]; float celKat, dyst, wys, f = 760f, p = 10.5f;
        if (faza == Faza.Karta || faza == Faza.Mistrzostwa) { celKat = g.kat + 2.4f + czasAnim * .18f; dyst = 20f; wys = 7f; f = 700f; p = 12f; }
        else if (faza == Faza.PoWyscigu) { celKat = g.kat + .9f; dyst = 17f; wys = 6f; }
        else { celKat = g.kat; dyst = 13f; wys = 5.2f; }
        float d = celKat - camKat; while (d > Math.PI) d -= 6.2832f; while (d < -Math.PI) d += 6.2832f;
        float k = od ? 1f : Math.Min(1f, dt * (faza == Faza.Wyscig ? 3.2f : 1.6f));
        camKat += d * k;
        float tx = g.x - (float)Math.Cos(camKat) * dyst, tz = g.z - (float)Math.Sin(camKat) * dyst, ty = wys + g.y * .6f;
        float k2 = od ? 1f : Math.Min(1f, dt * 6f);
        camX += (tx - camX) * k2; camZ += (tz - camZ) * k2; camY += (ty - camY) * k2;
        camF += (f - camF) * (od ? 1f : Math.Min(1f, dt * 2f)); camP += (p - camP) * (od ? 1f : Math.Min(1f, dt * 2f));
    }
    void UstawKamere()
    {
        kx = camX; ky = camY; kz = camZ; hx = (float)Math.Cos(camKat); hz = (float)Math.Sin(camKat);
        float pr = camP * Deg; cp = (float)Math.Cos(pr); sp = (float)Math.Sin(pr); Fk = camF;
    }
    // forward = (hx cp, -sp, hz cp), up = (hx sp, cp, hz sp), right = (hz, 0, -hx)
    bool Rzut(float x, float y, float z, out float sx, out float sy, out float d)
    {
        float dx = x - kx, dy = y - ky, dz = z - kz;
        float xc = dx * hz - dz * hx, yc = (dx * hx + dz * hz) * sp + dy * cp, zc = (dx * hx + dz * hz) * cp - dy * sp;
        d = zc; if (zc < .3f) { sx = sy = 0f; return false; }
        sx = 480f + Fk * xc / zc; sy = CY - Fk * yc / zc; return true;
    }

    // ================================================================ drawing
    public override void Rysuj(BraxPlayEkran e)
    {
        e.BezKlipu(); e.ox = e.oy = 0f;
        UstawKamere();
        Niebo(e);
        Woda(e);
        Obiekty(e);
        switch (faza)
        {
            case Faza.Karta: KartaWyscigu(e); break;
            case Faza.Odliczanie: Hud(e); Swiatla(e); break;
            case Faza.Wyscig: Hud(e); break;
            case Faza.PoWyscigu: Hud(e); WynikWyscigu(e); break;
            case Faza.Mistrzostwa: Klasyfikacja(e); break;
        }
    }
    float Horyzont => CY - Fk * (float)Math.Tan(camP * Deg);
    static readonly float SlX = .35f, SlZ = .94f;          // the sun's way (low over the bay, beyond the city)
    void Niebo(BraxPlayEkran e)
    {
        float hz_ = Horyzont;
        e.GradientV(0, 0, 960, hz_ * .55f, C(40, 46, 104), C(140, 90, 130));
        e.GradientV(0, hz_ * .55f, 960, hz_ * .45f + 2f, C(140, 90, 130), C(255, 160, 96));
        // the sun: its place by the camera's turn
        float ks = (float)Math.Atan2(SlZ, SlX), kc = (float)Math.Atan2(hz, hx), da = ks - kc; while (da > Math.PI) da -= 6.2832f; while (da < -Math.PI) da += 6.2832f;
        slonceX = 480f + Fk * (float)Math.Tan(da);
        if (Math.Abs(da) < 1.2f) { e.Blask(slonceX, hz_ - 24f, 140f, C(255, 170, 90, 110)); e.Blask(slonceX, hz_ - 24f, 40f, C(255, 236, 190, 230)); e.Kolo(slonceX, hz_ - 24f, 17f, C(255, 246, 220)); }
        // the city round the horizon (two around a full turn)
        float tile = (float)Math.PI * Fk, sc = tile / 960f / 1.6f, ph = panorama.h * sc, off = (-kc * Fk) % tile; if (off > 0f) off -= tile;
        for (float x = off; x < 960f; x += tile) e.ObrazSkala(panorama, 0, 0, 960, panorama.h, x, hz_ - ph + 1f, tile * .62f, ph);
    }
    float slonceX;
    void Woda(BraxPlayEkran e)
    {
        var px = e.px; const int W = BraxPlayEkran.W;
        float hz_ = Horyzont; int y0 = Math.Max(0, (int)Math.Floor(hz_));
        float t = czasAnim;
        for (int y = y0; y < BraxPlayEkran.H; y++)
        {
            float bq = (CY - (y + .5f)) / Fk, dyr = -sp + bq * cp;
            if (dyr > -.0008f) continue;
            float lam = -ky / dyr, q = cp + bq * sp;
            float x0 = kx + lam * hx * q, z0 = kz + lam * hz * q, krok = lam / Fk;
            // the row's colour: the sky in it far off, the deep blue near; the sun's path
            float far = Ogr(1f - (-dyr) * 9f, 0f, 1f); far *= far;
            int br = (int)(18 + 200 * far), bg = (int)(58 + 92 * far), bb = (int)(92 + 20 * far);
            float tex = 3.2f, kr = krok * tex; int lvl = kr > 2f ? 2 : kr > 1f ? 1 : 0, n = FT >> lvl, msk = n - 1; float sc = tex / (1 << lvl);
            bool blisko = lvl == 0 && kr < .9f;
            var f = fala[lvl];
            float u = (x0 + (.5f - 480f) * krok * hz) * sc + t * 2.2f / (1 << lvl), v = (z0 - (.5f - 480f) * krok * hx) * sc + t * 1.3f / (1 << lvl);
            float du = krok * hz * sc, dv = -krok * hx * sc;
            float szer = 40f + 400f * far, sila = 60f + 160f * far;
            int i = y * W;
            for (int x = 0; x < W; x++, i++, u += du, v += dv)
            {
                int s;
                if (blisko)
                {
                    float uu = u + 65536f, vv = v + 65536f; int iu = (int)uu, iv = (int)vv; float fu = uu - iu, fv = vv - iv;
                    int r0 = (iv & msk) * n, r1 = ((iv + 1) & msk) * n, c0 = iu & msk, c1 = (iu + 1) & msk;
                    int a = f[r0 + c0], b_ = f[r0 + c1], c = f[r1 + c0], d = f[r1 + c1];
                    s = (int)(a + (b_ - a) * fu + (c - a) * fv + (a - b_ - c + d) * fu * fv);
                }
                else s = f[(((int)(v + 65536f)) & msk) * n + (((int)(u + 65536f)) & msk)];
                int r = br * (180 + s) >> 8, g = bg * (180 + s) >> 8, bl = bb * (180 + s) >> 8;
                float dsx = Math.Abs(x - slonceX);
                if (dsx < szer && s > 150) { float k = (1f - dsx / szer) * (s - 150) / 105f * sila; r += (int)k; g += (int)(k * .78f); bl += (int)(k * .5f); }
                px[i] = (uint)(Math.Min(255, r) | Math.Min(255, g) << 8 | Math.Min(255, bl) << 16) | 0xFF000000u;
            }
        }
    }

    // ---- everything standing on the water, by depth: boats, buoys (gates, markers), ramps, the start gate, spray
    readonly float[] klucz = new float[MaxCz + 256]; readonly int[] co = new int[MaxCz + 256];
    readonly float[] qx = new float[64], qy = new float[64];
    void Obiekty(BraxPlayEkran e)
    {
        int n = 0; float sx, sy, d;
        for (int i = 0; i < 4; i++) if (Rzut(b[i].x, 1f, b[i].z, out sx, out sy, out d) && d < 900f) { klucz[n] = -d; co[n++] = i; }
        for (int g = 0; g < nBramek; g++)
            for (int s = -1; s <= 1; s += 2) { float x, z, k; Na(bS[g], bOff[g] + s * 8f, out x, out z, out k); if (Rzut(x, .5f, z, out sx, out sy, out d) && d < 700f) { klucz[n] = -d; co[n++] = 1000 + g * 2 + (s > 0 ? 1 : 0); } }
        for (int r = 0; r < 3; r++) { float x, z, k; Na(sS[r] - 4f, sOff[r], out x, out z, out k); if (Rzut(x, .5f, z, out sx, out sy, out d) && d < 700f) { klucz[n] = -d; co[n++] = 2000 + r; } }
        for (int m = 0; m < 48; m++)
            for (int s = -1; s <= 1; s += 2) { float x, z, k; Na(dlugosc * (m + .5f) / 48f, s * 17f, out x, out z, out k); if (Rzut(x, .3f, z, out sx, out sy, out d) && d < 420f && n < klucz.Length - 4) { klucz[n] = -d; co[n++] = 3000 + m * 2 + (s > 0 ? 1 : 0); } }
        { float x, z, k; Na(0f, 0f, out x, out z, out k); if (Rzut(x, 3f, z, out sx, out sy, out d)) { klucz[n] = -d; co[n++] = 4000; } }
        for (int i = 0; i < czN && n < klucz.Length; i++) if (Rzut(czX[i], czY[i], czZ[i], out sx, out sy, out d)) { klucz[n] = -d; co[n++] = 10000 + i; }
        Array.Sort(klucz, co, 0, n);
        var fp = sys.F("sb14");
        for (int q = 0; q < n; q++)
        {
            int c = co[q];
            if (c < 4) RysujLodz(e, b[c], fp);
            else if (c >= 10000) RysujCzastke(e, c - 10000);
            else if (c == 4000) BramaStartu(e);
            else if (c >= 3000) { int m = (c - 3000) / 2; float x, z, k; Na(dlugosc * (m + .5f) / 48f, ((c & 1) == 1 ? 1f : -1f) * 17f, out x, out z, out k); Boja(e, x, z, .32f, C(255, 200, 40), false); }
            else if (c >= 2000) Skocznia(e, c - 2000);
            else
            {
                int g = (c - 1000) / 2; float x, z, k; Na(bS[g], bOff[g] + ((c & 1) == 1 ? 8f : -8f), out x, out z, out k);
                uint bc = (c & 1) == 1 ? C(40, 190, 90) : C(220, 40, 40);
                if (bramkaBlysk > 0f && bramkaOst == g && ((int)(czasAnim * 12f) & 1) == 0) bc = bramkaZla > 0f ? C(255, 60, 40) : C(120, 255, 140);
                Boja(e, x, z, .7f, bc, true);
            }
        }
    }
    void RysujCzastke(BraxPlayEkran e, int i)
    {
        float sx, sy, d; if (!Rzut(czX[i], czY[i], czZ[i], out sx, out sy, out d)) return;
        float s = Fk / d, a = czZycie[i] / czMax[i];
        if (czTyp[i] == 0) e.Kolo(sx, sy, Math.Max(.7f, czR[i] * s), C(240, 246, 255, (int)(210 * Math.Min(1f, a * 2f))));
        else { float r = czR[i] * s; e.Elipsa(sx, sy, r, r * .35f, C(230, 240, 250, (int)(120 * a))); }
    }
    void Boja(BraxPlayEkran e, float x, float z, float r, uint c, bool duza)
    {
        float bob = (float)Math.Sin(czasAnim * 2f + x * .3f) * .08f, ax, ay, bx_, by_, d;
        if (!Rzut(x, bob, z, out ax, out ay, out d) || !Rzut(x, bob + r * 2.2f, z, out bx_, out by_, out d)) return;
        float s = Fk / d;
        e.Elipsa(ax, ay, r * s * 1.6f, r * s * .4f, C(255, 255, 255, 70));
        e.Konczyna(ax, ay, r * s, bx_, by_, r * s * .8f, c);
        if (duza) { float mx = (ax + bx_) * .5f, my = (ay + by_) * .5f; e.Linia(mx - r * s * .95f, my, mx + r * s * .95f, my, Math.Max(1f, r * s * .4f), C(245, 245, 245)); }
        e.Kolo(bx_ - r * s * .3f, by_, Math.Max(.6f, r * s * .25f), C(255, 255, 255, 120));
        if (duza && Rzut(x, bob + r * 2.2f + 1.4f, z, out ax, out ay, out d)) { e.Linia(bx_, by_, ax, ay, Math.Max(1f, .05f * s), C(220, 220, 220)); e.Trojkat(ax, ay, ax + .6f * s, ay + .2f * s, ax, ay + .4f * s, c); }
    }
    void Skocznia(BraxPlayEkran e, int r)
    {
        float x0, z0, k0, x1, z1, k1; Na(sS[r] - 8f, sOff[r], out x0, out z0, out k0); Na(sS[r], sOff[r], out x1, out z1, out k1);
        float nx = -(float)Math.Sin(k1) * 3f, nz = (float)Math.Cos(k1) * 3f, d;
        float[] X = { x0 + nx, x0 - nx, x1 - nx, x1 + nx }, Z = { z0 + nz, z0 - nz, z1 - nz, z1 + nz }, Y = { 0f, 0f, 1.6f, 1.6f };
        for (int i = 0; i < 4; i++) if (!Rzut(X[i], Y[i], Z[i], out qx[i], out qy[i], out d)) return;
        float bx0, by0, bx1, by1;
        if (Rzut(x1 + nx, 0f, z1 + nz, out bx0, out by0, out d) && Rzut(x1 - nx, 0f, z1 - nz, out bx1, out by1, out d))
            e.Czworokat(qx[3], qy[3], qx[2], qy[2], bx1, by1, bx0, by0, C(40, 40, 46));
        e.Czworokat(qx[0], qy[0], qx[1], qy[1], qx[2], qy[2], qx[3], qy[3], C(250, 200, 30));
        for (int s = 1; s < 4; s++)
        {
            float t0 = s / 4f, t1 = t0 + .1f;
            float ax = Lerp(qx[0], qx[3], t0), ay = Lerp(qy[0], qy[3], t0), bx_ = Lerp(qx[1], qx[2], t0), by_ = Lerp(qy[1], qy[2], t0);
            float cx = Lerp(qx[0], qx[3], t1), cy = Lerp(qy[0], qy[3], t1), dx = Lerp(qx[1], qx[2], t1), dy = Lerp(qy[1], qy[2], t1);
            e.Czworokat(ax, ay, bx_, by_, dx, dy, cx, cy, C(24, 24, 28));
        }
    }
    void BramaStartu(BraxPlayEkran e)
    {
        float x, z, k; Na(0f, 0f, out x, out z, out k);
        float nx = -(float)Math.Sin(k), nz = (float)Math.Cos(k), ax, ay, bx_, by_, cx, cy, dx, dy, d;
        if (!Rzut(x + nx * 13f, 0f, z + nz * 13f, out ax, out ay, out d) || !Rzut(x + nx * 13f, 6.5f, z + nz * 13f, out bx_, out by_, out d) ||
            !Rzut(x - nx * 13f, 0f, z - nz * 13f, out cx, out cy, out d) || !Rzut(x - nx * 13f, 6.5f, z - nz * 13f, out dx, out dy, out d)) return;
        float s = Fk / d;
        e.Linia(ax, ay, bx_, by_, .9f * s, C(200, 30, 38)); e.Linia(cx, cy, dx, dy, .9f * s, C(200, 30, 38));
        e.Linia(bx_, by_, dx, dy, 1.4f * s, C(22, 22, 26));
        var f = 1.4f * s > 24f ? sys.F("bi44") : sys.F("sb22");
        if (f != null) { float sk = Math.Min(3f, 1.1f * s / f.rozmiar * 1.2f); f.Pisz(e, "BRAXHORN  START / META", (bx_ + dx) * .5f, (by_ + dy) * .5f - f.rozmiar * sk * .6f, C(255, 210, 70), sk, 0); }
    }

    // ---- a boat: a deep-V hull of faces (sides, transom, deck), the canopy, the outboards, its driver
    float oX, oY, oZ, fX, fY, fZ, uX, uY, uZ, lX, lY, lZ;
    bool P(float a, float bq, float c, out float sx, out float sy)
    {
        float d; return Rzut(oX + a * fX + bq * uX + c * lX, oY + a * fY + bq * uY + c * lY, oZ + a * fZ + bq * uZ + c * lZ, out sx, out sy, out d);
    }
    static readonly float[] KA = { 4.6f, 3.2f, 1.0f, -2.0f, -4.4f }, KW = { 0f, .78f, 1.15f, 1.22f, 1.16f }, KC = { 0f, .6f, 1.0f, 1.06f, 1.0f };
    void RysujLodz(BraxPlayEkran e, Lodz l, BraxPlayCzcionka fp)
    {
        float ct = (float)Math.Cos(l.kat), st = (float)Math.Sin(l.kat), p = l.pochyl * Deg, r = l.przechyl * Deg;
        float F0x = ct, F0z = st, L0x = -st, L0z = ct;
        fX = F0x * (float)Math.Cos(p); fY = (float)Math.Sin(p); fZ = F0z * (float)Math.Cos(p);
        float U1x = -F0x * (float)Math.Sin(p), U1y = (float)Math.Cos(p), U1z = -F0z * (float)Math.Sin(p);
        uX = U1x * (float)Math.Cos(r) + L0x * (float)Math.Sin(r); uY = U1y * (float)Math.Cos(r); uZ = U1z * (float)Math.Cos(r) + L0z * (float)Math.Sin(r);
        lX = L0x * (float)Math.Cos(r) - U1x * (float)Math.Sin(r); lY = -U1y * (float)Math.Sin(r); lZ = L0z * (float)Math.Cos(r) - U1z * (float)Math.Sin(r);
        oX = l.x; oY = l.y + (l.y <= .02f ? (float)Math.Sin(czasAnim * 2.6f + l.x * .2f) * .08f : 0f) - .1f; oZ = l.z;
        float sx0, sy0, d0; if (!Rzut(l.x, 1f, l.z, out sx0, out sy0, out d0)) return;
        float s = Fk / d0; if (sx0 < -300f || sx0 > 1260f) return;
        // the shadow on the water when it flies
        if (l.y > .3f) { float a_, b_, d_; if (Rzut(l.x, 0f, l.z, out a_, out b_, out d_)) e.Elipsa(a_, b_, 3f * s, 1f * s, C(0, 20, 40, 90)); }
        float vx = kx - l.x, vy = ky - oY, vz = kz - l.z;
        float sunDot(float nx, float ny, float nz) => .55f + .45f * Math.Max(0f, nx * SlX * .6f + ny * .55f + nz * SlZ * .6f);
        // the sides (each seen only from its own side)
        for (int strona = -1; strona <= 1; strona += 2)
        {
            float nx = lX * strona, ny = lY * strona, nz = lZ * strona;
            if (nx * vx + ny * vy + nz * vz <= 0f) continue;
            int n = 0; bool ok = true;
            for (int k = 0; k < 5 && ok; k++) ok = P(KA[k], .95f, KW[k] * strona, out qx[n], out qy[n++]);
            for (int k = 4; k >= 0 && ok; k--) ok = P(KA[k], k == 0 ? .75f : .12f, KC[k] * strona, out qx[n], out qy[n++]);
            if (!ok) continue;
            e.Wielokat(qx, qy, n, BraxPlayEkran.Jasniej(l.kad, sunDot(nx, ny, nz)));
            Obrys(e, n, s);
            // the stripe along the side
            float a0x, a0y, a1x, a1y; if (P(3.4f, .7f, .74f * strona, out a0x, out a0y) && P(-4.3f, .7f, 1.1f * strona, out a1x, out a1y)) e.Linia(a0x, a0y, a1x, a1y, Math.Max(1f, .16f * s), l.pas);
        }
        // the transom
        if (-fX * vx - fY * vy - fZ * vz > 0f)
        {
            bool ok = P(-4.4f, .95f, 1.16f, out qx[0], out qy[0]) && P(-4.4f, .95f, -1.16f, out qx[1], out qy[1]) && P(-4.4f, .12f, -1f, out qx[2], out qy[2]) && P(-4.4f, .12f, 1f, out qx[3], out qy[3]);
            if (ok) { e.Wielokat(qx, qy, 4, BraxPlayEkran.Jasniej(l.kad, .5f)); Obrys(e, 4, s); }
        }
        // the deck
        {
            int n = 0; bool ok = true;
            for (int k = 0; k < 5 && ok; k++) ok = P(KA[k], .95f, KW[k], out qx[n], out qy[n++]);
            for (int k = 4; k >= 1 && ok; k--) ok = P(KA[k], .95f, -KW[k], out qx[n], out qy[n++]);
            if (ok) { e.Wielokat(qx, qy, n, BraxPlayEkran.Jasniej(l.pok, sunDot(uX, uY, uZ))); Obrys(e, n, s); for (int k = 0; k + 1 < n; k++) if (k != 4) e.Linia(qx[k], qy[k], qx[k + 1], qy[k + 1], Math.Max(1f, .05f * s), C(255, 255, 255, 110)); }
            float a0x, a0y, a1x, a1y; if (P(4.4f, .97f, 0f, out a0x, out a0y) && P(-4.3f, .97f, 0f, out a1x, out a1y)) e.Linia(a0x, a0y, a1x, a1y, Math.Max(1f, .3f * s), l.pas);
        }
        // the canopy: dark glass over the cockpit
        {
            bool ok = P(1.2f, .97f, .6f, out qx[0], out qy[0]) && P(.2f, 1.55f, .5f, out qx[1], out qy[1]) && P(-1.4f, 1.55f, .5f, out qx[2], out qy[2]) && P(-1.9f, .97f, .62f, out qx[3], out qy[3])
                   && P(-1.9f, .97f, -.62f, out qx[4], out qy[4]) && P(-1.4f, 1.55f, -.5f, out qx[5], out qy[5]) && P(.2f, 1.55f, -.5f, out qx[6], out qy[6]) && P(1.2f, .97f, -.6f, out qx[7], out qy[7]);
            if (ok)
            {
                e.Wielokat(qx, qy, 8, C(24, 30, 44)); Obrys(e, 8, s);
                e.Linia(qx[1], qy[1], qx[2], qy[2], Math.Max(1f, .08f * s), C(200, 220, 255, 140));
                e.Linia(qx[6], qy[6], qx[5], qy[5], Math.Max(1f, .08f * s), C(200, 220, 255, 140));
            }
        }
        // the two outboards on the transom
        for (int c = -1; c <= 1; c += 2)
        {
            float ax, ay, bx_, by_; if (P(-4.75f, .5f, .5f * c, out ax, out ay) && P(-4.75f, 1.55f, .5f * c, out bx_, out by_)) { e.Konczyna(ax, ay, .2f * s, bx_, by_, .26f * s, C(30, 30, 34)); e.Kolo(bx_, by_, Math.Max(1f, .14f * s), l.pas); }
        }
        // the name over the rivals, the arrow over the player
        if (fp != null && sy0 > 0f)
        {
            float hx_, hy_; if (P(0f, 2.6f, 0f, out hx_, out hy_))
            {
                if (l.gracz) { if (faza != Faza.Wyscig) e.Trojkat(hx_ - 7f, hy_ - 14f, hx_ + 7f, hy_ - 14f, hx_, hy_ - 2f, C(255, 210, 70)); }
                else if (s > 4f) fp.PiszCien(e, l.imie, hx_, hy_ - 20f, l.kad == C(240, 240, 240) ? l.pok : l.kad, 1f, 0, 1.5f);
            }
        }
    }

    void Obrys(BraxPlayEkran e, int n, float s)
    {
        float w = Math.Max(1f, Math.Min(2.2f, .045f * s)); uint c = C(8, 10, 16, 210);
        for (int k = 0; k < n; k++) { int m = (k + 1) % n; e.Linia(qx[k], qy[k], qx[m], qy[m], w, c); }
    }

    // ================================================================ the screens
    void Panel(BraxPlayEkran e, float x, float y, float w, float h)
    {
        e.Zaokr(x, y, w, h, 16, C(6, 12, 26, 226));
        e.GradientH(x + 16, y, w - 32, 3, C(60, 200, 255, 0), C(60, 200, 255, 255));
        e.GradientH(x + w * .5f, y, w * .5f - 16, 3, C(60, 200, 255, 255), C(60, 200, 255, 0));
    }
    void Komunikaty(BraxPlayEkran e)
    {
        if (czasAnim >= komunikatDo) return;
        var f = sys.F("bi44"); if (f == null) return;
        float a = Math.Min(1f, (komunikatDo - czasAnim) * 2.5f);
        f.PiszCien(e, komunikat, 480, 170, BraxPlayEkran.Alfa(komunikatBarwa, a), komunikat.Length < 10 ? 1.3f : 1f, 0, 3f);
    }
    void KartaWyscigu(BraxPlayEkran e)
    {
        float a = Wygladz(fazaT / .45f), y0 = 80f + (1f - a) * 30f;
        Panel(e, 240, y0, 480, 376);
        var f72 = sys.F("bi72"); var f28 = sys.F("sb28"); var f22 = sys.F("sb22"); var f14 = sys.F("sb14");
        uint nieb = C(110, 210, 255), szary = C(160, 172, 190);
        if (f14 != null) f14.Pisz(e, "MISTRZOSTWA ZATOKI BRAXHORN  •  WYŚCIG " + (wyscig + 1) + " / " + Wyscigow, 480, y0 + 16, nieb, 1f, 0);
        if (f72 != null) f72.PiszCien(e, Trasy[wyscig], 480, y0 + 34, 0xFFFFFFFFu, 1f, 0, 3f);
        if (f22 != null) f22.Pisz(e, Okrazen + " OKRĄŻENIA  •  " + nBramek + " BRAMEK  •  3 SKOCZNIE  •  " + (int)dlugosc + " M", 480, y0 + 116, szary, 1f, 0);
        for (int i = 0; i < 4; i++)
        {
            var l = b[i]; float y = y0 + 152 + i * 40;
            if (l.gracz) e.Zaokr(260, y - 4, 440, 36, 9, C(60, 200, 255, 40));
            e.Zaokr(276, y + 4, 26, 20, 5, l.kad); e.Prost(276, y + 12, 26, 4, l.pas);
            if (f28 != null) f28.Pisz(e, l.gracz ? "TY  (BRAXHORN)" : l.imie, 318, y - 2, l.gracz ? C(255, 210, 70) : 0xFFFFFFFFu);
            if (f22 != null) f22.Pisz(e, l.punkty + " PKT", 684, y + 2, szary, 1f, 1);
        }
        if (f22 != null) f22.PiszCien(e, "A   START", 480, y0 + 318, C(90, 230, 110), 1f, 0);
        if (f14 != null) f14.Pisz(e, "Przez środek bramek z boi (inaczej +2 s).  X - turbo na prostych.", 480, y0 + 348, szary, 1f, 0);
    }
    void Swiatla(BraxPlayEkran e)
    {
        int lit = (int)fazaT; e.Zaokr(380, 150, 200, 64, 14, C(10, 10, 14, 220));
        for (int i = 0; i < 3; i++) { bool on = i < lit; e.Kolo(420 + i * 60, 182, 20f, on ? C(255, 50, 40) : C(60, 20, 20)); if (on) e.Blask(420 + i * 60, 182, 40f, C(255, 60, 40, 120)); }
        var f = sys.F("bi110"); if (f != null) f.PiszCien(e, (3 - lit).ToString(), 480, 226, C(255, 210, 70), .8f, 0, 3f);
    }
    void Hud(BraxPlayEkran e)
    {
        var fb = sys.F("bi110"); var f44 = sys.F("bi44"); var f22 = sys.F("sb22"); var f18 = sys.F("sb18"); var f14 = sys.F("sb14");
        uint bial = 0xFFFFFFFFu, szary = C(178, 186, 204), zloto = C(255, 210, 70);
        var g = b[0];
        e.GradientH(0, 0, 380, 140, C(0, 0, 0, 160), C(0, 0, 0, 0));
        if (fb != null) fb.PiszCien(e, g.pozycja.ToString(), 22, -4, g.pozycja == 1 ? zloto : bial, 1f, -1, 3f);
        if (f44 != null) f44.Pisz(e, "/4", 88, 46, szary);
        if (f18 != null) f18.Pisz(e, "POZYCJA", 24, 106, szary);
        if (f22 != null)
        {
            f22.Pisz(e, Trasy[wyscig] + "   OKR. " + Math.Min(Okrazen, Math.Max(1, g.okr + 1)) + "/" + Okrazen, 150, 14, bial);
            f22.Pisz(e, Czas(g.skonczyl ? g.meta : wyscigT) + (g.kara > 0f ? "  +" + (int)g.kara + " S" : ""), 150, 42, g.kara > 0f ? C(255, 140, 110) : C(120, 220, 255));
        }
        if (f18 != null) f18.Pisz(e, "BRAMKI " + Math.Max(0, Math.Max(0, g.okr) * nBramek + g.nastBramka - g.ominiete) + " / " + (Okrazen * nBramek) + (g.ominiete > 0 ? "   OMINIĘTE " + g.ominiete : ""), 150, 72, szary);
        if (f18 != null) f18.Pisz(e, "SKOKI " + skokiRazem, 150, 96, szary);
        // the order
        e.Zaokr(724, 12, 224, 136, 12, C(0, 0, 0, 150));
        if (f14 != null) f14.Pisz(e, "KOLEJNOŚĆ          PKT", 740, 20, C(110, 210, 255));
        for (int m = 0; m < 4; m++)
        {
            var l = b[kolejnosc[m]]; float y = 44 + m * 25;
            e.Zaokr(742, y + 4, 14, 12, 3, l.kad);
            if (f18 != null) { f18.Pisz(e, (m + 1) + ". " + l.imie, 764, y, l.gracz ? zloto : bial); f18.Pisz(e, l.punkty.ToString(), 934, y, szary, 1f, 1); }
        }
        // the speed and the turbo (right bottom), the course (left bottom)
        e.GradientH(700, 440, 260, 100, C(0, 0, 0, 0), C(0, 0, 0, 170));
        if (f44 != null) f44.PiszCien(e, ((int)(g.v * 3.6f)).ToString(), 900, 456, bial, 1.2f, 1, 2f);
        if (f14 != null) f14.Pisz(e, "KM/H", 944, 500, szary, 1f, 1);
        e.Zaokr(744, 518, 200, 12, 5, C(30, 34, 46, 220));
        e.Zaokr(744, 518, 200 * g.turbo / 100f, 12, 5, g.turboT > 0f ? 0xFFFFFFFFu : g.turbo >= 30f ? C(60, 200, 255) : C(60, 90, 130));
        if (f14 != null) f14.Pisz(e, "TURBO  X", 744, 498, C(110, 210, 255));
        Mapa(e, 14, 420, 170, 110);
        if (Math.Abs(Odsuniecie(g)) > 40f && f22 != null && faza == Faza.Wyscig) f22.PiszCien(e, "WRÓĆ NA TRASĘ", 480, 236, C(255, 110, 80), 1.2f, 0);
        Komunikaty(e);
    }
    void Mapa(BraxPlayEkran e, float x0, float y0, float w, float h)
    {
        e.Zaokr(x0, y0, w, h, 10, C(0, 0, 0, 140));
        float mnx = 1e9f, mxx = -1e9f, mnz = 1e9f, mxz = -1e9f;
        for (int i = 0; i < NP; i += 8) { mnx = Math.Min(mnx, tX[i]); mxx = Math.Max(mxx, tX[i]); mnz = Math.Min(mnz, tZ[i]); mxz = Math.Max(mxz, tZ[i]); }
        float sk = Math.Min((w - 20) / (mxx - mnx), (h - 20) / (mxz - mnz)), cx = x0 + w * .5f - (mnx + mxx) * .5f * sk, cz = y0 + h * .5f + (mnz + mxz) * .5f * sk;
        for (int i = 0; i < NP; i += 8) { int n = (i + 8) % NP; e.Linia(cx + tX[i] * sk, cz - tZ[i] * sk, cx + tX[n] * sk, cz - tZ[n] * sk, 2.5f, C(110, 190, 230)); }
        for (int g = 0; g < nBramek; g++) { float x, z, k; Na(bS[g], bOff[g], out x, out z, out k); e.Kolo(cx + x * sk, cz - z * sk, 2f, C(255, 80, 60)); }
        for (int i = 3; i >= 0; i--) { var l = b[i]; if (l.gracz) e.Kolo(cx + l.x * sk, cz - l.z * sk, 6.5f, C(255, 210, 70)); e.Kolo(cx + l.x * sk, cz - l.z * sk, l.gracz ? 4.5f : 3.5f, l.kad == C(240, 240, 240) ? l.pok : l.kad); }
    }
    void WynikWyscigu(BraxPlayEkran e)
    {
        float a = Wygladz(fazaT / .4f), y0 = 90f + (1f - a) * 30f;
        Panel(e, 200, y0, 560, 352);
        var f44 = sys.F("bi44"); var f28 = sys.F("sb28"); var f22 = sys.F("sb22"); var f18 = sys.F("sb18"); var fb = sys.F("bi28");
        uint zloto = C(255, 210, 70), szary = C(160, 172, 190);
        if (f44 != null) f44.PiszCien(e, "WYNIK  •  " + Trasy[wyscig], 480, y0 + 18, 0xFFFFFFFFu, 1f, 0, 2f);
        for (int m = 0; m < 4; m++)
        {
            var l = b[kolejnosc[m]]; float y = y0 + 84 + m * 50;
            if (l.gracz) e.Zaokr(216, y - 4, 528, 44, 10, C(60, 200, 255, 40));
            if (fb != null) fb.Pisz(e, (m + 1) + ".", 236, y + 2, m == 0 ? zloto : 0xFFFFFFFFu);
            e.Zaokr(280, y + 10, 26, 18, 5, l.kad); e.Prost(280, y + 17, 26, 4, l.pas);
            if (f28 != null) f28.Pisz(e, l.imie, 318, y + 2, l.gracz ? zloto : 0xFFFFFFFFu);
            if (f18 != null) f18.Pisz(e, l.skonczyl ? Czas(l.meta + l.kara) + (l.kara > 0f ? "  (+" + (int)l.kara + " S)" : "") : "NIE UKOŃCZYŁ", 600, y + 10, szary, 1f, 1);
            if (fb != null) fb.Pisz(e, "+" + Math.Max(0, l.pkt[wyscig]), 724, y + 2, m == 0 ? zloto : 0xFFFFFFFFu, 1f, 1);
        }
        if (f22 != null) f22.PiszCien(e, wyscig < Wyscigow - 1 ? "A   NASTĘPNY WYŚCIG" : "A   KLASYFIKACJA MISTRZOSTW", 480, y0 + 300, C(90, 230, 110), 1f, 0);
    }
    void Klasyfikacja(BraxPlayEkran e)
    {
        float a = Wygladz(fazaT / .45f), y0 = 70f + (1f - a) * 30f;
        Panel(e, 190, y0, 580, 400);
        var f44 = sys.F("bi44"); var f28 = sys.F("sb28"); var f22 = sys.F("sb22"); var f14 = sys.F("sb14"); var fb = sys.F("bi28");
        uint zloto = C(255, 210, 70), szary = C(160, 172, 190);
        uint[] podium = { zloto, C(205, 212, 225), C(205, 127, 50), szary };
        if (f14 != null) f14.Pisz(e, "MISTRZOSTWA ZATOKI BRAXHORN", 480, y0 + 16, C(110, 210, 255), 1f, 0);
        if (f44 != null) f44.PiszCien(e, "KLASYFIKACJA", 480, y0 + 34, 0xFFFFFFFFu, 1f, 0, 2f);
        if (f14 != null) f14.Pisz(e, "ZATOKA  PORT  LATARNIA", 570, y0 + 82, szary, 1f, 0);
        for (int m = 0; m < 4; m++)
        {
            var l = b[tabela[m]]; float y = y0 + 104 + m * 54;
            if (l.gracz) e.Zaokr(206, y - 4, 548, 46, 10, C(60, 200, 255, 40));
            e.Kolo(236, y + 18, 15f, podium[m]);
            if (fb != null) fb.Pisz(e, (m + 1).ToString(), 236, y + 3, C(20, 20, 24), 1f, 0);
            e.Zaokr(264, y + 10, 24, 16, 4, l.kad);
            if (f28 != null) f28.Pisz(e, l.imie, 298, y + 3, l.gracz ? zloto : 0xFFFFFFFFu);
            if (f22 != null) f22.Pisz(e, (l.pkt[0] < 0 ? "-" : l.pkt[0].ToString()) + "    " + (l.pkt[1] < 0 ? "-" : l.pkt[1].ToString()) + "    " + (l.pkt[2] < 0 ? "-" : l.pkt[2].ToString()), 570, y + 8, szary, 1f, 0);
            if (fb != null) fb.Pisz(e, l.punkty + " PKT", 736, y + 3, m == 0 ? zloto : 0xFFFFFFFFu, 1f, 1);
        }
        if (f22 != null) f22.PiszCien(e, "A   ZAKOŃCZ", 480, y0 + 340, C(90, 230, 110), 1f, 0);
    }
}
