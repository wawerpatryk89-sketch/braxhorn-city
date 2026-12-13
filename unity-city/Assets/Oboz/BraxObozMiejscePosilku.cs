using UnityEngine;

// To samo numerowanie co BraxObozPosilek.miejsca/sztucce.
[DisallowMultipleComponent]
public sealed class BraxObozMiejscePosilku : MonoBehaviour
{
    public int numer;
    public BraxSeat miejsce;
    public Transform wyjscie, podanie;
    public Transform zastawa;
    // Kolejność wejścia: podejscie → prog → wewnatrz → korytarz → wyjscie.
    // Pierwsze trzy punkty i drzwi są wspólne dla całej stołówki.
    public Transform podejscie, prog, wewnatrz, korytarz;
    public BraxCityDoor drzwi;
}
