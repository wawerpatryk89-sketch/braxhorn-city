using UnityEngine;

/// <summary>
/// BRAXHORN — panel zawodnika w obozie: pigułka „ZAWODNIK” w lewym górnym rogu (bezpieczny obszar) z paskiem energii;
/// po dotknięciu cztery paski statystyk, energia, opanowane ciosy, następny cios i warunek egzaminu u trenera.
/// Słucha też trafień w worki obozu (BraxWorek.TrafionyPrzezGracza): ciosy dają siłę, kopnięcia technikę.
/// Wygląd z BraxGui, jak reszta HUD-u gry. Stawiany przez BraxObozNowe.Gracz.
/// </summary>
public sealed class BraxStatystykiHud : MonoBehaviour
{
    bool otwarty;
    // Obszar pigułki i otwartego panelu (IMGUI, y w dół) — dotyk tu nie rusza joysticka (BraxObozPrzyciski.Zajety).
    public static Rect Obszar, ObszarPanelu;
    static readonly Color[] Kolory = { new Color(.86f, .32f, .24f), new Color(.34f, .74f, .38f), new Color(.38f, .58f, .92f), new Color(.88f, .72f, .3f) };

    void OnEnable() { BraxWorek.TrafionyPrzezGracza += Worek; }
    void OnDisable() { BraxWorek.TrafionyPrzezGracza -= Worek; BraxStatystyki.ZapiszTeraz(); }
    void OnApplicationPause(bool pauza) { if (pauza) BraxStatystyki.ZapiszTeraz(); }
    void OnApplicationQuit() { BraxStatystyki.ZapiszTeraz(); }

    static void Worek(BraxWorek w, bool kop) { if (!BraxMinigra.Trwa) BraxStatystyki.Worek(kop); }

    void OnGUI()
    {
        var trener=BraxObozTrener.Rezyser;
        if(trener&&(!trener.PierwszyKadr||trener.FilmPoranka||trener.FilmWieczoru))
        {otwarty=false;Obszar=ObszarPanelu=Rect.zero;return;}
        if (BraxMinigra.Trwa || BraxObozWalka.Trwa || BraxObozWyscig.Trwa || BraxObozBieznia.Trwa || BraxObozWahadlo.Trwa || BraxObozCwiczenie.Trwa) { Obszar = ObszarPanelu = new Rect(-1000, -1000, 0, 0); return; }
        var sa = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.width, Screen.height);
        var b = new Rect(sa.x + s * .03f, sa.y + s * .03f, s * .3f, s * .075f);
        BraxGui.Pigulka(b, otwarty ? BraxGui.Panel : BraxGui.SzkloMocne);
        BraxGui.Napis(b, otwarty ? "ZAMKNIJ" : "ZAWODNIK", BraxGui.Styl(Mathf.RoundToInt(s * .032f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        if (BraxDotyk.Klik(b)) otwarty = !otwarty;
        Obszar = b; ObszarPanelu = new Rect(-1000, -1000, 0, 0);
        Pasek(new Rect(b.x + b.height * .4f, b.yMax + s * .01f, b.width - b.height * .8f, s * .014f),
              BraxStatystyki.Energia / BraxStatystyki.EnergiaMax, new Color(.95f, .8f, .22f));
        if (!otwarty) return;

        var p = new Rect(b.x, b.yMax + s * .04f, s * .66f, s * .62f);
        ObszarPanelu = p;
        BraxGui.Zaokraglony(p, s * .03f, BraxGui.Panel);
        var st = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleLeft);
        var maly = BraxGui.Styl(Mathf.RoundToInt(s * .025f), false, TextAnchor.UpperLeft, true);
        float x = p.x + s * .03f, w = p.width - s * .06f, y = p.y + s * .025f;
        for (int i = 0; i < 4; i++)
        {
            float v = BraxStatystyki.Wartosc((BraxStatystyki.Stat)i);
            BraxGui.Napis(new Rect(x, y, w, s * .045f), BraxStatystyki.Nazwy[i] + "   " + v.ToString("0"), st, BraxGui.Biel);
            Pasek(new Rect(x, y + s * .047f, w, s * .02f), v / 100f, Kolory[i]);
            y += s * .085f;
        }
        y += s * .01f;
        BraxGui.Napis(new Rect(x, y, w, s * .04f), "ENERGIA " + Mathf.FloorToInt(BraxStatystyki.Energia) + " / " +
            BraxStatystyki.EnergiaMax.ToString("0") + " · sen w domku = pełna", maly, BraxGui.Szary);
        y += s * .05f;
        int n = BraxStatystyki.Ciosy.Count;
        BraxGui.Napis(new Rect(x, y, w, s * .045f), n == 0 ? "CIOSY: podstawowe" : "OPANOWANE CIOSY · " + n + " / " + BraxStatystyki.Drzewko.Length, st, BraxGui.Biel);
        y += s * .05f;
        BraxGui.Napis(new Rect(x, y, w, s * .06f), "NASTĘPNY: " + BraxStatystyki.NastepnyCios(), maly, BraxGui.Szary);
        y += s * .065f;
        BraxGui.Napis(new Rect(x, y, w, s * .06f), BraxStatystyki.EgzaminOtwarty ? "PRÓG EGZAMINU OSIĄGNIĘTY" :
            "PRÓG EGZAMINU · każda statystyka ≥ " + BraxStatystyki.ProgEgzaminu.ToString("0"), maly,
            BraxStatystyki.EgzaminOtwarty ? BraxGui.Akcent : BraxGui.Szary);
    }

    static void Pasek(Rect r, float v, Color c)
    {
        BraxGui.Pigulka(r, BraxGui.Ciemny);
        if (v > .001f) BraxGui.Pigulka(new Rect(r.x, r.y, Mathf.Max(r.height, r.width * Mathf.Clamp01(v)), r.height), c);
    }
}
