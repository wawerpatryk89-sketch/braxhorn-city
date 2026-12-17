using UnityEngine;

// Ławka jest pod wodą. Zajęcie ławki wyłącza kapsułę gracza, dlatego osobno
// sprawdzamy siedzenie i położenie stóp w niecce. Nie tworzymy strefy nurkowania.
public sealed class BraxHydromasazPolnoc : MonoBehaviour
{
    public Renderer tafla;
    public BraxSeat lawka;
    public bool WKapieli { get; private set; }
    MaterialPropertyBlock stan;

    void OnEnable() { Odswiez(true); }
    void LateUpdate() { Odswiez(false); }
    void Odswiez(bool wymus)
    {
        if (!tafla || !lawka) return;
        bool zajete = lawka.Occupied;
        var gracz = BraxChampionsGry.Gracz;
        if (!zajete && gracz && !gracz.seat)
        {
            var p = gracz.transform.position - transform.position;
            zajete = p.x*p.x + p.z*p.z < 1.06f*1.06f && p.y > -.32f && p.y < .25f;
        }
        if (!wymus && zajete == WKapieli) return;
        WKapieli = zajete;
        if (stan == null) stan = new MaterialPropertyBlock();
        tafla.GetPropertyBlock(stan);
        stan.SetFloat("_Bubbles", zajete ? 1f : .12f);
        stan.SetFloat("_RippleStrength", zajete ? 1.40f : .48f);
        tafla.SetPropertyBlock(stan);
    }
}
