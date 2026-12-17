using System;
using UnityEngine;
using P = BraxChampionsPiksele;

// MIASTO MISTRZÓW — TRANSMISJA GALI BRAXHORN (właściciel 5.12: „gale ... w każdym telewizorze mają być oglądane i w kinie o
// odpowiednich godzinach, mechanikę można stworzyć tak samo [jak] losowanie Lotto”). Jeden obraz telewizyjny 640 × 360
// malowany z przebiegu gali (BraxChampionsGala — ten sam na każdym telefonie), co 0,25 s:
//  - 15 min przed galą studio: odliczanie i karta walk z kursami;
//  - na żywo: plansza walki jak w transmisjach MMA — narożnik czerwony i niebieski (imię, ksywka, bilans), runda i zegar
//    rundy, ciosy znaczące na żywo (paski), nokdauny, przerwy, koniec walki z wynikiem; między walkami zapowiedź następnej;
//  - po gali dwie godziny wyników.
// Obraz idzie do: wszystkich telewizorów, które są włączone (BraxWideo.Transmisja — filmy czekają, BraxTelewizor), ekranów
// BRAXHORN BET (zarejestrowanych przez bukmachera) i sali kina z galą (BraxChampionsKino). Poza galą — nic (filmy jak dotąd).
public sealed class BraxChampionsGalaTransmisja : MonoBehaviour
{
    public const int W = 640, H = 360;
    static BraxChampionsGalaTransmisja inst;
    Texture2D tex; Color32[] px; float nast; int stan = -2;
    Renderer[] ekrany = new Renderer[0]; Material[] ekranyBaza = new Material[0]; Material ekranyGala;

    public static BraxChampionsGala.Karta Karta { get; private set; }
    public static int Trwa { get; private set; } = -1;               // -1 none, 0 pre-show, 1 live, 2 results
    public static bool NaAntenie => Trwa >= 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { Inst(); }
    public static BraxChampionsGalaTransmisja Inst()
    {
        if (inst) return inst;
        var g = new GameObject("BRAXHORN GALA | transmisja"); DontDestroyOnLoad(g);
        inst = g.AddComponent<BraxChampionsGalaTransmisja>(); return inst;
    }

    /// <summary>The screens of the BRAXHORN BET: they show the gala while it is on the air (their own picture otherwise).</summary>
    public static void Ekrany(Renderer[] r)
    {
        var t = Inst(); t.Przywroc(); t.ekrany = r ?? new Renderer[0];
        t.ekranyBaza = new Material[t.ekrany.Length]; for (int i = 0; i < t.ekrany.Length; i++) t.ekranyBaza[i] = t.ekrany[i] ? t.ekrany[i].sharedMaterial : null;
        t.ekranyGala = null; t.stan = -2;
    }
    void Przywroc() { for (int i = 0; i < ekrany.Length && i < ekranyBaza.Length; i++) if (ekrany[i] && ekranyBaza[i]) ekrany[i].sharedMaterial = ekranyBaza[i]; }

    bool kameraTV;
    void Update()
    {
        if (Time.unscaledTime < nast) return;
        nast = Time.unscaledTime + .25f;
        var now = DateTime.Now;
        Karta = BraxChampionsGala.Biezaca(now, out int trwa); Trwa = trwa;
        // Obraz z walki ma pierwszeństwo przed planszą, bez ponownego losowania gali.
        var obrazTV = BraxArenaTV.Obraz;
        if (obrazTV)
        {
            if (!kameraTV || BraxWideo.Transmisja != obrazTV)
            {
                BraxWideo.Transmisja = obrazTV;
                BraxWideo.TransmisjaTytul = "BRAXHORN • ARENA " + BraxArenaTV.Numer + " NA ŻYWO";
            }
            kameraTV = true;
            if (trwa == 1)
            {
                if (!ekranyGala) foreach (var m in ekranyBaza) if (m) { ekranyGala = new Material(m); break; }
                if (ekranyGala && ekranyGala.mainTexture != obrazTV)
                {
                    ekranyGala.mainTexture = obrazTV;
                    if (ekranyGala.HasProperty("_EmissionMap")) ekranyGala.SetTexture("_EmissionMap", obrazTV);
                }
                if (ekranyGala) foreach (var e in ekrany) if (e && e.sharedMaterial != ekranyGala) e.sharedMaterial = ekranyGala;
            }
            else Przywroc();
            return;
        }
        if (kameraTV)
        {
            kameraTV = false;
            stan = -2;
            Przywroc();
            if (ekranyGala) Destroy(ekranyGala);
            ekranyGala = null;
        }
        if (trwa != stan)
        {
            stan = trwa;
            if (trwa < 0) { BraxWideo.Transmisja = null; BraxWideo.TransmisjaTytul = ""; Przywroc(); Debug.Log("BRAXHORN_GALA poza anteną · następna " + Karta.start.ToString("dd.MM HH:mm")); return; }
            Debug.Log("BRAXHORN_GALA " + (trwa == 0 ? "studio przed galą" : trwa == 1 ? "NA ŻYWO" : "wyniki") + " · gala " + Karta.start.ToString("dd.MM.yyyy HH:mm"));
        }
        if (trwa < 0) return;
        if (!tex)
        {
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "BRAXHORN GALA transmisja", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            px = new Color32[W * H];
        }
        Maluj(now, trwa);
        tex.SetPixels32(px); tex.Apply(false);
        BraxWideo.Transmisja = tex; BraxWideo.TransmisjaTytul = "GALA BRAXHORN NA ŻYWO";
        if (ekrany.Length > 0)
        {
            if (!ekranyGala) foreach (var m in ekranyBaza) if (m) { ekranyGala = new Material(m) { name = "BET ekran: gala BRAXHORN" }; ekranyGala.mainTexture = tex; if (ekranyGala.HasProperty("_EmissionMap")) ekranyGala.SetTexture("_EmissionMap", tex); break; }
            if (ekranyGala) foreach (var r in ekrany) if (r && r.sharedMaterial != ekranyGala) r.sharedMaterial = ekranyGala;
        }
    }

    void OnDestroy() { if (inst == this) { BraxWideo.Transmisja = null; inst = null; } if (tex) Destroy(tex); }

    // ---------------- the picture (y from the top) ----------------
    static readonly Color32 Tlo = new Color32(8, 9, 14, 255), Pasek = new Color32(150, 12, 22, 255), Zloto = new Color32(242, 196, 84, 255),
        Bialy = P.Bialy, Szary = new Color32(150, 156, 170, 255), Czerwony = new Color32(214, 36, 44, 255), Niebieski = new Color32(40, 98, 220, 255),
        Ciemny = new Color32(22, 24, 34, 255), Zielony = P.Zielony;
    void T(string s, int x, int yTop, int skala, Color32 c) => P.Tekst(px, W, H, s, x, H - yTop - 7 * skala, skala, c);
    void S(string s, int cx, int yTop, int skala, Color32 c) => P.Srodek(px, W, H, s, cx, H - yTop - 7 * skala, skala, c);
    void R(int x0, int yTop, int x1, int yBottom, Color32 c) => P.Prost(px, W, H, x0, H - yBottom, x1, H - yTop, c);
    static string Krotko(string s, int n) => s.Length <= n ? s : s.Substring(0, n);

    void Maluj(DateTime now, int trwa)
    {
        var k = Karta; P.Wypelnij(px, Tlo);
        // the top bar: the show's name, LIVE with a blinking dot, the clock
        R(0, 0, W, 30, Pasek); T("BRAXHORN GALA", 10, 8, 2, Bialy);
        if (trwa == 1) { if ((int)(Time.unscaledTime * 2f) % 2 == 0) R(300, 11, 310, 21, Bialy); T("NA ŻYWO", 316, 8, 2, Bialy); }
        else T(trwa == 0 ? "ZA CHWILĘ" : "WYNIKI", 300, 8, 2, Bialy);
        T(now.ToString("HH:mm"), W - 70, 8, 2, Bialy);
        R(0, 30, W, 33, Zloto);
        float t = (float)(now - k.start).TotalSeconds;
        if (trwa == 0)
        {
            int zostalo = Mathf.Max(0, Mathf.CeilToInt(-t));
            S("START " + k.start.ToString("HH:mm") + " · ZA " + (zostalo / 60) + ":" + (zostalo % 60).ToString("00"), W / 2, 44, 2, Zloto);
            Karta5(k, 76, false); return;
        }
        if (trwa == 2) { S("WYNIKI GALI " + k.start.ToString("dd.MM"), W / 2, 44, 2, Zloto); Karta5(k, 76, true); return; }
        BraxChampionsGala.Chwila(k, t, out int nr, out int runda, out float wR, out bool przerwa);
        if (nr >= BraxChampionsGala.Walk) { S("KONIEC GALI · DZIĘKUJEMY", W / 2, 44, 2, Zloto); Karta5(k, 76, true); return; }
        var w = k.walki[Mathf.Max(0, nr)];
        // the fight's frame: the red corner left, the blue right
        string nag = (w.Wieczoru ? "WALKA WIECZORU" : "WALKA " + (w.nr + 1) + "/" + BraxChampionsGala.Walk) + " · KAT. " + BraxChampionsGala.Kategorie[w.kategoria] + " · " + w.rundy + " RUND";
        S(nag, W / 2, 42, 1, Szary);
        Narozniki(w);
        float poKoncu = t - w.koniec;
        if (przerwa && runda == 0)
        {
            // before the fight: the walk-out and the odds
            S("ZA CHWILĘ: " + w.a.Krotko + " VS " + w.b.Krotko, W / 2, 170, 2, Zloto);
            S("KURSY  " + w.a.Krotko + " " + BraxChampionsGala.Kurs(w, 0).ToString("0.00") + "  ·  " + w.b.Krotko + " " + BraxChampionsGala.Kurs(w, 1).ToString("0.00"), W / 2, 200, 1, Bialy);
            if (nr > 0) S("POPRZEDNIA: " + BraxChampionsGala.OpisWyniku(k.walki[nr - 1]), W / 2, 230, 1, Szary);
            return;
        }
        if (poKoncu >= 0f)
        {
            S("KONIEC WALKI!", W / 2, 160, 3, Zloto);
            S(Krotko(BraxChampionsGala.OpisWyniku(w), 52), W / 2, 196, 1, Bialy);
            Statystyki(w, w.wynik.runda, Runda(w, w.wynik.runda));
            return;
        }
        // the round and its clock
        S(przerwa ? "PRZERWA PO RUNDZIE " + runda : "RUNDA " + runda + "/" + w.rundy, W / 2, 150, 2, przerwa ? Szary : Bialy);
        if (!przerwa) S(BraxChampionsGala.Zegar(wR), W / 2, 174, 3, Zloto);
        Statystyki(w, runda, przerwa ? BraxChampionsGala.Runda : wR);
        // a knockdown in this round (its half way, or just before the finish)
        var x = w.wynik; int ri = runda - 1;
        if (!przerwa && ri >= 0 && ri < x.nokdauny.Length)
            for (int s = 0; s < 2; s++)
            {
                if (x.nokdauny[ri][s] <= 0) continue;
                float kiedy = ri == x.runda - 1 && x.metoda == 0 ? x.czas * .7f : BraxChampionsGala.Runda * .55f;
                if (wR > kiedy && wR < kiedy + 6f) { R(180, 270, 460, 300, Czerwony); S("NOKDAUN! " + (s == 0 ? w.a.Krotko : w.b.Krotko), W / 2, 278, 2, Bialy); }
            }
    }

    static float Runda(BraxChampionsGala.Walka w, int r) => r == w.wynik.runda ? w.wynik.czas : BraxChampionsGala.Runda;

    void Narozniki(BraxChampionsGala.Walka w)
    {
        R(10, 58, 300, 136, Ciemny); R(10, 58, 16, 136, Czerwony);
        R(340, 58, 630, 136, Ciemny); R(624, 58, 630, 136, Niebieski);
        T(Krotko(w.a.imie, 22), 26, 66, 1, Szary); T(Krotko(w.a.nazwisko, 14), 26, 80, 2, Bialy); T(w.a.ksywka, 26, 104, 1, Zloto);
        T(w.a.Bilans + " · " + BraxChampionsGala.Style[w.a.styl], 26, 120, 1, Szary);
        T(Krotko(w.b.imie, 22), 352, 66, 1, Szary); T(Krotko(w.b.nazwisko, 14), 352, 80, 2, Bialy); T(w.b.ksywka, 352, 104, 1, Zloto);
        T(w.b.Bilans + " · " + BraxChampionsGala.Style[w.b.styl], 352, 120, 1, Szary);
        S("VS", W / 2, 88, 2, Zloto);
    }

    // significant strikes so far: the finished rounds and this one's share
    void Statystyki(BraxChampionsGala.Walka w, int runda, float wR)
    {
        var x = w.wynik; int a = 0, b = 0;
        for (int i = 0; i < runda && i < x.ciosy.Length; i++)
        {
            float czesc = i == runda - 1 ? Mathf.Clamp01(wR / Mathf.Max(1f, Runda(w, i + 1))) : 1f;
            a += Mathf.RoundToInt(x.ciosy[i][0] * czesc); b += Mathf.RoundToInt(x.ciosy[i][1] * czesc);
        }
        S("CIOSY ZNACZĄCE", W / 2, 214, 1, Szary);
        int suma = Mathf.Max(1, a + b), srodek = W / 2, dl = 240;
        R(srodek - dl, 228, srodek + dl, 244, Ciemny);
        R(srodek - Mathf.RoundToInt(dl * (float)a / suma), 228, srodek, 244, Czerwony);
        R(srodek, 228, srodek + Mathf.RoundToInt(dl * (float)b / suma), 244, Niebieski);
        T(a.ToString(), srodek - dl - 40, 230, 1, Bialy); T(b.ToString(), srodek + dl + 10, 230, 1, Bialy);
    }

    // the card: five rows, with the odds or the results
    void Karta5(BraxChampionsGala.Karta k, int y0, bool wyniki)
    {
        for (int i = BraxChampionsGala.Walk - 1, row = 0; i >= 0; i--, row++)
        {
            var w = k.walki[i]; int y = y0 + row * 54;
            R(14, y, W - 14, y + 48, i == BraxChampionsGala.Walk - 1 ? new Color32(40, 18, 22, 255) : Ciemny);
            T(w.Wieczoru ? "WALKA WIECZORU" : "WALKA " + (w.nr + 1), 24, y + 6, 1, Zloto);
            T(BraxChampionsGala.Kategorie[w.kategoria], 200, y + 6, 1, Szary);
            T(Krotko(w.a.Krotko + " (" + w.a.Bilans + ") VS " + w.b.Krotko + " (" + w.b.Bilans + ")", 50), 24, y + 20, 1, Bialy);
            if (wyniki) T(Krotko(BraxChampionsGala.OpisWyniku(w), 50), 24, y + 34, 1, Zielony);
            else T("KURSY " + BraxChampionsGala.Kurs(w, 0).ToString("0.00") + " / " + BraxChampionsGala.Kurs(w, 1).ToString("0.00") + " · ZAKŁADY: BRAXHORN BET", 24, y + 34, 1, Szary);
        }
    }
}
