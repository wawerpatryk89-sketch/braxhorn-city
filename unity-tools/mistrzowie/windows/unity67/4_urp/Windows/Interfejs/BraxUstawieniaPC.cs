#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// USTAWIENIA OBRAZU NA KOMPUTERZE (ekran USTAWIENIA, zakładka Obraz): rozdzielczość, klatki, cienie, zasięg widzenia, jasność.
// Działają na wierzchu trybu grafiki (BraxGrafika): tryb ustawia wartości wyjściowe, PoGrafice() nakłada wybór gracza. Zapis w PlayerPrefs.
public static class BraxUstawieniaPC
{
    const string KKlatki = "brax_pc_klatki", KCienie = "brax_pc_cienie", KZasieg = "brax_pc_zasieg", KJasnosc = "brax_pc_jasnosc", KW = "brax_pc_szer", KH = "brax_pc_wys", KPogoda = "brax_pc_pogoda";
    static bool wczytane, pogoda = true; static int klatki, cienie = 2, zasieg = 100, jasnosc = 50;
    static readonly int IdGamma = Shader.PropertyToID("_BraxGamma");

    static void Wczytaj()
    {
        if (wczytane) return; wczytane = true;
        klatki = PlayerPrefs.GetInt(KKlatki, 0); cienie = Mathf.Clamp(PlayerPrefs.GetInt(KCienie, 2), 0, 2);
        zasieg = Mathf.Clamp(PlayerPrefs.GetInt(KZasieg, 100), 50, 100); jasnosc = Mathf.Clamp(PlayerPrefs.GetInt(KJasnosc, 50), 0, 100);
        pogoda = PlayerPrefs.GetInt(KPogoda, 1) != 0;
    }

    /// <summary>0 = tyle, ile pokazuje ekran, bez rozrywania obrazu</summary>
    public static readonly int[] TempaDoWyboru = { 0, 30, 60, 120 };
    public static int Klatki { get { Wczytaj(); return klatki; } set { Wczytaj(); klatki = value; PlayerPrefs.SetInt(KKlatki, value); Tempo(); } }
    /// <summary>0 wyłączone, 1 średnie, 2 wysokie</summary>
    public static int Cienie { get { Wczytaj(); return cienie; } set { Wczytaj(); cienie = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt(KCienie, cienie); BraxGrafika.Odswiez(); } }
    /// <summary>50–100 %: z jakiej odległości budynki i przedmioty mają pełny wygląd</summary>
    public static int Zasieg { get { Wczytaj(); return zasieg; } set { Wczytaj(); zasieg = Mathf.Clamp(value, 50, 100); PlayerPrefs.SetInt(KZasieg, zasieg); BraxGrafika.Odswiez(); } }
    /// <summary>0–100, 50 = obraz bez zmian</summary>
    public static int Jasnosc { get { Wczytaj(); return jasnosc; } set { Wczytaj(); jasnosc = Mathf.Clamp(value, 0, 100); PlayerPrefs.SetInt(KJasnosc, jasnosc); Shader.SetGlobalFloat(IdGamma, Gamma); } }
    /// <summary>wykładnik jasności: 1 = bez zmian, poniżej 1 jaśniej, powyżej 1 ciemniej</summary>
    public static float Gamma { get { Wczytaj(); return Mathf.Pow(2f, (50 - jasnosc) / 50f * .7f); } }
    public static bool JasnoscZmieniona { get { Wczytaj(); return jasnosc != 50; } }

    /// <summary>wiersz „Deszcz i wiatr”: wyłączone = cały czas ładna pogoda (BraxPogodaMM)</summary>
    public static bool Pogoda { get { Wczytaj(); return pogoda; } set { Wczytaj(); pogoda = value; PlayerPrefs.SetInt(KPogoda, value ? 1 : 0); } }

    static void Tempo()
    {
        // 28.12.2026: czekanie na odświeżenie ekranu robiło z 24 klatek 15 (obraz czekał na co czwarte odświeżenie), więc zamiast tego limit równy odświeżaniu ekranu
        int hz = Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), 60, 144); QualitySettings.vSyncCount = 0; Application.targetFrameRate = klatki == 0 ? hz : klatki;
    }

    /// <summary>wołane na końcu BraxGrafika.Zastosuj: tryb właśnie ustawił wartości wyjściowe</summary>
    public static void PoGrafice()
    {
        Wczytaj(); Tempo(); Shader.SetGlobalFloat(IdGamma, Gamma);
        if (cienie == 0) QualitySettings.shadows = ShadowQuality.Disable;
        else if (cienie == 1 && QualitySettings.shadowDistance > 0f) { QualitySettings.shadowDistance *= .55f; if (QualitySettings.shadowResolution > ShadowResolution.High) QualitySettings.shadowResolution = ShadowResolution.High; }
        QualitySettings.lodBias *= zasieg / 100f;
    }

    // ---- rozdzielczość: lista z ekranu gracza, bez powtórek i bez odświeżania ----
    static List<Vector2Int> lista;
    public static List<Vector2Int> Rozdzielczosci
    {
        get
        {
            if (lista != null) return lista;
            lista = new List<Vector2Int>();
            foreach (var r in Screen.resolutions) { var v = new Vector2Int(r.width, r.height); if (v.y >= 720 && !lista.Contains(v)) lista.Add(v); }
            var teraz = Rozdzielczosc; if (!lista.Contains(teraz)) lista.Add(teraz);
            lista.Sort((a, b) => a.x * a.y != b.x * b.y ? (a.x * a.y).CompareTo(b.x * b.y) : a.x.CompareTo(b.x));
            return lista;
        }
    }
    public static Vector2Int Rozdzielczosc
    {
        get
        {
            int w = PlayerPrefs.GetInt(KW, 0), h = PlayerPrefs.GetInt(KH, 0);
            return w > 0 && h > 0 ? new Vector2Int(w, h) : new Vector2Int(Screen.width, Screen.height);
        }
        set { PlayerPrefs.SetInt(KW, value.x); PlayerPrefs.SetInt(KH, value.y); Screen.SetResolution(value.x, value.y, FullScreenMode.FullScreenWindow); }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    static void NaStart()
    {
        int w = PlayerPrefs.GetInt(KW, 0), h = PlayerPrefs.GetInt(KH, 0);
        if (w > 0 && h > 0 && (Screen.width != w || Screen.height != h)) Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
    }

    public static void Domyslne()
    {
        klatki = 0; cienie = 2; zasieg = 100; jasnosc = 50; pogoda = true; wczytane = true;
        foreach (var k in new[] { KKlatki, KCienie, KZasieg, KJasnosc, KW, KH, KPogoda }) PlayerPrefs.DeleteKey(k);
        var n = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight); if (n.x > 0 && !Application.isEditor) Screen.SetResolution(n.x, n.y, FullScreenMode.FullScreenWindow);
        BraxGrafika.Odswiez();
    }
}
#endif
