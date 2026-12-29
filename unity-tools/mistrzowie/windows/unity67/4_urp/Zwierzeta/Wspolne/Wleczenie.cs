// ZDOBYCZ W CIEN (charaktery zwierzat, tygrys, p. 4: "Zdobycz ciagnie w cien"; wlasciciel 29.12.2026, 14:46: "jak poluja, ma byc wszystko widoczne").
// Tygrys lapie za kark, idzie nisko z uchylonym pyskiem, a zdobycz jedzie po ziemi za jego pyskiem i trzyma sie z boku, zeby nie wchodzila mu pod lapy.
using UnityEngine;

[DefaultExecutionOrder(130)]
public sealed class Wleczenie : MonoBehaviour
{
    Zwierze z, co; float od, ile, bok, dl; Quaternion rel; Vector3 dokad; bool koniec;
    public static bool Zacznij(Zwierze z, Zwierze co, Vector3 dokad)
    {
        if (!z || !co || !z.postawa || z.GetComponent<Wleczenie>()) return false; var w = z.gameObject.AddComponent<Wleczenie>(); w.z = z; w.co = co; w.dokad = dokad; w.od = Time.time; w.dl = co.Przod * .72f; w.ile = Mathf.Clamp(Vector3.Distance(z.transform.position, dokad) / (.5f * z.Skala) + 4f, 8f, 40f);
        w.bok = Vector3.Dot(co.transform.position - z.transform.position, z.transform.right) < 0f ? -1f : 1f; w.rel = Quaternion.Inverse(Quaternion.Euler(0f, co.transform.eulerAngles.y, 0f)) * co.transform.rotation; z.RozkazIdz(dokad, false, .55f); return true;
    }
    public static bool Trwa(Zwierze z) { return z && z.GetComponent<Wleczenie>(); }
    void LateUpdate()
    {
        if (koniec) return; float t = Time.time - od; if (!z || !co || !z.mozg_Zyje || z.Stan != "Chodzi" && t > 1f || t > ile || Vector3.Distance(z.transform.position, dokad) < 1f * z.Skala) { Skoncz(); return; }
        var p = z.postawa; p.SzyjaDol = .62f; p.Pysk01 = .42f; p.Przysiad = 0f; p.Uszy = -.4f; p.Patrz = 0f; float w = Mathf.Clamp01(t / .7f);
        // kark zdobyczy przy pysku, tulow jak przyczepa: ciagnie sie za karkiem, ale nie blizej niz 40 stopni od osi tygrysa
        var h = p.Pysk; var k = co.transform.position - h; k.y = 0f; var tyl = -z.transform.forward; k = k.sqrMagnitude < .01f ? tyl : k.normalized; float a = Vector3.SignedAngle(tyl, k, Vector3.up), min = 40f; float zn = -bok; if (a * zn < min) a = Mathf.MoveTowards(a, zn * min, 50f * Time.deltaTime); k = Quaternion.Euler(0f, a, 0f) * tyl;
        var c = h + k * dl; c = Vector3.Lerp(co.transform.position, c, w); c.y = Mathf.Lerp(co.transform.position.y, z.GruntY(c) + (co.transform.position.y - z.GruntY(co.transform.position)), .5f); co.transform.SetPositionAndRotation(c, Quaternion.Slerp(co.transform.rotation, Quaternion.LookRotation(-k) * rel, w * .5f));
    }
    void Skoncz() { koniec = true; if (z && z.postawa) { z.postawa.SzyjaDol = 0f; z.postawa.Pysk01 = 0f; z.postawa.Uszy = 0f; } Destroy(this); }
    void OnDisable() { if (!koniec) Skoncz(); }
}
