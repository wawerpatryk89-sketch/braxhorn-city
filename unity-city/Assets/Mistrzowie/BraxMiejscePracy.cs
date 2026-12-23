using UnityEngine;

// MIEJSCE PRACY W GALERII: gdzie stoi pracownik i w którą stronę patrzy (na klienta). Stawia je generator galerii przy każdej ladzie i na sali;
// w wersji Windows czyta je montaż życia miasta i stawia tam ludzi z obsady. Samo w sobie nic nie rysuje i nic nie robi.
[DisallowMultipleComponent]
public sealed class BraxMiejscePracy : MonoBehaviour
{
    public string sklep = ""; public string rodzaj = "kasa";
}
