using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// DZIENNIK STARTU NA TELEFONIE (31.10, Opus; przebudowa 1.11 po buildzie 8). Właściciel: „wypierdala mnie po instalacji
// przy włączaniu” — bez kabla i logcatu nie wiemy, w którym miejscu. Gra zapisuje etapy startu; jeśli poprzednie
// uruchomienie nie doszło do końca, przy następnym starcie ekran startowy (BraxStart) pokazuje ostatnie etapy.
// Build 8: po wywaleniu miasta ekran NIE pokazał poprzedniego etapu. Dwie przyczyny naprawione tutaj:
//  1) „OK” zapisywało się 10 s po pierwszej klatce sceny STARTOWEJ, także w trakcie wczytywania miasta w tle
//     (scena startowa jest aktywna, dopóki miasto się nie włączy) — wywalenie przy włączaniu miasta zostawiało „OK”;
//  2) PlayerPrefs na Androidzie zapisuje się asynchronicznie — przy zabiciu procesu ostatni wpis mógł nie dojść.
// Teraz: osobny plik w pamięci aplikacji, dopisywany wierszami i od razu zrzucany na dysk (Flush(true) = fsync),
// z godziną, etapem i pamięcią (zarezerwowana / używana / sterownik grafiki). „OK” tylko 10 s po pierwszej klatce
// sceny gry (nie startowej) i tylko gdy nic się nie wczytuje. Do tego sygnał systemu „mało pamięci”
// (Application.lowMemory = onTrimMemory Androida) i znaczniki włączania sceny oraz pierwszego renderu kamery.
public sealed class BraxStartLog : MonoBehaviour
{
    const string KEtap = "braxhorn_start_etap", KPamiec = "braxhorn_start_pamiec";
    const string StartScene = "BraxhornStart";
    static BraxStartLog inst;
    static string poprzedni, sciezka;
    static readonly System.Collections.Generic.List<string> wiersze = new System.Collections.Generic.List<string>();
    static int maxMb;
    static bool render0, render1;
    public static string Poprzedni => poprzedni;   // pokazywane też na ekranie startowym (BraxStart)
    float pokazDo;
    GUIStyle st;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if (inst) return;
        try
        {
            sciezka = Path.Combine(Application.persistentDataPath, "braxhorn_start.txt");
            if (File.Exists(sciezka))
            {
                var all = File.ReadAllLines(sciezka);
                // 5.12 (właściciel: „telefon odpala normalnie, tylko wywala przy PULS i Salon”): zamknięcie W TRAKCIE GRY też jest
                // pokazywane — ostatni wiersz inny niż OK / pauza / koniec = gra nie zamknęła się sama (wiersze „6 gra” niżej mówią gdzie)
                string ost = all.Length > 0 ? all[all.Length - 1] : "";
                if (all.Length > 0 && !ost.EndsWith(" OK") && !ost.Contains(" OK ·") && !ost.Contains(" PAUZA") && !ost.Contains(" KONIEC"))
                {
                    int od = Mathf.Max(0, all.Length - 7);
                    bool wGrze = System.Array.Exists(all, w => w.Contains(" OK"));
                    poprzedni = (wGrze ? "POPRZEDNIA GRA ZAMKNĘŁA SIĘ SAMA. OSTATNIE WPISY:\n" : "POPRZEDNI START SIĘ NIE UDAŁ. OSTATNIE ETAPY:\n") +
                                string.Join("\n", all, od, all.Length - od);
                }
            }
            else
            {
                // pierwsze uruchomienie tej wersji dziennika: stary zapis z PlayerPrefs, jeśli był
                string last = PlayerPrefs.GetString(KEtap, "");
                if (!string.IsNullOrEmpty(last) && last != "OK")
                    poprzedni = "POPRZEDNI START ZATRZYMAŁ SIĘ: " + last + " · zajęte " + PlayerPrefs.GetInt(KPamiec, 0) + " MB";
            }
            File.WriteAllText(sciezka, "");   // nowy start = nowy dziennik
        }
        catch { }
        var g = new GameObject("BRAXHORN dziennik startu");
        DontDestroyOnLoad(g);
        inst = g.AddComponent<BraxStartLog>();
        Application.lowMemory += () => Etap("!!! SYSTEM: MAŁO PAMIĘCI");
        Camera.onPreRender += c => { if (!render0 && Ready()) { render0 = true; Etap("4 pierwszy render kamery " + c.name); } };
        Camera.onPostRender += c => { if (render0 && !render1) { render1 = true; Etap("5 po pierwszym renderze"); } };
        Etap("1 start aplikacji · RAM telefonu " + SystemInfo.systemMemorySize + " MB · " + SystemInfo.graphicsDeviceType);
    }

    static bool Ready() => SceneManager.GetActiveScene().name != StartScene && SceneManager.GetActiveScene().name != "";

    public static void Etap(string etap)
    {
        try
        {
            long res = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
            long used = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            long gpu = UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / (1024 * 1024);
            maxMb = (int)System.Math.Max(maxMb, res + gpu);
            string w = System.DateTime.Now.ToString("HH:mm:ss") + " " + etap + " · pamięć " + res + " MB (używane " + used + ", grafika " + gpu + ")";
            wiersze.Add(w);
            if (sciezka != null)
                using (var f = new FileStream(sciezka, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                using (var sw = new StreamWriter(f))
                { sw.WriteLine(w); sw.Flush(); f.Flush(true); }
            PlayerPrefs.SetString(KEtap, etap);
            PlayerPrefs.SetInt(KPamiec, maxMb);
        }
        catch { }
    }

    void Awake()
    {
        SceneManager.sceneLoaded += (s, m) =>
        {
            Etap("2 włączona scena " + s.name + (m == LoadSceneMode.Additive ? " (obszar w tle)" : ""));
            if (s.name != StartScene && m == LoadSceneMode.Single) { render0 = render1 = false; StartCoroutine(PoKlatce(s.name)); }
        };
        if (poprzedni != null) pokazDo = Time.realtimeSinceStartup + 25f;
    }

    // 5.12: co 3 s w grze — wpis, gdy gracz jest przy innym podpisanym miejscu albo pamięć zmieniła się o 48 MB: miejsce, x/z,
    // pamięć (z każdym wpisem), tekstury w pamięci i ile ich chce streaming. Po zamknięciu w trakcie gry następny start pokazuje
    // ostatnie wpisy (bez kabla i logcatu: widać, przy czym i z jaką pamięcią gra się zamknęła — PULS, Salon).
    // Wyjście z gry do tła = PAUZA (zamknięcie aplikacji z listy ostatnich nie jest awarią).
    static BraxGymPlayer graczLog; static float szukajGracza;
    float nastPuls; string ostatnieMiejsce = ""; long ostatniaPamiec = -1;

    void Update()
    {
        float t = Time.realtimeSinceStartup;
        if (t < nastPuls) return;
        nastPuls = t + 3f;
        if (!Ready() || wiersze.Count > 3000) return;
        if (!graczLog && t >= szukajGracza) { szukajGracza = t + 5f; graczLog = FindAnyObjectByType<BraxGymPlayer>(); }
        var p = graczLog ? graczLog.transform.position : Vector3.zero;
        string miejsce = graczLog ? BraxZgloszenie.Miejsce(graczLog, p) : "";
        long mem = (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() + UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver()) / (1024 * 1024);
        if (miejsce == ostatnieMiejsce && ostatniaPamiec >= 0 && System.Math.Abs(mem - ostatniaPamiec) < 48) return;
        ostatnieMiejsce = miejsce; ostatniaPamiec = mem;
        Etap("6 gra · " + (miejsce.Length > 0 ? miejsce : "-") + " · x " + p.x.ToString("F0") + " z " + p.z.ToString("F0") +
             " · tekstury " + (Texture.currentTextureMemory / 1048576UL) + " MB (streaming chce " + (Texture.desiredTextureMemory / 1048576UL) + ")");
    }

    void OnApplicationPause(bool pauza) { if (Ready()) Etap(pauza ? "PAUZA (gra w tle)" : "WZNOWIENIE"); }
    void OnApplicationQuit() { Etap("KONIEC"); }

    IEnumerator PoKlatce(string scena)
    {
        yield return new WaitForEndOfFrame();
        Etap("3 pierwsza klatka " + scena);
        float until = Time.realtimeSinceStartup + 10f;
        while (Time.realtimeSinceStartup < until || BraxObszary.Laduje > 0) yield return null;
        if (SceneManager.GetActiveScene().name == scena) { Etap("OK"); PlayerPrefs.Save(); }
    }

    public static string Ostatnie(int n)
    {
        int od = Mathf.Max(0, wiersze.Count - n);
        return string.Join("\n", wiersze.GetRange(od, wiersze.Count - od));
    }

    void OnGUI()
    {
        if (poprzedni == null || Time.realtimeSinceStartup > pokazDo || BraxStart.Pokazuje) return;
        if (st == null)
        {
            st = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleLeft, fontSize = Mathf.Max(14, Mathf.Min(Screen.width, Screen.height) / 40) };
            st.normal.textColor = new Color(1f, .93f, .75f);
        }
        string info = poprzedni + "\nTelefon: " + SystemInfo.deviceModel + " · RAM " + SystemInfo.systemMemorySize + " MB · " +
                      SystemInfo.graphicsDeviceType + " · " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsMemorySize + " MB)";
        float w = Screen.width * .92f;
        GUI.Box(new Rect((Screen.width - w) * .5f, Screen.height * .015f, w, st.CalcHeight(new GUIContent(info), w) + 12f), info, st);
    }
}
