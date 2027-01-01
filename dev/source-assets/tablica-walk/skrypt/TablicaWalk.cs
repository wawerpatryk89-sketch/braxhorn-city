using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Miejska tablica z obracanymi klapkami: najblizsza walka, trwajaca walka i wynik.
/// Dodaj do obiektu nadrzednego, pod ktorym leza modele TABLICA_LOD0, TABLICA_LOD1 i TABLICA_LOD2.
/// Skrypt sam chowa klapki z modelu i rysuje w ich miejscu ruchome, z tym samym materialem.
///
/// Gdy walka jest ustalona:  PokazZapowiedz("Patryk Wawer", "Wiktor Żelazny", 20f, "Arena A1");
/// Gdy sie zaczyna:          PokazTrwa();
/// Gdy sie konczy:           PokazWynik(TablicaWalk.Rog.Czerwony, "KO", 3);
/// Co klatke:                UstawCzasGry(godzina), np. 13.5f dla 13:30 (zegar i swiatlo).
/// Po wczytaniu gry podaj odRazu: true, zeby klapki nie obracaly sie od nowa.
/// </summary>
[DisallowMultipleComponent]
public class TablicaWalk : MonoBehaviour
{
    public enum Rog { Remis = 0, Czerwony = 1, Niebieski = 2 }

    [Header("Klapki")]
    [Tooltip("Ile znakow na sekunde przerzuca jedno okienko.")]
    [Range(4f, 40f)] public float tempo = 18f;
    [Tooltip("Dalej niz tyle metrow od kamery tekst zmienia sie od razu, bez obracania.")]
    public float zasiegAnimacji = 250f;
    [Tooltip("Tyle sekund wynik zostaje na tablicy, zanim pokaze sie zapowiedz nastepnej walki.")]
    public float wynikMinSekund = 300f;
    [Tooltip("Zostaw puste. Skrypt bierze material klapek z modelu.")]
    public Material materialKlapek;
    [Tooltip("Zaznacz tylko wtedy, gdy znaki na klapkach sa z innego rzedu niz powinny (importer inny niz glTFast).")]
    public bool teksturaOdGory = false;

    [Header("Dzwiek")]
    public AudioSource zrodlo;
    public AudioClip terkotPetla;
    public AudioClip ostatniaKlapka;
    [Range(0f, 1f)] public float glosnosc = 1f;

    [Header("Swiatlo")]
    public bool sterujSwiatlem = true;
    [Range(0f, 24f)] public float zmierzch = 19f;
    [Range(0f, 24f)] public float swit = 6f;
    public float jasnoscDzien = 0.05f;
    public float jasnoscNoc = 1f;

    [Header("Import")]
    [Tooltip("-1 dla importera glTFast. Zmien na 1, jesli wskazowki zegara chodza w zla strone.")]
    public float znakObrotu = -1f;

    [Tooltip("Wywolane, gdy stanie ostatnia klapka.")]
    public UnityEvent poZmianie = new UnityEvent();

    public const int Kolumn = 18, Wierszy = 4;
    /// <summary>Znaki specjalne do uzycia w UstawWiersz.</summary>
    public const char RekawicaCzerwona = '\uE000', RekawicaNiebieska = '\uE001', Gwiazda = '\uE002',
        PoleCzerwone = '\uE003', PoleNiebieskie = '\uE004', PoleZlote = '\uE005',
        StrzalkaPrawo = '\uE006', StrzalkaLewo = '\uE007', StrzalkaGora = '\uE008';

    // Kolejnosc znakow na bebnie. Musi zgadzac sie z tekstura Klapki_BaseColor.
    const string Znaki = " AĄBCĆDEĘFGHIJKLŁMNŃOÓPQRSŚTUVWXYZŹŻ0123456789.,:-/'!?&+()\"%#\uE000\uE001\uE002\uE003\uE004\uE005\uE006\uE007\uE008";
    const int NaBebnie = 70, Zlote = 80, KolumnAtlasu = 16;
    const float Atlas = 4096f, SzerZnaku = 256f, WysZnaku = 393f, Margines = 2f;
    const float UdzialSzer = 0.56f / 0.635f, UdzialWys = 0.86f / 1.02f, Grubosc = 0.012f, Szczelina = 0.004f;
    const int Okienek = Kolumn * Wierszy, WOkienku = 28;

    struct Okienko { public int z, na, krokow, biezacy; public float czas, predkosc; public bool rusza; }
    class Strona
    {
        public Mesh siatka; public Renderer rysuje; public Vector3 lg, prawo, gora, nos; public float px, pz;
        public readonly Vector3[] v = new Vector3[Okienek * WOkienku], n = new Vector3[Okienek * WOkienku];
        public readonly Vector2[] uv = new Vector2[Okienek * WOkienku];
    }
    struct Os { public Transform t; public Quaternion baza; }

    readonly Okienko[] okienka = new Okienko[Okienek];
    readonly List<Strona> strony = new List<Strona>();
    readonly List<Os> godzinowe = new List<Os>(), minutowe = new List<Os>();
    readonly List<Renderer> swiecace = new List<Renderer>();
    readonly string[] nazwiska = { "", "" };
    string miejsce = "", kiedy = "";
    System.Action czeka;
    float wynikOd = -1f, ostatniaJasnosc = -1f, sciszanie;
    MaterialPropertyBlock blok;
    bool gotowa, rusza;
    uint los = 2463534242u;

    /// <summary>Prawda, dopoki obraca sie chocby jedna klapka.</summary>
    public bool Obraca { get { return rusza; } }

    // ------------------------------------------------------------------ wywolania z gry

    /// <summary>Zapowiedz najblizszej walki. Jesli wisi swiezy wynik, zapowiedz poczeka na swoja kolej.</summary>
    public void PokazZapowiedz(string czerwony, string niebieski, float godzina, string gdzie = "ARENA A1", bool odRazu = false)
    {
        Przygotuj();
        if (!odRazu && wynikOd >= 0f) { czeka = () => Zapowiedz(czerwony, niebieski, godzina, gdzie, false); return; }
        Zapowiedz(czerwony, niebieski, godzina, gdzie, odRazu);
    }

    /// <summary>Walka z zapowiedzi wlasnie sie zaczela.</summary>
    public void PokazTrwa(bool odRazu = false)
    {
        Przygotuj(); DokonczCzekajaca();
        Wiersz(0, "TRWA WALKA", false, odRazu);
        Wiersz(1, RekawicaCzerwona + " " + nazwiska[0], false, odRazu);
        Wiersz(2, RekawicaNiebieska + " " + nazwiska[1], false, odRazu);
        Wiersz(3, Rozsun(miejsce, kiedy), false, odRazu);
    }

    /// <summary>Wynik walki z zapowiedzi. sposob: "KO", "TKO", "PUNKTY", "PODDANIE". runda 0 = bez numeru rundy.</summary>
    public void PokazWynik(Rog zwyciezca, string sposob, int runda = 0, bool odRazu = false)
    {
        Przygotuj(); DokonczCzekajaca();
        bool a = zwyciezca == Rog.Czerwony, b = zwyciezca == Rog.Niebieski;
        Wiersz(0, zwyciezca == Rog.Remis ? "REMIS" : "WYNIK WALKI", true, odRazu);
        Wiersz(1, (a ? Gwiazda : RekawicaCzerwona) + " " + nazwiska[0], a, odRazu);
        Wiersz(2, (b ? Gwiazda : RekawicaNiebieska) + " " + nazwiska[1], b, odRazu);
        Wiersz(3, Rozsun(sposob, runda > 0 ? "RUNDA " + runda : ""), false, odRazu);
        wynikOd = 0f;
    }

    /// <summary>Walka z zapowiedzi sie nie odbedzie.</summary>
    public void PokazOdwolanie(bool odRazu = false)
    {
        Przygotuj(); DokonczCzekajaca();
        Wiersz(0, "WALKA ODWOŁANA", false, odRazu);
    }

    /// <summary>Dowolny tekst w wierszu 0-3, do 18 znakow.</summary>
    public void UstawWiersz(int wiersz, string tekst, bool zloty = false, bool odRazu = false)
    {
        Przygotuj();
        if (wiersz >= 0 && wiersz < Wierszy) Wiersz(wiersz, Oczysc(tekst), zloty, odRazu);
    }

    /// <summary>Puste klapki.</summary>
    public void Wyczysc(bool odRazu = false)
    {
        Przygotuj(); czeka = null; wynikOd = -1f;
        for (int w = 0; w < Wierszy; w++) Wiersz(w, "", false, odRazu);
    }

    /// <summary>Podawaj co klatke czas gry w godzinach (0-24). Ustawia zegar i swiatlo.</summary>
    public void UstawCzasGry(float godzina)
    {
        Przygotuj();
        godzina = Mathf.Repeat(godzina, 24f);
        Ustaw(godzinowe, -30f * Mathf.Repeat(godzina, 12f));
        Ustaw(minutowe, -360f * Mathf.Repeat(godzina, 1f));
        if (sterujSwiatlem) UstawSwiatlo(Mathf.Lerp(jasnoscDzien, jasnoscNoc, Noc(godzina, zmierzch, swit)));
    }

    [ContextMenu("Proba: zapowiedz")]
    void ProbaZapowiedzi() { PokazZapowiedz("Patryk Wawer", "Wiktor Żelazny", 20f); }
    [ContextMenu("Proba: wynik")]
    void ProbaWyniku() { PokazWynik(Rog.Czerwony, "KO", 3); }

    // ------------------------------------------------------------------ tresc

    void Zapowiedz(string czerwony, string niebieski, float godzina, string gdzie, bool odRazu)
    {
        czeka = null; wynikOd = -1f;
        nazwiska[0] = Skroc(Oczysc(czerwony), Kolumn - 2);
        nazwiska[1] = Skroc(Oczysc(niebieski), Kolumn - 2);
        miejsce = gdzie; kiedy = Godzina(godzina);
        Wiersz(0, "NAJBLIŻSZA WALKA", false, odRazu);
        Wiersz(1, RekawicaCzerwona + " " + nazwiska[0], false, odRazu);
        Wiersz(2, RekawicaNiebieska + " " + nazwiska[1], false, odRazu);
        Wiersz(3, Rozsun(miejsce, kiedy), false, odRazu);
    }

    void DokonczCzekajaca() { System.Action a = czeka; czeka = null; wynikOd = -1f; if (a != null) a(); }

    public static string Godzina(float g)
    {
        int minut = Mathf.FloorToInt(Mathf.Repeat(g, 24f) * 60f + 0.5f) % 1440;
        return (minut / 60).ToString("00") + ":" + (minut % 60).ToString("00");
    }

    /// <summary>Wielkie litery; znaki, ktorych nie ma na klapkach, zamienia na najblizsze.</summary>
    public static string Oczysc(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        StringBuilder b = new StringBuilder(s.Length);
        foreach (char c0 in s.Trim().Normalize(NormalizationForm.FormC).ToUpperInvariant())
        {
            char c = c0;
            if (Znaki.IndexOf(c) < 0)
            {
                string d = c.ToString().Normalize(NormalizationForm.FormD);
                if (Znaki.IndexOf(d[0]) >= 0) c = d[0];
                else if (c == 'Ø') c = 'O';
                else if (c == 'Đ') c = 'D';
                else if (c == 'ß') c = 'S';
                else if (c == '–' || c == '—') c = '-';
                else if (c == '’' || c == '‘') c = '\'';
                else if (c == '„' || c == '”' || c == '“') c = '"';
                else c = ' ';
            }
            b.Append(c);
        }
        return b.ToString();
    }

    /// <summary>Za dlugie imie skraca do inicjalu: WLADYSLAW JEDRZEJEWSKI -> W. JEDRZEJEWSKI.</summary>
    public static string Skroc(string s, int ile)
    {
        if (s.Length <= ile) return s;
        int i = s.IndexOf(' ');
        if (i > 0) s = s[0] + ". " + s.Substring(i + 1).Trim();
        int m = s.LastIndexOf('-');
        if (s.Length > ile && m > 0 && m <= ile) s = s.Substring(0, m);      // drugi czlon nazwiska odpada
        return s.Length <= ile ? s : s.Substring(0, ile - 1) + ".";
    }

    /// <summary>Lewy tekst od lewej, prawy od prawej. Prawy ma pierwszenstwo.</summary>
    public static string Rozsun(string lewy, string prawy)
    {
        lewy = Oczysc(lewy); prawy = Oczysc(prawy);
        if (prawy.Length > Kolumn) prawy = prawy.Substring(0, Kolumn);
        int miejsca = Kolumn - prawy.Length - (prawy.Length > 0 ? 1 : 0);
        if (lewy.Length > miejsca) lewy = miejsca > 1 ? lewy.Substring(0, miejsca - 1) + "." : "";
        return lewy + new string(' ', Kolumn - lewy.Length - prawy.Length) + prawy;
    }

    void Wiersz(int w, string tekst, bool zloty, bool odRazu)
    {
        if (!odRazu && zasiegAnimacji > 0f)
        {
            Camera k = Camera.main;
            if (k != null && (k.transform.position - transform.position).sqrMagnitude > zasiegAnimacji * zasiegAnimacji) odRazu = true;
        }
        for (int c = 0; c < Kolumn; c++)
        {
            int znak = c < tekst.Length ? Mathf.Max(0, Znaki.IndexOf(tekst[c])) : 0;
            if (zloty && znak > 0) znak += Zlote;
            int i = w * Kolumn + c;
            int teraz = okienka[i].biezacy;
            if (okienka[i].rusza && okienka[i].na == znak && !odRazu) continue;
            okienka[i].z = teraz; okienka[i].na = znak; okienka[i].krokow = odRazu ? 0 : Krokow(teraz, znak);
            okienka[i].predkosc = 0.94f + 0.12f * Losowa();
            okienka[i].czas = -(0.02f * c + 0.25f * Losowa());
            okienka[i].rusza = okienka[i].krokow > 0;
            if (okienka[i].rusza) rusza = true;
            else { okienka[i].biezacy = znak; Rysuj(i, znak, znak, 0f); }
        }
        Wyslij();
    }

    /// <summary>Beben kreci sie tylko w przod. Ten sam znak w innym kolorze to pelny obrot.</summary>
    static int Krokow(int z, int na)
    {
        if (z == na) return 0;
        int k = ((na % Zlote - z % Zlote) % NaBebnie + NaBebnie) % NaBebnie;
        return k == 0 ? NaBebnie : k;
    }

    int ZnakPo(ref Okienko o, int krok) { return krok <= 0 ? o.z : krok >= o.krokow ? o.na : (o.z % Zlote + krok) % NaBebnie + o.na / Zlote * Zlote; }

    float Losowa() { los ^= los << 13; los ^= los >> 17; los ^= los << 5; return (los & 0xFFFFFF) / 16777216f; }

    // ------------------------------------------------------------------ ruch

    void Awake() { Przygotuj(); }
    void OnDisable() { if (zrodlo != null && zrodlo.isPlaying) zrodlo.Stop(); }
    void OnDestroy() { foreach (Strona s in strony) if (s.siatka != null) Destroy(s.siatka); }

    void Update()
    {
        if (wynikOd >= 0f)
        {
            wynikOd += Time.deltaTime;
            if (wynikOd >= wynikMinSekund) DokonczCzekajaca();
        }
        int ile = 0;
        if (rusza)
        {
            for (int i = 0; i < Okienek; i++)
            {
                if (!okienka[i].rusza) continue;
                okienka[i].czas += Time.deltaTime;
                float s = okienka[i].czas * tempo * okienka[i].predkosc;
                if (s <= 0f) { ile++; continue; }
                int krok = Mathf.FloorToInt(s);
                if (krok >= okienka[i].krokow)
                {
                    okienka[i].rusza = false; okienka[i].biezacy = okienka[i].na;
                    Rysuj(i, okienka[i].na, okienka[i].na, 0f);
                    continue;
                }
                ile++;
                okienka[i].biezacy = ZnakPo(ref okienka[i], krok);
                Rysuj(i, okienka[i].biezacy, ZnakPo(ref okienka[i], krok + 1), s - krok);
            }
            Wyslij();
            if (ile == 0) { rusza = false; poZmianie.Invoke(); }
        }
        Graj(ile);
    }

    void Graj(int ile)
    {
        if (zrodlo == null || terkotPetla == null) return;
        if (ile > 0)
        {
            if (!zrodlo.isPlaying || zrodlo.clip != terkotPetla) { zrodlo.clip = terkotPetla; zrodlo.loop = true; zrodlo.Play(); }
            zrodlo.volume = glosnosc * Mathf.Clamp(Mathf.Sqrt(ile / 40f), 0.2f, 1f);
            sciszanie = 0.08f;
        }
        else if (sciszanie > 0f)
        {
            sciszanie -= Time.deltaTime;
            if (sciszanie > 0f) return;
            zrodlo.Stop(); zrodlo.volume = glosnosc;
            if (ostatniaKlapka != null) zrodlo.PlayOneShot(ostatniaKlapka);
        }
    }

    // ------------------------------------------------------------------ rysowanie klapek

    void Przygotuj()
    {
        if (gotowa) return;
        gotowa = true;
        blok = new MaterialPropertyBlock();
        Dictionary<string, Transform> znaczniki = new Dictionary<string, Transform>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("KL_") && !znaczniki.ContainsKey(t.name)) znaczniki[t.name] = t;
            Os os = new Os { t = t, baza = t.localRotation };
            if (t.name.StartsWith("OS_Godzinowa_")) godzinowe.Add(os);
            else if (t.name.StartsWith("OS_Minutowa_")) minutowe.Add(os);
        }
        Renderer wzor = null;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r.name.StartsWith("Klapki_")) { if (wzor == null || r.name.EndsWith("LOD0") && !wzor.name.EndsWith("LOD0")) wzor = r; r.enabled = false; }
            else swiecace.Add(r);
        }
        if (materialKlapek == null && wzor != null) materialKlapek = wzor.sharedMaterial;
        foreach (string nazwa in new[] { "Przod", "Tyl" })
        {
            Transform lg, pd, nos;
            if (!znaczniki.TryGetValue("KL_" + nazwa + "_LG", out lg) || !znaczniki.TryGetValue("KL_" + nazwa + "_PD", out pd) || !znaczniki.TryGetValue("KL_" + nazwa + "_NOS", out nos))
            {
                Debug.LogError("TablicaWalk: nie znaleziono znacznikow KL_" + nazwa + "_LG, _PD i _NOS pod tym obiektem.", this);
                continue;
            }
            strony.Add(NowaStrona(nazwa, transform.InverseTransformPoint(lg.position), transform.InverseTransformPoint(pd.position), transform.InverseTransformPoint(nos.position), wzor));
        }
        LODGroup grupa = GetComponent<LODGroup>();
        if (grupa != null)
        {
            LOD[] poziomy = grupa.GetLODs();
            for (int i = 0; i < poziomy.Length; i++)
            {
                List<Renderer> lista = new List<Renderer>(poziomy[i].renderers);
                foreach (Strona s in strony) lista.Add(s.rysuje);
                poziomy[i].renderers = lista.ToArray();
            }
            grupa.SetLODs(poziomy);
        }
        for (int i = 0; i < Okienek; i++) Rysuj(i, 0, 0, 0f);
        Wyslij();
    }

    Strona NowaStrona(string nazwa, Vector3 lg, Vector3 pd, Vector3 nos, Renderer wzor)
    {
        Strona s = new Strona();
        Vector3 przekatna = pd - lg;
        s.gora = new Vector3(0f, 1f, 0f);
        float wysokosc = -Vector3.Dot(przekatna, s.gora);
        Vector3 poziomo = przekatna + s.gora * wysokosc;
        s.lg = lg; s.prawo = poziomo.normalized; s.nos = (nos - lg).normalized;
        s.px = poziomo.magnitude / Kolumn; s.pz = wysokosc / Wierszy;

        GameObject g = new GameObject("Klapki_ruchome_" + nazwa);
        g.transform.SetParent(transform, false);
        if (wzor != null) g.layer = wzor.gameObject.layer;
        s.siatka = new Mesh { name = g.name };
        s.siatka.MarkDynamic();
        Vector4[] styczne = new Vector4[s.v.Length];
        for (int i = 0; i < styczne.Length; i++) styczne[i] = new Vector4(s.prawo.x, s.prawo.y, s.prawo.z, -1f);
        int[] tr = new int[Okienek * (WOkienku / 4) * 6];
        for (int q = 0; q < tr.Length / 6; q++)
        {
            int a = q * 4, b = q * 6;
            tr[b] = a; tr[b + 1] = a + 1; tr[b + 2] = a + 2; tr[b + 3] = a; tr[b + 4] = a + 2; tr[b + 5] = a + 3;
        }
        s.siatka.SetVertices(s.v); s.siatka.SetNormals(s.n); s.siatka.SetTangents(styczne); s.siatka.SetUVs(0, s.uv);
        s.siatka.SetTriangles(tr, 0);
        Vector3 srodek = lg + przekatna * 0.5f;
        Bounds pudlo = new Bounds(srodek, Vector3.zero);
        pudlo.Encapsulate(lg + s.nos * s.pz); pudlo.Encapsulate(pd - s.nos * s.pz);
        pudlo.Encapsulate(pd + s.nos * s.pz); pudlo.Encapsulate(lg - s.nos * s.pz);
        s.siatka.bounds = pudlo;
        g.AddComponent<MeshFilter>().sharedMesh = s.siatka;
        MeshRenderer m = g.AddComponent<MeshRenderer>();
        m.sharedMaterial = materialKlapek;
        s.rysuje = m; swiecace.Add(m);
        return s;
    }

    /// <summary>teraz = znak, ktory schodzi; potem = znak, ktory wchodzi; f = 0..1 opadniecia klapki.</summary>
    void Rysuj(int i, int teraz, int potem, float f)
    {
        int w = i / Kolumn, c = i % Kolumn, o = i * WOkienku;
        bool opada = f > 0f && teraz != potem;
        float kat = Mathf.PI * (0.55f * f * f + 0.45f * f), co = Mathf.Cos(kat), si = Mathf.Sin(kat);
        for (int k = 0; k < strony.Count; k++)
        {
            Strona s = strony[k];
            Vector3 os = s.lg + s.prawo * (s.px * (c + 0.5f)) - s.gora * (s.pz * (w + 0.5f));
            Vector3 x = s.prawo * (s.px * UdzialSzer * 0.5f);
            float h = s.pz * UdzialWys * 0.5f;
            Pole(s, o, os + s.gora * h, os + s.gora * Szczelina, x, s.nos); Uv(s, o, potem, true, false);
            Pole(s, o + 4, os - s.gora * Szczelina, os - s.gora * h, x, s.nos); Uv(s, o + 4, teraz, false, false);
            if (!opada) { for (int j = 8; j < WOkienku; j++) { s.v[o + j] = os; s.n[o + j] = s.nos; } continue; }
            Vector3 wzdluz = s.gora * co + s.nos * si, lico = s.nos * co - s.gora * si, pol = lico * (Grubosc * 0.5f);
            Vector3 a = os + s.nos * (Grubosc + 0.002f) + wzdluz * Szczelina, b = a + wzdluz * (h - Szczelina);
            Pole(s, o + 8, b + pol, a + pol, x, lico); Uv(s, o + 8, teraz, true, false);
            Pole(s, o + 12, a - pol, b - pol, x, -lico); Uv(s, o + 12, potem, false, false);
            Pole(s, o + 16, b - pol, b + pol, x, wzdluz);
            Bok(s, o + 20, a + x, b + x, pol, s.prawo); Bok(s, o + 24, b - x, a - x, pol, -s.prawo);
            for (int j = 16; j < WOkienku; j++) s.uv[o + j] = UvCzerni();
        }
    }

    // wierzcholki zgodnie z ruchem wskazowek, patrzac na lico
    static void Pole(Strona s, int o, Vector3 gora, Vector3 dol, Vector3 x, Vector3 n)
    {
        s.v[o] = gora - x; s.v[o + 1] = gora + x; s.v[o + 2] = dol + x; s.v[o + 3] = dol - x;
        s.n[o] = n; s.n[o + 1] = n; s.n[o + 2] = n; s.n[o + 3] = n;
    }

    static void Bok(Strona s, int o, Vector3 a, Vector3 b, Vector3 pol, Vector3 n)
    {
        s.v[o] = a + pol; s.v[o + 1] = b + pol; s.v[o + 2] = b - pol; s.v[o + 3] = a - pol;
        s.n[o] = n; s.n[o + 1] = n; s.n[o + 2] = n; s.n[o + 3] = n;
    }

    void Uv(Strona s, int o, int znak, bool gornaPolowa, bool odwrotnie)
    {
        float x = znak % KolumnAtlasu * SzerZnaku, y = znak / KolumnAtlasu * WysZnaku;
        float u0 = (x + Margines) / Atlas, u1 = (x + SzerZnaku - Margines) / Atlas;
        float g = (gornaPolowa ? y + Margines : y + WysZnaku * 0.5f) / Atlas, d = (gornaPolowa ? y + WysZnaku * 0.5f : y + WysZnaku - Margines) / Atlas;
        if (!teksturaOdGory) { g = 1f - g; d = 1f - d; }
        s.uv[o] = new Vector2(u0, g); s.uv[o + 1] = new Vector2(u1, g); s.uv[o + 2] = new Vector2(u1, d); s.uv[o + 3] = new Vector2(u0, d);
    }

    Vector2 UvCzerni() { float v = WysZnaku * 0.25f / Atlas; return new Vector2(SzerZnaku * 0.5f / Atlas, teksturaOdGory ? v : 1f - v); }

    void Wyslij()
    {
        for (int k = 0; k < strony.Count; k++)
        {
            Strona s = strony[k];
            s.siatka.SetVertices(s.v); s.siatka.SetNormals(s.n); s.siatka.SetUVs(0, s.uv);
        }
    }

    // ------------------------------------------------------------------ zegar i swiatlo

    void Ustaw(List<Os> osie, float kat)
    {
        Quaternion q = Quaternion.Euler(0f, 0f, kat * znakObrotu);
        for (int i = 0; i < osie.Count; i++) osie[i].t.localRotation = osie[i].baza * q;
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
                Color c;
                if (m[k].name.StartsWith("Swiatlo")) c = new Color(1f, 0.72f, 0.38f) * (j * 1.8f + 0.1f);
                else if (m[k].name.StartsWith("Napis")) c = new Color(1f, 0.6f, 0.24f) * (j * 0.45f);
                else if (m[k].name.StartsWith("Klapki")) c = Color.white * (j * 0.85f);
                else if (m[k].name.StartsWith("Tarcza")) c = Color.white * j;
                else continue;
                swiecace[i].GetPropertyBlock(blok, k);
                blok.SetColor("emissiveFactor", c);      // shadery glTFast
                blok.SetColor("_EmissionColor", c);      // URP Lit
                swiecace[i].SetPropertyBlock(blok, k);
            }
        }
    }
}
