using UnityEngine;

/// <summary>
/// OBÓZ — pigułka „PLAN · DZIEŃ n/7” obok „ZAWODNIK”; po dotknięciu (palcem albo myszą) lista zadań dnia z postępem,
/// forma na turniej, medale i punkty umiejętności. Zadania odhaczają się same (BraxObozPlan).
/// Liczy też trafienia w worek dla planu (BraxWorek.TrafionyPrzezGracza) — combo rozpoznaje po akcji Braxa z Areny.
/// </summary>
public sealed class BraxObozPlanHud : MonoBehaviour
{
    public BraxObozZawodnik zawodnik;
    public BraxObozWalka walka;
    bool otwarty;
    Rect pigulka, panel;

    // BŁĄD do 1.12: komunikaty BraxSport.Pokaz (wynik minigry, „za mało energii”, „wyspany”, nowy cios) w obozie nie
    // miały kto rysować — panel powstawał dopiero po sparingu NPC. Teraz panel jest od startu sceny.
    void OnEnable() { BraxWorek.TrafionyPrzezGracza += Worek; BraxSport.UpewnijHud(); }
    void OnDisable() { BraxWorek.TrafionyPrzezGracza -= Worek; BraxObozPlan.ZapiszTeraz(); }
    void OnApplicationPause(bool pauza) { if (pauza) BraxObozPlan.ZapiszTeraz(); }
    void OnApplicationQuit() { BraxObozPlan.ZapiszTeraz(); }

    void Worek(BraxWorek w, bool kop)
    {
        if (BraxMinigra.Trwa) return;
        BraxObozPlan.Worek(kop, zawodnik && zawodnik.Akcja == "COMBO");
    }

    /// <summary>Dotyk na pigułce / panelu planu (ekran, y w górę) — nie rusza joysticka ani kamery.</summary>
    public bool Zajmuje(Vector2 ekran) => isActiveAndEnabled && Widoczny && (BraxDotyk.W(ekran, pigulka) || otwarty && BraxDotyk.W(ekran, panel));

    bool Widoczny => !BraxObozWyscig.Trwa && !BraxObozBieznia.Trwa && !BraxMinigra.Trwa && !BraxObozCwiczenie.Trwa && !BraxObozWahadlo.Trwa && !(walka && walka.Aktywna) && !BraxEkranStartowy.Czeka;

    void OnGUI()
    {
        if (!Widoczny) return;
        GUI.depth = 2;
        var sa = BraxGui.BezpiecznyProstokat();
        float s = Mathf.Min(Screen.width, Screen.height);
        pigulka = new Rect(sa.x + s * .36f, sa.y + s * .03f, s * .5f, s * .075f);
        string tytul = BraxObozPlan.DzienTurniejowy ? "TURNIEJ · DZIEŃ " + BraxObozPlan.Dzien + "/" + BraxObozPlan.DniObozu
            : "PLAN · DZIEŃ " + BraxObozPlan.Dzien + "/" + BraxObozPlan.DniObozu + " · " + BraxObozPlan.DzisZrobione + "/" + BraxObozPlan.DzisMozliwe;
        if (Event.current.type == EventType.Repaint)
        {
            BraxGui.Pigulka(pigulka, otwarty ? BraxGui.Panel : BraxGui.SzkloMocne);
            BraxGui.Napis(pigulka, otwarty ? "ZAMKNIJ PLAN" : tytul, BraxGui.Styl(Mathf.RoundToInt(s * .028f), true, TextAnchor.MiddleCenter), BraxGui.Biel);
        }
        if (BraxDotyk.Klik(pigulka)) otwarty = !otwarty;
        if (!otwarty) { panel = new Rect(-1000, -1000, 0, 0); return; }

        panel = new Rect(pigulka.x, pigulka.yMax + s * .03f, s * .86f, s * .73f);
        if (Event.current.type != EventType.Repaint) return;
        BraxGui.Zaokraglony(panel, s * .03f, BraxGui.Panel);
        var st = BraxGui.Styl(Mathf.RoundToInt(s * .03f), true, TextAnchor.MiddleLeft);
        var maly = BraxGui.Styl(Mathf.RoundToInt(s * .024f), false, TextAnchor.MiddleLeft);
        float x = panel.x + s * .03f, w = panel.width - s * .06f, y = panel.y + s * .02f;
        BraxGui.Napis(new Rect(x, y, w, s * .05f), "OBÓZ NR " + BraxObozPlan.Oboz + " · DZIEŃ " + BraxObozPlan.Dzien + " Z " + BraxObozPlan.DniObozu +
            (BraxObozPlan.DzienSparingu ? " · DZIEŃ SPARINGU" : ""), st, BraxGui.Akcent);
        y += s * .065f;
        if (BraxObozPlan.DzienTurniejowy)
        {
            BraxGui.Napis(new Rect(x, y, w, s * .05f), BraxObozPlan.TurniejRozegrany ? "TURNIEJ ROZEGRANY" : "TURNIEJ: FINAŁ Z NYXĄ NA ARENIE TURNIEJOWEJ", st, BraxGui.Biel);
            y += s * .05f;
            BraxGui.Napis(new Rect(x, y, w, s * .045f), BraxObozPlan.TurniejRozegrany ? BraxObozPlan.OstatniWynik + " · sen w domku = nowy obóz"
                : "do dwóch wygranych rund · zdrowie na start " + BraxObozPlan.ZdrowieNaTurniej.ToString("0") + " (forma " + Mathf.RoundToInt(BraxObozPlan.Forma * 100f) + "%)", maly, BraxGui.Szary);
            y += s * .065f;
        }
        else
        {
            for (int i = 0; i < BraxObozPlan.Nazwy.Length; i++)
            {
                var z = (BraxObozPlan.Zadanie)i;
                if (z != BraxObozPlan.Zadanie.Sen && !BraxObozPlan.Dzisiaj(z)) continue;
                bool ok = z != BraxObozPlan.Zadanie.Sen && BraxObozPlan.Zrobione(z);
                float r = s * .016f;
                BraxGui.Kolo(new Vector2(x + r, y + s * .024f), r, BraxIkony.Kolo, ok ? BraxGui.Akcent : new Color(1f, 1f, 1f, .25f));
                BraxGui.Napis(new Rect(x + r * 3f, y, w * .45f, s * .048f), BraxObozPlan.Nazwy[i], st, ok ? BraxGui.Akcent : BraxGui.Biel);
                BraxGui.Napis(new Rect(x + w * .47f, y, w * .53f, s * .048f), BraxObozPlan.Postep(z), maly, BraxGui.Szary);
                y += s * .062f;
            }
        }
        y += s * .01f;
        BraxGui.Napis(new Rect(x, y, w, s * .045f), "FORMA NA TURNIEJ " + Mathf.RoundToInt(BraxObozPlan.Forma * 100f) + "% · DZIEŃ " + BraxObozPlan.DzienTurnieju + " = TURNIEJ", maly, BraxGui.Szary);
        y += s * .045f;
        BraxGui.Napis(new Rect(x, y, w, s * .045f), "MEDALE: ZŁOTO " + BraxObozPlan.Zlote + " · SREBRO " + BraxObozPlan.Srebrne + " · PUNKTY UMIEJĘTNOŚCI " + BraxObozPlan.PunktyUmiejetnosci, maly, BraxGui.Szary);
        y += s * .045f;
        BraxGui.Napis(new Rect(x, y, w, s * .045f), "DRĄŻEK · "+BraxStatystyki.DrazekDzis+" · POZIOM "+(BraxStatystyki.PoziomDrazka+1), maly, BraxGui.Szary);
        y += s * .045f;
        BraxGui.Napis(new Rect(x,y,w,s*.045f),"REKORD BRAXA · "+BraxStatystyki.RekordDrazkaOpis,maly,BraxGui.Szary);
    }
}
