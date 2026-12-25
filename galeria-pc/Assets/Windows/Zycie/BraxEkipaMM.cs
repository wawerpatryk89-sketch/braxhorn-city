#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;

// ROZMOWY Z MIESZKAŃCAMI, ZACZEPKI, EKIPA I USTAWKI (właściciel 22.12: „ustawka tylko jak będziesz mieć swoją ekipę, minimum trzy osoby, które do siebie przekonasz”).
// Podchodzisz, E = rozmowa, wybór 1–4 (na padzie krzyżak i A). Każdego zadymiarza przekonuje co innego: jednego wygrana bójka, drugiego sparing, trzeciego
// piwo, czwartego dwie rozmowy w różne dni. Ustawki są tylko w lesie na polanie, pod wiaduktem i na dachu.
public sealed class BraxWyborMM
{
    public string tytul = "", tekst = ""; public Texture2D portret; public readonly List<(string napis, Action co)> opcje = new List<(string, Action)>(); public Transform kto; public float odl = 5.5f, czasDo; public Action zamkniete; public int zazn;
    public static BraxWyborMM Otwarty { get; private set; }
    public BraxWyborMM Dodaj(string n, Action a) { opcje.Add((n, a)); return this; }
    public void Pokaz(float sekundy = 0f) { Otwarty = this; czasDo = sekundy > 0f ? Time.time + sekundy : 0f; zazn = 0; if (BraxChampionsGry.Gracz) BraxChampionsGry.Gracz.MoveInput("0,0"); }
    public static void Zamknij() { var o = Otwarty; Otwarty = null; o?.zamkniete?.Invoke(); }
    void Wybierz(int i) { if (i < 0 || i >= opcje.Count) return; var a = opcje[i].co; Otwarty = null; a?.Invoke(); }
    /// <summary>klawisze panelu; true = zjadł wejście tej klatki</summary>
    public static bool Klawisze()
    {
        var o = Otwarty; if (o == null) return false; var g = BraxChampionsGry.Gracz; if (!g || o.kto && Vector3.Distance(o.kto.position, g.transform.position) > o.odl * 1.294f || o.czasDo > 0f && Time.time > o.czasDo) { Zamknij(); return false; }
        for (int i = 0; i < o.opcje.Count; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) { o.Wybierz(i); return true; }
        if (Input.GetKeyDown(KeyCode.DownArrow) || BraxPad.Wcisnal(BraxPad.P.Dol)) o.zazn = (o.zazn + 1) % o.opcje.Count; if (Input.GetKeyDown(KeyCode.UpArrow) || BraxPad.Wcisnal(BraxPad.P.Gora)) o.zazn = (o.zazn + o.opcje.Count - 1) % o.opcje.Count;
        if (Input.GetKeyDown(KeyCode.Return) || BraxPad.Wcisnal(BraxPad.P.A)) { o.Wybierz(o.zazn); return true; } if (Input.GetKeyDown(KeyCode.Escape) || BraxPad.Wcisnal(BraxPad.P.B)) { Zamknij(); return true; }
        return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F);
    }
    static GUIStyle sT, sO, sN; static int roz;
    public static void Rysuj()
    {
        var o = Otwarty; if (o == null || Event.current.type != EventType.Repaint) return; float H = Screen.height, W = Screen.width, u = H / 1080f; if (roz != (int)H) { roz = (int)H; sT = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(34 * u), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft }; sT.normal.textColor = Color.white; sO = new GUIStyle(sT) { fontSize = Mathf.RoundToInt(25 * u), fontStyle = FontStyle.Normal, wordWrap = true, alignment = TextAnchor.UpperLeft }; sN = new GUIStyle(sT) { fontSize = Mathf.RoundToInt(26 * u) }; }
        float w = 760 * u, op = 58 * u, tk = string.IsNullOrEmpty(o.tekst) ? 0f : sO.CalcHeight(new GUIContent(o.tekst), w - 60 * u) + 14 * u, h = 84 * u + tk + op * o.opcje.Count + 22 * u; var r = new Rect(W * .5f - w * .5f, H - h - 120 * u, w, h);
        BraxGui.Zaokraglony(r, 22 * u, new Color(.02f, .035f, .025f, .90f)); BraxGui.ObrysZaokraglony(r, 22 * u, new Color(BraxGui.Akcent.r, BraxGui.Akcent.g, BraxGui.Akcent.b, .65f)); GUI.Label(new Rect(r.x + 30 * u, r.y + 18 * u, w - 60 * u, 54 * u), o.tytul, sT); if (tk > 0f) GUI.Label(new Rect(r.x + 30 * u, r.y + 76 * u, w - 60 * u, tk), o.tekst, sO);
        for (int i = 0; i < o.opcje.Count; i++)
        {
            var q = new Rect(r.x + 24 * u, r.y + 80 * u + tk + op * i, w - 48 * u, op - 8 * u); bool z = i == o.zazn && BraxPC.Pad; BraxGui.Zaokraglony(q, 12 * u, z ? new Color(BraxGui.Akcent.r, BraxGui.Akcent.g, BraxGui.Akcent.b, .35f) : new Color(1f, 1f, 1f, .07f));
            var k = new Rect(q.x + 9 * u, q.y + 8 * u, 34 * u, 34 * u); if (!BraxPC.Pad) { BraxGui.Zaokraglony(k, 8 * u, BraxGui.Biel); BraxGui.Napis(k, (i + 1).ToString(), BraxGui.Styl(Mathf.RoundToInt(23 * u), true, TextAnchor.MiddleCenter), new Color(.05f, .07f, .05f, 1f), false); } GUI.Label(new Rect(k.xMax + 16 * u, q.y, q.width - 70 * u, q.height), o.opcje[i].napis, sN);
        }
    }
}

public sealed class BraxEkipaMM : MonoBehaviour, IBraxInterakcja
{
    public static BraxEkipaMM Jest { get; private set; } public readonly List<BraxOsoba> ekipa = new List<BraxOsoba>(); BraxZycie z; readonly HashSet<string> namowieni = new HashSet<string>(); readonly Dictionary<string, int> zalatwione = new Dictionary<string, int>(), pobityDnia = new Dictionary<string, int>(), rozmowaDnia = new Dictionary<string, int>(), ileRozmow = new Dictionary<string, int>();
    public const int Minimum = 3, Najwiecej = 4; string ustawkaGdzie = ""; int ustawkaDzien = -1; float ustawkaOd, ustawkaDo; bool ustawkaTrwa; List<BraxOsoba> rywale = new List<BraxOsoba>(); float zaczepOd = 60f, nastZaczepka; BraxOsoba zaczepia; int stanZacz; float tZacz; Vector3 gdzieGracz;
    public string UstawkaOpis => ustawkaGdzie == "" ? "" : "Ustawka: " + z.M(ustawkaGdzie).opis + ", " + G(ustawkaOd) + "–" + G(ustawkaDo); public string UstawkaMiejsce => ustawkaGdzie;
    static string G(float h) { h %= 24f; return ((int)h) + ":" + ((int)(h % 1f * 60f)).ToString("00"); } static float K => BraxZycie.Jest.K; static BraxGymPlayer Gr => BraxChampionsGry.Gracz;
    void Awake() { Jest = this; z = GetComponent<BraxZycie>(); foreach (var s in PlayerPrefs.GetString("BraxZycieEkipa", "").Split(',')) if (s != "") namowieni.Add(s); foreach (var s in PlayerPrefs.GetString("BraxZycieZalatwione", "").Split(',')) if (s != "") zalatwione[s] = 0; }
    void OnEnable() => BraxInterakcje.Dodaj(this); void OnDisable() => BraxInterakcje.Usun(this); void OnDestroy() { if (Jest == this) Jest = null; }
    void Zapisz() { PlayerPrefs.SetString("BraxZycieEkipa", string.Join(",", namowieni)); PlayerPrefs.SetString("BraxZycieZalatwione", string.Join(",", zalatwione.Keys)); PlayerPrefs.Save(); }
    public bool WEkipie(BraxOsoba o) => namowieni.Contains(o.id); public int Ile => namowieni.Count;

    // ---------------- rozmowa pod E ----------------
    BraxOsoba Kto(Vector3 p) { var g = Gr; if (!g || g.championsCar || g.vessel || g.seat || g.Swimming || BraxWalkaMM.Aktywna || BraxWyborMM.Otwarty != null || rozmowca) return null; var f = BraxChampionsGry.Przod(g); return z.Najblizsza(p, 2.3f * K, o => (o.przejeta == null || o.przejeta == (object)this) && !o.wAucie && Vector3.Dot((o.transform.position - p).normalized, f) > .25f && Mathf.Abs(o.transform.position.y - p.y) < 1.3f * K); }
    public string Kontekst(Vector3 p) { if (PrzyDomu(p)) return "DOM · ODPOCZNIJ"; if (BraxDachMM(p, out bool gora, out _)) return gora ? "ZEJDŹ Z DACHU" : "WEJDŹ NA DACH"; var o = Kto(p); return o ? "ROZMOWA · " + o.imie.ToUpperInvariant() : ""; }
    bool PrzyDomu(Vector3 p) { var d = z.M("T05"); var g = Gr; return d != null && g && !g.championsCar && !g.seat && !BraxWalkaMM.Aktywna && BraxWyborMM.Otwarty == null && ustawkaGdzie == "" && !(BraxPolicjaMM.Jest && BraxPolicjaMM.Jest.Poszukiwany) && (p - d.wejscie).sqrMagnitude < 3.2f * 3.2f * K * K; }
    void Dom()
    {
        var w = new BraxWyborMM { tytul = "DOM", tekst = "Mieszkasz tu z Nyxą. " + (BraxLigaMM.Jest ? BraxLigaMM.Jest.MojaWalka : "") }; float h = BraxZycie.Godzina; void Do(float g, bool dzien, string t) => BraxZycieHud.Sciemnij(1.6f, () => { Rozpusc(); z.Przeskocz(g, dzien); BraxChampionsGry.Pokaz(t, 4f); });
        w.Dodaj("Śpij do rana", () => Do(7f, true, "Dzień dobry")); if (h < 26f) w.Dodaj("Odpocznij dwie godziny", () => Do(h + 2f, false, "Wypoczęty")); w.Dodaj("Nic, wychodzę", () => { }); w.Pokaz();
    }
    public bool Wykonaj(Vector3 p)
    {
        if (PrzyDomu(p)) { Dom(); return true; }
        if (BraxDachMM(p, out bool gora, out var cel)) { Gr.TravelTo(cel); for (int i = 0; i < ekipa.Count; i++) { ekipa[i].Przestaw(cel + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 1.6f * K); } return true; }
        var o = Kto(p); if (!o) return false; Rozmowa(o); return true;
    }
    bool BraxDachMM(Vector3 p, out bool gora, out Vector3 cel) { gora = false; cel = p; var d = z.M("DACH"); var g = Gr; if (d == null || d.punkty.Length < 4 || !g || g.championsCar || BraxWalkaMM.Aktywna) return false; float r = 2.2f * K; if ((p - d.wejscie).sqrMagnitude < r * r) { cel = d.punkty[0]; return true; } if ((p - d.punkty[0]).sqrMagnitude < r * r) { gora = true; cel = d.wejscie; return true; } return false; }

    BraxOsoba rozmowca; float rozmowaDo;
    public void Rozmowa(BraxOsoba o)
    {
        bool moj = o.przejeta == (object)this; if (!moj && !o.Siedzaca) o.Przejmij(this); rozmowca = o; o.PatrzTeraz(Gr.transform.position); if (o.Widoczna && !o.Mowi && !o.Siedzaca) { o.cialo.Graj(o.glos == "k1" ? "MowiK1" : o.rola == "zadymiarz" ? "MowiTwardo" : "Mowi1", .3f); }
        string wejscie = o.id == "nyxa" ? "nyxa" : o.rola == "zadymiarz" && !WEkipie(o) ? "hej_zly" : WEkipie(o) ? "ekipa" : BraxObslugaMM.Pracuje(o) ? "sklep_wita" : "hej"; o.Powiedz(wejscie); rozmowaDo = Time.time + 25f; Menu(o);
    }
    void Koniec(BraxOsoba o) { if (rozmowca == o) rozmowca = null; if (o && o.przejeta == (object)this && !ekipa.Contains(o)) o.Oddaj(); }
    string Dokad(BraxOsoba o) { var n = o.Nastepne(); var m = z.M(n.m); string g = G(n.h); return n.m == "TRASA" ? "Od " + g + " jestem w trasie." : m == null ? "Jeszcze nie wiem." : m.Dom ? "O " + g + " wracam do domu." : "O " + g + ": " + m.opis + "."; }
    void Menu(BraxOsoba o)
    {
        var w = new BraxWyborMM { tytul = o.imie.ToUpperInvariant(), tekst = o.opis, kto = o.transform, zamkniete = () => Koniec(o) }; void Dalej(string t) { BraxDymki.Pokaz(o.transform, t, 3.2f, o.wzrost * K + .28f); Koniec2(o, 2.4f); }
        w.Dodaj("Jaki masz plan?", () => Dalej(Dokad(o)));
        if (o.rola == "zadymiarz")
        {
            if (WEkipie(o)) { if (ekipa.Contains(o)) w.Dodaj("Wracaj do siebie", () => { ekipa.Remove(o); Koniec2(o, .1f); }); else w.Dodaj("Chodź ze mną", () => { Dolacz(o); }); if (namowieni.Count >= Minimum && ustawkaGdzie == "") w.Dodaj("Umów ustawkę", () => UmowUstawke(o)); else if (namowieni.Count < Minimum) w.tekst = "Ekipa: " + namowieni.Count + " z " + Minimum + ". Ustawka dopiero, gdy będzie was trójka."; }
            else
            {
                if (Gotowy(o)) w.Dodaj("Dołącz do mojej ekipy", () => Zwerbuj(o)); else { w.tekst = Warunek(o); if (o.warunek == "piwo" && (o.odKtoregoMiejsca == "BAR" || o.odKtoregoMiejsca == "PULS_BAR" || o.co == "piwo")) w.Dodaj("Postaw piwo", () => { Zalatw(o); Dalej("No i to rozumiem. Zdrowie."); }); if (o.warunek == "sparing") w.Dodaj("Sparing, bez złości", () => Sparing(o)); if (o.warunek == "rozmowa") Pogadal(o); }
                w.Dodaj("Masz problem?", () => { o.Powiedz("grozba"); rozmowca = null; Bojka(o); });
            }
        }
        else if (o.rola == "zawodnik") { if (NaSali(o)) w.Dodaj("Sparing", () => Sparing(o)); w.Dodaj("Kiedy walczysz?", () => Dalej(BraxLigaMM.Jest ? BraxLigaMM.Jest.KiedyWalczy(o) : "Zobaczysz na gali.")); if (o.id == "nyxa") w.Dodaj("Widzimy się w domu", () => { o.Powiedz("nyxa"); Koniec2(o, 2.5f); }); }
        else if (o.rola == "pracownik")
        {
            void Odp(string k, BraxTwarz.Mina m) { float t = BraxObslugaMM.Odpowiedz(o, k, m); Koniec2(o, Mathf.Max(2.4f, t + .6f)); }
            if (BraxObslugaMM.Pracuje(o)) { w.Dodaj("Co polecasz?", () => Odp("p_" + o.warunek, BraxTwarz.Mina.Usmiech)); w.Dodaj("Jak mija dzień?", () => Odp("sklep_dzien", BraxTwarz.Mina.Radosc)); }
            else w.Dodaj("Nie jesteś w pracy?", () => Odp("sklep_wolne", BraxTwarz.Mina.Radosc));
        }
        else if (o.rola == "trener") w.Dodaj("Kto dziś sparuje?", () => PlanSparingow(o));
        else if (o.rola == "taxi") w.Dodaj("Zawieziesz mnie?", () => { if (BraxPojazdyMM.Jest) BraxPojazdyMM.Jest.MenuTaxi(o); Koniec(o); });
        if (w.opcje.Count < 4) w.Dodaj("Na razie", () => Koniec2(o, .1f)); w.Pokaz();
    }
    void Koniec2(BraxOsoba o, float za) { rozmowca = o; rozmowaDo = Time.time + za; }
    static bool Sala(string m) => m == "SILOWNIA" || m == "AKADEMIA" || m == "BOKS"; static bool NaSali(BraxOsoba o) => Sala(o.odKtoregoMiejsca);
    void PlanSparingow(BraxOsoba tr)
    {
        var l = new List<(float, string)>(); foreach (var o in z.osoby) if (o && o.rola == "zawodnik") foreach (var p in o.PlanDnia(BraxZycie.Dzien)) if (Sala(p.m) && p.h > BraxZycie.Godzina - 1.5f) l.Add((p.h, G(p.h) + "  " + o.imie + ", " + z.M(p.m).opis)); l.Sort((a, b) => a.Item1.CompareTo(b.Item1)); var s = new List<string>(); foreach (var q in l) if (s.Count < 7) s.Add(q.Item2);
        var w = new BraxWyborMM { tytul = "SPARINGI DZISIAJ", tekst = s.Count > 0 ? string.Join("\n", s) : "Dziś już nikogo nie ma. Przyjdź jutro rano.", kto = tr.transform, zamkniete = () => Koniec(tr) }; w.Dodaj("Dzięki, trenerze", () => Koniec2(tr, .1f)); w.Pokaz();
    }

    // ---------------- przekonywanie ----------------
    string Warunek(BraxOsoba o) => o.warunek == "bojka" ? "Szanuje tylko tego, kto z nim wygra." : o.warunek == "sparing" ? "Pokaż mu na sparingu, że umiesz się bić." : o.warunek == "ustawka" ? "Pójdzie tylko za kimś, kto wygrał już ustawkę." : o.warunek == "piwo" ? "Przesiaduje w barze. Postaw mu tam piwo." : "Nie ufa od razu. Pogadaj z nim dziś i innego dnia (" + (ileRozmow.TryGetValue(o.id, out int n) ? n : 0) + " z 2).";
    bool Gotowy(BraxOsoba o) => zalatwione.ContainsKey(o.id); public void Zalatw(BraxOsoba o) { zalatwione[o.id] = BraxZycie.Dzien; Zapisz(); BraxChampionsGry.Pokaz(o.imie + " jest po twojej stronie", 3f); }
    void Pogadal(BraxOsoba o) { if (rozmowaDnia.TryGetValue(o.id, out int d) && d == BraxZycie.Dzien) return; rozmowaDnia[o.id] = BraxZycie.Dzien; ileRozmow.TryGetValue(o.id, out int n); ileRozmow[o.id] = ++n; if (n >= 2) Zalatw(o); }
    void Zwerbuj(BraxOsoba o)
    {
        if (namowieni.Count >= Najwiecej) { BraxDymki.Pokaz(o.transform, "Masz już pełną ekipę.", 2.5f, o.wzrost * K + .28f); Koniec2(o, 2f); return; } namowieni.Add(o.id); Zapisz(); o.Powiedz("dolacza"); BraxChampionsGry.Pokaz("Ekipa: " + namowieni.Count + " z " + Minimum, 3f); Dolacz(o);
    }
    public void Rozpusc() { foreach (var o in new List<BraxOsoba>(ekipa)) { ekipa.Remove(o); if (o.przejeta == (object)this) o.Oddaj(); } wroca.Clear(); }
    void Dolacz(BraxOsoba o) { rozmowca = null; if (o.przejeta != (object)this) o.Przejmij(this); if (!ekipa.Contains(o)) ekipa.Add(o); }

    // ---------------- sparing i bójka ----------------
    public void Sparing(BraxOsoba o)
    {
        rozmowca = null; if (o.przejeta == null) o.Przejmij(this); if (BraxWalkaMM.Aktywna) return; if (BraxZycie.Godzina > 22f) { o.Powiedz("sparing_nie"); Koniec2(o, 2f); return; } o.Powiedz("sparing_tak"); ekipa.Remove(o);
        BraxWalkaMM.Jest.Zacznij("SPARING · " + o.imie.ToUpperInvariant(), new BraxOsoba[0], new[] { o }, true, o.transform.position, 0f, (w, zw) => { o.Powiedz("sparing_koniec"); BraxLigaMM.Jest?.SparingZ(o); bool ja = zw == 0; BraxChampionsGry.Pokaz(ja ? "Wygrany sparing" : "Przegrany sparing", 2.5f); PlayerPrefs.SetInt("BraxSparing" + (ja ? "W" : "P"), PlayerPrefs.GetInt("BraxSparing" + (ja ? "W" : "P"), 0) + 1); if (ja && o.warunek == "sparing") Zalatw(o); }, true);
    }
    public void Bojka(BraxOsoba o)
    {
        if (BraxWalkaMM.Aktywna) return; BraxWyborMM.Zamknij(); zaczepia = null; rozmowca = null; var oni = new List<BraxOsoba> { o }; ekipa.Remove(o);
        // kumple z tego samego miejsca pomagają, ale najwyżej dwóch
        if (o.rola == "zadymiarz") foreach (var q in z.osoby) if (q && q != o && q.rola == "zadymiarz" && !WEkipie(q) && q.przejeta == null && q.Widoczna && oni.Count < 1 + Mathf.Min(2, ekipa.Count + (BraxZycie.Dzien + q.Ziarno) % 2) && Vector3.Distance(q.transform.position, o.transform.position) < 9f * K) oni.Add(q);
        var moi = new List<BraxOsoba>(ekipa); ekipa.Clear(); foreach (var q in z.osoby) if (q && q.Widoczna && q.przejeta == null && !oni.Contains(q) && q.rola != "ochrona" && q.rola != "policja" && Vector3.Distance(q.transform.position, o.transform.position) < 7f * K && !q.Siedzaca) BraxWalkaMM.Ucieka(q, o.transform.position);
        BraxWalkaMM.Jest.Zacznij(oni.Count > 1 || moi.Count > 0 ? "BÓJKA" : "BÓJKA · " + o.imie.ToUpperInvariant(), moi, oni, true, o.transform.position, 0f, (w, zw) => { foreach (var q in moi) if (!ekipa.Contains(q)) wroca.Add(q); if (zw == 0) { foreach (var q in oni) { pobityDnia[q.id] = BraxZycie.Dzien; if (q.warunek == "bojka" && !Gotowy(q)) Zalatw(q); } o.Powiedz("przegrany"); } });
    }
    readonly List<BraxOsoba> wroca = new List<BraxOsoba>();

    // ---------------- ustawka ----------------
    static readonly string[] Gdzie = { "POLANA", "MOST", "DACH" };
    void UmowUstawke(BraxOsoba o)
    {
        int i = (BraxZycie.Dzien + PlayerPrefs.GetInt("BraxUstawki", 0)) % 3; for (int k = 0; k < 3; k++) { var m = z.M(Gdzie[(i + k) % 3]); if (m != null && m.punkty.Length >= 4) { ustawkaGdzie = m.nazwa; break; } } if (ustawkaGdzie == "") { Koniec2(o, .1f); return; }
        ustawkaDzien = BraxZycie.Dzien; ustawkaOd = BraxZycie.Godzina + .25f; ustawkaDo = BraxZycie.Godzina + 3f; o.Powiedz("ustawka"); BraxChampionsGry.Pokaz(UstawkaOpis, 6f); foreach (var q in z.osoby) if (q && WEkipie(q) && !ekipa.Contains(q)) { if (q.przejeta == null) Dolacz(q); }
        rywale.Clear(); foreach (var q in z.osoby) if (q && q.rola == "zadymiarz" && !WEkipie(q) && q.przejeta == null && rywale.Count < namowieni.Count + 1) rywale.Add(q); Dolacz(o);
        var ms = z.M(ustawkaGdzie); for (int k = 0; k < rywale.Count; k++) { var q = rywale[k]; q.Przejmij("ustawka"); int kk = k; q.Idz(ms.punkty[(ms.punkty.Length / 2 + k) % ms.punkty.Length], () => { q.PatrzTeraz(ms.srodek); if (q.Widoczna) q.cialo.Graj(kk % 2 == 0 ? "StoiTwardo" : "StoiTwardo2", .3f); }, 1.5f); }
    }
    void Ustawka(float dt)
    {
        if (ustawkaGdzie == "") return; var m = z.M(ustawkaGdzie); if (ustawkaTrwa) return; bool poCzasie = BraxZycie.Dzien != ustawkaDzien || BraxZycie.Godzina > ustawkaDo; if (poCzasie) { BraxChampionsGry.Pokaz("Ustawka przepadła", 3f); foreach (var q in rywale) if (q.przejeta is string) q.Oddaj(); ustawkaGdzie = ""; return; }
        var g = Gr; if (g.championsCar || Vector3.Distance(g.transform.position, m.srodek) > 13f * K || Mathf.Abs(g.transform.position.y - m.srodek.y) > 3f * K) return; int blisko = 0; foreach (var q in ekipa) if (Vector3.Distance(q.transform.position, g.transform.position) < 14f * K) blisko++; if (blisko < Minimum) { foreach (var q in ekipa) if (!z.Widac(q.transform.position) && Vector3.Distance(q.transform.position, g.transform.position) > 14f * K && !z.Widac(ZaPlecami(g, q))) q.Przestaw(ZaPlecami(g, q)); if (Time.time > nastPodp) { nastPodp = Time.time + 8f; BraxChampionsGry.Pokaz("Poczekaj na ekipę: " + blisko + " z " + Minimum, 2.5f); } return; }
        foreach (var q in rywale) if (Vector3.Distance(q.transform.position, m.srodek) > 16f * K && !z.Widac(q.transform.position)) q.Przestaw(m.punkty[(q.Ziarno) % m.punkty.Length]);
        ustawkaTrwa = true; var moi = new List<BraxOsoba>(ekipa); ekipa.Clear(); rywale[0].Powiedz("zaczepka"); BraxWalkaMM.Jest.Zacznij("USTAWKA · " + m.opis.ToUpperInvariant(), moi, rywale, true, m.srodek, ustawkaGdzie == "DACH" ? m.promien : 0f, (w, zw) =>
        {
            ustawkaTrwa = false; ustawkaGdzie = ""; foreach (var q in moi) wroca.Add(q); if (zw == 0) { int n = PlayerPrefs.GetInt("BraxUstawki", 0) + 1; PlayerPrefs.SetInt("BraxUstawki", n); BraxChampionsGry.Pokaz("Ustawka wygrana (" + n + ")", 4f); foreach (var q in rywale) if (q.warunek == "bojka") zalatwione[q.id] = BraxZycie.Dzien; if (z.O("kiler")) zalatwione["kiler"] = BraxZycie.Dzien; Zapisz(); } else BraxChampionsGry.Pokaz("Ustawka przegrana", 4f);
        });
    }
    float nastPodp; Vector3 ZaPlecami(BraxGymPlayer g, BraxOsoba q) { var f = Vector3.ProjectOnPlane(g.view.transform.forward, Vector3.up).normalized; var p = g.transform.position - f * (5f + q.Ziarno % 3) * K + Vector3.Cross(Vector3.up, f) * (q.Ziarno % 5 - 2) * K; return BraxZycie.NaSiatce(p, 3f, out var w) ? w : p; }

    // ---------------- co klatkę ----------------
    void Update()
    {
        float dt = Time.deltaTime; var g = Gr; if (dt <= 0f || !g || g.Wstrzymany || !z || z.Gracz == null) return; gdzieGracz = g.transform.position;
        if (rozmowca && BraxWyborMM.Otwarty == null) { rozmowca.PatrzTeraz(gdzieGracz); if (Time.time > rozmowaDo) Koniec(rozmowca); } else if (rozmowca) { rozmowca.PatrzTeraz(gdzieGracz); if (rozmowca.cialo) { rozmowca.cialo.patrz = gdzieGracz + Vector3.up * 1.65f * K; rozmowca.cialo.maPatrzec = true; } }
        for (int i = wroca.Count - 1; i >= 0; i--) if (wroca[i].przejeta == null) { Dolacz(wroca[i]); wroca.RemoveAt(i); }
        if (!BraxWalkaMM.Aktywna) for (int i = 0; i < ekipa.Count; i++) Idzie(ekipa[i], i, g, dt);
        Ustawka(dt); if (!BraxWalkaMM.Aktywna) Zaczepki(g, dt);
    }
    // ekipa idzie za graczem w luźnym szyku, a gdy jedzie autem, czeka i dojeżdża (pojawia się dopiero poza kadrem)
    void Idzie(BraxOsoba o, int i, BraxGymPlayer g, float dt)
    {
        o.ekipaCo -= dt; if (o.ekipaCo > 0f || rozmowca == o) return; o.ekipaCo = .45f; var c = ZaPlecami2(g, i); float d = Vector3.Distance(o.transform.position, g.transform.position); if (g.championsCar || g.vessel) { o.Stoj(); if (o.Widoczna) o.cialo.Graj(BraxZajecia.Postawa(o), .3f); return; }
        if (d > 38f * K && !z.Widac(o.transform.position)) { var p = ZaPlecami(g, o); if (!z.Widac(p) || Vector3.Distance(p, g.view.transform.position) > 6f * K && Vector3.Dot(p - g.view.transform.position, g.view.transform.forward) < 0f) { o.Przestaw(p); return; } }
        if (Vector3.Distance(o.transform.position, c) > (o.Idzie ? 1f : 2.4f) * K) o.Idz(c, null, d > 9f * K ? 3f : d > 4.5f * K ? 1.7f : 1.12f); else if (!o.Idzie) { o.PatrzTeraz(g.transform.position); if (o.Widoczna && !o.Mowi) o.cialo.Graj(BraxZajecia.Postawa(o), .35f); }
    }
    Vector3 ZaPlecami2(BraxGymPlayer g, int i) { var f = g.transform.forward; f.y = 0f; f.Normalize(); var r = Vector3.Cross(Vector3.up, f); var p = g.transform.position - f * (1.5f + i / 2 * 1.1f) * K + r * ((i % 2 == 0 ? -1f : 1f) * 1.2f) * K; return BraxZycie.NaSiatce(p, 2f, out var w) ? w : g.transform.position - f * 1.5f * K; }

    // ---------------- zaczepki: nie zawsze i nie od każdego ----------------
    void Zaczepki(BraxGymPlayer g, float dt)
    {
        if (zaczepia == null)
        {
            nastZaczepka -= dt; if (nastZaczepka > 0f || g.championsCar || g.vessel || g.seat || g.Swimming || rozmowca || BraxWyborMM.Otwarty != null || ustawkaGdzie != "") return; nastZaczepka = .5f; if (Time.time < zaczepOd) return;
            var o = z.Najblizsza(gdzieGracz, 8.5f * K, q => q.rola == "zadymiarz" && q.przejeta == null && !WEkipie(q) && (q.co == "zaczepia" || q.co == "stoi" || q.co == "pijany") && !(pobityDnia.TryGetValue(q.id, out int d) && d == BraxZycie.Dzien) && Mathf.Abs(q.transform.position.y - gdzieGracz.y) < 2f * K); if (!o) return;
            zaczepOd = Time.time + 25f; float los = Mathf.Repeat(o.Ziarno * .37f + BraxZycie.Dzien * .29f + (int)BraxZycie.Godzina * .61f, 1f); if (los > (o.charakter == "agresywny" || o.charakter == "chamski" ? .6f : .32f)) return;       // przechodzisz spokojnie
            zaczepia = o; stanZacz = 0; tZacz = 0f; o.Przejmij(this); o.Powiedz("zaczepka"); return;
        }
        var a = zaczepia; tZacz += dt; float od = Vector3.Distance(a.transform.position, gdzieGracz); if (a.przejeta != (object)this) { zaczepia = null; return; }
        if (stanZacz == 0)
        {
            if (od > 14f * K || tZacz > 14f) { a.Powiedz("odpuszcza"); Pusc(a); return; } if (od > 1.9f * K) { a.ekipaCo -= dt; if (a.ekipaCo <= 0f) { a.ekipaCo = .5f; a.Idz(gdzieGracz + (a.transform.position - gdzieGracz).normalized * 1.45f * K, null, 1.15f); } return; }
            stanZacz = 1; a.Stoj(); a.PatrzTeraz(gdzieGracz); if (a.Widoczna) a.cialo.Graj("Prowokuje", .25f, 1f, true); if (!a.Mowi) a.Powiedz("zaczepka");
            var w = new BraxWyborMM { tytul = a.imie.ToUpperInvariant(), tekst = "Zaczepia cię. Co robisz?", kto = a.transform, odl = 7f, zamkniete = () => { if (zaczepia == a) Odejscie(a); } }; w.Dodaj("Odejdź spokojnie", () => Odejscie(a)); w.Dodaj("Odpowiedz mu", () => { if (a.charakter == "agresywny" || (a.Ziarno + BraxZycie.Dzien) % 3 != 0) { a.Powiedz("grozba"); Bojka(a); } else { a.Powiedz("odpuszcza"); Pusc(a); } }); w.Dodaj("Uderz pierwszy", () => { Bojka(a); }); w.Pokaz(9f); return;
        }
        if (BraxWyborMM.Otwarty == null || BraxWyborMM.Otwarty.kto != a.transform) { Pusc(a); return; }      // okno zamknęło się inaczej (sen, taxi, walka): człowiek wraca do swojego planu
        a.PatrzTeraz(gdzieGracz);
    }
    // odchodzisz: agresywny czasem i tak rusza, reszta tylko coś rzuci na odchodne
    void Odejscie(BraxOsoba a) { if (a.charakter == "agresywny" && (a.Ziarno + BraxZycie.Dzien + (int)BraxZycie.Godzina) % 3 == 0) { a.Powiedz("grozba"); Bojka(a); return; } a.Powiedz("odpuszcza"); Pusc(a); }
    void Pusc(BraxOsoba a) { zaczepia = null; zaczepOd = Time.time + 70f; a.Oddaj(); }
}
#endif
