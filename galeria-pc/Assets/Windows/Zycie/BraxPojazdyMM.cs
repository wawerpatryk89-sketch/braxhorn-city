#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;

// AUTA MIESZKAŃCÓW, TAKSÓWKI I AUTOBUS. Ruch liczy BraxUlice (prawy pas, światła, ustępowanie, krawężnik), tu są nadwozia, koła i ludzie: kto ma auto,
// wychodzi z domu, podchodzi do niego, wsiada, jedzie, parkuje najbliżej celu i resztę idzie. Taksówkami jeżdżą Heniek i Ali: wożą mieszkańców i Braxa.
[DefaultExecutionOrder(-55), DisallowMultipleComponent]
public sealed class BraxPojazdyMM : MonoBehaviour, IBraxInterakcja
{
    [Serializable] public sealed class Woz
    {
        public Transform t; public string nazwa = "", wlasciciel = ""; public int rodzaj, cena = 20; public bool limuzyna; public Transform[] kola = new Transform[0]; public Transform kierownica; public float promien = .34f, dl = 4.6f, szer = 1.95f; public Vector3 fotel; public Vector3[] miejsca = new Vector3[0]; public GameObject[] kogut = new GameObject[0]; public Transform[] drzwi = new Transform[0]; public Vector3[] drzwiRuch = new Vector3[0]; public float znak = 1f;
        [NonSerialized] public Vector3[] os, gora; [NonSerialized] public BraxUlice.Auto a; [NonSerialized] public int slot = -1; [NonSerialized] public BraxOsoba kierowca; [NonSerialized] public Kurs kurs; [NonSerialized] public float obrot, skret, czeka; [NonSerialized] public Quaternion[] baza; [NonSerialized] public Quaternion kierBaza; [NonSerialized] public AudioSource silnik; [NonSerialized] public bool widoczny = true; [NonSerialized] public int stoisko; [NonSerialized] public bool syrena, myjnia; [NonSerialized] public Vector3[] drzwi0; [NonSerialized] public float otwarte, brud;
    }
    public sealed class Kurs { public BraxOsoba o; public Woz w; public int faza; public Vector3 cel, od; public int slot = -1; public float t, czeka; public bool taxi, gracz; public Quaternion odR; }
    public static BraxPojazdyMM Jest { get; private set; } public Woz[] wozy = new Woz[0]; public Vector4[] postoje = new Vector4[0]; public Vector3[] stopy = new Vector3[0]; public int[] petla = new int[0]; public Material wzor; public BraxCialo[] pasazerowie = new BraxCialo[0]; public string[] pozyPasazerow = new string[0]; public float drogaY;
    public readonly BraxUlice ulice = new BraxUlice(); bool[] zajete; readonly List<Kurs> kursy = new List<Kurs>(); BraxZycie z; Woz bus; int przystanek = -1; BraxSeat fotelGracza; Woz wozGracza; Vector3 lokP; Quaternion lokR; bool gotowe; float nastPrzydzial; AudioClip silnikClip; Woz zamowiona;
    float K => z.K; static BraxGymPlayer Gr => BraxChampionsGry.Gracz; public bool GraczJedzie => wozGracza != null;
    void Awake() { Jest = this; z = GetComponent<BraxZycie>(); BraxRekwizyty.wzor = wzor; } void OnDestroy() { if (Jest == this) Jest = null; } void OnEnable() => BraxInterakcje.Dodaj(this); void OnDisable() => BraxInterakcje.Usun(this);

    // ---------------- miejsca przy krawężniku ----------------
    BraxUlice.Miejsce Slot(int i) { var v = postoje[i]; return new BraxUlice.Miejsce { os = (int)v.x, c = v.y, a = v.z, strona = (int)v.w }; }
    public Vector3 SlotPoz(int i) { var p = ulice.PozMiejsca(Slot(i), out _); return new Vector3(p.x * K, drogaY, p.y * K); }
    public int SlotPrzy(Vector3 p, float dalej = 230f, Predicate<Vector3> war = null) { int b = -1; float bd = dalej * dalej * K * K; for (int i = 0; i < postoje.Length; i++) if (!zajete[i]) { var s = SlotPoz(i); float d = (s.x - p.x) * (s.x - p.x) + (s.z - p.z) * (s.z - p.z); if (d < bd && (war == null || war(s))) { bd = d; b = i; } } return b; }
    public void Postaw(Woz w, int slot) { if (w.slot >= 0) zajete[w.slot] = false; ulice.Usun(w.a); w.slot = slot; zajete[slot] = true; var p = ulice.PozMiejsca(Slot(slot), out var k); w.a.poz = p; w.a.kier = k; w.a.jedzie = false; w.a.zaparkowane = true; Nadwozie(w, 0f); }
    public bool Jedz(Woz w, int slot) { if (slot < 0 || slot == w.slot) return false; var t = ulice.Wyznacz(Slot(w.slot), Slot(slot)); if (t == null) return false; zajete[w.slot] = false; zajete[slot] = true; w.slot = slot; ulice.Ruszaj(w.a, t); return true; }

    void Zacznij()
    {
        gotowe = true; zajete = new bool[postoje.Length]; Swiatla(); ulice.zielone = (nr, os) => { var s0 = swiatla[nr]; return !s0 || s0.Zielone(os); }; ulice.czasPrzystanku = 15f; int nr0 = 0;
        foreach (var w in wozy)
        {
            w.brud = .08f + .6f * Mathf.Repeat(nr0 * .618f, 1f); w.a = new BraxUlice.Auto { id = nr0++, dl = w.dl, szer = w.szer, vmax = w.rodzaj == 2 ? 9.5f : w.rodzaj == 3 ? 17f : 10f + nr0 % 4 * .7f, kto = w }; ulice.auta.Add(w.a); w.baza = new Quaternion[w.kola.Length]; w.os = new Vector3[w.kola.Length]; w.gora = new Vector3[w.kola.Length]; for (int i = 0; i < w.kola.Length; i++) if (w.kola[i]) { w.baza[i] = w.kola[i].localRotation; var ro = w.kola[i].parent; w.os[i] = ro.InverseTransformDirection(w.t.right); w.gora[i] = ro.InverseTransformDirection(w.t.up); } if (w.kierownica) w.kierBaza = w.kierownica.localRotation;
            var o = z.O(w.wlasciciel); w.kierowca = w.rodzaj == 0 ? null : o; if (w.rodzaj == 2) { bus = w; var t = ulice.Petla(petla); ulice.DodajPrzystanki(t, stopy); ulice.Ruszaj(w.a, t); w.a.s = t.Dl * .1f; w.a.poz = t.P(w.a.s); w.a.kier = t.T(w.a.s); continue; }
            Vector3 gdzie = o && z.M(o.dom) != null ? z.M(o.dom).wejscie : z.M("KOMISARIAT") != null ? z.M("KOMISARIAT").wejscie : Vector3.zero; if (w.rodzaj == 1) gdzie = w.limuzyna ? z.M("HOTEL").wejscie : Stoisko(w, nr0); int s = SlotPrzy(gdzie, 900f); if (s >= 0) Postaw(w, s);
        }
        for (int i = 0; i < pasazerowie.Length; i++) if (pasazerowie[i]) pasazerowie[i].Graj(pozyPasazerow[i], 0f, .8f + i % 3 * .15f, true, i * .13f % 1f);
        ulice.przystanek = (a, n) => { if (bus != null && a == bus.a) { przystanek = n; if (wozGracza == bus) MenuPrzystanku(); } };
        Debug.Log("BRAX_ZYCIE auta: " + wozy.Length + ", miejsc przy krawężniku " + postoje.Length + ", przystanków " + (bus != null ? bus.a.t.postoje.Count : 0));
    }
    // sygnalizacja stoi na części skrzyżowań: auta patrzą na tę przy swoim, gdzie indziej jadą według pierwszeństwa
    readonly BraxSwiatloDrogowe[] swiatla = new BraxSwiatloDrogowe[20]; void Swiatla() { int n = 0; foreach (var q in FindObjectsByType<BraxSwiatloDrogowe>(FindObjectsSortMode.None)) { Vector3 c = q.transform.position; if (q.stopSrodek != null && q.stopSrodek.Length > 0) { c = Vector3.zero; foreach (var p in q.stopSrodek) c += p; c /= q.stopSrodek.Length; } for (int i = 0; i < swiatla.Length; i++) if ((BraxUlice.PW(i) - new Vector2(c.x, c.z) / K).sqrMagnitude < 30f * 30f) { swiatla[i] = q; n++; } } Debug.Log("BRAX_ZYCIE sygnalizacja na skrzyżowaniach: " + n); }
    static readonly string[] Stoiska = { "DWORZEC", "HOTEL", "GALERIA", "PULS", "KASYNO", "PROMENADA_S", "SZPITAL" }; Vector3 Stoisko(Woz w, int nr) { w.stoisko = (w.stoisko + nr) % Stoiska.Length; var m = z.M(Stoiska[w.stoisko]); return m != null ? m.wejscie : Vector3.zero; }

    // ---------------- mieszkaniec prosi o przejazd ----------------
    public bool Zabierz(BraxOsoba o, Vector3 cel, Action po)
    {
        if (!gotowe || kursy.Count > 14) return false; Woz w = null; foreach (var q in wozy) if (q.rodzaj == 0 && q.wlasciciel == o.id) w = q; bool taxi = false;
        if (w == null) { if ((o.Ziarno + BraxZycie.Dzien + (int)BraxZycie.Godzina) % 3 != 0) return false; foreach (var q in wozy) if (q.rodzaj == 1 && !q.limuzyna && q.kurs == null && q.kierowca && q.kierowca.wAucie && q != zamowiona && !q.a.jedzie) { w = q; taxi = true; break; } }
        if (w == null || w.kurs != null || w.a.jedzie) return false; int s = SlotPrzy(cel, 190f); if (s < 0) return false;
        o.Przejmij(this); o.UstawStroj(o.stMiasto >= 0 ? o.stMiasto : o.stTrening); var k = new Kurs { o = o, w = w, cel = cel, slot = s, taxi = taxi, faza = taxi ? 10 : 0 }; zajete[s] = true; w.kurs = k; kursy.Add(k);
        if (!taxi) { if (Vector3.Distance(o.transform.position, w.t.position) > 170f * K && !z.Widac(w.t.position)) { int b = SlotPrzy(o.transform.position, 260f, p => !z.Widac(p)); if (b >= 0) Postaw(w, b); } o.Idz(Drzwi(w, false), () => Wsiada(k)); }
        else { int b = SlotPrzy(o.transform.position, 200f); if (b >= 0 && Jedz(w, b)) { } o.Idz(SlotBok(w.slot), () => { k.faza = Mathf.Max(k.faza, 11); }); }
        return true;
    }
    Vector3 Drzwi(Woz w, bool prawe) { var p = w.t.TransformPoint(new Vector3((prawe ? 1f : -1f) * (w.szer * .5f + .75f) * K, 0f, w.fotel.z - (prawe ? .85f * K : .1f * K)) / w.t.lossyScale.x); return BraxZycie.NaSiatce(p, 2.2f, out var q) ? q : p; }
    Vector3 SlotBok(int s) { var m = Slot(s); var p = ulice.PozMiejsca(m, out var k) + BraxUlice.Prawo(k) * 3.4f; var w = new Vector3(p.x * K, drogaY + .16f * K, p.y * K); return BraxZycie.NaSiatce(w, 3f, out var q) ? q : w; }
    void Wsiada(Kurs k) { k.faza = 1; k.t = 0f; k.od = k.o.transform.position; k.odR = k.o.transform.rotation; k.o.wAucie = true; k.o.UstawBryle(false); if (k.o.Widoczna) k.o.cialo.Graj("Siada", .2f, 1.8f, true); }
    void Miejsce(Woz w, int nr, out Vector3 p, out Quaternion r, BraxOsoba o) { var l = nr < 0 ? w.fotel : w.miejsca[Mathf.Min(nr, w.miejsca.Length - 1)]; r = w.t.rotation; p = w.t.TransformPoint(l / w.t.lossyScale.x) - Vector3.up * Biodra(o); }
    static float Biodra(BraxOsoba o) { var c = o.cialo; var r = BraxRuchy.R("Kierowca"); return c && r != null ? (c.biodra0.y + r.h[0].y * c.biodraY) * c.Skala : .6f; }
    void Posadz(BraxOsoba o, Woz w, int nr) { Miejsce(w, nr, out var p, out var r, o); o.transform.SetPositionAndRotation(p, r); if (o.Widoczna) o.cialo.Graj(nr < 0 ? "Kierowca" : "Siedzi", .2f); }

    void Koniec(Kurs k) { kursy.Remove(k); if (k.w != null && k.w.kurs == k) k.w.kurs = null; if (k.o) { k.o.wAucie = false; if (k.o.przejeta == (object)this) k.o.Oddaj(); } if (k.slot >= 0 && (k.w == null || k.w.slot != k.slot)) zajete[k.slot] = false; }
    void Kursy(float dt)
    {
        for (int i = kursy.Count - 1; i >= 0; i--)
        {
            var k = kursy[i]; k.t += dt; if (k.gracz) continue; if (!k.o || k.o.przejeta != (object)this) { k.o = null; Koniec(k); continue; }
            switch (k.faza)
            {
                case 0: if (k.t > 420f) Koniec(k); break;
                case 1: case 12: { int nr = k.taxi ? 1 : -1; Miejsce(k.w, nr, out var p, out var r, k.o); float w = Mathf.SmoothStep(0f, 1f, k.t / (k.o.Widoczna ? .9f : .05f)); k.o.transform.SetPositionAndRotation(Vector3.Lerp(k.od, p, w), Quaternion.Slerp(k.odR, r, w)); if (w >= 1f) { if (!k.taxi && k.w.brud > BraxBrudMM.Umyj && DoMyjni(k.w)) { k.faza = 4; k.t = 0f; break; } zajete[k.slot] = false; if (!Jedz(k.w, k.slot)) { k.slot = -1; Wysiada(k); } else { k.faza = 2; k.t = 0f; } } } break;
                case 4: Posadz(k.o, k.w, -1); if (k.w.a.jedzie && k.t < 600f) { k.czeka = 0f; break; } k.czeka += dt; k.w.brud = Mathf.MoveTowards(k.w.brud, 0f, dt / 14f); if (k.czeka > 16f) { zajete[k.slot] = false; if (Jedz(k.w, k.slot)) { k.faza = 2; k.t = 0f; } else { k.slot = -1; Wysiada(k); } } break;
                case 2: Posadz(k.o, k.w, k.taxi ? 1 : -1); if (!k.w.a.jedzie || k.t > 600f) Wysiada(k); break;
                case 3: { var cel = k.cel; float w = Mathf.SmoothStep(0f, 1f, k.t / .9f); k.o.transform.position = Vector3.Lerp(k.od, cel, w); if (w >= 1f) { k.o.UstawBryle(true); Koniec(k); } } break;
                case 10: if (k.t > 400f) Koniec(k); break;      // taksówka jedzie, pasażer dochodzi
                case 11: if (!k.w.a.jedzie) { k.o.Idz(Drzwi(k.w, true), () => { k.faza = 12; k.t = 0f; k.od = k.o.transform.position; k.odR = k.o.transform.rotation; k.o.wAucie = true; k.o.UstawBryle(false); if (k.w.kierowca) k.w.kierowca.Powiedz("taxi"); }); k.faza = 13; } else if (k.t > 400f) Koniec(k); break;
                case 13: if (k.t > 420f) Koniec(k); break;
            }
        }
    }
    void Wysiada(Kurs k) { k.faza = 3; k.t = 0f; k.od = k.o.transform.position; k.cel = Drzwi(k.w, k.taxi); k.o.wAucie = false; if (k.o.Widoczna) k.o.cialo.Graj(BraxZajecia.Postawa(k.o), .35f); }

    // ---------------- taksówkarze i kierowca autobusu ----------------
    void Zmiany()
    {
        foreach (var w in wozy)
        {
            if (w.rodzaj != 1 && w.rodzaj != 2 || !w.kierowca) continue; var o = w.kierowca; bool praca = o.Teraz().m == "TRASA";
            if (praca && o.przejeta == null && o.gdzie == "TRASA") { if (z.Widac(o.transform.position) && !(w.rodzaj == 1 && Vector3.Distance(o.transform.position, w.t.position) < 6f)) { if (w.rodzaj == 1 && !o.Idzie) { var ww = w; o.Przejmij("zmiana"); o.Idz(Drzwi(w, false), () => { o.Oddaj(); o.gdzie = "TRASA"; o.co = "taxi"; }); } continue; } if (z.Widac(w.t.position) && w.rodzaj == 2) continue; o.Przejmij(this); o.wAucie = true; o.UstawBryle(false); }
            else if (!praca && o.przejeta == (object)this && w.kurs == null && !w.a.jedzie && w.rodzaj == 1) { o.wAucie = false; o.transform.position = Drzwi(w, false); o.UstawBryle(true); o.Oddaj(); }
            else if (!praca && o.przejeta == (object)this && w.rodzaj == 2 && !z.Widac(w.t.position) && wozGracza != w) { o.wAucie = false; o.Przestaw(z.M(o.dom).wejscie); o.Oddaj(); }
        }
    }
    // myjnia stoi przy stacji paliw: auto staje obok, schodzi z niego brud i jedzie dalej
    bool DoMyjni(Woz w) { var m = z.M("STACJA"); if (m == null) return false; int s = SlotPrzy(m.wejscie, 170f); return s >= 0 && Jedz(w, s); }
    bool PrzyMyjni(Woz w) { var m = z.M("STACJA"); return m != null && (w.t.position - m.wejscie).sqrMagnitude < 170f * 170f * K * K; }
    void Taxi(Woz w, float dt)
    {
        if (!w.kierowca || !w.kierowca.wAucie || w.kurs != null || w.a.jedzie || w == zamowiona) return; w.czeka += dt; if (w.myjnia && PrzyMyjni(w)) { w.brud = Mathf.MoveTowards(w.brud, 0f, dt / 14f); if (w.brud <= 0f) w.myjnia = false; } if (w.czeka < (w.limuzyna ? 240f : 55f)) return; w.czeka = 0f; w.myjnia = false; if (w.brud > BraxBrudMM.Umyj && DoMyjni(w)) { w.myjnia = true; return; } int s = SlotPrzy(w.limuzyna ? z.M("HOTEL").wejscie : Stoisko(w, 1 + w.a.id % 2), 160f); if (s >= 0) Jedz(w, s);
    }

    // ---------------- Brax w taksówce i autobusie ----------------
    static readonly (string n, string m)[] Cele = { ("Dworzec", "DWORZEC"), ("Plaża i promenada", "PROMENADA_S"), ("Port i Marina", "PORT"), ("Galeria", "GALERIA"), ("Arena 2", "ARENA2"), ("Champion Arena", "ARENA1"), ("Siłownia", "SILOWNIA"), ("Akademia MMA", "AKADEMIA"), ("Sala bokserska", "BOKS"), ("Kasyno", "KASYNO"), ("PULS", "PRZED_PULS"), ("Dom, T05", "T05"), ("Szpital", "SZPITAL"), ("Komisariat", "KOMISARIAT"), ("Ranczo Wawerów", "RANCZO_DOM"), ("Tor kładów", "TOR"), ("Park", "PARK"), ("Salon aut", "SALON"), ("Hotel", "HOTEL") };
    Woz TaxiPrzy(Vector3 p) { foreach (var w in wozy) if (w.rodzaj == 1 && w.kierowca && w.kierowca.wAucie && w.kurs == null && !w.a.jedzie && (w.t.position - p).sqrMagnitude < 3.6f * 3.6f * K * K) return w; return null; }
    Vector3 DrzwiBusa => bus.t.TransformPoint(new Vector3(bus.szer * .5f * K + .7f * K, 0f, bus.dl * .36f * K) / bus.t.lossyScale.x);
    bool PrzyBusie(Vector3 p) => bus != null && bus.a.naPostoju && bus.kierowca && bus.kierowca.wAucie && (DrzwiBusa - p).sqrMagnitude < 4.2f * 4.2f * K * K;
    public string Kontekst(Vector3 p) { var g = Gr; if (!gotowe || !g || g.championsCar || g.vessel || g.seat || BraxWalkaMM.Aktywna || BraxWyborMM.Otwarty != null) return ""; var tx = TaxiPrzy(p); return tx != null ? tx.limuzyna ? "LIMUZYNA · WSIĄDŹ Z TYŁU" : "TAXI · DOKĄD JEDZIEMY?" : PrzyBusie(p) ? "WSIĄDŹ DO AUTOBUSU" : ""; }
    public bool Wykonaj(Vector3 p) { var w = TaxiPrzy(p); if (w != null) { MenuCeli(w, 0); return true; } if (PrzyBusie(p)) { Wsiadz(bus, bus.miejsca.Length > 0 ? bus.miejsca.Length - 1 : 0); return true; } return false; }
    public void MenuTaxi(BraxOsoba o) { foreach (var w in wozy) if (w.kierowca == o && w.kurs == null) { MenuCeli(w, 0); return; } }
    void MenuCeli(Woz w, int od)
    {
        if (od == 0 && w.kierowca) w.kierowca.Powiedz("taxi", false); var m = new BraxWyborMM { tytul = w.limuzyna ? "LIMUZYNA Z SZOFEREM" : "TAXI", tekst = "Przejazd kosztuje " + w.cena + " zł.", kto = w.t, odl = 8f }; for (int i = od; i < Mathf.Min(od + 6, Cele.Length); i++) { var c = Cele[i]; m.Dodaj(c.n, () => Kursuj(w, c.m)); } m.Dodaj(od + 6 < Cele.Length ? "Dalej…" : "Od początku", () => MenuCeli(w, od + 6 < Cele.Length ? od + 6 : 0)); m.Pokaz();
    }
    void Kursuj(Woz w, string gdzie)
    {
        var m = z.M(gdzie); if (m == null || w.kurs != null) return; int s = SlotPrzy(m.wejscie, 260f); if (s < 0) { BraxChampionsGry.Pokaz("Tam nie ma gdzie stanąć", 3f); return; } if (!BraxPortfel.Zaplac(w.cena, (w.limuzyna ? "Limuzyna: " : "Taxi: ") + m.opis)) { BraxChampionsGry.Pokaz("Nie masz " + w.cena + " zł na przejazd", 3f); return; }
        if (!Wsiadz(w, 1)) return; w.kurs = new Kurs { gracz = true, w = w, slot = -1 }; kursy.Add(w.kurs); if (!Jedz(w, s)) Wysiadz(); else BraxChampionsGry.Pokaz("Jedziemy: " + m.opis + ". E zmienia widok", 4f);
    }
    bool Wsiadz(Woz w, int nr)
    {
        var g = Gr; if (!g || g.seat || w.miejsca.Length == 0) return false; if (!fotelGracza) { var o = new GameObject("Życie | fotel Braxa"); fotelGracza = o.AddComponent<BraxSeat>(); fotelGracza.enabled = false; }
        var t = fotelGracza.transform; t.SetParent(w.t, false); t.localPosition = w.miejsca[Mathf.Min(nr, w.miejsca.Length - 1)] / w.t.lossyScale.x; t.localRotation = Quaternion.identity; fotelGracza.label = w.rodzaj == 2 ? "AUTOBUS" : "TAXI"; fotelGracza.surfaceY = t.position.y - .1f * K; fotelGracza.enabled = true; fotelGracza.Use(g); if (g.seat != fotelGracza) { fotelGracza.enabled = false; return false; }
        fotelGracza.pojazd = w.t; fotelGracza.oczy = new Vector3(0f, .65f, .12f) * K; lokP = w.t.InverseTransformPoint(g.transform.position); lokR = Quaternion.Inverse(w.t.rotation) * g.transform.rotation; wozGracza = w; return true;
    }
    public void Wysiadz() { var g = Gr; var w = wozGracza; wozGracza = null; if (w == null) return; if (w.kurs != null && w.kurs.gracz) { kursy.Remove(w.kurs); w.kurs = null; } var p = w.rodzaj == 2 ? DrzwiBusa + w.t.right * .6f * K : Drzwi(w, true); if (BraxZycie.NaSiatce(p, 4f, out var q)) p = q; if (fotelGracza.Occupied) fotelGracza.Leave(); fotelGracza.enabled = false; fotelGracza.transform.SetParent(null, true); if (g) g.TravelTo(p + Vector3.up * .08f, w.t.eulerAngles.y + 90f); }
    void MenuPrzystanku() { var m = new BraxWyborMM { tytul = "PRZYSTANEK", tekst = "Autobus stoi piętnaście sekund." }; m.Dodaj("Wysiadam", Wysiadz); m.Dodaj("Jadę dalej", () => { }); m.Pokaz(13f); }
    /// <summary>taxi pod nogi: przyjeżdża na najbliższe wolne miejsce przy krawężniku</summary>
    public void Zamow() { var g = Gr; if (!g || GraczJedzie || !gotowe) return; Woz w = null; float bd = 1e9f; foreach (var q in wozy) if (q.rodzaj == 1 && !q.limuzyna && q.kurs == null && q.kierowca && q.kierowca.wAucie && !q.a.jedzie) { float d = (q.t.position - g.transform.position).sqrMagnitude; if (d < bd) { bd = d; w = q; } } if (w == null) { BraxChampionsGry.Pokaz("Wszystkie taksówki są w trasie", 3f); return; } int s = SlotPrzy(g.transform.position, 160f); if (s < 0) { BraxChampionsGry.Pokaz("Podejdź bliżej ulicy", 3f); return; } zamowiona = w; w.czeka = 0f; Jedz(w, s); BraxChampionsGry.Pokaz("Taksówka jedzie do ciebie", 4f); }

    // ---------------- co klatkę ----------------
    void Update()
    {
        float dt = Time.deltaTime; var g = Gr; if (dt <= 0f || !g || g.Wstrzymany || z.Gracz == null) return; if (!gotowe) Zacznij(); dt = Mathf.Min(dt, .1f);
        if (Input.GetKeyDown(KeyCode.T) && BraxWyborMM.Otwarty == null) Zamow(); if (zamowiona != null && !zamowiona.a.jedzie) { zamowiona.czeka += dt; if (zamowiona.kurs != null || zamowiona.czeka > 60f) { zamowiona.czeka = 0f; zamowiona = null; } }
        ulice.piesi.Clear(); void P(Vector3 q, float r, bool gr) => ulice.piesi.Add(new BraxUlice.Przeszkoda { p = new Vector2(q.x / K, q.z / K), r = r, gracz = gr });
        if (wozGracza == null && Mathf.Abs(g.transform.position.y - drogaY) < 4f) P(g.transform.position, g.championsCar ? 1.5f : .45f, true); if (g.championsCar) { P(g.transform.position + g.transform.forward * 1.6f * K, 1.1f, true); P(g.transform.position - g.transform.forward * 1.6f * K, 1.1f, true); }
        foreach (var o in z.osoby) if (o && o.Widoczna && !o.wAucie && o.transform.position.y < drogaY + 1f) P(o.transform.position, .4f, false); if (patrol) P(patrol.position, 1.4f, false); else if (Time.time > szukPatrolu) { szukPatrolu = Time.time + 6f; var q = FindAnyObjectByType<BraxPatrolMiasta>(); if (q) patrol = q.transform; }
        int kr = Mathf.CeilToInt(dt / .05f); for (int i = 0; i < kr; i++) ulice.Jedz(dt / kr);
        nastPrzydzial -= dt; if (nastPrzydzial <= 0f) { nastPrzydzial = .7f; Zmiany(); foreach (var w in wozy) if (w.rodzaj >= 2 && w.brud > .3f && !w.a.jedzie && !z.Widac(w.t.position) || w.rodzaj == 2 && w.brud > .45f && !z.Widac(w.t.position)) w.brud = .05f; } foreach (var w in wozy) { if (w.rodzaj == 1) Taxi(w, dt); Nadwozie(w, dt); if (w.kierowca && w.kierowca.wAucie && w.kierowca.przejeta == (object)this) Posadz(w.kierowca, w, -1); } Kursy(dt);
        if (wozGracza != null) { if (!g.seat || g.seat != fotelGracza) { var w = wozGracza; wozGracza = null; if (w.kurs != null && w.kurs.gracz) { kursy.Remove(w.kurs); w.kurs = null; } fotelGracza.enabled = false; } else { g.transform.SetPositionAndRotation(wozGracza.t.TransformPoint(lokP), wozGracza.t.rotation * lokR); if (wozGracza.rodzaj == 1 && !wozGracza.a.jedzie) { if (wozGracza.kierowca) wozGracza.kierowca.Powiedz("taxi", false); Wysiadz(); } } }
    }
    Transform patrol; float szukPatrolu;

    void Nadwozie(Woz w, float dt)
    {
        var a = w.a; var p = new Vector3(a.poz.x * K, drogaY, a.poz.y * K); float odl = z.OdlKamery(p); bool wid = odl < 420f && !(w.rodzaj == 2 && (!w.kierowca || !w.kierowca.wAucie)); if (wid != w.widoczny) { w.widoczny = wid; w.t.gameObject.SetActive(wid); }
        var kr = new Vector3(a.kier.x, 0f, a.kier.y); var q = Quaternion.LookRotation(kr); float zm = dt > 0f && a.v > .3f ? Vector3.SignedAngle(w.t.forward, kr, Vector3.up) / (a.v * dt) : 0f; w.t.SetPositionAndRotation(p, q); if (!wid || dt <= 0f || odl > 160f) return;
        w.obrot = Mathf.Repeat(w.obrot + a.v * dt / Mathf.Max(.2f, w.promien) * Mathf.Rad2Deg, 360f); float cel = Mathf.Clamp(zm * w.dl * .6f, -34f, 34f); w.skret = Mathf.Lerp(w.skret, cel, 1f - Mathf.Exp(-dt * 8f));
        for (int i = 0; i < w.kola.Length; i++) if (w.kola[i]) w.kola[i].localRotation = (i < 2 ? Quaternion.AngleAxis(w.skret, w.gora[i]) : Quaternion.identity) * Quaternion.AngleAxis(w.obrot, w.os[i]) * w.baza[i];
        if (w.drzwi.Length > 0) { if (w.drzwi0 == null) { w.drzwi0 = new Vector3[w.drzwi.Length]; for (int i = 0; i < w.drzwi.Length; i++) w.drzwi0[i] = w.drzwi[i].localPosition; } w.otwarte = Mathf.MoveTowards(w.otwarte, a.naPostoju && a.postoj > 1.6f ? 1f : 0f, dt * .9f); float o = Mathf.SmoothStep(0f, 1f, w.otwarte); for (int i = 0; i < w.drzwi.Length; i++) w.drzwi[i].localPosition = w.drzwi0[i] + new Vector3(w.drzwiRuch[i].x * Mathf.Min(1f, o * 4f), 0f, w.drzwiRuch[i].z * o); }
        if (!w.silnik && odl < 60f) { w.silnik = w.t.gameObject.AddComponent<AudioSource>(); w.silnik.clip = Silnik(); w.silnik.loop = true; w.silnik.spatialBlend = 1f; w.silnik.minDistance = 3f; w.silnik.maxDistance = 55f; w.silnik.rolloffMode = AudioRolloffMode.Linear; w.silnik.dopplerLevel = .4f; w.silnik.playOnAwake = false; }
        if (w.silnik) { bool gra = a.jedzie || w.rodzaj == 2; w.silnik.volume = Mathf.MoveTowards(w.silnik.volume, gra ? .16f + a.v * .022f : 0f, dt * .5f); w.silnik.pitch = (w.rodzaj == 2 ? .55f : .8f) + a.v * .055f; if (gra && !w.silnik.isPlaying) w.silnik.Play(); else if (!gra && w.silnik.volume <= 0f && w.silnik.isPlaying) w.silnik.Stop(); if (a.trabi) BraxGlosy.Zagraj(Klakson(), p + Vector3.up, .5f, 1f, 60f); }
        for (int i = 0; i < w.kogut.Length; i++) if (w.kogut[i]) { bool sw = w.syrena && ((int)(Time.time * 7f) + i) % 2 == 0; if (w.kogut[i].activeSelf != sw) w.kogut[i].SetActive(sw); }
    }
    static AudioClip silnikC, klaksonC;
    static AudioClip Silnik() { if (silnikC) return silnikC; const int sr = 22050; int n = sr * 2; var x = new float[n]; var r = new System.Random(3); float lp = 0f; for (int i = 0; i < n; i++) { float t = i / (float)sr, s = 0f; for (int k = 1; k <= 9; k++) s += Mathf.Sin(2f * Mathf.PI * 38f * k * t + k * k) / k * (k % 2 == 0 ? 1f : .55f); lp += (((float)r.NextDouble() * 2f - 1f) - lp) * .12f; x[i] = s * .22f + lp * .5f * Mathf.Min(1f, Mathf.Min(i, n - i) / 800f); } silnikC = AudioClip.Create("silnik", n, 1, sr, false); silnikC.SetData(x, 0); return silnikC; }
    static AudioClip Klakson() { if (klaksonC) return klaksonC; const int sr = 22050; int n = (int)(sr * .45f); var x = new float[n]; for (int i = 0; i < n; i++) { float t = i / (float)sr, e = Mathf.Min(1f, t * 60f) * Mathf.Min(1f, (.45f - t) * 25f); float s = 0f; for (int k = 1; k < 7; k++) s += (Mathf.Sin(2f * Mathf.PI * 415f * k * t) + Mathf.Sin(2f * Mathf.PI * 520f * k * t)) / k; x[i] = s * .14f * e; } klaksonC = AudioClip.Create("klakson", n, 1, sr, false); klaksonC.SetData(x, 0); return klaksonC; }
}
#endif
