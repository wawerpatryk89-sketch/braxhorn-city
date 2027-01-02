#if BRAX_WINDOWS
// WSIADANIE DO KAŻDEGO AUTA W GRZE. Składnik wisi na samochodzie. Sam mierzy auto (klamka, drzwi, próg, dach, fotel, kierownica, cała bryła),
// liczy ruch dla tej postaci w tle i puszcza go na BraxCialo. Drzwi otwierają się dokładnie tak, jak prowadzi je dłoń.
// Nic tu nie jest wpisane dla konkretnego modelu. Drzwi mogą się otwierać w bok, do góry albo po skosie: liczy się tylko oś, którą auto już ma.
// Gdy auto nie ma osobnych drzwi z przodu na zawiasie (przesuwane, otwierane od tyłu, zlane z karoserią), Dla() zwraca null albo Niemozliwe = true i zostaje dotychczasowe wsiadanie.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using W3 = BraxAutoRuch.W3;

// 5400: po BraxCialo (5300), bo na końcu klatki dłonie idą za skręconą kierownicą
[DefaultExecutionOrder(5400), DisallowMultipleComponent]
public sealed class BraxAutoWsiadanie : MonoBehaviour
{
    [Tooltip("oś drzwi z przodu; przy drzwiach zamkniętych")] public Transform drzwi; public Transform fotel, kierownica; [Tooltip("ile jednostek świata ma metr")] public float metr = 1f; public Vector3 os = Vector3.up; [Tooltip("klucz zapisanego pomiaru; puste = nazwa siatki drzwi")] public string klucz = "";
    Quaternion spoczynek; bool mamSpoczynek; BraxAutoRuch.Auto auto_; Task<BraxAutoRuch.Auto> mierzy; Vector3 zero; bool prawe, niemozliwe; float znak = 1f;

    sealed class Zlec { public Task<BraxAutoRuch.Wynik[]> t; public BraxAutoRuch.Czlowiek c; public BraxAutoRuch.Wynik[] w; public bool podane; }
    readonly Dictionary<string, Zlec> zlec = new Dictionary<string, Zlec>(); static readonly Dictionary<string, Task<BraxAutoRuch.Czlowiek>> ludzie = new Dictionary<string, Task<BraxAutoRuch.Czlowiek>>();

    /// <summary>Składnik dla auta gracza. Bierze zawias, fotel i kierownicę, które auto już ma.</summary>
    public static BraxAutoWsiadanie Dla(BraxChampionsCar a)
    {
        if (!a || !a.doorHinge || !a.driverSeat || a.doorAxis.sqrMagnitude < 1e-4f) return null; var w = a.GetComponent<BraxAutoWsiadanie>(); if (w) return w; var o = a.doorAxis.normalized;
        // auto z drzwiami nagranymi w modelu: oś bierze się z różnicy między zamkniętymi a otwartymi
        if (a.drzwiModelu) { var h = a.doorHinge; a.drzwiModelu.UstawKierowcy(0f); var q0 = h.localRotation; var p0 = h.position; a.drzwiModelu.UstawKierowcy(1f); var q1 = h.localRotation; var p1 = h.position; a.drzwiModelu.UstawKierowcy(0f); if ((p1 - p0).magnitude > .05f * a.worldScale) return null; if (Quaternion.Angle(q0, q1) > 20f) { (Quaternion.Inverse(q0) * q1).ToAngleAxis(out float kat, out o); } }
        w = a.gameObject.AddComponent<BraxAutoWsiadanie>(); w.drzwi = a.doorHinge; w.fotel = a.driverSeat; w.kierownica = a.kierownicaModelu; w.metr = Mathf.Max(.01f, a.worldScale) * a.transform.lossyScale.y; w.os = o; return w;
    }
    void Awake() => Spoczynek(); void Spoczynek() { if (!mamSpoczynek && drzwi) { spoczynek = drzwi.localRotation; mamSpoczynek = true; } }

    // ==================== pomiar ====================
    // układ auta: x przód, y góra, z od środka; drzwi zawsze po ujemnej stronie, więc prawe są odbite
    W3 DoAuta(Vector3 swiat) { var p = Quaternion.Inverse(transform.rotation) * (swiat - zero) / metr; return new W3(p.z, p.y, prawe ? -p.x : p.x); }
    public static bool Szyba(Material m) { if (!m) return false; var n = m.name.ToLowerInvariant(); if (n.Contains("red") || n.Contains("lamp") || n.Contains("light") || n.Contains("reflektor")) return false; return n.Contains("szyb") || n.Contains("szk") || n.Contains("glass") || n.Contains("window") || n.Contains("glaz") || m.renderQueue >= 2900; }
    sealed class Kawalek { public Vector3[] v; public int[] t; public bool szyba, drzwi; }

    /// <summary>Zbiera siatki auta przy zamkniętych drzwiach. W wątku głównym; samo liczenie idzie w tle.</summary>
    Task<BraxAutoRuch.Auto> Zmierz()
    {
        Spoczynek(); var l = new List<Kawalek>(); var bylo = drzwi.localRotation; drzwi.localRotation = spoczynek; var iq = Quaternion.Inverse(transform.rotation); var bez = new HashSet<Renderer>(); foreach (var g in GetComponentsInChildren<LODGroup>(true)) { var lo = g.GetLODs(); for (int i = 1; i < lo.Length; i++) foreach (var r in lo[i].renderers) if (r && Array.IndexOf(lo[0].renderers, r) < 0) bez.Add(r); }
        float dol = float.MaxValue; Vector3 mn = Vector3.one * 1e9f, mx = -mn; var wybrane = new List<MeshFilter>(); foreach (var f in GetComponentsInChildren<MeshFilter>(false))
        {
            var r = f.GetComponent<MeshRenderer>(); if (!r || !r.enabled || bez.Contains(r) || !f.sharedMesh || f.GetComponentInParent<BraxCialo>()) continue; wybrane.Add(f); var b = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { var p = iq * (f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))) - transform.position); mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); dol = Mathf.Min(dol, p.y); }
        }
        try
        {
            if (wybrane.Count == 0) { Nie("brak siatek"); return null; } var hz = iq * (drzwi.position - transform.position); var fo = iq * (fotel.position - transform.position); zero = transform.position + transform.rotation * new Vector3((mn.x + mx.x) * .5f, dol, (mn.z + mx.z) * .5f); prawe = hz.x > (mn.x + mx.x) * .5f; if (hz.z < fo.z) { Nie("zawias z tyłu drzwi"); return null; }
            foreach (var f in wybrane)
            {
                Vector3[] v; var s = f.sharedMesh; var mat = f.GetComponent<MeshRenderer>().sharedMaterials; bool dr = f.transform == drzwi || f.transform.IsChildOf(drzwi); if (!Siatka(s, out v, out var tr)) { Nie("siatka " + s.name + " nie do odczytania w grze; zrób pomiar w edytorze (BRAXHORN, Auta, Zmierz auta w scenie)"); return null; }
                var M = f.transform.localToWorldMatrix; var w = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) w[i] = M.MultiplyPoint3x4(v[i]); for (int i = 0; i < tr.Count; i++) l.Add(new Kawalek { v = w, t = tr[i], drzwi = dr, szyba = Szyba(mat.Length > 0 ? mat[Mathf.Min(i, mat.Length - 1)] : null) });
            }
        }
        finally { drzwi.localRotation = bylo; }
        var d = new BraxAutoPomiar.Dane { nazwa = name }; var za = DoAuta(drzwi.position); d.zawX = za.x; d.zawZ = za.z; d.pasZawiasu = za.y; W3? zGry = DoAuta(fotel.position); var oa = OsAuta(za);
        bool doGory = Math.Abs(oa.y) < .7; if (Math.Abs(oa.y) < .9986) { d.os = oa; d.zawY = za.y; d.pasZawiasu = doGory ? (double?)null : za.y; }
        if (kierownica) { var k = DoAuta(kierownica.position); var o = iq * kierownica.forward; if (o.z < 0f) o = -o; d.kierC = k; d.kierT = Mathf.Clamp(Mathf.Atan2(-o.y, new Vector2(o.x, o.z).magnitude) * Mathf.Rad2Deg, 5f, 62f); float r = 0f; foreach (var f in kierownica.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) { var e = Vector3.Scale(f.sharedMesh.bounds.extents, f.transform.lossyScale) / metr; r = Mathf.Max(r, Mathf.Max(Mathf.Abs(e.x), Mathf.Max(Mathf.Abs(e.y), Mathf.Abs(e.z)))); } if (r > .13f && r < .32f) d.kierR = r - .014f; }
        var rot = iq; var z0 = zero; float mt = metr; bool pr = prawe; string nz = name; return Task.Run(() =>
        {
            var b1 = new HashSet<(int, int, int)>(); var b2 = new HashSet<(int, int, int)>(); W3 P(Vector3 s) { var p = rot * (s - z0) / mt; return new W3(p.z, p.y, pr ? -p.x : p.x); }
            foreach (var k in l) { var w = new W3[k.v.Length]; for (int i = 0; i < w.Length; i++) w[i] = P(k.v[i]); for (int i = 0; i + 2 < k.t.Length; i += 3) BraxAutoPomiar.Trojkat(k.drzwi ? d.drzwi : d.reszta, k.drzwi ? b1 : b2, w[k.t[i]], w[k.t[i + 1]], w[k.t[i + 2]], k.szyba); }
            // oś drzwi do góry może leżeć gdziekolwiek w poprzek auta: punkt na niej bierze się przy blasze drzwi
            if (doGory) { var zd = new List<double>(); foreach (var p in d.drzwi) if (!p.szyba) zd.Add(p.z); zd.Sort(); double zs = zd[(int)(zd.Count * .1)] + .06; if (Math.Abs(oa.z) > .3) { double t = (zs - za.z) / oa.z; d.zawX = za.x + oa.x * t; d.zawY = za.y + oa.y * t; } d.zawZ = zs; }
            // fotel: najpierw z kształtu auta. Gdy punkt wpisany w grze leży gdzie indziej niż prawdziwy fotel, wygrywa kształt
            BraxAutoRuch.Auto sam = null; try { sam = BraxAutoPomiar.Zmierz(d); } catch (Exception) { } if (sam != null && sam.opis.Contains("fotel znaleziony") && (sam.opis.Contains("kierownica znaleziona") || sam.opis.Contains("kierownica z gry")) && (Math.Abs(sam.fotel.x - zGry.Value.x) > .14 || Math.Abs(sam.fotel.y - zGry.Value.y) > .14 || Math.Abs(sam.fotel.z - zGry.Value.z) > .14)) { sam.opis += ", punkt fotela w grze był " + Math.Round(100 * (zGry.Value.x - sam.fotel.x)) + " cm do przodu i " + Math.Round(100 * (zGry.Value.y - sam.fotel.y)) + " cm w górę od prawdziwego"; return sam; }
            d.fotel = zGry; return BraxAutoPomiar.Zmierz(d);
        });
    }
    // oś drzwi w układzie auta, ze znakiem takim, że kąt dodatni otwiera. Znak bierze się z prawdziwego obrotu drzwi w scenie, więc nie ma znaczenia, jak ustawiono oś w modelu
    W3 OsAuta(W3 za)
    {
        Znak(); var iq = Quaternion.Inverse(transform.rotation); var bylo = drzwi.localRotation; drzwi.localRotation = spoczynek; var v = iq * (drzwi.rotation * os.normalized); var tyl = drzwi.position + transform.rotation * (new Vector3(0f, .1f, -1f) * metr); var lok = drzwi.InverseTransformPoint(tyl); drzwi.localRotation = spoczynek * Quaternion.AngleAxis(znak * 30f, os); var po = DoAuta(drzwi.TransformPoint(lok)); drzwi.localRotation = bylo; var w = new W3(v.z, v.y, prawe ? -v.x : v.x); double l = Math.Sqrt(w.x * w.x + w.y * w.y + w.z * w.z); w = new W3(w.x / l, w.y / l, w.z / l);
        double Blad(W3 o) { var a = new BraxAutoRuch.Auto { os = o, zawX = za.x, zawY = za.y, zawZ = za.z }; var p = a.PoObrocie(30, DoAuta(tyl)); return (p.x - po.x) * (p.x - po.x) + (p.y - po.y) * (p.y - po.y) + (p.z - po.z) * (p.z - po.z); }
        var mw = new W3(-w.x, -w.y, -w.z); return Blad(w) <= Blad(mw) ? w : mw;
    }
    void Nie(string co) { niemozliwe = true; Debug.LogWarning("BRAX_AUTO " + name + ": " + co); }
    /// <summary>Odczyt siatki, której gra nie pozwala czytać. Podstawia go edytor.</summary>
    public static Func<Mesh, List<int[]>, Vector3[]> czytajWEdytorze;
    static bool Siatka(Mesh s, out Vector3[] v, out List<int[]> t) { t = new List<int[]>(); v = null; if (s.isReadable) { v = s.vertices; for (int i = 0; i < s.subMeshCount; i++) t.Add(s.GetTopology(i) == MeshTopology.Triangles ? s.GetTriangles(i) : new int[0]); return true; } if (czytajWEdytorze != null) { v = czytajWEdytorze(s, t); return v != null; } return false; }
    public string Klucz { get { if (klucz.Length > 0) return klucz; string n = name; int i = n.IndexOf("(Clone)", StringComparison.Ordinal); if (i > 0) n = n.Substring(0, i); var o = new System.Text.StringBuilder(); foreach (char c in n) o.Append(char.IsLetterOrDigit(c) ? c : '_'); return klucz = o.ToString(); } }
    /// <summary>Pomiar od razu, do zapisu z edytora.</summary>
    public BraxAutoRuch.Auto ZmierzTeraz() { var t = Zmierz(); return t?.Result; }

    void Zacznij()
    {
        if (niemozliwe || auto_ != null || mierzy != null || !drzwi || !fotel) return; Spoczynek(); var z = Resources.Load<TextAsset>("ZycieMM/Auta/" + Klucz);
        // zapis z edytora trzyma wymiary i bryłę; punkt zerowy i strona liczą się z tego samego ustawienia
        if (z) { var b = z.bytes; Ustaw(); mierzy = Task.Run(() => BraxAutoRuch.Auto.Czytaj(b)); } else mierzy = Zmierz();
    }
    // punkt zerowy auta: środek obrysu na ziemi, tak samo jak przy pomiarze
    void Ustaw() { var iq = Quaternion.Inverse(transform.rotation); Vector3 mn = Vector3.one * 1e9f, mx = -mn; var bez = new HashSet<Renderer>(); foreach (var g in GetComponentsInChildren<LODGroup>(true)) { var lo = g.GetLODs(); for (int i = 1; i < lo.Length; i++) foreach (var r in lo[i].renderers) if (r && Array.IndexOf(lo[0].renderers, r) < 0) bez.Add(r); } var bylo = drzwi.localRotation; drzwi.localRotation = spoczynek; foreach (var f in GetComponentsInChildren<MeshFilter>(false)) { var r = f.GetComponent<MeshRenderer>(); if (!r || !r.enabled || bez.Contains(r) || !f.sharedMesh || f.GetComponentInParent<BraxCialo>()) continue; var b = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { var p = iq * (f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))) - transform.position); mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); } } drzwi.localRotation = bylo; zero = transform.position + transform.rotation * new Vector3((mn.x + mx.x) * .5f, mn.y, (mn.z + mx.z) * .5f); prawe = (iq * (drzwi.position - transform.position)).x > (mn.x + mx.x) * .5f; }

    // ==================== postać ====================
    static Task<BraxAutoRuch.Czlowiek> Postac(string model) { if (ludzie.TryGetValue(model, out var t)) return t; var a = Resources.Load<TextAsset>("ZycieMM/Auto/" + model); if (!a) { Debug.LogWarning("BRAX_AUTO brak pliku postaci ZycieMM/Auto/" + model); return ludzie[model] = null; } var b = a.bytes; Resources.UnloadAsset(a); return ludzie[model] = Task.Run(() => BraxAutoRuch.Czlowiek.Czytaj(b)); }
    string Nazwa(string ruch, bool pas) => "auto_" + Klucz + (pas ? "P_" : "_") + ruch; static string K(BraxCialo c, bool pas) => c.model + (pas ? "|P" : "|K");

    /// <summary>Policz zawczasu, na przykład gdy gracz jest kilkanaście metrów od auta. Można wołać co klatkę.</summary>
    public void Przygotuj(BraxCialo c, bool pasazer = false)
    {
        if (niemozliwe || !c || !c.gotowe) return; Zacznij(); var k = K(c, pasazer); if (!zlec.TryGetValue(k, out var z)) zlec[k] = z = new Zlec(); if (z.podane) return;
        if (auto_ == null) { if (mierzy == null || !mierzy.IsCompleted) return; if (mierzy.IsFaulted) { Nie("pomiar: " + mierzy.Exception.GetBaseException().Message); return; } auto_ = mierzy.Result; if (auto_ == null) { niemozliwe = true; return; } Znak(); Debug.Log("BRAX_AUTO " + name + ": " + auto_.opis + ", klamka " + auto_.klamka.y.ToString("F2") + " m nad ziemią, próg " + auto_.prog.ToString("F2") + ", dach " + auto_.dachY.ToString("F2")); }
        if (z.t == null) { var p = Postac(c.model); if (p == null || !p.IsCompleted) return; if (p.IsFaulted) { Nie("postać " + c.model + ": " + p.Exception.GetBaseException().Message); return; } var a = auto_; var cz = p.Result.Wysokosc(c.biodraY * c.Skala / metr); z.c = cz; bool pr = prawe; z.t = Task.Run(() => BraxAutoRuch.Policz(cz, a, pasazer, pr)); return; }
        if (!z.t.IsCompleted) return; if (z.t.IsFaulted) { Nie("ruch: " + z.t.Exception.GetBaseException().Message); return; } z.w = z.t.Result; foreach (var r in z.w) BraxRuchy.Dodaj(c.model, Nazwa(r.nazwa, pasazer), Ruch(z.c, r)); BraxRuchy.Dodaj(c.model, Nazwa("stoi", pasazer), Stoi(BraxRuchy.R(c.model, Nazwa("wysiada", pasazer)))); z.podane = true;
    }
    static BraxRuchy.Ruch Ruch(BraxAutoRuch.Czlowiek c, BraxAutoRuch.Wynik r) { BraxAutoRuch.DoGry(c, r, out var q, out var h); var o = new BraxRuchy.Ruch { nazwa = r.nazwa, petla = r.petla, n = r.n, fps = (float)r.fps, q = q, h = new Vector3[r.n], stopa = new float[r.n] }; for (int i = 0; i < r.n; i++) { o.h[i] = new Vector3(h[i * 3], h[i * 3 + 1], h[i * 3 + 2]); o.stopa[i] = float.NaN; } return o; }
    // ostatnia poza po wyjściu, już względem nowego miejsca postaci: trzyma ją, aż gra włączy zwykłe stanie albo chód
    static BraxRuchy.Ruch Stoi(BraxRuchy.Ruch w) { int k = w.q.Length / w.n, a = (w.n - 1) * k; var o = new BraxRuchy.Ruch { nazwa = "stoi", petla = true, n = 2, fps = 30f, q = new short[2 * k], h = new[] { new Vector3(0f, w.h[w.n - 1].y, 0f), new Vector3(0f, w.h[w.n - 1].y, 0f) }, stopa = new[] { float.NaN, float.NaN } }; var b = Kwat(w.q, a); var f = b * Vector3.forward; f.y = 0f; var iy = Quaternion.Inverse(Quaternion.LookRotation(f.sqrMagnitude > 1e-6f ? f : Vector3.forward)); for (int j = 0; j < k; j += 4) { var x = iy * Kwat(w.q, a + j); for (int e = 0; e < 2; e++) { o.q[e * k + j] = (short)(x.x * 32767f); o.q[e * k + j + 1] = (short)(x.y * 32767f); o.q[e * k + j + 2] = (short)(x.z * 32767f); o.q[e * k + j + 3] = (short)(x.w * 32767f); } } return o; }
    static Quaternion Kwat(short[] q, int a) => new Quaternion(q[a] / 32767f, q[a + 1] / 32767f, q[a + 2] / 32767f, q[a + 3] / 32767f);
    /// <summary>true, gdy ruch jest policzony i można wsiadać; false, gdy jeszcze liczy albo gdy to auto się nie nadaje (Niemozliwe).</summary>
    public bool Gotowe(BraxCialo c, bool pasazer = false) { Przygotuj(c, pasazer); return zlec.TryGetValue(K(c, pasazer), out var z) && z.podane; } public bool Niemozliwe => niemozliwe;
    /// <summary>Ta postać nie ma pliku ZycieMM/Auto: nie ma na co czekać.</summary>
    public static bool BezPliku(BraxCialo c) => !c || ludzie.TryGetValue(c.model, out var t) && t == null;
    public IEnumerator Doczekaj(BraxCialo c, bool pasazer = false, float najdluzej = 4f) { for (float t = 0f; t < najdluzej && !niemozliwe && !Gotowe(c, pasazer) && !BezPliku(c); t += Time.unscaledDeltaTime) yield return null; }

    // ==================== drzwi ====================
    // w którą stronę obrót otwiera te drzwi: ich tylna krawędź ma odejść od auta
    void Znak() { var iq = Quaternion.Inverse(transform.rotation); var bok = transform.right * (prawe ? 1f : -1f); var tyl = transform.rotation * (Vector3.back * metr); var bylo = drzwi.localRotation; drzwi.localRotation = spoczynek; var lok = drzwi.InverseTransformPoint(drzwi.position + tyl); drzwi.localRotation = spoczynek * Quaternion.AngleAxis(20f, os); var ruch = drzwi.TransformPoint(lok) - drzwi.position - tyl; float d = Vector3.Dot(ruch, bok) + Vector3.Dot(ruch, transform.up); drzwi.localRotation = bylo; znak = d >= 0f ? 1f : -1f; }
    public void UstawDrzwi(float kat) => drzwi.localRotation = spoczynek * Quaternion.AngleAxis(znak * kat, os);
    static float Z(double[] t, float czas, float fps) { float x = Mathf.Clamp(czas * fps, 0f, t.Length - 1); int a = Mathf.Min((int)x, t.Length - 2); return Mathf.Lerp((float)t[a], (float)t[a + 1], x - a); }

    // ==================== granie ====================
    /// <summary>Gdzie i w którą stronę postać ma stanąć, zanim ruszy ruch wsiadania. Tam ją doprowadź zwykłym chodem.</summary>
    public Vector3 MiejsceStartu(BraxCialo c, out float yaw, bool pasazer = false) { var r = BraxRuchy.R(c.model, Nazwa("wsiada", pasazer)); var h = r.h[0]; var p = Korzen() + transform.rotation * (new Vector3(h.x, 0f, h.z) * (c.biodraY * c.Skala)); var q = Kwat(r.q, 0); var f = transform.rotation * (q * Vector3.forward); f.y = 0f; yaw = Quaternion.LookRotation(f.sqrMagnitude > 1e-6f ? f : transform.forward).eulerAngles.y; return p; }
    /// <summary>Gdzie postać stanie po wyjściu (na wysokości ziemi pod kołami).</summary>
    public Vector3 MiejsceKonca(BraxCialo c, bool pasazer = false) { var r = BraxRuchy.R(c.model, Nazwa("wysiada", pasazer)); var h = r.h[r.n - 1]; return Korzen() + transform.rotation * (new Vector3(h.x, 0f, h.z) * (c.biodraY * c.Skala)); }
    Vector3 zeroLok; bool mamZero; Vector3 Korzen() { if (!mamZero) { Ustaw(); zeroLok = transform.InverseTransformPoint(zero); mamZero = true; } return transform.TransformPoint(zeroLok); }
    // korzeń postaci staje w punkcie auta, a ciało zostaje tam, gdzie było: żadnego skoku. gracz: obiekt, który trzeba przestawić, gdy BraxCialo siedzi niżej
    static void Przenies(BraxCialo c, Vector3 p, Quaternion q, Transform pod, Transform gracz)
    {
        var k = c.kosc; var r = new Quaternion[k.Length]; for (int i = 0; i < k.Length; i++) if (k[i]) r[i] = k[i].rotation; var h = k[0].position; var g = gracz ? gracz : c.transform; var d = q * Quaternion.Inverse(c.transform.rotation); var gp = p + d * (g.position - c.transform.position); var gq = d * g.rotation; g.SetParent(pod, true); g.SetPositionAndRotation(gp, gq);
        for (int i = 0; i < k.Length; i++) if (k[i]) { k[i].rotation = r[i]; if (i == 0) k[0].position = h; } c.PrzejmijPoze();
    }
    static float G(float a, float b, float v) { float x = Mathf.Clamp01((v - a) / (b - a)); return x * x * (3f - 2f * x); }
    /// <summary>O ile ziemia obok auta leży wyżej (+) albo niżej (-) niż pod kołami, w jednostkach świata: krawężnik, pobocze. Ustaw przed Wsiadz i Wysiadz.</summary>
    [NonSerialized] public float grunt;
    void Wysokosc(BraxCialo c, Transform gracz, Vector3 podst, float w) { var g = gracz ? gracz : c.transform; g.position += podst + Vector3.up * (grunt * w) - c.transform.position; }

    /// <summary>Wsiada i zaczyna jechać. Na czas ruchu wyłącz chodzenie i kolizje postaci. Zwraca sterowanie, gdy siedzi z rękami na kierownicy, a drzwi są zamknięte.</summary>
    public IEnumerator Wsiadz(BraxCialo c, bool pasazer = false, Transform gracz = null)
    {
        if (!Gotowe(c, pasazer)) yield break; var w = zlec[K(c, pasazer)].w[0]; oddaje = null; c.enabled = true; Przenies(c, Korzen(), transform.rotation, transform, gracz); var n = Nazwa("wsiada", pasazer); c.Graj(n, .22f, 1f, true); float dl = (w.n - 1) / (float)w.fps;
        rusza = c; drzwiRuch = w; while (c && c.Czas < dl - .001f && c.Nazwa == n) { Wysokosc(c, gracz, Korzen(), 1f - G(2f, 3f, c.Czas)); yield return null; }
        rusza = null; UstawDrzwi(0f); if (!c) yield break; Wysokosc(c, gracz, Korzen(), 0f); c.Graj(Nazwa("jedzie", pasazer), 0f, 1f, true); if (!pasazer) Kierowca(c);
    }
    /// <summary>Wysiada i zamyka drzwi. Na końcu korzeń postaci stoi pod jej biodrami, twarzą tam, gdzie patrzy ciało.</summary>
    public IEnumerator Wysiadz(BraxCialo c, bool pasazer = false, Transform gracz = null)
    {
        if (!Gotowe(c, pasazer)) yield break; kto = null; var w = zlec[K(c, pasazer)].w[2]; Przenies(c, Korzen(), transform.rotation, transform, gracz); var n = Nazwa("wysiada", pasazer); c.Graj(n, .15f, 1f, true); float dl = (w.n - 1) / (float)w.fps;
        rusza = c; drzwiRuch = w; while (c && c.Czas < dl - .001f && c.Nazwa == n) { Wysokosc(c, gracz, Korzen(), G(1.5f, 2.4f, c.Czas)); yield return null; }
        rusza = null; UstawDrzwi(0f); if (!c) yield break; var f = transform.rotation * (Kwat(c.Ruch.q, (c.Ruch.n - 1) * (c.Ruch.q.Length / c.Ruch.n)) * Vector3.forward); f.y = 0f; var p = c.kosc[0].position; p.y = Korzen().y + grunt; Przenies(c, p, Quaternion.LookRotation(f.sqrMagnitude > 1e-6f ? f : transform.forward), null, gracz); c.Graj(Nazwa("stoi", pasazer), 0f, 1f, true);
    }

    // ==================== dłonie na skręcanej kierownicy ====================
    /// <summary>O ile stopni jest teraz skręcona kierownica (w prawo dodatnie). Podaje gra.</summary>
    [NonSerialized] public Func<float> skret; BraxCialo kto; Vector3 kolo, koloOs; float skretTeraz;
    void Kierowca(BraxCialo c) { kto = c; skretTeraz = 0f; double t = auto_.kierT * Math.PI / 180; var s = Korzen() + transform.rotation * (new Vector3((float)(prawe ? -auto_.kierC.z : auto_.kierC.z), (float)auto_.kierC.y, (float)auto_.kierC.x) * metr); kolo = transform.InverseTransformPoint(s); koloOs = new Vector3(0f, -(float)Math.Sin(t), (float)Math.Cos(t)); }
    /// <summary>Od razu puszcza postać, na przykład przy teleporcie: drzwi zamknięte, ciało wraca do zwykłych animacji.</summary>
    public void Pusc() { kto = rusza = null; oddaje = null; if (drzwi) UstawDrzwi(0f); }
    BraxCialo rusza; BraxAutoRuch.Wynik drzwiRuch;
    void LateUpdate() => PoKlatce();
    /// <summary>Koniec klatki, po ustawieniu ciała: drzwi dokładnie tam, gdzie dłoń, a dłonie kierowcy na skręconym kole.</summary>
    public void PoKlatce()
    {
        if (rusza && rusza.Nazwa.Length > 0) UstawDrzwi(Z(drzwiRuch.drzwi, rusza.Czas, (float)drzwiRuch.fps));
        if (oddaje) { Oddawanie(); return; } if (!kto || skret == null || !kto.enabled) return; if (Time.deltaTime <= 0f) return;
        // koło kręci się dalej, a dłonie idą z nim najwyżej 45 stopni i potem po nim się przesuwają: nadgarstki zostają proste
        skretTeraz = Mathf.Lerp(skretTeraz, 45f * (float)Math.Tanh(skret() / 45f), 1f - Mathf.Exp(-Time.deltaTime * 14f)); if (Mathf.Abs(skretTeraz) < .2f) return; var o = transform.rotation * koloOs; var s = transform.TransformPoint(kolo); var q = Quaternion.AngleAxis(-skretTeraz, o); var k = kto.kosc; Reka(k[7], k[8], k[9], s, q); Reka(k[15], k[16], k[17], s, q);
    }
    // ręka z dwóch kości: dłoń jedzie po kole, łokieć zostaje po tej stronie, po której jest w nagraniu
    static void Reka(Transform a, Transform b, Transform c, Vector3 srodek, Quaternion obrot)
    {
        if (!a || !b || !c) return; Vector3 A = a.position, B = b.position, C = c.position, cel = srodek + obrot * (C - srodek), d = cel - A; var dlon = obrot * c.rotation; float l1 = (B - A).magnitude, l2 = (C - B).magnitude, L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) * 1.02f, (l1 + l2) * .999f); if (d.sqrMagnitude < 1e-8f || l1 < 1e-5f || l2 < 1e-5f) return; d = d.normalized;
        var z = Quaternion.FromToRotation(C - A, d) * (B - A); z -= d * Vector3.Dot(z, d); if (z.sqrMagnitude < 1e-10f) return; z = z.normalized; float x = (l1 * l1 + L * L - l2 * l2) / (2f * L), y = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x)); var B2 = A + d * x + z * y; a.rotation = Quaternion.FromToRotation(B - A, B2 - A) * a.rotation; b.rotation = Quaternion.FromToRotation(c.position - b.position, A + d * L - b.position) * b.rotation; c.rotation = dlon;
    }

    // ==================== powrót do zwykłych animacji ====================
    BraxCialo oddaje; float oddajeT; Quaternion[] oddajeQ; Vector3 oddajeH; const float Oddaj_ = .28f;
    /// <summary>Wyłącza BraxCialo, a ciało płynnie przechodzi w to, co gra zwykły Animation.</summary>
    public void Oddaj(BraxCialo c) { if (!c) return; oddaje = c; oddajeT = 0f; oddajeQ = new Quaternion[c.kosc.Length]; for (int i = 0; i < oddajeQ.Length; i++) if (c.kosc[i]) oddajeQ[i] = c.kosc[i].localRotation; oddajeH = c.kosc[0].localPosition; c.enabled = false; }
    void Oddawanie() { oddajeT += Time.deltaTime; float w = G(0f, Oddaj_, oddajeT); var k = oddaje.kosc; for (int i = 0; i < k.Length; i++) if (k[i]) k[i].localRotation = Quaternion.Slerp(oddajeQ[i], k[i].localRotation, w); k[0].localPosition = Vector3.Lerp(oddajeH, k[0].localPosition, w); if (oddajeT >= Oddaj_) oddaje = null; }
}
#endif
