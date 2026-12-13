using UnityEngine;

/// <summary>
/// OBÓZ — miejsce walki z Nyxą: ring, oktagon albo arena. Obiekt stoi na środku maty / podłoża; lokalne +X = linia
/// walki (jak ekran Areny), kamera patrzy z lokalnego −Z. Wejście do środka daje AKCJĘ „TRENING / SPARING / TURNIEJ
/// Z NYXĄ” — rodzaj walki wynika z planu obozu (BraxObozPlan), w walce można go zmienić.
/// </summary>
public sealed class BraxObozMiejsceWalki : MonoBehaviour, IBraxInterakcja
{
    public string nazwa = "RING";
    public float polowa = 3.6f;              // połowa używalnej linii walki (jednostki świata)
    public Vector2 obszar = new Vector2(3.8f, 3.8f);   // połowa obszaru AKCJI w lokalnym X/Z
    public bool turniejowa;
    public BraxObozWejscieRingu wejscie;
    public BraxObozWalka walka;
    public BraxGymPlayer gracz;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }

    public bool Wewnatrz(Vector3 p, float zapas = 0f)
    {
        var l = transform.InverseTransformPoint(p);
        return Mathf.Abs(l.x) < obszar.x + zapas && Mathf.Abs(l.z) < obszar.y + zapas && l.y > -2.5f && l.y < 3.5f;
    }

    public string Kontekst(Vector3 p)
    {
        if (!walka || !gracz || !gracz.ready || gracz.Paused || walka.Aktywna || BraxMinigra.Trwa || BraxObozCwiczenie.Trwa || BraxObozWahadlo.Trwa || BraxObozBieznia.Trwa || !Wewnatrz(p)) return "";
        return walka.Napis(this);
    }

    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        return walka.Rozpocznij(this, walka.RodzajDla(this));
    }
}
