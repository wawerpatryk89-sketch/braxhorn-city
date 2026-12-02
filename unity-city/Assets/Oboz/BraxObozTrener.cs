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
/// NIEZWERYFIKOWANE: wygląd i ruch w Unity i na telefonie — ten kod nie był jeszcze uruchomiony w grze.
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
    public float zasiegRozmowy = 9f * K;

    public Stan StanTeraz { get; private set; }
    public Zadanie ZadanieTeraz { get; private set; }
    public int OstatniaOcena { get; private set; }
    public int Polecen { get; private set; }

    int kolejne, trafienia, kopniecia, ciosy, dobreCiosy, bledy, ponaglenia, zwyciezca = -2;
    float celnosc = -1f, start, ostatniRuch, ostatnieUpomnienie = -99f, ostatnieWolanie = -99f, stanDo, klipDo, ocenaOd = -1f;
    bool skonczone, wskazal, pauza, powtorka;
    string mowa = "", grany = "";
    float mowaDo;

    void OnEnable()
    {
        BraxWorek.TrafionyPrzezGracza += Worek;
        BraxMinigra.Rozpoczeta += MinigraStart; BraxMinigra.Cios += Cios; BraxMinigra.Zakonczona += MinigraKoniec;
        BraxObozWalka.Koniec += WalkaKoniec;
    }
    void OnDisable()
    {
        BraxWorek.TrafionyPrzezGracza -= Worek;
        BraxMinigra.Rozpoczeta -= MinigraStart; BraxMinigra.Cios -= Cios; BraxMinigra.Zakonczona -= MinigraKoniec;
        BraxObozWalka.Koniec -= WalkaKoniec;
    }
    void Start()
    {
        if (!klipy || !gracz) { Debug.LogError("BRAXHORN_OBOZ_TRENER niepełne podłączenie", this); enabled = false; return; }
        StanTeraz = Stan.Czeka; Graj("Idle", true);
        Debug.Log("BRAXHORN_OBOZ_TRENER gotowy: worków " + worki.Length + ", tarcze " + saTarcze + ", ringów " + ringi.Length);
    }

    // ---------------- zdarzenia z gry ----------------
    void Worek(BraxWorek w, bool kop)
    {
        if (StanTeraz != Stan.Pilnuje) return;
        ostatniRuch = Time.time;
        if (ZadanieTeraz != Zadanie.Worki) { Blad("NIE WORKI, BRAX! MIAŁO BYĆ: " + Nazwy[(int)ZadanieTeraz]); return; }
        if (BraxMinigra.Trwa) return;
        trafienia++; if (kop) kopniecia++;
        if (trafienia >= CelTrafien && kopniecia < CelKopniec && Time.time - ostatnieUpomnienie > 6f)
        { ostatnieUpomnienie = Time.time; Powiedz("TRENER: DOŁÓŻ KOPNIĘCIA — " + kopniecia + "/" + CelKopniec, 3.5f, "Talk2"); }
        if (trafienia >= CelTrafien && kopniecia >= CelKopniec) skonczone = true;
    }
    void MinigraStart(BraxMinigra.Rodzaj rodzaj, string tytul)
    {
        if (StanTeraz != Stan.Pilnuje) return;
        ostatniRuch = Time.time;
        if (ZadanieTeraz != Zadanie.Tarcze || rodzaj != BraxMinigra.Rodzaj.Tarcze)
            Blad("NIE TO ĆWICZENIE, BRAX! MIAŁO BYĆ: " + Nazwy[(int)ZadanieTeraz]);
    }
    void Cios(int krok, int wybor, bool zgodny)
    {
        if (StanTeraz != Stan.Pilnuje || ZadanieTeraz != Zadanie.Tarcze) return;
        ostatniRuch = Time.time; ciosy++; if (zgodny) dobreCiosy++;
    }
    void MinigraKoniec(float wynik)
    {
        if (StanTeraz != Stan.Pilnuje || ZadanieTeraz != Zadanie.Tarcze) return;
        ostatniRuch = Time.time;
        if (wynik < 0f) { bledy++; ciosy = dobreCiosy = 0; Powiedz("TRENER: PRZERWAŁEŚ TARCZE — JESZCZE RAZ, DO KOŃCA", 4f, "Shout"); return; }
        if (ciosy == 0) return;                      // inna minigra niż tarcze skończyła się w czasie tego polecenia
        celnosc = Mathf.Clamp01(wynik); skonczone = true;
    }
    void WalkaKoniec(BraxObozWalka.Rodzaj rodzaj, int kto)
    {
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
        if (!gracz || !gracz.ready || BraxEkranStartowy.Czeka) return;
        if (pauza != gracz.Paused) { pauza = gracz.Paused; foreach (AnimationState s in klipy) s.speed = pauza ? 0f : 1f; }
        if (pauza) return;
        float dt = Mathf.Min(Time.deltaTime, .05f);
        bool zajety = BraxMinigra.Trwa || BraxObozWalka.Trwa || walka && walka.Aktywna;
        if (grany != "Idle" && Time.time >= klipDo) Graj("Idle", true);
        Vector3 doGracza = gracz.transform.position - transform.position; doGracza.y = 0f;

        switch (StanTeraz)
        {
            case Stan.Czeka:
                Obroc(gracz.transform.position, dt);
                if (zajety || Time.time < stanDo) break;
                if (BraxObozPlan.DzienTurniejowy && !BraxObozPlan.TurniejRozegrany)
                {
                    if (doGracza.magnitude <= zasiegRozmowy && Time.time - ostatnieWolanie > 20f)
                    { ostatnieWolanie = Time.time; Powiedz("TRENER: DZIŚ TURNIEJ, BRAX. IDŹ NA ARENĘ — FINAŁ Z NYXĄ", 5f, "Point"); }
                    break;
                }
                if (doGracza.magnitude <= zasiegRozmowy) Polecenie();
                else if (Time.time - ostatnieWolanie > 25f && doGracza.magnitude < 60f * K)
                { ostatnieWolanie = Time.time; Powiedz("TRENER WOŁA: BRAX, DO MNIE — DOSTANIESZ ZADANIE", 4f, "Wave"); }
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
                    Powiedz("TRENER: RUSZ SIĘ, BRAX! " + (ZadanieTeraz == Zadanie.Sparing ? "SPARING CZEKA" : Nazwy[(int)ZadanieTeraz] + " CZEKAJĄ"), 4f, "Shout");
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

    void Polecenie()
    {
        var z = (Zadanie)(kolejne % 3);
        string dopisek = "";
        if (z == Zadanie.Tarcze && !saTarcze) { z = Zadanie.Worki; dopisek = " (TARCZ DZIŚ NIE MA)"; }
        if (z == Zadanie.Sparing && (ringi.Length == 0 || !BraxStatystyki.MaEnergie())) { z = Zadanie.Worki; dopisek = " (BEZ ENERGII NIE MA SPARINGU — ŚPIJ W DOMKU)"; }
        if (z == Zadanie.Worki && worki.Length == 0) { Debug.LogWarning("BRAXHORN_OBOZ_TRENER brak worków — bez polecenia"); stanDo = Time.time + 30f; return; }
        ZadanieTeraz = z; Polecen++;
        trafienia = kopniecia = ciosy = dobreCiosy = bledy = ponaglenia = 0; celnosc = -1f; zwyciezca = -2; skonczone = false; wskazal = false;
        string tekst = z == Zadanie.Worki ? "BRAX, NYXA — NA WORKI! " + CelTrafien + " TRAFIEŃ, W TYM " + CelKopniec + " KOPNIĘCIA"
            : z == Zadanie.Tarcze ? "BRAX, NYXA — NA TARCZE! NYXA TRZYMA, BRAX BIJE TO, CO WOŁAM"
            : "BRAX, NYXA — DO RINGU! SPARING";
        if (powtorka) tekst = "JESZCZE RAZ. " + tekst;
        Powiedz("TRENER: " + tekst + dopisek, 6f, kolejne % 2 == 0 ? "Talk" : "Talk2");
        StanTeraz = Stan.Mowi; stanDo = Time.time + 4.6f;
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
            : zwyciezca == 0 ? "WYGRAŁEŚ Z NYXĄ" : zwyciezca == 1 ? "NYXA BYŁA LEPSZA" : "REMIS";
        string uwagi = (bledy > 0 ? " · ZŁE STANOWISKO ×" + bledy : "") + (ponaglenia > 0 ? " · PONAGLANY ×" + ponaglenia : "");
        Powiedz("TRENER: OCENA " + o + "/6 · " + Nazwy[(int)ZadanieTeraz] + ": " + co + uwagi + " · " + Slowo(o), 7f, o >= 5 ? "Wave2" : o >= 3 ? "Talk2" : "Shout");
        OstatniaOcena = o; powtorka = o <= 2; if (!powtorka) kolejne++;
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

    void Obroc(Vector3 cel, float dt)
    {
        Vector3 d = cel - transform.position; d.y = 0f;
        if (d.sqrMagnitude > .01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 240f * dt);
    }
    void Powiedz(string tekst, float sekundy, string klip)
    {
        mowa = tekst; mowaDo = Time.time + sekundy;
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
        if (StanTeraz != Stan.Pilnuje) return "";
        string t = "ZADANIE TRENERA: " + Nazwy[(int)ZadanieTeraz];
        if (ZadanieTeraz == Zadanie.Worki) t += " · " + Mathf.Min(trafienia, CelTrafien) + "/" + CelTrafien + " · KOPNIĘCIA " + Mathf.Min(kopniecia, CelKopniec) + "/" + CelKopniec;
        else if (ZadanieTeraz == Zadanie.Tarcze) t += " · PODEJDŹ DO NYXY NA MACIE Z TARCZAMI";
        else t += " · WEJDŹ DO RINGU";
        return t + " · " + Czas(Time.time - start);
    }
    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !gracz || !gracz.ready || BraxEkranStartowy.Czeka) return;
        if (BraxMinigra.Trwa || walka && walka.Aktywna) return;
        string tekst = Time.time < mowaDo ? mowa : Status();
        if (string.IsNullOrEmpty(tekst)) return;
        GUI.depth = 6;
        var sa = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.width, Screen.height), szer = Mathf.Min(sa.width - s * .08f, s * 1.5f);
        var styl = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleCenter, true);
        float wys = Mathf.Max(s * .07f, BraxGui.Wysokosc(tekst, styl, szer - s * .05f) + s * .028f);
        var r = new Rect(sa.x + (sa.width - szer) * .5f, sa.y + s * .118f, szer, wys);
        BraxGui.Zaokraglony(r, s * .02f, Time.time < mowaDo ? BraxGui.Panel : BraxGui.SzkloMocne);
        BraxGui.Napis(new Rect(r.x + s * .025f, r.y, r.width - s * .05f, r.height), tekst, styl, Time.time < mowaDo ? BraxGui.Akcent : BraxGui.Biel);
    }
}
