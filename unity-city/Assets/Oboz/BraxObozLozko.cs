using UnityEngine;

// Generator wiąże dwa miejsca z rzeczywistymi posłaniami IDANAS.
// Numeracja nie zależy od kolejności wyszukiwania obiektów w scenie.
[DisallowMultipleComponent]
public sealed class BraxObozLozko : MonoBehaviour
{
    [Range(0,4)] public int domek;
    [Range(0,1)] public int numer;
    public BraxSeat miejsce;
    public Transform wyjscie, drzwi;
    public Transform przejscie, prog;
    public BraxCityDoor drzwiSterownik;
}
