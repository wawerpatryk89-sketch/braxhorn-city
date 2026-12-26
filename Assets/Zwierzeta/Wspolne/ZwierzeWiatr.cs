// Wiatr na siersci i piorach. Rusza koscmi Wiatr_* (koncowki kepek), lotkami, sterowkami i ogonem. Zadnych shaderow.
// Bierze wiatr z kierunkowej strefy WindZone na scenie, a gdy jej nie ma, z pola "wiatr". Dolicza ped powietrza przy ruchu.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(200)]
public class ZwierzeWiatr : MonoBehaviour
{
    [Tooltip("Wiatr w m/s, gdy na scenie nie ma WindZone. 2 = lekki, 8 = mocny, 15 = wichura")] public Vector3 wiatr = new Vector3(2f, 0f, 1f);
    [Tooltip("Puste = pierwsza kierunkowa strefa na scenie")] public WindZone strefa;
    [Tooltip("Ile m/s daje Main = 1 w WindZone")] public float metryNaSekunde = 5f;
    [Range(0f, 2f)] public float moc = 1f;
    [Tooltip("Wychylenie koncowek w milimetrach: glowa, szyja, tulow, konczyny, ogon")] public float glowa = 3f, szyja = 6f, tulow = 10f, konczyny = 7f, ogon = 8f;
    [Tooltip("Dalej od kamery wiatr sie nie liczy")] public float zasieg = 30f;

    class Kosc { public Transform o; public int nr, rodzaj; public float amp; public Vector3 p0; public Quaternion baza, ostatnia; public bool byla; }
    readonly List<Kosc> kosci = new List<Kosc>(); Vector3 poprzednio, ped; float t;

    float Amp(string r)
    {
        if (r.StartsWith("Glowa")) return glowa; if (r.StartsWith("Szyja")) return szyja; if (r.StartsWith("Ogon")) return ogon;
        if (r.StartsWith("Klatka") || r.StartsWith("Ledzwie") || r.StartsWith("Miednica") || r.StartsWith("Lopatka")) return tulow; return konczyny;
    }

    void Start()
    {
        int n = 0;
        foreach (var o in GetComponentsInChildren<Transform>(true))
        {
            var k = new Kosc { o = o, nr = ++n, p0 = o.localPosition }; string s = o.name;
            if (s.StartsWith("Wiatr_")) { k.rodzaj = 1; k.amp = Amp(o.parent.name) * .001f; }
            else if (s.StartsWith("Lotka")) { k.rodzaj = 2; k.amp = s.StartsWith("Lotka2_") || s.StartsWith("Lotka3_") ? 3.2f : 2.2f; }
            else if (s.StartsWith("Sterowka")) { k.rodzaj = 2; k.amp = 2.4f; }
            else if (s == "Ogon") { k.rodzaj = 3; k.amp = 6f; }
            else if (s.StartsWith("Ogon")) { k.rodzaj = 3; k.amp = .9f; }
            else continue;
            kosci.Add(k);
        }
        if (!strefa) foreach (var g in SceneManager.GetActiveScene().GetRootGameObjects()) { foreach (var z in g.GetComponentsInChildren<WindZone>()) if (z.mode == WindZoneMode.Directional) { strefa = z; break; } if (strefa) break; }
        poprzednio = transform.position; t = Random.value * 50f;
    }

    static float Szum(float x, float y) { return Mathf.Clamp01(Mathf.PerlinNoise(x, y * 7.31f + .37f) * 1.5f - .25f); }

    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0f) return; t += dt;
        ped = Vector3.Lerp(ped, Vector3.ClampMagnitude((transform.position - poprzednio) / dt, 20f), Mathf.Clamp01(dt * 8f)); poprzednio = transform.position;
        var cam = Camera.main; if (cam && (cam.transform.position - transform.position).sqrMagnitude > zasieg * zasieg) return;
        Vector3 w = strefa ? strefa.transform.forward * metryNaSekunde * (strefa.windMain + strefa.windPulseMagnitude * Mathf.Sin(t * 6.283f * Mathf.Max(strefa.windPulseFrequency, .01f))) : wiatr;
        w -= ped; float s = w.magnitude, q = moc * s * s / (s * s + 49f); Vector3 e = s > .01f ? w / s : Vector3.forward;
        foreach (var c in kosci)
        {
            var o = c.o; if (c.byla && o.localRotation == c.ostatnia) o.localRotation = c.baza; else c.baza = o.localRotation;      // animacja nie zapisala kosci: cofnij wlasny obrot
            Vector3 l = Quaternion.Inverse(o.rotation) * e; float wzdluz = Vector3.Dot(o.position, e);                                // Y kosci biegnie wzdluz wlosa, Z odstaje od ciala
            float powiew = Szum(t * .55f - wzdluz * .8f, 3f) * .65f + Szum(t * (1.2f + s * .35f) - wzdluz * 9f, 7f) * .35f, drg = Szum(t * (5f + s * .55f), c.nr) * 2f - 1f;
            float stroszy = .16f + .84f * Mathf.Max(0f, -l.y) + .30f * Mathf.Max(0f, l.z);                                            // wiatr pod wlos stroszy, z wlosem kladzie
            if (c.rodzaj == 1)
            {
                float unos = Mathf.Max(0f, c.amp * q * (stroszy * (.35f + .9f * powiew) + .26f * drg));
                o.localPosition = c.p0 + c.baza * new Vector3(c.amp * q * (.45f * l.x * (.5f + .5f * powiew) + .16f * drg), -unos * .25f, unos);
            }
            else if (c.rodzaj == 2)
                o.localRotation = c.baza * Quaternion.AngleAxis(Mathf.Max(c.amp * q * (stroszy * powiew + .30f * drg), -.2f), Vector3.right) * Quaternion.AngleAxis(-c.amp * q * (.5f * l.x * powiew + .2f * drg), Vector3.forward);
            else
                o.localRotation = c.baza * Quaternion.AngleAxis(c.amp * q * (.35f * stroszy * powiew + .12f * drg), Vector3.right) * Quaternion.AngleAxis(-c.amp * q * (l.x * (.4f + .6f * powiew) + .15f * drg), Vector3.forward);
            c.ostatnia = o.localRotation; c.byla = true;
        }
    }
}
