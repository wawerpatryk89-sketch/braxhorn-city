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
        if (BraxMinigra.Trwa || BraxObozArena.AnyActive) return "";
        var d = p - transform.position; d.y = 0f;
        if (d.sqrMagnitude > promien * promien) return "";
        return BraxStatystyki.Energia >= BraxStatystyki.EnergiaMax - .5f ? "" : "ŚPIJ · ENERGIA DO PEŁNA";
    }

    public bool Wykonaj(Vector3 p)
    {
        if (string.IsNullOrEmpty(Kontekst(p))) return false;
        BraxStatystyki.Sen();
        BraxSport.Pokaz("WYSPANY · ENERGIA 100", 3f);
        return true;
    }
}
