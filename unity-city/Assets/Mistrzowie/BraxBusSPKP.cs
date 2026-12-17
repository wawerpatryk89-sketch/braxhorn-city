using System;
using UnityEngine;

// Dwa egzemplarze BX 10003. Rezerwacja dla przyszłego systemu służb.
// Bez dostawcy uprawnień bus jest zamknięty. Żadna postać nie otrzymuje tu roli.
[DisallowMultipleComponent]
public sealed class BraxBusSPKP : MonoBehaviour
{
    public Transform[] drzwi;
    public Transform[] fotele;
    public BraxChampionsCar autoSPKP;
    public static Func<BraxGymPlayer,bool> SprawdzRole { private get; set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSesji() { SprawdzRole = null; }

    public static bool Moze(BraxGymPlayer p)
    {
        return p && p.isActiveAndEnabled && !p.Martwy && SprawdzRole != null && SprawdzRole(p);
    }

    // Oryginalne 49 próbek BX10003, 24 Hz. Zamknięcie jest dokładnym odwróceniem otwarcia.
    // Po obrocie do osi miasta +X oznacza prawą stronę, -Z tył. Metry przed skalowaniem.
    static readonly Vector3[] Tor = {
        new Vector3(0.00000000f, 0f, -0.00000000f),
        new Vector3(0.00421053f, 0f, -0.00113299f),
        new Vector3(0.01558518f, 0f, -0.00421900f),
        new Vector3(0.03223872f, 0f, -0.00878854f),
        new Vector3(0.05228591f, 0f, -0.01437213f),
        new Vector3(0.07384121f, 0f, -0.02050032f),
        new Vector3(0.09501958f, 0f, -0.02670361f),
        new Vector3(0.11432159f, 0f, -0.03325357f),
        new Vector3(0.13014662f, 0f, -0.04368661f),
        new Vector3(0.14045680f, 0f, -0.05790864f),
        new Vector3(0.14395857f, 0f, -0.07518397f),
        new Vector3(0.14611268f, 0f, -0.09536155f),
        new Vector3(0.14832783f, 0f, -0.11974128f),
        new Vector3(0.15045154f, 0f, -0.14817835f),
        new Vector3(0.15233135f, 0f, -0.18040659f),
        new Vector3(0.15381479f, 0f, -0.21615975f),
        new Vector3(0.15474963f, 0f, -0.25517154f),
        new Vector3(0.15499997f, 0f, -0.29717577f),
        new Vector3(0.15499997f, 0f, -0.34190625f),
        new Vector3(0.15499997f, 0f, -0.38909674f),
        new Vector3(0.15499997f, 0f, -0.43848091f),
        new Vector3(0.15499997f, 0f, -0.48979264f),
        new Vector3(0.15499997f, 0f, -0.54276562f),
        new Vector3(0.15499997f, 0f, -0.59713370f),
        new Vector3(0.15499997f, 0f, -0.65263057f),
        new Vector3(0.15499997f, 0f, -0.70899004f),
        new Vector3(0.15499997f, 0f, -0.76594591f),
        new Vector3(0.15499997f, 0f, -0.82323182f),
        new Vector3(0.15499997f, 0f, -0.88058162f),
        new Vector3(0.15499997f, 0f, -0.93772912f),
        new Vector3(0.15499997f, 0f, -0.99440813f),
        new Vector3(0.15499997f, 0f, -1.05035222f),
        new Vector3(0.15499997f, 0f, -1.10529542f),
        new Vector3(0.15499997f, 0f, -1.15897119f),
        new Vector3(0.15499997f, 0f, -1.21111357f),
        new Vector3(0.15499997f, 0f, -1.26145625f),
        new Vector3(0.15499997f, 0f, -1.30973291f),
        new Vector3(0.15499997f, 0f, -1.35567737f),
        new Vector3(0.15499997f, 0f, -1.39902341f),
        new Vector3(0.15499997f, 0f, -1.43950486f),
        new Vector3(0.15499997f, 0f, -1.47685540f),
        new Vector3(0.15499997f, 0f, -1.51080883f),
        new Vector3(0.15499997f, 0f, -1.54109883f),
        new Vector3(0.15499997f, 0f, -1.56745934f),
        new Vector3(0.15499997f, 0f, -1.58962405f),
        new Vector3(0.15499997f, 0f, -1.60732663f),
        new Vector3(0.15499997f, 0f, -1.62030101f),
        new Vector3(0.15499997f, 0f, -1.62828088f),
        new Vector3(0.15499997f, 0f, -1.63100004f),
    };
    public static Vector3 Przesuniecie(float sekundy)
    {
        float k = Mathf.Clamp(sekundy*24f, 0f, Tor.Length-1);
        int i = Mathf.Min(Tor.Length-2, Mathf.FloorToInt(k));
        return Vector3.Lerp(Tor[i], Tor[i+1], k-i);
    }

    float czas;
    bool otworz;
    public bool Zamkniete => czas <= 0f && !otworz;
    public bool Otwarte => czas >= 2f && otworz;
    public bool Gotowy => isActiveAndEnabled && autoSPKP && drzwi != null && drzwi.Length == 2
        && drzwi[0] && drzwi[1] && fotele != null && fotele.Length == 7;

    public bool PrzyDrzwiach(Vector3 pozycja)
    {
        if (!Gotowy || autoSPKP.Driver || autoSPKP.Transitioning || Mathf.Abs(autoSPKP.Speed) > .02f) return false;
        Vector3 p = transform.InverseTransformPoint(pozycja) / autoSPKP.worldScale;
        return p.x > 1.14f && p.x < 2.55f && Mathf.Abs(p.y) < 1.3f && p.z > -1.1f && p.z < .64f;
    }

    public bool Przelacz(BraxGymPlayer p)
    {
        if (!Moze(p) || p.seat || p.vessel || p.championsCar || !PrzyDrzwiach(p.transform.position)) return false;
        otworz = !otworz;
        return true;
    }

    // Fotele są kotwami dla późniejszego scenariusza. Nie rejestrujemy ich jako ławek miejskich.
    public Transform Fotel(BraxGymPlayer p, int nr)
    {
        if (!Moze(p) || !Otwarte || !PrzyDrzwiach(p.transform.position)
            || nr < 0 || nr >= fotele.Length || p.seat || p.vessel || p.championsCar) return null;
        return fotele[nr];
    }

    void Update()
    {
        if (!Gotowy) return;
        if (autoSPKP.Driver || autoSPKP.Transitioning || Mathf.Abs(autoSPKP.Speed) > .02f) otworz = false;
        float cel = otworz ? 2f : 0f;
        if (czas == cel) return;
        czas = Mathf.MoveTowards(czas, cel, Time.deltaTime);
        Ustaw();
    }

    void Ustaw()
    {
        Vector3 ruch = Przesuniecie(czas) * autoSPKP.worldScale;
        foreach (var d in drzwi) if (d) d.localPosition = ruch;
    }

    void OnDisable()
    {
        czas = 0f; otworz = false;
        if (autoSPKP && drzwi != null) Ustaw();
    }
}
