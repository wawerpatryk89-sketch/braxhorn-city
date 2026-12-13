using UnityEngine;

// Jedno miejsce na istniejącej ławie; powierzchnia pochodzi z jej siatki.
[DisallowMultipleComponent]
public sealed class BraxObozMiejsceOgniska : MonoBehaviour
{
    [Range(0,9)] public int numer;
    public BraxSeat miejsce;
    public Transform wyjscie;
    public Vector3 ogien;
}
