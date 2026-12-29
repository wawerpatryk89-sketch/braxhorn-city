using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// BRAXHORN — PORTFEL GRACZA (właściciel 5.12: „zrób od razu portfel playera, daj dużo pieniędzy na testy i za wszystko trzeba
// płacić, tak samo wynajęcie kładów, kupno samochodów, kasyna, atrakcje w E1 też ... wynajęcie pokoju w hotelu płatne,
// wszystko dosłownie jak w normalnym życiu”; „zrób wszystko tak jak powinno być, jak to robią duże gry”).
// Jak w dużych grach (GTA: gotówka gracza w rogu ekranu, każda usługa ma cenę, bez pieniędzy nie kupisz):
//  - jedna kwota w złotych dla całej gry, zapisana w telefonie (PlayerPrefs jako tekst — kwoty ponad 2 147 483 647 zł);
//  - pierwsze uruchomienie: NaTesty = 50 000 000 zł (właściciel: „daj dużo pieniędzy na testy”); później to zwykła kwota;
//  - Zaplac(kwota, za co): tylko gdy starcza — inaczej BRAK ŚRODKÓW na ekranie i nic się nie dzieje;
//  - Wplac(kwota, skąd): wygrane (Lotto, zakłady), wypłata żetonów w kasie kasyna, zwroty;
//  - wyciąg: 40 ostatnich operacji (data, kwota, opis), log BRAXHORN_PORTFEL przy każdej;
//  - na ekranie: BraxPortfelHud (kwota obok MENU, przy zmianie +/− na zielono / czerwono).
// Żetony kasyna są osobno (BraxChampionsKasyno: kupowane za gotówkę przy stole / automacie i w kasie, wypłacane w kasie).
public static class BraxPortfel
{
    public const long NaTesty = 50000000L;
    public const int Wpisow = 40;
    const string Klucz = "braxhorn_portfel_zl", KluczWyciag = "braxhorn_portfel_wyciag";
    static long stan = -1;

    public static long Stan { get { if (stan < 0) stan = Czytaj(); return stan; } }
    public static long OstatniaZmiana { get; private set; }
    public static float ZmianaOd { get; private set; } = -100f;
    public static string Brak { get; private set; } = "";
    public static float BrakOd { get; private set; } = -100f;
    public static event Action<long, string> Zmiana;

    static long Czytaj()
    {
        string s = PlayerPrefs.GetString(Klucz, "");
        if (s.Length == 0) { PlayerPrefs.SetString(Klucz, NaTesty.ToString(CultureInfo.InvariantCulture)); PlayerPrefs.Save(); return NaTesty; }
        return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long v) && v >= 0 ? v : 0L;
    }

    // Testy Miasta Mistrzów. Nie zmieniamy wspólnego salda ani historii.
    // Dotyczy też zwrotów i wypłat z darmowych żetonów lub kuponów.
#if UNITY_5_3_OR_NEWER
    static readonly bool TestBezOplat = true;
#endif
    public static bool Zamrozone
    {
        get
        {
#if UNITY_5_3_OR_NEWER
            if (!TestBezOplat) return false;
            var scena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            return (scena.IsValid() && scena.name.StartsWith("Mistrzowie_", StringComparison.Ordinal))
                || UnityEngine.SceneManagement.SceneManager.GetSceneByName("Mistrzowie_Explore").isLoaded;
#else
            return false;
#endif
        }
    }

    public static bool Stac(long kwota) => Zamrozone || kwota <= Stan;

    /// <summary>Pays kwota zł for zaCo; false (and BRAK ŚRODKÓW on the screen) when the wallet has less.</summary>
    public static bool Zaplac(long kwota, string zaCo)
    {
        if (kwota <= 0) return true;
        if (Zamrozone) { PlayerPrefs.Save(); return true; }
        if (Stan < kwota)
        {
            Brak = "BRAK ŚRODKÓW · " + zaCo + " · " + Kwota(kwota) + " (MASZ " + Kwota(Stan) + ")"; BrakOd = Time.unscaledTime;
            Debug.Log("BRAXHORN_PORTFEL brak środków: " + zaCo + " " + kwota + " zł, stan " + Stan);
            return false;
        }
        Zapisz(Stan - kwota, -kwota, zaCo);
        return true;
    }

    public static void Wplac(long kwota, string skad)
    {
        if (kwota <= 0) return;
        if (Zamrozone) { PlayerPrefs.Save(); return; }
        Zapisz(Stan > long.MaxValue - kwota ? long.MaxValue : Stan + kwota, kwota, skad);
    }

    static void Zapisz(long nowy, long zmiana, string opis)
    {
        stan = Math.Max(0L, nowy);
        PlayerPrefs.SetString(Klucz, stan.ToString(CultureInfo.InvariantCulture));
        var wpisy = new List<string>();
        string stare = PlayerPrefs.GetString(KluczWyciag, "");
        wpisy.Add(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "|" + zmiana.ToString(CultureInfo.InvariantCulture) + "|" +
                  (opis ?? "").Replace('\n', ' ').Replace('|', '/'));
        if (stare.Length > 0) foreach (var w in stare.Split('\n')) { if (wpisy.Count >= Wpisow) break; if (w.Length > 0) wpisy.Add(w); }
        PlayerPrefs.SetString(KluczWyciag, string.Join("\n", wpisy));
        PlayerPrefs.Save();
        OstatniaZmiana = zmiana; ZmianaOd = Time.unscaledTime;
        Debug.Log("BRAXHORN_PORTFEL " + (zmiana >= 0 ? "+" : "") + zmiana + " zł · " + opis + " · stan " + stan + " zł");
        try { Zmiana?.Invoke(zmiana, opis); } catch (Exception e) { Debug.LogException(e); }
    }

    /// <summary>The statement: the newest first (when, amount, what).</summary>
    public static List<(string kiedy, long kwota, string opis)> Wyciag()
    {
        var l = new List<(string, long, string)>();
        foreach (var w in PlayerPrefs.GetString(KluczWyciag, "").Split('\n'))
        {
            var p = w.Split('|'); if (p.Length < 3) continue;
            long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long k);
            l.Add((p[0], k, p[2]));
        }
        return l;
    }

    /// <summary>"12 345 678 zł".</summary>
    public static string Kwota(long v)
    {
        string s = Math.Abs(v).ToString(CultureInfo.InvariantCulture);
        var o = new System.Text.StringBuilder(v < 0 ? "−" : "");
        for (int i = 0; i < s.Length; i++) { if (i > 0 && (s.Length - i) % 3 == 0) o.Append(' '); o.Append(s[i]); }
        return o.Append(" zł").ToString();
    }
}

// The wallet on the screen: a dark pill with the amount left of the MENU button (BraxTouchControls draws the HUD and calls this);
// a change floats under it for 3 s (+ green, − red); BRAK ŚRODKÓW for 3.5 s in red under it.
public static class BraxPortfelHud
{
    static readonly Color Zielony = new Color(.45f, 1f, .45f), Czerwony = new Color(1f, .42f, .36f);
    static long stanTekstu = long.MinValue; static string tekstStanu = "";     // the amount's text made when it changes, not every frame

    /// <param name="menu">the MENU button's centre (GUI coordinates, y down)</param>
    public static void Rysuj(Vector2 menu, float rMenu, float s)
    {
        if (Event.current.type != EventType.Repaint) return;
        float h = s * .056f, t = Time.unscaledTime;
        var st = BraxGui.Styl(Mathf.RoundToInt(h * .46f), true, TextAnchor.MiddleRight);
        if (BraxPortfel.Stan != stanTekstu) { stanTekstu = BraxPortfel.Stan; tekstStanu = BraxPortfel.Kwota(stanTekstu); }
        string tekst = tekstStanu;      // jedna gra, jeden portfel: w mieście ta sama kwota co na wyspie (właściciel 29.12.2026, 18:55)
        float w = BraxGui.Szerokosc(tekst, st) + h * .9f;
        var r = new Rect(menu.x - rMenu - s * .02f - w, menu.y - h * .5f, w, h);
        BraxGui.Pigulka(r, new Color(0f, 0f, 0f, .45f));
        BraxGui.ObrysZaokraglony(r, h * .5f, new Color(.45f, 1f, .45f, .55f));
        BraxGui.Napis(new Rect(r.x, r.y, r.width - h * .45f, r.height), tekst, st, BraxGui.Biel);
        float y = r.yMax + s * .008f;
        float a = Mathf.Clamp01(3f - (t - BraxPortfel.ZmianaOd));
        if (a > 0f && BraxPortfel.OstatniaZmiana != 0)
        {
            long z = BraxPortfel.OstatniaZmiana;
            var sz = BraxGui.Styl(Mathf.RoundToInt(h * .40f), true, TextAnchor.MiddleRight);
            var c = z > 0 ? Zielony : Czerwony;
            BraxGui.Napis(new Rect(r.x - s * .3f, y, r.width + s * .3f - h * .45f, h * .8f), (z > 0 ? "+" : "") + BraxPortfel.Kwota(z), sz, new Color(c.r, c.g, c.b, a));
            y += h * .8f;
        }
        float b = Mathf.Clamp01(3.5f - (t - BraxPortfel.BrakOd));
        if (b > 0f && BraxPortfel.Brak.Length > 0)
        {
            var sb = BraxGui.Styl(Mathf.RoundToInt(h * .34f), true, TextAnchor.MiddleCenter, true);
            float bw = Mathf.Min(s * 1.1f, Screen.width * .7f), bh = BraxGui.Wysokosc(BraxPortfel.Brak, sb, bw - s * .04f) + s * .02f;
            var rb = new Rect(menu.x + rMenu - bw, y + s * .006f, bw, bh);
            BraxGui.Zaokraglony(rb, s * .016f, new Color(.25f, .03f, .03f, .85f * b));
            BraxGui.Napis(new Rect(rb.x + s * .02f, rb.y, rb.width - s * .04f, rb.height), BraxPortfel.Brak, sb, new Color(1f, .9f, .88f, b), false);
        }
    }
}
