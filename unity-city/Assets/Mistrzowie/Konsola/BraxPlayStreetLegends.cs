using System;
using System.Collections.Generic;

// MIASTO MISTRZÓW - BRAXHORN PLAY: STREET LEGENDS (owner 05:15 "stwórz te gry pod to"; its card: "Bijatyka na ulicach Braxhorn.
// Trzy dzielnice, fale przeciwników i boss na końcu każdej. Ciosy, kopnięcia, skoki i cios specjalny. Oczyść miasto.").
// A side-scrolling street fight at night through Braxhorn: PORT (warehouses, containers, cranes), CENTRUM (shops, PULS CLUB,
// neon), KASYNO (the T11's golden front, palms). Three waves of thugs a district (the street stops till they're down, then
// "DALEJ"), its boss at the end (KAPITAN, BYK, KRUPIER). The fighters drawn by code: a skeleton in poses (walking, jabs and a
// hook, kicks, a jump kick, the spin special, hit, flying, lying, getting up) - Brax in his black and gold jacket, the thugs in
// tracksuits and hoodies. A kebab on the street for strength. The street, its facades and the city behind made once per
// district, scrolling at their depths.
// DPAD moves (along the street and into its depth), A punch (three in a row: jab, jab, hook), B kick, Y jump (B in the air:
// the jump kick), X special (the spin, from the energy the hits fill).
public sealed class BraxPlayStreetLegends : BraxPlayGra
{
    const float Grawitacja = 1500f, ZMax = 120f, DlPoziomu = 3840f;
    static uint C(int r, int g, int b, int a = 255) => BraxPlayEkran.C(r, g, b, a);
    static readonly string[] Dzielnice = { "PORT", "CENTRUM", "KASYNO" };
    static readonly string[] Bossowie = { "KAPITAN", "BYK", "KRUPIER" };

    enum St { Stoi, Idzie, Cios, Kopniecie, Skok, Specjal, Trafiony, Leci, Lezy, Wstaje, Pokonany }
    sealed class Postac
    {
        public string imie; public bool gracz, boss; public int typ;
        public float x, z, y, vx, vz, vy; public int kier = 1;
        public float hp, hpMax, sila, szybkosc, zasieg, skala = 1f;
        public St st; public float stT, animT, cooldown, nietykalny, trafionyT, lezyT, znika, szarza;
        public int combo, ciosNr, trafienia; public bool trafil, wPowietrzuKop;
        public uint kurtka, kurtka2, spodnie, buty, skora, wlosy; public int fryzura;
    }
    readonly List<Postac> wrogowie = new List<Postac>();
    Postac g;
    int dzielnica, fala, zycia = 3, wynik, combo, najCombo, pokonaniDzielnice, zyciaPrzedBossem; float comboT, energia, camX, blokada = -1f, kebabX = -1f, kebabZ;
    bool bossFala, dalej; float dalejT;
    enum Faza { Karta, Gra, Czysto, Koniec_ }
    Faza faza; float fazaT, czasAnim, wstrzas;
    string komunikat = ""; float komunikatDo; uint komunikatBarwa = 0xFFFFFFFFu;
    Postac ostatniCel; float ostatniCelT;
    void Komunikat(string s, float t, uint c = 0xFFFFFFFFu) { komunikat = s; komunikatDo = czasAnim + t; komunikatBarwa = c; }
    static readonly float[] Fale = { 700f, 1700f, 2700f, 3400f };

    public override void Zacznij()
    {
        Ziarno(9001u + (uint)trudnosc * 7u);
        g = new Postac { imie = "BRAX", gracz = true, hp = 120, hpMax = 120, sila = 1f, szybkosc = 210f, zasieg = 62f, kurtka = C(22, 22, 26), kurtka2 = C(240, 184, 40), spodnie = C(40, 56, 96), buty = C(236, 236, 236), skora = C(226, 182, 150), wlosy = C(40, 28, 20), fryzura = 1 };
        if (sys.demo) { g.hp = g.hpMax = 320f; g.sila = 1.5f; }          // the console's own demo plays a stronger Brax (as FIGHTER's)
        dzielnica = 0; NowaDzielnica();
        dzwiek.Muzyka(BraxPlayDzwiek.MuzykaUlica, .4f);
    }
    void NowaDzielnica()
    {
        wrogowie.Clear(); fala = 0; bossFala = false; blokada = -1f; kebabX = -1f; dalej = false;
        g.x = 140f; g.z = 60f; g.y = 0f; g.vx = g.vz = g.vy = 0f; g.st = St.Stoi; g.hp = g.hpMax; g.kier = 1; g.nietykalny = 1.5f;
        camX = 0f; czN = 0;
        Tlo();
        faza = Faza.Karta; fazaT = 0f;
    }

    // ================================================================ the steps
    public override void Krok(float dt, BraxPlayWejscie w)
    {
        fazaT += dt; czasAnim += dt; wstrzas = Math.Max(0f, wstrzas - dt * 3f);
        switch (faza)
        {
            case Faza.Karta:
                if (fazaT > .6f && (w.Wcisnal(BraxPlayWejscie.A) || (sys.demo && fazaT > 2.4f))) { faza = Faza.Gra; fazaT = 0f; dzwiek.Graj(BraxPlayDzwiek.UiOk, .7f); Komunikat("DZIELNICA " + Dzielnice[dzielnica], 1.8f, C(255, 210, 70)); }
                return;
            case Faza.Czysto:
                Ruch(g, dt); Czastki(dt);
                if (fazaT > 1.2f && (w.Wcisnal(BraxPlayWejscie.A) || (sys.demo && fazaT > 3f)))
                {
                    dzwiek.Graj(BraxPlayDzwiek.UiOk, .7f);
                    if (dzielnica < 2) { dzielnica++; NowaDzielnica(); } else { faza = Faza.Koniec_; fazaT = 0f; Zakoncz(); }
                }
                return;
            case Faza.Koniec_:
                if (fazaT > 1.2f && (w.Wcisnal(BraxPlayWejscie.A) || (sys.demo && fazaT > 3f))) Koniec = true;
                return;
        }
        // the player
        if (sys.demo) DemoGracz(w); else Sterowanie(g, w.Skret, w.Pion, w.Wcisnal(BraxPlayWejscie.A), w.Wcisnal(BraxPlayWejscie.B), w.Wcisnal(BraxPlayWejscie.Y), w.Wcisnal(BraxPlayWejscie.X), dt);
        Ruch(g, dt);
        // the waves: the street stops at each till its thugs are down
        if (blokada < 0f && fala < Fale.Length && g.x > Fale[fala]) StartFali();
        float l = blokada >= 0f ? blokada : 0f, p = blokada >= 0f ? blokada + 960f : DlPoziomu;
        g.x = Ogr(g.x, l + 30f, p - 30f); g.z = Ogr(g.z, 0f, ZMax);
        int atakuje = 0; foreach (var o in wrogowie) if (o.st == St.Cios || o.st == St.Kopniecie) atakuje++;
        for (int i = 0; i < wrogowie.Count; i++) { var o = wrogowie[i]; if (o.st != St.Pokonany) SI(o, dt, ref atakuje); Ruch(o, dt); }
        wrogowie.RemoveAll(Zniknal);
        if (blokada >= 0f && wrogowie.Count == 0)
        {
            blokada = -1f;
            if (bossFala) { DzielnicaCzysta(); return; }
            dalej = true; dalejT = 0f; Komunikat("DALEJ  ►", 1.6f, C(90, 230, 110)); dzwiek.Graj(BraxPlayDzwiek.Punkt, .7f);
            if (fala == 1 || fala == 3) { kebabX = g.x + 160f; kebabZ = Los(20f, 100f); }
        }
        dalejT += dt;
        // the kebab: strength back
        if (kebabX > 0f && Math.Abs(g.x - kebabX) < 32f && Math.Abs(g.z - kebabZ) < 18f && g.y < 5f) { g.hp = Math.Min(g.hpMax, g.hp + 45f); kebabX = -1f; dzwiek.Graj(BraxPlayDzwiek.Punkt, .8f, 1.3f); Komunikat("KEBAB  +45", 1.2f, C(255, 200, 90)); }
        comboT -= dt; if (comboT <= 0f) combo = 0;
        ostatniCelT -= dt;
        // the camera: Brax a little left of the middle, held inside the wave's stop
        float cel = Ogr(g.x - 400f, 0f, DlPoziomu - 960f); if (blokada >= 0f) cel = Ogr(cel, blokada, blokada);
        camX += (cel - camX) * Math.Min(1f, dt * 5f);
        Czastki(dt);
        // the end of a life, of the game
        if (g.st == St.Lezy && g.hp <= 0f && g.lezyT > 1.4f)
        {
            zycia--;
            if (zycia <= 0) { faza = Faza.Koniec_; fazaT = 0f; Zakoncz(); dzwiek.Graj(BraxPlayDzwiek.Porazka, .8f); return; }
            g.hp = g.hpMax; g.st = St.Wstaje; g.stT = 0f; g.nietykalny = 2.5f; Komunikat("ZOSTAŁO ŻYĆ: " + zycia, 1.6f, C(255, 120, 90));
        }
    }

    void StartFali()
    {
        blokada = Ogr(g.x - 400f, 0f, DlPoziomu - 960f); dalej = false;
        int ile = 3 + fala + (trudnosc == 2 ? 1 : 0) - (trudnosc == 0 ? 1 : 0);
        bossFala = fala == Fale.Length - 1;
        if (bossFala) { zyciaPrzedBossem = zycia; Wrog(10 + dzielnica, true); ile = 2; Komunikat("BOSS:  " + Bossowie[dzielnica], 2f, C(255, 90, 70)); dzwiek.Graj(BraxPlayDzwiek.Gong, .7f); }
        for (int i = 0; i < ile; i++) Wrog(new[] { 1, 1, 3, 2, 1, 3, 2 }[(i + fala + dzielnica) % 7], i % 2 == 0);
        fala++;
    }
    void Wrog(int typ, bool prawa)
    {
        float k = new[] { .45f, .62f, .95f }[trudnosc];
        var o = new Postac { typ = typ, kier = prawa ? -1 : 1, z = Los(10f, ZMax - 10f), st = St.Idzie };
        o.x = prawa ? blokada + 960f + Los(40f, 160f) : blokada - Los(40f, 160f);
        uint[] dresy = { C(190, 30, 40), C(30, 70, 180), C(30, 130, 70), C(24, 24, 28), C(120, 40, 140) };
        uint[] skory = { C(226, 182, 150), C(200, 150, 112), C(150, 104, 76), C(236, 200, 172) };
        o.skora = skory[(int)(Los() * skory.Length)]; o.wlosy = C(30, 24, 20); o.buty = C(236, 236, 236); o.kurtka2 = C(240, 240, 240);
        switch (typ)
        {
            case 1: o.imie = "DRES"; o.hp = 40; o.sila = 7 * k; o.szybkosc = 95; o.zasieg = 58; o.kurtka = dresy[(int)(Los() * dresy.Length)]; o.spodnie = o.kurtka; o.fryzura = Los() < .5f ? 1 : 2; break;
            case 2: o.imie = "ŁYSY"; o.hp = 70; o.sila = 12 * k; o.szybkosc = 72; o.zasieg = 62; o.skala = 1.12f; o.kurtka = C(28, 28, 32); o.kurtka2 = C(60, 60, 66); o.spodnie = C(50, 54, 62); o.fryzura = 0; o.buty = C(30, 30, 30); break;
            case 3: o.imie = "SZYBKI"; o.hp = 30; o.sila = 5 * k; o.szybkosc = 135; o.zasieg = 54; o.skala = .94f; o.kurtka = C(90, 96, 110); o.kurtka2 = C(200, 200, 210); o.spodnie = C(30, 30, 36); o.fryzura = 2; break;
            case 10: o.imie = "KAPITAN"; o.boss = true; o.hp = 210; o.sila = 14 * k; o.szybkosc = 90; o.zasieg = 70; o.skala = 1.25f; o.kurtka = C(24, 34, 70); o.kurtka2 = C(230, 190, 60); o.spodnie = C(24, 30, 50); o.fryzura = 3; o.wlosy = C(200, 200, 200); o.buty = C(20, 20, 20); break;
            case 11: o.imie = "BYK"; o.boss = true; o.hp = 260; o.sila = 18 * k; o.szybkosc = 80; o.zasieg = 72; o.skala = 1.32f; o.kurtka = C(150, 20, 28); o.kurtka2 = C(20, 20, 20); o.spodnie = C(40, 40, 46); o.fryzura = 0; o.buty = C(20, 20, 20); break;
            default: o.imie = "KRUPIER"; o.boss = true; o.hp = 240; o.sila = 15 * k; o.szybkosc = 120; o.zasieg = 66; o.skala = 1.18f; o.kurtka = C(20, 20, 24); o.kurtka2 = C(240, 240, 240); o.spodnie = C(20, 20, 24); o.fryzura = 1; o.buty = C(20, 20, 20); break;
        }
        o.hpMax = o.hp; o.cooldown = Los(.6f, 1.4f); o.szarza = Los(3f, 5f);
        wrogowie.Add(o);
    }

    // ---- the player's hands
    void Sterowanie(Postac p, float sx, float sz, bool a, bool b, bool y, bool x, float dt)
    {
        bool zajety = p.st == St.Cios || p.st == St.Kopniecie || p.st == St.Specjal || p.st == St.Trafiony || p.st == St.Leci || p.st == St.Lezy || p.st == St.Wstaje;
        if (p.st == St.Skok)
        {
            if (b && !p.wPowietrzuKop) { p.wPowietrzuKop = true; p.trafil = false; dzwiek.Graj(BraxPlayDzwiek.Kopniecie, .5f, 1.1f); }
            p.vx = sx * p.szybkosc * .9f; return;
        }
        if (p.st == St.Cios && a && p.stT > .12f && p.ciosNr < 3) { p.ciosNr++; p.stT = 0f; p.trafil = false; dzwiek.Graj(BraxPlayDzwiek.UiRuch, .3f, 1.6f); return; }
        if (zajety) return;
        if (x && energia >= 30f) { energia -= 30f; Ustaw(p, St.Specjal); p.trafil = false; dzwiek.Graj(BraxPlayDzwiek.CiosMocny, .7f, .8f); sys.Wibruj(.2f); return; }
        if (a) { Ustaw(p, St.Cios); p.ciosNr = 1; p.trafil = false; dzwiek.Graj(BraxPlayDzwiek.UiRuch, .3f, 1.6f); return; }
        if (b) { Ustaw(p, St.Kopniecie); p.trafil = false; return; }
        if (y) { Ustaw(p, St.Skok); p.vy = 560f; p.wPowietrzuKop = false; p.trafil = false; return; }
        p.vx = sx * p.szybkosc; p.vz = sz * p.szybkosc * .6f;
        if (sx > .2f) p.kier = 1; else if (sx < -.2f) p.kier = -1;
        Ustaw(p, Math.Abs(sx) + Math.Abs(sz) > .1f ? St.Idzie : St.Stoi, false);
    }
    void Ustaw(Postac p, St s, bool od = true) { if (p.st != s || od) { p.st = s; p.stT = 0f; } }

    // the demo's Brax: to the nearest thug on his line, the combo, the kick, the spin in a crowd, the kebab when weak
    void DemoGracz(BraxPlayWejscie w)
    {
        Postac cel = null, wZas = null; float best = 1e9f; int blisko = 0;
        foreach (var o in wrogowie)
        {
            if (o.st == St.Pokonany || o.st == St.Lezy || o.st == St.Leci) continue;
            float dx = Math.Abs(o.x - g.x), dz = Math.Abs(o.z - g.z), d = dx + dz * 3f;
            if (d < best) { best = d; cel = o; }
            if (dx < 70f * o.skala && dz < 13f) { if (wZas == null || dx < Math.Abs(wZas.x - g.x)) wZas = o; }
            if (dx < 100f && dz < 26f) blisko++;
        }
        float sx = 0f, sz = 0f; bool a = false, b = false, x = false, y = false;
        if (kebabX > 0f && g.hp < 70f) { sx = Ogr((kebabX - g.x) / 30f, -1f, 1f); sz = Ogr((kebabZ - g.z) / 10f, -1f, 1f); }
        else if (wZas != null)
        {
            g.kier = wZas.x > g.x ? 1 : -1;
            if (blisko >= 2 && energia >= 30f) x = true;
            else if (g.st == St.Cios) a = true;
            else if (g.st == St.Stoi || g.st == St.Idzie) { if (Los() < .25f) b = true; else a = true; }
        }
        else if (cel != null)
        {
            // its line first, then along to it
            float dz = cel.z - g.z, dx = cel.x - g.x;
            sz = Math.Abs(dz) > 4f ? Ogr(dz / 10f, -1f, 1f) : 0f;
            sx = Math.Abs(dx) > 50f * cel.skala ? Ogr(dx / 30f, -1f, 1f) : 0f;
            if (sx == 0f && sz == 0f) sx = dx > 0f ? .3f : -.3f;
        }
        else sx = 1f;
        Sterowanie(g, sx, sz, a, b, y, x, 1f / 60f);
    }

    // ---- the thugs: to a place beside Brax on his line, two at most hitting at once; the bosses charge
    void SI(Postac o, float dt, ref int atakuje)
    {
        o.cooldown -= dt;
        if (o.st == St.Cios || o.st == St.Kopniecie || o.st == St.Trafiony || o.st == St.Leci || o.st == St.Lezy || o.st == St.Wstaje || o.st == St.Specjal) return;
        float bok = o.x > g.x ? 1f : -1f, tx = g.x + bok * (o.zasieg * .85f * o.skala), dz = g.z - o.z, dx = tx - o.x;
        int nr = wrogowie.IndexOf(o); if (Math.Abs(o.x - g.x) > 150f) dz += (nr % 3 - 1) * 26f;
        o.kier = g.x > o.x ? 1 : -1;
        if (o.boss) { o.szarza -= dt; if (o.szarza <= 0f && Math.Abs(dz) < 20f && g.st != St.Lezy) { o.szarza = Los(4f, 6.5f); Ustaw(o, St.Specjal); o.trafil = false; o.vx = o.kier * 420f; Komunikat(o.imie + " SZARŻUJE!", 1f, C(255, 110, 80)); return; } }
        bool wZasiegu = Math.Abs(g.z - o.z) < 12f && Math.Abs(g.x - o.x) < o.zasieg * o.skala + 6f;
        if (wZasiegu && o.cooldown <= 0f && atakuje < (trudnosc == 0 ? 1 : 2) && g.st != St.Lezy && g.st != St.Leci && g.nietykalny <= 0f)
        {
            atakuje++; o.trafil = false;
            if (Los() < .3f) Ustaw(o, St.Kopniecie); else { Ustaw(o, St.Cios); o.ciosNr = 1 + (int)(Los() * 2f); }
            o.cooldown = Los(.9f, 1.8f) * new[] { 1.4f, 1f, .75f }[trudnosc] * (o.boss ? .7f : 1f);
            o.vx = o.vz = 0f; return;
        }
        float v = o.szybkosc;
        o.vx = Math.Abs(dx) > 6f ? Math.Sign(dx) * v : 0f; o.vz = Math.Abs(dz) > 4f ? Math.Sign(dz) * v * .6f : 0f;
        Ustaw(o, o.vx != 0f || o.vz != 0f ? St.Idzie : St.Stoi, false);
    }

    // ---- movement, the states' times, the hits
    void Ruch(Postac p, float dt)
    {
        p.stT += dt; p.animT += dt; p.nietykalny = Math.Max(0f, p.nietykalny - dt); p.trafionyT = Math.Max(0f, p.trafionyT - dt);
        switch (p.st)
        {
            case St.Idzie: case St.Stoi: p.x += p.vx * dt; p.z += p.vz * dt; break;
            case St.Cios:
                {
                    // the thugs wind up (a quarter of a second to see it coming and hit first)
                    float wz = p.gracz ? .07f : .24f;
                    if (!p.trafil && p.stT > wz) { p.trafil = true; Uderz(p, p.zasieg * p.skala, p.ciosNr == 3 ? 1.5f : 1f, p.ciosNr == 3, p.ciosNr == 3 ? 1 : 0); }
                    if (p.stT > wz + (p.ciosNr == 3 ? .27f : .15f)) Ustaw(p, St.Stoi);
                }
                break;
            case St.Kopniecie:
                if (!p.trafil && p.stT > (p.gracz ? .15f : .3f)) { p.trafil = true; Uderz(p, (p.zasieg + 14f) * p.skala, 1.7f, true, 2); }
                if (p.stT > (p.gracz ? .38f : .5f)) Ustaw(p, St.Stoi);
                break;
            case St.Specjal:
                if (p.gracz)
                {
                    if (((int)(p.stT / .08f) & 1) == 1) p.kier = -p.kier;
                    if (!p.trafil && p.stT > .15f) { p.trafil = true; foreach (var o in wrogowie) if (o.st != St.Pokonany && Math.Abs(o.x - p.x) < 105f && Math.Abs(o.z - p.z) < 26f) Trafienie(p, o, 2.2f, true); wstrzas = .6f; }
                    if (p.stT > .5f) Ustaw(p, St.Stoi);
                }
                else
                {
                    // the boss's charge
                    p.x += p.vx * dt; p.vx *= 1f - 1.2f * dt;
                    if (!p.trafil && Math.Abs(g.x - p.x) < 60f * p.skala && Math.Abs(g.z - p.z) < 16f) { p.trafil = true; Trafienie(p, g, 1.6f, true); }
                    if (p.stT > .7f) Ustaw(p, St.Stoi);
                }
                break;
            case St.Skok:
                p.x += p.vx * dt; p.y += p.vy * dt; p.vy -= Grawitacja * dt;
                if (p.wPowietrzuKop && !p.trafil) { foreach (var o in wrogowie) if (o.st != St.Pokonany && o.st != St.Lezy && Math.Abs(o.z - p.z) < 16f && (o.x - p.x) * p.kier > 0f && (o.x - p.x) * p.kier < 80f && p.y < 140f) { p.trafil = true; Trafienie(p, o, 1.9f, true); break; } }
                if (p.y <= 0f) { p.y = 0f; p.vy = 0f; Ustaw(p, St.Stoi); }
                break;
            case St.Trafiony: p.x += p.vx * dt; p.vx *= 1f - 6f * dt; if (p.stT > .32f) Ustaw(p, St.Stoi); break;
            case St.Leci:
                p.x += p.vx * dt; p.y += p.vy * dt; p.vy -= Grawitacja * dt;
                if (p.y <= 0f) { p.y = 0f; Ustaw(p, St.Lezy); p.lezyT = 0f; Kurz(p.x, p.z, 8); if (p.gracz) sys.Wibruj(.25f); dzwiek.Graj(BraxPlayDzwiek.Blok, .5f, .7f); }
                break;
            case St.Lezy:
                p.lezyT += dt;
                if (!p.gracz && p.hp <= 0f) { Ustaw(p, St.Pokonany); break; }
                if (p.gracz && p.hp <= 0f) break;
                if (p.lezyT > .9f) Ustaw(p, St.Wstaje);
                break;
            case St.Wstaje: if (p.stT > .4f) { Ustaw(p, St.Stoi); p.nietykalny = Math.Max(p.nietykalny, .7f); p.trafienia = 0; } break;
            case St.Pokonany: p.znika += dt; break;
        }
        p.z = Ogr(p.z, 0f, ZMax);
    }
    /// <summary>A blow from p ahead of it, `zasieg` px: who stands on its line in reach is hit.</summary>
    void Uderz(Postac p, float zasieg, float moc, bool mocny, int rodzaj)
    {
        if (p.gracz)
        {
            bool cos = false;
            foreach (var o in wrogowie) if (o.st != St.Pokonany && o.st != St.Lezy && Math.Abs(o.z - p.z) < 16f && (o.x - p.x) * p.kier > -6f && (o.x - p.x) * p.kier < zasieg) { Trafienie(p, o, moc, mocny); cos = true; }
            if (!cos) dzwiek.Graj(BraxPlayDzwiek.UiRuch, .2f, .8f);
        }
        else if (Math.Abs(g.z - p.z) < 14f && (g.x - p.x) * p.kier > -6f && (g.x - p.x) * p.kier < zasieg && g.st != St.Lezy && g.st != St.Leci) Trafienie(p, g, moc, mocny);
    }
    void Trafienie(Postac a, Postac o, float moc, bool mocny)
    {
        if (o.nietykalny > 0f || o.st == St.Pokonany) return;
        float dmg = (a.gracz ? 11f * a.sila : a.sila) * moc;
        o.hp -= dmg; o.trafienia++; o.trafionyT = .15f;
        int kier = o.x > a.x ? 1 : -1; o.kier = -kier;
        bool przewrot = mocny && (o.trafienia >= 3 || o.hp <= 0f || moc >= 1.6f) || o.hp <= 0f;
        if (o.boss && przewrot && o.hp > 0f && o.trafienia < 4) przewrot = false;
        if (przewrot) { Ustaw(o, St.Leci); o.vy = 380f; o.vx = kier * 260f; o.trafienia = 0; }
        else { Ustaw(o, St.Trafiony); o.vx = kier * 90f; }
        Iskry((a.x + o.x) * .5f + kier * 10f, o.z, 96f * o.skala, mocny);
        dzwiek.Graj(mocny ? BraxPlayDzwiek.CiosMocny : BraxPlayDzwiek.Cios, .7f, Los(.9f, 1.1f));
        if (a.gracz)
        {
            combo++; comboT = 1.4f; najCombo = Math.Max(najCombo, combo); if (combo >= 10) sys.Osiagniecie(4, 2);
            energia = Math.Min(100f, energia + 5f); wynik += 50 + combo * 10; ostatniCel = o; ostatniCelT = 3f;
            if (o.hp <= 0f) { wynik += o.boss ? 3000 : 300; if (o.boss) Komunikat(o.imie + " POKONANY!", 2f, C(255, 210, 70)); }
            if (mocny) { wstrzas = Math.Max(wstrzas, .35f); sys.Wibruj(.08f); }
        }
        else { combo = 0; o.nietykalny = .45f; sys.Wibruj(mocny ? .25f : .12f); wstrzas = Math.Max(wstrzas, mocny ? .5f : .25f); if (o.hp <= 0f) { Ustaw(o, St.Leci); o.vy = 420f; o.vx = kier * 280f; } }
    }

    void DzielnicaCzysta()
    {
        pokonaniDzielnice++; wynik += 2000 + zycia * 500;
        sys.Etap(4, pokonaniDzielnice);
        if (pokonaniDzielnice == 1) sys.Osiagniecie(4, 0);
        if (pokonaniDzielnice == 3) sys.Osiagniecie(4, 1);
        if (zycia == zyciaPrzedBossem) sys.Osiagniecie(4, 3);
        faza = Faza.Czysto; fazaT = 0f; g.vx = g.vz = 0f; Ustaw(g, St.Stoi);
        dzwiek.Graj(BraxPlayDzwiek.Meta, .8f);
    }
    void Zakoncz()
    {
        Medal = pokonaniDzielnice >= 3 ? 3 : pokonaniDzielnice == 2 ? 2 : pokonaniDzielnice == 1 ? 1 : 0; Wygrana = Medal > 0;
        Wynik = wynik; Opis = "DZIELNICE " + pokonaniDzielnice + " / 3  •  KOMBO " + najCombo;
    }

    // ================================================================ sparks and dust
    const int MaxCz = 300;
    readonly float[] czX = new float[MaxCz], czY = new float[MaxCz], czVX = new float[MaxCz], czVY = new float[MaxCz], czZ = new float[MaxCz], czZy = new float[MaxCz], czMax = new float[MaxCz]; readonly uint[] czC = new uint[MaxCz]; int czN;
    void Czastka(float x, float z, float y, float vx, float vy, uint c, float zycie)
    {
        if (czN >= MaxCz) return; int i = czN++;
        czX[i] = x; czZ[i] = z; czY[i] = y; czVX[i] = vx; czVY[i] = vy; czC[i] = c; czZy[i] = czMax[i] = zycie;
    }
    void Iskry(float x, float z, float y, bool mocny)
    {
        for (int k = 0; k < (mocny ? 14 : 8); k++) { float a = Los(0f, 6.283f), v = Los(150f, mocny ? 420f : 280f); Czastka(x, z, y, (float)Math.Cos(a) * v, (float)Math.Sin(a) * v, Los() < .5f ? C(255, 240, 180) : C(255, 170, 60), Los(.15f, .3f)); }
    }
    void Kurz(float x, float z, int n) { for (int k = 0; k < n; k++) Czastka(x + Los(-30f, 30f), z, 4f, Los(-80f, 80f), Los(20f, 90f), C(150, 150, 160, 160), Los(.3f, .6f)); }
    void Czastki(float dt)
    {
        for (int i = 0; i < czN; i++)
        {
            czZy[i] -= dt; czX[i] += czVX[i] * dt; czY[i] += czVY[i] * dt; czVY[i] -= 600f * dt; czVX[i] *= 1f - 3f * dt;
            if (czZy[i] <= 0f) { int o = --czN; czX[i] = czX[o]; czY[i] = czY[o]; czVX[i] = czVX[o]; czVY[i] = czVY[o]; czZ[i] = czZ[o]; czZy[i] = czZy[o]; czMax[i] = czMax[o]; czC[i] = czC[o]; i--; }
        }
    }

    // ================================================================ the district's pictures (made once per district)
    BraxPlayObraz miasto, fasadaA, fasadaB;
    void Tlo()
    {
        var e = ekran; e.BezKlipu(); e.ox = e.oy = 0f;
        // the city far behind: towers, lit windows (and cranes in the port, the red bridge by the casino)
        Przezroczysty(e, 260);
        float bx = 0f;
        uint[] sylw = { C(22, 34, 52), C(30, 22, 48), C(40, 26, 30) };
        while (bx < 960f)
        {
            float w = Los(26f, 70f), h = Los(60f, 220f);
            e.Prost(bx, 260 - h, w, h, sylw[dzielnica]);
            for (float wy = 260 - h + 6; wy < 254; wy += 9) for (float wx = bx + 4; wx < bx + w - 4; wx += 7) if (Los() < .25f) e.Prost(wx, wy, 3, 4, Los() < .7f ? C(255, 210, 140, 200) : C(150, 200, 255, 180));
            bx += w + Los(2f, 12f);
        }
        if (dzielnica == 0) for (int k = 0; k < 3; k++) { float cx = 150 + k * 300; e.Linia(cx, 260, cx, 60, 6f, C(70, 50, 40)); e.Linia(cx - 40, 70, cx + 150, 70, 5f, C(70, 50, 40)); e.Linia(cx + 120, 70, cx + 120, 140, 1.5f, C(90, 80, 70)); e.Kolo(cx, 58, 3f, C(255, 50, 40)); }
        if (dzielnica == 2) { for (int k = 0; k < 2; k++) e.Prost(620 + k * 220, 60, 9, 200, C(170, 36, 40)); for (int s = 0; s < 24; s++) { float t0 = s / 24f, t1 = (s + 1) / 24f; e.Linia(624 + t0 * 220, 64 + (float)Math.Sin(t0 * Math.PI) * 80f, 624 + t1 * 220, 64 + (float)Math.Sin(t1 * Math.PI) * 80f, 2.5f, C(200, 40, 44)); } e.Linia(560, 200, 960, 200, 6f, C(150, 30, 34)); }
        miasto = Kopia(e, 960, 260);
        fasadaA = Fasada(e, 0); fasadaB = Fasada(e, 1);
        e.Czysc(0xFF000000u);
    }
    static void Przezroczysty(BraxPlayEkran e, int h) { for (int i = 0; i < 960 * h; i++) e.px[i] = 0; }
    static BraxPlayObraz Kopia(BraxPlayEkran e, int w, int h) { var o = new BraxPlayObraz(w, h); Array.Copy(e.px, o.p, w * h); return o; }
    // the street's facades: 960 x 330, two of them alternating along the street
    BraxPlayObraz Fasada(BraxPlayEkran e, int pol)
    {
        Przezroczysty(e, 330);
        var fb = sys.F("bi28"); var fs = sys.F("sb22"); var f14 = sys.F("sb14");
        string[][] szyldy = { new[] { "PORT BRAXHORN", "MAGAZYN 7", "BAR RYBAK", "DOK 3", "KONTENERY" }, new[] { "PULS CLUB", "BAR 24H", "MARKET BRAXHORN", "KEBAB", "BRAXHORN PLAY" }, new[] { "KASYNO T11", "HOTEL", "VIP", "BRAXHORN", "JACKPOT" } };
        uint[] neony = { C(60, 220, 255), C(255, 60, 200), C(255, 210, 70), C(80, 255, 120), C(255, 90, 60) };
        float x = 0f; int nr = pol * 3;
        while (x < 960f)
        {
            float w = Los(170f, 300f), h = Los(220f, 320f), top = 330 - h;
            if (x + w > 960f) w = 960f - x;
            uint baza = dzielnica == 0 ? C(70 + (int)Los(0, 30), 60 + (int)Los(0, 20), 54) : dzielnica == 1 ? C(56 + (int)Los(0, 40), 50 + (int)Los(0, 30), 70 + (int)Los(0, 40)) : C(110, 80, 40);
            if (dzielnica == 2 && nr % 3 == 0) baza = C(140, 104, 48);
            e.Prost(x, top, w, h, baza);
            if (dzielnica == 0) { for (float sx = x + 4; sx < x + w; sx += 8) e.Prost(sx, top, 2, h - 70, BraxPlayEkran.Jasniej(baza, .8f)); }
            e.Prost(x, top, w, 6, BraxPlayEkran.Jasniej(baza, 1.3f));
            // windows above, lit at random
            for (float wy = top + 20; wy < 330 - 100; wy += 34)
                for (float wx = x + 14; wx < x + w - 30; wx += 34)
                {
                    bool lit = Los() < .45f; e.Prost(wx, wy, 20, 24, lit ? C(255, 210, 140) : C(30, 34, 46));
                    if (lit) e.Prost(wx, wy + 11, 20, 2, C(200, 150, 90));
                }
            // the ground floor: a shop window lit, its sign in neon, a door, a shutter with graffiti
            e.Prost(x, 240, w, 90, BraxPlayEkran.Jasniej(baza, .7f));
            uint n = neony[(nr + pol) % neony.Length];
            if (w > 120f)
            {
                e.Prost(x + 16, 262, w * .55f, 56, C(250, 220, 170)); e.Prost(x + 18, 264, w * .55f - 4, 52, C(120, 90, 70, 120));
                e.Prost(x + w * .6f + 18, 270, 40, 60, C(30, 24, 20));
                string sz = szyldy[dzielnica][nr % szyldy[dzielnica].Length];
                if (fb != null) { float sk = Math.Min(1f, (w - 30) / Math.Max(1f, fb.Szerokosc(sz))); e.Prost(x + 10, 238, w - 20, 22, C(10, 10, 14)); fb.Pisz(e, sz, x + w * .5f, 235, n, sk, 0); }
            }
            else { e.Prost(x + 8, 260, w - 16, 70, C(70, 72, 80)); for (float sy = 262; sy < 330; sy += 6) e.Prost(x + 8, sy, w - 16, 1, C(50, 52, 60)); for (int k = 0; k < 4; k++) e.Linia(x + 14 + Los(0, w - 30), 280 + Los(0, 40), x + 14 + Los(0, w - 30), 280 + Los(0, 40), 4f, neony[(int)Los(0, 4.9f)]); }
            if (dzielnica == 2) for (float lx = x + 6; lx < x + w - 6; lx += 12) e.Kolo(lx, 232, 2.2f, ((int)(lx / 12) & 1) == 0 ? C(255, 230, 150) : C(255, 180, 60));
            x += w; nr++;
        }
        if (dzielnica == 0)
            for (int k = 0; k < 3; k++) { float cx = 60 + k * 320 + Los(0, 60); uint[] kc = { C(180, 60, 40), C(40, 100, 160), C(60, 140, 80) }; e.Prost(cx, 250, 150, 80, kc[k]); for (float sx = cx + 6; sx < cx + 150; sx += 9) e.Prost(sx, 252, 3, 76, BraxPlayEkran.Jasniej(kc[k], .75f)); if (f14 != null) f14.Pisz(e, "BRAXHORN LINE", cx + 75, 280, C(240, 240, 240), 1f, 0); }
        return Kopia(e, 960, 330);
    }

    // ================================================================ drawing
    float ZiemiaY(float z) => 330f + z * 1.4f;
    readonly List<Postac> lista = new List<Postac>();
    static readonly Comparison<Postac> PoGlebi = (a, b) => a.z.CompareTo(b.z);
    static readonly Predicate<Postac> Zniknal = o => o.st == St.Pokonany && o.znika > 1.2f;
    public override void Rysuj(BraxPlayEkran e)
    {
        e.BezKlipu();
        float sx_ = wstrzas > 0f ? (float)Math.Sin(czasAnim * 70f) * wstrzas * 5f : 0f;
        e.ox = 0f; e.oy = 0f;
        // the sky, the city behind (slow), the facades (with the street), the pavement and the road
        uint[] nieboG = { C(8, 14, 30), C(18, 8, 34), C(26, 10, 20) }, nieboD = { C(30, 54, 80), C(70, 30, 80), C(110, 50, 40) };
        e.GradientV(0, 0, 960, 300, nieboG[dzielnica], nieboD[dzielnica]);
        float mx = -((camX * .25f) % 960f);
        e.Obraz(miasto, mx, 20); e.Obraz(miasto, mx + 960f, 20);
        e.ox = sx_;
        float fx = -(camX % 1920f);
        for (float x = fx; x < 960f; x += 1920f) { e.Obraz(fasadaA, x, 0); e.Obraz(fasadaB, x + 960f, 0); }
        e.Prost(-10, 330, 980, 34, C(92, 92, 100));
        for (float x = -(camX % 60f); x < 960f; x += 60f) e.Prost(x, 330, 2, 34, C(70, 70, 78));
        e.Prost(-10, 362, 980, 6, C(180, 180, 186));
        e.GradientV(-10, 368, 980, 172, C(44, 46, 54), C(26, 28, 34));
        for (float x = -(camX % 160f); x < 960f; x += 160f) e.Prost(x, 448, 70, 5, C(230, 220, 160, 200));
        // the street lamps: their light on the pavement
        for (float lx = -(camX % 480f) + 200f; lx < 1100f; lx += 480f)
        {
            e.Blask(lx + 30f, 380f, 170f, C(255, 200, 120, 70), 1.4f, .45f);
            e.Linia(lx, 334, lx, 150, 5f, C(30, 30, 36)); e.Linia(lx, 152, lx + 34, 152, 4f, C(30, 30, 36));
            e.Prost(lx + 26, 150, 18, 7, C(255, 230, 170)); e.Blask(lx + 35, 156, 40f, C(255, 220, 150, 150));
        }
        // the kebab on the street
        if (kebabX > 0f) { float kx = kebabX - camX, ky = ZiemiaY(kebabZ); e.Elipsa(kx, ky, 26, 6, C(0, 0, 0, 90)); e.Elipsa(kx, ky - 8, 22, 9, C(240, 220, 180)); e.Elipsa(kx, ky - 12, 16, 6, C(150, 80, 40)); e.Linia(kx - 10, ky - 14, kx + 10, ky - 12, 2f, C(90, 170, 70)); e.Blask(kx, ky - 10, 30f, C(255, 220, 120, (int)(60 + 40 * Math.Sin(czasAnim * 6f)))); }
        // the fighters by their depth
        lista.Clear(); lista.AddRange(wrogowie); lista.Add(g);
        lista.Sort(PoGlebi);
        foreach (var p in lista) RysujPostac(e, p);
        for (int i = 0; i < czN; i++) { float a = czZy[i] / czMax[i]; e.Kolo(czX[i] - camX, ZiemiaY(czZ[i]) - czY[i], 2.6f, BraxPlayEkran.Alfa(czC[i], a)); }
        e.ox = 0f;
        Hud(e);
        if (faza == Faza.Karta) KartaDzielnicy(e);
        else if (faza == Faza.Czysto) Plansza(e, "DZIELNICA " + Dzielnice[dzielnica] + " CZYSTA!", dzielnica < 2 ? "A   NASTĘPNA DZIELNICA" : "A   WYNIK");
        else if (faza == Faza.Koniec_) Plansza(e, zycia > 0 ? "MIASTO OCZYSZCZONE!" : "KONIEC GRY", "A   DALEJ");
    }

    // ---- a fighter: a skeleton in its pose (side view), drawn far limbs first
    void RysujPostac(BraxPlayEkran e, Postac p)
    {
        float sk = p.skala * (.9f + .16f * p.z / ZMax), gx = p.x - camX, gy = ZiemiaY(p.z);
        if (gx < -120f || gx > 1080f) return;
        float alfa = p.st == St.Pokonany ? Math.Max(0f, 1f - p.znika / 1.2f) * (((int)(p.znika * 12f) & 1) == 0 ? 1f : .4f) : (p.nietykalny > 0f && ((int)(czasAnim * 14f) & 1) == 0 ? .45f : 1f);
        e.Elipsa(gx, gy, 32 * sk, 7 * sk, C(0, 0, 0, (int)(100 * alfa)));
        if (p.st == St.Lezy || p.st == St.Pokonany || (p.st == St.Wstaje && p.stT < .2f)) { Lezacy(e, p, gx, gy, sk, alfa); return; }
        int k = p.kier; float t = p.stT, a = p.animT;
        // the pose (radians): the torso's lean, the thighs and knees, the upper arms and elbows; front = the side facing
        float lean = .05f, h1 = .12f, h2 = -.14f, k1 = .25f, k2 = .3f, a1 = .5f, e1 = 2.1f, a2 = .3f, e2 = 2.2f, kucnij = 0f;
        float oddech = (float)Math.Sin(a * 3f) * .03f;
        switch (p.st)
        {
            case St.Stoi: lean += oddech; break;
            case St.Idzie:
                {
                    float ph = a * 9f * (p.szybkosc / 160f), s = (float)Math.Sin(ph);
                    h1 = s * .5f; h2 = -s * .5f; k1 = .2f + Math.Max(0f, -s) * .9f; k2 = .2f + Math.Max(0f, s) * .9f; a1 = .4f - s * .25f; a2 = .3f + s * .25f; lean = .1f; kucnij = Math.Abs(s) * -2f;
                    break;
                }
            case St.Cios:
                {
                    float wz = p.gracz ? 0f : .17f, faza_ = Ogr((t - wz) / .1f, 0f, 1f) * (1f - Ogr((t - wz - .14f) / .1f, 0f, 1f));
                    if (!p.gracz && t < wz) { a1 = .5f - t * 3f; e1 = 2.4f; lean = -.1f; }
                    lean = .15f + faza_ * .12f;
                    if (p.ciosNr == 2) { a2 = Lerp(.3f, 1.55f, faza_); e2 = Lerp(2.2f, .1f, faza_); }
                    else if (p.ciosNr == 3) { a1 = Lerp(.5f, 1.35f, faza_); e1 = Lerp(2.1f, .9f, faza_); lean = .25f + faza_ * .2f; h1 = .3f; }
                    else { a1 = Lerp(.5f, 1.55f, faza_); e1 = Lerp(2.1f, .1f, faza_); }
                    break;
                }
            case St.Kopniecie:
                {
                    float wz = p.gracz ? 0f : .15f, faza_ = Ogr((t - wz) / .14f, 0f, 1f) * (1f - Ogr((t - wz - .24f) / .12f, 0f, 1f));
                    h1 = Lerp(.1f, 1.55f, faza_); k1 = Lerp(1.2f, .05f, faza_); lean = -.3f * faza_; a1 = .6f; a2 = -.4f * faza_;
                    break;
                }
            case St.Skok:
                h1 = p.wPowietrzuKop ? 1.3f : .9f; k1 = p.wPowietrzuKop ? .1f : 1.6f; h2 = .3f; k2 = 1.7f; a1 = 1f; a2 = -.6f; lean = p.wPowietrzuKop ? -.25f : .15f;
                break;
            case St.Specjal:
                a1 = 1.55f; e1 = .2f; a2 = -1.4f; e2 = .2f; h1 = .3f; h2 = -.3f; lean = 0f;
                break;
            case St.Trafiony: lean = -.4f; a1 = -.2f; a2 = .9f; e1 = 1f; h1 = -.1f; h2 = .25f; break;
            case St.Leci: lean = -1.2f - t * 2f; h1 = .9f; h2 = 1.3f; k1 = .5f; k2 = .3f; a1 = 2.4f; a2 = 2f; break;
            case St.Wstaje: lean = .5f - t * 1.2f; h1 = 1.2f - t * 2f; k1 = 1.8f - t * 3f; kucnij = 30f * (1f - t / .4f); break;
        }
        // the joints
        float L_ud = 36f * sk, L_gol = 36f * sk, L_tul = 50f * sk, L_ram = 28f * sk, L_przed = 27f * sk, R_gl = 13f * sk;
        float hipY = gy - p.y - (L_ud + L_gol) * .96f + kucnij * sk, hipX = gx;
        float sx = hipX + (float)Math.Sin(lean) * L_tul * k, sy = hipY - (float)Math.Cos(lean) * L_tul;
        float hx = sx + (float)Math.Sin(lean) * (R_gl + 5f * sk) * k, hy = sy - (float)Math.Cos(lean) * (R_gl + 5f * sk);
        uint kur = Mn(p.kurtka, alfa), kurD = Mn(BraxPlayEkran.Jasniej(p.kurtka, .68f), alfa), spo = Mn(p.spodnie, alfa), spoD = Mn(BraxPlayEkran.Jasniej(p.spodnie, .68f), alfa);
        uint but = Mn(p.buty, alfa), butD = Mn(BraxPlayEkran.Jasniej(p.buty, .7f), alfa), sko = Mn(p.skora, alfa), skoD = Mn(BraxPlayEkran.Jasniej(p.skora, .8f), alfa);
        if (p.trafionyT > 0f) { kur = Mn(C(255, 255, 255), alfa); spo = kur; }
        // far leg, far arm
        Noga(e, hipX - 3f * sk * k, hipY, h2, k2, L_ud, L_gol, k, sk, spoD, butD);
        Reka(e, sx - 4f * sk * k, sy + 4f * sk, a2, e2, L_ram, L_przed, k, sk, kurD, skoD);
        // the torso: jacket, its stripe; the head
        e.Konczyna(hipX, hipY, 11f * sk, sx, sy, 14f * sk, kur);
        e.Linia(hipX + 6f * sk * k, hipY - 4f * sk, sx + 7f * sk * k, sy + 6f * sk, Math.Max(1f, 3f * sk), Mn(p.kurtka2, alfa));
        e.Kolo(hx, hy, R_gl, sko);
        Wlosy(e, p, hx, hy, R_gl, k, alfa);
        e.Kolo(hx + 6f * sk * k, hy - 2f * sk, Math.Max(.8f, 1.8f * sk), Mn(C(20, 20, 24), alfa));
        e.Linia(hx + 9f * sk * k, hy + 1f * sk, hx + 13f * sk * k, hy + 3f * sk, Math.Max(1f, 2f * sk), skoD);
        // near leg, near arm
        Noga(e, hipX + 3f * sk * k, hipY, h1, k1, L_ud, L_gol, k, sk, spo, but);
        Reka(e, sx + 3f * sk * k, sy + 4f * sk, a1, e1, L_ram, L_przed, k, sk, kur, sko);
        if (p.gracz && sk > .85f) { float bx = sx - 2f * sk * k, by = sy + 18f * sk; e.Kolo(bx, by, 4f * sk, Mn(C(240, 184, 40), alfa)); }
    }
    static uint Mn(uint c, float a) => a >= .999f ? c : BraxPlayEkran.Alfa(c, a);
    void Noga(BraxPlayEkran e, float x, float y, float kat, float kolano, float L1, float L2, int k, float sk, uint c, uint but)
    {
        float kx = x + (float)Math.Sin(kat) * L1 * k, ky = y + (float)Math.Cos(kat) * L1;
        float g2 = kat - kolano, fx = kx + (float)Math.Sin(g2) * L2 * k, fy = ky + (float)Math.Cos(g2) * L2;
        e.Konczyna(x, y, 9f * sk, kx, ky, 8f * sk, c); e.Konczyna(kx, ky, 8f * sk, fx, fy, 6.5f * sk, c);
        float sg = g2 + 1.5708f; e.Konczyna(fx - (float)Math.Sin(sg) * 3f * sk * k, fy, 5.5f * sk, fx + (float)Math.Sin(sg) * 13f * sk * k, fy + (float)Math.Cos(sg) * 13f * sk, 5f * sk, but);
    }
    void Reka(BraxPlayEkran e, float x, float y, float kat, float lokiec, float L1, float L2, int k, float sk, uint c, uint skora)
    {
        float ex = x + (float)Math.Sin(kat) * L1 * k, ey = y + (float)Math.Cos(kat) * L1;
        float g2 = kat + lokiec, wx = ex + (float)Math.Sin(g2) * L2 * k, wy = ey + (float)Math.Cos(g2) * L2;
        e.Konczyna(x, y, 7f * sk, ex, ey, 6f * sk, c); e.Konczyna(ex, ey, 6f * sk, wx, wy, 5.5f * sk, c);
        e.Kolo(wx, wy, 6.5f * sk, skora);
    }
    void Wlosy(BraxPlayEkran e, Postac p, float hx, float hy, float r, int k, float alfa)
    {
        uint w = Mn(p.wlosy, alfa);
        switch (p.fryzura)
        {
            case 0: e.Kolo(hx - r * .3f * k, hy - r * .4f, r * .35f, Mn(C(255, 255, 255, 70), alfa)); break;                                  // bald: shine
            case 1: e.Elipsa(hx - r * .15f * k, hy - r * .55f, r * .95f, r * .55f, w); break;                                                // short
            case 2: e.Elipsa(hx, hy - r * .5f, r * 1.02f, r * .6f, Mn(p.kurtka, alfa)); e.Elipsa(hx + r * .9f * k, hy - r * .25f, r * .7f, r * .2f, Mn(p.kurtka, alfa)); break;   // cap
            default: e.Elipsa(hx - r * .2f * k, hy - r * .45f, r, r * .6f, w); e.Elipsa(hx + r * .2f * k, hy + r * .55f, r * .7f, r * .5f, w); break;      // grey hair and a beard
        }
    }
    void Lezacy(BraxPlayEkran e, Postac p, float gx, float gy, float sk, float alfa)
    {
        int k = p.kier; float y = gy - 9f * sk;
        uint kur = Mn(p.kurtka, alfa), spo = Mn(p.spodnie, alfa), sko = Mn(p.skora, alfa), but = Mn(p.buty, alfa);
        float hipX = gx + 6f * sk * k, glX = gx - 50f * sk * k;
        e.Konczyna(hipX, y, 10f * sk, glX + 12f * sk * k, y - 2f * sk, 13f * sk, kur);
        e.Kolo(glX, y - 4f * sk, 13f * sk, sko); Wlosy(e, p, glX, y - 4f * sk, 13f * sk, -k, alfa);
        e.Konczyna(hipX, y, 9f * sk, hipX + 34f * sk * k, y - 16f * sk, 8f * sk, spo); e.Konczyna(hipX + 34f * sk * k, y - 16f * sk, 8f * sk, hipX + 62f * sk * k, y - 2f * sk, 6.5f * sk, spo);
        e.Konczyna(hipX + 62f * sk * k, y - 4f * sk, 5f * sk, hipX + 66f * sk * k, y - 16f * sk, 5f * sk, but);
        e.Konczyna(glX + 20f * sk * k, y - 6f * sk, 6f * sk, glX + 30f * sk * k, y - 30f * sk, 5.5f * sk, kur);
    }

    // ================================================================ the screens
    void Hud(BraxPlayEkran e)
    {
        var f44 = sys.F("bi44"); var f22 = sys.F("sb22"); var f18 = sys.F("sb18"); var f14 = sys.F("sb14");
        uint bial = 0xFFFFFFFFu, szary = C(170, 178, 196), zloto = C(255, 210, 70);
        e.GradientV(0, 0, 960, 86, C(0, 0, 0, 170), C(0, 0, 0, 0));
        if (f22 != null) f22.PiszCien(e, "BRAX", 22, 10, zloto);
        e.Zaokr(22, 40, 250, 16, 6, C(40, 20, 20, 220)); e.Zaokr(22, 40, 250 * Math.Max(0f, g.hp) / g.hpMax, 16, 6, g.hp > 35f ? C(90, 220, 110) : C(255, 80, 60));
        e.Zaokr(22, 62, 160, 9, 4, C(20, 30, 50, 220)); e.Zaokr(22, 62, 160 * energia / 100f, 9, 4, energia >= 30f ? C(60, 200, 255) : C(60, 100, 150));
        if (f14 != null) f14.Pisz(e, energia >= 30f ? "X  SPECJAL" : "ENERGIA", 190, 58, energia >= 30f ? C(120, 220, 255) : szary);
        for (int i = 0; i < zycia; i++) { e.Kolo(96 + i * 22, 20, 8f, C(255, 70, 70)); e.Kolo(92 + i * 22, 17, 3f, C(255, 160, 160)); }
        if (f22 != null) { f22.Pisz(e, Dzielnice[dzielnica] + "   FALA " + Math.Min(fala, 4) + "/4", 480, 10, bial, 1f, 0); f22.Pisz(e, wynik.ToString("000000"), 938, 10, zloto, 1f, 1); }
        if (combo >= 2 && f44 != null) f44.PiszCien(e, combo + " KOMBO", 938, 40, C(255, 150 + Math.Min(105, combo * 10), 60), 1f, 1, 2f);
        // the last one hit (or the boss): its name and strength
        Postac c = null; foreach (var o in wrogowie) if (o.boss) c = o; if (c == null && ostatniCelT > 0f && ostatniCel != null && wrogowie.Contains(ostatniCel)) c = ostatniCel;
        if (c != null && f18 != null) { f18.Pisz(e, c.imie, 480, 40, c.boss ? C(255, 110, 80) : szary, 1f, 0); e.Zaokr(380, 64, 200, 10, 4, C(40, 20, 20, 220)); e.Zaokr(380, 64, 200 * Math.Max(0f, c.hp) / c.hpMax, 10, 4, C(255, 90, 60)); }
        if (dalej && blokada < 0f && dalejT < 6f && ((int)(czasAnim * 3f) & 1) == 0 && f44 != null) f44.PiszCien(e, "DALEJ  ►", 860, 230, C(90, 230, 110), 1f, 1, 2f);
        if (czasAnim < komunikatDo && f44 != null) { float a = Math.Min(1f, (komunikatDo - czasAnim) * 2.5f); f44.PiszCien(e, komunikat, 480, 150, BraxPlayEkran.Alfa(komunikatBarwa, a), 1f, 0, 3f); }
    }
    void Panel(BraxPlayEkran e, float x, float y, float w, float h)
    {
        e.Zaokr(x, y, w, h, 16, C(12, 6, 20, 228));
        e.GradientH(x + 16, y, w - 32, 3, C(176, 64, 240, 0), C(176, 64, 240, 255));
        e.GradientH(x + w * .5f, y, w * .5f - 16, 3, C(176, 64, 240, 255), C(176, 64, 240, 0));
    }
    void KartaDzielnicy(BraxPlayEkran e)
    {
        float a = Wygladz(fazaT / .45f), y0 = 100f + (1f - a) * 30f;
        Panel(e, 250, y0, 460, 300);
        var f72 = sys.F("bi72"); var f22 = sys.F("sb22"); var f14 = sys.F("sb14");
        if (f14 != null) f14.Pisz(e, "STREET LEGENDS  •  DZIELNICA " + (dzielnica + 1) + " / 3", 480, y0 + 16, C(200, 140, 255), 1f, 0);
        if (f72 != null) f72.PiszCien(e, Dzielnice[dzielnica], 480, y0 + 36, 0xFFFFFFFFu, 1f, 0, 3f);
        if (f22 != null) f22.Pisz(e, "3 FALE  •  BOSS: " + Bossowie[dzielnica], 480, y0 + 128, C(255, 140, 110), 1f, 0);
        if (f14 != null) { f14.Pisz(e, "A cios (trzy razy: kombinacja)   B kopnięcie   Y skok (B w powietrzu)", 480, y0 + 172, C(170, 178, 196), 1f, 0); f14.Pisz(e, "X cios specjalny (energia z trafień)   KEBAB na ulicy dodaje sił", 480, y0 + 194, C(170, 178, 196), 1f, 0); }
        if (f22 != null) f22.PiszCien(e, "A   WALCZ", 480, y0 + 240, C(90, 230, 110), 1f, 0);
    }
    void Plansza(BraxPlayEkran e, string tytul, string dalej_)
    {
        float a = Wygladz(fazaT / .45f), y0 = 130f + (1f - a) * 30f;
        Panel(e, 230, y0, 500, 230);
        var f44 = sys.F("bi44"); var f28 = sys.F("sb28"); var f22 = sys.F("sb22");
        if (f44 != null) f44.PiszCien(e, tytul, 480, y0 + 24, C(255, 210, 70), 1f, 0, 3f);
        if (f28 != null) f28.Pisz(e, "PUNKTY  " + wynik.ToString("000000") + "     KOMBO  " + najCombo, 480, y0 + 96, 0xFFFFFFFFu, 1f, 0);
        if (f22 != null) f22.PiszCien(e, dalej_, 480, y0 + 170, C(90, 230, 110), 1f, 0);
    }
}
