using UnityEngine;

/// <summary>
/// OBÓZ — drabinka turnieju na tablicy w hali turniejowej (właściciel 1.12, 20:51: „ta drabinka na jakiej zasadzie
/// będzie funkcjonować?”). Tablicy się nie rysuje — WYPEŁNIA JĄ GRA ze stanu obozu (BraxObozPlan):
///  • pola pierwszej rundy = zawodnicy turnieju (dziś BRAX i NYXA, finał), dalsze rundy „?”,
///  • pasek stanu: ile dni do turnieju, „DZIŚ TURNIEJ”, a po walce zwycięzca i medal,
///  • po turnieju: zwycięzca wpisany w pole ZWYCIĘZCA na złoto, przegrany wyszarzony; nowy obóz czyści tablicę.
/// Układ pól liczy generator (oboz_nowe.py: uklad_drabinki) dla dowolnej liczby zawodników — gdy dojdzie 10 zawodników
/// z trenerem, tablica rozrysuje się na 16 miejsc (wolne losy), a wyniki kolejnych walk dopisze ten komponent.
/// </summary>
public sealed class BraxObozDrabinka : MonoBehaviour
{
    public string[] zawodnicy = { "BRAX", "NYXA" };
    public TextMesh status;
    public TextMesh[] pierwszaRunda;          // w kolejności pól (r0m0, r0m1, …)
    public TextMesh[] dalszeRundy;            // pozostałe pola, ostatnie = ZWYCIĘZCA
    public float szerokoscStatusu = 3f, szerokoscPola = 1.2f;   // jednostki świata (wpisuje generator sceny)
    float rozmiarStatusu = -1f;
    float[] rozmiarPol;
    static readonly Color Kreda = new Color(.93f, .89f, .76f), Zloto = new Color(.95f, .78f, .30f), Szary = new Color(.55f, .55f, .50f),
        Opis = new Color(.85f, .80f, .62f);

    void OnEnable() { BraxObozPlan.Zmiana += Odswiez; Odswiez(); }
    void OnDisable() { BraxObozPlan.Zmiana -= Odswiez; }

    /// <summary>Tekst w polu: zmniejsza litery, gdy napis jest szerszy niż pole (pomiar glifów, jak w generatorze).</summary>
    static void Wpisz(TextMesh t, string tekst, float bazowy, float szerokosc)
    {
        t.text = tekst; t.characterSize = bazowy;
        if (!t.font) return;
        t.font.RequestCharactersInTexture(tekst, t.fontSize, t.fontStyle);
        float w = 0;
        foreach (char ch in tekst) if (t.font.GetCharacterInfo(ch, out var g, t.fontSize, t.fontStyle)) w += g.advance;
        float szer = w * bazowy / 10f;
        if (szer > szerokosc && szer > 0) t.characterSize = bazowy * szerokosc / szer;
    }

    public void Odswiez()
    {
        if (pierwszaRunda == null) return;
        if (rozmiarPol == null)
        {
            rozmiarPol = new float[pierwszaRunda.Length + (dalszeRundy?.Length ?? 0)];
            for (int i = 0; i < rozmiarPol.Length; i++)
            {
                var t = i < pierwszaRunda.Length ? pierwszaRunda[i] : dalszeRundy[i - pierwszaRunda.Length];
                rozmiarPol[i] = t ? t.characterSize : .05f;
            }
            if (status) rozmiarStatusu = status.characterSize;
        }
        for (int i = 0; i < pierwszaRunda.Length; i++)
            if (pierwszaRunda[i]) { Wpisz(pierwszaRunda[i], i < zawodnicy.Length ? zawodnicy[i] : "WOLNY LOS", rozmiarPol[i], szerokoscPola); pierwszaRunda[i].color = Kreda; }
        if (dalszeRundy != null)
            for (int i = 0; i < dalszeRundy.Length; i++)
                if (dalszeRundy[i]) { Wpisz(dalszeRundy[i], "?", rozmiarPol[pierwszaRunda.Length + i], szerokoscPola); dalszeRundy[i].color = Kreda; }
        var zwyciezca = dalszeRundy != null && dalszeRundy.Length > 0 ? dalszeRundy[dalszeRundy.Length - 1] : null;
        int wynik = BraxObozPlan.WynikTurnieju;                 // 0 = nie rozegrany, 1 = wygrał Brax, 2 = wygrała Nyxa
        // Dziś turniej obozu = finał Brax–Nyxa (dwóch zawodników). Przy większej drabince wyniki dalszych walk dopisze
        // kolejny etap (trener i 10 zawodników) — do tego czasu pola dalszych rund zostają „?”.
        if (wynik != 0 && zawodnicy.Length == 2 && pierwszaRunda.Length >= 2 && zwyciezca)
        {
            int w = wynik == 1 ? 0 : 1;
            Wpisz(zwyciezca, zawodnicy[w], rozmiarPol[rozmiarPol.Length - 1], szerokoscPola); zwyciezca.color = Zloto;
            if (pierwszaRunda[w]) pierwszaRunda[w].color = Zloto;
            if (pierwszaRunda[1 - w]) pierwszaRunda[1 - w].color = Szary;
        }
        if (!status) return;
        status.color = Opis;
        string tekst;
        if (wynik != 0)
            tekst = "1. " + (wynik == 1 ? "BRAX" : "NYXA") + " · ZŁOTO   2. " + (wynik == 1 ? "NYXA" : "BRAX") + " · SREBRO";
        else if (BraxObozPlan.DzienTurniejowy)
            tekst = "DZIŚ TURNIEJ · FINAŁ " + string.Join(" — ", zawodnicy);
        else
            tekst = "TURNIEJ: DZIEŃ " + BraxObozPlan.DzienTurnieju + " · DZIŚ DZIEŃ " + BraxObozPlan.Dzien + "/" + BraxObozPlan.DniObozu;
        Wpisz(status, tekst, rozmiarStatusu, szerokoscStatusu);
    }
}
