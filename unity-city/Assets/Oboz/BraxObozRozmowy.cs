using System;
using System.Collections.Generic;
using UnityEngine;

// Jedna kolejka rozmowy dla odprawy całej Ligi i krótkich rozmów w przerwach.
// Korzysta wyłącznie z istniejących nagrań; nazwa przydziału nie jest udawanym lektorem.
// Dodatkowe postaci współdzielą ogólne kwestie banków BRAX/NYXA.
public sealed class BraxObozRozmowy : MonoBehaviour
{
    const float Odstep = .35f;
    const string Zbiorka = "HEJ, MISTRZOWIE! DO MNIE, ROBOTA CZEKA!";
    const string KoniecDnia = "ODPOCZYNEK TO TEŻ TRENING. DO DOMKU, SPAĆ";
    public static readonly string[] OgolnePolecenia = {
        "JEST ROBOTA DO ZROBIENIA. NIE ODPUSZCZAJ.", "CO TAK STOISZ? DO ROBOTY!",
        "NIE ŚPIMY! RUCHY!", "PRACA NÓG!", "ODDYCHAJ PRZY CIOSIE!",
        "MOCNIEJ, Z BIODRA!",
        "TARCZE! SŁUCHASZ I BIJESZ DOKŁADNIE TO, CO WOŁAM",
        "DO RINGU! SPARING, ALE Z GŁOWĄ — GARDA CAŁY CZAS" };
    public static readonly string[] OdpowiedziMezczyzn = {
        "JASNE, TRENERZE!", "ZROZUMIAŁEM!", "LECIMY!", "JUŻ SIĘ ROBI!", "TAK JEST!" };
    public static readonly string[] OdpowiedziKobiet = {
        "TAK JEST, TRENERZE!", "ROBI SIĘ!", "JUŻ BIEGNĘ!", "JASNE!", "JESTEM GOTOWA!" };

    struct Kwestia
    {
        public int mowi, adresat;
        public string profil, tekst, przydzial;
        public bool tekstowa;
    }
    readonly Queue<Kwestia> kolejka = new Queue<Kwestia>();
    readonly Dictionary<Transform, AudioSource> zrodla = new Dictionary<Transform, AudioSource>();
    readonly Dictionary<Transform, BraxObozTwarzRuch> twarze = new Dictionary<Transform, BraxObozTwarzRuch>();
    readonly HashSet<string> braki = new HashSet<string>();
    Transform trener;
    BraxObozLiga liga;
    BraxGymPlayer gracz;
    AudioSource grajace;
    float pozostalo, przerwa, nastepnaRozmowa;
    bool pauza, odprawa;
    int wariant;
    int rozmowcaA = -1, rozmowcaB = -1;

    public bool Trwa => kolejka.Count > 0 || pozostalo > 0f || przerwa > 0f || (grajace && grajace.isPlaying);
    public bool OdprawaTrwa => odprawa && Trwa;
    public bool MowiTrener { get; private set; }
    public int Adresat { get; private set; } = -1;
    public int MowiZawodnik { get; private set; } = -1;
    public string Napis { get; private set; } = "";
    public string PrzydzialTeraz { get; private set; } = "";
    public bool NagraniaDostepne { get; private set; }
    public int BrakujaceNagrania => braki.Count;

    public void Przygotuj(Transform prowadzacy,BraxObozLiga uczestnicy,BraxGymPlayer player)
    {trener=prowadzacy;liga=uczestnicy;gracz=player;}

    public void Pobudka(Transform prowadzacy,BraxObozLiga uczestnicy,BraxGymPlayer player)
    {
        Przerwij();Przygotuj(prowadzacy,uczestnicy,player);
        if(!trener||!liga||!gracz)return;
        Dodaj(-1,-1,"TRENER","ZBIÓRKA! BRAX, NYXA, BIEGIEM DO MNIE!","05:00 · POBUDKA · WSZYSCY NA ZBIÓRKĘ");
        Dodaj(-1,-1,"TRENER","HEJ, MISTRZOWIE! DO MNIE, ROBOTA CZEKA!","");
    }

    public void PrzyOgnisku()
    {
        if(!trener||!liga||Trwa)return;
        Dodaj(-1,-1,"TRENER","WZOROWO. TAK SIĘ TRENUJE.","PODSUMOWANIE DNIA "+BraxObozPlan.Dzien);
        // New individual lines are subtitles, not fabricated recordings of voices.
        for(int i=0;i<BraxObozPlan.Liga.N;i++)
            Dodaj(i,-1,"",BraxObozCharaktery.Tekst(i,BraxObozCharaktery.Sytuacja.Ognisko),"",true);
        Dodaj(-1,-1,"TRENER","JEST ROBOTA DO ZROBIENIA. NIE ODPUSZCZAJ.","JUTRO POBUDKA O 05:00");
        Dodaj(-1,-1,"TRENER",KoniecDnia,"");
    }

    public void Charakter(int uczestnik,BraxObozCharaktery.Sytuacja sytuacja,int adresat=-1)
    {
        if(!liga||uczestnik<0||uczestnik>=BraxObozPlan.Liga.N)return;
        Dodaj(uczestnik,adresat,"",BraxObozCharaktery.Tekst(uczestnik,sytuacja,adresat),"",true);
    }

    public static string ProfilGlosu(int uczestnik)
    {
        if (uczestnik < 0 || uczestnik >= BraxLigaTabela.Id.Length) return "";
        string id = BraxLigaTabela.Id[uczestnik];
        return id == "NYXA" || id == "VEXA" || id == "NINA" || id == "LWICA" ? "NYXA" : "BRAX";
    }

    // Wywołać po fizycznym ustawieniu grupy. Przydzial można dodać dla każdej osoby
    // w tej samej klatce; odtwarzanie zacznie się dopiero w Update.
    public void RozpocznijZbiorke(Transform trener, BraxObozLiga liga, BraxGymPlayer gracz)
    {
        Przerwij();
        this.trener = trener; this.liga = liga; this.gracz = gracz;
        if (!trener || !liga || !gracz) return;
        odprawa = true; wariant = BraxObozPlan.Dzien - 1;
        SprawdzNagrania();
        Dodaj(-1, -1, "TRENER", Zbiorka, "");
    }

    public void Przydzial(int uczestnik, string opisZadania)
    {
        if (!trener || !liga || uczestnik < 0 || uczestnik >= BraxLigaTabela.Id.Length) return;
        string zadanie = opisZadania ?? "";
        string opis = BraxLigaTabela.Imiona[uczestnik] + " · " + zadanie;
        Dodaj(-1, uczestnik, "TRENER", Polecenie(zadanie, uczestnik + wariant), opis);
        string profil = ProfilGlosu(uczestnik);
        var odpowiedzi = profil == "NYXA" ? OdpowiedziKobiet : OdpowiedziMezczyzn;
        Dodaj(uczestnik, -1, profil, odpowiedzi[(uczestnik + wariant) % odpowiedzi.Length], opis);
        Charakter(uczestnik,BraxObozCharaktery.Sytuacja.Przydzial);
    }

    static string Polecenie(string opis, int wariant)
    {
        string s = opis.ToUpperInvariant();
        int kolejny=s.IndexOf("→",StringComparison.Ordinal);
        if(kolejny>=0)s=s.Substring(0,kolejny);
        if (s.Contains("SPARING")) return OgolnePolecenia[7];
        if (s.Contains("RING") || s.Contains("TECHNIKA")) return OgolnePolecenia[4];
        if (s.Contains("TARCZE")) return OgolnePolecenia[6];
        if (s.Contains("WORKI")) return OgolnePolecenia[5];
        if (s.Contains("BIEG") || s.Contains("SPRINT") || s.Contains("BIEŻNIA")) return OgolnePolecenia[3];
        return OgolnePolecenia[wariant % 3];
    }

    public void ZakonczenieDnia()
    {
        if (!trener || !liga || Trwa) return;
        Dodaj(-1, -1, "TRENER", KoniecDnia, "");
        int i = BraxObozPlan.Liga.zawodnik;
        Dodaj(i, -1, ProfilGlosu(i), ProfilGlosu(i) == "NYXA" ? "JASNE!" : "ZROZUMIAŁEM!", "");
    }

    // Liga wywołuje tylko dla wolnej, stojącej blisko siebie pary w przerwie.
    // Dodatkowy limit uniemożliwia zapętlenie rozmów po każdej klatce.
    public bool Rozmowa(int a, int b)
    {
        if (!liga || !gracz || gracz.Paused || Trwa || BraxObozGlosy.MowiKtos || nastepnaRozmowa > 0f ||
            a == b || a < 0 || b < 0 || a >= BraxLigaTabela.Id.Length || b >= BraxLigaTabela.Id.Length) return false;
        var aa = liga.Aktor(a); var bb = liga.Aktor(b);
        if (!Slychac(aa) || !Slychac(bb) || (aa.position - bb.position).sqrMagnitude > 36f) return false;
        rozmowcaA = a; rozmowcaB = b;
        Charakter(a,BraxObozCharaktery.Sytuacja.Zaczepka,b);
        Charakter(b,BraxObozCharaktery.Sytuacja.Odpowiedz,a);
        nastepnaRozmowa = 32f+40f*(1f-BraxObozCharaktery.Dla(a).Zaczepnosc);
        return true;
    }

    bool Slychac(Transform t) => t && t.gameObject.activeInHierarchy && gracz &&
        (t.position - gracz.transform.position).sqrMagnitude < 18f * 18f;

    void Dodaj(int mowi, int adresat, string profil, string tekst, string przydzial,bool tekstowa=false)
    {
        if (kolejka.Count >= 32) return; // odprawa: 1 + 3 × maks. 10 uczestników
        kolejka.Enqueue(new Kwestia { mowi = mowi, adresat = adresat, profil = profil,
            tekst = tekst, przydzial = przydzial,tekstowa=tekstowa });
    }

    void SprawdzNagrania()
    {
        braki.Clear();
        Sprawdz("TRENER", Zbiorka); Sprawdz("TRENER", KoniecDnia);
        foreach (var tekst in OgolnePolecenia) Sprawdz("TRENER", tekst);
        foreach (var tekst in OdpowiedziMezczyzn) Sprawdz("BRAX", tekst);
        foreach (var tekst in OdpowiedziKobiet) Sprawdz("NYXA", tekst);
        Sprawdz("BRAX", "NASTĘPNA RUNDA?"); Sprawdz("NYXA", "TO WSZYSTKO, NA CO CIĘ STAĆ?");
        Sprawdz("BRAX", "TERAZ ZROBIĘ TO PORZĄDNIE."); Sprawdz("NYXA", "NIE CIESZ SIĘ ZA BARDZO.");
        NagraniaDostepne = braki.Count == 0;
    }

    void Sprawdz(string profil, string tekst)
    {
        if (BraxObozGlosy.MaNagranie(profil, tekst)) return;
        string klucz = profil + "|" + tekst;
        if (braki.Add(klucz)) Debug.LogWarning("OBÓZ · brak nagrania rozmowy: " + klucz, this);
        NagraniaDostepne = false;
    }

    void Update()
    {
        if (!gracz || !gracz.ready || BraxEkranStartowy.Czeka) return;
        if (pauza != gracz.Paused)
        {
            pauza = gracz.Paused;
            if (grajace) { if (pauza) grajace.Pause(); else grajace.UnPause(); }
        }
        if (pauza) return;
        float dt = Time.deltaTime;
        nastepnaRozmowa = Mathf.Max(0f, nastepnaRozmowa - dt);
        if (rozmowcaA >= 0)
        {
            var a = liga.Aktor(rozmowcaA); var b = liga.Aktor(rozmowcaB);
            if (!Slychac(a) || !Slychac(b) || (a.position - b.position).sqrMagnitude > 36f || BraxObozWalka.Trwa)
            { Przerwij(); return; }
        }
        if (pozostalo > 0f)
        {
            pozostalo = Mathf.Max(0f, pozostalo - dt);
            if (pozostalo > 0f || (grajace && grajace.isPlaying)) return;
            przerwa = Odstep;
        }
        if (grajace && grajace.isPlaying) return;
        przerwa = Mathf.Max(0f, przerwa - dt);
        if (przerwa > 0f) return;
        if (kolejka.Count == 0)
        {
            odprawa = false; Napis = PrzydzialTeraz = "";
            rozmowcaA = rozmowcaB = -1;
            MowiTrener = false; MowiZawodnik = Adresat = -1;
            return;
        }
        // Polecenie z dawnego trenera może jeszcze kończyć nagranie przed odprawą.
        if (BraxObozGlosy.MowiKtos) return;
        var k = kolejka.Dequeue();
        var aktor = k.mowi < 0 ? trener : liga.Aktor(k.mowi);
        if (!aktor || !aktor.gameObject.activeInHierarchy) { Przerwij(); return; }
        if (!zrodla.TryGetValue(aktor, out var zrodlo) || !zrodlo)
            zrodla[aktor] = zrodlo = BraxObozGlosy.Zrodlo(aktor.gameObject, 45f * BraxObozZawodnik.K);
        if (!twarze.TryGetValue(aktor, out var twarz) || !twarz)
            twarze[aktor] = twarz = aktor.GetComponentInChildren<BraxObozTwarzRuch>(true);
        float dlugosc = k.tekstowa?0f:BraxObozGlosy.Mow(k.profil, k.tekst, zrodlo);
        if(!k.tekstowa)Sprawdz(k.profil, k.tekst);
        grajace = zrodlo;
        // Uszkodzone/niezaładowane audio ma jawny napis i czas na przeczytanie;
        // nie udajemy wtedy, że zostało odtworzone nagranie.
        pozostalo = dlugosc > 0f ? dlugosc : Mathf.Clamp(k.tekst.Length * .055f, 1.4f, 4f);
        if (twarz) { twarz.glos = zrodlo; if (dlugosc > 0f) twarz.Mow(dlugosc); }
        Napis = (k.mowi < 0 ? "TRENER" : BraxLigaTabela.Imiona[k.mowi]) + ": " + k.tekst;
        PrzydzialTeraz = k.przydzial;
        MowiTrener = k.mowi < 0; MowiZawodnik = k.mowi; Adresat = k.adresat;
    }

    public void Przerwij()
    {
        kolejka.Clear();
        if (grajace) grajace.Stop();
        grajace = null; pozostalo = przerwa = 0f; odprawa = false; pauza = false;
        rozmowcaA = rozmowcaB = -1;
        Napis = PrzydzialTeraz = ""; MowiTrener = false; MowiZawodnik = Adresat = -1;
    }
    void OnDisable() { Przerwij(); }
}
