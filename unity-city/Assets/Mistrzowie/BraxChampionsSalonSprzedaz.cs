using System.Collections.Generic;
using System;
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
        int i = Indeks(plik); if (i < 0 || BraxGaraz.Ma(Id(i)) || !MoznaDostarczyc(i, true)) return false;
        if (!BraxGaraz.Kup(Id(i), nazwy[i], ceny[i])) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3.5f); return false; }
        Konfiguracje()[plik] = new[] { lakier, felga, rozmiar, zacisk }; ZapiszKonfiguracje();
        if (odebrane.TryGetValue(Id(i), out var stare) && stare) Destroy(stare);
        odebrane.Remove(Id(i));
        Dostarcz(i);
        BraxChampionsGry.Pokaz("KUPIONE · " + nazwy[i] + " W TWOJEJ KONFIGURACJI · " + BraxPortfel.Kwota(ceny[i]) + " · ODBIÓR NA PARKINGU SALONU, MIEJSCE " + (i + 2), 4.5f);
        Debug.Log("BRAXHORN_SALON konfiguracja " + plik + " lakier=" + lakier + " felgi=" + felga + " rozmiar=" + rozmiar + " zaciski=" + zacisk);
        return true;
    }
    BraxChampionsKonfigurator.Model ModelKatalogu(string plik)
    {
        if (konfigurator && konfigurator.modele != null)
            foreach (var m in konfigurator.modele)
                if (m != null && m.plik == plik && m.korzen) return m;
        return null;
    }

    bool MoznaDostarczyc(int i, bool zKatalogu)
    {
        if (i >= 0 && i < nazwy.Length && i < ceny.Length && ceny[i] >= 0 && i < odbior.Length && odbior[i] &&
            (ModelKatalogu(pliki[i]) != null || (!zKatalogu && i < auta.Length && auta[i]))) return true;
        BraxChampionsGry.Pokaz("AUTO CHWILOWO NIEDOSTĘPNE", 3f);
        return false;
    }
    string Id(int i) => "SALON | " + pliki[i];

    void OnEnable() { BraxInterakcje.Dodaj(this); }
    void OnDisable() { BraxInterakcje.Usun(this); }
    void Start() { KolizjeEkspozycji(); for (int i = 0; i < auta.Length; i++) if (BraxGaraz.Ma(Id(i))) Dostarcz(i); }

    // 7.12 (owner, APK 95: "Auta już stoją dobrze ale kolizji nie mają"). The build gives every display car a box collider
    // on its root (the APK 94 build log: 11 of 11 cars placed) and nothing in the code takes it away - the cause was not
    // found in the code. So the salon checks its cars when it comes: a car without a working box (none, switched off, a
    // trigger, or smaller than a car) gets one round its body, and what was found goes to the owner's log (ZGŁOŚ) - the
    // next report says whether the boxes were there.
    public static int KolizjeByly, KolizjeDodane;
    void KolizjeEkspozycji()
    {
        KolizjeByly = KolizjeDodane = 0;
        foreach (var t in auta)
        {
            if (!t) continue;
            BoxCollider dobry = null;
            foreach (var b in t.GetComponents<BoxCollider>())
                if (b.enabled && !b.isTrigger && b.size.x > .8f * skala && b.size.y > .5f * skala && b.size.z > 2.5f * skala) { dobry = b; break; }
            if (dobry) { KolizjeByly++; continue; }
            // the body's box in the car's own frame, from its renderers' own boxes (a car turned on its stand stays tight)
            Bounds o = default; bool any = false;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                var lb = r.localBounds; var m = t.worldToLocalMatrix * r.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var p = m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f, (k & 4) == 0 ? -1f : 1f)));
                    if (!any) { o = new Bounds(p, Vector3.zero); any = true; } else o.Encapsulate(p);
                }
            }
            if (!any) continue;
            foreach (var b in t.GetComponents<BoxCollider>()) if (!b.isTrigger) Destroy(b);
            var box = t.gameObject.AddComponent<BoxCollider>(); box.center = o.center; box.size = o.size;
            KolizjeDodane++;
        }
        BraxStartLog.Etap("8 salon · kolizje aut na ekspozycji: były " + KolizjeByly + ", dodane " + KolizjeDodane + " z " + auta.Length, false);
    }

    int Przy(Vector3 p)
    {
        int best = -1; float bd = float.MaxValue, r = 1.6f * skala;
        for (int i = 0; i < punkty.Length; i++)
        {
            // The configurator swaps display roots. Never sell the hidden car at its old spot.
            if (i >= auta.Length || !auta[i] || !auta[i].gameObject.activeInHierarchy) continue;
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
        if (!MoznaDostarczyc(i, false)) return true;
        if (BraxGaraz.Ma(Id(i))) { Dostarcz(i); BraxChampionsGry.Pokaz(nazwy[i] + " CZEKA NA PARKINGU SALONU · MIEJSCE " + (i + 2), 3f); return true; }
        if (!BraxGaraz.Kup(Id(i), nazwy[i], ceny[i])) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3.5f); return true; }
        Dostarcz(i);
        BraxChampionsGry.Pokaz("KUPIONE · " + nazwy[i] + " · " + BraxPortfel.Kwota(ceny[i]) + " · ODBIÓR NA PARKINGU SALONU, MIEJSCE " + (i + 2), 4f);
        return true;
    }

    // the bought car on its bay, ready to drive: a copy of the display car (shared meshes and materials) with the car's rig
    void Dostarcz(int i)
    {
        string id = Id(i);
        if (odebrane.TryGetValue(id, out var jest) && jest) return;
        var src = i < auta.Length ? auta[i] : null; var bay = i < odbior.Length ? odbior[i] : null;
        // a car bought at the configurator: the configurator's own copy of that model, then its configuration put on it
        var md = ModelKatalogu(pliki[i]);
        if (!Konfiguracje().TryGetValue(pliki[i], out var konf)) konf = new int[4];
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
        bool prawy = pliki[i] == "k88_bx10024";
        var seat = new GameObject(prawy ? "fotel kierowcy (prawy)" : "fotel kierowcy (lewy)").transform; seat.SetParent(kopia.transform, false);
        seat.localPosition = new Vector3((prawy ? 1f : -1f) * b.extents.x * .39f, b.min.y + Mathf.Clamp(b.size.y * .28f, .26f, .85f), b.extents.z * .14f);
        if (pliki[i] == "k6_bx10027") seat.localPosition = new Vector3(-.408f, .93f, .30f) * skala;   // 2.01: pickup - fotel wyżej niż w aucie sportowym (zmierzony w modelu)
        var wejscie = new GameObject("podejście do drzwi kierowcy").transform; wejscie.SetParent(kopia.transform, false);
        wejscie.localPosition = new Vector3(prawy ? b.max.x + .78f * skala : b.min.x - .78f * skala, b.min.y + .04f, seat.localPosition.z - .15f * skala);
        var kola = Kola(kopia.transform, b, i < kolaWzor.Length ? kolaWzor[i] : "", out var kierowane, out float rozstaw);
        var car = kopia.AddComponent<BraxChampionsCar>();
        car.bodyCollider = box; car.driverSeat = seat; car.doorApproach = wejscie; car.doorAxis = Vector3.down;
        var drzwi = kopia.GetComponentInChildren<BraxChampionsDrzwiSalonu>(true);
        if (drzwi)
        {
            drzwi.ZamknijNatychmiast();
            drzwi.enabled = false;
            car.doorHinge = drzwi.ZawiasKierowcy;
            if (drzwi.kanaly.Length > 0) car.drzwiModelu = drzwi;
            if (drzwi.tylnySilnik) car.doorAxis = Vector3.left;
            else if (prawy) car.doorAxis = Vector3.up;
        }
        car.wheelbase = rozstaw > .5f * skala ? rozstaw : 2.7f * skala; car.worldScale = skala;
        car.maxSpeed = 200f / 3.6f * skala; car.reverseMaxSpeed = 30f / 3.6f * skala;
        car.acceleration = 8.5f * skala; car.braking = 11f * skala; car.coastDecel = 4.5f * skala; car.interactionRadius = 3.8f * skala;
        var dzwiek = new GameObject("silnik (dźwięk 3D)").transform; dzwiek.SetParent(kopia.transform, false);
        dzwiek.localPosition = new Vector3(0f, b.min.y + b.size.y * .46f, b.max.z - b.size.z * .18f);
        car.engineAudioAnchor = dzwiek; car.engineIdleClip = silnikBieg; car.engineRevClip = silnikNiskie; car.engineHighClip = silnikWysokie;
        car.rollingWheels = kola; car.steeringWheels = kierowane;
        // Konstrukcja opony utrzymuje średnicę zewnętrzną przy zmianie obręczy 17–21".
        if (pliki[i] == "E7") car.promienToczenia = .397f;
        else if (pliki[i] == "GT4") car.promienToczenia = .358f;
        else if (pliki[i] == "k6_bx10027") car.promienToczenia = .448f;
        foreach (var t in kopia.GetComponentsInChildren<Transform>(true))           // 9.12: its own steering wheel turns
        {
            if (t.name == "BX_Kierownica") { car.kierownicaModelu = t; break; }
            if (t.name != "Steering" || !t.parent) continue;
            if (pliki[i] == "E7" || pliki[i] == "GT4")
            {
                // GLB ma początek zespołu Steering w piaście. Po odbiciu X przez glTFast
                // oś kolumny ku przodowi samochodu to (+X, -Y, 0) w układzie rodzica.
                var os = new GameObject("Oś kolumny kierownicy").transform;
                os.SetParent(t.parent, false);
                os.localPosition = t.localPosition;
                os.localRotation = Quaternion.LookRotation(new Vector3(.9758183f, -.2185833f, 0f), Vector3.up);
                t.SetParent(os, true);
                car.kierownicaModelu = os;
                break;
            }
            if (t.parent.name == pliki[i] + " | GLB") car.kierownicaModelu = t;
        }
        kopia.SetActive(true);
        odebrane[id] = kopia;
        BraxChampionsObszary.Trzymane.Add(gameObject.scene.name);
        Debug.Log("BRAXHORN_SALON odbiór " + nazwy[i] + " na miejscu " + (i + 2) + " · koła " + kola.Length + " · salon trzymany w pamięci");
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
        var blok = new MaterialPropertyBlock();
        bool seryjny = lakier == 0 || !kf.MaLakier(lakier);
        foreach (var (x, g) in lak)
        {
            var ms = x.sharedMaterials;
            if (g < 0 || g >= ms.Length || !ms[g]) continue;
            var mat = ms[g];
            Color fabryczny = mat.HasProperty(Kolor) ? mat.GetColor(Kolor) : Color.white;
            x.GetPropertyBlock(blok, g);
            BraxChampionsLakierSalonu.Ustaw(blok, mat, seryjny ? fabryczny : kf.KolorLakieru(lakier), seryjny);
            x.SetPropertyBlock(blok, g);
        }
        foreach (var (x, g) in zac)
        {
            var ms = x.sharedMaterials;
            if (g < 0 || g >= ms.Length || !ms[g] || !ms[g].HasProperty(Kolor)) continue;
            x.GetPropertyBlock(blok, g);
            blok.SetColor(Kolor, zacisk > 0 && zacisk < BraxChampionsKonfigurator.ZaciskiKolory.Length
                ? BraxChampionsKonfigurator.ZaciskiKolory[zacisk] : ms[g].GetColor(Kolor));
            x.SetPropertyBlock(blok, g);
        }
        // the player's nick on its plates
        string nick = BraxTablica.Nick;
        if (!string.IsNullOrEmpty(nick) && kf.tablica && tab.Count > 0)
        {
            var tex = BraxTablica.Zrob(kf.tablica.bytes, nick);
            if (tex) foreach (var (x, g) in tab) { if (g < 0 || g >= x.sharedMaterials.Length) continue; x.GetPropertyBlock(blok, g); blok.SetTexture(GlownaTekstura, tex); x.SetPropertyBlock(blok, g); }
        }
    }
    static readonly int Kolor = Shader.PropertyToID("_Color");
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

    // Preserve the original wheel assemblies and the selected rim/tyre meshes. Template sets
    // remain beneath disabled parents. The bought car itself is inactive while its rig is fitted.
    static Transform[] Kola(Transform root, Bounds car, string wzor, out Transform[] kierowane, out float rozstaw)
    {
        var czesci = new List<Transform>[4];
        var granice = new Bounds[4];
        for (int i = 0; i < czesci.Length; i++) czesci[i] = new List<Transform>();

        void Zbierz(Transform t)
        {
            if (!t.gameObject.activeSelf) return;
            bool oryginal = !string.IsNullOrEmpty(wzor) && t.name.IndexOf(wzor, StringComparison.OrdinalIgnoreCase) >= 0;
            bool zKodu = t.name.StartsWith("felga ", StringComparison.OrdinalIgnoreCase) ||
                         t.name.StartsWith("opona ", StringComparison.OrdinalIgnoreCase);
            if (oryginal || zKodu)
            {
                bool maGeometrie = false;
                Bounds b = default;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled || !WidocznyDo(r.transform, t)) continue;
                    var box = Lokalne(r, root);
                    if (maGeometrie) b.Encapsulate(box); else { b = box; maGeometrie = true; }
                }
                if (!maGeometrie) return;
                int i = (b.center.z > car.center.z ? 0 : 2) + (b.center.x < car.center.x ? 0 : 1);
                if (czesci[i].Count == 0) granice[i] = b; else granice[i].Encapsulate(b);
                czesci[i].Add(t);
                return;
            }
            foreach (Transform child in t) Zbierz(child);
        }

        foreach (Transform child in root) Zbierz(child);
        var obrotowe = new List<Transform>(4);
        var skret = new List<Transform>(2);
        for (int i = 0; i < czesci.Length; i++)
        {
            if (czesci[i].Count == 0) continue;
            var mocowanie = new GameObject("Piasta " + i).transform;
            mocowanie.SetParent(root, false);
            mocowanie.localPosition = granice[i].center;
            var obrot = mocowanie;
            if (i < 2)
            {
                skret.Add(mocowanie);
                if (wzor == "Wheel_")
                {
                    string nazwa = i == 0 ? "Brake_FL" : "Brake_FR";
                    foreach (var b in root.GetComponentsInChildren<Transform>(true))
                        if (b.name == nazwa || b.name == (i == 0 ? "Caliper_FL" : "Caliper_FR")) { b.SetParent(mocowanie, true); break; }
                }
                obrot = new GameObject("Obrót koła").transform;
                obrot.SetParent(mocowanie, false);
            }
            foreach (var czesc in czesci[i]) czesc.SetParent(obrot, true);
            obrotowe.Add(obrot);
        }
        kierowane = skret.ToArray();
        rozstaw = obrotowe.Count == 4 ? .5f * (granice[0].center.z + granice[1].center.z - granice[2].center.z - granice[3].center.z) : 0f;
        return obrotowe.ToArray();
    }

    static bool WidocznyDo(Transform t, Transform stop)
    {
        for (var p = t; p && p != stop; p = p.parent) if (!p.gameObject.activeSelf) return false;
        return true;
    }

    static Bounds Lokalne(Renderer r, Transform root)
    {
        var b = r.localBounds;
        var m = root.worldToLocalMatrix * r.localToWorldMatrix;
        var res = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
            res.Encapsulate(m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z)));
        return res;
    }
}
