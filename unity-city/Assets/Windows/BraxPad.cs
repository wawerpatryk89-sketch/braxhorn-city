#if BRAX_WINDOWS
using System;
using System.Runtime.InteropServices;
using UnityEngine;

// PAD NA PC (wersja Windows, właściciel 22.12.2026: „on robi pod Android, ty na Windows”).
// 1) Pad zgodny z Xboxem (także przekazany do komputera w chmurze) czytany wprost z Windows (XInput) — bez ustawień w projekcie.
// 2) Inny pad: osie i przyciski Unity (stary Input). Osie 3–10 dopisuje BraxWindowsBuild do InputManagera.
// Odczyt raz na klatkę (BraxPC.Update, przed wszystkimi skryptami gry).
public static class BraxPad
{
    [Flags]
    public enum P
    {
        Gora = 1, Dol = 2, Lewo = 4, Prawo = 8, Start = 16, Wstecz = 32, L3 = 64, R3 = 128, LB = 256, RB = 512,
        A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000
    }

    public static bool Jest { get; private set; }
    public static Vector2 L { get; private set; }          // lewa gałka po martwej strefie, −1…1
    public static Vector2 R { get; private set; }          // prawa gałka
    public static float LT { get; private set; }
    public static float RT { get; private set; }
    static P teraz, przed;
    public static bool Trzyma(P p) => (teraz & p) != 0;
    public static bool Wcisnal(P p) => (teraz & p) != 0 && (przed & p) == 0;
    public static bool Puscil(P p) => (teraz & p) == 0 && (przed & p) != 0;
    /// <summary>cokolwiek ruszone w tej klatce (do wyboru podpowiedzi: klawiatura albo pad)</summary>
    public static bool Ruszony => Jest && (teraz != przed || L.sqrMagnitude > .04f || R.sqrMagnitude > .04f || LT > .15f || RT > .15f);

    [StructLayout(LayoutKind.Sequential)]
    struct Stan { public uint pakiet; public ushort przyciski; public byte lt, rt; public short lx, ly, rx, ry; }
    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern uint Czytaj14(uint nr, out Stan s);
    [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")] static extern uint Czytaj910(uint nr, out Stan s);

    static int biblioteka;                                   // 0 xinput1_4, 1 xinput9_1_0, 2 brak
    static int numer = -1; static float nastSzukanie; static int nastNumer;

    static bool Xinput(uint nr, out Stan s)
    {
        s = default;
        while (biblioteka < 2)
        {
            try { return (biblioteka == 0 ? Czytaj14(nr, out s) : Czytaj910(nr, out s)) == 0; }
            catch (DllNotFoundException) { biblioteka++; }
            catch (EntryPointNotFoundException) { biblioteka++; }
        }
        return false;
    }

    public static void Odczytaj(bool okno)
    {
        przed = teraz;
        if (!okno) { Zeruj(); return; }
        if (numer >= 0)
        {
            if (Xinput((uint)numer, out var s)) { Z(s); return; }
            Debug.Log("BRAX_PC pad " + numer + " odłączony"); numer = -1;
        }
        // pytanie Windows o nieobecny pad kosztuje ~1 ms: jedno wejście co pół sekundy
        else if (biblioteka < 2 && Time.unscaledTime >= nastSzukanie)
        {
            nastSzukanie = Time.unscaledTime + .5f;
            if (Xinput((uint)nastNumer, out var s)) { numer = nastNumer; Debug.Log("BRAX_PC pad XInput nr " + numer); Z(s); return; }
            nastNumer = (nastNumer + 1) % 4;
        }
        Zwykly();
    }

    static void Zeruj() { Jest = numer >= 0; teraz = 0; L = R = Vector2.zero; LT = RT = 0f; }

    static void Z(Stan s)
    {
        Jest = true;
        teraz = (P)s.przyciski;
        L = Strefa(new Vector2(s.lx / 32767f, s.ly / 32767f), .20f);
        R = Strefa(new Vector2(s.rx / 32767f, s.ry / 32767f), .16f);
        LT = Spust(s.lt / 255f); RT = Spust(s.rt / 255f);
    }

    // okrągła martwa strefa: zużyta gałka nie ciągnie postaci, a wychylenie zaczyna się od zera
    static Vector2 Strefa(Vector2 v, float strefa)
    {
        float m = v.magnitude; if (m <= strefa) return Vector2.zero;
        return v / m * Mathf.Clamp01((m - strefa) / (.96f - strefa));
    }
    static float Spust(float v) => Mathf.Clamp01((v - .06f) / .92f);

    // ---- pad bez XInput, w tym PlayStation 4/5: układ DirectInput (0 X/□, 1 A/✕, 2 B/○, 3 Y/△, 4 LB, 5 RB, 6 LT, 7 RT, 8 wstecz, 9 start) ----
    static float nastNazwy, spust; static bool zwykly, osie = true, os4;
    static float Os(string n) { try { return Input.GetAxisRaw(n); } catch (ArgumentException) { osie = false; return 0f; } }
    static void Zwykly()
    {
        if (Time.unscaledTime >= nastNazwy)
        {
            nastNazwy = Time.unscaledTime + 1f; bool byl = zwykly; zwykly = false;
            foreach (var n in Input.GetJoystickNames()) if (!string.IsNullOrEmpty(n)) { zwykly = true; if (!byl) { os4 = false; spust = 0f; Debug.Log("BRAX_PC pad bez XInput: " + n); } break; }
        }
        Jest = zwykly;
        if (!zwykly) { teraz = 0; L = R = Vector2.zero; LT = RT = 0f; return; }
        P p = 0;
        void Klawisz(int i, P co) { if (Input.GetKey(KeyCode.JoystickButton0 + i)) p |= co; }
        Klawisz(0, P.X); Klawisz(1, P.A); Klawisz(2, P.B); Klawisz(3, P.Y); Klawisz(4, P.LB); Klawisz(5, P.RB);
        Klawisz(8, P.Wstecz); Klawisz(9, P.Start); Klawisz(10, P.L3); Klawisz(11, P.R3);
        if (osie)
        {
            float kx = Os("BraxOs5"), ky = Os("BraxOs6");    // krzyżak (HAT)
            if (kx < -.5f) p |= P.Lewo; else if (kx > .5f) p |= P.Prawo;
            if (ky > .5f) p |= P.Gora; else if (ky < -.5f) p |= P.Dol;
            L = Strefa(new Vector2(Os("BraxOs1"), -Os("BraxOs2")), .22f);
            // PlayStation: prawa gałka pion to oś 6 (Rz). W części sterowników stoi tam spust, który w spoczynku trzyma −1 — wtedy bierzemy oś 4.
            float py = Os("BraxOs4"), py4 = Os("BraxOs7");
            if (py < -.97f && Mathf.Abs(py4) < .3f) { spust += Time.unscaledDeltaTime; if (spust > 2f && !os4) { os4 = true; Debug.Log("BRAX_PC pad: prawa gałka pion z osi 4"); } } else spust = 0f;
            R = Strefa(new Vector2(Os("BraxOs3"), -(os4 ? py4 : py)), .22f);
        }
        else L = Strefa(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), .22f);
        LT = Input.GetKey(KeyCode.JoystickButton6) ? 1f : 0f; RT = Input.GetKey(KeyCode.JoystickButton7) ? 1f : 0f;
        teraz = p;
    }
}
#endif
