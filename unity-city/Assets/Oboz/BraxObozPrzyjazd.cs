using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// OBÓZ — PRZYJAZD AUTOKARU, dzień 1.
// Właściciel 18.12.2026: „od filmu ma się zaczynać … autokar wjeżdża na obóz, oni się wypakowują, trener ich wita …
// każdemu przydział, gdzie idzie do domku … żeby wszystko miało ręce i nogi”. Dni 2–7 zaczynają się pobudką o 5:00.
// Właściciel 19.12 (nagrania z APK #94 i rozmowa 20:28–21:03):
//  • teren od lasu do bramy (BraxObozEnvironment.WzgorzaDojazdu, droga z poboczem, las);
//  • „autobus ma jechać z wszystkimi ludźmi. Kierowca ma być” — kierowca (BraxObozKierowca: Rocketbox w szarej
//    koszuli z napisem BRAXHORN i czapce z daszkiem, z mimiką i głosem) siedzi za kierownicą, zawodnicy stoją
//    w przejściu z torbami i widać ich w oknach; w autokarze gra radio;
//  • „klakson przed bramą”; hamulec, syk drzwi, silnik; w całym obozie tło (wiatr, ptaki, nocą świerszcze);
//  • trener czeka w zatoce; kierowca wysiada pierwszy („Dojechaliśmy! Wysiadamy…”), melduje trenerowi, trener
//    dziękuje; zawodnicy schodzą po kolei, trener wita każdego przy drzwiach, potem przemawia i przydziela domki;
//  • „każdy domek ma mieć swój numer” (tablice nad drzwiami, BraxObozEnvironment.NumerDomku);
//  • pary idą z torbami do domków (cięcie przez czerń przed własnym domkiem), torby lądują pod łóżkiem i zostają tam
//    do końca obozu; „tam, gdzie odłożą torby … film się urywa i wtedy muszę sam już iść. Sterowanie jest na
//    zbiórkę” — po torbach gracz dostaje sterowanie w swoim domku, reszta czeka przy trenerze, odprawa zaczyna się,
//    gdy gracz do nich dojdzie (trener gwiżdże, gdy gracz się nie zbliża);
//  • kamera: ujęcia ustalone, wygładzone i sprawdzane promieniem (słup, wiata, ściana → inny kąt);
//  • nic nie przerywa filmu napisem; pierwszego dnia po przyjeździe nigdy nie ma budzika.
public sealed partial class BraxObozTrener
{
    const string AutobusNazwa = "BRAXHORN BX 10006 — zatoka obozu";
    const float StartZ = -205f, BramaZ = -134f, DojazdDo = 12f, BramaDo = 16f, JazdaDo = 28f;
    const float DrzwiOd = 28.2f, DrzwiCzas = 1.6f, WstajeOd = 28.7f, OdstepWysiadania = 1.35f;
    const float TrasaDlugosc = 21f + 9f * Mathf.PI * .5f + 2f + 10f * Mathf.PI * .5f + 2f;
    const float CiecieDomkowPo = 7f, LimitDomkow = 80f;
    // Miejsce przemówienia trenera (metry obozu). Review 50525238239: pod tablicą PRZYJAZDY (26, −84) grupa stała
    // ściśnięta między autokarem, wiatą i słupami — tablica i słupy zasłaniały kadry. Najpierw otwarty plac kilka metrów
    // na północ od tablicy (grupa plecami do autokaru, trener przodem do nich), w razie braku miejsca dawne miejsce.
    static readonly Vector3[] PunktyPrzywitania = { new Vector3(23.5f, 0f, -72.5f), new Vector3(24.5f, 0f, -71f), new Vector3(26f, 0f, -81f) };

    Transform autobus, drzwiA, drzwiB;
    Quaternion drzwiAZamkniete, drzwiBZamkniete;
    readonly List<Transform> kolaAutobusu = new List<Transform>();
    readonly List<Quaternion> kolaSpoczynek = new List<Quaternion>();
    readonly List<bool> kolaPrzednie = new List<bool>();
    Collider[] kolizjeAutobusu = Array.Empty<Collider>();
    Vector3 autobusPostoj, autobusOdSrodka, srodekPostoju, srodekLokalnie, progLokalnie;
    Quaternion autobusObrot;
    float czasFilmuPrzyjazdu, wysokoscAutobusu, podlogaAutobusu, ostatniDystans, predkoscAutokaru;
    bool autobusJedzie;
    Vector3 zejscieZAutobusu, wyjscieNaChodnik, kierunekWyjscia, progPodloga, drzwiWewnatrz, miejscePrzyDrzwiach;
    readonly Vector3[] miejscaPrzywitania = new Vector3[BraxLigaTabela.Limit];
    readonly Quaternion[] obrotyPrzywitania = new Quaternion[BraxLigaTabela.Limit];
    readonly Vector3[] wAutokarze = new Vector3[BraxLigaTabela.Limit];      // lokalnie w autokarze
    readonly Quaternion[] obrotWAutokarze = new Quaternion[BraxLigaTabela.Limit];
    readonly int[] etapWysiadania = new int[BraxLigaTabela.Limit];  // 0 w autokarze, 1..5 kolejne punkty drogi, 6 stoi w szeregu
    readonly GameObject[] torbyPrzyjazdu = new GameObject[BraxLigaTabela.Limit];
    readonly bool[] torbaOdlozona = new bool[BraxLigaTabela.Limit];
    readonly List<string> mowaPrzyjazdu = new List<string>();
    int kwestiaPrzyjazdu, przywitanych;
    float kwestiaPrzyjazduDo;
    BraxObozSlidingGate[] bramyObozu = Array.Empty<BraxObozSlidingGate>();
    Material[] materialyTorby;
    bool ciecieDomkow, wDomkuBezDrogi, sprawdzonoTorby;
    float czasPoCieciu, sprawdzTorbyPo;
    Action poZaciemnieniu; bool rozjasnij;

    // Wersja w kluczu: film przyjazdu zmienił się po APK #94 (kierowca, teren dojazdu, nowy wygląd), więc telefon ze starym
    // zapisem dnia 1 pokazuje go jeszcze raz zamiast pomijać. Podbijaj tylko, gdy zmienia się sam film.
    public const string PrefiksPrzyjazdu = "oboz.przyjazd.v20261223.", PrefiksCofniecia = "oboz.przyjazd.cofniety.v20261223.";
    string KluczPrzyjazdu => PrefiksPrzyjazdu + BraxObozPlan.Oboz;
    bool Przyjechali => PlayerPrefs.GetInt(KluczPrzyjazdu, 0) != 0;
    bool PrzyjazdPotrzebny => BraxObozPlan.Dzien == 1 && !BraxObozPlan.PoranekZakonczony && !Przyjechali;
    bool zapisSprawdzony;

    // Tylko przy pierwszym dniu po wczytaniu: zapis dnia 1 sprzed wersji z autokarem (po odprawie,
    // bez filmu) raz wraca do poranka, żeby właściciel zobaczył przyjazd. Nigdy w trakcie gry.
    void CofnijDoPrzyjazdu()
    {
        if (zapisSprawdzony) return;
        zapisSprawdzony = true;
        string klucz = PrefiksCofniecia + BraxObozPlan.Oboz;
        if (BraxObozPlan.Dzien != 1 || !BraxObozPlan.PoranekZakonczony || BraxObozPlan.TablicaPrzyjeta ||
            Przyjechali || PlayerPrefs.GetInt(klucz, 0) != 0) return;
        PlayerPrefs.SetInt(klucz, 1);
        if (BraxObozPlan.CofnijPoranekDoPrzyjazdu()) Debug.Log("OBOZ_PRZYJAZD zapis dnia 1 wraca do przyjazdu autokaru");
        PlayerPrefs.Save();
    }
    public bool FilmPrzyjazdu => scenaDnia == Scena.Przyjazd || scenaDnia == Scena.Wysiadanie || scenaDnia == Scena.Powitanie ||
        scenaDnia == Scena.DoDomkowZTorbami || scenaDnia == Scena.WDomkuPoPrzyjezdzie;
    bool KameraPrzyjazduAktywna => scenaDnia == Scena.Przyjazd || scenaDnia == Scena.Wysiadanie || scenaDnia == Scena.Powitanie ||
        scenaDnia == Scena.DoDomkowZTorbami && !ciecieDomkow;

    static float Gladko(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    // Trasa po bramie (metry obozu, przed mnożeniem przez K): łuki r = 9 m i 10 m do zatoki x = 21.
    static void TrasaAutokaru(float d, out Vector3 at, out float yaw, out float krzywizna)
    {
        d = Mathf.Clamp(d, 0f, TrasaDlugosc);
        at = new Vector3(0f, 0f, BramaZ); yaw = 0f; krzywizna = 0f;
        if (d <= 21f) { at.z += d; return; }
        d -= 21f;
        float luk1 = 9f * Mathf.PI * .5f;
        if (d <= luk1)
        {
            float a = d / 9f;
            at = new Vector3(9f - 9f * Mathf.Cos(a), 0f, -113f + 9f * Mathf.Sin(a));
            yaw = a * Mathf.Rad2Deg; krzywizna = 1f / 9f; return;
        }
        d -= luk1;
        if (d <= 2f) { at = new Vector3(9f + d, 0f, -104f); yaw = 90f; return; }
        d -= 2f;
        float luk2 = 10f * Mathf.PI * .5f;
        if (d <= luk2)
        {
            float a = d / 10f;
            at = new Vector3(11f + 10f * Mathf.Sin(a), 0f, -94f - 10f * Mathf.Cos(a));
            yaw = 90f - a * Mathf.Rad2Deg; krzywizna = -1f / 10f; return;
        }
        d -= luk2;
        at = new Vector3(21f, 0f, -94f + Mathf.Min(d, 2f));
    }

    // ---------------- autokar ----------------
    bool ZnajdzAutobus()
    {
        var go = GameObject.Find(AutobusNazwa);
        if (!go) { Debug.LogWarning("OBOZ_PRZYJAZD brak autokaru w scenie — dzień bez filmu"); return false; }
        autobus = go.transform;
        drzwiA = drzwiB = null; kolaAutobusu.Clear(); kolaSpoczynek.Clear(); kolaPrzednie.Clear();
        Transform fotel = null; var siedzenia = new List<Transform>();
        foreach (var t in autobus.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Door Front A") drzwiA = t;
            else if (t.name == "Door Front B") drzwiB = t;
            else if (t.name == "Wheel FL" || t.name == "Wheel FR" || t.name == "Wheel RL" || t.name == "Wheel RR")
            { kolaAutobusu.Add(t); kolaSpoczynek.Add(t.localRotation); kolaPrzednie.Add(t.name[6] == 'F'); }
            else if (t.name.StartsWith("Driver seat", StringComparison.Ordinal)) fotel = fotel ? fotel : t;
            else if (t.name.StartsWith("Seat ", StringComparison.Ordinal)) siedzenia.Add(t);
        }
        var rs = autobus.GetComponentsInChildren<Renderer>(true);
        if (!drzwiA || !drzwiB || rs.Length == 0) { Debug.LogWarning("OBOZ_PRZYJAZD autokar bez drzwi — dzień bez filmu"); return false; }
        var b = rs[0].bounds; for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        autobusPostoj = autobus.position; autobusObrot = autobus.rotation;
        srodekPostoju = b.center; wysokoscAutobusu = b.min.y;
        drzwiAZamkniete = drzwiA.localRotation; drzwiBZamkniete = drzwiB.localRotation;
        var prog = (drzwiA.position + drzwiB.position) * .5f;
        // Przód autokaru musi patrzeć na +Z (jak w BraxObozParkedBus), drzwi po stronie chodnika (+X).
        if (prog.z < srodekPostoju.z || prog.x < srodekPostoju.x + .5f * K)
        { Debug.LogWarning("OBOZ_PRZYJAZD nieoczekiwany kierunek autokaru — dzień bez filmu"); return false; }
        autobusOdSrodka = autobusPostoj - srodekPostoju;
        srodekLokalnie = autobus.InverseTransformPoint(srodekPostoju);
        progLokalnie = autobus.InverseTransformPoint(prog);
        kolizjeAutobusu = autobus.GetComponentsInChildren<Collider>(true);
        bramyObozu = FindObjectsByType<BraxObozSlidingGate>(FindObjectsSortMode.None);
        UstawPasazerow(siedzenia, fotel, prog);
        return true;
    }

    // Podłoga i przejście liczone z prawdziwych siedzeń modelu (33 „Seat …”) przy stojącym autokarze.
    float podlogaKierowcy; Vector3 biodraKierowcy, wstanieKierowcy; bool maFotel;
    void UstawPasazerow(List<Transform> siedzenia, Transform fotel, Vector3 prog)
    {
        var przod = Vector3.forward; var bok = Vector3.right;   // postój: przód +Z, drzwi +X
        float srodekX = srodekPostoju.x, srodekZ = srodekPostoju.z;
        var lewe = new List<float>(); var prawe = new List<float>();
        var dno = new List<Vector2>();   // (wzdłuż, wysokość dna siedzenia)
        foreach (var s in siedzenia)
        {
            var r = s.GetComponentsInChildren<Renderer>(true);
            Bounds sb; if (r.Length > 0) { sb = r[0].bounds; for (int i = 1; i < r.Length; i++) sb.Encapsulate(r[i].bounds); }
            else sb = new Bounds(s.position, Vector3.one * .4f * K);
            float wbok = sb.center.x - srodekX;
            (wbok < 0f ? lewe : prawe).Add(wbok);
            dno.Add(new Vector2(sb.center.z - srodekZ, sb.min.y));
        }
        float przejscie = 0f;
        if (lewe.Count > 0 && prawe.Count > 0)
        {
            float maxL = float.NegativeInfinity, minP = float.PositiveInfinity;
            foreach (var v in lewe) maxL = Mathf.Max(maxL, v); foreach (var v in prawe) minP = Mathf.Min(minP, v);
            przejscie = (maxL + minP) * .5f;
        }
        float minDno = float.PositiveInfinity; foreach (var d in dno) minDno = Mathf.Min(minDno, d.y);
        if (float.IsInfinity(minDno)) minDno = wysokoscAutobusu + .34f * K;
        podlogaAutobusu = minDno;
        float drzwiWzdluz = prog.z - srodekZ;
        float tyl = float.PositiveInfinity; foreach (var d in dno) tyl = Mathf.Min(tyl, d.x);
        if (float.IsInfinity(tyl)) tyl = -5f * K;
        for (int i = 0; i < 10; i++)
        {
            float wzdluz = Mathf.Max(drzwiWzdluz - (1.15f + .8f * i) * K, tyl + .35f * K);
            // Podłoga pod stojącym: najniższe dno siedzeń w pobliżu (z tyłu autobusu podłoga jest wyżej).
            float podloga = float.PositiveInfinity;
            foreach (var d in dno) if (Mathf.Abs(d.x - wzdluz) < .9f * K) podloga = Mathf.Min(podloga, d.y);
            if (float.IsInfinity(podloga) || podloga - minDno > .55f * K) podloga = minDno;
            var w = new Vector3(srodekX + przejscie + ((i & 1) == 0 ? -.06f : .06f) * K, podloga, srodekZ + wzdluz);
            wAutokarze[i] = autobus.InverseTransformPoint(w);
            float yaw = (i % 3 == 0 ? 0f : i % 3 == 1 ? 28f : -22f);
            obrotWAutokarze[i] = Quaternion.Inverse(autobusObrot) * Quaternion.Euler(0f, yaw, 0f);
        }
        kierunekWyjscia = bok;
        progPodloga = new Vector3(prog.x, minDno, prog.z);
        drzwiWewnatrz = new Vector3(srodekX + przejscie, minDno, prog.z - .25f * K);
        maFotel = fotel;
        if (fotel)
        {
            var r = fotel.GetComponentsInChildren<Renderer>(true);
            Bounds fb; if (r.Length > 0) { fb = r[0].bounds; for (int i = 1; i < r.Length; i++) fb.Encapsulate(r[i].bounds); }
            else fb = new Bounds(fotel.position, Vector3.one * .5f * K);
            podlogaKierowcy = minDno;
            biodraKierowcy = autobus.InverseTransformPoint(new Vector3(fb.center.x, minDno + .58f * K, fb.center.z + .06f * K));
            wstanieKierowcy = autobus.InverseTransformPoint(new Vector3(srodekX + przejscie, minDno, fb.center.z + .15f * K));
        }
        Debug.Log("OBOZ_PRZYJAZD autokar: siedzeń " + siedzenia.Count + " fotel kierowcy " + (fotel ? "tak" : "brak") +
            " podłoga " + ((minDno - wysokoscAutobusu) / K).ToString("0.00") + " m, przejście " + (przejscie / K).ToString("0.00") + " m");
    }

    void UstawAutokar(float t)
    {
        float przebyte, krzywizna, yaw; Vector3 m;
        float dojazd = BramaZ - StartZ;
        if (t < DojazdDo)
        {
            float q = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / DojazdDo), 2f);
            m = new Vector3(0f, 0f, Mathf.Lerp(StartZ, BramaZ, q)); przebyte = dojazd * q; krzywizna = 0f; yaw = 0f;
        }
        else if (t < BramaDo) { m = new Vector3(0f, 0f, BramaZ); przebyte = dojazd; krzywizna = 0f; yaw = 0f; }
        else
        {
            float d = TrasaDlugosc * Gladko((t - BramaDo) / (JazdaDo - BramaDo));
            TrasaAutokaru(d, out m, out yaw, out krzywizna); przebyte = dojazd + d;
        }
        var obrot = Quaternion.Euler(0f, yaw, 0f);
        var srodek = new Vector3(m.x * K, srodekPostoju.y, m.z * K);
        // Koniec trasy = dokładnie środek z postoju; po drodze wysokość z podłoża pod autokarem.
        srodek += new Vector3(srodekPostoju.x - 21f * K, 0f, srodekPostoju.z + 92f * K) * Gladko((t - (JazdaDo - 6f)) / 6f);
        float podloze = srodekPostoju.y;
        var nad = new Vector3(srodek.x, wysokoscAutobusu + 1.2f * K, srodek.z);
        if (t < JazdaDo && Physics.Raycast(nad, Vector3.down, out var hit, 4f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
            podloze = hit.point.y + (srodekPostoju.y - wysokoscAutobusu);
        srodek.y = Mathf.Lerp(podloze, srodekPostoju.y, Gladko((t - (JazdaDo - 4f)) / 4f));
        autobus.SetPositionAndRotation(srodek + obrot * autobusOdSrodka, obrot * autobusObrot);
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        predkoscAutokaru = Mathf.Lerp(predkoscAutokaru, Mathf.Abs(przebyte - ostatniDystans) / dt, .25f);
        ostatniDystans = przebyte;
        float obrotKol = przebyte * K / (.50147f * K) * Mathf.Rad2Deg;
        float skret = Mathf.Atan(6.27f * krzywizna) * Mathf.Rad2Deg;
        for (int i = 0; i < kolaAutobusu.Count; i++)
            if (kolaAutobusu[i])
                kolaAutobusu[i].localRotation = kolaSpoczynek[i] * Quaternion.Euler(0f, kolaPrzednie[i] ? skret : 0f, 0f) *
                    Quaternion.AngleAxis(obrotKol, Vector3.right);
        float drzwi = Gladko((t - DrzwiOd) / DrzwiCzas);
        drzwiA.localRotation = drzwiAZamkniete * Quaternion.Euler(0f, -88f * drzwi, 0f);
        drzwiB.localRotation = drzwiBZamkniete * Quaternion.Euler(0f, 88f * drzwi, 0f);
        // Brama obozu otwiera się po klaksonie, gdy autokar stoi przed nią (zwykły sterownik bramy, jak przy graczu).
        foreach (var g in bramyObozu)
            if (g && t > DojazdDo + .9f && t < JazdaDo - 6f && Vector3.ProjectOnPlane(g.transform.position - autobus.position, Vector3.up).magnitude < 40f * K)
                g.Otworz();
    }

    void ZaparkujAutokar()
    {
        if (!autobus) return;
        autobus.SetPositionAndRotation(autobusPostoj, autobusObrot);
        if (drzwiA) drzwiA.localRotation = drzwiAZamkniete;
        if (drzwiB) drzwiB.localRotation = drzwiBZamkniete;
        for (int i = 0; i < kolaAutobusu.Count; i++) if (kolaAutobusu[i]) kolaAutobusu[i].localRotation = kolaSpoczynek[i];
        foreach (var c in kolizjeAutobusu) if (c) c.enabled = true;
        autobusJedzie = false;
        if (silnik) silnik.Stop();
        if (radioAutokaru) radioAutokaru.Stop();
    }

    bool MiejscePrzywitania(int i, Vector3 punkt, out Vector3 p)
    {
        int rzad = i / 5, kol = i % 5;
        var baza = punkt * K + new Vector3(-.6f + (kol - 2f) * 1.32f, 0f, -1.8f - rzad * 1.35f) * K;
        // Najpierw dokładne miejsce, potem coraz dalej (do 0,9 m) — sprawdzane z kolizją stojącego autokaru.
        for (int proba = 0; proba < 25; proba++)
        {
            int ix = proba % 5 - 2, iz = proba / 5 - 2;
            if (proba == 0) { ix = 0; iz = 0; } else if (proba == 12) { ix = -2; iz = -2; }
            p = baza + new Vector3(ix * .45f, 0f, iz * .45f) * K;
            p.y = wysokoscAutobusu;
            if (BraxObozLiga.Wolne(ref p)) return true;
        }
        p = baza; return false;
    }

    // Wołane z NowyDzien() przed pobudką. False = zwykły poranek (bez filmu).
    bool RozpocznijPrzyjazd()
    {
        if (!ZnajdzAutobus()) return false;
        if (!LigaDnia.PrzejmijSceneDnia()) return false;
        Vector3 pt = Vector3.zero; bool punkt = false;
        // Zejście i chodnik sprawdzane, gdy autokar stoi z kolizją (lusterka są w jego bryle kolizji).
        bool zejscie = false;
        foreach (float odstep in new[] { .95f, 1.25f, 1.6f })
        {
            zejscieZAutobusu = progPodloga + kierunekWyjscia * odstep * K;
            wyjscieNaChodnik = progPodloga + kierunekWyjscia * (odstep + 1.3f) * K;
            zejscieZAutobusu.y = wyjscieNaChodnik.y = wysokoscAutobusu;
            if (BraxObozLiga.Wolne(ref zejscieZAutobusu) && BraxObozLiga.Wolne(ref wyjscieNaChodnik)) { zejscie = true; break; }
        }
        if (!zejscie)
        { LigaDnia.OddajSceneDnia(); Debug.LogWarning("OBOZ_PRZYJAZD brak zejścia z autokaru — dzień bez filmu"); return false; }
        // Trener wita przy drzwiach: krok za wyjściem, w stronę tyłu autokaru (zawodnicy idą do przodu, obok niego).
        bool przyDrzwiach = false;
        foreach (var o in new[] { new Vector2(-1.25f, .35f), new Vector2(-1.6f, .7f), new Vector2(-.9f, 1.2f), new Vector2(1.6f, 1.4f) })
        {
            miejscePrzyDrzwiach = wyjscieNaChodnik + Vector3.forward * o.x * K + kierunekWyjscia * o.y * K;
            if (BraxObozLiga.Wolne(ref miejscePrzyDrzwiach)) { przyDrzwiach = true; break; }
        }
        if (!przyDrzwiach) miejscePrzyDrzwiach = wyjscieNaChodnik + kierunekWyjscia * .8f * K;
        foreach (var kandydat in PunktyPrzywitania)
        {
            pt = kandydat * K; pt.y = transform.position.y;
            if (!PodlozeTrenera(ref pt)) continue;
            bool wszyscy = true;
            for (int i = 0; i < 10 && wszyscy; i++)
            {
                wszyscy = MiejscePrzywitania(i, kandydat, out var p);
                miejscaPrzywitania[i] = p;
            }
            if (wszyscy) { punkt = true; Debug.Log("OBOZ_PRZYJAZD przemówienie przy " + kandydat); break; }
        }
        if (!punkt)
        { LigaDnia.OddajSceneDnia(); Debug.LogWarning("OBOZ_PRZYJAZD brak miejsca przed trenerem — dzień bez filmu"); return false; }
        // Dopiero teraz autokar odjeżdża na początek trasy; w drodze bez kolizji (nikogo nie potrąca, nie blokuje).
        foreach (var c in kolizjeAutobusu) if (c) c.enabled = false;
        var srodekGrupy = Vector3.zero; for (int i = 0; i < 10; i++) srodekGrupy += miejscaPrzywitania[i]; srodekGrupy /= 10f;
        punktTrenera = pt; obrotTrenera = Quaternion.LookRotation(Vector3.ProjectOnPlane(srodekGrupy - pt, Vector3.up));
        for (int i = 0; i < 10; i++)
        {
            obrotyPrzywitania[i] = Quaternion.LookRotation(Vector3.ProjectOnPlane(pt - miejscaPrzywitania[i], Vector3.up));
            etapWysiadania[i] = 0; torbaOdlozona[i] = false; drogaDoSzeregu[i] = null; punktDrogiDoSzeregu[i] = 0;
            ZalozTorbe(i);
        }
        mowaPrzyjazdu.Clear(); kwestiaPrzyjazdu = 0; kwestiaPrzyjazduDo = 0f; przywitanych = 0;
        mowaPrzyjazdu.AddRange(BraxObozKwestie.PrzyjazdPowitanie);
        for (int d = 0; d < 5; d++)
        {
            // Kwestia z imionami tylko wtedy, gdy para w domku zgadza się ze składem (zapis po migracji).
            string tekst = d < BraxObozKwestie.PrzyjazdDomki.Length ? BraxObozKwestie.PrzyjazdDomki[d] : null;
            if (tekst != null && tekst.Contains(BraxLigaTabela.Imiona[d * 2] + " I " + BraxLigaTabela.Imiona[d * 2 + 1]))
                mowaPrzyjazdu.Add(tekst);
        }
        mowaPrzyjazdu.Add(BraxObozKwestie.PrzyjazdRozejscie[UnityEngine.Random.Range(0, BraxObozKwestie.PrzyjazdRozejscie.Length)]);
        poraDnia.Ustaw(8f, 0f);
        czasFilmuPrzyjazdu = 0f; autobusJedzie = true; ostatniDystans = 0f; predkoscAutokaru = 0f;
        ciecieDomkow = wDomkuBezDrogi = false; poZaciemnieniu = null; rozjasnij = false; zaciemnienie = 0f;
        trenerObchodzi = 0; kierowcaEtap = 0; pomachal = false;
        // Trener czeka w zatoce, przy miejscu, w którym staną drzwi; kierowca siedzi za kierownicą.
        transform.SetPositionAndRotation(miejscePrzyDrzwiach, Quaternion.LookRotation(Vector3.back));
        Graj("Idle", true);
        kierowca = FindFirstObjectByType<BraxObozKierowca>();
        if (kierowca && maFotel) kierowca.Prowadz(autobus, biodraKierowcy, Quaternion.Inverse(autobusObrot));
        // Z drzwi przed szereg trener obchodzi grupę od wschodu (nie przez szeregi, z dala od latarni x = 28).
        obejscieA = pt + new Vector3(4.2f, 0f, -4f) * K; obejscieB = pt + new Vector3(3.6f, 0f, -.6f) * K;
        if (!PodlozeTrenera(ref obejscieA) || !PodlozeTrenera(ref obejscieB)) trenerObchodzi = 2;
        UstawAutokar(0f);
        WAutokarze(0f);
        Etap(Scena.Przyjazd);
        Dzwieki();
        if (silnik) { silnik.pitch = .9f; silnik.volume = .55f; silnik.Play(); }
        if (radioAutokaru && kierowca && kierowca.radio)
        {
            radioAutokaru.clip = kierowca.radio; radioAutokaru.volume = .5f;
            radioAutokaru.time = UnityEngine.Random.Range(0f, Mathf.Max(0f, kierowca.radio.length - 60f)); radioAutokaru.Play();
        }
        Debug.Log("OBOZ_PRZYJAZD start autokar=BX10006 kierowca=" + (kierowca && maFotel ? "za kierownicą" : "brak") +
            " radio=" + (radioAutokaru && radioAutokaru.isPlaying) + " zawodnicy=10 kwestie=" + mowaPrzyjazdu.Count);
        return true;
    }

    // Pasażerowie jadą razem z autokarem: stoją w przejściu, z torbą w ręce.
    void WAutokarze(float dt)
    {
        if (!autobus) return;
        for (int i = 0; i < 10; i++)
        {
            if (etapWysiadania[i] != 0) continue;
            LigaDnia.UstawDoBiegu(i, autobus.TransformPoint(wAutokarze[i]), autobus.rotation * obrotWAutokarze[i]);
            LigaDnia.RuchSceny(i)?.Spoczynek(dt);
        }
    }

    // ---------------- cięcie przez czerń i bezpieczne zakończenie ----------------
    void Ciemno(Action po)
    {
        if (poZaciemnieniu != null) return;
        poZaciemnieniu = po; rozjasnij = false;
    }
    void Zaciemnienie(float dt)
    {
        if (poZaciemnieniu != null)
        {
            zaciemnienie = Mathf.MoveTowards(zaciemnienie, 1f, dt / .45f);
            if (zaciemnienie >= 1f) { var a = poZaciemnieniu; poZaciemnieniu = null; rozjasnij = true; a(); }
        }
        else if (rozjasnij)
        {
            zaciemnienie = Mathf.MoveTowards(zaciemnienie, 0f, dt / .6f);
            if (zaciemnienie <= 0f) rozjasnij = false;
        }
    }

    // Zamiast napisu „PRZERWANO ETAP”: cięcie, wszyscy przy swoich łóżkach z torbami, dzień idzie dalej od zbiórki.
    void SkrotPrzyjazdu(string powod)
    {
        if (poZaciemnieniu != null) return;
        Debug.LogWarning("OBOZ_PRZYJAZD przerwany: " + powod + " — cięcie do zbiórki");
        PlayerPrefs.SetInt(KluczPrzyjazdu, 1); PlayerPrefs.Save();
        Ciemno(() =>
        {
            ZaparkujAutokar();
            if (kierowca) kierowca.Stan();
            if (lozkaDnia == null || lozkaDnia.Length != 10) { OddajPoBledzie(); return; }
            for (int i = 0; i < 10; i++) PrzyLozkuStojac(i);
            for (int i = 0; i < 10; i++) ZostawTorbePrzyLozku(i);
            NaZbiorkeSam();
        });
    }
    void PrzyLozkuStojac(int i)
    {
        var l = lozkaDnia[i]; if (!l || !l.miejsce) return;
        var p = l.wyjscie ? l.wyjscie.position : l.miejsce.transform.position;
        var twarz = Vector3.ProjectOnPlane((l.przejscie ? l.przejscie.position : p + Vector3.forward) - p, Vector3.up);
        LigaDnia.UstawDoBiegu(i, p, twarz.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(twarz) : l.miejsce.transform.rotation);
        LigaDnia.RuchSceny(i)?.PrzywrocSpoczynek();
    }

    // Dzień 1 po przyjeździe (wczytanie gry, przerwany film): nie ma budzika o 5:00 — wszyscy wychodzą z domków na zbiórkę.
    bool WznowPoPrzyjezdzie()
    {
        if (BraxObozPlan.Dzien != 1 || !Przyjechali || lozkaDnia == null || lozkaDnia.Length != 10) return false;
        if (!LigaDnia.PrzejmijSceneDnia()) return false;
        for (int i = 0; i < 10; i++) PrzyLozkuStojac(i);
        for (int i = 0; i < 10; i++) ZostawTorbePrzyLozku(i);
        poraDnia.Ustaw(8.5f, 0f);
        NaZbiorkeSam();
        Debug.Log("OBOZ_PRZYJAZD dzień 1 po przyjeździe: gracz w domku, reszta na zbiórce, bez budzika");
        return true;
    }

    // Koniec filmu (właściciel 19.12: „tam, gdzie odłożą torby … film się urywa i wtedy muszę sam już iść. Sterowanie
    // jest na zbiórkę”): gracz stoi przy swoim łóżku i dostaje sterowanie; pozostali już czekają w szeregu przed
    // trenerem; odprawa zaczyna się, gdy gracz do nich dojdzie (CzekajNaGracza).
    bool czekaNaGracza; float gwizdekPo, wolanieOd; int wolan;
    public bool CzekaNaGraczaPrzyZbiorce => czekaNaGracza;
    // Po filmie gracz ma sterowanie i nikt go nie prowadzi, więc ekran mówi, dokąd iść: pasek u góry i znacznik nad trenerem z odległością.
    void ZnacznikZbiorki()
    {
        if (!czekaNaGracza || !gracz || !gracz.view || Event.current.type != EventType.Repaint) return;
        var b = BraxGui.BezpiecznyProstokat(); float s = Mathf.Min(Screen.width, Screen.height), rozmiar = s * .036f;
        var styl = BraxGui.Styl(Mathf.RoundToInt(rozmiar), true, TextAnchor.MiddleCenter);
        const string napis = "ZBIÓRKA · IDŹ DO TRENERA";
        float w = BraxGui.Szerokosc(napis, styl) + s * .07f; var pasek = new Rect(b.center.x - w * .5f, b.yMin + s * .03f, w, s * .075f);
        BraxGui.Pigulka(pasek, BraxGui.SzkloMocne); BraxGui.Napis(pasek, napis, styl, BraxGui.Biel);
        var e = gracz.view.WorldToScreenPoint(transform.position + Vector3.up * (2.25f * K)); bool przod = e.z > 0f;
        float x = Mathf.Clamp(przod ? e.x : Screen.width - e.x, b.xMin + s * .12f, b.xMax - s * .12f);
        float y = przod ? Mathf.Clamp(Screen.height - e.y, b.yMin + s * .19f, b.yMax - s * .36f) : b.yMax - s * .36f;
        BraxGui.Kolo(new Vector2(x, y), s * .017f, BraxIkony.Kolo, BraxGui.Akcent);
        float metry = Vector3.ProjectOnPlane(transform.position - gracz.transform.position, Vector3.up).magnitude / K;
        BraxGui.Napis(new Rect(x - s * .15f, y + s * .018f, s * .30f, s * .05f), "TRENER · " + Mathf.RoundToInt(metry) + " M", BraxGui.Styl(Mathf.RoundToInt(s * .028f), true, TextAnchor.MiddleCenter), BraxGui.Akcent);
    }
    void NaZbiorkeSam()
    {
        transform.SetPositionAndRotation(domTrenera, domObrot); Graj("Idle", true);
        int ja = BraxObozPlan.Liga.zawodnik;
        if (LigaDnia.MiejscaPrzedTrenerem(transform, out var p, out var q))
            for (int i = 0; i < 10; i++) if (i != ja) { LigaDnia.UstawDoBiegu(i, p[i], q[i]); LigaDnia.RuchSceny(i)?.PrzywrocSpoczynek(); }
        PlayerPrefs.SetInt(KluczPrzyjazdu, 1); PlayerPrefs.Save();
        if (kierowca) kierowca.Zwolnij();
        LigaDnia.OddajSceneDnia();
        czekaNaGracza = true; gwizdekPo = Time.time + 12f; wolanieOd = Time.time; wolan = 0;
        Etap(Scena.Swobodnie);
        Debug.Log("OBOZ_PRZYJAZD koniec filmu: sterowanie u gracza przy łóżku, reszta na zbiórce");
    }
    void CzekajNaGracza(float dt)
    {
        var tr = transform.position; var g = gracz.transform.position;
        float dystans = Vector3.ProjectOnPlane(g - tr, Vector3.up).magnitude / K;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, domObrot, 120f * dt);
        if (grany != "Idle" && Time.time >= klipDo) Graj("Idle", true);
        if (dystans < 6.5f && LigaDnia.PrzejmijSceneDnia())
        {
            if (LigaDnia.MiejscaPrzedTrenerem(transform, out var p, out var q) && LigaDnia.RozpocznijDojscie(p, q))
            {
                czekaNaGracza = false; pozaDomkiem = true; Etap(Scena.DoZbiorki);
                Debug.Log("OBOZ_PRZYJAZD gracz doszedł na zbiórkę — odprawa");
                return;
            }
            LigaDnia.OddajSceneDnia();
        }
        // Gdy gracz nie idzie: gwizdek co 14 s (słychać w całym obozie), z bliska trener woła.
        if (Time.time >= gwizdekPo && dystans > 9f)
        {
            gwizdekPo = Time.time + 14f; Gwizdek();
            if (dystans < 40f && wolan < 3 && Time.time - wolanieOd > 10f)
            {
                wolanieOd = Time.time; wolan++;
                float s = BraxObozGlosy.Mow("TRENER", "HEJ, MISTRZOWIE! DO MNIE, ROBOTA CZEKA!", glosTrenera);
                if (twarz && s > 0f) twarz.Mow(s);
                if (s > 0f) Graj("Shout", false);
            }
        }
    }

    // Sprzątanie z ZwolnijDzien(): autokar na postój, trener wstaje, torby zostają przy łóżkach (nic nie znika).
    void ZwolnijPrzyjazd()
    {
        if (autobusJedzie) ZaparkujAutokar();
        if (kierowca && !kierowca.PrzyAutokarze) kierowca.Stan();
        if (silnik && silnik.isPlaying) silnik.Stop();
        if (radioAutokaru && radioAutokaru.isPlaying) radioAutokaru.Stop();
        for (int i = 0; i < torbyPrzyjazdu.Length; i++)
            if (torbyPrzyjazdu[i] && !torbaOdlozona[i])
            {
                if (lozkaDnia != null && i < lozkaDnia.Length && lozkaDnia[i]) ZostawTorbePrzyLozku(i);
                else { Destroy(torbyPrzyjazdu[i]); torbyPrzyjazdu[i] = null; }
            }
        poZaciemnieniu = null;
    }

    // ---------------- przebieg filmu ----------------
    // Zwraca true, gdy etap przyjazdu przejął tę klatkę.
    bool KrokPrzyjazdu(float dt)
    {
        Zaciemnienie(dt);
        Otoczenie();
        if (czekaNaGracza)
        {
            if (scenaDnia == Scena.Swobodnie && gracz) { CzekajNaGracza(dt); return true; }
            czekaNaGracza = false;
        }
        switch (scenaDnia)
        {
            case Scena.Przyjazd:
            {
                czasFilmuPrzyjazdu += dt;
                float t = czasFilmuPrzyjazdu;
                UstawAutokar(t);
                WAutokarze(dt);
                DzwiekJazdy(t);
                PrzylozTorby();
                TrenerCzeka(t, dt);
                if (t >= WstajeOd && KrokKierowcy(t))
                {
                    foreach (var c in kolizjeAutobusu) if (c) c.enabled = false;   // zawodnicy jeszcze w środku
                    Etap(Scena.Wysiadanie);
                }
                return true;
            }
            case Scena.Wysiadanie:
                WAutokarze(dt);
                PrzywitajPrzyDrzwiach();
                if (!KrokWysiadania(dt)) return true;
                foreach (var c in kolizjeAutobusu) if (c) c.enabled = true;
                Etap(Scena.Powitanie);
                return true;
            case Scena.Powitanie:
            {
                LigaDnia.SpoczynekGrupy(dt); PrzylozTorby();
                if (autobusJedzie)
                {
                    // Drzwi zamykają się za ostatnim zawodnikiem, potem autokar stoi dokładnie jak przed filmem.
                    float zamk = 1f - Gladko(czasSceny / DrzwiCzas);
                    drzwiA.localRotation = drzwiAZamkniete * Quaternion.Euler(0f, -88f * zamk, 0f);
                    drzwiB.localRotation = drzwiBZamkniete * Quaternion.Euler(0f, 88f * zamk, 0f);
                    if (czasSceny < dt * 1.5f) Efekt(klipDrzwi, .8f);
                    if (czasSceny >= DrzwiCzas) ZaparkujAutokar();
                }
                // Trener przechodzi spod drzwi przed szereg (obchodząc grupę) i dopiero wtedy mówi.
                if (trenerObchodzi == 0) { if (IdzTrenerDo(obejscieA, dt) || czasSceny > 12f) trenerObchodzi = 1; return true; }
                if (trenerObchodzi == 1) { if (IdzTrenerDo(obejscieB, dt) || czasSceny > 20f) trenerObchodzi = 2; return true; }
                if (!IdzTrenerDo(punktTrenera, dt))
                {
                    if (czasSceny > 30f) { transform.SetPositionAndRotation(punktTrenera, obrotTrenera); Graj("Idle", true); }
                    return true;
                }
                transform.rotation = Quaternion.RotateTowards(transform.rotation, obrotTrenera, 220f * dt);
                if (Quaternion.Angle(transform.rotation, obrotTrenera) > 3f && czasSceny < 30f) return true;
                if (Time.time < kwestiaPrzyjazduDo) { if (czasSceny > 95f) SkrotPrzyjazdu("powitanie za długie"); return true; }
                if (kwestiaPrzyjazdu < mowaPrzyjazdu.Count)
                {
                    string tekst = mowaPrzyjazdu[kwestiaPrzyjazdu++];
                    float s = BraxObozGlosy.Mow("TRENER", tekst, glosTrenera);
                    if (twarz) twarz.Mow(s > 0f ? s : 1.8f);
                    bool domek = tekst.StartsWith("DOMEK", StringComparison.Ordinal);
                    Graj(domek ? (kwestiaPrzyjazdu % 2 == 0 ? "Point" : "Point2") : (kwestiaPrzyjazdu % 2 == 0 ? "Talk" : "Talk2"), false);
                    kwestiaPrzyjazduDo = Time.time + (s > 0f ? s : 2.2f) + (domek ? .35f : .55f);
                    Debug.Log("OBOZ_PRZYJAZD kwestia " + kwestiaPrzyjazdu + "/" + mowaPrzyjazdu.Count + " nagranie=" + (s > 0f));
                    return true;
                }
                // Torby do domków: zwykła droga do łóżek, jak wieczorem.
                if (!DrogaDoDomkow()) { SkrotPrzyjazdu("brak drogi do domków"); return true; }
                Graj("Idle", true);
                Etap(Scena.DoDomkowZTorbami);
                czasPoCieciu = 0f;
                return true;
            }
            case Scena.DoDomkowZTorbami:
            {
                bool wDomkach = LigaDnia.KrokDojscia(dt);
                if (!ciecieDomkow) IdzTrenerDo(domTrenera, dt);
                PrzylozTorby();
                if (ciecieDomkow) czasPoCieciu += dt;
                // Film: kilka chwil marszu przez obóz, cięcie, para przed swoim domkiem. Zastój przed cięciem (review
                // 50525238239: grupa zablokowana przy zatoce) też kończy się tym cięciem, a nie skokiem do łóżek.
                if (!ciecieDomkow && (czasSceny >= CiecieDomkowPo || LigaDnia.ZastojDnia) && poZaciemnieniu == null && !wDomkach)
                {
                    if (LigaDnia.ZastojDnia) Debug.LogWarning("OBOZ_PRZYJAZD zastój w marszu — cięcie przed domki");
                    Ciemno(PrzeniesPodDomki);
                    return true;
                }
                if ((LigaDnia.ZastojDnia || czasPoCieciu > LimitDomkow || czasSceny > LimitDomkow + 60f) && poZaciemnieniu == null)
                {
                    Debug.LogWarning("OBOZ_PRZYJAZD droga do domków nie doszła (" + (LigaDnia.ZastojDnia ? "zastój" : "czas") + ") — cięcie do łóżek");
                    Ciemno(() => { for (int i = 0; i < 10; i++) { PrzyLozkuStojac(i); ZostawTorbePrzyLozku(i); } wDomkuBezDrogi = true;
                        PlayerPrefs.SetInt(KluczPrzyjazdu, 1); PlayerPrefs.Save(); transform.SetPositionAndRotation(domTrenera, domObrot);
                        Graj("Idle", true); Etap(Scena.WDomkuPoPrzyjezdzie); });
                    return true;
                }
                if (wDomkach) { PlayerPrefs.SetInt(KluczPrzyjazdu, 1); PlayerPrefs.Save(); Etap(Scena.WDomkuPoPrzyjezdzie); }
                return true;
            }
            case Scena.WDomkuPoPrzyjezdzie:
            {
                // Chwila na łóżku, trener czeka na placu zbiórki, potem zwykłe wyjście na zbiórkę.
                if (ciecieDomkow || wDomkuBezDrogi) { if (czasSceny < dt * 1.5f) { transform.SetPositionAndRotation(domTrenera, domObrot); Graj("Idle", true); } }
                bool trenerNaMiejscu = IdzTrenerDo(domTrenera, dt);
                if (trenerNaMiejscu) transform.rotation = Quaternion.RotateTowards(transform.rotation, domObrot, 240f * dt);
                PrzylozTorby();
                if (!wDomkuBezDrogi)
                {
                    if (czasSceny < 2.2f) LigaDnia.KrokDojscia(dt);
                    else
                    {
                        // Wstają z łóżek (siad .55 → stanie), dopiero potem wychodzą — bez przeskoku z siadu do chodu.
                        float siad = .55f * (1f - Gladko((czasSceny - 2.2f) / 1.3f));
                        for (int i = 0; i < 10; i++)
                            if (lozkaDnia[i] && lozkaDnia[i].miejsce) LigaDnia.RuchSceny(i)?.PozaOdpoczynku(lozkaDnia[i].miejsce, siad, dt);
                    }
                    if (czasSceny < 3.6f) return true;
                }
                else { LigaDnia.SpoczynekGrupy(dt); if (czasSceny < 1.2f) return true; }
                if (!trenerNaMiejscu || Quaternion.Angle(transform.rotation, domObrot) > 2f)
                {
                    if (czasSceny < 30f) return true;
                    transform.SetPositionAndRotation(domTrenera, domObrot); Graj("Idle", true);
                }
                // Torby pod łóżkami — koniec filmu: czerń, gracz w swoim domku dostaje sterowanie, reszta czeka na zbiórce.
                if (poZaciemnieniu == null)
                {
                    for (int i = 0; i < 10; i++) if (!torbaOdlozona[i]) ZostawTorbePrzyLozku(i);
                    Debug.Log("OBOZ_PRZYJAZD koniec filmu, torby w domkach");
                    Ciemno(() => { if (lozkaDnia != null) PrzyLozkuStojac(BraxObozPlan.Liga.zawodnik); NaZbiorkeSam(); });
                }
                return true;
            }
        }
        return false;
    }

    // Cięcie w marszu do domków: każda para staje kilka metrów przed swoimi drzwiami i wchodzi sama.
    void PrzeniesPodDomki()
    {
        ciecieDomkow = true; czasPoCieciu = 0f; kadrDnia.Reset();
        transform.SetPositionAndRotation(domTrenera, domObrot); Graj("Idle", true);
        for (int i = 0; i < 10; i++)
        {
            var b = lozkaDnia[i]; if (!b || !b.drzwi || !b.prog) continue;
            var na = Vector3.ProjectOnPlane(b.drzwi.position - b.prog.position, Vector3.up);
            na = na.sqrMagnitude > 1e-4f ? na.normalized : Vector3.forward;
            var bok = Vector3.Cross(Vector3.up, na);
            bool ok = false; Vector3 p = b.drzwi.position;
            // Review 50571813238: pary stawały 2,2 i 3,3 m od drzwi jedna za drugą — przy domkach naprzeciw siebie (5,3 m)
            // obie pary lądowały na środku ścieżki, przeplecione, i blokowały się w drodze do drzwi. Teraz para stoi
            // obok siebie tuż przed swoimi drzwiami (1,3 m), bliżej własnego domku niż domku naprzeciwko.
            float bokPary = (b.numer == 0 ? -.55f : .55f);
            foreach (var o in new[] { new Vector2(1.3f, bokPary), new Vector2(1.6f, bokPary * 1.3f), new Vector2(1.9f, bokPary),
                                      new Vector2(1.3f + 1.0f * b.numer, 0f) })
            {
                p = b.drzwi.position + na * o.x * K + bok * o.y * K;
                if (BraxObozLiga.Wolne(ref p)) { ok = true; break; }
            }
            if (!ok) p = b.drzwi.position + na * 1.4f * K + bok * bokPary * K;
            LigaDnia.UstawDoBiegu(i, p, Quaternion.LookRotation(-na));
        }
        if (!DrogaDoDomkow()) { Debug.LogWarning("OBOZ_PRZYJAZD po cięciu brak drogi do domków"); czasPoCieciu = LimitDomkow + 1f; }
        Debug.Log("OBOZ_PRZYJAZD cięcie: pary przed domkami");
    }

    // ---------------- kierowca, trener przy zatoce, meldunek ----------------
    int trenerObchodzi, kierowcaEtap;
    float kierowcaDo;
    bool pomachal;
    Vector3 punktTrenera, obejscieA, obejscieB; Quaternion obrotTrenera;
    BraxObozKierowca kierowca;
    AudioSource radioAutokaru;

    // Trener czeka w zatoce przy drzwiach: patrzy na nadjeżdżający autokar, macha, gdy staje.
    void TrenerCzeka(float t, float dt)
    {
        var cel = t < JazdaDo ? SrodekAutokaru() : progPodloga;
        if (kierowcaEtap >= 2 && kierowcaEtap <= 4 && kierowca) cel = kierowca.transform.position;
        var d = Vector3.ProjectOnPlane(cel - transform.position, Vector3.up);
        if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 160f * dt);
        if (!pomachal && t >= JazdaDo - 1.2f) { pomachal = true; Graj("Wave", false); }
    }

    // Kierowca wstaje, idzie przejściem do drzwi, woła do zawodników, schodzi, melduje trenerowi, trener dziękuje.
    // True = zawodnicy mogą wysiadać (także bez kierowcy w scenie albo po 25 s, żeby film nigdy nie stanął).
    bool KrokKierowcy(float t)
    {
        if (!kierowca || !maFotel) return true;
        switch (kierowcaEtap)
        {
            case 0:
                kierowca.Wysiadz(new[] { autobus.TransformPoint(wstanieKierowcy), drzwiWewnatrz, progPodloga, zejscieZAutobusu, kierowca.miejsce });
                kierowcaEtap = 1; return false;
            case 1:
                if (kierowca.PunktDrogi >= 2) { kierowca.Powiedz(0); kierowcaEtap = 2; }
                break;
            case 2:
                if (kierowca.PrzyAutokarze && !kierowca.Mowi)
                {
                    var doTrenera = Vector3.ProjectOnPlane(transform.position - kierowca.transform.position, Vector3.up);
                    if (doTrenera.sqrMagnitude > 1e-4f) kierowca.transform.rotation = Quaternion.LookRotation(doTrenera);
                    kierowca.Powiedz(1); kierowcaEtap = 3;
                }
                break;
            case 3:
                if (!kierowca.Mowi)
                {
                    string tekst = BraxObozKwestie.PrzyjazdKierowca[UnityEngine.Random.Range(0, BraxObozKwestie.PrzyjazdKierowca.Length)];
                    float s = BraxObozGlosy.Mow("TRENER", tekst, glosTrenera);
                    if (twarz) twarz.Mow(s > 0f ? s : 1.8f);
                    Graj("Talk", false);
                    kierowcaDo = Time.time + (s > 0f ? s : 2.2f) + .3f; kierowcaEtap = 4;
                    Debug.Log("OBOZ_PRZYJAZD kierowca zameldował, trener: " + tekst + " nagranie=" + (s > 0f));
                }
                break;
            case 4:
                if (Time.time >= kierowcaDo) { kierowca.Zwolnij(); kierowcaEtap = 5; return true; }
                break;
            default: return true;
        }
        return t > WstajeOd + 25f;
    }

    void PrzywitajPrzyDrzwiach()
    {
        // Machnięcie / gest do każdego wysiadającego, twarzą do drzwi.
        int wysiedli = 0; for (int i = 0; i < 10; i++) if (etapWysiadania[i] >= 4) wysiedli++;
        var doDrzwi = Vector3.ProjectOnPlane(progPodloga - transform.position, Vector3.up);
        if (doDrzwi.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(doDrzwi), 200f * Time.deltaTime);
        if (wysiedli > przywitanych)
        {
            przywitanych = wysiedli;
            if (grany == "Idle" || Time.time >= klipDo) Graj(przywitanych % 3 == 1 ? "Wave" : przywitanych % 3 == 2 ? "Talk" : "Wave2", false);
        }
    }

    bool KrokWysiadania(float dt)
    {
        float t = czasSceny;
        bool wszyscy = true;
        for (int i = 0; i < 10; i++)
        {
            var ruch = LigaDnia.RuchSceny(i);
            var aktor = LigaDnia.Aktor(i);
            if (!aktor || ruch == null) { SkrotPrzyjazdu("brak aktora " + BraxLigaTabela.Imiona[i]); return false; }
            if (etapWysiadania[i] == 0)
            {
                wszyscy = false;
                if (t < .3f + i * OdstepWysiadania) continue;   // stoi dalej w autokarze (WAutokarze)
                etapWysiadania[i] = 1;
            }
            if (etapWysiadania[i] >= 6) { ruch.Spoczynek(dt); continue; }
            wszyscy = false;
            // Przejście do drzwi → próg → stopień → chodnik → miejsce w szeregu.
            Vector3 cel; Vector3 skad;
            switch (etapWysiadania[i])
            {
                case 1: cel = drzwiWewnatrz; skad = autobus.TransformPoint(wAutokarze[i]); break;
                case 2: cel = progPodloga; skad = drzwiWewnatrz; break;
                case 3: cel = zejscieZAutobusu; skad = progPodloga; break;
                case 4: cel = wyjscieNaChodnik; skad = zejscieZAutobusu; break;
                default:
                    // Z chodnika do szeregu po siatce nawigacji (omija słupki, tablicę PRZYJAZDY i latarnie).
                    if (drogaDoSzeregu[i] == null) DrogaDoSzeregu(i);
                    var dr = drogaDoSzeregu[i];
                    while (punktDrogiDoSzeregu[i] < dr.Length - 1 &&
                        Vector3.ProjectOnPlane(dr[punktDrogiDoSzeregu[i]] - aktor.position, Vector3.up).magnitude <= .25f * K) punktDrogiDoSzeregu[i]++;
                    cel = dr[punktDrogiDoSzeregu[i]];
                    skad = punktDrogiDoSzeregu[i] > 0 ? dr[punktDrogiDoSzeregu[i] - 1] : wyjscieNaChodnik;
                    break;
            }
            var d = Vector3.ProjectOnPlane(cel - aktor.position, Vector3.up);
            float krok = Mathf.Clamp(ruch.ChodMs, .85f, 1.5f) * K * dt;
            if (d.magnitude <= krok + .02f * K)
            {
                var p = cel;
                if (etapWysiadania[i] < 5) { LigaDnia.UstawDoBiegu(i, p, aktor.rotation); etapWysiadania[i]++; ruch.Ruch(krok / (K * Mathf.Max(dt, 1e-4f)), dt); }
                else
                {
                    var q = Quaternion.RotateTowards(aktor.rotation, obrotyPrzywitania[i], 220f * dt);
                    LigaDnia.UstawDoBiegu(i, p, q); ruch.Spoczynek(dt);
                    if (Quaternion.Angle(q, obrotyPrzywitania[i]) < 2f) etapWysiadania[i] = 6;
                }
                continue;
            }
            var nast = aktor.position + d.normalized * krok;
            if (etapWysiadania[i] <= 3)
            {
                // W autokarze i na stopniu: wysokość podłogi i zejście, bez promienia (autokar nie ma kolizji podłogi).
                float u = Mathf.Clamp01(1f - Vector3.ProjectOnPlane(cel - nast, Vector3.up).magnitude /
                    Mathf.Max(.01f * K, Vector3.ProjectOnPlane(cel - skad, Vector3.up).magnitude));
                nast.y = Mathf.Lerp(skad.y, cel.y, etapWysiadania[i] == 3 ? Gladko(u) : u);
            }
            else if (Physics.Raycast(nast + Vector3.up * .7f * K, Vector3.down, out var h, 1.4f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) nast.y = h.point.y;
            LigaDnia.UstawDoBiegu(i, nast, Quaternion.RotateTowards(aktor.rotation, Quaternion.LookRotation(d), 300f * dt));
            ruch.Ruch(krok / (K * Mathf.Max(dt, 1e-4f)), dt);
        }
        PrzylozTorby();
        if (t > 10f * OdstepWysiadania + 45f) { SkrotPrzyjazdu("wysiadanie za długie"); return false; }
        return wszyscy;
    }

    readonly Vector3[][] drogaDoSzeregu = new Vector3[BraxLigaTabela.Limit][];
    readonly int[] punktDrogiDoSzeregu = new int[BraxLigaTabela.Limit];
    NavMeshPath sciezkaWysiadania;
    void DrogaDoSzeregu(int i)
    {
        var cel = miejscaPrzywitania[i];
        if (sciezkaWysiadania == null) sciezkaWysiadania = new NavMeshPath();
        if (NavMesh.SamplePosition(wyjscieNaChodnik, out var a, .7f * K, NavMesh.AllAreas) &&
            NavMesh.SamplePosition(cel, out var b, .7f * K, NavMesh.AllAreas) &&
            NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, sciezkaWysiadania) &&
            sciezkaWysiadania.status == NavMeshPathStatus.PathComplete && sciezkaWysiadania.corners.Length >= 2)
        {
            var c = sciezkaWysiadania.corners;
            var droga = new Vector3[c.Length];
            for (int k = 1; k < c.Length - 1; k++) droga[k - 1] = c[k];
            droga[c.Length - 2] = cel;
            Array.Resize(ref droga, c.Length - 1);
            drogaDoSzeregu[i] = droga;
        }
        else drogaDoSzeregu[i] = new[] { cel };
        punktDrogiDoSzeregu[i] = 0;
    }

    // ---------------- torby ----------------
    // Miękka torba sportowa 50 × 25 × 25 cm (czarna, czerwone denka, dwa uchwyty). W drodze w prawej ręce,
    // w domku pod łóżkiem od strony przejścia — zostaje tam do końca obozu.
    void ZalozTorbe(int i)
    {
        if (torbyPrzyjazdu[i]) { torbaOdlozona[i] = false; return; }
        if (materialyTorby == null)
        {
            // Shader z materiału, który na pewno jest w APK (nieprzezroczysty materiał autokaru), bez tekstur i bez emisji.
            Material wzor = null;
            var bus = autobus ? autobus : GameObject.Find(AutobusNazwa)?.transform;
            if (bus)
                foreach (var r in bus.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials) if (m && m.shader && m.renderQueue < 2450) { wzor = m; break; }
                    if (wzor) break;
                }
            var sh = Shader.Find("Standard");
            if (!sh && !wzor) return;
            materialyTorby = new[] { Plotno(sh, wzor, "Torba · płótno", new Color(.055f, .063f, .071f), .16f),
                                     Plotno(sh, wzor, "Torba · lamówka", new Color(.25f, .023f, .035f), .27f) };
        }
        var torba = new GameObject("Torba przyjazdu · " + BraxLigaTabela.Imiona[i]);
        var mf = torba.AddComponent<MeshFilter>(); mf.sharedMesh = SiatkaTorby();
        var mr = torba.AddComponent<MeshRenderer>(); mr.sharedMaterials = materialyTorby;
        torba.transform.localScale = Vector3.one * K;
        torbyPrzyjazdu[i] = torba; torbaOdlozona[i] = false;
    }

    static Material Plotno(Shader sh, Material wzor, string nazwa, Color kolor, float polysk)
    {
        var m = sh ? new Material(sh) : new Material(wzor);
        m.name = nazwa;
        foreach (var p in new[] { "_Color", "_BaseColor", "baseColorFactor" }) if (m.HasProperty(p)) m.SetColor(p, kolor);
        foreach (var p in new[] { "_MainTex", "_BaseMap", "baseColorTexture", "_BumpMap", "normalTexture", "_EmissionMap",
                                  "emissiveTexture", "_MetallicGlossMap", "metallicRoughnessTexture", "_OcclusionMap", "occlusionTexture" })
            if (m.HasProperty(p)) m.SetTexture(p, null);
        foreach (var p in new[] { "_EmissionColor", "emissiveFactor" }) if (m.HasProperty(p)) m.SetColor(p, Color.black);
        m.DisableKeyword("_EMISSION");
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", polysk);
        if (m.HasProperty("roughnessFactor")) m.SetFloat("roughnessFactor", 1f - polysk);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (m.HasProperty("metallicFactor")) m.SetFloat("metallicFactor", 0f);
        return m;
    }

    static Mesh siatkaTorby;
    static float Potega(float v, float p) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), p);
    // Środek siatki = środek korpusu; uchwyty sięgają 9 cm nad korpus (punkt chwytu: y = +0,215 m).
    static Mesh SiatkaTorby()
    {
        if (siatkaTorby) return siatkaTorby;
        const int pierscienie = 14, boki = 28;
        var v = new List<Vector3>(); var tPlotno = new List<int>(); var tLamowka = new List<int>();
        // Korpus: zaokrąglony walec wzdłuż X (długość 50 cm), przekrój 25 × 25 cm.
        for (int j = 0; j <= pierscienie; j++)
        {
            float b = -Mathf.PI * .5f + Mathf.PI * j / pierscienie;
            for (int i = 0; i <= boki; i++)
            {
                float u = 2f * Mathf.PI * i / boki;
                float okragly = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(b)), .38f);
                v.Add(new Vector3(.25f * okragly * Potega(Mathf.Cos(u), .55f), .125f * Potega(Mathf.Sin(b), .6f),
                    .125f * okragly * Potega(Mathf.Sin(u), .7f)));
                if (j == pierscienie || i == boki) continue;
                int a = j * (boki + 1) + i, c = a + boki + 1;
                var lista = Mathf.Abs(Mathf.Cos(u)) > .965f ? tLamowka : tPlotno;
                lista.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
            }
        }
        // Dwa uchwyty (łuki z taśmy) nad korpusem, przy przedniej i tylnej krawędzi.
        foreach (float strona in new[] { -.045f, .045f })
        {
            int start = v.Count; const int luk = 10;
            for (int k = 0; k <= luk; k++)
            {
                float a = Mathf.PI * k / luk;
                var srodek = new Vector3(-.11f * Mathf.Cos(a), .118f + .095f * Mathf.Sin(a), strona);
                v.Add(srodek + new Vector3(0f, 0f, -.012f)); v.Add(srodek + new Vector3(0f, 0f, .012f));
                if (k == luk) continue;
                int p = start + k * 2;
                tLamowka.AddRange(new[] { p, p + 2, p + 1, p + 1, p + 2, p + 3, p, p + 1, p + 2, p + 1, p + 3, p + 2 });
            }
        }
        siatkaTorby = new Mesh { name = "Torba sportowa obozu" };
        siatkaTorby.SetVertices(v); siatkaTorby.subMeshCount = 2;
        siatkaTorby.SetTriangles(tPlotno, 0); siatkaTorby.SetTriangles(tLamowka, 1);
        siatkaTorby.RecalculateNormals(); siatkaTorby.RecalculateBounds();
        return siatkaTorby;
    }

    void PrzylozTorby()
    {
        for (int i = 0; i < 10; i++)
        {
            var torba = torbyPrzyjazdu[i];
            if (!torba || torbaOdlozona[i]) continue;
            var ruch = LigaDnia.RuchSceny(i); var aktor = LigaDnia.Aktor(i);
            if (ruch == null || !aktor) continue;
            if (LigaDnia.PrzyLozku(i) && lozkaDnia != null && lozkaDnia[i] && lozkaDnia[i].miejsce)
            { ZostawTorbePrzyLozku(i); continue; }
            var reka = ruch.Kosc("RightHand");
            var przod = Vector3.ProjectOnPlane(aktor.forward, Vector3.up).normalized;
            var prawo = Vector3.Cross(Vector3.up, przod);
            if (!reka)
            {
                var plecy = ruch.Kosc("Spine2") ? ruch.Kosc("Spine2") : ruch.Kosc("Spine");
                if (!plecy) continue;
                torba.transform.SetPositionAndRotation(plecy.position - przod * .24f * K, Quaternion.LookRotation(przod, Vector3.up));
                continue;
            }
            // Wisi w dłoni: uchwyty w dłoni, korpus pod nią, długą osią wzdłuż kierunku marszu, lekko od uda.
            var p = reka.position - Vector3.up * .215f * K + prawo * .05f * K;
            torba.transform.SetPositionAndRotation(p, Quaternion.LookRotation(-prawo, Vector3.up));   // oś długa (X) wzdłuż marszu
        }
    }

    // Pod łóżkiem od strony przejścia, od strony głowy — nie stoi na drodze przy wstawaniu i kładzeniu się.
    void ZostawTorbePrzyLozku(int i)
    {
        if (lozkaDnia == null || i >= lozkaDnia.Length || !lozkaDnia[i] || !lozkaDnia[i].miejsce) return;
        if (!torbyPrzyjazdu[i]) ZalozTorbe(i);
        var torba = torbyPrzyjazdu[i]; if (!torba) return;
        var l = lozkaDnia[i];
        var s = l.miejsce.transform;
        var nogi = Vector3.ProjectOnPlane(s.forward, Vector3.up).normalized;
        if (nogi.sqrMagnitude < .5f) nogi = Vector3.forward;
        var doPrzejscia = Vector3.ProjectOnPlane((l.wyjscie ? l.wyjscie.position : s.position + Vector3.Cross(Vector3.up, nogi)) - s.position, Vector3.up);
        doPrzejscia = doPrzejscia.sqrMagnitude > 1e-4f ? doPrzejscia.normalized : Vector3.Cross(Vector3.up, nogi);
        var p = s.position - nogi * .55f * K + doPrzejscia * .40f * K;
        // Podłoga domku = wysokość punktów, na których stoją zawodnicy (przejście / miejsce przy łóżku), nie rama łóżka.
        float podloga = l.przejscie ? l.przejscie.position.y : l.wyjscie ? l.wyjscie.position.y : p.y - .45f * K;
        torba.transform.SetPositionAndRotation(new Vector3(p.x, podloga + .125f * K, p.z), Quaternion.LookRotation(Vector3.Cross(nogi, Vector3.up), Vector3.up));   // wsunięta wzdłuż łóżka
        torbaOdlozona[i] = true;
    }

    // Po przyjeździe torby leżą w domkach cały obóz (także po ponownym wczytaniu gry); nowy obóz = nowy przyjazd.
    void TorbyWDomkach()
    {
        if (FilmPrzyjazdu || Time.time < sprawdzTorbyPo) return;
        sprawdzTorbyPo = Time.time + 2f;
        if (Przyjechali)
        {
            if (sprawdzonoTorby || lozkaDnia == null || lozkaDnia.Length != 10) return;
            for (int i = 0; i < 10; i++) if (!torbyPrzyjazdu[i] || !torbaOdlozona[i]) ZostawTorbePrzyLozku(i);
            sprawdzonoTorby = true;
        }
        else if (sprawdzonoTorby || torbyPrzyjazdu[0])
        {
            for (int i = 0; i < 10; i++) if (torbyPrzyjazdu[i]) { Destroy(torbyPrzyjazdu[i]); torbyPrzyjazdu[i] = null; torbaOdlozona[i] = false; }
            sprawdzonoTorby = false;
        }
    }

    // ---------------- kamera ----------------
    int ujecieKamery = -1; float katKorekty, wysKorekty, zaslonietyOd = -1f;
    Vector3 srodekGrupy, predkoscGrupy; bool grupaGotowa;
    static readonly RaycastHit[] trafieniaKamery = new RaycastHit[32];
    static readonly Collider[] kolizjeKamery = new Collider[24];

    Vector3 SrodekAutokaru() => autobus ? autobus.TransformPoint(srodekLokalnie) : srodekPostoju;

    Vector3 GrupaGladko(float dt)
    {
        var s = Vector3.zero; int n = 0;
        for (int i = 0; i < 10; i++) { var a = LigaDnia.Aktor(i); if (a) { s += a.position; n++; } }
        if (n == 0) return transform.position;
        s /= n;
        if (!grupaGotowa) { srodekGrupy = s; predkoscGrupy = Vector3.zero; grupaGotowa = true; }
        srodekGrupy = Vector3.SmoothDamp(srodekGrupy, s, ref predkoscGrupy, .65f, 40f * K, dt);
        return srodekGrupy;
    }

    void KameraPrzyjazdu()
    {
        var cam = gracz.view; if (!cam || !autobus) return;
        float dt = Mathf.Min(Time.deltaTime, .1f);
        int ujecie; Vector3 z, cel;   // metry obozu (przed K)
        var bus = SrodekAutokaru() / K;
        var drzwi = progPodloga / K; var wyj = kierunekWyjscia; var przod = Vector3.forward;
        if (scenaDnia == Scena.Przyjazd)
        {
            float t = czasFilmuPrzyjazdu;
            if (t < 5.5f) { ujecie = 0; float u = Gladko(t / 5.5f); z = Vector3.Lerp(new Vector3(-27f, 8.5f, -181f), new Vector3(-24f, 7.6f, -176f), u); cel = bus + new Vector3(0f, .4f, 3f); }
            else if (t < 10.5f) { ujecie = 1; float u = Gladko((t - 5.5f) / 5f); z = Vector3.Lerp(new Vector3(6.4f, 1.55f, -153f), new Vector3(6.1f, 1.5f, -151.5f), u); cel = bus + new Vector3(0f, .5f, 2f); }
            else if (t < 16.5f) { ujecie = 2; float u = Gladko((t - 10.5f) / 6f); z = Vector3.Lerp(new Vector3(-5.2f, 3.3f, -153f), new Vector3(-4.6f, 3f, -149.5f), u); cel = Vector3.Lerp(bus + new Vector3(0f, 1f, 2f), new Vector3(0f, 3.4f, -124f), .55f); }
            else if (t < 21.5f) { ujecie = 3; z = new Vector3(7f, 2.4f, -113f); cel = bus + new Vector3(0f, .9f, 1f); }
            else if (t < DrzwiOd) { ujecie = 4; float u = Gladko((t - 21.5f) / (DrzwiOd - 21.5f)); z = Vector3.Lerp(new Vector3(34f, 7.6f, -113f), new Vector3(34f, 6.8f, -104f), u); cel = bus + new Vector3(-1f, .8f, 0f); }
            else { ujecie = 5; z = drzwi + wyj * 3.1f + przod * 4.6f + Vector3.up * 3.5f; cel = drzwi + wyj * .7f + Vector3.up * 1.0f; }
        }
        else if (scenaDnia == Scena.Wysiadanie)
        {
            // Review 50525238239: ujęcie zza tablicy PRZYJAZDY (słup i tablica w kadrze) zastąpione szerokim kadrem
            // z otwartego placu: przód autokaru, drzwi, zawodnicy z torbami idą w stronę kamery i ustawiają się w szeregu.
            var szereg = SrodekSzeregu();
            if (czasSceny < 7f) { ujecie = 6; z = drzwi + wyj * 3.4f + przod * 5.2f + Vector3.up * 3.7f; cel = drzwi + wyj * 1.2f + Vector3.up * .9f; }
            else
            {
                ujecie = 7; float u = Gladko((czasSceny - 7f) / 16f);
                var dok = Vector3.ProjectOnPlane(drzwi - szereg, Vector3.up); dok = dok.sqrMagnitude > 1e-4f ? dok.normalized : Vector3.back;
                var bk = Vector3.Cross(Vector3.up, dok);
                z = szereg - dok * Mathf.Lerp(6.8f, 5.6f, u) + bk * Mathf.Lerp(4.6f, 4f, u) + Vector3.up * Mathf.Lerp(3.3f, 2.7f, u);   // od zachodu (otwarty plac)
                cel = Vector3.Lerp(drzwi, szereg, Mathf.Lerp(.45f, .8f, u)) + Vector3.up * 1.05f;
            }
        }
        else if (scenaDnia == Scena.Powitanie)
        {
            var tr = transform.position / K; var grupa = SrodekSzeregu();
            var os = Vector3.ProjectOnPlane(punktTrenera / K - grupa, Vector3.up); os = os.sqrMagnitude > 1e-4f ? os.normalized : Vector3.forward;
            var bok = Vector3.Cross(Vector3.up, os);
            string linia = kwestiaPrzyjazdu > 0 && kwestiaPrzyjazdu <= mowaPrzyjazdu.Count ? mowaPrzyjazdu[kwestiaPrzyjazdu - 1] : "";
            if (kwestiaPrzyjazdu == 0)
            {
                // Trener obchodzi grupę i staje przed nią: szeroko z boku, cała grupa i trener w kadrze.
                ujecie = 11; var srodek = (tr + grupa) * .5f;
                z = srodek - bok * 7.2f + os * 1.2f + Vector3.up * 2.6f; cel = srodek + Vector3.up * 1.1f;
            }
            else if (linia.StartsWith("DOMEK", StringComparison.Ordinal))
            {
                // Przydział domków: trener wskazuje, para słucha — profil z boku, trener i szereg razem.
                ujecie = 12; var srodek = Vector3.Lerp(tr, grupa, .45f);
                z = srodek - bok * 5.4f - os * .6f + Vector3.up * 1.9f; cel = srodek + Vector3.up * 1.25f;
            }
            else if (kwestiaPrzyjazdu % 2 == 1) { ujecie = 8; z = grupa - os * 3.4f + bok * 1.4f + Vector3.up * 2.0f; cel = tr + Vector3.up * 1.55f; }
            else { ujecie = 9; z = tr + os * 1.9f - bok * 1.6f + Vector3.up * 1.9f; cel = grupa + Vector3.up * 1.2f; }
        }
        else
        {
            // Marsz z torbami: kamera przed grupą, zawodnicy idą w jej stronę (tył: autokar i tablica PRZYJAZDY).
            ujecie = 10;
            var grupa = GrupaGladko(dt) / K;
            var domki = Vector3.zero; int n = 0;
            if (lozkaDnia != null) foreach (var b in lozkaDnia) if (b && b.drzwi) { domki += b.drzwi.position / K; n++; }
            var kier = n > 0 ? Vector3.ProjectOnPlane(domki / n - grupa, Vector3.up) : Vector3.forward;
            kier = kier.sqrMagnitude > 1e-4f ? kier.normalized : Vector3.forward;
            var bok = Vector3.Cross(Vector3.up, kier);
            if (!maKadrMarszu) { kadrMarszu = grupa + kier * 7.5f + bok * 2.8f + Vector3.up * 2.1f; maKadrMarszu = true; }
            z = kadrMarszu; cel = grupa + Vector3.up * 1.1f;
        }
        if (scenaDnia != Scena.DoDomkowZTorbami) maKadrMarszu = false;
        UstawKamere(cam, ujecie, z * K, cel * K, dt);
    }
    // Stały środek szeregu (metry obozu): kadry nie pływają, gdy zawodnicy jeszcze dochodzą.
    bool maKadrMarszu; Vector3 kadrMarszu;
    Vector3 SrodekSzeregu()
    {
        var s = Vector3.zero; for (int i = 0; i < 10; i++) s += miejscaPrzywitania[i];
        return s / 10f / K;
    }

    bool Pomijany(Collider c)
    {
        if (!c) return true;
        var t = c.transform;
        if (autobus && t.IsChildOf(autobus)) return true;
        if (t.IsChildOf(transform)) return true;
        for (int i = 0; i < 10; i++) { var a = LigaDnia.Aktor(i); if (a && t.IsChildOf(a)) return true; var m = LigaDnia.ModelZawodnika(i); if (m && t.IsChildOf(m)) return true; }
        if (gracz && t.IsChildOf(gracz.transform)) return true;
        return false;
    }
    bool Zaslania(Vector3 oko, Vector3 cel)
    {
        var d = cel - oko; float l = d.magnitude; if (l < .5f * K) return false;
        int n = Physics.SphereCastNonAlloc(oko, .12f * K, d / l, trafieniaKamery, l - .35f * K, ~(1 << 8), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (!Pomijany(trafieniaKamery[i].collider)) return true;
        int m = Physics.OverlapSphereNonAlloc(oko, .22f * K, kolizjeKamery, ~(1 << 8), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < m; i++) if (!Pomijany(kolizjeKamery[i])) return true;
        return false;
    }
    Vector3 Korekta(Vector3 oko, Vector3 cel) => cel + Quaternion.AngleAxis(katKorekty, Vector3.up) * (oko - cel) + Vector3.up * wysKorekty * K;
    void DobierzKorekte(Vector3 oko, Vector3 cel)
    {
        float[] katy = { 0f, 18f, -18f, 36f, -36f, 55f, -55f, 80f, -80f };
        float[] wys = { 0f, 1.2f, 2.6f };
        foreach (float h in wys)
            foreach (float k in katy)
            {
                katKorekty = k; wysKorekty = h;
                if (!Zaslania(NadZiemia(Korekta(oko, cel)), cel)) return;
            }
        katKorekty = 0f; wysKorekty = 0f;
    }
    static Vector3 NadZiemia(Vector3 o)
    {
        // Kamera nigdy pod terenem dojazdu ani w ziemi: co najmniej 1,1 m nad podłożem pod nią.
        if (Physics.Raycast(o + Vector3.up * .5f * K, Vector3.down, out var h, 60f * K, ~(1 << 8), QueryTriggerInteraction.Ignore) &&
            h.point.y > o.y - 1.1f * K) o.y = h.point.y + 1.1f * K;
        return o;
    }
    void UstawKamere(Camera cam, int ujecie, Vector3 oko, Vector3 cel, float dt)
    {
        if (ujecie != ujecieKamery) { ujecieKamery = ujecie; zaslonietyOd = -1f; DobierzKorekte(oko, cel); }
        var o = NadZiemia(Korekta(oko, cel));
        if (Zaslania(o, cel))
        {
            // Zasłonięte w trakcie ujęcia (ktoś przeszedł przed słupem itp.): nowy kąt dopiero po 0,35 s, bez migania.
            if (zaslonietyOd < 0f) zaslonietyOd = Time.time;
            else if (Time.time - zaslonietyOd > .35f) { DobierzKorekte(oko, cel); o = NadZiemia(Korekta(oko, cel)); zaslonietyOd = -1f; }
        }
        else zaslonietyOd = -1f;
        var kierunek = cel - o; if (kierunek.sqrMagnitude < 1e-6f) return;
        cam.transform.SetPositionAndRotation(o, Quaternion.LookRotation(kierunek, Vector3.up));
    }

    // ---------------- dźwięk ----------------
    // Krótkie dźwięki tworzone w grze (jak sygnał pobudki): silnik diesla, syk hamulca, pneumatyczne drzwi, a w całym
    // obozie tło — wiatr i ptaki (w nocy ciszej i bez ptaków). Bez zewnętrznych plików i bez licencji.
    AudioSource silnik, efekty, otoczenie, otoczenieNoc;
    static AudioClip klipSilnika, klipHamulca, klipDrzwi, klipOtoczenia, klipNocy, klipKlaksonu, klipGwizdka;
    const int Hz = 22050;
    bool hamulecBrama, hamulecZatoka, drzwiOtwarte, klakson;
    AudioSource gwizdek;

    void Dzwieki()
    {
        if (!autobus) return;
        if (!silnik)
        {
            var go = new GameObject("Dźwięk silnika BX 10006"); go.transform.SetParent(autobus, false);
            go.transform.position = SrodekAutokaru() - autobus.rotation * Quaternion.Inverse(autobusObrot) * Vector3.forward * 4.2f * K;
            silnik = go.AddComponent<AudioSource>(); silnik.clip = klipSilnika ? klipSilnika : (klipSilnika = Silnik());
            silnik.loop = true; silnik.playOnAwake = false; silnik.spatialBlend = 1f; silnik.rolloffMode = AudioRolloffMode.Linear;
            silnik.minDistance = 6f * K; silnik.maxDistance = 95f * K; silnik.dopplerLevel = 0f;
        }
        if (!efekty)
        {
            var go = new GameObject("Dźwięk drzwi i hamulca BX 10006"); go.transform.SetParent(autobus, false);
            go.transform.position = progPodloga + Vector3.up * 1.2f * K;
            efekty = go.AddComponent<AudioSource>(); efekty.playOnAwake = false; efekty.spatialBlend = .8f;
            efekty.rolloffMode = AudioRolloffMode.Linear; efekty.minDistance = 5f * K; efekty.maxDistance = 70f * K; efekty.dopplerLevel = 0f;
        }
        if (!radioAutokaru)
        {
            // Radio kierowcy: gra w środku autokaru (z przodu, przy kierowcy), przytłumione jak z głośników w suficie.
            var go = new GameObject("Radio w autokarze BX 10006"); go.transform.SetParent(autobus, false);
            go.transform.position = autobus.TransformPoint(maFotel ? wstanieKierowcy : Vector3.zero) + Vector3.up * 1.4f * K;
            radioAutokaru = go.AddComponent<AudioSource>(); radioAutokaru.loop = true; radioAutokaru.playOnAwake = false;
            radioAutokaru.spatialBlend = .85f; radioAutokaru.rolloffMode = AudioRolloffMode.Linear;
            radioAutokaru.minDistance = 4f * K; radioAutokaru.maxDistance = 42f * K; radioAutokaru.dopplerLevel = 0f;
            var lp = go.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = 3200f;
        }
        if (!klipHamulca) klipHamulca = Hamulec();
        if (!klipDrzwi) klipDrzwi = Drzwi();
        if (!klipKlaksonu) klipKlaksonu = Klakson();
        hamulecBrama = hamulecZatoka = drzwiOtwarte = klakson = false;
    }
    // Gwizdek trenera (zbiórka, gdy gracz nie przychodzi): słychać w całym obozie.
    void Gwizdek()
    {
        if (!gwizdek)
        {
            var go = new GameObject("Gwizdek trenera"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 1.6f * K;
            gwizdek = go.AddComponent<AudioSource>(); gwizdek.playOnAwake = false; gwizdek.spatialBlend = .55f;
            gwizdek.rolloffMode = AudioRolloffMode.Linear; gwizdek.minDistance = 12f * K; gwizdek.maxDistance = 240f * K; gwizdek.dopplerLevel = 0f;
        }
        if (!klipGwizdka) klipGwizdka = Gwizdka();
        gwizdek.PlayOneShot(klipGwizdka, .85f);
        if (grany == "Idle") Graj("Shout", false);
        Debug.Log("OBOZ_PRZYJAZD gwizdek na zbiórkę");
    }
    void Efekt(AudioClip k, float glosnosc) { if (efekty && k) efekty.PlayOneShot(k, glosnosc); }
    void DzwiekJazdy(float t)
    {
        if (silnik)
        {
            // Obroty z prędkości; po zatrzymaniu i otwarciu drzwi trener gasi silnik.
            float cel = .82f + Mathf.Clamp01(predkoscAutokaru / 12f) * .55f;
            silnik.pitch = Mathf.Lerp(silnik.pitch, cel, .08f);
            float g = t < 1.2f ? Gladko(t / 1.2f) : t > WstajeOd ? 1f - Gladko((t - WstajeOd) / 1.2f) : 1f;
            silnik.volume = .6f * g;
            if (g <= 0f && silnik.isPlaying) silnik.Stop();
            // Radio gaśnie razem z silnikiem (kierowca wyłącza zapłon).
            if (radioAutokaru && radioAutokaru.isPlaying) { radioAutokaru.volume = .5f * g; if (g <= 0f) radioAutokaru.Stop(); }
        }
        // Klakson: autokar staje przed zamkniętą bramą, kierowca trąbi dwa razy, brama się otwiera.
        if (!klakson && t >= DojazdDo + .3f) { klakson = true; Efekt(klipKlaksonu, 1f); Debug.Log("OBOZ_PRZYJAZD klakson przed bramą"); }
        if (!hamulecBrama && t >= DojazdDo - .35f) { hamulecBrama = true; Efekt(klipHamulca, .9f); }
        if (!hamulecZatoka && t >= JazdaDo - .3f) { hamulecZatoka = true; Efekt(klipHamulca, 1f); }
        if (!drzwiOtwarte && t >= DrzwiOd) { drzwiOtwarte = true; Efekt(klipDrzwi, .9f); }
    }

    float otoczenieSprawdz;
    void Otoczenie()
    {
        TorbyWDomkach();
        if (Time.time < otoczenieSprawdz) return;
        otoczenieSprawdz = Time.time + .5f;
        if (!otoczenie)
        {
            var go = new GameObject("Tło obozu — wiatr i ptaki"); go.transform.SetParent(transform, false);
            otoczenie = go.AddComponent<AudioSource>(); otoczenie.clip = klipOtoczenia ? klipOtoczenia : (klipOtoczenia = Tlo(true));
            otoczenie.loop = true; otoczenie.spatialBlend = 0f; otoczenie.volume = 0f; otoczenie.playOnAwake = false; otoczenie.Play();
            otoczenieNoc = go.AddComponent<AudioSource>(); otoczenieNoc.clip = klipNocy ? klipNocy : (klipNocy = Tlo(false));
            otoczenieNoc.loop = true; otoczenieNoc.spatialBlend = 0f; otoczenieNoc.volume = 0f; otoczenieNoc.playOnAwake = false; otoczenieNoc.Play();
        }
        float h = poraDnia ? poraDnia.Godzina : 12f;
        float dzien = Mathf.Clamp01(Mathf.InverseLerp(4.6f, 6f, h)) * (1f - Mathf.Clamp01(Mathf.InverseLerp(20.5f, 21.8f, h)));
        bool w = pauza;
        otoczenie.volume = w ? 0f : Mathf.MoveTowards(otoczenie.volume, .30f * dzien, .05f);
        otoczenieNoc.volume = w ? 0f : Mathf.MoveTowards(otoczenieNoc.volume, .20f * (1f - dzien), .05f);
    }

    static float[] Szum(int n, int ziarno)
    {
        var r = new System.Random(ziarno); var s = new float[n];
        for (int i = 0; i < n; i++) s[i] = (float)(r.NextDouble() * 2.0 - 1.0);
        return s;
    }
    static AudioClip Klip(string nazwa, float[] s, float szczyt = .82f)
    {
        float m = 1e-6f; foreach (var x in s) m = Mathf.Max(m, Mathf.Abs(x));
        for (int i = 0; i < s.Length; i++) s[i] *= szczyt / m;
        var c = AudioClip.Create(nazwa, s.Length, 1, Hz, false); c.SetData(s, 0); return c;
    }
    // Diesel autobusu: 2 s pętli; zapłon 30 Hz (pełne okresy w pętli), harmoniczne do ~1 kHz, klekot i szum dolotu.
    static AudioClip Silnik()
    {
        int n = Hz * 2; var s = new float[n]; var sz = Szum(n, 11);
        float f0 = 30f, lp = 0f, bp = 0f;
        var r = new System.Random(5); var faza = new float[34];
        for (int h = 0; h < faza.Length; h++) faza[h] = (float)(r.NextDouble() * Math.PI * 2);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Hz, v = 0f;
            for (int h = 1; h < faza.Length; h++) v += Mathf.Sin(2f * Mathf.PI * f0 * h * t + faza[h]) / Mathf.Pow(h, .78f) * (h < 4 ? .55f : 1f);
            float zaplon = Mathf.Pow(.5f + .5f * Mathf.Sin(2f * Mathf.PI * f0 * t), 6f);
            lp += (sz[i] - lp) * .08f; bp += (sz[i] - bp) * .45f;
            float klekot = (bp - lp) * zaplon * 2.4f;
            s[i] = v * (.75f + .25f * zaplon) + klekot + lp * .9f;
        }
        // Szew pętli: 40 ms przenikania końca z początkiem.
        int x = Hz / 25; for (int i = 0; i < x; i++) { float a = i / (float)x; s[i] = s[i] * a + s[n - x + i] * (1f - a); }
        var c = new float[n - x]; Array.Copy(s, c, c.Length);
        return Klip("Autokar · silnik diesla", c, .7f);
    }
    // Hamulec pneumatyczny: krótki „puff” i syk 1,1 s.
    static AudioClip Hamulec()
    {
        int n = (int)(Hz * 1.25f); var s = new float[n]; var sz = Szum(n, 23); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Hz; lp += (sz[i] - lp) * .35f;
            float syk = (sz[i] - lp) * Mathf.Min(1f, t / .02f) * Mathf.Exp(-t * 2.6f);
            float puff = lp * Mathf.Exp(-t * 18f) * 1.6f;
            s[i] = syk + puff;
        }
        return Klip("Autokar · hamulec", s, .75f);
    }
    // Drzwi pneumatyczne: syk 0,6 s i stuk zamka.
    static AudioClip Drzwi()
    {
        int n = (int)(Hz * .95f); var s = new float[n]; var sz = Szum(n, 41); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Hz; lp += (sz[i] - lp) * .5f;
            float syk = (sz[i] - lp) * Mathf.Min(1f, t / .03f) * (t < .6f ? 1f : Mathf.Exp(-(t - .6f) * 18f)) * .7f;
            float tz = t - .62f, stuk = tz > 0f ? (Mathf.Sin(2f * Mathf.PI * 145f * tz) * .9f + sz[i] * .5f) * Mathf.Exp(-tz * 32f) : 0f;
            s[i] = syk + stuk;
        }
        return Klip("Autokar · drzwi", s, .8f);
    }
    // Klakson autokaru: dwutonowy (≈ 311 i 392 Hz, jak trąbka pneumatyczna z dwiema tubami), krótki i dłuższy sygnał.
    static AudioClip Klakson()
    {
        int n = (int)(Hz * 1.45f); var s = new float[n]; float f1 = 311f, f2 = 392f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Hz;
            float a = t < .32f ? Mathf.Min(1f, t / .012f) * Mathf.Min(1f, (.32f - t) / .02f) :
                      t > .46f && t < 1.36f ? Mathf.Min(1f, (t - .46f) / .012f) * Mathf.Min(1f, (1.36f - t) / .05f) : 0f;
            if (a <= 0f) { s[i] = lp *= .9f; continue; }
            float v = 0f;
            for (int h = 1; h <= 9; h++)
                v += (Mathf.Sin(2f * Mathf.PI * f1 * h * t) + .85f * Mathf.Sin(2f * Mathf.PI * f2 * h * t + .7f)) / h * (h % 2 == 1 ? 1f : .45f);
            v = (float)Math.Tanh(v * 1.6f);   // tuba nasyca dźwięk — chropowaty, „blaszany” klakson, nie czysty ton
            lp += (v - lp) * .55f;
            s[i] = lp * a;
        }
        return Klip("Autokar · klakson", s, .9f);
    }
    // Gwizdek sędziowski: ok. 3,1 kHz z drganiem kulki (~38 Hz) i podmuchem — krótki i długi sygnał.
    static AudioClip Gwizdka()
    {
        int n = (int)(Hz * 1.35f); var s = new float[n]; var sz = Szum(n, 83); float lp = 0f, fz = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Hz;
            float a = t < .22f ? Mathf.Min(1f, t / .015f) * Mathf.Min(1f, (.22f - t) / .03f) :
                      t > .34f && t < 1.25f ? Mathf.Min(1f, (t - .34f) / .015f) * Mathf.Min(1f, (1.25f - t) / .08f) : 0f;
            float trel = .55f + .45f * Mathf.Sin(2f * Mathf.PI * 38f * t);
            fz += 2f * Mathf.PI * (3100f + 140f * Mathf.Sin(2f * Mathf.PI * 38f * t)) / Hz;
            lp += (sz[i] - lp) * .3f;
            s[i] = (Mathf.Sin(fz) * trel + (sz[i] - lp) * .18f) * a;
        }
        return Klip("Trener · gwizdek", s, .8f);
    }
    // Tło: 16 s pętli. Dzień — wiatr w drzewach i ptaki (świergot, trele); noc — sam wiatr i świerszcze.
    static AudioClip Tlo(bool dzien)
    {
        int n = Hz * 16, x = Hz / 2; var s = new float[n + x]; var sz = Szum(n + x, dzien ? 61 : 67);
        float b = 0f, lp = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Hz;
            b = b * .996f + sz[i] * .045f; lp += (b - lp) * .12f;
            float poryw = .55f + .45f * Mathf.Sin(2f * Mathf.PI * .07f * t) * Mathf.Sin(2f * Mathf.PI * .023f * t + 1.3f);
            s[i] = lp * poryw * 2.2f;
        }
        var r = new System.Random(dzien ? 7 : 9);
        if (dzien)
        {
            for (int k = 0; k < 26; k++)
            {
                float start = (float)r.NextDouble() * 15f, f = 2600f + (float)r.NextDouble() * 2000f;
                int powt = r.Next(1, 6); float odstep = .06f + (float)r.NextDouble() * .07f, dl = .05f + (float)r.NextDouble() * .09f;
                float zjazd = (float)(r.NextDouble() * 2 - 1) * 900f, g = .08f + (float)r.NextDouble() * .14f;
                for (int p = 0; p < powt; p++)
                {
                    int a = (int)((start + p * odstep) * Hz), m = (int)(dl * Hz); float fz = 0f;
                    for (int j = 0; j < m && a + j < s.Length; j++)
                    {
                        float u = j / (float)m; fz += 2f * Mathf.PI * (f + zjazd * u) / Hz;
                        s[a + j] += Mathf.Sin(fz) * Mathf.Sin(Mathf.PI * u) * g;
                    }
                }
            }
        }
        else
        {
            for (int k = 0; k < 60; k++)
            {
                float start = (float)r.NextDouble() * 15.5f; int a = (int)(start * Hz), m = (int)(.045f * Hz);
                for (int j = 0; j < m && a + j < s.Length; j++)
                { float u = j / (float)m; s[a + j] += Mathf.Sin(2f * Mathf.PI * 4300f * j / Hz) * Mathf.Sin(Mathf.PI * u) * .035f; }
            }
        }
        for (int i = 0; i < x; i++) { float a = i / (float)x; s[i] = s[i] * a + s[n + i] * (1f - a); }
        var c = new float[n]; Array.Copy(s, c, n);
        return Klip(dzien ? "Obóz · tło dnia" : "Obóz · tło nocy", c, dzien ? .55f : .4f);
    }
}
