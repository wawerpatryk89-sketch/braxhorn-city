using UnityEngine;

// Installed lazily on the ball and the pins of a lane when its first throw starts.
public sealed class BraxKontaktKregli : MonoBehaviour
{
    [System.NonSerialized] public BraxChampionsKregle gra;
    [System.NonSerialized] public int numer;

    void OnCollisionEnter(Collision c)
    {
        if (gra && gra.isActiveAndEnabled) gra.KontaktKregli(numer, c);
    }

    void OnCollisionStay(Collision c)
    {
        if (numer < 0 && gra && gra.isActiveAndEnabled) gra.DotykToru(c);
    }
}
