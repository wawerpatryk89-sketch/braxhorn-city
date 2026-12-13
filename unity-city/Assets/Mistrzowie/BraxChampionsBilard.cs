using System.Collections.Generic;
using UnityEngine;
using Efekt = BraxDzwiekiE1.D;
#if UNITY_6000_0_OR_NEWER
using FizMat = UnityEngine.PhysicsMaterial;
using FizLacz = UnityEngine.PhysicsMaterialCombine;
#else
using FizMat = UnityEngine.PhysicMaterial;
using FizLacz = UnityEngine.PhysicMaterialCombine;
#endif

// Owner 10.11 20:45-20:50 ("funkcjonalne, nie na wystawę ... jak najbardziej realistyczne"): the 18 billiard tables of E1
// are PLAYED. One component for the billiards hall (BraxChampionsE1 writes its configuration): 16 real phenolic balls a
// table (57 mm, solids 1-7, the 8, stripes 9-15), real pockets, cushions of bouncy rubber; only the table being played is
// live, the others sleep (kinematic); nothing runs further than 60 m away.
// Owner 24.11 01:32: played the casino's way (BraxChampionsStanowisko): AKCJA at a table opens it - the camera over the table,
// the player out of the picture ("bez postaci"), the walking controls rest; a finger on the cloth aims, ◀ ▶ fine; hold UDERZ
// (the power rises and falls), let go = the shot.
// Owner 5.12 ("zrób prawidłową rozgrywkę w bilard, tak jak są gry w bilard bez postaci", "mechanikę lepszą i zasady jasne"):
// as the big mobile pool games:
//   - 8-BIL against a rival (the computer: ŁATWY / ŚREDNI / MISTRZ) by the rules of the WPA, shown on the screen (ZASADY):
//     the break, the open table, the group from the first ball potted after it (PEŁNE 1-7 / POŁÓWKI 9-15), the turn kept
//     while you pot your own balls, the fouls (the cue ball in a pocket, no ball hit, the rival's ball or the 8 hit first,
//     no cushion after the contact, a ball off the table) give the rival the cue ball IN HAND (he places it anywhere), the 8
//     last - potted early or with a foul loses the game, on the break the table is racked again; or TRENING (all 15, alone);
//   - the rack as a real 8-ball rack (the 1 at the apex, the 8 in the middle of the third row, a solid and a stripe in the
//     back corners);
//   - the guide as in the pool games: the line to the GHOST BALL (where the cue ball touches), the struck ball's line, the cue
//     ball's line after the contact; red when the first ball hit would be a foul;
//   - SPIN (PODKRĘCENIE): the tip on the cue ball - top = follow, bottom = draw (back), left / right = side (it changes the
//     angle off the cushion);
//   - the cloth's real friction instead of plain damping: a ball slides, then rolls (5/7 of its speed), its spin grips the
//     cloth - follow, draw and stun shots happen by themselves; rolling resistance 0.012, sliding 0.2 (real cloth);
//   - the rival's turn plays itself: he looks for the best ball and pocket (the cut angle, the distance, the way clear),
//     aims with the cue (the error of his level) and shoots; with the cue ball in hand he places it for a straight shot.
// 5.12 (owner: "za wszystko trzeba płacić"): the table is rented by the hour (40 zł, BraxPortfel).
public sealed class BraxChampionsBilard : MonoBehaviour, IBraxInterakcja, IBraxStanowisko, IBraxStanowiskoGotowka
{
    // 5.12 (owner: "za wszystko trzeba płacić ... atrakcje w E1 też ... jak w normalnym życiu"): a table is rented by the hour,
    // as in a real billiards hall - 40 zł from the player's wallet (BraxPortfel) when the table is opened or a new partie racked
    // with no time left on it; the time left in the top bar and at AKCJA
    public const int CenaGodziny = 40;
    float[] wynajetyDo;
    bool Wynajety(int t) => wynajetyDo != null && t >= 0 && t < wynajetyDo.Length && Time.realtimeSinceStartup < wynajetyDo[t];
    int Minut(int t) => Wynajety(t) ? Mathf.CeilToInt((wynajetyDo[t] - Time.realtimeSinceStartup) / 60f) : 0;
    bool Wynajmij(int t)
    {
        if (Wynajety(t)) return true;
        if (!BraxPortfel.Zaplac(CenaGodziny, "bilard E1 · stół " + (t + 1) + " · godzina")) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3f); return false; }
        if (wynajetyDo == null || wynajetyDo.Length != stoly.Length) wynajetyDo = new float[stoly.Length];
        wynajetyDo[t] = Time.realtimeSinceStartup + 3600f;
        BraxChampionsGry.Pokaz("STÓŁ " + (t + 1) + " WYNAJĘTY NA GODZINĘ · " + BraxPortfel.Kwota(CenaGodziny), 2.4f);
        return true;
    }

    public Vector3[] stoly = new Vector3[0];         // centre of each table's cloth (world), y = cloth surface
    public float polX = .757f, polZ = 1.527f;        // half sizes of the playing field (world; the long side along z)
    public float r = .037f;                          // ball radius (world)
    public Rigidbody[] bile = new Rigidbody[0];      // 16 per table: [t * 16] = cue ball, then 1..15
    public Vector3[] luzy = new Vector3[0];          // the 6 pocket centres relative to the table centre (world)
    public float promienLuzy = .084f;
    public Transform kij;                            // the cue (tip at its origin, the butt back along -z)
    public Collider[] bandy = new Collider[0];       // cushion colliders (bouncy rubber)
    public float sila = 3.6f, silaMocna = 6.6f;      // world m/s
    public float zasieg = 2.6f;                      // how far from the cue ball the player can take the shot

    // the cloth (real values for a worsted cloth and phenolic balls): sliding friction, rolling resistance, spin decay
    public const float TarcieSlizg = .2f, TarcieToczenie = .012f, TarcieObrot = .044f, Grawitacja = 9.81f;
    public const float PromienRealny = .0286f;      // m (the generator's PoolBall)

    const int Bil = 16, Gracz = 0, Rywal = 1;
    public enum Tryb { OsiemBil, Trening }
    public static readonly string[] Poziomy = { "ŁATWY", "ŚREDNI", "MISTRZ" };
    static readonly float[] BladKata = { 2.2f, .9f, .3f };          // the rival's aim error (deg, at most)
    static readonly float[] BladSily = { .18f, .10f, .05f };        // and of his power (share)

    int stol = -1; bool ruch, gotowe, aktywne; float spokojOd, sprawdz, uderzenieDo;
    Vector3[] start;
    bool[] wbita; int wbite, uderzenia;
    Vector3 cel; bool celuje;
    Collider[] kol; Renderer[][] widok;
    BraxGymPlayer gracz;
    float skala = 1f;                                // world units per real metre (K)
    readonly Dictionary<Rigidbody, int> indeksBili = new Dictionary<Rigidbody, int>();
    readonly HashSet<Collider> bandySet = new HashSet<Collider>();
    // the game at the table (BraxChampionsStanowisko): the aim (horizontal unit), the power held, the spin (tip on the cue ball)
    Vector3 kierunek = Vector3.forward; bool trzymaSila; float silaOd, moc;
    Vector2 podkrecenie;                             // x = side (−1 left .. 1 right), y = top (1 follow) .. bottom (−1 draw)

    // ---- 8-ball state of the live table
    Tryb tryb = Tryb.OsiemBil; int poziom = 1;
    int naRuchu = Gracz, rozbija = Gracz;
    readonly int[] grupa = new int[2];               // 0 = not yet (open table), 1 = PEŁNE (1-7), 2 = POŁÓWKI (9-15)
    bool rozbicie = true, bilaWReku, ustawiaBiala, koniec, zasady; int zwyciezca = -1;
    string komunikat = "";
    // this shot
    int pierwsza = -1; bool banda, bialaWLuzie, zaStolem, naOsemkePrzed;
    readonly List<int> wbiteTeraz = new List<int>();
    // the rival's turn
    int faza; float fazaOd; Vector3 aiKier; float aiSila; Vector2 aiSpin;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    readonly BraxDzwiekiE1 dzwieki = new BraxDzwiekiE1();
    bool Slucham => isActiveAndEnabled && BraxChampionsStanowisko.Gra(this, stol);
    void Dzwiek(Efekt d, float sila = 1f) { if (Slucham) dzwieki.Graj(this, d, sila); }
    void OnDisable() { dzwieki.Zwolnij(); BraxInterakcje.Usun(this); }
    void OnApplicationPause(bool pauza) { if (pauza) dzwieki.Stop(); }

    void Start()
    {
        int n = bile.Length;
        start = new Vector3[n]; wbita = new bool[n]; kol = new Collider[n]; widok = new Renderer[n][];
        skala = r > 1e-5f ? r / PromienRealny : 1f;
        var bila = new FizMat("bila") { bounciness = .92f, dynamicFriction = .05f, staticFriction = .06f, bounceCombine = FizLacz.Maximum, frictionCombine = FizLacz.Minimum };
        var banda = new FizMat("banda") { bounciness = .74f, dynamicFriction = .12f, staticFriction = .14f, bounceCombine = FizLacz.Average, frictionCombine = FizLacz.Average };
        for (int i = 0; i < n; i++)
        {
            var b = bile[i]; if (!b) continue;
            start[i] = b.position; kol[i] = b.GetComponent<Collider>(); widok[i] = b.GetComponentsInChildren<Renderer>(true);
            if (kol[i]) kol[i].sharedMaterial = bila;
            b.isKinematic = true; b.maxAngularVelocity = 250f;
            indeksBili[b] = i;
            var s = b.GetComponent<BraxChampionsBilardBila>(); if (!s) s = b.gameObject.AddComponent<BraxChampionsBilardBila>();
            s.stol = this; s.k = i;
        }
        foreach (var c in bandy) if (c) { c.sharedMaterial = banda; bandySet.Add(c); }
        if (kij) kij.gameObject.SetActive(false);
        gotowe = true;
    }

    // the status board (reception, offices): -1 = the table is free, else balls potted in the partie being played
    public int Wbite(int t) => gotowe && t == stol && uderzenia > 0 ? wbite : -1;
    public int Stoly => stoly.Length;

    static int Grupa(int n) => n >= 1 && n <= 7 ? 1 : n >= 9 && n <= 15 ? 2 : 0;
    static string NazwaGrupy(int g) => g == 1 ? "PEŁNE 1–7" : g == 2 ? "POŁÓWKI 9–15" : "STÓŁ OTWARTY";
    int Zostalo(int g) { int z = 0; for (int n = 1; n < Bil; n++) if (Grupa(n) == g && !wbita[stol * Bil + n]) z++; return z; }
    bool NaOsemke(int kto) => grupa[kto] != 0 && Zostalo(grupa[kto]) == 0;
    string Kto(int kto) => kto == Gracz ? "TY" : "RYWAL (" + Poziomy[poziom] + ")";

    // ---------------- interakcja ----------------
    int Stol(Vector3 p)
    {
        int best = -1; float bd = float.MaxValue;
        for (int t = 0; t < stoly.Length; t++)
        {
            var d = p - stoly[t]; if (Mathf.Abs(d.y) > 2.5f) continue;
            float dx = Mathf.Max(0f, Mathf.Abs(d.x) - polX), dz = Mathf.Max(0f, Mathf.Abs(d.z) - polZ);
            float m = Mathf.Sqrt(dx * dx + dz * dz);
            if (m < 1.4f && m < bd) { bd = m; best = t; }
        }
        return best;
    }
    Rigidbody Biala(int t) => bile[t * Bil];

    public string Kontekst(Vector3 p)
    {
        if (!gotowe || BraxChampionsStanowisko.Aktywne) return "";
        int t = Stol(p); if (t < 0) return "";
        return "GRAJ · BILARD · STÓŁ " + (t + 1) + (Wynajety(t) ? " · ZOSTAŁO " + Minut(t) + " MIN" : " · " + CenaGodziny + " ZŁ / GODZ.");
    }

    public bool Wykonaj(Vector3 p)
    {
        int t = Stol(p); if (t < 0 || BraxChampionsStanowisko.Aktywne) return false;
        if (!Wynajmij(t)) return true;
        Przejmij(t);
        // the first aim: from the cue ball to the rack's apex
        var d = bile[t * Bil + 1].position - Biala(t).position; d.y = 0f;
        if (d.sqrMagnitude > 1e-6f && !(t == stol && uderzenia > 0)) kierunek = d.normalized;
        trzymaSila = false; moc = 0f;
        BraxChampionsStanowisko.Wejdz(this, t);
        return true;
    }

    // this table becomes the live one (a new partie racked, unless it is the one being played)
    void Przejmij(int t)
    {
        if (t == stol) return;
        if (stol >= 0) Usypiaj(stol);
        stol = t; wbite = 0; uderzenia = 0; ruch = false;
        for (int i = 0; i < Bil; i++) { int k = t * Bil + i; if (wbita[k]) { Widac(k, true); wbita[k] = false; } }
        Rozstaw(t);
    }

    // a new partie: the balls on a real 8-ball rack, the cue ball on the head spot, the 8-ball state from the start
    void Rozstaw(int t)
    {
        var miejsca = Stojak(t);
        for (int i = 0; i < Bil; i++)
        {
            int k = t * Bil + i; var b = bile[k]; if (!b) continue;
            if (!b.isKinematic) { Predkosc(b, Vector3.zero); b.angularVelocity = Vector3.zero; }
            b.isKinematic = true; var at = i == 0 || miejsca == null ? start[k] : miejsca[i];
            b.position = at; b.transform.position = at; b.transform.rotation = Quaternion.identity;
            Widac(k, true); wbita[k] = false;
        }
        if (t == stol)
        {
            wbite = 0; uderzenia = 0; grupa[0] = grupa[1] = 0; rozbicie = true; koniec = false; zwyciezca = -1;
            bilaWReku = ustawiaBiala = false; naRuchu = rozbija; faza = 0; podkrecenie = Vector2.zero;
            komunikat = tryb == Tryb.Trening ? "TRENING · WBIJ WSZYSTKIE 15" : (naRuchu == Gracz ? "TWOJE ROZBICIE · UDERZ MOCNO" : "ROZBIJA RYWAL");
        }
        BraxChampionsGry.Pokaz("STÓŁ " + (t + 1) + " · ROZSTAWIONE", 1.4f);
    }

    // the 15 rack spots the generator placed, given to the balls as a real 8-ball rack: the 1 at the apex (nearest the
    // head), the 8 in the middle of the third row, a solid and a stripe in the back corners, the rest mixed (by the table's
    // partie number: the same rack never twice in a row)
    Vector3[] Stojak(int t)
    {
        var p = new List<Vector3>(15);
        for (int i = 1; i < Bil; i++) p.Add(start[t * Bil + i]);
        var srodek = Vector3.zero; foreach (var q in p) srodek += q; srodek /= p.Count;
        var os = srodek - start[t * Bil]; os.y = 0f; if (os.sqrMagnitude < 1e-6f) return null; os.Normalize();
        var bok = Vector3.Cross(Vector3.up, os);
        p.Sort((a, b) => Vector3.Dot(a - srodek, os).CompareTo(Vector3.Dot(b - srodek, os)));
        int[] rzad = { 0, 1, 1, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 4 };
        int srodkowy = -1, lewy = -1, prawy = -1; float sm = float.MaxValue, lm = float.MaxValue, pm = float.MinValue;
        for (int i = 0; i < 15; i++)
        {
            float b = Vector3.Dot(p[i] - srodek, bok);
            if (rzad[i] == 2 && Mathf.Abs(b) < sm) { sm = Mathf.Abs(b); srodkowy = i; }
            if (rzad[i] == 4 && b < lm) { lm = b; lewy = i; }
            if (rzad[i] == 4 && b > pm) { pm = b; prawy = i; }
        }
        var wynik = new Vector3[Bil]; var wolne = new List<int>();
        for (int i = 0; i < 15; i++) if (i != 0 && i != srodkowy && i != lewy && i != prawy) wolne.Add(i);
        var los = new System.Random(stoly.Length * 7919 + t * 104729 + uderzenia + System.Environment.TickCount % 997);
        bool pelnaLewa = los.Next(2) == 0;
        wynik[1] = p[0]; wynik[8] = p[Mathf.Max(0, srodkowy)];
        int pelnaRog = pelnaLewa ? lewy : prawy, polowkaRog = pelnaLewa ? prawy : lewy;
        var pozostale = new List<int>();
        for (int n = 2; n < Bil; n++) if (n != 8) pozostale.Add(n);
        int rogP = pozostale.Find(n => Grupa(n) == 1); pozostale.Remove(rogP);
        int rogS = pozostale.Find(n => Grupa(n) == 2); pozostale.Remove(rogS);
        wynik[rogP] = p[Mathf.Max(0, pelnaRog)]; wynik[rogS] = p[Mathf.Max(0, polowkaRog)];
        for (int i = pozostale.Count - 1; i > 0; i--) { int j = los.Next(i + 1); int tmp = pozostale[i]; pozostale[i] = pozostale[j]; pozostale[j] = tmp; }
        for (int i = 0; i < wolne.Count && i < pozostale.Count; i++) wynik[pozostale[i]] = p[wolne[i]];
        return wynik;
    }
    void Widac(int k, bool on) { if (kol[k]) kol[k].enabled = on; foreach (var w in widok[k]) if (w) w.enabled = on; }

    void Uderz(int t, Vector3 d, float v)
    {
        Przejmij(t);
        gracz = BraxChampionsGry.Gracz;
        for (int i = 0; i < Bil; i++)
        {
            int k = t * Bil + i; var b = bile[k]; if (!b || wbita[k]) continue;
            b.isKinematic = false; b.WakeUp();
            // the cloth's friction is done in FixedUpdate (slide, roll, spin); only a trace of plain damping stays
            b.linearDampingCompat(.02f); b.angularDampingCompat(.05f);
            if (gracz && gracz.body && kol[k]) Physics.IgnoreCollision(kol[k], gracz.body, true);
        }
        var cue = Biala(t); d.y = 0f; d.Normalize();
        Predkosc(cue, d * v);
        if (v > 0f) Dzwiek(Efekt.Kij, Mathf.Lerp(.46f, 1f, Mathf.Clamp01(v / silaMocna)));
        // the tip's offset on the cue ball: up to half its radius off the centre gives a spin of up to 1.25 v / r
        var poziomo = Vector3.Cross(Vector3.up, d) * (v / r) * 1.25f * Mathf.Clamp(podkrecenie.y, -1f, 1f);
        cue.angularVelocity = poziomo + Vector3.up * (v / r) * 1.25f * Mathf.Clamp(podkrecenie.x, -1f, 1f);
        uderzenia++; ruch = true; spokojOd = 0f;
        cel = d; uderzenieDo = Time.time + .25f;
        pierwsza = -1; banda = bialaWLuzie = zaStolem = false; wbiteTeraz.Clear();
        naOsemkePrzed = tryb == Tryb.OsiemBil && NaOsemke(naRuchu);
        if (naRuchu == Gracz) BraxChampionsGry.Pokaz(v > silaMocna * .85f ? "MOCNE UDERZENIE" : "UDERZENIE", .7f);
    }

    void Usypiaj(int t)
    {
        for (int i = 0; i < Bil; i++)
        {
            var b = bile[t * Bil + i]; if (!b) continue;
            if (!b.isKinematic) { Predkosc(b, Vector3.zero); b.angularVelocity = Vector3.zero; }
            b.isKinematic = true;
        }
    }

    // ---------------- contacts (BraxChampionsBilardBila on every ball) ----------------
    public void Kontakt(int k, Collision c)
    {
        if (!ruch || stol < 0 || k / Bil != stol || c == null) return;
        int ja = k % Bil;
        if (c.rigidbody && indeksBili.TryGetValue(c.rigidbody, out int inny) && inny / Bil == stol)
        {
            int on = inny % Bil;
            if (k < inny) Dzwiek(Efekt.Bile, BraxDzwiekiE1.Sila(c));
            if (pierwsza < 0) { if (ja == 0 && on != 0) pierwsza = on; else if (on == 0 && ja != 0) pierwsza = ja; }
            return;
        }
        if (c.collider && bandySet.Contains(c.collider))
        {
            Dzwiek(Efekt.Banda, BraxDzwiekiE1.Sila(c));
            if (pierwsza >= 0) banda = true;
            // side spin off the cushion: the cue ball leaves along it a little faster or slower, as the english grips the rubber
            if (ja == 0 && c.contactCount > 0)
            {
                var b = bile[k]; var nrm = c.GetContact(0).normal; nrm.y = 0f;
                if (nrm.sqrMagnitude > 1e-6f)
                {
                    nrm.Normalize(); var styczna = Vector3.Cross(Vector3.up, nrm);
                    float boczna = b.angularVelocity.y * r * .3f;
                    Predkosc(b, Predkosc(b) + styczna * boczna);
                    var w = b.angularVelocity; w.y *= .4f; b.angularVelocity = w;
                }
            }
        }
    }

    // ---------------- pętla ----------------
    void Update()
    {
        if (!gotowe) return;
        if (Time.timeScale == 0f || AudioListener.pause) dzwieki.UciszTor();
        if (Time.unscaledTime >= sprawdz)
        {
            sprawdz = Time.unscaledTime + .4f;
            gracz = BraxChampionsGry.Gracz;
            aktywne = gracz && (gracz.transform.position - transform.position).sqrMagnitude < 60f * 60f;
        }
        if (!aktywne || !gracz) { if (kij && kij.gameObject.activeSelf) kij.gameObject.SetActive(false); return; }
        bool gra = stol >= 0 && BraxChampionsStanowisko.Gra(this, stol);
        if (gra) RuchRywala();
        // the cue: behind the cue ball along the aim, drawn back by the power held (or striking right after a shot)
        bool mojRuch = naRuchu == Gracz || tryb == Tryb.Trening;
        bool rywalCeluje = gra && tryb == Tryb.OsiemBil && naRuchu == Rywal && faza == 2 && !ruch;
        celuje = gra && !ruch && !koniec && wbite < 15 && ((mojRuch && !ustawiaBiala) || rywalCeluje);
        if (trzymaSila) moc = Mathf.PingPong((Time.unscaledTime - silaOd) / 1.3f, 1f);
        if (kij)
        {
            bool uderza = Time.time < uderzenieDo && stol >= 0;
            if (celuje || uderza)
            {
                var cue = Biala(stol).position;
                var d = uderza ? cel : rywalCeluje ? aiKier : kierunek; d.y = 0f; if (d.sqrMagnitude < 1e-6f) d = Vector3.forward; d.Normalize();
                float m = rywalCeluje ? Mathf.Clamp01((Time.unscaledTime - fazaOd) / .9f) * .6f : moc;
                float cofniecie = uderza ? Mathf.Lerp(.02f, .06f + .30f * m, (uderzenieDo - Time.time) / .25f) : .06f + (trzymaSila || rywalCeluje ? .30f * m : .02f * Mathf.Sin(Time.time * 3f) + .02f);
                var tip = cue - d * (r + cofniecie) + Vector3.up * .01f;
                kij.SetPositionAndRotation(tip, Quaternion.LookRotation(Quaternion.AngleAxis(6f, Vector3.Cross(Vector3.up, d)) * d));
                if (!kij.gameObject.activeSelf) kij.gameObject.SetActive(true);
            }
            else if (kij.gameObject.activeSelf) kij.gameObject.SetActive(false);
        }
    }

    // ---------------- the game at the table (BraxChampionsStanowisko) ----------------
    public string Tytul(int t) => "E1 · BILARD · STÓŁ " + (t + 1) + (tryb == Tryb.OsiemBil ? " · 8-BIL" : " · TRENING") + (Wynajety(t) ? " · " + Minut(t) + " MIN" : " · CZAS MINĄŁ");
    // straight over the table, its long side across the screen (as the pool games)
    public void Kadr(int t, Camera cam, out Vector3 oko, out Quaternion obrot)
    {
        var c = stoly[t]; float a = 6f * Mathf.Deg2Rad;
        var n = Vector3.up * Mathf.Cos(a) + Vector3.left * Mathf.Sin(a);
        BraxChampionsStanowisko.Kadruj(cam, c, n, Vector3.right, 2f * polZ + .55f, 2f * polX + .45f, out oko, out obrot);
    }
    public void Wstal(int t) { dzwieki.Stop(); trzymaSila = false; moc = 0f; zasady = false; if (kij) kij.gameObject.SetActive(false); }

    public void Panel(int t, BraxChampionsStanowisko.Ui ui)
    {
        if (t != stol) return;
        var e = Event.current; var dolR = ui.dol; float p = ui.m, h = dolR.height - 2f * p, y = dolR.y + p;
        bool osiem = tryb == Tryb.OsiemBil;
        bool mojRuch = !osiem || naRuchu == Gracz;
        bool moze = !ruch && !koniec && mojRuch && (osiem || wbite < 15) && !ustawiaBiala;
        float w = dolR.width;
        var graczR = new Rect(dolR.x + p, y, w * .155f, h);
        var rywalR = new Rect(graczR.xMax + p * .6f, y, w * .155f, h);
        var spinR = new Rect(rywalR.xMax + p, y + h * .04f, h * .92f, h * .92f);
        var lewoR = new Rect(spinR.xMax + p, y + h * .12f, h * .62f, h * .76f);
        var prawoR = new Rect(lewoR.xMax + p * .5f, lewoR.y, lewoR.width, lewoR.height);
        var silaR = new Rect(dolR.xMax - p - w * .24f, y, w * .24f, h);
        var info = new Rect(prawoR.xMax + p, y, silaR.x - prawoR.xMax - 2f * p, h * .62f);
        var opcje = new Rect(info.x, y + h * .66f, info.width, h * .34f);
        // the two players (or the training's count)
        if (osiem)
        {
            ui.Pole(graczR, (naRuchu == Gracz && !koniec ? "▶ " : "") + "TY", grupa[Gracz] == 0 ? "—" : NazwaGrupy(grupa[Gracz]).Split(' ')[0] + " · " + Zostalo(grupa[Gracz]),
                naRuchu == Gracz && !koniec ? BraxChampionsStanowisko.Ui.Zloto : BraxChampionsStanowisko.Ui.Krem);
            ui.Pole(rywalR, (naRuchu == Rywal && !koniec ? "▶ " : "") + "RYWAL · " + Poziomy[poziom], grupa[Rywal] == 0 ? "—" : NazwaGrupy(grupa[Rywal]).Split(' ')[0] + " · " + Zostalo(grupa[Rywal]),
                naRuchu == Rywal && !koniec ? BraxChampionsStanowisko.Ui.Zloto : BraxChampionsStanowisko.Ui.Krem);
        }
        else
        {
            ui.Pole(graczR, "WBITE", wbite + " / 15", wbite >= 15 ? BraxChampionsStanowisko.Ui.Zloto : BraxChampionsStanowisko.Ui.Krem);
            ui.Pole(rywalR, "UDERZENIA", uderzenia.ToString(), BraxChampionsStanowisko.Ui.Krem);
        }
        // the spin: the tip on the cue ball (tap = there; the middle = none)
        Podkrecenie(ui, spinR, moze);
        if (ui.Przycisk(lewoR, "◀", BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, moze)) kierunek = Quaternion.Euler(0f, -.4f, 0f) * kierunek;
        if (ui.Przycisk(prawoR, "▶", BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, moze)) kierunek = Quaternion.Euler(0f, .4f, 0f) * kierunek;
        string stan = ruch ? "BILE W RUCHU" : komunikat.Length > 0 ? komunikat : mojRuch ? "PALEC NA STOLE = CELUJ" : "RUCH RYWALA";
        ui.Tekst(info, stan, .020f, BraxChampionsStanowisko.Ui.Krem);
        // the options: ZASADY always; the mode and the rival's level only before the break
        float ow = (opcje.width - 2f * p * .5f) / 3f;
        var zasR = new Rect(opcje.x, opcje.y, ow, opcje.height);
        var trybR = new Rect(zasR.xMax + p * .5f, opcje.y, ow, opcje.height);
        var pozR = new Rect(trybR.xMax + p * .5f, opcje.y, ow, opcje.height);
        if (ui.Przycisk(zasR, zasady ? "ZAMKNIJ" : "ZASADY", BraxChampionsStanowisko.Ui.Granat, BraxChampionsStanowisko.Ui.Krem)) zasady = !zasady;
        bool przedRozbiciem = uderzenia == 0 && !ruch;
        if (ui.Przycisk(trybR, osiem ? "8-BIL" : "TRENING", BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, przedRozbiciem))
        { tryb = osiem ? Tryb.Trening : Tryb.OsiemBil; Rozstaw(t); }
        if (ui.Przycisk(pozR, "RYWAL: " + Poziomy[poziom], BraxChampionsStanowisko.Ui.Szary, BraxChampionsStanowisko.Ui.Krem, przedRozbiciem && osiem))
            poziom = (poziom + 1) % Poziomy.Length;
        // the end of the partie, the cue ball in hand, or the shot
        bool partiaKoniec = osiem ? koniec : wbite >= 15;
        if (partiaKoniec)
        {
            if (ui.Przycisk(silaR, Wynajety(t) ? "NOWA PARTIA" : "NOWA PARTIA · " + CenaGodziny + " ZŁ / GODZ.", BraxChampionsStanowisko.Ui.Zielen, BraxChampionsStanowisko.Ui.Krem, !ruch, true) && Wynajmij(t))
            {
                rozbija = osiem ? 1 - rozbija : Gracz;
                Rozstaw(t); var d0 = bile[t * Bil + 1].position - Biala(t).position; d0.y = 0f; if (d0.sqrMagnitude > 1e-6f) kierunek = d0.normalized;
            }
        }
        else if (ustawiaBiala && mojRuch && !ruch)
        {
            if (ui.Przycisk(silaR, "BIAŁA USTAWIONA · CELUJ", BraxChampionsStanowisko.Ui.Zielen, BraxChampionsStanowisko.Ui.Krem, true, true))
            { ustawiaBiala = false; bilaWReku = false; komunikat = "CELUJ · PRZYTRZYMAJ UDERZ"; }
        }
        else
        {
            // hold: the power rises and falls; let go: the shot
            if (e.type == EventType.MouseDown && silaR.Contains(e.mousePosition) && moze && BraxChampionsStanowisko.OdWejscia > .45f) { trzymaSila = true; silaOd = Time.unscaledTime; moc = 0f; }
            if (e.type == EventType.MouseUp && trzymaSila)
            {
                trzymaSila = false;
                if (moze) { komunikat = ""; Uderz(t, kierunek, Mathf.Lerp(.5f, silaMocna * 1.15f, Mathf.Pow(Mathf.Max(moc, .04f), 1.4f))); }
                moc = 0f;
            }
            if (e.type == EventType.Repaint)
            {
                BraxGui.Zaokraglony(silaR, h * .2f, moze ? BraxChampionsStanowisko.Ui.Czerwien : BraxChampionsStanowisko.Ui.Szary);
                if (trzymaSila) BraxGui.Zaokraglony(new Rect(silaR.x, silaR.y, Mathf.Max(h * .4f, silaR.width * moc), silaR.height), h * .2f, BraxChampionsStanowisko.Ui.Zloto);
                BraxGui.ObrysZaokraglony(silaR, h * .2f, BraxChampionsStanowisko.Ui.Zloto);
                ui.Tekst(silaR, trzymaSila ? "PUŚĆ = UDERZ · " + Mathf.RoundToInt(moc * 100f) + "%" : moze ? "PRZYTRZYMAJ · UDERZ" : "CZEKAJ", .026f, trzymaSila ? Color.black : BraxChampionsStanowisko.Ui.Krem);
            }
        }
        if (zasady) { Zasady(ui); return; }
        // the cue ball in hand: a finger on the cloth puts it there (inside the field, never on a ball)
        if (ustawiaBiala && mojRuch && !ruch)
        {
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && ui.kam && !ui.dol.Contains(e.mousePosition) && !ui.gora.Contains(e.mousePosition))
            {
                var ray = ui.kam.ScreenPointToRay(new Vector3(e.mousePosition.x, Screen.height - e.mousePosition.y, 0f));
                var pl0 = new Plane(Vector3.up, Biala(t).position);
                if (pl0.Raycast(ray, out float dist0)) PolozBiala(t, ray.GetPoint(dist0));
            }
            return;
        }
        if (!moze) return;
        // a finger on the cloth: the cue ball goes toward it
        if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && !trzymaSila && ui.kam && !ui.dol.Contains(e.mousePosition) && !ui.gora.Contains(e.mousePosition))
        {
            var ray = ui.kam.ScreenPointToRay(new Vector3(e.mousePosition.x, Screen.height - e.mousePosition.y, 0f));
            var pl = new Plane(Vector3.up, Biala(t).position);
            if (pl.Raycast(ray, out float dist))
            {
                var d = ray.GetPoint(dist) - Biala(t).position; d.y = 0f;
                if (d.sqrMagnitude > r * r) kierunek = d.normalized;
            }
        }
        // the guide (the pool games' way): the line to the ghost ball, the ghost ball, the struck ball's line and the cue
        // ball's line after the contact; red when that first ball would be a foul
        if (e.type == EventType.Repaint)
        {
            var c0 = Biala(t).position;
            float daleko = 2f * (polX + polZ);
            Vector3 c1 = c0 + kierunek * daleko; Rigidbody trafiona = null;
            if (Physics.SphereCast(c0, r * .98f, kierunek, out var hit, daleko, ~0, QueryTriggerInteraction.Ignore))
            {
                c1 = c0 + kierunek * hit.distance;
                if (hit.rigidbody && hit.rigidbody != Biala(t)) trafiona = hit.rigidbody;
            }
            bool zly = osiem && trafiona && indeksBili.TryGetValue(trafiona, out int ti) && !Dozwolona(ti % Bil);
            var kolor = zly ? new Color(1f, .3f, .3f, .9f) : new Color(1f, 1f, 1f, .85f);
            if (ui.Rzut(c0, out var A) && ui.Rzut(c1, out var B))
            {
                BraxChampionsStanowisko.Ui.Linia(A, B, kolor, ui.s * .004f);
                Kolko(ui, c1, r, kolor);
                if (trafiona)
                {
                    var bc = trafiona.position; var od = bc - c1; od.y = 0f;
                    if (od.sqrMagnitude > 1e-6f)
                    {
                        od.Normalize();
                        if (ui.Rzut(bc, out var C) && ui.Rzut(bc + od * .40f * skala, out var D)) BraxChampionsStanowisko.Ui.Linia(C, D, zly ? kolor : BraxChampionsStanowisko.Ui.Zloto, ui.s * .005f);
                        var styczna = kierunek - od * Vector3.Dot(kierunek, od); styczna.y = 0f;
                        if (styczna.sqrMagnitude > 1e-4f && ui.Rzut(c1, out var E) && ui.Rzut(c1 + styczna.normalized * .22f * skala * styczna.magnitude, out var F))
                            BraxChampionsStanowisko.Ui.Linia(E, F, new Color(1f, 1f, 1f, .45f), ui.s * .003f);
                    }
                }
            }
        }
    }

    // the first ball the shooter may hit (8-ball): his group, the 8 when his group is down, anything but the 8 on an open table
    bool Dozwolona(int n)
    {
        if (n <= 0) return true;
        int g = grupa[naRuchu];
        if (g == 0) return n != 8 || rozbicie;
        return NaOsemke(naRuchu) ? n == 8 : Grupa(n) == g;
    }

    void Kolko(BraxChampionsStanowisko.Ui ui, Vector3 c, float pr, Color kolor)
    {
        const int N = 16; Vector2 poprzedni = Vector2.zero;
        for (int i = 0; i <= N; i++)
        {
            float a = i * Mathf.PI * 2f / N;
            if (!ui.Rzut(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * pr, out var q)) return;
            if (i > 0) BraxChampionsStanowisko.Ui.Linia(poprzedni, q, kolor, ui.s * .003f);
            poprzedni = q;
        }
    }

    void Podkrecenie(BraxChampionsStanowisko.Ui ui, Rect r0, bool moze)
    {
        var e = Event.current;
        if (e.type == EventType.Repaint)
        {
            BraxGui.Kolo(r0.center, r0.width * .5f, BraxIkony.Kolo, new Color(.97f, .96f, .92f, moze ? 1f : .5f));
            BraxGui.Kolo(r0.center, r0.width * .5f, BraxIkony.PierscienCienki, new Color(0f, 0f, 0f, .55f));
            var kropka = r0.center + new Vector2(podkrecenie.x, -podkrecenie.y) * r0.width * .36f;
            BraxGui.Kolo(kropka, r0.width * .1f, BraxIkony.Kolo, BraxChampionsStanowisko.Ui.Czerwien);
            ui.Tekst(new Rect(r0.x - r0.width * .2f, r0.yMax - r0.height * .02f, r0.width * 1.4f, r0.height * .2f), "PODKRĘCENIE", .013f, BraxChampionsStanowisko.Ui.Przygasly);
        }
        if (moze && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && r0.Contains(e.mousePosition))
        {
            var v = (e.mousePosition - r0.center) / (r0.width * .36f);
            v = Vector2.ClampMagnitude(new Vector2(v.x, -v.y), 1f);
            podkrecenie = v.magnitude < .18f ? Vector2.zero : v;
        }
    }

    static readonly string[] TekstZasad =
    {
        "8-BIL · ZASADY (WPA)",
        "• Rozbicie: biała z punktu, uderz w trójkąt. 8 wbita przy rozbiciu = rozstawienie od nowa.",
        "• Po rozbiciu stół jest OTWARTY: pierwsza wbita bila daje grupę — PEŁNE (1–7) albo POŁÓWKI (9–15).",
        "• Grasz dalej, dopóki wbijasz swoje bile. Pudło = ruch rywala.",
        "• Biała musi NAJPIERW trafić Twoją bilę; po trafieniu któraś bila musi dotknąć bandy albo wpaść.",
        "• FAUL: biała w łuzie, brak trafienia, najpierw cudza bila (albo 8), brak bandy, bila za stołem —",
        "  rywal dostaje BIAŁĄ W RĘKĘ (ustawia ją, gdzie chce).",
        "• Na koniec wbij 8. Wbita za wcześnie albo z faulem = PRZEGRANA.",
        "• Celowanie: palec na suknie; ◀ ▶ dokładnie; kółko PODKRĘCENIE: góra = za bilą, dół = cofnięcie, boki = od bandy.",
    };
    void Zasady(BraxChampionsStanowisko.Ui ui)
    {
        float s = ui.s; var r0 = new Rect(ui.ekran.x + s * .08f, ui.gora.yMax + s * .03f, ui.ekran.width - s * .16f, ui.dol.y - ui.gora.yMax - s * .06f);
        BraxGui.Zaokraglony(r0, s * .025f, new Color(.02f, .04f, .03f, .94f));
        BraxGui.ObrysZaokraglony(r0, s * .025f, BraxChampionsStanowisko.Ui.Zloto);
        float lh = (r0.height - s * .04f) / TekstZasad.Length;
        for (int i = 0; i < TekstZasad.Length; i++)
            ui.Tekst(new Rect(r0.x + s * .04f, r0.y + s * .02f + i * lh, r0.width - s * .08f, lh), TekstZasad[i], i == 0 ? .026f : .0175f,
                i == 0 ? BraxChampionsStanowisko.Ui.Zloto : BraxChampionsStanowisko.Ui.Krem, i == 0 ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
    }

    // the cue ball in hand: put at p if it lies inside the field and touches no ball
    bool PolozBiala(int t, Vector3 p)
    {
        var c = stoly[t]; var d = p - c;
        if (Mathf.Abs(d.x) > polX - r * 1.1f || Mathf.Abs(d.z) > polZ - r * 1.1f) return false;
        int cueK = t * Bil;
        for (int i = 1; i < Bil; i++) { int k = cueK + i; if (!wbita[k] && bile[k] && (bile[k].position - p).sqrMagnitude < 4.2f * r * r) return false; }
        var cb = bile[cueK]; p.y = start[cueK].y;
        if (!cb.isKinematic) { Predkosc(cb, Vector3.zero); cb.angularVelocity = Vector3.zero; }
        cb.isKinematic = true; cb.position = p; cb.transform.position = p;
        return true;
    }

    // ---------------- the rival (the computer) ----------------
    void RuchRywala()
    {
        if (tryb != Tryb.OsiemBil || naRuchu != Rywal || ruch || koniec || stol < 0) { faza = 0; return; }
        float t = Time.unscaledTime;
        switch (faza)
        {
            case 0:                                    // he thinks
                faza = 1; fazaOd = t; komunikat = "RYWAL MYŚLI…"; break;
            case 1:
                if (t - fazaOd < 1.1f) break;
                if (bilaWReku) UstawBialaRywala();
                WybierzStrzal(out aiKier, out aiSila);
                faza = 2; fazaOd = t; komunikat = "RYWAL CELUJE"; break;
            case 2:                                    // he aims (the cue drawn back), then the shot
                if (t - fazaOd < 1.0f) break;
                podkrecenie = aiSpin;
                Uderz(stol, aiKier, aiSila);
                faza = 0; komunikat = ""; break;
        }
    }

    // the balls he may play: his group (or any but the 8 on an open table), the 8 when his group is down
    bool[] Cele(int kto)
    {
        var c = new bool[Bil]; int g = grupa[kto];
        for (int n = 1; n < Bil; n++)
            c[n] = !wbita[stol * Bil + n] && (g == 0 ? n != 8 : NaOsemke(kto) ? n == 8 : Grupa(n) == g);
        if (rozbicie) for (int n = 1; n < Bil; n++) c[n] = !wbita[stol * Bil + n];
        return c;
    }

    void WybierzStrzal(out Vector3 kier, out float v)
    {
        int t = stol; var c0 = Biala(t).position; var cele = Cele(Rywal);
        aiSpin = Vector2.zero;
        if (rozbicie)
        {
            // the break: full power at the apex
            var d = bile[t * Bil + 1].position - c0; d.y = 0f; kier = d.normalized;
            v = silaMocna * 1.1f; Blad(ref kier, ref v, .5f); return;
        }
        float best = -1f; kier = Vector3.zero; v = 0f;
        for (int n = 1; n < Bil; n++)
        {
            if (!cele[n]) continue;
            int k = t * Bil + n; var b = bile[k].position;
            foreach (var lu in luzy)
            {
                var lp = stoly[t] + lu; lp.y = b.y;
                var doLuzy = lp - b; doLuzy.y = 0f; float d2 = doLuzy.magnitude; if (d2 < 1e-4f) continue;
                var u2 = doLuzy / d2; var duch = b - u2 * 2f * r;
                var doDucha = duch - c0; doDucha.y = 0f; float d1 = doDucha.magnitude; if (d1 < 1e-4f) continue;
                var u1 = doDucha / d1; float cos = Vector3.Dot(u1, u2);
                if (cos < .26f) continue;                                             // a cut over 75 degrees
                if (Zaslonieta(t, c0, u1, d1, k) || Zaslonieta(t, b, u2, d2 - promienLuzy * .5f, k)) continue;
                float ocena = cos * cos / (1f + (d1 + d2) / Mathf.Max(.01f, polZ));
                if (ocena <= best) continue;
                best = ocena; kier = u1;
                float m = (d1 + d2 / Mathf.Max(cos, .3f)) / skala;                   // real metres the balls run
                v = Mathf.Clamp(.7f + .8f * m, .8f, 5.5f) * skala;
                aiSpin = d1 < .5f * skala ? new Vector2(0f, -.35f) : Vector2.zero;    // close to it: a little draw (no follow-in scratch)
            }
        }
        if (best < 0f)
        {
            // no clean pot: a safe shot at the nearest of his balls, medium pace (a cushion after the contact)
            float bd = float.MaxValue;
            for (int n = 1; n < Bil; n++)
            {
                if (!cele[n]) continue; var d = bile[t * Bil + n].position - c0; d.y = 0f;
                if (d.magnitude < bd) { bd = d.magnitude; kier = d.normalized; }
            }
            if (kier.sqrMagnitude < 1e-6f) kier = Vector3.forward;
            v = Mathf.Clamp(1.2f + .9f * bd / skala, 1.2f, 3.5f) * skala;
        }
        Blad(ref kier, ref v, 1f);
    }

    void Blad(ref Vector3 kier, ref float v, float mnoznik)
    {
        float kat = (Random.value + Random.value - 1f) * BladKata[poziom] * mnoznik;
        kier = Quaternion.Euler(0f, kat, 0f) * kier;
        v *= 1f + (Random.value * 2f - 1f) * BladSily[poziom];
    }

    // is anything (but the cue ball and the ball played) within two radii of the way from a, along u, for dl?
    bool Zaslonieta(int t, Vector3 a, Vector3 u, float dl, int pomin)
    {
        for (int i = 1; i < Bil; i++)
        {
            int k = t * Bil + i; if (k == pomin || wbita[k] || !bile[k]) continue;
            var p = bile[k].position - a; p.y = 0f; float wzdluz = Vector3.Dot(p, u);
            if (wzdluz <= 0f || wzdluz >= dl) continue;
            if ((p - u * wzdluz).magnitude < 2f * r * .98f) return true;
        }
        return false;
    }

    // with the cue ball in hand he puts it for a straight shot at his best ball and pocket
    void UstawBialaRywala()
    {
        int t = stol; var cele = Cele(Rywal); float best = -1f; Vector3 miejsce = Vector3.zero;
        for (int n = 1; n < Bil; n++)
        {
            if (!cele[n]) continue; var b = bile[t * Bil + n].position;
            foreach (var lu in luzy)
            {
                var lp = stoly[t] + lu; lp.y = b.y; var u2 = lp - b; u2.y = 0f; float d2 = u2.magnitude; if (d2 < 1e-4f) continue; u2 /= d2;
                if (Zaslonieta(t, b, u2, d2 - promienLuzy * .5f, t * Bil + n)) continue;
                var p = b - u2 * (2f * r + .30f * skala); p.y = start[t * Bil].y;
                var dd = p - stoly[t];
                if (Mathf.Abs(dd.x) > polX - r * 1.5f || Mathf.Abs(dd.z) > polZ - r * 1.5f) continue;
                float ocena = 1f / (1f + d2 / Mathf.Max(.01f, polZ));
                if (ocena > best && WolneMiejsce(t, p)) { best = ocena; miejsce = p; }
            }
        }
        if (best < 0f) miejsce = Wolne(start[t * Bil]);
        PolozBiala(t, miejsce);
        bilaWReku = false;
    }
    bool WolneMiejsce(int t, Vector3 p)
    {
        for (int i = 1; i < Bil; i++) { int k = t * Bil + i; if (!wbita[k] && bile[k] && (bile[k].position - p).sqrMagnitude < 4.4f * r * r) return false; }
        return true;
    }

    // ---------------- physics: the cloth ----------------
    void FixedUpdate()
    {
        if (!gotowe || stol < 0 || !ruch) return;
        var c = stoly[stol]; float naSuknie = 0f, maxV = 0f, dt = Time.fixedDeltaTime, g = Grawitacja * skala;
        for (int i = 0; i < Bil; i++)
        {
            int k = stol * Bil + i; var b = bile[k]; if (!b || wbita[k] || b.isKinematic) continue;
            var pos = b.position; var d = pos - c;
            // in a pocket: the centre over the hole, or past the cushion nose line (only possible inside a pocket's jaws)
            bool wpadla = Mathf.Abs(d.x) > polX + r * .25f || Mathf.Abs(d.z) > polZ + r * .25f;
            if (!wpadla)
                foreach (var l in luzy) { var e = d - l; e.y = 0f; if (e.magnitude < promienLuzy) { wpadla = true; break; } }
            if (wpadla && Mathf.Abs(d.x) < polX + r * 6f && Mathf.Abs(d.z) < polZ + r * 6f) { Wpadla(k, i); continue; }
            // jumped the rail (off the table): back on the foot spot, as the rules say
            if (pos.y < c.y - r * 2.5f || wpadla) { ZaStol(k, i); continue; }
            var v = Predkosc(b); v.y = 0f; float s = v.magnitude; maxV = Mathf.Max(maxV, s);
            if (pos.y < c.y + r * 1.3f)
            {
                Sukno(b, v, dt, g);
                if (Mathf.Abs(d.y - r) < r * .2f) naSuknie = Mathf.Max(naSuknie, s);
            }
            // never let a ball skid forever: a ball on the cloth gives up its last centimetres per second
            if (s < .02f && pos.y < c.y + r * 1.3f && b.angularVelocity.sqrMagnitude < 1f) { Predkosc(b, Vector3.zero); b.angularVelocity = Vector3.zero; }
        }
        if (Slucham) dzwieki.Toczenie(this, Efekt.Sukno, naSuknie);
        else dzwieki.UciszTor();
        if (maxV < .02f) { spokojOd += Time.fixedDeltaTime; if (spokojOd > .5f) Spokoj(); }
        else spokojOd = 0f;
    }

    // the cloth's friction on one ball: sliding (the contact point slips) brings it to rolling and grips its spin (follow,
    // draw); rolling, it slows by the rolling resistance; its side spin wears off
    void Sukno(Rigidbody b, Vector3 v, float dt, float g)
    {
        var w = b.angularVelocity;
        var poslizg = v + Vector3.Cross(w, Vector3.down * r); poslizg.y = 0f;
        float u = poslizg.magnitude;
        if (u > .01f * skala)
        {
            var a = -poslizg / u * TarcieSlizg * g;
            float maxA = u / (3.5f * dt);                                  // never past rolling in one step (du/dt = 3.5 a)
            if (a.magnitude > maxA) a = a.normalized * maxA;
            b.AddForce(a, ForceMode.Acceleration);
            b.AddTorque(Vector3.Cross(Vector3.down * r, a) * (5f / (2f * r * r)), ForceMode.Acceleration);
        }
        else
        {
            float s = v.magnitude;
            if (s > 1e-4f)
            {
                float dv = TarcieToczenie * g * dt;
                v = s > dv ? v * ((s - dv) / s) : Vector3.zero;
                var vv = Predkosc(b); Predkosc(b, new Vector3(v.x, vv.y, v.z));
            }
            var toczenie = Vector3.Cross(Vector3.up, v) / r;
            w = new Vector3(toczenie.x, Mathf.MoveTowards(w.y, 0f, TarcieObrot * g / r * dt * 10f), toczenie.z);
            b.angularVelocity = w;
        }
    }

    void Wpadla(int k, int i)
    {
        var b = bile[k];
        Dzwiek(Efekt.Luza, Mathf.Lerp(.75f, 1f, Mathf.Clamp01(Predkosc(b).magnitude / 5f)));
        Predkosc(b, Vector3.zero); b.angularVelocity = Vector3.zero; b.isKinematic = true;
        Widac(k, false); wbita[k] = true;
        if (i == 0) { bialaWLuzie = true; BraxChampionsGry.Pokaz("BIAŁA W ŁUZIE", 1.6f); }
        else
        {
            wbite++; wbiteTeraz.Add(i);
            if (tryb == Tryb.Trening) BraxChampionsGry.Pokaz(wbite >= 15 ? "WSZYSTKIE 15 · " + uderzenia + " UDERZEŃ" : "WBITA " + i + " · " + wbite + "/15", wbite >= 15 ? 4f : 1.4f);
            else BraxChampionsGry.Pokaz("WBITA " + i + (i == 8 ? " · ÓSEMKA!" : Grupa(i) == 1 ? " · PEŁNA" : " · POŁÓWKA"), 1.3f);
        }
    }

    void ZaStol(int k, int i)
    {
        var b = bile[k];
        Predkosc(b, Vector3.zero); b.angularVelocity = Vector3.zero;
        var at = Wolne(start[i == 0 ? k : stol * Bil + 1]);
        b.position = at; b.transform.position = at;
        zaStolem = true;
        BraxChampionsGry.Pokaz(i == 0 ? "BIAŁA ZA STOŁEM" : "BILA " + i + " ZA STOŁEM · NA PUNKT", 1.4f);
    }
    // a free spot on the table's long axis, from p toward the head
    Vector3 Wolne(Vector3 at)
    {
        for (int tries = 0; tries < 30; tries++)
        {
            bool wolne = true;
            for (int i = 0; i < Bil; i++) { int k = stol * Bil + i; if (!wbita[k] && bile[k] && (bile[k].position - at).sqrMagnitude < 4.4f * r * r) { wolne = false; break; } }
            if (wolne) break;
            at.z -= 2.2f * r;
        }
        return at;
    }

    void Spokoj()
    {
        dzwieki.UciszTor();
        if (tryb == Tryb.Trening && wbite >= 15) Dzwiek(Efekt.Wygrana, .72f);
        ruch = false;
        for (int i = 0; i < Bil; i++)
        {
            int k = stol * Bil + i; var b = bile[k]; if (!b || wbita[k]) continue;
            if (!b.isKinematic) { Predkosc(b, Vector3.zero); b.angularVelocity = Vector3.zero; b.Sleep(); }
        }
        // the cue ball back on the head spot (moved along the long axis until it is free)
        int cueK = stol * Bil;
        if (wbita[cueK])
        {
            var at = Wolne(start[cueK]);
            var cb = bile[cueK]; cb.position = at; cb.transform.position = at; Widac(cueK, true); wbita[cueK] = false;
            cb.isKinematic = false; Predkosc(cb, Vector3.zero);
            if (tryb == Tryb.Trening) BraxChampionsGry.Pokaz("BIAŁA NA PUNKCIE", 1.2f);
        }
        if (tryb == Tryb.OsiemBil && uderzenia > 0) Ocen();
    }

    // ---------------- the 8-ball rules after every shot (WPA) ----------------
    void Ocen()
    {
        int ja = naRuchu, on = 1 - ja;
        bool osemka = wbiteTeraz.Contains(8);
        bool faul = false; string powod = "";
        if (rozbicie)
        {
            rozbicie = false;
            if (osemka)
            {
                // the 8 on the break: racked again, the same player breaks
                rozbija = ja; Rozstaw(stol); komunikat = "8 WBITA PRZY ROZBICIU · ROZSTAWIENIE OD NOWA";
                BraxChampionsGry.Pokaz("8 PRZY ROZBICIU · OD NOWA", 2.4f); return;
            }
            if (bialaWLuzie) { faul = true; powod = "BIAŁA W ŁUZIE PRZY ROZBICIU"; }
            else if (pierwsza < 0) { faul = true; powod = "ROZBICIE BEZ TRAFIENIA"; }
            else if (zaStolem) { faul = true; powod = "BILA ZA STOŁEM"; }
            bool cos = false; foreach (int n in wbiteTeraz) if (n != 8) cos = true;
            Zmiana(ja, faul, !faul && cos, powod, "STÓŁ OTWARTY");
            return;
        }
        int moja = grupa[ja];
        if (pierwsza < 0) { faul = true; powod = "BIAŁA NIE TRAFIŁA ŻADNEJ BILI"; }
        else if (moja == 0 && pierwsza == 8) { faul = true; powod = "NAJPIERW TRAFIONA 8 (STÓŁ OTWARTY)"; }
        else if (moja != 0 && (naOsemkePrzed ? pierwsza != 8 : Grupa(pierwsza) != moja)) { faul = true; powod = "NAJPIERW TRAFIONA BILA RYWALA"; }
        if (!faul && bialaWLuzie) { faul = true; powod = "BIAŁA W ŁUZIE"; }
        if (!faul && zaStolem) { faul = true; powod = "BILA ZA STOŁEM"; }
        if (!faul && wbiteTeraz.Count == 0 && !banda) { faul = true; powod = "PO TRAFIENIU ŻADNA BILA NIE DOTKNĘŁA BANDY"; }
        if (osemka)
        {
            Koniec(naOsemkePrzed && !faul ? ja : on, naOsemkePrzed && !faul ? "WBITA 8" : faul ? "8 Z FAULEM (" + powod + ")" : "8 WBITA ZA WCZEŚNIE");
            return;
        }
        // the open table: the first ball potted legally gives the shooter its group
        if (moja == 0 && !faul && wbiteTeraz.Count > 0)
        {
            grupa[ja] = Grupa(wbiteTeraz[0]); grupa[on] = 3 - grupa[ja]; moja = grupa[ja];
            BraxChampionsGry.Pokaz((ja == Gracz ? "TWOJE: " : "RYWAL GRA: ") + NazwaGrupy(moja), 2.4f);
        }
        bool swoja = false; foreach (int n in wbiteTeraz) if (moja != 0 && Grupa(n) == moja) swoja = true;
        Zmiana(ja, faul, !faul && swoja, powod, "");
    }

    void Zmiana(int ja, bool faul, bool dalej, string powod, string dodatek)
    {
        int on = 1 - ja;
        if (faul)
        {
            Dzwiek(Efekt.Faul, .61f);
            naRuchu = on; bilaWReku = true;
            ustawiaBiala = on == Gracz;
            komunikat = "FAUL: " + powod + " · " + (on == Gracz ? "BIAŁA W TWOJEJ RĘCE — DOTKNIJ SUKNA, BY JĄ USTAWIĆ" : "RYWAL MA BIAŁĄ W RĘCE");
            BraxChampionsGry.Pokaz("FAUL · " + powod, 2.4f);
        }
        else if (dalej)
        {
            komunikat = (ja == Gracz ? "TWÓJ RUCH · GRASZ DALEJ" : "RYWAL GRA DALEJ") + (NaOsemke(ja) ? " · TERAZ 8" : "") + (dodatek.Length > 0 ? " · " + dodatek : "");
        }
        else
        {
            naRuchu = on;
            komunikat = (on == Gracz ? "TWÓJ RUCH" + (grupa[Gracz] != 0 ? " · " + (NaOsemke(Gracz) ? "WBIJ 8" : NazwaGrupy(grupa[Gracz])) : "") : "RUCH RYWALA") + (dodatek.Length > 0 ? " · " + dodatek : "");
        }
        faza = 0;
        Debug.Log("BILARD_8 stół " + (stol + 1) + " ruch=" + Kto(naRuchu) + " faul=" + faul + " (" + powod + ") pierwsza=" + pierwsza + " wbite=" + string.Join(",", wbiteTeraz) +
                  " grupy=" + grupa[0] + "/" + grupa[1]);
    }

    void Koniec(int wygral, string jak)
    {
        Dzwiek(wygral == Gracz ? Efekt.Wygrana : Efekt.Faul, .74f);
        koniec = true; zwyciezca = wygral; naRuchu = Gracz; faza = 0;
        komunikat = (wygral == Gracz ? "WYGRAŁEŚ! " : "PRZEGRAŁEŚ · ") + jak + " · NOWA PARTIA";
        BraxChampionsGry.Pokaz(wygral == Gracz ? "WYGRANA!" : "PRZEGRANA", 3.5f);
        Debug.Log("BILARD_8 koniec stół " + (stol + 1) + " wygrał " + Kto(wygral) + " (" + jak + ")");
    }

    // ---- Unity 6 renamed velocity (linearVelocity)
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

static class BraxChampionsRigidbodyCompat
{
    // Unity 6: angularDrag -> angularDamping
    public static void angularDampingCompat(this Rigidbody b, float d)
    {
#if UNITY_6000_0_OR_NEWER
        b.angularDamping = d;
#else
        b.angularDrag = d;
#endif
    }
    // Unity 6: drag -> linearDamping
    public static void linearDampingCompat(this Rigidbody b, float d)
    {
#if UNITY_6000_0_OR_NEWER
        b.linearDamping = d;
#else
        b.drag = d;
#endif
    }
}
