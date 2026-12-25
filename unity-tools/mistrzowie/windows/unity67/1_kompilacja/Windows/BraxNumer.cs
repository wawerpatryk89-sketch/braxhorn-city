using System.Collections.Generic;
using UnityEngine;

// Unity 6.7: Object.GetInstanceID() już nie istnieje, a nowy EntityId ma 8 bajtów i nie wolno go skracać do int.
// Numer() daje obiektowi stały, niepowtarzalny numer na czas działania gry (do kluczy i losowych przesunięć w czasie, nie do zapisu).
public static class BraxNumer
{
    static readonly Dictionary<EntityId, int> numery = new Dictionary<EntityId, int>();
    static int ostatni;
    public static int Numer(this Object o)
    {
        var e = o.GetEntityId();
        if (!numery.TryGetValue(e, out int n)) numery[e] = n = ++ostatni;
        return n;
    }
}
