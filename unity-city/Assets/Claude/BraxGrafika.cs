using UnityEngine;
using UnityEngine.SceneManagement;

// BRAXHORN — 3 tryby grafiki dla całej gry (decyzja właściciela 31.10, 18:35): NISKA / ŚREDNIA / WYSOKA.
// Wybór w menu (BraxTouchControls) albo klawisz F1/F2/F3 na komputerze; zapamiętany (PlayerPrefs).
// Domyślnie wg telefonu — BraxProfilTelefonu (19.12.2026, właściciel: „na minimalnych ustawieniach ma działać na mojej
// Motoroli, potem czym lepszy telefon, tym wyżej”: jego Motorole i zwykłe telefony → NISKA, wyraźnie mocniejsze wyżej),
// komputer → WYSOKA. Wybór ręczny (MENU → USTAWIENIA albo USTAWIENIA przed grą) ma pierwszeństwo (zapamiętany).
// NISKA ustawia też ostrzejszy budżet pamięci doczytywanych obszarów Mistrzów (BraxChampionsObszary.TrybNiski).
// Każdy tryb ustawia naraz: cienie (jakość, zasięg, kaskady), wygładzanie krawędzi, LOD (lodBias = jak daleko
// modele trzymają pełny detal), tekstury (pełne / połowa), rozdzielczość renderu na telefonie, limit klatek,
// zasięg kamery, zasięg trawy 3D na osiedlu. Stosowane po każdym wczytaniu sceny (miasto ↔ osiedle), bo gracz
// i kamery są w scenie. WYSOKA = „petarda” pod komputer: pełna rozdzielczość, MSAA 4×, miękkie cienie do 120 m,
// 4 kaskady, LOD ×2.2, filtr anizotropowy, 60 kl./s.
// Światła postaci (klucz, kontra, wypełnienie — BraxHeroRefinements, tylko warstwa gracza) muszą zostać pikselowe w każdym
// trybie, inaczej Brax robi się płaski: limit świateł pikselowych 3 / 4 / 6 (koszt tylko na postaci; lampy wnętrz są ForceVertex).
public sealed class BraxGrafika : MonoBehaviour
{
    public enum Tryb { Niska = 0, Srednia = 1, Wysoka = 2 }
    public static Tryb Aktualny { get; private set; } = Tryb.Srednia;
    public static readonly string[] Nazwy = { "NISKA", "ŚREDNIA", "WYSOKA" };
    // build 14: nowy klucz — automatyczny tryb wg telefonu (BraxProfilTelefonu) zaczyna od zera, zapamiętany jest tylko wybór ręczny z MENU.
    // 19.12.2026: znowu nowy klucz — wcześniejszy wybór ręczny (np. WYSOKA) nie może przykryć minimum na telefonie właściciela.
    // 20.12.2026: i jeszcze raz (b20) — w APK #127 gra na g86 szła z budżetem obszarów 1/3, czyli nie na NISKIEJ: wybór ręczny
    // (np. GRAFIKA przełączona na ekranie startowym) przykrył minimum. Z nową NISKĄ (¼ tekstur) start znowu od minimum.
    const string Klucz = "braxhorn_grafika_b20";
    public static bool Reczny { get; private set; }   // true = gracz wybrał w MENU (zapamiętane), false = automatycznie wg telefonu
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
        // Telefon: domyślnie NISKA (audyt 31.10: 1.1 GB tekstur, część z .glb nieskompresowana — limit mip ½ przed pierwszą
        // sceną = ¼ pamięci tekstur; bez cieni w czasie rzeczywistym). ŚREDNIA / WYSOKA do wybrania w MENU i zapamiętane,
        // ale na telefonie żaden tryb nie zdejmuje limitu tekstur (Mip) — zapamiętany wybór nie może już zamknąć gry na starcie.
        // build 14 (właściciel 21:42–21:46): domyślnie wg telefonu — Edge 60 Pro / mocna grafika = WYSOKA, moto g86 = ŚREDNIA,
        // < 5 GB RAM = NISKA (BraxProfilTelefonu).
        int domyslny = BraxProfilTelefonu.Domyslny();
        int t = -1;
        try { t = PlayerPrefs.GetInt(Klucz, -1); } catch { }
        Reczny = t >= 0;
        Aktualny = (Tryb)Mathf.Clamp(Reczny ? t : domyslny, 0, 2);
        BraxChampionsObszary.TrybNiski(Aktualny == Tryb.Niska);
        Debug.Log("BRAXHORN_UI grafika: " + Nazwy[(int)Aktualny] + (Reczny ? " (wybór ręczny)" : " (automatycznie: " + BraxProfilTelefonu.Powod + ")") +
                  " · " + SystemInfo.deviceModel + " · " + SystemInfo.graphicsDeviceName + " · RAM " + SystemInfo.systemMemorySize + " MB");
        SceneManager.sceneLoaded += (s, m) => doZastosowania = 2;
        Zastosuj();
    }

    public static void Ustaw(Tryb t) => Ustaw(t, "menu gry");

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
                // as Miasto R1: owner 25.11 „Niska bez cieni”; lodBias 0.7 (ZASADA-1 A.8 - with 0.45 the details vanished a few
                // metres away), anisotropy on (the ground not smeared at a grazing angle); half textures only here.
                // 20.12.2026: on a phone every mode already keeps half textures (Mip ≥ 1), so NISKA saved no texture memory at
                // all - APK #127 on the owner's moto g86: 526-552 MB of textures in every mode. NISKA on a phone: a quarter
                // (Mip 2, a quarter of the memory of Mip 1: ~140 MB there) - the minimum that must hold on his phone.
                QualitySettings.shadows = ShadowQuality.Disable; QualitySettings.shadowResolution = ShadowResolution.Low;
                QualitySettings.shadowDistance = 0f; QualitySettings.shadowCascades = 1; QualitySettings.shadowProjection = ShadowProjection.StableFit;
                Msaa(0); QualitySettings.lodBias = .7f; Mip(tel ? 2 : 1);
                QualitySettings.pixelLightCount = 3; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                QualitySettings.realtimeReflectionProbes = false; QualitySettings.softParticles = false; QualitySettings.skinWeights = SkinWeights.TwoBones;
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
                QualitySettings.shadowDistance = 150f; QualitySettings.shadowCascades = 4; QualitySettings.shadowProjection = ShadowProjection.StableFit;
                Msaa(4); QualitySettings.lodBias = 2.2f; Mip(0);
                QualitySettings.pixelLightCount = 6; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                QualitySettings.realtimeReflectionProbes = true; QualitySettings.softParticles = true; QualitySettings.skinWeights = SkinWeights.FourBones;
                Rozdzielczosc(1f); Klatki(60); Zasieg(1200f); Trawa(40f, 50f);
                break;
        }
    }

    static void Rozdzielczosc(float skala)
    {
        // Telefon: rozdzielczość renderu zostaje natywna — zmiana bufora ekranu na starcie zamykała aplikację po instalacji
        // (właściciel 31.10, 21:34: „wypierdala mnie po instalacji przy włączaniu”). Płynność: cienie, LOD, tekstury, 30 kl./s.
        if (Application.isMobilePlatform) return;
        if (natW <= 0 || rozdzielczoscUstawiona) return;   // komputer / przeglądarka: okno bez zmian
        rozdzielczoscUstawiona = true;
        int w = Mathf.RoundToInt(natW * skala), h = Mathf.RoundToInt(natH * skala);
        if (Mathf.Abs(Screen.width - w) > 2 || Mathf.Abs(Screen.height - h) > 2) Screen.SetResolution(w, h, true);
    }

    // Wygładzanie krawędzi zmieniane w trakcie gry odtwarza bufor ekranu — na części telefonów (Vulkan) to zamyka aplikację
    // (właściciel 31.10, 21:33: „wypierdala z aplikacji” po APK d260250). Na telefonie MSAA zostaje takie, jak w buildzie.
    // Limit mip tekstur tylko przy zmianie wartości: każde przypisanie przeładowuje wszystkie tekstury sceny z dysku
    // (na telefonie z 4 GB to skok pamięci i zamknięcie aplikacji). Na start ustawiany przed pierwszą sceną (BeforeSceneLoad).
    // Telefon: tekstury zawsze w połowie rozdzielczości, w każdym trybie (audyt miasta 31.10: zapisany wybór ŚREDNIA dawał przy
    // kolejnym starcie pełne tekstury = znowu zamykanie gry; zmiana limitu w menu przeładowywała wszystkie tekstury naraz).
    // Limit ustawiony raz przed pierwszą sceną i nigdy nie zmieniany na telefonie. Pełne tekstury wrócą po podziale miasta na paczki.
    // 5.12: full textures on the phone in ŚREDNIA / WYSOKA (as Miasto R1 since 9.11, ZASADA-1 B.4) are HELD BACK: the owner
    // 5.12 „telefon odpala normalnie, tylko wywala przy PULS i Salon” - the game already runs out at those two places with half
    // textures, full ones are up to 4x the texture memory. First the crash (PULS and Salon read on approach, the session log
    // BraxStartLog shows where the previous game ended and with how much memory), then full textures with a measurement.
    static void Mip(int n)
    {
        if (Application.isMobilePlatform) n = Mathf.Max(n, 1);
        if (QualitySettings.globalTextureMipmapLimit != n) QualitySettings.globalTextureMipmapLimit = n;
    }
    static void Msaa(int n)
    {
        if (Application.isMobilePlatform) return;
        if (QualitySettings.antiAliasing != n) QualitySettings.antiAliasing = n;
    }

    static void Klatki(int fps)
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = fps;
    }

    static void Zasieg(float far)
    {
        foreach (var c in Camera.allCameras)
            if (c && c.targetTexture == null) c.farClipPlane = far;
    }

    // Trawa 3D osiedla (BraxClaudeTrawa) — zasięg murawy i łąki; w mieście komponentu nie ma (pętla nic nie robi).
    static void Trawa(float murawa, float laka)
    {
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
