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
//    z jego modeli; auta przed areną zostają wolne do jazdy (tymczasowe, właściciela);
//  - 5.12 KUPNO Z KONFIGURATORA (jak w dużych grach: konfigurujesz, potem kupujesz to, co skonfigurowałeś): przy ekranie
//    konfiguratora KUP · CENA (potwierdzenie drugim dotknięciem) kupuje wybrany model w wybranym lakierze, z wybranymi felgami
//    i rozmiarem, kolorem zacisków i tablicą z nickiem; konfiguracja zapisana w telefonie razem z autem, na parkingu salonu
//    czeka dokładnie takie auto (kopia auta konfiguratora, niewybrane felgi i opony wyjęte) — przy każdym uruchomieniu gry.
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
    public BraxChampionsKonfigurator konfigurator;        // 5.12 its cars (the configured ones are bought as configured)

    static readonly Dictionary<string, GameObject> odebrane = new Dictionary<string, GameObject>();
    // the configuration of each car bought at the configurator: plik -> paint, rims, size, calipers (the screen's indices)
    const string KluczKonfig = "braxhorn_salon_konfiguracje";
    static Dictionary<string, int[]> konfiguracje;
    static Dictionary<string, int[]> Konfiguracje()
    {
        if (konfiguracje != null) return konfiguracje;
        konfiguracje = new Dictionary<string, int[]>();
        foreach (var s in PlayerPrefs.GetString(KluczKonfig, "").Split('\n'))
        {
            var p = s.Split('\t'); if (p.Length != 5) continue;
            var v = new int[4]; bool ok = true;
            for (int k = 0; k < 4; k++) ok &= int.TryParse(p[k + 1], out v[k]);
            if (ok && p[0].Length > 0) konfiguracje[p[0]] = v;
        }
        return konfiguracje;
    }
    static void ZapiszKonfiguracje()
    {
        var linie = new List<string>();
        foreach (var kv in Konfiguracje()) linie.Add(kv.Key + "\t" + string.Join("\t", kv.Value));
        PlayerPrefs.SetString(KluczKonfig, string.Join("\n", linie)); PlayerPrefs.Save();
    }
    int Indeks(string plik) { for (int i = 0; i < pliki.Length; i++) if (pliki[i] == plik) return i; return -1; }
    /// <summary>The salon's price of the model (plik); -1 when it is not for sale here.</summary>
    public long Cena(string plik) { int i = Indeks(plik); return i >= 0 && i < ceny.Length ? ceny[i] : -1; }
    public bool Ma(string plik) { int i = Indeks(plik); return i >= 0 && BraxGaraz.Ma(Id(i)); }
    /// <summary>Buys the model as the configurator shows it (paint, rims, size, calipers: its indices) and puts that car on
    /// its bay; false when it is not for sale, already the player's, or the money is short (BRAK ŚRODKÓW on the screen).</summary>
    public bool KupZKonfiguratora(string plik, int lakier, int felga, int rozmiar, int zacisk)
    {
        int i = Indeks(plik); if (i < 0 || BraxGaraz.Ma(Id(i))) return false;
        if (!BraxGaraz.Kup(Id(i), nazwy[i], ceny[i])) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3.5f); return false; }
        Konfiguracje()[plik] = new[] { lakier, felga, rozmiar, zacisk }; ZapiszKonfiguracje();
        if (odebrane.TryGetValue(Id(i), out var stare) && stare) Destroy(stare);
        odebrane.Remove(Id(i));
        Dostarcz(i);
        BraxChampionsGry.Pokaz("KUPIONE · " + nazwy[i] + " W TWOJEJ KONFIGURACJI · " + BraxPortfel.Kwota(ceny[i]) + " · ODBIÓR NA PARKINGU SALONU, MIEJSCE " + (i + 3), 4.5f);
        Debug.Log("BRAXHORN_SALON konfiguracja " + plik + " lakier=" + lakier + " felgi=" + felga + " rozmiar=" + rozmiar + " zaciski=" + zacisk);
        return true;
    }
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
        // a car bought at the configurator: the configurator's own copy of that model, then its configuration put on it
        BraxChampionsKonfigurator.Model md = null; int[] konf = null;
        if (konfigurator && konfigurator.modele != null && Konfiguracje().TryGetValue(pliki[i], out konf))
            foreach (var m in konfigurator.modele) if (m != null && m.plik == pliki[i] && m.korzen) { md = m; break; }
        if (md != null) src = md.korzen.transform;
        if (!src || !bay) { Debug.LogWarning("BRAXHORN_SALON odbiór " + id + ": brak auta albo miejsca"); return; }
        var kopia = Instantiate(src.gameObject, bay.position, bay.rotation);       // the active scene (the main one): it goes everywhere
        kopia.SetActive(false);
        kopia.name = "SALON KUPIONE | " + nazwy[i] + " | WORKING joystick vehicle";
        foreach (var c in kopia.GetComponentsInChildren<BraxChampionsObrot>(true)) Destroy(c);
        if (md != null) Skonfiguruj(md, kopia.transform, konf);
        else if (i < kolaKodu.Length && kolaKodu[i])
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

    // the configured car: the configurator's model copied with everything on it, then the configuration put on the copy - the
    // paint and the calipers' colour (a property block on their slots: the shared materials untouched), the nick on the plates,
    // the chosen rims at the chosen size with their tyres; the other designs' and sizes' sets are taken out of the copy (never
    // drawn, never taken for its wheels), the car's own rims stay only when it keeps them
    void Skonfiguruj(BraxChampionsKonfigurator.Model md, Transform kopia, int[] konf)
    {
        var kf = konfigurator; var zrodlo = md.korzen.transform;
        int lakier = konf[0], felga = konf[1], rozmiar = konf[2], zacisk = konf[3];
        Renderer Ren(Renderer wzor) { var t = wzor ? Odpowiednik(wzor.transform, zrodlo, kopia) : null; return t ? t.GetComponent<Renderer>() : null; }
        Transform Tr(GameObject wzor) => wzor ? Odpowiednik(wzor.transform, zrodlo, kopia) : null;
        // everything found first: taking the unchosen sets out changes the children's order
        var lak = new List<(Renderer, int)>(); var zac = new List<(Renderer, int)>(); var tab = new List<(Renderer, int)>(); var wlasne = new List<Renderer>();
        for (int n = 0; n < Mathf.Min(md.nadwozie.Length, md.gniazda.Length); n++) { var x = Ren(md.nadwozie[n]); if (x) lak.Add((x, md.gniazda[n])); }
        for (int n = 0; n < Mathf.Min(md.zaciski.Length, md.zaciskiGniazda.Length); n++) { var x = Ren(md.zaciski[n]); if (x) zac.Add((x, md.zaciskiGniazda[n])); }
        for (int n = 0; n < Mathf.Min(md.tablice.Length, md.tabliceGniazda.Length); n++) { var x = Ren(md.tablice[n]); if (x) tab.Add((x, md.tabliceGniazda[n])); }
        foreach (var w0 in md.felgaWlasna) { var x = Ren(w0); if (x) wlasne.Add(x); }
        var felgi = new Transform[md.felgiGrupy.Length]; for (int n = 0; n < felgi.Length; n++) felgi[n] = Tr(md.felgiGrupy[n]);
        var opony = new Transform[md.oponyGrupy.Length]; for (int n = 0; n < opony.Length; n++) opony[n] = Tr(md.oponyGrupy[n]);
        int[] cale = kf.cale ?? new int[0];
        felga = felgi.Length > 1 ? Mathf.Clamp(felga, 0, felgi.Length - 1) : 0;
        rozmiar = Mathf.Clamp(rozmiar, 0, Mathf.Max(0, Mathf.Min(opony.Length, cale.Length) - 1));
        // the rims and the tyres
        foreach (var x in wlasne) x.enabled = felga == 0;
        for (int n = 1; n < felgi.Length; n++)
        {
            if (!felgi[n]) continue;
            if (n == felga)
            {
                felgi[n].gameObject.SetActive(true);
                if (rozmiar < cale.Length) for (int c = 0; c < felgi[n].childCount; c++) felgi[n].GetChild(c).localScale = Vector3.one * (cale[rozmiar] / 19f);
            }
            else Wyjmij(felgi[n]);
        }
        for (int s = 0; s < opony.Length; s++)
        {
            if (!opony[s]) continue;
            if (felga > 0 && s == rozmiar) opony[s].gameObject.SetActive(true); else Wyjmij(opony[s]);
        }
        // the paint and the calipers (index 0: the car's own - nothing put on it)
        var blok = new MaterialPropertyBlock(); int kolor = Shader.PropertyToID("_Color");
        if (lakier > 0 && kf.lakiery != null && lakier < kf.lakiery.Length)
            foreach (var (x, g) in lak) { if (g < 0 || g >= x.sharedMaterials.Length) continue; x.GetPropertyBlock(blok, g); blok.SetColor(kolor, kf.lakiery[lakier]); x.SetPropertyBlock(blok, g); }
        if (zacisk > 0 && zacisk < BraxChampionsKonfigurator.ZaciskiKolory.Length)
            foreach (var (x, g) in zac) { if (g < 0 || g >= x.sharedMaterials.Length) continue; x.GetPropertyBlock(blok, g); blok.SetColor(kolor, BraxChampionsKonfigurator.ZaciskiKolory[zacisk]); x.SetPropertyBlock(blok, g); }
        // the player's nick on its plates
        string nick = BraxTablica.Nick;
        if (!string.IsNullOrEmpty(nick) && kf.tablica && tab.Count > 0)
        {
            var tex = BraxTablica.Zrob(kf.tablica.bytes, nick);
            if (tex) foreach (var (x, g) in tab) { if (g < 0 || g >= x.sharedMaterials.Length) continue; x.GetPropertyBlock(blok, g); blok.SetTexture(GlownaTekstura, tex); x.SetPropertyBlock(blok, g); }
        }
    }
    static readonly int GlownaTekstura = Shader.PropertyToID("_MainTex");
    // a set taken out of the copy: switched off first (it never shows for the frame before it goes)
    static void Wyjmij(Transform t) { t.gameObject.SetActive(false); t.SetParent(null, false); Destroy(t.gameObject); }
    // the same node in a copy (its path of child indices from the root)
    static Transform Odpowiednik(Transform t, Transform korzen, Transform kopia)
    {
        var droga = new List<int>(); var x = t;
        for (; x && x != korzen; x = x.parent) droga.Add(x.GetSiblingIndex());
        if (x != korzen) return null;
        var y = kopia;
        for (int n = droga.Count - 1; n >= 0 && y; n--) y = droga[n] < y.childCount ? y.GetChild(droga[n]) : null;
        return y;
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
