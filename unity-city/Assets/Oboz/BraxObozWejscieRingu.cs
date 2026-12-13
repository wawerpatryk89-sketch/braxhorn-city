using UnityEngine;

// Authored passage through the existing stairs. The local rope gate has the
// original closed appearance and its colliders move with the visible ropes.
public sealed class BraxObozWejscieRingu : MonoBehaviour
{
    public Transform przed, za, skrzydlo;
    public float katOtwarcia = -100f;
    BraxObozLiga liga;
    float kat, otwarteDo;
    public bool Otwarte => !skrzydlo || Mathf.Abs(kat - katOtwarcia) < 3f;
    public void PodtrzymajOtwarcie() { otwarteDo = Time.time + 3f; }
    void Start() { liga = FindFirstObjectByType<BraxObozLiga>(); }
    void Update()
    {
        if (!skrzydlo) return;
        bool blisko = false;
        if (liga)
            for (int i = 0; i < BraxObozPlan.Liga.N; i++)
            {
                var actor = liga.Aktor(i); if (!actor) continue;
                var v = actor.position - skrzydlo.position;
                if (Mathf.Abs(v.y) < 3f && Vector3.ProjectOnPlane(v, Vector3.up).sqrMagnitude < 5f) { blisko = true; break; }
            }
        if (blisko) PodtrzymajOtwarcie();
        float cel = Time.time < otwarteDo ? katOtwarcia : 0f;
        kat = Mathf.MoveTowards(kat, cel, 105f * Time.deltaTime);
        skrzydlo.localRotation = Quaternion.Euler(0f, kat, 0f);
    }
}
