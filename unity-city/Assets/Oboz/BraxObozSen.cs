using UnityEngine;

/// <summary>
/// BRAXHORN — sen w domku obozu: AKCJA „ŚPIJ” w środku domku odnawia energię do pełna (BraxStatystyki.Sen).
/// Stawiany przez BraxObozNowe w środku każdego z czterech domków.
/// </summary>
public sealed class BraxObozSen : MonoBehaviour, IBraxInterakcja
{
    public float promien = 2.6f;      // jednostki gry (wnętrze domku ok. 5,8 × 7,8 m × K)

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }

    public string Kontekst(Vector3 p)
    {
        if (BraxMinigra.Trwa || BraxObozWalka.Trwa || BraxObozInstrukcja.Trwa) return "";
        var d = p - transform.position; d.y = 0f;
        if (d.sqrMagnitude > promien * promien) return "";
        // 1.12 plan obozu: sen kończy dzień (BraxObozPlan). W dniu turnieju przed walką — tylko odpoczynek.
        if(BraxObozTrener.Rezyser)
        {
            if(BraxObozPlan.DzienUkonczony||BraxObozTrener.Rezyser.FilmPoranka)return "";
            return "ODPOCZNIJ · ODNÓW ENERGIĘ";
        }
        if (BraxObozPlan.DzisWalki) return "ODPOCZNIJ · DZIŚ TURNIEJ";
        if (BraxObozPlan.TurniejRozegrany) return "ŚPIJ · NOWY OBÓZ";
        if(!BraxObozPlan.DzienUkonczony)return "ODPOCZNIJ · DOKOŃCZ PLAN DNIA";
        return "ŚPIJ · KONIEC DNIA " + BraxObozPlan.Dzien + "/" + BraxObozPlan.DniObozu;
    }

    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        BraxStatystyki.Sen();
        if(BraxObozTrener.Rezyser)
        {BraxSport.Pokaz("ENERGIA ODNOWIONA",2f);return true;}
        string plan = BraxObozPlan.DzisWalki
            ? "ODPOCZYNEK · ENERGIA 100 · TURNIEJ NA ARENIE TURNIEJOWEJ" : BraxObozPlan.Sen();
        BraxSport.Pokaz(plan, 4f);   // energia 100 widoczna na pasku pod „ZAWODNIK”
        return true;
    }
}
