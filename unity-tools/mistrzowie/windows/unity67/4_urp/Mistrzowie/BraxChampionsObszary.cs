using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// THE REGION IN PARTS (owner 12.11.2026 20:42-20:58: "długo się ładuje, wywala ... miasto R1 jest wielkie, a się ładuje
// szybko ... masz zobaczyć, jak miasto R1 jest zrobione, i zrobić tak samo ... jedna ta sama gra, tylko że podzielona").
// APK 39 kept the whole region in one scene: 83 635 objects, 2 GB of content, 1.8 GB of memory - minutes of loading, and
// Android killed the game. As in the city R1 (BraxObszary), every big building is its own scene now
// (BraxChampionsPodzial at build time): the main scene holds the ground, the streets, the waterfront and the player; a
// building's scene is read in the background when the player comes near and let go when he is far. Until it is read, its
// far copy (BraxChampionsObszarZDaleka, one simplified mesh) stands in its place, so nothing pops out of the air.
//   - one operation at a time, the nearest area first; the place the player is heading to counts too (2.5 s ahead, so a
//     car at speed does not arrive before the walls);
//   - at the start the areas around the player are read behind a black card, then the game is shown;
//   - a player inside an area that is not read yet stands still until it is (no falling through a floor that is coming);
//   - a scene that fails to load is tried no more: the far copy stays, the player is never left frozen;
//   - scenes are loaded through BraxContent (the APK's content bundles; plain SceneManager in a player without them).
// 6.12 THE MEMORY GUARD (owner, APK 88 and APK 90: "jak dochodzę do Club Puls albo salon Braxhorn wywala mnie z gry").
// PULS stands between the AQUAPARK (its scene bundle 127 MB) and the block of the GALERIA G1 (275 MB, the region's heaviest
// interior), the salon inside G1's block (its area's bounds take the whole block): walking up to either read both of the
// heaviest interiors on top of everything still held from the last 280 m - nothing else in the region does that, and
// Android closes a game that holds more than it lets it (no error: the game just disappears). As the big games stream:
//   - an area is let go 60 m past where it is read (was 130 m more), the heavy ones (a scene bundle over 100 MB) are read
//     from 150 m and let go at 210 m, and never two heavy ones at a time unless the player stands in both;
//   - a budget from the phone's RAM (one third, 1.2-3.6 GB, Unity's memory + the textures): over it, the farthest area the
//     player is not in goes first and the memory is swept at once; only the player's physical position can force an over-budget read;
//     approaching with the camera or the predicted path alone never qualifies;
//   - Android's "low memory" signal (onTrimMemory): for 30 s the same as over the budget;
//   - every such step in the session log (BraxStartLog "8 pamięć"), so a phone that still closes shows why;
//   - INTERIORS (owner 6.12: "z zewnątrz widać bryły ... jak się wchodzi do środka to ładuje się wnętrze"; "zawsze wczytuje się
//     ten budynek tylko, do którego chcę wejść"): the gallery's, the towers' lobbies and the apartments' are areas of their
//     own (BraxChampionsPodzial.Wnetrze) read at 30 m of their building - and only ONE at a time: the one the player walks to
//     replaces the one he left (the one he stands in stays).
public sealed class BraxChampionsObszary : MonoBehaviour
{
    [Serializable]
    public sealed class Obszar
    {
        public string scena;
        public Bounds granice;
        public Vector3[] wejscia = Array.Empty<Vector3>();
        public float wczytaj = 150f, zwolnij = 280f;
        public bool wnetrze;                               // 6.12 a building's interior (BraxChampionsPodzial.Wnetrze): one at a time
        [NonSerialized] public bool wczytany, blad, odlozony;
        [NonSerialized] public float odleglosc, odGracza;
        // Prediction is for scheduling. Under pressure only a physical entry can force
        // an interior/heavy scene. Keep a collision margin for light outdoor scenes.
        public bool MozeCzekac => odGracza > (Ciezki || wnetrze ? 0f : BliskoZawsze);
        [NonSerialized] public long waga;                  // its scene bundle's bytes (the content manifest; 0 = unknown)
        public bool Ciezki => waga >= CiezkiBajty;
        /// <summary>7.12 the memory its reading is expected to take (MB): its scene bundle's size x MnoznikPamieci; 0 = unknown</summary>
        public long KosztMb => waga > 0 ? waga * MnoznikPamieci / (1024 * 1024) : 0;
        public float Wczytaj => Ciezki ? Mathf.Min(wczytaj, CiezkiWczytaj) : wczytaj;
        public float Zwolnij => Ciezki ? Mathf.Min(zwolnij, CiezkiZwolnij) : Mathf.Min(zwolnij, wczytaj + ZapasZwolnienia);
    }
    public const long CiezkiBajty = 100L * 1024 * 1024;
    // 6.12 (owner, APK 93: "z zewnątrz aquapark rysuje się strasznie, cały plac przed zawodnikiem"): a heavy area read only
    // from 70 m showed its simplified far copy until the player was at it - read again from 150 m (as every building), let go
    // at 210 m; the rule "never two heavy ones at a time" and the memory budget stay
    public const float CiezkiWczytaj = 150f, CiezkiZwolnij = 210f, ZapasZwolnienia = 60f, BliskoZawsze = 25f, NiskaPamiecSekund = 30f, ZmianaWnetrza = 5f;
    // 7.12 (owner, APK 95, moto g86 with 7393 MB: "POPRZEDNIA GRA ZAMKNĘŁA SIĘ SAMA" at x 1038 z 513 while an area was being
    // read - the memory 1565 -> 1871 -> 2357 -> 2445 -> 2617 MB in twelve seconds, then the phone closed the game). The guard
    // looked only at the memory BEFORE an area was read (1565 of a budget of 2957 MB: "room enough") and the gallery, read
    // whole from 150 m, took over a gigabyte. Now the area's cost is counted before it is read: its scene bundle's size x 4
    // (the gallery's 280 MB of bundle were at least 1050 MB of memory when the game was closed); if that does not fit, the
    // areas farther than it go first, and if it still does not fit it waits (its far copy stands) until the player is at it.
    // The budget itself: a third of the phone's memory (was two fifths - above what this phone gave the game).
    public const int MnoznikPamieci = 4, BudzetLicznik = 1, BudzetMianownik = 3;
    // 19.12.2026 (owner 20:08: "na minimalnych tych ustawieniach ma działać na mojej Motoroli"; APK #126 closed on his
    // moto g86 - 8 GB, 7393 MB - at the arena near 2.7 GB, starting on ŚREDNIA with a third: 2464 MB). In the lowest graphics
    // mode (NISKA, BraxGrafika) the areas get a quarter of the phone's memory: 1848 MB there. Higher modes keep a third.
    public const int BudzetMianownikNiska = 4;
    static int mianownik = BudzetMianownik;
    /// <summary>NISKA (true) → a quarter of the phone's memory for the areas, otherwise a third; called by BraxGrafika
    /// at the start and on every change of the mode</summary>
    public static void TrybNiski(bool niski)
    {
        mianownik = niski ? BudzetMianownikNiska : BudzetMianownik;
        if (BudzetMb > 0) BudzetMb = Budzet();      // changed while the areas already run: the new budget at once
    }
    // 26.12: w edytorze licznik pamięci obejmuje całe Unity (27 GB przy budżecie 8), więc strażnik wyrzucał wnętrza i budynki stały puste; w gotowej grze zostaje budżet komputera
    static int Budzet() => Application.isEditor ? 60000 : BraxPC.BudzetDzielnic();
    public const float ZapasKolejnosci = 20f;
    /// <summary>the memory budget (MB): Unity's reserved memory + the textures may take this much before areas are let go</summary>
    public static int BudzetMb { get; private set; }
    public static long PamiecMb() => (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() + (long)Texture.currentTextureMemory) / (1024 * 1024);

    public Obszar[] obszary = Array.Empty<Obszar>();
    /// <summary>areas being read or let go right now (0 = the streamer is idle)</summary>
    public static int Laduje { get; private set; }
    /// <summary>true once the areas around the start point are in (the black card is off)</summary>
    public static bool Gotowe { get; private set; }
    /// <summary>the review player (photos in CI): every area is read and none is let go, so each scene is proven to load</summary>
    public static bool Wszystko;
    public static int Wczytane { get; private set; }
    public static int Bledy { get; private set; }
    public static int Razem { get; private set; }
    /// <summary>5.12 areas kept in while something of theirs is out in the world (a car bought in the salon and driven off:
    /// it uses the salon's models - BraxChampionsSalonSprzedaz)</summary>
    public static readonly System.Collections.Generic.HashSet<string> Trzymane = new System.Collections.Generic.HashSet<string>();
    /// <summary>nothing left to read (review mode: every area is in or has failed)</summary>
    public static bool Spokoj { get; private set; }

    // at the start only what the player stands in or right beside (40 m) is read behind the black card; the rest of the
    // 150 m comes in the background with its far copy standing meanwhile, so the game is shown as soon as it can be
    const float Wyprzedzenie = 2.5f, MaxWyprzedzenie = 160f, CoIleSprzatanie = 15f, StartPromien = 40f;
    BraxGymPlayer gracz; Vector3 poprzednia, predkosc; bool maPoprzednia;
    bool zajety, zamrozony, start = true, sprzatac;
    static int startRazem, startGotowe;
    /// <summary>ile dzielnic czyta się na starcie, ile już stoi i która właśnie idzie (ekran wczytywania)</summary>
    public static int StartRazem => startRazem; public static int StartGotowe => startGotowe; public static string Teraz { get; private set; }
    float nastepne, ostatnieSprzatanie = -100f, szukaj, niskaDo = -100f, czekaLog = -100f;
    bool pilneSprzatanie; float stoiOd;
    GUIStyle styl;
    void OnEnable() { Application.lowMemory += NiskaPamiec; }
    void OnDisable() { Application.lowMemory -= NiskaPamiec; }
    void NiskaPamiec()
    {
        if (Time.unscaledTime >= niskaDo)
            BraxStartLog.Etap("8 Android lowMemory · " + (wczytywana ?? "bez wczytywania") + " · " + PamiecMb() + "/" + BudzetMb + " MB", false);
        niskaDo = Time.unscaledTime + NiskaPamiecSekund;
        pilneSprzatanie = true;
        Debug.LogWarning("A1_OBSZARY low memory (Android): areas let go for " + NiskaPamiecSekund + " s");
    }

    void Awake() { startRazem = startGotowe = 0; Teraz = null; Gotowe = false; Laduje = 0; Wczytane = 0; Bledy = 0; Spokoj = false; Razem = obszary.Length; }

    void Start()
    {
        foreach (var o in obszary)
            if (o != null && !string.IsNullOrEmpty(o.scena)) { o.wczytany = SceneManager.GetSceneByName(o.scena).isLoaded; o.waga = BraxContent.SceneBytes(o.scena); }
        BudzetMb = Budzet();
        Application.backgroundLoadingPriority = ThreadPriority.High;      // the start: as fast as the phone reads
        var ciezkie = new System.Collections.Generic.List<string>();
        foreach (var o in obszary) if (o != null && o.Ciezki) ciezkie.Add(o.scena + " " + (o.waga / 1048576) + " MB");
        Debug.Log("A1_OBSZARY areas=" + obszary.Length + " budget=" + BudzetMb + " MB (RAM " + SystemInfo.systemMemorySize + " MB) heavy=" + string.Join(", ", ciezkie));
        BraxStartLog.Etap("8 pamięć · budżet obszarów " + BudzetMb + " MB (" + (mianownik == BudzetMianownikNiska ? "NISKA: ¼" : "⅓") + " RAM) · ciężkie: " + (ciezkie.Count > 0 ? string.Join(", ", ciezkie) : "brak danych"), false);
    }

    bool Dostepny(Obszar o)
    {
        if (o == null || o.blad || string.IsNullOrEmpty(o.scena)) return false;
        try { return BraxContent.Available(o.scena); } catch (Exception) { return false; }
    }

    Vector3 Pozycja() => gracz ? gracz.transform.position : (Camera.main ? Camera.main.transform.position : transform.position);

    bool ZostawPoprzedni(Obszar cel, Vector3 p)
    {
        bool wCelu = cel.granice.Contains(p);
        foreach (var stary in obszary)
        {
            if (stary == null || !stary.wczytany || Trzymane.Contains(stary.scena)) continue;
            bool obaWnetrza = cel.wnetrze && stary.wnetrze;
            if (!obaWnetrza && !(cel.Ciezki && stary.Ciezki)) continue;
            // Real position outranks prediction when we have crossed a threshold.
            if (stary.granice.Contains(p)) { if (!wCelu) return true; continue; }
            if (wCelu || stary.odleglosc > stary.Zwolnij) continue;
            float prog = obaWnetrza ? ZmianaWnetrza : ZapasKolejnosci;
            // Compare a single score in both directions, even when the player and
            // predicted position are on opposite sides of the boundary.
            float staryWynik = Mathf.Lerp(stary.odleglosc, Mathf.Sqrt(stary.granice.SqrDistance(p)), .35f);
            float nowyWynik = Mathf.Lerp(cel.odleglosc, Mathf.Sqrt(cel.granice.SqrDistance(p)), .35f);
            if (staryWynik <= nowyWynik + prog) return true;
        }
        return false;
    }

    // One allocation per controller. A 5 s sample includes activation and the first frames
    // after it. Keep the upper tail from disappearing into a good mean frame rate.
    readonly int[] rozklad = new int[501];
    string wczytywana, pomiar;
    float czasProby, najdluzsza;
    int klatki, ponadBudzet, ponad40, przyciecia;

    int Percentyl(int procent)
    {
        int prog = (klatki * procent + 99) / 100;
        for (int i = 0; i < rozklad.Length; i++)
            if ((prog -= rozklad[i]) <= 0) return i;
        return rozklad.Length - 1;
    }

    void MierzKlatke()
    {
        if (pomiar == null) return;
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;
        czasProby += dt;
        klatki++;
        najdluzsza = Mathf.Max(najdluzsza, dt);
        if (dt > 1f / 30f) ponadBudzet++;
        if (dt > .04f) ponad40++;
        if (dt > .05f) przyciecia++;
        rozklad[Mathf.Min(rozklad.Length - 1, Mathf.CeilToInt(dt * 1000f))]++;
        if (czasProby < 5f || wczytywana == pomiar) return;
        BraxStartLog.Etap("8 KLATKI · " + pomiar + " · " + (klatki / czasProby).ToString("F1") +
            " FPS · p95/p99 ms (limit 500) " + Percentyl(95) + "/" + Percentyl(99) +
            " · max " + Mathf.RoundToInt(najdluzsza * 1000f) + " ms · >33,3 ms " + ponadBudzet + "/" + klatki +
            " · >40 ms " + ponad40 + " · >50 ms " + przyciecia, false);
        pomiar = null;
    }

    void OnApplicationPause(bool pause)
    {
        if (pause) pomiar = null;
        maPoprzednia = false; predkosc = Vector3.zero; nastepne = 0f;
    }

    void Update()
    {
        MierzKlatke();
        if (!gracz && Time.unscaledTime >= szukaj) { szukaj = Time.unscaledTime + .5f; gracz = FindAnyObjectByType<BraxGymPlayer>(); }
        Vector3 p = Pozycja();
        if (maPoprzednia && Time.unscaledDeltaTime > 1e-4f)
        {
            var v = (p - poprzednia) / Time.unscaledDeltaTime;
            // Ten sam filtr co przy 30 kl./s, niezależnie od tempa renderowania.
            if (v.sqrMagnitude > 400f * 400f) { predkosc = Vector3.zero; nastepne = 0f; }
            else predkosc = Vector3.Lerp(predkosc, v, 1f - (float)Math.Pow(.8, 30 * Time.unscaledDeltaTime));
        }
        poprzednia = p; maPoprzednia = true;

        // inside an area that is still coming: stand still (released the moment it is in, or if it cannot come)
        bool wSrodku = false;
        foreach (var o in obszary)
            if (o != null && !o.wczytany && o.granice.Contains(p) && Dostepny(o)) { wSrodku = true; break; }
        if (gracz && gracz.body)
        {
            if ((wSrodku || start) && !zamrozony && !gracz.vessel && gracz.body.enabled) { gracz.body.enabled = false; zamrozony = true; nastepne = 0f; }
            else if (!wSrodku && !start && zamrozony) { gracz.body.enabled = true; zamrozony = false; }
        }

        if (zajety || Time.unscaledTime < nastepne) return;
        nastepne = Time.unscaledTime + (start ? 0f : .25f);

        // distances: the player, where he will be in 2.5 s, and the camera (a review camera far from the player counts)
        var naprzod = predkosc * Wyprzedzenie; if (naprzod.sqrMagnitude > MaxWyprzedzenie * MaxWyprzedzenie) naprzod = naprzod.normalized * MaxWyprzedzenie;
        var cam = Camera.main; var oko = cam ? cam.transform.position : p;
        Obszar doWczytania = null, doZwolnienia = null;
        // First update every distance. Selection must not depend on yesterday's distance
        // for a competing zone later in the list. Sample the route as well as its end.
        int probki = Mathf.Clamp(Mathf.CeilToInt(naprzod.magnitude / 40f), 1, 4);
        foreach (var o in obszary)
        {
            if (o == null || string.IsNullOrEmpty(o.scena)) continue;
            float odGracza2 = o.granice.SqrDistance(p);
            o.odGracza = Mathf.Sqrt(odGracza2);
            float d2 = Mathf.Min(odGracza2, o.granice.SqrDistance(p + naprzod));
            for (int i = 1; i < probki; i++)
                d2 = Mathf.Min(d2, o.granice.SqrDistance(p + naprzod * ((float)i / probki)));
            if (cam) d2 = Mathf.Min(d2, o.granice.SqrDistance(oko));
            if (o.wnetrze && o.wejscia != null)
            {
                // Drzwi mogą leżeć przed pierwszym rzędem mebli. Najkrótsza
                // odległość do całego odcinka ruchu, a nie do wybranej klatki.
                float len2 = naprzod.sqrMagnitude;
                foreach (var wejscie in o.wejscia)
                {
                    var delta = wejscie - p;
                    float u = len2 > 0f ? Mathf.Clamp01(Vector3.Dot(delta, naprzod) / len2) : 0f;
                    d2 = Mathf.Min(d2, (delta - naprzod * u).sqrMagnitude);
                    if (cam) d2 = Mathf.Min(d2, (wejscie - oko).sqrMagnitude);
                }
            }
            o.odleglosc = Wszystko ? 0f : Mathf.Sqrt(d2);
            if (o.odlozony && o.odleglosc > o.Zwolnij) o.odlozony = false;
            if (o.wczytany && o.odleglosc > o.Zwolnij && !Trzymane.Contains(o.scena) && (doZwolnienia == null || o.odleglosc > doZwolnienia.odleglosc)) doZwolnienia = o;
        }
        if (!Wszystko && pilneSprzatanie) { StartCoroutine(Sprzataj()); return; }
        long mem = Wszystko ? 0 : PamiecMb(); bool pelno = mem > BudzetMb || Time.unscaledTime < niskaDo;
        int najlepszy = -1;
        foreach (var o in obszary)
        {
            if (o == null || o.wczytany || string.IsNullOrEmpty(o.scena)) continue;
            // An estimate can be wrong. Once evicted by the memory guard, do not
            // request the area on every tick while the camera remains in range.
            // A physical approach or a new trip restores ordinary scheduling.
            if (!Wszystko && o.odlozony && o.odGracza > BliskoZawsze) continue;
            float zasieg = start ? Mathf.Min(o.Wczytaj, StartPromien) : o.Wczytaj;
            if (!(o.odleglosc < zasieg) || !Dostepny(o)) continue;
            // Do not evict and reload two heavy neighbours in a loop. A blocked interior
            // must not prevent loading a different building or an uncovered entrance.
            if (!Wszystko && (o.wnetrze || o.Ciezki) && ZostawPoprzedni(o, p)) continue;
            // A blocked camera prefetch must not starve a physical entrance or an affordable facade.
            int priorytet = o.granice.Contains(p) ? 3 : !o.MozeCzekac ? 2 :
                !pelno && mem + o.KosztMb <= BudzetMb ? 1 : 0;
            if (doWczytania == null || priorytet > najlepszy ||
                (priorytet == najlepszy && (o.odleglosc < doWczytania.odleglosc ||
                    (o.odleglosc == doWczytania.odleglosc && o.odGracza < doWczytania.odGracza))))
            {
                doWczytania = o;
                najlepszy = priorytet;
            }
        }
        if (!Wszystko)
        {
            if (pelno)
            {
                // the last area let go is swept out before the memory is read again (one area at a time, never all of them)
                if (sprzatac) { StartCoroutine(Sprzataj()); return; }
                Obszar zbedny = null;
                foreach (var o in obszary)
                    if (o != null && o.wczytany && o.odGracza > BliskoZawsze && !Trzymane.Contains(o.scena) &&
                        (zbedny == null || o.odGracza > zbedny.odGracza)) zbedny = o;
                if (zbedny != null)
                {
                    pilneSprzatanie = true;
                    Debug.LogWarning("A1_OBSZARY memory " + mem + "/" + BudzetMb + " MB: letting go " + zbedny.scena + " d=" + zbedny.odGracza.ToString("F0"));
                    BraxStartLog.Etap("8 pamięć " + mem + "/" + BudzetMb + " MB · zwalniam " + zbedny.scena + " (" + zbedny.odGracza.ToString("F0") + " m)", false);
                    zbedny.odlozony = true;
                    StartCoroutine(Zwolnij(zbedny)); return;
                }
                if (doWczytania != null && doWczytania.MozeCzekac)
                {
                    if (Time.unscaledTime > czekaLog) { czekaLog = Time.unscaledTime + 10f; BraxStartLog.Etap("8 pamięć " + mem + "/" + BudzetMb + " MB · czeka " + doWczytania.scena + " (" + doWczytania.odGracza.ToString("F0") + " m, kopia z daleka)", false); }
                    doWczytania = null;
                }
            }
            // 7.12 THE COST BEFORE THE READING: what the area will take is counted now, not found out when it is too late
            if (doWczytania != null && !pelno)
            {
                long koszt = doWczytania.KosztMb;
                if (koszt > 0 && mem + koszt > BudzetMb)
                {
                    if (sprzatac) { StartCoroutine(Sprzataj()); return; }
                    // only what is clearly farther than the area that comes makes room for it (two areas never swap back and forth)
                    Obszar dalszy = null;
                    long doOdzyskania = 0;
                    foreach (var o in obszary)
                        if (o != null && o != doWczytania && o.wczytany && o.odGracza > BliskoZawsze && !Trzymane.Contains(o.scena) &&
                            o.odGracza > doWczytania.odGracza + ZapasKolejnosci)
                        {
                            doOdzyskania += o.KosztMb;
                            if (dalszy == null || o.odGracza > dalszy.odGracza) dalszy = o;
                        }
                    // Do not evict a neighbour for a speculative read that still cannot
                    // fit after all eligible releases. It would just load again next tick.
                    if (dalszy != null && (!doWczytania.MozeCzekac || mem + koszt - doOdzyskania <= BudzetMb))
                    {
                        pilneSprzatanie = true;
                        BraxStartLog.Etap("8 pamięć " + mem + " + " + koszt + " (" + doWczytania.scena + ") > " + BudzetMb + " MB · najpierw zwalniam " + dalszy.scena + " (" + dalszy.odGracza.ToString("F0") + " m)", false);
                        dalszy.odlozony = true;
                        StartCoroutine(Zwolnij(dalszy)); return;
                    }
                    if (doWczytania.MozeCzekac)
                    {
                        if (Time.unscaledTime > czekaLog) { czekaLog = Time.unscaledTime + 10f; BraxStartLog.Etap("8 pamięć " + mem + " + " + koszt + " > " + BudzetMb + " MB · czeka " + doWczytania.scena + " (" + doWczytania.odGracza.ToString("F0") + " m, kopia z daleka)", false); }
                        doWczytania = null;
                    }
                }
            }
            // ONE INTERIOR AT A TIME (owner 6.12: "zawsze wczytuje się ten budynek tylko, do którego chcę wejść"): the interior the
            // player walks to replaces the one he left (the one he stands in stays); a switch only when the new one is clearly
            // nearer (5 m), so two doors side by side never swap back and forth
            if (doWczytania != null && doWczytania.wnetrze)
                foreach (var o in obszary)
                    if (o != null && o != doWczytania && o.wczytany && o.wnetrze && !Trzymane.Contains(o.scena))
                    {
                        if (o.granice.Contains(p)) continue;
                        pilneSprzatanie = true;
                        BraxStartLog.Etap("8 wnętrze · " + doWczytania.scena + " zamiast " + o.scena, false);
                        StartCoroutine(Zwolnij(o)); return;
                    }
            // never two heavy interiors at a time unless the player stands in both: the other one goes first
            if (doWczytania != null && doWczytania.Ciezki)
                foreach (var o in obszary)
                    if (o != null && o != doWczytania && o.wczytany && o.Ciezki && !o.granice.Contains(p) && !Trzymane.Contains(o.scena))
                    {
                        pilneSprzatanie = true;
                        BraxStartLog.Etap("8 pamięć · " + doWczytania.scena + " zamiast " + o.scena + " (dwa najcięższe wnętrza naraz)", false);
                        StartCoroutine(Zwolnij(o)); return;
                    }
            // The player is already at the entrance and needs the scene's collisions.
            // Give unused assets one chance to leave before a mandatory read. Never
            // lock the player in a sweep loop if the estimate still exceeds the budget.
            if (doWczytania != null && (doWczytania.Ciezki || doWczytania.wnetrze) &&
                doWczytania.granice.Contains(p) && (pelno || mem + doWczytania.KosztMb > BudzetMb) &&
                Time.unscaledTime - ostatnieSprzatanie > CoIleSprzatanie)
            {
                Spokoj = false;
                StartCoroutine(Sprzataj()); return;
            }
        }
        Spokoj = doWczytania == null;
        if (start)
        {
            if (startRazem == 0) foreach (var o in obszary) if (o != null && !o.wczytany && o.odleglosc < Mathf.Min(o.wczytaj, StartPromien) && Dostepny(o)) startRazem++;
            if (doWczytania == null)
            {
                start = false; Gotowe = true;
                Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;   // from now on: in the background, 4 ms a frame
                Debug.Log("A1_OBSZARY start areas in=" + startGotowe + "/" + startRazem + " t=" + Time.realtimeSinceStartup.ToString("F1") + " s");
                return;
            }
        }
        if (doWczytania != null) { StartCoroutine(Wczytaj(doWczytania)); return; }
        if (doZwolnienia != null) { StartCoroutine(Zwolnij(doZwolnienia)); return; }
        // 29.12.2026 (właściciel 20:21: „samochodem nie idzie jechać, zaraz się tnie”): sprzątanie pamięci zatrzymuje całą grę, a szło co 15 s jazdy. Teraz tylko, gdy gracz stoi co najmniej 4 s, najwyżej raz na 2 minuty
        if (predkosc.sqrMagnitude > .6f) stoiOd = Time.unscaledTime; if (sprzatac && Time.unscaledTime - ostatnieSprzatanie > 120f && Time.unscaledTime - stoiOd > 4f) StartCoroutine(Sprzataj());
    }

    // A failed request never leaves the streamer locked or the player frozen, and is not repeated.
    IEnumerator Wczytaj(Obszar o)
    {
        zajety = true; Laduje++;
        float t0 = Time.realtimeSinceStartup;
        long przed = PamiecMb();
        try
        {
            o.odlozony = false;
            wczytywana = Teraz = o.scena;
            if (!Wszystko && (o.Ciezki || o.wnetrze || o.scena == "Mistrzowie_Salon_BraxhornAuto" ||
                o.scena == "Mistrzowie_Aquapark" || o.scena == "Mistrzowie_G1_Galeria"))
            {
                // The previous log only recorded a successful return from Begin.
                BraxStartLog.Etap("8 przed wczytaniem · " + o.scena + " · " + przed + " + " + o.KosztMb +
                    "/" + BudzetMb + " MB · gracz " + o.odGracza.ToString("F0") + " m", false);
                pomiar = o.scena;
                czasProby = najdluzsza = 0;
                klatki = ponadBudzet = ponad40 = przyciecia = 0;
                Array.Clear(rozklad, 0, rozklad.Length);
            }
            BraxContent.SceneLoad op = null;
            try { op = BraxContent.Begin(o.scena, LoadSceneMode.Additive); }
            catch (Exception e) { Debug.LogError("A1_OBSZAR_LOAD_FAILED " + o.scena + ": " + e.Message); }
            if (op == null || op.Failed) { o.blad = true; Bledy++; if (op != null) op.ReleaseFailure(); yield break; }
            float limit = Time.realtimeSinceStartup + 180f;
            while (!op.Ready && Time.realtimeSinceStartup < limit) yield return null;
            // the scene activates by itself; wait until it is really in
            while (!op.Failed && !SceneManager.GetSceneByName(o.scena).isLoaded && Time.realtimeSinceStartup < limit) yield return null;
            o.wczytany = SceneManager.GetSceneByName(o.scena).isLoaded;
            if (!o.wczytany) { o.blad = true; Bledy++; op.ReleaseFailure(); Debug.LogError("A1_OBSZAR_LOAD_FAILED " + o.scena + ": not loaded"); }
            else
            {
                Wczytane++; if (start) startGotowe++; Debug.Log("A1_OBSZAR in " + o.scena + " d=" + o.odleglosc.ToString("F0"));
                // 5.12 the session log: an area read beside the frame-rate entries (BraxStartLog "7 KLATKI") shows what a stutter was
                // 7.12 with what it really took beside what was expected (the next ZGŁOŚ shows whether x 4 is right)
                if (!start) BraxStartLog.Etap("8 obszar wczytany · " + o.scena + " · " + (Time.realtimeSinceStartup - t0).ToString("F1") + " s · +" + (PamiecMb() - przed) + " MB (liczone " + o.KosztMb + " MB)", false);
            }
        }
        finally { wczytywana = Teraz = null; Laduje = Mathf.Max(0, Laduje - 1); zajety = false; }
    }

    IEnumerator Zwolnij(Obszar o)
    {
        var sc = SceneManager.GetSceneByName(o.scena);
        if (!sc.IsValid() || !sc.isLoaded) { o.wczytany = false; yield break; }
        zajety = true; Laduje++;
        try
        {
            // the player never goes with a scene that is let go
            if (gracz && gracz.gameObject.scene == sc && !gracz.transform.parent) SceneManager.MoveGameObjectToScene(gracz.gameObject, gameObject.scene);
            yield return BraxContent.Unload(sc);
            o.wczytany = SceneManager.GetSceneByName(o.scena).isLoaded;
            if (!o.wczytany) { Wczytane = Mathf.Max(0, Wczytane - 1); sprzatac = true; Debug.Log("A1_OBSZAR out " + o.scena + " d=" + o.odleglosc.ToString("F0")); BraxStartLog.Etap("8 obszar zwolniony · " + o.scena, false); }
            else { o.zwolnij = float.MaxValue; Debug.LogError("A1_OBSZAR_UNLOAD_FAILED " + o.scena); }   // stays in, not tried again
        }
        finally { Laduje = Mathf.Max(0, Laduje - 1); zajety = false; }
    }

    // meshes and textures of the scenes let go leave the memory (not after every scene: the sweep itself costs a moment)
    IEnumerator Sprzataj()
    {
        zajety = true; sprzatac = false; pilneSprzatanie = false; ostatnieSprzatanie = Time.unscaledTime;
        float t0 = Time.realtimeSinceStartup;
        try { yield return Resources.UnloadUnusedAssets(); }
        finally { ostatnieSprzatanie = Time.unscaledTime; zajety = false; }
        BraxStartLog.Etap("8 sprzątanie pamięci po obszarach · " + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " ms", false);
    }

    void OnGUI()
    {
        if (!start || BraxInterfejs.Widoczny) return;
        GUI.depth = -2000;
        var c = GUI.color; GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = c;
        if (styl == null) { styl = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(Screen.height * .045f), fontStyle = FontStyle.Bold }; styl.normal.textColor = Color.white; }
        GUI.Label(new Rect(0, Screen.height * .42f, Screen.width, Screen.height * .16f),
            "MIASTO MISTRZÓW\nwczytywanie okolicy " + Mathf.Min(startGotowe + 1, Mathf.Max(1, startRazem)) + " / " + Mathf.Max(1, startRazem), styl);
    }

    void OnDestroy()
    {
        if (zamrozony && gracz && gracz.body) gracz.body.enabled = true;
        Laduje = 0;
    }
}
