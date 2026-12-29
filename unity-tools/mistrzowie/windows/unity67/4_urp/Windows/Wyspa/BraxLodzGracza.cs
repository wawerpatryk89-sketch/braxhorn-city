#if BRAX_WINDOWS
using UnityEngine;

/// <summary>ŁÓDKA, KTÓRĄ PŁYNIE GRACZ (właściciel 29.12.2026, 01:49: „czy łódką się da popłynąć”). Jazdę, wsiadanie i wysiadanie robi BraxVessel, tak jak przy łodziach w mieście. Tutaj jest silnik z długim wałem i ślad piany za rufą.</summary>
[RequireComponent(typeof(BraxVessel)), DisallowMultipleComponent]
public sealed class BraxLodzGracza : MonoBehaviour
{
    public Material piana; public Transform sruba; public float K = 1.2944444f; BraxVessel lodz; ParticleSystem slad; AudioSource silnik; float moc;
    void OnEnable() { lodz = GetComponent<BraxVessel>(); if (!slad) slad = BraxLodzMM.Slad(transform, piana, K); if (!silnik) silnik = BraxLodzMM.Silnik(transform, K, 1); }
    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0f || !lodz) return; bool jedzie = lodz.Occupied; float v = Mathf.Abs(lodz.Speed) / K; moc = Mathf.MoveTowards(moc, jedzie ? 1f : 0f, dt * 1.6f);
        if (silnik) { bool gra = moc > .02f; silnik.volume = moc * Mathf.Lerp(.34f, .85f, Mathf.Clamp01(v / 5f)); silnik.pitch = Mathf.Lerp(.80f, 1.18f, Mathf.Clamp01(v / 6f)); if (gra != silnik.isPlaying) { if (gra) silnik.Play(); else silnik.Stop(); } }
        if (slad) { var e = slad.emission; e.rateOverTimeMultiplier = lodz.Speed > .4f ? 34f * Mathf.Clamp01(v / 3f) : 0f; } if (sruba && moc > .02f) sruba.Rotate(0f, 0f, 900f * dt * moc, Space.Self);
    }
}
#endif
