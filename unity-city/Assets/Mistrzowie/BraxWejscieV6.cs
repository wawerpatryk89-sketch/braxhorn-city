using UnityEngine;

// AKCJA na właściwym pomoście prowadzi na pokład. Dopiero podejście do steru rozpoczyna sterowanie.
// Punkty wyjścia na jachcie są ruchome, a punkt na kei pozostaje nieruchomy.
public static class BraxWejscieV6
{
    static BraxVessel Znajdz(BraxGymPlayer g,out bool naLad)
    {
        naLad=false;
        if(!g || !g.ready || !g.body || !g.body.enabled || g.Martwy || g.Wstrzymany || g.Swimming ||
           g.seat || g.vessel || g.championsCar || (g.waterMotion && g.waterMotion.Busy))return null;
        var p=g.transform.position;
        foreach(var v in BraxVessel.All)
        {
            if(!v || v.pokladV6==Vector3.zero || v.Occupied || !v.isActiveAndEnabled || Mathf.Abs(v.Speed)>BraxVessel.PredkoscPostoju)continue;
            bool wyspa=BraxIsolaDoro.Pomost(v,out var stanowisko);
            if(!wyspa && (v.transform.position-v.moor).sqrMagnitude>=9f)continue;
            var keja=p-(wyspa?stanowisko:v.wejscieZKei);
            if(Mathf.Abs(keja.y)<.85f && keja.x*keja.x+keja.z*keja.z<4f)return v;
            var t=p-v.transform.TransformPoint(v.pokladV6);
            if(Mathf.Abs(t.y)<.85f && t.x*t.x+t.z*t.z<.90f*.90f)
            {
                naLad=true;
                return v;
            }
        }
        return null;
    }
    public static string Opis(BraxGymPlayer g)
    {
        var v=Znajdz(g,out bool wyjscie);
        return v?(wyjscie?"ZEJDŹ NA POMOST · ":"WEJDŹ NA POKŁAD · ")+v.kodYachtClub:null;
    }
    public static bool Akcja(BraxGymPlayer g)
    {
        var v=Znajdz(g,out bool wyjscie);
        if(!v)return false;
        Vector3 deck=v.transform.TransformPoint(v.pokladV6);
        float yaw=wyjscie?v.moorYaw+180f:Quaternion.LookRotation(v.BoardingPoint-deck).eulerAngles.y;
        var punkt=BraxIsolaDoro.Pomost(v,out var postoj)?postoj:v.wejscieZKei;
        Przenies(g,wyjscie?punkt:deck,yaw,wyjscie?null:v.transform);
        return true;
    }
    public static bool Przenies(BraxGymPlayer g,Vector3 cel,float kierunek,Transform statek)
    {
        if(!g || !g.body || !g.body.enabled)return false;
        Physics.SyncTransforms();
        var body=g.body;
        // Sprawdzamy nawierzchnię i rzeczywisty rozmiar gracza przed przeniesieniem.
        if(Physics.Raycast(cel+Vector3.up*.46f,Vector3.down,out var hit,.96f,~0,QueryTriggerInteraction.Ignore)
           && hit.normal.y>.78f && (!statek || hit.transform==statek || hit.collider.transform.IsChildOf(statek)))
        {
            var stopy=hit.point+Vector3.up*.075f;
            var a=stopy+Vector3.up*body.radius;
            var b=stopy+Vector3.up*(body.height-body.radius);
            if(!Physics.CheckCapsule(a,b,body.radius,~0,QueryTriggerInteraction.Ignore))
            {
                g.TravelTo(stopy,kierunek-180f);
                return true;
            }
        }
        BraxChampionsGry.Pokaz("Przejście chwilowo zajęte. Spróbuj ponownie.");
        return false;
    }
}
