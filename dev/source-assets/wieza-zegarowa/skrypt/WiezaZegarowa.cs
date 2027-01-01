using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Wieza zegarowa: wskazowki na czterech tarczach pokazuja czas gry, dzwon wybija pelne godziny,
/// a tarcze, okna i latarnie jasnieja po zmroku.
/// Dodaj do obiektu nadrzednego, pod ktorym leza modele WIEZA_LOD0, WIEZA_LOD1 i WIEZA_LOD2.
/// Skrypt sam znajduje osie OS_* we wszystkich poziomach LOD.
///
/// Co klatke:                         UstawCzasGry(godzina), np. 13.5f dla 13:30.
/// Wczytanie gry, sen, szybka podroz: UstawCzasBezDzwonienia(godzina).
/// </summary>
[DisallowMultipleComponent]
public class WiezaZegarowa : MonoBehaviour
{
    [Header("Zegar")]
    public bool wybijajGodziny = true;
    [Tooltip("Wlaczone: 3 uderzenia o 3:00 i 15:00, 12 o polnocy i w poludnie. Wylaczone: jedno uderzenie co godzine.")]
    public bool liczUderzenia = true;

    [Header("Dzwiek")]
    public AudioSource zrodlo;
    public AudioClip uderzenieDzwonu;

    [Header("Swiatlo")]
    public bool sterujSwiatlem = true;
    [Range(0f, 24f)] public float zmierzch = 19f;
    [Range(0f, 24f)] public float swit = 6f;
    public float jasnoscDzien = 0.1f;
    public float jasnoscNoc = 1.5f;

    [Header("Import")]
    [Tooltip("-1 dla importera glTFast. Zmien na 1, jesli wskazowki chodza w zla strone.")]
    public float znakObrotu = -1f;

    [Tooltip("Wywolane dokladnie w chwili kazdego uderzenia dzwonu.")]
    public UnityEvent poUderzeniu = new UnityEvent();

    const float Okres = 3.4f;                 // pelne wahniecie dzwonu, sekundy
    const float Rozbujanie = 0.75f * Okres;   // pierwsze uderzenie po 2,55 s
    const float Wybrzmienie = 14f;
    const float WychylDzwonu = 24f, KatSerca = 28.3f;

    struct Os { public Transform t; public Quaternion baza; }
    readonly List<Os> dzwon = new List<Os>(), serce = new List<Os>(), godzinowe = new List<Os>(), minutowe = new List<Os>();
    readonly List<Renderer> swiecace = new List<Renderer>();
    MaterialPropertyBlock blok;
    float czas, ostatniaJasnosc = -1f;
    int ostatniaGodzina = -1, ile, trafione;
    bool bije;

    public bool Bije { get { return bije; } }

    void Awake()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            Os os = new Os { t = t, baza = t.localRotation };
            if (t.name == "OS_Dzwon") dzwon.Add(os);
            else if (t.name == "OS_Serce") serce.Add(os);
            else if (t.name.StartsWith("OS_Godzinowa_")) godzinowe.Add(os);
            else if (t.name.StartsWith("OS_Minutowa_")) minutowe.Add(os);
        }
        if (dzwon.Count == 0 || godzinowe.Count == 0 || minutowe.Count == 0)
            Debug.LogError("WiezaZegarowa: nie znaleziono osi OS_Dzwon, OS_Godzinowa_ lub OS_Minutowa_ pod tym obiektem.", this);
        blok = new MaterialPropertyBlock();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) swiecace.Add(r);
    }

    /// <summary>Podawaj co klatke czas gry w godzinach (0-24).</summary>
    public void UstawCzasGry(float godzina)
    {
        godzina = Mathf.Repeat(godzina, 24f);
        UstawWskazowki(godzina);
        int h = Mathf.FloorToInt(godzina);
        if (ostatniaGodzina >= 0 && h != ostatniaGodzina && wybijajGodziny) WybijGodzine(h);
        ostatniaGodzina = h;
    }

    /// <summary>Przestawia zegar po cichu: wczytanie gry, sen, szybka podroz.</summary>
    public void UstawCzasBezDzwonienia(float godzina)
    {
        godzina = Mathf.Repeat(godzina, 24f);
        ostatniaGodzina = Mathf.FloorToInt(godzina);
        UstawWskazowki(godzina);
    }

    /// <summary>Wybija podana godzine (0-23).</summary>
    public void WybijGodzine(int godzina) { Bij(liczUderzenia ? (godzina + 11) % 12 + 1 : 1); }

    /// <summary>Bije w dzwon podana liczbe razy, np. na poczatek walki.</summary>
    public void Bij(int uderzen)
    {
        if (uderzen < 1) return;
        if (bije && czas < Ostatnie(ile)) { ile = trafione + uderzen; return; }   // nowa godzina zastepuje niedokonczona
        czas = 0f; trafione = 0; ile = uderzen; bije = true;
    }

    [ContextMenu("Wybij godzine 3")]
    void Proba() { WybijGodzine(3); }

    void Update()
    {
        if (!bije) return;
        czas += Time.deltaTime;
        while (trafione < ile && czas >= Rozbujanie + trafione * Okres * 0.5f)
        {
            trafione++;
            if (zrodlo != null && uderzenieDzwonu != null) zrodlo.PlayOneShot(uderzenieDzwonu);
            poUderzeniu.Invoke();
        }
        bool koniec = czas >= Ostatnie(ile) + Wybrzmienie;
        Ustaw(dzwon, koniec ? 0f : KatDzwonu(czas, ile));
        Ustaw(serce, koniec ? 0f : KatSercaWDzwonie(czas, ile));
        if (koniec) bije = false;
    }

    void UstawWskazowki(float godzina)
    {
        Ustaw(godzinowe, -30f * Mathf.Repeat(godzina, 12f));
        Ustaw(minutowe, -360f * Mathf.Repeat(godzina, 1f));
        if (sterujSwiatlem) UstawSwiatlo(Mathf.Lerp(jasnoscDzien, jasnoscNoc, Noc(godzina, zmierzch, swit)));
    }

    /// <summary>0 w dzien, 1 w nocy, plynne przejscie trwa godzine.</summary>
    public static float Noc(float g, float zmierzch, float swit)
    {
        float odZmierzchu = Mathf.Repeat(g - zmierzch, 24f), dlugosc = Mathf.Repeat(swit - zmierzch, 24f);
        if (odZmierzchu <= dlugosc) return Mathf.Clamp01(odZmierzchu);
        return Mathf.Clamp01(1f - (odZmierzchu - dlugosc));
    }

    void UstawSwiatlo(float j)
    {
        if (Mathf.Abs(j - ostatniaJasnosc) < 0.005f) return;
        ostatniaJasnosc = j;
        for (int i = 0; i < swiecace.Count; i++)
        {
            Material[] m = swiecace[i].sharedMaterials;
            for (int k = 0; k < m.Length; k++)
            {
                if (m[k] == null) continue;
                bool lampa = m[k].name.StartsWith("Swiatlo");
                if (!lampa && !m[k].name.StartsWith("Okna") && !m[k].name.StartsWith("Tarcza")) continue;
                Color c = (lampa ? new Color(1f, 0.72f, 0.38f) : Color.white) * j;
                swiecace[i].GetPropertyBlock(blok, k);
                blok.SetColor("emissiveFactor", c);      // shadery glTFast
                blok.SetColor("_EmissionColor", c);      // URP Lit
                swiecace[i].SetPropertyBlock(blok, k);
            }
        }
    }

    void Ustaw(List<Os> osie, float kat)
    {
        Quaternion q = Quaternion.Euler(0f, 0f, kat * znakObrotu);
        for (int i = 0; i < osie.Count; i++) osie[i].t.localRotation = osie[i].baza * q;
    }

    static float Miekko(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Ostatnie(int n) { return Rozbujanie + (n - 1) * Okres * 0.5f; }
    static float Obwiednia(float t, int n)
    {
        if (t < Rozbujanie) return Miekko(t / Rozbujanie);
        float q = t - Ostatnie(n);
        return q <= 0f ? 1f : Mathf.Exp(-q / 4.5f) * (1f - Miekko((q - (Wybrzmienie - 3f)) / 3f));
    }
    public static float KatDzwonu(float t, int n) { return WychylDzwonu * Obwiednia(t, n) * Mathf.Sin(2f * Mathf.PI * t / Okres); }
    public static float KatSercaWDzwonie(float t, int n)
    {
        float q = t - Ostatnie(n);
        return -KatSerca * Obwiednia(t, n) * (1f - 0.25f * Miekko(q / (Okres * 0.5f))) * Mathf.Sin(2f * Mathf.PI * t / Okres);
    }
}
