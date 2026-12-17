using UnityEngine;
using Braxhorn.Coast;

// Rejestr używa aktywnego gracza. TV i wieżę obsługują miejskie komponenty.
[DisallowMultipleComponent]
public sealed class BraxX1130Akcja : MonoBehaviour, IBraxInterakcja
{
    BraxhornHome dom;
    BraxhornVilla ruch;
    readonly Collider[] obecni = new Collider[48];

    void Awake() { dom = GetComponent<BraxhornHome>(); ruch = GetComponent<BraxhornVilla>(); }
    void OnEnable() => BraxInterakcje.Dodaj(this);
    void OnDisable() { BraxInterakcje.Usun(this); if (dom) dom.observer = null; }

    BraxhornHome.Point Najblizszy(Transform gracz)
    {
        if (!dom || !dom.Ready || !gracz || !ruch || !ruch.Ready) return null;
        dom.observer = gracz;
        if (!dom.TryNearest(gracz, out var id) || !dom.TryGetPoint(id, out var p)) return null;
        switch (p.kind)
        {
            case "Door": case "Light": case "Tap": case "Chair": case "Sofa": return p;
            case "Sleep": return p.id=="Bed" ? p : null;
            default: return null;
        }
    }

    public string Kontekst(Vector3 pozycja)
    {
        var player = BraxChampionsGry.Gracz;
        if (!player) return "";
        var p = Najblizszy(player.transform);
        if (p == null) return "";
        if (p.kind=="Door" && ruch.TryGetPosition(p.node, out float otwarcie))
            return (otwarcie<.5f ? "OTWÓRZ " : "ZAMKNIJ ") + p.label.ToUpperInvariant();
        return p.label;
    }

    bool PrzejazdZajety(BraxhornHome.Point p)
    {
        var center = transform.TransformPoint(new Vector3(p.ax,1.43f,p.az));
        var half = new Vector3(p.node=="Gate" ? 3.54f : 4.55f,1.34f,.39f)*transform.lossyScale.x;
        int count = Physics.OverlapBoxNonAlloc(center,half,obecni,transform.rotation,~0,QueryTriggerInteraction.Ignore);
        if (count==obecni.Length) return true;
        for (int i=0; i<count; ++i)
            if (obecni[i] && !obecni[i].transform.IsChildOf(transform)) return true;
        return false;
    }
    void FixedUpdate()
    {
        if (!ruch || !ruch.Ready || !dom || !dom.Ready || !ruch.InMotion) return;
        foreach (string id in Bramy)
            if (dom.TryGetPoint(id, out var p) && ruch.Closing(p.node) && PrzejazdZajety(p))
                ruch.Open(p.node);
    }
    static readonly string[] Bramy = { "GateA", "GarageA" };

    public bool Wykonaj(Vector3 pozycja)
    {
        var player = BraxChampionsGry.Gracz;
        if (!player) return false;
        var p = Najblizszy(player.transform);
        if (p == null) return false;
        if (p.kind=="Door" && (p.node=="Gate" || p.node=="Garage") &&
            ruch.TryGetPosition(p.node,out float stan) && stan>=.5f && PrzejazdZajety(p)) return false;
        return dom.TryUse(p.id, player.transform);
    }
}
