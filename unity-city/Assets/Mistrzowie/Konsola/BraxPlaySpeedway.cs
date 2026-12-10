using System;

// MIASTO MISTRZÓW - BRAXHORN PLAY: SPEEDWAY (owner 05:15 "stwórz te gry pod to"; its card: "Żużel na owalu Braxhorn Dirt Arena.
// Czterech zawodników, cztery okrążenia, start spod taśmy, poślizg kontrolowany w łukach. Trzy biegi, punkty 3-2-1-0.").
// A night meeting at the BRAXHORN DIRT ARENA: three heats of four riders, four laps each, anticlockwise (left turns only),
// seen as television shows speedway - from the main stand, the camera following the rider (a wide shot of the stadium
// before each heat, a crane over the tapes). The oval in metres (two straights, two bends; its ground made once as a
// picture seen from above: the shale with its ruts, the white line, the infield's mown BRAXHORN, the walkway - and the
// tyres' grooves written into it as they ride), drawn row by row in perspective; the riders built of 3D points (wheels,
// frame, engine, the rider crouched, his left steel shoe out in the bends, the helmet cover in his gate's colour) and
// projected; the shale thrown from the back wheel; the air fence with its boards, the stand with its crowd, the floodlights.
// The ride: A gas, B shut off hard, the cross / stick the line (left: tighter, right: wider - the counter when sliding).
// Each line has its own grip in a bend (the inside packed and slick, the middle the dirt line, the outside loose): faster
// than its grip, the bike slides wide and scrubs speed; tighten it then and the slide grows - over the edge, a fall.
// The start from the tapes: they go up at a moment no one knows; the gas before it - the tapes touched (a restart, the
// second time from 15 m back). Points 3-2-1-0; the meeting's winner by the points after three heats.
public sealed class BraxPlaySpeedway : BraxPlayGra
{
    // ================================================================ the oval (metres; x along the straights, z away from the main stand)
    const float Prosta = 80f, R0 = 23f, Szer = 10f, Rref = 28f, G = 9.81f, Vmax = 31.5f, A0 = 12.5f, Deg = (float)(Math.PI / 180.0);
    const int Okrazen = 4, Biegow = 3;
    static readonly float Luk = (float)Math.PI * Rref, Dl = 2f * Prosta + 2f * (float)Math.PI * Rref;
    const float StartP = Prosta * .5f, Banda = R0 + Szer + .35f, SzerPasa = Szer - 1.6f;
    static float R(float l) => R0 + .8f + l * SzerPasa;
    static float Mu(float l) { float d = (l - .62f) / .32f; return 1.30f + .32f * (float)Math.Exp(-d * d) + .06f * l; }
    static float Vlim(float l) => (float)Math.Sqrt(Mu(l) * G * R(l));
    static float Norm(float p) { p %= Dl; return p < 0f ? p + Dl : p; }
    static int Odcinek(float pp) => pp < Prosta ? 0 : pp < Prosta + Luk ? 1 : pp < 2f * Prosta + Luk ? 2 : 3;
    static bool WLuku(float p) { int o = Odcinek(Norm(p)); return o == 1 || o == 3; }
    static float DoLuku(float p) { float pp = Norm(p); int o = Odcinek(pp); return o == 0 ? Prosta - pp : o == 2 ? 2f * Prosta + Luk - pp : 0f; }
    static float Roznica(float d) { d %= Dl; if (d > Dl * .5f) d -= Dl; else if (d < -Dl * .5f) d += Dl; return d; }
    /// <summary>Where the reference line's p is at radius r (the riders' lines, the fence, the edges) and the heading there.</summary>
    static void Punkt(float p, float r, out float x, out float z, out float kat)
    {
        float pp = Norm(p);
        switch (Odcinek(pp))
        {
            case 0: x = -Prosta * .5f + pp; z = -r; kat = 0f; return;
            case 1: { float a = (pp - Prosta) / Rref, al = a - (float)Math.PI * .5f; x = Prosta * .5f + r * (float)Math.Cos(al); z = r * (float)Math.Sin(al); kat = a; return; }
            case 2: x = Prosta * .5f - (pp - Prosta - Luk); z = r; kat = (float)Math.PI; return;
            default: { float a = (pp - 2f * Prosta - Luk) / Rref, al = a + (float)Math.PI * .5f; x = -Prosta * .5f + r * (float)Math.Cos(al); z = r * (float)Math.Sin(al); kat = (float)Math.PI + a; return; }
        }
    }
    static uint C(int r, int g, int b, int a = 255) => BraxPlayEkran.C(r, g, b, a);

    // ================================================================ the riders
    sealed class Jezdziec
    {
        public string imie; public bool gracz; public int nr, brama; public uint kask, kombi, kombi2;
        public float prog, l, v, sigma, przechyl, gaz, skret, kolo, upadekT, lezy, bandaT, wstrzas, kurzAkum;
        public float tempo, linia, reakcja, agresja, blad; public bool wLuku;
        public float x, z, kat;
        public int punkty, wygrane, okr, miejsce, miejsceBiegu; public readonly int[] pkt = { -1, -1, -1 };
        public bool skonczyl, upadl; public float metaCzas, okrStart, najOkr;
    }
    readonly Jezdziec[] j = new Jezdziec[4];
    readonly int[] kolejnosc = { 0, 1, 2, 3 };
    static readonly float[] Pasy = { .06f, .34f, .62f, .90f };
    static readonly uint[] Kaski = { C(224, 36, 36), C(38, 96, 226), C(242, 242, 238), C(250, 204, 30) };
    static readonly int[][] Bramy = { new[] { 1, 0, 2, 3 }, new[] { 3, 2, 1, 0 }, new[] { 0, 3, 1, 2 } };
    static readonly float[] Pomoc = { 1.6f, 3.6f, 99f };     // the player's traction help by difficulty (how far past the grip)

    enum Faza { Karta, Tasma, Wyscig, PoBiegu, Turniej }
    Faza faza; float fazaT, czasAnim;
    int bieg, falstarty, naMecie, pozycja = 1, turniejMiejsce;
    bool handicap, puscilA, ostatnieOkr, tasmaGora;
    float tasmaZa, tasmaT, wyscigT, pierwszaMeta = -1f, ostatniOkrCzas;
    string komunikat = ""; float komunikatDo; uint komunikatBarwa = 0xFFFFFFFFu;
    readonly int[] tabela = { 0, 1, 2, 3 };

    public override void Zacznij()
    {
        Ziarno(4242u + (uint)trudnosc * 31u);
        float dT = new[] { -.05f, -.014f, .008f }[trudnosc], dR = new[] { .12f, .04f, 0f }[trudnosc];
        j[0] = new Jezdziec { imie = "TY", gracz = true, nr = 0, kombi = C(26, 26, 30), kombi2 = C(240, 184, 40), tempo = .996f, linia = .55f, reakcja = .12f, agresja = .8f };
        j[1] = new Jezdziec { imie = "KRUK", nr = 1, kombi = C(24, 46, 124), kombi2 = C(236, 236, 240), tempo = .985f + dT, linia = .16f, reakcja = .13f + dR, agresja = .45f };
        j[2] = new Jezdziec { imie = "WILK", nr = 2, kombi = C(24, 120, 64), kombi2 = C(22, 22, 24), tempo = 1f + dT, linia = .76f, reakcja = .24f + dR, agresja = .7f };
        j[3] = new Jezdziec { imie = "SOKÓŁ", nr = 3, kombi = C(178, 24, 34), kombi2 = C(240, 240, 240), tempo = .992f + dT, linia = .5f, reakcja = .18f + dR, agresja = .9f };
        for (int k = 0; k < Ruty.Length; k++) { Ruty[k] = Los(-.04f, 1.02f); RutyG[k] = Los(.35f, 1f); RutyF[k] = Los(0f, 6.28f); }
        Grafika();
        Tor();
        Banda_();
        bieg = 0; NowyBieg();
        Kamera(0f, true);
        dzwiek.Muzyka(BraxPlayDzwiek.MuzykaWyscig, .2f);
    }

    void NowyBieg()
    {
        if (bieg > 0) Tor();                                // between heats the tractors grade the track: the last heat's grooves gone
        for (int i = 0; i < 4; i++)
        {
            var r = j[i]; r.brama = Bramy[bieg][i]; r.kask = Kaski[r.brama];
            r.l = Pasy[r.brama]; r.prog = -1.3f; r.v = 0f; r.sigma = 0f; r.przechyl = 0f; r.lezy = 0f; r.upadekT = 0f; r.bandaT = 0f; r.wstrzas = 0f;
            r.skonczyl = false; r.upadl = false; r.metaCzas = 0f; r.okrStart = 0f; r.miejsce = 0; r.miejsceBiegu = 0; r.okr = 0; r.gaz = 0f; r.skret = 0f; r.wLuku = false;
            Pozycja(r);
        }
        falstarty = 0; handicap = false; puscilA = false; ostatnieOkr = false; tasmaGora = false;
        faza = Faza.Karta; fazaT = 0f; tasmaT = 0f; wyscigT = 0f; naMecie = 0; pierwszaMeta = -1f; czN = 0;
        tasmaZa = Los(1.4f, 3.2f);
    }

    void Pozycja(Jezdziec r) => Punkt(StartP + r.prog, R(r.l), out r.x, out r.z, out r.kat);
    void Komunikat(string s, float t, uint c = 0xFFFFFFFFu) { komunikat = s; komunikatDo = czasAnim + t; komunikatBarwa = c; }

    // ================================================================ the steps
    public override void Krok(float dt, BraxPlayWejscie w)
    {
        fazaT += dt; czasAnim += dt;
        switch (faza)
        {
            case Faza.Karta:
                Silniki(w);
                if (fazaT > .6f && (w.Wcisnal(BraxPlayWejscie.A) || (sys.demo && fazaT > 2.6f)))
                { faza = Faza.Tasma; fazaT = 0f; puscilA = !w.Trzyma(BraxPlayWejscie.A); dzwiek.Graj(BraxPlayDzwiek.UiOk, .7f); Komunikat("DO TAŚMY!", 1.3f); }
                break;
            case Faza.Tasma:
                if (!w.Trzyma(BraxPlayWejscie.A)) puscilA = true;
                Silniki(w);
                if (!sys.demo && fazaT > 1f && w.Trzyma(BraxPlayWejscie.A))      // the gas while the tapes are down: they're touched
                {
                    falstarty++; sys.Wibruj(.2f); dzwiek.Graj(BraxPlayDzwiek.Porazka, .5f);
                    if (falstarty >= 2 && !handicap) { handicap = true; j[0].prog = -16.3f; Pozycja(j[0]); Komunikat("TAŚMA! START Z 15 METRÓW", 2.6f, C(255, 90, 70)); }
                    else Komunikat("DOTKNIĘCIE TAŚMY! OSTRZEŻENIE", 2.4f, C(255, 200, 60));
                    fazaT = 0f; tasmaZa = Los(1.6f, 3.4f); puscilA = false;
                    break;
                }
                if (fazaT >= 1.2f + tasmaZa)
                {
                    tasmaGora = true; faza = Faza.Wyscig; fazaT = 0f; wyscigT = 0f; tasmaT = 0f;
                    dzwiek.Graj(BraxPlayDzwiek.OdliczanieStart, .9f); sys.Wibruj(.15f);
                }
                break;
            case Faza.Wyscig: Jazda(dt, w); break;
            case Faza.PoBiegu:
                Jazda(dt, w);
                if (fazaT > 1f && (w.Wcisnal(BraxPlayWejscie.A) || (sys.demo && fazaT > 3.4f)))
                {
                    dzwiek.Graj(BraxPlayDzwiek.UiOk, .7f);
                    if (bieg < Biegow - 1) { bieg++; NowyBieg(); } else { faza = Faza.Turniej; fazaT = 0f; KoniecTurnieju(); }
                }
                break;
            case Faza.Turniej:
                Silniki(w);
                if (fazaT > 1.2f && (w.Wcisnal(BraxPlayWejscie.A) || (sys.demo && fazaT > 3.6f))) Koniec = true;
                break;
        }
        Czastki(dt);
        Kamera(dt, false);
    }

    void Jazda(float dt, BraxPlayWejscie w)
    {
        wyscigT += dt; tasmaT += dt;
        for (int i = 0; i < 4; i++)
        {
            var r = j[i]; float gaz, skret; bool ham;
            if (r.skonczyl || faza != Faza.Wyscig) { gaz = r.v < 11f ? .3f : 0f; skret = Ogr((.85f - r.l) * 3f, -1f, 1f); ham = false; }
            else if (r.gracz && !sys.demo) { gaz = w.Trzyma(BraxPlayWejscie.A) ? 1f : 0f; ham = w.Trzyma(BraxPlayWejscie.B); skret = w.Skret; }
            else { SI(r, out gaz, out skret, out ham); if (wyscigT < r.reakcja) gaz = 0f; }
            r.gaz += (gaz - r.gaz) * Math.Min(1f, dt * 12f); r.skret = skret;
            Fizyka(r, r.gaz, skret, ham, dt);
        }
        Kontakty(dt);
        Kolejnosc();
        Silniki(w);
        if (faza == Faza.Wyscig)
        {
            bool wszyscy = true; foreach (var r in j) if (!r.skonczyl) wszyscy = false;
            if ((j[0].skonczyl && (wszyscy || wyscigT - j[0].metaCzas > 6f)) || (!j[0].skonczyl && pierwszaMeta >= 0f && wyscigT - pierwszaMeta > 22f)) KoniecBiegu();
        }
    }

    void Fizyka(Jezdziec r, float gaz, float skret, bool ham, float dt)
    {
        if (r.lezy > 0f)
        {
            r.lezy -= dt; r.v = Math.Max(0f, r.v - 15f * dt); r.przechyl += (78f - r.przechyl) * Math.Min(1f, dt * 7f);
            r.prog += r.v * dt * (WLuku(StartP + r.prog) ? Rref / R(r.l) : 1f);
            if (r.lezy <= 0f) { r.v = 0f; r.sigma = 0f; r.przechyl = 0f; r.upadekT = 0f; }
            Pozycja(r); return;
        }
        bool luk = WLuku(StartP + r.prog);
        float vl = Vlim(r.l);
        float acc = gaz * A0 * (1f - r.v / Vmax) - (1f - gaz) * (2.2f + .0018f * r.v * r.v) - (ham ? 7f : 0f);
        float e = luk ? r.v - vl : 0f;
        if (luk && e > 0f)
        {
            float lim = r.gracz && !sys.demo ? Pomoc[trudnosc] : 99f;
            if (e > lim && acc > 0f) acc = 0f;               // the help: the back wheel spins, no more speed
            acc -= e * 1.25f;                                 // the slide scrubs speed
            r.l += e * .055f * dt;                            // and carries the bike wide
        }
        r.v = Math.Max(0f, r.v + acc * dt);
        r.l += skret * .62f * Ogr(r.v / 12f, .15f, 1f) * dt;
        // the slide's angle: the bend's own, more past the grip, more when tightened on a slide, less on the counter
        float cel;
        if (luk)
        {
            cel = 22f + (e > 0f ? e * 6.5f + Math.Max(0f, -skret) * 12f : e * 2.5f) - Math.Max(0f, skret) * 14f;
            cel = Ogr(cel, 6f, 80f) * Ogr(r.v / 10f, 0f, 1f);
        }
        else cel = gaz * 3f + Math.Abs(skret) * 3f;
        r.sigma += (cel - r.sigma) * Math.Min(1f, dt * 4f);
        if (r.gracz && !sys.demo && trudnosc == 0) r.sigma = Math.Min(r.sigma, 54f);
        if (r.sigma > 58f) r.upadekT += dt; else r.upadekT = Math.Max(0f, r.upadekT - dt * 2f);
        if (r.upadekT > .35f) { Upadek(r, "UPADEK!"); return; }
        if (r.l < 0f) { if (r.l < -.04f) r.l = -.04f; r.v = Math.Max(0f, r.v - 5f * dt); }
        if (r.l > 1f)
        {
            r.l = 1f;
            if (r.bandaT <= 0f && r.v > 8f) { dzwiek.Graj(BraxPlayDzwiek.Kolizja, r.gracz ? .55f : .2f, 1.35f); if (r.gracz) sys.Wibruj(.15f); r.wstrzas = .5f; }
            r.bandaT += dt; r.v = Math.Max(0f, r.v - 7f * dt);
            if (e > 5.5f && r.v > 18f) { Upadek(r, "W BANDZIE!"); return; }
        }
        else r.bandaT = 0f;
        float lean = luk ? Ogr(16f + r.sigma * .7f, 0f, 55f) * Ogr(r.v / 9f, 0f, 1f) : 3f + Math.Max(0f, -skret) * 5f;
        r.przechyl += (lean - r.przechyl) * Math.Min(1f, dt * 5f);
        r.wstrzas = Math.Max(0f, r.wstrzas - dt);
        r.prog += r.v * dt * (luk ? Rref / R(r.l) : 1f);
        r.kolo += r.v * dt / .34f;
        Pozycja(r);
        if (r.v > 5f) Kurz(r, luk, gaz, dt);
    }

    void Upadek(Jezdziec r, string tekst)
    {
        if (r.lezy > 0f) return;
        r.lezy = r.gracz ? 2.4f : 2.8f; r.upadl = true; r.v *= .4f; r.upadekT = 0f;
        dzwiek.Graj(BraxPlayDzwiek.Kolizja, r.gracz ? .9f : .4f, .8f);
        for (int k = 0; k < 34; k++) Czastka(r.x + Los(-.5f, .5f), Los(.1f, .5f), r.z + Los(-.5f, .5f), Los(-4f, 4f), Los(1f, 4.5f), Los(-4f, 4f), Los(.05f, .12f), 0, Los(.5f, 1.1f));
        for (int k = 0; k < 6; k++) Czastka(r.x, .4f, r.z, Los(-1f, 1f), Los(.2f, .8f), Los(-1f, 1f), Los(.6f, 1.1f), 1, Los(1.2f, 1.8f));
        if (r.gracz) { Komunikat(tekst, 1.8f, C(255, 90, 70)); sys.Wibruj(.45f); }
        else Komunikat(r.imie + " UPADŁ!", 1.4f, C(255, 200, 60));
    }

    void Kontakty(float dt)
    {
        for (int a = 0; a < 4; a++)
            for (int b = a + 1; b < 4; b++)
            {
                var A = j[a]; var B = j[b];
                if (A.lezy > 0f || B.lezy > 0f || (A.skonczyl && B.skonczyl)) continue;
                float dp = Roznica(A.prog - B.prog), dl = (A.l - B.l) * SzerPasa;
                if (Math.Abs(dp) > 2.2f || Math.Abs(dl) > .9f) continue;
                if (Math.Abs(dp) > 1.35f)
                {
                    var tyl = dp > 0f ? B : A; var przod = dp > 0f ? A : B;
                    float dv = tyl.v - przod.v;
                    if (dv <= 0f) continue;
                    if (dv > 7f && !tyl.skonczyl) { Upadek(tyl, "UPADEK!"); przod.v = Math.Max(0f, przod.v - 2f); przod.wstrzas = .6f; continue; }
                    tyl.v = przod.v - .4f;
                    if (dv > 2f && tyl.wstrzas <= 0f) { dzwiek.Graj(BraxPlayDzwiek.Kolizja, tyl.gracz || przod.gracz ? .4f : .15f, 1.5f); tyl.wstrzas = .4f; if (tyl.gracz || przod.gracz) sys.Wibruj(.1f); }
                    float s = (tyl.l >= przod.l) ? 1f : -1f; tyl.l += s * .3f * dt;
                }
                else
                {
                    float nak = .9f - Math.Abs(dl), s = dl >= 0f ? 1f : -1f;
                    A.l += s * nak * .5f / SzerPasa; B.l -= s * nak * .5f / SzerPasa;
                    if (A.wstrzas <= 0f && B.wstrzas <= 0f) { dzwiek.Graj(BraxPlayDzwiek.Kolizja, A.gracz || B.gracz ? .45f : .15f, 1.45f); if (A.gracz || B.gracz) sys.Wibruj(.12f); }
                    A.wstrzas = B.wstrzas = .35f;
                    A.v = Math.Max(0f, A.v - 3f * dt); B.v = Math.Max(0f, B.v - 3f * dt);
                }
            }
    }

    void Kolejnosc()
    {
        foreach (var r in j)
        {
            if (r.skonczyl) continue;
            int okr = r.prog >= 0f ? (int)(r.prog / Dl) : -1;
            if (okr > r.okr && okr >= 1)
            {
                float t = wyscigT - r.okrStart; r.okrStart = wyscigT;
                if (r.najOkr <= 0f || t < r.najOkr) r.najOkr = t;
                if (r.gracz) { ostatniOkrCzas = t; if (t < 14f) sys.Osiagniecie(2, 2); }
                if (okr == Okrazen - 1 && !ostatnieOkr) { ostatnieOkr = true; dzwiek.Graj(BraxPlayDzwiek.Gong, .55f, 1.6f); Komunikat("OSTATNIE OKRĄŻENIE", 1.6f, C(255, 210, 70)); }
                if (okr >= Okrazen)
                {
                    r.skonczyl = true; r.metaCzas = wyscigT; r.miejsce = ++naMecie; if (pierwszaMeta < 0f) pierwszaMeta = wyscigT;
                    if (r.gracz) { dzwiek.Graj(BraxPlayDzwiek.Punkt, .8f); Komunikat(r.miejsce + ". MIEJSCE", 2.4f, r.miejsce == 1 ? C(255, 210, 70) : 0xFFFFFFFFu); sys.Wibruj(.2f); }
                }
            }
            if (okr > r.okr) r.okr = okr;
        }
        // the order: the finished by their places, then by how far (four riders: an insertion sort, nothing allocated)
        for (int i = 1; i < 4; i++)
        {
            int k = kolejnosc[i], m = i - 1;
            while (m >= 0 && Przed(j[k], j[kolejnosc[m]])) { kolejnosc[m + 1] = kolejnosc[m]; m--; }
            kolejnosc[m + 1] = k;
        }
        for (int i = 0; i < 4; i++) if (kolejnosc[i] == 0) pozycja = i + 1;
    }
    static bool Przed(Jezdziec a, Jezdziec b)
    {
        if (a.skonczyl != b.skonczyl) return a.skonczyl;
        if (a.skonczyl) return a.miejsce < b.miejsce;
        return a.prog > b.prog;
    }

    void KoniecBiegu()
    {
        Kolejnosc();
        int[] pk = { 3, 2, 1, 0 };
        for (int m = 0; m < 4; m++)
        {
            var r = j[kolejnosc[m]]; int pt = r.skonczyl ? pk[m] : 0;
            r.pkt[bieg] = pt; r.punkty += pt; r.miejsceBiegu = m + 1;
            if (m == 0 && r.skonczyl) r.wygrane++;
        }
        if (j[0].miejsceBiegu == 1 && j[0].skonczyl) sys.Osiagniecie(2, 0);
        faza = Faza.PoBiegu; fazaT = 0f;
        dzwiek.Graj(j[0].miejsceBiegu == 1 ? BraxPlayDzwiek.Meta : BraxPlayDzwiek.Punkt, .7f);
    }

    void KoniecTurnieju()
    {
        for (int i = 0; i < 4; i++) tabela[i] = i;
        for (int i = 1; i < 4; i++)
        {
            int k = tabela[i], m = i - 1;
            while (m >= 0 && Lepszy(j[k], j[tabela[m]])) { tabela[m + 1] = tabela[m]; m--; }
            tabela[m + 1] = k;
        }
        for (int i = 0; i < 4; i++) if (tabela[i] == 0) turniejMiejsce = i + 1;
        var g = j[0];
        Medal = turniejMiejsce == 1 ? 3 : turniejMiejsce == 2 ? 2 : turniejMiejsce == 3 ? 1 : 0; Wygrana = Medal > 0;
        Wynik = g.punkty * 1000 + g.wygrane * 300 + (4 - turniejMiejsce) * 500 + (g.najOkr > 0f ? (int)Math.Max(0f, (18f - g.najOkr) * 250f) : 0);
        Opis = turniejMiejsce + ". MIEJSCE  •  " + g.punkty + " PKT  •  OKR. " + (g.najOkr > 0f ? Czas(g.najOkr) : "--");
        if (g.najOkr > 0f) sys.CzasNajlepszy(2, g.najOkr);
        sys.Etap(2, g.wygrane);
        if (g.wygrane >= Biegow) sys.Osiagniecie(2, 1);
        if (turniejMiejsce == 1 && trudnosc == 2) sys.Osiagniecie(2, 3);
    }
    static bool Lepszy(Jezdziec a, Jezdziec b)
    {
        if (a.punkty != b.punkty) return a.punkty > b.punkty;
        if (a.wygrane != b.wygrane) return a.wygrane > b.wygrane;
        float ta = a.najOkr > 0f ? a.najOkr : 99f, tb = b.najOkr > 0f ? b.najOkr : 99f;
        return ta < tb;
    }

    // ---- the rivals (and the player in the demo): a line by their style, around the rider ahead, the gas to their grip
    void SI(Jezdziec r, out float gaz, out float skret, out bool ham)
    {
        float p = StartP + r.prog; bool luk = WLuku(p); float doL = DoLuku(p);
        if (luk && !r.wLuku) r.blad = Los(-.03f, .02f) * (trudnosc == 0 ? 1.5f : 1f);
        r.wLuku = luk;
        float cel = luk ? r.linia : doL < 35f ? Lerp(Ogr(r.linia + .1f, 0f, .95f), .45f, doL / 35f) : .45f;
        Jezdziec przed = null; float najbl = 10f;
        foreach (var o in j)
        {
            if (o == r || o.lezy > 0f) continue;
            float dp = Roznica(o.prog - r.prog);
            if (dp > 0f && dp < najbl && Math.Abs(o.l - r.l) < .2f) { najbl = dp; przed = o; }
        }
        gaz = 1f; ham = false;
        if (przed != null && (przed.v < r.v + .8f || najbl < 4f))
        {
            float wew = przed.l - .3f, zew = przed.l + .3f;
            bool ok1 = wew > -.02f && Wolne(r, wew), ok2 = zew < .98f && Wolne(r, zew);
            if (ok1 && (!ok2 || przed.l > .5f || r.agresja < .6f)) cel = wew; else if (ok2) cel = zew; else cel = r.l;
            if (!ok1 && !ok2 && najbl < 3f && przed.v < r.v) gaz = .2f;
        }
        foreach (var o in j)
        {
            if (o == r || o.lezy > 0f) continue;
            if (Math.Abs(Roznica(o.prog - r.prog)) < 2.4f) { float d = r.l - o.l; if (Math.Abs(d) < .16f) cel = r.l + (d >= 0f ? .1f : -.1f); }
        }
        cel = Ogr(cel, 0f, .97f);
        skret = Ogr((cel - r.l) * 6f, -1f, 1f);
        if (luk)
        {
            float vt = Vlim(r.l) * (r.tempo + r.blad);
            gaz = Math.Min(gaz, Ogr((vt - r.v) * .9f + .55f, 0f, 1f));
            if (r.sigma > 44f) { skret = Math.Max(skret, .6f); gaz = Math.Min(gaz, .25f); }
        }
        else
        {
            float vt = Vlim(Ogr(r.linia + .1f, 0f, 1f)) * (r.tempo + .07f), d = 2.2f + .0018f * r.v * r.v;
            if (r.v > vt && (r.v * r.v - vt * vt) / (2f * d) > doL - 3f) gaz = 0f;
        }
    }
    bool Wolne(Jezdziec r, float l)
    {
        foreach (var o in j) { if (o == r || o.lezy > 0f) continue; if (Math.Abs(Roznica(o.prog - r.prog)) < 3.5f && Math.Abs(o.l - l) < .18f) return false; }
        return true;
    }

    // ---- the sound: the player's engine, the pack, the crowd
    void Silniki(BraxPlayWejscie w)
    {
        var g = j[0]; float obr, glos = .5f;
        if (faza == Faza.Karta || faza == Faza.Turniej) { obr = .5f + .03f * (float)Math.Sin(czasAnim * 9f); glos = .22f; }
        else if (faza == Faza.Tasma) obr = .55f + .3f * Math.Max(0f, (float)Math.Sin(czasAnim * 3.3f)) + (w.Trzyma(BraxPlayWejscie.A) ? .2f : 0f);
        else obr = .55f + g.v / Vmax * 1.05f + g.gaz * .12f;
        dzwiek.Petla(BraxPlayDzwiek.PetlaSilnikMoto, g.lezy > 0f ? .08f : glos, obr);
        float najb = 1e9f, vs = 0f;
        for (int i = 1; i < 4; i++) { najb = Math.Min(najb, Math.Abs(Roznica(j[i].prog - g.prog))); vs += j[i].v; }
        dzwiek.Petla(BraxPlayDzwiek.PetlaSilnik2, faza == Faza.Wyscig ? Ogr(.45f - najb / 120f, .12f, .45f) : .14f, .55f + vs / 3f / Vmax * .9f);
        float tlum = faza == Faza.Wyscig ? (wyscigT < 4f || pierwszaMeta >= 0f ? .5f : .22f) : faza == Faza.Turniej || faza == Faza.PoBiegu ? .45f : .25f;
        dzwiek.Petla(BraxPlayDzwiek.PetlaTlum, tlum, 1f);
    }

    // ================================================================ the shale in the air
    const int MaxCz = 720;
    readonly float[] czX = new float[MaxCz], czY = new float[MaxCz], czZ = new float[MaxCz], czVX = new float[MaxCz], czVY = new float[MaxCz], czVZ = new float[MaxCz];
    readonly float[] czZycie = new float[MaxCz], czMax = new float[MaxCz], czR = new float[MaxCz]; readonly byte[] czTyp = new byte[MaxCz]; int czN;
    void Czastka(float x, float y, float z, float vx, float vy, float vz, float rozm, int typ, float zycie)
    {
        if (czN >= MaxCz) return; int i = czN++;
        czX[i] = x; czY[i] = y; czZ[i] = z; czVX[i] = vx; czVY[i] = vy; czVZ[i] = vz; czR[i] = rozm; czTyp[i] = (byte)typ; czZycie[i] = czMax[i] = zycie;
    }
    void Czastki(float dt)
    {
        for (int i = 0; i < czN; i++)
        {
            czZycie[i] -= dt;
            if (czTyp[i] == 0)
            {
                czVY[i] -= G * dt; float k = 1f - 1.1f * dt; czVX[i] *= k; czVZ[i] *= k;
                czX[i] += czVX[i] * dt; czY[i] += czVY[i] * dt; czZ[i] += czVZ[i] * dt;
                if (czY[i] < 0f) czZycie[i] = 0f;
            }
            else
            {
                float k = 1f - 1.3f * dt; czVX[i] *= k; czVY[i] *= k; czVZ[i] *= k;
                czX[i] += czVX[i] * dt; czY[i] += czVY[i] * dt; czZ[i] += czVZ[i] * dt; czR[i] += dt * 1.1f;
            }
            if (czZycie[i] <= 0f)
            {
                int o = --czN;
                czX[i] = czX[o]; czY[i] = czY[o]; czZ[i] = czZ[o]; czVX[i] = czVX[o]; czVY[i] = czVY[o]; czVZ[i] = czVZ[o];
                czZycie[i] = czZycie[o]; czMax[i] = czMax[o]; czR[i] = czR[o]; czTyp[i] = czTyp[o]; i--;
            }
        }
    }
    void Kurz(Jezdziec r, bool luk, float gaz, float dt)
    {
        float th = r.kat + (luk ? r.sigma * .85f * Deg : 0f);
        float fx = (float)Math.Cos(th), fz = (float)Math.Sin(th);
        float tx = r.x - fx * .7f, tz = r.z - fz * .7f;                  // the back tyre on the shale
        float sila = (luk ? .45f + r.sigma / 40f : .2f) * (.25f + gaz) * Ogr(r.v / 20f, 0f, 1.3f);
        r.kurzAkum += sila * dt * 120f;
        float ox_ = (float)Math.Sin(r.kat), oz_ = -(float)Math.Cos(r.kat), bx = -(float)Math.Cos(r.kat), bz = -(float)Math.Sin(r.kat);
        int n = 0;
        while (r.kurzAkum >= 1f)
        {
            r.kurzAkum -= 1f; n++;
            float vb = Los(2f, 8f) * (.4f + .6f * gaz), vo = luk ? Los(2.5f, 8.5f) : Los(-1f, 1.5f);
            Czastka(tx + Los(-.15f, .15f), Los(.05f, .25f), tz + Los(-.15f, .15f), bx * vb + ox_ * vo, Los(1.4f, 4.6f), bz * vb + oz_ * vo, Los(.04f, .1f), 0, 1.2f);
            if (n % 7 == 0) Czastka(tx, .3f, tz, bx * vb * .3f + ox_ * vo * .4f, Los(.3f, .9f), bz * vb * .3f + oz_ * vo * .4f, Los(.35f, .7f), 1, Los(1f, 1.6f));
        }
        if (luk && r.sigma > 12f) Slad(tx, tz, Ogr(r.sigma / 40f, .3f, 1.2f));
    }

    // ================================================================ the ground: made once (and after each heat) as a picture from above
    const float Ppm = 10f, TX0 = -80f, TZ1 = 38f; const int TW = 1600, TH = 760;
    uint[] t0, t1, t2;
    readonly float[] Ruty = new float[14], RutyG = new float[14], RutyF = new float[14];
    byte[] logo; int logoX0, logoX1, logoY0, logoY1;
    readonly byte[] detal = new byte[256 * 256];
    static float H(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFF) / 65535f; } }
    static float Szum(float x, float y)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        float a = H(ix, iy), b = H(ix + 1, iy), c = H(ix, iy + 1), d = H(ix + 1, iy + 1);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }
    static float Swiatlo(float x, float z)
    {
        // the floodlights' pools (the masts behind the bends and the far stand), the main stand's side darker
        float L = .6f;
        L += .2f * (float)Math.Exp(-((x + 62f) * (x + 62f) + z * z) / 1500f) + .2f * (float)Math.Exp(-((x - 62f) * (x - 62f) + z * z) / 1500f);
        L += .14f * (float)Math.Exp(-((x + 30f) * (x + 30f) + (z - 18f) * (z - 18f)) / 1300f) + .14f * (float)Math.Exp(-((x - 30f) * (x - 30f) + (z - 18f) * (z - 18f)) / 1300f);
        L += .12f * (float)Math.Exp(-(x * x + (z + 10f) * (z + 10f)) / 1400f);
        return Math.Min(1.05f, L);
    }
    void Tor()
    {
        if (t0 == null) { t0 = new uint[TW * TH]; t1 = new uint[(TW / 2) * (TH / 2)]; t2 = new uint[(TW / 4) * (TH / 4)]; }
        for (int v = 0; v < TH; v++)
        {
            float z = TZ1 - (v + .5f) / Ppm;
            for (int u = 0; u < TW; u++) t0[v * TW + u] = Grunt(TX0 + (u + .5f) / Ppm, z, u, v);
        }
        Zmniejsz(t0, TW, TH, t1); Zmniejsz(t1, TW / 2, TH / 2, t2);
    }
    static void Zmniejsz(uint[] a, int w, int h, uint[] b)
    {
        int w2 = w / 2, h2 = h / 2;
        for (int y = 0; y < h2; y++)
            for (int x = 0; x < w2; x++)
            {
                uint p0 = a[2 * y * w + 2 * x], p1 = a[2 * y * w + 2 * x + 1], p2 = a[(2 * y + 1) * w + 2 * x], p3 = a[(2 * y + 1) * w + 2 * x + 1];
                uint r = ((p0 & 255) + (p1 & 255) + (p2 & 255) + (p3 & 255)) >> 2, g = ((p0 >> 8 & 255) + (p1 >> 8 & 255) + (p2 >> 8 & 255) + (p3 >> 8 & 255)) >> 2,
                     bb = ((p0 >> 16 & 255) + (p1 >> 16 & 255) + (p2 >> 16 & 255) + (p3 >> 16 & 255)) >> 2;
                b[y * w2 + x] = r | g << 8 | bb << 16 | 0xFF000000u;
            }
    }
    uint Grunt(float x, float z, int u, int v)
    {
        float ax = Math.Abs(x), dx = ax - Prosta * .5f; bool luk = dx > 0f;
        float r = luk ? (float)Math.Sqrt(dx * dx + z * z) : Math.Abs(z);
        float L = Swiatlo(x, z), ziarno = H(u, v), plama = Szum(x * .35f, z * .35f);
        float cr, cg, cb;
        if (r < R0 - .35f)
        {
            // the infield: mown stripes, the BRAXHORN mown lighter across it
            float pas = (((int)Math.Floor((x + 300f) / 6f)) & 1) == 0 ? 1.07f : .93f, t = pas * (.93f + .1f * plama) * (.95f + .08f * ziarno);
            if (ax < 26f && Math.Abs(z) < 10f && logo != null)
            {
                int ex = logoX0 + (int)((x + 26f) / 52f * (logoX1 - logoX0)), ey = logoY0 + (int)((10f - z) / 20f * (logoY1 - logoY0));
                if (ex >= 0 && ex < BraxPlayEkran.W && ey >= 0 && ey < BraxPlayEkran.H) t *= 1f + .28f * logo[ey * BraxPlayEkran.W + ex] / 255f;
            }
            cr = 50f * t; cg = 104f * t; cb = 48f * t;
        }
        else if (r < R0) { float t = .9f + .15f * ziarno; cr = 84f * t; cg = 86f * t; cb = 82f * t; }                       // the kerb
        else if (r < R0 + .22f) { float t = .88f + .12f * ziarno; cr = 228f * t; cg = 226f * t; cb = 216f * t; }              // the white line
        else if (r < R0 + Szer)
        {
            float l = (r - R0 - .8f) / SzerPasa, d = (l - .5f) / .34f, ubity = (float)Math.Exp(-d * d), luzny = Ogr((l - .72f) / .3f, 0f, 1f);
            float t = (1f - .13f * ubity + .09f * luzny) * (.92f + .14f * plama) * (1f + (ziarno - .5f) * (.1f + .14f * luzny - .05f * ubity));
            float w = luk ? 1f : Ogr(1f - (Prosta * .5f - ax) / 26f, 0f, 1f);
            if (w > 0f)
            {
                float kat = (float)Math.Atan2(z, dx);
                for (int k = 0; k < Ruty.Length; k++)
                {
                    float rk = R(Ruty[k]) + .28f * (float)Math.Sin(kat * 2.3f + RutyF[k]);
                    float q = (r - rk) / .07f; if (q > -3.5f && q < 3.5f) t *= 1f - .2f * RutyG[k] * w * (float)Math.Exp(-q * q);
                }
            }
            cr = 160f * t; cg = 93f * t; cb = 60f * t;
            if (luzny > 0f) { cr += 14f * luzny; cg += 10f * luzny; cb += 8f * luzny; }
            // the start line across the home straight, the 15 metres' handicap line dashed
            if (!luk && z < 0f && Math.Abs(x) < .09f) { cr = 232f; cg = 230f; cb = 222f; }
            if (!luk && z < 0f && Math.Abs(x + 15f) < .07f && (((int)(r * 2f)) & 1) == 0) { cr = cr * .3f + 160f; cg = cg * .3f + 158f; cb = cb * .3f + 152f; }
        }
        else if (r < R0 + Szer + .8f) { float t = .9f + .1f * ziarno; cr = 34f * t; cg = 34f * t; cb = 38f * t; }            // under the air fence
        else if (r < R0 + Szer + 3.4f) { float t = (.86f + .14f * ziarno) * (.95f + .1f * plama); cr = 86f * t; cg = 88f * t; cb = 92f * t; }   // the walkway
        else { float t = (.85f + .15f * ziarno) * (.9f + .2f * plama); cr = 30f * t; cg = 54f * t; cb = 34f * t; L *= .8f; }
        return BraxPlayEkran.C((int)(cr * L), (int)(cg * L), (int)(cb * L));
    }
    /// <summary>A tyre's groove written into the ground (the full picture and its first half size).</summary>
    void Slad(float x, float z, float sila)
    {
        int u = (int)((x - TX0) * Ppm), v = (int)((TZ1 - z) * Ppm);
        if (u < 1 || v < 1 || u >= TW - 1 || v >= TH - 1) return;
        float k = 1f - .045f * sila;
        for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++) Ciemniej(t0, (v + dy) * TW + u + dx, k);
        Ciemniej(t1, (v / 2) * (TW / 2) + u / 2, 1f - .02f * sila);
    }
    static void Ciemniej(uint[] t, int i, float k)
    {
        uint p = t[i]; int r = (int)(p & 255), g = (int)(p >> 8 & 255), b = (int)(p >> 16 & 255);
        if (r < 70) return;
        t[i] = (uint)((int)(r * k) | (int)(g * k) << 8 | (int)(b * k) << 16) | 0xFF000000u;
    }

    // ================================================================ the pictures made once: the crowd, the city behind, the logo's mask
    BraxPlayObraz tlum, panorama;
    void Grafika()
    {
        var e = ekran; e.BezKlipu(); e.ox = e.oy = 0f;
        for (int i = 0; i < detal.Length; i++) detal[i] = (byte)(H(i & 255, i >> 8) * 255f);
        // the crowd: rows of seats, people in the clubs' colours, scarves and flags
        e.Czysc(C(20, 22, 30));
        uint[] ubrania = { C(30, 30, 34), C(200, 30, 36), C(236, 236, 236), C(24, 24, 26), C(240, 184, 40), C(40, 70, 170), C(60, 64, 72), C(150, 30, 40), C(90, 90, 96) };
        uint[] skora = { C(232, 190, 160), C(210, 160, 120), C(160, 110, 80), C(240, 205, 180) };
        for (int row = 0; row < 16; row++)
        {
            float y0 = 8 + row * 12f;
            e.Prost(0, y0 + 8, 960, 3, C(42, 44, 56));
            for (float x = 3; x < 960; x += Los(6.5f, 9.5f))
            {
                if (Los() < .1f) continue;
                uint u = ubrania[(int)(Los() * ubrania.Length)];
                e.Zaokr(x - 3.2f, y0 + 2.5f, 6.4f, 7f, 2.5f, u);
                e.Kolo(x, y0 + 1.2f, 2.3f, skora[(int)(Los() * skora.Length)]);
                if (Los() < .12f) e.Linia(x + 2f, y0 + 3f, x + 3.5f, y0 - 4f, 1.6f, u);                        // an arm up
                if (Los() < .015f) Flaga(e, x, y0 - 8f);
            }
        }
        tlum = Kopia(e, 0, 0, 960, 200);
        // the city behind the stadium: towers with lit windows, the red bridge's towers far right
        e.Czysc(0x00000000u);
        for (int k = 0; k < 960; k++) e.px[k] = 0;
        for (int y = 0; y < 110; y++) for (int x = 0; x < 960; x++) e.px[y * 960 + x] = 0x00000000u;
        float bxp = 0f;
        while (bxp < 960f)
        {
            float w = Los(18f, 46f), h = Los(24f, 100f);
            e.Prost(bxp, 110 - h, w, h, C(16, 18, 32));
            for (float wy = 110 - h + 5; wy < 106; wy += 6)
                for (float wx = bxp + 3; wx < bxp + w - 3; wx += 5)
                    if (Los() < .3f) e.Prost(wx, wy, 2, 3, Los() < .7f ? C(255, 214, 150, 200) : C(170, 210, 255, 180));
            if (h > 80f) e.Kolo(bxp + w * .5f, 110 - h - 2, 1.6f, C(255, 40, 40));
            bxp += w + Los(0f, 6f);
        }
        for (int k = 0; k < 2; k++) { float mx = 760 + k * 120; e.Prost(mx, 30, 5, 80, C(150, 30, 34)); e.Kolo(mx + 2.5f, 30, 2f, C(255, 50, 50)); }
        for (int s = 0; s < 14; s++) { float t = s / 13f; e.Linia(762 + t * 120, 32 + (float)Math.Sin(t * Math.PI) * 26f, 762 + t * 120, 74, 1f, C(150, 30, 34, 160)); }
        e.Linia(700, 74, 960, 74, 3f, C(120, 26, 30));
        panorama = Kopia(e, 0, 0, 960, 110);
        // the infield's BRAXHORN: drawn by the font, kept as a mask
        e.Czysc(0xFF000000u);
        var f = sys.F("bi110");
        if (f != null)
        {
            f.Pisz(e, "BRAXHORN", 480, 200, 0xFFFFFFFFu, 1f, 0);
            logo = new byte[BraxPlayEkran.W * BraxPlayEkran.H]; logoX0 = 960; logoX1 = 0; logoY0 = 540; logoY1 = 0;
            for (int i = 0; i < logo.Length; i++)
            {
                byte m = (byte)(e.px[i] & 255); logo[i] = m;
                if (m > 60) { int x = i % 960, y = i / 960; logoX0 = Math.Min(logoX0, x); logoX1 = Math.Max(logoX1, x); logoY0 = Math.Min(logoY0, y); logoY1 = Math.Max(logoY1, y); }
            }
            if (logoX1 <= logoX0) logo = null;
        }
        e.Czysc(0xFF000000u);
    }
    void Flaga(BraxPlayEkran e, float x, float y)
    {
        e.Linia(x, y + 10, x, y - 6, 1.2f, C(200, 200, 200));
        bool brax = Los() < .5f;
        e.Prost(x, y - 6, 14, 4, brax ? C(24, 24, 26) : C(236, 236, 236)); e.Prost(x, y - 2, 14, 4, brax ? C(240, 184, 40) : C(210, 30, 40));
    }
    static BraxPlayObraz Kopia(BraxPlayEkran e, int x0, int y0, int w, int h)
    {
        var o = new BraxPlayObraz(w, h);
        for (int y = 0; y < h; y++) Array.Copy(e.px, (y0 + y) * BraxPlayEkran.W + x0, o.p, y * w, w);
        return o;
    }

    // ================================================================ the camera: a wide shot before the heat, the tapes from the front, then
    // behind the rider (owner 08:06: "dobrze kamera ustawiona, żeby było wiadomo jak jechać") - it turns with him in the bends
    float camTx, camTz, camKat = 1.5708f, camD = 125f, camH = 38f, camF = 800f;
    float kx, ky, kz, hx, hz, cp, sp, Fk, pitch; const float CY = 300f;
    void Kamera(float dt, bool od)
    {
        float tx, tz, kat, d, h, f;
        switch (faza)
        {
            case Faza.Karta: case Faza.Turniej: tx = 0f; tz = 2f; kat = 1.5708f + (float)Math.Sin(czasAnim * .12f) * .3f; d = 125f; h = 38f; f = 800f; break;
            case Faza.Tasma: { float x, z, k; Punkt(StartP, R(.48f), out x, out z, out k); tx = x - 1.6f; tz = z; kat = (float)Math.PI - .5f; d = 13f; h = 3.4f; f = 720f; break; }
            default:
                {
                    var g = j[0];
                    tx = g.x + (float)Math.Cos(g.kat) * 10f; tz = g.z + (float)Math.Sin(g.kat) * 10f; kat = g.kat; d = 19f; h = 4.2f; f = 820f;
                    if (faza == Faza.PoBiegu) { kat = g.kat + 1.3f; d = 15f; h = 7f; }
                    break;
                }
        }
        bool jazda = faza == Faza.Wyscig;
        float k1 = od ? 1f : Math.Min(1f, dt * (jazda ? 10f : 3.2f)), k2 = od ? 1f : Math.Min(1f, dt * 1.6f);
        float dk = kat - camKat; while (dk > Math.PI) dk -= 6.2832f; while (dk < -Math.PI) dk += 6.2832f;
        camKat += dk * (jazda ? (od ? 1f : Math.Min(1f, dt * 4.5f)) : k2);
        camTx += (tx - camTx) * k1; camTz += (tz - camTz) * k1; camD += (d - camD) * k2; camH += (h - camH) * k2; camF += (f - camF) * k2;
    }
    void UstawKamere()
    {
        hx = (float)Math.Cos(camKat); hz = (float)Math.Sin(camKat);
        kx = camTx - hx * camD; kz = camTz - hz * camD; ky = camH;
        pitch = (float)Math.Atan2(camH, camD); cp = (float)Math.Cos(pitch); sp = (float)Math.Sin(pitch); Fk = camF;
    }
    // forward = (hx cp, -sp, hz cp), up = (hx sp, cp, hz sp), right = (hz, 0, -hx)
    bool Rzut(float x, float y, float z, out float sx, out float sy, out float d)
    {
        float dx = x - kx, dy = y - ky, dz = z - kz, f = dx * hx + dz * hz;
        float xc = dx * hz - dz * hx, yc = f * sp + dy * cp, zc = f * cp - dy * sp;
        d = zc; if (zc < .4f) { sx = sy = 0f; return false; }
        sx = 480f + Fk * xc / zc; sy = CY - Fk * yc / zc; return true;
    }

    // ================================================================ drawing
    public override void Rysuj(BraxPlayEkran e)
    {
        e.BezKlipu(); e.ox = e.oy = 0f;
        UstawKamere();
        Niebo(e);
        Ziemia(e);
        Maszty(e, true);
        Trybuna(e, 1f); Trybuna(e, -1f);
        BandaRysuj(e, true);
        Cienie(e);
        Obiekty(e);
        BandaRysuj(e, false);
        Swiatla(e);
        switch (faza)
        {
            case Faza.Karta: KartaBiegu(e); break;
            case Faza.Tasma: HudTasma(e); break;
            case Faza.Wyscig: Hud(e); break;
            case Faza.PoBiegu: Hud(e); WynikBiegu(e); break;
            case Faza.Turniej: Klasyfikacja(e); break;
        }
    }

    float Horyzont => CY - Fk * (float)Math.Tan(pitch);

    void Niebo(BraxPlayEkran e)
    {
        float hz_ = Horyzont; if (hz_ <= 0f) return;
        float kc = (float)Math.Atan2(hz, hx);
        e.GradientV(0, 0, 960, hz_ + 2, C(6, 8, 20), C(30, 30, 58));
        for (int k = 0; k < 90; k++)
        {
            float x = (H(k, 7) * 3000f - kc * Fk * .5f) % 3000f; if (x < 0f) x += 3000f; x -= 1000f;
            float y = H(k, 9) * hz_ * .8f; if (x > -2f && x < 962f) e.Prost(x, y, 1.5f, 1.5f, C(220, 225, 255, 90 + (int)(120 * H(k, 3))));
        }
        float da = 1.1f - kc; while (da > Math.PI) da -= 6.2832f; while (da < -Math.PI) da += 6.2832f;
        if (Math.Abs(da) < 1.1f) { float mx = 480f + Fk * (float)Math.Tan(da); e.Blask(mx, hz_ * .3f, 26f, C(255, 250, 230, 120)); e.Kolo(mx, hz_ * .3f, 9f, C(250, 246, 230)); }
        float tile = (float)Math.PI * Fk, sc = tile / 960f / 1.6f, ph = panorama.h * sc, off = (-kc * Fk) % tile; if (off > 0f) off -= tile;
        for (float x = off; x < 960f; x += tile) e.ObrazSkala(panorama, 0, 0, panorama.w, panorama.h, x, hz_ - ph + 2f, tile * .8f, ph);
    }

    void Ziemia(BraxPlayEkran e)
    {
        var px = e.px; const int W = BraxPlayEkran.W, Hh = BraxPlayEkran.H;
        uint poza = C(22, 40, 26);
        for (int y = 0; y < Hh; y++)
        {
            float b = (CY - (y + .5f)) / Fk, dyr = -sp + b * cp;
            if (dyr > -.0015f) continue;
            float lam = -ky / dyr, q = cp + b * sp, krok = lam / Fk;
            float wx = kx + lam * hx * q + (.5f - 480f) * krok * hz, wz = kz + lam * hz * q - (.5f - 480f) * krok * hx, dX = krok * hz, dZ = -krok * hx;
            float mgla = Ogr((lam - 90f) / 170f, 0f, .5f); int mg = (int)(mgla * 256f), mg1 = 256 - mg, fr = 16 * mg, fg = 16 * mg, fb = 26 * mg;
            float tx = krok * Ppm; int lvl = tx > 2.2f ? 2 : tx > 1.1f ? 1 : 0;
            uint[] m = lvl == 0 ? t0 : lvl == 1 ? t1 : t2; int mw = TW >> lvl, mh = TH >> lvl; float s_ = Ppm / (1 << lvl);
            float u = (wx - TX0) * s_ - .5f, v = (TZ1 - wz) * s_ - .5f, du = dX * s_, dv = -dZ * s_;
            int i = y * W;
            bool blisko = lvl == 0 && tx < .8f;
            for (int x = 0; x < W; x++, i++, u += du, v += dv, wx += dX, wz += dZ)
            {
                int iu = (int)Math.Floor(u), iv = (int)Math.Floor(v);
                if (iu < 0 || iv < 0 || iu >= mw - 1 || iv >= mh - 1) { px[i] = poza; continue; }
                uint p;
                if (blisko)
                {
                    int fx = (int)((u - iu) * 256f), fy = (int)((v - iv) * 256f), fx1 = 256 - fx, fy1 = 256 - fy, r0 = iv * mw + iu;
                    uint a = m[r0], bq = m[r0 + 1], c = m[r0 + mw], d = m[r0 + mw + 1];
                    int rr = (((int)(a & 255) * fx1 + (int)(bq & 255) * fx) * fy1 + ((int)(c & 255) * fx1 + (int)(d & 255) * fx) * fy) >> 16;
                    int gg = (((int)(a >> 8 & 255) * fx1 + (int)(bq >> 8 & 255) * fx) * fy1 + ((int)(c >> 8 & 255) * fx1 + (int)(d >> 8 & 255) * fx) * fy) >> 16;
                    int bb = (((int)(a >> 16 & 255) * fx1 + (int)(bq >> 16 & 255) * fx) * fy1 + ((int)(c >> 16 & 255) * fx1 + (int)(d >> 16 & 255) * fx) * fy) >> 16;
                    int dt_ = 216 + (detal[(((int)(wx * 40f)) & 255) | (((int)(wz * 40f)) & 255) << 8] >> 2);
                    rr = rr * dt_ >> 8; gg = gg * dt_ >> 8; bb = bb * dt_ >> 8;
                    p = (uint)(Math.Min(255, rr) | Math.Min(255, gg) << 8 | Math.Min(255, bb) << 16) | 0xFF000000u;
                }
                else p = m[iv * mw + iu];
                if (mg > 0) p = (uint)(((int)(p & 255) * mg1 + fr) >> 8 | (((int)(p >> 8 & 255) * mg1 + fg) >> 8) << 8 | (((int)(p >> 16 & 255) * mg1 + fb) >> 8) << 16) | 0xFF000000u;
                px[i] = p;
            }
        }
    }

    // ---- a few helpers for the 3D bits
    readonly float[] qx = new float[260], qy = new float[260];
    bool Kwad(BraxPlayEkran e, float x0, float y0, float z0, float x1, float y1, float z1, float x2, float y2, float z2, float x3, float y3, float z3, uint c)
    {
        float d;
        if (!Rzut(x0, y0, z0, out qx[0], out qy[0], out d) || !Rzut(x1, y1, z1, out qx[1], out qy[1], out d) ||
            !Rzut(x2, y2, z2, out qx[2], out qy[2], out d) || !Rzut(x3, y3, z3, out qx[3], out qy[3], out d)) return false;
        e.Czworokat(qx[0], qy[0], qx[1], qy[1], qx[2], qy[2], qx[3], qy[3], c); return true;
    }
    void Slup(BraxPlayEkran e, float x, float z, float y0, float y1, float gr, uint c)
    {
        float ax, ay, bx, by, d;
        if (!Rzut(x, y0, z, out ax, out ay, out d) || !Rzut(x, y1, z, out bx, out by, out d)) return;
        e.Linia(ax, ay, bx, by, Math.Max(1f, gr * Fk / d), c);
    }

    // ---- the two stands (north and south): their roofs, the crowd on the seats in cells (any turn of the camera), the boards,
    // BRAXHORN DIRT ARENA on the roof's edge, the big screen over the north one
    const float TrX0 = -66f, TrX1 = 66f, TrZp = 40f, TrZt = 51f, TrYp = 1.6f, TrYt = 10.6f;
    void Trybuna(BraxPlayEkran e, float st)
    {
        if (st * kz > TrZp - 1f) return;                                   // behind it (the wide shot from the south)
        float Zp = st * TrZp, Zt = st * TrZt;
        Kwad(e, TrX0, TrYt, Zt, TrX1, TrYt, Zt, TrX1, 13.4f, Zt, TrX0, 13.4f, Zt, C(24, 26, 34));
        const int N = 12, M = 16;
        for (int k = N - 1; k >= 0; k--)
        {
            float t0_ = k / (float)N, t1_ = (k + 1f) / N, jas = .55f + .45f * t0_;
            float za = st * (TrZp + .5f + (TrZt - TrZp - .5f) * t0_), ya = TrYp + (TrYt - TrYp) * t0_, zb = st * (TrZp + .5f + (TrZt - TrZp - .5f) * t1_), yb = TrYp + (TrYt - TrYp) * t1_;
            uint barwa = C((int)(255 * jas), (int)(255 * jas), (int)(255 * jas));
            float srcY = ((N - 1 - k + (st < 0f ? 5 : 0)) % N) / (float)N * tlum.h, srcH = tlum.h / (float)N;
            for (int c = 0; c < M; c++)
            {
                float xa = TrX0 + (TrX1 - TrX0) * c / M, xb = TrX0 + (TrX1 - TrX0) * (c + 1) / M, d;
                if (!Rzut(xa, ya, za, out qx[0], out qy[0], out d) || !Rzut(xb, ya, za, out qx[1], out qy[1], out d) ||
                    !Rzut(xb, yb, zb, out qx[2], out qy[2], out d) || !Rzut(xa, yb, zb, out qx[3], out qy[3], out d)) continue;
                float mnx = Math.Min(Math.Min(qx[0], qx[1]), Math.Min(qx[2], qx[3])), mxx = Math.Max(Math.Max(qx[0], qx[1]), Math.Max(qx[2], qx[3]));
                float mny = Math.Min(Math.Min(qy[0], qy[1]), Math.Min(qy[2], qy[3])), mxy = Math.Max(Math.Max(qy[0], qy[1]), Math.Max(qy[2], qy[3]));
                if (mxx < 0f || mnx > 960f || mxy < 0f || mny > 540f || mxx - mnx > 700f || mxy - mny > 400f) continue;
                int cc = (c + (st < 0f ? 3 : 0)) % 8;
                e.ObrazSkala(tlum, cc * tlum.w / 8f, srcY, tlum.w / 8f, srcH, mnx, mny, mxx - mnx + .7f, mxy - mny + .7f, 1f, barwa, false, (c & 8) != 0);
            }
        }
        if (st > 0f)
            for (int k = 0; k < 3; k++)
            {
                float t = (czasAnim * 3.7f + k * .37f) % 1f; int n = (int)(czasAnim * 3.7f + k * .37f);
                float fx = TrX0 + H(n, k) * (TrX1 - TrX0), ft = H(n, k + 5), sx, sy, d;
                if (t < .25f && Rzut(fx, TrYp + (TrYt - TrYp) * ft, st * (TrZp + .5f + (TrZt - TrZp) * ft), out sx, out sy, out d)) e.Blask(sx, sy, 7f, C(255, 255, 255, 200));
            }
        // the front wall and its boards
        Kwad(e, TrX0, 0f, Zp, TrX1, 0f, Zp, TrX1, TrYp, Zp, TrX0, TrYp, Zp, C(30, 32, 40));
        string[] rek = { "BRAXHORN", "PULS CLUB", "KASYNO T11", "BRAXHORN PLAY", "AQUAPARK", "BRAXHORN" };
        uint[] tla = { C(196, 28, 36), C(22, 22, 26), C(24, 60, 170), C(236, 236, 236), C(20, 120, 150), C(196, 28, 36) };
        for (int k = 0; k < 6; k++)
        {
            float x0 = TrX0 + 2f + k * 22f, x1 = x0 + 20f, zz = Zp - st * .05f;
            Kwad(e, x0, .25f, zz, x1, .25f, zz, x1, 1.35f, zz, x0, 1.35f, zz, tla[k]);
            Napis(e, rek[k], (x0 + x1) * .5f, .8f, zz - st * .01f, 1.0f, 20f, tla[k] == C(236, 236, 236) ? C(20, 20, 24) : k == 1 ? C(240, 184, 40) : 0xFFFFFFFFu);
        }
        // the roof: its top, its fascia with the name, the end walls
        float zf = st * 38.5f, zr = st * 52f;
        Kwad(e, TrX0 - 2f, 14f, zf, TrX1 + 2f, 14f, zf, TrX1 + 2f, 14.2f, zr, TrX0 - 2f, 14.2f, zr, C(46, 48, 58));
        Kwad(e, TrX0 - 2f, 13f, zf, TrX1 + 2f, 13f, zf, TrX1 + 2f, 14f, zf, TrX0 - 2f, 14f, zf, C(14, 14, 18));
        Napis(e, "BRAXHORN  DIRT  ARENA", 0f, 13.5f, zf - st * .05f, .85f, 60f, C(255, 210, 70));
        Kwad(e, TrX0, 0f, Zp, TrX0, 0f, Zt, TrX0, 14f, Zt, TrX0, 14f, zf, C(28, 30, 38));
        Kwad(e, TrX1, 0f, Zp, TrX1, 0f, Zt, TrX1, 14f, Zt, TrX1, 14f, zf, C(28, 30, 38));
        if (st < 0f) return;
        if (Kwad(e, -62f, 14.6f, 40f, -40f, 14.6f, 40f, -40f, 24f, 40f, -62f, 24f, 40f, C(10, 10, 14)))
        {
            Kwad(e, -61.3f, 15.2f, 39.95f, -40.7f, 15.2f, 39.95f, -40.7f, 23.4f, 39.95f, -61.3f, 23.4f, 39.95f, C(20, 24, 44));
            Napis(e, "BIEG " + (bieg + 1) + " / " + Biegow, -51f, 22f, 39.9f, 1.5f, 19f, C(255, 210, 70));
            for (int m = 0; m < 4; m++) { var r = j[kolejnosc[m]]; Napis(e, (m + 1) + ". " + r.imie, -51f, 19.8f - m * 1.4f, 39.9f, 1.1f, 18f, r.kask); }
            Slup(e, -58f, 40.2f, 0f, 14.6f, .5f, C(40, 42, 50)); Slup(e, -44f, 40.2f, 0f, 14.6f, .5f, C(40, 42, 50));
        }
    }
    /// <summary>Text standing in the world at (x, y, z), h metres tall, no wider than maxW metres.</summary>
    void Napis(BraxPlayEkran e, string s, float x, float y, float z, float h, float maxW, uint c)
    {
        float sx, sy, d; if (!Rzut(x, y, z, out sx, out sy, out d)) return;
        float px = h * Fk / d; if (px < 6f || sx < -300f || sx > 1260f) return;
        var f = px > 30f ? sys.F("bi44") : sys.F("sb22"); if (f == null) return;
        float sk = px / f.rozmiar * 1.25f, wmax = maxW * Fk / d, w_ = f.Szerokosc(s, sk);
        if (w_ > wmax) sk *= wmax / w_;
        f.Pisz(e, s, sx, sy - f.rozmiar * sk * .62f, c, sk, 0);
    }

    // ---- the floodlight masts (behind the far stand: before it; behind the bends: with the riders by depth)
    static readonly float[] MasztX = { -50f, 0f, 50f, -94f, 94f, -50f, 0f, 50f }, MasztZ = { 58f, 60f, 58f, 2f, 2f, -58f, -60f, -58f };
    void Maszty(BraxPlayEkran e, bool dalekie)
    {
        for (int k = 0; k < MasztX.Length; k++) if ((k < 3 || k > 4) == dalekie) Maszt(e, k);
    }
    void Maszt(BraxPlayEkran e, int k)
    {
        float x = MasztX[k], z = MasztZ[k];
        Slup(e, x, z, 0f, 30f, .9f, C(44, 46, 56));
        float d; float ax, ay, bx, by;
        if (Rzut(x - 3f, 31.5f, z, out ax, out ay, out d) && Rzut(x + 3f, 29f, z, out bx, out by, out d)) e.Prost(ax, ay, bx - ax, by - ay, C(30, 32, 40));
    }

    // ---- the air fence: the far half (its inner side seen) before the riders, the near half (its back) after them, see-through
    const int NB = 120;
    readonly float[] bX = new float[NB], bZ = new float[NB], bNx = new float[NB], bNz = new float[NB], bS = new float[NB];
    void Banda_()
    {
        float s = 0f;
        for (int i = 0; i < NB; i++)
        {
            float kat; Punkt(i * Dl / NB, Banda, out bX[i], out bZ[i], out kat);
            float cx = Ogr(bX[i], -Prosta * .5f, Prosta * .5f), nx = bX[i] - cx, nz = bZ[i], n = (float)Math.Sqrt(nx * nx + nz * nz);
            bNx[i] = nx / n; bNz[i] = nz / n;
            if (i > 0) s += (float)Math.Sqrt((bX[i] - bX[i - 1]) * (bX[i] - bX[i - 1]) + (bZ[i] - bZ[i - 1]) * (bZ[i] - bZ[i - 1]));
            bS[i] = s;
        }
    }
    static readonly string[] Reklamy = { "BRAXHORN", "PULS CLUB", "BRAXHORN PLAY", "KASYNO T11", "AQUAPARK", "MARKET BRAXHORN", "BRAXHORN VISION" };
    readonly bool[] bDalsza = new bool[NB];
    void BandaRysuj(BraxPlayEkran e, bool dalsza)
    {
        const float Hb = 1.25f;
        for (int i = 0; i < NB; i++) bDalsza[i] = (bX[i] - kx) * bNx[i] + (bZ[i] - kz) * bNz[i] > 0f;
        if (!dalsza)
        {
            // the near half: one see-through band (its top along, its foot back), no joints overlapping
            int st = -1; for (int i = 0; i < NB; i++) if (!bDalsza[i] && bDalsza[(i + NB - 1) % NB]) { st = i; break; }
            if (st < 0) return;
            int n = 0, m = 0; float d;
            for (int k = 0; k < NB && !bDalsza[(st + k) % NB]; k++) m++;
            if (m < 2 || 2 * m + 2 > qx.Length) return;
            for (int k = 0; k <= m && n < qx.Length; k++) { int i = (st + Math.Min(k, m - 1)) % NB; if (!Rzut(bX[i], Hb, bZ[i], out qx[n], out qy[n], out d)) return; n++; }
            for (int k = m - 1; k >= 0; k--) { int i = (st + k) % NB; if (!Rzut(bX[i], 0f, bZ[i], out qx[n], out qy[n], out d)) return; n++; }
            e.Wielokat(qx, qy, n, C(40, 44, 58, 170));
            for (int k = 0; k + 1 < m; k++) e.Linia(qx[k], qy[k], qx[k + 1], qy[k + 1], 1.5f, C(200, 30, 38, 200));
            return;
        }
        // the panels: each its colour, the far ones with their names
        for (int i = 0; i < NB; i++)
        {
            int n = (i + 1) % NB; if (bDalsza[i] != dalsza || bDalsza[n] != dalsza) continue;
            int panel = (int)(bS[i] / 7.5f);
            uint c;
            if (!dalsza) c = C(44, 48, 62, 150);
            else c = (panel % 3) == 0 ? C(200, 30, 38) : (panel % 3) == 1 ? C(238, 238, 238) : C(24, 24, 28);
            float d;
            if (!Rzut(bX[i], 0f, bZ[i], out qx[0], out qy[0], out d) || !Rzut(bX[n], 0f, bZ[n], out qx[1], out qy[1], out d) ||
                !Rzut(bX[n], Hb, bZ[n], out qx[2], out qy[2], out d) || !Rzut(bX[i], Hb, bZ[i], out qx[3], out qy[3], out d)) continue;
            if (Math.Max(qx[0], qx[1]) < -10f || Math.Min(qx[0], qx[1]) > 970f) continue;
            // a hair of overlap so the joints don't show
            float ex = (qx[1] - qx[0]) * .04f, ey = (qy[1] - qy[0]) * .04f;
            e.Czworokat(qx[0] - ex, qy[0] - ey, qx[1] + ex, qy[1] + ey, qx[2] + ex, qy[2] + ey, qx[3] - ex, qy[3] - ey, c);
            if (dalsza) e.Linia(qx[3], qy[3], qx[2], qy[2], Math.Max(1f, .12f * Fk / d), C(255, 255, 255, 120));
        }
        if (!dalsza) return;
        for (int i = 0; i < NB; i++)
        {
            int panel = (int)(bS[i] / 7.5f), pierwszy = i == 0 ? -1 : (int)(bS[i - 1] / 7.5f);
            if (panel == pierwszy || !bDalsza[i]) continue;
            // the panel's middle (3.75 m on) and its ends on the screen: the name only as wide as the board shows
            int k = i, kk = i; while (k + 1 < NB && bS[k + 1] - bS[i] < 3.75f) k++; while (kk + 1 < NB && bS[kk + 1] - bS[i] < 7.2f) kk++;
            float ax, ay, bx_, by_, cx, cy, d;
            if (!Rzut(bX[i], .62f, bZ[i], out ax, out ay, out d) || !Rzut(bX[kk], .62f, bZ[kk], out bx_, out by_, out d) || !Rzut(bX[k], .62f, bZ[k], out cx, out cy, out d)) continue;
            float szer = Math.Abs(bx_ - ax), wys = .72f * Fk / d;
            if (szer < 34f || szer < wys * 2.2f || Math.Abs(by_ - ay) > szer * .35f) continue;           // seen edge-on, or slanted
            uint c = (panel % 3) == 1 ? C(24, 24, 28) : (panel % 3) == 0 ? 0xFFFFFFFFu : C(240, 184, 40);
            var f = wys > 30f ? sys.F("bi44") : sys.F("sb22"); if (f == null) continue;
            string t = Reklamy[panel % Reklamy.Length]; float sk = wys / f.rozmiar * 1.2f, tw = f.Szerokosc(t, sk);
            if (tw > szer * .86f) sk *= szer * .86f / tw;
            f.Pisz(e, t, cx, cy - f.rozmiar * sk * .62f, c, sk, 0);
        }
    }

    // ---- the shadows under the riders (the floodlights from the far side: towards the camera a little)
    void Cienie(BraxPlayEkran e)
    {
        foreach (var r in j)
        {
            float th = r.kat + (r.lezy > 0f ? .9f : r.sigma * .85f * Deg), fx = (float)Math.Cos(th), fz = (float)Math.Sin(th), lx = -fz, lz = fx;
            float rx = r.lezy > 0f ? 1.3f : 1.15f, rz = r.lezy > 0f ? .9f : .5f, cx = r.x + .3f * (float)Math.Sin(r.przechyl * Deg) * lx, cz = r.z - .35f;
            int n = 0; bool ok = true;
            for (int k = 0; k < 12; k++)
            {
                float t = k / 12f * 6.2832f, a = (float)Math.Cos(t) * rx, b = (float)Math.Sin(t) * rz, d;
                if (!Rzut(cx + a * fx + b * lx, 0f, cz + a * fz + b * lz, out qx[n], out qy[n], out d)) { ok = false; break; }
                n++;
            }
            if (ok) e.Wielokat(qx, qy, n, C(0, 0, 0, 110));
        }
    }

    // ---- the riders, the shale, the gate and the masts behind the bends, by depth (the far ones first)
    readonly float[] klucz = new float[MaxCz + 32]; readonly int[] co = new int[MaxCz + 32];
    void Obiekty(BraxPlayEkran e)
    {
        int n = 0; float sx, sy, d;
        for (int i = 0; i < 4; i++) { if (Rzut(j[i].x, .8f, j[i].z, out sx, out sy, out d)) { klucz[n] = -d; co[n++] = i; } }
        for (int i = 0; i < czN; i++) { if (Rzut(czX[i], czY[i], czZ[i], out sx, out sy, out d)) { klucz[n] = -d; co[n++] = 100 + i; } }
        for (int k = 3; k < 5; k++) if (Rzut(MasztX[k], 0f, MasztZ[k], out sx, out sy, out d)) { klucz[n] = -d; co[n++] = 50 + k; }
        for (int k = 0; k < 5; k++)
        {
            float r = R0 - .3f + (Szer + .5f) * (k + .5f) / 5f, x, z, kat; Punkt(StartP, r, out x, out z, out kat);
            if (Rzut(x, 1f, z, out sx, out sy, out d)) { klucz[n] = -d; co[n++] = 60 + k; }
        }
        Array.Sort(klucz, co, 0, n);
        var fp = sys.F("sb14");
        for (int q = 0; q < n; q++)
        {
            int c = co[q];
            if (c < 4) RysujJezdzca(e, j[c], fp);
            else if (c >= 100) RysujCzastke(e, c - 100);
            else if (c >= 60) Tasma(e, c - 60);
            else Maszt(e, c - 50);
        }
    }
    void RysujCzastke(BraxPlayEkran e, int i)
    {
        float sx, sy, d; if (!Rzut(czX[i], czY[i], czZ[i], out sx, out sy, out d)) return;
        float s = Fk / d, a = czZycie[i] / czMax[i];
        if (czTyp[i] == 0) e.Kolo(sx, sy, Math.Max(.7f, czR[i] * s), C(196, 126, 84, (int)(230 * Math.Min(1f, a * 3f))));
        else e.Elipsa(sx, sy, czR[i] * s, czR[i] * s * .8f, C(150, 108, 84, (int)(70 * a)));
    }
    // the start gate: two posts, the top bar and the tapes - in five pieces across the track (each with its depth)
    void Tasma(BraxPlayEkran e, int k)
    {
        float ra = R0 - .3f + (Szer + .5f) * k / 5f, rb = R0 - .3f + (Szer + .5f) * (k + 1) / 5f, xa, za, xb, zb, kat, d;
        Punkt(StartP, ra, out xa, out za, out kat); Punkt(StartP, rb, out xb, out zb, out kat);
        float s; { float sx, sy; Rzut((xa + xb) * .5f, 1f, (za + zb) * .5f, out sx, out sy, out d); s = Fk / d; }
        float podn = tasmaGora ? Wygladz(tasmaT / .3f) : 0f;
        if (k == 0) { Slup(e, xa, za, 0f, 2.9f, .12f, C(200, 200, 206)); }
        if (k == 4) { Slup(e, xb, zb, 0f, 2.9f, .12f, C(200, 200, 206)); }
        float ax, ay, bx, by;
        if (Rzut(xa, 2.9f, za, out ax, out ay, out d) && Rzut(xb, 2.9f, zb, out bx, out by, out d)) e.Linia(ax, ay, bx, by, Math.Max(1f, .09f * s), C(190, 190, 196));
        for (int t = 0; t < 3; t++)
        {
            float h = Lerp(.55f + t * .24f, 2.6f + t * .08f, podn);
            float zw = podn > 0f && podn < 1f ? (float)Math.Sin(tasmaT * 40f + t) * .08f * (1f - podn) : 0f;
            if (Rzut(xa, h + zw, za, out ax, out ay, out d) && Rzut(xb, h - zw, zb, out bx, out by, out d)) e.Linia(ax, ay, bx, by, Math.Max(1f, .035f * s), C(250, 250, 250, 230));
        }
        if (k == 0)
        {
            // the green light on the inner post: the riders to the tapes
            float lx, ly; if (Rzut(xa, 3.1f, za, out lx, out ly, out d))
            {
                e.Zaokr(lx - .18f * s, ly - .2f * s, .36f * s, .4f * s, .06f * s, C(20, 20, 24));
                uint lc = faza == Faza.Tasma ? C(60, 255, 90) : faza == Faza.Wyscig && wyscigT < 2f ? C(60, 255, 90) : C(70, 40, 40);
                e.Kolo(lx, ly, .12f * s, lc); if (faza == Faza.Tasma) e.Blask(lx, ly, .9f * s, C(60, 255, 90, 160));
            }
        }
    }

    // ---- one rider: the bike and the rider as 3D points round its place, leaning, sliding, projected
    float pBx, pBz, pFx, pFz, pUx, pUy, pUz, pLx, pLy, pLz;
    bool Pt(float a, float b, float c, out float sx, out float sy)
    {
        float X = pBx + a * pFx + b * pUx + c * pLx, Y = b * pUy + c * pLy, Z = pBz + a * pFz + b * pUz + c * pLz, d;
        if (Y < .02f) Y = .02f;
        return Rzut(X, Y, Z, out sx, out sy, out d);
    }
    void Kon(BraxPlayEkran e, float a0, float b0, float c0, float a1, float b1, float c1, float r0, float r1, float s, uint c)
    {
        float x0, y0, x1, y1; if (!Pt(a0, b0, c0, out x0, out y0) || !Pt(a1, b1, c1, out x1, out y1)) return;
        e.Konczyna(x0, y0, Math.Max(.6f, r0 * s), x1, y1, Math.Max(.6f, r1 * s), c);
    }
    void Kolo3D(BraxPlayEkran e, float ca, float cb, float rr, float kappa, float s, float obrot)
    {
        float ck = (float)Math.Cos(kappa), sk = (float)Math.Sin(kappa); int n = 0; const int K = 14;
        for (int pass = 0; pass < 2; pass++)
        {
            float rad = pass == 0 ? rr : rr * .7f;
            for (int k = 0; k <= K; k++)
            {
                float t = k * 6.2832f / K, cs = (float)Math.Cos(t), sn = (float)Math.Sin(t);
                if (!Pt(ca + rad * cs * ck, cb + rad * sn, rad * cs * sk, out qx[n], out qy[n])) return;
                n++;
            }
        }
        e.Wielokat(qx, qy, n, C(26, 26, 28));
        // the spokes: a few, turning (the wheel is spinning)
        float hx, hy; if (!Pt(ca, cb, 0f, out hx, out hy)) return;
        for (int k = 0; k < 3; k++)
        {
            float t = obrot + k * 2.0944f, sx, sy;
            if (Pt(ca + rr * .7f * (float)Math.Cos(t) * ck, cb + rr * .7f * (float)Math.Sin(t), rr * .7f * (float)Math.Cos(t) * sk, out sx, out sy)) e.Linia(hx, hy, sx, sy, Math.Max(.6f, .015f * s), C(170, 172, 180, 160));
        }
        e.Kolo(hx, hy, Math.Max(.8f, .05f * s), C(180, 184, 192));
    }
    void RysujJezdzca(BraxPlayEkran e, Jezdziec r, BraxPlayCzcionka fp)
    {
        float sx0, sy0, d0; if (!Rzut(r.x, .8f, r.z, out sx0, out sy0, out d0)) return;
        if (sx0 < -120f || sx0 > 1080f || sy0 < -120f || sy0 > 660f) return;
        float s = Fk / d0;
        bool luk = r.lezy <= 0f && WLuku(StartP + r.prog);
        float th = r.kat + (r.lezy > 0f ? .9f : r.sigma * .85f * Deg);
        float be = (r.przechyl + (r.wstrzas > 0f ? (float)Math.Sin(czasAnim * 38f) * 7f * r.wstrzas : 0f)) * Deg;
        pBx = r.x; pBz = r.z; pFx = (float)Math.Cos(th); pFz = (float)Math.Sin(th);
        float lx = -pFz, lz = pFx, cb = (float)Math.Cos(be), sb = (float)Math.Sin(be);
        pUx = sb * lx; pUy = cb; pUz = sb * lz; pLx = cb * lx; pLy = -sb; pLz = cb * lz;
        float noga = luk ? Ogr(r.przechyl / 30f, 0f, 1f) : 0f, kappa = luk ? -r.sigma * .5f * Deg : 0f;
        // the side away from the camera: drawn first, darker
        bool lewaDalej = (r.x - kx) * lx + (r.z - kz) * lz > 0f;
        float cd = lewaDalej ? 1f : -1f;                              // c of the far side
        uint kom = r.kombi, komD = BraxPlayEkran.Jasniej(kom, .62f), kom2 = r.kombi2, but = C(30, 30, 32), butD = C(20, 20, 22);
        // the far leg and arm
        Noga(e, cd, lewaDalej ? noga : 0f, s, komD, butD, lewaDalej);
        Kon(e, .08f, 1.36f, .19f * cd, .27f, 1.2f, .33f * cd, .06f, .055f, s, komD); Kon(e, .27f, 1.2f, .33f * cd, .44f, 1.04f, .38f * cd, .055f, .05f, s, komD);
        // the wheels, the frame, the engine, the mudguard, the tank, the seat, the exhaust
        Kolo3D(e, -.68f, .34f, .34f, 0f, s, -r.kolo);
        Kolo3D(e, .78f, .34f, .33f, kappa, s, -r.kolo * 1.03f);
        uint rama = C(150, 152, 160);
        Kon(e, -.68f, .34f, 0f, -.30f, .76f, 0f, .02f, .02f, s, rama);
        Kon(e, -.30f, .76f, 0f, .45f, .90f, 0f, .025f, .025f, s, rama);
        Kon(e, .45f, .90f, .06f, .78f, .34f, .06f, .022f, .02f, s, C(190, 192, 200)); Kon(e, .45f, .90f, -.06f, .78f, .34f, -.06f, .022f, .02f, s, C(190, 192, 200));
        Kon(e, .45f, .90f, 0f, .10f, .30f, 0f, .025f, .025f, s, rama); Kon(e, .10f, .30f, 0f, -.68f, .34f, 0f, .02f, .02f, s, rama);
        Kon(e, -.15f, .40f, 0f, .20f, .43f, 0f, .14f, .13f, s, C(62, 64, 70)); Kon(e, -.1f, .5f, 0f, .16f, .52f, 0f, .05f, .05f, s, C(120, 124, 132));
        Kon(e, .12f, .34f, -.10f, -.62f, .56f, -.14f, .035f, .05f, s, C(186, 190, 196));
        Kon(e, -.36f, .80f, 0f, -.75f, .74f, 0f, .05f, .05f, s, kom2); Kon(e, -.75f, .74f, 0f, -1.02f, .50f, 0f, .05f, .04f, s, kom2);
        Kon(e, .06f, .84f, 0f, .34f, .88f, 0f, .085f, .075f, s, kom);
        Kon(e, -.55f, .82f, 0f, -.18f, .86f, 0f, .045f, .045f, s, C(24, 24, 26));
        // the rider: the torso with the bib in the gate's colour, the head, the handlebar, the near arm and leg
        Kon(e, -.24f, .96f, 0f, .10f, 1.36f, 0f, .17f, .19f, s, kom);
        Kon(e, -.20f, 1.02f, 0f, .06f, 1.32f, 0f, .12f, .13f, s, BraxPlayEkran.Alfa(r.kask, .9f));
        Kon(e, -.22f, .99f, 0f, -.02f, 1.24f, 0f, .03f, .03f, s, kom2);
        float hx, hy;
        if (Pt(.26f, 1.54f, 0f, out hx, out hy))
        {
            e.Kolo(hx, hy, Math.Max(1.2f, .15f * s), r.kask);
            float vx, vy; if (Pt(.37f, 1.52f, 0f, out vx, out vy)) e.Kolo(vx, vy, Math.Max(.8f, .075f * s), C(20, 22, 28));
            e.Kolo(hx - .03f * s, hy - .05f * s, Math.Max(.6f, .05f * s), C(255, 255, 255, 120));
        }
        Kon(e, .44f, 1.04f, .40f, .48f, .98f, 0f, .018f, .018f, s, C(40, 40, 44)); Kon(e, .48f, .98f, 0f, .44f, 1.04f, -.40f, .018f, .018f, s, C(40, 40, 44));
        Noga(e, -cd, lewaDalej ? 0f : noga, s, kom, but, !lewaDalej);
        Kon(e, .08f, 1.36f, -.19f * cd, .27f, 1.2f, -.33f * cd, .06f, .055f, s, kom); Kon(e, .27f, 1.2f, -.33f * cd, .44f, 1.04f, -.38f * cd, .055f, .05f, s, kom);
        // its name over it (the rivals), an arrow over the player
        if (hy > 0f && fp != null)
        {
            if (r.gracz) e.Trojkat(hx - 6f, hy - .5f * s - 14f, hx + 6f, hy - .5f * s - 14f, hx, hy - .5f * s - 4f, C(255, 210, 70));
            else if (s > 12f) fp.PiszCien(e, r.imie, hx, hy - .5f * s - 22f, r.kask, 1f, 0, 1.5f);
        }
    }
    // a leg: c side (+1 left, -1 right); out: the left foot forward on the shale (the steel shoe)
    void Noga(BraxPlayEkran e, float c, float out_, float s, uint kom, uint but, bool lewa)
    {
        float ka = Lerp(.12f, .34f, out_), kb = Lerp(.68f, .58f, out_), kc = Lerp(.27f, .40f, out_), fa = Lerp(-.08f, .70f, out_), fb = Lerp(.36f, .05f, out_), fc = Lerp(.20f, .52f, out_);
        if (c < 0f) { ka = .12f; kb = .68f; kc = .27f; fa = -.08f; fb = .36f; fc = .20f; }
        Kon(e, -.20f, .92f, .13f * c, ka, kb, kc * c, .085f, .07f, s, kom);
        Kon(e, ka, kb, kc * c, fa, fb, fc * c, .07f, .055f, s, kom);
        Kon(e, fa - .02f, fb, fc * c, fa + .14f, fb - .02f, fc * c, .05f, .045f, s, but);
        if (out_ > .3f && c > 0f) Kon(e, fa + .02f, fb - .04f, fc * c, fa + .2f, fb - .05f, fc * c, .02f, .02f, s, C(200, 204, 210));
    }

    // ---- the floodlights' glare (added): the masts' lamp banks, the lights under the roof
    void Swiatla(BraxPlayEkran e)
    {
        float sx, sy, d;
        for (int k = 0; k < MasztX.Length; k++)
        {
            if (!Rzut(MasztX[k], 30.5f, MasztZ[k], out sx, out sy, out d)) continue;
            float s = Fk / d;
            e.Blask(sx, sy, 22f * s, C(255, 240, 210, 70)); e.Blask(sx, sy, 6f * s, C(255, 250, 235, 200)); e.Blask(sx, sy, 16f * s, C(255, 245, 220, 60), 3f, .18f);
        }
        for (int k = 0; k < 12; k++)
        {
            float x = TrX0 + 4f + k * 11.2f;
            if (Rzut(x, 12.9f, 39f, out sx, out sy, out d)) { float s = Fk / d; e.Blask(sx, sy, 2.4f * s, C(255, 244, 220, 150)); }
        }
    }

    // ================================================================ the screens over the stadium
    void Panel(BraxPlayEkran e, float x, float y, float w, float h)
    {
        e.Zaokr(x, y, w, h, 16, C(8, 10, 20, 228));
        e.GradientH(x + 16, y, w - 32, 3, C(240, 184, 40, 0), C(240, 184, 40, 255));
        e.GradientH(x + w * .5f, y, w * .5f - 16, 3, C(240, 184, 40, 255), C(240, 184, 40, 0));
    }
    void KartaBiegu(BraxPlayEkran e)
    {
        float a = Wygladz(fazaT / .45f), y0 = 70f + (1f - a) * 30f;
        Panel(e, 230, y0, 500, 404);
        var f72 = sys.F("bi72"); var f28 = sys.F("sb28"); var f22 = sys.F("sb22"); var f14 = sys.F("sb14"); var fb = sys.F("bi28");
        uint zloto = C(255, 210, 70), szary = C(160, 168, 186);
        if (f14 != null) f14.Pisz(e, "BRAXHORN DIRT ARENA  •  NOCNY TURNIEJ ŻUŻLOWY", 480, y0 + 16, zloto, 1f, 0);
        if (f72 != null) f72.PiszCien(e, "BIEG " + (bieg + 1) + " / " + Biegow, 480, y0 + 34, 0xFFFFFFFFu, 1f, 0, 3f);
        for (int b = 0; b < 4; b++)
        {
            int i = 0; for (int q = 0; q < 4; q++) if (j[q].brama == b) i = q;
            var r = j[i]; float y = y0 + 132 + b * 50;
            if (r.gracz) e.Zaokr(250, y - 4, 460, 44, 10, C(240, 184, 40, 40));
            e.Zaokr(262, y, 40, 36, 8, Kaski[b]);
            if (fb != null) fb.Pisz(e, (b + 1).ToString(), 282, y + 2, b == 2 || b == 3 ? C(20, 20, 24) : 0xFFFFFFFFu, 1f, 0);
            if (f28 != null) f28.Pisz(e, r.gracz ? "TY  (BRAXHORN)" : r.imie, 318, y + 2, r.gracz ? zloto : 0xFFFFFFFFu);
            if (f22 != null) f22.Pisz(e, r.punkty + " PKT", 692, y + 6, szary, 1f, 1);
        }
        if (f22 != null) f22.PiszCien(e, "A   DO TAŚMY", 480, y0 + 344, C(90, 230, 110), 1f, 0);
        if (f14 != null) f14.Pisz(e, "Gaz dopiero, gdy taśma pójdzie w górę.  W łuku: LEWO ciaśniej, PRAWO szerzej i kontra.", 480, y0 + 376, szary, 1f, 0);
    }
    void HudTasma(BraxPlayEkran e)
    {
        var f44 = sys.F("bi44"); var f22 = sys.F("sb22");
        float pul = .6f + .4f * (float)Math.Sin(czasAnim * 6f);
        if (f44 != null) f44.PiszCien(e, "UWAGA NA TAŚMĘ", 480, 60, C(255, 255, 255, (int)(255 * pul)), 1f, 0, 3f);
        if (f22 != null && !sys.demo) f22.PiszCien(e, "A = GAZ, GDY TAŚMA PÓJDZIE W GÓRĘ", 480, 112, C(90, 230, 110), 1f, 0);
        if (handicap && f22 != null) f22.PiszCien(e, "START Z 15 METRÓW", 480, 140, C(255, 110, 80), 1f, 0);
        Komunikaty(e);
    }
    void Komunikaty(BraxPlayEkran e)
    {
        if (czasAnim >= komunikatDo) return;
        var f = sys.F("bi44"); if (f == null) return;
        float a = Math.Min(1f, (komunikatDo - czasAnim) * 2.5f);
        f.PiszCien(e, komunikat, 480, 196, BraxPlayEkran.Alfa(komunikatBarwa, a), komunikat.Length < 12 ? 1.3f : 1f, 0, 3f);
    }
    void Hud(BraxPlayEkran e)
    {
        var fb = sys.F("bi110"); var f44 = sys.F("bi44"); var f22 = sys.F("sb22"); var f18 = sys.F("sb18"); var f14 = sys.F("sb14");
        uint bial = 0xFFFFFFFFu, szary = C(170, 178, 196), zloto = C(255, 210, 70);
        var g = j[0];
        // the place, the heat, the lap, the times (left top)
        e.GradientH(0, 0, 380, 140, C(0, 0, 0, 170), C(0, 0, 0, 0));
        if (fb != null) fb.PiszCien(e, pozycja.ToString(), 22, -4, pozycja == 1 ? zloto : bial, 1f, -1, 3f);
        if (f44 != null) f44.Pisz(e, "/4", 88, 46, szary);
        if (f18 != null) f18.Pisz(e, "POZYCJA", 24, 106, szary);
        int okr = Math.Min(Okrazen, Math.Max(1, g.okr + 1));
        if (f22 != null)
        {
            f22.Pisz(e, "BIEG " + (bieg + 1) + "/" + Biegow + "   OKR. " + (g.skonczyl ? Okrazen : okr) + "/" + Okrazen, 150, 14, bial);
            f22.Pisz(e, Czas(g.skonczyl ? g.metaCzas : wyscigT), 150, 42, C(120, 220, 255));
        }
        if (f18 != null && g.najOkr > 0f) f18.Pisz(e, "NAJLEPSZE OKR. " + Czas(g.najOkr), 150, 72, szary);
        if (f18 != null && ostatniOkrCzas > 0f && wyscigT - g.okrStart < 3f && !g.skonczyl) f18.Pisz(e, "OKRĄŻENIE " + Czas(ostatniOkrCzas), 150, 96, ostatniOkrCzas < 14f ? zloto : bial);
        // the order with the meeting's points (right top)
        e.Zaokr(724, 12, 224, 136, 12, C(0, 0, 0, 160));
        if (f14 != null) f14.Pisz(e, "KOLEJNOŚĆ        PKT", 740, 20, zloto);
        for (int m = 0; m < 4; m++)
        {
            var r = j[kolejnosc[m]]; float y = 44 + m * 25;
            e.Kolo(748, y + 10, 7f, r.kask);
            if (f18 != null) { f18.Pisz(e, (m + 1) + ". " + r.imie, 762, y, r.gracz ? zloto : bial); f18.Pisz(e, r.punkty.ToString(), 934, y, szary, 1f, 1); }
            if (r.lezy > 0f && f14 != null) f14.Pisz(e, "UPADEK", 870, y + 2, C(255, 100, 80), 1f, 1);
        }
        // the slide's gauge (bottom middle): green the control, red the fall
        float gx = 866, gy = 528, R_ = 62;
        e.Zaokr(gx - 84, gy - 118, 172, 126, 14, C(0, 0, 0, 140));
        for (int i = 0; i <= 35; i++)
        {
            float sg = i * 2f, a = (float)Math.PI * (1f + sg / 70f);
            uint c = sg < 14f ? C(110, 116, 130) : sg < 46f ? C(80, 220, 110) : sg < 56f ? C(255, 190, 60) : C(255, 70, 60);
            bool lit = sg <= g.sigma;
            e.Linia(gx + (float)Math.Cos(a) * R_, gy + (float)Math.Sin(a) * R_, gx + (float)Math.Cos(a) * (R_ - 12), gy + (float)Math.Sin(a) * (R_ - 12), 3f, lit ? c : BraxPlayEkran.Alfa(c, .3f));
        }
        float an = (float)Math.PI * (1f + Ogr(g.sigma, 0f, 70f) / 70f);
        e.Linia(gx + (float)Math.Cos(an) * 10f, gy + (float)Math.Sin(an) * 10f, gx + (float)Math.Cos(an) * (R_ - 16), gy + (float)Math.Sin(an) * (R_ - 16), 2.5f, bial, true);
        e.Kolo(gx, gy, 6f, C(200, 204, 214));
        if (f14 != null) f14.Pisz(e, "POŚLIZG", gx, gy - 30, szary, 1f, 0);
        if (g.sigma > 46f && !sys.demo && f22 != null && ((int)(czasAnim * 6f) & 1) == 0) f22.PiszCien(e, "KONTRA  ►  PRAWO", 480, 470, C(255, 120, 80), 1f, 0);
        // the speed over the gauge, the oval with the riders (bottom left)
        if (f44 != null) f44.PiszCien(e, ((int)(g.v * 3.6f)).ToString(), gx + 14, gy - 116, bial, 1f, 1, 2f);
        if (f14 != null) f14.Pisz(e, "KM/H", gx + 20, gy - 92, szary);
        Mapa(e, 14, 446, 170, 84);
        ZaPlecami(e, g);
        Komunikaty(e);
        if (ostatnieOkr && !g.skonczyl && f14 != null) Szachownica(e, 316, 18, .8f);
    }
    // owner 08:33 ("Dobra, akceptacja. Wklejaj to"): a rival close behind, out of the camera's sight - his name and how far, on
    // his side of the screen (left: inside, right: outside), its colour his helmet's; two at most
    void ZaPlecami(BraxPlayEkran e, Jezdziec g)
    {
        if (g.skonczyl || g.lezy > 0f) return;
        var f = sys.F("sb22"); if (f == null) return;
        int pokazane = 0; float[] zajete = { -1f, -1f };
        for (int m = 0; m < 4 && pokazane < 2; m++)
        {
            var r = j[kolejnosc[m]]; if (r.gracz || r.lezy > 0f || r.skonczyl) continue;
            float dp = Roznica(r.prog - g.prog); if (dp >= -.5f || dp < -14f) continue;
            int strona = r.l < g.l - .05f ? 0 : 1; if (zajete[strona] > 0f) strona = 1 - strona; if (zajete[strona] > 0f) continue;
            zajete[strona] = 1f; pokazane++;
            float x = strona == 0 ? 300f : 660f, y = 388f, puls = .65f + .35f * (float)Math.Sin(czasAnim * (10f - dp * .3f));
            uint c = BraxPlayEkran.Alfa(r.kask, Math.Max(.5f, puls));
            string t = r.imie + " ZA TOBĄ  " + (int)Math.Ceiling(-dp) + " M";
            float w = f.Szerokosc(t) + 40f;
            e.Zaokr(x - w * .5f, y - 4f, w, 34f, 10f, C(0, 0, 0, 150));
            e.Kolo(x - w * .5f + 16f, y + 13f, 7f, r.kask);
            f.PiszCien(e, t, x + 10f, y, c, 1f, 0, 2f);
            e.Trojkat(x - 9f, y + 36f, x + 9f, y + 36f, x, y + 48f, c);
        }
    }
    void Mapa(BraxPlayEkran e, float x0, float y0, float w, float h)
    {
        e.Zaokr(x0, y0, w, h, 10, C(0, 0, 0, 140));
        float sk = Math.Min((w - 16) / (Prosta + 2f * (R0 + Szer)), (h - 16) / (2f * (R0 + Szer))), cx = x0 + w * .5f, cy = y0 + h * .5f;
        for (int i = 0; i < 48; i++)
        {
            float ax, az, bx, bz, k;
            Punkt(i * Dl / 48f, Rref, out ax, out az, out k); Punkt((i + 1) * Dl / 48f, Rref, out bx, out bz, out k);
            e.Linia(cx + ax * sk, cy - az * sk, cx + bx * sk, cy - bz * sk, Math.Max(3f, Szer * sk), C(150, 96, 66));
        }
        float sx_, sz_, kk; Punkt(StartP, Rref, out sx_, out sz_, out kk); e.Linia(cx + sx_ * sk, cy - (sz_ + 5f) * sk, cx + sx_ * sk, cy - (sz_ - 5f) * sk, 1.5f, 0xFFFFFFFFu);
        for (int i = 3; i >= 0; i--) { var r = j[i]; if (r.gracz) e.Kolo(cx + r.x * sk, cy - r.z * sk, 7f, C(255, 210, 70)); e.Kolo(cx + r.x * sk, cy - r.z * sk, r.gracz ? 5f : 4f, r.kask); }
        e.Kolo(cx + j[0].x * sk, cy - j[0].z * sk, 2f, 0xFF000000u);
    }
    void Szachownica(BraxPlayEkran e, float x, float y, float sk)
    {
        float k = 9f * sk; e.Linia(x, y, x, y + 60 * sk, 2f, C(200, 200, 200));
        float fal = (float)Math.Sin(czasAnim * 8f) * 3f;
        for (int a = 0; a < 5; a++) for (int b = 0; b < 4; b++) e.Prost(x + 2 + a * k, y + b * k + fal * a / 5f, k, k, ((a + b) & 1) == 0 ? 0xFFFFFFFFu : C(20, 20, 20));
    }
    void WynikBiegu(BraxPlayEkran e)
    {
        float a = Wygladz(fazaT / .4f), y0 = 90f + (1f - a) * 30f;
        Panel(e, 210, y0, 540, 352);
        var f44 = sys.F("bi44"); var f28 = sys.F("sb28"); var f22 = sys.F("sb22"); var f18 = sys.F("sb18"); var fb = sys.F("bi28");
        uint zloto = C(255, 210, 70), szary = C(160, 168, 186);
        if (f44 != null) f44.PiszCien(e, "WYNIK BIEGU " + (bieg + 1), 480, y0 + 18, 0xFFFFFFFFu, 1f, 0, 2f);
        for (int m = 0; m < 4; m++)
        {
            var r = j[kolejnosc[m]]; float y = y0 + 84 + m * 50;
            if (r.gracz) e.Zaokr(226, y - 4, 508, 44, 10, C(240, 184, 40, 40));
            if (fb != null) fb.Pisz(e, (m + 1) + ".", 246, y + 2, m == 0 ? zloto : 0xFFFFFFFFu);
            e.Kolo(298, y + 18, 13f, r.kask);
            if (f28 != null) f28.Pisz(e, r.imie, 322, y + 2, r.gracz ? zloto : 0xFFFFFFFFu);
            if (f18 != null) f18.Pisz(e, r.skonczyl ? Czas(r.metaCzas) : "NIE UKOŃCZYŁ", 560, y + 10, r.skonczyl ? szary : C(255, 110, 80), 1f, 1);
            if (fb != null) fb.Pisz(e, "+" + Math.Max(0, r.pkt[bieg]), 714, y + 2, r.pkt[bieg] == 3 ? zloto : 0xFFFFFFFFu, 1f, 1);
        }
        if (f22 != null) f22.PiszCien(e, bieg < Biegow - 1 ? "A   NASTĘPNY BIEG" : "A   KLASYFIKACJA TURNIEJU", 480, y0 + 300, C(90, 230, 110), 1f, 0);
    }
    void Klasyfikacja(BraxPlayEkran e)
    {
        float a = Wygladz(fazaT / .45f), y0 = 70f + (1f - a) * 30f;
        Panel(e, 190, y0, 580, 400);
        var f44 = sys.F("bi44"); var f28 = sys.F("sb28"); var f22 = sys.F("sb22"); var f14 = sys.F("sb14"); var fb = sys.F("bi28");
        uint zloto = C(255, 210, 70), szary = C(160, 168, 186);
        uint[] podium = { zloto, C(205, 212, 225), C(205, 127, 50), szary };
        if (f14 != null) f14.Pisz(e, "BRAXHORN DIRT ARENA  •  NOCNY TURNIEJ ŻUŻLOWY", 480, y0 + 16, zloto, 1f, 0);
        if (f44 != null) f44.PiszCien(e, "KLASYFIKACJA", 480, y0 + 34, 0xFFFFFFFFu, 1f, 0, 2f);
        for (int m = 0; m < 4; m++)
        {
            var r = j[tabela[m]]; float y = y0 + 104 + m * 54;
            if (r.gracz) e.Zaokr(206, y - 4, 548, 46, 10, C(240, 184, 40, 40));
            e.Kolo(236, y + 18, 15f, podium[m]);
            if (fb != null) fb.Pisz(e, (m + 1).ToString(), 236, y + 3, C(20, 20, 24), 1f, 0);
            e.Zaokr(266, y + 6, 18, 24, 5, r.kombi);
            if (f28 != null) f28.Pisz(e, r.imie, 296, y + 3, r.gracz ? zloto : 0xFFFFFFFFu);
            if (f22 != null) f22.Pisz(e, (r.pkt[0] < 0 ? "-" : r.pkt[0].ToString()) + "  " + (r.pkt[1] < 0 ? "-" : r.pkt[1].ToString()) + "  " + (r.pkt[2] < 0 ? "-" : r.pkt[2].ToString()), 560, y + 8, szary, 1f, 0);
            if (fb != null) fb.Pisz(e, r.punkty + " PKT", 736, y + 3, m == 0 ? zloto : 0xFFFFFFFFu, 1f, 1);
        }
        if (f22 != null) f22.PiszCien(e, "A   ZAKOŃCZ", 480, y0 + 340, C(90, 230, 110), 1f, 0);
        if (f14 != null) f14.Pisz(e, "Biegi 1 - 2 - 3", 560, y0 + 82, szary, 1f, 0);
    }
}
