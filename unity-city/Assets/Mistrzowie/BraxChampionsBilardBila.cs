using UnityEngine;

// A ball of the E1 billiards (BraxChampionsBilard adds it to every ball at the start): its collisions go to the table's
// game - which ball the cue ball touched first, the cushions after the contact (the 8-ball rules), the side spin off a
// cushion. Separate file: Unity keeps a MonoBehaviour only when its file name is the class name.
public sealed class BraxChampionsBilardBila : MonoBehaviour
{
    public BraxChampionsBilard stol;
    public int k;
    void OnCollisionEnter(Collision c) { if (stol) stol.Kontakt(k, c); }
}
