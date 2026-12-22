#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

// WSZYSTKIE PADY (właściciel 22.12.2026: „zrób pod wszystkie pady, żeby było uniwersalne… żeby z telefonu można było też pada zrobić”).
// Biblioteka SDL2 (Plugins/x86_64/SDL2.dll) czyta pady Xbox, PlayStation 3/4/5, Nintendo Switch, zwykłe USB/Bluetooth i telefon udający pada.
// Układ przycisków: baza SDL + Resources/BraxPady.txt (874 pady). Nieznany pad dostaje układ najczęstszy, a gracz ustawia go raz w grze
// (BraxPadKreator); ustawienie zostaje na komputerze. Bez silnika Unity w środku — tę klasę można sprawdzić poza grą.
public static class BraxPadSdl
{
    public enum Rodzaj { Xbox, PlayStation, Nintendo }

    public sealed class Pad
    {
        public string nazwa, guid; public Rodzaj rodzaj;
        public bool rozpoznany;                              // układ z bazy albo ustawiony przez gracza
        public uint przyciski, przed;                        // te same bity co BraxPad.P
        public float lx, ly, rx, ry, lt, rt;                 // gałki −1…1 (w górę dodatnio), spusty 0…1
        public int osi, guzikow, hatow;
        internal int id; internal IntPtr kontroler, joystick;
        /// <summary>gracz właśnie go używa (nie: leży na stole)</summary>
        public bool Ruszony => (przyciski & ~przed) != 0 || lx * lx + ly * ly > .3f || rx * rx + ry * ry > .3f || lt > .5f || rt > .5f;
        internal bool Uzywany => przyciski != 0 || Ruszony;
    }

    public static bool Dziala { get; private set; }
    public static readonly List<Pad> Pady = new List<Pad>();
    /// <summary>pad, którym ktoś ostatnio grał; null = jeszcze żaden</summary>
    public static Pad Aktywny { get; private set; }
    public static Action<string> Dziennik = _ => { };

    const string D = "SDL2"; const CallingConvention C = CallingConvention.Cdecl;
    [StructLayout(LayoutKind.Sequential)] struct Guid16 { public ulong a, b; }
    [DllImport(D, CallingConvention = C)] static extern void SDL_SetMainReady();
    [DllImport(D, CallingConvention = C)] static extern int SDL_SetHint([MarshalAs(UnmanagedType.LPStr)] string n, [MarshalAs(UnmanagedType.LPStr)] string v);
    [DllImport(D, CallingConvention = C)] static extern int SDL_Init(uint co);
    [DllImport(D, CallingConvention = C)] static extern void SDL_Quit();
    [DllImport(D, CallingConvention = C)] static extern IntPtr SDL_GetError();
    [DllImport(D, CallingConvention = C)] static extern void SDL_FlushEvents(uint od, uint ile);
    [DllImport(D, CallingConvention = C)] static extern void SDL_JoystickUpdate();
    [DllImport(D, CallingConvention = C)] static extern int SDL_NumJoysticks();
    [DllImport(D, CallingConvention = C)] static extern int SDL_JoystickGetDeviceInstanceID(int nr);
    [DllImport(D, CallingConvention = C)] static extern Guid16 SDL_JoystickGetDeviceGUID(int nr);
    [DllImport(D, CallingConvention = C)] static extern int SDL_JoystickGetDeviceType(int nr);
    [DllImport(D, CallingConvention = C)] static extern IntPtr SDL_JoystickNameForIndex(int nr);
    [DllImport(D, CallingConvention = C)] static extern IntPtr SDL_JoystickOpen(int nr);
    [DllImport(D, CallingConvention = C)] static extern void SDL_JoystickClose(IntPtr j);
    [DllImport(D, CallingConvention = C)] static extern int SDL_JoystickGetAttached(IntPtr j);
    [DllImport(D, CallingConvention = C)] static extern int SDL_JoystickNumAxes(IntPtr j);
    [DllImport(D, CallingConvention = C)] static extern int SDL_JoystickNumButtons(IntPtr j);
    [DllImport(D, CallingConvention = C)] static extern int SDL_JoystickNumHats(IntPtr j);
    [DllImport(D, CallingConvention = C)] static extern short SDL_JoystickGetAxis(IntPtr j, int nr);
    [DllImport(D, CallingConvention = C)] static extern byte SDL_JoystickGetButton(IntPtr j, int nr);
    [DllImport(D, CallingConvention = C)] static extern byte SDL_JoystickGetHat(IntPtr j, int nr);
    [DllImport(D, CallingConvention = C)] static extern int SDL_IsGameController(int nr);
    [DllImport(D, CallingConvention = C)] static extern int SDL_GameControllerAddMapping([MarshalAs(UnmanagedType.LPStr)] string wpis);
    [DllImport(D, CallingConvention = C)] static extern IntPtr SDL_GameControllerOpen(int nr);
    [DllImport(D, CallingConvention = C)] static extern void SDL_GameControllerClose(IntPtr g);
    [DllImport(D, CallingConvention = C)] static extern int SDL_GameControllerGetType(IntPtr g);
    [DllImport(D, CallingConvention = C)] static extern IntPtr SDL_GameControllerGetJoystick(IntPtr g);
    [DllImport(D, CallingConvention = C)] static extern short SDL_GameControllerGetAxis(IntPtr g, int os);
    [DllImport(D, CallingConvention = C)] static extern byte SDL_GameControllerGetButton(IntPtr g, int nr);
    static string Tekst(IntPtr p) => p == IntPtr.Zero ? "" : Marshal.PtrToStringUTF8(p) ?? "";
    public static string Blad() => Tekst(SDL_GetError());

    /// <summary>baza = Resources/BraxPady.txt, wlasne = układy ustawione przez gracza na tym komputerze (mają pierwszeństwo)</summary>
    public static bool Start(string baza, string wlasne)
    {
        if (Dziala) return true;
        try
        {
            SDL_SetMainReady();
            SDL_SetHint("SDL_NO_SIGNAL_HANDLERS", "1");
            SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");      // SDL nie ma własnego okna; o tym, czy gra jest na wierzchu, decyduje BraxPad
            SDL_SetHint("SDL_JOYSTICK_THREAD", "1");                       // wpięcie pada w trakcie gry
            SDL_SetHint("SDL_JOYSTICK_RAWINPUT", "0"); SDL_SetHint("SDL_JOYSTICK_WGI", "0");   // Xbox przez XInput, reszta HID / DirectInput
            SDL_SetHint("SDL_GAMECONTROLLER_USE_BUTTON_LABELS", "0");      // dolny przycisk to zawsze skok — także na padzie Nintendo
            if (SDL_Init(0x2000) != 0) { Dziennik("BRAX_PC pady: SDL nie wystartował: " + Blad()); return false; }
        }
        catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException || e is BadImageFormatException)
        {
            Dziennik("BRAX_PC pady: brak SDL2 (" + e.GetType().Name + "), zostaje XInput i zwykły pad"); return false;
        }
        int ile = Wpisy(baza), swoje = 0;
        foreach (var l in Linie(wlasne)) { Zapamietaj(l); swoje++; }
        Dziala = true;
        Dziennik("BRAX_PC pady: SDL2, baza " + ile + ", ustawione przez gracza " + swoje);
        return true;
    }

    static readonly HashSet<string> swojeGuidy = new HashSet<string>();
    static void Zapamietaj(string wpis) { if (SDL_GameControllerAddMapping(wpis) >= 0) swojeGuidy.Add(wpis.Substring(0, wpis.IndexOf(','))); }
    static IEnumerable<string> Linie(string t)
    {
        foreach (var l in (t ?? "").Split('\n')) { var w = l.Trim(); if (w.Length > 34 && w[0] != '#' && w.IndexOf(',') == 32) yield return w; }
    }
    static int Wpisy(string t) { int n = 0; foreach (var l in Linie(t)) if (SDL_GameControllerAddMapping(l) >= 0) n++; return n; }

    public static void Stop()
    {
        if (!Dziala) return;
        foreach (var p in Pady) Zamknij(p);
        Pady.Clear(); Aktywny = null; Dziala = false; SDL_Quit();
    }

    static string Hex(Guid16 g)
    {
        var s = new StringBuilder(32);
        for (int i = 0; i < 16; i++) s.Append(((i < 8 ? g.a >> (8 * i) : g.b >> (8 * (i - 8))) & 0xFF).ToString("x2", CultureInfo.InvariantCulture));
        return s.ToString();
    }

    // ---- układ dla pada spoza bazy: najczęstszy przy takiej liczbie przycisków (policzone z 874 wpisów bazy) ----
    public static string Zgadnij(string guid, string nazwa, int osi, int guzikow, int hatow)
    {
        string k = guzikow >= 15 ? "a:b0,b:b1,x:b3,y:b4,leftshoulder:b6,rightshoulder:b7,lefttrigger:b8,righttrigger:b9,back:b10,start:b11,leftstick:b13,rightstick:b14,"
            : guzikow >= 10 ? "a:b1,b:b2,x:b0,y:b3,leftshoulder:b4,rightshoulder:b5,lefttrigger:b6,righttrigger:b7,back:b8,start:b9," + (guzikow >= 12 ? "leftstick:b10,rightstick:b11," : "")
            : "a:b0,b:b1,x:b2,y:b3,leftshoulder:b4,rightshoulder:b5," + (guzikow >= 8 ? "back:b6,start:b7," : "");
        if (hatow > 0) k += "dpup:h0.1,dpright:h0.2,dpdown:h0.4,dpleft:h0.8,";
        if (osi >= 2) k += "leftx:a0,lefty:a1,";
        if (osi >= 4) k += osi < 5 ? "rightx:a2,righty:a3," : guzikow >= 15 || osi == 5 ? "rightx:a3,righty:a4," : "rightx:a2,righty:a5,";
        return guid + "," + Czysta(nazwa) + "," + k;
    }
    public static string Czysta(string n)
    {
        var s = new StringBuilder();
        foreach (char c in n ?? "") if (c >= ' ' && c < 127 && c != ',') s.Append(c);
        return s.Length == 0 ? "Pad" : s.ToString().Trim();
    }

    static double nastLista = -1;
    /// <summary>raz na klatkę; czas w sekundach</summary>
    public static void Odswiez(double czas)
    {
        if (!Dziala) return;
        SDL_JoystickUpdate(); SDL_FlushEvents(0, 0xFFFF);
        for (int i = Pady.Count - 1; i >= 0; i--)
            if (SDL_JoystickGetAttached(Pady[i].joystick) == 0)
            {
                Dziennik("BRAX_PC pad odłączony: " + Pady[i].nazwa);
                if (Aktywny == Pady[i]) Aktywny = null;
                Zamknij(Pady[i]); Pady.RemoveAt(i);
            }
        if (czas >= nastLista || SDL_NumJoysticks() < Pady.Count) { nastLista = czas + .5; Szukaj(); }
        Pad nowy = null;
        foreach (var p in Pady) { Czytaj(p); if (p.Ruszony) nowy = p; }
        // przejęcie: tylko gdy dotychczasowy pad leży (dwa pady naraz nie szarpią sterowania)
        if (nowy != null && nowy != Aktywny && (Aktywny == null || !Aktywny.Uzywany))
        {
            Aktywny = nowy; Dziennik("BRAX_PC gra pad: " + nowy.nazwa + " · " + nowy.rodzaj + (nowy.rozpoznany ? "" : " · nieznany układ") + " · " + nowy.guid);
        }
    }

    static readonly HashSet<int> pominiete = new HashSet<int>();
    static void Szukaj()
    {
        int n = SDL_NumJoysticks();
        for (int i = 0; i < n; i++)
        {
            int id = SDL_JoystickGetDeviceInstanceID(i); if (id < 0 || pominiete.Contains(id)) continue;
            bool jest = false; foreach (var p in Pady) if (p.id == id) { jest = true; break; }
            if (!jest) Otworz(i, id);
        }
    }

    static void Otworz(int i, int id)
    {
        var p = new Pad { id = id, nazwa = Tekst(SDL_JoystickNameForIndex(i)), guid = Hex(SDL_JoystickGetDeviceGUID(i)) };
        bool zBazy = SDL_IsGameController(i) != 0;
        if (!zBazy)
        {
            // klawiatury, myszki i kierownice też potrafią zgłosić się jako „joystick”
            int typ = SDL_JoystickGetDeviceType(i);
            var j = SDL_JoystickOpen(i);
            if (j != IntPtr.Zero) { p.osi = SDL_JoystickNumAxes(j); p.guzikow = SDL_JoystickNumButtons(j); p.hatow = SDL_JoystickNumHats(j); SDL_JoystickClose(j); }
            if (j == IntPtr.Zero || typ > 1 && typ != 3 || p.guzikow < 6 || p.osi < 2 && p.hatow < 1) { pominiete.Add(id); Dziennik("BRAX_PC to nie pad: " + p.nazwa + " (" + p.osi + " osi, " + p.guzikow + " przycisków)"); return; }
            SDL_GameControllerAddMapping(Zgadnij(p.guid, p.nazwa, p.osi, p.guzikow, p.hatow));
        }
        p.kontroler = SDL_GameControllerOpen(i);
        if (p.kontroler == IntPtr.Zero) { pominiete.Add(id); Dziennik("BRAX_PC pad się nie otwiera: " + p.nazwa + " · " + Blad()); return; }
        p.joystick = SDL_GameControllerGetJoystick(p.kontroler);
        p.osi = SDL_JoystickNumAxes(p.joystick); p.guzikow = SDL_JoystickNumButtons(p.joystick); p.hatow = SDL_JoystickNumHats(p.joystick);
        p.rozpoznany = zBazy && !zgadniete.Contains(p.guid) || swojeGuidy.Contains(p.guid);
        if (!zBazy) zgadniete.Add(p.guid);
        int t = SDL_GameControllerGetType(p.kontroler);
        p.rodzaj = t == 3 || t == 4 || t == 7 ? Rodzaj.PlayStation : t == 5 || t >= 11 && t <= 13 ? Rodzaj.Nintendo : Rodzaj.Xbox;
        Pady.Add(p);
        Dziennik("BRAX_PC pad: " + p.nazwa + " · " + p.rodzaj + " · " + p.osi + " osi, " + p.guzikow + " przycisków, krzyżaki " + p.hatow + (p.rozpoznany ? "" : " · spoza bazy, układ najczęstszy") + " · " + p.guid);
    }
    static readonly HashSet<string> zgadniete = new HashSet<string>();
    static void Zamknij(Pad p) { if (p.kontroler != IntPtr.Zero) SDL_GameControllerClose(p.kontroler); p.kontroler = p.joystick = IntPtr.Zero; }

    // kolejność przycisków SDL: A B X Y wstecz (guide) start L3 R3 LB RB góra dół lewo prawo … 20 = płytka dotykowa (PlayStation) = mapa
    static readonly (int sdl, uint bit)[] guziki =
    {
        (0, 0x1000), (1, 0x2000), (2, 0x4000), (3, 0x8000), (4, 32), (6, 16), (7, 64), (8, 128), (9, 256), (10, 512), (11, 1), (12, 2), (13, 4), (14, 8), (20, 32)
    };
    static float Os(IntPtr k, int nr) { float v = SDL_GameControllerGetAxis(k, nr) / 32767f; return v < -1f ? -1f : v; }
    static void Czytaj(Pad p)
    {
        p.przed = p.przyciski; uint b = 0;
        foreach (var (sdl, bit) in guziki) if (SDL_GameControllerGetButton(p.kontroler, sdl) != 0) b |= bit;
        p.przyciski = b;
        p.lx = Os(p.kontroler, 0); p.ly = -Os(p.kontroler, 1); p.rx = Os(p.kontroler, 2); p.ry = -Os(p.kontroler, 3); p.lt = Os(p.kontroler, 4); p.rt = Os(p.kontroler, 5);
    }

    // ---- odczyt surowy: tylko dla ekranu „USTAW PADA” ----
    public static bool Guzik(Pad p, int nr) => p.joystick != IntPtr.Zero && SDL_JoystickGetButton(p.joystick, nr) != 0;
    public static float OsSurowa(Pad p, int nr) => p.joystick == IntPtr.Zero ? 0f : SDL_JoystickGetAxis(p.joystick, nr) / 32768f;
    public static int Hat(Pad p, int nr) => p.joystick == IntPtr.Zero ? 0 : SDL_JoystickGetHat(p.joystick, nr);

    /// <summary>układ ustawiony przez gracza: działa od razu, zwraca wpis do zapisania na dysku</summary>
    public static string Ustaw(Pad p, string uklad)
    {
        string wpis = p.guid + "," + Czysta(p.nazwa) + "," + uklad;
        if (SDL_GameControllerAddMapping(wpis) < 0) { Dziennik("BRAX_PC układ pada odrzucony: " + Blad()); return null; }
        swojeGuidy.Add(p.guid);
        // otwarty pad dostaje nowy układ po ponownym otwarciu
        for (int i = Pady.Count - 1; i >= 0; i--) if (Pady[i].guid == p.guid) { if (Aktywny == Pady[i]) Aktywny = null; Zamknij(Pady[i]); Pady.RemoveAt(i); }
        nastLista = -1;
        Dziennik("BRAX_PC układ pada ustawiony: " + wpis);
        return wpis;
    }
}
#endif
