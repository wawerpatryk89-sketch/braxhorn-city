#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;

// LIGA DZIESIĘCIORGA. Brax jest w niej od początku. Sezon: 9 kolejek, każdy z każdym; Brax walczy co drugi dzień, na zmianę w Arenie 2 (18:30) i w Champion Arenie
// (20:00), reszta kolejki rozkłada się na oba dni. Między walkami ma cztery zadania: worek, bieg, siłownia i sparing. Każde daje 25 % formy, a forma to siła,
// kondycja i życie w klatce. Na arenę dojeżdża sam; kto się nie stawi, przegrywa walkowerem.
[DefaultExecutionOrder(-58)]
public sealed class BraxLigaMM : MonoBehaviour, IBraxInterakcja
{
    [Serializable] public sealed class Wpis { public string id; public int walki, wygrane, porazki, ko, pkt; }
    [Serializable] sealed class Zapis { public int sezon = 1, start = -1, runda = -1, worek, tytuly; public float bieg, silownia; public bool sparing; public string sparingZ = "", mistrz = ""; public List<int> wyniki = new List<int>(), kariera = new List<int>(); public List<string> ostatnie = new List<string>(); }
    public static BraxLigaMM Jest { get; private set; } static readonly float[] Godz = { 13f, 18.5f, 20f }; static readonly string[] Arena = { "ARENA2", "ARENA2", "ARENA1" }, Klatka = { "KLATKA2", "KLATKA2", "KLATKA1" };
    public const int Rund = 9, CelWorek = 40; public const float CelBieg = 800f, CelSilownia = 45f; BraxZycie z; Zapis s = new Zapis(); int gala = -1; BraxWalkaMM.Walka walka; bool graczZapowiedziany, graczPrzypomniany; AudioSource tlum; float okrzyk; int nrKibicow, dzienPar = -1; readonly int[] mecz = { -1, -1, -1 }; readonly Dictionary<string, int> kibic = new Dictionary<string, int>(); int kibicDzien = -1; Vector3 poprz;
    static float K => BraxZycie.Jest.K; public static readonly string[] Zawodnicy = { "brax", "nyxa", "krov", "vexa", "danny", "nina", "bokser", "pitbull", "goryl", "bulldog" }; string[] kolej = new string[9];
    void Awake() { Jest = this; z = GetComponent<BraxZycie>(); try { var j = PlayerPrefs.GetString("BraxLiga2", ""); if (j != "") s = JsonUtility.FromJson<Zapis>(j) ?? new Zapis(); } catch (Exception) { s = new Zapis(); } }
    void OnEnable() { BraxInterakcje.Dodaj(this); BraxGymPlayer.OnCios += Cios; } void OnDisable() { BraxInterakcje.Usun(this); BraxGymPlayer.OnCios -= Cios; } void OnDestroy() { if (Jest == this) Jest = null; }
    void Zapisz() { PlayerPrefs.SetString("BraxLiga2", JsonUtility.ToJson(s)); PlayerPrefs.Save(); } string Imie(string id) => id == "brax" ? "Brax" : z.O(id) ? z.O(id).imie : id;

    // ---------------- harmonogram sezonu: znany od pierwszego dnia ----------------
    void Sezon() { var r = new System.Random(4100 + s.sezon * 17); var l = new List<string>(Zawodnicy); l.Remove("brax"); for (int i = 8; i > 0; i--) { int k = r.Next(i + 1); (l[i], l[k]) = (l[k], l[i]); } kolej = l.ToArray(); while (s.wyniki.Count < Rund * 5) s.wyniki.Add(-1); }
    /// <summary>walka nr m (0 = Brax) w kolejce r</summary>
    public (string a, string b) Mecz(int r, int m) => m == 0 ? ("brax", kolej[r % 9]) : (kolej[(r + m) % 9], kolej[(r - m + 9) % 9]);
    public int DzienSezonu => BraxZycie.Dzien - s.start; public int Runda => Mathf.Clamp(DzienSezonu / 2, 0, Rund - 1); public bool DzienWalki => DzienSezonu % 2 == 0; public int NumerSezonu => s.sezon; public string Mistrz => s.mistrz; public int Tytuly => s.tytuly;
    static int GalaBraxa(int r) => r % 2 == 0 ? 1 : 2; int Wyn(int r, int m) => s.wyniki[r * 5 + m];
    void Losuj()
    {
        if (s.start < 0 || DzienSezonu < 0) { s.start = BraxZycie.Dzien; Sezon(); Zapisz(); } if (kolej[0] == null) Sezon(); if (dzienPar == BraxZycie.Dzien) return;
        if (DzienSezonu >= Rund * 2) { var t = Tabela; s.mistrz = Imie(t[0].id); if (t[0].id == "brax") { s.tytuly++; BraxPortfel.Wplac(50000, "Mistrz ligi"); } BraxChampionsGry.Pokaz("Koniec sezonu. Mistrz: " + s.mistrz, 9f); DoKariery(); s.sezon++; s.start = BraxZycie.Dzien; s.wyniki.Clear(); s.runda = -1; Sezon(); }
        // zaległe walki sprzed dzisiaj rozstrzygają się same (Brax nieobecny = walkower)
        dzienPar = BraxZycie.Dzien; for (int d = 0; d < DzienSezonu; d++) { int rr = d / 2; if (d % 2 == 0) { Dolicz(rr, 0); Dolicz(rr, 1); Dolicz(rr, 2); } else { Dolicz(rr, 3); Dolicz(rr, 4); } }
        int r = Runda; if (DzienWalki) { int gb = GalaBraxa(r); mecz[gb] = 0; mecz[0] = 1; mecz[gb == 1 ? 2 : 1] = 2; } else { mecz[0] = -1; mecz[1] = 3; mecz[2] = 4; } graczZapowiedziany = graczPrzypomniany = false; gala = -1; Przygotowania(); Zapisz(); Debug.Log("BRAX_LIGA sezon " + s.sezon + ", dzień " + (DzienSezonu + 1) + ", kolejka " + (r + 1) + ", walka Braxa: " + MojaWalka);
    }
    void Dolicz(int r, int m) { if (Wyn(r, m) >= 0) return; var (a, b) = Mecz(r, m); if (a == "brax") { s.wyniki[r * 5 + m] = 1; return; } var q = new System.Random(s.sezon * 1000 + r * 10 + m); s.wyniki[r * 5 + m] = (Sila(a) * (.6 + q.NextDouble()) >= Sila(b) * (.6 + q.NextDouble()) ? 0 : 1) + (q.Next(3) == 0 ? 2 : 0); }
    public List<Wpis> Tabela { get { var l = new List<Wpis>(); foreach (var i in Zawodnicy) l.Add(new Wpis { id = i }); for (int k = 0; k < s.wyniki.Count; k++) { int w = s.wyniki[k]; if (w < 0) continue; var (a, b) = Mecz(k / 5, k % 5); var A0 = l.Find(q => q.id == (w % 2 == 0 ? a : b)); var B0 = l.Find(q => q.id == (w % 2 == 0 ? b : a)); A0.walki++; B0.walki++; A0.wygrane++; B0.porazki++; A0.pkt += 3; if (w > 1) A0.ko++; } l.Sort((x, y) => y.pkt != x.pkt ? y.pkt - x.pkt : y.ko != x.ko ? y.ko - x.ko : x.walki != y.walki ? x.walki - y.walki : string.CompareOrdinal(x.id, y.id)); return l; } }
    // Bilans jak w życiu (właściciel 26.12.2026, 15:33): przed pierwszym sezonem gracza był jeszcze jeden, rozegrany tymi samymi zasadami, więc suma wygranych i porażek w lidze zawsze się zgadza.
    static List<(string a, string b, int w)> dawne; static List<(string a, string b, int w)> Dawne { get { if (dawne != null) return dawne; dawne = new List<(string, string, int)>(); var r = new System.Random(4100); var l = new List<string>(Zawodnicy); l.Remove("brax"); for (int i = 8; i > 0; i--) { int k = r.Next(i + 1); (l[i], l[k]) = (l[k], l[i]); } for (int q = 0; q < Rund; q++) for (int m = 0; m < 5; m++) { string a = m == 0 ? "brax" : l[(q + m) % 9], b = m == 0 ? l[q % 9] : l[(q - m + 9) % 9]; var t = new System.Random(q * 10 + m + 7); double sa = a == "brax" ? 1.26 : Sila(a); dawne.Add((a, b, ((sa * (.6 + t.NextDouble()) >= Sila(b) * (.6 + t.NextDouble())) || a == "brax" ? a == "brax" && b == "krov" ? 1 : 0 : 1) + (t.Next(5) < (a == "brax" && b != "krov" ? 4 : 2) ? 2 : 0))); } return dawne; } }
    void DoKariery() { while (s.kariera.Count < 30) s.kariera.Add(0); foreach (var w in Tabela) { int i = Array.IndexOf(Zawodnicy, w.id) * 3; s.kariera[i] += w.wygrane; s.kariera[i + 1] += w.porazki; s.kariera[i + 2] += w.ko; } s.ostatnie.Clear(); foreach (var id in Zawodnicy) { var o = Ostatnia(id); s.ostatnie.Add(id + "|" + o.kto + "|" + (o.wygral ? "1" : "0") + "|" + (o.ko ? "1" : "0")); } }
    /// <summary>cała kariera w lidze: wygrane, porażki, nokauty (tylko te, które sam zadał)</summary>
    public (int wygrane, int porazki, int ko) Bilans(string id) { int w = 0, p = 0, n = 0; foreach (var d in Dawne) if (d.a == id || d.b == id) { bool ja = d.w % 2 == 0 ? d.a == id : d.b == id; if (ja) { w++; if (d.w > 1) n++; } else p++; } int i = Array.IndexOf(Zawodnicy, id) * 3; if (i >= 0 && s.kariera.Count > i + 2) { w += s.kariera[i]; p += s.kariera[i + 1]; n += s.kariera[i + 2]; } if (kolej[0] != null) { var t = Tabela.Find(q => q.id == id); if (t != null) { w += t.wygrane; p += t.porazki; n += t.ko; } } return (w, p, n); }
    /// <summary>z kim była ostatnia walka, czy wygrana i czy przez nokaut</summary>
    public (string kto, bool wygral, bool ko) Ostatnia(string id)
    {
        if (kolej[0] != null) for (int k = s.wyniki.Count - 1; k >= 0; k--) { int w = s.wyniki[k]; if (w < 0) continue; var (a, b) = Mecz(k / 5, k % 5); if (a != id && b != id) continue; bool ja = w % 2 == 0 ? a == id : b == id; return (a == id ? b : a, ja, w > 1); }
        foreach (var l in s.ostatnie) { var f = l.Split('|'); if (f.Length > 3 && f[0] == id && f[1] != "") return (f[1], f[2] == "1", f[3] == "1"); }
        for (int k = Dawne.Count - 1; k >= 0; k--) { var d = Dawne[k]; if (d.a != id && d.b != id) continue; bool ja = d.w % 2 == 0 ? d.a == id : d.b == id; return (d.a == id ? d.b : d.a, ja, d.w > 1); } return ("", false, false);
    }
    public string ImieZ(string id) => Imie(id);
    /// <summary>wiersz harmonogramu Braxa: przeciwnik, miejsce, termin, wynik</summary>
    public (string kto, string gdzie, string kiedy, int wynik) Wiersz(int r) { var (_, b) = Mecz(r, 0); int d = r * 2 - DzienSezonu; int g = GalaBraxa(r); return (Imie(b), z.M(Arena[g]).opis, (d == 0 ? "dziś" : d == 1 ? "jutro" : d == 2 ? "pojutrze" : d < 0 ? "dzień " + (r * 2 + 1) : "za " + d + " dni") + " " + G(Godz[g]), Wyn(r, 0)); }

    // ---------------- przygotowania między walkami ----------------
    /// <summary>do której kolejki Brax się teraz szykuje</summary>
    public int NaKolejke { get { for (int r = 0; r < Rund; r++) if (Wyn(r, 0) < 0 && r * 2 >= DzienSezonu) return r; return -1; } }
    void Przygotowania()
    {
        int r = NaKolejke; if (r < 0 || r == s.runda) return; s.runda = r; s.worek = 0; s.bieg = s.silownia = 0f; s.sparing = false; var (_, rywal) = Mecz(r, 0); for (int i = 0; i < 9; i++) { var k = kolej[(r * 2 + 3 + i) % 9]; if (k == rywal || k == "nyxa" && r % 3 != 0) continue; if (KiedyNaSali(z.O(k)).h > 0f) { s.sparingZ = k; break; } }
    }
    (float h, string m, int za) KiedyNaSali(BraxOsoba o) { if (!o) return (-1f, "", 0); for (int d = 0; d < 2; d++) foreach (var p in o.PlanDnia(BraxZycie.Dzien + d)) if ((p.m == "SILOWNIA" || p.m == "AKADEMIA" || p.m == "BOKS") && (d > 0 || p.h > BraxZycie.Godzina - 1.6f)) return (p.h, p.m, d); return (-1f, "", 0); }
    public float Forma => (s.worek >= CelWorek ? .25f : 0f) + (s.bieg >= CelBieg ? .25f : 0f) + (s.silownia >= CelSilownia ? .25f : 0f) + (s.sparing ? .25f : 0f);
    public List<(string co, string stan, bool jest)> Zadania { get { var l = new List<(string, string, bool)> { ("Worek: sala bokserska albo akademia", Mathf.Min(s.worek, CelWorek) + " / " + CelWorek + " ciosów", s.worek >= CelWorek), ("Bieg: park albo promenada", Mathf.Min((int)s.bieg, (int)CelBieg) + " / " + (int)CelBieg + " m", s.bieg >= CelBieg), ("Siłownia: ćwiczenia na sprzęcie", Mathf.Min((int)s.silownia, (int)CelSilownia) + " / " + (int)CelSilownia + " s", s.silownia >= CelSilownia) }; var o = z.O(s.sparingZ); if (o) { var q = KiedyNaSali(o); l.Add(("Sparing: " + o.imie, s.sparing ? "zrobiony" : q.h > 0f ? (q.za == 0 ? "dziś " : "jutro ") + G(q.h) + ", " + z.M(q.m).opis : "jutro", s.sparing)); } return l; } }
    void Zrobione(string co) { Zapisz(); BraxChampionsGry.Pokaz(co + ". Forma " + Mathf.RoundToInt(Forma * 100f) + "%", 4f); }
    void Cios(Vector3 p, Vector3 f, bool noga) { if (s.worek >= CelWorek || BraxWalkaMM.Aktywna) return; foreach (var n in new[] { "BOKS", "AKADEMIA" }) { var m = z.M(n); if (m != null && Vector3.Distance(p, m.srodek) < m.promien + 4f * K) { s.worek++; if (s.worek >= CelWorek) Zrobione("Worek zrobiony"); else if (s.worek % 10 == 0) BraxChampionsGry.Ustaw("Worek " + s.worek + " / " + CelWorek); return; } } }
    public void SparingZ(BraxOsoba o) { if (s.sparing || o.id != s.sparingZ) return; s.sparing = true; Zrobione("Sparing zrobiony"); }
    void Trening(BraxGymPlayer g, float dt)
    {
        var p = g.transform.position; float d = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(poprz.x, 0f, poprz.z)); poprz = p; if (s.bieg < CelBieg && !g.championsCar && !g.vessel && !g.seat && !g.Swimming && d > 3.4f * dt && d < 9f * dt) foreach (var n in new[] { "PARK", "PROMENADA_Z", "PROMENADA_S", "PROMENADA_W" }) { var m = z.M(n); if (m != null && Mathf.Abs(p.x - m.srodek.x) < m.polX && Mathf.Abs(p.z - m.srodek.z) < m.polZ) { int a = (int)(s.bieg / 200f); s.bieg += d / K; if (s.bieg >= CelBieg) Zrobione("Bieg zrobiony"); else if ((int)(s.bieg / 200f) != a) BraxChampionsGry.Ustaw("Bieg " + (int)s.bieg + " / " + (int)CelBieg + " m"); break; } }
        if (s.silownia < CelSilownia && BraxFitnessTrening.Cwiczy) { s.silownia += dt; if (s.silownia >= CelSilownia) Zrobione("Siłownia zrobiona"); }
    }

    public string MojaWalka { get { int r = NaKolejke; if (r < 0) return "Sezon skończony, nowy rusza jutro."; var w = Wiersz(r); return "Walka " + (r + 1) + " z 9: " + w.kto + ", " + w.kiedy + ", " + w.gdzie; } }
    static string G(float h) => ((int)h) + ":" + ((int)(h % 1f * 60f)).ToString("00");
    bool Jest_(int g) => mecz[g] >= 0; string A(int g) => Mecz(Runda, mecz[g]).a; string B(int g) => Mecz(Runda, mecz[g]).b; int WynG(int g) => mecz[g] < 0 ? 0 : Wyn(Runda, mecz[g]); bool Gotowa => dzienPar == BraxZycie.Dzien;
    public string OpisGali(int g) => G(Godz[g]) + "  " + Para(g) + ", " + z.M(Arena[g]).opis; public static float GodzinaGali(int g) => Godz[g]; public static string ArenaGali(int g) => Arena[g]; public bool GalaDzis(int g) => Gotowa && Jest_(g); public string Para(int g) => Imie(A(g)) + " – " + Imie(B(g)) + (WynG(g) >= 0 ? ", wygrywa " + Imie(WynG(g) % 2 == 0 ? A(g) : B(g)) : ""); public bool Walczy(int g, string id) => Jest_(g) && (A(g) == id || B(g) == id);
    public string KiedyWalczy(BraxOsoba o) { for (int g = 0; g < 3; g++) if (Walczy(g, o.id) && WynG(g) < 0) return "Dziś o " + G(Godz[g]) + ", " + z.M(Arena[g]).opis + ". Z: " + Imie(A(g) == o.id ? B(g) : A(g)) + "."; var w = Tabela.Find(q => q.id == o.id); return "Dziś nie walczę. Mam " + w.wygrane + " wygrane i " + w.porazki + " porażki."; }

    // ---------------- plan dnia zmieniony przez galę i dyskotekę ----------------
    public static bool Widz(BraxOsoba o) => o.rola == "mieszkaniec" || o.rola == "impreza" || o.rola == "zadymiarz" || o.rola == "plazowicz" && o.stMiasto >= 0;
    public static BraxOsoba.Poz Zmien(BraxOsoba o, BraxOsoba.Poz p)
    {
        var l = Jest; if (!l || !l.Gotowa) return p; float h = BraxZycie.Godzina; if (BraxPolicjaMM.WAreszcie(o)) return new BraxOsoba.Poz { h = p.h, m = "CELE", a = "siedzi" }; if (BraxProgramMM.Zmien(o, h, out var inne)) return inne;
        for (int g = 0; g < 3; g++)
        {
            float gh = Godz[g]; if (!l.Jest_(g) || h < gh - 1f || h > gh + .75f || l.WynG(g) >= 0 && h > gh + .5f) continue; string kol = Arena[g] == "ARENA1" ? "KOLEJKA1" : "KOLEJKA2"; int n = l.z.M(kol)?.punkty.Length ?? 0;
            if (l.Walczy(g, o.id)) return h < gh - .6f && p.a == "spi" ? p : new BraxOsoba.Poz { h = p.h, m = Arena[g], a = h > gh - .3f ? "rozgrzewka" : "stoi" };
            if (o.id == "cutman") return new BraxOsoba.Poz { h = p.h, m = Arena[g], a = "stoi" }; if (o.id == (g == 2 ? "ochrona2" : "ochrona3")) return new BraxOsoba.Poz { h = p.h, m = kol + "_BRAMA", a = "praca_ochrona" };
            if (!Widz(o) || o.co == "taxi" || n == 0) continue; int miejsce = l.KtoryWidz(o, g); if (miejsce < 0) continue; if (o.wpuszczony == "g" + g || h > gh + .02f) { o.wpuszczony = "g" + g; return new BraxOsoba.Poz { h = p.h, m = Arena[g], a = "kibic" }; } return h < gh - .85f + miejsce * .02f ? p : new BraxOsoba.Poz { h = p.h, m = kol, a = "kolejka" };
        }
        // dyskoteka: od 22:00 do 5:00, najpierw kolejka, potem bramkarz wpuszcza
        if (p.m == "PULS" || p.m == "PULS_BAR")
        {
            if (h < 22f || h > 29f) return p.a.StartsWith("praca") ? p : new BraxOsoba.Poz { h = p.h, m = "PRZED_PULS", a = "rozmawia" }; if (p.a.StartsWith("praca") || o.rola == "ochrona" || o.rola == "obsluga" || o.wpuszczony == "puls") return p; return new BraxOsoba.Poz { h = p.h, m = "KOLEJKA_PULS", a = "kolejka" };
        }
        if (o.wpuszczony != "" && h > 6f && h < 12f) o.wpuszczony = ""; return p;
    }
    int KtoryWidz(BraxOsoba o, int g) { if (kibicDzien != BraxZycie.Dzien * 3 + g) { kibicDzien = BraxZycie.Dzien * 3 + g; kibic.Clear(); var l = new List<BraxOsoba>(); foreach (var q in z.osoby) if (q && Widz(q)) l.Add(q); int kr = 5 + g * 2, ile = 0; for (int i = 0; i < l.Count && ile < 26; i++) { var q = l[(i * kr + BraxZycie.Dzien * 3 + g) % l.Count]; if (!kibic.ContainsKey(q.id)) kibic[q.id] = ile++; } } return kibic.TryGetValue(o.id, out int m) ? m : -1; }

    // ---------------- kolejki: ochroniarz wpuszcza po jednym ----------------
    float[] nast = new float[3]; void Kolejki(float dt) { float h = BraxZycie.Godzina; for (int g = 0; g < 3; g++) if (Jest_(g) && h > Godz[g] - .55f && h < Godz[g] + .1f) Kolejka(Arena[g] == "ARENA1" ? "KOLEJKA1" : "KOLEJKA2", "g" + g, 0, 3.2f, dt); if (h > 22f && h < 28.5f) Kolejka("KOLEJKA_PULS", "puls", 2, 9f, dt); }
    void Kolejka(string gdzie, string znak, int nr, float coIle, float dt)
    {
        nast[nr] -= dt; if (nast[nr] > 0f) return; nast[nr] = coIle; var m = z.M(gdzie); if (m == null) return; BraxOsoba p = null; float bd = 1e9f; foreach (var o in m.osoby) if (!o.Idzie && o.przejeta == null) { float d = (o.transform.position - m.wejscie).sqrMagnitude; if (d < bd) { bd = d; p = o; } } if (!p) return;
        var br = z.M(gdzie + "_BRAMA"); if (br != null) foreach (var o in br.osoby) if (!o.Idzie && o.Widoczna) { o.PatrzW(p.transform.position); o.cialo.Graj("Wpuszcza", .25f, 1f, true); if ((nrKibicow++ & 3) == 0 && !o.Mowi) o.Powiedz("ochrona"); break; }
        p.wpuszczony = znak; int i = 0; var reszta = new List<BraxOsoba>(m.osoby); reszta.Remove(p); reszta.Sort((a, b) => (a.transform.position - m.wejscie).sqrMagnitude.CompareTo((b.transform.position - m.wejscie).sqrMagnitude)); foreach (var o in reszta) { if (i < m.punkty.Length && !o.Idzie && o.przejeta == null) { o.ZajmijPunkt(i); } i++; }
    }

    // ---------------- gala ----------------
    void Update()
    {
        float dt = Time.deltaTime; var g0 = BraxChampionsGry.Gracz; if (dt <= 0f || !g0 || g0.Wstrzymany || z.Gracz == null) return; Losuj(); Prowadzi(dt); Trening(g0, dt); Kolejki(dt); float h = BraxZycie.Godzina;
        for (int g = 0; g < 3; g++)
        {
            if (!Jest_(g)) continue; bool brax = Walczy(g, "brax"); if (WynG(g) >= 0) continue; var m = z.M(Klatka[g]) ?? z.M(Arena[g]); float od = Vector3.Distance(g0.transform.position, m.srodek);
            if (brax && !graczZapowiedziany && h > Godz[g] - 2f && h < Godz[g]) { graczZapowiedziany = true; BraxChampionsGry.Pokaz("Dziś walczysz: " + OpisGali(g), 7f); } if (brax && !graczPrzypomniany && h > Godz[g] - .75f && h < Godz[g]) { graczPrzypomniany = true; BraxChampionsGry.Pokaz("Za chwilę twoja walka, " + z.M(Arena[g]).opis, 6f); }
            if (h < Godz[g]) continue; if (walka != null) continue;
            if (brax) { if (h > Godz[g] + .6f) { walkower = true; Wynik(g, 1, false); BraxChampionsGry.Pokaz("Walkower: nie było cię na gali", 4f); } continue; }          // Brax wchodzi do klatki sam (E)
            if (od > 75f * K) { if (h > Godz[g] + .3f) { var r = new System.Random(BraxZycie.Dzien * 31 + g); Wynik(g, Sila(A(g)) * (.6f + r.NextDouble()) >= Sila(B(g)) * (.6f + r.NextDouble()) ? 0 : 1, r.Next(3) == 0); } continue; }
            Start_(g, m, false);
        }
        Tlum(dt, h);
    }
    static double Sila(string id) { switch (id) { case "krov": return 1.3; case "nyxa": return 1.2; case "goryl": return 1.2; case "danny": return 1.18; case "vexa": return 1.15; case "pitbull": return 1.1; case "bulldog": return 1.08; case "nina": return 1.08; case "bokser": return 1.04; default: return 1.2; } }
    void Start_(int g, BraxZycie.Miejsce m, bool gracz)
    {
        var a = A(g) == "brax" ? null : z.O(A(g)); var b = z.O(B(g)); if (!b || !gracz && !a) { Wynik(g, 0, false); return; } if (b.przejeta != null || a && a.przejeta != null) return; float r = Mathf.Max(2.4f * K, m.promien); gala = g; var os = Vector3.right; Vector3 P(float k) { var p = m.srodek + os * k * r * .5f; return BraxZycie.NaSiatce(p, 1.5f, out var w) && Mathf.Abs(w.y - m.srodek.y) < .5f ? w : p; }
        b.Przejmij(this); if (!poFilmie) b.Ustaw(P(1f), -90f); if (a) { a.Przejmij(this); a.Ustaw(P(-1f), 90f); } if (gracz && !poFilmie) { BraxChampionsGry.Gracz.TravelTo(P(-1f) + Vector3.up * .08f, -90f); }
        foreach (var id in new[] { A(g), B(g) }) if (z.O(id)) { z.O(id).PokazTeraz(); z.O(id).UstawStroj(z.O(id).stTrening >= 0 ? z.O(id).stTrening : z.O(id).stMiasto); }
        walka = BraxWalkaMM.Jest.Zacznij((g == 2 ? "CHAMPION ARENA · " : "ARENA 2 · ") + "LIGA", a ? new[] { a } : new BraxOsoba[0], new[] { b }, gracz, m.srodek, r, (w, zw) => { walka = null; bool nok = w.z.Exists(q => q.hp <= 0f); Wynik(gala, zw, nok); Werdykt(zw, nok); if (gracz) BraxChampionsGry.Pokaz(zw == 0 ? "Wygrywasz walkę w lidze!" : "Przegrywasz. Liczy się następna.", 5f); if (gracz && zw == 0 && z.O("skala")) BraxEkipaMM.Jest?.Zalatw(z.O("skala")); }, false, true); walka.granica = 180f; walka.przerwa = poFilmie ? 1.9f : 12.4f; Sedzia(g, m); if (poFilmie) sedziaOd = Time.time - 11.7f;
    }
    bool walkower;
    void Wynik(int g, int zw, bool ko) { bool br = Walczy(g, "brax"); s.wyniki[Runda * 5 + mecz[g]] = zw + (ko ? 2 : 0); if (br) { bool byl = !(zw == 1 && !ko && walkower); if (byl) { int kasa = zw == 0 ? ko ? 5000 : 3000 : 500; BraxPortfel.Wplac(kasa, "Liga: " + Para(g)); } walkower = false; Przygotowania(); } Zapisz(); okrzyk = 4f; Debug.Log("BRAX_LIGA wynik: " + OpisGali(g) + (ko ? " przez nokaut" : "")); }

    // ---------------- wejście Braxa do klatki ----------------
    int GalaTeraz() { float h = BraxZycie.Godzina; for (int g = 0; g < 3; g++) if (WynG(g) < 0 && Walczy(g, "brax") && h > Godz[g] - .25f && h < Godz[g] + .6f) return g; return -1; }
    bool poFilmie; public string Kontekst(Vector3 p) { if (BraxWejscieMM.Trwa || walka != null || BraxWalkaMM.Aktywna || BraxWyborMM.Otwarty != null || !Gotowa) return ""; int g = GalaTeraz(); if (g < 0) return ""; var m = z.M(Klatka[g]) ?? z.M(Arena[g]); return Vector3.Distance(p, m.srodek) < m.promien + 7f * K && Mathf.Abs(p.y - m.srodek.y) < 5f * K ? "WEJDŹ DO KLATKI · " + Imie(B(g)).ToUpperInvariant() : ""; }
    public bool Wykonaj(Vector3 p) { if (Kontekst(p) == "") return false; int g = GalaTeraz(); if (BraxWejscieMM.Jest && BraxWejscieMM.Jest.Zagraj(g == 2 ? 1 : 2, z.O(B(g)), () => { poFilmie = true; Start_(g, z.M(Klatka[g]) ?? z.M(Arena[g]), true); poFilmie = false; })) return true; Start_(g, z.M(Klatka[g]) ?? z.M(Arena[g]), true); return true; }

    // ---------------- sędzia: gotowe postacie właściciela z gestami i głosem, po jednej na arenę ----------------
    BraxSedzia sedzia; BraxSedziaGali stanowisko; Vector3 matM; float matR, sedziaOd = -99f, koniecOd = -99f; string gest = "", werdykt = "";
    void Sedzia(int g, BraxZycie.Miejsce m)
    {
        Sprzatnij(); int nr = g == 2 ? 1 : 2; foreach (var q in FindObjectsByType<BraxSedziaGali>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (q.arena == nr && q.prefab) stanowisko = q; if (!stanowisko) return; stanowisko.enabled = false; sedzia = Instantiate(stanowisko.prefab, stanowisko.transform, false); sedzia.transform.localPosition = Vector3.back * (.57f * stanowisko.promien); matM = stanowisko.transform.position; matR = stanowisko.promien * Mathf.Abs(stanowisko.transform.lossyScale.x);
        var a = sedzia.GetComponent<AudioSource>(); a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 4f * K; a.maxDistance = 46f * K; sedziaOd = Time.time; koniecOd = -99f; gest = "";
    }
    void Gest(string n) { if (gest == n) return; gest = n; sedzia.Odtworz(n); hala = n == "First" || n == "Second" || n == "Red" || n == "Blue" || n == "Winner"; if (naHali) naHali.Stop(); }
    // zapowiedzi i werdykt idą przez mikrofon na głośniki areny (z pogłosem hali), komendy w walce zwykłym głosem
    AudioSource naHali; bool hala;
    void Mikrofon()
    {
        var a = sedzia.GetComponent<AudioSource>(); a.volume = hala ? .25f : 1f; if (!hala || !a.isPlaying || !a.clip || a.timeSamples <= 0) return; if (!naHali) { var g = new GameObject("Liga | głośniki areny"); naHali = g.AddComponent<AudioSource>(); naHali.playOnAwake = false; naHali.spatialBlend = .75f; naHali.spread = 180f; naHali.rolloffMode = AudioRolloffMode.Linear; naHali.dopplerLevel = 0f; g.AddComponent<AudioHighPassFilter>().cutoffFrequency = 190f; g.AddComponent<AudioLowPassFilter>().cutoffFrequency = 7200f; var e = g.AddComponent<AudioEchoFilter>(); e.delay = 95f; e.decayRatio = .28f; e.wetMix = .22f; e.dryMix = 1f; g.AddComponent<AudioReverbFilter>().reverbPreset = AudioReverbPreset.Arena; }
        if (naHali.isPlaying && naHali.clip == a.clip) return; naHali.minDistance = 26f * K; naHali.maxDistance = 95f * K; naHali.transform.position = matM + Vector3.up * 6.5f * K; naHali.clip = a.clip; naHali.timeSamples = Mathf.Min(a.timeSamples, a.clip.samples - 1); naHali.volume = 1f; naHali.Play();
    }
    void Werdykt(int zw, bool ko) { koniecOd = Time.time; werdykt = ko ? "Winner" : zw == 0 ? "Red" : "Blue"; }
    void Sprzatnij() { if (sedzia) Destroy(sedzia.gameObject); sedzia = null; if (stanowisko) stanowisko.enabled = true; stanowisko = null; }
    void Prowadzi(float dt)
    {
        if (!sedzia) return; float t = Time.time - sedziaOd, k = Time.time - koniecOd; if (koniecOd > 0f && k > 9.5f) { Sprzatnij(); return; }
        if (koniecOd > 0f) Gest(k < 2.5f ? "End" : werdykt); else Gest(t < 3.4f ? "First" : t < 6.8f ? "Second" : t < 8.9f ? "Ready" : t < 11.9f ? "ReadyBlue" : t < 13.6f ? "Fight" : "Watch"); Mikrofon();
        // trzyma się z boku pary i patrzy na nią, nigdy nie stoi między zawodnikami
        if (walka == null || walka.z.Count < 2) return; var a = walka.z[0].P; var b = walka.z[1].P; var c = (a + b) * .5f; var os = Vector3.Cross(Vector3.up, (b - a).normalized); var ja = sedzia.transform.position; if (Vector3.Dot(ja - c, os) < 0f) os = -os; var cel = c + os * 2.35f * K; var od = cel - matM; od.y = 0f; od = Vector3.ClampMagnitude(od, matR - .75f * K); cel = matM + od; cel.y = ja.y; float da = Mathf.Min(Vector3.Distance(ja, a), Vector3.Distance(ja, b)); if ((cel - ja).magnitude > (da < 1.7f * K ? .1f : .9f) * K) sedzia.transform.position = Vector3.MoveTowards(ja, cel, dt * (da < 1.7f * K ? 1.5f : .75f) * K); var p = c - sedzia.transform.position; p.y = 0f; if (p.sqrMagnitude > .1f) sedzia.transform.rotation = Quaternion.Slerp(sedzia.transform.rotation, Quaternion.LookRotation(p), 1f - Mathf.Exp(-dt * 4f));
    }

    // ---------------- publiczność ----------------
    void Tlum(float dt, float h)
    {
        BraxZycie.Miejsce m = null; for (int g = 0; g < 3; g++) if (Jest_(g) && h > Godz[g] - .4f && h < Godz[g] + .7f) m = z.M(Arena[g]); if (!tlum) { tlum = new GameObject("Liga | publiczność").AddComponent<AudioSource>(); tlum.loop = true; tlum.spatialBlend = 1f; tlum.rolloffMode = AudioRolloffMode.Linear; tlum.minDistance = 14f; tlum.maxDistance = 62f * K; tlum.volume = 0f; tlum.dopplerLevel = 0f; }
        okrzyk = Mathf.Max(0f, okrzyk - dt); bool blisko = m != null && z.OdlKamery(m.srodek) < 70f * K; if (blisko && !tlum.isPlaying) { tlum.clip = BraxGlosy.Tlum; tlum.transform.position = m.srodek + Vector3.up * 3f; tlum.Play(); } tlum.volume = Mathf.MoveTowards(tlum.volume, blisko ? walka != null || okrzyk > 0f ? .85f : .4f : 0f, dt * .5f); if (!blisko && tlum.isPlaying && tlum.volume <= 0f) tlum.Stop();
        if (blisko && walka != null && m != null) foreach (var o in m.osoby) if (o.Widoczna && o.co == "kibic" && !o.Siedzaca && !o.Idzie) { o.PatrzW(m.srodek); if (o.cialo.Nazwa != "Wiwat" && o.Ziarno % 3 == 0) o.cialo.Graj("Wiwat", .4f); }
    }
}
#endif
