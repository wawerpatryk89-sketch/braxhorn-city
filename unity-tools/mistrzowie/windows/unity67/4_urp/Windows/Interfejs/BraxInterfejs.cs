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
        for (int i = 0; i < menu.Count; i++) { int nr = i; menu[i].RegisterCallback<PointerMoveEvent>(e => { if (e.deltaPosition.sqrMagnitude > .01f) WybierzMenu(nr); }); Klik(menu[i], () => { WybierzMenu(nr); Zatwierdz(); }); }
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
    public static void Wczytywanie(string nazwa) { if (!inst) return; inst.pokazany = inst.cel = 0f; inst.finiszT = -1f; inst.lotT = -1f; inst.lot = inst.ped = inst.blysk = 0f; inst.proba = false; inst.Dzielnica(""); inst.wskaz = -1; inst.Pokaz(Ekran.Wczytywanie); }
    /// <summary>postęp wczytywania samego miasta 0–1 (reszta paska to okolica gracza)</summary>
    public static void Postep(float p) { if (inst) inst.cel = inst.ekran == Ekran.Uruchamianie ? p : Mathf.Max(inst.cel, Mathf.Clamp01(p) * CzescMiasta); }
    public static void Blad(string t) { if (!inst) return; inst.blad = true; inst.Pokaz(Ekran.Wczytywanie); inst.Miejsce(t); }
    /// <summary>ustawienia otwarte z gry (menu): po zamknięciu wraca gra</summary>
    public static bool Ustawienia() { if (!inst || !inst.Gotowe()) return false; inst.powrot = Ekran.Brak; inst.OtworzUstawienia(); return true; }

    // ---------------- ekrany ----------------
    void Pokaz(Ekran e)
    {
        if (ekran == e) return; var stary = ekran; ekran = e; var calosc = dok.rootVisualElement.Q("calosc");
        if (e != Ekran.Brak) { calosc.style.display = DisplayStyle.Flex; calosc.style.opacity = 1f; calosc.style.transitionDuration = StyleKeyword.Null; calosc.style.backgroundColor = StyleKeyword.Null; if (e != Ekran.Wczytywanie) lotT = rozpad = -1f; }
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
            bool pyl = stary == Ekran.Wczytywanie && lotT >= 0f && maLot; Odslanianie = pyl ? LotDlugosc - LotRozpad : 1f;
            if (pyl) calosc.style.backgroundColor = Color.clear;   // odsłania rozpad obrazu, a nie zwykłe zanikanie
            else { calosc.style.transitionProperty = new List<StylePropertyName> { "opacity" }; calosc.style.transitionDuration = new List<TimeValue> { new TimeValue(stary == Ekran.Wczytywanie ? .9f : .3f) }; calosc.style.opacity = 0f; }
            calosc.schedule.Execute(() => { if (ekran == Ekran.Brak) calosc.style.display = DisplayStyle.None; }).StartingIn((long)(Odslanianie * 1000f));
        }
        Podpowiedzi(); JasnoscTla(); Debug.Log("BRAX_UI ekran " + stary + " → " + e);
    }

    Label napisWczyt; string dzielnica = null;
    /// <summary>mały zielony napis: co się właśnie wczytuje</summary>
    void Dzielnica(string t) { if (dzielnica == t) return; dzielnica = t; if (napisWczyt == null) napisWczyt = dok.rootVisualElement.Q<Label>("wczytywanie-napis"); if (napisWczyt != null) napisWczyt.text = T("Wczytywanie", "Loading") + (t == "" ? "" : " · " + BraxTeksty.Auto(t)); }
    void Miejsce(string t) { if (opisMiejsca == t) return; opisMiejsca = t; miejsce.text = BraxTeksty.Auto(t); }

    void Napisy()
    {
        var r = dok.rootVisualElement; r.Q<Label>("uruchamianie-napis").text = T("URUCHAMIANIE", "STARTING"); r.Q<Label>("wczytywanie-napis").text = T("Wczytywanie", "Loading"); dzielnica = null; r.Q<Label>("ustawienia-tytul").text = T("Ustawienia", "Settings");
        menu[0].text = T("GRAJ", "PLAY"); menu[1].text = T("USTAWIENIA", "SETTINGS"); menu[2].text = T("WYJŚCIE", "QUIT"); jezyk = BraxTeksty.Wersja;
    }
    int jezyk; static bool En => BraxTeksty.Aktualny == BraxTeksty.Jezyk.EN; static string T(string pl, string en) => En ? BraxTeksty.Swiat(en) : pl;


    // ---------------- żywy obraz w tle (ZywyEkran.shader): zachód słońca = postęp wczytywania, na końcu lot w miasto ----------------
    Material mZywy; RenderTexture obrazZywy, obrazLotu, obrazKadru, obrazPylu; Texture2D zrodloObrazu; bool bezZywego; float zachod, blysk, bas, basMaks = .02f, finiszT = -1f; readonly float[] widmo = new float[256];
    static readonly int IdCzas = Shader.PropertyToID("_Czas"), IdZachod = Shader.PropertyToID("_Zachod"), IdBlysk = Shader.PropertyToID("_Blysk"), IdBas = Shader.PropertyToID("_Bas"), IdLod = Shader.PropertyToID("_Lod"), IdLot = Shader.PropertyToID("_Lot"), IdPed = Shader.PropertyToID("_Ped");
    bool maLot; float Odslanianie = 1f;
    void Zywe(float dt)
    {
        if (bezZywego || tlo == null) return;
        if (!mZywy)
        {
            var s = Resources.Load<Shader>("Interfejs/ZywyEkran"); zrodloObrazu = Resources.Load<Texture2D>("Interfejs/tlo"); var m = Resources.Load<Texture2D>("Interfejs/maska");
            if (!s || !s.isSupported || !zrodloObrazu || !m) { bezZywego = true; Debug.LogWarning("BRAX_UI żywy ekran niedostępny, zostaje obraz bez ruchu"); return; }
            mZywy = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; mZywy.SetTexture("_Maska", m);
            var mi = Resources.Load<Texture2D>("Interfejs/miasto"); var mm = Resources.Load<Texture2D>("Interfejs/miasto_maska"); maLot = mi && mm; if (maLot) { mZywy.SetTexture("_Miasto", mi); mZywy.SetTexture("_MiastoMaska", mm); }
        }
        int h = Mathf.Clamp(Mathf.Max(Screen.height, Mathf.CeilToInt(Screen.width * 9f / 16f)), 720, 2160), w = h * 16 / 9;
        if (!obrazZywy || obrazZywy.height != h)
        {
            if (obrazZywy) { obrazZywy.Release(); Destroy(obrazZywy); }
            obrazZywy = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "BRAXHORN żywy ekran", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear }; obrazZywy.Create();
            tlo.style.backgroundImage = Background.FromRenderTexture(obrazZywy);
        }
        // muzyka: najniższe tony popychają logo i promień
        float b = 0f; if (zrodlo && zrodlo.isPlaying) { zrodlo.GetSpectrumData(widmo, 0, FFTWindow.Hanning); for (int i = 0; i < 6; i++) b += widmo[i]; }
        basMaks = Mathf.Max(basMaks * (1f - .06f * dt), b, .004f); float cb = Mathf.Clamp01(b / basMaks); cb = cb * cb * Mathf.Clamp01(BraxUstawienia.Muzyka * 4f); bas = cb > bas ? Mathf.Lerp(bas, cb, 1f - Mathf.Exp(-dt * 26f)) : Mathf.Lerp(bas, cb, 1f - Mathf.Exp(-dt * 7f));
        float celZ = ekran == Ekran.Brak ? zachod : ekran == Ekran.Wczytywanie || finiszT >= 0f ? Mathf.Clamp01(pokazany) : 0f; zachod = ekran == Ekran.Wczytywanie ? Mathf.MoveTowards(zachod, celZ, dt * .8f) : Mathf.MoveTowards(zachod, celZ, dt * .5f);
        mZywy.SetFloat(IdCzas, Time.unscaledTime); mZywy.SetFloat(IdZachod, zachod); mZywy.SetFloat(IdBlysk, blysk); mZywy.SetFloat(IdBas, bas); mZywy.SetFloat(IdLot, lot); mZywy.SetFloat(IdPed, ped); mZywy.SetFloat(IdLod, Mathf.Max(0f, Mathf.Log(zrodloObrazu.height / (float)h, 2f)));
        if (lotT < 0f || !maLot) { Graphics.Blit(zrodloObrazu, obrazZywy, mZywy, 0); return; }
        Tekstura(ref obrazLotu, w, h, "lot");
        Graphics.Blit(zrodloObrazu, obrazLotu, mZywy, 1); if (rozpad > 0f) Pyl(w, h); else Graphics.Blit(obrazLotu, obrazZywy, mZywy, 2);
    }
    void ZwolnijZywe()
    {
        if (tlo != null) tlo.style.backgroundImage = StyleKeyword.Null; if (obrazZywy) { obrazZywy.Release(); Destroy(obrazZywy); obrazZywy = null; } if (mZywy) { Destroy(mZywy); mZywy = null; }
        Zwolnij(ref obrazLotu); Zwolnij(ref obrazKadru); Zwolnij(ref obrazPylu); zachod = blysk = lot = ped = 0f; lotT = rozpad = -1f;
    }
    // koniec wczytywania: LOT. Oczy się rozpalają, kamera rusza między Braxem a Nyxą w nocne miasto, logo pęka w iskry, a potem całe miasto
    // rozsypuje się na cząsteczki i zza nich wyłania się gra. Bez napisów i bez błysku (właściciel 26.12.2026).
    const float LotDlugosc = 4.7f, LotRozpad = 2.15f; const int PylX = 960, PylY = 540; float lot, ped, rozpad = -1f, lotT = -1f; bool pomin;
    void Lot(float dt)
    {
        if (lotT < 0f) return; krokLotu = Mathf.Lerp(krokLotu, Mathf.Min(dt, .05f), .25f); lotT += pomin ? krokLotu * 3f : krokLotu; float x = Mathf.Max(0f, Mathf.Min(lotT, 2.6f) - .35f) / 3.6f, v = 2.3f * Mathf.Pow(x, 1.3f);
        lot = Mathf.Pow(x, 2.3f) + Mathf.Max(0f, lotT - 2.6f) * v / 3.6f; ped = Mathf.Min(1.15f, Mathf.Pow(v / 1.75f, 1.35f)); rozpad = lotT - LotRozpad;
    }
    bool Finisz(float dt)
    {
        if (finiszT < 0f) { finiszT = lotT = 0f; pomin = false; ekrany[Ekran.Wczytywanie].RemoveFromClassList("ekran--widac"); DzwiekLotu(); Debug.Log("BRAX_UI końcówka: lot w miasto"); }
        else if (Input.anyKeyDown || BraxPC.Potwierdz) pomin = true;
        Lot(dt); finiszT = lotT; return lotT >= (proba ? LotDlugosc : LotRozpad + .05f);   // w grze miasto z obrazu rozpada się już nad prawdziwym miastem
    }
    // miasto z obrazu jako pył: co się jeszcze trzyma, na to cząsteczki, na koniec przezroczystość dla ekranu
    void Pyl(int w, int h)
    {
        Tekstura(ref obrazKadru, w, h, "kadr"); Tekstura(ref obrazPylu, w, h, "pył"); Graphics.Blit(obrazLotu, obrazKadru, mZywy, 2);
        mZywy.SetTexture("_Kadr", obrazKadru); mZywy.SetFloat("_Rozpad", rozpad); mZywy.SetVector("_Siatka", new Vector4(PylX, PylY)); Graphics.Blit(obrazKadru, obrazPylu, mZywy, 3);
        var stary = RenderTexture.active; Graphics.SetRenderTarget(obrazPylu); mZywy.SetPass(4); Graphics.DrawProceduralNow(MeshTopology.Triangles, PylX * PylY * 6); RenderTexture.active = stary;
        Graphics.Blit(obrazPylu, obrazZywy, mZywy, 5);
    }
    static void Tekstura(ref RenderTexture t, int w, int h, string nazwa)
    {
        if (t && t.height == h) return; Zwolnij(ref t);
        t = new RenderTexture(w, h, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "BRAXHORN " + nazwa, hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; t.Create();
    }
    static void Zwolnij(ref RenderTexture t) { if (t) { t.Release(); Destroy(t); } t = null; }
    void DzwiekLotu()
    {
        var k = Resources.Load<AudioClip>("Interfejs/lot"); if (!k || BraxUstawienia.Efekty <= .001f) return;
        var g = new GameObject("BRAXHORN dźwięk lotu"); DontDestroyOnLoad(g); var a = g.AddComponent<AudioSource>(); a.clip = k; a.spatialBlend = 0f; a.priority = 0; a.ignoreListenerPause = true; a.volume = BraxUstawienia.Efekty; a.Play(); Destroy(g, k.length + .5f);
    }

    // próba dla właściciela: pokazuje całe wczytywanie bez wczytywania miasta (menu MIASTO MISTRZÓW → 4)
    bool proba; float probaT; static readonly string[] ProbaMiejsca = { "Promenada i plaża", "Arena Mistrzów", "Galeria Główna", "Kasyno Wawer", "Braxhorn Tower" };
    /// <summary>to samo co GRAJ na ekranie startowym (dla sprawdzania w edytorze)</summary>
    public static bool Wejdz() { if (!inst || inst.ekran != Ekran.Start) return false; inst.wynik = 1; return true; }
    public static bool Proba() { if (!inst || !inst.Gotowe() || inst.ekran == Ekran.Wczytywanie) return false; Wczytywanie(ProbaMiejsca[0]); inst.proba = true; inst.probaT = 0f; return true; }
    void ProbaKlatka(float dt)
    {
        probaT += dt; cel = Mathf.Clamp01(probaT / 20f); Dzielnica(ProbaMiejsca[Mathf.Min(ProbaMiejsca.Length - 1, (int)(cel * ProbaMiejsca.Length))]);
        if (pokazany > .995f && probaT > 21f) { if (Finisz(dt)) { proba = false; finiszT = lotT = rozpad = -1f; lot = ped = 0f; blysk = 1f; pokazany = 0f; zachod = 0f; Pokaz(Ekran.Start); } return; }
        PostepNaEkranie(dt);
    }
    void PostepNaEkranie(float dt)
    {
        pokazany = Mathf.MoveTowards(pokazany, cel, dt * Mathf.Max(.08f, (cel - pokazany) * 2.5f));
        int p = Mathf.Clamp(Mathf.FloorToInt(pokazany * 100f + .01f), 0, 100); if (p != procentPokazany) { procentPokazany = p; procent.text = p.ToString(); }
        Pasek(pasekPostep, pasekSwiatlo, pokazany, dok.rootVisualElement.resolvedStyle.width - 192f);
    }
    // reaguje od razu po naciśnięciu; szybkie kliknięcie nie ginie
    static void Klik(VisualElement e, Action a) => e.RegisterCallback<PointerDownEvent>(x => { if (x.button != 0) return; x.StopPropagation(); a(); });

    // ---------------- co klatkę ----------------
    bool byl; float koniecOd; int znakPada = -1; float nastPowtorka, nastSluchacz; int kierunekX, kierunekY;
    void Update()
    {
        if (tlo == null && !BraxStart.Pokazuje) Gotowe(); // scena włączona bez ekranu startowego (sama wyspa): bez tego zostawał na wierzchu obraz tytułowy
        Muzyka(); float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        if (ekran == Ekran.Brak) { if (mZywy) { if (Time.unscaledTime - koniecOd < Odslanianie + .1f) { Lot(dt); Zywe(dt); } else ZwolnijZywe(); } return; }
        if (ekran != Ekran.Wczytywanie && blysk > 0f) blysk = Mathf.MoveTowards(blysk, 0f, dt * .9f);   // po próbie: ekran startowy rozjaśnia się z ciemności
        Zywe(dt);
        if (jezyk != BraxTeksty.Wersja) { Napisy(); if (ekran == Ekran.Ustawienia) Zakladka(zakladka); }
        int znak = BraxPC.Pad ? 1 + (int)BraxPad.Rodzaj : 0; if (znak != znakPada) { znakPada = znak; Podpowiedzi(); }
        if (ekran == Ekran.Uruchamianie)
        {
            pokazany = Mathf.MoveTowards(pokazany, cel, dt * .9f); Pasek(uruchPostep, uruchSwiatlo, pokazany, 340f);
        }
        else if (ekran == Ekran.Wczytywanie) { if (proba) ProbaKlatka(dt); else Miasto(dt); Wskazowki(); }
        else if (ekran == Ekran.Start) StartKlawisze();
        else if (ekran == Ekran.Ustawienia) UstawieniaKlawisze();
    }

    static void Pasek(VisualElement postep, VisualElement swiatlo, float p, float szer)
    {
        postep.style.width = Length.Percent(p * 100f); swiatlo.style.width = Mathf.Max(64f, p * szer + 52f); swiatlo.style.opacity = Mathf.Clamp01(p * 12f);
    }

    // ---------------- wczytywanie: prawdziwy postęp ----------------
    const float CzescMiasta = .6f, CzescOkolicy = .3f; float miastoOd = -1f, okolicaOd = -1f; int wskaz = -1; float wskazDo;
    int rownych; float gotoweOd = -1f, srednia = .033f, krokLotu = .033f;
    void Miasto(float dt)
    {
        if (finiszT >= 0f) { if (Finisz(dt)) Koniec(); return; }
        if (!blad && !BraxStart.Pokazuje)
        {
            // scena miasta już stoi: teraz dzielnice wokół gracza
            if (miastoOd < 0f) { miastoOd = Time.unscaledTime; Application.backgroundLoadingPriority = ThreadPriority.High; }
            int razem = Mathf.Max(1, BraxChampionsObszary.StartRazem);
            if (BraxChampionsObszary.Teraz != null) Dzielnica(NazwaMiejsca(BraxChampionsObszary.Teraz));
            if (!BraxChampionsObszary.Gotowe) cel = Mathf.Max(cel, CzescMiasta + CzescOkolicy * Mathf.Clamp01((float)BraxChampionsObszary.StartGotowe / razem));
            else
            {
                // najbliższe dzielnice są; ekran czeka jeszcze na resztę okolicy, żeby nic nie rysowało się przed graczem
                if (okolicaOd < 0f) { okolicaOd = Time.unscaledTime; Application.backgroundLoadingPriority = ThreadPriority.High; }
                float t = Time.unscaledTime - okolicaOd; bool spokoj = BraxChampionsObszary.Spokoj && BraxChampionsObszary.Laduje == 0;
                cel = spokoj ? 1f : Mathf.Max(cel, CzescMiasta + CzescOkolicy + (1f - CzescMiasta - CzescOkolicy) * .9f * (1f - Mathf.Exp(-t / 12f)));
                // wlot w miasto rusza dopiero, gdy komputer przestał się dławić: 14 równych klatek z rzędu, najwyżej 5 s czekania (właściciel 26.12, 04:10: „to ma być, tylko płynniejsze”)
                bool gotowe = spokoj && pokazany > .995f && t > 1.2f; if (!gotowe) { rownych = 0; gotoweOd = -1f; } else { if (gotoweOd < 0f) { gotoweOd = Time.unscaledTime; GC.Collect(); } float k = Time.unscaledDeltaTime; rownych = k < .060f && Mathf.Abs(k - srednia) < .014f ? rownych + 1 : 0; srednia = Mathf.Lerp(srednia, k, .3f); }
                if (gotowe && (rownych >= 14 || Time.unscaledTime - gotoweOd > 5f) || t > 60f) { Finisz(dt); return; }
            }
            // miasto bez dzielnic (scena próbna) albo coś utknęło: nie trzymaj gracza na ekranie wczytywania
            float od = Time.unscaledTime - miastoOd; if (od > 240f || od > 3f && BraxChampionsObszary.Razem == 0) { Koniec(); return; }
        }
        PostepNaEkranie(dt);
    }
    void Koniec()
    {
        Application.backgroundLoadingPriority = ThreadPriority.BelowNormal; miastoOd = okolicaOd = finiszT = -1f; koniecOd = Time.unscaledTime; cisza = true; Pokaz(Ekran.Brak);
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
    // właściciel 26.12, 02:50: zamiast nazwy miasta (jest w logo) zmienne informacje o grze. Tylko to, co naprawdę jest w grze; ukrytych miejsc nie nazywać i nie mówić, gdzie są (liczby z BraxLigaMM, BraxIsolaDoro, scen miasta).
    static readonly string[,] Fakty =
    {
        // główni bohaterowie (właściciel 26.12, 03:05: „para, która zaczyna od zera”): otwierają każde wczytywanie i wracają co trzeci tekst
        { "Brax i Nyxa", "Zaczynali od zera. We dwoje, w jednym pokoju, z jednym planem.", "Brax and Nyxa", "They started from nothing. Two of them, one room, one plan." },
        { "Jedna para rękawic", "Na drugą zabrakło. Trenowali na zmianę.", "One pair of gloves", "They couldn't afford a second. So they took turns." },
        { "Brax", "Mało mówi. Resztę załatwia w klatce.", "Brax", "He says little. The rest he settles in the cage." },
        { "Nyxa", "Uśmiecha się przed walką. Rywale już wiedzą, co to znaczy.", "Nyxa", "She smiles before a fight. Her rivals know what that means." },
        { "Razem albo wcale", "Staną naprzeciw każdego. Poza sobą nawzajem.", "Together or not at all", "They will face anyone. Except each other." },
        { "Liga Braxhorn", "Dziesięciu zawodników, dziewięć kolejek i jeden mistrz.", "Braxhorn League", "Ten fighters, nine rounds and one champion." },
        { "Nokaut się opłaca", "Wygrana na punkty to 3000. Przed czasem 5000.", "Knockouts pay", "A points win is 3000. A stoppage is 5000." },
        { "Forma nie bierze się znikąd", "Worek, bieg, siłownia i sparing. Każde daje ćwierć formy przed walką.", "Form is earned", "Bag, run, gym and sparring. Each is a quarter of your form." },
        { "Gala nie czeka", "Na arenę dojeżdżasz sam. Kto się nie stawi, przegrywa walkowerem.", "The show won't wait", "You get to the arena yourself. No-shows lose by walkover." },
        { "Pas mistrza", "Mistrz sezonu dostaje 50 000 i rywali, którzy chcą mu to odebrać.", "The champion's belt", "The season's champion earns 50,000 and nine rivals who want it." },
        { "Isola d'Oro", "Prywatna wyspa za 49 milionów. Czeka na właściciela.", "Isola d'Oro", "A private island for 49 million, waiting for its owner." },
        { "Kasyno Wawer", "Ruletka, blackjack i poker. Kelner się uśmiecha, stół nigdy.", "Wawer Casino", "Roulette, blackjack and poker. The waiter smiles. The table never does." },
        { "Tor do kładów", "Las, błoto i bród na skraju miasta. Czyste buty zostaw w domu.", "Quad track", "Forest, mud and a ford at the edge of town. Leave clean shoes at home." },
        { "Dyskoteka Puls", "Bas czuć już na chodniku. W środku nikt nie patrzy na zegarek.", "Puls nightclub", "You feel the bass on the pavement. Inside, nobody checks the time." },
        { "Ktoś zbiera klasyki", "Podobno stoi ich cała kolekcja. Kto wie gdzie, ten nie mówi.", "Someone collects classics", "They say there is a whole collection. Those who know where don't talk." },
        { "Marina", "Jachty, motorówki i skutery wodne. Miasto najlepiej wygląda od strony wody.", "Marina", "Yachts, motorboats and jet skis. The city looks best from the water." },
        { "Salon Braxhorn Auto", "Złóż auto po swojemu: lakier, felgi, wnętrze. Potem wyjedź nim prosto z salonu.", "Braxhorn Auto showroom", "Build your car: paint, wheels, interior. Then drive it straight off the floor." },
        { "Studio postaci", "Stwórz siebie: twarz, fryzura, tatuaże, ubrania. Miasto zapamięta, jak wyglądasz.", "Character studio", "Create yourself: face, hair, tattoos, clothes. The city will remember you." },
        { "Graj z innymi online", "Ta sama ulica, ta sama klatka, prawdziwi rywale.", "Play online", "Same street, same cage, real rivals." },
        { "Pas zdobywa się raz", "Broni się go w każdej walce. Online chętnych nie brakuje.", "You win the belt once", "You defend it in every fight. Online, there is always a challenger." },
        { "Aquapark", "Zjeżdżalnie dla odważnych, leniwa rzeka dla tych po treningu.", "Aquapark", "Slides for the brave, a lazy river for after training." },
        { "Sala bokserska", "Tu nikogo nie obchodzi, ile masz na koncie. Worek oddaje każdemu tak samo.", "Boxing gym", "Nobody here cares what you own. The bag hits everyone back the same." },
        { "Sterowanie", null, "Controls", null },
    };
    const int Bohaterow = 5; int rada = -1, ktory, inny = -1; float faktOd;
    void Wskazowki()
    {
        if (blad) { wskazowka.text = ""; miejsce.style.opacity = 1f; return; }
        float t = Time.unscaledTime; int n = Fakty.GetLength(0);
        if (wskaz < 0 || t >= wskazDo)
        {
            if (wskaz < 0) ktory = 0; if (ktory % 3 == 0) wskaz = ktory / 3 % Bohaterow; else { inny = inny < 0 ? UnityEngine.Random.Range(0, n - Bohaterow) : (inny + 1) % (n - Bohaterow); wskaz = Bohaterow + inny; } ktory++; faktOd = t; wskazDo = t + 7f; Miejsce(Fakty[wskaz, En ? 2 : 0]); string op = Fakty[wskaz, En ? 3 : 1];
            if (op == null) { rada = rada < 0 ? UnityEngine.Random.Range(0, Rady.GetLength(0)) : (rada + 1) % Rady.GetLength(0); op = BraxPC.Pad ? BraxPad.Podpisz(Rady[rada, En ? 1 : 0]) : RadyKlawiatura[rada, En ? 1 : 0]; }
            wskazowka.text = op;
        }
        float a = Mathf.Clamp01(Mathf.Min((t - faktOd) / .4f, (wskazDo - t) / .3f)); miejsce.style.opacity = a; wskazowka.style.opacity = a;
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
        return "";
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
    static string[] NazwyZakladek => En ? new[] { BraxTeksty.Swiat("Picture"), BraxTeksty.Swiat("Sound"), BraxTeksty.Swiat("Controls"), BraxTeksty.Swiat("Game"), BraxTeksty.Swiat("Language") } : new[] { "Obraz", "Dźwięk", "Sterowanie", "Gra", "Język" };

    void OtworzUstawienia() { wiersz = 0; Zakladka(0); Pokaz(Ekran.Ustawienia); }
    void ZamknijUstawienia() { BraxUstawienia.Zapisz(); PlayerPrefs.Save(); Pokaz(powrot); }

    static string Przelacznik(bool b) => b ? T("Włączone", "On") : T("Wyłączone", "Off");
    void Zakladka(int nr)
    {
        zakladka = nr; zakladkiEl.Clear(); zakladki.Clear(); var n = NazwyZakladek;
        for (int i = 0; i < n.Length; i++) { int k = i; var l = new Label(n[i]); l.AddToClassList("zakladka"); l.EnableInClassList("zakladka--wybrana", i == nr); Klik(l, () => { wiersz = 0; Zakladka(k); }); zakladkiEl.Add(l); zakladki.Add(l); }
        wiersze.Clear(); wierszeEl.Clear();
        if (nr == 0)
        {
            wiersze.Add(new Wiersz { nazwa = T("Jakość grafiki", "Graphics quality"), opcja = () => new[] { T("Niska", "Low"), T("Średnia", "Medium"), T("Najwyższa", "Highest") }[(int)BraxGrafika.Aktualny], zmien = d => BraxGrafika.Ustaw((BraxGrafika.Tryb)Obrot((int)BraxGrafika.Aktualny + d, 3), "ustawienia") });
            wiersze.Add(new Wiersz { nazwa = T("Rozdzielczość", "Resolution"), opcja = () => { var r = BraxUstawieniaPC.Rozdzielczosc; return r.x + " × " + r.y; }, zmien = d => { var l = BraxUstawieniaPC.Rozdzielczosci; BraxUstawieniaPC.Rozdzielczosc = l[Mathf.Clamp(Mathf.Max(0, l.IndexOf(BraxUstawieniaPC.Rozdzielczosc)) + d, 0, l.Count - 1)]; } });
            wiersze.Add(new Wiersz { nazwa = T("Klatki na sekundę", "Frames per second"), opcja = () => BraxUstawieniaPC.Klatki == 0 ? T("Jak ekran", "Match display") : BraxUstawieniaPC.Klatki.ToString(), zmien = d => { var t = BraxUstawieniaPC.TempaDoWyboru; BraxUstawieniaPC.Klatki = t[Obrot(Array.IndexOf(t, BraxUstawieniaPC.Klatki) + d, t.Length)]; } });
            wiersze.Add(new Wiersz { nazwa = T("Cienie", "Shadows"), opcja = () => new[] { T("Wyłączone", "Off"), T("Średnie", "Medium"), T("Wysokie", "High") }[BraxUstawieniaPC.Cienie], zmien = d => BraxUstawieniaPC.Cienie = Obrot(BraxUstawieniaPC.Cienie + d, 3) });
            wiersze.Add(new Wiersz { nazwa = T("Zasięg widzenia", "View distance"), liczba = () => BraxUstawieniaPC.Zasieg, ustaw = v => BraxUstawieniaPC.Zasieg = v, od = 50, doIlu = 100 });
            wiersze.Add(new Wiersz { nazwa = T("Deszcz i wiatr", "Rain and wind"), opcja = () => Przelacznik(BraxUstawieniaPC.Pogoda), zmien = d => BraxUstawieniaPC.Pogoda = !BraxUstawieniaPC.Pogoda });
            wiersze.Add(new Wiersz { nazwa = T("Jasność", "Brightness"), liczba = () => BraxUstawieniaPC.Jasnosc, ustaw = v => { BraxUstawieniaPC.Jasnosc = v; JasnoscTla(); }, od = 0, doIlu = 100 });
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
        else
        {
            wiersze.Add(new Wiersz { nazwa = T("Napisy i menu", "Text and menus"), opcja = () => BraxTeksty.Nazwa, zmien = d => BraxTeksty.Nastepny(d >= 0 ? 1 : -1) });
            wiersze.Add(new Wiersz { nazwa = T("Głosy postaci", "Voices"), opcja = () => BraxTeksty.Mowa == "pl" ? "Polski" : "English", zmien = d => BraxTeksty.Mowa = BraxTeksty.Mowa == "pl" ? "en" : "pl" });
        }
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
            w.wartosc = new Label(); w.wartosc.AddToClassList("opcja"); Klik(w.wartosc, () => Zmien(nr, 1)); p.Add(w.wartosc);
            if (w.zmien != null) p.Add(Strzalka("strzalka-prawo", () => Zmien(nr, 1)));
        }
        wierszeEl.Add(el);
    }
    static VisualElement Strzalka(string klasa, Action a) { var s = new VisualElement(); s.AddToClassList("strzalka"); s.AddToClassList(klasa); Klik(s, a); return s; }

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
        Klik(e, a); return e;
    }

    // ---------------- muzyka ----------------
    AudioSource zrodlo; AudioListener sluchacz; float glos; bool cisza;
    void MuzykaGraj()
    {
        cisza = false; if (zrodlo) return;
        var k = Resources.Load<AudioClip>("BraxStartMuzyka"); if (!k) { Debug.LogWarning("BRAX_UI brak muzyki startowej (Resources/BraxStartMuzyka)"); return; }
        var g = new GameObject("muzyka startowa"); g.transform.SetParent(transform, false); var u = new GameObject("sluchacz ekranu startowego"); u.transform.SetParent(g.transform, false); sluchacz = u.AddComponent<AudioListener>(); Sluchacz();   // osobny obiekt: filtr glosnosci nalezy tylko do zrodla
        zrodlo = g.AddComponent<AudioSource>(); zrodlo.clip = k; zrodlo.loop = true; zrodlo.playOnAwake = false; zrodlo.spatialBlend = 0f; zrodlo.ignoreListenerPause = true; zrodlo.priority = 0; zrodlo.volume = 0f; glos = 0f;
        BraxUstawienia.ZastosujDzwiek(); g.AddComponent<BraxGlosnoscKanalu>(); zrodlo.Play(); Debug.Log("BRAX_UI muzyka startowa gra: " + k.name + " " + k.length.ToString("0.0") + " s");
    }
    void Muzyka()
    {
        if (!zrodlo) return; float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
        glos = Mathf.MoveTowards(glos, cisza ? 0f : lotT >= 0f ? .5f : 1f, dt / (cisza ? 3.5f : lotT >= 0f ? 1.6f : .8f));   // w locie muzyka robi miejsce dźwiękowi lotu
         zrodlo.volume = glos * glos;
        if (Time.unscaledTime > nastSluchacz) { nastSluchacz = Time.unscaledTime + .25f; Sluchacz(); }
        if (cisza && glos <= 0f) { var k = zrodlo.clip; Destroy(zrodlo.gameObject); zrodlo = null; sluchacz = null; Resources.UnloadAsset(k); Debug.Log("BRAX_UI muzyka startowa: koniec"); }
    }
    // jeden słuchacz naraz: własny tylko wtedy, gdy w scenie nie ma innego
    void Sluchacz()
    {
        if (!sluchacz) return; bool inny = false; foreach (var a in FindObjectsByType<AudioListener>()) if (a != sluchacz && a.isActiveAndEnabled) { inny = true; break; }
        if (sluchacz.enabled == inny) sluchacz.enabled = !inny;
    }
    // sama wyspa wchodzi od razu, bez starego obrazu tytułowego
    void Scena(Scene s, LoadSceneMode m) { if (s.name == "Wyspa_Gra" || s.name == "R1_Gra") BraxEkranStartowy.PokazanyNaStarcie = true; Sluchacz(); }
}
#endif
