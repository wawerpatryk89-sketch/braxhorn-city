using UnityEngine;

// Preview only: the runtime door the PULS generator puts on the hall's doors (Assets/Claude/Runtime/BraxDrzwiAutomatyczne.cs).
public sealed class BraxDrzwiAutomatyczne : MonoBehaviour
{
    public Transform skrzydloL, skrzydloP;
    public float przesuw = 1.0f, zasieg = 2.6f;
    public string nazwa = "WEJŚCIE";
}
