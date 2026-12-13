using UnityEngine;

// The general seat search compares X/Z only. Do not let a seat two floors below VIP bypass the coded entrance.
// Local guard for this new room; other regions' seat selection stays untouched.
public sealed class BraxChampionsPrivateSeats : MonoBehaviour
{
    public BraxSeat[] siedzenia = new BraxSeat[0];
    float nastepne;
    void OnEnable() { Odswiez(); }
    void Update()
    {
        if (Time.unscaledTime < nastepne) return;
        nastepne = Time.unscaledTime + .20f; Odswiez();
    }
    void Odswiez()
    {
        var player = BraxChampionsGry.Gracz;
        float distance = 1.65f * Mathf.Max(.01f, transform.lossyScale.y);
        foreach (var seat in siedzenia)
        {
            if (!seat) continue;
            // surfaceY is a world-space value; the hall has since received its position and K scale.
            seat.surfaceY = seat.transform.position.y;
            bool near = player && Mathf.Abs(player.transform.position.y - seat.surfaceY) < distance;
            seat.enabled = seat.Occupied || near;
        }
    }
    void OnDisable()
    {
        foreach (var seat in siedzenia)
        {
            if (!seat) continue;
            if (seat.Occupied) seat.Leave();
            seat.enabled = false;
        }
    }
}
