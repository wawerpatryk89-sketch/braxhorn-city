using UnityEngine;
using UnityEngine.SceneManagement;

// Miasto Mistrzów zawsze zaczyna od NISKIEJ. Ręczna zmiana działa do końca sesji.
// Pozostałe rejony zachowują swój profil sprzętowy i zapisany wybór.
// Oświetlenie postaci wymaga trzech świateł pikselowych także na NISKIEJ.
public sealed class BraxGrafika : MonoBehaviour
{
    public enum Tryb { Niska = 0, Srednia = 1, Wysoka = 2 }
    public static Tryb Aktualny { get; private set; } = Tryb.Srednia;
    public static readonly string[] Nazwy = { "NISKA", "ŚREDNIA", "WYSOKA" };
    public static bool Mistrzowie { get; private set; }
    public static string PowodStartu => Mistrzowie ? "komputer" : BraxProfilTelefonu.Powod;
    const string Klucz = "braxhorn_grafika_b20";
    public static bool Reczny { get; private set; }
    static BraxGrafika inst;
    static int natW, natH;
    int doZastosowania = 2;          // ile klatek po wczytaniu sceny jeszcze raz nadpisać (gracz w Start ustawia 60 kl./s)
    static bool rozdzielczoscUstawiona;   // telefon: rozdzielczość tylko raz na start i przy zmianie trybu (nie przy każdej scenie)

    // Przed pierwszą sceną: limit mip tekstur i rozdzielczość ustawione, zanim tekstury sceny trafią do pamięci (bez przeładowania)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        var g = new GameObject("BRAXHORN grafika (3 tryby)");
        DontDestroyOnLoad(g);
        inst = g.AddComponent<BraxGrafika>();
    }

    void Awake()
    {
        natW = Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.width;
        natH = Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.height;
        Mistrzowie = true;   // Windows: ten program to tylko Miasto Mistrzów
        rozdzielczoscUstawiona = false;
        int domyslny = (int)(SystemInfo.graphicsMemorySize >= 7000 ? Tryb.Wysoka : SystemInfo.graphicsMemorySize >= 3500 ? Tryb.Srednia : Tryb.Niska), t = BraxPC.ZapisanaGrafika(Klucz);   // komputer: pierwszy start na tym, co karta uniesie; potem wybór gracza
        if (Mistrzowie) BraxChampionsZasiegWidzenia.TeksturyNaStart();
        else
        {
            domyslny = BraxProfilTelefonu.Domyslny();
            try { t = PlayerPrefs.GetInt(Klucz, -1); } catch { }
        }
        Reczny = t >= 0;
        Aktualny = (Tryb)Mathf.Clamp(Reczny ? t : domyslny, 0, 2);
        BraxChampionsObszary.TrybNiski(Aktualny == Tryb.Niska);
        Debug.Log("BRAXHORN_UI grafika: " + Nazwy[(int)Aktualny] + (Reczny ? " (wybór ręczny)" : " (" + PowodStartu + ")") +
                  " · " + SystemInfo.deviceModel + " · " + SystemInfo.graphicsDeviceName + " · RAM " + SystemInfo.systemMemorySize + " MB");
        SceneManager.sceneLoaded += Scena;
        Zastosuj();
    }

    void Scena(Scene scena, LoadSceneMode tryb)
    {
        // Dzielnice mają wspólną kamerę. Nie zmieniaj ustawień ani limitu FPS na każdym dojeździe.
        if (Mistrzowie && tryb == LoadSceneMode.Additive) return;
        doZastosowania = 2;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= Scena;
        if (inst == this) inst = null;
    }

    public static void Ustaw(Tryb t) => Ustaw(t, "menu gry");
    /// <summary>jeszcze raz ten sam tryb (zmiana cieni, zasięgu, klatek w ustawieniach)</summary>
    public static void Odswiez() { if (inst) inst.Zastosuj(); }

    // 20.12.2026: every change is in the start log with its place, so the diagnosis shows which mode the game really ran
    public static void Ustaw(Tryb t, string skad)
    {
        if (t != Aktualny) BraxStartLog.Etap("grafika " + Nazwy[(int)Aktualny] + " → " + Nazwy[(int)t] + " (" + skad + ")");
        Aktualny = t; Reczny = true;
        BraxChampionsObszary.TrybNiski(t == Tryb.Niska);
        try { PlayerPrefs.SetInt(Klucz, (int)t); PlayerPrefs.Save(); } catch { }
        rozdzielczoscUstawiona = false;
        if (inst) { inst.doZastosowania = 2; inst.Zastosuj(); }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) Ustaw(Tryb.Niska, "klawisz F1");
        else if (Input.GetKeyDown(KeyCode.F2)) Ustaw(Tryb.Srednia, "klawisz F2");
        else if (Input.GetKeyDown(KeyCode.F3)) Ustaw(Tryb.Wysoka, "klawisz F3");
    }

    void LateUpdate()
    {
        if (doZastosowania <= 0) return;
        doZastosowania--;
        Zastosuj();
    }

    void Zastosuj()
    {
        bool tel = Application.isMobilePlatform;
        switch (Aktualny)
        {
            case Tryb.Niska:
                QualitySettings.shadows = ShadowQuality.Disable; QualitySettings.shadowResolution = ShadowResolution.Low;
                QualitySettings.shadowDistance = 0f; QualitySettings.shadowCascades = 1; QualitySettings.shadowProjection = ShadowProjection.StableFit;
                Msaa(0);
                QualitySettings.pixelLightCount = 3;
                QualitySettings.realtimeReflectionProbes = false; QualitySettings.softParticles = false;
                if (Mistrzowie)
                {
                    // Odległości LOD autora, pełny detal z bliska. Limit pamięci obsługuje streaming.
                    QualitySettings.lodBias = 1f; Mip(0);
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.skinWeights = SkinWeights.FourBones;
                }
                else
                {
                    QualitySettings.lodBias = .7f; Mip(tel ? 2 : 1);
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    QualitySettings.skinWeights = SkinWeights.TwoBones;
                }
                Rozdzielczosc(tel ? .65f : .8f); Klatki(30); Zasieg(220f); Trawa(12f, 18f);
                break;
            case Tryb.Srednia:
                // 5.12 (owner, APK 88: "dosłownie wszystko migota", "parametry miasta, żeby wszystko było jak najbardziej realistyczne",
                // one game with Miasto R1): as R1's ŚREDNIA - soft shadows, 2 cascades, 80 m (the hard single cascade at 35 m was an edge
                // that jumped with every camera move - main ZASADY 9.2), the detail farther (lodBias 1.25), the ground sharp at grazing
                // angles (anisotropic forced), four bones per vertex on the characters (main ZASADY 6.3)
                QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.High;
                QualitySettings.shadowDistance = 80f; QualitySettings.shadowCascades = 2; QualitySettings.shadowProjection = ShadowProjection.StableFit;
                Msaa(0); QualitySettings.lodBias = 1.25f; Mip(0);
                QualitySettings.pixelLightCount = 4; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                QualitySettings.realtimeReflectionProbes = false; QualitySettings.softParticles = false; QualitySettings.skinWeights = SkinWeights.FourBones;
                Rozdzielczosc(tel ? .85f : 1f); Klatki(tel ? 30 : 60); Zasieg(420f); Trawa(30f, 42f);   // 6.12 (APK 93: "trawa się rysuje przed postacią ... druga warstwa"): the edge farther
                break;
            default:
                if (tel)
                {
                    // build 14: WYSOKA na telefonie flagowym (Edge 60 Pro, cel 60 kl./s): miękkie cienie 2048 do 70 m w 2 kaskadach,
                    // LOD ×1.5, dalszy zasięg, bez odbić w czasie rzeczywistym (Dimensity 8350 szybko się grzeje — test Beebom 32 %
                    // stabilności); przy spadku klatek BraxTouchControls sam schodzi z 60 do 45 / 30 kl./s.
                    QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.High;
                    // 5.12 (owner: "jak najbardziej realistyczne", as R1): 4 cascades to 150 m (ZASADA-1 D: Wysoki 150 m, R1 since 9.11),
                    // the detail to twice the authored distance, anisotropic forced; realtime reflections stay off (the phone's heat -
                    // the frame cap still steps 60 -> 45 -> 30)
                    QualitySettings.shadowDistance = 150f; QualitySettings.shadowCascades = 4; QualitySettings.shadowProjection = ShadowProjection.StableFit;
                    QualitySettings.lodBias = 2.0f; Mip(0);
                    QualitySettings.pixelLightCount = 5; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.realtimeReflectionProbes = false; QualitySettings.softParticles = false; QualitySettings.skinWeights = SkinWeights.FourBones;
                    Klatki(60); Zasieg(700f); Trawa(40f, 56f);
                    break;
                }
                QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
                QualitySettings.shadowDistance = 220f; QualitySettings.shadowCascades = 4; QualitySettings.shadowProjection = ShadowProjection.StableFit;
                Msaa(4); QualitySettings.lodBias = 3.4f; Mip(0);
                QualitySettings.pixelLightCount = 8; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                QualitySettings.realtimeReflectionProbes = true; QualitySettings.softParticles = true; QualitySettings.skinWeights = SkinWeights.FourBones;
                Rozdzielczosc(1f); Klatki(60); Zasieg(1200f); Trawa(40f, 50f);
                break;
        }
        BraxUstawieniaPC.PoGrafice();   // wybór gracza z ekranu USTAWIENIA nakłada się na tryb
    }

    static void Rozdzielczosc(float skala)
    {
        // Telefon: rozdzielczość renderu zostaje natywna — zmiana bufora ekranu na starcie zamykała aplikację po instalacji
        // (właściciel 31.10, 21:34: „wypierdala mnie po instalacji przy włączaniu”). Płynność: cienie, LOD, tekstury, 30 kl./s.
        if (Application.isMobilePlatform) return;
        if (Mistrzowie || natW <= 0 || rozdzielczoscUstawiona) return;   // komputer / przeglądarka: okno bez zmian
        rozdzielczoscUstawiona = true;
        int w = Mathf.RoundToInt(natW * skala), h = Mathf.RoundToInt(natH * skala);
        if (Mathf.Abs(Screen.width - w) > 2 || Mathf.Abs(Screen.height - h) > 2) Screen.SetResolution(w, h, true);
    }

    // Wygładzanie krawędzi zmieniane w trakcie gry odtwarza bufor ekranu — na części telefonów (Vulkan) to zamyka aplikację
    // (właściciel 31.10, 21:33: „wypierdala z aplikacji” po APK d260250). Na telefonie MSAA zostaje takie, jak w buildzie.
    // Limit mip tekstur tylko przy zmianie wartości: każde przypisanie przeładowuje wszystkie tekstury sceny z dysku
    // (na telefonie z 4 GB to skok pamięci i zamknięcie aplikacji). Na start ustawiany przed pierwszą sceną (BeforeSceneLoad).
    // Starsza ochrona pozostałych rejonów po zgłoszeniu „wywala przy PULS i Salon”.
    // W MM wszystkie profile mają jeden limit. Zmiana profilu nie przeładowuje tekstur.
    static void Mip(int n)
    {
        if (Mistrzowie) n = 0;
        else if (Application.isMobilePlatform) n = Mathf.Max(n, 1);
        if (QualitySettings.globalTextureMipmapLimit != n) QualitySettings.globalTextureMipmapLimit = n;
    }
    static void Msaa(int n)
    {
        if (Application.isMobilePlatform) return;
        if (QualitySettings.antiAliasing != n) QualitySettings.antiAliasing = n;
    }

    static void Klatki(int fps)
    {
        QualitySettings.vSyncCount = 1;        // komputer: tyle klatek, ile pokazuje ekran, bez rozrywania obrazu
        Application.targetFrameRate = -1;
    }

    static void Zasieg(float far)
    {
        foreach (var c in Camera.allCameras)
        {
            if (!c || c.targetTexture != null) continue;
            // Profil nie może na jedną klatkę obciąć panoramy MM do 220/420/700.
            if (c.TryGetComponent<BraxChampionsZasiegWidzenia>(out var miasto) && miasto.isActiveAndEnabled)
                miasto.Zastosuj();
            else c.farClipPlane = far;
        }
    }

    // Trawa 3D osiedla (BraxClaudeTrawa) — zasięg murawy i łąki; w mieście komponentu nie ma (pętla nic nie robi).
    static void Trawa(float murawa, float laka)
    {
        if (Mistrzowie) return; // BraxChampionsTrawa3D odczytuje profil samodzielnie.
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (!mb || mb.GetType().Name != "BraxClaudeTrawa") continue;
            var t = mb.GetType();
            var fm = t.GetField("zasiegMurawy"); var fl = t.GetField("zasiegLaki");
            if (fm != null) fm.SetValue(mb, murawa);
            if (fl != null) fl.SetValue(mb, laka);
        }
    }
}
