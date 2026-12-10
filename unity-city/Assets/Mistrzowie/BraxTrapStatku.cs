using UnityEngine;

// MIASTO MISTRZÓW - the cruise ships' gangway (10.12.2026 owner 03:15: "Ze zwiedzaniem to ma być ten wycieczkowiec"): on the
// cruise quay "WEJDŹ NA POKŁAD P&M DIVINA" takes the player up onto her open deck, on board "ZEJDŹ NA LĄD" takes him back to
// the quay beside her. On the ACTION button through BraxInterakcje, as BraxPunktAkcji; the move as the region's teleport
// (BraxMiejscaTestowe.Przenies: off a seat, off a boat, TravelTo). Class = file, public fields without #if.
public sealed class BraxTrapStatku : MonoBehaviour, IBraxInterakcja
{
    public string etykieta = "WEJDŹ NA POKŁAD";
    public Vector3 cel;               // world: where the player lands
    public float celKierunek;         // world yaw (degrees) he faces there
    public float promien = 2.2f;      // world units round this point
    public float wysokosc = 2.4f;     // world units over / under it

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }

    public string Kontekst(Vector3 gracz)
    {
        var v = gracz - transform.position;
        if (Mathf.Abs(v.y) > wysokosc) return "";
        v.y = 0f;
        return v.sqrMagnitude <= promien * promien ? etykieta : "";
    }

    public bool Wykonaj(Vector3 gracz)
    {
        var g = FindAnyObjectByType<BraxGymPlayer>();
        if (!g) return false;
        if (g.seat) g.seat.Leave();
        if (g.vessel && !g.vessel.Dismount()) g.Command("reset");
        g.TravelTo(cel, celKierunek - 180f);   // (TravelTo's yaw is the camera's: the player faces it + 180)
        Debug.Log("BRAXHORN_TRAP_STATKU " + etykieta + " -> " + cel);
        return true;
    }
}
