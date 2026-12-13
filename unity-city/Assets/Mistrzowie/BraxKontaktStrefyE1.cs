using UnityEngine;
using D = BraxDzwiekiE1.D;

// These displays have no playable puck, VR controller or claw. Only physical contact
// by the player's CharacterController can trigger them, never an idle screen refresh.
public sealed class BraxKontaktStrefyE1 : MonoBehaviour
{
    [System.NonSerialized] public BraxChampionsE1Ekrany strefa;
    readonly BraxDzwiekiE1 dzwieki = new BraxDzwiekiE1();
    Collider ostatni;
    float dotyk, nastepny;

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!isActiveAndEnabled || !strefa || !strefa.isActiveAndEnabled || !hit.collider || BraxChampionsStanowisko.Aktywne) return;
        var p = hit.collider.transform.parent;
        if (!p || p.parent != strefa.transform.parent) return;
        float teraz = Time.time;
        if (hit.collider == ostatni && teraz - dotyk < .45f) { dotyk = teraz; return; }
        if (teraz < nastepny) return;
        D typ;
        switch (hit.collider.name)
        {
            case "automat": typ = D.Automat; break;
            case "cymbergaj": typ = D.Cymbergaj; break;
            case "VR podest": case "VR barierka": typ = D.VR; break;
            case "automat z pluszakami": typ = D.Chwytak; break;
            default: return;
        }
        ostatni = hit.collider; dotyk = teraz; nastepny = teraz + 1.4f;
        dzwieki.Graj(this, typ, .53f);
    }
    void OnApplicationPause(bool pauza) { if (pauza) dzwieki.Stop(); }
    void OnDisable() { dzwieki.Zwolnij(); ostatni = null; }
}
