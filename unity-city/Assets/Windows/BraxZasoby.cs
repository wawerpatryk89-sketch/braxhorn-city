#if BRAX_WINDOWS
using UnityEngine;

// MAGAZYN DANYCH (tylko gra na Windows). Unity zapisuje obrazy i modele do pliku tej sceny, która używa ich pierwsza, a jeden taki plik ma najwyżej 4 GB.
// Miasto ma ich więcej, więc BraxWindowsPodzial rozkłada je na kilka małych scen przed miastem. Tych scen gra nigdy nie wczytuje: liczy się tylko, w którym pliku leżą dane.
public sealed class BraxZasoby : MonoBehaviour { public Object[] zasoby = new Object[0]; }
#endif
