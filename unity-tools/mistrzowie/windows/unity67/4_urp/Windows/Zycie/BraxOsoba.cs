#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.AI;

// JEDEN MIESZKANIEC: plan dnia, chodzenie, zajęcia, strój. Blisko gracza idzie naprawdę (NavMeshAgent omija ludzi i ściany), daleko tylko przesuwa się po tej
// samej drodze. Zawsze patrzy tam, dokąd idzie; ruch nóg ma tempo z prędkości, więc stopy się nie ślizgają. Znika i pojawia się wyłącznie poza wzrokiem gracza.
[DisallowMultipleComponent]
public sealed class BraxOsoba : MonoBehaviour
{
    public string id, imie, charakter, rola, dom, autoModel, chod = "Chod1", glos = "m1", opis, warunek; public float ton = 1f, wzrost = 1.78f; public string[] dni = new string[3];
    public BraxCialo[] ciala = new BraxCialo[0]; public int stMiasto = -1, stTrening = -1, stPlaza = -1; public Texture2D portret;
    public enum Stan { Ukryta, Czeka, Idzie, Siada, Zajeta, Oddana }
    public struct Poz { public float h; public string m, a; }

    [NonSerialized] public Stan stan = Stan.Ukryta; [NonSerialized] public BraxZycie z; [NonSerialized] public BraxCialo cialo; [NonSerialized] public string gdzie = "", co = ""; [NonSerialized] public float kwestiaZa = 6f; [NonSerialized] public BraxZycie.Miejsce miejsce;
    /// <summary>kto teraz kieruje postacią zamiast planu (walka, ekipa, liga, auto); null = plan dnia</summary>
    [NonSerialized] public object przejeta; public bool Widoczna { get; private set; }
    [NonSerialized] public BraxOsoba para; [NonSerialized] public string odKtoregoMiejsca = "", wpuszczony = ""; [NonSerialized] public float ekipaCo; [NonSerialized] public float odKiedy;
    Poz[][] plan; NavMeshAgent agent; CapsuleCollider bryla; readonly List<Vector3> droga = new List<Vector3>(); int rog; NavMeshPath sciezka; Vector3 cel; bool wDrodze, dokladna, czekaDrogi; Action poDojsciu; float predkosc = 1.35f, szybciej = 1f, nastPlan, stoi, zmiana, ukryjZa; int punkt = -1, siedz = -1, krok, proby, ziarno; string ruchChodu, ostatnie = ""; AudioSource audio_; float yawCel; bool mamYaw; BraxSeat zablokowane; float wstaje; bool wstajeKrz; Vector3 wstOd, wstDo;
    static readonly List<Vector3> tmp = new List<Vector3>();
    public float K => z ? z.K : 1.2944444f; public AudioSource Glos => audio_; public bool Idzie => wDrodze; public int Ziarno => ziarno;
    public Vector3 Glowa => cialo && Widoczna ? cialo.GlowaPoz : transform.position + Vector3.up * wzrost * K * .93f;

    // ---------------- początek ----------------
    static Poz[] Czytaj(string s)
    {
        var c = s.Split(';'); var p = new Poz[c.Length]; for (int i = 0; i < c.Length; i++) { var f = c[i].Trim().Split(' '); p[i] = new Poz { h = float.Parse(f[0], CultureInfo.InvariantCulture), m = f[1], a = f[2] }; }
        return p;
    }
    public void Start_(BraxZycie zycie)
    {
        z = zycie; plan = new Poz[dni.Length][]; for (int i = 0; i < dni.Length; i++) plan[i] = TylkoSale(Czytaj(dni[i]), i); ziarno = 7; foreach (char q in id) ziarno = (ziarno * 31 + q) % 9973;
        agent = GetComponent<NavMeshAgent>(); bryla = GetComponent<CapsuleCollider>(); sciezka = new NavMeshPath(); predkosc = (1.22f + ziarno % 7 * .045f) * K; agent.enabled = false; nastPlan = .2f + ziarno % 50 * .02f;
        audio_ = gameObject.AddComponent<AudioSource>(); audio_.spatialBlend = 1f; audio_.minDistance = 2.2f * K; audio_.maxDistance = 22f * K; audio_.rolloffMode = AudioRolloffMode.Linear; audio_.playOnAwake = false; audio_.dopplerLevel = 0f; audio_.priority = 90;
        foreach (var c in ciala) if (c) c.gameObject.SetActive(false);
        NaMiejsce();
    }
    /// <summary>od razu tam, gdzie wypada o tej godzinie (start gry, sen Braxa)</summary>
    public void NaMiejsce()
    {
        if (przejeta != null) return; Zwolnij(); wstaje = 0f; wDrodze = czekaDrogi = false; ukryjPotem = null; gdzie = co = ""; var t = BraxLigaMM.Zmien(this, Teraz()); Zlecenie(t); if (miejsce != null && !przejetaTrasa) { Vector3 p = CelMiejsca(); Przestaw(p); wDrodze = false; Zacznij(); }
    }
    // Właściciel 26.12.2026, 15:34: zawodnik ubrany tylko do walki (Nina na boso, Danny w spodenkach) nie chodzi po mieście, sklepach ani knajpach. Do czasu, aż dostanie zwykłe ubranie,
    // można go spotkać tylko na salach i na arenie, a między nimi nikt go nie widzi. Gdy w scenie pojawi się strój miejski, zakaz znika sam.
    public bool BezUbrania => rola == "zawodnik" && (stMiasto < 0 || stMiasto >= ciala.Length || stTrening >= 0 && stTrening < ciala.Length && ciala[stMiasto] && ciala[stTrening] && ciala[stMiasto].model == ciala[stTrening].model);
    static readonly string[] Sale = { "BOKS", "AKADEMIA", "SILOWNIA" };
    static bool Sala(string m) => m == "BOKS" || m == "AKADEMIA" || m == "SILOWNIA" || m == "ARENA1" || m == "ARENA2";
    Poz[] TylkoSale(Poz[] d, int dzien)
    {
        if (!BezUbrania) return d; int los = 3; foreach (char q in id) los = (los * 31 + q) % 997;
        for (int i = 0; i < d.Length; i++)
        {
            if (Sala(d[i].m) || d[i].m == dom) continue; if (d[i].h >= 19f || d[i].h < 6.5f) { d[i].m = dom; d[i].a = d[i].h >= 21f ? "spi" : "dom"; continue; }
            string m = Sale[(los + dzien + i) % 3]; if (i > 0 && d[i - 1].m == m) m = Sale[(los + dzien + i + 1) % 3]; d[i].m = m; d[i].a = i % 3 == 2 ? "rozmawia" : m == "SILOWNIA" ? "trening" : i % 2 == 0 ? "worek" : "sparing";
        }
        return d;
    }
    public Poz Teraz() { var d = plan[BraxZycie.Dzien % plan.Length]; float h = BraxZycie.Godzina; int i = d.Length - 1; while (i > 0 && d[i].h > h) i--; return d[i]; }
    public Poz Nastepne() { var d = plan[BraxZycie.Dzien % plan.Length]; foreach (var p in d) if (p.h > BraxZycie.Godzina) return p; return plan[(BraxZycie.Dzien + 1) % plan.Length][0]; }
    public Poz[] PlanDnia(int dzien) => plan[dzien % plan.Length];
    bool przejetaTrasa => gdzie == "TRASA" || gdzie == "JACHT" || gdzie == "MOTOROWKA";

    // ---------------- plan ----------------
    void Zlecenie(Poz p)
    {
        if (p.m == gdzie && p.a == co) return; Zwolnij(); gdzie = odKtoregoMiejsca = p.m; co = p.a; miejsce = z.M(p.m); odKiedy = Time.time;      // najpierw wstaje ze starego miejsca, dopiero potem ma nowe
        krok = 0; Stroj();
        if (przejetaTrasa) { stan = Stan.Czeka; return; }                                     // auta i łodzie zabierają kierowcę same (BraxPojazdyMM, BraxMorzeMM)
        if (miejsce == null) { Debug.LogWarning("BRAX_ZYCIE " + id + ": nieznane miejsce " + p.m); return; }
        IdzDoMiejsca();
    }
    void Zwolnij()
    {
        if (Widoczna && cialo && stan == Stan.Zajeta && (siedz >= 0 || cialo.Nazwa.StartsWith("Le") || cialo.Nazwa == "Spi" || cialo.Nazwa == "SiedziPlaza")) { wstaje = .9f; wstajeKrz = siedz >= 0; wstOd = transform.position; if (wstajeKrz) wstDo = miejsce.siedzenia[siedz].dojscie; cialo.Graj(BraxZajecia.Postawa(this), .8f); }
        else if (siedz >= 0 && stan == Stan.Zajeta) transform.position = miejsce.siedzenia[siedz].dojscie;
        if (punkt >= 0 || siedz >= 0) z.Zwolnij(this); punkt = siedz = -1; if (para) { if (para.para == this) para.para = null; para = null; }
        if (zablokowane) { zablokowane.enabled = true; zablokowane = null; }
        if (miejsce != null) miejsce.osoby.Remove(this); BraxRekwizyty.Zdejmij(this); if (cialo) cialo.maPatrzec = false;
    }
    Vector3 CelMiejsca()
    {
        if (miejsce.Dom || miejsce.punkty.Length == 0) return miejsce.wejscie;
        bool lez = co == "opala" || co == "leniuchuje"; if (BraxZajecia.Siedzi(co) || lez) { siedz = z.Siedzenie(miejsce, this, ziarno + BraxZycie.Dzien, lez); if (siedz >= 0) return miejsce.siedzenia[siedz].dojscie; }
        if (co == "rozmawia" || co == "sparing") foreach (var o in miejsce.osoby) if (o != this && o.co == co && !o.para && !o.wDrodze && o.przejeta == null) { para = o; o.para = this; return Sasiad(o.transform.position, o.transform.forward, co == "sparing" ? 1.9f : 1.15f); }
        if (co == "kolejka") { for (int i = 0; i < miejsce.punkty.Length; i++) if (!miejsce.zajPunkt[i] || miejsce.zajPunkt[i] == this) { miejsce.zajPunkt[i] = this; punkt = i; return miejsce.punkty[i]; } }
        punkt = z.Punkt(miejsce, this, ziarno + BraxZycie.Dzien * 3 + krok); return punkt < 0 ? miejsce.wejscie : miejsce.punkty[punkt];
    }
    Vector3 Sasiad(Vector3 p, Vector3 f, float d) { return BraxZycie.NaSiatce(p + f * d * K, 1.2f, out var w) ? w : p + f * d * K; }
    public void IdzDoMiejsca()
    {
        if (miejsce == null) return; miejsce.osoby.Add(this); var c = CelMiejsca(); float d = Vector3.Distance(transform.position, c);
        // w samych spodenkach nikt nie idzie przez miasto: jedzie autem, czyli znika tu i pojawia się na miejscu, gdy nikt nie patrzy
        bool goly = BezUbrania || stMiasto < 0 && !miejsce.lekko; if (d > 260f && !goly && BraxPojazdyMM.Jest && BraxPojazdyMM.Jest.Zabierz(this, c, () => { Zacznij(); })) return;
        if (BezUbrania ? d > 18f * K : stMiasto < 0 && d > 120f) { StanUkryj(() => { Przestaw(c); Zacznij(); }); return; }
        Idz(c, Zacznij, co == "biega" ? 2.3f : 1f);
    }
    void StanUkryj(Action potem) { stan = Stan.Czeka; ukryjPotem = potem; }
    Action ukryjPotem;

    /// <summary>Strój na to miejsce: kąpielowy tylko na plaży, treningowy na sali, poza tym ubranie.</summary>
    void Stroj()
    {
        int s = stMiasto; bool plaza = gdzie == "PLAZA" || gdzie == "PLAZA2" || gdzie == "MORZE" || gdzie == "SIATKA" || gdzie == "DJ_PLAZA";
        if (plaza && stPlaza >= 0) s = stPlaza; else if (stTrening >= 0 && (co == "trening" || co == "worek" || co == "sparing" || co == "walka" || co == "biega")) s = stTrening; else if (s < 0) s = stPlaza >= 0 ? stPlaza : stTrening;
        if (s >= 0) nowyStroj = s; if (cialo == null) UstawStroj(nowyStroj);
    }
    int nowyStroj = -1;
    public void UstawStroj(int s)
    {
        if (s < 0 || s >= ciala.Length || cialo == ciala[s]) return; string r = cialo ? cialo.Nazwa : ""; float c = cialo ? cialo.Czas / Mathf.Max(.01f, cialo.Dlugosc) : 0f; if (cialo) cialo.gameObject.SetActive(false);
        cialo = ciala[s]; nowyStroj = s; Widoczna = false; if (r != "") cialo.Graj(r, 0f, 1f, true, c);
    }

    // ---------------- pętla ----------------
    public void Tick(float dt)
    {
        float odl = z.OdlKamery(transform.position); bool rysuj = stan != Stan.Ukryta && !schowana && odl < 165f && !(stan == Stan.Zajeta && miejsce != null && miejsce.Wnetrze && odl > 64f * K);
        // przebranie się, gdy nikt nie widzi (albo we wnętrzu szatni)
        if (nowyStroj >= 0 && cialo != ciala[nowyStroj] && (!Widoczna || !z.Widac(transform.position) || odl > 60f)) UstawStroj(nowyStroj);
        if (cialo && rysuj != Widoczna) { Widoczna = rysuj; cialo.gameObject.SetActive(rysuj); bryla.enabled = rysuj && !wAucie; if (rysuj && cialo.Nazwa == "") cialo.Graj("Stoi1", 0f); }
        if (cialo) cialo.dokladnosc = odl < 16f ? 2 : odl < 48f ? 1 : 0;
        if (przejeta != null) { if (wDrodze) Marsz(dt, odl); return; }
        // wstaje z krzesła albo ręcznika, dopiero potem rusza
        if (wstaje > 0f) { wstaje -= dt; float w = Mathf.SmoothStep(0f, 1f, 1f - wstaje / .9f); if (wstajeKrz) transform.position = Vector3.Lerp(wstOd, wstDo, w); if (wstaje > 0f) return; }
        nastPlan -= dt; if (nastPlan <= 0f) { nastPlan = .8f; Zlecenie(BraxLigaMM.Zmien(this, Teraz())); }
        if (ukryjPotem != null) { if (!z.Widac(transform.position) && !z.Widac(z.M(gdzie) != null ? z.M(gdzie).srodek : transform.position)) { var a = ukryjPotem; ukryjPotem = null; a(); } else BraxZajecia.Czekaj(this); return; }
        if (wDrodze) Marsz(dt, odl); else if (stan == Stan.Zajeta) BraxZajecia.Tick(this, dt); else if (stan == Stan.Siada) SiadajTick(dt);
        Obrot(dt);
    }
    [NonSerialized] public bool schowana, wAucie;

    // ---------------- chodzenie ----------------
    public void Idz(Vector3 dokad, Action po = null, float jakSzybko = 1f)
    {
        cel = dokad; poDojsciu = po; szybciej = jakSzybko; stan = Stan.Idzie; wDrodze = true; dokladna = gonitwa = false; proby = 0; stoi = czekaj = 0f; rog = 0; droga.Clear(); mamYaw = false; ruchChodu = jakSzybko > 1.6f ? (glos == "k1" ? "Trucht" : jakSzybko > 2.6f ? "BiegT" : "Trucht") : chod;
        if (!czekaDrogi) { czekaDrogi = true; z.kolejka.Enqueue(this); }
    }
    /// <summary>pogoń: cel zmienia się co chwilę, więc droga jest tylko poprawiana, bez zatrzymania</summary>
    public void Gon(Vector3 dokad, float jednostekNaSekunde) { float t = jednostekNaSekunde * K / predkosc; if (!wDrodze || !agent.enabled) { Idz(dokad, null, t); gonitwa = true; ruchChodu = "BiegT"; return; } gonitwa = true; if ((dokad - transform.position).sqrMagnitude > BLISKO * BLISKO && (droga.Count == 0 || (droga[droga.Count - 1] - dokad).sqrMagnitude > 30f * 30f)) { cel = dokad; szybciej = t; if (!czekaDrogi) Przelicz(); return; } cel = dokad; szybciej = t; dokladna = false; poDojsciu = null; }
    public void Stoj() { wDrodze = false; if (agent.enabled) agent.enabled = false; }
    public void PoliczDroge()
    {
        czekaDrogi = false; if (!wDrodze) return; droga.Clear(); rog = 0; dokladna = false;
        BraxZycie.NaSiatce(transform.position, 3f, out var a); if (!BraxZycie.NaSiatce(cel, 3f, out var b)) b = cel;
        // blisko: jedna droga po siatce; daleko albo gdy siatka oddaje drogę urwaną: przez sieć dróg miasta
        bool jest = (a - b).sqrMagnitude < BLISKO * BLISKO && NavMesh.CalculatePath(a, b, NavMesh.AllAreas, sciezka) && sciezka.status == NavMeshPathStatus.PathComplete; if (!jest && z.siec.Trasa(a, b, droga)) { niepelna = false; return; } droga.Clear();
        if ((jest || NavMesh.CalculatePath(a, b, NavMesh.AllAreas, sciezka)) && sciezka.corners.Length > 0) { droga.AddRange(sciezka.corners); if (sciezka.status != NavMeshPathStatus.PathComplete) droga.Add(cel); else droga.Add(b); }
        else { droga.Add(a); droga.Add(cel); }
        niepelna = sciezka.status != NavMeshPathStatus.PathComplete;
    }
    const float BLISKO = 90f; bool niepelna, gonitwa, etapOstatni = true; Vector3 etap; float czekaj;
    /// <summary>dokąd teraz: blisko prosto do celu, daleko do punktu 45 m dalej na wyznaczonej drodze (jedno wyszukanie na siatce nie sięga przez całe miasto)</summary>
    Vector3 Etap()
    {
        var p = transform.position; etapOstatni = true; if (gonitwa && (cel - p).sqrMagnitude < BLISKO * BLISKO) return cel;
        int naj = Mathf.Min(rog, droga.Count - 1); float nd = 1e9f; for (int i = naj; i < droga.Count && i < rog + 14; i++) { float d = (droga[i] - p).sqrMagnitude; if (d < nd) { nd = d; naj = i; } }
        rog = naj; float l = Mathf.Sqrt(nd); while (rog < droga.Count - 1 && l < 45f * K) { l += Vector3.Distance(droga[rog], droga[rog + 1]); rog++; }
        if (rog >= droga.Count - 1) return cel; etapOstatni = false; return droga[rog];
    }
    void Marsz(float dt, float odl)
    {
        if (droga.Count == 0) return; bool blisko = odl < 85f && Widoczna; float v = predkosc * szybciej;
        if (blisko)
        {
            if (!agent.enabled) { if (BraxZycie.NaSiatce(transform.position, 2f, out var p)) transform.position = p; agent.enabled = true; dokladna = false; if (!agent.isOnNavMesh) { agent.enabled = false; Prosto(dt, v); return; } }
            if (!dokladna) { dokladna = true; var e = Etap(); if (!etapOstatni && (e - etap).sqrMagnitude < 1f) proby++; else if (!etapOstatni) proby = 0; etap = e; agent.SetDestination(e); if (proby > 4) { Dalej(); return; } }
            var vel = agent.velocity; vel.y = 0f; var chce = agent.desiredVelocity; chce.y = 0f; float m = vel.magnitude;
            // najpierw obrót, potem pełny krok: postać nigdy nie idzie bokiem ani tyłem
            if (chce.sqrMagnitude > .01f) Skret(Quaternion.LookRotation(chce), dt, 7f); float zg = chce.sqrMagnitude > .01f ? Vector3.Dot(transform.forward, chce.normalized) : 1f; agent.speed = v * Mathf.Clamp(zg, .12f, 1f);
            Chod(Vector3.Dot(vel, transform.forward));
            if (!agent.pathPending && !etapOstatni && agent.remainingDistance < 7f * K) { dokladna = false; if ((etap - transform.position).sqrMagnitude < 100f * K * K) return; }      // etap przechodzi w następny bez zatrzymania
            else if (!agent.pathPending && agent.remainingDistance < .45f + agent.stoppingDistance) { if (agent.pathStatus != NavMeshPathStatus.PathComplete && (transform.position - cel).sqrMagnitude > 4f) Dalej(); else Doszla(); return; }
            stoi = m < .12f * v ? stoi + dt : 0f; if (stoi > 5f) { stoi = 0f; if (++proby < 3) { dokladna = false; } else { czekaj += 5f; Dalej(); } }
        }
        else { if (agent.enabled) { agent.enabled = false; Przelicz(); return; } Prosto(dt, v * (odl > 130f || !z.Widac(transform.position) ? 3.2f : 1f)); }
    }
    // siatka się urywa (zamknięte drzwi): resztę drogi przechodzi, gdy nikt nie patrzy
    void Dalej() { czekaj += Time.deltaTime; if (!z.Widac(transform.position) && !z.Widac(cel) || czekaj > 20f) { czekaj = 0f; Przestaw(cel); Doszla(); } else Chod(0f); }
    void Przelicz() { droga.Clear(); if (!czekaDrogi) { czekaDrogi = true; z.kolejka.Enqueue(this); } }
    void Prosto(float dt, float v)
    {
        float s = v * dt; while (s > 0f && rog < droga.Count) { var d = droga[rog] - transform.position; float l = d.magnitude; if (l <= s || l < .02f) { transform.position = droga[rog++]; s -= l; } else { transform.position += d * (s / l); d.y = 0f; if (d.sqrMagnitude > .001f) Skret(Quaternion.LookRotation(d), dt, 9f); s = 0f; } }
        Chod(v); if (rog >= droga.Count) Doszla();
    }
    void Chod(float v)
    {
        if (!Widoczna) return; if (v < .12f) { if (cialo.Nazwa == ruchChodu || cialo.Nazwa == "") cialo.Graj(BraxZajecia.Postawa(this), .3f); return; }
        float w = cialo.PredkoscRuchu(ruchChodu); if (w < .05f) w = 1.4f * K; float t = Mathf.Clamp(v / w, .45f, 1.7f); if (cialo.Nazwa != ruchChodu) cialo.Graj(ruchChodu, .28f, t, false, ziarno % 10 * .1f); cialo.Tempo = t;
    }
    void Skret(Quaternion q, float dt, float szybk) { transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, q.eulerAngles.y, 0f), 1f - Mathf.Exp(-dt * szybk)); }
    void Doszla() { wDrodze = false; if (agent.enabled) agent.enabled = false; var a = poDojsciu; poDojsciu = null; if (a != null) a(); else { stan = Stan.Czeka; if (Widoczna) cialo.Graj(BraxZajecia.Postawa(this), .3f); } }
    public void Przestaw(Vector3 p, float? kat = null) { if (agent.enabled) agent.enabled = false; if (BraxZycie.NaSiatce(p, 2.5f, out var w)) p = w; transform.position = p; if (kat.HasValue) transform.rotation = Quaternion.Euler(0f, kat.Value, 0f); droga.Clear(); rog = 0; }
    public void Ustaw(Vector3 p, float kat) { if (agent.enabled) agent.enabled = false; transform.SetPositionAndRotation(p, Quaternion.Euler(0f, kat, 0f)); }
    public void PatrzW(Vector3 p) { var d = p - transform.position; d.y = 0f; if (d.sqrMagnitude > .01f) { yawCel = Quaternion.LookRotation(d).eulerAngles.y; mamYaw = true; } }
    public void PatrzTeraz(Vector3 p) { mamYaw = false; var d = p - transform.position; d.y = 0f; if (d.sqrMagnitude > .01f && !wDrodze && siedz < 0) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-Time.deltaTime * 7f)); }
    public void UstawBryle(bool v) { if (bryla) bryla.enabled = v && Widoczna && !wAucie; }
    public void PatrzKat(float k) { yawCel = k; mamYaw = true; }
    void Obrot(float dt) { if (mamYaw && !wDrodze) Skret(Quaternion.Euler(0f, yawCel, 0f), dt, 5f); }
    /// <summary>przesunięcie w walce: tylko po siatce, przez ścianę się nie przejdzie</summary>
    public void Przesun(Vector3 d) { if (agent.enabled) agent.enabled = false; mamYaw = false; var a = transform.position; if (!NavMesh.SamplePosition(a, out _, .7f, NavMesh.AllAreas)) { transform.position = a + d; return; } if (NavMesh.Raycast(a, a + d, out var h, NavMesh.AllAreas)) d = h.position - a; var p = a + d; if (NavMesh.SamplePosition(p, out var w, 1.2f, NavMesh.AllAreas)) p.y = w.position.y; transform.position = p; }

    // ---------------- zajęcie ----------------
    void Zacznij()
    {
        stan = Stan.Zajeta; zmiana = 0f; if (miejsce != null && !miejsce.osoby.Contains(this)) miejsce.osoby.Add(this);
        if (miejsce != null && miejsce.Dom && co != "gosc") { stan = Stan.Ukryta; return; }
        if (co == "poza") { stan = Stan.Ukryta; return; }
        if (siedz >= 0) { stan = Stan.Siada; siadaOd = 0f; startP = transform.position; startK = transform.eulerAngles.y; if (!miejsce.siedzenia[siedz].lezy && Widoczna) Usiadz(); ZablokujSiedzenie(); return; }
        if (co == "kolejka" || co == "kibic") PatrzW(miejsce.wejscie);
        if (para) { PatrzW(para.transform.position); para.PatrzW(transform.position); }
        BraxZajecia.Zacznij(this);
    }
    float siadaOd, startK; Vector3 startP; float siadaCzas = 1.5f;
    // własny ruch siadania ma swoją długość: tempo najwyżej dwa razy szybsze niż w pliku
    void Usiadz() { float t = 1.35f; siadaCzas = 1.5f; var r = BraxRuchy.R(cialo.model, "Siada"); if (r != null && BraxRuchy.Wlasny(cialo.model, "Siada")) { siadaCzas = Mathf.Clamp(r.Czas / 1.4f, 1.3f, 3.2f); t = Mathf.Min(2f, r.Czas / siadaCzas); } cialo.Graj("Siada", .25f, t, true); }
    void ZablokujSiedzenie() { var s = miejsce.siedzenia[siedz]; foreach (var b in BraxSeat.All) if (b && !b.Occupied && (b.transform.position - s.p).sqrMagnitude < .09f) { b.enabled = false; zablokowane = b; break; } }
    void SiadajTick(float dt)
    {
        var s = miejsce.siedzenia[siedz]; siadaOd += dt; float w = Mathf.SmoothStep(0f, 1f, siadaOd / (Widoczna ? siadaCzas : .05f)); float h = s.y - BraxZajecia.BiodraNadStopami(this, s.lezy); var p = new Vector3(s.p.x, h, s.p.z);
        transform.SetPositionAndRotation(Vector3.Lerp(startP, p, w), Quaternion.Euler(0f, Mathf.LerpAngle(startK, s.kat, Mathf.Min(1f, w * 1.6f)), 0f)); if (w < 1f) return; stan = Stan.Zajeta; mamYaw = false; BraxZajecia.Zacznij(this);
    }
    public bool Siedzaca => siedz >= 0 && stan == Stan.Zajeta; public int Krok { get => krok; set => krok = value; } public float Zmiana { get => zmiana; set => zmiana = value; }
    /// <summary>przesunięcie w kolejce na wskazane miejsce</summary>
    public void ZajmijPunkt(int k) { if (miejsce == null || k >= miejsce.punkty.Length) return; if (punkt >= 0 && punkt < miejsce.zajPunkt.Length && miejsce.zajPunkt[punkt] == this) miejsce.zajPunkt[punkt] = null; punkt = k; miejsce.zajPunkt[k] = this; if ((transform.position - miejsce.punkty[k]).sqrMagnitude > .16f) Idz(miejsce.punkty[k], () => { stan = Stan.Zajeta; PatrzW(miejsce.wejscie); BraxZajecia.Zacznij(this); }); }
    /// <summary>następny punkt w tym samym miejscu (zakupy, spacer, patrol): po kolei, nie na chybił trafił</summary>
    public void NastepnyPunkt(int skok, float tempo) { if (miejsce == null || miejsce.punkty.Length < 2) return; krok++; int n = miejsce.punkty.Length; int k = punkt < 0 ? ziarno % n : ((punkt + skok) % n + n) % n; if (punkt >= 0 && miejsce.zajPunkt[punkt] == this) miejsce.zajPunkt[punkt] = null; for (int i = 0; i < n && miejsce.zajPunkt[k] && miejsce.zajPunkt[k] != this; i++) k = (k + 1) % n; miejsce.zajPunkt[k] = this; punkt = k; Idz(miejsce.punkty[k], () => { stan = Stan.Zajeta; BraxZajecia.Zacznij(this); }, tempo); }

    // ---------------- przejęcie przez walkę, ekipę, ligę, auto ----------------
    public void Przejmij(object kto) { if (siedz >= 0 && (stan == Stan.Siada || Siedzaca)) { var p = miejsce.siedzenia[siedz].dojscie; Zwolnij(); Przestaw(p); } else Zwolnij(); wstaje = 0f; przejeta = kto; ukryjPotem = null; wDrodze = false; mamYaw = false; if (agent.enabled) agent.enabled = false; stan = Stan.Oddana; schowana = false; gdzie = co = ""; }
    public void Oddaj() { przejeta = null; schowana = wAucie = false; gdzie = co = ""; nastPlan = .1f; stan = Stan.Czeka; mamYaw = false; if (cialo && Widoczna) cialo.Graj(BraxZajecia.Postawa(this), .35f); }
    public void PokazTeraz() { stan = Stan.Oddana; schowana = false; }

    // ---------------- głos ----------------
    public bool Mowi => audio_ && audio_.isPlaying;
    public float Powiedz(string kategoria, bool gest = true) { var q = BraxGlosy.Losuj(kategoria, this); return q == null ? 0f : Mow(q, gest); }
    // właściciel 26.12.2026, 14:58: męskie głosy brzmią śmiesznie. Do czasu nowych nagrań nikt nie mówi wyżej niż nagranie; dotąd część mężczyzn była podnoszona nawet o 11 procent.
    static float MeskiTon(float t) => Mathf.Lerp(.80f, .94f, Mathf.InverseLerp(.72f, 1.11f, t));
    public float Mow(BraxGlosy.Kwestia q, bool gest = true)
    {
        // własny głos osoby (nagrania „patryk_<numer>” od wykonawcy głosów) ma pierwszeństwo i gra bez zmiany wysokości; stare trzy głosy zostają dla tych, którzy swojego jeszcze nie mają
        var c = BraxGlosy.Wlasne(id, q.id); float ton = c ? 1f : glos.StartsWith("m") ? MeskiTon(this.ton) : this.ton; if (!c) c = BraxGlosy.Nagranie(glos, q.id); float t = c ? c.length / ton : 1.2f + q.tekst.Length * .055f; if (z.OdlKamery(transform.position) > 30f) return t;
        if (c) { audio_.pitch = ton; audio_.clip = c; audio_.volume = 1f; audio_.Play(); var m = cialo ? cialo.GetComponentInChildren<BraxMimikaOsiedla>() : null; if (m) m.Wypowiedz(audio_); }
        BraxDymki.Pokaz(transform, q.tekst, Mathf.Max(1.6f, t + .5f), wzrost * K + .28f); return t;
    }
}
#endif
