#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// INTERFEJS PRZED GRĄ: uruchamianie, ekran startowy, wczytywanie, ustawienia. Wygląd według trzech ekranów zaakceptowanych przez właściciela 25.12.2026.
// Układ i kolory są w Resources/Interfejs/Ekrany.uxml i Styl.uss (dwuklik w Unity otwiera UI Builder); tu tylko zachowanie: przyciski, pad, postęp, muzyka.
// Muzyka („Championship Ready” właściciela) gra bez przerwy od uruchomienia do wejścia do miasta i tam łagodnie cichnie.
// Kolejność: BraxStart (scena startowa) woła Uruchamianie → EkranStartowy → Wczytywanie; ekran wczytywania zostaje, aż okolica gracza jest naprawdę gotowa.
[DefaultExecutionOrder(-8000)]
public sealed class BraxInterfejs : MonoBehaviour
{
    public enum Ekran { Brak, Uruchamianie, Start, Wczytywanie, Ustawienia }
    static BraxInterfejs inst;
    /// <summary>któryś z ekranów zasłania grę: postać stoi, pad nie rusza kursorem</summary>
    public static bool Widoczny => inst && inst.ekran != Ekran.Brak;

    Ekran ekran, powrot; UIDocument dok; VisualElement tlo, jasnosc, uruchPostep, uruchSwiatlo, pasekPostep, pasekSwiatlo, wierszeEl, zakladkiEl;
    readonly Dictionary<Ekran, VisualElement> ekrany = new Dictionary<Ekran, VisualElement>();
    Label procent, miejsce, wskazowka; readonly List<Label> menu = new List<Label>(); int menuWybor, wynik;
    float cel, pokazany; string opisMiejsca = ""; int procentPokazany = -1; bool blad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        var drzewo = Resources.Load<VisualTreeAsset>("Interfejs/Ekrany");
        if (!drzewo) { Debug.LogError("BRAX_UI brak Resources/Interfejs/Ekrany.uxml, zostaje stary ekran"); return; }
        var g = new GameObject("BRAXHORN interfejs"); g.SetActive(false); DontDestroyOnLoad(g);
        var p = ScriptableObject.CreateInstance<PanelSettings>(); p.name = "BRAXHORN panel"; p.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Interfejs/BraxTemat");
        p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(1920, 1080); p.screenMatchMode = PanelScreenMatchMode.Expand; p.sortingOrder = 100;
        var d = g.AddComponent<UIDocument>(); d.panelSettings = p; d.visualTreeAsset = drzewo;
        inst = g.AddComponent<BraxInterfejs>(); inst.dok = d; g.SetActive(true);
    }

    // drzewo ekranów buduje UIDocument przy włączeniu; tu podpięcie, gdy jest już gotowe
    bool Gotowe()
    {
        if (tlo != null) return true; var r = dok ? dok.rootVisualElement : null; if (r == null || r.Q("calosc") == null) return false;
        r.style.position = Position.Absolute; r.style.left = r.style.top = r.style.right = r.style.bottom = 0f;
        tlo = r.Q("tlo"); jasnosc = r.Q("jasnosc"); uruchPostep = r.Q("uruchamianie-postep"); uruchSwiatlo = r.Q("uruchamianie-swiatlo"); pasekPostep = r.Q("postep"); pasekSwiatlo = r.Q("swiatlo");
        procent = r.Q<Label>("procent"); miejsce = r.Q<Label>("miejsce"); wskazowka = r.Q<Label>("wskazowka"); wierszeEl = r.Q("wiersze"); zakladkiEl = r.Q("zakladki");
        ekrany[Ekran.Uruchamianie] = r.Q("uruchamianie"); ekrany[Ekran.Start] = r.Q("start"); ekrany[Ekran.Wczytywanie] = r.Q("wczytywanie"); ekrany[Ekran.Ustawienia] = r.Q("ustawienia");
        foreach (var e in ekrany.Values) e.style.display = DisplayStyle.None;
        menu.Clear(); foreach (var n in new[] { "graj", "do-ustawien", "wyjscie" }) menu.Add(r.Q<Label>(n));
        for (int i = 0; i < menu.Count; i++) { int nr = i; menu[i].RegisterCallback<PointerMoveEvent>(e => { if (e.deltaPosition.sqrMagnitude > .01f) WybierzMenu(nr); }); menu[i].RegisterCallback<ClickEvent>(e => { WybierzMenu(nr); Zatwierdz(); }); }
        r.Q("calosc").style.display = DisplayStyle.None; Napisy(); return true;
    }
    void OnEnable() { SceneManager.sceneLoaded += Scena; }
    void OnDisable() { SceneManager.sceneLoaded -= Scena; }

    // ---------------- wejścia z BraxStart ----------------
    /// <summary>false = brak plików interfejsu, zostaje stary ekran</summary>
    public static bool Uruchamianie()
    {
        if (!inst || !inst.Gotowe()) { Debug.LogError("BRAX_UI ekrany nie są gotowe, zostaje stary ekran"); return false; }
        inst.Pokaz(Ekran.Uruchamianie); inst.MuzykaGraj(); inst.cel = .35f; return true;
    }
    public static void EkranStartowy() { if (inst) { inst.wynik = 0; inst.WybierzMenu(0); inst.Pokaz(Ekran.Start); } }
    /// <summary>1 = GRAJ</summary>
    public static int Wybor() { if (!inst) return 0; int w = inst.wynik; inst.wynik = 0; return w; }
    public static void Wczytywanie(string nazwa) { if (!inst) return; inst.pokazany = 0f; inst.Miejsce(nazwa); inst.wskaz = -1; inst.Pokaz(Ekran.Wczytywanie); }
    /// <summary>postęp wczytywania samego miasta 0–1 (reszta paska to okolica gracza)</summary>
    public static void Postep(float p) { if (inst) inst.cel = inst.ekran == Ekran.Uruchamianie ? p : Mathf.Clamp01(p) * CzescMiasta; }
    public static void Blad(string t) { if (!inst) return; inst.blad = true; inst.Pokaz(Ekran.Wczytywanie); inst.Miejsce(t); }
    /// <summary>ustawienia otwarte z gry (menu): po zamknięciu wraca gra</summary>
    public static bool Ustawienia() { if (!inst || !inst.Gotowe()) return false; inst.powrot = Ekran.Brak; inst.OtworzUstawienia(); return true; }

    // ---------------- ekrany ----------------
    void Pokaz(Ekran e)
    {
        if (ekran == e) return; var stary = ekran; ekran = e; var calosc = dok.rootVisualElement.Q("calosc");
        if (e != Ekran.Brak) { calosc.style.display = DisplayStyle.Flex; calosc.style.opacity = 1f; calosc.style.transitionDuration = StyleKeyword.Null; }
        foreach (var p in ekrany)
        {
            var el = p.Value; bool tak = p.Key == e;
            if (tak) { el.style.display = DisplayStyle.Flex; el.schedule.Execute(() => { if (ekran == e) el.AddToClassList("ekran--widac"); }).StartingIn(20); }
            else if (el.ClassListContains("ekran--widac")) { var k = p.Key; el.RemoveFromClassList("ekran--widac"); el.schedule.Execute(() => { if (ekran != k) el.style.display = DisplayStyle.None; }).StartingIn(480); }
        }
        tlo.EnableInClassList("tlo--ustawienia", e == Ekran.Ustawienia);
        if (e == Ekran.Brak)
        {
            // miasto odsłania się łagodnie
            calosc.style.transitionProperty = new List<StylePropertyName> { "opacity" }; calosc.style.transitionDuration = new List<TimeValue> { new TimeValue(stary == Ekran.Wczytywanie ? .9f : .3f) };
            calosc.style.opacity = 0f; calosc.schedule.Execute(() => { if (ekran == Ekran.Brak) calosc.style.display = DisplayStyle.None; }).StartingIn(1000);
        }
        Podpowiedzi(); JasnoscTla(); Debug.Log("BRAX_UI ekran " + stary + " → " + e);
    }

    void Miejsce(string t) { if (opisMiejsca == t) return; opisMiejsca = t; miejsce.text = t; }

    void Napisy()
    {
        var r = dok.rootVisualElement; r.Q<Label>("uruchamianie-napis").text = T("URUCHAMIANIE", "STARTING"); r.Q<Label>("wczytywanie-napis").text = T("Wczytywanie", "Loading"); r.Q<Label>("ustawienia-tytul").text = T("Ustawienia", "Settings");
        menu[0].text = T("GRAJ", "PLAY"); menu[1].text = T("USTAWIENIA", "SETTINGS"); menu[2].text = T("WYJŚCIE", "QUIT"); jezyk = BraxTeksty.Wersja;
    }
    int jezyk; static bool En => BraxTeksty.Aktualny == BraxTeksty.Jezyk.EN; static string T(string pl, string en) => En ? en : pl;

    // ---------------- co klatkę ----------------
    bool byl; int znakPada = -1; float nastPowtorka, nastSluchacz; int kierunekX, kierunekY;
    void Update()
    {
        Muzyka();
        if (ekran == Ekran.Brak) return;
        if (jezyk != BraxTeksty.Wersja) { Napisy(); if (ekran == Ekran.Ustawienia) Zakladka(zakladka); }
        int znak = BraxPC.Pad ? 1 + (int)BraxPad.Rodzaj : 0; if (znak != znakPada) { znakPada = znak; Podpowiedzi(); }
        float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        if (ekran == Ekran.Uruchamianie)
        {
            pokazany = Mathf.MoveTowards(pokazany, cel, dt * .9f); Pasek(uruchPostep, uruchSwiatlo, pokazany, 340f);
        }
        else if (ekran == Ekran.Wczytywanie) { Miasto(dt); Wskazowki(); }
        else if (ekran == Ekran.Start) StartKlawisze();
        else if (ekran == Ekran.Ustawienia) UstawieniaKlawisze();
    }

    static void Pasek(VisualElement postep, VisualElement swiatlo, float p, float szer)
    {
        postep.style.width = Length.Percent(p * 100f); swiatlo.style.width = Mathf.Max(64f, p * szer + 52f); swiatlo.style.opacity = Mathf.Clamp01(p * 12f);
    }

    // ---------------- wczytywanie: prawdziwy postęp ----------------
    const float CzescMiasta = .6f, CzescOkolicy = .3f; float miastoOd = -1f, okolicaOd = -1f; int wskaz = -1; float wskazDo;
    void Miasto(float dt)
    {
        if (!blad && !BraxStart.Pokazuje)
        {
            // scena miasta już stoi: teraz dzielnice wokół gracza
            if (miastoOd < 0f) { miastoOd = Time.unscaledTime; Application.backgroundLoadingPriority = ThreadPriority.High; }
            int razem = Mathf.Max(1, BraxChampionsObszary.StartRazem);
            if (BraxChampionsObszary.Teraz != null) Miejsce(NazwaMiejsca(BraxChampionsObszary.Teraz));
            if (!BraxChampionsObszary.Gotowe) cel = CzescMiasta + CzescOkolicy * Mathf.Clamp01((float)BraxChampionsObszary.StartGotowe / razem);
            else
            {
                // najbliższe dzielnice są; ekran czeka jeszcze na resztę okolicy, żeby nic nie rysowało się przed graczem
                if (okolicaOd < 0f) { okolicaOd = Time.unscaledTime; Application.backgroundLoadingPriority = ThreadPriority.High; }
                float t = Time.unscaledTime - okolicaOd; bool spokoj = BraxChampionsObszary.Spokoj && BraxChampionsObszary.Laduje == 0;
                cel = spokoj ? 1f : Mathf.Max(cel, CzescMiasta + CzescOkolicy + (1f - CzescMiasta - CzescOkolicy) * .9f * (1f - Mathf.Exp(-t / 12f)));
                if (spokoj && pokazany > .995f && t > 1.2f || t > 60f) { Koniec(); return; }
            }
            // miasto bez dzielnic (scena próbna) albo coś utknęło: nie trzymaj gracza na ekranie wczytywania
            float od = Time.unscaledTime - miastoOd; if (od > 240f || od > 3f && BraxChampionsObszary.Razem == 0) { Koniec(); return; }
        }
        pokazany = Mathf.MoveTowards(pokazany, cel, dt * Mathf.Max(.08f, (cel - pokazany) * 2.5f));
        int p = Mathf.Clamp(Mathf.FloorToInt(pokazany * 100f + .01f), 0, 100); if (p != procentPokazany) { procentPokazany = p; procent.text = p.ToString(); }
        Pasek(pasekPostep, pasekSwiatlo, pokazany, dok.rootVisualElement.resolvedStyle.width - 192f);
    }
    void Koniec()
    {
        Application.backgroundLoadingPriority = ThreadPriority.BelowNormal; miastoOd = okolicaOd = -1f; cisza = true; Pokaz(Ekran.Brak);
    }

    static readonly string[,] Rady =
    {
        { "{A} skok · {X} akcja · {RT} cios · {B} kop", "{A} jump · {X} action · {RT} punch · {B} kick" },
        { "Mapa miasta jest pod przyciskiem {WSTECZ}.", "The city map is on the {WSTECZ} button." },
        { "Mocniej wychylona gałka to bieg, lekko wychylona to spacer.", "Push the stick all the way to run, slightly to walk." },
        { "Menu gry otworzysz przyciskiem {START}.", "Open the game menu with {START}." },
        { "W aucie {RT} to gaz, {LT} hamulec, a {A} hamulec ręczny.", "In a car {RT} is gas, {LT} is brake and {A} is the handbrake." },
    };
    static readonly string[,] RadyKlawiatura =
    {
        { "SPACJA skok · E akcja · lewy przycisk cios · prawy kop", "SPACE jump · E action · left button punch · right button kick" },
        { "Mapa miasta jest pod klawiszem M, a dziennik pod J.", "The city map is on M, the journal on J." },
        { "Przytrzymaj SHIFT, żeby biec.", "Hold SHIFT to run." },
        { "Menu gry otworzysz klawiszem ESC.", "Open the game menu with ESC." },
        { "W aucie SPACJA to hamulec ręczny.", "In a car SPACE is the handbrake." },
    };
    void Wskazowki()
    {
        if (blad) { wskazowka.text = ""; return; }
        if (wskaz >= 0 && Time.unscaledTime < wskazDo) return;
        wskaz = wskaz < 0 ? UnityEngine.Random.Range(0, Rady.GetLength(0)) : (wskaz + 1) % Rady.GetLength(0); wskazDo = Time.unscaledTime + 7f;
        wskazowka.text = BraxPC.Pad ? BraxPad.Podpisz(Rady[wskaz, En ? 1 : 0]) : RadyKlawiatura[wskaz, En ? 1 : 0];
    }

    static readonly Dictionary<string, string> Miejsca = new Dictionary<string, string>
    {
        { "A1_Arena", "Arena Mistrzów" }, { "Akademia_MMA", "Akademia MMA" }, { "Aquapark", "Aquapark" }, { "Arena_2", "Arena 2" }, { "D2_Dworzec", "Dworzec" }, { "Dom_Wawerow", "Dom Wawerów" }, { "E1_Rozrywka", "Centrum rozrywki" },
        { "G1_Galeria", "Galeria Główna" }, { "H4_Fitness", "Centrum Fitness" }, { "Komisariat_X400", "Komisariat policji" }, { "Osiedle_Polnoc", "Osiedle Północ" }, { "PULS_Dyskoteka", "Dyskoteka PULS" }, { "Park_Centralny", "Park Centralny" },
        { "Restauracja_Marina", "Restauracja Marina" }, { "Sala_Bokserska_1", "Sala bokserska" }, { "Salon_BraxhornAuto", "Salon Braxhorn Auto" }, { "Stacja_Paliw", "Stacja paliw" }, { "Szpital_Z650", "Szpital" }, { "T03_HotelSobczak", "Hotel Sobczak" },
        { "T09_BraxhornTower", "Braxhorn Tower" }, { "T11_Kasyno", "Kasyno Wawer" },
    };
    static string NazwaMiejsca(string scena)
    {
        string s = scena.Replace("Mistrzowie_", "").Replace("_Wnetrze", "");
        if (Miejsca.TryGetValue(s, out var n)) return n;
        if (s.EndsWith("_Metro")) return "Metro"; if (s.StartsWith("Dom_Polnoc")) return "Osiedle Północ"; if (s.StartsWith("X1130")) return "Wille"; if (s.EndsWith("_Apartamenty")) return "Apartamenty"; if (s.EndsWith("_Wiezowiec")) return "Wieżowce w centrum";
        return "Miasto Mistrzów";
    }

    // ---------------- ekran startowy ----------------
    void WybierzMenu(int i) { menuWybor = i; for (int k = 0; k < menu.Count; k++) menu[k].EnableInClassList("pozycja--wybrana", k == i); }
    void StartKlawisze()
    {
        Kierunki(out _, out int y); if (y != 0) WybierzMenu((menuWybor + y + menu.Count) % menu.Count);
        if (BraxPC.Potwierdz) Zatwierdz();
    }
    void Zatwierdz()
    {
        if (ekran != Ekran.Start) return;
        if (menuWybor == 0) wynik = 1;
        else if (menuWybor == 1) { powrot = Ekran.Start; OtworzUstawienia(); }
        else
        {
            BraxUstawienia.Zapisz(); PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    // strzałki, WSAD, krzyżak, lewa gałka; przytrzymanie powtarza
    void Kierunki(out int x, out int y)
    {
        var g = BraxPad.L; var k = BraxPad.Krzyzak; if (k != Vector2.zero) g = k;
        int gx = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? -1 : Mathf.Abs(g.x) > .55f && Mathf.Abs(g.x) > Mathf.Abs(g.y) ? (int)Mathf.Sign(g.x) : 0;
        int gy = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) ? 1 : Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) ? -1 : Mathf.Abs(g.y) > .55f && Mathf.Abs(g.y) >= Mathf.Abs(g.x) ? -(int)Mathf.Sign(g.y) : 0;
        x = y = 0; float t = Time.unscaledTime;
        if (gx != kierunekX || gy != kierunekY) { kierunekX = gx; kierunekY = gy; nastPowtorka = t + .38f; x = gx; y = gy; }
        else if ((gx != 0 || gy != 0) && t >= nastPowtorka) { nastPowtorka = t + (gx != 0 ? .05f : .12f); x = gx; y = gy; }
    }

    // ---------------- ustawienia ----------------
    sealed class Wiersz
    {
        public string nazwa; public Func<string> opcja; public Action<int> zmien;          // wybór z listy
        public Func<int> liczba; public Action<int> ustaw; public int od, doIlu, krok = 5;    // suwak
        public Action wcisnij;                                                              // przycisk (opcja = napis)
        public VisualElement el, pelne, uchwyt, suwak; public Label wartosc;
    }
    int zakladka, wiersz; readonly List<Wiersz> wiersze = new List<Wiersz>(); readonly List<Label> zakladki = new List<Label>();
    static string[] NazwyZakladek => En ? new[] { "Picture", "Sound", "Controls", "Game", "Language" } : new[] { "Obraz", "Dźwięk", "Sterowanie", "Gra", "Język" };

    void OtworzUstawienia() { wiersz = 0; Zakladka(0); Pokaz(Ekran.Ustawienia); }
    void ZamknijUstawienia() { BraxUstawienia.Zapisz(); PlayerPrefs.Save(); Pokaz(powrot); }

    static string Przelacznik(bool b) => b ? T("Włączone", "On") : T("Wyłączone", "Off");
    void Zakladka(int nr)
    {
        zakladka = nr; zakladkiEl.Clear(); zakladki.Clear(); var n = NazwyZakladek;
        for (int i = 0; i < n.Length; i++) { int k = i; var l = new Label(n[i]); l.AddToClassList("zakladka"); l.EnableInClassList("zakladka--wybrana", i == nr); l.RegisterCallback<ClickEvent>(e => { wiersz = 0; Zakladka(k); }); zakladkiEl.Add(l); zakladki.Add(l); }
        wiersze.Clear(); wierszeEl.Clear();
        if (nr == 0)
        {
            wiersze.Add(new Wiersz { nazwa = T("Jakość grafiki", "Graphics quality"), opcja = () => new[] { T("Niska", "Low"), T("Średnia", "Medium"), T("Najwyższa", "Highest") }[(int)BraxGrafika.Aktualny], zmien = d => BraxGrafika.Ustaw((BraxGrafika.Tryb)Obrot((int)BraxGrafika.Aktualny + d, 3), "ustawienia") });
            wiersze.Add(new Wiersz { nazwa = T("Rozdzielczość", "Resolution"), opcja = () => { var r = BraxUstawieniaPC.Rozdzielczosc; return r.x + " × " + r.y; }, zmien = d => { var l = BraxUstawieniaPC.Rozdzielczosci; BraxUstawieniaPC.Rozdzielczosc = l[Mathf.Clamp(Mathf.Max(0, l.IndexOf(BraxUstawieniaPC.Rozdzielczosc)) + d, 0, l.Count - 1)]; } });
            wiersze.Add(new Wiersz { nazwa = T("Klatki na sekundę", "Frames per second"), opcja = () => BraxUstawieniaPC.Klatki == 0 ? T("Jak ekran", "Match display") : BraxUstawieniaPC.Klatki.ToString(), zmien = d => { var t = BraxUstawieniaPC.TempaDoWyboru; BraxUstawieniaPC.Klatki = t[Obrot(Array.IndexOf(t, BraxUstawieniaPC.Klatki) + d, t.Length)]; } });
            wiersze.Add(new Wiersz { nazwa = T("Cienie", "Shadows"), opcja = () => new[] { T("Wyłączone", "Off"), T("Średnie", "Medium"), T("Wysokie", "High") }[BraxUstawieniaPC.Cienie], zmien = d => BraxUstawieniaPC.Cienie = Obrot(BraxUstawieniaPC.Cienie + d, 3) });
            wiersze.Add(new Wiersz { nazwa = T("Zasięg widzenia", "View distance"), liczba = () => BraxUstawieniaPC.Zasieg, ustaw = v => BraxUstawieniaPC.Zasieg = v, od = 50, doIlu = 100 });
            wiersze.Add(new Wiersz { nazwa = T("Jasność", "Brightness"), liczba = () => BraxUstawieniaPC.Jasnosc, ustaw = v => { BraxUstawieniaPC.Jasnosc = v; JasnoscTla(); }, od = 0, doIlu = 100 });
            wiersze.Add(new Wiersz { nazwa = T("Deszcz i wiatr", "Rain and wind"), opcja = () => Przelacznik(BraxUstawieniaPC.Pogoda), zmien = d => BraxUstawieniaPC.Pogoda = !BraxUstawieniaPC.Pogoda });
        }
        else if (nr == 1)
        {
            wiersze.Add(new Wiersz { nazwa = T("Muzyka", "Music"), liczba = () => Mathf.RoundToInt(BraxUstawienia.Muzyka * 100f), ustaw = v => BraxUstawienia.Muzyka = v / 100f, od = 0, doIlu = 100 });
            wiersze.Add(new Wiersz { nazwa = T("Dźwięki i głosy", "Sounds and voices"), liczba = () => Mathf.RoundToInt(BraxUstawienia.Efekty * 100f), ustaw = v => BraxUstawienia.Efekty = v / 100f, od = 0, doIlu = 100 });
        }
        else if (nr == 2)
        {
            wiersze.Add(new Wiersz { nazwa = T("Szybkość kamery", "Camera speed"), liczba = () => Mathf.RoundToInt(Mathf.InverseLerp(.3f, 2.5f, BraxUstawienia.Czulosc) * 100f), ustaw = v => BraxUstawienia.Czulosc = Mathf.Lerp(.3f, 2.5f, v / 100f), od = 0, doIlu = 100 });
            wiersze.Add(new Wiersz { nazwa = T("Kamera wraca za plecy", "Camera returns behind"), opcja = () => Przelacznik(BraxUstawienia.KameraZaPlecami), zmien = d => BraxUstawienia.KameraZaPlecami = !BraxUstawienia.KameraZaPlecami });
            wiersze.Add(new Wiersz { nazwa = T("Przyciski pada", "Gamepad buttons"), opcja = () => T("Ustaw od nowa", "Set up again"), wcisnij = () => BraxPadKreator.Otworz(null) });
        }
        else if (nr == 3) wiersze.Add(new Wiersz { nazwa = T("Licznik klatek na ekranie", "Frame counter on screen"), opcja = () => Przelacznik(BraxUstawienia.Licznik), zmien = d => BraxUstawienia.Licznik = !BraxUstawienia.Licznik });
        else wiersze.Add(new Wiersz { nazwa = T("Język gry", "Game language"), opcja = () => En ? "English" : "Polski", zmien = d => BraxTeksty.Ustaw(En ? BraxTeksty.Jezyk.PL : BraxTeksty.Jezyk.EN) });
        for (int i = 0; i < wiersze.Count; i++) Zbuduj(wiersze[i], i);
        wiersz = Mathf.Clamp(wiersz, 0, wiersze.Count - 1); Zaznacz(); foreach (var w in wiersze) Odswiez(w);
    }
    static int Obrot(int i, int n) => (i % n + n) % n;

    void Zbuduj(Wiersz w, int nr)
    {
        var el = w.el = new VisualElement(); el.AddToClassList("wiersz"); var l = new Label(w.nazwa); l.AddToClassList("wiersz-nazwa"); el.Add(l); var p = new VisualElement(); p.AddToClassList("wiersz-wartosc"); el.Add(p);
        el.RegisterCallback<PointerMoveEvent>(e => { if (wiersz != nr && e.deltaPosition.sqrMagnitude > .01f) { wiersz = nr; Zaznacz(); } });
        if (w.liczba != null)
        {
            var s = w.suwak = new VisualElement(); s.AddToClassList("suwak"); var li = new VisualElement(); li.AddToClassList("suwak-linia"); s.Add(li); w.pelne = new VisualElement(); w.pelne.AddToClassList("suwak-pelne"); s.Add(w.pelne); w.uchwyt = new VisualElement(); w.uchwyt.AddToClassList("suwak-uchwyt"); s.Add(w.uchwyt);
            foreach (var d in s.Children()) d.pickingMode = PickingMode.Ignore; p.Add(s); w.wartosc = new Label(); w.wartosc.AddToClassList("suwak-liczba"); p.Add(w.wartosc);
            void Ciagnij(float x) { float f = Mathf.Clamp01(x / Mathf.Max(1f, s.resolvedStyle.width)); w.ustaw(Mathf.RoundToInt(Mathf.Lerp(w.od, w.doIlu, f))); Odswiez(w); }
            s.RegisterCallback<PointerDownEvent>(e => { wiersz = nr; Zaznacz(); s.CapturePointer(e.pointerId); Ciagnij(e.localPosition.x); });
            s.RegisterCallback<PointerMoveEvent>(e => { if (s.HasPointerCapture(e.pointerId)) Ciagnij(e.localPosition.x); });
            s.RegisterCallback<PointerUpEvent>(e => { if (s.HasPointerCapture(e.pointerId)) s.ReleasePointer(e.pointerId); });
        }
        else
        {
            if (w.zmien != null) p.Add(Strzalka("strzalka-lewo", () => Zmien(nr, -1)));
            w.wartosc = new Label(); w.wartosc.AddToClassList("opcja"); w.wartosc.RegisterCallback<ClickEvent>(e => Zmien(nr, 1)); p.Add(w.wartosc);
            if (w.zmien != null) p.Add(Strzalka("strzalka-prawo", () => Zmien(nr, 1)));
        }
        wierszeEl.Add(el);
    }
    static VisualElement Strzalka(string klasa, Action a) { var s = new VisualElement(); s.AddToClassList("strzalka"); s.AddToClassList(klasa); s.RegisterCallback<ClickEvent>(e => a()); return s; }

    void Zmien(int nr, int d)
    {
        if (nr >= wiersze.Count) return; wiersz = nr; var w = wiersze[nr];
        if (w.wcisnij != null) w.wcisnij(); else if (w.liczba != null) w.ustaw(Mathf.Clamp(w.liczba() + d * w.krok, w.od, w.doIlu)); else w.zmien(d);
        Zaznacz(); foreach (var x in wiersze) Odswiez(x);
    }
    void Zaznacz() { for (int i = 0; i < wiersze.Count; i++) wiersze[i].el.EnableInClassList("wiersz--wybrany", i == wiersz); }
    static void Odswiez(Wiersz w)
    {
        if (w.liczba == null) { w.wartosc.text = w.opcja(); return; }
        int v = w.liczba(); float f = Mathf.InverseLerp(w.od, w.doIlu, v) * 100f; w.wartosc.text = v.ToString(); w.pelne.style.width = Length.Percent(f); w.uchwyt.style.left = Length.Percent(f);
    }

    void UstawieniaKlawisze()
    {
        if (BraxPadKreator.Otwarty) return;
        Kierunki(out int x, out int y);
        if (y != 0) { wiersz = Obrot(wiersz + y, wiersze.Count); Zaznacz(); }
        if (x != 0 && wiersze[wiersz].wcisnij == null) Zmien(wiersz, x);
        if (BraxPC.Potwierdz) Zmien(wiersz, 1);
        if (Input.GetKeyDown(KeyCode.Q) || BraxPad.Wcisnal(BraxPad.P.LB)) { wiersz = 0; Zakladka(Obrot(zakladka - 1, 5)); }
        if (Input.GetKeyDown(KeyCode.E) || BraxPad.Wcisnal(BraxPad.P.RB)) { wiersz = 0; Zakladka(Obrot(zakladka + 1, 5)); }
        if (Input.GetKeyDown(KeyCode.R) || BraxPad.Wcisnal(BraxPad.P.Y)) Domyslne();
        if (Input.GetKeyDown(KeyCode.Escape) || BraxPad.Wcisnal(BraxPad.P.B)) ZamknijUstawienia();
    }
    void Domyslne()
    {
        if (zakladka == 0) { BraxUstawieniaPC.Domyslne(); BraxGrafika.Ustaw(BraxGrafika.Tryb.Wysoka, "ustawienia domyślne"); JasnoscTla(); }
        else if (zakladka == 1) { BraxUstawienia.Muzyka = 1f; BraxUstawienia.Efekty = 1f; }
        else if (zakladka == 2) { BraxUstawienia.Czulosc = 1f; BraxUstawienia.KameraZaPlecami = true; }
        else if (zakladka == 3) BraxUstawienia.Licznik = false;
        foreach (var w in wiersze) Odswiez(w);
    }
    // na ekranie startowym nie widać miasta, więc jasność od razu pokazuje obraz w tle
    void JasnoscTla()
    {
        float j = (BraxUstawieniaPC.Jasnosc - 50) / 50f; jasnosc.style.backgroundColor = ekran == Ekran.Brak || j == 0f ? new Color(0f, 0f, 0f, 0f) : j > 0f ? new Color(1f, 1f, 1f, j * .10f) : new Color(0f, 0f, 0f, -j * .45f);
    }

    // ---------------- podpowiedzi przycisków: takie znaki, jak na padzie gracza ----------------
    void Podpowiedzi()
    {
        var r = dok.rootVisualElement; var s = r.Q("start-podpowiedzi"); var u = r.Q("ustawienia-podpowiedzi"); s.Clear(); u.Clear();
        s.Add(Podpowiedz("A", "ENTER", T("Wybierz", "Select"), Zatwierdz));
        u.Add(Podpowiedz("A", "ENTER", T("Zmień", "Change"), () => Zmien(wiersz, 1))); u.Add(Podpowiedz("B", "ESC", T("Wróć", "Back"), ZamknijUstawienia));
        u.Add(Podpowiedz("LB", "Q", null, () => { wiersz = 0; Zakladka(Obrot(zakladka - 1, 5)); })); u.Add(Podpowiedz("RB", "E", T("Zakładki", "Tabs"), () => { wiersz = 0; Zakladka(Obrot(zakladka + 1, 5)); })); u.Add(Podpowiedz("Y", "R", T("Domyślne", "Defaults"), Domyslne));
    }
    static VisualElement Podpowiedz(string pad, string klawisz, string opis, Action a)
    {
        var e = new VisualElement(); e.AddToClassList("podpowiedz"); var z = new Label(); z.AddToClassList("znak"); e.Add(z);
        bool ps = BraxPC.Pad && BraxPad.Rodzaj == BraxPadSdl.Rodzaj.PlayStation && pad.Length == 1;
        if (ps) z.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("Interfejs/pad_" + pad.ToLowerInvariant())); else z.text = BraxPC.Pad ? BraxPad.Znak(pad) : klawisz;
        if (opis != null) { var l = new Label(opis); l.AddToClassList("podpowiedz-napis"); e.Add(l); } else e.style.marginRight = 14f;
        e.RegisterCallback<ClickEvent>(x => a()); return e;
    }

    // ---------------- muzyka ----------------
    AudioSource zrodlo; AudioListener sluchacz; float glos; bool cisza;
    void MuzykaGraj()
    {
        cisza = false; if (zrodlo) return;
        var k = Resources.Load<AudioClip>("BraxStartMuzyka"); if (!k) { Debug.LogWarning("BRAX_UI brak muzyki startowej (Resources/BraxStartMuzyka)"); return; }
        var g = new GameObject("muzyka startowa"); g.transform.SetParent(transform, false); sluchacz = g.AddComponent<AudioListener>(); Sluchacz();
        zrodlo = g.AddComponent<AudioSource>(); zrodlo.clip = k; zrodlo.loop = true; zrodlo.playOnAwake = false; zrodlo.spatialBlend = 0f; zrodlo.ignoreListenerPause = true; zrodlo.priority = 0; zrodlo.volume = 0f; glos = 0f;
        BraxUstawienia.ZastosujDzwiek(); g.AddComponent<BraxGlosnoscKanalu>(); zrodlo.Play(); Debug.Log("BRAX_UI muzyka startowa gra: " + k.name + " " + k.length.ToString("0.0") + " s");
    }
    void Muzyka()
    {
        if (!zrodlo) return; float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        glos = Mathf.MoveTowards(glos, cisza ? 0f : 1f, dt / (cisza ? 3.5f : .8f)); zrodlo.volume = glos * glos;
        if (Time.unscaledTime > nastSluchacz) { nastSluchacz = Time.unscaledTime + .25f; Sluchacz(); }
        if (cisza && glos <= 0f) { var k = zrodlo.clip; Destroy(zrodlo.gameObject); zrodlo = null; sluchacz = null; Resources.UnloadAsset(k); Debug.Log("BRAX_UI muzyka startowa: koniec"); }
    }
    // jeden słuchacz naraz: własny tylko wtedy, gdy w scenie nie ma innego
    void Sluchacz()
    {
        if (!sluchacz) return; bool inny = false; foreach (var a in FindObjectsByType<AudioListener>()) if (a != sluchacz && a.isActiveAndEnabled) { inny = true; break; }
        if (sluchacz.enabled == inny) sluchacz.enabled = !inny;
    }
    void Scena(Scene s, LoadSceneMode m) => Sluchacz();
}
#endif
