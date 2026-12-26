using UnityEngine;

// Compatibility adapter retaining the P1 component name and Unity GUID.
// All real water-entry logic is in the shared BraxSwimmingZone, usable in
// every BRAXHORN CITY region. No P1-only player animation or physics code.
// 16.11 (owner "zanurkuję"): the region's zone also gives the dive - while NURKUJ is held (BraxChampionsPodWoda) it hands
// the player the surface lowered by the dive depth through the shared public EnterSwimmingZone; the shared buoyancy does
// the rest. It also tells BraxChampionsPodWoda where the water is (the veil when the camera is under the surface).
public sealed class BraxChampionsPoolSwimVolume : BraxSwimmingZone
{
    // Zero zachowuje prostokątne strefy. Promień podawany w jednostkach świata.
    public float promienNiecki;
    public bool WObrysie(Vector3 p, float margines = 0f)
    {
        if (promienNiecki <= 0f) return true;
        var d = p - transform.position;
        float r = Mathf.Max(0f, promienNiecki + margines);
        return d.x*d.x + d.z*d.z < r*r;
    }

    bool PrzyWodzie(Collider other)
    {
        if (promienNiecki <= 0f) return true;
        var gracz = other.GetComponentInParent<BraxGymPlayer>();
        if (!gracz) return false;
        if (WObrysie(gracz.transform.position, -.02f)) return true;
        gracz.ExitSwimmingZone(this.Numer());
        return false;
    }

    BoxCollider pudlo;
    internal Bounds Obszar => pudlo ? pudlo.bounds : new Bounds(transform.position, Vector3.zero);

    protected override void Awake() { base.Awake(); pudlo = GetComponent<BoxCollider>(); }
    void OnEnable() { if (!BraxChampionsPodWoda.Strefy.Contains(this)) BraxChampionsPodWoda.Strefy.Add(this); }
    void OnDisable() { BraxChampionsPodWoda.Strefy.Remove(this); }

    // 26.12: w basenach i w morzu stoi mnóstwo rzeczy (łodzie, ludzie, meble); raz sprawdzone, że to nie gracz, nie są już pytane co krok fizyki (3 ms na klatkę)
    static readonly System.Collections.Generic.HashSet<Collider> obce = new System.Collections.Generic.HashSet<Collider>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Czysc() => obce.Clear();
    static bool Gracza(Collider c) { if (obce.Contains(c)) return false; if (c.GetComponentInParent<BraxGymPlayer>()) return true; obce.Add(c); return false; }

    protected override void OnTriggerEnter(Collider other) { if (!Gracza(other) || !PrzyWodzie(other)) return; base.OnTriggerEnter(other); Nurek(other); }
    protected override void OnTriggerStay(Collider other) { if (!Gracza(other) || !PrzyWodzie(other)) return; base.OnTriggerStay(other); Nurek(other); }

    void Nurek(Collider other)
    {
        if (!allowsSwimming || !waterSurface) return;
        var p = other.GetComponent<BraxGymPlayer>();
        if (!p) p = other.GetComponentInParent<BraxGymPlayer>();
        if (!p || !p.Swimming) return;
        BraxChampionsPodWoda.PlywaDo = Time.time + .3f;
        if (BraxChampionsPodWoda.Glebokosc > 0f) p.EnterSwimmingZone(this.Numer(), waterSurface.position.y - BraxChampionsPodWoda.Glebokosc);
    }
}
