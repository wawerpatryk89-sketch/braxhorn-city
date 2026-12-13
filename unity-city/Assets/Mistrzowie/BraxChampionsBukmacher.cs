using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Dz = BraxChampionsKasynoDzwieki;
using U = BraxChampionsStanowisko.Ui;

// MIASTO MISTRZÓW — BUKMACHER BRAXHORN BET (właściciel 5.12: „bukmacherkę dokończ”, „zakłady bez zawodników — stworzyć
// system”, „wszystko dosłownie jak w normalnym życiu”, „jak to robią duże gry”). Zakłady na gale BRAXHORN (BraxChampionsGala:
// piątek i niedziela 20:00, transmisja w telewizorach, na ekranach BET i w kinie — BraxChampionsGalaTransmisja):
//  - przy kasie BET AKCJA otwiera terminal (sposób kasyna, BraxChampionsStanowisko): karta pięciu walk najbliższej gali
//    z kursami (zwycięzca; po dotknięciu SPOSÓB — zwycięstwo przez KO/TKO, poddanie albo decyzję), jeden typ na walkę;
//  - KUPON: jeden typ = pojedynczy, kilka = AKO (wszystkie muszą wejść, kursy się mnożą); stawka 10 zł – 50 000 zł z portfela;
//    jak u polskich bukmacherów: 12 % podatku od stawki (gra 88 %), od wygranej ponad 2 280 zł 10 % podatku, najwyżej
//    1 000 000 zł wygranej na kupon; zakłady przyjmowane do startu gali;
//  - po gali AKCJA przy kasie SPRAWDŹ KUPONY: wygrane do portfela (BraxPortfel), przegrane znikają; MOJE KUPONY w terminalu;
//  - ekrany BET pokazują galę na żywo (rejestrowane tu do transmisji).
public sealed class BraxChampionsBukmacher : MonoBehaviour, IBraxInterakcja, IBraxStanowisko, IBraxStanowiskoGotowka
{
    public Transform[] kasy = new Transform[0];      // where the customer stands at each till (the generator)
    public Renderer[] ekrany = new Renderer[0];      // the BET's screens (the gala live on them)
    public const float PodatekStawki = .12f, PodatekWygranej = .10f; public const long ProgPodatku = 2280, MaxWygrana = 1000000;
    public static readonly int[] Stawki = { 10, 20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000, 50000 };
    const string Klucz = "braxhorn_bet_kupony";
    static readonly string[] DniTygodnia = { "NIEDZIELA", "PONIEDZIAŁEK", "WTOREK", "ŚRODA", "CZWARTEK", "PIĄTEK", "SOBOTA" };

    sealed class Kupon { public int gala; public long stawka; public float kurs; public List<(int walka, int typ)> typy = new List<(int, int)>(); }
    readonly Dictionary<int, int> wybrane = new Dictionary<int, int>();     // fight -> type on the coupon being made
    int stawka = 3, rozwinieta = -1, gala; bool mojeKupony;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        poziom = 0f; trybuny = 0f; faza = -1; wSali = false;
        Dz.Tlo(transform, Dz.P.SalonBet, 0f);
        Dz.Tlo(transform, Dz.P.Trybuny, 0f);
    }

    // Ground floor T09 in the local coordinates of Bet(), including its own door.
    float poziom, trybuny, sprawdzOd;
    bool wSali;
    int faza = -1;
    void Update()
    {
        if (Time.unscaledTime >= sprawdzOd)
        {
            sprawdzOd = Time.unscaledTime + .15f;
            var gracz = BraxChampionsGry.Gracz;
            wSali = false;
            if (gracz && !gracz.Martwy)
            {
                var p = transform.InverseTransformPoint(gracz.transform.position);
                wSali = p.y > -.5f && p.y < 3f && p.x >= -18.8f && p.x <= -7.3f && p.z >= -19.9f && p.z <= 15f;
            }
            if (!wSali) faza = -1;
        }
        if (!wSali && poziom <= 0f && trybuny <= 0f) return;
        bool terminal = BraxChampionsStanowisko.Aktywne;
        int stan = BraxChampionsGalaTransmisja.Trwa;
        var karta = BraxChampionsGalaTransmisja.Karta;
        bool live = wSali && stan == 1 && karta != null && ekrany.Length > 0;
        float sila = 0f;
        if (live)
        {
            BraxChampionsGala.Chwila(karta, (float)(DateTime.Now - karta.start).TotalSeconds,
                out int walka, out int runda, out float sek, out bool przerwa);
            bool walcza = walka >= 0 && walka < BraxChampionsGala.Walk && !przerwa && runda > 0;
            int teraz = walcza ? 10 * walka + runda : 0;
            // No false opening bell for a spectator arriving halfway through a round.
            if (faza != teraz && (faza > 0 || (walcza && sek < .55f)))
                Dz.Ekran(Dz.D.Gong, terminal ? .31f : .63f, walcza ? 1f : .94f);
            faza = teraz;
            sila = walcza ? .36f : .18f;
        }
        else
        {
            if (wSali && stan == 2 && faza > 0) Dz.Ekran(Dz.D.Gong, terminal ? .31f : .63f, .94f);
            faza = -1;
        }
        float krok = Time.unscaledDeltaTime * .65f;
        poziom = Mathf.MoveTowards(poziom, !wSali ? 0f : live || terminal ? .11f : .24f, krok);
        trybuny = Mathf.MoveTowards(trybuny, terminal ? sila * .5f : sila, krok);
        Dz.Tlo(transform, Dz.P.SalonBet, poziom);
        Dz.Tlo(transform, Dz.P.Trybuny, trybuny);
    }

    void Start() { if (ekrany.Length > 0) BraxChampionsGalaTransmisja.Ekrany(ekrany); }

    // ---------------- the coupons kept on the phone ----------------
    static List<Kupon> Czytaj()
    {
        var l = new List<Kupon>();
        foreach (var w in PlayerPrefs.GetString(Klucz, "").Split('\n'))
        {
            var p = w.Split('|'); if (p.Length < 4) continue;
            var k = new Kupon();
            if (!int.TryParse(p[0], out k.gala) || !long.TryParse(p[1], out k.stawka) || !float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out k.kurs)) continue;
            foreach (var t in p[3].Split(','))
            {
                var q = t.Split(':');
                if (q.Length == 2 && int.TryParse(q[0], out int wa) && int.TryParse(q[1], out int ty)) k.typy.Add((wa, ty));
            }
            if (k.typy.Count > 0) l.Add(k);
        }
        return l;
    }
    static void Zapisz(List<Kupon> l)
    {
        var w = new List<string>();
        foreach (var k in l)
        {
            var t = new List<string>(); foreach (var (wa, ty) in k.typy) t.Add(wa + ":" + ty);
            w.Add(k.gala + "|" + k.stawka + "|" + k.kurs.ToString("0.000", CultureInfo.InvariantCulture) + "|" + string.Join(",", t));
        }
        PlayerPrefs.SetString(Klucz, string.Join("\n", w)); PlayerPrefs.Save();
    }

    /// <summary>The payout of a winning coupon, as a Polish bookmaker pays it: 88 % of the stake plays, 10 % tax over 2 280 zł,
    /// at most 1 000 000 zł.</summary>
    public static long Wyplata(long stawka, float kurs)
    {
        double w = stawka * (1.0 - PodatekStawki) * kurs;
        if (w > ProgPodatku) w *= 1.0 - PodatekWygranej;
        return Math.Min(MaxWygrana, (long)Math.Floor(w));
    }
    static bool Rozstrzygniety(Kupon k, DateTime now) => BraxChampionsGala.Rozstrzygnieta(k.gala, now);
    static bool Wygrany(Kupon k)
    {
        var karta = BraxChampionsGala.KartaGali(k.gala);
        foreach (var (wa, ty) in k.typy) if (wa < 0 || wa >= BraxChampionsGala.Walk || !BraxChampionsGala.Trafiony(karta.walki[wa], ty)) return false;
        return true;
    }

    // ---------------- AKCJA at a till ----------------
    int Kasa(Vector3 p)
    {
        int best = -1; float bd = float.MaxValue;
        for (int i = 0; i < kasy.Length; i++)
        {
            var k = kasy[i]; if (!k) continue; float s = Mathf.Max(.01f, k.lossyScale.x); var d = p - k.position;
            if (Mathf.Abs(d.y) > 1.6f * s) continue; d.y = 0f;
            float m = d.magnitude; if (m < 1.3f * s && m < bd) { bd = m; best = i; }
        }
        return best;
    }
    public string Kontekst(Vector3 p)
    {
        if (BraxChampionsStanowisko.Aktywne || Kasa(p) < 0) return "";
        var now = DateTime.Now; int n = 0; foreach (var k in Czytaj()) if (Rozstrzygniety(k, now)) n++;
        if (n > 0) return "BRAXHORN BET · SPRAWDŹ KUPONY (" + n + ")";
        var karta = BraxChampionsGala.DoZakladow(now);
        return "BRAXHORN BET · ZAKŁADY · GALA " + karta.start.ToString("dd.MM HH:mm");
    }
    public bool Wykonaj(Vector3 p)
    {
        int i = Kasa(p); if (i < 0 || BraxChampionsStanowisko.Aktywne) return false;
        if (Rozlicz()) return true;
        mojeKupony = false; rozwinieta = -1;
        BraxChampionsStanowisko.Wejdz(this, i);
        if (BraxChampionsStanowisko.Gra(this, i)) Dz.Ekran(Dz.D.Terminal, .7f);
        return true;
    }

    // the settled coupons: the winners paid into the wallet, all of them off the list
    bool Rozlicz()
    {
        var now = DateTime.Now; var l = Czytaj(); var zostaja = new List<Kupon>(); long suma = 0; int wygrane = 0, przegrane = 0;
        foreach (var k in l)
        {
            if (!Rozstrzygniety(k, now)) { zostaja.Add(k); continue; }
            if (Wygrany(k)) { long w = Wyplata(k.stawka, k.kurs); suma += w; wygrane++; } else przegrane++;
        }
        if (wygrane + przegrane == 0) return false;
        Zapisz(zostaja);
        Dz.Ekran(Dz.D.Skan, .69f);
        Dz.Ekran(suma > 0 ? Dz.D.Zetony : Dz.D.Typ, .72f, suma > 0 ? 1f : .64f);
        if (suma > 0) BraxPortfel.Wplac(suma, "BRAXHORN BET · wygrane kupony (" + wygrane + ")");
        BraxChampionsGry.Pokaz(suma > 0 ? "WYGRANA! " + wygrane + " KUPON(Y) · " + BraxPortfel.Kwota(suma) : "KUPONY PRZEGRANE (" + przegrane + ") · NASTĘPNYM RAZEM", 3.5f);
        Debug.Log("BRAXHORN_BET rozliczenie wygrane=" + wygrane + " przegrane=" + przegrane + " wypłata=" + suma);
        return true;
    }

    // ---------------- the terminal (BraxChampionsStanowisko) ----------------
    public string Tytul(int i) => "BRAXHORN BET · KASA " + (i + 1) + " · GALA " + BraxChampionsGala.DoZakladow(DateTime.Now).start.ToString("dd.MM HH:mm");

    // from the till toward the screens (the gala live on them, the terminal over the picture)
    public void Kadr(int i, Camera kamera, out Vector3 oko, out Quaternion obrot)
    {
        var k = i >= 0 && i < kasy.Length ? kasy[i] : null;
        if (!k) { oko = kamera ? kamera.transform.position : transform.position; obrot = kamera ? kamera.transform.rotation : Quaternion.identity; return; }
        float s = Mathf.Max(.01f, k.lossyScale.x);
        oko = k.position + Vector3.up * 1.65f * s;
        Vector3 cel = Vector3.zero; int n = 0; foreach (var r in ekrany) if (r) { cel += r.bounds.center; n++; }
        if (n == 0) cel = oko + k.forward;
        else cel /= n;
        var d = cel - oko; if (d.sqrMagnitude < 1e-4f) d = k.forward;
        obrot = Quaternion.LookRotation(d, Vector3.up);
    }

    public void Wstal(int i) { rozwinieta = -1; mojeKupony = false; }

    public void Panel(int i, U ui)
    {
        var now = DateTime.Now; var karta = BraxChampionsGala.DoZakladow(now);
        if (karta.id != gala) { gala = karta.id; wybrane.Clear(); rozwinieta = -1; }
        float s = ui.s, p = ui.m;
        var obszar = new Rect(ui.ekran.x + s * .04f, ui.gora.yMax + s * .02f, ui.ekran.width - s * .08f, ui.dol.y - ui.gora.yMax - s * .04f);
        BraxGui.Zaokraglony(obszar, s * .02f, new Color(.02f, .03f, .025f, .90f));
        BraxGui.ObrysZaokraglony(obszar, s * .02f, new Color(.25f, .9f, .45f, .6f));
        if (mojeKupony) MojeKupony(ui, obszar, now);
        else if (rozwinieta >= 0) Sposob(ui, obszar, karta.walki[rozwinieta]);
        else Karta(ui, obszar, karta);
        // the bottom panel: the coupon, the stake, POSTAW, MOJE KUPONY
        var dol = ui.dol; float h = dol.height - 2f * p, y = dol.y + p;
        var kuponR = new Rect(dol.x + p, y, dol.width * .30f, h);
        var stawkaR = new Rect(kuponR.xMax + p, y, dol.width * .28f, h);
        var postawR = new Rect(stawkaR.xMax + p, y, dol.width * .20f, h);
        var mojeR = new Rect(postawR.xMax + p, y, dol.xMax - p - postawR.xMax - p, h);
        float kurs = Kurs(karta);
        long st = Stawki[Mathf.Clamp(stawka, 0, Stawki.Length - 1)];
        ui.Pole(kuponR, wybrane.Count == 0 ? "KUPON PUSTY" : wybrane.Count == 1 ? "POJEDYNCZY · KURS " + kurs.ToString("0.00") : "AKO " + wybrane.Count + " TYPY · KURS " + kurs.ToString("0.00"),
            wybrane.Count == 0 ? "WYBIERZ KURS" : "WYGRANA " + BraxPortfel.Kwota(Wyplata(st, kurs)), U.Zloto);
        int poprzednia = stawka;
        stawka = ui.Stawka(stawkaR, Stawki, stawka, true);
        if (stawka != poprzednia) Dz.Ekran(Dz.D.Typ, .52f, stawka > poprzednia ? 1.25f : .76f);
        bool moze = wybrane.Count > 0 && now < karta.start && BraxPortfel.Stac(st);
        if (ui.Przycisk(postawR, "POSTAW", U.Zielen, U.Krem, moze, true)) Postaw(karta, st, kurs);
        if (ui.Przycisk(mojeR, mojeKupony ? "KARTA WALK" : "MOJE KUPONY", U.Granat, U.Krem)) { mojeKupony = !mojeKupony; rozwinieta = -1; }
    }

    float Kurs(BraxChampionsGala.Karta karta)
    {
        float k = 1f; foreach (var kv in wybrane) k *= BraxChampionsGala.Kurs(karta.walki[kv.Key], kv.Value);
        return wybrane.Count == 0 ? 0f : Mathf.Round(k * 100f) / 100f;
    }

    void Postaw(BraxChampionsGala.Karta karta, long st, float kurs)
    {
        if (!BraxPortfel.Zaplac(st, "BRAXHORN BET · kupon " + (wybrane.Count == 1 ? "pojedynczy" : "AKO " + wybrane.Count) + " · kurs " + kurs.ToString("0.00")))
        { Dz.Ekran(Dz.D.Blad, .5f); BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3f); return; }
        var k = new Kupon { gala = karta.id, stawka = st, kurs = kurs };
        foreach (var kv in wybrane) k.typy.Add((kv.Key, kv.Value));
        var l = Czytaj(); l.Add(k); Zapisz(l);
        Dz.Ekran(Dz.D.DrukBet, .88f);
        BraxChampionsGry.Pokaz("KUPON PRZYJĘTY · " + BraxPortfel.Kwota(st) + " · KURS " + kurs.ToString("0.00") + " · MOŻLIWA WYGRANA " + BraxPortfel.Kwota(Wyplata(st, kurs)), 3.5f);
        Debug.Log("BRAXHORN_BET kupon gala=" + karta.id + " stawka=" + st + " kurs=" + kurs + " typy=" + k.typy.Count);
        wybrane.Clear();
    }

    // the card of the next gala: a row a fight, the two winners' odds, SPOSÓB opens the methods
    void Karta(U ui, Rect o, BraxChampionsGala.Karta karta)
    {
        float s = ui.s, rowH = (o.height - s * .08f) / BraxChampionsGala.Walk;
        bool otwarte = DateTime.Now < karta.start;
        ui.Tekst(new Rect(o.x, o.y + s * .005f, o.width, s * .05f), "GALA BRAXHORN · " + DniTygodnia[(int)karta.start.DayOfWeek] + " " + karta.start.ToString("dd.MM HH:mm", CultureInfo.InvariantCulture) +
            (otwarte ? " · ZAKŁADY DO STARTU" : " · ZAKŁADY ZAMKNIĘTE"), .024f, U.Zloto);
        for (int r = 0; r < BraxChampionsGala.Walk; r++)
        {
            int nr = BraxChampionsGala.Walk - 1 - r; var w = karta.walki[nr];
            var wiersz = new Rect(o.x + s * .02f, o.y + s * .06f + r * rowH, o.width - s * .04f, rowH - s * .01f);
            BraxGui.Zaokraglony(wiersz, s * .012f, nr == BraxChampionsGala.Walk - 1 ? new Color(.20f, .05f, .07f, .85f) : new Color(1f, 1f, 1f, .05f));
            var opis = new Rect(wiersz.x + s * .02f, wiersz.y, wiersz.width * .30f, wiersz.height);
            ui.Tekst(new Rect(opis.x, opis.y, opis.width, opis.height * .5f), (w.Wieczoru ? "WALKA WIECZORU" : "WALKA " + (nr + 1)) + " · " + BraxChampionsGala.Kategorie[w.kategoria] + " · " + w.rundy + " R.", .016f, U.Przygasly, TextAnchor.MiddleLeft);
            ui.Tekst(new Rect(opis.x, opis.y + opis.height * .45f, opis.width, opis.height * .5f), w.a.Krotko + " " + w.a.Bilans + "  VS  " + w.b.Krotko + " " + w.b.Bilans, .018f, U.Krem, TextAnchor.MiddleLeft);
            float bw = wiersz.width * .22f;
            var aR = new Rect(opis.xMax + s * .01f, wiersz.y + rowH * .12f, bw, wiersz.height - rowH * .24f);
            var bR = new Rect(aR.xMax + s * .015f, aR.y, bw, aR.height);
            var sR = new Rect(bR.xMax + s * .015f, aR.y, wiersz.xMax - bR.xMax - s * .03f, aR.height);
            Typ(ui, aR, w, 0, w.a.Krotko + " " + BraxChampionsGala.Kurs(w, 0).ToString("0.00"), otwarte);
            Typ(ui, bR, w, 1, w.b.Krotko + " " + BraxChampionsGala.Kurs(w, 1).ToString("0.00"), otwarte);
            if (ui.Przycisk(sR, wybrane.TryGetValue(nr, out int t) && t >= 2 ? "SPOSÓB ✓" : "SPOSÓB ▸", U.Szary, U.Krem, otwarte)) rozwinieta = nr;
        }
    }

    // one fight's every type: the winners and the six ways to win
    void Sposob(U ui, Rect o, BraxChampionsGala.Walka w)
    {
        float s = ui.s; bool otwarte = DateTime.Now < BraxChampionsGala.KartaGali(gala).start;
        ui.Tekst(new Rect(o.x, o.y + s * .005f, o.width, s * .05f), (w.Wieczoru ? "WALKA WIECZORU · " : "WALKA " + (w.nr + 1) + " · ") + w.a.Nazwa + " VS " + w.b.Nazwa, .019f, U.Zloto);
        ui.Tekst(new Rect(o.x, o.y + s * .055f, o.width, s * .04f), w.a.Krotko + ": " + BraxChampionsGala.Style[w.a.styl] + ", " + w.a.wiek + " LAT, BILANS " + w.a.Bilans +
            "   ·   " + w.b.Krotko + ": " + BraxChampionsGala.Style[w.b.styl] + ", " + w.b.wiek + " LAT, BILANS " + w.b.Bilans, .015f, U.Przygasly);
        float bw = (o.width - s * .10f) / 4f, bh = (o.height - s * .2f) / 2f;
        for (int typ = 0; typ < BraxChampionsGala.Typow; typ++)
        {
            int kol = typ % 4, rz = typ / 4;
            var r = new Rect(o.x + s * .02f + kol * (bw + s * .02f), o.y + s * .11f + rz * (bh + s * .02f), bw, bh);
            Typ(ui, r, w, typ, BraxChampionsGala.NazwaTypu(w, typ) + "\n" + BraxChampionsGala.Kurs(w, typ).ToString("0.00"), otwarte);
        }
        var wroc = new Rect(o.xMax - s * .22f, o.yMax - s * .075f, s * .2f, s * .065f);
        if (ui.Przycisk(wroc, "WRÓĆ", U.Granat, U.Krem)) rozwinieta = -1;
    }

    // an odds button: tapped = this type on the coupon for its fight (again = off)
    void Typ(U ui, Rect r, BraxChampionsGala.Walka w, int typ, string napis, bool otwarte)
    {
        bool wybrany = wybrane.TryGetValue(w.nr, out int t) && t == typ;
        if (ui.Przycisk(r, napis, wybrany ? U.Zielen : U.Szary, U.Krem, otwarte, wybrany))
        {
            if (wybrany) wybrane.Remove(w.nr); else wybrane[w.nr] = typ;
            Dz.Ekran(Dz.D.Typ, .65f, wybrany ? .68f : 1f);
        }
    }

    void MojeKupony(U ui, Rect o, DateTime now)
    {
        float s = ui.s; var l = Czytaj();
        ui.Tekst(new Rect(o.x, o.y + s * .005f, o.width, s * .05f), "MOJE KUPONY (" + l.Count + ")" + (l.Count == 0 ? " · BRAK" : ""), .024f, U.Zloto);
        float rowH = s * .062f; int max = Mathf.Max(1, Mathf.FloorToInt((o.height - s * .07f) / rowH));
        for (int i = 0; i < l.Count && i < max; i++)
        {
            var k = l[l.Count - 1 - i];
            var karta = BraxChampionsGala.KartaGali(k.gala);
            bool roz = Rozstrzygniety(k, now), win = roz && Wygrany(k);
            string typy = ""; foreach (var (wa, ty) in k.typy) typy += (typy.Length > 0 ? " + " : "") + BraxChampionsGala.NazwaTypu(karta.walki[wa], ty);
            string stan = !roz ? "W GRZE" : win ? "WYGRANY · " + BraxPortfel.Kwota(Wyplata(k.stawka, k.kurs)) + " (ODBIERZ PRZY KASIE)" : "PRZEGRANY";
            var r = new Rect(o.x + s * .02f, o.y + s * .065f + i * rowH, o.width - s * .04f, rowH - s * .008f);
            BraxGui.Zaokraglony(r, s * .01f, new Color(1f, 1f, 1f, .05f));
            ui.Tekst(r, karta.start.ToString("dd.MM") + " · " + BraxPortfel.Kwota(k.stawka) + " · KURS " + k.kurs.ToString("0.00") + " · " + typy + " · " + stan, .0145f,
                !roz ? U.Krem : win ? U.Zloto : U.Przygasly, TextAnchor.MiddleLeft);
        }
    }
}
