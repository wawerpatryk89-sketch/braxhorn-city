using System;
using UnityEngine;

// Jeden zegar gry dla istniejącej tarczy, kierunkowego światła, latarni i sceny Sunset.
[DisallowMultipleComponent, DefaultExecutionOrder(-200)]
public sealed class BraxChampionsNiebo : MonoBehaviour
{
    public const float DlugoscDnia = 3600f, DlugoscNocy = 1200f;
    const float Cykl = DlugoscDnia + DlugoscNocy;
    // +Z to północ. Otwarte morze jest między 112° a 250°. Słońce schodzi na południowym zachodzie.
    const float Azymut = 216f, Wysokosc = 52f;
    const string Klucz = "MM127.doba.sekundy.v1";
    static readonly DateTime Poczatek = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    static readonly int Faza = Shader.PropertyToID("_ChmuryFaza"), Ruch = Shader.PropertyToID("_Chmury");
    static readonly int Slonce = Shader.PropertyToID("_MM127Slonce"), Doba = Shader.PropertyToID("_MM127Doba");
    static readonly int Chmury = Shader.PropertyToID("_MM127Faza"), Foto = Shader.PropertyToID("_MM127Foto");
    public static bool Dzien { get; private set; } = true;
    public static float GlosnoscDJ { get; private set; } = 1f;

    Light swiatlo;
    Quaternion obrot;
    Color barwa, niebo, horyzont, grunt, mgla;
    float moc, cien, promien, dryf, zapisZa;
    double czas, faza;
    bool ruszyl, dziala;
    public static float Obrot(DateTime utc, float stopniNaSekunde) => (float)((utc - Poczatek).TotalSeconds * stopniNaSekunde % 360.0);
    static float Gladko(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

    // Okrąg na pochylonej płaszczyźnie. Krawędź tarczy obejmuje miękkie 1.35 promienia z shadera.
    // Pod horyzontem czas przyspiesza płynnie, z tą samą prędkością na obu końcach nocy.
    public static Vector3 Kierunek(float sekundy, float rozmiar)
    {
        float a = Azymut * Mathf.Deg2Rad, h = Wysokosc * Mathf.Deg2Rad;
        float brzeg = Mathf.Asin(Mathf.Sin(rozmiar * 1.35f * Mathf.Deg2Rad) / Mathf.Sin(h));
        float luk = Mathf.PI + 2f * brzeg;
        float kat = luk * sekundy / DlugoscDnia - brzeg;
        if (sekundy > DlugoscDnia)
        {
            float u = (sekundy - DlugoscDnia) / DlugoscNocy;
            kat += (2f * Mathf.PI - luk * Cykl / DlugoscDnia) * u * u * (3f - 2f * u);
        }
        Vector3 zachod = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        Vector3 poludnie = Vector3.Cross(zachod, Vector3.up) * Mathf.Cos(h) + Vector3.up * Mathf.Sin(h);
        return poludnie * Mathf.Sin(kat) - zachod * Mathf.Cos(kat);
    }

    void Start() { ruszyl = true; Uruchom(); }
    void OnEnable() { if (ruszyl) Uruchom(); }
    void Uruchom()
    {
        if (dziala) return;
        swiatlo = RenderSettings.sun;
        if (!swiatlo || swiatlo.type != LightType.Directional)
        {
            Debug.LogWarning("MM127 – brak kierunkowego światła regionu.", this);
            return;
        }
        obrot = swiatlo.transform.rotation;
        barwa = swiatlo.color;
        moc = swiatlo.intensity;
        cien = swiatlo.shadowStrength;
        niebo = RenderSettings.ambientSkyColor;
        horyzont = RenderSettings.ambientEquatorColor;
        grunt = RenderSettings.ambientGroundColor;
        mgla = RenderSettings.fogColor;
        czas = Mathf.Repeat(PlayerPrefs.GetFloat(Klucz, 0f), Cykl);
        var m = RenderSettings.skybox;
        promien = m && m.HasProperty("_SloRozmiar") ? m.GetFloat("_SloRozmiar") : 1.1f;
        if (m && m.HasProperty(Faza) && m.HasProperty(Ruch))
        {
            float v = Mathf.Min(.05f, m.GetFloat(Ruch));
            dryf = v;
            faza = Obrot(DateTime.UtcNow, v);
            m.SetFloat(Faza, Mathf.Repeat(Obrot(DateTime.UtcNow, v) - Time.timeSinceLevelLoad * v, 360f));
            Shader.SetGlobalVector(Foto, m.GetVector("_SlonceZdjecia"));
        }
        dziala = true;
        zapisZa = 30f;
        Ustaw();
    }

    void Update()
    {
        if (!dziala || !swiatlo || Time.deltaTime <= 0f) return;
        var gracz = BraxChampionsGry.Gracz;
        if (gracz && gracz.Wstrzymany) return;
        czas = (czas + Time.deltaTime) % Cykl;
        faza = (faza + Time.deltaTime * dryf) % 360.0;
        Ustaw();
        zapisZa -= Time.deltaTime;
        if (zapisZa <= 0f) { PlayerPrefs.SetFloat(Klucz, (float)czas); zapisZa = 30f; }
    }

    void Ustaw()
    {
        float t = (float)czas;
        Dzien = t < DlugoscDnia;
        GlosnoscDJ = Dzien ? Gladko(0f, 5f, Mathf.Min(t, DlugoscDnia - t)) : 0f;
        var kierunek = Kierunek(t, promien);
        float stopnie = Mathf.Asin(Mathf.Clamp(kierunek.y, -1f, 1f)) * Mathf.Rad2Deg;
        float brzeg = -promien * 1.35f;
        float noc = Dzien ? 0f : 1f - Gladko(brzeg - 5f, brzeg, stopnie);
        float zloty = (1f - Gladko(1f, 17f, stopnie)) * (1f - noc);
        float blask = Dzien ? Gladko(brzeg, 13f, stopnie) : 0f;
        float otoczenie = Mathf.Lerp(.44f + .56f * Gladko(0f, 17f, stopnie), .095f, noc);
        // Wyłącznie istniejąca lampa. Promienie biegną przeciwnie do kierunku patrzenia na tarczę.
        swiatlo.transform.rotation = Quaternion.LookRotation(-kierunek, Vector3.up);
        swiatlo.color = Color.Lerp(barwa, new Color(1f,.63f,.36f), zloty);
        swiatlo.intensity = moc * blask;
        swiatlo.shadowStrength = cien * Gladko(0f, 5f, stopnie);
        Color odcien = Color.Lerp(Color.white, new Color(.68f,.80f,1f), noc);
        odcien *= Mathf.Sqrt(otoczenie);
        odcien.a = 1;
        RenderSettings.ambientSkyColor = niebo * odcien;
        RenderSettings.ambientEquatorColor = horyzont * odcien;
        RenderSettings.ambientGroundColor = grunt * odcien;
        RenderSettings.fogColor = Color.Lerp(Color.Lerp(mgla, new Color(.82f,.49f,.33f), zloty),
                                             new Color(.095f,.13f,.205f), noc);
        BraxChampionsLatarnie.Ciemnosc = Dzien ? 0f : 1f;
        Shader.SetGlobalVector(Slonce, new Vector4(kierunek.x,kierunek.y,kierunek.z,1f));
        Shader.SetGlobalVector(Doba, new Vector4(blask,otoczenie,zloty,noc));
        Shader.SetGlobalFloat(Chmury, (float)faza);
    }
    void Zapisz() { if (dziala) { PlayerPrefs.SetFloat(Klucz, (float)czas); PlayerPrefs.Save(); } }
    void OnApplicationPause(bool pauza) { if (pauza) Zapisz(); }
    void OnApplicationQuit() => Zapisz();
    void OnDisable()
    {
        if (!dziala) return;
        Zapisz();
        dziala = false;
        if (swiatlo && RenderSettings.sun == swiatlo)
        {
            swiatlo.transform.rotation = obrot;
            swiatlo.color = barwa;
            swiatlo.intensity = moc;
            swiatlo.shadowStrength = cien;
            RenderSettings.ambientSkyColor = niebo;
            RenderSettings.ambientEquatorColor = horyzont;
            RenderSettings.ambientGroundColor = grunt;
            RenderSettings.fogColor = mgla;
        }
        Shader.SetGlobalVector(Slonce, Vector4.zero);
        Shader.SetGlobalVector(Doba, Vector4.zero);
        Shader.SetGlobalVector(Foto, Vector4.zero);
        Shader.SetGlobalFloat(Chmury, 0f);
        BraxChampionsLatarnie.Ciemnosc = -1f;
        Dzien = true;
        GlosnoscDJ = 1f;
    }
}
