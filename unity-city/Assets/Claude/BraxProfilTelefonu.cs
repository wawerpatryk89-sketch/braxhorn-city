using UnityEngine;

// AUTOMATYCZNA JAKOŚĆ GRAFIKI WG TELEFONU. Wynik = domyślny tryb BraxGrafika, dopóki gracz nie wybierze ręcznie
// (MENU → USTAWIENIA albo USTAWIENIA na ekranie startowym przed grą; wybór ręczny zapamiętany i ma pierwszeństwo).
// 19.12.2026 (właściciel 20:08, po APK #126, które przy arenie zamknęło się na jego moto g86 z 8 GB, startując na ŚREDNIEJ:
// „na minimalnych tych ustawieniach ma działać na mojej Motoroli. Potem czym lepszy telefon, tym wyżej”):
//  • jego Motorole (moto g86, Edge 60 Pro) → NISKA;
//  • telefon wyraźnie mocniejszy od nich: flagowa grafika (Adreno ≥ 740, Immortalis, Xclipse ≥ 900, Mali-G7xx z ≥ 7
//    rdzeniami, Apple) i ≥ 12 GB RAM → ŚREDNIA, a z ≥ 16 GB RAM → WYSOKA;
//  • każdy inny telefon → NISKA; komputer → WYSOKA.
// (Do 19.12, build 14: Edge 60 Pro i mocna grafika = WYSOKA, moto g86 i reszta = ŚREDNIA, < 5 GB RAM = NISKA.)
public static class BraxProfilTelefonu
{
    static bool policzony; static int tryb; static string powod;

    public static int Domyslny() { Licz(); return tryb; }
    public static string Powod { get { Licz(); return powod; } }

    // systemMemorySize podaje mniej niż pamięć z pudełka: 8 GB ≈ 7393 MB (moto g86), 12 GB ≈ 11 200 MB, 16 GB ≈ 15 000 MB
    public const int Ram12Gb = 11000, Ram16Gb = 15000;

    static void Licz()
    {
        if (policzony) return;
        policzony = true;
        if (!Application.isMobilePlatform) { tryb = 2; powod = "komputer"; return; }
        tryb = Wybierz(SystemInfo.deviceModel, SystemInfo.graphicsDeviceName, SystemInfo.systemMemorySize, out powod);
    }

    /// <summary>tryb domyślny telefonu: 0 = NISKA, 1 = ŚREDNIA, 2 = WYSOKA</summary>
    public static int Wybierz(string deviceModel, string graphicsDeviceName, int ram, out string dlaczego)
    {
        string model = (deviceModel ?? "").ToLowerInvariant();
        string gpu = (graphicsDeviceName ?? "").ToLowerInvariant();
        if (model.Contains("g86") || model.Contains("edge 60 pro") || model.Contains("edge60 pro") || model.Contains("edge 60pro"))
        { dlaczego = "Motorola właściciela — minimum"; return 0; }
        if (FlagowaGrafika(gpu) && ram >= Ram16Gb) { dlaczego = "flagowy telefon: " + graphicsDeviceName + " · RAM " + ram + " MB"; return 2; }
        if (FlagowaGrafika(gpu) && ram >= Ram12Gb) { dlaczego = "mocny telefon: " + graphicsDeviceName + " · RAM " + ram + " MB"; return 1; }
        dlaczego = "minimum: " + graphicsDeviceName + " · RAM " + ram + " MB";
        return 0;
    }

    // „mali-g615 mc6” (Edge 60 Pro) to NIE flagowa; „mali-g715 mc7”, „immortalis-g720 mc12”, „adreno (tm) 740”, „xclipse 940”,
    // „apple a18 gpu” — flagowe. Xclipse 5xx (Exynos 1480) to średnia półka.
    public static bool FlagowaGrafika(string g)
    {
        g = (g ?? "").ToLowerInvariant();
        if (g.Contains("immortalis") || g.Contains("apple")) return true;
        if (g.Contains("xclipse")) return Liczba(g, "xclipse") >= 900;
        if (g.Contains("mali-g"))
        {
            int mc = Liczba(g, "mc"), seria = Liczba(g, "mali-g");
            return seria >= 700 && mc >= 7;
        }
        if (g.Contains("adreno")) return Liczba(g, "adreno") >= 740 || Liczba(g, ")") >= 740;
        return false;
    }

    // pierwsza liczba po znaczniku (np. „mc6” → 6), 0 gdy brak
    static int Liczba(string s, string po)
    {
        int i = s.IndexOf(po, System.StringComparison.Ordinal); if (i < 0) return 0;
        i += po.Length; int v = 0, n = 0;
        while (i < s.Length && (s[i] == ' ' || s[i] == '(' || s[i] == 't' || s[i] == 'm' || s[i] == ')') && n == 0) i++;
        while (i < s.Length && char.IsDigit(s[i]) && n < 5) { v = v * 10 + (s[i] - '0'); i++; n++; }
        return v;
    }
}
