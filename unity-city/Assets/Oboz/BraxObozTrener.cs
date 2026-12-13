using System;
using UnityEngine;

/// <summary>
/// OBÓZ — TRENER (właściciel 2.12.2026, 01:08: „on mówi: Brax, Nyxa na sparing, na worki, na tarcze i to musimy
/// wykonywać, on sprawdza co robimy, poprawia nas, sędzi”; 01:43: „żebyśmy mogli zrobić test na Nyxa, Brax i trener”).
///
/// PIERWSZY TEST DZIAŁANIA — trener stoi na swoim miejscu przy starcie (nie chodzi: nie ma jeszcze sprawdzonych tras,
/// a postać nie może przechodzić przez przedmioty) i prowadzi trening po kolei:
///  1. WYDAJE POLECENIE, gdy Brax podejdzie: WORKI → TARCZE → SPARING → od nowa. Mówi (napis), potem wskazuje stanowisko.
///  2. SPRAWDZA z prawdziwych zdarzeń gry, nie z zegara:
///     • WORKI   — trafienia gracza w worek (BraxWorek.TrafionyPrzezGracza): 20 trafień, w tym 4 kopnięcia,
///     • TARCZE  — minigra TARCZE z Nyxą (BraxMinigra.Rozpoczeta / Cios / Zakonczona): wynik = celność,
///     • SPARING — walka z Nyxą w ringu (BraxObozWalka.Koniec), każdy ring i arena poza finałem turnieju.
///  3. POPRAWIA: inne ćwiczenie niż kazał („NIE TO ĆWICZENIE, BRAX!”), 30 s bez żadnego ruchu w zadaniu („RUSZ SIĘ”), brak kopnięć
///     na workach, przerwane tarcze.
///  4. OCENIA 1–6: start od 6; −1 za każde złe stanowisko, −1 za każde ponaglenie, do tego czas (worki), celność
///     (tarcze) albo wynik (sparing). Ocena 1–2 = to samo ćwiczenie jeszcze raz; od 3 w górę — następne.
///
/// Animacje: 8 klipów z paczki właściciela (Idle, Talk, Talk2, Point, Point2, Shout, Wave, Wave2), nałożone potokiem
/// obozu z rozstawem ramion — w pomiarze na siatce ręce nie wchodzą w ciało (unity-tools/oboz/animacje/).
///
/// 2.12.2026, 04:14–04:48 (właściciel): „trener jako sędzia na sparingu”, „trenerowi masz charakter dać trenera, ma wołać
/// zawodników, my musimy przybiegać, wykonywać polecenia, tam gdzie mówi mamy iść”:
///  5. CHARAKTER: twardy, ale sprawiedliwy — woła na zbiórkę, dopinguje w trakcie (co 5 trafień na workach, czyste ciosy na
///     tarczach), wytyka błędy, chwali krótko; kwestie losowane z kilku wariantów, żeby nie powtarzał się co chwilę.
///  6. ZAWODNICY: Nyxa przybiega na zbiórkę i biegnie tam, gdzie trener każe (worki — trening w cieniu obok, tarcze — mata,
///     sparing — ring); Brax i Nyxa odpowiadają (napis pod trenerem + ruch ust z mimiki na geometrii).
///  7. SĘDZIA: na starcie każdej walki z Nyxą trener staje w ringu za linią walki (lokalne +Z ringu, poza zasięgiem ciosów),
///     patrzy na parę, daje „BOKS!”, podpowiada w trakcie, na końcu ogłasza zwycięzcę; potem wraca na swoje miejsce, gdy
///     gracz nie patrzy. Nie chodzi (brak sprawdzonych klipów chodu) — przestawia się tylko poza kadrem albo na starcie walki.
/// NIEZWERYFIKOWANE: wygląd i ruch w Unity i na telefonie — ten kod nie był jeszcze uruchomiony w grze.
/// 13.12.2026: w Lidze cały dzień prowadzi wspólny plan. Poranna odprawa obejmuje wszystkich uczestników,
/// a grupa rozchodzi się dopiero po ostatniej odpowiedzi. Dawna pętla trzech ćwiczeń pozostaje tylko dla scen bez Ligi.
/// </summary>
public sealed class BraxObozTrener : MonoBehaviour
{
    public const float K = 1.294f;
    public enum Zadanie { Worki, Tarcze, Sparing }
    public enum Stan { Czeka, Mowi, Pilnuje, Ocenia }
    public static readonly string[] Nazwy = { "WORKI", "TARCZE", "SPARING" };
    public const int CelTrafien = 20, CelKopniec = 4;
    public const float PonaglenieCo = 30f, WorkiSzybko = 90f, WorkiWolno = 150f;

    public Animation klipy;
    public BraxGymPlayer gracz;
    public BraxObozWalka walka;
    public Transform[] worki = new Transform[0];
    public Transform[] ringi = new Transform[0];
    public Vector3 punktTarcz;
    public bool saTarcze;
    public Vector3 punktNyxy;               // mata tarcz: miejsce Nyxy (BraxObozTarcze.punktNyxy)
    public BraxObozNyxa nyxa;               // biegnie tam, gdzie trener każe
    public BraxObozTwarzRuch twarz;         // usta i mruganie trenera (kształty od GPT)
    public float zasiegRozmowy = 9f * K;
    public BraxObozRozmowy rozmowy;

    public Stan StanTeraz { get; private set; }
    public Zadanie ZadanieTeraz { get; private set; }
    public int OstatniaOcena { get; private set; }
    public int Polecen { get; private set; }

    int kolejne, trafienia, kopniecia, ciosy, dobreCiosy, bledy, ponaglenia, zwyciezca = -2;
    float celnosc = -1f, start, ostatniRuch, ostatnieUpomnienie = -99f, ostatnieWolanie = -99f, stanDo, klipDo, ocenaOd = -1f;
    bool skonczone, wskazal, pauza, powtorka;
    string mowa = "", grany = "";
    float mowaDo;
    // odpowiedzi zawodników (drugi wiersz pod trenerem) i ruch ust
    struct Kwestia { public float kiedy, sekundy; public string tekst, profil; public int uczestnik; public BraxObozTwarzRuch twarz; }
    readonly System.Collections.Generic.List<Kwestia> kwestie = new System.Collections.Generic.List<Kwestia>();
    string odpowiedz = ""; float odpowiedzDo;
    BraxObozTwarzRuch twarzBraxa, twarzNyxy;
    // głosy (BraxObozGlosy): nagranie ostatnio wylosowanej kwestii, źródła dźwięku na postaciach
    string ostatniaKwestia; AudioSource glosTrenera, glosBraxa, glosNyxy;
    // sędzia
    bool sedzia, wrocDoDomu; BraxObozMiejsceWalki ringSedziego; float sedziaNastepne;
    Vector3 domTrenera, nyxaStart; Quaternion domObrot; BraxObozMiejsceWalki domTurniejowy;
    int doping;
    readonly System.Random los = new System.Random();
    bool odprawaLigi, planLigi, tarczeLigi, pochwaloneZadania, zamknietyDzien;
    float powtorZbiorkiPo, odpowiedzPo, pauzaOd;
    string napisGestu = "", werdyktLigi = "";
    float werdyktDo;
    int walczacyGracz, walczacyRywal;
    AudioSource glosOdpowiedzi;
    bool TrybLigi => walka && walka.liga && walka.liga.enabled;

    void OnEnable()
    {
        BraxWorek.TrafionyPrzezGracza += Worek;
        BraxMinigra.Rozpoczeta += MinigraStart; BraxMinigra.Cios += Cios; BraxMinigra.Zakonczona += MinigraKoniec;
        BraxObozWalka.Koniec += WalkaKoniec;
        BraxObozWalka.Startuje += WalkaStart;
    }
    void OnDisable()
    {
        BraxWorek.TrafionyPrzezGracza -= Worek;
        BraxMinigra.Rozpoczeta -= MinigraStart; BraxMinigra.Cios -= Cios; BraxMinigra.Zakonczona -= MinigraKoniec;
        BraxObozWalka.Koniec -= WalkaKoniec;
        BraxObozWalka.Startuje -= WalkaStart;
        if (rozmowy) rozmowy.Przerwij();
        PrzerwijStareGlosy();
    }
    void Start()
    {
        if (!klipy || !gracz) { Debug.LogError("BRAXHORN_OBOZ_TRENER niepełne podłączenie", this); enabled = false; return; }
        StanTeraz = Stan.Czeka; Graj("Idle", true);
        domTrenera = transform.position; domObrot = transform.rotation;
        if (!twarz) twarz = GetComponentInChildren<BraxObozTwarzRuch>(true);
        twarzBraxa = BraxObozTwarzRuch.Znajdz("BRAX"); twarzNyxy = BraxObozTwarzRuch.Znajdz("NYXA");
        glosTrenera = BraxObozGlosy.Zrodlo(gameObject, 45f * K); if (twarz) twarz.glos = glosTrenera;
        if (gracz) { glosBraxa = BraxObozGlosy.Zrodlo(gracz.gameObject, 30f * K); if (twarzBraxa) twarzBraxa.glos = glosBraxa; }
        if (nyxa) { glosNyxy = BraxObozGlosy.Zrodlo(nyxa.gameObject, 30f * K); if (twarzNyxy) twarzNyxy.glos = glosNyxy; }
        if (nyxa) { nyxaStart = nyxa.transform.position; domTurniejowy = nyxa.dom; }
        brax = gracz ? gracz.GetComponent<BraxObozZawodnik>() : null;
        if (TrybLigi)
        {
            if (!rozmowy) rozmowy = GetComponent<BraxObozRozmowy>();
            if (!rozmowy) rozmowy = gameObject.AddComponent<BraxObozRozmowy>();
        }
        else Zbiorka();
        Debug.Log("BRAXHORN_OBOZ_TRENER gotowy: worków " + worki.Length + ", tarcze " + saTarcze + ", ringów " + ringi.Length);
    }

    // ---------------- ZBIÓRKA NA STARCIE (2.12 noc, film właściciela IMG_3339: „Gdzie jest Nyxa?”) ----------------
    // Było: Nyxa stała przy hali turniejowej ~100 m od Braxa, a trener wydawał polecenie, zanim jej dane Areny się
    // wczytały (Idz → false) — Nyxa nigdy nie przybiegała. Teraz od pierwszej klatki: Nyxa stoi obok trenera, Brax
    // stoi przodem do nich, kamera za jego plecami (oboje w kadrze), a trener czeka, aż zawodnicy są gotowi.
    BraxObozZawodnik brax;
    bool zawodnicyByli;
    public static readonly float[] BokiZbiorki = { 1.7f, -1.7f, 2.4f, -2.4f, 3.1f, -3.1f };

    int dzienZbiorki,obozZbiorki;
    void Zbiorka()
    {
        if (!gracz) return;
        dzienZbiorki=BraxObozPlan.Dzien;obozZbiorki=BraxObozPlan.Oboz;
        if (TrybLigi)
        {
            if (!rozmowy) rozmowy = gameObject.AddComponent<BraxObozRozmowy>();
            rozmowy.Przerwij(); PrzerwijStareGlosy();
            planLigi = odprawaLigi = false;
            if (!walka.liga.Zbiorka(transform))
            {
                powtorZbiorkiPo = Time.time + 2f;
                return;
            }
            odprawaLigi = true; napisGestu = "";
            StanTeraz = Stan.Mowi;
            rozmowy.RozpocznijZbiorke(transform, walka.liga, gracz);
            for (int i = 0; i < BraxObozPlan.Liga.N; i++)
                rozmowy.Przydzial(i,BraxObozPlan.WerdyktyCzekaja
                    ? "PIĘĆ DNI PRÓB ZA NAMI · TABLICA WYNIKÓW: WERDYKTY KATEGORII I PARY WALK · POTWIERDŹ PRZED TURNIEJEM"
                    : walka.liga.Przydzial(i));
            return;
        }
        bool obok = nyxa && MiejsceObok(out var p) && nyxa.Postaw(p, gracz.transform.position);
        Debug.Log("BRAXHORN_OBOZ_TRENER zbiórka: Nyxa " + (!nyxa ? "brak" : obok ? (nyxa.transform.position - transform.position).magnitude.ToString("0.0") + " j. od trenera" : "BEZ WOLNEGO MIEJSCA OBOK TRENERA"));
    }

    /// Gdy zasłona wczytywania znika: Brax przodem do trenera i Nyxy, kamera za jego plecami (oboje w kadrze).
    void BraxPrzodemDoZbiorki()
    {
        var doTrenera = transform.position - gracz.transform.position; doTrenera.y = 0f;
        if (doTrenera.sqrMagnitude < .25f || doTrenera.magnitude > zasiegRozmowy * 2f) return;   // Brax gdzie indziej (ring, lina…)
        gracz.TravelTo(gracz.transform.position, Mathf.Atan2(-doTrenera.x, -doTrenera.z) * Mathf.Rad2Deg);   // kamera za plecami Braxa
        Debug.Log("BRAXHORN_OBOZ_TRENER zbiórka: Brax " + doTrenera.magnitude.ToString("0.0") + " j. od trenera, przodem do niego, kamera za plecami");
    }

    /// Wolne miejsce obok trenera (prawy bok, potem lewy, dalej), na gruncie, bez kolizji z bryłami.
    bool MiejsceObok(out Vector3 miejsce)
    {
        miejsce = Vector3.zero;
        foreach (var bok in BokiZbiorki)
        {
            var p = transform.position + transform.right * (bok * K);
            p.y = transform.position.y + 1.2f * K;
            if (!Physics.Raycast(p, Vector3.down, out RaycastHit g, 3f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue;
            p.y = g.point.y;
            if (Physics.CheckCapsule(p + Vector3.up * (.45f * K), p + Vector3.up * (1.5f * K), .3f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue;
            miejsce = p; return true;
        }
        return false;
    }

    /// Trener mówi i wydaje polecenia dopiero, gdy Brax (i Nyxa, najwyżej 40 s) mają wczytane dane Areny.
    bool ZawodnicyGotowi()
    {
        if (BraxObozPrzyciski.Wczytuje) return false;
        if (brax && !brax.Gotowy) return false;
        if (nyxa && !nyxa.Gotowa && Time.timeSinceLevelLoad < BraxObozPrzyciski.NyxaMaksCzekania) return false;
        if (!zawodnicyByli) { zawodnicyByli = true; Zbiorka(); stanDo = Mathf.Max(stanDo, Time.time + 1.5f); BraxPrzodemDoZbiorki(); }   // chwila na rozejrzenie się
        return true;
    }

    // ---------------- zdarzenia z gry ----------------
    void Worek(BraxWorek w, bool kop)
    {
        if (TrybLigi)
        {
            if (!planLigi || odprawaLigi || BraxObozPlan.DzienTurniejowy) return;
            ostatniRuch = Time.time; trafienia++; if (kop) kopniecia++;
            if (trafienia % 5 == 0 && Time.time >= mowaDo)
            {
                string[] komentarze = { "MOCNIEJ, Z BIODRA!", "TAK! RĘCE WRACAJĄ DO GARDY!", "ODDYCHAJ PRZY CIOSIE!", "SERIA! RAZ-DWA-HAK!" };
                Powiedz("TRENER: " + Los(komentarze), 2.5f, "Talk2");
            }
            return;
        }
        if (StanTeraz != Stan.Pilnuje) return;
        ostatniRuch = Time.time;
        if (ZadanieTeraz != Zadanie.Worki) { Blad("NIE WORKI, BRAX! MIAŁO BYĆ: " + Nazwy[(int)ZadanieTeraz]); return; }
        if (BraxMinigra.Trwa) return;
        trafienia++; if (kop) kopniecia++;
        if (trafienia % 5 == 0 && trafienia < CelTrafien && Time.time >= mowaDo)
            Powiedz("TRENER: " + (los.Next(3) == 0 ? "DOBRZE! JESZCZE " + (CelTrafien - trafienia) + "!" : Los(BraxObozKwestie.DopingWorki)), 2.4f, "Talk2");
        if (trafienia >= CelTrafien && kopniecia < CelKopniec && Time.time - ostatnieUpomnienie > 6f)
        { ostatnieUpomnienie = Time.time; Powiedz("TRENER: DOŁÓŻ KOPNIĘCIA — " + kopniecia + "/" + CelKopniec, 3.5f, "Talk2"); }
        if (trafienia >= CelTrafien && kopniecia >= CelKopniec) skonczone = true;
    }
    void MinigraStart(BraxMinigra.Rodzaj rodzaj, string tytul)
    {
        if (TrybLigi)
        {
            ostatniRuch = Time.time;
            tarczeLigi = rodzaj == BraxMinigra.Rodzaj.Tarcze;
            if (tarczeLigi) { ciosy = dobreCiosy = doping = 0; }
            return;
        }
        if (StanTeraz != Stan.Pilnuje) return;
        ostatniRuch = Time.time;
        if (ZadanieTeraz != Zadanie.Tarcze || rodzaj != BraxMinigra.Rodzaj.Tarcze)
            Blad("NIE TO ĆWICZENIE, BRAX! MIAŁO BYĆ: " + Nazwy[(int)ZadanieTeraz]);
    }
    void Cios(int krok, int wybor, bool zgodny)
    {
        if (TrybLigi)
        {
            if (!tarczeLigi || !planLigi) return;
            ostatniRuch = Time.time; ciosy++; if (zgodny) dobreCiosy++;
            if (Time.time < mowaDo || Time.time - ostatnieUpomnienie < 4f) return;
            if (!zgodny)
            {
                ostatnieUpomnienie = Time.time;
                Powiedz("TRENER: " + Los("SŁUCHAJ, CO WOŁAM!", "NIE TO! SKUP SIĘ!", "WOŁAM JEDNO, BIJESZ DRUGIE!"), 2.2f, "Shout");
            }
            else if (++doping % 4 == 0) Powiedz("TRENER: " + Los(BraxObozKwestie.DopingTarczeDobrze), 2f, "Talk");
            return;
        }
        if (StanTeraz != Stan.Pilnuje || ZadanieTeraz != Zadanie.Tarcze) return;
        ostatniRuch = Time.time; ciosy++; if (zgodny) dobreCiosy++;
        if (Time.time >= mowaDo && Time.time - ostatnieUpomnienie > 4f)
        {
            if (!zgodny) { ostatnieUpomnienie = Time.time; Powiedz("TRENER: " + Los(BraxObozKwestie.DopingTarczeZle), 2.2f, "Shout"); }
            else if (++doping % 4 == 0) Powiedz("TRENER: " + Los(BraxObozKwestie.DopingTarczeDobrze), 2f, "Talk");
        }
    }
    void MinigraKoniec(float wynik)
    {
        if (TrybLigi)
        {
            ostatniRuch = Time.time;
            if (!tarczeLigi) return;
            tarczeLigi = false;
            if (wynik < 0f) { Powiedz("TRENER: " + Los("ŹLE. JESZCZE RAZ TO SAMO."), 3f, "Shout"); return; }
            if (ciosy == 0) return;
            OstatniaOcena = Ocena(Zadanie.Tarcze, 0, 0, 0f, Mathf.Clamp01(wynik), -1);
            Powiedz("TRENER: " + Los(wynik >= .75f ? "WZOROWO. TAK SIĘ TRENUJE." : "MOŻE BYĆ. ALE STAĆ CIĘ NA WIĘCEJ."), 4f, wynik >= .75f ? "Wave2" : "Talk2");
            return;
        }
        if (StanTeraz != Stan.Pilnuje || ZadanieTeraz != Zadanie.Tarcze) return;
        ostatniRuch = Time.time;
        if (wynik < 0f) { bledy++; ciosy = dobreCiosy = 0; Powiedz("TRENER: PRZERWAŁEŚ TARCZE — JESZCZE RAZ, DO KOŃCA", 4f, "Shout"); return; }
        if (ciosy == 0) return;                      // inna minigra niż tarcze skończyła się w czasie tego polecenia
        celnosc = Mathf.Clamp01(wynik); skonczone = true;
    }
    void WalkaKoniec(BraxObozWalka.Rodzaj rodzaj, int kto)
    {
        if (TrybLigi)
        {
            if (!sedzia) return;
            PrzerwijStareGlosy();
            werdyktLigi = kto < 0 ? "WYNIK WALKI · REMIS" : "WYNIK WALKI · WYGRYWA " + BraxLigaTabela.Imiona[kto == 0 ? walczacyGracz : walczacyRywal];
            werdyktDo = Time.time + 10f;
            Powiedz("SĘDZIA: " + Los(kto < 0 ? "KONIEC! REMIS!" : "O TO CHODZIŁO. ZAPAMIĘTAJ TO UCZUCIE."), 4.5f, "Point");
            OdpowiedzLigi(0f, walczacyRywal, kto < 0 ? "JASNE!" : kto == 1 ? "MOŻE JUTRO, MISTRZU." : "NIE CIESZ SIĘ ZA BARDZO.",
                kto < 0 ? "LECIMY!" : kto == 1 ? "MÓWIŁEM, ŻE TO MÓJ DZIEŃ." : "TYM RAZEM TWOJE.");
            OdpowiedzLigi(.1f, walczacyGracz, kto < 0 ? "JESTEM GOTOWA!" : kto == 0 ? "MOŻE JUTRO, MISTRZU." : "NIE CIESZ SIĘ ZA BARDZO.",
                kto < 0 ? "NASTĘPNA RUNDA?" : kto == 0 ? "MÓWIŁEM, ŻE TO MÓJ DZIEŃ." : "TYM RAZEM TWOJE.");
            sedzia = false; wrocDoDomu = true;
            ostatniRuch = Time.time;
            return;
        }
        if (sedzia)
        {
            ostatniaKwestia = BraxObozKwestie.SedziaKoniec[kto == 0 ? 0 : kto == 1 ? 1 : 2];
            Powiedz("SĘDZIA: " + ostatniaKwestia, 4.5f, "Point");
            if (kto == 0) { Odpowiedz(1.6f, "NYXA: " + Los(BraxObozKwestie.NyxaPrzegrala), twarzNyxy, 1.6f); Odpowiedz(3.4f, "BRAX: " + Los(BraxObozKwestie.BraxWygral), twarzBraxa, 1.4f); }
            else if (kto == 1) { Odpowiedz(1.6f, "NYXA: " + Los(BraxObozKwestie.NyxaWygrala), twarzNyxy, 1.4f); Odpowiedz(3.4f, "BRAX: " + Los(BraxObozKwestie.BraxPrzegral), twarzBraxa, 1.4f); }
        }
        if (StanTeraz != Stan.Pilnuje) return;
        ostatniRuch = Time.time;
        if (ZadanieTeraz != Zadanie.Sparing) { Blad("NIE RING, BRAX! MIAŁO BYĆ: " + Nazwy[(int)ZadanieTeraz]); return; }
        if (rodzaj == BraxObozWalka.Rodzaj.Turniej) return;
        zwyciezca = kto; skonczone = true;
    }
    void Blad(string tekst)
    {
        if (Time.time - ostatnieUpomnienie < 6f) return;
        ostatnieUpomnienie = Time.time; bledy++;
        Powiedz("TRENER: " + tekst, 4f, "Shout");
        Debug.Log("BRAXHORN_OBOZ_TRENER poprawia: " + tekst);
    }

    // ---------------- pętla ----------------
    void Update()
    {
        if (!gracz) return;
        SynchronizujPauze();
        if (pauza) return;
        if (!gracz || !gracz.ready || BraxEkranStartowy.Czeka || !ZawodnicyGotowi()) return;
        if((dzienZbiorki!=BraxObozPlan.Dzien||obozZbiorki!=BraxObozPlan.Oboz)&&!BraxObozWalka.Trwa)
        {
            if (rozmowy) rozmowy.Przerwij();
            PrzerwijStareGlosy();
            if (TrybLigi) walka.liga.ZatrzymajZajecia();
            planLigi = odprawaLigi = tarczeLigi = pochwaloneZadania = zamknietyDzien = false;
            trafienia = kopniecia = ciosy = dobreCiosy = 0;
            sedzia=wrocDoDomu=false;kwestie.Clear();stanDo=0f;ostatnieWolanie=-60f;
            StanTeraz=Stan.Czeka;transform.SetPositionAndRotation(domTrenera,domObrot);
            if(nyxa){nyxa.Stoj();nyxa.dom=domTurniejowy;}
            Zbiorka();BraxPrzodemDoZbiorki();
        }
        float dt = Mathf.Min(Time.deltaTime, .05f);
        if (TrybLigi && odprawaLigi) { OdprawaLigi(dt); return; }
        if (rozmowy && rozmowy.Trwa) { GestRozmowy(dt); return; }
        Kwestie();
        if (sedzia)
        {
            if (walka && walka.Aktywna) { Sedziuj(dt); return; }
            sedzia = false; wrocDoDomu = true;
        }
        if (wrocDoDomu && !Widac() && (gracz.transform.position - transform.position).magnitude > 6f * K)
        {
            wrocDoDomu = false;
            transform.position = domTrenera; transform.rotation = domObrot;          // poza kadrem, bez przechodzenia przez przedmioty
        }
        bool zajety = BraxMinigra.Trwa || BraxObozWalka.Trwa || walka && walka.Aktywna;
        if (grany != "Idle" && Time.time >= klipDo) Graj("Idle", true);
        if (TrybLigi)
        {
            if (!planLigi && Time.time >= powtorZbiorkiPo) { Zbiorka(); return; }
            DzienLigi(dt, zajety || BraxObozWyscig.Trwa || BraxObozBieznia.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa);
            return;
        }
        Vector3 doGracza = gracz.transform.position - transform.position; doGracza.y = 0f;

        switch (StanTeraz)
        {
            case Stan.Czeka:
                Obroc(gracz.transform.position, dt);
                if (zajety || Time.time < stanDo) break;
                if (BraxObozPlan.DzienTurniejowy)
                {
                    if (doGracza.magnitude <= zasiegRozmowy && Time.time - ostatnieWolanie > 20f)
                    { ostatnieWolanie = Time.time; Powiedz("TRENER: " + BraxObozPlan.NastepnaWalka, 5f, "Point"); }
                    break;
                }
                if (doGracza.magnitude <= zasiegRozmowy) Polecenie();
                else if (Time.time - ostatnieWolanie > 25f && doGracza.magnitude < 60f * K)
                {
                    ostatnieWolanie = Time.time;
                    Powiedz("TRENER WOŁA: " + Los(BraxObozKwestie.Zbiorka) + " DOSTANIECIE ZADANIE", 4f, "Wave");
                    if (nyxa && nyxa.Idz(transform.position + transform.right * (1.7f * K), transform.position)) Odpowiedz(1.8f, "NYXA: " + Los(BraxObozKwestie.NyxaBiegne), twarzNyxy, 1.2f);
                }
                break;

            case Stan.Mowi:
                if (!wskazal && Time.time >= stanDo - 1.9f) { wskazal = true; Graj(kolejne % 2 == 0 ? "Point" : "Point2", false); }
                if (wskazal) Obroc(Stanowisko(), dt); else Obroc(gracz.transform.position, dt);
                if (Time.time >= stanDo) { StanTeraz = Stan.Pilnuje; start = ostatniRuch = Time.time; }
                break;

            case Stan.Pilnuje:
                Obroc(gracz.transform.position, dt);
                if (skonczone) { Ocen(); break; }
                if (zajety) { ostatniRuch = Time.time; break; }
                if (Time.time - ostatniRuch > PonaglenieCo)
                {
                    ostatniRuch = Time.time; ponaglenia++;
                    Powiedz("TRENER: " + Los(BraxObozKwestie.Ponaglenie) + " " + (ZadanieTeraz == Zadanie.Sparing ? "SPARING CZEKA" : Nazwy[(int)ZadanieTeraz] + " CZEKAJĄ"), 4f, "Shout");
                    Debug.Log("BRAXHORN_OBOZ_TRENER ponagla: " + Nazwy[(int)ZadanieTeraz] + " nr " + ponaglenia);
                }
                break;

            case Stan.Ocenia:
                Obroc(gracz.transform.position, dt);
                if (ocenaOd < 0f) { if (!zajety) { ocenaOd = Time.time; mowaDo = Time.time + 7f; } break; }   // napis czeka na koniec ekranu wyniku
                if (Time.time - ocenaOd >= 7f) { StanTeraz = Stan.Czeka; stanDo = Time.time + 2.5f; }
                break;
        }
    }

    void OdprawaLigi(float dt)
    {
        if (rozmowy && rozmowy.Trwa) { GestRozmowy(dt); return; }
        odprawaLigi = false; planLigi = true;
        walka.liga.ZakonczZbiorke();
        walka.liga.RozdzielGrupe();
        StanTeraz = Stan.Pilnuje;
        start = ostatniRuch = ostatnieWolanie = Time.time;
        Polecen += BraxObozPlan.Liga.N;
        napisGestu = ""; Graj("Idle", true);
    }

    void GestRozmowy(float dt)
    {
        if (!rozmowy) return;
        int i = rozmowy.MowiTrener ? rozmowy.Adresat : rozmowy.MowiZawodnik;
        Transform doKogo = i >= 0 && TrybLigi ? walka.liga.Aktor(i) : gracz.transform;
        if (doKogo) Obroc(doKogo.position, dt);
        if (napisGestu != rozmowy.Napis)
        {
            napisGestu = rozmowy.Napis;
            if (rozmowy.MowiTrener) Graj(i < 0 ? "Wave" : i % 2 == 0 ? "Talk" : "Talk2", false);
            else Graj("Idle", true);
        }
        else if (grany != "Idle" && Time.time >= klipDo) Graj("Idle", true);
    }

    void DzienLigi(float dt, bool zajety)
    {
        if (!planLigi) return;
        StanTeraz = Stan.Pilnuje;
        if (zajety) { ostatniRuch = Time.time; return; }
        if ((gracz.transform.position - transform.position).sqrMagnitude > zasiegRozmowy * zasiegRozmowy) return;
        Obroc(gracz.transform.position, dt);
        if (BraxObozGlosy.MowiKtos || kwestie.Count > 0 || Time.time < mowaDo) return;
        if (BraxObozPlan.DzienTurniejowy)
        {
            // No matches being available also means verdicts can be awaiting
            // review. Only the board acknowledges them; do not announce bedtime.
            if(BraxObozPlan.WerdyktyCzekaja)
            {
                if(Time.time-ostatnieWolanie>35f)
                {
                    ostatnieWolanie=Time.time;
                    Powiedz("TRENER: "+Los("WZOROWO. TAK SIĘ TRENUJE."),4f,"Point");
                }
                return;
            }
            if (BraxObozPlan.DzisWalki && Time.time - ostatnieWolanie > 35f)
            {
                ostatnieWolanie = Time.time;
                Powiedz("TRENER: " + Los("NIE ŚPIMY! RUCHY!"), 3f, "Point");
            }
            else if (!BraxObozPlan.DzisWalki && !zamknietyDzien)
            {
                zamknietyDzien = true;
                rozmowy.ZakonczenieDnia();
            }
            return;
        }
        if (BraxObozPlan.ZadaniaDniaWykonane)
        {
            if (!pochwaloneZadania)
            {
                pochwaloneZadania = true;
                Powiedz("TRENER: " + Los("WZOROWO. TAK SIĘ TRENUJE."), 4f, "Wave2");
                return;
            }
            if (BraxObozPlan.SparingiDzis >= BraxObozPlan.WymaganeSparingi)
            {
                if (!zamknietyDzien) { zamknietyDzien = true; rozmowy.ZakonczenieDnia(); }
            }
            else if (BraxObozPlan.MoznaSparowac && Time.time - ostatnieWolanie > 25f)
            {
                ostatnieWolanie = Time.time;
                Powiedz("TRENER: " + Los("DO RINGU! SPARING, ALE Z GŁOWĄ — GARDA CAŁY CZAS"), 4f, "Point");
            }
            return;
        }
        if (Time.time - ostatniRuch > 50f && Time.time - ostatnieWolanie > 50f)
        {
            ostatnieWolanie = Time.time;
            Powiedz("TRENER: " + Los("NIE ŚPIMY! RUCHY!", "JEST ROBOTA DO ZROBIENIA. NIE ODPUSZCZAJ."), 4f, "Talk2");
        }
    }

    void SynchronizujPauze()
    {
        if (pauza == gracz.Paused) return;
        pauza = gracz.Paused;
        if (klipy) foreach (AnimationState s in klipy) s.speed = pauza ? 0f : 1f;
        if (!rozmowy || !rozmowy.Trwa)
        {
            PauzaGlosu(glosTrenera); PauzaGlosu(glosBraxa); PauzaGlosu(glosNyxy);
            if (glosOdpowiedzi != glosBraxa && glosOdpowiedzi != glosNyxy) PauzaGlosu(glosOdpowiedzi);
        }
        if (pauza) { pauzaOd = Time.time; return; }
        float d = Mathf.Max(0f, Time.time - pauzaOd);
        mowaDo += d; odpowiedzDo += d; odpowiedzPo += d; stanDo += d; sedziaNastepne += d;
        ostatniRuch += d; ostatnieWolanie += d; ostatnieUpomnienie += d; start += d;
        powtorZbiorkiPo += d; werdyktDo += d;
        if (klipDo < float.MaxValue) klipDo += d;
        if (ocenaOd >= 0f) ocenaOd += d;
        for (int i = 0; i < kwestie.Count; i++) { var k = kwestie[i]; k.kiedy += d; kwestie[i] = k; }
    }

    void PauzaGlosu(AudioSource glos)
    {
        if (!glos) return;
        if (pauza) glos.Pause(); else glos.UnPause();
    }

    void PrzerwijStareGlosy()
    {
        kwestie.Clear();
        if (glosTrenera) glosTrenera.Stop();
        if (glosBraxa) glosBraxa.Stop();
        if (glosNyxy) glosNyxy.Stop();
        if (glosOdpowiedzi) glosOdpowiedzi.Stop();
        mowa = odpowiedz = werdyktLigi = "";
        mowaDo = odpowiedzDo = odpowiedzPo = werdyktDo = 0f;
        ostatniaKwestia = null;
    }

    void Polecenie()
    {
        if (TrybLigi) return;
        var z = (Zadanie)(kolejne % 3);
        string dopisek = "";
        if (z == Zadanie.Tarcze && !saTarcze) { z = Zadanie.Worki; dopisek = " (TARCZ DZIŚ NIE MA)"; }
        if (z == Zadanie.Sparing && (ringi.Length == 0 || !BraxStatystyki.MaEnergie())) { z = Zadanie.Worki; dopisek = " (" + Los(BraxObozKwestie.BrakEnergii) + ")"; }
        if (z == Zadanie.Worki && worki.Length == 0) { Debug.LogWarning("BRAXHORN_OBOZ_TRENER brak worków — bez polecenia"); stanDo = Time.time + 30f; return; }
        ZadanieTeraz = z; Polecen++;
        trafienia = kopniecia = ciosy = dobreCiosy = bledy = ponaglenia = 0; celnosc = -1f; zwyciezca = -2; skonczone = false; wskazal = false;
        string tekst = Los(z == Zadanie.Worki ? BraxObozKwestie.Worki : z == Zadanie.Tarcze ? BraxObozKwestie.Tarcze : BraxObozKwestie.Sparing);
        if (powtorka) tekst = "JESZCZE RAZ. " + tekst;
        Powiedz("TRENER: " + tekst + dopisek, 6f, kolejne % 2 == 0 ? "Talk" : "Talk2");
        StanTeraz = Stan.Mowi; stanDo = Time.time + 4.6f; doping = 0;
        Odpowiedz(2.6f, "NYXA: " + Los(BraxObozKwestie.NyxaTak), twarzNyxy, 1.4f);
        Odpowiedz(4.3f, "BRAX: " + Los(BraxObozKwestie.BraxTak), twarzBraxa, 1.3f);
        if (z == Zadanie.Sparing)
        {
            Odpowiedz(6.2f, "BRAX: " + Los(BraxObozKwestie.BraxZaczepka), twarzBraxa, 1.6f);
            Odpowiedz(8.2f, "NYXA: " + Los(BraxObozKwestie.NyxaZaczepka), twarzNyxy, 1.5f);
        }
        WyslijNyxe(z);
        Debug.Log("BRAXHORN_OBOZ_TRENER polecenie nr " + Polecen + ": " + Nazwy[(int)z] + (powtorka ? " (powtórka)" : ""));
    }

    /// <summary>Ocena 1–6 z policzonych zdarzeń. Publiczna i bez stanu gry — liczy ją też test.</summary>
    public static int Ocena(Zadanie z, int bledy, int ponaglenia, float czas, float celnosc, int zwyciezca)
    {
        int o = 6 - Mathf.Max(0, bledy) - Mathf.Max(0, ponaglenia);
        if (z == Zadanie.Worki) { if (czas > WorkiSzybko) o--; if (czas > WorkiWolno) o--; }
        else if (z == Zadanie.Tarcze) { if (celnosc < .75f) o--; if (celnosc < .5f) o--; }
        else if (zwyciezca == 1) o--;
        return Mathf.Clamp(o, 1, 6);
    }
    public static string Slowo(int ocena)
    {
        return ocena >= 6 ? "WZOROWO" : ocena == 5 ? "DOBRZE" : ocena == 4 ? "MOŻE BYĆ" : ocena == 3 ? "SŁABO — STAĆ CIĘ NA WIĘCEJ" : "ŹLE. JESZCZE RAZ TO SAMO";
    }

    void Ocen()
    {
        float czas = Time.time - start;
        int o = Ocena(ZadanieTeraz, bledy, ponaglenia, czas, celnosc, zwyciezca);
        string co = ZadanieTeraz == Zadanie.Worki ? trafienia + " TRAFIEŃ, " + kopniecia + " KOPNIĘĆ W " + Czas(czas)
            : ZadanieTeraz == Zadanie.Tarcze ? "CELNOŚĆ " + Mathf.RoundToInt(celnosc * 100f) + " %" + (ciosy > dobreCiosy ? ", POMYLONE CIOSY: " + (ciosy - dobreCiosy) : "")
            : zwyciezca == 0 ? "WYGRYWASZ" : zwyciezca == 1 ? "WYGRYWA NYXA" : "REMIS";
        string uwagi = (bledy > 0 ? " · ZŁE STANOWISKO ×" + bledy : "") + (ponaglenia > 0 ? " · PONAGLANY ×" + ponaglenia : "");
        Powiedz("TRENER: OCENA " + o + "/6 · " + Nazwy[(int)ZadanieTeraz] + ": " + co + uwagi + " · " + Slowo(o) + " " +
                Los(o >= 5 ? BraxObozKwestie.Pochwala : o >= 3 ? BraxObozKwestie.Srednio : BraxObozKwestie.Krytyka), 7f, o >= 5 ? "Wave2" : o >= 3 ? "Talk2" : "Shout");
        OstatniaOcena = o; powtorka = o <= 2; if (!powtorka) kolejne++;
        if (o >= 5) { Odpowiedz(3.2f, "NYXA: " + Los(BraxObozKwestie.NyxaChwali), twarzNyxy, 1.4f); Odpowiedz(5f, "BRAX: " + Los(BraxObozKwestie.BraxZadowolony), twarzBraxa, 1.3f); }
        else if (o <= 2) Odpowiedz(3.2f, "BRAX: " + Los(BraxObozKwestie.BraxPoprawie), twarzBraxa, 1.3f);
        StanTeraz = Stan.Ocenia; ocenaOd = -1f; skonczone = false;
        Debug.Log("BRAXHORN_OBOZ_TRENER ocena " + o + "/6 · " + Nazwy[(int)ZadanieTeraz] + " · " + co + uwagi);
    }

    static string Czas(float s) { int t = Mathf.Max(0, Mathf.RoundToInt(s)); return (t / 60) + ":" + (t % 60).ToString("00"); }

    /// <summary>Stanowisko bieżącego polecenia: najbliższy graczowi worek / mata tarcz / najbliższy ring.</summary>
    public Vector3 Stanowisko()
    {
        if (ZadanieTeraz == Zadanie.Tarcze && saTarcze) return punktTarcz;
        var lista = ZadanieTeraz == Zadanie.Sparing ? ringi : worki;
        Vector3 skad = gracz ? gracz.transform.position : transform.position, naj = transform.position; float d = float.MaxValue;
        foreach (var t in lista)
        {
            if (!t) continue;
            float x = (t.position - skad).sqrMagnitude; if (x < d) { d = x; naj = t.position; }
        }
        return naj;
    }

    // ---------------- zawodnicy: Nyxa na stanowisko, odpowiedzi ----------------
    void WyslijNyxe(Zadanie z)
    {
        if (!nyxa) return;
        if (domTurniejowy) nyxa.dom = domTurniejowy;
        if (z == Zadanie.Tarcze && saTarcze) { nyxa.Idz(punktNyxy, punktTarcz); return; }
        if (z == Zadanie.Sparing)
        {
            var ring = NajblizszyRing();
            if (ring)
            {
                nyxa.dom = ring;                                                       // AKCJA przy niej = walka w tym ringu
                nyxa.Idz(ring.transform.position + ring.transform.right * (ring.polowa * .45f), ring.transform.position);
                return;
            }
        }
        if (CelPrzyWorku(out var cel, out var worek)) nyxa.Idz(cel, worek, true);   // trening w cieniu obok worków
    }

    BraxObozMiejsceWalki NajblizszyRing()
    {
        Vector3 skad = gracz ? gracz.transform.position : transform.position;
        BraxObozMiejsceWalki naj = null; float d = float.MaxValue;
        foreach (var t in ringi)
        {
            var m = t ? t.GetComponent<BraxObozMiejsceWalki>() : null;
            if (!m) continue;
            float x = (t.position - skad).sqrMagnitude; if (x < d) { d = x; naj = m; }
        }
        return naj;
    }

    /// Wolne miejsce 1,9 m od drugiego najbliższego worka (pierwszy jest dla Braxa) — Nyxa bije w powietrze, nie w worek.
    bool CelPrzyWorku(out Vector3 cel, out Vector3 worek)
    {
        cel = worek = Vector3.zero;
        Vector3 skad = gracz ? gracz.transform.position : transform.position;
        Transform w1 = null, w2 = null; float d1 = float.MaxValue, d2 = float.MaxValue;
        foreach (var t in worki)
        {
            if (!t) continue;
            float x = (t.position - skad).sqrMagnitude;
            if (x < d1) { w2 = w1; d2 = d1; w1 = t; d1 = x; } else if (x < d2) { w2 = t; d2 = x; }
        }
        var w = w2 ? w2 : w1;
        if (!w) return false;
        worek = w.position;
        for (int i = 0; i < 8; i++)
        {
            var kier = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            var p = w.position + kier * (1.9f * K);
            // punkt worka to hak w belce (wysoko, czasem pod dachem) — grunt szukany od wysokości gracza, nie od haka
            p.y = (gracz ? gracz.transform.position.y : w.position.y - 1.8f * K) + 1.2f * K;
            if (!Physics.Raycast(p, Vector3.down, out RaycastHit g, 3f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue;
            p.y = g.point.y;
            if (Physics.CheckCapsule(p + Vector3.up * (.45f * K), p + Vector3.up * (1.5f * K), .3f * K, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue;
            if (gracz && (gracz.transform.position - p).sqrMagnitude < (1.4f * K) * (1.4f * K)) continue;
            cel = p; return true;
        }
        return false;
    }

    void Odpowiedz(float za, string tekst, BraxObozTwarzRuch kto, float sekundy)
    {
        kwestie.Add(new Kwestia { kiedy = Time.time + za, tekst = tekst, twarz = kto, sekundy = sekundy, uczestnik = -1 });
    }

    void OdpowiedzLigi(float za, int uczestnik, string kobieta, string mezczyzna)
    {
        if (uczestnik < 0 || uczestnik >= BraxLigaTabela.Id.Length) return;
        string profil = BraxObozRozmowy.ProfilGlosu(uczestnik);
        kwestie.Add(new Kwestia { kiedy = Time.time + za, uczestnik = uczestnik, profil = profil,
            tekst = BraxLigaTabela.Imiona[uczestnik] + ": " + (profil == "NYXA" ? kobieta : mezczyzna), sekundy = 2f });
    }

    void Kwestie()
    {
        if (BraxObozGlosy.MowiKtos || Time.time < odpowiedzPo || (rozmowy && rozmowy.Trwa)) return;
        int pierwsza = -1;
        for (int i = 0; i < kwestie.Count; i++)
            if (Time.time >= kwestie[i].kiedy && (pierwsza < 0 || kwestie[i].kiedy < kwestie[pierwsza].kiedy)) pierwsza = i;
        if (pierwsza >= 0)
        {
            var k = kwestie[pierwsza]; kwestie.RemoveAt(pierwsza);
            odpowiedz = k.uczestnik >= 0 ? k.tekst : BraxObozPlan.Podpis(k.tekst);
            odpowiedzDo = Time.time + k.sekundy + 1.2f;
            int dwukropek = k.tekst.IndexOf(": ", System.StringComparison.Ordinal);
            string kto = k.uczestnik >= 0 ? k.profil : dwukropek > 0 ? k.tekst.Substring(0, dwukropek) : "";
            AudioSource zrodlo = kto == "NYXA" ? glosNyxy : glosBraxa;
            if (k.uczestnik >= 0 && TrybLigi)
            {
                var aktor = walka.liga.Aktor(k.uczestnik);
                if (!aktor || !aktor.gameObject.activeInHierarchy) return;
                zrodlo = BraxObozGlosy.Zrodlo(aktor.gameObject, 30f * K);
                k.twarz = aktor.GetComponentInChildren<BraxObozTwarzRuch>(true);
                if (k.twarz) k.twarz.glos = zrodlo;
            }
            float nagranie = odpowiedz!=k.tekst ? 0f : BraxObozGlosy.Mow(kto, dwukropek > 0 ? k.tekst.Substring(dwukropek + 2) : k.tekst, zrodlo);
            glosOdpowiedzi = zrodlo;
            if (nagranie > 0f) odpowiedzDo = Mathf.Max(odpowiedzDo, Time.time + nagranie + .8f);
            if (k.twarz) k.twarz.Mow(nagranie > 0f ? nagranie : k.sekundy);
            odpowiedzPo = Time.time + (nagranie > 0f ? nagranie : k.sekundy) + .35f;
        }
    }

    string Los(params string[] warianty) { return ostatniaKwestia = warianty.Length == 0 ? "" : warianty[los.Next(warianty.Length)]; }

    // ---------------- sędzia ----------------
    void WalkaStart(BraxObozMiejsceWalki m, BraxObozWalka.Rodzaj r)
    {
        if (!m || !gracz) return;
        if (rozmowy) rozmowy.Przerwij();
        PrzerwijStareGlosy();
        if (TrybLigi)
        {
            walka.liga.ZakonczZbiorke();
            odprawaLigi = false;
            walczacyGracz = BraxObozPlan.Liga.zawodnik;
            walczacyRywal = BraxObozPlan.Liga.partner;
        }
        sedzia = true; wrocDoDomu = false; ringSedziego = m;
        transform.position = MiejsceSedziego(m);
        var naPare = m.transform.position - transform.position; naPare.y = 0f;
        if (naPare.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(naPare);
        Powiedz("SĘDZIA: " + (r == BraxObozWalka.Rodzaj.Turniej ? "WALKA TURNIEJOWA! " : r == BraxObozWalka.Rodzaj.Sparing ? "SPARING! " : "TRENING! ") +
                Los(BraxObozKwestie.SedziaStart), 3f, "Shout");
        sedziaNastepne = Time.time + 8f;
        Debug.Log("BRAXHORN_OBOZ_TRENER sędzia: " + m.nazwa + " · " + r);
    }

    /// Behind the fight plane, near the rear edge rather than within punch range.
    static Vector3 MiejsceSedziego(BraxObozMiejsceWalki m)
    {
        float z = Mathf.Max(.65f*K,Mathf.Min(2.45f*K,Mathf.Min(m.polowa,m.obszar.y)-.45f*K));
        var p = m.transform.position + m.transform.forward * z;
        if (Physics.Raycast(p + Vector3.up * (2.2f * K), Vector3.down, out RaycastHit g, 4f * K, ~(1 << 8), QueryTriggerInteraction.Ignore))
            p.y = g.point.y + .004f * K;
        return p;
    }

    void Sedziuj(float dt)
    {
        if (grany != "Idle" && Time.time >= klipDo) Graj("Idle", true);
        // If a real sidestep takes the pair near the judge, move along the rear
        // edge only when the original trainer walking clip is available.
        if(ringSedziego&&walka.DystansSedziego(transform.position)<1.55f*K&&klipy&&klipy["Walk"]!=null)
        {
            var m=ringSedziego;var origin=MiejsceSedziego(m);
            float limit=Mathf.Max(.2f*K,Mathf.Min(m.obszar.x,m.polowa)-.55f*K);
            Vector3 a=origin-m.transform.right*limit,b=origin+m.transform.right*limit;
            Vector3 target=walka.DystansSedziego(a)>walka.DystansSedziego(b)?a:b;
            if(walka.DystansSedziego(target)>walka.DystansSedziego(transform.position)+.15f*K)
            {
                Obroc(target,dt);if(grany!="Walk")Graj("Walk",true);
                transform.position=Vector3.MoveTowards(transform.position,target,1.05f*K*dt);return;
            }
        }
        if(grany=="Walk")Graj("Idle",true);
        Obroc(walka.SrodekPary, dt);
        if (Time.time < sedziaNastepne || Time.time < mowaDo) return;
        Powiedz("SĘDZIA: " + (TrybLigi ? Los("PRACA NÓG!", "BIJ SERIAMI!", "CZYSTO, BEZ TRZYMANIA!", "ODDECH! RĘCE DO GÓRY!", "NIE CHOWAJ SIĘ, PRACUJ!") : Los(BraxObozKwestie.SedziaWTrakcie)),
                2.6f, los.Next(2) == 0 ? "Point" : "Talk2");
        sedziaNastepne = Time.time + 7f + (float)los.NextDouble() * 4f;
    }

    bool Widac()
    {
        var kam = gracz && gracz.view ? gracz.view : Camera.main;
        if (!kam) return false;
        var v = kam.WorldToViewportPoint(transform.position + Vector3.up * (1f * K));
        return v.z > 0f && v.x > -.05f && v.x < 1.05f && v.y > -.05f && v.y < 1.05f && v.z < 45f * K;
    }

    void Obroc(Vector3 cel, float dt)
    {
        Vector3 d = cel - transform.position; d.y = 0f;
        if (d.sqrMagnitude > .01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 240f * dt);
    }
    void Powiedz(string tekst, float sekundy, string klip)
    {
        if (pauza || (rozmowy && rozmowy.Trwa) || BraxObozGlosy.MowiKtos)
        { ostatniaKwestia = null; return; }
        tekst=BraxObozPlan.Podpis(tekst);
        mowa = tekst; mowaDo = Time.time + sekundy;
        float nagranie = ostatniaKwestia != null && tekst.Contains(ostatniaKwestia) ? BraxObozGlosy.Mow("TRENER", ostatniaKwestia, glosTrenera) : 0f;
        if (nagranie > 0f) mowaDo = Mathf.Max(mowaDo, Time.time + nagranie + .35f);
        ostatniaKwestia = null;
        if (twarz) twarz.Mow(nagranie > 0f ? nagranie : Mathf.Min(sekundy * .7f, 3.4f));
        if (!string.IsNullOrEmpty(klip)) Graj(klip, false);
    }
    void Graj(string klip, bool petla)
    {
        if (!klipy) return;
        if (klipy[klip] == null) { if (klip == "Idle" || klipy["Idle"] == null) return; klip = "Idle"; petla = true; }
        var s = klipy[klip]; s.wrapMode = petla ? WrapMode.Loop : WrapMode.Once; s.speed = pauza ? 0f : 1f;
        if (!petla) s.time = 0f;
        klipy.CrossFade(klip, .25f, PlayMode.StopAll); grany = klip;
        klipDo = petla ? float.MaxValue : Time.time + Mathf.Max(.3f, s.length - .25f);
    }

    // ---------------- napis trenera: pasek pod pigułką planu ----------------
    string Status()
    {
        if (TrybLigi)
        {
            if (odprawaLigi) return "DZIEŃ " + BraxObozPlan.Dzien + " · " + BraxObozPlan.NazwaDnia;
            if (BraxObozPlan.WerdyktyCzekaja) return "PRZED TURNIEJEM · SPRAWDŹ TABLICĘ WYNIKÓW I POTWIERDŹ WERDYKTY PO PIĘCIU DNIACH PRÓB";
            if (BraxObozPlan.DzienTurniejowy) return BraxObozPlan.NastepnaWalka;
            if (!BraxObozPlan.ZadaniaDniaWykonane) return "DZIEŃ " + BraxObozPlan.Dzien + " · " + walka.liga.Przydzial(BraxObozPlan.Liga.zawodnik);
            return BraxObozPlan.SparingiDzis < BraxObozPlan.WymaganeSparingi
                ? "ZADANIA WYKONANE · SPARINGI " + BraxObozPlan.SparingiDzis + "/" + BraxObozPlan.WymaganeSparingi + " · RING CZEKA"
                : "PLAN DNIA WYKONANY · ODPOCZYNEK I SEN W DOMKU";
        }
        if (StanTeraz != Stan.Pilnuje) return "";
        string t = "ZADANIE TRENERA: " + Nazwy[(int)ZadanieTeraz];
        if (ZadanieTeraz == Zadanie.Worki) t += " · " + Mathf.Min(trafienia, CelTrafien) + "/" + CelTrafien + " · KOPNIĘCIA " + Mathf.Min(kopniecia, CelKopniec) + "/" + CelKopniec;
        else if (ZadanieTeraz == Zadanie.Tarcze) t += " · PODEJDŹ DO NYXY NA MACIE Z TARCZAMI";
        else t += " · WEJDŹ DO RINGU";
        return t + " · " + Czas(Time.time - start);
    }
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !gracz || !gracz.ready || BraxEkranStartowy.Czeka || !zawodnicyByli) return;
        bool wWalce = walka && walka.Aktywna;
        if (BraxObozWyscig.Trwa || BraxObozBieznia.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa || BraxMinigra.SeriaTrwa || BraxMinigra.TrasaTrwa) return;
        if (BraxMinigra.Trwa && !(Time.time < odpowiedzDo)) return;
        if (!TrybLigi) { if (wWalce && !(sedzia && Time.time < mowaDo)) return; }
        else if (wWalce && Time.time >= mowaDo && Time.time >= werdyktDo && Time.time >= odpowiedzDo) return;
        bool dialog = rozmowy && rozmowy.Trwa && !string.IsNullOrEmpty(rozmowy.Napis);
        string tekst = dialog ? rozmowy.Napis : Time.time < mowaDo ? mowa : BraxMinigra.Trwa ? "" : Status();
        string dolny = dialog ? rozmowy.PrzydzialTeraz : Time.time < odpowiedzDo ? odpowiedz : Time.time < werdyktDo ? werdyktLigi : "";
        bool jestOdp = !string.IsNullOrEmpty(dolny) && (!wWalce || TrybLigi);
        if (string.IsNullOrEmpty(tekst) && !jestOdp) return;
        GUI.depth = 6;
        var sa = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.width, Screen.height), szer = Mathf.Min(sa.width - s * .08f, s * 1.5f);
        var styl = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleCenter, true);
        float wys = Mathf.Max(s * .07f, BraxGui.Wysokosc(tekst, styl, szer - s * .05f) + s * .028f);
        var r = new Rect(sa.x + (sa.width - szer) * .5f, sa.y + s * (wWalce ? .2f : .118f), szer, wys);
        if (!string.IsNullOrEmpty(tekst))
        {
            BraxGui.Zaokraglony(r, s * .02f, dialog || Time.time < mowaDo ? BraxGui.Panel : BraxGui.SzkloMocne);
            BraxGui.Napis(new Rect(r.x + s * .025f, r.y, r.width - s * .05f, r.height), tekst, styl, dialog || Time.time < mowaDo ? BraxGui.Akcent : BraxGui.Biel);
        }
        else r.height = 0f;
        if (jestOdp)
        {
            var stylO = BraxGui.Styl(Mathf.RoundToInt(s * .026f), true, TextAnchor.MiddleCenter, true);
            float wO = Mathf.Max(s * .055f, BraxGui.Wysokosc(dolny, stylO, szer * .8f - s * .05f) + s * .02f);
            var ro = new Rect(r.x + szer * .1f, r.y + r.height + s * .012f, szer * .8f, wO);
            BraxGui.Zaokraglony(ro, s * .018f, BraxGui.SzkloMocne);
            BraxGui.Napis(new Rect(ro.x + s * .02f, ro.y, ro.width - s * .04f, ro.height), dolny, stylO, BraxGui.Biel);
        }
    }
}
