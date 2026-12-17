using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BraxhornBoxingHall))]
public sealed class BraxBoks1Zegar : MonoBehaviour, IBraxInterakcja
{
    BraxhornBoxingHall klub;
    BraxhornBoxingHall.Point zegar;

    void OnEnable()
    {
        klub = GetComponent<BraxhornBoxingHall>();
        BraxInterakcje.Dodaj(this);
    }

    void OnDisable()
    {
        BraxInterakcje.Usun(this);
        zegar = null;
    }

    bool WZasiegu(Vector3 gracz)
    {
        if (!klub || !klub.isActiveAndEnabled || !klub.Ready || !klub.Timer ||
            !klub.Timer.isActiveAndEnabled) return false;
        if (zegar == null)
            zegar = System.Array.Find(klub.Points, p => p.kind == "Timer");
        return zegar != null &&
            (transform.InverseTransformPoint(gracz) - zegar.Feet).sqrMagnitude <= klub.reach * klub.reach;
    }

    public string Kontekst(Vector3 gracz)
    {
        if (!WZasiegu(gracz)) return "";
        return klub.Timer.Running ? "WSTRZYMAJ ZEGAR" : "URUCHOM ZEGAR";
    }

    public bool Wykonaj(Vector3 gracz)
    {
        if (!WZasiegu(gracz)) return false;
        var zawodnik = BraxChampionsGry.Gracz;
        return zawodnik && klub.TryUse(zegar.id, zawodnik.transform);
    }
}
