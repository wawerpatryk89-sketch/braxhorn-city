using UnityEngine;

// Entry from the deck without a running jump over the raised rim. In the water the
// normal swimming controls and the animated ladder have priority over this shortcut.
public sealed class BraxBasenStatku : MonoBehaviour, IBraxInterakcja
{
    public BraxChampionsPoolSwimVolume strefa;
    public BraxChampionsBrzegBasenu drabinka;
    public Vector3 wodaLokalnie;
    public Vector3 woda => strefa.transform.TransformPoint(wodaLokalnie);
    public float jednostka = 1f;
    public bool jacuzzi;

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }

    public string Kontekst(Vector3 gracz)
    {
        if ((gracz - transform.position).sqrMagnitude > 5.5f * 5.5f * jednostka * jednostka ||
            !strefa || !strefa.isActiveAndEnabled || !strefa.allowsSwimming || !strefa.waterSurface) return "";
        var g = BraxChampionsGry.Gracz;
        if (!g || g.Martwy || g.Wstrzymany || g.vessel || g.seat || g.championsCar ||
            !g.body || !g.body.enabled || (g.waterMotion && g.waterMotion.Busy)) return "";
        var d = (gracz - (g.Swimming ? woda : transform.position)) / jednostka;
        if (Mathf.Abs(d.y) > (g.Swimming ? 1.3f : .65f)) return "";
        d.y = 0f;
        if (g.Swimming)
            return d.sqrMagnitude <= 1.7f * 1.7f ? (jacuzzi ? "WYJDŹ Z JACUZZI" : "WYJDŹ Z BASENU") : "";
        return d.sqrMagnitude <= 1.35f * 1.35f ? (jacuzzi ? "WEJDŹ DO JACUZZI" : "WEJDŹ DO BASENU") : "";
    }

    public bool Wykonaj(Vector3 gracz)
    {
        if (string.IsNullOrEmpty(Kontekst(gracz))) return false;
        var g = BraxChampionsGry.Gracz;
        bool wejdz = !g.Swimming;
        var cel = wejdz ? woda : transform.position + Vector3.up * .07f * jednostka;
        var kierunek = wejdz ? woda - transform.position : transform.position - woda;
        g.TravelTo(cel, Mathf.Atan2(kierunek.x, kierunek.z) * Mathf.Rad2Deg - 180f);
        if (wejdz) g.EnterSwimmingZone(strefa.GetInstanceID(), strefa.waterSurface.position.y);
        return true;
    }
}
