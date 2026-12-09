using UnityEngine;

// THE QUAD TRACK'S BIG SCREEN, LIVE (owner 9.12.2026 13:24-13:26: "stara pikselowa tablica ma być usunięta ... Kamery ustawimy na
// torze i będzie można oglądać przejazd tam. Jak będę jechał ... Widzowie będą mogli patrzeć i będą mogli oglądać tam na bieżąco
// trasę", "Na drugiej tablicy można tak zrobić?", "Tak samo start będzie pokazywać ta tablica", "Dobry pomysł"; 13:26 "mamy ten
// taras u góry, tam też można by było ... coś dać, żeby można było oglądać ... żeby nie było za ciężko na telefon, ale zrób jak
// najlepiej"). Where the race board's pixels were, the live picture of the track's TV cameras on their poles: the start's camera
// (the gate) while nobody rides or the race counts down, else the camera nearest the ridden quad, its head turning after it and
// zooming to it - cut no sooner than 2.5 s after the last cut, as a director does; the VIP terrace's screen shows the same.
// For a phone: ONE picture for every screen (512 x 256), rendered by hand twelve times a second and only while a screen is on
// screen and near (the casino's monitoring does the same), the cameras themselves never on; their bodies' heads turn with them.
[DisallowMultipleComponent]
public sealed class BraxChampionsTelebim : MonoBehaviour
{
    public Renderer[] ekrany = new Renderer[0];          // the big screen, the terrace's screen
    public float[] zasiegi = new float[0];              // each screen's distance it is watched from (world units)
    public Camera[] kamery = new Camera[0];             // the trackside cameras, [0] the start's
    public BraxChampionsWyscig wyscig;
    public int szer = 512, wys = 256;
    public float klatek = 12f, ramka = 7f, ciecie = 2.5f;   // pictures a second; the frame's width on the rider (world units); a cut's least gap

    RenderTexture rt; Quaternion[] spoczynek = new Quaternion[0]; float[] fov = new float[0];
    int aktywna; float nastepna, ostatnieCiecie = -99f; Vector3 cel;

    void Start()
    {
        if (kamery.Length == 0 || ekrany.Length == 0) { enabled = false; return; }
        rt = new RenderTexture(szer, wys, 24, RenderTextureFormat.ARGB32) { name = "tor kładów telebim na żywo" };
        foreach (var e in ekrany)
        {
            if (!e) continue;
            var m = new Material(e.sharedMaterial) { name = e.sharedMaterial.name + " (na żywo)" };
            m.mainTexture = rt; if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", rt);
            e.sharedMaterial = m;
        }
        spoczynek = new Quaternion[kamery.Length]; fov = new float[kamery.Length];
        for (int i = 0; i < kamery.Length; i++)
        {
            if (!kamery[i]) continue;
            kamery[i].enabled = false; kamery[i].targetTexture = rt;
            spoczynek[i] = kamery[i].transform.rotation; fov[i] = kamery[i].fieldOfView;
        }
        if (kamery[0]) kamery[0].Render();                                    // the start's picture from the first frame
    }

    bool Ogladany()
    {
        var oko = Camera.main; if (!oko) return false;
        for (int i = 0; i < ekrany.Length; i++)
        {
            if (!ekrany[i] || !ekrany[i].isVisible) continue;
            float z = i < zasiegi.Length ? zasiegi[i] : 300f;
            if ((oko.transform.position - ekrany[i].transform.position).sqrMagnitude < z * z) return true;
        }
        return false;
    }

    void LateUpdate()
    {
        if (!rt || Time.time < nastepna || !Ogladany()) return;
        nastepna = Time.time + 1f / klatek;
        Rezyseruj();
        var k = kamery[aktywna]; if (k) k.Render();
    }

    /// <summary>Which camera, where it looks.</summary>
    void Rezyseruj()
    {
        var klad = BraxChampionsKlad.Jedzie;
        if (!klad || (wyscig && wyscig.Odlicza))
        {
            // the start: its camera at rest on the gate
            if (aktywna != 0) { Spocznij(aktywna); aktywna = 0; ostatnieCiecie = Time.time; }
            var s = kamery[0]; if (s) { s.transform.rotation = Quaternion.Slerp(s.transform.rotation, spoczynek[0], .25f); s.fieldOfView = Mathf.Lerp(s.fieldOfView, fov[0], .25f); }
            return;
        }
        var p = klad.transform.position + Vector3.up * .8f * (ramka / 7f);
        // the nearest camera (a cut no sooner than 2.5 s after the last, and only to one clearly nearer)
        int best = aktywna; float bd = Odl(aktywna, p);
        for (int i = 0; i < kamery.Length; i++) { float d = Odl(i, p); if (d < bd * .8f) { bd = d; best = i; } }
        if (best != aktywna && Time.time - ostatnieCiecie >= ciecie) { Spocznij(aktywna); aktywna = best; ostatnieCiecie = Time.time; cel = p; }
        var cam = kamery[aktywna]; if (!cam) return;
        cel = Vector3.Lerp(cel == Vector3.zero ? p : cel, p, .45f);
        var kier = cel - cam.transform.position; if (kier.sqrMagnitude < .01f) return;
        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(kier.normalized, Vector3.up), .35f);
        // the zoom: the frame about 7 m wide (x K) on the rider, between a tele and a wide shot
        float naFov = 2f * Mathf.Atan(ramka * .5f / Mathf.Max(1f, kier.magnitude)) * Mathf.Rad2Deg;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Clamp(naFov, 9f, 55f), .3f);
    }
    float Odl(int i, Vector3 p) => kamery[i] ? (kamery[i].transform.position - p).sqrMagnitude : float.MaxValue;
    void Spocznij(int i) { if (i < kamery.Length && kamery[i]) { kamery[i].transform.rotation = spoczynek[i]; kamery[i].fieldOfView = fov[i]; } }

    void OnDestroy() { if (rt) { rt.Release(); Destroy(rt); } }
}
