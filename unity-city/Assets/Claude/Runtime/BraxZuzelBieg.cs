using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// MIASTO R1 — ŻUŻEL: przebieg biegu na torze stadionu przy Sportowej.
// 8.12.2026, 23:49 właściciel: „musisz zaprogramować potem taśmę do startu, prawdziwą i cały przebieg”; 9.12, 00:03: „Wiadomo,
// w żużlu bez hamulca jeżdżą… Taśma musi być startowa dobrze. Prędkość odpowiednia… Wszystko jak w prawdziwym żużlu proszę zrobić…
// Całą konfigurację gry, mechanizm.”
// Zasady wzięte z przepisów FIM (Track Racing Appendices 2025, art. 10; normy torów 2022, 79.7 — sprawdzone w internecie 9.12):
//  - bieg = 4 okrążenia przeciwnie do ruchu wskazówek zegara, start zatrzymany spod taśmy;
//  - zawodnik staje przednim kołem przy taśmie (przepis: do 10 cm; w grze do 60 cm), nieruchomo; sędzia zapala zielone światło,
//    po losowej chwili maszyna zwalnia taśmy;
//  - dotknięcie taśmy po zielonym świetle = wykluczenie (10.8); ruch pod taśmą albo dotknięcie przed zielonym = niewłaściwy start:
//    ostrzeżenie i powtórka, drugie przewinienie = wykluczenie (10.7);
//  - wyjazd dwoma kołami za wewnętrzną krawędź toru = wykluczenie (10.13); upadek / uderzenie w bandę = bieg przerwany
//    (czerwone światła); limit 3 minut (10.18);
//  - meta, gdy przód przedniego koła minie linię po 4 okrążeniach (10.19); wejście na ostatnie okrążenie sygnalizuje żółta flaga
//    z czarnym krzyżem (tu komunikat);
//  - zielone światło gaśnie 10 s po starcie.
// Na razie jedzie sam gracz na motorze z parku maszyn (czas biegu, najlepszy czas gracza i rekord prawdziwego toru). Rywali nie
// ma: postaci żużlowców Claude nie robi (zasada właściciela 2.12) — bieg jest gotowy na czterech, gdy właściciel da zawodników.
// Obiekt powstaje w grze sam (BraxZuzelStart.OnEnable → Podlacz), nie jest zapisany w scenie.
public sealed class BraxZuzelBieg : MonoBehaviour
{
    public enum Faza { Brak, Dojazd, PodTasma, Zielone, Jazda, Meta, Przerwany }
    public static BraxZuzelBieg Bieg { get; private set; }

    public Faza Stan { get; private set; }
    public bool TasmaWGorze { get; private set; }
    public bool Zielone { get; private set; }
    public bool Czerwone { get; private set; }
    public bool Zolte { get; private set; }
    public int Wykluczony { get; private set; }
    public int Okrazenie { get; private set; }
    public float Czas { get; private set; }
    public float Najlepszy { get; private set; }
    public int Ostrzezenia { get; private set; }
    public BraxVessel Motor => motor;   // 10.12: motor gracza w procedurze startu (BraxSilnikZuzel — obroty pod taśmą)

    const string Zapis = "braxhorn_zuzel_najlepszy_czas";
    Vector3 srodek, osA = Vector3.forward, osB = Vector3.right;
    float hs = 33f, ae = 29.93279f, bw = 36.65318f, szProsta = 12f, startV, skala = 1f, rekord = 59.64f;
    int okrazen = 4; bool torOk;
    BraxZuzelStart start; BraxVessel motor;
    float stoiOd = -1f, zwolnienie, tStart = -99f, tKoniec, tCzerwone, poprzVf, pozaOd = -1f, uderzenie;
    bool poprzOk, uzbrojona; int sektory; Vector3 miejsce;
    string panel = "", komunikat = ""; float komunikatDo;
    GUIStyle lab, big; float rozmiar;
    static readonly Color Ink = new Color(1f, 1f, 1f, .92f), Glass = new Color(.06f, .07f, .07f, .5f), Accent = new Color(.55f, 1f, .2f, .95f);

    public static void Podlacz(BraxZuzelStart s)
    {
        if (!s) return;
        if (!Bieg) Bieg = new GameObject("BRAXHORN żużel: bieg").AddComponent<BraxZuzelBieg>();
        Bieg.Tor(s);
    }

    // ------------------------------------------------------------------ spiker zawodów (komentator)
    // Głos na całym stadionie (2D): pełny do 100 m od środka toru, cichnie do 170 m. Kolumny BRAXHORN AUDIO na masztach toru
    // (BraxMembrany, grupa „tor”) pracują w rytm głosu spikera.
    // Kwestie: klucz → warianty (plik komentator_<klucz>__<n>.ogg = wariant, losowany); <klucz>_<kolor> = z kolorem kasku zawodnika
    // (właściciel 07:54: „zawsze mówić, w jakim kasku jedzie… ten w czerwonym kasku prowadzi”).
    readonly Dictionary<string, List<AudioClip>> kwestie = new Dictionary<string, List<AudioClip>>();
    AudioSource glos; static bool powitano; float pod_tasmeDo, wsiadaDo, treningDo, cofnijDo, glosnosc = .95f;
    GameObject kask; BraxVessel kaskNa;

    void MowKolor(string klucz)
    {
        string k = motor ? klucz + "_" + motor.zuzelKolor : null;
        Mow(k != null && kwestie.ContainsKey(k) ? k : klucz);
    }

    bool Mow(string klucz, bool przerwij = true)
    {
        if (R1Transmisja.Aktywna) return false;
        if (!kwestie.TryGetValue(klucz, out var lista) || lista.Count == 0) return false;
        if (!przerwij && glos && glos.isPlaying) return false;           // komentarz poboczny nie przerywa ważnego
        var c = lista[Random.Range(0, lista.Count)];
        if (!c) return false;
        if (!glos)
        {
            glos = new GameObject("BRAXHORN żużel: spiker zawodów").AddComponent<AudioSource>();
            glos.transform.SetParent(transform, false);
            glos.playOnAwake = false; glos.loop = false; glos.spatialBlend = 0f; glos.priority = 40; glos.dopplerLevel = 0f;
        }
        glos.Stop(); glos.clip = c; glos.volume = glosnosc * Slyszalnosc(); glos.Play();
        foreach (var mb in FindObjectsByType<BraxMembrany>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (mb && mb.grupa == "tor") mb.zrodlo = glos;
        Debug.Log("BRAXHORN_ZUZEL spiker: " + klucz);
        return true;
    }

    float Slyszalnosc()
    {
        var g = BraxSport.Gracz; if (!g) return 0f;
        var d = g.transform.position - srodek; d.y = 0f;
        return 1f - Mathf.InverseLerp(100f * skala, 170f * skala, d.magnitude);
    }

    void Tor(BraxZuzelStart s)
    {
        start = s;
        kwestie.Clear();
        for (int i = 0; i < Mathf.Min(s.komentarz.Length, s.komentarzKlucze.Length); i++)
        {
            if (!s.komentarz[i] || string.IsNullOrEmpty(s.komentarzKlucze[i])) continue;
            string k = s.komentarzKlucze[i]; int w = k.IndexOf("__", System.StringComparison.Ordinal);
            if (w > 0) k = k.Substring(0, w);
            if (!kwestie.TryGetValue(k, out var l)) kwestie[k] = l = new List<AudioClip>();
            l.Add(s.komentarz[i]);
        }
        srodek = s.srodek; osA = s.osA.normalized; osB = s.osB.normalized;
        hs = s.hs; ae = Mathf.Max(.1f, s.ae); bw = Mathf.Max(.1f, s.bw); szProsta = s.szProsta; startV = s.startV;
        skala = Mathf.Max(.01f, s.skala); okrazen = Mathf.Max(1, s.okrazen); rekord = s.rekordToru; torOk = true;
    }

    // ------------------------------------------------------------------ kask na głowie zawodnika
    // Kask w kolorze drużyny motoru zakłada się sam przy wsiadaniu i zdejmuje przy zsiadaniu: kopia szablonu z BraxZuzelStart
    // przypięta do kości głowy postaci (nazwa kończy się na „Head”) — idzie z głową w każdej pozie.
    // 10.12 właściciel po przymiarce na Braxie: 09:10 „Brax bez kasku”, 09:12 „kask tylko i wyłącznie dla ludzi” — postacie
    // z głową zwierzęcia (pysk, rogi: Brax) jeżdżą bez kasku; kaski właściciela są robione pod ludzką głowę.
    // Ustawienie na ludzkiej głowie: góra kasku wzdłuż osi głowy (staw głowy → HeadTop_End — ta sama w każdej klatce animacji,
    // bez opóźnionych obrysów siatki po przeniesieniu gracza na siodło), wierzch kasku 3 cm nad czubkiem głowy, 1,5 cm do przodu,
    // przodem jak postać. Model bez HeadTop_End — czubek z obrysu siatki i pion świata (dawny sposób).
    public const bool KaskNaGlowie = true;
    /// <summary>Postacie bez kasku (nie-ludzie): nazwy modeli bohatera.</summary>
    public static readonly string[] BezKasku = { "BraxOriginal" };
    public static bool Czlowiek(Transform postac)
    {
        if (!postac) return false;
        foreach (var n in BezKasku) if (postac.name.StartsWith(n, System.StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }
    void ZalozKask(BraxVessel m)
    {
        ZdejmijKask();
        var g = BraxSport.Gracz;
        if (!KaskNaGlowie || !start || !m || !g || !g.visual || start.kaski == null) return;
        if (!Czlowiek(g.visual)) { Debug.Log("BRAXHORN_ZUZEL bez kasku: " + g.visual.name + " (kask tylko dla ludzi)"); return; }
        int i = System.Array.IndexOf(start.kaskiKolory, m.zuzelKolor);
        if (i < 0 || i >= start.kaski.Length || !start.kaski[i]) return;
        Transform glowa = null;
        foreach (var t in g.visual.GetComponentsInChildren<Transform>(true))
            if (t.name.EndsWith("Head", System.StringComparison.OrdinalIgnoreCase)) { glowa = t; break; }
        if (!glowa) return;
        Transform czubekGlowy = null;
        foreach (var t in glowa.GetComponentsInChildren<Transform>(true))
            if (t != glowa && t.name.EndsWith("HeadTop_End", System.StringComparison.OrdinalIgnoreCase)) { czubekGlowy = t; break; }
        kask = Instantiate(start.kaski[i]);
        kask.name = "kask zawodnika · " + m.zuzelKolor;
        kask.SetActive(true);
        Bounds b = new Bounds(kask.transform.position, Vector3.zero); bool jest = false;
        foreach (var r in kask.GetComponentsInChildren<Renderer>(true)) { if (!jest) { b = r.bounds; jest = true; } else b.Encapsulate(r.bounds); }
        float h = jest ? b.size.y : .3f * skala;                       // wysokość kasku (szablon stoi prosto)
        var przod = g.visual.forward; przod.y = 0f; if (przod.sqrMagnitude < 1e-6f) przod = Vector3.forward;
        przod.Normalize();
        Vector3 u = Vector3.up, czubek;
        float L = czubekGlowy ? Vector3.Distance(czubekGlowy.position, glowa.position) : 0f;
        if (L > .03f * skala) { u = (czubekGlowy.position - glowa.position) / L; czubek = czubekGlowy.position; }
        else
        {
            float y = float.MinValue;
            foreach (var r in g.visual.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.enabled) y = Mathf.Max(y, r.bounds.max.y);
            czubek = new Vector3(glowa.position.x, y > float.MinValue * .5f ? y : glowa.position.y + .25f * skala, glowa.position.z);
        }
        Vector3 f = przod - u * Vector3.Dot(przod, u);
        if (f.sqrMagnitude < .01f) { f = przod; u = Vector3.up; }
        f.Normalize();
        kask.transform.SetPositionAndRotation(czubek + u * (.03f * skala - h * .5f) + f * (.015f * skala), Quaternion.LookRotation(f, u));
        kask.transform.SetParent(glowa, true);
        foreach (var t in kask.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = glowa.gameObject.layer;
        kaskNa = m;
        Debug.Log("BRAXHORN_ZUZEL kask założony: " + m.zuzelKolor + (czubekGlowy ? " (oś głowy do HeadTop_End)" : " (czubek z obrysu siatki)"));
    }

    void ZdejmijKask()
    {
        if (kask) Destroy(kask);
        kask = null; kaskNa = null;
    }

    void Awake()
    {
        Wykluczony = -1; TasmaWGorze = true;
        Najlepszy = PlayerPrefs.GetFloat(Zapis, 0f);
    }

    void OnDestroy() { if (Bieg == this) Bieg = null; ZdejmijKask(); }

    // ------------------------------------------------------------------ tor
    /// <summary>Odległość od wewnętrznej krawędzi toru (ujemna = murawa). v wzdłuż prostych, w w poprzek.</summary>
    float OdKraweznika(float v, float w)
    {
        if (Mathf.Abs(v) <= hs) return Mathf.Abs(w) - bw;
        float ex = (Mathf.Abs(v) - hs) / ae, ey = w / bw, ro = Mathf.Sqrt(ex * ex + ey * ey);
        if (ro < 1e-4f) return -bw;
        float px = ae * ex / ro, py = bw * ey / ro;
        return (ro - 1f) * Mathf.Sqrt(px * px + py * py);
    }

    // Oba półłuki mierzymy względem środka elipsy. Na prostej i poza
    // nawierzchnią treningową nie odrywaj buta na podstawie samej pozycji.
    internal float SzczytLuku(Vector3 p)
    {
        if (!torOk) return 0f;
        Vector3 d = p - srodek;
        float v = Vector3.Dot(d, osA), w = Vector3.Dot(d, osB);
        float od = OdKraweznika(v, w);
        if (Mathf.Abs(v) <= hs || od < -skala || od > szProsta + 5f * skala) return 0f;
        float x = (Mathf.Abs(v) - hs) / ae;
        float z = w / bw;
        float cos = x / Mathf.Sqrt(Mathf.Max(.00001f, x * x + z * z));
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.62f, .98f, cos));
    }

    float OdKraweznika(Vector3 p)
    {
        var d = p - srodek;
        return OdKraweznika(Vector3.Dot(d, osA), Vector3.Dot(d, osB));
    }

    // ------------------------------------------------------------------ komunikaty
    void Kom(string tekst, float sekundy) { komunikat = tekst; komunikatDo = Time.unscaledTime + sekundy; }

    static string Sek(float s) { return s.ToString("F2", CultureInfo.InvariantCulture).Replace('.', ','); }

    void Przerwij(string powod, float t, string mowa = "upadek")
    {
        Mow(mowa);
        Stan = Faza.Przerwany; tKoniec = t; Zielone = false; TasmaWGorze = true; Zolte = false;
        Czerwone = true; tCzerwone = t + 4f; stoiOd = -1f; pozaOd = -1f; uzbrojona = false;
        panel = powod; Kom(powod, 4f);
        Debug.Log("BRAXHORN_ZUZEL bieg przerwany: " + powod);
    }

    void Wyklucz(string powod, float t, string mowa = "wykluczenie_tasma")
    {
        Wykluczony = start && motor ? start.IndeksKoloru(motor.zuzelKolor) : -1;
        Przerwij(powod + " — WYKLUCZENIE", t, mowa);
    }

    void Ostrzez(string powod, float t)
    {
        Ostrzezenia++;
        if (Ostrzezenia >= 2) { Wyklucz(powod + " · DRUGIE PRZEWINIENIE", t, "wykluczenie_drugie"); return; }
        Przerwij(powod + " — OSTRZEŻENIE · POWTÓRKA STARTU", t, "ostrzezenie");
    }

    // ------------------------------------------------------------------ przebieg
    void Update()
    {
        if (R1Transmisja.Aktywna && glos && glos.isPlaying) glos.Stop();
        if (!torOk) return;
        float t = Time.time;
        if (glos && glos.isPlaying) glos.volume = glosnosc * Slyszalnosc();
        // powitanie na stadionie — raz na grę, gdy gracz pierwszy raz wejdzie na stadion
        if (!powitano && BraxSport.Gracz && Slyszalnosc() >= .999f) { powitano = true; Mow("powitanie"); }
        if (Czerwone && t > tCzerwone) Czerwone = false;
        if (Zielone && Stan != Faza.Zielone && t > tStart + 10f) Zielone = false;
        var gracz = BraxSport.Gracz;
        var m = gracz ? gracz.vessel : null;
        if (m && !m.zuzel) m = null;
        if (!m)
        {
            if (Stan == Faza.Jazda) { Kom("ZAWODNIK ZSZEDŁ Z MOTORU — BIEG PRZERWANY", 3f); Mow("zszedl"); }
            if (kask || kaskNa) ZdejmijKask();
            if (Stan != Faza.Brak) Debug.Log("BRAXHORN_ZUZEL koniec: gracz bez motoru żużlowego (faza " + Stan + ")");
            Stan = Faza.Brak; Zielone = false; Zolte = false; TasmaWGorze = true; motor = null; panel = ""; stoiOd = -1f; poprzOk = false; uzbrojona = false;
            return;
        }
        if (m != motor)
        {   // inny motor = nowe zawody; kask na głowę (tylko ludzie), spiker przedstawia zawodnika kolorem motocykla
            motor = m; treningDo = 0f; Ostrzezenia = 0; Wykluczony = -1; uderzenie = m.UderzenieCzas;
            if (kaskNa != m) ZalozKask(m);
            if (t > wsiadaDo) { wsiadaDo = t + 20f; MowKolor("wsiada"); }
        }
        Vector3 pos = m.transform.position, przod = m.transform.forward;
        przod.y = 0f;
        if (przod.sqrMagnitude < 1e-6f) przod = osA;
        przod.Normalize();
        Vector3 dp = pos - srodek;
        float v = Vector3.Dot(dp, osA), w = Vector3.Dot(dp, osB);
        float pol = m.rozstaw * .5f;
        float vf = Vector3.Dot(pos + przod * (pol + m.rKola) - srodek, osA);      // przód przedniego koła
        float od = OdKraweznika(v, w);
        bool prostaStartu = w < 0f && Mathf.Abs(v) <= hs;
        bool naTorze = od > .2f * skala && od < szProsta - .2f * skala;
        float doTasmy = startV - vf;                                             // > 0: przed taśmą
        float predkosc = Mathf.Abs(m.Speed);

        switch (Stan)
        {
            case Faza.Meta:
            case Faza.Przerwany:
                if (t > tKoniec + 6f) { Stan = Faza.Brak; panel = ""; }
                break;

            case Faza.Brak:
            case Faza.Dojazd:
            case Faza.PodTasma:
            {
                // procedura startu zaczyna się, gdy zawodnik wolno dojeżdża do linii startu (taśma czeka w górze i zjeżdża dopiero wtedy —
                // przy szybkim przejeździe treningowym nie przeszkadza)
                bool wStrefie = prostaStartu && naTorze && doTasmy < 30f * skala && Vector3.Dot(przod, osA) > .8f && predkosc < 9f * skala;
                // taśma zjeżdża dopiero przed motorem stojącym za linią; po niewłaściwym starcie trzeba najpierw cofnąć motor za linię
                bool dojazd = wStrefie && (uzbrojona ? doTasmy > -.3f * skala : doTasmy > .05f * skala);
                if (!dojazd)
                {
                    Stan = Faza.Brak; TasmaWGorze = true; Zolte = false; stoiOd = -1f; uzbrojona = false;
                    panel = wStrefie && doTasmy > -3f * skala ? "ŻUŻEL · COFNIJ MOTOR ZA LINIĘ STARTU" : "";
                    if (panel.Length > 0 && t > cofnijDo) { cofnijDo = t + 20f; Mow("cofnij", false); }
                    else if (naTorze && predkosc > 8f * skala && t > treningDo) { treningDo = t + (Mow("trening", false) ? 45f : .25f); }   // jazda poza biegiem
                    break;
                }
                if (Stan == Faza.Brak && t > pod_tasmeDo) { pod_tasmeDo = t + 30f; Mow("pod_tasme"); }
                uzbrojona = true; TasmaWGorze = false; Zolte = Stan != Faza.PodTasma;
                if (doTasmy < -.02f * skala) { Ostrzez("DOTKNIĘCIE TAŚMY PRZED ZIELONYM ŚWIATŁEM", t); break; }
                bool ustawiony = doTasmy <= .6f * skala && predkosc < .25f * skala;
                if (!ustawiony)
                {
                    Stan = Faza.Dojazd; stoiOd = -1f;
                    panel = "ŻUŻEL · PODJEDŹ PRZEDNIM KOŁEM POD TAŚMĘ I STÓJ";
                    break;
                }
                if (stoiOd < 0f) stoiOd = t;
                Stan = Faza.PodTasma; panel = "POD TAŚMĄ · STÓJ NIERUCHOMO";
                if (t - stoiOd >= 1.2f)
                {   // sędzia zapala zielone; taśmy zwalnia maszyna po losowej chwili
                    Stan = Faza.Zielone; Zielone = true; Zolte = false; Wykluczony = -1;
                    zwolnienie = t + Random.Range(1.2f, 3.2f); miejsce = pos; tStart = t;
                    panel = "ZIELONE ŚWIATŁO · CZEKAJ NA TAŚMĘ";
                    Mow("zielone");
                }
                break;
            }

            case Faza.Zielone:
                tStart = t;
                if (doTasmy < -.02f * skala) { Wyklucz("DOTKNIĘCIE TAŚMY PO ZIELONYM ŚWIETLE", t); break; }
                if ((pos - miejsce).sqrMagnitude > .08f * skala * .08f * skala) { Ostrzez("RUCH POD TAŚMĄ", t); break; }
                if (t >= zwolnienie)
                {
                    Stan = Faza.Jazda; TasmaWGorze = true; tStart = t; Czas = 0f; Okrazenie = 1; sektory = 0;
                    poprzVf = vf; poprzOk = true; pozaOd = -1f; uderzenie = m.UderzenieCzas;
                    Kom("START!", 1.2f); MowKolor("start");
                    Debug.Log("BRAXHORN_ZUZEL start: motor " + m.zuzelKolor + " nr " + m.zuzelNumer);
                }
                break;

            case Faza.Jazda:
            {
                Czas = t - tStart;
                // sektory w kolejności jazdy: pierwszy łuk (v > hs), prosta przeciwległa (w > 0), drugi łuk (v < −hs)
                if (v > hs) sektory |= 1;
                else if (v < -hs) { if ((sektory & 3) == 3) sektory |= 4; }
                else if (w > 0f && (sektory & 1) != 0) sektory |= 2;
                if (prostaStartu && poprzOk && poprzVf < startV && vf >= startV)
                {
                    if (sektory == 7)
                    {
                        if (Okrazenie >= okrazen) { Meta(t); break; }
                        Okrazenie++;
                        if (Okrazenie == okrazen) { Kom("OSTATNIE OKRĄŻENIE", 2.5f); Mow("ostatnie"); }
                        // tempo: czas ukończonych okrążeń rzutowany na cały bieg; na 2. okrążeniu „prowadzi zawodnik w … kasku”
                        else if (Czas / (Okrazenie - 1) * okrazen < rekord) Mow("tempo_rekord");
                        else if (Okrazenie == 2) MowKolor("prowadzi");
                        else Mow("okr" + Okrazenie);
                    }
                    sektory = 0;
                }
                poprzVf = vf; poprzOk = true;
                if (m.UderzenieCzas > uderzenie) { uderzenie = m.UderzenieCzas; Przerwij("UPADEK — BIEG PRZERWANY", t, "upadek"); break; }
                // dwa koła za krawężnikiem (krawężnik ma 35 cm)
                bool poza = OdKraweznika(pos + przod * pol) < -.35f * skala && OdKraweznika(pos - przod * pol) < -.35f * skala;
                if (!poza) pozaOd = -1f;
                else if (pozaOd < 0f) pozaOd = t;
                else if (t - pozaOd > .25f) { Wyklucz("WYJAZD DWOMA KOŁAMI ZA KRAWĘŻNIK", t, "wykluczenie_kraweznik"); break; }
                if (Czas > 180f) { Przerwij("LIMIT 3 MINUT — BIEG NIEUKOŃCZONY", t, "limit"); break; }
                panel = "OKR. " + Okrazenie + "/" + okrazen + " · " + Sek(Czas) + " s · " + Mathf.RoundToInt(predkosc / skala * 3.6f) + " km/h";
                break;
            }
        }
    }

    void Meta(float t)
    {
        Stan = Faza.Meta; tKoniec = t; Czas = t - tStart; Zolte = false;
        bool nowy = Najlepszy <= 0f || Czas < Najlepszy;
        if (nowy) { Najlepszy = Czas; PlayerPrefs.SetFloat(Zapis, Czas); PlayerPrefs.Save(); }
        panel = "META · " + Sek(Czas) + " s · NAJLEPSZY " + Sek(Najlepszy) + " s · REKORD TORU " + Sek(rekord) + " s";
        Kom(nowy ? "META · " + Sek(Czas) + " s · NOWY NAJLEPSZY CZAS" : "META · " + Sek(Czas) + " s", 5f);
        if (Czas < rekord) Mow("meta_rekord"); else if (nowy) Mow("meta_najlepszy"); else MowKolor("meta");
        Debug.Log("BRAXHORN_ZUZEL meta: " + Sek(Czas) + " s, najlepszy " + Sek(Najlepszy) + " s, ostrzeżeń " + Ostrzezenia);
    }

    // ------------------------------------------------------------------ panel (styl jak BraxSportHud)
    void OnGUI()
    {
        bool kom = Time.unscaledTime < komunikatDo && !string.IsNullOrEmpty(komunikat);
        if (string.IsNullOrEmpty(panel) && !kom) return;
        float s = Mathf.Min(Screen.width, Screen.height);
        if (lab == null || rozmiar != s)
        {
            rozmiar = s;
            lab = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(s * .034f), wordWrap = false };
            big = new GUIStyle(lab) { fontSize = Mathf.RoundToInt(s * .052f) };
        }
        var old = GUI.color;
        if (!string.IsNullOrEmpty(panel))
        {
            float szer = Mathf.Min(Screen.width - s * .1f, lab.CalcSize(new GUIContent(panel)).x + s * .08f), wys = s * .07f;
            var r = new Rect((Screen.width - szer) * .5f, s * .1f, szer, wys);
            GUI.color = Glass; GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Ink; lab.normal.textColor = Ink; GUI.Label(r, panel, lab);
        }
        if (kom)
        {
            var r = new Rect(0, s * .18f, Screen.width, s * .1f);
            GUI.color = new Color(0, 0, 0, .55f); big.normal.textColor = new Color(0, 0, 0, .6f);
            GUI.Label(new Rect(r.x + s * .004f, r.y + s * .004f, r.width, r.height), komunikat, big);
            GUI.color = Accent; big.normal.textColor = Accent; GUI.Label(r, komunikat, big);
        }
        GUI.color = old;
    }
}
