using System;
using System.Collections.Generic;

// MIASTO MISTRZÓW - BRAXHORN PLAY: NIGHT RIDERS (the owner's cover: "BRAXHORN NIGHT RIDERS - WYŚCIGI ULICZNE", his supercar on a
// wet street at night, the red suspension bridge behind it). A street race at night through Braxhorn City: three laps
// against five rivals, the city's traffic in the lanes. The road drawn as the arcade racers drew theirs (pseudo-3D: the road's
// pieces projected from a camera over the car - curves, hills, the bridge over the bay), the cars his own models (the
// salon's HYPER GT, its rivals in other paints, the GRAN COUPÉ, the city's taxi, police and ambulance: photographed by
// unity-tools/mistrzowie/konsola/konsola_auta.py from behind at night; without them drawn by code). Wet asphalt with the
// lamps' reflections, rain, neon signs of the city (BRAXHORN, PULS CLUB, KASYNO T11 ...), the skyline and the moon behind.
// A gas, B brake, X nitro (its bar refills at speed and in a rival's slipstream), the cross / stick steers. Positions,
// laps, a minimap, the speed, the body's damage; the medal by the place at the line.
public sealed class BraxPlayNightRiders : BraxPlayGra
{
    // ---- the road
    const float SegL = 200f, DrogaPol = 1150f, KameraH = 1050f, Glebia = .84f; const int ZasiegRys = 230;
    const float MaxV = 11200f, NitroV = 13800f, Przysp = MaxV / 4.6f, Hamuj = -MaxV / 1.4f, Toczenie = -MaxV / 6f, PozaV = MaxV / 3.2f;
    const int Okrazenia = 3;
    sealed class Seg
    {
        public float y1, y2, krzywa, swiatlo;          // its ends' heights, its curve, a lamp's light on it
        public int sceneria;                          // 0 the city, 1 the bridge, 2 the waterfront, 3 downtown neon
        public int obiekt, strona; public float parametr; // what stands by it (1 lamp, 2 building, 3 neon, 4 palm, 5 bridge tower, 6 hanger, 7 gantry)
        public float mapaX, mapaY;
        // projected (this frame)
        public float sx1, sy1, sw1, sx2, sy2, sw2, skala, klip;
        public bool widoczny;
    }
    Seg[] segi; float dlugoscToru;
    // ---- the cars
    sealed class Auto
    {
        public string imie; public float z, x, v, vMax, cel; public int sprite; public bool rywal; public int okr; public float dyst;
        public float zmiana; public int numer; public uint barwa;
    }
    readonly List<Auto> auta = new List<Auto>();
    // ---- the player
    float demoPas = .62f;
    float z, x, v, skret, nitro = 60f, nitroCzas, uszkodzenie, wstrzas, przechyl, odbicie, kurz;
    int okrazenie = 1, pozycja = 6, nitroUzycia, kolizje; float okrStart, ostatnieOkr, najlepszeOkr; readonly List<float> czasyOkr = new List<float>();
    float odliczanie = 3.99f; bool meta; float metaCzas, komunikatDo; string komunikat = "";
    float niebo, gwiazdyX; float deszczT;
    readonly float[] deszczX = new float[140], deszczY = new float[140], deszczV = new float[140];
    BraxPlayObraz[] budynki, neony; BraxPlayObraz panorama;
    static readonly string[] Neony = { "BRAXHORN", "PULS CLUB", "KASYNO T11", "HOTEL", "MARKET BRAXHORN", "BAR 24H", "CHAMPION ARENA", "NIGHT RIDERS" };
    static readonly uint[] NeonBarwy = { 0xFF3A3AFFu, 0xFFFF40E0u, 0xFF30D0FFu, 0xFFFFC040u, 0xFF60FF80u, 0xFFFF8040u, 0xFF4060FFu, 0xFFFFE040u };
    static readonly string[] Rywale = { "VIPER", "NOVA", "RAGE", "GHOST", "KING" };
    static readonly string[] SpriteRywali = { "rywal_czerwony", "rywal_bialy", "rywal_niebieski", "rywal_zielony", "rywal_coupe" };
    static readonly uint[] BarwyRywali = { 0xFF3030E8u, 0xFFE8E8E8u, 0xFFE87030u, 0xFF40C060u, 0xFFC0A060u };
    static readonly string[] SpriteRuchu = { "ruch_taxi", "ruch_policja", "ruch_ambulans" };

    public override void Zacznij()
    {
        Ziarno(1234u + (uint)trudnosc * 77u);
        Buduj();
        GrafikaMiasta();
        // the grid: the player 6th, the rivals in pairs ahead (the start gantry on the line)
        for (int i = 0; i < 5; i++)
        {
            float vm = MaxV * (new[] { .90f, .95f, 1.0f }[trudnosc]) * (.94f + i * .018f);
            auta.Add(new Auto { imie = Rywale[i], rywal = true, z = SegL * (14 - i * 2.5f), x = i % 2 == 0 ? -.42f : .42f, v = 0f, vMax = vm, cel = i % 2 == 0 ? -.42f : .42f, sprite = i, okr = 1, numer = i + 1, barwa = BarwyRywali[i] });
        }
        z = SegL * 1.5f; x = .38f;
        for (int i = 0; i < 16; i++)
        {
            float tz = SegL * (60 + i * (segi.Length - 80) / 16f);
            auta.Add(new Auto { imie = "", rywal = false, z = tz, x = new[] { -.62f, 0f, .62f }[i % 3], v = MaxV * Los(.32f, .48f), vMax = 0, sprite = i % 3 });
        }
        for (int i = 0; i < deszczX.Length; i++) { deszczX[i] = Los(0, BraxPlayEkran.W); deszczY[i] = Los(0, BraxPlayEkran.H); deszczV[i] = Los(.7f, 1.3f); }
        dzwiek.Muzyka(BraxPlayDzwiek.MuzykaWyscig, .42f);
        Komunikat("PRZYGOTUJ SIĘ", 1.2f);
    }

    // ================================================================ the track
    void Dodaj(int wej, int trzyma, int wyj, float krzywa, float wys, int sceneria)
    {
        float y0 = lista.Count > 0 ? lista[lista.Count - 1].y2 : 0f, yk = y0 + wys * SegL, n = wej + trzyma + wyj;
        for (int i = 0; i < n; i++)
        {
            float k = i < wej ? Wygladz(i / (float)wej) * krzywa : i < wej + trzyma ? krzywa : (1 - Wygladz((i - wej - trzyma) / (float)wyj)) * krzywa;
            float t1 = i / n, t2 = (i + 1) / n;
            float ya = y0 + (yk - y0) * ((float)-Math.Cos(t1 * Math.PI) * .5f + .5f), yb = y0 + (yk - y0) * ((float)-Math.Cos(t2 * Math.PI) * .5f + .5f);
            lista.Add(new Seg { y1 = ya, y2 = yb, krzywa = k, sceneria = sceneria });
        }
    }
    readonly List<Seg> lista = new List<Seg>();

    void Buduj()
    {
        lista.Clear();
        Dodaj(10, 50, 10, 0, 0, 0);                // the start straight (the gantry)
        Dodaj(30, 40, 30, 2.4f, 0, 0);
        Dodaj(25, 30, 25, 0, 12, 3);               // up into downtown, neon
        Dodaj(25, 40, 25, -3.2f, 0, 3);
        Dodaj(20, 20, 20, 3.6f, -10, 3);
        Dodaj(30, 30, 30, 0, 0, 0);
        Dodaj(30, 50, 30, -2.0f, 6, 2);            // the waterfront, palms
        Dodaj(20, 160, 20, 0, 8, 1);               // THE BRIDGE over the bay (his cover's red bridge)
        Dodaj(20, 40, 20, 1.2f, -8, 1);
        Dodaj(30, 40, 30, 2.8f, -6, 2);
        Dodaj(25, 30, 25, -2.6f, 0, 0);
        Dodaj(30, 40, 30, 3.0f, 0, 0);
        Dodaj(20, 30, 20, 0, -12, 3);
        Dodaj(30, 30, 30, 2.0f, 0, 0);
        Dodaj(20, 30, 20, 0, 0, 0);
        // closing the loop's height
        float yk = lista[lista.Count - 1].y2; int n = 40;
        for (int i = 0; i < n; i++) { float t1 = i / (float)n, t2 = (i + 1) / (float)n; lista.Add(new Seg { y1 = yk * (1 - Wygladz(t1)), y2 = yk * (1 - Wygladz(t2)), sceneria = 0 }); }
        segi = lista.ToArray(); dlugoscToru = segi.Length * SegL;
        // what stands by the road; the map
        float sumaK = 0f; foreach (var sg in segi) sumaK += sg.krzywa;
        float naK = Math.Abs(sumaK) > 1f ? (float)(2 * Math.PI) / sumaK : .0042f;
        float kat = 0f, mx = 0f, my = 0f;
        for (int i = 0; i < segi.Length; i++) { kat += segi[i].krzywa * naK; mx += (float)Math.Sin(kat); my -= (float)Math.Cos(kat); segi[i].mapaX = mx; segi[i].mapaY = my; }
        float bx_ = mx, by_ = my;
        for (int i = 0; i < segi.Length; i++) { float t = (i + 1f) / segi.Length; segi[i].mapaX -= bx_ * t; segi[i].mapaY -= by_ * t; }
        for (int i = 0; i < segi.Length; i++)
        {
            var s = segi[i];
            if (i < 6) { if (i == 2) s.obiekt = 7; continue; }
            switch (s.sceneria)
            {
                case 1:                                                       // the bridge: towers at its ends, hangers between
                    bool brzeg = i > 0 && segi[i - 1].sceneria != 1;
                    int odPoczatku = 0; for (int j = i; j > 0 && segi[j - 1].sceneria == 1; j--) odPoczatku++;
                    if (odPoczatku == 14 || odPoczatku == 186) s.obiekt = 5;
                    else if (odPoczatku > 14 && odPoczatku < 186 && odPoczatku % 4 == 0) s.obiekt = 6;
                    s.parametr = odPoczatku;
                    break;
                case 2: if (i % 12 == 0) { s.obiekt = 4; s.strona = (i / 12) % 2 == 0 ? -1 : 1; } else if (i % 12 == 6) { s.obiekt = 1; s.strona = -s.strona; } break;
                case 3: if (i % 7 == 0) { s.obiekt = 3; s.strona = (i / 7) % 2 == 0 ? -1 : 1; s.parametr = (i / 7) % Neony.Length; } else if (i % 7 == 3) { s.obiekt = 2; s.strona = (i / 7) % 2 == 0 ? 1 : -1; s.parametr = i % 6; } break;
                default: if (i % 9 == 0) { s.obiekt = 1; s.strona = (i / 9) % 2 == 0 ? -1 : 1; } else if (i % 9 == 4) { s.obiekt = 2; s.strona = (i / 9) % 2 == 0 ? 1 : -1; s.parametr = i % 6; } break;
            }
        }
    }

    // ---- the city's pictures, made once: facades with their lit windows, the neon signs, the skyline
    void GrafikaMiasta()
    {
        budynki = new BraxPlayObraz[6];
        for (int b = 0; b < 6; b++)
        {
            int w = 120 + b * 10, h = 300 + (b % 3) * 60; var o = new BraxPlayObraz(w, h);
            uint sciana = BraxPlayEkran.C(18 + b * 3, 20 + b * 2, 30 + b * 4);
            for (int i = 0; i < o.p.Length; i++) o.p[i] = sciana;
            for (int yy = 8; yy < h - 6; yy += 9)
                for (int xx = 6; xx < w - 7; xx += 7)
                {
                    float r = Los(); uint c = r < .32f ? BraxPlayEkran.C(255, 196, 110) : r < .42f ? BraxPlayEkran.C(140, 200, 255) : BraxPlayEkran.C(30 + b * 2, 34 + b * 2, 48 + b * 3);
                    for (int dy = 0; dy < 5; dy++) for (int dx = 0; dx < 4; dx++) o.p[(yy + dy) * w + xx + dx] = c;
                }
            // its floors' lines and a lit roof edge
            for (int yy = 6; yy < h; yy += 9) for (int xx = 0; xx < w; xx++) o.p[yy * w + xx] = BraxPlayEkran.Jasniej(sciana, 1.25f);
            for (int xx = 0; xx < w; xx++) { o.p[xx] = BraxPlayEkran.C(60, 66, 84); o.p[w + xx] = BraxPlayEkran.C(60, 66, 84); }
            o.ostry = true; budynki[b] = o;
        }
        var f = sys.F("bi44");
        neony = new BraxPlayObraz[Neony.Length];
        for (int n = 0; n < Neony.Length; n++)
        {
            int w = f != null ? (int)f.Szerokosc(Neony[n]) + 40 : 200, h = 80;
            var e = new BraxPlayEkran(); e.Czysc(0x00000000u);
            // a dark board, a neon frame, the word glowing
            e.Zaokr(4, 8, w - 8, h - 16, 8, BraxPlayEkran.C(8, 8, 14, 235));
            e.Zaokr(6, 10, w - 12, h - 20, 7, NeonBarwy[n], 2.2f);
            if (f != null) { f.Pisz(e, Neony[n], w * .5f, 16, BraxPlayEkran.Alfa(NeonBarwy[n], .5f), 1.04f, 0); f.Pisz(e, Neony[n], w * .5f, 16, BraxPlayEkran.Jasniej(NeonBarwy[n], 1.3f), 1f, 0); }
            var o = new BraxPlayObraz(w, h);
            for (int yy = 0; yy < h; yy++) for (int xx = 0; xx < w; xx++) o.p[yy * w + xx] = e.px[yy * BraxPlayEkran.W + xx];
            neony[n] = o;
        }
        // the skyline: two rows of towers with their windows, 1920 wide (it wraps)
        panorama = new BraxPlayObraz(1920, 200);
        for (int i = 0; i < panorama.p.Length; i++) panorama.p[i] = 0u;
        for (int rzad = 0; rzad < 2; rzad++)
            for (int xx = 0; xx < 1920;)
            {
                int bw = (int)Los(30, 90), bh = rzad == 0 ? (int)Los(60, 150) : (int)Los(30, 95); uint c = rzad == 0 ? BraxPlayEkran.C(16, 14, 30) : BraxPlayEkran.C(24, 20, 40);
                for (int yy = 200 - bh; yy < 200; yy++)
                    for (int q = xx; q < Math.Min(1920, xx + bw); q++)
                    {
                        bool okno = rzad == 1 && (yy % 7 < 3) && ((q - xx) % 6 < 3) && yy > 200 - bh + 4 && Los() < .35f;
                        panorama.p[yy * 1920 + q] = okno ? (Los() < .7f ? BraxPlayEkran.C(255, 190, 110) : BraxPlayEkran.C(130, 190, 255)) : c;
                    }
                if (rzad == 0 && Los() < .3f) { int ax = xx + bw / 2; for (int yy = 200 - bh - 18; yy < 200 - bh; yy++) panorama.p[yy * 1920 + ax] = BraxPlayEkran.C(40, 36, 60); panorama.p[(200 - bh - 18) * 1920 + ax] = BraxPlayEkran.C(255, 40, 40); }
                xx += bw + (int)Los(0, 6);
            }
    }

    // ================================================================ the game's step
    void Komunikat(string t, float s) { komunikat = t; komunikatDo = czas + s; }
    int SegNr(float zz) => ((int)Math.Floor(zz / SegL) % segi.Length + segi.Length) % segi.Length;
    float Zawin(float zz) { zz %= dlugoscToru; return zz < 0 ? zz + dlugoscToru : zz; }

    public override void Krok(float dt, BraxPlayWejscie w)
    {
        deszczT += dt;
        // ---- the start: three, two, one
        if (odliczanie > 0f)
        {
            int przed = (int)Math.Ceiling(odliczanie); odliczanie -= dt; int po = (int)Math.Ceiling(odliczanie);
            if (po != przed && odliczanie > 0f && po <= 3) dzwiek.Graj(BraxPlayDzwiek.Odliczanie, .8f);
            if (odliczanie <= 0f) { dzwiek.Graj(BraxPlayDzwiek.OdliczanieStart, .9f); Komunikat("START!", 1.1f); okrStart = czas; sys.Wibruj(.2f); }
            dzwiek.Petla(BraxPlayDzwiek.PetlaSilnik, .35f, .55f + (w.Trzyma(BraxPlayWejscie.A) ? .25f : 0f));
            return;
        }
        float dx = v / MaxV;
        // ---- the player
        int sn = SegNr(z + Glebia * KameraH);
        var seg = segi[sn];
        bool gaz = w.Trzyma(BraxPlayWejscie.A) || w.Pion < -.3f; ham = w.Trzyma(BraxPlayWejscie.B) || w.Pion > .3f;
        if (meta) { gaz = false; ham = v > MaxV * .3f; }
        float s = meta ? 0f : w.Skret;
        bool demoNitro = false;
        if (sys.demo && !meta)
        {
            // the demo drives: the lane freest of cars ahead, back to it smoothly, gas always, nitro on the straights
            float pzD = z + Glebia * KameraH, najlepszy = demoPas, kara = float.MaxValue, karaObecny = 0f;
            foreach (float pas in new[] { -.62f, 0f, .62f })
            {
                float k = Math.Abs(pas - x) * .25f;
                foreach (var a in auta)
                {
                    float dz = Zawin(a.z - pzD); if (dz > dlugoscToru * .5f) dz -= dlugoscToru;
                    if (dz < -SegL * .6f || dz > SegL * 34) continue;
                    float zbl = v - a.v; if (dz > SegL && zbl < 150f) continue;          // as fast or faster: not in the way
                    float ttc = Math.Max(0f, dz) / Math.Max(250f, zbl);
                    // its own lane, or one crossed to reach it
                    bool naDrodze = Math.Abs(a.x - pas) < .5f || (ttc < .7f && (a.x - x) * (a.x - pas) < 0f && Math.Abs(a.x - x) > .1f);
                    if (naDrodze) k += 4f / (.12f + ttc);
                }
                if (Math.Abs(pas - demoPas) < .05f) karaObecny = k;
                if (k < kara) { kara = k; najlepszy = pas; }
            }
            if (kara < karaObecny * .75f - .2f) demoPas = najlepszy;
            float dX = demoPas - x; s = Ogr((Math.Abs(dX) < .04f ? 0f : dX * 2.6f) + seg.krzywa * .09f, -1f, 1f); gaz = true; ham = false;
            foreach (var a in auta)
            {
                float dz = Zawin(a.z - pzD); if (dz > dlugoscToru * .5f) dz -= dlugoscToru;
                if (dz > 0f && dz < SegL * 5f && Math.Abs(a.x - x) < .5f && v > a.v * 1.05f && Math.Abs(demoPas - x) > .2f) { gaz = false; ham = true; }
            }
            demoNitro = Math.Abs(seg.krzywa) < .4f && nitro > 30f && v > MaxV * .7f;
        }
        skret += (s - skret) * Math.Min(1f, dt * 8f);
        x += skret * dt * 2.3f * Math.Min(1f, dx * 1.6f);
        x -= dx * dt * seg.krzywa * .33f * (v / MaxV);                 // the curve throws the car out
        przechyl += ((skret + seg.krzywa * .15f) - przechyl) * Math.Min(1f, dt * 6f);
        // nitro: X while the bar has any
        bool nitroTeraz = !meta && (w.Trzyma(BraxPlayWejscie.X) || demoNitro) && nitro > 1f;
        if (nitroTeraz && (w.Wcisnal(BraxPlayWejscie.X) || (demoNitro && nitroCzas <= 0f))) { nitroUzycia++; dzwiek.Graj(BraxPlayDzwiek.Nitro, .8f); sys.Wibruj(.15f); if (nitroUzycia >= 10) sys.Osiagniecie(0, 2); }
        if (nitroTeraz) { nitro = Math.Max(0f, nitro - dt * 26f); nitroCzas = Math.Min(1f, nitroCzas + dt * 4f); } else nitroCzas = Math.Max(0f, nitroCzas - dt * 2.5f);
        float limit = (nitroTeraz ? NitroV : MaxV) * (1f - uszkodzenie * .0028f);
        if (gaz) v += (nitroTeraz ? Przysp * 1.8f : Przysp) * dt * (1f - .35f * v / limit);
        else if (ham) v += Hamuj * dt;
        else v += Toczenie * dt;
        if (v > limit) v += (limit - v) * Math.Min(1f, dt * 3f);
        bool poza = Math.Abs(x) > 1.05f;
        if (poza && v > PozaV) { v += (PozaV - v) * dt * 2.5f; kurz = 1f; wstrzas = Math.Max(wstrzas, .25f); }
        x = Ogr(x, -1.75f, 1.75f); v = Math.Max(0f, v);
        // the nitro bar refills at speed and in a rival's slipstream
        nitro = Math.Min(100f, nitro + dt * (dx > .8f ? 3.2f : 1.2f));
        // ---- the cars: traffic at its pace in its lane, rivals racing (rubber band: a rival far ahead eases)
        foreach (var a in auta)
        {
            if (a.rywal)
            {
                float roznica = (a.dyst - Dystans()) / dlugoscToru;              // laps ahead of the player
                float cel = a.vMax * (1f - Ogr(roznica * 1.6f, -.12f, .14f)) * (meta ? .8f : 1f);
                a.v += (cel - a.v) * dt * .9f;
                // steer round the traffic ahead
                a.zmiana -= dt;
                foreach (var b in auta)
                {
                    if (b == a || b.rywal) continue;
                    float dz = Zawin(b.z - a.z); if (dz > SegL * 14) continue;
                    if (Math.Abs(b.x - a.cel) < .45f && a.zmiana <= 0f) { a.cel = b.x > 0 ? b.x - .7f : b.x + .7f; a.cel = Ogr(a.cel, -.75f, .75f); a.zmiana = 1.2f; }
                }
                a.x += (a.cel - a.x) * dt * 1.6f;
                float pz = a.z; a.z = Zawin(a.z + a.v * dt);
                if (a.z < pz) a.okr++;
                a.dyst = (a.okr - 1) * dlugoscToru + a.z;
            }
            else { a.z = Zawin(a.z + a.v * dt); }
        }
        // ---- collisions with the cars at the player's piece of road
        float pzG = Zawin(z + Glebia * KameraH);
        foreach (var a in auta)
        {
            float dz = Zawin(a.z - pzG); if (dz > dlugoscToru * .5f) dz -= dlugoscToru;
            if (Math.Abs(dz) < SegL * .9f && Math.Abs(a.x - x) < .34f && v > a.v * .9f)
            {
                float roz = (v - a.v) / MaxV;
                v = a.v * (a.rywal ? .9f : .85f); x += x < a.x ? -.18f : .18f;
                uszkodzenie = Math.Min(100f, uszkodzenie + 8f + roz * 30f); kolizje++;
                wstrzas = Math.Min(1f, .4f + roz); sys.Wibruj(.25f);
                dzwiek.Graj(BraxPlayDzwiek.Kolizja, .7f + roz * .5f, .9f + Los() * .2f);
                if (a.rywal) a.v *= .92f;
            }
        }
        // ---- on along the road; laps
        float zp = z; z = Zawin(z + v * dt);
        if (!meta && z < zp && odliczanie <= 0f)
        {
            float t = czas - okrStart; czasyOkr.Add(t); ostatnieOkr = t; if (najlepszeOkr <= 0f || t < najlepszeOkr) najlepszeOkr = t; okrStart = czas;
            okrazenie++;
            if (okrazenie > Okrazenia) Finisz();
            else { Komunikat(okrazenie == Okrazenia ? "OSTATNIE OKRĄŻENIE!" : "OKRĄŻENIE " + okrazenie + " / " + Okrazenia, 2f); dzwiek.Graj(BraxPlayDzwiek.Punkt, .8f); }
        }
        // ---- the place: by the distance covered
        float moj = Dystans(); int poz = 1; foreach (var a in auta) if (a.rywal && a.dyst > moj) poz++;
        if (!meta) pozycja = poz;
        // ---- the effects, the sound
        wstrzas = Math.Max(0f, wstrzas - dt * 2.2f); kurz = Math.Max(0f, kurz - dt * 2f);
        odbicie += dt * (6f + dx * 12f);
        niebo += seg.krzywa * dx * dt * 22f;
        dzwiek.Petla(BraxPlayDzwiek.PetlaSilnik, .55f + dx * .2f, .55f + dx * 1.15f + nitroCzas * .25f);
        float blisko = 0f; foreach (var a in auta) if (a.rywal) { float d = Math.Abs(Zawin(a.z - pzG + dlugoscToru * .5f) - dlugoscToru * .5f); blisko = Math.Max(blisko, 1f - d / (SegL * 25)); }
        dzwiek.Petla(BraxPlayDzwiek.PetlaSilnik2, blisko * .35f, .8f + dx * .8f);
        if (meta && czas - metaCzas > 3.2f) Koniec = true;
    }

    float Dystans() => (okrazenie - 1) * dlugoscToru + z + Glebia * KameraH;

    void Finisz()
    {
        meta = true; metaCzas = czas; okrazenie = Okrazenia;
        float calosc = 0f; foreach (var t in czasyOkr) calosc += t;
        Wygrana = pozycja <= 3; Medal = pozycja == 1 ? 3 : pozycja == 2 ? 2 : pozycja == 3 ? 1 : 0;
        int[] punkty = { 10000, 7000, 5000, 3000, 2000, 1000 };
        Wynik = punkty[Math.Min(5, pozycja - 1)] + (int)Math.Max(0f, (150f - calosc) * 60f) + (kolizje == 0 ? 2000 : 0) + (int)(najlepszeOkr > 0 ? Math.Max(0, (60f - najlepszeOkr) * 40f) : 0);
        Opis = pozycja + ". MIEJSCE  •  " + Czas(calosc);
        sys.CzasNajlepszy(0, calosc);
        Komunikat(pozycja == 1 ? "ZWYCIĘSTWO!" : "META - " + pozycja + ". MIEJSCE", 3f);
        dzwiek.Graj(BraxPlayDzwiek.Meta, .9f);
        if (pozycja == 1) { sys.Osiagniecie(0, 0); if (kolizje == 0) sys.Osiagniecie(0, 1); if (trudnosc == 2) sys.Osiagniecie(0, 3); }
    }

    public override void Wyjdz() { dzwiek.Petla(BraxPlayDzwiek.PetlaSilnik, 0f, 1f); dzwiek.Petla(BraxPlayDzwiek.PetlaSilnik2, 0f, 1f); base.Wyjdz(); }

    // ================================================================ drawing
    public override void Rysuj(BraxPlayEkran e)
    {
        float sx = (Los() - .5f) * wstrzas * 10f, sy = (Los() - .5f) * wstrzas * 8f;
        e.ox = sx; e.oy = sy;
        int W = BraxPlayEkran.W, H = BraxPlayEkran.H;
        float baza = Zawin(z); int bazaSeg = SegNr(baza); var bs = segi[bazaSeg];
        float procent = (baza % SegL) / SegL;
        float playerZ = Glebia * KameraH; int psn = SegNr(baza + playerZ); var ps = segi[psn];
        float pp = ((baza + playerZ) % SegL) / SegL;
        float graczY = ps.y1 + (ps.y2 - ps.y1) * pp;
        float kamY = graczY + KameraH, kamX = x * DrogaPol;
        float horyzont = H * .5f + 0f;
        // ---- the sky, the moon, the skyline (the bridge: the bay's open water)
        bool most = bs.sceneria == 1;
        e.GradientV(0, -10, W, H * .62f, BraxPlayEkran.C(4, 5, 16), BraxPlayEkran.C(46, 16, 52));
        for (int i = 0; i < 60; i++) { float gx = ((i * 157.3f + niebo * .2f) % W + W) % W, gy = (i * 61.7f) % (H * .4f); e.Prost(gx, gy, 1.6f, 1.6f, BraxPlayEkran.C(200, 210, 255, 90 + (i * 37) % 140)); }
        float ksx = ((W * .72f - niebo * .4f) % (W + 300) + W + 300) % (W + 300) - 150;
        e.Blask(ksx, 96, 150, BraxPlayEkran.C(255, 120, 90, 70));
        e.Kolo(ksx, 96, 34, BraxPlayEkran.C(255, 214, 180)); e.Kolo(ksx - 9, 90, 7, BraxPlayEkran.C(240, 196, 160)); e.Kolo(ksx + 10, 104, 5, BraxPlayEkran.C(240, 196, 160));
        float px_ = ((-niebo * 1.1f) % 1920 + 1920) % 1920;
        float pyH = horyzont - 150f + (most ? 40f : 0f);
        for (int k = -1; k < 1; k++) e.ObrazSkala(panorama, 0, 0, 1920, 200, -px_ + k * 1920 + 1920, pyH, 1920, 200);
        e.GradientV(0, pyH + 120, W, 80, BraxPlayEkran.C(40, 14, 40, 0), BraxPlayEkran.C(30, 12, 36, 220));
        // ---- the road: near to far, each piece projected; the ground and the bay first
        float dxK = -(bs.krzywa * procent), xk = 0f, maxY = H;
        for (int n = 0; n < ZasiegRys; n++)
        {
            var s = segi[(bazaSeg + n) % segi.Length]; bool zawin = bazaSeg + n >= segi.Length;
            float z1 = n * SegL - (baza % SegL) + (zawin ? 0f : 0f), z2 = z1 + SegL;
            float c1 = z1 - 0f, c2 = z2;
            if (c1 <= 1f) c1 = 1f;
            float sk1 = Glebia / c1, sk2 = Glebia / c2;
            s.sx1 = W * .5f + sk1 * (xk - kamX) * W * .5f; s.sy1 = H * .5f - sk1 * (s.y1 - kamY) * H * .5f; s.sw1 = sk1 * DrogaPol * W * .5f;
            s.sx2 = W * .5f + sk2 * (xk + dxK - kamX) * W * .5f; s.sy2 = H * .5f - sk2 * (s.y2 - kamY) * H * .5f; s.sw2 = sk2 * DrogaPol * W * .5f;
            s.skala = sk1; xk += dxK; dxK += s.krzywa;
            s.klip = maxY; s.widoczny = !(c2 <= Glebia || s.sy2 >= s.sy1 || s.sy2 >= maxY);
            if (!s.widoczny) continue;
            RysujSegment(e, s, (bazaSeg + n) % segi.Length, maxY);
            maxY = s.sy2;
        }
        // ---- what stands by the road and the cars: far to near
        for (int n = ZasiegRys - 1; n > 0; n--)
        {
            int nr = (bazaSeg + n) % segi.Length; var s = segi[nr]; if (s.sy1 < 0 && s.sy2 < 0) continue;
            float klip = s.klip;
            if (s.obiekt != 0) Obiekt(e, s, nr, klip);
            foreach (var a in auta)
            {
                if (SegNr(a.z) != nr) continue;
                if (Zawin(a.z - baza) < playerZ - SegL * .6f) continue;           // between the camera and the player: not drawn
                float f = (a.z % SegL) / SegL;
                float ax = s.sx1 + (s.sx2 - s.sx1) * f + a.x * (s.sw1 + (s.sw2 - s.sw1) * f), ay = s.sy1 + (s.sy2 - s.sy1) * f, aw = (s.sw1 + (s.sw2 - s.sw1) * f) * .44f;
                if (n < 2 && ay > H) continue;
                RysujAuto(e, a, ax, ay, aw, klip, nr);
            }
        }
        // ---- rain, the player's car, the nitro's flames
        RysujGracza(e, W, H);
        Deszcz(e);
        if (nitroCzas > 0f) { for (int i = 0; i < 18; i++) { float a = Los() * 6.28f, r = Los(300, 520); e.Linia(W * .5f + (float)Math.Cos(a) * r, H * .45f + (float)Math.Sin(a) * r * .6f, W * .5f + (float)Math.Cos(a) * (r + 60 + v / MaxV * 80), H * .45f + (float)Math.Sin(a) * (r + 60) * .6f, 1.5f, BraxPlayEkran.C(180, 220, 255, (int)(90 * nitroCzas))); } }
        e.ox = e.oy = 0f;
        Hud(e, W, H);
    }

    void RysujSegment(BraxPlayEkran e, Seg s, int nr, float maxY)
    {
        int W = BraxPlayEkran.W; bool ciem = (nr / 3) % 2 == 0;
        float y1 = Math.Min(s.sy1, maxY), y2 = s.sy2;
        // the ground or the bay (the bridge: water, the lights' reflections in it)
        if (s.sceneria == 1)
        {
            e.Prost(0, y2, W, y1 - y2 + 1, ciem ? BraxPlayEkran.C(6, 14, 30) : BraxPlayEkran.C(8, 18, 36));
            if (nr % 5 == 0) e.Prost(0, y2, W, Math.Max(1f, (y1 - y2) * .35f), BraxPlayEkran.C(40, 30, 70, 70));
        }
        else e.Prost(0, y2, W, y1 - y2 + 1, s.sceneria == 2 ? (ciem ? BraxPlayEkran.C(8, 14, 16) : BraxPlayEkran.C(10, 17, 19)) : (ciem ? BraxPlayEkran.C(14, 14, 20) : BraxPlayEkran.C(17, 17, 24)));
        // the pavement (the bridge: its deck's edge and a red rail), the kerb's stripes, the asphalt, the lanes
        float ch = s.sceneria == 1 ? 1.18f : 1.42f;
        e.Trapez(s.sx1, y1, s.sw1 * ch, s.sx2, y2, s.sw2 * ch, s.sceneria == 1 ? BraxPlayEkran.C(120, 20, 26) : (ciem ? BraxPlayEkran.C(46, 48, 58) : BraxPlayEkran.C(52, 54, 66)));
        e.Trapez(s.sx1, y1, s.sw1 * 1.12f, s.sx2, y2, s.sw2 * 1.12f, ciem ? BraxPlayEkran.C(230, 40, 40) : BraxPlayEkran.C(236, 236, 240));
        uint as_ = ciem ? BraxPlayEkran.C(26, 28, 36) : BraxPlayEkran.C(30, 32, 41);
        e.Trapez(s.sx1, y1, s.sw1, s.sx2, y2, s.sw2, as_);
        // the wet asphalt's sheen: the lamps' light on the road ahead, the sky's purple in it
        if (s.swiatlo > 0f) e.Trapez(s.sx1, y1, s.sw1 * .9f, s.sx2, y2, s.sw2 * .9f, BraxPlayEkran.C(255, 170, 90, (int)(40 * s.swiatlo)));
        if (!ciem)
            foreach (float l in new[] { -.333f, .333f })
            {
                float w1 = s.sw1 * .022f, w2 = s.sw2 * .022f;
                e.Trapez(s.sx1 + s.sw1 * l, y1, w1, s.sx2 + s.sw2 * l, y2, w2, BraxPlayEkran.C(220, 220, 230, 220));
            }
        if (nr < 4) for (int q = 0; q < 14; q++) { float t = q / 14f; if (q % 2 == (nr % 2)) e.Trapez(s.sx1 + s.sw1 * (-1 + t * 2 + 1 / 14f), y1, s.sw1 / 14f, s.sx2 + s.sw2 * (-1 + t * 2 + 1 / 14f), y2, s.sw2 / 14f, BraxPlayEkran.C(240, 240, 245)); }
    }

    // a lamp, a building, a neon sign, a palm, the bridge's tower or hanger, the start gantry, scaled at its piece of road
    void Obiekt(BraxPlayEkran e, Seg s, int nr, float klip)
    {
        int W = BraxPlayEkran.W, H = BraxPlayEkran.H;
        float sk = s.skala * W * .5f;                                      // px per world unit here
        if (sk <= 0f) return;
        e.Klip(0, 0, W, (int)Math.Ceiling(klip));
        float strona = s.strona == 0 ? 1 : s.strona;
        switch (s.obiekt)
        {
            case 1:                                                            // a street lamp, its light pool on the road
            {
                float bx = s.sx1 + strona * s.sw1 * 1.5f, by = s.sy1, h = 2400 * sk, ra = 420 * sk;
                e.Linia(bx, by, bx, by - h, Math.Max(1f, 36 * sk), BraxPlayEkran.C(60, 64, 78));
                e.Linia(bx, by - h, bx - strona * ra, by - h - 60 * sk, Math.Max(1f, 26 * sk), BraxPlayEkran.C(60, 64, 78));
                float lx = bx - strona * ra, ly = by - h - 30 * sk;
                e.Blask(lx, ly, Math.Max(6f, 700 * sk), BraxPlayEkran.C(255, 190, 110, 150));
                e.Elipsa(lx, ly, Math.Max(1.5f, 90 * sk), Math.Max(1f, 30 * sk), BraxPlayEkran.C(255, 236, 200));
                // its reflection on the wet road: a long warm streak down to the near side
                e.Blask(lx, by + 20 * sk, Math.Max(4f, 260 * sk), BraxPlayEkran.C(255, 170, 90, 70), .35f, 2.2f);
                for (int k = 0; k < 6; k++) { var sg = segi[(nr - k + segi.Length) % segi.Length]; sg.swiatlo = Math.Max(sg.swiatlo, 1f - k / 6f); }
                break;
            }
            case 2:                                                            // a building
            {
                var o = budynki[(int)s.parametr % budynki.Length]; float bw = 2300 * sk, bh = bw * o.h / o.w;
                float bx = s.sx1 + strona * (s.sw1 * 1.95f + bw * .5f);
                e.ObrazSkala(o, 0, 0, o.w, o.h, bx - bw * .5f, s.sy1 - bh, bw, bh, 1f);
                break;
            }
            case 3:                                                            // a neon sign on two posts
            {
                var o = neony[(int)s.parametr % neony.Length]; float nw = 2800 * sk, nh = nw * o.h / o.w;
                float bx = s.sx1 + strona * (s.sw1 * 1.45f + nw * .5f), top = s.sy1 - 2600 * sk;
                e.Linia(bx - nw * .3f, s.sy1, bx - nw * .3f, top + nh, Math.Max(1f, 30 * sk), BraxPlayEkran.C(40, 42, 52));
                e.Linia(bx + nw * .3f, s.sy1, bx + nw * .3f, top + nh, Math.Max(1f, 30 * sk), BraxPlayEkran.C(40, 42, 52));
                e.Blask(bx, top + nh * .5f, nw * .9f, BraxPlayEkran.Alfa(NeonBarwy[(int)s.parametr % NeonBarwy.Length], .3f), 1f, .5f);
                e.ObrazSkala(o, 0, 0, o.w, o.h, bx - nw * .5f, top, nw, nh);
                break;
            }
            case 4:                                                            // a palm
            {
                float bx = s.sx1 + strona * s.sw1 * 1.65f, by = s.sy1, h = 2600 * sk;
                for (int k = 0; k < 8; k++) { float t0 = k / 8f, t1 = (k + 1) / 8f; e.Konczyna(bx + (float)Math.Sin(t0 * 1.4f) * 220 * sk * strona, by - h * t0, Math.Max(.6f, (32 - 13 * t0) * sk), bx + (float)Math.Sin(t1 * 1.4f) * 220 * sk * strona, by - h * t1, Math.Max(.6f, (32 - 13 * t1) * sk), k % 2 == 0 ? BraxPlayEkran.C(58, 42, 32) : BraxPlayEkran.C(66, 48, 36)); }
                float tx = bx + (float)Math.Sin(1.4f) * 220 * sk * strona, ty = by - h;
                for (int k = 0; k < 7; k++)
                {
                    float a = -2.6f + k * .75f; float l = 900 * sk;
                    float ex = tx + (float)Math.Cos(a) * l, ey = ty + (float)Math.Sin(a) * l * .55f + l * .25f;
                    uint lc = k % 2 == 0 ? BraxPlayEkran.C(18, 64, 38) : BraxPlayEkran.C(24, 78, 46);
                    e.Konczyna(tx, ty, Math.Max(.7f, 40 * sk), (tx + ex) * .5f, (ty + ey) * .5f - l * .12f, Math.Max(.6f, 30 * sk), lc);
                    e.Konczyna((tx + ex) * .5f, (ty + ey) * .5f - l * .12f, Math.Max(.6f, 30 * sk), ex, ey, Math.Max(.4f, 6 * sk), lc);
                }
                break;
            }
            case 5:                                                            // the bridge's red tower over the road
            {
                float hw = s.sw1 * 1.35f, h = 7400 * sk, t = Math.Max(2f, 260 * sk);
                uint cz = BraxPlayEkran.C(190, 26, 34), czc = BraxPlayEkran.C(120, 14, 22);
                foreach (float st in new[] { -1f, 1f })
                {
                    float bx = s.sx1 + st * hw;
                    e.Czworokat(bx - t, s.sy1, bx + t, s.sy1, bx + t * .7f, s.sy1 - h, bx - t * .7f, s.sy1 - h, cz);
                    e.Prost(bx - t * .7f, s.sy1 - h, t * .5f, h, czc);
                    for (int k = 0; k < 5; k++) e.Blask(bx, s.sy1 - h * (.2f + k * .18f), Math.Max(3f, 140 * sk), BraxPlayEkran.C(255, 60, 60, 140));
                }
                foreach (float f in new[] { .38f, .72f, .97f }) e.Prost(s.sx1 - hw, s.sy1 - h * f, hw * 2, Math.Max(2f, 180 * sk), cz);
                e.Blask(s.sx1 - hw, s.sy1 - h - 10, Math.Max(4f, 220 * sk), BraxPlayEkran.C(255, 40, 40, 200));
                e.Blask(s.sx1 + hw, s.sy1 - h - 10, Math.Max(4f, 220 * sk), BraxPlayEkran.C(255, 40, 40, 200));
                break;
            }
            case 6:                                                            // the bridge's hangers up to the main cable
            {
                float t = s.parametr, k = (t - 14f) / 172f, h = (7400 - 6800 * (float)Math.Sin(k * Math.PI)) * sk;
                foreach (float st in new[] { -1f, 1f })
                {
                    float bx = s.sx1 + st * s.sw1 * 1.28f;
                    e.Linia(bx, s.sy1, bx, s.sy1 - h, Math.Max(1f, 12 * sk), BraxPlayEkran.C(170, 34, 40));
                    var nx = segi[(nr + 4) % segi.Length]; float h2 = (7400 - 6800 * (float)Math.Sin(((t + 4f - 14f) / 172f) * Math.PI)) * nx.skala * W * .5f;
                    if (nx.widoczny && nx.sy1 < s.sy1) e.Linia(bx, s.sy1 - h, nx.sx1 + st * nx.sw1 * 1.28f, nx.sy1 - h2, Math.Max(1.2f, 40 * sk), BraxPlayEkran.C(215, 38, 46), true);
                    e.Blask(bx, s.sy1 - 40 * sk, Math.Max(2f, 90 * sk), BraxPlayEkran.C(255, 80, 80, 120));
                }
                break;
            }
            case 7:                                                            // the START / META gantry with its lights
            {
                float hw = s.sw1 * 1.25f, h = 3600 * sk, t = Math.Max(2f, 120 * sk);
                e.Prost(s.sx1 - hw - t, s.sy1 - h, t * 2, h, BraxPlayEkran.C(70, 74, 88)); e.Prost(s.sx1 + hw - t, s.sy1 - h, t * 2, h, BraxPlayEkran.C(70, 74, 88));
                e.Prost(s.sx1 - hw - t, s.sy1 - h - 600 * sk, hw * 2 + t * 2, 600 * sk, BraxPlayEkran.C(16, 16, 22));
                var f = sys.F("bi44"); if (f != null) { float sc = Math.Min(3f, 380 * sk / 44f); f.Pisz(e, "BRAXHORN  START / META", s.sx1, s.sy1 - h - 560 * sk, BraxPlayEkran.C(255, 210, 70), sc, 0); }
                for (int k = 0; k < 5; k++)
                {
                    bool on = odliczanie > 0f ? k < 5 - (int)Math.Ceiling(odliczanie) : true;
                    uint c = odliczanie > 0f ? (on ? BraxPlayEkran.C(255, 40, 40) : BraxPlayEkran.C(60, 20, 20)) : BraxPlayEkran.C(60, 255, 90);
                    float lx = s.sx1 + (k - 2) * 260 * sk, ly = s.sy1 - h + 200 * sk;
                    e.Kolo(lx, ly, Math.Max(1.5f, 80 * sk), c); if (on) e.Blask(lx, ly, Math.Max(3f, 260 * sk), BraxPlayEkran.Alfa(c, .5f));
                }
                break;
            }
        }
        e.BezKlipu();
    }

    void RysujAuto(BraxPlayEkran e, Auto a, float ax, float ay, float aw, float klip, int nr)
    {
        if (aw < 1.5f) return;
        string klucz = a.rywal ? SpriteRywali[a.sprite % SpriteRywali.Length] : SpriteRuchu[a.sprite % SpriteRuchu.Length];
        var s = segi[nr]; float wzgl = (ax - BraxPlayEkran.W * .5f) / BraxPlayEkran.W;     // seen from a side: its turned picture
        int kat = !a.rywal ? 0 : wzgl < -.18f ? 10 : wzgl > .18f ? -10 : 0;
        var o = sys.O(klucz + "_" + (kat >= 0 ? "+" : "-") + Math.Abs(kat).ToString("00")) ?? sys.O(klucz + "_+00");
        e.Klip(0, 0, BraxPlayEkran.W, (int)Math.Ceiling(klip));
        float w = aw * 1.23f;                                                // (as wide as the player's car at its depth)
        if (o != null)
        {
            float h = w * o.h / o.w;
            e.Elipsa(ax, ay - h * .06f, w * .42f, Math.Max(1f, h * .06f), BraxPlayEkran.C(0, 0, 0, 120));
            e.ObrazSkala(o, 0, 0, o.w, o.h, ax - w * .5f, ay - h * .92f, w, h);
            float ly = ay - h * .42f;
            foreach (float st in new[] { -.3f, .3f }) e.Blask(ax + st * w, ly, Math.Max(3f, w * .12f), BraxPlayEkran.C(255, 30, 30, 140));
        }
        else
        {
            float h = w * .48f;
            e.Zaokr(ax - w * .45f, ay - h, w * .9f, h * .85f, w * .1f, a.rywal ? a.barwa : BraxPlayEkran.C(220, 200, 60));
            e.Zaokr(ax - w * .32f, ay - h * 1.25f, w * .64f, h * .45f, w * .1f, BraxPlayEkran.C(20, 22, 30));
            foreach (float st in new[] { -.33f, .33f }) e.Blask(ax + st * w, ay - h * .55f, Math.Max(3f, w * .1f), BraxPlayEkran.C(255, 30, 30, 160));
        }
        // a rival's name over it close by
        if (a.rywal && aw > 40f) { var f = sys.F("sb14"); if (f != null) f.PiszCien(e, a.imie, ax, ay - w * .62f, a.barwa, Math.Min(1.6f, aw / 70f), 0, 1.5f); }
        e.BezKlipu();
    }

    void RysujGracza(BraxPlayEkran e, int W, int H)
    {
        float dx = v / MaxV, bob = (float)Math.Sin(odbicie) * dx * 2f + (kurz > 0 ? Los(-2, 2) : 0f);
        float cw = 300f, cx = W * .5f, cy = H - 34f + bob;
        // its picture turned the way it steers (the pictures: +k its nose to the right of the screen, -k to the left), by
        // steps of 8 degrees, held a moment so it does not flicker between two (owner 05:58 "dziwnie skręca" - was mirrored)
        float celKat = Ogr(przechyl * 18f, -24f, 24f);
        if (Math.Abs(celKat - katWidok) > 6f) katWidok = (float)Math.Round(celKat / 8f) * 8f;
        int kat = (int)katWidok;
        var o = sys.O("gracz_" + (kat >= 0 ? "+" : "-") + Math.Abs(kat).ToString("00"));
        float ch = o != null ? cw * o.h / o.w : cw * .55f;
        e.Elipsa(cx, cy - 4, cw * .44f, 14, BraxPlayEkran.C(0, 0, 0, 150));
        // its lights on the wet road ahead and the reflection under it
        e.Blask(cx, cy - ch * .2f, cw * .7f, BraxPlayEkran.C(255, 40, 40, ham ? 90 : 40), 1f, .35f);
        if (o != null) e.ObrazSkala(o, 0, 0, o.w, o.h, cx - cw * .5f, cy - ch * .95f, cw, ch);
        else { e.Zaokr(cx - cw * .45f, cy - ch * .8f, cw * .9f, ch * .7f, 20, BraxPlayEkran.C(220, 170, 40)); }
        float ly = cy - ch * .43f;
        foreach (float st in new[] { -.31f, .31f })
        {
            e.Blask(cx + st * cw, ly, ham ? 46f : 26f, BraxPlayEkran.C(255, 30, 30, ham ? 230 : 150));
            if (nitroCzas > 0f) { float f = 30f + Los() * 25f; e.Blask(cx + st * cw * .35f, cy - ch * .2f, f * nitroCzas, BraxPlayEkran.C(120, 180, 255, 230)); e.Blask(cx + st * cw * .35f, cy - ch * .2f, f * .45f * nitroCzas, BraxPlayEkran.C(255, 255, 255, 230)); }
        }
        if (kurz > 0f) for (int i = 0; i < 8; i++) e.Kolo(cx + Los(-cw * .5f, cw * .5f), cy - Los(0, 30), Los(6, 18), BraxPlayEkran.C(90, 90, 100, (int)(60 * kurz)));
        if (uszkodzenie > 60f) for (int i = 0; i < 4; i++) e.Kolo(cx + Los(-40, 40), cy - ch * .9f - Los(0, 50), Los(8, 20), BraxPlayEkran.C(70, 70, 76, 70));
    }
    bool ham;
    float katWidok;

    void Deszcz(BraxPlayEkran e)
    {
        float dx = v / MaxV;
        for (int i = 0; i < deszczX.Length; i++)
        {
            deszczY[i] += (9f + dx * 10f) * deszczV[i]; deszczX[i] -= (1.5f + skret * 3f) * deszczV[i];
            if (deszczY[i] > BraxPlayEkran.H) { deszczY[i] = Los(-40, 0); deszczX[i] = Los(0, BraxPlayEkran.W + 60); }
            e.Linia(deszczX[i], deszczY[i], deszczX[i] + 1.5f + skret * 2f, deszczY[i] - 12f - dx * 10f, 1.1f, BraxPlayEkran.C(170, 190, 230, 70));
        }
    }

    void Hud(BraxPlayEkran e, int W, int H)
    {
        var fb = sys.F("bi110"); var fs = sys.F("bi44"); var f = sys.F("sb22"); var fm = sys.F("sb18"); var fx = sys.F("bi28");
        uint czer = BraxPlayEkran.C(255, 50, 50), bial = 0xFFFFFFFFu, szary = BraxPlayEkran.C(170, 178, 196);
        // the place
        e.GradientH(0, 0, 330, 150, BraxPlayEkran.C(0, 0, 0, 170), BraxPlayEkran.C(0, 0, 0, 0));
        if (fb != null) fb.PiszCien(e, pozycja.ToString(), 22, -4, pozycja == 1 ? BraxPlayEkran.C(255, 210, 70) : bial, 1f, -1, 3f);
        if (fs != null) fs.Pisz(e, "/6", 90, 46, szary);
        if (fm != null) fm.Pisz(e, "POZYCJA", 26, 104, szary);
        if (f != null) { f.Pisz(e, "OKRĄŻENIE " + Math.Min(okrazenie, Okrazenia) + " / " + Okrazenia, 140, 14, bial); f.Pisz(e, Czas(odliczanie > 0f ? 0f : czas - okrStart), 140, 40, BraxPlayEkran.C(120, 220, 255)); }
        if (fm != null && najlepszeOkr > 0f) fm.Pisz(e, "NAJLEPSZE " + Czas(najlepszeOkr), 140, 68, szary);
        // the minimap (right top)
        Mapa(e, W - 150, 14, 136, 120);
        // the speed and the nitro (right bottom)
        float kmh = v / MaxV * 300f;
        e.GradientH(W - 330, H - 140, 330, 140, BraxPlayEkran.C(0, 0, 0, 0), BraxPlayEkran.C(0, 0, 0, 170));
        float gx = W - 108, gy = H - 58;
        for (int i = 0; i <= 28; i++)
        {
            float a = (float)Math.PI * (.8f + i / 28f * 1.4f), r0 = 74, r1 = i % 4 == 0 ? 60 : 66;
            bool lit = i / 28f <= kmh / 360f;
            e.Linia(gx + (float)Math.Cos(a) * r0, gy + (float)Math.Sin(a) * r0, gx + (float)Math.Cos(a) * r1, gy + (float)Math.Sin(a) * r1, 2.4f, lit ? (i > 22 ? czer : BraxPlayEkran.C(255, 210, 70)) : BraxPlayEkran.C(70, 74, 88));
        }
        if (fs != null) fs.PiszCien(e, ((int)kmh).ToString(), gx, gy - 34, bial, 1f, 0, 2f);
        if (fm != null) fm.Pisz(e, "KM/H", gx, gy + 12, szary, 1f, 0);
        // nitro bar
        e.Zaokr(W - 330, H - 34, 190, 14, 6, BraxPlayEkran.C(30, 34, 46, 220));
        e.Zaokr(W - 330, H - 34, 190 * nitro / 100f, 14, 6, nitroCzas > 0f ? BraxPlayEkran.C(255, 255, 255) : BraxPlayEkran.C(60, 170, 255));
        if (nitro >= 99f) e.Poswiata(W - 330, H - 34, 190, 14, 6, 8, BraxPlayEkran.C(60, 170, 255, 120));
        if (fm != null) fm.Pisz(e, "NITRO  X", W - 330, H - 58, BraxPlayEkran.C(120, 200, 255));
        // the body's damage (left bottom)
        e.GradientH(0, H - 70, 260, 70, BraxPlayEkran.C(0, 0, 0, 160), BraxPlayEkran.C(0, 0, 0, 0));
        if (fm != null) fm.Pisz(e, "KAROSERIA", 22, H - 58, szary);
        e.Zaokr(22, H - 34, 170, 12, 5, BraxPlayEkran.C(30, 34, 46, 220));
        e.Zaokr(22, H - 34, 170 * (1f - uszkodzenie / 100f), 12, 5, uszkodzenie > 60f ? czer : BraxPlayEkran.C(90, 230, 110));
        // the countdown and the messages
        if (odliczanie > 0f && odliczanie < 3.2f && fb != null)
        {
            int n = (int)Math.Ceiling(odliczanie); float k = odliczanie - (n - 1);
            fb.PiszCien(e, n.ToString(), W * .5f, 150 - (1 - k) * 10, BraxPlayEkran.C(255, 210, 70, (int)(255 * Math.Min(1f, k * 1.5f))), 1.3f + (1 - k) * .3f, 0, 4f);
        }
        if (czas < komunikatDo && fs != null)
        {
            float a = Math.Min(1f, (komunikatDo - czas) * 2f);
            fs.PiszCien(e, komunikat, W * .5f, 170, BraxPlayEkran.C(255, 255, 255, (int)(255 * a)), komunikat.Length < 8 ? 1.6f : 1f, 0, 3f);
        }
        if (Math.Abs(x) > 1.05f && fm != null && odliczanie <= 0f && !meta) fm.PiszCien(e, "WRÓĆ NA DROGĘ", W * .5f, 236, czer, 1.2f, 0);
    }

    void Mapa(BraxPlayEkran e, float x0, float y0, float w, float h)
    {
        e.Zaokr(x0 - 6, y0 - 6, w + 12, h + 12, 10, BraxPlayEkran.C(0, 0, 0, 140));
        float mnx = float.MaxValue, mxx = float.MinValue, mny = float.MaxValue, mxy = float.MinValue;
        foreach (var s in segi) { mnx = Math.Min(mnx, s.mapaX); mxx = Math.Max(mxx, s.mapaX); mny = Math.Min(mny, s.mapaY); mxy = Math.Max(mxy, s.mapaY); }
        float sk = Math.Min(w / (mxx - mnx + 1e-3f), h / (mxy - mny + 1e-3f));
        float ox_ = x0 + (w - (mxx - mnx) * sk) * .5f, oy_ = y0 + (h - (mxy - mny) * sk) * .5f;
        for (int i = 0; i < segi.Length; i += 4)
        {
            var a = segi[i]; var b = segi[(i + 4) % segi.Length];
            e.Linia(ox_ + (a.mapaX - mnx) * sk, oy_ + (a.mapaY - mny) * sk, ox_ + (b.mapaX - mnx) * sk, oy_ + (b.mapaY - mny) * sk, 3f, a.sceneria == 1 ? BraxPlayEkran.C(220, 40, 46) : BraxPlayEkran.C(150, 158, 176));
        }
        foreach (var a in auta)
        {
            if (!a.rywal) continue; var s = segi[SegNr(a.z)];
            e.Kolo(ox_ + (s.mapaX - mnx) * sk, oy_ + (s.mapaY - mny) * sk, 3.2f, a.barwa);
        }
        var g = segi[SegNr(z + Glebia * KameraH)];
        e.Kolo(ox_ + (g.mapaX - mnx) * sk, oy_ + (g.mapaY - mny) * sk, 4.6f, BraxPlayEkran.C(255, 210, 70)); e.Kolo(ox_ + (g.mapaX - mnx) * sk, oy_ + (g.mapaY - mny) * sk, 2f, 0xFF000000u);
    }
}
