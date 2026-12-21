using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// OBSZARY DOCZYTYWANE W TLE (właściciel 1.11, 01:04: „miasto podzielić na dwa obszary, tak samo osiedle… jak dojdę do
// granicy drugiej, to dopiero się wczytać… tylko bez blokady”). Komponent w scenie startowej rejonu (miasto / osiedle).
// Każdy obszar = osobna scena w paczce (BraxhornCity_Nabrzeze, kwadraty miasta, BraxhornEstate_Poludnie) + jej prostopadłościan.
//
// 8.12 (właściciel 21:01–21:03: „całą mechanikę wczytywania… masz wziąć z miasta mistrzów”, „duże obiekty wczytują się z zewnątrz
// bryły, a środek dopiero przy podejściu”, „ma być tak, jak to robią duże gry”): MECHANIKA 1:1 Z MIASTA MISTRZÓW
// (BraxChampionsObszary, gałąź Mistrzów — tylko odczyt), na scenach R1 (SceneManager):
//   - jedna operacja naraz, NAJBLIŻSZY obszar pierwszy; liczy się też miejsce, w którym gracz będzie za 2,5 s (motor, auto);
//   - START: obszary w promieniu 40 jednostek wczytują się za czarną planszą (tylko raz, na starcie), potem wszystko w tle;
//   - gracz w obszarze, który jeszcze się wczytuje, stoi w miejscu (nie spada przez podłoże, które dopiero przyjdzie);
//   - obszar zwalniany 60 jednostek za progiem wczytania (było: stały próg, np. 250) — pamięć nie rośnie ze spacerem;
//   - STRAŻNIK PAMIĘCI: budżet = 1/3 pamięci telefonu (1,2–3,6 GB; pamięć Unity + tekstury). Ponad budżet najpierw odchodzi
//     najdalszy obszar, w którym gracza nie ma, i pamięć jest od razu sprzątana; gdy nie ma czego zwolnić — wczytuje się tylko
//     obszar, w którym gracz stoi albo jest tuż przy nim (25), reszta czeka (stoi jej kopia z daleka);
//   - koszt obszaru liczony PRZED wczytaniem (kosztMb z buildu): gdy się nie mieści, najpierw odchodzą obszary dalsze od niego;
//   - sygnał Androida „mało pamięci”: przez 30 s tak, jakby budżet był przekroczony;
//   - WNĘTRZA (pole wnetrze): środek dużego budynku to osobny obszar czytany przy podejściu — i tylko JEDNO naraz: to, do
//     którego gracz idzie, zastępuje to, z którego wyszedł (zmiana dopiero, gdy nowe jest wyraźnie bliżej — 5);
//   - nigdy dwa ciężkie obszary naraz (kosztMb ≥ 400), chyba że gracz stoi w obu;
//   - sprzątanie pamięci (Resources.UnloadUnusedAssets) po zwolnieniach, nie częściej niż co 15 s (pilne — od razu);
//   - scena, która się nie wczytała, nie jest próbowana ponownie; gracz nigdy nie zostaje zamrożony.
// Bez zmian z R1: obszar z progiem „wczytaj” ≥ OdStartu wczytuje się od razu po starcie (w tle), z progiem „zwolnij” ≥ Nigdy nie
// jest zwalniany (Osiedle: BraxhornEstate_Poludnie).
public sealed class BraxObszary : MonoBehaviour
{
    public const float OdStartu = 1000000f, Nigdy = 10000000f;
    [Serializable] public sealed class Obszar
    {
        public string scena;
        public Bounds granice;
        public float wczytaj = 45f, zwolnij = 110f;
        public bool wnetrze;                               // środek budynku (BraxClaudeObszary.Wnetrze): jedno naraz
        public int kosztMb;                                // pamięć po wczytaniu szacowana przy buildzie (0 = nieznana)
        [NonSerialized] public bool wczytany, w_toku, bladLadowania;
        [NonSerialized] public float odleglosc;
        [NonSerialized] public float doGracza2; // prognoza ruchu nie jest wyjątkiem od limitu pamięci
        public bool BliskoGracza => doGracza2 <= BliskoZawsze * BliskoZawsze;
        [NonSerialized] public int dostepny;             // 0 = nie sprawdzono, 1 = scena jest w paczce, −1 = nie ma
        // Wyznacz raz dla scen z generatora i dla wcześniej zapisanych światów R1.
        // Pełny odcinek Portowej ma 166,5 jednostki. Nie zmieniamy granic ani kolizji.
        public bool Portowa { get; private set; }
        public void PrzygotujWidok()
        {
            if (wnetrze || OdRazu || string.IsNullOrEmpty(scena)) return;
            bool kwadrat = scena.StartsWith("BraxhornCity_K_x", StringComparison.Ordinal);
            bool budynek = scena.StartsWith("BraxhornCity_KB_", StringComparison.Ordinal);
            if (!kwadrat && !budynek && scena != "BraxhornCity_Nabrzeze") return;
            Portowa = scena == "BraxhornCity_K_x0_z0" || scena == "BraxhornCity_K_x-1_z0" ||
                      scena == "BraxhornCity_Nabrzeze" || (budynek &&
                      granice.min.x <= 67f && granice.max.x >= -105f && granice.min.z <= 37.5f && granice.max.z >= 19f);
            wczytaj = Mathf.Max(wczytaj, Portowa ? 200f : 150f);
            zwolnij = Mathf.Max(zwolnij, wczytaj + ZapasZwolnienia);
        }
        public bool OdRazu => wczytaj >= OdStartu;
        public bool NaStale => zwolnij >= Nigdy;
        public bool Ciezki => kosztMb >= CiezkiMb;
        public float Wczytaj => OdRazu ? wczytaj : Ciezki ? Mathf.Min(wczytaj, CiezkiWczytaj) : wczytaj;
        public float Zwolnij => NaStale ? float.MaxValue : Ciezki ? Mathf.Min(zwolnij, CiezkiZwolnij) : Mathf.Min(zwolnij, Wczytaj + ZapasZwolnienia);
    }
    // liczby Miasta Mistrzów (BraxChampionsObszary 6–7.12): ciężki = paczka sceny ≥ 100 MB × 4 = 400 MB pamięci
    public const int CiezkiMb = 400, BudzetLicznik = 1, BudzetMianownik = 3;
    public const float CiezkiWczytaj = 150f, CiezkiZwolnij = 210f, ZapasZwolnienia = 60f, BliskoZawsze = 25f, NiskaPamiecSekund = 30f,
                       ZmianaWnetrza = 5f, ZapasKolejnosci = 20f;
    const float Wyprzedzenie = 2.5f, MaxWyprzedzenie = 160f, CoIleSprzatanie = 15f, StartPromien = 40f;

    /// <summary>budżet pamięci (MB): pamięć Unity + tekstury mogą zająć tyle, zanim obszary zaczną odchodzić</summary>
    public static int BudzetMb { get; private set; }
    public static long PamiecMb() => (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() + (long)Texture.currentTextureMemory) / (1024 * 1024);

    public Obszar[] obszary = Array.Empty<Obszar>();
    // 9.12 (właściciel 22:18–22:19: „najpierw się ładuje mieszkanie Braxa z klatką… przed wyjściem część znowu”): start gry
    // w mieszkaniu (scena główna). Widok Portowej ma osobny priorytet, wnętrza sklepów czekają na podejście.
    public Bounds startWnetrze, startKlatka;
    public static int Laduje { get; private set; }
    /// <summary>true, gdy okolica startu jest wczytana (czarna plansza zdjęta)</summary>
    public static bool Gotowe { get; private set; }
    /// <summary>obszary trzymane, dopóki coś z nich jest w świecie (np. pojazd wyprowadzony z wnętrza)</summary>
    public static readonly HashSet<string> Trzymane = new HashSet<string>();

    BraxGymPlayer player;
    Vector3 poprzednia, predkosc; bool maPoprzednia;
    bool zajety, zamrozony, start = true, sprzatac, pilneSprzatanie;
    int startRazem, startGotowe;
    float next, ostatnieSprzatanie = -100f, szukaj, niskaDo = -100f, czekaLog = -100f, startOd;
    GUIStyle styl;

    void OnEnable() { Application.lowMemory += NiskaPamiec; }
    void OnDisable() { Application.lowMemory -= NiskaPamiec; }
    void NiskaPamiec()
    {
        niskaDo = Time.unscaledTime + NiskaPamiecSekund; pilneSprzatanie = true;
        Debug.LogWarning("BRAXHORN_OBSZARY mało pamięci (Android): obszary zwalniane przez " + NiskaPamiecSekund + " s");
    }

    void Awake() { Gotowe = false; Laduje = 0; }

    void Start()
    {
        foreach (var o in obszary)
            if (o != null && !string.IsNullOrEmpty(o.scena))
            {
                o.PrzygotujWidok();
                o.wczytany = SceneManager.GetSceneByName(o.scena).isLoaded;
            }
        BudzetMb = Mathf.Clamp(SystemInfo.systemMemorySize * BudzetLicznik / BudzetMianownik, 1200, 3600);
        startOd = Time.realtimeSinceStartup;
        if (BraxStartTest.Wylaczony("obszary")) { start = false; Gotowe = true; return; }
        Application.backgroundLoadingPriority = ThreadPriority.High;      // start: tak szybko, jak telefon czyta
        int ciezkie = 0, wnetrza = 0;
        foreach (var o in obszary) { if (o == null) continue; if (o.Ciezki) ciezkie++; if (o.wnetrze) wnetrza++; }
        Debug.Log("BRAXHORN_OBSZARY obszarów=" + obszary.Length + " wnętrz=" + wnetrza + " ciężkich=" + ciezkie + " budżet=" + BudzetMb + " MB (RAM " + SystemInfo.systemMemorySize + " MB)");
        BraxStartLog.Etap("8 pamięć · budżet obszarów " + BudzetMb + " MB · obszarów " + obszary.Length + " (wnętrz " + wnetrza + ")");
    }

    bool Dostepny(Obszar o)
    {
        if (o == null || o.bladLadowania || string.IsNullOrEmpty(o.scena)) return false;
        if (o.dostepny == 0)
        {
            try { o.dostepny = Application.CanStreamedLevelBeLoaded(o.scena) ? 1 : -1; } catch (Exception) { o.dostepny = -1; }
            if (o.dostepny < 0) Debug.Log("BRAXHORN_OBSZAR brak sceny " + o.scena + " w paczce");
        }
        return o.dostepny > 0;
    }

    Vector3 Pozycja() => player ? player.transform.position : (Camera.main ? Camera.main.transform.position : transform.position);

    // Gdy gracz jest w zasięgu dwóch wnętrz, dystans przewidywany (np. podczas
    // jazdy) może wynosić zero dla obu. Zmianę rozstrzygamy faktycznym położeniem.
    // Wnętrze odrzucone przez histerezę nie może blokować kolejki sektorów.
    bool WstrzymajWnetrze(Obszar cel, Vector3 p)
    {
        if (!cel.wnetrze) return false;
        float doCelu = Mathf.Sqrt(cel.granice.SqrDistance(p));
        foreach (var obecny in obszary)
        {
            if (obecny == null || obecny == cel || !obecny.wnetrze || !obecny.wczytany || obecny.NaStale ||
                Trzymane.Contains(obecny.scena)) continue;
            if (obecny.granice.Contains(p)) return true;
            if (doCelu > 0f && Mathf.Sqrt(obecny.granice.SqrDistance(p)) <= doCelu + ZmianaWnetrza)
                return true;
        }
        return false;
    }

    // Dwa sąsiednie sektory mogą mieć przecinające się promienie ładowania.
    // Wybieramy na podstawie położenia gracza. Kamera ani prognoza nie mogą
    // usunąć pełnej wersji spod jego stóp albo wymusić wymiany co 0,25 s.
    bool WstrzymajCiezki(Obszar cel, Vector3 p)
    {
        if (!cel.Ciezki || cel.granice.Contains(p)) return false;
        float doCelu = Mathf.Sqrt(cel.granice.SqrDistance(p));
        foreach (var obecny in obszary)
        {
            if (obecny == null || obecny == cel || !obecny.Ciezki || !obecny.wczytany) continue;
            if (obecny.NaStale || Trzymane.Contains(obecny.scena) || obecny.granice.Contains(p)) return true;
            float doObecnego = Mathf.Sqrt(obecny.granice.SqrDistance(p));
            if (doObecnego <= doCelu + ZapasKolejnosci) return true;
        }
        return false;
    }

    // Elewacja zwykle leży obok toru jazdy. Pomiar tylko na końcach odcinka
    // dawał pierwszeństwo dalszemu budynkowi, nawet gdy mijamy bliższy.
    // d2 jest mniejszym z wyników dla pozycji bieżącej i prognozowanej.
    static float DystansNaTrasie(Bounds granice, Ray trasa, float dlugosc, float d2)
    {
        if (dlugosc < 1f || d2 <= 0f) return d2;
        if (granice.IntersectRay(trasa, out float wjazd) && wjazd <= dlugosc) return 0f;

        // Pochodna kwadratu odległości od pudełka ma znak rzutu na kierunek
        // jazdy. Rośnie lub jest stała. Zazwyczaj najbliższy jest jeden z końców.
        Vector3 a = trasa.origin, n = trasa.direction;
        if (Vector3.Dot(a - granice.ClosestPoint(a), n) >= 0f) return d2;
        Vector3 b = a + n * dlugosc;
        if (Vector3.Dot(b - granice.ClosestPoint(b), n) <= 0f) return d2;

        // Tylko przy mijaniu z boku. Dla odcinka 160 po 10 krokach błąd
        // dystansu jest mniejszy niż 0,16 jednostki. Bez alokacji i zmian progów.
        for (int i = 0; i < 10; i++)
        {
            Vector3 punkt = (a + b) * .5f;
            Vector3 roznica = punkt - granice.ClosestPoint(punkt);
            d2 = Mathf.Min(d2, roznica.sqrMagnitude);
            float rzut = Vector3.Dot(roznica, n);
            if (rzut == 0f) break;
            if (rzut < 0f) a = punkt;
            else b = punkt;
        }
        return d2;
    }

    // Przed odsłonięciem mieszkania: własny kwadrat i najbliższe fasady po drugiej stronie
    // ulicy. Port i dalsza część ulicy doczytują się już w tle. Pod presją pamięci
    // od początku widać kopię, bez blokowania startu i bez wyjątku od budżetu dla widoku.
    float ZasiegWidoku(Obszar o, bool wMieszkaniu, bool pelno, long mem)
    {
        float zasieg = wMieszkaniu ? (start ? -1f : .01f) : start ? Mathf.Min(o.Wczytaj, StartPromien) : o.Wczytaj;
        if (!wMieszkaniu || !o.Portowa) return zasieg;
        if (pelno || mem + o.kosztMb > BudzetMb) return -1f;
        if (!start) return o.Wczytaj;
        return o.Ciezki || o.scena == "BraxhornCity_Nabrzeze" ? -1f : Mathf.Min(o.Wczytaj, StartPromien);
    }

    void Update()
    {
        if (BraxStartTest.Wylaczony("obszary")) return;   // test miasta (ekran startowy): bez doczytywania
        if (!player && Time.unscaledTime >= szukaj) { szukaj = Time.unscaledTime + .5f; player = FindAnyObjectByType<BraxGymPlayer>(); }
        Vector3 p = Pozycja();
        if (maPoprzednia && Time.unscaledDeltaTime > 1e-4f)
        {
            var v = (p - poprzednia) / Time.unscaledDeltaTime;
            // Po szybkiej podróży wyzeruj również prędkość sprzed przeniesienia.
            if (v.sqrMagnitude > 400f * 400f) predkosc = Vector3.zero;
            else predkosc = Vector3.Lerp(predkosc, v, 1f - Mathf.Pow(.8f, 60f * Time.unscaledDeltaTime));
        }
        poprzednia = p; maPoprzednia = true;

        // Bezpiecznik: gracz w środku obszaru, który jeszcze się wczytuje (punkt podróży, zdjęcia, start) — stoi w miejscu,
        // żeby nie spadł przez brak podłoża; puszczony zaraz po wczytaniu albo gdy obszar nie może przyjść.
        bool wMieszkaniu = startWnetrze.size.sqrMagnitude > 0f && startWnetrze.Contains(p);
        bool naKlatce = startKlatka.size.sqrMagnitude > 0f && startKlatka.Contains(p);
        bool wSrodku = false;
        if (!wMieszkaniu && !naKlatce)
        foreach (var o in obszary)
            if (o != null && !o.wczytany && !o.bladLadowania && Dostepny(o) && o.granice.Contains(p) && !WstrzymajWnetrze(o, p)) { wSrodku = true; break; }
        if (player && player.body)
        {
            if ((wSrodku || start) && !zamrozony && !player.vessel && player.body.enabled) { player.body.enabled = false; zamrozony = true; next = 0f; }
            else if (!wSrodku && !start && zamrozony) { player.body.enabled = true; zamrozony = false; }
        }
        // plansza startu nigdy nie zostaje na ekranie: po 60 s gra jest pokazywana, reszta doczyta się w tle
        if (start && Time.realtimeSinceStartup - startOd > 60f) KoniecStartu("limit 60 s");

        if (zajety || Time.unscaledTime < next) return;
        next = Time.unscaledTime + (start ? 0f : .25f);

        // odległości: gracz, miejsce, w którym będzie za 2,5 s, i kamera (kamera przeglądu daleko od gracza też się liczy)
        var naprzod = predkosc * Wyprzedzenie; if (naprzod.sqrMagnitude > MaxWyprzedzenie * MaxWyprzedzenie) naprzod = naprzod.normalized * MaxWyprzedzenie;
        float dlugoscTrasy = naprzod.magnitude;
        var trasa = new Ray(p, dlugoscTrasy >= 1f ? naprzod : Vector3.forward);
        var cam = Camera.main;
        long mem = PamiecMb();
        bool pelno = mem > BudzetMb || Time.unscaledTime < niskaDo;
        Obszar czekajacy = null, wnetrze = null, ciezki = null;
        Obszar doWczytania = null, doZwolnienia = null;
        foreach (var o in obszary)
        {
            if (o == null || string.IsNullOrEmpty(o.scena)) continue;
            float teraz2 = o.granice.SqrDistance(p);
            o.doGracza2 = teraz2;
            float d2 = Mathf.Min(teraz2, o.granice.SqrDistance(p + naprzod));
            // Wnętrza mają wspólny limit. Nie otwieraj po drodze każdego mijanego sklepu.
            if (!o.wnetrze) d2 = DystansNaTrasie(o.granice, trasa, dlugoscTrasy, d2);
            if (cam) d2 = Mathf.Min(d2, o.granice.SqrDistance(cam.transform.position));
            o.odleglosc = Mathf.Sqrt(d2);
            float zasieg = ZasiegWidoku(o, wMieszkaniu, pelno, mem);
            if (!o.wczytany && o.odleglosc < zasieg && Dostepny(o) && !WstrzymajWnetrze(o, p)
                && !WstrzymajCiezki(o, p))
            {
                // W ramach limitu wnętrz i ciężkich sektorów wybór po zwolnieniu
                // sceny musi używać tego samego dystansu co decyzja o wymianie.
                if (o.Ciezki)
                {
                    if (ciezki == null || teraz2 < ciezki.doGracza2) ciezki = o;
                }
                else if (o.wnetrze)
                {
                    if (wnetrze == null || teraz2 < wnetrze.doGracza2) wnetrze = o;
                }
                else Rozwaz(o);
            }
            if (o.wczytany && o.odleglosc > o.Zwolnij && !Trzymane.Contains(o.scena) && (doZwolnienia == null || o.odleglosc > doZwolnienia.odleglosc)) doZwolnienia = o;
        }

        // STRAŻNIK PAMIĘCI: najpierw miejsce, nigdy ponad budżet tego, przy czym gracza nie ma
        if (ciezki != null) Rozwaz(ciezki);
        if (wnetrze != null) Rozwaz(wnetrze);
        if (doWczytania == null && czekajacy != null) doWczytania = czekajacy;
        if (pelno)
        {
            // ostatnio zwolniony obszar jest sprzątany, zanim pamięć zostanie odczytana ponownie (jeden naraz, nigdy wszystkie)
            if (pilneSprzatanie) { StartCoroutine(Sprzataj()); return; }
            Obszar zbedny = null;
            foreach (var o in obszary)
                if (o != null && o.wczytany && !o.NaStale && !o.granice.Contains(p) && !o.BliskoGracza && !Trzymane.Contains(o.scena) &&
                    (zbedny == null || o.odleglosc > zbedny.odleglosc)) zbedny = o;
            if (zbedny != null)
            {
                pilneSprzatanie = true;
                Debug.LogWarning("BRAXHORN_OBSZARY pamięć " + mem + "/" + BudzetMb + " MB: zwalniam " + zbedny.scena + " (" + zbedny.odleglosc.ToString("F0") + ")");
                BraxStartLog.Etap("8 pamięć " + mem + "/" + BudzetMb + " MB · zwalniam " + zbedny.scena + " (" + zbedny.odleglosc.ToString("F0") + ")");
                StartCoroutine(Zwolnij(zbedny)); return;
            }
            if (doWczytania != null && !doWczytania.granice.Contains(p) && !doWczytania.BliskoGracza)
            {
                if (Time.unscaledTime > czekaLog) { czekaLog = Time.unscaledTime + 10f; BraxStartLog.Etap("8 pamięć " + mem + "/" + BudzetMb + " MB · czeka " + doWczytania.scena + " (" + doWczytania.odleglosc.ToString("F0") + ", kopia z daleka)"); }
                doWczytania = null;
            }
        }
        // KOSZT PRZED WCZYTANIEM: ile obszar zajmie, liczone teraz — nie wtedy, gdy jest już za późno
        if (doWczytania != null && !start && !pelno && doWczytania.kosztMb > 0 && mem + doWczytania.kosztMb > BudzetMb)
        {
            if (pilneSprzatanie) { StartCoroutine(Sprzataj()); return; }
            // miejsce robi tylko to, co jest wyraźnie dalej niż obszar, który przychodzi (dwa obszary nie zamieniają się w kółko)
            Obszar dalszy = null;
            foreach (var o in obszary)
                if (o != null && o != doWczytania && o.wczytany && !o.NaStale && !o.granice.Contains(p) && !o.BliskoGracza && !Trzymane.Contains(o.scena) &&
                    o.odleglosc > doWczytania.odleglosc + ZapasKolejnosci && (dalszy == null || o.odleglosc > dalszy.odleglosc)) dalszy = o;
            if (dalszy != null)
            {
                pilneSprzatanie = true;
                BraxStartLog.Etap("8 pamięć " + mem + " + " + doWczytania.kosztMb + " (" + doWczytania.scena + ") > " + BudzetMb + " MB · najpierw zwalniam " + dalszy.scena);
                StartCoroutine(Zwolnij(dalszy)); return;
            }
            if (!doWczytania.granice.Contains(p) && !doWczytania.BliskoGracza)
            {
                if (Time.unscaledTime > czekaLog) { czekaLog = Time.unscaledTime + 10f; BraxStartLog.Etap("8 pamięć " + mem + " + " + doWczytania.kosztMb + " > " + BudzetMb + " MB · czeka " + doWczytania.scena + " (kopia z daleka)"); }
                doWczytania = null;
            }
        }
        // JEDNO WNĘTRZE NARAZ: wnętrze, do którego gracz idzie, zastępuje to, z którego wyszedł (to, w którym stoi, zostaje);
        // zmiana dopiero, gdy nowe jest wyraźnie bliżej (5) — dwoje drzwi obok siebie nie zamienia się w kółko
        if (doWczytania != null && doWczytania.wnetrze)
            foreach (var o in obszary)
                if (o != null && o != doWczytania && o.wczytany && o.wnetrze && !o.NaStale && !Trzymane.Contains(o.scena))
                {
                    pilneSprzatanie = true;
                    BraxStartLog.Etap("8 wnętrze · " + doWczytania.scena + " zamiast " + o.scena);
                    StartCoroutine(Zwolnij(o)); return;
                }
        // nigdy dwa ciężkie obszary naraz, chyba że gracz stoi w obu: drugi odchodzi pierwszy
        if (doWczytania != null && doWczytania.Ciezki)
            foreach (var o in obszary)
                if (o != null && o != doWczytania && o.wczytany && o.Ciezki && !o.NaStale && !o.granice.Contains(p) && !Trzymane.Contains(o.scena))
                {
                    pilneSprzatanie = true;
                    BraxStartLog.Etap("8 pamięć · " + doWczytania.scena + " zamiast " + o.scena + " (dwa ciężkie obszary naraz)");
                    StartCoroutine(Zwolnij(o)); return;
                }

        if (start)
        {
            if (startRazem == 0) foreach (var o in obszary) if (o != null && !o.wczytany && o.odleglosc < ZasiegWidoku(o, wMieszkaniu, pelno, mem) && Dostepny(o)) startRazem++;
            if (doWczytania == null) { KoniecStartu("okolica wczytana"); return; }
        }
        // sprzątanie należne po kroku pamięci idzie przed następnym wczytaniem: zwolniona pamięć jest naprawdę wolna
        if (pilneSprzatanie && !start) { StartCoroutine(Sprzataj()); return; }
        if (doWczytania != null) { StartCoroutine(Wczytaj(doWczytania)); return; }
        if (doZwolnienia != null) { StartCoroutine(Zwolnij(doZwolnienia)); return; }
        if (sprzatac && Time.unscaledTime - ostatnieSprzatanie > CoIleSprzatanie) StartCoroutine(Sprzataj());

        // Pierwszeństwo ma obszar, który można naprawdę wczytać. Zbyt duża scena
        // wskazana przez kamerę nie może stale zasłaniać mniejszej przy graczu.
        void Rozwaz(Obszar o)
        {
            if (!o.BliskoGracza && (pelno || (!start && o.kosztMb > 0 && mem + o.kosztMb > BudzetMb)))
            {
                if (czekajacy == null || o.doGracza2 < czekajacy.doGracza2) czekajacy = o;
                return;
            }
            if (doWczytania == null || o.odleglosc < doWczytania.odleglosc ||
                (o.granice.Contains(p) && !doWczytania.granice.Contains(p)) ||
                (o.odleglosc == doWczytania.odleglosc && o.doGracza2 < doWczytania.doGracza2))
                doWczytania = o;
        }
    }

    void KoniecStartu(string powod)
    {
        if (!start) return;
        start = false; Gotowe = true;
        Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;   // odtąd w tle: 4 ms na klatkę
        Debug.Log("BRAXHORN_OBSZARY start: " + powod + ", obszarów " + startGotowe + "/" + startRazem + ", " + (Time.realtimeSinceStartup - startOd).ToString("F1") + " s");
        BraxStartLog.Etap("8 start obszarów · " + powod + " · " + startGotowe + "/" + startRazem);
    }

    // Pomiar przy istniejącym wpisie o zmianie sceny. Nie czytaj wszystkich
    // tekstur, nie wymuszaj mipa ani ponownego ładowania w trakcie jazdy.
    static string StanObrazu(string scena)
    {
        if (!scena.StartsWith("BraxhornCity_", StringComparison.Ordinal)) return "";
        const ulong MiB = 1024UL * 1024UL;
        return " · R1_MIP limit=" + QualitySettings.globalTextureMipmapLimit +
            " teraz=" + Texture.currentTextureMemory / MiB +
            " cel=" + Texture.targetTextureMemory / MiB +
            " potrzeba=" + Texture.desiredTextureMemory / MiB +
            " MiB oczekuje=" + Texture.streamingTexturePendingLoadCount;
    }

    // A failed scene request must never leave the loader locked or the player
    // permanently frozen. No retries inside Update on the same broken scene.
    IEnumerator Wczytaj(Obszar o)
    {
        zajety = true; o.w_toku = true; Laduje++;
        float t0 = Time.realtimeSinceStartup; long przed = PamiecMb();
        try
        {
            if (!start) BraxStartLog.Etap("obszar: wczytywanie " + o.scena);
            AsyncOperation op = null;
            try { op = SceneManager.LoadSceneAsync(o.scena, LoadSceneMode.Additive); }
            catch (Exception e) { Debug.LogError("BRAXHORN_OBSZAR_SCENA_LOAD_FAILED "+o.scena+": "+e); }
            if (op == null)
            {
                o.bladLadowania = true;
                BraxStartLog.Etap("obszar: błąd wczytywania " + o.scena);
                yield break;
            }
            op.priority = 0;
            yield return op;
            o.wczytany = SceneManager.GetSceneByName(o.scena).isLoaded;
            if (!o.wczytany)
            {
                o.bladLadowania = true;
                Debug.LogError("BRAXHORN_OBSZAR_SCENA_LOAD_FAILED brak aktywnej sceny "+o.scena);
            }
            else
            {
                if (start) startGotowe++;
                // dziennik sesji: ile obszar naprawdę zajął obok tego, ile liczono (następne ZGŁOŚ pokaże, czy szacunek jest dobry)
                BraxStartLog.Etap("8 obszar wczytany · " + o.scena + " · " + (Time.realtimeSinceStartup - t0).ToString("F1") + " s · +" + (PamiecMb() - przed) + " MB (liczone " + o.kosztMb + " MB)" + StanObrazu(o.scena));
            }
        }
        finally
        {
            Laduje = Mathf.Max(0, Laduje - 1);
            o.w_toku = false; zajety = false;
        }
    }

    IEnumerator Zwolnij(Obszar o)
    {
        var sc = SceneManager.GetSceneByName(o.scena);
        if (!sc.IsValid() || !sc.isLoaded) { o.wczytany = false; yield break; }
        zajety = true; Laduje++;
        try
        {
            // Keep the player independent of the scene being unloaded.
            if (player && player.gameObject.scene == sc && !player.transform.parent)
                SceneManager.MoveGameObjectToScene(player.gameObject, gameObject.scene);
            AsyncOperation op = null;
            try { op = SceneManager.UnloadSceneAsync(sc); }
            catch (Exception e) { Debug.LogError("BRAXHORN_OBSZAR_UNLOAD_FAILED "+o.scena+": "+e); }
            if (op == null)
            {
                o.wczytany = SceneManager.GetSceneByName(o.scena).isLoaded;
                if (o.wczytany) o.zwolnij = Nigdy;   // zostaje wczytany, bez ponownych prób
                yield break;
            }
            yield return op;
            o.wczytany = SceneManager.GetSceneByName(o.scena).isLoaded;
            if (!o.wczytany) { sprzatac = true; BraxStartLog.Etap("8 obszar zwolniony · " + o.scena); }
            else o.zwolnij = Nigdy;
        }
        finally
        {
            Laduje = Mathf.Max(0, Laduje - 1);
            zajety = false;
        }
    }

    // siatki i tekstury zwolnionych scen wychodzą z pamięci (nie po każdej scenie: samo sprzątanie kosztuje chwilę)
    IEnumerator Sprzataj()
    {
        zajety = true; sprzatac = false; pilneSprzatanie = false; ostatnieSprzatanie = Time.unscaledTime;
        float t0 = Time.realtimeSinceStartup;
        try { yield return Resources.UnloadUnusedAssets(); }
        finally { zajety = false; }
        BraxStartLog.Etap("8 sprzątanie pamięci po obszarach · " + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " ms");
    }

    // czarna plansza: tylko raz, na starcie rejonu, dopóki okolica (40) się nie wczyta
    void OnGUI()
    {
        // 10.12 (właściciel 21:27: z mieszkania „nie można wyjść”): gracz stoi, bo obszar pod nim jeszcze się wczytuje (wyjście
        // z klatki na ulicę — w mieszkaniu nic się nie czyta, ulica przychodzi dopiero od klatki). Bez napisu wyglądało to jak
        // zawieszona gra — pas z napisem na czas wczytania, obraz gry zostaje.
        if (zamrozony && !start)
        {
            GUI.depth = -2000;
            var c0 = GUI.color; GUI.color = new Color(0f, 0f, 0f, .6f);
            GUI.DrawTexture(new Rect(0, Screen.height * .42f, Screen.width, Screen.height * .16f), Texture2D.whiteTexture); GUI.color = c0;
            if (styl == null) { styl = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(Screen.height * .045f), fontStyle = FontStyle.Bold }; styl.normal.textColor = Color.white; }
            GUI.Label(new Rect(0, Screen.height * .42f, Screen.width, Screen.height * .16f), "wczytywanie okolicy…", styl);
            return;
        }
        if (!start || startRazem == 0) return;
        GUI.depth = -2000;
        var c = GUI.color; GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = c;
        if (styl == null) { styl = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(Screen.height * .045f), fontStyle = FontStyle.Bold }; styl.normal.textColor = Color.white; }
        GUI.Label(new Rect(0, Screen.height * .42f, Screen.width, Screen.height * .16f),
            "BRAXHORN CITY\nwczytywanie okolicy " + Mathf.Min(startGotowe + 1, Mathf.Max(1, startRazem)) + " / " + Mathf.Max(1, startRazem), styl);
    }

    // Przejście tunelem: wszystkie doczytane obszary idą razem ze sceną rejonu (BraxSceneTransit zwalnia wszystkie sceny).
    void OnDestroy()
    {
        if (zamrozony && player && player.body) player.body.enabled = true;
        Laduje = 0;
    }
}
