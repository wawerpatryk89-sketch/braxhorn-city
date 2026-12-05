using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

// MIASTO MISTRZÓW — KUPNO AUTA W SALONIE BRAXHORN AUTO PREMIUM (właściciel 5.12: „Auto Braxhorn ... też płatne i to sporo”,
// „w salonie nie ma tych aut, co wymieniłeś, one stoją przed areną tymczasowo dla mnie do poruszania się”). Jak w prawdziwym
// salonie i w dużych grach:
//  - przy każdym aucie na wystawie (z prawej, z lewej jest jego opis) AKCJA: KUP · MODEL · CENA — zapłata z portfela
//    (BraxPortfel), auto zapisane jako Twoje (BraxGaraz) na zawsze;
//  - ODBIÓR: kupione auto czeka na parkingu klientów salonu, na swoim miejscu (rząd zachodni, przodem do alejki), gotowe do
//    jazdy — ten sam model, co na wystawie (te same siatki i materiały, bez drugiej kopii w pamięci), z kołami, które się
//    toczą, fotelem kierowcy z lewej i drzwiami jak auta z parkingu areny; przy każdym uruchomieniu gry stoi tam znowu;
//  - póki na świecie jest odebrane auto, salon (jego scena) zostaje wczytany (BraxChampionsObszary.Trzymane) — auto korzysta
//    z jego modeli; auta przed areną zostają wolne do jazdy (tymczasowe, właściciela).
public sealed class BraxChampionsSalonSprzedaz : MonoBehaviour, IBraxInterakcja
{
    public Transform[] auta = new Transform[0];          // the display cars' roots
    public Transform[] kolaKodu = new Transform[0];      // the code wheels of a body without its own (or null)
    public string[] nazwy = new string[0], pliki = new string[0], opisy = new string[0], kolaWzor = new string[0];
    public long[] ceny = new long[0];
    public Vector3[] punkty = new Vector3[0];            // where the buyer stands at each car (world)
    public Transform[] odbior = new Transform[0];        // its bay on the customers' car park
    public float skala = 1f;
    public AudioClip silnikBieg, silnikNiskie, silnikWysokie;

    static readonly Dictionary<string, GameObject> odebrane = new Dictionary<string, GameObject>();
    static readonly Regex Kolo = new Regex(@"wheel|tire|tyre|(^|[^t])rim|felga|opona", RegexOptions.IgnoreCase);
    static readonly Regex NieKolo = new Regex(@"steer|caliper|zacisk|trim|brake|emissive|znaczek", RegexOptions.IgnoreCase);

    string Id(int i) => "SALON | " + pliki[i];

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }
    void Start() { for (int i = 0; i < auta.Length; i++) if (BraxGaraz.Ma(Id(i))) Dostarcz(i); }

    int Przy(Vector3 p)
    {
        int best = -1; float bd = float.MaxValue, r = 1.6f * skala;
        for (int i = 0; i < punkty.Length; i++)
        {
            var d = p - punkty[i]; if (Mathf.Abs(d.y) > 2f * skala) continue; d.y = 0f;
            float m = d.magnitude; if (m < r && m < bd) { bd = m; best = i; }
        }
        return best;
    }

    public string Kontekst(Vector3 p)
    {
        int i = Przy(p); if (i < 0) return "";
        return BraxGaraz.Ma(Id(i)) ? nazwy[i] + " · TWOJE · ODBIÓR NA PARKINGU SALONU" : "KUP · " + nazwy[i] + " · " + BraxPortfel.Kwota(ceny[i]);
    }

    public bool Wykonaj(Vector3 p)
    {
        int i = Przy(p); if (i < 0) return false;
        if (BraxGaraz.Ma(Id(i))) { Dostarcz(i); BraxChampionsGry.Pokaz(nazwy[i] + " CZEKA NA PARKINGU SALONU · MIEJSCE " + (i + 3), 3f); return true; }
        if (!BraxGaraz.Kup(Id(i), nazwy[i], ceny[i])) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3.5f); return true; }
        Dostarcz(i);
        BraxChampionsGry.Pokaz("KUPIONE · " + nazwy[i] + " · " + BraxPortfel.Kwota(ceny[i]) + " · ODBIÓR NA PARKINGU SALONU, MIEJSCE " + (i + 3), 4f);
        return true;
    }

    // the bought car on its bay, ready to drive: a copy of the display car (shared meshes and materials) with the car's rig
    void Dostarcz(int i)
    {
        string id = Id(i);
        if (odebrane.TryGetValue(id, out var jest) && jest) return;
        var src = i < auta.Length ? auta[i] : null; var bay = i < odbior.Length ? odbior[i] : null;
        if (!src || !bay) { Debug.LogWarning("BRAXHORN_SALON odbiór " + id + ": brak auta albo miejsca"); return; }
        var kopia = Instantiate(src.gameObject, bay.position, bay.rotation);       // the active scene (the main one): it goes everywhere
        kopia.SetActive(false);
        kopia.name = "SALON KUPIONE | " + nazwy[i] + " | WORKING joystick vehicle";
        foreach (var c in kopia.GetComponentsInChildren<BraxChampionsObrot>(true)) Destroy(c);
        if (i < kolaKodu.Length && kolaKodu[i])
        {
            var k = Instantiate(kolaKodu[i].gameObject, kopia.transform);
            k.transform.localPosition = Vector3.zero; k.transform.localRotation = Quaternion.identity; k.SetActive(true);
        }
        var box = kopia.GetComponent<BoxCollider>();
        if (!box) { box = kopia.AddComponent<BoxCollider>(); box.center = Vector3.up * .7f * skala; box.size = new Vector3(1.9f, 1.4f, 4.6f) * skala; }
        var b = new Bounds(box.center, box.size);
        var rb = kopia.GetComponent<Rigidbody>(); if (!rb) rb = kopia.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.Interpolate;
        // the driver on the LEFT (every BRAXHORN body has its wheel there), the door's approach beside it
        var seat = new GameObject("fotel kierowcy (lewy)").transform; seat.SetParent(kopia.transform, false);
        seat.localPosition = new Vector3(-b.extents.x * .39f, b.min.y + Mathf.Clamp(b.size.y * .28f, .26f, .85f), b.extents.z * .14f);
        var wejscie = new GameObject("podejście do drzwi kierowcy").transform; wejscie.SetParent(kopia.transform, false);
        wejscie.localPosition = new Vector3(b.min.x - .78f * skala, b.min.y + .04f, seat.localPosition.z - .15f * skala);
        var kola = Kola(kopia.transform, b, i < kolaWzor.Length ? kolaWzor[i] : "", out float rozstaw);
        var car = kopia.AddComponent<BraxChampionsCar>();
        car.bodyCollider = box; car.driverSeat = seat; car.doorApproach = wejscie; car.doorHinge = null; car.doorAxis = Vector3.left;
        car.wheelbase = rozstaw > .5f * skala ? rozstaw : 2.7f * skala; car.worldScale = skala;
        car.maxSpeed = 200f / 3.6f * skala; car.reverseMaxSpeed = 30f / 3.6f * skala;
        car.acceleration = 8.5f * skala; car.braking = 11f * skala; car.coastDecel = 4.5f * skala; car.interactionRadius = 3.8f * skala;
        var dzwiek = new GameObject("silnik (dźwięk 3D)").transform; dzwiek.SetParent(kopia.transform, false);
        dzwiek.localPosition = new Vector3(0f, b.min.y + b.size.y * .46f, b.max.z - b.size.z * .18f);
        car.engineAudioAnchor = dzwiek; car.engineIdleClip = silnikBieg; car.engineRevClip = silnikNiskie; car.engineHighClip = silnikWysokie;
        car.rollingWheels = kola; car.steeringWheels = new Transform[0];
        kopia.SetActive(true);
        odebrane[id] = kopia;
        BraxChampionsObszary.Trzymane.Add(gameObject.scene.name);
        Debug.Log("BRAXHORN_SALON odbiór " + nazwy[i] + " na miejscu " + (i + 3) + " · koła " + kola.Length + " · salon trzymany w pamięci");
    }

    // one pivot per axle at the centre of its round wheel parts (the parts move under it keeping their place) - the
    // A1 collection cars' way (BraxChampionsKolekcjaAut), here at run time
    Transform[] Kola(Transform root, Bounds car, string wzor, out float rozstaw)
    {
        var przod = new List<(Renderer r, Bounds b)>(); var tyl = new List<(Renderer r, Bounds b)>();
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            string s = Sciezka(r.transform, root);
            bool kolo = (wzor.Length > 0 && s.Contains(wzor)) || Kolo.IsMatch(s);
            if (!kolo || NieKolo.IsMatch(s)) continue;
            var bb = Lokalne(r, root); float d = Mathf.Max(bb.size.y, bb.size.z);
            if (d < .04f * car.size.y || Mathf.Abs(bb.size.y - bb.size.z) > .25f * d || bb.center.y > car.min.y + .55f * car.size.y) continue;
            (bb.center.z > car.center.z ? przod : tyl).Add((r, bb));
        }
        var piwoty = new List<Transform>(); float zp = float.NaN, zt = float.NaN;
        foreach (var (lista, front) in new[] { (przod, true), (tyl, false) })
        {
            if (lista.Count == 0) continue;
            var u = lista[0].b; foreach (var x in lista) u.Encapsulate(x.b);
            var piv = new GameObject(front ? "KOŁA PRZÓD | oś" : "KOŁA TYŁ | oś").transform;
            piv.SetParent(root, false); piv.localPosition = new Vector3(car.center.x, u.center.y, u.center.z); piv.localRotation = Quaternion.identity;
            foreach (var x in lista) if (x.r.transform != piv) x.r.transform.SetParent(piv, true);
            piwoty.Add(piv); if (front) zp = u.center.z; else zt = u.center.z;
        }
        rozstaw = float.IsNaN(zp) || float.IsNaN(zt) ? 0f : Mathf.Abs(zp - zt);
        return piwoty.ToArray();
    }
    static string Sciezka(Transform t, Transform stop)
    {
        var s = new List<string>();
        for (var x = t; x && x != stop; x = x.parent) s.Add(x.name);
        return string.Join("/", s);
    }
    static Bounds Lokalne(Renderer r, Transform root)
    {
        var b = r.bounds; var res = new Bounds(root.InverseTransformPoint(b.min), Vector3.zero);
        for (int i = 0; i < 8; i++)
            res.Encapsulate(root.InverseTransformPoint(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z)));
        return res;
    }
}
