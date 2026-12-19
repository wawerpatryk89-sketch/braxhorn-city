using System;
using System.Collections.Generic;
using UnityEngine;

// OBÓZ — PRZYJAZD AUTOKARU, dzień 1 (właściciel 18.12.2026): „od filmu ma się zaczynać … autokar wjeżdża na obóz,
// oni się wypakowują, trener ich wita … każdemu przydział, gdzie idzie do domku … żeby wszystko miało ręce i nogi”.
// Dni 2–7 zaczynają się pobudką (budzik 5:00), każdy dzień kończy ognisko — bez zmian.
//
// Trasa autokaru, czasy i kadry przeniesione z próbnego filmu 13.12 (gałąź preview/oboz-arrival-film-20261213,
// ArrivalDirector: dojazd −164 → −134, brama, łuki r = 9 m i 10 m, zatoka x = 21). W grze jedzie PRAWDZIWY
// zaparkowany BX 10006 z tej sceny i staje dokładnie w swojej zatoce (ta sama poza co po wczytaniu).
// Zawodnicy wysiadają przednimi drzwiami z torbami na plecach, ustawiają się przed trenerem (dwa szeregi po 5,
// jak w filmie: rzędy co 1,25 m), trener wita i przydziela domki głosem, bez napisów. Potem grupa idzie
// zwykłą drogą do swoich łóżek (DrogaDoDomkow), zostawia torby i zaczyna się zwykła zbiórka i odprawa.
// Gdy czegoś brakuje (autokar, drzwi, miejsce przed trenerem), dzień zaczyna się jak dotąd — bez filmu, bez błędu gry.
public sealed partial class BraxObozTrener
{
    const string AutobusNazwa = "BRAXHORN BX 10006 — zatoka obozu";
    const float JazdaDo = 24f, DrzwiOd = 24.2f, DrzwiCzas = 1.6f, WysiadanieOd = 26.2f, OdstepWysiadania = 1.3f;
    const float TrasaDlugosc = 21f + 9f * Mathf.PI * .5f + 2f + 10f * Mathf.PI * .5f + 2f;
    static readonly Vector3 PunktPrzywitania = new Vector3(26f, 0f, -81f);

    Transform autobus, drzwiA, drzwiB;
    Quaternion drzwiAZamkniete, drzwiBZamkniete;
    readonly List<Transform> kolaAutobusu = new List<Transform>();
    readonly List<Quaternion> kolaSpoczynek = new List<Quaternion>();
    readonly List<bool> kolaPrzednie = new List<bool>();
    Collider[] kolizjeAutobusu = Array.Empty<Collider>();
    Vector3 autobusPostoj, autobusOdSrodka, srodekPostoju, progLokalnie;
    Quaternion autobusObrot;
    float czasFilmuPrzyjazdu, wysokoscAutobusu;
    bool autobusJedzie;
    Vector3 zejscieZAutobusu, wyjscieNaChodnik, kierunekWyjscia;
    readonly Vector3[] miejscaPrzywitania = new Vector3[BraxLigaTabela.Limit];
    readonly Quaternion[] obrotyPrzywitania = new Quaternion[BraxLigaTabela.Limit];
    readonly int[] etapWysiadania = new int[BraxLigaTabela.Limit];  // 0 w autokarze, 1 na chodniku, 2 idzie, 3 stoi
    Renderer[][] widocznoscAktorow;
    bool[][] widoczneWczesniej;
    readonly GameObject[] torbyPrzyjazdu = new GameObject[BraxLigaTabela.Limit];
    readonly bool[] torbaOdlozona = new bool[BraxLigaTabela.Limit];
    readonly List<string> mowaPrzyjazdu = new List<string>();
    int kwestiaPrzyjazdu;
    float kwestiaPrzyjazduDo;
    BraxObozSlidingGate[] bramyObozu = Array.Empty<BraxObozSlidingGate>();
    Material[] materialyTorby;

    string KluczPrzyjazdu => "oboz.przyjazd." + BraxObozPlan.Oboz;
    bool PrzyjazdPotrzebny => BraxObozPlan.Dzien == 1 && !BraxObozPlan.PoranekZakonczony && PlayerPrefs.GetInt(KluczPrzyjazdu, 0) == 0;
    bool zapisSprawdzony;

    // Tylko przy pierwszym dniu po wczytaniu: zapis dnia 1 sprzed wersji z autokarem (po odprawie,
    // bez filmu) raz wraca do poranka, żeby właściciel zobaczył przyjazd. Nigdy w trakcie gry.
    void CofnijDoPrzyjazdu()
    {
        if (zapisSprawdzony) return;
        zapisSprawdzony = true;
        string klucz = "oboz.przyjazd.cofniety." + BraxObozPlan.Oboz;
        if (BraxObozPlan.Dzien != 1 || !BraxObozPlan.PoranekZakonczony || BraxObozPlan.TablicaPrzyjeta ||
            PlayerPrefs.GetInt(KluczPrzyjazdu, 0) != 0 || PlayerPrefs.GetInt(klucz, 0) != 0) return;
        PlayerPrefs.SetInt(klucz, 1);
        if (BraxObozPlan.CofnijPoranekDoPrzyjazdu()) Debug.Log("OBOZ_PRZYJAZD zapis dnia 1 wraca do przyjazdu autokaru");
        PlayerPrefs.Save();
    }
    public bool FilmPrzyjazdu => scenaDnia == Scena.Przyjazd || scenaDnia == Scena.Wysiadanie || scenaDnia == Scena.Powitanie ||
        scenaDnia == Scena.DoDomkowZTorbami || scenaDnia == Scena.WDomkuPoPrzyjezdzie;

    static float Gladko(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    // Ten sam układ co ArrivalDirector.Route (metry obozu, przed mnożeniem przez K).
    static void TrasaAutokaru(float d, out Vector3 at, out float yaw, out float krzywizna)
    {
        d = Mathf.Clamp(d, 0f, TrasaDlugosc);
        at = new Vector3(0f, 0f, -134f); yaw = 0f; krzywizna = 0f;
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

    bool ZnajdzAutobus()
    {
        var go = GameObject.Find(AutobusNazwa);
        if (!go) { Debug.LogWarning("OBOZ_PRZYJAZD brak autokaru w scenie — dzień bez filmu"); return false; }
        autobus = go.transform;
        drzwiA = drzwiB = null; kolaAutobusu.Clear(); kolaSpoczynek.Clear(); kolaPrzednie.Clear();
        foreach (var t in autobus.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Door Front A") drzwiA = t;
            else if (t.name == "Door Front B") drzwiB = t;
            else if (t.name == "Wheel FL" || t.name == "Wheel FR" || t.name == "Wheel RL" || t.name == "Wheel RR")
            { kolaAutobusu.Add(t); kolaSpoczynek.Add(t.localRotation); kolaPrzednie.Add(t.name[6] == 'F'); }
        }
        var rs = autobus.GetComponentsInChildren<Renderer>(true);
        if (!drzwiA || !drzwiB || rs.Length == 0) { Debug.LogWarning("OBOZ_PRZYJAZD autokar bez drzwi — dzień bez filmu"); return false; }
        var b = rs[0].bounds; for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        autobusPostoj = autobus.position; autobusObrot = autobus.rotation;
        srodekPostoju = b.center; wysokoscAutobusu = b.min.y;
        drzwiAZamkniete = drzwiA.localRotation; drzwiBZamkniete = drzwiB.localRotation;
        var prog = (drzwiA.position + drzwiB.position) * .5f;
        // Przód autokaru musi patrzeć na +Z (jak w filmie i w BraxObozParkedBus), drzwi po stronie chodnika (+X).
        if (prog.z < srodekPostoju.z || prog.x < srodekPostoju.x + .5f * K)
        { Debug.LogWarning("OBOZ_PRZYJAZD nieoczekiwany kierunek autokaru — dzień bez filmu"); return false; }
        autobusOdSrodka = autobusPostoj - srodekPostoju;
        progLokalnie = autobus.InverseTransformPoint(prog);
        kolizjeAutobusu = autobus.GetComponentsInChildren<Collider>(true);
        bramyObozu = FindObjectsByType<BraxObozSlidingGate>(FindObjectsSortMode.None);
        return true;
    }

    void UstawAutokar(float t)
    {
        float przebyte, krzywizna, yaw; Vector3 m;
        if (t < 7f)
        {
            float q = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 7f), 2f);
            m = new Vector3(0f, 0f, Mathf.Lerp(-164f, -134f, q)); przebyte = 30f * q; krzywizna = 0f; yaw = 0f;
        }
        else if (t < 12f) { m = new Vector3(0f, 0f, -134f); przebyte = 30f; krzywizna = 0f; yaw = 0f; }
        else
        {
            float d = TrasaDlugosc * Gladko((t - 12f) / (JazdaDo - 12f));
            TrasaAutokaru(d, out m, out yaw, out krzywizna); przebyte = 30f + d;
        }
        var obrot = Quaternion.Euler(0f, yaw, 0f);
        var srodek = new Vector3(m.x * K, srodekPostoju.y, m.z * K);
        // Koniec trasy = dokładnie środek z postoju; po drodze wysokość z podłoża pod autokarem.
        srodek += new Vector3(srodekPostoju.x - 21f * K, 0f, srodekPostoju.z + 92f * K) * Gladko((t - 18f) / 6f);
        float podloze = srodekPostoju.y;
        // Promień spod szyldu bramy: tylko nawierzchnia drogi, nigdy belka nad wjazdem.
        var nad = new Vector3(srodek.x, wysokoscAutobusu + 1.2f * K, srodek.z);
        if (t < JazdaDo && Physics.Raycast(nad, Vector3.down, out var hit, 3f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
            podloze = hit.point.y + (srodekPostoju.y - wysokoscAutobusu);
        srodek.y = Mathf.Lerp(podloze, srodekPostoju.y, Gladko((t - 20f) / 4f));
        autobus.SetPositionAndRotation(srodek + obrot * autobusOdSrodka, obrot * autobusObrot);
        float obrotKol = przebyte / .50147f * Mathf.Rad2Deg;
        float skret = Mathf.Atan(6.27f * krzywizna) * Mathf.Rad2Deg;
        for (int i = 0; i < kolaAutobusu.Count; i++)
            if (kolaAutobusu[i])
                kolaAutobusu[i].localRotation = kolaSpoczynek[i] * Quaternion.Euler(0f, kolaPrzednie[i] ? skret : 0f, 0f) *
                    Quaternion.AngleAxis(obrotKol, Vector3.right);
        float drzwi = Gladko((t - DrzwiOd) / DrzwiCzas);
        drzwiA.localRotation = drzwiAZamkniete * Quaternion.Euler(0f, -88f * drzwi, 0f);
        drzwiB.localRotation = drzwiBZamkniete * Quaternion.Euler(0f, 88f * drzwi, 0f);
        // Brama obozu otwiera się przed autokarem (zwykły sterownik bramy, jak przy graczu).
        foreach (var g in bramyObozu)
            if (g && t > 5f && t < 20f && Vector3.ProjectOnPlane(g.transform.position - autobus.position, Vector3.up).magnitude < 40f * K)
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
    }

    void PokazAktora(int i, bool widoczny)
    {
        if (widocznoscAktorow == null || i < 0 || i >= widocznoscAktorow.Length || widocznoscAktorow[i] == null) return;
        var rs = widocznoscAktorow[i];
        for (int k = 0; k < rs.Length; k++) if (rs[k]) rs[k].enabled = widoczny && widoczneWczesniej[i][k];
    }

    bool MiejscePrzywitania(int i, out Vector3 p)
    {
        int rzad = i / 5, kol = i % 5;
        var baza = PunktPrzywitania * K + new Vector3(-.6f + (kol - 2f) * 1.25f, 0f, -1.7f - rzad * 1.25f) * K;
        // Najpierw dokładnie miejsce z filmu, potem coraz dalej (do 0,9 m) — sprawdzane z kolizją stojącego autokaru.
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
        // Trener czeka przy zatoce, twarzą do drzwi autokaru.
        var pt = PunktPrzywitania * K; pt.y = transform.position.y;
        if (!PodlozeTrenera(ref pt)) { LigaDnia.OddajSceneDnia(); return false; }
        // Zejście i chodnik sprawdzane, gdy autokar stoi z kolizją (lusterka są w jego bryle kolizji).
        var prog = autobus.TransformPoint(progLokalnie);
        kierunekWyjscia = Vector3.right;
        bool zejscie = false;
        foreach (float odstep in new[] { .95f, 1.25f, 1.6f })
        {
            zejscieZAutobusu = prog + kierunekWyjscia * odstep * K;
            wyjscieNaChodnik = prog + kierunekWyjscia * (odstep + 1.3f) * K;
            zejscieZAutobusu.y = wyjscieNaChodnik.y = wysokoscAutobusu;
            if (BraxObozLiga.Wolne(ref zejscieZAutobusu) && BraxObozLiga.Wolne(ref wyjscieNaChodnik)) { zejscie = true; break; }
        }
        if (!zejscie)
        { LigaDnia.OddajSceneDnia(); Debug.LogWarning("OBOZ_PRZYJAZD brak zejścia z autokaru — dzień bez filmu"); return false; }
        for (int i = 0; i < 10; i++)
        {
            if (!MiejscePrzywitania(i, out var p))
            { LigaDnia.OddajSceneDnia(); Debug.LogWarning("OBOZ_PRZYJAZD brak miejsca przed trenerem — dzień bez filmu"); return false; }
            miejscaPrzywitania[i] = p;
        }
        // Dopiero teraz autokar odjeżdża na początek trasy; w drodze bez kolizji (nikogo nie potrąca, nie blokuje).
        foreach (var c in kolizjeAutobusu) if (c) c.enabled = false;
        var srodekGrupy = Vector3.zero; for (int i = 0; i < 10; i++) srodekGrupy += miejscaPrzywitania[i]; srodekGrupy /= 10f;
        transform.SetPositionAndRotation(pt, Quaternion.LookRotation(Vector3.ProjectOnPlane(srodekGrupy - pt, Vector3.up)));
        for (int i = 0; i < 10; i++)
            obrotyPrzywitania[i] = Quaternion.LookRotation(Vector3.ProjectOnPlane(pt - miejscaPrzywitania[i], Vector3.up));
        // Zawodnicy siedzą w autokarze: niewidoczni, ustawieni przy zejściu (bez wpływu na kolizje — ruch jest skryptowany).
        widocznoscAktorow = new Renderer[10][]; widoczneWczesniej = new bool[10][];
        for (int i = 0; i < 10; i++)
        {
            var model = LigaDnia.ModelZawodnika(i) ? LigaDnia.ModelZawodnika(i) : LigaDnia.Aktor(i);
            widocznoscAktorow[i] = model ? model.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>();
            widoczneWczesniej[i] = new bool[widocznoscAktorow[i].Length];
            for (int k = 0; k < widocznoscAktorow[i].Length; k++) widoczneWczesniej[i][k] = widocznoscAktorow[i][k] && widocznoscAktorow[i][k].enabled;
            PokazAktora(i, false);
            LigaDnia.UstawDoBiegu(i, zejscieZAutobusu, Quaternion.LookRotation(kierunekWyjscia));
            etapWysiadania[i] = 0; torbaOdlozona[i] = false;
        }
        Graj("Idle", true);
        mowaPrzyjazdu.Clear(); kwestiaPrzyjazdu = 0; kwestiaPrzyjazduDo = 0f;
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
        czasFilmuPrzyjazdu = 0f; autobusJedzie = true;
        UstawAutokar(0f);
        Etap(Scena.Przyjazd);
        Debug.Log("OBOZ_PRZYJAZD start autokar=BX10006 zawodnicy=10 kwestie=" + mowaPrzyjazdu.Count);
        return true;
    }

    void PrzerwijPrzyjazd(string powod)
    {
        Debug.LogWarning("OBOZ_PRZYJAZD przerwany: " + powod);
        PlayerPrefs.SetInt(KluczPrzyjazdu, 1); PlayerPrefs.Save();
        OddajPoBledzie();
    }

    // Sprzątanie z ZwolnijDzien(): autokar wraca na postój, wszyscy widoczni, torby niesione znikają.
    void ZwolnijPrzyjazd()
    {
        if (autobusJedzie) ZaparkujAutokar();
        if (widocznoscAktorow != null) for (int i = 0; i < widocznoscAktorow.Length; i++) PokazAktora(i, true);
        widocznoscAktorow = null;
        for (int i = 0; i < torbyPrzyjazdu.Length; i++)
            if (torbyPrzyjazdu[i] && !torbaOdlozona[i]) { Destroy(torbyPrzyjazdu[i]); torbyPrzyjazdu[i] = null; }
    }

    // Zwraca true, gdy etap przyjazdu przejął tę klatkę.
    bool KrokPrzyjazdu(float dt)
    {
        switch (scenaDnia)
        {
            case Scena.Przyjazd:
                czasFilmuPrzyjazdu += dt;
                UstawAutokar(czasFilmuPrzyjazdu);
                LigaDnia.SpoczynekGrupy(dt);
                if (czasFilmuPrzyjazdu >= WysiadanieOd - .3f)
                {
                    UstawAutokar(JazdaDo + DrzwiCzas + 1f);
                    foreach (var c in kolizjeAutobusu) if (c) c.enabled = true;
                    Etap(Scena.Wysiadanie);
                }
                return true;
            case Scena.Wysiadanie:
                if (!KrokWysiadania(dt)) return true;
                widocznoscAktorow = null;   // wszyscy wysiedli i są widoczni; dalej widoczność należy do zwykłych kadrów
                Graj("Wave", false);
                Etap(Scena.Powitanie);
                return true;
            case Scena.Powitanie:
                LigaDnia.SpoczynekGrupy(dt); PrzylozTorby();
                if (autobusJedzie)
                {
                    // Drzwi zamykają się za ostatnim zawodnikiem, potem autokar stoi dokładnie jak przed filmem.
                    float zamk = 1f - Gladko(czasSceny / DrzwiCzas);
                    drzwiA.localRotation = drzwiAZamkniete * Quaternion.Euler(0f, -88f * zamk, 0f);
                    drzwiB.localRotation = drzwiBZamkniete * Quaternion.Euler(0f, 88f * zamk, 0f);
                    if (czasSceny >= DrzwiCzas) ZaparkujAutokar();
                }
                if (Time.time < kwestiaPrzyjazduDo) { if (czasSceny > 75f) PrzerwijPrzyjazd("powitanie za długie"); return true; }
                if (kwestiaPrzyjazdu < mowaPrzyjazdu.Count)
                {
                    string tekst = mowaPrzyjazdu[kwestiaPrzyjazdu++];
                    float s = BraxObozGlosy.Mow("TRENER", tekst, glosTrenera);
                    if (twarz) twarz.Mow(s > 0f ? s : 1.8f);
                    bool domek = tekst.StartsWith("DOMEK", StringComparison.Ordinal);
                    if (kwestiaPrzyjazdu > 1) Graj(domek ? (kwestiaPrzyjazdu % 2 == 0 ? "Point" : "Point2") : (kwestiaPrzyjazdu % 2 == 0 ? "Talk" : "Talk2"), false);
                    kwestiaPrzyjazduDo = Time.time + (s > 0f ? s : 2.2f) + (domek ? .35f : .55f);
                    Debug.Log("OBOZ_PRZYJAZD kwestia " + kwestiaPrzyjazdu + "/" + mowaPrzyjazdu.Count + " nagranie=" + (s > 0f));
                    return true;
                }
                // Torby do domków: zwykła droga do łóżek, jak wieczorem.
                if (!DrogaDoDomkow()) { PrzerwijPrzyjazd("brak drogi do domków"); return true; }
                Graj("Idle", true);
                Etap(Scena.DoDomkowZTorbami);
                return true;
            case Scena.DoDomkowZTorbami:
            {
                bool wDomkach = LigaDnia.KrokDojscia(dt);
                IdzTrenerDo(domTrenera, dt);
                PrzylozTorby();
                if (LigaDnia.ZastojDnia || czasSceny > LimitPrzejscia) { PrzerwijPrzyjazd("droga do domków"); return true; }
                if (wDomkach) { PlayerPrefs.SetInt(KluczPrzyjazdu, 1); PlayerPrefs.Save(); Etap(Scena.WDomkuPoPrzyjezdzie); }
                return true;
            }
            case Scena.WDomkuPoPrzyjezdzie:
            {
                // Chwila na łóżku z torbą, trener wraca na plac zbiórki, potem zwykłe wyjście na zbiórkę.
                bool trenerNaMiejscu = IdzTrenerDo(domTrenera, dt);
                if (trenerNaMiejscu) transform.rotation = Quaternion.RotateTowards(transform.rotation, domObrot, 240f * dt);
                PrzylozTorby();
                if (czasSceny < 2.2f) LigaDnia.KrokDojscia(dt);
                else
                {
                    // Wstają z łóżek (siad .55 → stanie), dopiero potem wychodzą — bez przeskoku z siadu do chodu.
                    float siad = .55f * (1f - Gladko((czasSceny - 2.2f) / 1.3f));
                    for (int i = 0; i < 10; i++)
                        if (lozkaDnia[i] && lozkaDnia[i].miejsce) LigaDnia.RuchSceny(i)?.PozaOdpoczynku(lozkaDnia[i].miejsce, siad, dt);
                }
                if (czasSceny < 3.6f) return true;
                if (!trenerNaMiejscu || Quaternion.Angle(transform.rotation, domObrot) > 2f)
                {
                    if (czasSceny < 40f) return true;
                    transform.SetPositionAndRotation(domTrenera, domObrot); Graj("Idle", true);
                }
                if (DrogaZDomkow()) { pozaDomkiem = false; Etap(Scena.DoZbiorki); Debug.Log("OBOZ_PRZYJAZD koniec, torby w domkach, zbiórka"); }
                else PrzerwijPrzyjazd("brak drogi na zbiórkę");
                return true;
            }
        }
        return false;
    }

    bool KrokWysiadania(float dt)
    {
        float t = czasSceny;
        bool wszyscy = true;
        for (int i = 0; i < 10; i++)
        {
            var ruch = LigaDnia.RuchSceny(i);
            var aktor = LigaDnia.Aktor(i);
            if (!aktor || ruch == null) { PrzerwijPrzyjazd("brak aktora " + BraxLigaTabela.Imiona[i]); return false; }
            if (etapWysiadania[i] == 0)
            {
                wszyscy = false;
                if (t < .2f + i * OdstepWysiadania) { ruch.Spoczynek(dt); continue; }
                LigaDnia.UstawDoBiegu(i, zejscieZAutobusu, Quaternion.LookRotation(kierunekWyjscia));
                PokazAktora(i, true); ZalozTorbe(i);
                etapWysiadania[i] = 1;
            }
            if (etapWysiadania[i] == 3) { ruch.Spoczynek(dt); continue; }
            wszyscy = false;
            var cel = etapWysiadania[i] == 1 ? wyjscieNaChodnik : miejscaPrzywitania[i];
            var d = Vector3.ProjectOnPlane(cel - aktor.position, Vector3.up);
            float krok = Mathf.Clamp(ruch.ChodMs, .85f, 1.6f) * K * dt;
            if (d.magnitude <= krok + .02f * K)
            {
                var p = cel; p.y = aktor.position.y;
                if (etapWysiadania[i] == 1) { LigaDnia.UstawDoBiegu(i, p, aktor.rotation); etapWysiadania[i] = 2; }
                else
                {
                    var q = Quaternion.RotateTowards(aktor.rotation, obrotyPrzywitania[i], 220f * dt);
                    LigaDnia.UstawDoBiegu(i, p, q); ruch.Spoczynek(dt);
                    if (Quaternion.Angle(q, obrotyPrzywitania[i]) < 2f) etapWysiadania[i] = 3;
                }
                continue;
            }
            var nast = aktor.position + d.normalized * krok;
            if (Physics.Raycast(nast + Vector3.up * .7f * K, Vector3.down, out var h, 1.4f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) nast.y = h.point.y;
            LigaDnia.UstawDoBiegu(i, nast, Quaternion.RotateTowards(aktor.rotation, Quaternion.LookRotation(d), 300f * dt));
            ruch.Ruch(krok / (K * Mathf.Max(dt, 1e-4f)), dt);
        }
        PrzylozTorby();
        if (t > 10f * OdstepWysiadania + 40f) { PrzerwijPrzyjazd("wysiadanie za długie"); return false; }
        return wszyscy && t > 10f * OdstepWysiadania;
    }

    // ---------------- torby ----------------
    // Nowy rekwizyt filmu (jak w próbie 13.12): miękka torba sportowa, czarna z czerwoną lamówką. Na plecach
    // w drodze, po dojściu do łóżka zostaje na podłodze obok łóżka do końca wizyty.
    void ZalozTorbe(int i)
    {
        if (torbyPrzyjazdu[i]) return;
        if (materialyTorby == null)
        {
            // Shader z materiału, który na pewno jest w APK (nieprzezroczysty materiał autokaru), bez tekstur i bez emisji.
            Material wzor = null;
            if (autobus)
                foreach (var r in autobus.GetComponentsInChildren<Renderer>(true))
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
        torbyPrzyjazdu[i] = torba;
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
    static Mesh SiatkaTorby()
    {
        if (siatkaTorby) return siatkaTorby;
        const int pierscienie = 16, boki = 32;
        var v = new List<Vector3>(); var tPlotno = new List<int>(); var tLamowka = new List<int>();
        for (int j = 0; j <= pierscienie; j++)
        {
            float b = -Mathf.PI * .5f + Mathf.PI * j / pierscienie;
            for (int i = 0; i <= boki; i++)
            {
                float u = 2f * Mathf.PI * i / boki;
                float okragly = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(b)), .42f);
                v.Add(new Vector3(.29f * okragly * Potega(Mathf.Cos(u), .6f), .145f * Potega(Mathf.Sin(b), .54f),
                    .135f * okragly * Potega(Mathf.Sin(u), .65f)));
                if (j == pierscienie || i == boki) continue;
                int a = j * (boki + 1) + i, c = a + boki + 1;
                var lista = Mathf.Abs(Mathf.Cos(u)) > .97f ? tLamowka : tPlotno;   // czerwone denka
                lista.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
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
            {
                // Odłożona przy łóżku, od strony przejścia, na podłodze domku.
                var lozko = lozkaDnia[i].miejsce.transform.position;
                var p = Vector3.Lerp(lozko, lozkaDnia[i].przejscie.position, .5f);
                if (Physics.Raycast(p + Vector3.up * .6f * K, Vector3.down, out var h, 1.4f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) p.y = h.point.y;
                var wzdluz = Vector3.ProjectOnPlane(lozkaDnia[i].przejscie.position - lozko, Vector3.up);
                var bok = wzdluz.sqrMagnitude > 1e-6f ? Vector3.Cross(Vector3.up, wzdluz.normalized) : Vector3.right;
                torba.transform.SetPositionAndRotation(p + Vector3.up * .145f * K, Quaternion.LookRotation(Vector3.Cross(bok, Vector3.up), Vector3.up));
                torbaOdlozona[i] = true;
                continue;
            }
            var plecy = ruch.Kosc("Spine2") ? ruch.Kosc("Spine2") : ruch.Kosc("Spine");
            if (!plecy) continue;
            var przod = Vector3.ProjectOnPlane(aktor.forward, Vector3.up).normalized;
            var prawo = Vector3.Cross(Vector3.up, przod);
            // Na plecach, w poprzek, lekko skośnie — bez kontaktu z rękami i nogami w chodzie.
            torba.transform.SetPositionAndRotation(plecy.position - przod * .25f * K + Vector3.up * .02f * K,
                Quaternion.LookRotation(przod, Vector3.up) * Quaternion.Euler(0f, 0f, 14f));
        }
    }

    // ---------------- kamera ----------------
    void KameraPrzyjazdu()
    {
        var cam = gracz.view; if (!cam || !autobus) return;
        Vector3 z, cel;
        float t = scenaDnia == Scena.Przyjazd ? czasFilmuPrzyjazdu : WysiadanieOd + czasSceny;
        var bus = autobus.position / K;
        if (scenaDnia == Scena.Przyjazd || scenaDnia == Scena.Wysiadanie && czasSceny < 3f)
        {
            // Kadry 01–06 filmu 13.12 (metry obozu).
            if (t < 4f) { float u = Gladko(t / 4f); z = bus + Vector3.Lerp(new Vector3(9f, 3.3f, 11f), new Vector3(8f, 3.2f, 10f), u); cel = bus + new Vector3(0f, 1.8f, 1.5f); }
            else if (t < 8f) { float u = Gladko((t - 4f) / 4f); z = Vector3.Lerp(new Vector3(-9f, 3.2f, -126f), new Vector3(-8f, 3f, -125f), u); cel = bus + new Vector3(0f, 1.8f, 1.8f); }
            else if (t < 12f) { float u = Gladko((t - 8f) / 4f); z = Vector3.Lerp(new Vector3(10f, 3.8f, -136f), new Vector3(9f, 3.6f, -135f), u); cel = new Vector3(0f, 2.8f, -125f); }
            else if (t < 17f) { z = new Vector3(7f, 2.5f, -114f); cel = bus + new Vector3(0f, 1.5f, 1f); }
            else if (t < 24.2f) { float u = Gladko((t - 17f) / 7.2f); z = Vector3.Lerp(new Vector3(35f, 8f, -114f), new Vector3(35f, 7f, -105f), u); cel = bus + new Vector3(-1f, 1.3f, 0f); }
            else { var drzwi = autobus.TransformPoint(progLokalnie) / K; z = drzwi + new Vector3(5.3f, 1.5f, 2.1f); cel = drzwi + new Vector3(-.25f, .9f, 0f); }
        }
        else if (scenaDnia == Scena.Wysiadanie)
        {
            // 07–09: zawodnicy z torbami idą do trenera.
            float u = Gladko((czasSceny - 3f) / 14f);
            z = Vector3.Lerp(new Vector3(30f, 2.3f, -82f), new Vector3(31f, 2.6f, -77f), u);
            cel = Vector3.Lerp(new Vector3(23.8f, 1.25f, -86f), new Vector3(25f, 1.3f, -83.5f), u);
        }
        else
        {
            // Powitanie: na zmianę zza pleców grupy na trenera i od trenera na grupę.
            var tr = transform.position / K; var grupa = Vector3.zero;
            for (int i = 0; i < 10; i++) grupa += miejscaPrzywitania[i]; grupa = grupa / 10f / K;
            var os = Vector3.ProjectOnPlane(tr - grupa, Vector3.up).normalized;
            var bok = Vector3.Cross(Vector3.up, os);
            if (kwestiaPrzyjazdu % 2 == 1) { z = grupa - os * 3.4f + bok * 1.1f + Vector3.up * 2.1f; cel = tr + Vector3.up * 1.55f; }
            else { z = tr + os * 1.6f - bok * 1.4f + Vector3.up * 1.9f; cel = grupa + Vector3.up * 1.2f; }
        }
        var oko = z * K;
        cam.transform.SetPositionAndRotation(oko, Quaternion.LookRotation(cel * K - oko, Vector3.up));
    }
}
