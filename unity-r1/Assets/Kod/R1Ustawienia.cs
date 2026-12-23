using UnityEngine;

// Ustawienia osobno od miasta: zmiana tutaj nie wymaga nowych paczek ani nowego pliku gry.
public static class R1Ustawienia
{
    static int I(string k, int d) => PlayerPrefs.GetInt("r1." + k, d);
    static void U(string k, int v) { PlayerPrefs.SetInt("r1." + k, v); PlayerPrefs.Save(); }
    public static int Zasieg { get => I("zasieg", 130); set => U("zasieg", Mathf.Clamp(value, 60, 420)); }                 // pełne budynki
    public static int ZasiegWnetrz { get => I("wnetrza", 34); set => U("wnetrza", Mathf.Clamp(value, 12, 90)); }          // wnętrza i drobiazgi
    public static int Rozdzielczosc { get => I("rozdz", 70); set => U("rozdz", Mathf.Clamp(value, 40, 100)); }           // % ekranu
    public static int Tekstury { get => I("tekst", 1); set => U("tekst", Mathf.Clamp(value, 0, 1)); }                      // 0 pełne, 1 połowa
    public static int BudzetMb { get => I("budzet", Mathf.Clamp(SystemInfo.systemMemorySize / 5, 700, 2200)); set => U("budzet", Mathf.Clamp(value, 400, 4000)); }
    public static int Klatki { get => I("klatki", 60); set => U("klatki", value); }
    public static int Msaa { get => I("msaa", 0); set => U("msaa", value); }
    public static int Dzwiek { get => I("dzwiek", 80); set => U("dzwiek", Mathf.Clamp(value, 0, 100)); }
    public static int Czulosc { get => I("czulosc", 100); set => U("czulosc", Mathf.Clamp(value, 30, 250)); }
    public static int Licznik { get => I("licznik", 1); set => U("licznik", value); }
    public static int PominMip => Tekstury;
    public static int Aniso => 2;
    static int pw, ph;

    public static void Zastosuj(Camera k)
    {
        if (pw == 0) { pw = Screen.width; ph = Screen.height; if (pw < ph) (pw, ph) = (ph, pw); }
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = Klatki; QualitySettings.shadows = ShadowQuality.Disable; QualitySettings.pixelLightCount = 0;
        // rozdzielczość: obraz 3D w osobnym buforze (R1Gra.NowyObraz), bez Screen.SetResolution, po którym telefon wyrzucał z gry (31.10)
        
        QualitySettings.antiAliasing = Msaa; AudioListener.volume = Dzwiek / 100f;
        if (k) { k.allowHDR = false; k.allowMSAA = Msaa > 0; k.farClipPlane = 3000; k.useOcclusionCulling = false; }
    }
    public static void Domyslne() { foreach (var k in new[] { "zasieg", "wnetrza", "rozdz", "tekst", "budzet", "klatki", "msaa", "dzwiek", "czulosc", "licznik" }) PlayerPrefs.DeleteKey("r1." + k); PlayerPrefs.Save(); }
}
