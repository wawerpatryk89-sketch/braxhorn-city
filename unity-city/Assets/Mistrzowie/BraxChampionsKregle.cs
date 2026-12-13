using UnityEngine;
using Efekt = BraxDzwiekiE1.D;
#if UNITY_6000_0_OR_NEWER
using FizMat = UnityEngine.PhysicsMaterial;
using FizLacz = UnityEngine.PhysicsMaterialCombine;
#else
using FizMat = UnityEngine.PhysicMaterial;
using FizLacz = UnityEngine.PhysicMaterialCombine;
#endif

// Owner 10.11 20:45-20:50 ("Jak robisz kręgle, to rób konkretnie, funkcjonalne ... nie na wystawę"): the 24 lanes of E1
// Centrum Rozrywki are PLAYED. One component for the whole bowling centre (BraxChampionsE1 writes its configuration):
//   - AKCJA at a ball return = take a ball (the lane on your side of the return); the ball rides at your hip,
//   - AKCJA on the approach = roll: the ball leaves at your feet (behind the foul line) toward where you face (at most
//     6 deg off the lane), 8 m/s real; slides, rolls, hooks nothing - physics does the rest: 10 pins with real mass
//     (1.5 kg, low centre of gravity) against a 7.3 kg ball,
//   - off the lane bed before the pins = GUTTER: the ball drops into the channel and runs to the pit,
//   - the pinsetter: after the first ball the fallen pins are swept, the standing ones lifted and set back on their spots;
//     after a frame (or a strike) a full new rack comes down; the ball comes back on the return,
//   - real ten-pin scoring (10 frames, strike = 10 + next two balls, spare = 10 + next ball, 10th frame up to 3 balls)
//     painted on the lane's own overhead screen, the panel at the top of the screen, STRIKE! / SPARE! / RYNNA flashes.
// Only the lane being played has live physics; all the other pins are kinematic and asleep. Nothing runs when the
// player is further than 70 m from the bowling centre.
// Owner 24.11 01:32 ("Centrum rozrywki, żeby było można grać tak samo [jak w kasynie]. Gdzie bilard i kręgle"): played the
// way the casino's games are (BraxChampionsStanowisko) and the mobile bowling games: AKCJA at a lane's ball return or on
// its approach opens the lane - the camera low behind the ball on the foul line, the player out of the picture:
//   - a finger near the ball moves it along the foul line; a finger down the lane aims (at most maxKat off the lane),
//     the aim drawn on the lane; PODKRĘĆ ◀ ▶ the hook (the ball curls in the back third of the lane, as a real hook),
//   - hold RZUĆ: the speed rises and falls; let go = the ball rolls; the camera rides behind it to the pins, watches the
//     pinsetter, comes back for the next ball; the scorecard in the panel and on the lane's screens; NOWA GRA at the end.
public sealed class BraxChampionsKregle : MonoBehaviour, IBraxInterakcja, IBraxStanowisko, IBraxStanowiskoGotowka
{
    // 5.12 (owner: "za wszystko trzeba płacić ... atrakcje w E1 też ... jak w normalnym życiu"): a game (ten frames) costs 25 zł
    // from the player's wallet (BraxPortfel), paid when it starts - as a real bowling centre's price per game
    public const int CenaGry = 25;
    bool Oplac(int lane)
    {
        if (BraxPortfel.Zaplac(CenaGry, "kręgle E1 · tor " + (lane + 1) + " · gra")) return true;
        BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3f); return false;
    }

    // ---- configuration (BraxChampionsE1, world space; lanes run along +z)
    public Vector3[] faul = new Vector3[0];          // foul-line centre of every lane, y = lane surface
    public Vector3[] zwrotnica = new Vector3[0];     // centre of the ball-return hood of every lane (both lanes of a pair share it)
    public Vector3[] kulaNaZwrotnicy = new Vector3[0];   // where the game ball waits on that return
    public Transform[] kregle = new Transform[0];    // 10 per lane: lane * 10 + pin
    public Rigidbody kula;
    public Renderer[] ekrany = new Renderer[0];      // overhead score screen of every lane (uv 0..1)
    public Renderer[] konsole = new Renderer[0];     // the scorer console's screen of every lane, by the settee (same scorecard)
    public float rozbieg = 5.9f, glowa = 23.7f, koniecPola = 25.1f, polowaToru = .69f, rynna = .30f, promien = .141f;
    public float glebRynny = .078f;                   // the gutter channel lies this far under the lane surface
    public float predkosc = 10.4f, maxKat = 6f;
    public float srodekCiezkosci = .175f;            // a real pin's centre of gravity sits ~14 cm over its base (world)

    const int Pinow = 10;
    enum Faza { Wolne, Trzyma, Toczy, Rynna, Liczy, Maszyna, Powrot }
    Faza faza = Faza.Wolne;
    int tor = -1; float t0, czekaj; float stoi0;
    Vector3[] miejsca; Quaternion[] obroty; Rigidbody[] rb; Collider[] kol; Renderer[][] widok;
    bool[] stoiPrzed = new bool[Pinow]; bool pelny = true, gotowe, aktywne; float sprawdz;
    Collider kulaKol; Renderer kulaWidok; Vector3 rynnaPoz; float rynnaV;
    BraxGymPlayer gracz;
    // the game at the lane (BraxChampionsStanowisko): the ball's place on the foul line, the aim, the hook, the speed held
    float startX, hakRzutu; int hak; Vector3 kier = Vector3.forward; bool trzymaSila; float silaOd, moc;
    public float hakSila = .35f;                      // the hook's sideways pull per step (world m/s2, back third of the lane)
    public float predkoscMin = 6.2f, predkoscMax = 11.6f;

    sealed class Gra { public int[] rzuty = new int[21]; public int n; public Texture2D tex; public Color32[] px; }
    Gra[] gry;

    // 5.12 (owner: "kręgle zrób fajną rozgrywkę", "mechanikę lepszą i zasady jasne"): as the bowling games - a RIVAL on the same
    // lane (the computer, ŁATWY / ŚREDNI / MISTRZ) bowls his own frame after each of yours (his aim: the pocket with his hook on
    // a full rack, the middle of the pins left, straight, on a spare; the error of his level), the higher total wins; or SAM;
    // ZASADY on the screen; DOUBLE / TURKEY for strikes in a row; the hook's curve drawn on the lane
    public static readonly string[] Poziomy = { "ŁATWY", "ŚREDNI", "MISTRZ" };
    static readonly float[] BladKata = { .9f, .45f, .18f };      // his aim error (deg, at most)
    static readonly float[] BladSily = { .10f, .06f, .03f };     // and of his speed (share)
    const int Gracz = 0, Rywal = 1;
    Gra[] gryRywala; bool zRywalem = true, zasady; int poziom = 1, naRuchu = Gracz; float aiOd = -1f;
    int seria, seriaRywala;
    int hakGracza; float startXGracza; Vector3 kierGracza = Vector3.forward;
    Gra Aktualna(int lane) => zRywalem && naRuchu == Rywal && gryRywala != null ? gryRywala[lane] : gry[lane];
    static bool KoniecGry(Gra g) => g != null && BraxChampionsPiksele.Koniec(g.rzuty, g.n);

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    readonly BraxDzwiekiE1 dzwieki = new BraxDzwiekiE1();
    bool Slucham => isActiveAndEnabled && BraxChampionsStanowisko.Gra(this, tor);
    void Dzwiek(Efekt d, float sila = 1f) { if (Slucham) dzwieki.Graj(this, d, sila); }
    void OnDisable() { dzwieki.Zwolnij(); BraxInterakcje.Usun(this); }
    void OnApplicationPause(bool pauza) { if (pauza) dzwieki.Stop(); }

    void Start()
    {
        int n = kregle.Length;
        miejsca = new Vector3[n]; obroty = new Quaternion[n]; rb = new Rigidbody[n]; kol = new Collider[n]; widok = new Renderer[n][];
        var pinMat = new FizMat("kręgiel") { bounciness = .35f, dynamicFriction = .32f, staticFriction = .40f, bounceCombine = FizLacz.Average, frictionCombine = FizLacz.Average };
        for (int i = 0; i < n; i++)
        {
            var k = kregle[i]; if (!k) continue;
            miejsca[i] = k.position; obroty[i] = k.rotation;
            rb[i] = k.GetComponent<Rigidbody>(); kol[i] = k.GetComponent<Collider>(); widok[i] = k.GetComponentsInChildren<Renderer>(true);
            if (kol[i]) kol[i].sharedMaterial = pinMat;
            if (rb[i]) { rb[i].isKinematic = true; rb[i].maxAngularVelocity = 60f; rb[i].centerOfMass = new Vector3(0f, srodekCiezkosci, 0f); }
        }
        gry = new Gra[faul.Length];
        for (int l = 0; l < faul.Length; l++) { gry[l] = new Gra(); Rysuj(l); }   // every screen shows its empty scorecard
        gryRywala = new Gra[faul.Length];
        for (int l = 0; l < faul.Length; l++) gryRywala[l] = new Gra();
        if (kula)
        {
            kulaKol = kula.GetComponent<Collider>(); kulaWidok = kula.GetComponentInChildren<Renderer>(true);
            if (kulaKol) kulaKol.sharedMaterial = new FizMat("kula do kręgli") { bounciness = .05f, dynamicFriction = .06f, staticFriction = .08f, frictionCombine = FizLacz.Minimum, bounceCombine = FizLacz.Minimum };
            kula.maxAngularVelocity = 120f; kula.isKinematic = true;
            Pokaz(kula, false);
        }
        gotowe = true;
    }

    // ---------------- interakcja ----------------
    int Zwrotnica(Vector3 p, out int lane)
    {
        lane = -1; int best = -1; float bd = 1.7f;
        for (int i = 0; i < zwrotnica.Length; i++)
        {
            var d = zwrotnica[i] - p; d.y = 0f; float m = d.magnitude;
            if (m < bd && Mathf.Abs(p.y - zwrotnica[i].y) < 2.5f) { bd = m; best = i; }
        }
        if (best < 0) return -1;
        // the pair's return serves both lanes: the lane on the player's side
        lane = best;
        int partner = best % 2 == 0 ? best + 1 : best - 1;
        if (partner >= 0 && partner < faul.Length && Mathf.Abs(p.x - faul[partner].x) < Mathf.Abs(p.x - faul[best].x)) lane = partner;
        return best;
    }
    bool NaRozbiegu(Vector3 p, int t)
    {
        if (t < 0) return false;
        var d = p - faul[t];
        return Mathf.Abs(d.x) < polowaToru + rynna && d.z < .05f && d.z > -rozbieg - .6f && Mathf.Abs(d.y) < 2.5f;
    }

    // the lane the player is at: its ball return (the lane on his side of it) or its approach
    int TorPrzy(Vector3 p)
    {
        if (Zwrotnica(p, out int lane) >= 0) return lane;
        for (int l = 0; l < faul.Length; l++) if (NaRozbiegu(p, l)) return l;
        return -1;
    }

    public string Kontekst(Vector3 p)
    {
        if (!gotowe || faul.Length == 0 || BraxChampionsStanowisko.Aktywne || faza != Faza.Wolne) return "";
        int lane = TorPrzy(p); if (lane < 0) return "";
        return "GRAJ · KRĘGLE · TOR " + (lane + 1) + (lane != tor || Koniec(lane) ? " · NOWA GRA · " + CenaGry + " ZŁ" : "");
    }

    public bool Wykonaj(Vector3 p)
    {
        if (faza != Faza.Wolne || BraxChampionsStanowisko.Aktywne) return false;
        int lane = TorPrzy(p); if (lane < 0) return false;
        if (lane != tor || Koniec(lane)) { if (!Oplac(lane)) return true; NowaGra(lane); }
        startX = 0f; kier = Vector3.forward; hak = 0; trzymaSila = false; moc = 0f;
        NaRozbieg();
        BraxChampionsStanowisko.Wejdz(this, lane);
        return true;
    }

    // the ball waits on the foul line where the player put it (the aim phase)
    void NaRozbieg()
    {
        if (!kula || tor < 0) return;
        if (!kula.isKinematic) { Predkosc(kula, Vector3.zero); kula.angularVelocity = Vector3.zero; }
        kula.isKinematic = true; Pokaz(kula, true);
        var at = StartRzutu(); kula.position = at; kula.transform.position = at;
        faza = Faza.Trzyma;
    }
    Vector3 StartRzutu()
    {
        var f = faul[tor]; float lim = polowaToru - promien - .02f;
        return new Vector3(f.x + Mathf.Clamp(startX, -lim, lim), f.y + promien + .003f, f.z - .35f);
    }

    void NowaGra(int lane)
    {
        if (tor >= 0 && tor != lane) Odstaw(tor);
        tor = lane;
        var g = gry[lane] ?? (gry[lane] = new Gra());
        g.n = 0; for (int i = 0; i < g.rzuty.Length; i++) g.rzuty[i] = 0;
        if (gryRywala != null) { var gr = gryRywala[lane] ?? (gryRywala[lane] = new Gra()); gr.n = 0; for (int i = 0; i < gr.rzuty.Length; i++) gr.rzuty[i] = 0; }
        if (naRuchu == Rywal) { hak = hakGracza; startX = startXGracza; kier = kierGracza; }      // the player's own aim back
        naRuchu = Gracz; seria = seriaRywala = 0; aiOd = -1f;
        UstawWszystkie(lane, true);
        pelny = true;
        for (int i = 0; i < Pinow; i++) stoiPrzed[i] = true;
        Rysuj(lane);
        BraxChampionsGry.Pokaz("TOR " + (lane + 1) + " · NOWA GRA", 1.6f);
    }
    // a lane left in the middle of a game keeps its score; its pins go back on their spots, asleep
    void Odstaw(int lane) { UstawWszystkie(lane, true); }

    void UstawWszystkie(int lane, bool widac)
    {
        for (int i = 0; i < Pinow; i++)
        {
            int k = lane * Pinow + i; if (k >= kregle.Length || !kregle[k]) continue;
            var b = rb[k]; if (b) { if (!b.isKinematic) { Predkosc(b, Vector3.zero); b.angularVelocity = Vector3.zero; } b.isKinematic = true; }
            kregle[k].SetPositionAndRotation(miejsca[k], obroty[k]); if (b) { b.position = miejsca[k]; b.rotation = obroty[k]; }
            Widac(k, widac);
        }
    }
    void Widac(int k, bool on) { if (kol[k]) kol[k].enabled = on; foreach (var r in widok[k]) if (r) r.enabled = on; }
    static void Pokaz(Rigidbody b, bool on) { if (!b) return; foreach (var r in b.GetComponentsInChildren<Renderer>(true)) r.enabled = on; var c = b.GetComponent<Collider>(); if (c) c.enabled = on; }

    void NaZwrotnice()
    {
        if (!kula) return;
        if (!kula.isKinematic) { Predkosc(kula, Vector3.zero); kula.angularVelocity = Vector3.zero; }
        kula.isKinematic = true;
        var at = tor >= 0 && tor < kulaNaZwrotnicy.Length ? kulaNaZwrotnicy[tor] : transform.position;
        kula.position = at; kula.transform.position = at; kula.transform.rotation = Quaternion.identity;
        Pokaz(kula, true);
    }

    void Rzut(Vector3 dir, float v)
    {
        gracz = BraxChampionsGry.Gracz;
        float kat = Mathf.Clamp(Vector3.SignedAngle(Vector3.forward, dir, Vector3.up), -maxKat, maxKat);
        dir = Quaternion.Euler(0, kat, 0) * Vector3.forward;
        var start = StartRzutu(); hakRzutu = hak * hakSila;
        for (int i = 0; i < Pinow; i++)
        {
            int k = tor * Pinow + i; stoiPrzed[i] = kol[k] && kol[k].enabled;
            if (rb[k] && stoiPrzed[i]) { Nasluch(rb[k], k); rb[k].isKinematic = false; rb[k].WakeUp(); }
        }
        Nasluch(kula, -1);
        kontaktDo = -1f; przyziemienie = trafienie = false;
        kula.isKinematic = false; Pokaz(kula, true);
        kula.position = start; kula.transform.position = start;
        Predkosc(kula, dir * v);
        kula.angularVelocity = Vector3.Cross(Vector3.up, dir) * (v / promien) * .35f;
        if (gracz && gracz.body && kulaKol) Physics.IgnoreCollision(kulaKol, gracz.body, true);
        faza = Faza.Toczy; t0 = Time.time;
    }

    float kontaktDo;
    bool przyziemienie, trafienie;

    void Nasluch(Rigidbody b, int numer)
    {
        if (!b.TryGetComponent<BraxKontaktKregli>(out var s)) s = b.gameObject.AddComponent<BraxKontaktKregli>();
        s.gra = this; s.numer = numer;
    }

    internal void DotykToru(Collision c)
    {
        if (faza != Faza.Toczy || c.rigidbody || c.contactCount == 0 || c.GetContact(0).normal.y < .7f) return;
        kontaktDo = Time.fixedTime + 1.5f * Time.fixedDeltaTime;
        if (przyziemienie) return;
        przyziemienie = true;
        Dzwiek(Efekt.Opad, Mathf.Lerp(.55f, 1f, Mathf.Clamp01(Predkosc(kula).magnitude / 12f)));
    }

    internal void KontaktKregli(int k, Collision c)
    {
        if (tor < 0 || (k >= 0 && k / Pinow != tor) || c == null || c.contactCount == 0 ||
            (faza != Faza.Toczy && faza != Faza.Liczy)) return;
        if (k < 0 && !c.rigidbody) { DotykToru(c); return; }
        float sila = BraxDzwiekiE1.Sila(c);
        if (sila <= 0f) return;
        if (c.rigidbody)
        {
            // The ball reports ball-pin hits. Only the lower index reports each pin pair.
            if (!c.rigidbody.TryGetComponent<BraxKontaktKregli>(out var drugi) || drugi.gra != this ||
                drugi.numer <= k || drugi.numer / Pinow != tor) return;
            if (k < 0) { trafienie = true; Dzwiek(Efekt.KulaKregiel, sila); }
            else if (trafienie) Dzwiek(Efekt.Kregle, sila * .82f);
        }
        else if (trafienie) Dzwiek(Efekt.Upadek, sila * .72f);
    }

    // ---------------- pętla ----------------
    void Update()
    {
        if (!gotowe) return;
        if (Time.timeScale == 0f || AudioListener.pause) dzwieki.UciszTor();
        if (Time.unscaledTime >= sprawdz)
        {
            sprawdz = Time.unscaledTime + .5f;
            gracz = BraxChampionsGry.Gracz;
            aktywne = gracz && (gracz.transform.position - transform.position).sqrMagnitude < 70f * 70f;
            if (aktywne && gracz.body) foreach (var c in kol) if (c && c.enabled) Physics.IgnoreCollision(c, gracz.body, true);
        }
        if (!aktywne) { dzwieki.UciszTor(); if (faza == Faza.Trzyma) { NaZwrotnice(); faza = Faza.Wolne; } return; }
        if (tor >= 0 && !BraxChampionsStanowisko.Aktywne) Status();
        switch (faza)
        {
            case Faza.Liczy:
                if (Time.time >= czekaj) Licz();
                break;
            case Faza.Maszyna:
                Maszyna(Time.time - t0);
                break;
            case Faza.Powrot:
                if (Time.time >= czekaj)
                {
                    if (BraxChampionsStanowisko.Gra(this, tor) && !Koniec(tor)) NaRozbieg();
                    else { NaZwrotnice(); faza = Faza.Wolne; }
                }
                break;
        }
        // the rival's turn plays itself (only while the player watches the lane)
        if (faza == Faza.Trzyma && zRywalem && naRuchu == Rywal && tor >= 0 && BraxChampionsStanowisko.Gra(this, tor))
        {
            if (aiOd < 0f) aiOd = Time.time;
            else if (Time.time - aiOd > 1.4f) { aiOd = -1f; RzutRywala(); }
        }
    }


    void FixedUpdate()
    {
        if (!gotowe || tor < 0) return;
        var f = faul[tor];
        if (faza == Faza.Toczy)
        {
            var p = kula.position; float u = p.z - f.z, v = p.x - f.x;
            // the hook: the ball grips the dry back end of the lane and curls (from about 2/3 of the way to the pins)
            if (hakRzutu != 0f && u > glowa * .6f && u < glowa) kula.AddForce(Vector3.right * hakRzutu, ForceMode.Acceleration);
            if (u > -.1f && u < glowa - .45f && Mathf.Abs(v) > polowaToru - promien * .25f)
            {
                // into the gutter: the channel runs beside the lane bed to the pit
                faza = Faza.Rynna; kula.isKinematic = true;
                rynnaV = Mathf.Max(4f, Predkosc(kula).z);
                rynnaPoz = new Vector3(f.x + Mathf.Sign(v) * (polowaToru + rynna * .5f), f.y - glebRynny + promien, p.z);
                Dzwiek(Efekt.Metal, .83f);
                BraxChampionsGry.Pokaz("RYNNA", 1.4f);
            }
            else if (u > koniecPola + .25f || p.y < f.y - .6f) { Schowaj(); Czekaj(2.2f); }
            else if (Time.time - t0 > 9f) { Schowaj(); Czekaj(1.0f); }
            else if (u > glowa - 1f && Predkosc(kula).magnitude < .15f && Time.time - t0 > 2f) { Schowaj(); Czekaj(1.8f); }
        }
        else if (faza == Faza.Rynna)
        {
            rynnaPoz.z += rynnaV * Time.fixedDeltaTime;
            kula.MovePosition(rynnaPoz);
            if (rynnaPoz.z - f.z > koniecPola + .25f) { Schowaj(); Czekaj(1.6f); }
        }
        // Kinematic gutter travel has no OnCollisionStay. A free-flying ball makes no rolling sound.
        if (faza == Faza.Toczy && Slucham && Time.fixedTime <= kontaktDo)
            dzwieki.Toczenie(this, Efekt.Tor, Predkosc(kula).magnitude);
        else if (faza == Faza.Rynna && Slucham) dzwieki.Toczenie(this, Efekt.Rynna, rynnaV);
        else dzwieki.UciszTor();
    }
    void Schowaj() { if (!kula.isKinematic) { Predkosc(kula, Vector3.zero); kula.angularVelocity = Vector3.zero; } kula.isKinematic = true; Pokaz(kula, false); }
    void Czekaj(float s) { faza = Faza.Liczy; czekaj = Time.time + s; }

    bool Stoi(int k)
    {
        var t = kregle[k]; if (!t || !kol[k] || !kol[k].enabled) return false;
        if (Vector3.Dot(t.up, Vector3.up) < .8f) return false;
        var d = t.position - miejsca[k];
        if (Mathf.Abs(d.y) > .12f) return false;
        var f = faul[k / Pinow]; float u = t.position.z - f.z, v = t.position.x - f.x;
        return u > glowa - .6f && u < koniecPola && Mathf.Abs(v) < polowaToru + .03f;
    }

    void Licz()
    {
        bool rywal = zRywalem && naRuchu == Rywal;
        var g = Aktualna(tor);
        Pozycja(g.rzuty, g.n, out int ramkaPrzed, out _, out _, out _);
        int przed = 0, po = 0; var stoiPo = new bool[Pinow];
        for (int i = 0; i < Pinow; i++)
        {
            int k = tor * Pinow + i;
            if (stoiPrzed[i]) { przed++; stoiPo[i] = Stoi(k); if (stoiPo[i]) po++; }
            if (rb[k] && !rb[k].isKinematic) { Predkosc(rb[k], Vector3.zero); rb[k].angularVelocity = Vector3.zero; rb[k].isKinematic = true; }
        }
        int zbite = przed - po;
        if (trafienie && zbite > 0 && po == 0) Dzwiek(pelny ? Efekt.Strike : Efekt.Spare, .74f);
        if (g.n < g.rzuty.Length) g.rzuty[g.n++] = zbite;
        Pozycja(g.rzuty, g.n, out int ramka, out int wRamce, out bool nowyKomplet, out bool koniec);
        // flash
        int prev = g.n >= 2 ? g.rzuty[g.n - 2] : -1;
        bool drugi = !pelny;
        string kto = rywal ? "RYWAL: " : "";
        if (!drugi && zbite == 10)
        {
            int s = rywal ? ++seriaRywala : ++seria;
            BraxChampionsGry.Pokaz(kto + (s == 2 ? "DOUBLE!" : s == 3 ? "TURKEY!" : s > 3 ? s + " STRIKE Z RZĘDU!" : "STRIKE!"), 2.2f);
        }
        else
        {
            if (!drugi) { if (rywal) seriaRywala = 0; else seria = 0; }
            if (drugi && po == 0) BraxChampionsGry.Pokaz(kto + "SPARE!", 2.2f);
            else if (zbite == 0) BraxChampionsGry.Pokaz(kto + "0 · PUDŁO", 1.4f);
            else BraxChampionsGry.Pokaz(kto + zbite + (zbite == 1 ? " KRĘGIEL" : zbite < 5 ? " KRĘGLE" : " KRĘGLI"), 1.4f);
        }
        // the frame over: the other bowler's turn on a full rack (unless his game is over)
        int inny = 1 - naRuchu;
        bool zmiana = zRywalem && (koniec || ramka > ramkaPrzed) && !KoniecGry(inny == Rywal ? gryRywala[tor] : gry[tor]);
        if (zmiana) nowyKomplet = true;
        if (Koniec(tor))
        {
            int ty = Suma(gry[tor]), on = zRywalem ? Suma(gryRywala[tor]) : -1;
            BraxChampionsGry.Pokaz(!zRywalem ? "KONIEC GRY · " + ty + " PKT" : ty > on ? "WYGRAŁEŚ " + ty + " : " + on + "!" : ty < on ? "PRZEGRAŁEŚ " + ty + " : " + on : "REMIS " + ty + " : " + on, 4f);
            Debug.Log("KREGLE tor " + (tor + 1) + " koniec: ty " + ty + (zRywalem ? " rywal (" + Poziomy[poziom] + ") " + on : ""));
        }
        else if (koniec) BraxChampionsGry.Pokaz(kto + "KONIEC GRY · " + Suma(g) + " PKT", 3f);
        Rysuj(tor);
        // pinsetter
        for (int i = 0; i < Pinow; i++) stoiPrzed[i] = nowyKomplet || stoiPo[i];
        pelny = nowyKomplet;
        faza = Faza.Maszyna; t0 = Time.time;
        // the fallen (or, for a new rack, all) pins are swept at once
        for (int i = 0; i < Pinow; i++) if (nowyKomplet || !stoiPo[i]) Widac(tor * Pinow + i, false);
        if (zmiana) ZmienRzucajacego(inny);
        _ = prev; _ = wRamce;
    }

    // pinsetter: standing pins lifted (0..0.5 s), set on their spots (0.5..0.8), lowered (0.8..1.3); a new rack comes
    // down from above at 0.7..1.4 s
    void Maszyna(float t)
    {
        const float lift = .45f;
        for (int i = 0; i < Pinow; i++)
        {
            int k = tor * Pinow + i; var tr = kregle[k]; if (!tr) continue;
            if (pelny)
            {
                if (t < .7f) continue;
                Widac(k, true);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.7f, 1.4f, t));
                var pos = miejsca[k] + Vector3.up * lift * (1f - a);
                tr.SetPositionAndRotation(pos, obroty[k]); if (rb[k]) { rb[k].position = pos; rb[k].rotation = obroty[k]; }
            }
            else if (stoiPrzed[i])
            {
                var p0 = tr.position;
                float up = t < .5f ? Mathf.SmoothStep(0f, 1f, t / .5f) : t < .8f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (t - .8f) / .5f);
                var spot = t < .5f ? new Vector3(p0.x, miejsca[k].y + lift * up, p0.z) : miejsca[k] + Vector3.up * lift * up;
                var rot = t < .5f ? tr.rotation : obroty[k];
                tr.SetPositionAndRotation(spot, rot); if (rb[k]) { rb[k].position = spot; rb[k].rotation = rot; }
            }
        }
        if (t > 1.45f)
        {
            for (int i = 0; i < Pinow; i++)
            {
                int k = tor * Pinow + i;
                if (pelny || stoiPrzed[i]) { kregle[k].SetPositionAndRotation(miejsca[k], obroty[k]); if (rb[k]) { rb[k].position = miejsca[k]; rb[k].rotation = obroty[k]; } }
            }
            Dzwiek(Efekt.Maszyna, .53f);
            faza = Faza.Powrot; czekaj = Time.time + .6f;
        }
    }

    // ---------------- the game at the lane (BraxChampionsStanowisko) ----------------
    public string Tytul(int lane)
    {
        var g = gry != null && lane >= 0 && lane < gry.Length ? gry[lane] : null;
        if (g == null) return "E1 · KRĘGLE · TOR " + (lane + 1);
        if (lane == tor) g = Aktualna(lane);
        Pozycja(g.rzuty, g.n, out int ramka, out int wRamce, out _, out bool koniec);
        bool rywalRzuca = lane == tor && zRywalem && naRuchu == Rywal;
        return "E1 · KRĘGLE · TOR " + (lane + 1) + (Koniec(lane) ? " · KONIEC" : " · " + (rywalRzuca ? "RYWAL" : "TY") + " · RAMKA " + (ramka + 1) + " · RZUT " + (wRamce + 1));
    }
    // aiming: low behind the ball, the lane ahead; rolling: riding behind the ball, stopping short of the pins; the pins
    // falling and the pinsetter: over the pin deck
    public void Kadr(int lane, Camera cam, out Vector3 oko, out Quaternion obrot)
    {
        var f = faul[lane]; var talia = new Vector3(f.x, f.y, f.z + glowa + .45f);
        if (lane == tor && (faza == Faza.Toczy || faza == Faza.Rynna) && kula)
        {
            var b = kula.position; float z = Mathf.Min(b.z - 2.6f, talia.z - 4.2f);
            oko = new Vector3(Mathf.Lerp(f.x, b.x, .6f), f.y + 1.05f, z);
            obrot = Quaternion.LookRotation(new Vector3(b.x, f.y + .15f, Mathf.Max(b.z + 3f, talia.z)) - oko);
            return;
        }
        if (lane == tor && (faza == Faza.Liczy || faza == Faza.Maszyna))
        {
            oko = new Vector3(f.x, f.y + 1.25f, talia.z - 4.2f);
            obrot = Quaternion.LookRotation(talia + Vector3.up * .2f - oko);
            return;
        }
        oko = new Vector3(f.x, f.y + 1.55f, f.z - 3.4f);
        obrot = Quaternion.LookRotation(new Vector3(f.x, f.y, f.z + glowa * .55f) - oko);
    }
    public void Wstal(int lane)
    {
        dzwieki.Stop();
        trzymaSila = false; moc = 0f; zasady = false; aiOd = -1f;
        if (lane == tor && faza == Faza.Trzyma) { NaZwrotnice(); faza = Faza.Wolne; }
    }

    public void Panel(int lane, BraxChampionsStanowisko.Ui ui)
    {
        if (lane != tor) return;
        var g = gry[lane]; var e = Event.current; var r = ui.dol; float p = ui.m, h = r.height - 2f * p, y = r.y + p;
        bool koniec = Koniec(lane);
        bool rywalRzuca = zRywalem && naRuchu == Rywal;
        bool moze = faza == Faza.Trzyma && !koniec && !rywalRzuca && !zasady;
        var wynR = new Rect(r.x + p, y, r.width * .105f, h);
        var rywR = new Rect(wynR.xMax + p * .5f, y, r.width * .105f, h);
        var hakL = new Rect(rywR.xMax + p * 1.5f, y + h * .12f, h * .76f, h * .76f);
        var hakP = new Rect(hakL.xMax + p * .5f + r.width * .12f, hakL.y, hakL.width, hakL.height);
        var hakPole = new Rect(hakL.xMax + p * .25f, y, hakP.x - hakL.xMax - p * .5f, h);
        var silaR = new Rect(r.xMax - p - r.width * .26f, y, r.width * .26f, h);
        var info = new Rect(hakP.xMax + p, y, silaR.x - hakP.xMax - 2f * p, h * .6f);
        var opcje = new Rect(info.x, y + h * .64f, info.width, h * .36f);
        int ty = Suma(g), on = zRywalem ? Suma(gryRywala[lane]) : 0;
        ui.Pole(wynR, (!rywalRzuca && !koniec ? "▶ " : "") + "TY", ty + " PKT", koniec && ty >= on ? BraxChampionsStanowisko.Ui.Zloto : BraxChampionsStanowisko.Ui.Krem);
        if (zRywalem) ui.Pole(rywR, (rywalRzuca && !koniec ? "▶ " : "") + "RYWAL · " + Poziomy[poziom], on + " PKT", koniec && on > ty ? BraxChampionsStanowisko.Ui.Zloto : BraxChampionsStanowisko.Ui.Krem);
        else ui.Pole(rywR, "TRYB", "SAM", BraxChampionsStanowisko.Ui.Krem);
        // the options: ZASADY always; SAM / Z RYWALEM and his level only before the first ball
        float ow = (opcje.width - p) / 3f;
        var zasR = new Rect(opcje.x, opcje.y, ow, opcje.height);
        var trybR = new Rect(zasR.xMax + p * .5f, opcje.y, ow, opcje.height);
        var pozR = new Rect(trybR.xMax + p * .5f, opcje.y, ow, opcje.height);
        bool przedPierwsza = g.n == 0 && (gryRywala[lane] == null || gryRywala[lane].n == 0) && faza == Faza.Trzyma;
        if (ui.Przycisk(zasR, zasady ? "ZAMKNIJ" : "ZASADY", BraxChampionsStanowisko.Ui.Granat, BraxChampionsStanowisko.Ui.Krem)) zasady = !zasady;
        if (ui.Przycisk(trybR, zRywalem ? "Z RYWALEM" : "SAM", BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, przedPierwsza)) { zRywalem = !zRywalem; naRuchu = Gracz; }
        if (ui.Przycisk(pozR, "RYWAL: " + Poziomy[poziom], BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, przedPierwsza && zRywalem)) poziom = (poziom + 1) % Poziomy.Length;
        if (ui.Przycisk(hakL, "◀", BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, moze && hak > -3)) hak--;
        if (ui.Przycisk(hakP, "▶", BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, moze && hak < 3)) hak++;
        ui.Pole(hakPole, "PODKRĘCENIE", hak == 0 ? "PROSTO" : (hak < 0 ? "W LEWO " : "W PRAWO ") + Mathf.Abs(hak), BraxChampionsStanowisko.Ui.Krem);
        string stan = faza == Faza.Toczy ? (rywalRzuca ? "RZUT RYWALA · KULA TOCZY SIĘ" : "KULA TOCZY SIĘ") : faza == Faza.Rynna ? "RYNNA" :
            faza == Faza.Liczy || faza == Faza.Maszyna || faza == Faza.Powrot ? "MASZYNA STAWIA KRĘGLE" :
            koniec ? (!zRywalem ? "KONIEC GRY · " + ty + " PKT" : ty > on ? "WYGRAŁEŚ " + ty + " : " + on : ty < on ? "PRZEGRAŁEŚ " + ty + " : " + on : "REMIS " + ty + " : " + on) :
            rywalRzuca ? "RZUCA RYWAL (" + Poziomy[poziom] + ")" : "PALEC PRZY KULI = MIEJSCE · NA TORZE = CEL";
        ui.Tekst(info, stan, .020f, BraxChampionsStanowisko.Ui.Krem);
        if (zasady) Zasady(ui);
        if (koniec)
        {
            if (ui.Przycisk(silaR, "NOWA GRA · " + CenaGry + " ZŁ", BraxChampionsStanowisko.Ui.Zielen, BraxChampionsStanowisko.Ui.Krem, faza == Faza.Wolne || faza == Faza.Trzyma, true) && Oplac(lane)) { NowaGra(lane); NaRozbieg(); }
            return;
        }
        // hold: the speed rises and falls; let go: the ball rolls
        if (e.type == EventType.MouseDown && silaR.Contains(e.mousePosition) && moze && BraxChampionsStanowisko.OdWejscia > .45f) { trzymaSila = true; silaOd = Time.unscaledTime; moc = 0f; }
        if (trzymaSila) moc = Mathf.PingPong((Time.unscaledTime - silaOd) / 1.2f, 1f);
        if (e.type == EventType.MouseUp && trzymaSila)
        {
            trzymaSila = false;
            if (moze) Rzut(kier, Mathf.Lerp(predkoscMin, predkoscMax, moc));
            moc = 0f;
        }
        if (e.type == EventType.Repaint)
        {
            BraxGui.Zaokraglony(silaR, h * .2f, moze ? BraxChampionsStanowisko.Ui.Czerwien : BraxChampionsStanowisko.Ui.Szary);
            if (trzymaSila) BraxGui.Zaokraglony(new Rect(silaR.x, silaR.y, Mathf.Max(h * .4f, silaR.width * moc), silaR.height), h * .2f, BraxChampionsStanowisko.Ui.Zloto);
            BraxGui.ObrysZaokraglony(silaR, h * .2f, BraxChampionsStanowisko.Ui.Zloto);
            ui.Tekst(silaR, trzymaSila ? "PUŚĆ = RZUĆ · " + Mathf.RoundToInt(Mathf.Lerp(predkoscMin, predkoscMax, moc) / 1.2944f * 3.6f) + " KM/H" : moze ? "PRZYTRZYMAJ · RZUĆ" : "CZEKAJ", .028f, trzymaSila ? Color.black : BraxChampionsStanowisko.Ui.Krem);
        }
        if (!moze) return;
        var f = faul[lane]; var start = StartRzutu();
        // a finger near the ball moves it along the foul line; down the lane it aims
        if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && !trzymaSila && ui.kam && !ui.dol.Contains(e.mousePosition) && !ui.gora.Contains(e.mousePosition))
        {
            var ray = ui.kam.ScreenPointToRay(new Vector3(e.mousePosition.x, Screen.height - e.mousePosition.y, 0f));
            if (new Plane(Vector3.up, f).Raycast(ray, out float dist))
            {
                var w = ray.GetPoint(dist); float u = w.z - f.z;
                if (u < 2.2f) { startX = w.x - f.x; var at = StartRzutu(); kula.position = at; kula.transform.position = at; }
                else
                {
                    var d = w - start; d.y = 0f;
                    float kat = Mathf.Clamp(Vector3.SignedAngle(Vector3.forward, d, Vector3.up), -maxKat, maxKat);
                    kier = Quaternion.Euler(0f, kat, 0f) * Vector3.forward;
                }
            }
        }
        // the aim on the lane: from the ball to the pins (straight; the hook bends it in the back third)
        if (e.type == EventType.Repaint)
        {
            var a0 = new Vector3(start.x, f.y + .01f, start.z); var a1 = a0 + kier * (glowa + .35f - (start.z - f.z));
            if (ui.Rzut(a0, out var A) && ui.Rzut(a1, out var B)) BraxChampionsStanowisko.Ui.Linia(A, B, new Color(1f, 1f, 1f, .75f), ui.s * .004f);
            if (hak != 0)
            {
                // the hook's curve: straight to 60 % of the lane, then the sideways pull (FixedUpdate) bends it - drawn for a
                // middle speed: x = a t^2 / 2 over the back 40 %
                float vSr = Mathf.Lerp(predkoscMin, predkoscMax, .6f), aH = hak * hakSila, u0 = glowa * .6f - (start.z - f.z);
                Vector3 pop = a0 + kier * Mathf.Max(0f, u0); bool mamPop = ui.Rzut(pop, out var P0);
                for (int s = 1; s <= 8; s++)
                {
                    float du = glowa * .4f * s / 8f, tt = du / vSr;
                    var pt = a0 + kier * (Mathf.Max(0f, u0) + du) + Vector3.right * (.5f * aH * tt * tt);
                    if (ui.Rzut(pt, out var P1)) { if (mamPop) BraxChampionsStanowisko.Ui.Linia(P0, P1, BraxChampionsStanowisko.Ui.Zloto, ui.s * .004f); P0 = P1; mamPop = true; }
                }
            }
        }
    }

    static readonly string[] TekstZasad =
    {
        "KRĘGLE · ZASADY (10 KRĘGLI)",
        "• Gra ma 10 ramek. W ramce masz 2 rzuty, by zbić 10 kręgli.",
        "• STRIKE (X): 10 w pierwszym rzucie = 10 pkt + punkty z 2 następnych rzutów.",
        "• SPARE (/): 10 w dwóch rzutach = 10 pkt + punkty z następnego rzutu.",
        "• Ramka otwarta: tyle punktów, ile kręgli zbitych. Rynna = 0.",
        "• 10. ramka: po strike albo spare 1–2 rzuty dodatkowe. Najwięcej 300 pkt (12 strike'ów).",
        "• Rywal rzuca swoją ramkę po Twojej; wygrywa więcej punktów po 10 ramkach.",
        "• Palec przy kuli = miejsce na linii; palec na torze = cel; ◀ ▶ = podkręcenie (kula skręca w ostatniej 1/3);",
        "  przytrzymaj RZUĆ — siła rośnie i spada, puść = rzut. Strike najłatwiej: kieszeń obok pierwszego kręgla.",
    };
    void Zasady(BraxChampionsStanowisko.Ui ui)
    {
        float s = ui.s; var r0 = new Rect(ui.ekran.x + s * .08f, ui.gora.yMax + s * .03f, ui.ekran.width - s * .16f, ui.dol.y - ui.gora.yMax - s * .06f);
        BraxGui.Zaokraglony(r0, s * .025f, new Color(.02f, .03f, .06f, .94f));
        BraxGui.ObrysZaokraglony(r0, s * .025f, BraxChampionsStanowisko.Ui.Zloto);
        float lh = (r0.height - s * .04f) / TekstZasad.Length;
        for (int i = 0; i < TekstZasad.Length; i++)
            ui.Tekst(new Rect(r0.x + s * .04f, r0.y + s * .02f + i * lh, r0.width - s * .08f, lh), TekstZasad[i], i == 0 ? .026f : .0175f,
                i == 0 ? BraxChampionsStanowisko.Ui.Zloto : BraxChampionsStanowisko.Ui.Krem, i == 0 ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
    }

    // ---------------- punktacja: real ten-pin scoring (BraxChampionsPiksele) ----------------
    // the lane's game is over when the player's (and, with a rival, the rival's) ten frames are bowled
    bool Koniec(int lane) => gry != null && lane >= 0 && lane < gry.Length && KoniecGry(gry[lane]) &&
                             (!zRywalem || gryRywala == null || lane >= gryRywala.Length || KoniecGry(gryRywala[lane]));

    // the other bowler steps up: the player's place, aim and hook kept while the rival bowls, and given back after
    void ZmienRzucajacego(int kto)
    {
        if (kto == Rywal) { hakGracza = hak; startXGracza = startX; kierGracza = kier; }
        else { hak = hakGracza; startX = startXGracza; kier = kierGracza; }
        naRuchu = kto; aiOd = -1f;
        BraxChampionsGry.Pokaz(kto == Rywal ? "RZUCA RYWAL" : "TWÓJ RZUT", 1.4f);
    }

    // the rival's ball: on a full rack the pocket beside the head pin with his hook, on a spare the middle of the pins left,
    // straight; his level's error on the aim and the speed
    void RzutRywala()
    {
        if (tor < 0 || !kula) return;
        var f = faul[tor];
        bool pelnyStojak = true; float sx = 0f; int ile = 0, glowny = -1; float gz = float.MaxValue;
        for (int i = 0; i < Pinow; i++)
        {
            int k = tor * Pinow + i; if (k >= miejsca.Length) continue;
            if (miejsca[k].z < gz) { gz = miejsca[k].z; glowny = k; }
            if (!stoiPrzed[i]) { pelnyStojak = false; continue; }
            sx += miejsca[k].x; ile++;
        }
        if (ile == 0 || glowny < 0) return;
        float v = Mathf.Lerp(predkoscMin, predkoscMax, pelnyStojak ? .68f : .55f);
        hak = pelnyStojak && poziom > 0 ? 2 : 0;
        float a = hak * hakSila, tLuk = glowa * .4f / Mathf.Max(1f, v), zjazd = .5f * a * tLuk * tLuk;
        float cx = pelnyStojak ? miejsca[glowny].x - Mathf.Sign(hak == 0 ? 1 : hak) * promien * .6f : sx / ile;
        startX = pelnyStojak && hak != 0 ? -Mathf.Sign(hak) * polowaToru * .35f : 0f;
        var s0 = StartRzutu(); var celPkt = new Vector3(cx - zjazd, f.y, f.z + glowa);
        var d = celPkt - s0; d.y = 0f;
        float kat = Vector3.SignedAngle(Vector3.forward, d, Vector3.up) + (Random.value + Random.value - 1f) * BladKata[poziom];
        kier = Quaternion.Euler(0f, Mathf.Clamp(kat, -maxKat, maxKat), 0f) * Vector3.forward;
        v *= 1f + (Random.value * 2f - 1f) * BladSily[poziom];
        var at = StartRzutu(); kula.position = at; kula.transform.position = at;
        Rzut(kier, Mathf.Clamp(v, predkoscMin, predkoscMax));
    }
    static int Suma(Gra g) => BraxChampionsPiksele.Suma(g.rzuty, g.n);
    static void Pozycja(int[] r, int n, out int ramka, out int wRamce, out bool komplet, out bool koniec) => BraxChampionsPiksele.Pozycja(r, n, out ramka, out wRamce, out komplet, out koniec);
    // the status board (reception, offices): -1 = free lane, else its running total; whether that game is over
    public int Wynik(int lane) { var g = gry != null && lane >= 0 && lane < gry.Length ? gry[lane] : null; return g == null || g.n == 0 ? -1 : Suma(g); }
    public bool Skonczona(int lane) => Koniec(lane);
    public int Tory => faul.Length;

    void Status()
    {
        var g = tor >= 0 ? gry[tor] : null; if (g == null) return;
        if (!gracz || (gracz.transform.position - faul[tor]).sqrMagnitude > 18f * 18f) return;
        Pozycja(g.rzuty, g.n, out int ramka, out int wRamce, out _, out bool koniec);
        BraxChampionsGry.Ustaw("KRĘGLE · TOR " + (tor + 1) + (koniec ? " · KONIEC" : " · RAMKA " + (ramka + 1) + " · RZUT " + (wRamce + 1)) + " · " + Suma(g) + " PKT");
    }

    // ---------------- ekran wyniku nad torem i na konsoli (400 x 128) ----------------
    void Rysuj(int lane)
    {
        var g = gry[lane]; if (g == null) return;
        bool ekran = lane < ekrany.Length && ekrany[lane], konsola = lane < konsole.Length && konsole[lane];
        if (!ekran && !konsola) return;
        if (!g.tex)
        {
            g.tex = new Texture2D(BraxChampionsPiksele.TorW, BraxChampionsPiksele.TorH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "E1 tor " + (lane + 1) };
            g.px = new Color32[BraxChampionsPiksele.TorW * BraxChampionsPiksele.TorH];
            var baza = ekran ? ekrany[lane].sharedMaterial : konsole[lane].sharedMaterial;
            var m = new Material(baza) { name = "E1 ekran toru " + (lane + 1) };
            m.SetTexture("_MainTex", g.tex); m.SetTexture("_EmissionMap", g.tex);
            m.SetColor("_Color", Color.white); m.SetColor("_EmissionColor", new Color(1.05f, 1.05f, 1.1f));
            if (ekran) ekrany[lane].sharedMaterial = m;
            if (konsola) konsole[lane].sharedMaterial = m;
        }
        BraxChampionsPiksele.TabelaToru(g.px, lane, g.rzuty, g.n);
        g.tex.SetPixels32(g.px); g.tex.Apply(false);
    }

    // ---- Unity 6 renamed velocity / drag (linearVelocity / linearDamping)
    static Vector3 Predkosc(Rigidbody b)
    {
#if UNITY_6000_0_OR_NEWER
        return b.linearVelocity;
#else
        return b.velocity;
#endif
    }
    static void Predkosc(Rigidbody b, Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        b.linearVelocity = v;
#else
        b.velocity = v;
#endif
    }
}
