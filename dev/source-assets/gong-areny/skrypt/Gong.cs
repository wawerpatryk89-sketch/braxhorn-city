using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Gong areny: daje znak godzine (czasu gry) przed rozpoczeciem walki. Nie wybija godzin.
/// Dodaj do obiektu nadrzednego, pod ktorym leza modele GONG_LOD0, GONG_LOD1 i GONG_LOD2.
/// Skrypt sam znajduje osie OS_Ramie, OS_Dzwon i OS_Lina we wszystkich poziomach LOD.
///
/// Gdy walka zostaje ustalona:        ZaplanujWalke(20f) dla 20:00.
/// Co klatke:                         UstawCzasGry(godzina), np. 13.5f dla 13:30.
/// Wczytanie gry, sen, szybka podroz: UstawCzasBezDzwonienia(godzina).
/// </summary>
[DisallowMultipleComponent]
public class Gong : MonoBehaviour
{
    [Header("Znak przed walka")]
    [Tooltip("Ile godzin czasu gry przed walka gong daje znak.")]
    public float wyprzedzenie = 1f;
    [Tooltip("Liczba uderzen w jednym znaku.")]
    public int uderzenWZnaku = 3;
    [Tooltip("Sekundy miedzy uderzeniami. Trzymaj wielokrotnosc 1.75 (wahniecie dzwonu), wtedy rekawica trafia zawsze w dzwon.")]
    public float odstepUderzen = 3.5f;
    [Tooltip("Gdy znak wypada o pelnej godzinie, gong czeka, az wieza zegarowa skonczy ja wybijac. Wylacz, jesli wiezy nie ma w miescie.")]
    public bool czekajNaWieze = true;
    [Tooltip("Czy gracz moze uderzyc w gong sam, przez Uderz().")]
    public bool pozwolGraczowi = false;

    [Header("Dzwiek")]
    public AudioSource zrodlo;
    [Tooltip("Uderzenie gracza, tylko gdy pozwolGraczowi jest wlaczone.")]
    public AudioClip uderzenie;
    [Tooltip("Znak przed walka.")]
    public AudioClip uderzenieZnaku;

    [Header("Zachowanie")]
    [Tooltip("Najkrotszy czas miedzy recznymi uderzeniami, w sekundach.")]
    public float przerwa = 1.6f;
    [Tooltip("-1 dla importera glTFast. Zmien na 1, jesli ramie odchyla sie w zla strone.")]
    public float znakObrotu = -1f;

    [Tooltip("Wywolane dokladnie w chwili kazdego uderzenia.")]
    public UnityEvent poUderzeniu = new UnityEvent();
    [Tooltip("Wywolane raz, gdy zaczyna sie znak. Tu podepnij komunikat dla gracza.")]
    public UnityEvent poZnaku = new UnityEvent();

    const float Naciag = 24f, KatUderzenia = -14.45f;              // stopnie wzgledem spoczynku
    const float T1 = 0.65f, T2 = 0.80f, T3 = 1.0f, Koniec = 6f;    // sekundy

    struct Os { public Transform t; public Quaternion baza; }
    readonly List<Os> ramie = new List<Os>(), dzwon = new List<Os>(), lina = new List<Os>();
    readonly List<float> cykle = new List<float>();   // poczatki cykli, na osi 'zegar'
    float zegar, poczatek, katStart, katTeraz;
    readonly List<double> walki = new List<double>();  // terminy na osi ciaglej: doba * 24 + godzina
    int kolejka, doba;
    float ostatniCzas = -1f, doZnaku = -1f;
    bool rusza, trafione, znak;

    /// <summary>Czy mozna teraz uderzyc recznie.</summary>
    public bool Gotowy { get { return !rusza || (trafione && kolejka == 0 && zegar - poczatek > T3 + przerwa); } }
    /// <summary>Ile uderzen zostalo do konca znaku.</summary>
    public int PozostaloUderzen { get { return kolejka; } }

    void Awake()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            Os os = new Os { t = t, baza = t.localRotation };
            if (t.name == "OS_Ramie") ramie.Add(os);
            else if (t.name == "OS_Dzwon") dzwon.Add(os);
            else if (t.name == "OS_Lina") lina.Add(os);
        }
        if (ramie.Count == 0 || dzwon.Count == 0)
            Debug.LogError("Gong: nie znaleziono osi OS_Ramie i OS_Dzwon pod tym obiektem.", this);
    }

    double Teraz { get { return doba * 24.0 + Mathf.Max(0f, ostatniCzas); } }
    /// <summary>Ile walk czeka na swoj znak.</summary>
    public int ZaplanowaneWalki { get { return walki.Count; } }

    /// <summary>
    /// Zapisuje walke na najblizsza podana godzine (0-24), liczac od obecnego czasu gry.
    /// Gdy do walki zostalo mniej niz wyprzedzenie, znaku nie bedzie i metoda zwraca false.
    /// </summary>
    public bool ZaplanujWalke(float godzina)
    {
        double termin = doba * 24.0 + Mathf.Repeat(godzina, 24f);
        if (termin <= Teraz) termin += 24.0;
        if (ostatniCzas >= 0f && termin - Teraz < wyprzedzenie) return false;
        if (!walki.Contains(termin)) walki.Add(termin);
        return true;
    }

    /// <summary>Odwoluje walke o podanej godzinie.</summary>
    public void OdwolajWalke(float godzina)
    {
        float g = Mathf.Repeat(godzina, 24f);
        walki.RemoveAll(t => System.Math.Abs(t % 24.0 - g) < 0.001);
    }

    public void OdwolajWszystkieWalki() { walki.Clear(); doZnaku = -1f; }

    /// <summary>Podawaj co klatke czas gry w godzinach (0-24).</summary>
    public void UstawCzasGry(float godzina)
    {
        Przesun(godzina);
        bool dzwon = false; double termin = 0.0;
        for (int i = walki.Count - 1; i >= 0; i--)
        {
            if (Teraz < walki[i] - wyprzedzenie) continue;
            if (Teraz < walki[i]) { dzwon = true; termin = walki[i]; }     // walka jeszcze sie nie zaczela
            walki.RemoveAt(i);
        }
        if (dzwon) doZnaku = CzasWiezy(termin - wyprzedzenie);
    }

    /// <summary>Przestawia czas po cichu: wczytanie gry, sen, szybka podroz. Pominiete znaki przepadaja.</summary>
    public void UstawCzasBezDzwonienia(float godzina)
    {
        Przesun(godzina);
        for (int i = walki.Count - 1; i >= 0; i--) if (Teraz >= walki[i] - wyprzedzenie) walki.RemoveAt(i);
    }

    /// <summary>Daje znak od razu.</summary>
    public void DajZnak()
    {
        doZnaku = -1f;
        kolejka = Mathf.Max(1, uderzenWZnaku);
        znak = true;
        if (!rusza) ZacznijCykl();
        poZnaku.Invoke();
    }

    void Przesun(float godzina)
    {
        godzina = Mathf.Repeat(godzina, 24f);
        if (ostatniCzas >= 0f && godzina < ostatniCzas - 0.001f) doba++;      // minela polnoc
        ostatniCzas = godzina;
    }

    // Sekundy, przez ktore wieza wybija te godzine (1-12 uderzen), razem z chwila ciszy.
    float CzasWiezy(double chwila)
    {
        double reszta = System.Math.Abs(chwila - System.Math.Round(chwila));
        if (!czekajNaWieze || reszta > 0.02) return 0f;
        int h = (int)System.Math.Round(chwila) % 24, n = (h + 11) % 12 + 1;
        return 2.55f + (n - 1) * 1.7f + 2.5f;
    }

    /// <summary>Jedno uderzenie gracza. Dziala tylko, gdy pozwolGraczowi jest wlaczone.</summary>
    public bool Uderz()
    {
        if (!pozwolGraczowi || !Gotowy) return false;
        kolejka = 1; znak = false;
        ZacznijCykl();
        return true;
    }

    [ContextMenu("Daj znak")]
    void Proba() { DajZnak(); }

    void ZacznijCykl()
    {
        if (!rusza) { zegar = 0f; cykle.Clear(); katTeraz = 0f; }
        rusza = true; trafione = false; poczatek = zegar; katStart = katTeraz;
        cykle.Add(poczatek);
    }

    void Update()
    {
        if (doZnaku >= 0f)
        {
            doZnaku -= Time.deltaTime;
            if (doZnaku <= 0f) DajZnak();
        }
        if (!rusza) return;
        zegar += Time.deltaTime;
        float t = zegar - poczatek;

        if (!trafione && t >= T3)
        {
            trafione = true; kolejka = Mathf.Max(0, kolejka - 1);
            AudioClip k = znak && uderzenieZnaku != null ? uderzenieZnaku : uderzenie;
            if (zrodlo != null && k != null) zrodlo.PlayOneShot(k);
            poUderzeniu.Invoke();
        }
        katTeraz = KatRamienia(t, katStart);

        if (trafione && kolejka > 0 && t >= Mathf.Max(1.75f, odstepUderzen))
        {
            ZacznijCykl();
            t = 0f;
        }
        if (trafione && kolejka == 0 && t >= Koniec) { rusza = false; katTeraz = 0f; cykle.Clear(); Ustaw(ramie, 0f); Ustaw(dzwon, 0f); Ustaw(lina, 0f); return; }

        float d = 0f, bujanie = 0f;
        for (int i = cykle.Count - 1; i >= 0; i--)
        {
            float q = zegar - cykle[i];
            if (q > Koniec) { cykle.RemoveAt(i); continue; }
            d += KatDzwonu(q); bujanie += Bujanie(q);
        }
        Ustaw(ramie, katTeraz);
        Ustaw(dzwon, Mathf.Clamp(d, -7f, 9f));
        Ustaw(lina, bujanie - katTeraz);
    }

    void Ustaw(List<Os> osie, float kat)
    {
        Quaternion q = Quaternion.Euler(0f, 0f, kat * znakObrotu);
        for (int i = 0; i < osie.Count; i++) osie[i].t.localRotation = osie[i].baza * q;
    }

    static float Miekko(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Wygas(float t) { return 1f - Miekko((t - (Koniec - 1.2f)) / 1.2f); }

    public static float KatRamienia(float t, float start = 0f)
    {
        if (t < T1) return start + (Naciag - start) * Miekko(t / T1);
        if (t < T2) return Naciag;
        if (t < T3) { float u = (t - T2) / (T3 - T2); return Naciag + (KatUderzenia - Naciag) * u * u; }
        float q = t - T3, w = 2f * Mathf.PI * q / 1.15f;
        return Mathf.Exp(-2.6f * q) * (KatUderzenia * Mathf.Cos(w) + 14f * Mathf.Sin(w)) * Wygas(t);
    }

    public static float KatDzwonu(float t)
    {
        if (t < T3) return 0f;
        float q = t - T3;
        return (6.5f * Mathf.Exp(-0.5f * q) * Mathf.Sin(2f * Mathf.PI * q / 1.75f)
              + 0.25f * Mathf.Exp(-6f * q) * Mathf.Sin(2f * Mathf.PI * 14f * q)) * Wygas(t);
    }

    static float Bujanie(float t)
    {
        float q = t - T2;
        return q < 0f ? 0f : 9f * Mathf.Exp(-1.5f * q) * Mathf.Sin(2f * Mathf.PI * q / 1.05f) * Wygas(t);
    }
}
