using UnityEngine;

// Wspólny zegar dla trzech szkieletów i dźwięku. Bramy porusza tylko sterownik obory.
[DisallowMultipleComponent, DefaultExecutionOrder(4500)]
public sealed class BraxChampionsPokazWawer : MonoBehaviour
{
    public BraxChampionsObora obora;
    public Animation ruch;
    public Transform[] korzenie;
    public AudioSource dzwiek;
    public AudioClip final;
    AudioClip standard;
    // Sekundy rzeczywistego programu. Obie wersje korzystają z pięciu dodatkowych akcji.
    public const float Otwarcie = .45f, Otwarte = 1.8f, DlugoscWstawki = 24f;
    public const float PoczatekWstawki = 21.75f, KoniecWstawki = PoczatekWstawki + DlugoscWstawki;
    public const float ZderzenieBokami = 23.25f, Mijanka = 27.25f, Napor = 31f, Kontra = 32.25f;
    public const float StartPodbicia = 33.75f, Zwarcie = 35.25f, Podbicie = 36.75f, Ladowanie = 37.25f;
    public const float StartFlanki = 39.75f, Flanka = 42.25f, Odrzut = 1024f / 24f;
    public const float PoczatekPowrotu = 58f, WOborze = 71.5f, Dlugosc = 73f, DodatkowyCzas = 6f;
    public const float Upadek = 51.125f, Wstawanie = 53.5f, NaNogach = 55.75f;
    // Odcinki wspólnego pliku GLB. Czasy próbek nie są czasami ścieżek dźwiękowych.
    public const float WypasA = 100f / 24f, WypasB = 184f / 24f;
    public const float ZPastwiska = 1177f / 24f, BoksPoWypasie = 1333f / 24f, KoniecSkrotu = 1369f / 24f;
    public const float PoczatekFinalu = 1370f / 24f, KoniecFinalu = 1586f / 24f;
    public const float NoweAkcje = 1587f / 24f, KlipPodbicia = 1875f / 24f, KlipFlanki = 2019f / 24f, KoniecKlipu = 2163f / 24f;
    public bool ZUpadkiem { get; private set; }
    public int Zwyciezca => ZUpadkiem && Czas >= Upadek ? Atakujacy : 0;
    public int Punkty(int numer) => numer >= 1 && numer <= 3 && numer == Zwyciezca ? 1 : 0;
    public int PunktyBykaI => Punkty(1);
    public int PunktyBykaII => Punkty(2);
    public int PunktyBykaIII => Punkty(3);
    public bool Pauza => PauzaGry || wznowienie;
    public float CzasPokazu => CzasAudio;
    public int Klatka { get; private set; }
    float Dodatek => ZUpadkiem ? DodatkowyCzas : 0f;
    // Numery od zera. Czas próbki sceny może na jedną klatkę pozostać za zegarem.
    // Dźwięk idzie z zegarem i nie wraca do już zagranego uderzenia.
    public const float RogiA = 19.75f, CiosWBark = 50.5f, RogiB = 53.5f;
    double zegar;
    enum Dalej { Wypas, Pokaz, Obora }
    Dalej dalej;
    bool skrot;
    float CzasAudio => skrot ? Mathf.Clamp((float)zegar - ZPastwiska + (Dlugosc - 8f), 0f, Dlugosc) : (float)zegar;
    public const string NazwaKlipu = "Wawer_Pokaz";
    public enum Faza { Brak, Gotowy, Otwieranie, Wyjscie, Wypas, Pokaz, Powrot, Zamykanie, Koniec }
    public Faza Stan { get; private set; }
    public float Czas { get; private set; }
    public bool Trwa => Stan >= Faza.Otwieranie && Stan <= Faza.Zamykanie;
    bool ZamknietaObora => obora && obora.Zamkniete(0) && obora.Zamkniete(1) && obora.Zamkniete(2);
    public bool MoznaStart => !zaklady.Otwarty && ((Stan == Faza.Gotowy && ZamknietaObora) || MoznaPowrot);
    public bool MoznaPowrot => Stan == Faza.Wypas && dalej == Dalej.Wypas;
    public bool MoznaReset => Stan == Faza.Koniec;
    // Każdy renderer zachowuje imię i kolor ogona. Zmienia się szkielet trasy i obsada boksów.
    // Role A i B walczą, rola C pozostaje na pastwisku. Porządek boksów to A, C, B.
    public SkinnedMeshRenderer[] modele;
    readonly Transform[][] kosci = new Transform[3][];
    readonly Transform[] grupy = new Transform[3];
    static readonly Color tlo = new Color32(22,22,23,245);
    static readonly Color jasny = new Color32(253,243,220,255);
    const string Klucz = "Braxhorn.Mistrzowie.Wawer.NastepnaPara.v1";
    readonly BraxWawerZaklady zaklady = new BraxWawerZaklady();
    bool rozliczyc;
    int para, napierajacy;
    public int Pierwszy => para + 1;
    public int Drugi => (para + 1) % 3 + 1;
    int Atakujacy => napierajacy;
    int Rywal => Pierwszy + Drugi - Atakujacy;
    public int NaWypasie => 6 - Atakujacy - Rywal;
    public int NumerWBoksie(int i) => i == 0 ? Atakujacy : i == 1 ? NaWypasie : i == 2 ? Rywal : 0;
    public string Status
    {
        get
        {
            switch (Stan)
            {
                case Faza.Gotowy: return ZamknietaObora ? "Rozpocznij pokaz" : "Zamknij wrota obory";
                case Faza.Otwieranie: return "Otwieranie wrót…";
                case Faza.Wyjscie: return "Wyjście na pastwisko";
                case Faza.Wypas: return dalej == Dalej.Obora ? "Powrót za chwilę" :
                    dalej == Dalej.Pokaz ? "Za chwilę pokaz" : "Wypas";
                case Faza.Pokaz:
                    if (Czas < 7.90f) return "Na arenę";
                    if (Czas < 11.5f) return "Wbieg na arenę";
                    if (Czas < 17.06f) return "Okrążenie";
                    if (Czas < 18.625f) return "Oko w oko";
                    if (Czas < RogiA) return "Pierwsza szarża";
                    if (Czas < 20.75f) return "Napór rogami";
                    if (Czas < PoczatekWstawki) return "Odskok";
                    if (Czas < ZderzenieBokami) return "Podejście z boku";
                    if (Czas < 24.5f) return "Zderzenie bokami";
                    if (Czas < 25.75f) return "Rozdzielenie";
                    if (Czas < Mijanka) return "Szarża i unik";
                    if (Czas < 29.75f) return "Minięcie i zwrot";
                    if (Czas < Napor) return "Kolejna szarża";
                    if (Czas < Kontra) return "Napór ze skrętem";
                    if (Czas < StartPodbicia) return "Kontra i odskok";
                    if (Czas < Zwarcie) return "Podejście do zwarcia";
                    if (Czas < Podbicie) return "Podbicie w zwarciu";
                    if (Czas < Ladowanie) return "Uniesienie i opadanie";
                    if (Czas < StartFlanki) return "Lądowanie i odskok";
                    if (Czas < Flanka) return "Podejście z flanki";
                    if (Czas < Odrzut) return "Pchnięcie w bok";
                    if (Czas < KoniecWstawki) return "Odrzut i powrót";
                    if (Czas < 48.65f) return "Bieg po łuku";
                    if (Czas < 49.5f) return "Zwrot";
                    if (Czas < CiosWBark) return "Szarża na bark";
                    if (ZUpadkiem)
                    {
                        if (Czas < Upadek) return "Cios w bark";
                        if (Czas < 51.95f) return BraxWawerByk.Dla(Rywal).Imie + " upada";
                        if (Czas < Wstawanie) return BraxWawerByk.Dla(Atakujacy).Imie + " zdobywa punkt";
                        if (Czas < NaNogach) return BraxWawerByk.Dla(Rywal).Imie + " wstaje";
                        if (Czas < 58.5f) return "Ponowne podejście";
                    }
                    else
                    {
                        if (Czas < 51.5f) return "Cios w bark";
                        if (Czas < 52.5f) return "Odskok";
                    }
                    if (Czas < RogiB + Dodatek) return "Ostatnia szarża";
                    if (Czas < 55f + Dodatek) return "Zwarcie rogami";
                    if (Czas < 56f + Dodatek) return "Odskok";
                    return "Rozejście";
                case Faza.Powrot: return "Powrót byków…";
                case Faza.Zamykanie: return przeszkoda ? "Zwolnij przejazd" : "Zamykanie wrót…";
                case Faza.Koniec: return "Przygotuj kolejny pokaz";
                default: return "Brak pokazu";
            }
        }
    }

    BraxGymPlayer widz;
    bool PauzaGry => pauzaAplikacji || Time.timeScale <= 0f || (widz && widz.Wstrzymany);
    AnimationState klip;
    bool przeszkoda, zatrzymanyDzwiek, wZasiegu, pauzaAplikacji, wznowienie;
    float sprawdzPo;
    const string KluczDnia = "Braxhorn.Mistrzowie.Wawer.OstatniDzien.v1";
    int ostatniTermin = -1;
    public bool KalendarzZewnetrzny;
    bool zapowiedz, startTerminu;
    System.DateTime zaplanowano;
    System.DateTime poprzedniaData;
    GUIStyle przycisk;

    bool ZapamietajSzkielety()
    {
        if (modele == null || modele.Length != 3) return false;
        for (int i = 0; i < 3; ++i)
        {
            var model = modele[i];
            if (!model || !model.transform.parent) return false;
            var uklad = model.bones;
            int boks = i == 0 ? 0 : 3 - i;
            if (uklad == null || uklad.Length != 34 || model.rootBone != korzenie[boks]) return false;
            grupy[i] = model.transform.parent;
            kosci[i] = uklad;
            bool maCialo = false;
            for (int k = 0; k < uklad.Length; ++k)
            {
                if (!uklad[k] || uklad[k].name != kosci[0][k].name) return false;
                if (uklad[k].name == "Body") maCialo = true;
            }
            if (!maCialo) return false;
        }
        return true;
    }

    void OdczytajPare()
    {
        para = Mathf.Clamp(PlayerPrefs.GetInt(Klucz, 0), 0, 2);
        UstawPare(Pierwszy);
    }

    void UstawPare(int numer)
    {
        // Tylko przed pierwszym wyjściem albo po zamknięciu wszystkich wrót.
        // Żadnej zmiany w czasie wypasu, pokazu, pauzy ani powrotu do boksów.
        napierajacy = numer;
        for (int rola = 0; rola < 3; ++rola)
        {
            int boks = rola == 0 ? 0 : 3 - rola;
            var model = modele[NumerWBoksie(boks) - 1];
            if (model.transform.parent != grupy[rola]) model.transform.SetParent(grupy[rola], false);
            model.bones = kosci[rola];
            model.rootBone = korzenie[boks];
            // Kości tras pozostają przypisane do tych samych progów w oborze.
            obora.ZarejestrujByka(boks, korzenie[boks]);
        }
    }

    void Start()
    {
        if (!obora || !ruch || (klip = ruch[NazwaKlipu]) == null ||
            klip.length < KoniecKlipu - .002f || !dzwiek || !dzwiek.clip || !final ||
            Mathf.Abs(dzwiek.clip.length - Dlugosc) > .12f || Mathf.Abs(final.length - Dlugosc - DodatkowyCzas) > .12f ||
            korzenie == null || korzenie.Length != 3 || !korzenie[0] || !korzenie[1] || !korzenie[2] || !ZapamietajSzkielety())
        {
            Debug.LogError("Rodeo Wawer — sprawdź oborę, trzy byki, pełny klip 09 oraz ścieżki 73 i 79 s.", this);
            enabled = false;
            return;
        }
        zaklady.Wczytaj();
        ostatniTermin = PlayerPrefs.GetInt(KluczDnia, -1);
        standard = dzwiek.clip;
        ruch.playAutomatically = false;
        ruch.Stop();
        klip.wrapMode = WrapMode.ClampForever;
        klip.speed = 0f;
        Probkuj(0);
        OdczytajPare();
        Stan = Faza.Gotowy;
    }

    // Na arenie zachowaj pełne, sprawdzone pozy. Zegar i audio płyną bez kwantyzacji.
    // Powtórne wywołanie dla tej samej klatki zatrzymuje już wyświetlaną pozę.
    int ostatniaNaArenie = -1;
    // Pozy 1587, 1875, 2019 i 2163 łączą się z 522 na tej samej osi 24 Hz.
    // Podstawiamy obie krawędzie, więc w czasie pokazu nie powtarzamy klatki 522.
    public static int KlatkaAreny(int numer, bool finalny)
    {
        if (numer >= 522 && numer <= 1098) return 1587 + numer - 522;
        if (numer > 1098) numer -= 576;
        if (finalny && numer >= 612) return numer <= 828 ? 1370 + numer - 612 : numer - 144;
        return numer;
    }

    void Probkuj(float t)
    {
        Czas = t;
        if (!skrot && t >= 7.90f && t < PoczatekPowrotu + Dodatek)
        {
            // Kompensacja zaokrąglenia czasu float tuż przy granicy pełnej próbki.
            int numer = KlatkaAreny(Mathf.Max(190, (int)(t * 24f)), ZUpadkiem);
            if (numer == ostatniaNaArenie) return;
            ostatniaNaArenie = numer;
            t = numer / 24f;
        }
        else
        {
            ostatniaNaArenie = -1;
            if (!skrot && t >= PoczatekPowrotu + Dodatek) t -= DlugoscWstawki + Dodatek;
        }
        Klatka = Mathf.RoundToInt(t * 24f);
        klip.enabled = true;
        klip.weight = 1;
        klip.time = t;
        ruch.Sample();
        klip.enabled = false;
    }

    bool PrzyTrybunach()
    {
        if (!widz) widz = FindAnyObjectByType<BraxGymPlayer>();
        if (!widz || !widz.ready || widz.Martwy || widz.KoniecGry || widz.championsCar || widz.vessel) return false;
        // Układ wzgórza w jednostkach świata. Widz może stać albo siedzieć.
        var p = widz.transform.position - transform.position;
        return p.z < -4f && p.z > -31f && Mathf.Abs(p.x) < 19f && Mathf.Abs(p.y) < 12f;
    }

    // Domyślnie tak jak w gali Mistrzów. Pierwszy sygnał zewnętrznego kalendarza
    // wyłącza wewnętrzny odczyt czasu urządzenia, aby nie powstały dwa harmonogramy.
    public bool CzasGry(System.DateTime lokalny)
    {
        if (!KalendarzZewnetrzny)
        {
            KalendarzZewnetrzny = true;
            poprzedniaData = default(System.DateTime);
            if (zapowiedz && zaklady.Otwarty && zaplanowano.Date != lokalny.Date)
            {
                zaklady.Anuluj();
                zapowiedz = false;
            }
        }
        return SprawdzTermin(lokalny);
    }

    void ZapiszDzien(int dzien)
    {
        ostatniTermin = dzien;
        PlayerPrefs.SetInt(KluczDnia, dzien);
        PlayerPrefs.Save();
    }

    bool SprawdzTermin(System.DateTime teraz)
    {
        if (!isActiveAndEnabled || Stan == Faza.Brak || PauzaGry) return false;
        var przed = poprzedniaData;
        poprzedniaData = teraz;
        if (zapowiedz && (teraz.Date != zaplanowano.Date || teraz < zaplanowano.AddSeconds(-30)))
        {
            if (zaklady.Otwarty) zaklady.Anuluj();
            zapowiedz = false;
        }
        if (teraz.DayOfWeek != System.DayOfWeek.Friday && teraz.DayOfWeek != System.DayOfWeek.Sunday)
            return false;
        var start = teraz.Date.AddHours(19);
        int dzien = (int)(teraz.Date.Ticks / System.TimeSpan.TicksPerDay);
        if (ostatniTermin >= dzien) return false;
        if (teraz < start)
        {
            if (teraz < start.AddSeconds(-30) || zaklady.Otwarty || Trwa || !PrzyTrybunach()) return false;
            if (MoznaReset && !ResetPokazu()) return false;
            if (!ZamowFinal(true, (int)System.Math.Ceiling((start - teraz).TotalSeconds))) return false;
            zaplanowano = start;
            return true;
        }
        // Uznaj także przeskok przez 19.00 w tej samej sesji, bez nadrabiania dawnych dni.
        if (!zapowiedz && teraz >= start.AddMinutes(1) && !(przed.Date == teraz.Date && przed < start)) return false;
        if (zapowiedz && zaklady.Otwarty)
        {
            startTerminu = true;
            zaklady.TerminNadszedl();
            return PrzyjmijStart();
        }
        // Nie przerywaj już trwającej ręcznej rundy lub kuponu.
        if (zaklady.Otwarty) { ZapiszDzien(dzien); return false; }
        if (Trwa && !MoznaPowrot)
        {
            ZapiszDzien(dzien);
            if (dalej != Dalej.Wypas || (Stan != Faza.Wyjscie && Stan != Faza.Otwieranie)) return false;
            Program(true);
            NastepnaPara();
            dalej = Dalej.Pokaz;
            return true;
        }
        if (MoznaReset && !ResetPokazu()) return false;
        // Bez obecnego widza lub gdy scena wystartowała po zamknięciu okna:
        // zero stawki, żadnej zmiany obsady na pastwisku.
        if (!MoznaStart || !Rozpocznij(Dalej.Pokaz, true,
            MoznaPowrot ? 0 : BraxWawerZaklady.Losuj(Pierwszy, Drugi))) return false;
        ZapiszDzien(dzien);
        return true;
    }

    void Program(bool zUpadkiem)
    {
        ZUpadkiem = zUpadkiem;
        var glos = ZUpadkiem ? final : standard;
        if (dzwiek.clip == glos) return;
        dzwiek.Stop();
        dzwiek.clip = glos;
        zatrzymanyDzwiek = false;
        if (Trwa) GrajOd(CzasAudio);
    }

    bool ZamowFinal(bool kalendarz, int oknoSekund = 30)
    {
        if (!isActiveAndEnabled || !MoznaStart || !obora || !dzwiek || !standard || !final || PauzaGry) return false;
        if (MoznaPowrot) return Rozpocznij(Dalej.Pokaz, true); // obsada ustalona jeszcze w oborze
        // Przez cały czas przyjmowania stawek prezentowana jest wyłącznie para.
        zaklady.Otworz(Pierwszy, Drugi, kalendarz, oknoSekund);
        zapowiedz = kalendarz && zaklady.Otwarty;
        startTerminu = false;
        return zaklady.Otwarty;
    }

    bool PrzyjmijStart()
    {
        if (!zaklady.Gotowy || Pauza || (zapowiedz ? !startTerminu : !wZasiegu)) return false;
        if (Stan != Faza.Gotowy || !ZamknietaObora)
        {
            zaklady.Anuluj();
            zapowiedz = false;
            return false;
        }
        int wynik = zaklady.Zamknij();
        if (wynik == 0) return false;
        if ((wynik != Pierwszy && wynik != Drugi) || !Rozpocznij(Dalej.Pokaz, true, wynik))
        {
            zaklady.Anuluj();
            zapowiedz = false;
            return false;
        }
        rozliczyc = true;
        if (zapowiedz)
        {
            ostatniTermin = (int)(zaplanowano.Date.Ticks / System.TimeSpan.TicksPerDay);
            PlayerPrefs.SetInt(KluczDnia, ostatniTermin);
        }
        zapowiedz = false;
        zaklady.Wystartowal();
        return true;
    }

    public bool StartPokazu() => ZamowFinal(false);
    public bool StartKlasyczny() => Rozpocznij(Dalej.Pokaz, false);
    public bool StartWypasu() => Rozpocznij(Dalej.Wypas, false);
    public bool Powrot()
    {
        if (!isActiveAndEnabled || !MoznaPowrot || !obora || PauzaGry) return false;
        dalej = Dalej.Obora;
        return true;
    }

    void NastepnaPara()
    {
        // Wczytanie dopiero po resecie, w zamkniętych boksach.
        PlayerPrefs.SetInt(Klucz, (para + 1) % 3);
        PlayerPrefs.Save();
    }

    bool Rozpocznij(Dalej cel, bool zUpadkiem, int wylosowany = 0)
    {
        if (!isActiveAndEnabled || !MoznaStart || !obora || !dzwiek || !standard || !final || PauzaGry) return false;
        if (MoznaPowrot)
        {
            if (cel != Dalej.Pokaz) return false;
            Program(zUpadkiem);
            if (zUpadkiem) NastepnaPara();
            dalej = cel;
            return true;
        }
        // Trening oraz wypas również otrzymują role przed otwarciem wrót,
        // lecz nie dopuszczają typowania ani ponownego losowania na pastwisku.
        if (zUpadkiem && wylosowany == 0) return false;
        UstawPare(wylosowany != 0 ? wylosowany : BraxWawerZaklady.Losuj(Pierwszy, Drugi));
        Program(zUpadkiem);
        dalej = cel;
        skrot = wznowienie = false;
        zegar = 0;
        obora.pokaz = true;
        Stan = Faza.Otwieranie;
        GrajOd(0f);
        if (zUpadkiem) PlayerPrefs.SetInt(Klucz, (para + 1) % 3);
        return true;
    }

    public bool ResetPokazu()
    {
        if (!isActiveAndEnabled || !MoznaReset || !ZamknietaObora || PauzaGry) return false;
        // Obie końcówki są w tych samych boksach. Projekt sprawdza je przy imporcie.
        zegar = 0;
        skrot = false;
        Program(false);
        OdczytajPare();
        Probkuj(0);
        Stan = Faza.Gotowy;
        return true;
    }

    bool Wrota(bool otworz)
    {
        przeszkoda = false;
        bool gotowe = true;
        for (int i = 0; i < 3; ++i)
        {
            if (otworz ? obora.Otwarte(i) : obora.Zamkniete(i)) continue;
            gotowe = false;
            if (!otworz && obora.Zajete(i)) { przeszkoda = true; continue; }
            obora.UstawWrota(i, otworz);
        }
        return gotowe;
    }

    bool MaDzwiek => dzwiek && dzwiek.isActiveAndEnabled && dzwiek.clip &&
        dzwiek.clip.samples > 0 && dzwiek.clip.frequency > 0;
    int ProbkaAudio(float t) => Mathf.Clamp(Mathf.RoundToInt(t * dzwiek.clip.frequency), 0, dzwiek.clip.samples - 1);

    void GrajOd(float t)
    {
        bool kontynuuj = zatrzymanyDzwiek;
        zatrzymanyDzwiek = false;
        if (!MaDzwiek || t >= dzwiek.clip.length) return;
        dzwiek.pitch = Mathf.Clamp(Time.timeScale, .1f, 3f);
        dzwiek.timeSamples = ProbkaAudio(t);
        if (kontynuuj) dzwiek.UnPause();
        else if (!dzwiek.isPlaying) dzwiek.Play();
    }

    void Wstrzymaj(bool poPrzerwie = true)
    {
        if (dzwiek && dzwiek.isPlaying) { dzwiek.Pause(); zatrzymanyDzwiek = true; }
        if (Trwa) wznowienie = poPrzerwie;
    }

    void OnDisable()
    {
        Wstrzymaj();
        wZasiegu = false;
        palec = -1;
        if (zaklady.Otwarty) zaklady.Anuluj();
        zapowiedz = false;
    }
    void OnApplicationPause(bool pauza)
    {
        pauzaAplikacji = pauza;
        if (pauza) { palec = -1; Wstrzymaj(); }
    }

    // Najwyżej jedna próbka na wyświetlaną klatkę. Jeżeli minął pierwszy styk, wyświetl
    // właśnie tę pozę. Następna klatka odczyta cały czas nadal zapisany w zegarze.
    float Styk(float cel)
    {
        if (Czas < RogiA && cel >= RogiA) return RogiA;
        if (Czas < ZderzenieBokami && cel >= ZderzenieBokami) return ZderzenieBokami;
        if (Czas < Mijanka && cel >= Mijanka) return Mijanka;
        if (Czas < Napor && cel >= Napor) return Napor;
        if (Czas < Kontra && cel >= Kontra) return Kontra;
        if (Czas < Zwarcie && cel >= Zwarcie) return Zwarcie;
        if (Czas < Podbicie && cel >= Podbicie) return Podbicie;
        if (Czas < Ladowanie && cel >= Ladowanie) return Ladowanie;
        if (Czas < Flanka && cel >= Flanka) return Flanka;
        if (Czas < Odrzut && cel >= Odrzut) return Odrzut;
        if (Czas < CiosWBark && cel >= CiosWBark) return CiosWBark;
        if (ZUpadkiem && Czas < Upadek && cel >= Upadek) return Upadek;
        if (Czas < RogiB + Dodatek && cel >= RogiB + Dodatek) return RogiB + Dodatek;
        return cel;
    }

    void OnDestroy()
    {
        if (zaklady.Otwarty || rozliczyc) zaklady.Anuluj();
        rozliczyc = false;
        if (obora && Trwa) obora.pokaz = false;
    }

    void LateUpdate()
    {
        if (!obora || !ruch) { Wstrzymaj(); enabled = false; return; }
        if (Time.unscaledTime >= sprawdzPo)
        {
            sprawdzPo = Time.unscaledTime + .25f;
            wZasiegu = PrzyTrybunach();
        }
        if (!Trwa && wznowienie) wznowienie = false;
        bool trwal = Trwa;
        if (!KalendarzZewnetrzny && SprawdzTermin(System.DateTime.Now) && !trwal) return;
        bool bylPanel = zaklady.Otwarty;
        zaklady.Krok(Pauza, wZasiegu);
        if (zaklady.Otwarty)
        {
            palec = -1;
            PrzyjmijStart();
            return;
        }
        if (bylPanel) { zapowiedz = false; palec = -1; return; }
        Dotyk();
        if (!Trwa) return;
        if (PauzaGry) { Wstrzymaj(); return; }
        if (wznowienie)
        {
            // Pierwsza delta po powrocie z tła może obejmować czas uśpienia.
            // Zacznij od niezmienionej pozycji i tej samej próbki dźwięku.
            wznowienie = false;
            if (zatrzymanyDzwiek) GrajOd(CzasAudio);
            return;
        }
        if (Time.deltaTime <= 0f) return;
        // Przy wrotach obowiązuje taki sam limit jak w sterowniku obory.
        // Na arenie zostaw rzeczywiste tempo również poniżej 10 kl./s.
        float limit = skrot ? KoniecSkrotu : Dlugosc + Dodatek;
        float krok = Mathf.Min(Time.deltaTime, Stan == Faza.Pokaz ? .33f : .1f);
        double cel = System.Math.Min(limit, zegar + krok);
        if (Stan != Faza.Zamykanie && cel >= Otwarcie && !Wrota(true))
        {
            if (Czas >= Otwarte) { Wstrzymaj(false); return; }
            cel = System.Math.Min(cel, Otwarte);
        }
        bool przelacz = !skrot && cel >= WypasB && dalej != Dalej.Pokaz;
        if (przelacz)
        {
            // Pętlę i powrót łączymy na identycznych pozach bez próbkowania
            // odcinka (49, 1177/24) pomiędzy wariantami powrotu.
            skrot = dalej == Dalej.Obora;
            cel = (skrot ? ZPastwiska : WypasA) + (cel - WypasB);
        }
        zegar = cel;
        float t = skrot ? (float)zegar : Styk((float)zegar);
        if (przelacz || t > Czas) Probkuj(t);
        if (przelacz || zatrzymanyDzwiek) GrajOd(CzasAudio);
        if (rozliczyc && Zwyciezca != 0)
        {
            rozliczyc = false;
            zaklady.Rozlicz();
        }
        if (Czas >= (skrot ? BoksPoWypasie : WOborze + Dodatek))
        {
            Stan = Faza.Zamykanie;
            bool zamkniete = Wrota(false);
            if (Czas >= (skrot ? KoniecSkrotu : Dlugosc + Dodatek))
            {
                if (dzwiek && dzwiek.isPlaying) dzwiek.Stop();
                if (zamkniete)
                {
                    Stan = Faza.Koniec;
                    obora.pokaz = false;
                }
                return;
            }
        }
        else if (skrot || Czas >= PoczatekPowrotu + Dodatek) Stan = Faza.Powrot;
        else if (Czas >= WypasB) Stan = Faza.Pokaz;
        else if (Czas >= WypasA) Stan = Faza.Wypas;
        else if (Czas >= Otwarte) Stan = Faza.Wyjscie;
        if (MaDzwiek && CzasAudio < dzwiek.clip.length)
        {
            if (!dzwiek.isPlaying) GrajOd(CzasAudio);
            // Korekta dopiero po rozjechaniu o ok. jedną klatkę przy 30 Hz.
            // Pozycja próbek nie zależy od długości pakietu skompresowanego OGG.
            dzwiek.pitch = Mathf.Clamp(Time.timeScale * (krok / Time.deltaTime), .1f, 3f);
            int indeks = ProbkaAudio(CzasAudio);
            if (Mathf.Abs(dzwiek.timeSamples - indeks) > dzwiek.clip.frequency / 30f)
                dzwiek.timeSamples = indeks;
        }
    }

    GUIStyle napis;
    int palec = -1, wybrany;

    static Rect Panel()
    {
        Rect safe = Screen.safeArea;
        float h = Mathf.Clamp(Mathf.Min(safe.width, safe.height) * .09f, 42f, 112f);
        // Obok portfela i MENU zachowaj miejsce na kwotę oraz przycisk pauzy.
        float skala = Mathf.Min(Screen.width, Screen.height);
        bool wasko = safe.width < skala * 1.48f;
        float lewa = safe.xMin + (wasko ? 6f : .12f * skala);
        float prawa = safe.xMax - (wasko ? 6f : .52f * skala);
        float w = Mathf.Min(prawa - lewa, h * 13.8f);
        float x = Mathf.Clamp(safe.center.x - w * .5f, lewa, Mathf.Max(lewa, prawa - w));
        float y = Screen.height - safe.yMax + (wasko ? .255f * skala : h * .2f);
        return new Rect(x, y, w, h);
    }

    static Rect Pole(Rect panel, int i)
    {
        float szer = (panel.width - 12f) / 3f;
        return new Rect(panel.x + i * (szer + 6f), panel.y, szer, panel.height);
    }

    int Wybor(Vector2 ekran)
    {
        var p = new Vector2(ekran.x, Screen.height - ekran.y);
        var panel = Panel();
        if (MoznaReset && panel.Contains(p)) return 4;
        if (MoznaStart)
            for (int i = 0; i < 3; ++i) if (Pole(panel, i).Contains(p)) return i + 1;
        return 0;
    }

    void Wybierz(int i)
    {
        if (i == 4) ResetPokazu();
        else if (i == 1) StartPokazu();
        else if (i == 2) StartKlasyczny();
        else if (i == 3) { if (MoznaPowrot) Powrot(); else StartWypasu(); }
    }

    void Dotyk()
    {
        if (!wZasiegu || Pauza || Input.simulateMouseWithTouches || (!MoznaStart && !MoznaReset) ||
            Input.touchCount == 0)
        {
            palec = -1;
            return;
        }
        for (int i = 0; i < Input.touchCount; ++i)
        {
            Touch dotyk = Input.GetTouch(i);
            if (dotyk.phase == TouchPhase.Began && palec < 0)
            {
                wybrany = Wybor(dotyk.position);
                if (wybrany != 0) palec = dotyk.fingerId;
            }
            if (palec != dotyk.fingerId) continue;
            if (dotyk.phase == TouchPhase.Canceled || Wybor(dotyk.position) != wybrany) palec = -1;
            else if (dotyk.phase == TouchPhase.Ended)
            {
                palec = -1;
                Wybierz(wybrany);
                return;
            }
        }
    }

    static void Prostokat(Rect r, Color kolor)
    {
        var dawny = GUI.color;
        GUI.color = kolor;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = dawny;
    }

    void Tekst(Rect pole, string wartosc, Color kolor)
    {
        napis.normal.textColor = kolor;
        GUI.Label(pole, wartosc, napis);
    }

    void OnGUI()
    {
        if (Stan == Faza.Brak || PauzaGry) return;
        bool bylPanel = zaklady.Otwarty;
        if (wZasiegu) zaklady.Rysuj();
        if (!wZasiegu || bylPanel || zaklady.Otwarty) return;
        if (przycisk == null)
        {
            przycisk = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            napis = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        }
        Rect pole = Panel();
        napis.fontSize = Mathf.RoundToInt(Mathf.Min(pole.height * .38f, pole.width / 24f));
        bool klik = Input.simulateMouseWithTouches || Input.touchCount == 0;
        przycisk.fontSize = Mathf.RoundToInt(Mathf.Min(pole.height * .34f, pole.width / 31f));
        if (MoznaStart)
        {
            for (int i = 0; i < 3; ++i)
            {
                string opis = i == 0 ? (MoznaPowrot ? "Finał" : "Finał • typuj") :
                    i == 1 ? "Trening" : MoznaPowrot ? "Do obory" : "Wypas";
                if (GUI.Button(Pole(pole,i), opis, przycisk) && klik) { Wybierz(i+1); return; }
            }
            return;
        }
        if (MoznaReset && GUI.Button(pole, GUIContent.none, przycisk) && klik) { Wybierz(4); return; }
        Prostokat(pole,tlo);
        string faza = MoznaReset ? (ZamknietaObora ? "Następny pokaz" : "Zamknij wrota obory") : Status;
        if (dalej != Dalej.Pokaz)
        {
            Tekst(pole, faza, jasny);
            return;
        }
        // Stała kolejność na pasku wyniku, niezależna od losowania. Żadnych etykiet w świecie.
        var lewy = BraxWawerByk.Dla(Pierwszy);
        var prawy = BraxWawerByk.Dla(Drugi);
        float a = pole.width * .165f, b = pole.width * .117f;
        napis.fontSize = Mathf.RoundToInt(Mathf.Min(pole.height * .38f, a / 4.6f));
        Tekst(new Rect(pole.x,pole.y,a,pole.height), lewy.Imie, lewy.Akcent);
        string wynik = Zwyciezca == 0 ? "–" : Zwyciezca == Pierwszy ? "1 : 0" : "0 : 1";
        Tekst(new Rect(pole.x+a,pole.y,b,pole.height), wynik, jasny);
        Tekst(new Rect(pole.x+a+b,pole.y,a,pole.height), prawy.Imie, prawy.Akcent);
        float od = 2f*a + b;
        napis.fontSize = Mathf.RoundToInt(Mathf.Min(pole.height * .34f, (pole.width-od) / 14f));
        Tekst(new Rect(pole.x+od,pole.y,pole.width-od,pole.height), faza, jasny);
    }
}
