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
                    PowodAndroida = CzytajPowodAndroida();
                    if (PowodAndroida.Length > 0) poprzedni += "\n" + PowodAndroida;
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
        if (PowodAndroida.Length > 0) Etap("0 poprzednie zamknięcie: " + PowodAndroida);
    }

    // 20.12.2026 (właściciel: „Chcę wiedzieć co tam jest nie tak”): dziennik mówi, CO gra robiła, ale nie, CZYM Android ją
    // zamknął. Android 11+ pamięta powód zamknięcia procesu (ApplicationExitInfo): brak pamięci (system zabił grę), awaria
    // natywna (silnik / sterownik grafiki), brak odpowiedzi (ANR) — i ile pamięci gra wtedy miała (PSS / RSS). Pomija wpisy
    // instalacji nowej wersji i zamknięcia przez użytkownika, żeby po aktualizacji było widać awarię sprzed niej.
    public static string PowodAndroida { get; private set; } = "";

    static string CzytajPowodAndroida()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var ver = new AndroidJavaClass("android.os.Build$VERSION"))
                if (ver.GetStatic<int>("SDK_INT") < 30) return "";
            using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var am = act.Call<AndroidJavaObject>("getSystemService", "activity"))
            using (var lista = am.Call<AndroidJavaObject>("getHistoricalProcessExitReasons", act.Call<string>("getPackageName"), 0, 6))
            {
                int n = lista == null ? 0 : lista.Call<int>("size");
                for (int i = 0; i < n; i++)
                    using (var e = lista.Call<AndroidJavaObject>("get", i))
                    {
                        int r = e.Call<int>("getReason");
                        if (r == 10 || r == 11 || r == 15 || r == 16) continue;   // użytkownik / instalacja nowej wersji
                        long pss = e.Call<long>("getPss") / 1024, rss = e.Call<long>("getRss") / 1024;
                        string czas = System.DateTimeOffset.FromUnixTimeMilliseconds(e.Call<long>("getTimestamp")).ToLocalTime().ToString("dd.MM HH:mm:ss");
                        string opis = e.Call<string>("getDescription") ?? "";
                        return "ANDROID " + czas + ": " + Powod(r) + " · pamięć gry PSS " + pss + " MB, RSS " + rss + " MB" +
                               (opis.Length > 0 ? " · " + opis : "");
                    }
            }
        }
        catch (System.Exception ex) { return "ANDROID: powód nieodczytany (" + ex.GetType().Name + ")"; }
#endif
        return "";
    }

    static string Powod(int r)
    {
        switch (r)
        {
            case 1: return "gra zamknęła się sama";
            case 2: return "ZABITA SYGNAŁEM";
            case 3: return "BRAK PAMIĘCI — system zamknął grę";
            case 4: return "AWARIA (Java)";
            case 5: return "AWARIA NATYWNA (silnik albo sterownik grafiki)";
            case 6: return "BRAK ODPOWIEDZI (ANR)";
            case 7: return "błąd uruchomienia";
            case 8: return "ZA DUŻE ZUŻYCIE ZASOBÓW";
            case 12: return "padła usługa, od której zależy";
            case 14: return "zamrożona przez system";
            default: return "powód " + r;
        }
    }

    static bool Ready() => SceneManager.GetActiveScene().name != StartScene && SceneManager.GetActiveScene().name != "";

    // naDysk: fsync (start stages: a crash of the phone itself must not lose them); the entries written WHILE PLAYING only go
    // to the system (a fsync on the phone's flash can take tens of ms - itself a stutter); a crash of the game keeps them
    public static void Etap(string etap) => Etap(etap, true);
    public static void Etap(string etap, bool naDysk)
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
                { sw.WriteLine(w); sw.Flush(); f.Flush(naDysk); }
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

    // 5.12 PŁYNNOŚĆ (właściciel: „sprawdź płynność gry ... musi być minimum 30 klatek”): czas każdej klatki jest liczony; w każdym
    // oknie 3 s średnia kl./s, najdłuższa klatka i przycięcia (klatki ponad 50 ms — widoczne szarpnięcie). Okno poniżej 27 kl./s
    // albo z przycięciem jest zapisane zawsze, także w tym samym miejscu („7 KLATKI”), z informacją, czy w tym czasie
    // doczytywał się obszar; każdy wpis „6 gra” też je niesie. Dla każdego miejsca suma z całej gry: najsłabsze miejsca są
    // w ZGŁOŚ i przed PAUZA / KONIEC („PŁYNNOŚĆ”) — lista miejsc do naprawy z pomiaru na telefonie, nie z domysłów.
    public const float MinKlatek = 27f, Przyciecie = .05f;
    sealed class Plynnosc { public int klatki, przyciecia, okna, slabe; public float czas, najdluzsza; }
    static readonly System.Collections.Generic.Dictionary<string, Plynnosc> plynnosc = new System.Collections.Generic.Dictionary<string, Plynnosc>();
    int klN, klPrzyc; float klT, klMax; bool klObszar;
    public static string KlatkiTeraz { get; private set; } = "";

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt > 0f && dt < 5f)
        {
            klN++; klT += dt; if (dt > klMax) klMax = dt; if (dt > Przyciecie) klPrzyc++;
            if (BraxChampionsObszary.Laduje > 0 || BraxObszary.Laduje > 0) klObszar = true;
        }
        float t = Time.realtimeSinceStartup;
        if (t < nastPuls) return;
        nastPuls = t + 3f;
        float fps = klT > 0f ? klN / klT : 0f, maxMs = klMax * 1000f; int przyc = klPrzyc, n = klN; bool obszar = klObszar;
        float czas = klT;
        klN = 0; klT = 0f; klMax = 0f; klPrzyc = 0; klObszar = false;
        if (!Ready() || wiersze.Count > 3000) return;
        if (!graczLog && t >= szukajGracza) { szukajGracza = t + 5f; graczLog = FindAnyObjectByType<BraxGymPlayer>(); }
        var p = graczLog ? graczLog.transform.position : Vector3.zero;
        string miejsce = graczLog ? BraxZgloszenie.Miejsce(graczLog, p) : "";
        long mem = (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() + UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver()) / (1024 * 1024);
        bool okno = n > 10, slabo = false; string kl = "";
        if (okno)
        {
            slabo = fps < MinKlatek || przyc > 0;
            kl = " · " + Mathf.RoundToInt(fps) + " kl./s, najdłuższa klatka " + Mathf.RoundToInt(maxMs) + " ms, przycięć " + przyc + (obszar ? " (doczytywanie obszaru)" : "");
            KlatkiTeraz = (miejsce.Length > 0 ? miejsce : "-") + kl;
            string k = miejsce.Length > 0 ? miejsce : "x " + Mathf.RoundToInt(p.x / 50f) * 50 + " z " + Mathf.RoundToInt(p.z / 50f) * 50;
            if (!plynnosc.TryGetValue(k, out var s)) { s = new Plynnosc(); plynnosc[k] = s; }
            s.klatki += n; s.czas += czas; s.przyciecia += przyc; s.okna++; if (slabo) s.slabe++; if (maxMs > s.najdluzsza) s.najdluzsza = maxMs;
        }
        if (!slabo && miejsce == ostatnieMiejsce && ostatniaPamiec >= 0 && System.Math.Abs(mem - ostatniaPamiec) < 48) return;
        ostatnieMiejsce = miejsce; ostatniaPamiec = mem;
        Etap((slabo ? "7 KLATKI · " : "6 gra · ") + (miejsce.Length > 0 ? miejsce : "-") + " · x " + p.x.ToString("F0") + " z " + p.z.ToString("F0") + kl +
             " · tekstury " + (Texture.currentTextureMemory / 1048576UL) + " MB (streaming chce " + (Texture.desiredTextureMemory / 1048576UL) + ")", false);
    }

    /// <summary>The places of this game with the lowest frame rate (or the most stutters): "PULS 22 kl./s (przycięcia 14,
    /// najdłuższa 340 ms, słabe okna 9/20); ...".</summary>
    public static string Najslabsze(int ile)
    {
        var lista = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, Plynnosc>>(plynnosc);
        lista.Sort((a, b) => (a.Value.czas > 0f ? a.Value.klatki / a.Value.czas : 0f).CompareTo(b.Value.czas > 0f ? b.Value.klatki / b.Value.czas : 0f));
        var sb = new System.Text.StringBuilder();
        int k = 0;
        foreach (var kv in lista)
        {
            if (k++ >= ile) break;
            var s = kv.Value;
            sb.Append(kv.Key).Append(' ').Append(Mathf.RoundToInt(s.czas > 0f ? s.klatki / s.czas : 0f)).Append(" kl./s (przycięcia ").Append(s.przyciecia)
              .Append(", najdłuższa ").Append(Mathf.RoundToInt(s.najdluzsza)).Append(" ms, słabe okna ").Append(s.slabe).Append('/').Append(s.okna).Append("); ");
        }
        return sb.Length > 0 ? sb.ToString() : "brak pomiaru";
    }

    void OnApplicationPause(bool pauza)
    {
        if (!Ready()) return;
        if (pauza && plynnosc.Count > 0) Etap("PŁYNNOŚĆ · najsłabsze miejsca: " + Najslabsze(6));
        Etap(pauza ? "PAUZA (gra w tle)" : "WZNOWIENIE");
    }
    void OnApplicationQuit()
    {
        if (plynnosc.Count > 0) Etap("PŁYNNOŚĆ · najsłabsze miejsca: " + Najslabsze(6));
        Etap("KONIEC");
    }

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
        if (BraxPC.Aktywny) return;   // komputer: dziennik jest w pliku, gracz nie widzi technicznych napisów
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
