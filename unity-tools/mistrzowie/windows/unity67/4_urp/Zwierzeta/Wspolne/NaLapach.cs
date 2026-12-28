// TYGRYSY NA LAPACH (wlasciciel, 28.12.2026, 22:45: "tygrysy bawia sie razem, gdzies tam jade jeepem, widze, ze tygrysy sie bawia, wiesz, tak na lapach"). Dwa staja na zadnich lapach piers w piers, boksuja przednimi,
// opadaja, przysiadaja i znowu. Zabawa, nie walka: krotkie warkniecia, zadnych ugryzien. Wchodzi ze sceny "boks na lapach" (TygrysDzien) albo od Rezysera.
#if BRAX_WINDOWS
using UnityEngine;

public sealed class NaLapach : MonoBehaviour
{
    enum E { Schodza, Wstaja, Boks, Opadaja, Przerwa } E e; Zwierze a, b; float od, ile, S, krec, nastG, wys; int rund; Vector3 sr, os; bool prowadziA;
    public static bool Trwa(Zwierze z) { return z && z.GetComponent<NaLapach>(); }
    public static bool Zacznij(Zwierze a, Zwierze b, int rund = 0)
    {
        if (!a || !b || a == b || !a.postawa || !b.postawa || Trwa(a) || Trwa(b) || a.mozg == null || b.mozg == null || Mathf.Abs(a.transform.position.y - b.transform.position.y) > .9f * a.Skala) return false;
        var n = a.gameObject.AddComponent<NaLapach>(); n.a = a; n.b = b; n.S = a.Skala; n.rund = rund > 0 ? rund : Random.Range(3, 6); n.krec = Random.Range(14f, 30f) * (Random.value < .5f ? 1f : -1f); foreach (var z in new[] { a, b }) { z.mozg.Komenda = true; z.NaAucie = true; z.Rozkaz("Stoi", 60f, .2f); } n.Nowy(E.Schodza, .5f); return true;
    }
    void Nowy(E n, float t) { e = n; od = Time.time; ile = t; }
    void Ustaw(Zwierze z, Vector3 p, Vector3 d, Vector3 na, float dt)
    {
        d.y = 0f; p.y = z.transform.position.y; p.y = Mathf.Lerp(p.y, z.GruntY(p), 1f - Mathf.Exp(-dt * 12f)); z.transform.SetPositionAndRotation(p, d.sqrMagnitude > .001f ? Quaternion.RotateTowards(z.transform.rotation, Quaternion.LookRotation(d), 300f * dt) : z.transform.rotation); z.postawa.PatrzNa = na + Vector3.up * (.9f + .75f * wys) * S; z.postawa.Patrz = .9f;
    }
    void LateUpdate()
    {
        float dt = Time.deltaTime, T = Time.time - od; if (dt <= 0f) return; if (!a || !b || !a.mozg_Zyje || !b.mozg_Zyje || !a.isActiveAndEnabled || !b.isActiveAndEnabled) { Destroy(this); return; }
        // czlowiek podszedl: koniec zabawy, kazdy wraca do swoich spraw
        if (Natura.GraczPieszo && (Natura.Gracz - a.transform.position).sqrMagnitude < 144f * S * S) { Destroy(this); return; }
        var pa = a.transform.position; var pb = b.transform.position; if (os == Vector3.zero) { os = pb - pa; os.y = 0f; os = os.sqrMagnitude < .01f ? a.transform.forward : os.normalized; sr = (pa + pb) * .5f; }
        float nisko = a.Przod + b.Przod + .30f * S, stojac = -.12f * S; /* na dwoch lapach tulow cofa sie nad zadnie stopy, wiec srodki prawie sie schodza, a piersi dzieli lapa */ float cel = e == E.Wstaja || e == E.Boks ? 1f : 0f; wys = Mathf.MoveTowards(wys, cel, dt / .55f); float w = Mathf.SmoothStep(0f, 1f, wys), odst = Mathf.Lerp(nisko, stojac, w); if (e != E.Schodza) os = Quaternion.Euler(0f, krec * dt * (e == E.Boks ? 1f : .35f), 0f) * os;
        float pch = e == E.Boks ? Mathf.Sin(Time.time * 3.1f) * .10f * S : 0f; var ca = sr - os * (odst * .5f) + os * pch; var cb = sr + os * (odst * .5f) + os * pch; float v = (e == E.Schodza ? 1.6f : 4.2f) * S * dt; Ustaw(a, Vector3.MoveTowards(new Vector3(pa.x, 0f, pa.z), new Vector3(ca.x, 0f, ca.z), v), os, pb, dt); Ustaw(b, Vector3.MoveTowards(new Vector3(pb.x, 0f, pb.z), new Vector3(cb.x, 0f, cb.z), v), -os, pa, dt);
        // jeden wstaje troche wczesniej, drugi odpowiada
        a.postawa.Deba = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(wys * 1.25f - (prowadziA ? 0f : .25f))); b.postawa.Deba = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(wys * 1.25f - (prowadziA ? .25f : 0f))); a.postawa.OgonGora = b.postawa.OgonGora = .45f;
        if (Time.time > nastG) { nastG = Time.time + Random.Range(.9f, 2.1f); if (e == E.Boks) (Random.value < .5f ? a : b).GlosZ(Random.value < .6f ? "Warczenie" : "Syk", .55f); else if (Random.value < .4f) (Random.value < .5f ? a : b).GlosZ("Pomruk", .5f); }
        if (e == E.Przerwa) { var k = prowadziA ? a : b; k.postawa.Uklon = T < ile * .6f ? .85f : 0f; k.postawa.Przysiad = T > ile * .6f ? .8f : 0f; } else { a.postawa.Uklon = b.postawa.Uklon = 0f; a.postawa.Przysiad = b.postawa.Przysiad = 0f; }
        if (T < ile) return; switch (e) { case E.Schodza: Nowy(E.Wstaja, .55f); break; case E.Wstaja: Nowy(E.Boks, Random.Range(1.6f, 3.4f)); break; case E.Boks: Nowy(E.Opadaja, .7f); break; case E.Opadaja: a.GlosZ("Lup", .5f); if (--rund <= 0) { Destroy(this); return; } prowadziA = Random.value < .5f; Nowy(E.Przerwa, Random.Range(.8f, 1.9f)); break; default: Nowy(E.Wstaja, .55f); break; }
    }
    void OnDisable() { Destroy(this); }
    void OnDestroy() { foreach (var z in new[] { a, b }) { if (!z) continue; z.NaAucie = false; if (z.postawa) { z.postawa.Deba = 0f; z.postawa.Zeruj(); } if (z.mozg != null) z.mozg.Luz(); } }
}
#endif
