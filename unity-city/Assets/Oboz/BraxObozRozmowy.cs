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
        public string profil, tekst, przydzial, imie;
        public Transform aktor;
        public bool tekstowa;
    }
    const int LimitKolejki=64;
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
    {
        if(liga&&liga!=uczestnicy&&liga.Rozmowy==this)liga.Rozmowy=null;
        trener=prowadzacy;liga=uczestnicy;gracz=player;
        if(liga)liga.Rozmowy=this;
    }

    public void Pobudka(Transform prowadzacy,BraxObozLiga uczestnicy,BraxGymPlayer player)
    {
        Przerwij();Przygotuj(prowadzacy,uczestnicy,player);
        if(!trener||!liga||!gracz)return;
        Dodaj(-1,-1,"TRENER","ZBIÓRKA! BRAX, NYXA, BIEGIEM DO MNIE!","05:00 · POBUDKA · WSZYSCY NA ZBIÓRKĘ");
        Dodaj(-1,-1,"TRENER","HEJ, MISTRZOWIE! DO MNIE, ROBOTA CZEKA!","");
        Personel("TRENER",trener,BraxObozCharaktery.Sytuacja.Pobudka);
        // The day director can interrupt these replies when the real group
        // reaches assembly. Dialogue never holds up getting out of bed/walking.
        for(int i=0;i<BraxObozPlan.Liga.N;i++)Charakter(i,BraxObozCharaktery.Sytuacja.Pobudka);
    }

    public void PrzyOgnisku()
    {
        if(!trener||!liga||Trwa)return;
        Dodaj(-1,-1,"TRENER","WZOROWO. TAK SIĘ TRENUJE.","PODSUMOWANIE DNIA "+BraxObozPlan.Dzien);
        Personel("TRENER",trener,BraxObozCharaktery.Sytuacja.Ognisko);
        // New individual lines are subtitles, not fabricated recordings of voices.
        for(int i=0;i<BraxObozPlan.Liga.N;i++)
            Dodaj(i,-1,"",BraxObozCharaktery.Tekst(i,BraxObozCharaktery.Sytuacja.Ognisko),"",true);
        Dodaj(-1,-1,"TRENER","JEST ROBOTA DO ZROBIENIA. NIE ODPUSZCZAJ.","JUTRO POBUDKA O 05:00");
        Dodaj(-1,-1,"TRENER",KoniecDnia,"");
    }

    public void Charakter(int uczestnik,BraxObozCharaktery.Sytuacja sytuacja,int adresat=-1)
    {
        if(!liga||uczestnik<0||uczestnik>=BraxObozPlan.Liga.N)return;
        if(sytuacja==BraxObozCharaktery.Sytuacja.Przydzial&&BraxObozPlan.Dzien>=6)
            sytuacja=BraxObozCharaktery.Sytuacja.PrzydzialTurnieju;
        Dodaj(uczestnik,adresat,"",BraxObozCharaktery.Tekst(uczestnik,sytuacja,adresat),"",true);
    }

    bool ParaZdarzenia(int a,int b)
    {
        if(!liga||!gracz||!gracz.ready||gracz.Paused||odprawa||a==b||a<0||b<0||a>=BraxObozPlan.Liga.N||b>=BraxObozPlan.Liga.N)return false;
        var aa=liga.Aktor(a);var bb=liga.Aktor(b);
        if(!aa||!bb||!aa.gameObject.activeInHierarchy||!bb.gameObject.activeInHierarchy||!(Slychac(aa)||Slychac(bb)))return false;
        // Only a nearby bout may interrupt ambient banter. Its own lines must
        // not inherit cancellation when that actual fight becomes active.
        if(rozmowcaA>=0)Przerwij();
        return kolejka.Count<=LimitKolejki-2;
    }
    public bool PrzedWalka(int a,int b)
    {
        if(!ParaZdarzenia(a,b))return false;
        Charakter(a,BraxObozCharaktery.Sytuacja.PrzedWalka,b);
        Charakter(b,BraxObozCharaktery.Sytuacja.PrzedWalka,a);return true;
    }
    public bool WynikWalki(int a,int b,int zwyciezca)
    {
        if(zwyciezca< -1||zwyciezca>1||!ParaZdarzenia(a,b))return false;
        var sa=zwyciezca<0?BraxObozCharaktery.Sytuacja.Remis:zwyciezca==0?BraxObozCharaktery.Sytuacja.Wygrana:BraxObozCharaktery.Sytuacja.Porazka;
        var sb=zwyciezca<0?BraxObozCharaktery.Sytuacja.Remis:zwyciezca==1?BraxObozCharaktery.Sytuacja.Wygrana:BraxObozCharaktery.Sytuacja.Porazka;
        Charakter(a,sa,b);Charakter(b,sb,a);return true;
    }
    public bool Personel(string id,Transform aktor,BraxObozCharaktery.Sytuacja sytuacja,int adresat=-1)
    {
        if(!liga||!gracz||!gracz.ready||gracz.Paused||!aktor||!aktor.gameObject.activeInHierarchy||
            !BraxObozCharaktery.CzyPersonel(id)||!(id=="TRENER"&&aktor==trener)&&!Slychac(aktor))return false;
        if(rozmowcaA>=0)Przerwij();
        bool odpowiedz=adresat>=0&&adresat<BraxObozPlan.Liga.N&&
            (sytuacja==BraxObozCharaktery.Sytuacja.Powitanie||sytuacja==BraxObozCharaktery.Sytuacja.Podanie||sytuacja==BraxObozCharaktery.Sytuacja.Sprzatanie);
        if(kolejka.Count>LimitKolejki-(odpowiedz?2:1))return false;
        string doKogo=adresat>=0&&adresat<BraxLigaTabela.Imiona.Length?BraxLigaTabela.Imiona[adresat]:"";
        string tekst=BraxObozCharaktery.Dla(id).Powiedz(sytuacja,doKogo);
        if(string.IsNullOrEmpty(tekst))return false;
        kolejka.Enqueue(new Kwestia{mowi=id=="TRENER"?-1:-2,adresat=adresat,profil="",tekst=tekst,przydzial="",
            tekstowa=true,aktor=aktor,imie=BraxObozCharaktery.Nazwa(id)});
        if(odpowiedz)Charakter(adresat,sytuacja);
        return true;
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
        Przygotuj(trener,liga,gracz);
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
        nastepnaRozmowa = BraxObozCharaktery.Dla(a).OdstepRozmowy;
        return true;
    }

    bool Slychac(Transform t) => t && t.gameObject.activeInHierarchy && gracz &&
        (t.position - gracz.transform.position).sqrMagnitude < 18f * 18f;

    void Dodaj(int mowi, int adresat, string profil, string tekst, string przydzial,bool tekstowa=false)
    {
        if (kolejka.Count >= LimitKolejki) return;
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
        var aktor = k.aktor ? k.aktor : k.mowi == -1 ? trener : k.mowi>=0 ? liga.Aktor(k.mowi) : null;
        if (!aktor || !aktor.gameObject.activeInHierarchy) { Przerwij(); return; }
        AudioSource zrodlo=null;BraxObozTwarzRuch twarz=null;float dlugosc=0f;
        // New authored personalities are text. They do not create an audio
        // source, claim a recording or animate speech without actual audio.
        if(!k.tekstowa)
        {
            if (!zrodla.TryGetValue(aktor, out zrodlo) || !zrodlo)
                zrodla[aktor] = zrodlo = BraxObozGlosy.Zrodlo(aktor.gameObject, 45f * BraxObozZawodnik.K);
            if (!twarze.TryGetValue(aktor, out twarz) || !twarz)
                twarze[aktor] = twarz = aktor.GetComponentInChildren<BraxObozTwarzRuch>(true);
            dlugosc=BraxObozGlosy.Mow(k.profil,k.tekst,zrodlo);Sprawdz(k.profil,k.tekst);
        }
        grajace = zrodlo;
        // Uszkodzone/niezaładowane audio ma jawny napis i czas na przeczytanie;
        // nie udajemy wtedy, że zostało odtworzone nagranie.
        pozostalo = dlugosc > 0f ? dlugosc : Mathf.Clamp(k.tekst.Length * .055f, 1.4f, 4f);
        if (twarz) { twarz.glos = zrodlo; if (dlugosc > 0f) twarz.Mow(dlugosc); }
        Napis = (k.imie??(k.mowi == -1 ? "TRENER" : BraxLigaTabela.Imiona[k.mowi])) + ": " + k.tekst;
        PrzydzialTeraz = k.przydzial;
        MowiTrener = k.mowi == -1; MowiZawodnik = k.mowi>=0?k.mowi:-1; Adresat = k.adresat;
    }

    public void Przerwij()
    {
        kolejka.Clear();
        if (grajace) grajace.Stop();
        grajace = null; pozostalo = przerwa = 0f; odprawa = false; pauza = false;
        rozmowcaA = rozmowcaB = -1;
        Napis = PrzydzialTeraz = ""; MowiTrener = false; MowiZawodnik = Adresat = -1;
    }
    void OnDisable() { Przerwij();if(liga&&liga.Rozmowy==this)liga.Rozmowy=null; }
}
