#if BRAX_WINDOWS
using System.Runtime.InteropServices;
using UnityEngine;

// KOMPUTER (wersja Windows): kursor, pad jako myszka w menu i przy stołach, klawisze dla gier, które znają tylko klawiaturę.
// Chodzenie, auto, łódź i menu są w BraxSterowaniePC (część BraxTouchControls — ta sama postać i te same polecenia co na telefonie).
[DefaultExecutionOrder(-9000)]
public sealed class BraxPC : MonoBehaviour
{
    public const bool Aktywny = true;
    /// <summary>ostatnio użyty pad (a nie klawiatura / myszka): od tego zależą podpowiedzi na ekranie</summary>
    public static bool Pad { get; private set; }
    /// <summary>kursor widoczny i wolny (menu, winda, stół, kupon, przytrzymany ALT)</summary>
    public static bool KursorWolny { get; private set; } = true;
    /// <summary>ENTER albo A na padzie w tej klatce (START na ekranie startowym)</summary>
    public static bool Potwierdz => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || BraxPad.Wcisnal(BraxPad.P.A);
    /// <summary>kiedy gracz ostatnio sam obracał kamerę (walka nie przejmuje jej wtedy)</summary>
    public static float OstatniObrot = -9f;
    static bool przelacznik;
    static BraxPC inst;
    BraxTouchControls ster; BraxChampionsKonsolaSalon[] konsole = System.Array.Empty<BraxChampionsKonsolaSalon>();
    float nastSzukanie; bool klika; Vector2 kursor; bool kursorPada;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        var g = new GameObject("BRAXHORN komputer"); DontDestroyOnLoad(g);
        BraxChampionsObszary.Wszystko = CaleMiasto;
        inst = g.AddComponent<BraxPC>(); g.AddComponent<BraxPadKreator>();
        Debug.Log("BRAX_PC start · " + SystemInfo.operatingSystem + " · " + SystemInfo.graphicsDeviceName + " " + SystemInfo.graphicsMemorySize +
                  " MB · RAM " + SystemInfo.systemMemorySize + " MB · ekran " + Screen.width + "×" + Screen.height);
    }

    // ---- grafika: na komputerze start od WYSOKIEJ, wybór gracza zapamiętany (telefon: zawsze od NISKIEJ) ----
    public static int ZapisanaGrafika(string klucz) { try { return PlayerPrefs.GetInt(klucz, -1); } catch { return -1; } }
    /// <summary>zmierzone 25.12.2026: 74 dzielnice = 6,6 GB pamięci i 6,5 GB tekstur</summary>
    public static bool CaleMiasto => !Application.isEditor && SystemInfo.systemMemorySize >= 15000 && SystemInfo.graphicsMemorySize >= 11000;
    /// <summary>budżet pamięci na dzielnice (MB): połowa RAM komputera, od 2,4 do 12 GB (telefon: ¼–⅓, najwyżej 3,6 GB)</summary>
    public static int BudzetDzielnic() => Mathf.Clamp(SystemInfo.systemMemorySize / 2, 2400, 12000);
    /// <summary>tekstury na karcie (MB): ponad połowa jej pamięci, od 1 do 6 GB</summary>
    public static int BudzetTekstur() => Mathf.Clamp((int)(SystemInfo.graphicsMemorySize * (CaleMiasto ? .70f : .55f)), 1024, 11264);

    // ---- to, o co pytają pojazdy (dopisane w ich plikach przez naloz_windows.py) ----
    public static float Kolektyw(float zEkranu)
    {
        float p = BraxPad.RT - BraxPad.LT;
        return Mathf.Abs(p) > .05f ? p : zEkranu;
    }
    public static bool Nurkuje => BraxPad.LT > .3f;
    public static void Quad(ref float gaz, ref float hamulec, ref float skret, ref bool trzymaSkret, ref bool zsiadz, ref bool postaw, ref bool wroc, ref bool obrot, ref bool salto, bool mozeTrik, bool prosiPowrotu)
    {
        if (!BraxPad.Jest) return;
        if (BraxPad.RT > .02f) gaz = Mathf.Max(gaz, BraxPad.RT);
        if (BraxPad.LT > .02f) hamulec = Mathf.Max(hamulec, BraxPad.LT);
        if (Mathf.Abs(BraxPad.L.x) > .02f) { skret = BraxPad.L.x; trzymaSkret = true; }
        if (BraxPad.Wcisnal(BraxPad.P.B)) zsiadz = true;
        if (BraxPad.Wcisnal(BraxPad.P.Y)) { postaw = true; if (prosiPowrotu) wroc = true; }
        if (mozeTrik && BraxPad.Wcisnal(BraxPad.P.X)) obrot = true;
        if (mozeTrik && BraxPad.Wcisnal(BraxPad.P.A)) salto = true;
    }

    // ---- Windows: kursor i klawisze ----
    [StructLayout(LayoutKind.Sequential)] struct Punkt { public int x, y; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Punkt p);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int klawisz);
    [DllImport("user32.dll")] static extern void mouse_event(uint co, int dx, int dy, uint dane, System.UIntPtr extra);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte skan, uint co, System.UIntPtr extra);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint kod, uint typ);
    const uint LewyDol = 2, LewyGora = 4, KlawiszPuszczony = 2, KlawiszRozszerzony = 1;
    static void Klawisz(byte vk, bool dol, bool strzalka = false)
    {
        keybd_event(vk, (byte)MapVirtualKey(vk, 0), (dol ? 0u : KlawiszPuszczony) | (strzalka ? KlawiszRozszerzony : 0u), System.UIntPtr.Zero);
    }
    // klawisz wciśnięty padem zawsze zostanie puszczony — także gdy okno, które go potrzebowało, właśnie się zamknęło
    struct Trzymany { public BraxPad.P p; public byte vk; public bool strzalka; }
    static readonly System.Collections.Generic.List<Trzymany> trzymane = new System.Collections.Generic.List<Trzymany>();
    static void Przekaz(BraxPad.P p, byte vk, bool strzalka = false)
    {
        if (!BraxPad.Wcisnal(p)) return;
        Klawisz(vk, true, strzalka); trzymane.Add(new Trzymany { p = p, vk = vk, strzalka = strzalka });
    }
    static void PuscKlawisze(bool wszystkie)
    {
        for (int i = trzymane.Count - 1; i >= 0; i--)
            if (wszystkie || !BraxPad.Trzyma(trzymane[i].p)) { Klawisz(trzymane[i].vk, false, trzymane[i].strzalka); trzymane.RemoveAt(i); }
    }

    bool Konsola { get { foreach (var k in konsole) if (k && k.isActiveAndEnabled && k.BezPanelu(0)) return true; return false; } }

    void Update()
    {
        bool okno = Application.isFocused;
        BraxPad.Odczytaj(okno);
        if (BraxPad.Ruszony) Pad = true;
        else if (Input.anyKeyDown && !JoystickDown() || Input.mousePositionDelta.sqrMagnitude > 9f && !kursorPada) Pad = false;
        if (Time.unscaledTime >= nastSzukanie)
        {
            nastSzukanie = Time.unscaledTime + .5f;
            if (!ster) ster = FindAnyObjectByType<BraxTouchControls>(FindObjectsInactive.Include);
            // dawna obsługa klawiatury z edytora (bez menu, ciosów i pada) biłaby się z tą
            if (ster && ster.Gracz && ster.Gracz.TryGetComponent<BraxChampionsDesktopInput>(out var stara) && stara.enabled) stara.enabled = false;
            if (BraxChampionsStanowisko.Aktywne) konsole = FindObjectsByType<BraxChampionsKonsolaSalon>(FindObjectsSortMode.None);
        }
        bool quad = BraxChampionsKlad.Jedzie, stol = BraxChampionsStanowisko.Aktywne;
        bool gramy = ster && ster.Gracz && !BraxStart.Pokazuje && !BraxEkranStartowy.Czeka;
        // menu, kupon, winda i okna rejonu (wyłączają chodzenie) = kursor; ALT albo LB na padzie = kursor w dowolnej chwili, TAB przełącza
        bool okienko = BraxPadKreator.Otwarty || gramy && (ster.WPauzie || ster.Gracz.Martwy || stol || BraxWinda.OtwartyPanel || BraxMapaMM.Otwarta || BraxMapaWyspyMM.Otwarta || !quad && !ster.isActiveAndEnabled);
        bool alt = Input.GetKey(KeyCode.LeftAlt) && (GetAsyncKeyState(0x12) & 0x8000) != 0 /* ALT zostawal wcisniety po przelaczeniu okna i pad tracil przyciski */ || BraxPad.Trzyma(BraxPad.P.LB) && !quad;
        if (gramy && !okienko && Input.GetKeyDown(KeyCode.Tab)) przelacznik = !przelacznik;
        if (okienko || !gramy) przelacznik = false;
        bool konsola = stol && Konsola;
        KursorWolny = !okno || !gramy || okienko || alt || przelacznik;
        var tryb = KursorWolny ? CursorLockMode.None : CursorLockMode.Locked;
        if (Cursor.lockState != tryb) Cursor.lockState = tryb;
        bool widac = KursorWolny && !konsola && !(Pad && BraxInterfejs.Widoczny);      // nowe ekrany: na padzie wybiera krzyżak, kursor niepotrzebny
        if (Cursor.visible != widac) Cursor.visible = widac;

        PuscKlawisze(!okno);
        if (!okno) { Pusc(); return; }
        if (stol)
        {
            // stół, automat, konsola: krzyżak = strzałki, WSTECZ = ESC (wstanie od stołu)
            Przekaz(BraxPad.P.Lewo, 0x25, true); Przekaz(BraxPad.P.Gora, 0x26, true); Przekaz(BraxPad.P.Prawo, 0x27, true); Przekaz(BraxPad.P.Dol, 0x28, true);
            Przekaz(BraxPad.P.Wstecz, 0x1B);
        }
        else if (quad)
        {
            // tor quadów: krzyżak = wybór rywala (G), trening (H), START (T), kolejka (J)
            Przekaz(BraxPad.P.Lewo, 0x47); Przekaz(BraxPad.P.Prawo, 0x48); Przekaz(BraxPad.P.Gora, 0x54); Przekaz(BraxPad.P.Dol, 0x4A);
        }
        else if (gramy && !ster.isActiveAndEnabled) Przekaz(BraxPad.P.B, 0x1B);      // okno rejonu (wypożyczalnia, zakłady): B = ESC
        if (KursorWolny && !konsola && BraxPad.Jest && !BraxInterfejs.Widoczny) KursorPadem(); else Pusc();
    }

    static bool JoystickDown() { for (int i = 0; i < 20; i++) if (Input.GetKeyDown(KeyCode.JoystickButton0 + i)) return true; return false; }

    // gałka = kursor (obie), A = kliknięcie. Prawdziwy kursor Windows, więc działa w każdym oknie gry bez zmian w tych oknach.
    void KursorPadem()
    {
        var g = BraxPad.L.sqrMagnitude > BraxPad.R.sqrMagnitude ? BraxPad.L : BraxPad.R;
        if (g == Vector2.zero && !BraxChampionsStanowisko.Aktywne) g = BraxPad.Krzyzak * .7f;      // przy stole krzyżak to strzałki
        kursorPada = g != Vector2.zero;
        if (kursorPada && GetCursorPos(out var p))
        {
            if ((new Vector2(p.x, p.y) - kursor).sqrMagnitude > 9f) kursor = new Vector2(p.x, p.y);
            float v = Screen.height * 1.15f * g.magnitude * Mathf.Min(Time.unscaledDeltaTime, .05f);
            kursor += new Vector2(g.x, -g.y) * v;
            SetCursorPos(Mathf.RoundToInt(kursor.x), Mathf.RoundToInt(kursor.y));
        }
        if (BraxPad.Wcisnal(BraxPad.P.A)) { klika = true; mouse_event(LewyDol, 0, 0, 0, System.UIntPtr.Zero); }
        else if (klika && !BraxPad.Trzyma(BraxPad.P.A)) Pusc();
    }
    void Pusc() { kursorPada = false; if (!klika) return; klika = false; mouse_event(LewyGora, 0, 0, 0, System.UIntPtr.Zero); }
    void OnApplicationFocus(bool f) { if (!f) { Pusc(); PuscKlawisze(true); } }
    void OnApplicationQuit() { BraxPad.Stop(); Pusc(); PuscKlawisze(true); BraxUstawienia.Zapisz(); }
}
#endif
