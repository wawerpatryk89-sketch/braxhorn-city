using System;
using System.Collections.Generic;

// MIASTO MISTRZÓW - BRAXHORN PLAY: FIGHTER (the owner's cover "BRAXHORN FIGHTER - WALKI BOKS / MMA": two fighters in the ring under
// the arena's lights; owner 05:11 "żeby te gry były trochę lepsze ... pod konsolę wszystko"). Boxing in the BRAXHORN CHAMPION
// ARENA: five rivals one after another, the last the champion; three rounds of a minute; knockdowns with the referee's count
// (A pressed fast gets you up), three knockdowns or ten counted end it, else the judges' points. The fighters drawn by code:
// jointed bodies (arms and legs bent by two-bone IK) posed by what each does - guard, jab, hook, uppercut, block, slip, a
// punch's snap of the head, falling, rising, arms up. A jab (fast), B hook (harder), Y uppercut (hits a slipping man, breaks a
// tired guard), X guard (a blocked punch costs breath), down: slip under jabs and hooks. Breath (the blue bar): punches spend
// it; empty, they go slow and soft. A punch into a man throwing his own counts as a counter and hurts more.
public sealed class BraxPlayFighter : BraxPlayGra
{
    const float Ziemia = 446f, RingL = 150f, RingP = 810f, CzasRundy = 60f, Skala = 1.32f, Glowa_ = 215f * Skala, Odstep = 112f;
    const int Rundy = 3;
    enum St { Stoi, Prosty, Sierpowy, Podbrodkowy, Garda, Unik, Trafiony, Lezy, Wstaje, Zwyciezca, Przegrany }
    // the punches: [1] jab, [2] hook, [3] uppercut
    static readonly float[] Rozbieg = { 0f, .09f, .17f, .22f }, Akcja = { 0f, .07f, .08f, .09f }, Powrot = { 0f, .15f, .26f, .34f };
    static readonly float[] Obrazenia = { 0f, 4.2f, 8.5f, 13f }, Zasieg = { 0f, 170f, 142f, 122f }, Koszt = { 0f, 5f, 10f, 15f }, Ogluszenie = { 0f, .22f, .38f, .55f };

    sealed class Z
    {
        public string imie = "", ksywa = "", bilans = ""; public bool gracz, sedzia;
        public float x, vx, zycie = 100f, slad = 100f, kondycja = 100f; public int kier = 1;
        public St stan; public float t, stun; public bool trafil; public int kolejka, glowaUd;
        public int nokdauny, trafienia, ciosy, punkty, seria; public bool trafionyWRundzie;
        public uint skora, spodenki, pas, rekawice, mankiet, wlosy, buty; public int fryzura; public bool broda; public float tusza = 1f, wzrost = 1f;
        public float sila = 1f, szybkosc = 1f, obrona = .4f, reakcja = .18f, agresja = .45f;
        public float decyzja, ruchSI, obronaZa, gardaDo, unikDo; public int obronaTyp;
        public float krok, blysk, wstanie, postep;
        public bool zmeczony;
    }
    sealed class Iskra { public float x, y, vx, vy, zycie, r; public uint c; public bool blask; }
    sealed class Napis { public string s; public float x, y, t; public uint c; public float skala; }

    readonly Z gracz = new Z(), sedzia = new Z();
    Z rywal;
    readonly List<Iskra> iskry = new List<Iskra>();
    readonly List<Napis> napisy = new List<Napis>();
    readonly List<float> flesze = new List<float>();
    int nrRywala, runda = 1, pokonani, nokauty, faza; float fazaT, zegar = CzasRundy, liczba, zwolnij, wstrzas, tlum, komDo; string kom = "";
    bool koWalki, wygralGracz; float bonusZycie;
    BraxPlayObraz tlo;

    sealed class R { public string imie, ksywa, bilans; public uint skora, spodenki, pas, rekawice, wlosy; public int fryzura; public bool broda; public float tusza, wzrost, sila, szybkosc, obrona, reakcja, agresja; }
    static readonly R[] Rywale =
    {
        new R { imie = "TOMEK", ksywa = "BLOK", bilans = "9-4-1", skora = 0xFFE0B090u, spodenki = 0xFF2050C0u, pas = 0xFFE8E8F0u, rekawice = 0xFF2060E0u, wlosy = 0xFF5A3A20u, fryzura = 1, tusza = 1.04f, wzrost = .98f, sila = .82f, szybkosc = .9f, obrona = .42f, reakcja = .21f, agresja = .32f },
        new R { imie = "DAREK", ksywa = "ŻYLETA", bilans = "12-3-0", skora = 0xFFD8A47Cu, spodenki = 0xFFE8E8EEu, pas = 0xFF20B060u, rekawice = 0xFF20B868u, wlosy = 0xFF1C1410u, fryzura = 2, tusza = .94f, wzrost = 1.02f, sila = .9f, szybkosc = 1.16f, obrona = .36f, reakcja = .17f, agresja = .52f },
        new R { imie = "IVAN", ksywa = "MŁOT", bilans = "15-2-0", skora = 0xFFF0C8A8u, spodenki = 0xFF6A2A90u, pas = 0xFFF0C040u, rekawice = 0xFF26262Cu, wlosy = 0xFFC09060u, fryzura = 0, broda = true, tusza = 1.14f, wzrost = 1.05f, sila = 1.32f, szybkosc = .82f, obrona = .28f, reakcja = .24f, agresja = .46f },
        new R { imie = "KAMIL", ksywa = "CIEŃ", bilans = "18-1-0", skora = 0xFF7A4E34u, spodenki = 0xFF18181Cu, pas = 0xFFC0C4D0u, rekawice = 0xFFEDEDF0u, wlosy = 0xFF0E0A08u, fryzura = 1, tusza = .98f, wzrost = 1.0f, sila = 1.05f, szybkosc = 1.06f, obrona = .58f, reakcja = .13f, agresja = .36f },
        new R { imie = "ROMAN", ksywa = "TYTAN", bilans = "24-0-0", skora = 0xFFC8946Cu, spodenki = 0xFFF2F2F6u, pas = 0xFFF0B020u, rekawice = 0xFFF0B428u, wlosy = 0xFF2A1A10u, fryzura = 0, broda = true, tusza = 1.1f, wzrost = 1.06f, sila = 1.24f, szybkosc = 1.05f, obrona = .55f, reakcja = .12f, agresja = .55f },
    };
    static uint K(uint argb) => argb.ToAbgr();

    public override void Zacznij()
    {
        Ziarno(4321u + (uint)trudnosc * 31u);
        gracz.gracz = true; gracz.imie = "TY"; gracz.ksywa = "BRAXHORN"; gracz.bilans = "";
        gracz.skora = K(0xFFD09A72u); gracz.spodenki = K(0xFF141418u); gracz.pas = K(0xFFE8B030u); gracz.rekawice = K(0xFFE02828u); gracz.mankiet = K(0xFFF0C040u);
        gracz.wlosy = K(0xFF201510u); gracz.fryzura = 1; gracz.buty = K(0xFF141418u); gracz.tusza = 1.02f; gracz.wzrost = 1f;
        sedzia.sedzia = true; sedzia.skora = K(0xFFE2B08Cu); sedzia.spodenki = K(0xFF16161Au); sedzia.pas = K(0xFF16161Au); sedzia.rekawice = sedzia.skora; sedzia.mankiet = K(0xFFF4F4F6u);
        sedzia.wlosy = K(0xFF9A9AA0u); sedzia.fryzura = 1; sedzia.buty = K(0xFF101012u); sedzia.tusza = .96f; sedzia.wzrost = .97f;
        if (sys.demo) { gracz.sila = 1.15f; gracz.szybkosc = 1.05f; gracz.obrona = .5f; gracz.reakcja = .1f; gracz.agresja = .62f; }
        Tlo();
        NowyRywal(0);
        dzwiek.Muzyka(BraxPlayDzwiek.MuzykaWalka, .3f);
    }

    void NowyRywal(int n)
    {
        nrRywala = n; var r = Rywale[n]; float[] tr = { .72f, 1f, 1.2f };
        rywal = new Z
        {
            imie = r.imie, ksywa = r.ksywa, bilans = r.bilans, skora = K(r.skora), spodenki = K(r.spodenki), pas = K(r.pas), rekawice = K(r.rekawice), mankiet = K(0xFFF4F4F6u),
            wlosy = K(r.wlosy), fryzura = r.fryzura, broda = r.broda, buty = K(0xFF18181Cu), tusza = r.tusza, wzrost = r.wzrost,
            sila = r.sila * new[] { .8f, 1f, 1.15f }[trudnosc], szybkosc = r.szybkosc, obrona = Math.Min(.85f, r.obrona * tr[trudnosc]),
            reakcja = r.reakcja * new[] { 1.35f, 1f, .85f }[trudnosc], agresja = r.agresja * new[] { .8f, 1f, 1.15f }[trudnosc], kier = -1
        };
        gracz.zycie = gracz.slad = 100f; gracz.kondycja = 100f; gracz.nokdauny = 0; gracz.punkty = 0; gracz.trafienia = 0; gracz.seria = 0;
        runda = 1; zegar = CzasRundy; Pozycje(); Faza(0);
    }

    void Pozycje()
    {
        gracz.x = 330f; rywal.x = 630f; gracz.vx = rywal.vx = 0f; Do(gracz, St.Stoi); Do(rywal, St.Stoi);
        gracz.trafionyWRundzie = rywal.trafionyWRundzie = false;
    }
    void Faza(int f) { faza = f; fazaT = 0f; }
    void Do(Z z, St s) { z.stan = s; z.t = 0f; z.trafil = false; }
    void Komunikat(string s, float t) { kom = s; komDo = czas + t; }
    void Pisz(string s, float x, float y, uint c, float sk = 1f) { napisy.Add(new Napis { s = s, x = x, y = y, c = c, skala = sk }); }
    static bool Atak(St s) => s == St.Prosty || s == St.Sierpowy || s == St.Podbrodkowy;
    static bool Wolny(St s) => s == St.Stoi || s == St.Garda || s == St.Unik;

    // ================================================================ the step
    public override void Krok(float dt, BraxPlayWejscie w)
    {
        float rdt = dt;
        if (zwolnij > 0f) { zwolnij -= rdt; dt *= .3f; }
        fazaT += rdt;
        wstrzas = Math.Max(0f, wstrzas - rdt * 3f); tlum = Math.Max(0f, tlum - rdt * .35f);
        for (int i = flesze.Count - 1; i >= 0; i--) { flesze[i] -= rdt; if (flesze[i] <= 0f) flesze.RemoveAt(i); }
        if (Los() < rdt * (2f + tlum * 14f)) flesze.Add(.09f);
        for (int i = iskry.Count - 1; i >= 0; i--) { var s = iskry[i]; s.x += s.vx * dt; s.y += s.vy * dt; s.vy += 900f * dt; s.zycie -= dt; if (s.zycie <= 0f) iskry.RemoveAt(i); }
        for (int i = napisy.Count - 1; i >= 0; i--) { napisy[i].t += rdt; napisy[i].y -= rdt * 30f; if (napisy[i].t > 1.1f) napisy.RemoveAt(i); }
        foreach (var z in new[] { gracz, rywal }) { z.slad = Math.Max(z.zycie, z.slad - rdt * 14f); z.blysk = Math.Max(0f, z.blysk - rdt * 4f); }
        dzwiek.Petla(BraxPlayDzwiek.PetlaTlum, .22f + tlum * .5f, .9f + tlum * .2f);

        switch (faza)
        {
            case 0:                                                    // the card: TY vs him
                if (fazaT > 3.2f || (fazaT > .8f && w.Wcisnal(BraxPlayWejscie.A))) { Faza(1); }
                return;
            case 1:                                                    // RUNDA N ... WALCZ!
                if (fazaT < rdt * 1.5f) { dzwiek.Graj(BraxPlayDzwiek.Gong, .9f); Komunikat("RUNDA " + runda, 1.3f); }
                if (fazaT > 1.4f) { Faza(2); Komunikat("WALCZ!", .8f); dzwiek.Graj(BraxPlayDzwiek.Gong, .7f, 1.2f); tlum = .6f; }
                Animuj(gracz, dt); Animuj(rywal, dt);
                return;
            case 3: Liczenie(dt, rdt, w); return;
            case 4:                                                    // between the rounds
                Animuj(gracz, dt); Animuj(rywal, dt);
                gracz.x += (240f - gracz.x) * Math.Min(1f, dt * 2f); rywal.x += (720f - rywal.x) * Math.Min(1f, dt * 2f);
                if (fazaT > 3f)
                {
                    if (runda >= Rundy) Decyzja();
                    else
                    {
                        runda++; zegar = CzasRundy;
                        foreach (var z in new[] { gracz, rywal }) { z.zycie = Math.Min(100f, z.zycie + 18f); z.kondycja = 100f; }
                        Pozycje(); Faza(1);
                    }
                }
                return;
            case 5:                                                    // the fight's end
                Animuj(gracz, dt); Animuj(rywal, dt);
                if (fazaT > 4.2f)
                {
                    if (wygralGracz && nrRywala < Rywale.Length - 1) NowyRywal(nrRywala + 1);
                    else Koniec = true;
                }
                return;
        }
        // ---- the fight
        zegar -= dt;
        if (zegar <= 0f)
        {
            zegar = 0f; dzwiek.Graj(BraxPlayDzwiek.Gong, .9f); Komunikat("KONIEC RUNDY " + runda, 2.2f);
            if (!gracz.trafionyWRundzie) { sys.Osiagniecie(1, 2); Pisz("NIETYKALNY!", gracz.x, Ziemia - Glowa_ - 60f, BraxPlayEkran.C(255, 210, 70), 1.2f); }
            Faza(4); Do(gracz, St.Stoi); Do(rywal, St.Stoi); return;
        }
        float ruch; int atak; bool garda, unik;
        if (sys.demo) SI(gracz, rywal, dt, out ruch, out atak, out garda, out unik);
        else
        {
            ruch = w.Skret;
            atak = w.Wcisnal(BraxPlayWejscie.A) ? 1 : w.Wcisnal(BraxPlayWejscie.B) ? 2 : w.Wcisnal(BraxPlayWejscie.Y) ? 3 : 0;
            garda = w.Trzyma(BraxPlayWejscie.X); unik = w.Trzyma(BraxPlayWejscie.Dol) || w.Pion > .5f;
        }
        Steruj(gracz, rywal, dt, ruch, atak, garda, unik);
        if (faza != 2) return;
        SI(rywal, gracz, dt, out ruch, out atak, out garda, out unik);
        Steruj(rywal, gracz, dt, ruch, atak, garda, unik);
        // apart, inside the ropes
        float d = rywal.x - gracz.x;
        if (Math.Abs(d) < Odstep) { float p = (Odstep - Math.Abs(d)) * .5f * Math.Sign(d == 0f ? 1f : d); gracz.x -= p; rywal.x += p; }
        gracz.x = Ogr(gracz.x, RingL, RingP); rywal.x = Ogr(rywal.x, RingL, RingP);
    }

    void Steruj(Z ja, Z on, float dt, float ruch, int atak, bool garda, bool unik)
    {
        ja.t += dt;
        ja.kier = on.x >= ja.x ? 1 : -1;
        if (Atak(ja.stan))
        {
            int k = (int)ja.stan; float wol = ja.zmeczony ? 1.45f : 1f;
            float r = Rozbieg[k] * wol, a = r + Akcja[k], p = a + Powrot[k] * wol;
            if (!ja.trafil && ja.t >= r) { ja.trafil = true; Uderz(ja, on, k); if (faza != 2) return; }
            if (atak > 0 && ja.t > r) ja.kolejka = atak;                   // the next punch pressed early: a combination
            if (ja.t >= p) { if (ja.kolejka > 0 && ja.kondycja >= 1f) Zadaj(ja, ja.kolejka); else Do(ja, St.Stoi); }
            if (ja.t > r * .5f && ja.t < a) ja.x += ja.kier * 80f * dt;    // the step into it
            ja.vx *= 1f - Math.Min(1f, dt * 8f);
        }
        else if (ja.stan == St.Trafiony)
        {
            if (ja.t >= ja.stun) Do(ja, St.Stoi);
            ja.vx *= 1f - Math.Min(1f, dt * 5f);
        }
        else if (Wolny(ja.stan))
        {
            if (atak > 0 && ja.kondycja >= 1f) Zadaj(ja, atak);
            else
            {
                St chce = garda ? St.Garda : unik ? St.Unik : St.Stoi;
                if (ja.stan != chce) Do(ja, chce);
                float sp = ja.stan == St.Garda ? .45f : ja.stan == St.Unik ? 0f : 1f;
                ja.vx += (ruch * 175f * ja.szybkosc * sp - ja.vx) * Math.Min(1f, dt * 10f);
            }
        }
        ja.x += ja.vx * dt; ja.krok += Math.Abs(ja.vx) * dt * .05f;
        ja.kondycja = Math.Min(100f, ja.kondycja + dt * (Atak(ja.stan) ? 0f : ja.stan == St.Garda ? 5f : 12f));
        ja.zmeczony = ja.kondycja < 12f;
    }

    void Zadaj(Z ja, int k)
    {
        Do(ja, (St)k); ja.kolejka = 0; ja.ciosy++;
        ja.kondycja = Math.Max(0f, ja.kondycja - Koszt[k]); ja.vx = 0f;
    }

    void Uderz(Z ja, Z on, int k)
    {
        float d = Math.Abs(on.x - ja.x);
        if (d > Zasieg[k] + 12f || on.stan == St.Lezy || on.stan == St.Wstaje) return;           // the air
        float hx = ja.x + ja.kier * Math.Min(d - 30f, Zasieg[k] - 20f), hy = Ziemia - (Glowa_ - 8f) * on.wzrost + (k == 3 ? 6f : 0f);
        if (on.stan == St.Unik && k != 3) { Pisz("UNIK", on.x, Ziemia - Glowa_ - 50f, BraxPlayEkran.C(140, 220, 255), .8f); return; }
        float moc = Obrazenia[k] * ja.sila * (ja.zmeczony ? .55f : 1f);
        if (on.stan == St.Garda && !(k == 3 && on.kondycja < 30f))
        {
            on.zycie -= moc * .1f; on.kondycja = Math.Max(0f, on.kondycja - 4f - moc * .8f); on.vx = ja.kier * 150f;
            dzwiek.Graj(BraxPlayDzwiek.Blok, .6f, .9f + Los() * .2f);
            for (int i = 0; i < 4; i++) iskry.Add(new Iskra { x = hx, y = hy + 10, vx = -ja.kier * Los(40, 160), vy = Los(-200, -40), zycie = .25f, r = 2f, c = BraxPlayEkran.C(255, 255, 255, 200) });
            if (on.kondycja <= 0f) { Do(on, St.Trafiony); on.stun = .7f; Pisz("GARDA ROZBITA", on.x, Ziemia - Glowa_ - 60f, BraxPlayEkran.C(255, 140, 60)); }
            if (on.gracz || ja.gracz) sys.Wibruj(.05f);
            return;
        }
        bool kontra = Atak(on.stan);
        if (kontra) { moc *= 1.4f; Pisz("KONTRA!", on.x, Ziemia - Glowa_ - 70f, BraxPlayEkran.C(255, 210, 70), 1.1f); }
        if (on.stan == St.Unik && k == 3) moc *= 1.5f;
        on.zycie = Math.Max(0f, on.zycie - moc); Do(on, St.Trafiony); on.stun = Ogluszenie[k] * (kontra ? 1.3f : 1f);
        on.vx = ja.kier * (100f + 60f * k); on.glowaUd = k; on.blysk = 1f; on.seria = 0; on.trafionyWRundzie = true;
        ja.trafienia++; ja.punkty += k; ja.seria++; ja.decyzja = Math.Min(ja.decyzja, .05f);
        if (ja.gracz && ja.seria >= 2) { napisy.RemoveAll(n => n.s.StartsWith("KOMBINACJA")); Pisz("KOMBINACJA x" + ja.seria, ja.x, Ziemia - Glowa_ - 36f, BraxPlayEkran.C(255, 90, 90), .9f); }
        if (ja.gracz && ja.seria >= 5) sys.Osiagniecie(1, 3);
        dzwiek.Graj(k == 1 ? BraxPlayDzwiek.Cios : BraxPlayDzwiek.CiosMocny, k == 1 ? .7f : .9f, .9f + Los() * .2f);
        wstrzas = Math.Max(wstrzas, k == 1 ? .15f : k == 2 ? .35f : .55f); tlum = Math.Min(1f, tlum + .12f * k);
        if (on.gracz || ja.gracz) sys.Wibruj(.06f * k);
        // the sweat off his head, the light of the hit
        for (int i = 0; i < 6 + k * 4; i++) iskry.Add(new Iskra { x = hx, y = hy, vx = ja.kier * Los(60, 320), vy = Los(-260, 20), zycie = Los(.25f, .55f), r = Los(1.4f, 3f), c = BraxPlayEkran.C(200, 225, 255, 220) });
        iskry.Add(new Iskra { x = hx, y = hy, zycie = .12f, r = 34f + k * 10f, c = BraxPlayEkran.C(255, 240, 200, 230), blask = true });
        if (on.zycie <= 0f) Nokdaun(on, ja);
    }

    void Nokdaun(Z lezy, Z stoi)
    {
        Do(lezy, St.Lezy); lezy.nokdauny++; lezy.postep = 0f; lezy.vx = -lezy.kier * 140f;
        Do(stoi, St.Stoi); stoi.vx = 0f;
        liczba = 0f; zwolnij = .9f; tlum = 1f; wstrzas = .8f;
        dzwiek.Graj(BraxPlayDzwiek.CiosMocny, 1f, .7f);
        Komunikat(lezy.nokdauny >= 3 ? "NOKAUT!" : "NOKDAUN!", 1.6f);
        // when he gets up (the third knockdown ends it)
        lezy.wstanie = lezy.nokdauny >= 3 ? 99f : lezy.nokdauny == 1 ? Los(3f, 6.5f) : Los(6f, 10.5f);
        if (trudnosc == 2 && !lezy.gracz) lezy.wstanie -= 1.2f;
        Faza(3);
    }

    void Liczenie(float dt, float rdt, BraxPlayWejscie w)
    {
        Z lezy = gracz.stan == St.Lezy || gracz.stan == St.Wstaje ? gracz : rywal, stoi = lezy == gracz ? rywal : gracz;
        Animuj(lezy, dt); Animuj(stoi, dt);
        lezy.x += lezy.vx * dt; lezy.vx *= 1f - Math.Min(1f, dt * 3f);
        // lying he reaches ~300 px behind his feet: kept whole inside the ring
        float lo = lezy.kier > 0 ? 70f + 300f : 70f, hi = lezy.kier > 0 ? 890f : 890f - 300f;
        lezy.x += (Ogr(lezy.x, lo, hi) - lezy.x) * Math.Min(1f, dt * 4f);
        float naroznik = lezy.x < 480f ? 760f : 200f; stoi.x += (naroznik - stoi.x) * Math.Min(1f, dt * 1.4f); stoi.kier = lezy.x > stoi.x ? 1 : -1;
        if (lezy.stan == St.Wstaje)
        {
            if (lezy.t > 1f) { Pozycje(); lezy.zycie = Math.Max(18f, 52f - 14f * (lezy.nokdauny - 1)); lezy.slad = lezy.zycie; Faza(2); Komunikat("WALCZ!", .8f); }
            return;
        }
        if (lezy.nokdauny >= 3 && fazaT > 1.2f) { KoniecWalki(lezy == rywal, true); return; }
        if (fazaT < 1f) return;                                        // the referee comes
        int przed = (int)liczba; liczba += rdt / .85f; int po = (int)liczba;
        if (po != przed && po >= 1 && po <= 10) { dzwiek.Graj(BraxPlayDzwiek.Odliczanie, .7f, 1f + po * .03f); }
        if (lezy.gracz)
        {
            if (w.Wcisnal(BraxPlayWejscie.A) || (sys.demo && Los() < rdt * 7f)) lezy.postep += .14f;
            lezy.postep = Math.Max(0f, lezy.postep - rdt * .12f);
            if (lezy.postep >= 1f + .6f * (lezy.nokdauny - 1) && liczba >= 2f && liczba < 10f) { Do(lezy, St.Wstaje); dzwiek.Graj(BraxPlayDzwiek.UiOk, .6f); }
        }
        else if (liczba >= lezy.wstanie && liczba < 10f) { Do(lezy, St.Wstaje); }
        if (liczba >= 10f) KoniecWalki(lezy == rywal, true);
    }

    void Decyzja()
    {
        int a = gracz.punkty + rywal.nokdauny * 10, b = rywal.punkty + gracz.nokdauny * 10;
        KoniecWalki(a > b || (a == b && gracz.zycie >= rywal.zycie), false);
    }

    void KoniecWalki(bool wygral, bool ko)
    {
        wygralGracz = wygral; koWalki = ko; Faza(5);
        Z w = wygral ? gracz : rywal, p = wygral ? rywal : gracz;
        Do(w, St.Zwyciezca); if (p.stan != St.Lezy) Do(p, St.Przegrany);
        dzwiek.Graj(BraxPlayDzwiek.Gong, 1f); dzwiek.Graj(BraxPlayDzwiek.Gong, .7f, .8f);
        tlum = 1f;
        if (wygral)
        {
            pokonani++; if (ko) nokauty++;
            Wynik += 1000 + 600 * nrRywala + (ko ? 1500 : 0) + (int)(gracz.zycie * 10f) + (Rundy - runda) * 300 + gracz.trafienia * 10;
            Komunikat(ko ? "NOKAUT! WYGRYWASZ" : "WYGRANA NA PUNKTY", 3.5f);
            if (ko) sys.Osiagniecie(1, 0);
            if (nrRywala == Rywale.Length - 1) { sys.Osiagniecie(1, 1); Komunikat("MISTRZ BRAXHORN!", 4f); }
            sys.Etap(1, pokonani);
        }
        else Komunikat(ko ? "NOKAUT - PRZEGRANA" : "PRZEGRANA NA PUNKTY", 3.5f);
        Medal = pokonani >= 5 ? 3 : pokonani >= 3 ? 2 : pokonani >= 1 ? 1 : 0; Wygrana = Medal > 0;
        Opis = "POKONANI " + pokonani + " / 5  •  NOKAUTY " + nokauty;
    }

    void Animuj(Z z, float dt) { z.t += dt; }

    // the rival's mind (and the demo's): keep his distance, react to a punch coming with a guard or a slip, punch in reach,
    // counter a man off balance
    void SI(Z ja, Z on, float dt, out float ruch, out int atak, out bool garda, out bool unik)
    {
        atak = 0; garda = false; unik = false;
        float d = Math.Abs(on.x - ja.x), kd = Math.Sign(on.x - ja.x);
        if (Atak(on.stan) && on.t <= dt * 1.01f && Los() < ja.obrona) { ja.obronaZa = ja.reakcja * Los(.7f, 1.3f); ja.obronaTyp = on.stan != St.Podbrodkowy && Los() < .35f ? 2 : 1; }
        if (ja.obronaZa > 0f) { ja.obronaZa -= dt; if (ja.obronaZa <= 0f) { if (ja.obronaTyp == 2) ja.unikDo = .32f; else ja.gardaDo = .42f; } }
        ja.gardaDo -= dt; ja.unikDo -= dt;
        if (ja.gardaDo > 0f) garda = true; else if (ja.unikDo > 0f) unik = true;
        ja.decyzja -= dt;
        if (ja.decyzja <= 0f)
        {
            ja.decyzja = Los(.12f, .34f) / ja.szybkosc;
            if (d > 175f) ja.ruchSI = kd * Los(.7f, 1f);
            else if (d < 118f) ja.ruchSI = -kd * Los(.5f, 1f);
            else ja.ruchSI = Los(-.35f, .35f) - (ja.kondycja < 25f ? kd * .5f : 0f);
            bool szansa = on.stan == St.Trafiony || (Atak(on.stan) && on.trafil);
            if (!garda && !unik && d < 165f && ja.kondycja > 8f && (Los() < ja.agresja || (szansa && Los() < .8f)))
            {
                float r = Los();
                if (szansa) atak = r < .5f ? 2 : 3;
                else if (on.stan == St.Garda) atak = r < .55f ? 1 : r < .8f ? 3 : 0;
                else if (on.stan == St.Unik) atak = 3;
                else atak = r < .5f ? 1 : r < .8f ? 2 : 3;
                if (atak >= 2 && d > Zasieg[atak]) atak = 1;
            }
        }
        ruch = ja.ruchSI;
    }

    public override void Wyjdz() { dzwiek.Petla(BraxPlayDzwiek.PetlaTlum, 0f, 1f); base.Wyjdz(); }

    // ================================================================ drawing
    // the arena, drawn once: the roof's truss and lamps, the BRAXHORN CHAMPION ARENA sign, the crowd in rows, the lights' cones,
    // the ring (its canvas with the logo, the apron, the posts and the back and side ropes)
    void Tlo()
    {
        var e = ekran; e.ox = e.oy = 0f; e.BezKlipu();
        int W = BraxPlayEkran.W;
        e.GradientV(0, 0, W, 380, BraxPlayEkran.C(4, 5, 10), BraxPlayEkran.C(16, 10, 18));
        // the crowd: five rows, back to front, dimmer at the back
        for (int r = 0; r < 6; r++)
        {
            float yb = 168f + r * 36f, k = .35f + r * .13f;
            for (float x = Los(-10, 10); x < W + 20; x += Los(19f, 26f) - r)
            {
                uint ub = BraxPlayEkran.C((int)(Los(20, 90) * k), (int)(Los(20, 70) * k), (int)(Los(30, 90) * k));
                uint sk = BraxPlayEkran.C((int)(170 * k * .8f), (int)(120 * k * .8f), (int)(95 * k * .8f));
                float y = yb + Los(-4, 4), s = 1f + r * .06f;
                if (Los() < .12f) { float rx = x + Los(-6, 6); e.Konczyna(x + 8 * s, y + 10, 3.5f * s, rx + 10, y - 26, 3f * s, ub); e.Kolo(rx + 10, y - 28, 4f * s, sk); }
                e.Elipsa(x, y + 22 * s, 13 * s, 13 * s, ub);
                e.Kolo(x, y, 8.5f * s, sk);
                e.Elipsa(x - 1, y - 4 * s, 8 * s, 5 * s, BraxPlayEkran.C((int)(30 * k), (int)(22 * k), (int)(18 * k)));
                if (Los() < .06f) e.Prost(x + 6, y + 4, 4, 7, BraxPlayEkran.C(180, 210, 255));   // a phone's screen
            }
        }
        e.GradientV(0, 150, W, 120, BraxPlayEkran.C(4, 5, 10, 230), BraxPlayEkran.C(4, 5, 10, 0));
        // the roof: the truss, the sign
        e.Prost(0, 0, W, 34, BraxPlayEkran.C(14, 15, 20));
        for (int x = 0; x < W; x += 32) { e.Linia(x, 4, x + 32, 30, 2f, BraxPlayEkran.C(44, 46, 56)); e.Linia(x, 30, x + 32, 4, 2f, BraxPlayEkran.C(44, 46, 56)); }
        e.Prost(0, 2, W, 3, BraxPlayEkran.C(60, 62, 74)); e.Prost(0, 30, W, 3, BraxPlayEkran.C(60, 62, 74));
        e.Zaokr(330, 104, 300, 50, 8, BraxPlayEkran.C(10, 10, 14)); e.Zaokr(330, 104, 300, 50, 8, BraxPlayEkran.C(255, 40, 50), 2f);
        e.Poswiata(330, 104, 300, 50, 8, 22, BraxPlayEkran.C(255, 30, 40, 70));
        var fb = sys.F("bi44"); var fm = sys.F("sb14");
        if (fb != null) { fb.Pisz(e, "BRAXHORN", 480, 104, BraxPlayEkran.C(255, 255, 255), .72f, 0); }
        if (fm != null) fm.Pisz(e, "CHAMPION  ARENA", 480, 136, BraxPlayEkran.C(255, 70, 70), 1f, 0, 3f);
        // the lamps and their cones down onto the ring
        for (int i = 0; i < 6; i++)
        {
            float lx = 110 + i * 148f;
            e.Trapez(330 + i * 60f, 470, 150, lx, 34, 10, BraxPlayEkran.C(255, 236, 210, 10));
            e.Kolo(lx, 38, 9, BraxPlayEkran.C(255, 246, 225)); e.Blask(lx, 40, 46, BraxPlayEkran.C(255, 240, 210, 170));
        }
        // the ring: canvas, logo, apron
        e.Trapez(480, 500, 446, 480, 372, 362, BraxPlayEkran.C(64, 76, 102));
        e.Trapez(480, 500, 446, 480, 372, 362, BraxPlayEkran.C(255, 255, 255, 0));
        e.Blask(480, 436, 380, BraxPlayEkran.C(255, 250, 240, 46), 1f, .28f);
        e.Trapez(480, 400, 374, 480, 372, 362, BraxPlayEkran.C(30, 34, 48, 120));
        var fl = sys.F("bi72"); if (fl != null) fl.Pisz(e, "BRAXHORN", 480, 400, BraxPlayEkran.C(255, 255, 255, 34), 1.3f, 0);
        e.Czworokat(34, 500, 926, 500, 940, 540, 20, 540, BraxPlayEkran.C(120, 12, 22));
        e.Prost(34, 500, 892, 3, BraxPlayEkran.C(200, 200, 210));
        var f28 = sys.F("sb28"); if (f28 != null) f28.Pisz(e, "BRAXHORN  CHAMPION  ARENA", 480, 506, BraxPlayEkran.C(245, 245, 250), .9f, 0, 2f);
        // the posts (red corner left, blue right) and the back and side ropes
        uint[] liny = { BraxPlayEkran.C(220, 40, 46), BraxPlayEkran.C(235, 235, 240), BraxPlayEkran.C(40, 80, 220) };
        for (int i = 0; i < 3; i++)
        {
            float yt = 372 - 44 - i * 42, yf = 448 - i * 48;
            e.Linia(122, yt, 838, yt, 3f, BraxPlayEkran.Jasniej(liny[i], .7f));
            e.Linia(122, yt, 42, yf, 3.4f, BraxPlayEkran.Jasniej(liny[i], .85f));
            e.Linia(838, yt, 918, yf, 3.4f, BraxPlayEkran.Jasniej(liny[i], .85f));
        }
        foreach (var (px, y0, y1, w, c) in new[] { (122f, 372f, 232f, 7f, BraxPlayEkran.C(210, 30, 36)), (838f, 372f, 232f, 7f, BraxPlayEkran.C(36, 70, 210)), (42f, 500f, 336f, 11f, BraxPlayEkran.C(210, 30, 36)), (918f, 500f, 336f, 11f, BraxPlayEkran.C(36, 70, 210)) })
        {
            e.Linia(px, y0, px, y1, w * .6f, BraxPlayEkran.C(170, 172, 182));
            e.Zaokr(px - w, y1, w * 2, (y0 - y1) * .82f, w * .6f, c);
            e.Prost(px - w * .6f, y1 + 4, w * .35f, (y0 - y1) * .78f, BraxPlayEkran.C(255, 255, 255, 50));
        }
        tlo = new BraxPlayObraz(BraxPlayEkran.W, BraxPlayEkran.H);
        Array.Copy(e.px, tlo.p, tlo.p.Length);
    }

    public override void Rysuj(BraxPlayEkran e)
    {
        int W = BraxPlayEkran.W, H = BraxPlayEkran.H;
        float sx = (Los() - .5f) * wstrzas * 12f, sy = (Los() - .5f) * wstrzas * 8f;
        if (wstrzas <= 0f) Array.Copy(tlo.p, e.px, e.px.Length);
        else { e.Czysc(0xFF000000u); e.ox = sx; e.oy = sy; e.Obraz(tlo, 0, 0); }
        e.ox = sx; e.oy = sy;
        // the cameras' flashes in the crowd
        foreach (var f in flesze) { float fx = (f * 7919f * (czas + 1f)) % W, fy = 170f + (f * 104729f) % 190f; e.Blask(fx, fy, 14, BraxPlayEkran.C(255, 255, 255, 220)); }
        // the referee counting; the fighters: the one punching drawn last
        if (faza == 3 && fazaT > .3f)
        {
            Z lezy = gracz.stan == St.Lezy ? gracz : rywal.stan == St.Lezy ? rywal : null;
            if (lezy != null)
            {
                float cel = lezy.x + (lezy.x < 480f ? 110f : -110f) * Math.Min(1f, (fazaT - .3f) / .7f) - (lezy.x < 480f ? 110f : -110f) * 0f;
                sedzia.x = fazaT < 1f ? Lerp(lezy.x < 480f ? 900f : 60f, cel, Wygladz((fazaT - .3f) / .7f)) : cel; sedzia.kier = lezy.x > sedzia.x ? 1 : -1;
                sedzia.stan = St.Stoi; RysujZ(e, sedzia);
            }
        }
        bool graczNaWierzchu = Atak(gracz.stan) || !Atak(rywal.stan);
        if (graczNaWierzchu) { RysujZ(e, rywal); RysujZ(e, gracz); } else { RysujZ(e, gracz); RysujZ(e, rywal); }
        // the front ropes (over the fighters, see-through)
        uint[] liny = { BraxPlayEkran.C(220, 40, 46, 150), BraxPlayEkran.C(235, 235, 240, 150), BraxPlayEkran.C(40, 80, 220, 150) };
        for (int i = 0; i < 3; i++) { float y = 448 - i * 48; e.Linia(42, y, 918, y, 4f, liny[i]); e.Linia(42, y - 1.5f, 918, y - 1.5f, 1f, BraxPlayEkran.C(255, 255, 255, 60)); }
        // the sweat and the hits' light
        foreach (var s in iskry)
        {
            if (s.blask) e.Blask(s.x, s.y, s.r * (1.4f - s.zycie * 3f), BraxPlayEkran.Alfa(s.c, Math.Min(1f, s.zycie * 9f)));
            else e.Kolo(s.x, s.y, s.r, BraxPlayEkran.Alfa(s.c, Math.Min(1f, s.zycie * 4f)));
        }
        e.ox = e.oy = 0f;
        Hud(e, W, H);
    }

    // ---- a fighter (or the referee): his joints from what he does, then his body part by part, the far side darker
    struct V { public float x, y; public V(float x, float y) { this.x = x; this.y = y; } public static V operator +(V a, V b) => new V(a.x + b.x, a.y + b.y); public static V L(V a, V b, float t) => new V(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t); public static V operator *(V a, float k) => new V(a.x * k, a.y * k); public static V operator -(V a, V b) => new V(a.x - b.x, a.y - b.y); }

    static V IK(V s, V t, float l1, float l2, float zg)
    {
        float dx = t.x - s.x, dy = t.y - s.y, d = (float)Math.Sqrt(dx * dx + dy * dy);
        if (d < .01f) return new V(s.x, s.y + l1);
        float mx = l1 + l2 - .5f; if (d > mx) { dx *= mx / d; dy *= mx / d; d = mx; }
        float a = (l1 * l1 - l2 * l2 + d * d) / (2f * d), h = (float)Math.Sqrt(Math.Max(0f, l1 * l1 - a * a));
        return new V(s.x + dx * a / d - dy / d * h * zg, s.y + dy * a / d + dx / d * h * zg);
    }
    static V Do2(V s, V t, float l) { float dx = t.x - s.x, dy = t.y - s.y, d = (float)Math.Sqrt(dx * dx + dy * dy); return d <= l || d < .01f ? t : new V(s.x + dx * l / d, s.y + dy * l / d); }

    float Ext(Z z, out int k)
    {
        k = (int)z.stan; float wol = z.zmeczony ? 1.45f : 1f;
        float r = Rozbieg[k] * wol, a = r + Akcja[k], p = a + Powrot[k] * wol;
        if (z.t < r) return -.18f * (z.t / r);
        if (z.t < a) { float u = (z.t - r) / (a - r); return 1f - (1f - u) * (1f - u); }
        return 1f - Wygladz((z.t - a) / (p - a));
    }

    void RysujZ(BraxPlayEkran e, Z z)
    {
        float sc = Skala * z.wzrost, tz = z.tusza, an = czas * 5.2f + (z.gracz ? 0f : 1.7f);
        bool wolny = Wolny(z.stan);
        float hipY = -103f + (wolny ? (float)Math.Sin(an) * 2.5f : 0f), lean = 8f, glX = 0f, glY = 0f, rot = 0f;
        float kr = (float)Math.Sin(z.krok * 3f) * Math.Min(1f, Math.Abs(z.vx) / 80f);
        V stP = new V(42f + kr * 7f, 0f), stT = new V(-48f - kr * 7f, 0f);         // a boxer's wide stance, knees bent
        // the hands' places by the neck: guard
        V g1 = new V(36f, -6f), g2 = new V(22f, 4f); float zg1 = 1f, zg2 = 1f;
        switch (z.stan)
        {
            case St.Prosty: { float x = Ext(z, out _); g1 = V.L(g1, new V(86f, -6f), x); lean += 7f * Math.Max(0f, x); break; }
            case St.Sierpowy:
            {
                float x = Ext(z, out _);
                g2 = x < 0f ? V.L(g2, new V(2f, 14f), -x / .18f) : V.L(new V(4f, 12f), new V(80f, -8f), x); if (x > .15f) zg2 = -1f; lean += 11f * Math.Max(0f, x); break;
            }
            case St.Podbrodkowy:
            {
                float x = Ext(z, out _);
                if (x < 0f) { float u = -x / .18f; g2 = V.L(g2, new V(20f, 50f), u); hipY += 14f * u; }
                else { g2 = V.L(new V(20f, 50f), new V(50f, -36f), x); hipY += 14f * (1f - x) - 6f * x; lean -= 4f * x; }
                break;
            }
            case St.Garda: g1 = new V(26f, -16f); g2 = new V(20f, -9f); hipY += 6f; lean += 6f; break;
            case St.Unik: hipY += 30f; lean += 26f; g1 = new V(30f, 0f); g2 = new V(18f, 8f); break;
            case St.Trafiony:
            {
                float k = Math.Max(0f, 1f - z.t / Math.Max(.05f, z.stun)), m = 1f + z.glowaUd * .45f;
                glX = -12f * k * m; glY = z.glowaUd == 3 ? -6f * k : 0f; lean -= 12f * k * m; g1 = g1 + new V(-8f * k, 12f * k); g2 = g2 + new V(-8f * k, 12f * k);
                break;
            }
            case St.Lezy: { float u = Math.Min(1f, z.t / .45f); rot = -u * u * 1.5f; g1 = new V(6f, 44f); g2 = new V(-8f, 46f); hipY = -100f; break; }
            case St.Wstaje: { float u = Wygladz(z.t / .9f); rot = -(1f - u) * 1.5f; g1 = V.L(new V(6f, 44f), g1, u); g2 = V.L(new V(-8f, 46f), g2, u); break; }
            case St.Zwyciezca: { float u = Wygladz(z.t / .5f); g1 = V.L(g1, new V(18f, -88f), u); g2 = V.L(g2, new V(-6f, -92f), u); lean = 7f - 9f * u; hipY += (float)Math.Abs(Math.Sin(z.t * 6f)) * -6f * u; break; }
            case St.Przegrany: glY = 6f; glX = 5f; g1 = new V(16f, 62f); g2 = new V(4f, 66f); lean += 12f; break;
        }
        if (z.sedzia)
        {
            // counting: his hand up and down to each number
            float c = (float)Math.Abs(Math.Sin(liczba * Math.PI)); g1 = new V(44f, -34f + 50f * c); g2 = new V(10f, 40f); zg1 = 1f; lean = 12f;
        }
        V hip = new V(lean * .15f, hipY), szyja = new V(hip.x + lean, hipY - 80f), glowa = new V(szyja.x + 7f + glX, szyja.y - 25f + glY);
        V barD = new V(szyja.x + 7f, szyja.y + 9f), barB = new V(szyja.x - 4f, szyja.y + 10f);
        V r1 = Do2(barD, szyja + g1, 84f), r2 = Do2(barB, szyja + g2, 84f);
        V l1 = IK(barD, r1, 44f, 42f, zg1), l2 = IK(barB, r2, 44f, 42f, zg2);
        V bD = new V(hip.x + 6f, hip.y + 2f), bB = new V(hip.x - 7f, hip.y + 2f);
        V kD = IK(bD, stP, 58f, 57f, -1f), kB = IK(bB, stT, 58f, 57f, -1f);
        // to the screen (fallen: turned round the back foot, lifted off the floor)
        float cr = (float)Math.Cos(rot), sr = (float)Math.Sin(rot), unies = rot < 0f ? -rot / 1.5f * 14f : 0f;
        V T(V p)
        {
            float lx = p.x, ly = p.y;
            if (rot != 0f) { float dx = lx - stT.x, dy = ly - stT.y; lx = stT.x + dx * cr - dy * sr; ly = stT.y + dx * sr + dy * cr - unies; }
            return new V(z.x + z.kier * lx * sc, Ziemia + ly * sc);
        }
        uint skora = z.skora, skC = BraxPlayEkran.Jasniej(skora, .74f), skJ = BraxPlayEkran.Jasniej(skora, 1.14f);
        uint rek = z.rekawice, rekC = BraxPlayEkran.Jasniej(rek, .72f);
        // the shadow
        V sp = T(new V(0f, 0f)); e.Elipsa(rot != 0f ? z.x - z.kier * 60f * -rot / 1.5f : z.x, Ziemia + 5f, (64f + -rot * 40f) * sc, 9f, BraxPlayEkran.C(0, 0, 0, 120));
        // the far arm, the far leg, the near leg (the far side in shade)
        Reka(e, T(barD), T(l1), T(r1), z, sc, .6f);
        Noga(e, T(bB), T(kB), T(stT), z, sc, .6f);
        Noga(e, T(bD), T(kD), T(stP), z, sc, 1f);
        // the shorts over the thighs' tops (the referee: his trousers already), the waistband, the side stripe, a fold
        if (!z.sedzia)
        {
            foreach (int noga in new[] { 0, 1 })
            {
                V bb = noga == 0 ? bB : bD, kk = noga == 0 ? kB : kD; float j = noga == 0 ? .78f : 1f;
                V dol = V.L(bb, kk, .5f);
                V a1 = T(new V(hip.x - 16f * tz, hip.y - 20f)), a2 = T(new V(hip.x + 15f * tz, hip.y - 20f)), a3 = T(dol + new V(12f * tz, 0f)), a4 = T(dol + new V(-12f * tz, 0f));
                e.Czworokat(a1.x, a1.y, a2.x, a2.y, a3.x, a3.y, a4.x, a4.y, BraxPlayEkran.Jasniej(z.spodenki, j));
                e.Linia(a4.x, a4.y, a3.x, a3.y, 2.2f * sc, BraxPlayEkran.Jasniej(z.spodenki, j * .7f));
                if (noga == 1)
                {
                    V s1 = T(new V(hip.x + 13f * tz, hip.y - 12f)), s2 = T(dol + new V(10.5f * tz, 0f)); e.Linia(s1.x, s1.y, s2.x, s2.y, 4.5f * sc, z.pas);
                    V f1 = T(new V(hip.x + 2f, hip.y - 6f)), f2 = T(dol + new V(-2f, -2f)); e.Linia(f1.x, f1.y, f2.x, f2.y, 1.6f * sc, BraxPlayEkran.C(0, 0, 0, 70));
                    V h1 = T(new V(hip.x + 10f * tz, hip.y - 14f)), h2 = T(dol + new V(9f * tz, -4f)); e.Linia(h1.x, h1.y, h2.x, h2.y, 3f * sc, BraxPlayEkran.C(255, 255, 255, 40));
                }
            }
            V p1 = T(new V(hip.x - 19f * tz, hip.y - 24f)), p2 = T(new V(hip.x + 18f * tz, hip.y - 24f)), p3 = T(new V(hip.x + 18f * tz, hip.y - 12f)), p4 = T(new V(hip.x - 19f * tz, hip.y - 12f));
            e.Czworokat(p1.x, p1.y, p2.x, p2.y, p3.x, p3.y, p4.x, p4.y, z.pas);
            e.Linia(p1.x, p1.y + 1.5f, p2.x, p2.y + 1.5f, 1.4f * sc, BraxPlayEkran.C(255, 255, 255, 70));
        }
        // the torso: back, shoulder blade, waist, belly, chest, shoulder - lit from the lamps above and in front, shaded down
        // its back; the referee's white shirt with its stripes
        uint tul = z.sedzia ? BraxPlayEkran.C(236, 236, 240) : skora, tulC = z.sedzia ? BraxPlayEkran.C(176, 176, 186) : skC, tulJ = z.sedzia ? BraxPlayEkran.C(255, 255, 255) : skJ;
        V[] ciało =
        {
            new V(szyja.x - 8f, szyja.y + 1f), new V(szyja.x - 18f * tz, szyja.y + 9f), new V(szyja.x - 25f * tz, szyja.y + 22f), new V(szyja.x - 21f * tz, szyja.y + 42f),
            new V(hip.x - 13f * tz, hip.y - 30f), new V(hip.x - 12f * tz, hip.y - 18f), new V(hip.x + 12f * tz, hip.y - 18f), new V(hip.x + 15f * tz, hip.y - 36f),
            new V(szyja.x + 22f * tz, szyja.y + 43f), new V(szyja.x + 26f * tz, szyja.y + 27f), new V(szyja.x + 18f * tz, szyja.y + 8f), new V(szyja.x + 9f, szyja.y)
        };
        int nc = ciało.Length; float cx_ = 0f, cy_ = 0f;
        for (int i = 0; i < nc; i++) { var q = T(ciało[i]); txs[i] = q.x; tys[i] = q.y; cx_ += q.x; cy_ += q.y; }
        cx_ /= nc; cy_ /= nc;
        for (int i = 0; i < nc; i++) { oxs[i] = cx_ + (txs[i] - cx_) * 1.06f; oys[i] = cy_ + (tys[i] - cy_) * 1.04f; }
        e.Wielokat(oxs, oys, nc, Obrys);
        e.Wielokat(txs, tys, nc, tul);
        // the back in shade
        { V b1 = T(new V(szyja.x - 16f * tz, szyja.y + 10f)), b2 = T(new V(szyja.x - 24f * tz, szyja.y + 23f)), b3 = T(new V(hip.x - 12.5f * tz, hip.y - 28f)), b4 = T(new V(hip.x - 3f * tz, hip.y - 28f)), b5 = T(new V(szyja.x - 8f * tz, szyja.y + 28f));
          wx5[0] = b1.x; wy5[0] = b1.y; wx5[1] = b2.x; wy5[1] = b2.y; wx5[2] = b3.x; wy5[2] = b3.y; wx5[3] = b4.x; wy5[3] = b4.y; wx5[4] = b5.x; wy5[4] = b5.y;
          e.Wielokat(wx5, wy5, 5, BraxPlayEkran.Alfa(tulC, .78f)); }
        // the light along the shoulders' top
        { V r1_ = T(new V(szyja.x - 15f * tz, szyja.y + 9f)), r2_ = T(new V(szyja.x + 15f * tz, szyja.y + 8f)); e.Linia(r1_.x, r1_.y + 1.5f, r2_.x, r2_.y + 1.5f, 2.6f * sc, BraxPlayEkran.Alfa(tulJ, .55f)); }
        if (!z.sedzia)
        {
            // the chest (its light, the line under it), the belly's muscles, the line down its middle
            V pc = T(new V(szyja.x + 12f * tz, szyja.y + 26f)); ElipsaObr(e, pc, 12f * sc * tz, 9f * sc, new V(1f, 0f), BraxPlayEkran.Alfa(skJ, .62f));
            V pl1 = T(new V(szyja.x + 1f, szyja.y + 36f)), pl2 = T(new V(szyja.x + 22f * tz, szyja.y + 38f)); e.Linia(pl1.x, pl1.y, pl2.x, pl2.y, 2.2f * sc, BraxPlayEkran.Alfa(skC, .7f), true);
            for (int i = 0; i < 3; i++)
            {
                float t = (i + .6f) / 3.4f; V a = V.L(new V(szyja.x + 15f * tz, szyja.y + 44f), new V(hip.x + 13f * tz, hip.y - 26f), t);
                V q1 = T(a + new V(-5f * tz, 0f)), q2 = T(a + new V(3f * tz, 0f)); e.Linia(q1.x, q1.y, q2.x, q2.y, 1.6f * sc, BraxPlayEkran.Alfa(skC, .6f), true);
                V q3 = T(a + new V(-1f * tz, -4.5f)); e.Kolo(q3.x, q3.y, 3f * sc, BraxPlayEkran.Alfa(skJ, .35f));
            }
            V la = T(new V(szyja.x + 15f * tz, szyja.y + 42f)), lb = T(new V(hip.x + 12f * tz, hip.y - 22f)); e.Linia(la.x, la.y, lb.x, lb.y, 1.3f * sc, BraxPlayEkran.Alfa(skC, .5f));
        }
        else
        {
            for (int i = -1; i <= 1; i++) { V a1 = T(new V(szyja.x + i * 9f, szyja.y + 6f)), a2 = T(new V(hip.x + i * 9f, hip.y - 20f)); e.Linia(a1.x, a1.y, a2.x, a2.y, 2.5f, BraxPlayEkran.C(20, 20, 24)); }
            V m1 = T(new V(szyja.x + 6f, szyja.y + 4f)); e.Trojkat(m1.x, m1.y, m1.x - 7f, m1.y - 4f, m1.x - 7f, m1.y + 4f, BraxPlayEkran.C(16, 16, 18)); e.Trojkat(m1.x, m1.y, m1.x + 7f, m1.y - 4f, m1.x + 7f, m1.y + 4f, BraxPlayEkran.C(16, 16, 18));
        }
        // the neck with its muscles to the shoulders, the head
        V sz = T(szyja), gl = T(glowa), tr = T(new V(szyja.x - 15f * tz, szyja.y + 9f));
        e.Konczyna(sz.x, sz.y + 4f, 11.5f * sc * tz, gl.x - z.kier * 2f, gl.y + 10f * sc, 10f * sc, Obrys);
        e.Trojkat(sz.x - z.kier * 2f, sz.y - 6f * sc, tr.x, tr.y, sz.x + z.kier * 6f * sc, sz.y + 6f * sc, tul == skora ? skora : skora);
        e.Konczyna(sz.x, sz.y + 4f, 10f * sc * tz, gl.x - z.kier * 2f, gl.y + 10f * sc, 8.8f * sc, skora);
        e.Linia(sz.x + z.kier * 6f * sc, sz.y + 2f, gl.x + z.kier * 4f * sc, gl.y + 14f * sc, 2f * sc, BraxPlayEkran.Alfa(skC, .6f));
        Glowa(e, z, gl, sc);
        // the near arm in front
        Reka(e, T(barB), T(l2), T(r2), z, sc, 1f);
        if (z.blysk > 0f) e.Blask(gl.x, gl.y, 40f * sc, BraxPlayEkran.C(255, 255, 255, (int)(110 * z.blysk)));
    }

    readonly float[] txs = new float[16], tys = new float[16], oxs = new float[16], oys = new float[16], wx5 = new float[5], wy5 = new float[5], ex_ = new float[18], ey_ = new float[18];
    // an ellipse turned along u (unit): a along it, b across
    void ElipsaObr(BraxPlayEkran e, V c, float a, float b, V u, uint col)
    {
        for (int i = 0; i < 18; i++)
        {
            float t = i * (float)(Math.PI * 2.0 / 18), ca = (float)Math.Cos(t) * a, sb = (float)Math.Sin(t) * b;
            ex_[i] = c.x + u.x * ca - u.y * sb; ey_[i] = c.y + u.y * ca + u.x * sb;
        }
        e.Wielokat(ex_, ey_, 18, col);
    }
    static V Kier(V p, V q) { float dx = q.x - p.x, dy = q.y - p.y, l = (float)Math.Sqrt(dx * dx + dy * dy); return l < .001f ? new V(1f, 0f) : new V(dx / l, dy / l); }
    static float Dl(V p, V q) => (float)Math.Sqrt((q.x - p.x) * (q.x - p.x) + (q.y - p.y) * (q.y - p.y));
    static V Przod(V u, int kier) { var n = new V(-u.y, u.x); return n.x * kier >= 0f ? n : new V(u.y, -u.x); }    // across, the side he faces
    static V Gora(V u) { var n = new V(-u.y, u.x); return n.y <= 0f ? n : new V(u.y, -u.x); }                       // across, the upper side

    // a leg: the thigh's muscle lit in front, the calf behind the shin, the knee, a high laced boxing boot
    void Noga(BraxPlayEkran e, V b, V k, V s, Z z, float sc, float jas)
    {
        float tz = z.tusza; uint sk = BraxPlayEkran.Jasniej(z.skora, jas), skC = BraxPlayEkran.Jasniej(z.skora, jas * .8f), skJ = BraxPlayEkran.Jasniej(z.skora, jas * 1.14f);
        V kostka = new V(s.x, s.y - 9f * sc), u1 = Kier(b, k), u2 = Kier(k, kostka); float l1 = Dl(b, k), l2 = Dl(k, kostka);
        V p1 = Przod(u1, z.kier), p2 = Przod(u2, z.kier);
        uint but = BraxPlayEkran.Jasniej(z.buty, jas + .1f);
        float sx0 = s.x - (z.kier > 0 ? 10f : 22f) * sc;
        if (z.sedzia)
        {
            uint sp = BraxPlayEkran.Jasniej(z.spodenki, jas + .25f);
            e.Konczyna(b.x, b.y, 14f * sc, k.x, k.y, 11f * sc, sp); e.Konczyna(k.x, k.y, 11f * sc, kostka.x, kostka.y, 9f * sc, sp);
            e.Zaokr(sx0, s.y - 11f * sc, 32f * sc, 11f * sc, 4.5f * sc, but);
            return;
        }
        V ud = V.L(b, k, .45f) + p1 * (1.5f * sc), ly = V.L(k, kostka, .32f) + p2 * (-3f * sc);
        e.Konczyna(b.x, b.y, 11.6f * sc * tz, k.x, k.y, 8f * sc, Obrys); e.Konczyna(k.x, k.y, 8f * sc, kostka.x, kostka.y, 6.4f * sc, Obrys);
        ElipsaObr(e, ud, l1 * .46f + 1.5f, 11.2f * sc * tz, u1, Obrys); ElipsaObr(e, ly, l2 * .32f + 1.5f, 8.2f * sc, u2, Obrys);
        e.Konczyna(b.x, b.y, 10.3f * sc * tz, k.x, k.y, 6.8f * sc, sk);
        ElipsaObr(e, ud, l1 * .46f, 9.8f * sc * tz, u1, sk);
        ElipsaObr(e, V.L(b, k, .42f) + p1 * (6.5f * sc), l1 * .34f, 4.2f * sc, u1, BraxPlayEkran.Alfa(skJ, .6f));
        e.Konczyna(k.x, k.y, 6.8f * sc, kostka.x, kostka.y, 5.1f * sc, sk);
        ElipsaObr(e, ly, l2 * .32f, 6.9f * sc, u2, sk);
        ElipsaObr(e, V.L(k, kostka, .36f) + p2 * (-6f * sc), l2 * .24f, 3f * sc, u2, BraxPlayEkran.Alfa(skC, .65f));
        e.Kolo(k.x + p1.x * 2f * sc, k.y + p1.y * 2f * sc, 4.6f * sc, BraxPlayEkran.Alfa(skJ, .45f));
        // the boot up the shin, its laces, the foot and its white sole
        V bg = V.L(k, kostka, .5f);
        e.Konczyna(bg.x, bg.y, 6.6f * sc, kostka.x, kostka.y, 7f * sc, Obrys);
        e.Konczyna(bg.x, bg.y, 5.6f * sc, kostka.x, kostka.y, 6f * sc, but);
        for (int i = 0; i < 3; i++) { V a = V.L(bg, kostka, .2f + i * .28f) + p2 * (4.5f * sc); e.Linia(a.x - p2.x * 3f * sc, a.y - 1.5f * sc, a.x + p2.x * 1f * sc, a.y + 1.5f * sc, 1.2f, BraxPlayEkran.C(235, 235, 240, 180)); }
        e.Zaokr(sx0 - 1f, s.y - 12f * sc, 32f * sc + 2f, 12f * sc + 1f, 5f * sc, Obrys);
        e.Zaokr(sx0, s.y - 11f * sc, 32f * sc, 11f * sc, 4.5f * sc, but);
        e.Prost(sx0 + 2f, s.y - 3f * sc, 30f * sc - 4f, 2.8f * sc, BraxPlayEkran.C(236, 236, 240, (int)(230 * jas)));
    }

    static readonly uint Obrys = BraxPlayEkran.C(12, 8, 10, 215);
    // an arm: the shoulder's round muscle, the biceps on the upper side, the forearm; the glove (its laced cuff, the fist,
    // the thumb, its gloss); the referee's sleeve and hand
    void Reka(BraxPlayEkran e, V bark, V lok, V dlon, Z z, float sc, float jas)
    {
        uint sk = BraxPlayEkran.Jasniej(z.skora, jas), skJ = BraxPlayEkran.Jasniej(z.skora, jas * 1.14f), rek = BraxPlayEkran.Jasniej(z.rekawice, jas), mk_ = BraxPlayEkran.Jasniej(z.mankiet, jas);
        V nad = V.L(lok, dlon, .58f), u1 = Kier(bark, lok), u2 = Kier(lok, nad); float l1 = Dl(bark, lok), l2 = Dl(lok, nad);
        V g1 = Gora(u1), g2 = Gora(u2);
        if (z.sedzia)
        {
            uint rk = BraxPlayEkran.Jasniej(BraxPlayEkran.C(236, 236, 240), jas);
            e.Konczyna(bark.x, bark.y, 11f * sc, lok.x, lok.y, 8.6f * sc, Obrys); e.Konczyna(bark.x, bark.y, 10f * sc, lok.x, lok.y, 7.6f * sc, rk);
            e.Konczyna(lok.x, lok.y, 6.6f * sc, dlon.x, dlon.y, 5.4f * sc, sk); e.Kolo(dlon.x, dlon.y, 6.5f * sc, sk);
            return;
        }
        V bi = V.L(bark, lok, .5f) + g1 * (2.5f * sc), pr = V.L(lok, nad, .3f) + g2 * (1.5f * sc);
        e.Konczyna(bark.x, bark.y, 11.6f * sc, lok.x, lok.y, 8.6f * sc, Obrys); e.Konczyna(lok.x, lok.y, 8.6f * sc, nad.x, nad.y, 7.2f * sc, Obrys);
        ElipsaObr(e, bi, l1 * .42f + 1.5f, 9.6f * sc, u1, Obrys); e.Kolo(bark.x, bark.y, 12.8f * sc, Obrys);
        e.Konczyna(bark.x, bark.y, 10.2f * sc, lok.x, lok.y, 7.4f * sc, sk);
        ElipsaObr(e, bi, l1 * .42f, 8.3f * sc, u1, sk);
        ElipsaObr(e, V.L(bark, lok, .45f) + g1 * (5.5f * sc), l1 * .3f, 2.8f * sc, u1, BraxPlayEkran.Alfa(skJ, .6f));
        e.Kolo(bark.x, bark.y, 11.5f * sc, sk); e.Kolo(bark.x, bark.y - 4f * sc, 6f * sc, BraxPlayEkran.Alfa(skJ, .5f));
        e.Konczyna(lok.x, lok.y, 7.4f * sc, nad.x, nad.y, 6f * sc, sk);
        ElipsaObr(e, pr, l2 * .36f, 7.4f * sc, u2, sk);
        V uR = Kier(nad, dlon), mk = V.L(nad, dlon, .38f);
        e.Kolo(dlon.x, dlon.y, 17.6f * sc, Obrys);
        e.Konczyna(nad.x, nad.y, 8.6f * sc, mk.x, mk.y, 9.8f * sc, mk_);
        for (int i = 0; i < 2; i++) { V a = V.L(nad, mk, .35f + i * .35f); V n = Gora(uR); e.Linia(a.x - n.x * 7f * sc, a.y - n.y * 7f * sc, a.x + n.x * 7f * sc, a.y + n.y * 7f * sc, 1.2f, BraxPlayEkran.C(255, 255, 255, 150)); }
        e.Kolo(dlon.x, dlon.y, 16.2f * sc, rek);
        e.Elipsa(dlon.x, dlon.y + 6f * sc, 12f * sc, 7.5f * sc, BraxPlayEkran.Alfa(BraxPlayEkran.Jasniej(rek, .62f), .75f));
        V kc = dlon + Gora(uR) * (10f * sc) + uR * (-3f * sc); e.Kolo(kc.x, kc.y, 6.5f * sc, BraxPlayEkran.Jasniej(rek, .86f));
        e.Kolo(dlon.x - 4f * sc, dlon.y - 6f * sc, 6f * sc, BraxPlayEkran.C(255, 255, 255, 70)); e.Kolo(dlon.x - 6f * sc, dlon.y - 8f * sc, 2.3f * sc, BraxPlayEkran.C(255, 255, 255, 175));
    }

    // the head: jaw, the back of the skull in shade, hair (bald with a shine, short, a mohawk), the ear, the brow, the eye,
    // the nose, the lips, a beard; a swelling when he is hurt
    void Glowa(BraxPlayEkran e, Z z, V g, float sc)
    {
        int k = z.kier; uint s = z.skora, sC = BraxPlayEkran.Jasniej(s, .78f), sJ = BraxPlayEkran.Jasniej(s, 1.12f), w = z.wlosy;
        e.Elipsa(g.x, g.y, 17f * sc, 20f * sc, Obrys); e.Elipsa(g.x + k * 5f * sc, g.y + 9f * sc, 14f * sc, 11.5f * sc, Obrys);
        e.Elipsa(g.x, g.y, 15.5f * sc, 18.5f * sc, s);
        e.Elipsa(g.x + k * 5f * sc, g.y + 9f * sc, 12.5f * sc, 10f * sc, s);
        e.Elipsa(g.x - k * 6f * sc, g.y + 1f * sc, 8.5f * sc, 14f * sc, BraxPlayEkran.Alfa(sC, .45f));
        if (z.broda) e.Elipsa(g.x + k * 5f * sc, g.y + 12f * sc, 12f * sc, 8f * sc, BraxPlayEkran.Alfa(w, .9f));
        if (z.fryzura == 1)
        {
            e.Elipsa(g.x - k * 3f * sc, g.y - 9f * sc, 15.5f * sc, 11.5f * sc, w);
            e.Elipsa(g.x + k * 8f * sc, g.y - 13f * sc, 7f * sc, 4f * sc, w);
            e.Elipsa(g.x - k * 1f * sc, g.y - 15f * sc, 7f * sc, 3f * sc, BraxPlayEkran.C(255, 255, 255, 40));
        }
        else if (z.fryzura == 2)
        {
            e.Elipsa(g.x - k * 2f * sc, g.y - 8f * sc, 14.5f * sc, 10f * sc, BraxPlayEkran.Alfa(w, .45f));
            e.Konczyna(g.x + k * 9f * sc, g.y - 19f * sc, 4.5f * sc, g.x - k * 13f * sc, g.y - 13f * sc, 5.5f * sc, w);
        }
        else e.Blask(g.x + k * 2f * sc, g.y - 12f * sc, 9f * sc, BraxPlayEkran.C(255, 255, 255, 80));
        e.Elipsa(g.x - k * 4f * sc, g.y + 1f * sc, 4.2f * sc, 5.8f * sc, sC); e.Kolo(g.x - k * 3.5f * sc, g.y + 1.5f * sc, 1.8f * sc, BraxPlayEkran.Jasniej(s, .6f));
        e.Elipsa(g.x + k * 10f * sc, g.y - 5f * sc, 6.5f * sc, 2.8f * sc, BraxPlayEkran.Alfa(sC, .8f));
        e.Linia(g.x + k * 5f * sc, g.y - 8f * sc, g.x + k * 14f * sc, g.y - 7f * sc, 2.4f * sc, BraxPlayEkran.Jasniej(w, .9f), true);
        e.Elipsa(g.x + k * 10.5f * sc, g.y - 1.5f * sc, 2.8f * sc, 1.9f * sc, BraxPlayEkran.C(236, 232, 226));
        e.Kolo(g.x + k * 11.5f * sc, g.y - 1.5f * sc, 1.4f * sc, BraxPlayEkran.C(24, 16, 12));
        e.Trojkat(g.x + k * 13f * sc, g.y - 4f * sc, g.x + k * 19.5f * sc, g.y + 4f * sc, g.x + k * 12.5f * sc, g.y + 6f * sc, s);
        e.Linia(g.x + k * 13f * sc, g.y + 6f * sc, g.x + k * 18.5f * sc, g.y + 4.5f * sc, 1.2f * sc, BraxPlayEkran.Alfa(sC, .9f));
        e.Linia(g.x + k * 9.5f * sc, g.y + 10.5f * sc, g.x + k * 15.5f * sc, g.y + 10f * sc, 2f * sc, BraxPlayEkran.C(150, 68, 64), true);
        e.Kolo(g.x + k * 9f * sc, g.y + 15f * sc, 3.5f * sc, BraxPlayEkran.Alfa(sJ, .4f));
        if (z.zycie < 40f && !z.sedzia) e.Kolo(g.x + k * 11f * sc, g.y - 3f * sc, 4.5f * sc, BraxPlayEkran.C(150, 40, 60, (int)(130 * (1f - z.zycie / 40f))));
    }

    // ---- the bars, the round and its clock, the count, the cards
    void Hud(BraxPlayEkran e, int W, int H)
    {
        var fb = sys.F("bi110"); var f72 = sys.F("bi72"); var fs = sys.F("bi44"); var f28 = sys.F("bi28"); var f = sys.F("sb22"); var fm = sys.F("sb18"); var fx = sys.F("sb14");
        uint bial = 0xFFFFFFFFu, szary = BraxPlayEkran.C(170, 178, 196), zloto = BraxPlayEkran.C(255, 210, 70);
        if (faza == 0) { Karta(e, W, H); return; }
        // the health bars (from the outer edge in), breath under them
        Pasek(e, 24, 22, 360, gracz, false); Pasek(e, W - 384, 22, 360, rywal, true);
        if (f != null) { f.PiszCien(e, gracz.imie + "  " + gracz.ksywa, 30, 48, bial); f.PiszCien(e, rywal.imie + "  \"" + rywal.ksywa + "\"", W - 30, 48, bial, 1f, 1); }
        // the round and its clock
        e.Zaokr(W * .5f - 52, 10, 104, 64, 10, BraxPlayEkran.C(8, 9, 14, 220)); e.Zaokr(W * .5f - 52, 10, 104, 64, 10, BraxPlayEkran.C(255, 60, 60), 1.5f);
        if (fm != null) fm.Pisz(e, "RUNDA " + runda, W * .5f, 14, szary, 1f, 0);
        if (fs != null) fs.PiszCien(e, ((int)Math.Ceiling(zegar)).ToString(), W * .5f, 30, zegar < 10f ? BraxPlayEkran.C(255, 80, 80) : bial, .85f, 0);
        if (fx != null) fx.Pisz(e, "WALKA " + (nrRywala + 1) + " / 5", W * .5f, 80, szary, 1f, 0);
        // the floating words
        foreach (var n in napisy) { var ff = n.skala > 1f ? f28 : f; if (ff != null) ff.PiszCien(e, n.s, n.x, n.y, BraxPlayEkran.Alfa(n.c, Math.Min(1f, (1.1f - n.t) * 3f)), n.skala > 1f ? n.skala * .9f : n.skala, 0); }
        // the count
        if (faza == 3 && liczba >= 1f && liczba < 11f && fb != null)
        {
            int n = Math.Min(10, (int)liczba); float k = liczba - n;
            fb.PiszCien(e, n.ToString(), W * .5f, 140 - k * 8f, BraxPlayEkran.C(255, 255, 255, (int)(255 * Math.Min(1f, (1f - k) * 2.5f + .2f))), 1.2f + k * .2f, 0, 4f);
            if (gracz.stan == St.Lezy && f != null && !sys.demo) f.PiszCien(e, "WCISKAJ  A  ŻEBY WSTAĆ!", W * .5f, 290, zloto, 1f, 0);
            if (gracz.stan == St.Lezy) { float need = 1f + .6f * (gracz.nokdauny - 1); e.Zaokr(W * .5f - 120, 320, 240, 12, 5, BraxPlayEkran.C(30, 34, 46, 220)); e.Zaokr(W * .5f - 120, 320, 240 * Math.Min(1f, gracz.postep / need), 12, 5, zloto); }
        }
        // the big lines (RUNDA, WALCZ!, NOKAUT ...)
        if (czas < komDo && f72 != null)
        {
            float a = Math.Min(1f, (komDo - czas) * 3f);
            f72.PiszCien(e, kom, W * .5f, 180, BraxPlayEkran.Alfa(kom.StartsWith("NOKAUT") || kom.StartsWith("PRZEGR") ? BraxPlayEkran.C(255, 70, 70) : zloto, a), kom.Length > 14 ? .8f : 1f, 0, 4f);
        }
        if (faza == 4 && fazaT > 1f && f != null)
        {
            string s = "PUNKTY  " + gracz.punkty + " : " + rywal.punkty;
            f.PiszCien(e, s, W * .5f, 270, bial, 1f, 0);
        }
        if (gracz.seria >= 3 && faza == 2 && fm != null) fm.PiszCien(e, "SERIA  x" + gracz.seria, 30, 104, BraxPlayEkran.C(255, 120, 120));
    }

    void Pasek(BraxPlayEkran e, float x, float y, float w, Z z, bool prawy)
    {
        float h = 18f, sk = 10f;
        void Rownoleglobok(float x0, float x1, uint c)
        {
            if (x1 <= x0) return;
            if (!prawy) e.Czworokat(x0 + sk, y, x1 + sk, y, x1, y + h, x0, y + h, c);
            else e.Czworokat(x0, y, x1, y, x1 + sk, y + h, x0 + sk, y + h, c);
        }
        Rownoleglobok(x - 3, x + w + 3, BraxPlayEkran.C(0, 0, 0, 200));
        Rownoleglobok(x, x + w, BraxPlayEkran.C(40, 12, 16));
        float hp = z.zycie / 100f, sl = z.slad / 100f;
        if (!prawy) { Rownoleglobok(x, x + w * sl, BraxPlayEkran.C(255, 200, 60)); Rownoleglobok(x, x + w * hp, hp < .3f ? BraxPlayEkran.C(255, 60, 60) : BraxPlayEkran.C(230, 36, 44)); }
        else { Rownoleglobok(x + w * (1 - sl), x + w, BraxPlayEkran.C(255, 200, 60)); Rownoleglobok(x + w * (1 - hp), x + w, hp < .3f ? BraxPlayEkran.C(255, 60, 60) : BraxPlayEkran.C(230, 36, 44)); }
        Rownoleglobok(x, x + w, BraxPlayEkran.C(255, 255, 255, 0));
        e.Prost(x + sk, y + 2, w - sk, 3, BraxPlayEkran.C(255, 255, 255, 50));
        // breath
        float kw = w * .7f, kx = prawy ? x + w - kw : x; float kp = z.kondycja / 100f;
        e.Zaokr(kx, y + h + 6, kw, 6, 3, BraxPlayEkran.C(20, 24, 34, 220));
        e.Zaokr(prawy ? kx + kw * (1 - kp) : kx, y + h + 6, kw * kp, 6, 3, z.zmeczony ? BraxPlayEkran.C(255, 120, 60) : BraxPlayEkran.C(70, 170, 255));
        // the knockdowns as red dots
        for (int i = 0; i < z.nokdauny; i++) e.Kolo(prawy ? x + w - 8 - i * 14 : x + 8 + i * 14, y + h + 22, 4.5f, BraxPlayEkran.C(255, 60, 60));
    }

    // the card before each fight: TY against him, his record, the fight's number
    void Karta(BraxPlayEkran e, int W, int H)
    {
        float a = Wygladz(fazaT / .5f);
        e.Przyciemnij(.55f * a);
        var f110 = sys.F("bi110"); var f72 = sys.F("bi72"); var f44 = sys.F("bi44"); var f = sys.F("sb22"); var fm = sys.F("sb18");
        float wj = (1f - a) * 300f;
        e.Czworokat(0 - wj, 150, 470 - wj, 150, 430 - wj, 390, 0 - wj, 390, BraxPlayEkran.C(150, 16, 24, 230));
        e.Czworokat(530 + wj, 150, W + wj, 150, W + wj, 390, 490 + wj, 390, BraxPlayEkran.C(16, 40, 130, 230));
        if (f72 != null) { f72.PiszCien(e, "TY", 230 - wj, 196, 0xFFFFFFFFu, 1f, 0, 3f); f72.PiszCien(e, rywal.imie, 730 + wj, 196, 0xFFFFFFFFu, 1f, 0, 3f); }
        if (f != null) { f.Pisz(e, "BRAXHORN", 230 - wj, 290, BraxPlayEkran.C(255, 210, 70), 1f, 0); f.Pisz(e, "\"" + rywal.ksywa + "\"   " + rywal.bilans, 730 + wj, 290, BraxPlayEkran.C(255, 210, 70), 1f, 0); }
        if (f110 != null) f110.PiszCien(e, "VS", W * .5f, 200, BraxPlayEkran.C(255, 255, 255, (int)(255 * a)), 1f, 0, 5f);
        if (f44 != null) f44.PiszCien(e, nrRywala == Rywale.Length - 1 ? "WALKA O PAS MISTRZA" : "WALKA " + (nrRywala + 1) + " / 5", W * .5f, 70, BraxPlayEkran.Alfa(BraxPlayEkran.C(255, 210, 70), a), 1f, 0, 3f);
        if (fm != null) fm.Pisz(e, "3 RUNDY  •  BRAXHORN CHAMPION ARENA", W * .5f, 420, BraxPlayEkran.Alfa(BraxPlayEkran.C(200, 206, 220), a), 1f, 0, 2f);
    }
}
