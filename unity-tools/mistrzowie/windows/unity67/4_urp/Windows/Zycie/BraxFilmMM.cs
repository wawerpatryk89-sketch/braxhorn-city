#if UNITY_EDITOR && BRAX_WINDOWS
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor.Media;

// REŻYSER REKLAMY (właściciel 27.12.2026, 13:03 i 13:05: „Cinematic, Hollywood, Full HD albo 4K, na mieście i na plaży bogato”; punkt 279). Tylko w edytorze, do gry nie wchodzi.
// Czyta ujęcie z pilot\film_<nazwa>.txt, stawia kopie prawdziwych postaci i aut z gry, prowadzi kamerę i zapisuje MP4 bez napisów i pasków. Czas gry idzie małymi krokami: każda klatka filmu
// jest średnią z kilku obrazów zrobionych przy otwartej migawce, stąd prawdziwe rozmycie ruchu i gładkie krawędzie. Modeli, koszulek i logo niczym nie zmienia.
[DefaultExecutionOrder(32000), DisallowMultipleComponent]
public sealed class BraxFilmMM : MonoBehaviour
{
    public static BraxFilmMM Jest { get; private set; } public static bool Trwa => Jest; public static string Wynik = "jeszcze nic";
    static readonly CultureInfo CI = CultureInfo.InvariantCulture; float K = 1.2944444f;
    static BraxGymPlayer G => BraxChampionsGry.Gracz; static BraxZycie Z => BraxZycie.Jest;

    // ---------------- polecenia z pliku ----------------
    sealed class Lin { public string co, kto; public Dictionary<string, string> w = new Dictionary<string, string>(); public float t; public int nr;
        public bool Ma(string k) => w.ContainsKey(k); public string S(string k, string d = "") => w.TryGetValue(k, out var v) ? v : d; public float F(string k, float d = 0f) => w.TryGetValue(k, out var v) ? L(v) : d;
        public Vector3 V(string k, Vector3 d) { if (!w.TryGetValue(k, out var v)) return d; var q = v.Split(','); return q.Length == 2 ? new Vector3(L(q[0]), 0f, L(q[1])) : new Vector3(L(q[0]), L(q[1]), L(q[2])); }
        public Vector2 Z(string k, Vector2 d) { if (!w.TryGetValue(k, out var v)) return d; int i = v.IndexOf("..", StringComparison.Ordinal); return i < 0 ? new Vector2(L(v), L(v)) : new Vector2(L(v.Substring(0, i)), L(v.Substring(i + 2))); } }
    static float L(string s) => float.Parse(s, NumberStyles.Float, CI);
    readonly List<Lin> linie = new List<Lin>(); string nazwa, katalog; readonly List<string> uwagi = new List<string>();
    static readonly HashSet<string> Slowa = new HashSet<string> { "czas", "przed", "rozmiar", "probki", "migawka", "gracz", "srodek", "pora", "pogoda", "tlum", "kam", "swiatlo", "obraz", "wolno", "trybuny", "miejscowi", "sedzia", "aktor", "auto", "rzecz", "kierowca", "cios", "miejsca", "ruch", "ukryj", "pokaz", "czekaj", "zasieg", "piach", "krople", "gest", "snop", "rekawice", "bezruchu", "slonce", "hala", "dym", "blyski", "mikrofon" };
    // wszystkie ujęcia w jednym pliku filmy.txt: „=== nazwa” zaczyna ujęcie
    static string[] Tresc(string katalog, string n) { string w = Path.Combine(katalog, "filmy.txt"); if (File.Exists(w)) { var l = File.ReadAllLines(w); int a = Array.FindIndex(l, x => x.Trim() == "=== " + n); if (a >= 0) { int b = Array.FindIndex(l, a + 1, x => x.StartsWith("=== ")); return l.Skip(a + 1).Take((b < 0 ? l.Length : b) - a - 1).ToArray(); } } w = Path.Combine(katalog, "film_" + n + ".txt"); return File.Exists(w) ? File.ReadAllLines(w) : null; }
    void Czytaj(string ujecie)
    {
        int nr = 0; var tresc = Tresc(katalog, ujecie); if (tresc == null) throw new FileNotFoundException("nie ma ujęcia " + ujecie); foreach (var l0 in tresc)
        {
            nr++; var l = l0; int h = l.IndexOf('#'); if (h >= 0) l = l.Substring(0, h); l = l.Trim(); if (l == "") continue; if (l.StartsWith("wstaw ")) { Czytaj(l.Substring(6).Trim()); continue; } var f = Podziel(l); var o = new Lin { nr = nr }; int i = 0; if (Slowa.Contains(f[0])) o.co = f[i++]; else { o.kto = f[i++]; o.co = f[i++]; }
            for (; i < f.Count; i++) { int e = f[i].IndexOf('='); if (e > 0) o.w[f[i].Substring(0, e)] = f[i].Substring(e + 1); else o.w[(o.w.Count(x => x.Key[0] == '_') is int n ? "_" + n : "")] = f[i]; } o.t = o.F("t"); linie.Add(o);
        }
    }
    static List<string> Podziel(string l) { var w = new List<string>(); var b = new System.Text.StringBuilder(); bool c = false; foreach (char q in l) { if (q == '"') { c = !c; continue; } if (!c && char.IsWhiteSpace(q)) { if (b.Length > 0) { w.Add(b.ToString()); b.Clear(); } continue; } b.Append(q); } if (b.Length > 0) w.Add(b.ToString()); return w; }

    // ---------------- układ ujęcia: metry od środka, x w prawo, z do przodu ----------------
    Vector3 srodek; Quaternion uklad = Quaternion.identity; float katU;
    Vector3 S(Vector3 p) => srodek + uklad * p * K; Vector3 Plan(float x, float z) => new Vector3(x * K, srodek.y, z * K);
    static readonly RaycastHit[] traf = new RaycastHit[64]; Transform kosz;
    bool Ziemia(Vector3 p, out float y, float zGory = 1.3f, float wDol = 4f)
    {
        int n = Physics.RaycastNonAlloc(p + Vector3.up * zGory * K, Vector3.down, traf, (zGory + wDol) * K, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore); y = -1e9f; for (int i = 0; i < n; i++) if (traf[i].normal.y > .5f && traf[i].point.y > y && !traf[i].collider.GetComponentInParent<BraxOsoba>()) y = traf[i].point.y; return y > -1e8f;
    }

    // ---------------- aktorzy: kopie ciał z gry ----------------
    sealed class Akt
    {
        public string n; public Transform t; public BraxCialo c; public BraxOsoba wzor; public bool ziemia = true, idzie, stan = true, tlum, kobieta; public Vector3 cel; public float v, vc, yaw, yawDo, obrotSz; public string chod = "Chod1", potem = ""; public float potemTempo = 1f; public string patrzNa; public Vector3 patrzP; public float przysp = 2.6f;
        public Woz woz; public int miejsce = -1; public Vector3 odrzut; public Transform przy; public Vector3 lokP; public float lokY; public bool spacer, piesc, lot; public string reka = ""; public float piescW; public Dlon[] dlonie; public Vector3 kier; public float faza;
    }
    readonly List<Akt> akt = new List<Akt>(); readonly Dictionary<string, Akt> wgN = new Dictionary<string, Akt>(); readonly List<BraxOsoba> schowani = new List<BraxOsoba>(); System.Random los = new System.Random(7); float R(float a, float b) => a + (b - a) * (float)los.NextDouble();
    BraxCialo Wzor(string s, out BraxOsoba o)
    {
        o = null; if (s == "brax") return BraxWalkaMM.Jest ? BraxWalkaMM.Jest.cialoGracza : null; string st = ""; int d = s.IndexOf(':'); if (d > 0) { st = s.Substring(d + 1); s = s.Substring(0, d); } o = Z.O(s); if (!o) return null;
        int i = st == "t" ? o.stTrening : st == "p" ? o.stPlaza : st == "m" ? o.stMiasto : st != "" ? int.Parse(st) : o.stMiasto >= 0 ? o.stMiasto : o.stTrening >= 0 ? o.stTrening : o.stPlaza; if (i < 0) i = o.stMiasto >= 0 ? o.stMiasto : o.stTrening >= 0 ? o.stTrening : o.stPlaza; return i >= 0 && i < o.ciala.Length ? o.ciala[i] : null;
    }
    GameObject Kopia(GameObject zr, Func<MonoBehaviour, bool> zostaw)
    {
        var skala = zr.transform.lossyScale; var g = Instantiate(zr, kosz); foreach (var m in g.GetComponentsInChildren<MonoBehaviour>(true).Reverse()) if (m && !zostaw(m)) DestroyImmediate(m); foreach (var a in g.GetComponentsInChildren<Animation>(true)) DestroyImmediate(a); foreach (var a in g.GetComponentsInChildren<Animator>(true)) a.enabled = false; foreach (var j in g.GetComponentsInChildren<Joint>(true)) DestroyImmediate(j); foreach (var a in g.GetComponentsInChildren<Collider>(true)) a.enabled = false; foreach (var a in g.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(a); foreach (var a in g.GetComponentsInChildren<AudioSource>(true)) a.enabled = false; foreach (var a in g.GetComponentsInChildren<Camera>(true)) a.enabled = false;
        g.transform.SetParent(scena, false); g.transform.localScale = skala; return g;
    }
    Transform scena;
    Akt Dodaj(string n, string zrodlo, Vector3 p, float yaw, string klip, float faza, float tempo)
    {
        var w = Wzor(zrodlo, out var o); if (!w) { uwagi.Add("nie ma postaci " + zrodlo); return null; } var g = Kopia(w.gameObject, m => m is BraxCialo || m is BraxTwarzMM || m is BraxMimikaOsiedla); g.name = "FILM " + n; var c = g.GetComponent<BraxCialo>(); if (!c) c = g.GetComponentInChildren<BraxCialo>(true); if (!c) { uwagi.Add("bez ciała " + zrodlo); Destroy(g); return null; }
        if (c.transform != g.transform) { var sk = c.transform.lossyScale; c.transform.SetParent(scena, true); c.transform.localScale = sk; Destroy(g); g = c.gameObject; } foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.forceRenderingOff = false; if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true; } if (zrodlo == "brax" && braxWidac != null) { var rs = g.GetComponentsInChildren<Renderer>(true); for (int i = 0; i < rs.Length && i < braxWidac.Length; i++) rs[i].enabled = braxWidac[i]; }
        foreach (var lg in g.GetComponentsInChildren<LODGroup>(true)) lg.ForceLOD(0); g.SetActive(true); c.gameObject.SetActive(true); c.enabled = true; c.gotowe = true; c.dokladnosc = 2; BraxZycie.PelneTekstury(g); var a = new Akt { n = n, t = c.transform, c = c, wzor = o, yaw = yaw, yawDo = yaw, kobieta = o && o.glos == "k1", chod = o ? o.chod : "ChodTwardy" }; a.t.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f)); if (BraxRuchy.R(c.model, klip) == null) { uwagi.Add("nie ma ruchu " + klip); klip = "Stoi1"; } c.Graj(klip, 0f, tempo, true, faza); akt.Add(a); if (n != "") wgN[n] = a; return a;
    }
    bool[] braxWidac;

    // ---------------- zaciśnięte pięści: palce z ich własnej pozy spoczynkowej zginają się do środka dłoni ----------------
    sealed class Dlon { public bool prawa; public Transform h; public Transform[] t; public Quaternion[] cel; }
    static readonly HashSet<string> opisane = new HashSet<string>(); static readonly string[] Palce = { "Index", "Middle", "Ring", "Pinky" };
    static Dlon[] Dlonie(BraxCialo c)
    {
        var w = new List<Dlon>(); var K = BraxRuchy.Kosci; foreach (var bok in new[] { "Left", "Right" })
        {
            Transform T(string n) { int i = Array.IndexOf(K, bok + n); return i >= 0 && i < c.kosc.Length ? c.kosc[i] : null; } var h = T("Hand"); if (!h) continue; Matrix4x4[] bp = null; Transform[] bn = null; foreach (var r in c.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh && Array.IndexOf(r.bones, h) >= 0 && Array.IndexOf(r.bones, T("HandIndex1")) >= 0 && r.sharedMesh.bindposes.Length == r.bones.Length) { bp = r.sharedMesh.bindposes; bn = r.bones; break; } if (bp == null) continue;
            var hi = bp[Array.IndexOf(bn, h)]; Matrix4x4 M(Transform t) { int i = t ? Array.IndexOf(bn, t) : -1; return i < 0 ? Matrix4x4.zero : hi * bp[i].inverse; } bool Ma(Transform t) => t && Array.IndexOf(bn, t) >= 0; Vector3 Poz(Matrix4x4 m) => m.GetColumn(3); Quaternion Ob(Matrix4x4 m) => Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1)); if (!Ma(T("HandPinky1"))) continue;
            var ix = Poz(M(T("HandIndex1"))); var pk = Poz(M(T("HandPinky1"))); var n = Vector3.Cross(ix, pk).normalized * (bok == "Left" ? 1f : -1f); var wsz = (pk - ix).normalized; var t = new List<Transform>(); var q = new List<Quaternion>();
            foreach (var p in Palce) { var a = T("Hand" + p + "1"); var b = T("Hand" + p + "2"); if (!Ma(a) || !Ma(b)) continue; var d = (Poz(M(b)) - Poz(M(a))).normalized; var os = Vector3.Cross(d, n).normalized; float[] k = { 82f, 182f, 246f }; for (int i = 0; i < 3; i++) { var f = T("Hand" + p + (i + 1)); if (!Ma(f)) continue; t.Add(f); q.Add(Quaternion.AngleAxis(k[i], os) * Ob(M(f))); } }
            var k1 = T("HandThumb1"); var k2 = T("HandThumb2"); var k3 = T("HandThumb3"); if (!Ma(k1) || !Ma(k2)) foreach (Transform dz in h) if (Ma(dz) && !t.Contains(dz) && dz.childCount > 0 && Ma(dz.GetChild(0))) { k1 = dz; k2 = dz.GetChild(0); k3 = k2.childCount > 0 ? k2.GetChild(0) : null; break; }
            if (!opisane.Contains(c.model)) { opisane.Add(c.model); if (Ma(k1) && Ma(k2)) Debug.Log("BRAX_FILM dłoń " + c.model + " " + bok + ": kciuk " + k1.name + "/" + k2.name + " kierunek " + (Poz(M(k2)) - Poz(M(k1))).normalized.ToString("F2") + ", palce " + Poz(M(T("HandMiddle1"))).normalized.ToString("F2") + ", do środka " + n.ToString("F2") + ", w poprzek " + wsz.ToString("F2") + ", dzieci " + string.Join(",", h.Cast<Transform>().Select(x => x.name))); else Debug.Log("BRAX_FILM dłoń " + c.model + ": bez kciuka, dzieci " + string.Join(",", h.Cast<Transform>().Select(x => x.name))); }
            if (Ma(k1) && Ma(k2)) { var d = (Poz(M(k2)) - Poz(M(k1))).normalized; var pal = (Poz(M(T("HandMiddle1")))).normalized; var o1 = Quaternion.FromToRotation(d, (pal * .55f + n * .80f + wsz * .10f).normalized); var o2 = Quaternion.FromToRotation(d, (pal * .15f + n * .55f + wsz * .85f).normalized); t.Add(k1); q.Add(o1 * Ob(M(k1))); t.Add(k2); q.Add(o2 * Ob(M(k2))); if (Ma(k3)) { t.Add(k3); q.Add(o2 * Ob(M(k3))); } }
            w.Add(new Dlon { prawa = bok == "Right", h = h, t = t.ToArray(), cel = q.ToArray() });
        }
        return w.ToArray();
    }
    void Piesci(float dt) { foreach (var a in akt) { float cel = a.piesc ? 1f : 0f; a.piescW = Mathf.MoveTowards(a.piescW, cel, dt * 6f); if (a.piescW < .01f || !a.t) continue; a.dlonie ??= Dlonie(a.c); foreach (var d in a.dlonie) if (a.reka == "" || a.reka == "Right" == d.prawa) for (int i = 0; i < d.t.Length; i++) d.t[i].rotation = Quaternion.Slerp(d.t[i].rotation, d.h.rotation * d.cel[i], a.piescW); } }
    void Schowaj(BraxOsoba o) { if (!o || schowani.Contains(o)) return; o.schowana = true; schowani.Add(o); }
    Akt A(string n) { if (n == null) return null; if (wgN.TryGetValue(n, out var a)) return a; uwagi.Add("nie ma aktora " + n); return null; }

    // ---------------- auta: kopie aut mieszkańców i salonu ----------------
    sealed class Woz { public string n; public Transform t; public Transform[] kola; public Quaternion[] baza; public Vector3[] os, gora; public Transform kier; public Quaternion kierB; public float promien, dl, s, v, a, vm, obrot, skret, yMin, yOff; public int kierowane = 2; public Vector3 fotel; public Vector3[] miejsca; public Tor tor; public bool staly; public float yStale; public List<Akt> ludzie = new List<Akt>(); public float od, bok, pochyl; public Vector3 poprz; }
    sealed class Tor { public List<Vector3> p = new List<Vector3>(); public List<float> s = new List<float>(); public float Dl => s[s.Count - 1];
        public Tor(IList<Vector3> q) { for (int i = 0; i + 1 < q.Count; i++) { Vector3 a = q[Mathf.Max(0, i - 1)], b = q[i], c = q[i + 1], d = q[Mathf.Min(q.Count - 1, i + 2)]; int n = Mathf.Max(6, (int)((c - b).magnitude / .6f)); for (int k = 0; k < n; k++) { float t = k / (float)n; p.Add(.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t)); } } p.Add(q[q.Count - 1]); s.Add(0f); for (int i = 1; i < p.Count; i++) s.Add(s[i - 1] + (p[i] - p[i - 1]).magnitude); }
        public Vector3 P(float d) { if (d <= 0f) return p[0] + (p[1] - p[0]).normalized * d; if (d >= Dl) return p[p.Count - 1] + (p[p.Count - 1] - p[p.Count - 2]).normalized * (d - Dl); int a = s.BinarySearch(d); if (a < 0) a = ~a - 1; a = Mathf.Clamp(a, 0, s.Count - 2); return Vector3.Lerp(p[a], p[a + 1], (d - s[a]) / Mathf.Max(1e-5f, s[a + 1] - s[a])); } public Vector3 T(float d, float h) => (P(d + h) - P(d - h)).normalized; }
    readonly List<Woz> wozy = new List<Woz>(); readonly Dictionary<string, Woz> wozN = new Dictionary<string, Woz>();
    static Transform Ten(Transform wzor, Transform korzen, Transform kopia) { if (!wzor) return null; var dr = new List<int>(); var t = wzor; while (t && t != korzen) { dr.Insert(0, t.GetSiblingIndex()); t = t.parent; } if (!t) return null; var q = kopia; foreach (int i in dr) { if (i >= q.childCount) return null; q = q.GetChild(i); } return q; }
    Woz DodajAuto(string n, string zrodlo, IList<Vector3> trasa, float s0, float v, float a, float vm)
    {
        if (Plik(zrodlo) != null) return AutoSalon(n, Plik(zrodlo), trasa, s0, v, a, vm); var p = BraxPojazdyMM.Jest; BraxPojazdyMM.Woz w0 = null; if (p) foreach (var q in p.wozy) if (q.t && (q.nazwa.IndexOf(zrodlo, StringComparison.OrdinalIgnoreCase) >= 0 || q.t.name.IndexOf(zrodlo, StringComparison.OrdinalIgnoreCase) >= 0)) { w0 = q; break; } if (w0 == null) { uwagi.Add("nie ma auta " + zrodlo + "; są: " + (p ? string.Join(",", p.wozy.Select(q => q.nazwa).Distinct()) : "")); return null; }
        var g = Instantiate(w0.t.gameObject, kosz); var w = new Woz { n = n, t = g.transform, promien = Mathf.Max(.2f, w0.promien), dl = w0.dl, fotel = w0.fotel, miejsca = w0.miejsca, v = v * K, a = a * K, vm = vm * K, s = s0 * K }; w.kola = w0.kola.Select(k => Ten(k, w0.t, g.transform)).ToArray(); w.kier = Ten(w0.kierownica, w0.t, g.transform); if (w.kier) w.kierB = w.kier.localRotation; // przed sprzątaniem, bo po nim zmienia się kolejność dzieci
        CzyscAuto(g, w0.t.lossyScale, n);
        w.t.rotation = Quaternion.identity; w.baza = new Quaternion[w.kola.Length]; w.os = new Vector3[w.kola.Length]; w.gora = new Vector3[w.kola.Length]; for (int i = 0; i < w.kola.Length; i++) if (w.kola[i]) { bool ma = w0.baza != null && i < w0.baza.Length; w.baza[i] = ma ? w0.baza[i] : w.kola[i].localRotation; var ro = w.kola[i].parent; w.os[i] = ro.InverseTransformDirection(w.t.right); w.gora[i] = ro.InverseTransformDirection(w.t.up); }
        w.tor = new Tor(trasa); wozy.Add(w); if (n != "") wozN[n] = w; Jedz(w, 0f); return w;
    }
    void CzyscAuto(GameObject g, Vector3 sk, string n)
    {
        foreach (var m in g.GetComponentsInChildren<MonoBehaviour>(true).Reverse()) if (m && !(m is UniversalAdditionalLightData)) DestroyImmediate(m); foreach (var x in g.GetComponentsInChildren<Collider>(true)) x.enabled = false; foreach (var x in g.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(x); foreach (var x in g.GetComponentsInChildren<AudioSource>(true)) x.enabled = false; foreach (var lg in g.GetComponentsInChildren<LODGroup>(true)) lg.ForceLOD(0);
        g.transform.SetParent(scena, false); g.transform.localScale = sk; g.name = "FILM auto " + n; g.SetActive(true); foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
    }
    Woz AutoSalon(string n, string plik, IList<Vector3> trasa, float s0, float v, float a, float vm)
    {
        if (!zSalonu.TryGetValue(plik, out var zr) || !zr) { uwagi.Add("nie ma auta z salonu " + plik); return null; } var c0 = zr.GetComponent<BraxChampionsCar>(); float ks = zr.transform.lossyScale.x; var bc = c0.bodyCollider; float dol = (bc.center.y - bc.size.y * .5f) * ks; // korzeń auta bywa wyżej niż opony
        var g = Instantiate(zr, kosz); var c = g.GetComponent<BraxChampionsCar>(); var ks0 = c.driverSeat.localPosition * ks; var w = new Woz { n = n, t = g.transform, promien = c0.promienToczenia, dl = Mathf.Max(3.6f, bc.size.z * ks / K), fotel = ks0 + Vector3.up * .10f * K, miejsca = new[] { new Vector3(-ks0.x, ks0.y + .10f * K, ks0.z) }, v = v * K, a = a * K, vm = vm * K, s = s0 * K, yOff = -dol }; w.kola = c.steeringWheels.Concat(c.rollingWheels.Where(q => !c.steeringWheels.Contains(q))).ToArray(); w.kierowane = c.steeringWheels.Length;
        CzyscAuto(g, zr.transform.lossyScale, n); w.t.rotation = Quaternion.identity; w.baza = new Quaternion[w.kola.Length]; w.os = new Vector3[w.kola.Length]; w.gora = new Vector3[w.kola.Length]; for (int i = 0; i < w.kola.Length; i++) if (w.kola[i]) { w.baza[i] = w.kola[i].localRotation; var ro = w.kola[i].parent; w.os[i] = ro.InverseTransformDirection(w.t.right); w.gora[i] = ro.InverseTransformDirection(w.t.up); }
        w.tor = new Tor(trasa); wozy.Add(w); if (n != "") wozN[n] = w; Jedz(w, 0f); return w;
    }
    static float Biodra(BraxCialo c, string klip) { var r = BraxRuchy.R(c.model, klip); return r != null ? (c.biodra0.y + r.h[0].y * c.biodraY) * c.Skala : .6f; }
    void Reflektory(Woz w, float e) { foreach (float x in new[] { -.68f, .68f }) { var g = new GameObject("reflektor"); g.transform.SetParent(w.t, false); g.transform.localPosition = new Vector3(x, .62f, w.dl * .5f) * K / w.t.lossyScale.x; g.transform.localRotation = Quaternion.Euler(5f, 0f, 0f); var l = g.AddComponent<Light>(); l.type = LightType.Spot; l.range = 34f * K; l.spotAngle = 62f; l.innerSpotAngle = 22f; l.color = new Color(.93f, .96f, 1f); l.intensity = e * BraxWejscieMM.Moc(1f, 9f * K, l.range); l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; } }
    void Wsadz(Woz w, string zrodlo, int nr, string n) { var a = Dodaj(n, zrodlo, w.t.position, 0f, nr < 0 ? "Kierowca" : "Siedzi", (float)los.NextDouble(), 1f); if (a == null) return; a.woz = w; a.miejsce = nr; a.ziemia = false; w.ludzie.Add(a); Siedz(a); }
    void Siedz(Akt a) { var w = a.woz; var l = a.miejsce < 0 ? w.fotel : w.miejsca[Mathf.Min(a.miejsce, w.miejsca.Length - 1)]; a.t.SetPositionAndRotation(w.t.TransformPoint(l / w.t.lossyScale.x) - w.t.up * Biodra(a.c, a.miejsce < 0 ? "Kierowca" : "Siedzi"), w.t.rotation); }
    void Jedz(Woz w, float dt)
    {
        w.v = Mathf.MoveTowards(w.v, w.vm, w.a * dt); w.s += w.v * dt; var p = w.tor.P(w.s); var f = w.tor.T(w.s, 1.2f * K); var fz = new Vector3(f.x, 0f, f.z).normalized; float roz = w.dl * .3f * K; if (!w.staly) { bool a = Ziemia(p + fz * roz, out float y1, 1.5f), b = Ziemia(p - fz * roz, out float y2, 1.5f); if (a && b) { if (w.poprz == Vector3.zero) w.yMin = (y1 + y2) * .5f; float yc = (y1 + y2) * .5f; w.yMin = dt > 0f ? Mathf.Lerp(w.yMin, yc, 1f - Mathf.Exp(-dt * 14f)) : yc; p.y = w.yMin + w.yOff; f = (fz * roz * 2f + Vector3.up * (y1 - y2)).normalized; } }
        float dy = w.poprz != Vector3.zero && dt > 0f ? Vector3.SignedAngle(w.poprz, fz, Vector3.up) / dt : 0f; w.poprz = fz; float zakr = w.v > .5f ? dy * Mathf.Deg2Rad : 0f; w.pochyl = dt > 0f ? Mathf.Lerp(w.pochyl, Mathf.Clamp(zakr * w.v / K * .22f, -2.6f, 2.6f), 1f - Mathf.Exp(-dt * 5f)) : 0f;
        w.t.SetPositionAndRotation(p, Quaternion.LookRotation(f) * Quaternion.Euler(-Mathf.Clamp((w.vm - w.v) * w.a / K / K * .02f, 0f, 1.1f), 0f, w.pochyl)); if (dt <= 0f) return;
        w.obrot = Mathf.Repeat(w.obrot + w.v * dt / (w.promien * K) * Mathf.Rad2Deg, 360f); float sk = w.v > .5f ? Mathf.Clamp(Mathf.Atan(zakr * 2.75f * K / w.v) * Mathf.Rad2Deg, -34f, 34f) : 0f; w.skret = Mathf.Lerp(w.skret, sk, 1f - Mathf.Exp(-dt * 9f)); for (int i = 0; i < w.kola.Length; i++) if (w.kola[i]) w.kola[i].localRotation = (i < w.kierowane ? Quaternion.AngleAxis(w.skret, w.gora[i]) : Quaternion.identity) * Quaternion.AngleAxis(w.obrot, w.os[i]) * w.baza[i];
        foreach (var a in w.ludzie) Siedz(a);
    }

    // ---------------- rzeczy, które już stoją w świecie (statek, helikopter, skuter): poruszam je i po ujęciu wracają na miejsce ----------------
    sealed class Rzecz { public string n; public Transform t; public Vector3 p0; public Quaternion r0; public List<Behaviour> uspione = new List<Behaviour>(); public List<Collider> kolizje = new List<Collider>(); public Tor tor; public float s, v, a, vm, przech, fala, dobrzoY, nad; public Vector3 kor; public List<(Transform t, Vector3 os, float v)> smigla = new List<(Transform, Vector3, float)>(); public Vector3 poprz; public float roll, promien, obr, animOd; public bool aktywna0, ziemia; public Transform[] kola; public float animV = 1f; public Animation an; public AnimationState st; }
    readonly List<Rzecz> rzeczy = new List<Rzecz>(); readonly Dictionary<string, Rzecz> rzN = new Dictionary<string, Rzecz>();
    static Transform Szukaj(string s, Vector3 blisko) { Transform b = null; float bd = 1e18f; bool dokl = s.StartsWith("="); if (dokl) s = s.Substring(1); foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { if (dokl ? t.name != s : t.name.IndexOf(s, StringComparison.OrdinalIgnoreCase) < 0) continue; float d = (t.position - blisko).sqrMagnitude + (t.gameObject.activeInHierarchy ? 0f : 1e8f); if (d < bd) { bd = d; b = t; } } return b; }
    static Transform WKlasie(string kl, Vector3 blisko, string f) { Transform b = null; float bd = 1e18f; foreach (var m in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (m && m.GetType().Name == kl && (f == "" || m.name.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0 || m is BraxVessel q && (q.label.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0 || q.kodYachtClub == f) || m is BraxRejsStatku st && st.kodYachtClub == f)) { float d = (m.transform.position - blisko).sqrMagnitude + (m.gameObject.activeInHierarchy ? 0f : 1e10f); if (d < bd) { bd = d; b = m.transform; } } return b; }
    void DodajRzecz(Lin l)
    {
        var t = l.Ma("klasa") ? WKlasie(l.S("klasa"), srodek, l.S("ma")) : Szukaj(l.S("nazwa"), srodek); var t0 = t; if (t && l.Ma("pole")) { var m0 = t.GetComponents<MonoBehaviour>().First(x => x.GetType().Name == l.S("klasa")); var fi = m0.GetType().GetField(l.S("pole"), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); var ob = fi?.GetValue(m0); if (ob is Transform[] tt) ob = tt.Length > 0 ? tt[(int)l.F("nr") % tt.Length] : null; t = ob is GameObject go ? go.transform : ob is Component co ? co.transform : null; } if (!t) { uwagi.Add("nie ma rzeczy " + l.S("nazwa") + l.S("klasa")); return; } var r = new Rzecz { n = l.S("_0"), t = t, p0 = t.position, r0 = t.rotation, v = l.F("v") * K, a = l.F("a", 0f) * K, vm = l.F("vm", l.F("v")) * K, s = l.F("s") * K, przech = l.F("przechyl", 0f), fala = l.F("fala", 0f), kor = l.V("obrot", Vector3.zero), aktywna0 = t.gameObject.activeSelf };
        var heli = t0.GetComponent<BraxChampionsHelikopter>(); if (heli) { if (heli.wirnikGlowny) r.smigla.Add((heli.wirnikGlowny, Vector3.up, 2350f)); if (heli.wirnikOgonowy) r.smigla.Add((heli.wirnikOgonowy, Vector3.right, 3900f)); } var kl = t0.GetComponent<BraxChampionsKlad>(); if (kl) { r.kola = kl.kola; r.promien = kl.promien * K; }
        foreach (var m in t0.GetComponentsInChildren<MonoBehaviour>(false).Concat(t.GetComponentsInChildren<MonoBehaviour>(false)).Distinct()) if (m && m.enabled && !(m is UniversalAdditionalLightData) && !(m is BraxCialo) && l.F("uspij", 1f) > 0f) { m.enabled = false; r.uspione.Add(m); } if (l.Ma("trasa")) { r.tor = new Tor(Trasa(l.S("trasa"), true)); r.nad = l.F("nad") * K; foreach (var c in t0.GetComponentsInChildren<Collider>(true)) if (c.enabled) { c.enabled = false; r.kolizje.Add(c); } } t.gameObject.SetActive(true); foreach (var x in t.GetComponentsInChildren<Renderer>()) x.forceRenderingOff = false;
        if (l.Ma("smigla")) foreach (var q in l.S("smigla").Split(';')) { var f = q.Split(':'); var h = t.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name.IndexOf(f[0], StringComparison.OrdinalIgnoreCase) >= 0); if (!h) { uwagi.Add("nie ma śmigła " + f[0]); continue; } r.smigla.Add((h, f[1] == "x" ? Vector3.right : f[1] == "z" ? Vector3.forward : Vector3.up, L(f[2]))); }
        r.ziemia = l.F("ziemia", 0f) > 0f; if (l.Ma("anim")) { var q = l.S("anim").Split(':'); r.an = t.GetComponentInChildren<Animation>(true); if (!r.an) r.an = t0.GetComponentInChildren<Animation>(true); if (r.an) { r.an.enabled = true; r.an.cullingType = AnimationCullingType.AlwaysAnimate; var kn = new List<string>(); foreach (AnimationState x in r.an) { kn.Add(x.name + " " + x.length.ToString("0.0")); if (x.name == q[0] || q[0] == "*" && r.st == null) r.st = x; } uwagi.Add("klipy " + r.n + ": " + string.Join(",", kn)); if (r.st != null) { r.an.Stop(); r.st.enabled = true; r.st.weight = 1f; r.st.speed = 0f; r.st.time = r.animOd = q.Length > 1 ? L(q[1]) : 0f; } } else uwagi.Add("bez animacji " + r.n); }
        rzeczy.Add(r); rzN[r.n] = r; Debug.Log("BRAX_FILM rzecz " + r.n + " = " + t.name + " w " + t.position.ToString("F1") + " obrót " + t.eulerAngles.ToString("F0"));
    }
    void RuchRzeczy(Rzecz r, float dt)
    {
        foreach (var q in r.smigla) q.t.Rotate(q.os, q.v * dt, Space.Self); if (r.st != null) { r.animOd += dt * r.animV; r.st.enabled = true; r.st.weight = 1f; r.st.time = r.st.wrapMode == WrapMode.Loop || r.animOd < r.st.length ? r.animOd % Mathf.Max(.01f, r.st.length) : r.st.length; r.an.Sample(); } if (r.tor == null) return; r.v = Mathf.MoveTowards(r.v, r.vm, r.a * dt); r.s += r.v * dt; var p = r.tor.P(r.s); var f = r.tor.T(r.s, 2.5f * K); if (r.ziemia && Ziemia(p, out float yz, 3f, 8f)) p.y = r.dobrzoY = r.dobrzoY == 0f || dt <= 0f ? yz : Mathf.Lerp(r.dobrzoY, yz, 1f - Mathf.Exp(-dt * 12f)); if (r.kola != null) { r.obr = Mathf.Repeat(r.obr + r.v * dt / Mathf.Max(.1f, r.promien) * Mathf.Rad2Deg, 360f); foreach (var k in r.kola) if (k) k.localRotation = Quaternion.Euler(r.obr, 0f, 0f); } p.y += r.nad; if (r.fala > 0f) p.y += BraxVessel.Wave(p.x, p.z, Time.time) * r.fala; var fz = new Vector3(f.x, 0f, f.z).normalized; float dy = r.poprz != Vector3.zero && dt > 0f ? Vector3.SignedAngle(r.poprz, fz, Vector3.up) / dt : 0f; r.poprz = fz; r.roll = dt > 0f ? Mathf.Lerp(r.roll, Mathf.Clamp(-dy * r.przech, -35f, 35f), 1f - Mathf.Exp(-dt * 3f)) : r.roll; r.t.SetPositionAndRotation(p, Quaternion.LookRotation(fz) * Quaternion.Euler(0f, 0f, r.roll) * Quaternion.Euler(r.kor));
    }
    List<Vector3> Trasa(string s, bool zY) { var w = new List<Vector3>(); foreach (var q in s.Split(';')) { if (q.Trim() == "") continue; var f = q.Split(','); w.Add(f.Length == 2 ? S(new Vector3(L(f[0]), 0f, L(f[1]))) : S(new Vector3(L(f[0]), L(f[1]), L(f[2])))); } return w; }

    // ---------------- tłum ----------------
    // modele z zamienionymi teksturami głowy i ciała (twarz na plecach): do naprawy w grze, w filmie ich nie ma
    static readonly HashSet<string> zle = new HashSet<string> { "bella", "marek", "olek", "filip", "igor", "kacper", "dawid" };
    // proste modele „ms_” (7–8 tysięcy trójkątów) nie są od właściciela; na trybunach stoją tylko jego postacie (35–45 tysięcy)
    static bool ObcyModel(BraxOsoba o) => o.stMiasto < 0 || o.stMiasto >= o.ciala.Length || !o.ciala[o.stMiasto] || o.ciala[o.stMiasto].model.StartsWith("ms_");
    List<string> Pula(string typ)
    {
        var w = new List<string>(); foreach (var o in Z.osoby) { if (!o || o.rola == "zawodnik" || o.id == "zbych" || o.id == "czeslaw" || zle.Contains(o.id)) continue; bool pl = o.rola == "plazowicz"; if (typ == "plaza" ? pl && !o.id.Equals("marek") && !(o.glos != "k1" && o.id != "edek") || o.id == "jurek" || o.id == "leszek" || o.id == "norbert" || o.id == "sportowiec" : typ == "impreza" ? o.rola == "impreza" || o.id == "ania" || o.id == "basia" || o.id == "celina" || o.id == "dorota" || o.id == "mirek" || o.id == "norbert" || o.id == "karol" || o.id == "jurek" : typ == "goscie" ? o.rola == "impreza" || o.id == "prezes" || o.id == "mecenas" || o.id == "dyrektor" || o.id == "bankier" || o.id == "ania" || o.id == "basia" || o.id == "celina" || o.id == "mirek" || o.id == "norbert" : typ == "zadyma" ? o.rola == "zadymiarz" : typ == "gala" ? !ObcyModel(o) && (o.rola == "mieszkaniec" && o.id != "lekarz3" || o.rola == "impreza" || o.rola == "zadymiarz" && o.id != "mateusz" && o.id != "kaptur" || o.id == "salon1" || o.id == "salon2" || o.id == "bankier" || o.id == "dyrektor" || o.id == "kulturysta" || o.id == "fitness" || o.id == "trener" || o.id == "kasjerd" || o.id == "sprzedawczyni" || o.id == "krupierka" || o.id == "szofer" || o.id == "cutman" || o.id == "animatorka" || o.id == "lodziarz" || o.id == "barmanka") : o.rola == "mieszkaniec" || o.rola == "impreza") w.Add(o.id); }
        for (int i = w.Count - 1; i > 0; i--) { int j = los.Next(i + 1); (w[i], w[j]) = (w[j], w[i]); } return w;
    }
    static string[] Klipy(string typ, bool k) => typ == "kibice" ? (k ? new[] { "Wiwat", "Klaszcze", "Klaszcze2", "Swietuje", "Macha", "Klaszcze" } : new[] { "Wiwat", "Klaszcze", "Klaszcze2", "Swietuje", "Wiwat", "Macha" }) : typ == "tancza" ? (k ? new[] { "Tanczy1", "Tanczy2", "TanczyHip" } : new[] { "TanczyHip", "TanczyHouse", "Tanczy2", "Tanczy1" }) : typ == "leza" ? (k ? new[] { "LezyPlecyK", "LezyBrzuchK", "LezyBokK", "SiedziPlaza" } : new[] { "LezyPlecy", "LezyBrzuch", "LezyBok" }) : k ? new[] { "StoiK1", "StoiK2", "MowiK1", "StoiK3", "MowiK2", "Telefon" } : new[] { "Stoi1", "Mowi1", "StoiLuz", "Stoi2", "Mowi2", "Oglada" };
    // ---------------- trybuny: najbliżej kamery siedzą i stoją prawdziwi mieszkańcy, dopiero dalej lekka publiczność ----------------
    Lin trybL;
    void Trybuny_(Lin l)
    {
        var t = BraxTrybunyMM.Jest; if (!t) { uwagi.Add("brak trybun"); return; } BraxTrybunyMM.Obsada = l.F("obsada", 1.2f); K = Z.K; var f = BraxTrybunyMM.FoteleA2(K); foteleB = f; int zy = (int)l.F("zywi", 170f); if (zy > 0 && f.Count > 0) uwagi.Add("mieszkańców na trybunach " + Zywi(l, f, zy));
        uwagi.Add("fotele " + f.Count + ": " + (f.Count > 0 ? t.Posadz(2, f, K) : "hala niewczytana")); trybunyMoje = BraxTrybunyMM.Zdjecia = true; nastroj = l.F("nastroj", .9f); ognisko = l.F("ognisko", 1f) > 0f;
    }
    static readonly string[] KlipyGali = { "Wiwat", "Klaszcze", "Klaszcze2", "Swietuje", "Macha", "Wiwat", "Klaszcze2" };
    int Zywi(Lin l, List<BraxTrybunyMM.Fotel> f, int ile)
    {
        los = new System.Random((int)l.F("ziarno", 31)); var lista = Pula(l.S("pula", "gala")); var kl = new List<(Vector3 p, Vector3 k)>(); foreach (var q in kamKl) if (q.przyp == null) { var p = S(q.p); var c = q.na != null ? Punkt(q.na, q.c) : S(q.c); kl.Add((p, (c - p).normalized)); } if (lista.Count == 0 || kl.Count == 0) return 0;
        float Waga(Vector3 g) { float b = 1e9f; foreach (var (p, k) in kl) { var r = g - p; float o = r.magnitude; if (o < .75f * K) return 1e9f; if (Vector3.Dot(r / o, k) > .72f) b = Mathf.Min(b, o); } return b; }
        string pt = l.S("patrz", wgN.ContainsKey("B") ? "B" : wgN.ContainsKey("K") ? "K" : null); int nr = 0, dod = 0; foreach (var (i, _) in Enumerable.Range(0, f.Count).Select(i => (i, w: Waga(f[i].stopa + Vector3.up * 1.2f * K))).Where(x => x.w < 1e8f).OrderBy(x => x.w).Take(ile).ToList())
        {
            var q = f[i]; string zr = null; for (int j = 0; j < lista.Count; j++) { zr = lista[nr % lista.Count]; if (++nr % lista.Count == 0) for (int a1 = lista.Count - 1; a1 > 0; a1--) { int b1 = los.Next(a1 + 1); (lista[a1], lista[b1]) = (lista[b1], lista[a1]); } if (Wzor(zr, out _)) break; }
            var a = Dodaj("", zr, q.stopa + Quaternion.Euler(0f, q.kat, 0f) * Vector3.forward * .36f * K, q.kat + R(-9f, 9f), KlipyGali[los.Next(KlipyGali.Length)], R(0f, 1f), R(.9f, 1.1f)); if (a == null) continue; a.tlum = true; a.ziemia = false; a.t.localScale *= R(.965f, 1.035f); a.patrzNa = pt; q.uzyty = true; f[i] = q; dod++;
        }
        return dod;
    }
    // ---------------- mikrofon w prawej dłoni: trzonek w pięści, siatka przy ustach ----------------
    readonly List<(Transform m, Akt a, Transform h, Transform i, Transform k)> mikr = new List<(Transform, Akt, Transform, Transform, Transform)>();
    void Mikrofon(Lin l)
    {
        var a = A(l.S("_0")); if (a == null) { uwagi.Add("mikrofon: nie ma " + l.S("_0")); return; } Transform T(string n) { int i = Array.IndexOf(BraxRuchy.Kosci, "Right" + n); return i >= 0 && i < a.c.kosc.Length ? a.c.kosc[i] : null; } var h = T("Hand"); if (!h) { uwagi.Add("mikrofon: brak dłoni"); return; }
        var g = new GameObject("FILM mikrofon").transform; g.SetParent(scena, false); Material Mt(Color c, float me, float gl) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", me); m.SetFloat("_Smoothness", gl); return m; } void Cz(PrimitiveType t, Vector3 p, Vector3 sk, Material m) { var o = GameObject.CreatePrimitive(t); DestroyImmediate(o.GetComponent<Collider>()); o.transform.SetParent(g, false); o.transform.localPosition = p * K; o.transform.localScale = sk * K; o.GetComponent<Renderer>().sharedMaterial = m; }
        var cz = Mt(new Color(.02f, .02f, .022f), .3f, .45f); var st = Mt(new Color(.42f, .43f, .45f), .9f, .55f); var si = Mt(new Color(.10f, .10f, .11f), .85f, .38f); Cz(PrimitiveType.Cylinder, new Vector3(0f, .015f, 0f), new Vector3(.030f, .085f, .030f), cz); Cz(PrimitiveType.Cylinder, new Vector3(0f, .104f, 0f), new Vector3(.043f, .006f, .043f), st); Cz(PrimitiveType.Sphere, new Vector3(0f, .131f, 0f), new Vector3(.054f, .058f, .054f), si); mikr.Add((g, a, h, T("HandIndex1"), T("HandPinky1")));
    }
    void Mikrofony() { foreach (var (m, a, h, i, k) in mikr) if (m && a.t) { var dl = i && k ? (i.position + k.position) * .5f : h.position; dl = Vector3.Lerp(h.position, dl, .92f); var us = Punkt(a.n + ":oczy", Vector3.zero) - Vector3.up * .075f * K + a.t.forward * .05f * K; m.position = dl; m.rotation = Quaternion.FromToRotation(Vector3.up, (us - dl).normalized); } }
    void Tlum(Lin l)
    {
        int n = (int)l.F("n", 20); los = new System.Random((int)l.F("ziarno", 5)); string typ = l.S("typ", "stoja"), pula = l.S("pula", typ == "leza" ? "plaza" : "miasto"); var lista = Pula(pula); if (lista.Count == 0) { uwagi.Add("pusta pula " + pula); return; } Vector2 zx = l.Z("x", new Vector2(-10f, 10f)), zz = l.Z("z", new Vector2(0f, 20f)); float dy = l.F("y", 0f), min = l.F("odstep", .95f) * K, kamMin = l.F("odkamery", 1.1f); float stopien = l.F("stopien", 999f) * K; bool siatka = l.F("siatka", 1f) > 0f, spacer = typ == "spacer"; float kier = l.F("kier", 0f), rozrzut = l.F("rozrzut", 8f); var pytP = l.Ma("na") ? S(l.V("na", Vector3.zero)) : (Vector3?)null; string patrz = l.S("patrz", null); var pary = l.F("pary", typ == "stoja" ? .6f : 0f); int dod = 0; int nrP = 0;
        for (int i = 0; i < n * 30 && dod < n; i++)
        {
            var p = S(new Vector3(R(zx.x, zx.y), dy, R(zz.x, zz.y))); if (!Stan(ref p, siatka) || Mathf.Abs(p.y - srodek.y - dy * K) > stopien) continue; bool zle = false; foreach (var a in akt) if (a.miejsce < 0 && a.woz == null && (a.t.position - p).sqrMagnitude < min * min) { zle = true; break; } if (zle) continue;
            float yaw; Vector3 kr = Vector3.zero; float v = 0f; string zr = lista[nrP % lista.Count]; var o = Z.O(zr); bool k = o.glos == "k1"; var w = Wzor(pula == "plaza" && Z.O(zr).stPlaza >= 0 ? zr + ":p" : zr, out _); if (!w) { nrP++; continue; }
            if (spacer) { bool wstecz = los.NextDouble() < l.F("naprzeciw", .5f); yaw = katU + kier + (wstecz ? 180f : 0f) + R(-rozrzut, rozrzut); kr = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward; v = Mathf.Max(.7f, w.PredkoscRuchu(o.chod) / K) * R(.9f, 1.12f) * l.F("v", 1f); float dal = v * K * (czas + 1f); if (siatka && UnityEngine.AI.NavMesh.Raycast(p, p + kr * dal, out var hit, UnityEngine.AI.NavMesh.AllAreas) && hit.distance < dal * .92f) continue; bool kolizja = false; for (float t = 0f; t <= czas && !kolizja; t += .25f) if (Kolo(p + kr * v * K * t, t, kamMin)) kolizja = true; if (kolizja) continue; }
            else { if (Kolo(p, -1f, kamMin)) continue; yaw = pytP.HasValue ? Kat(pytP.Value - p) + R(-14f, 14f) : l.Ma("yaw") ? katU + l.F("yaw") + R(-rozrzut, rozrzut) : R(0f, 360f); }
            var kl = Klipy(typ, k); string klip = spacer ? (pula == "plaza" ? k ? "SpacerPlazaK" : "SpacerPlaza" : o.chod) : l.Ma("klipy") ? l.S("klipy").Split(',')[los.Next(l.S("klipy").Split(',').Length)] : kl[los.Next(kl.Length)]; var a1 = Dodaj("", pula == "plaza" && Z.O(zr).stPlaza >= 0 ? zr + ":p" : zr, p, yaw, klip, (float)los.NextDouble(), spacer ? 1f : R(.92f, 1.08f)); nrP++; if (a1 == null) continue; a1.tlum = true; float sk = R(.965f, 1.035f); a1.t.localScale *= sk; if (typ == "leza") { a1.ziemia = false; } dod++; if (patrz != null) a1.patrzNa = patrz;
            if (spacer) { a1.spacer = true; a1.kier = kr; a1.v = v * K; float vk = a1.c.PredkoscRuchu(klip); a1.c.Tempo = Mathf.Clamp(a1.v / (vk > .1f ? vk : 1.35f * K), .6f, 1.5f); Schowaj(o); }
            else if (pary > 0f && los.NextDouble() < pary && dod < n) { var p2 = p + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * R(.95f, 1.2f) * K; if (Stan(ref p2, siatka) && !Kolo(p2, -1f, kamMin)) { string z2 = lista[nrP++ % lista.Count]; var o2 = Z.O(z2); var k2 = Klipy(typ, o2.glos == "k1"); var a2 = Dodaj("", pula == "plaza" && Z.O(z2).stPlaza >= 0 ? z2 + ":p" : z2, p2, yaw + 180f + R(-10f, 10f), k2[los.Next(k2.Length)], (float)los.NextDouble(), R(.92f, 1.08f)); if (a2 != null) { a2.tlum = true; dod++; a1.patrzNa = null; } } }
        }
        Debug.Log("BRAX_FILM tłum " + typ + ": " + dod + " z " + n);
    }
    static float Kat(Vector3 f) => Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
    bool Stan(ref Vector3 p, bool siatka) { if (siatka) { if (!BraxZycie.NaSiatce(p, 1.1f * K, out var q) || new Vector2(q.x - p.x, q.z - p.z).sqrMagnitude > .3f * .3f * K * K) return false; p = q; } if (!Ziemia(p, out float y)) return false; p.y = y; return !Physics.CheckCapsule(p + Vector3.up * .55f * K, p + Vector3.up * 1.5f * K, .28f * K, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore); }
    // czy postać weszłaby w obiektyw
    bool Kolo(Vector3 p, float t, float min) { if (kamKl.Count == 0) return false; int n = t >= 0f ? 1 : 9; for (int i = 0; i < n; i++) { float tt = t >= 0f ? t : czas * i / 8f; if (kamKl[0].przyp != null) return false; Kamera(tt, out var kp, out _, out _, out _, out _); float h = kp.y - p.y; if (h > 2.3f * K || h < -1f * K) continue; kp.y = p.y; if ((kp - p).sqrMagnitude < min * min * K * K) return true; } return false; }
    /// <summary>wypełnia krzesła, leżaki i stołki miejsca z planu miasta</summary>
    void Miejsca(Lin l)
    {
        var m = Z.M(l.S("_0")); if (m == null) { uwagi.Add("nie ma miejsca " + l.S("_0")); return; } los = new System.Random((int)l.F("ziarno", 9)); string pula = l.S("pula", "miasto"); var lista = Pula(pula); int n = 0, max = (int)l.F("n", 40), nr = los.Next(50); foreach (var s in m.siedzenia.OrderBy(x => (x.p - srodek).sqrMagnitude)) { if (n >= max) break; if (los.NextDouble() > l.F("obsada", .85f) || Kolo(s.p, -1f, .9f)) continue; string zr = lista[nr++ % lista.Count]; var o = Z.O(zr); bool k = o.glos == "k1"; string klip = s.lezy ? k ? "LezakK" : "Lezak" : l.Ma("klipy") ? l.S("klipy").Split(',')[los.Next(l.S("klipy").Split(',').Length)] : new[] { "Siedzi", "SiedziMowi", "SiedziPije", "SiedziKibic" }[los.Next(4)]; var w = Wzor(pula == "plaza" && Z.O(zr).stPlaza >= 0 ? zr + ":p" : zr, out _); if (!w) continue; var a = Dodaj("", pula == "plaza" && Z.O(zr).stPlaza >= 0 ? zr + ":p" : zr, s.p, s.kat, klip, (float)los.NextDouble(), R(.9f, 1.1f)); if (a == null) continue; var r = BraxRuchy.R(w.model, s.lezy ? "Lezak" : "Siedzi"); float h = r != null ? r.h[0].y : -.45f; float y = s.y - ((w.biodra0.y + h * w.biodraY) * a.c.Skala - (s.lezy ? .10f : .075f) * o.wzrost * K); a.t.position = new Vector3(s.p.x, y, s.p.z); a.ziemia = false; a.tlum = true; n++; }
        Debug.Log("BRAX_FILM na miejscach " + m.nazwa + ": " + n + " z " + m.siedzenia.Length);
    }

    // ---------------- sędzia z areny: jego własne nagrane gesty ----------------
    GameObject sedzia; PlayableGraph grafS; AnimationClipPlayable pozaS; float sedT; double sedDl; bool sedPetla; readonly Dictionary<string, AnimationClip> sedK = new Dictionary<string, AnimationClip>(); Animator sedA;
    void Sedzia(Lin l)
    {
        BraxSedziaGali st = null; foreach (var q in FindObjectsByType<BraxSedziaGali>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (q.arena == (int)l.F("arena", 2) && q.prefab) st = q; if (!st) { uwagi.Add("nie ma sędziego"); return; }
        var g = Instantiate(st.prefab.gameObject, kosz); var s = g.GetComponent<BraxSedzia>(); var pole = typeof(BraxSedzia).GetField("ruchy", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); foreach (var r in (BraxSedzia.Ruch[])pole.GetValue(s)) if (r != null && r.klip) sedK[r.nazwa] = r.klip; DestroyImmediate(s); foreach (var a in g.GetComponentsInChildren<AudioSource>()) a.enabled = false; g.transform.SetParent(st.transform, false); var p = S(l.V("p", new Vector3(0f, 0f, -2.5f))); if (Ziemia(p, out float y)) p.y = y; g.transform.position = p; g.transform.rotation = Quaternion.Euler(0f, katU + l.F("yaw"), 0f); g.SetActive(true); sedzia = g; sedA = g.GetComponent<Animator>(); sedA.cullingMode = AnimatorCullingMode.AlwaysAnimate; Gest(l.S("gest", "Watch"), 0f); uwagi.Add("gesty sędziego: " + string.Join(",", sedK.Select(k => k.Key + " " + k.Value.length.ToString("0.0")))); st.enabled = false; sedStan = st;
    }
    BraxSedziaGali sedStan;
    void Gest(string n, float od) { if (!sedzia || !sedK.TryGetValue(n, out var k)) { uwagi.Add("nie ma gestu " + n); return; } if (grafS.IsValid()) grafS.Destroy(); grafS = PlayableGraph.Create("BRAX film sędzia"); grafS.SetTimeUpdateMode(DirectorUpdateMode.Manual); var w = AnimationPlayableOutput.Create(grafS, "Gest", sedA); pozaS = AnimationClipPlayable.Create(grafS, k); w.SetSourcePlayable(pozaS); grafS.Play(); sedT = od; sedDl = k.length; sedPetla = n == "Watch"; pozaS.SetTime(od); grafS.Evaluate(0f); }

    // ---------------- kamera ----------------
    sealed class Kl { public float t, fov, ost, rol, przesl; public Vector3 p, c; public string na, ostNa, przyp; } readonly List<Kl> kamKl = new List<Kl>(); float drganie = .25f; Camera kam; float przeslona = 2.8f; Vector3 gladko, gladkoC; bool maGladko; Quaternion ramaR = Quaternion.identity; Vector3 ramaP; bool maRama; float ramaSz = 8f;
    static Vector3 CR(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float ta, float tb, float tc, float td, float t) { float h = Mathf.Max(1e-4f, tc - tb), u = Mathf.Clamp01((t - tb) / h); Vector3 m1 = (c - a) / Mathf.Max(1e-4f, tc - ta) * h, m2 = (d - b) / Mathf.Max(1e-4f, td - tb) * h; float u2 = u * u, u3 = u2 * u; return (2f * u3 - 3f * u2 + 1f) * b + (u3 - 2f * u2 + u) * m1 + (-2f * u3 + 3f * u2) * c + (u3 - u2) * m2; }
    void Kamera(float t, out Vector3 p, out Vector3 c, out float fov, out float ost, out float rol)
    {
        int i = 0; while (i < kamKl.Count - 2 && kamKl[i + 1].t <= t) i++; var b = kamKl[i]; var d = kamKl[Mathf.Min(i + 1, kamKl.Count - 1)]; var a = kamKl[Mathf.Max(0, i - 1)]; var e = kamKl[Mathf.Min(kamKl.Count - 1, i + 2)]; float u = Mathf.Clamp01((t - b.t) / Mathf.Max(1e-4f, d.t - b.t)); u = b == d ? 0f : u; float us = u * u * (3f - 2f * u);
        Vector3 Pk(Kl q) => q.przyp != null ? q.p * K : S(q.p); Vector3 Ck(Kl q) { if (q.na == null) return q.przyp != null ? q.c * K : S(q.c); var w = Punkt(q.na, q.c); if (q.przyp != null) { Rama(q.przyp, out var rp, out var rr); w = Quaternion.Inverse(rr) * (w - rp); } return w; }
        p = b == d ? Pk(b) : CR(Pk(a), Pk(b), Pk(d), Pk(e), a.t, b.t, d.t, e.t, t); c = b == d ? Ck(b) : CR(Ck(a), Ck(b), Ck(d), Ck(e), a.t, b.t, d.t, e.t, t); fov = Mathf.Lerp(b.fov, d.fov, us); rol = Mathf.Lerp(b.rol, d.rol, us); float O(Kl q, Vector3 pk) => q.ostNa != null ? Vector3.Distance(WSwiat(q, pk), Punkt(q.ostNa, Vector3.zero)) : q.ost * K; ost = Mathf.Lerp(O(b, Pk(b)), O(d, Pk(d)), us); if (b.ostNa != null && b.ostNa == d.ostNa) ost = Vector3.Distance(WSwiat(b, p), Punkt(b.ostNa, Vector3.zero)); if (b.ost < 0f) ost = -1f;
        if (b.przyp != null && maRama) { p = ramaP + ramaR * p; c = ramaP + ramaR * c; }
    }
    Vector3 WSwiat(Kl q, Vector3 p) => q.przyp != null && maRama ? ramaP + ramaR * p : p;
    void Rama(string n, out Vector3 p, out Quaternion r) { p = srodek; r = uklad; if (wozN.TryGetValue(n, out var w)) { p = w.t.position; r = Quaternion.Euler(0f, w.t.eulerAngles.y, 0f); } else if (rzN.TryGetValue(n, out var q)) { p = q.t.position; r = Quaternion.Euler(0f, (q.t.rotation * Quaternion.Inverse(Quaternion.Euler(q.kor))).eulerAngles.y, 0f); } else if (wgN.TryGetValue(n, out var a)) { p = a.t.position; r = Quaternion.Euler(0f, a.t.eulerAngles.y, 0f); } }
    /// <summary>„B” = głowa aktora, „B:biodra”, „B:oczy”, auto albo rzecz = jej środek; c to dodatkowe przesunięcie w metrach</summary>
    Vector3 Punkt(string s, Vector3 c)
    {
        int pl = s.IndexOf('+'); if (pl > 0) { string kon = s.Contains(":") ? s.Substring(s.IndexOf(':')) : ""; string s1 = s.Substring(0, pl), s2 = s.Substring(pl + 1); if (kon != "" && !s1.Contains(":")) s1 += kon; return (Punkt(s1, Vector3.zero) + Punkt(s2, Vector3.zero)) * .5f + uklad * c * K; } string n = s, m = ""; int d = s.IndexOf(':'); if (d > 0) { n = s.Substring(0, d); m = s.Substring(d + 1); } if (n == "sedzia" && sedzia) return sedA.isHuman ? sedA.GetBoneTransform(HumanBodyBones.Head).position + c * K : sedzia.transform.position + Vector3.up * 1.6f * K + c * K;
        if (wgN.TryGetValue(n, out var a)) { var q = m == "biodra" ? a.c.Biodra : m == "stopy" ? a.t.position : a.c.GlowaPoz + (m == "oczy" ? Vector3.up * .075f * K : Vector3.zero); return q + Quaternion.Euler(0f, a.t.eulerAngles.y, 0f) * c * K; } if (wozN.TryGetValue(n, out var w)) return w.t.position + Quaternion.Euler(0f, w.t.eulerAngles.y, 0f) * (c + Vector3.up * .7f) * K; if (rzN.TryGetValue(n, out var r)) return r.t.position + Quaternion.Euler(0f, r.t.eulerAngles.y, 0f) * c * K; return S(c);
    }

    // ---------------- hala jak na gali: światła domowe przygaszone, zostają reflektory ujęcia ----------------
    Lin halaL; bool halaOk; readonly List<(Light l, float i)> domowe = new List<(Light, float)>();
    void Hala_()
    {
        if (halaL == null) return; if (!halaOk) { halaOk = true; foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type != LightType.Directional && l.enabled && !l.transform.IsChildOf(scena) && (l.transform.position - srodek).sqrMagnitude < 75f * 75f * K * K) domowe.Add((l, l.intensity)); } float x = halaL.F("_0", .35f), o = halaL.F("otoczenie", .4f); foreach (var (l, i) in domowe) if (l) l.intensity = i * x; RenderSettings.ambientSkyColor *= o; RenderSettings.ambientEquatorColor *= o; RenderSettings.ambientGroundColor *= o; RenderSettings.reflectionIntensity *= Mathf.Lerp(1f, o, .7f); var s = RenderSettings.sun; if (s) s.intensity = 0f;
    }
    // dym spod opon, mgiełka i kurz: miękkie kłęby
    sealed class Dymek { public Lin l; public ParticleSystem p; public float reszta; } readonly List<Dymek> dymki = new List<Dymek>(); Material mKlab;
    ParticleSystem Czastki(string n, Material m, int ile) { var g = new GameObject(n); g.transform.SetParent(scena, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var u = p.main; u.playOnAwake = false; u.loop = false; u.simulationSpace = ParticleSystemSimulationSpace.World; u.maxParticles = ile; var e = p.emission; e.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; return p; }
    static Material Przejrzysty(Texture t, bool dodaj) { var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", dodaj ? 2f : 0f); m.SetOverrideTag("RenderType", "Transparent"); m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)(dodaj ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); m.SetInt("_SrcBlendAlpha", (int)BlendMode.One); m.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; m.SetTexture("_BaseMap", t); return m; }
    static Texture2D Klab() { var t = new Texture2D(128, 128, TextureFormat.RGBA32, true); for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float d = new Vector2(x - 63.5f, y - 63.5f).magnitude / 63.5f, n = Mathf.PerlinNoise(x * .045f + 3f, y * .045f) * .6f + Mathf.PerlinNoise(x * .11f, y * .11f + 7f) * .4f; float a = Mathf.SmoothStep(0f, 1f, 1f - d) * Mathf.Lerp(.45f, 1.1f, n); t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a))); } t.Apply(); return t; }
    void Dymki(float dt)
    {
        foreach (var d in dymki)
        {
            var l = d.l; if (T < l.F("t", -99f) || T > l.F("do", 999f)) continue; d.reszta += dt * l.F("ile", 30f); Vector3 p0 = S(l.V("p", Vector3.zero)); var r = uklad; if (l.Ma("przyp")) { Rama(l.S("przyp"), out var rp, out r); p0 = rp + r * l.V("p", Vector3.zero) * K; } ColorUtility.TryParseHtmlString("#" + l.S("kolor", "d8d4cc"), out var k); var roz = l.V("roz", new Vector3(.1f, .05f, .1f)); var rr = l.Z("r", new Vector2(.5f, 1.6f)); float zy = l.F("zycie", 1.4f); var v = r * l.V("v", new Vector3(0f, .4f, 0f)) * K;
            for (; d.reszta >= 1f; d.reszta -= 1f) { var q = new ParticleSystem.EmitParams { position = p0 + r * new Vector3(R(-1f, 1f) * roz.x, R(-1f, 1f) * roz.y, R(-1f, 1f) * roz.z) * K, velocity = v + new Vector3(R(-.35f, .35f), R(-.1f, .3f), R(-.35f, .35f)) * K, startSize = R(rr.x, rr.y) * K, startLifetime = zy * R(.7f, 1.2f), rotation = R(0f, 360f), angularVelocity = R(-20f, 20f) }; k.a = l.F("alfa", .18f) * R(.6f, 1.1f); q.startColor = k; d.p.Emit(q, 1); }
        }
    }
    void DodajDym(Lin l) { if (!mKlab) mKlab = Przejrzysty(Klab(), false); var p = Czastki("FILM dym", mKlab, 2500); var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .15f), new GradientAlphaKey(.5f, .6f), new GradientAlphaKey(0f, 1f) }); c.color = g; var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .45f, 1f, 1.5f)); dymki.Add(new Dymek { l = l, p = p }); }
    // błyski aparatów na trybunach
    ParticleSystem blyski; float blReszta; List<BraxTrybunyMM.Fotel> foteleB; Lin blyskiL;
    void Blyski(float dt) { if (blyskiL == null || foteleB == null || foteleB.Count == 0) return; if (!blyski) blyski = Czastki("FILM błyski", Przejrzysty(Kropla(), true), 200); blReszta += dt * blyskiL.F("_0", 10f); for (; blReszta >= 1f; blReszta -= 1f) { var f = foteleB[los.Next(foteleB.Count)]; var q = new ParticleSystem.EmitParams { position = f.stopa + Vector3.up * 1.35f * K, startSize = R(.35f, .8f) * K, startLifetime = R(.05f, .11f), startColor = new Color(1f, 1f, 1f, 1f) }; blyski.Emit(q, 1); } }

    // ---------------- światło i obraz ----------------
    Lin slonceL; void Slonce_()
    {
        if (slonceL == null) return; var l = RenderSettings.sun; if (!l) return; float a = (slonceL.Ma("wzgl") ? katU + slonceL.F("wzgl") : slonceL.F("az", 216f)) * Mathf.Deg2Rad, h = slonceL.F("wys", 9f) * Mathf.Deg2Rad; var k = new Vector3(Mathf.Sin(a) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(a) * Mathf.Cos(h)); l.transform.rotation = Quaternion.LookRotation(-k, Vector3.up); if (slonceL.Ma("moc")) l.intensity = slonceL.F("moc"); if (slonceL.Ma("kolor") && ColorUtility.TryParseHtmlString("#" + slonceL.S("kolor"), out var c)) l.color = c; Shader.SetGlobalVector("_MM127Slonce", new Vector4(k.x, k.y, k.z, 1f)); Shader.SetGlobalVector("_BraxZorza", new Vector4(k.x, k.y, k.z, 1f)); if (slonceL.Ma("otoczenie")) { float o = slonceL.F("otoczenie"); RenderSettings.ambientSkyColor *= o; RenderSettings.ambientEquatorColor *= o; RenderSettings.ambientGroundColor *= o; }
    }
    sealed class Lampa { public Light l; public Lin w; } readonly List<Lampa> lampy = new List<Lampa>(); Volume obraz; DepthOfField dof; readonly List<(Light l, float i)> przygaszone = new List<(Light, float)>();
    void Swiatlo(Lin l)
    {
        var g = new GameObject("FILM światło"); g.transform.SetParent(scena, false); var q = g.AddComponent<Light>(); q.type = l.S("typ", "spot") == "punkt" ? LightType.Point : LightType.Spot; float zas = l.F("zasieg", 14f) * K; q.range = zas; q.spotAngle = l.F("kat", 40f); q.innerSpotAngle = q.spotAngle * .5f; q.color = ColorUtility.TryParseHtmlString("#" + l.S("kolor", "fff2e0"), out var kol) ? kol : Color.white; q.shadows = l.F("cien", 0f) > 0f ? LightShadows.Soft : LightShadows.None; q.shadowStrength = .9f; q.renderMode = LightRenderMode.ForcePixel; lampy.Add(new Lampa { l = q, w = l }); q.intensity = BraxWejscieMM.Moc(l.F("e", 1.2f), l.F("d", 4f) * K, zas);
    }
    void UstawLampy() { foreach (var q in lampy) { var l = q.w; Vector3 p, c; if (l.Ma("przyp")) { Rama(l.S("przyp"), out var rp, out var rr); p = rp + rr * l.V("p", Vector3.up * 3f) * K; c = rp + rr * l.V("c", Vector3.up) * K; } else { p = S(l.V("p", Vector3.up * 3f)); c = l.Ma("na") ? Punkt(l.S("na"), l.V("c", Vector3.zero)) : S(l.V("c", Vector3.up)); } q.l.transform.position = p; if (c != p) q.l.transform.rotation = Quaternion.LookRotation(c - p); } }
    void Obraz(Lin l)
    {
        var v = new GameObject("FILM obraz"); v.transform.SetParent(scena, false); obraz = v.AddComponent<Volume>(); obraz.isGlobal = true; obraz.priority = 200f; obraz.weight = 1f; var pr = ScriptableObject.CreateInstance<VolumeProfile>(); obraz.profile = pr; var st = VolumeManager.instance.stack; var c0 = st?.GetComponent<ColorAdjustments>(); var b0 = st?.GetComponent<Bloom>();
        var ca = pr.Add<ColorAdjustments>(); float e0 = c0 ? c0.postExposure.value : 0f, k0 = c0 ? c0.contrast.value : 0f, n0 = c0 ? c0.saturation.value : 0f; ca.postExposure.Override(e0 + (l != null ? l.F("eksp") : 0f)); ca.contrast.Override(Mathf.Clamp(k0 + (l != null ? l.F("kontrast", 6f) : 6f), -100f, 100f)); ca.saturation.Override(Mathf.Clamp(n0 + (l != null ? l.F("nasycenie", 4f) : 4f), -100f, 100f));
        var wi = pr.Add<Vignette>(); wi.intensity.Override(l != null ? l.F("winieta", .24f) : .24f); wi.smoothness.Override(.6f); if (l != null && l.Ma("bloom")) { var bl = pr.Add<Bloom>(); bl.intensity.Override(l.F("bloom")); bl.threshold.Override(l.F("prog", b0 ? b0.threshold.value : 1f)); bl.scatter.Override(.72f); }
        if (l != null && (l.Ma("cieple") || l.Ma("tint"))) { var wb = pr.Add<WhiteBalance>(); wb.temperature.Override(l.F("cieple")); wb.tint.Override(l.F("tint")); } var mb = pr.Add<MotionBlur>(); mb.intensity.Override(0f); var fg = pr.Add<FilmGrain>(); fg.intensity.Override(0f); dof = pr.Add<DepthOfField>(); dof.mode.Override(DepthOfFieldMode.Off); dof.focusDistance.Override(4f); dof.aperture.Override(przeslona); dof.focalLength.Override(50f);
    }

    // ---------------- przygotowanie i przebieg ----------------
    float czas = 3f, przed = 1.5f, migawka = .5f; int W = 1080, H = 1920, probki = 8; string tryb = "pelny"; readonly List<Vector3> wolno = new List<Vector3>(); readonly List<Lin> zdarz = new List<Lin>(); int nrZd; float T, Rn; bool gra; bool ukryjMiejscowych; float zasieg = 1f;
    float Tempo(float t) { float w = 1f; foreach (var q in wolno) { float k = Mathf.Min(Mathf.InverseLerp(q.x - .06f, q.x + .03f, t), Mathf.InverseLerp(q.y + .12f, q.y - .05f, t)); w = Mathf.Min(w, Mathf.Lerp(1f, q.z, Mathf.SmoothStep(0f, 1f, k))); } return w; }
    public static string Zacznij(string nazwa, string tryb, string katalog)
    {
        if (Jest) return "już kręci"; if (!Application.isPlaying || !G) return "najpierw graj i wejdź do miasta"; if (Tresc(katalog, nazwa) == null) return "nie ma ujęcia " + nazwa; var g = new GameObject("FILM reżyser"); var f = g.AddComponent<BraxFilmMM>(); f.nazwa = nazwa; f.tryb = tryb; f.katalog = katalog; Jest = f; Wynik = "kręci " + nazwa; try { f.Czytaj(nazwa); } catch (Exception e) { Wynik = "zły plik: " + e.Message; Destroy(g); Jest = null; return Wynik; } f.StartCoroutine(f.Straz()); return "kręcę " + nazwa + " (" + tryb + ")";
    }
    public static string Stop() { if (!Jest) return "nic nie kręci"; Jest.Zakoncz("przerwane"); return "przerwane"; }
    IEnumerator Straz() { var e = Krec(); while (true) { bool dalej; try { dalej = e.MoveNext(); } catch (Exception x) { Debug.LogException(x); Zakoncz("BŁĄD " + x.Message + " @ " + (x.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim()); yield break; } if (!dalej) yield break; yield return e.Current; } }

    // ustawienia, które po ujęciu wracają
    float lod0, cien0, fix0 = .02f; bool vsync; int msaa0; RenderTexture cel0; int aniso0; Vector3 gp0; float gy0; float[] warstwy0; bool hud; readonly List<Renderer> schowaneR = new List<Renderer>(); AntialiasingMode aa0; UniversalAdditionalCameraData uk; float skala0 = 1f; float far0; bool zapisane; float fov0; float nast0, obs0;
    void Zapamietaj()
    {
        kam = G.view; uk = kam.GetComponent<UniversalAdditionalCameraData>(); lod0 = QualitySettings.lodBias; cien0 = QualitySettings.shadowDistance; cel0 = kam.targetTexture; far0 = kam.farClipPlane; fov0 = kam.fieldOfView; if (uk) aa0 = uk.antialiasing; nast0 = BraxTrybunyMM.Nastroj; obs0 = BraxTrybunyMM.Obsada; warstwy0 = kam.layerCullDistances; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u) { skala0 = u.renderScale; u.renderScale = 1f; } zapisane = true; fix0 = Time.fixedDeltaTime; Time.fixedDeltaTime = 1f / 120f;
    }
    static void Stat(string n, float v) { var p = typeof(BraxPogodaMM).GetProperty(n, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); if (p != null) p.GetSetMethod(true)?.Invoke(null, new object[] { v }); }
    // auta z salonu BRAXHORN: gra sama składa je na parkingu klientów (koła, fotel, kierownica), tak jak po kupnie, tylko bez zapisywania zakupu
    static readonly Dictionary<string, GameObject> zSalonu = new Dictionary<string, GameObject>();
    static string Plik(string s) => s.StartsWith("salon:") ? s.Substring(6) : null;
    IEnumerator Salon(List<string> pliki)
    {
        pliki.RemoveAll(p => zSalonu.TryGetValue(p, out var g) && g); if (pliki.Count == 0) yield break; var m = Z.M("SALON"); if (m == null) { uwagi.Add("nie ma salonu"); yield break; } var w = Idz(m.wejscie + Vector3.up * .1f, 70f); while (w.MoveNext()) yield return w.Current; BraxChampionsSalonSprzedaz sp = null; for (float t0 = Time.realtimeSinceStartup; !sp && Time.realtimeSinceStartup - t0 < 60f;) { sp = FindAnyObjectByType<BraxChampionsSalonSprzedaz>(FindObjectsInactive.Include); yield return null; } if (!sp) { uwagi.Add("salon się nie wczytał"); yield break; }
        var b = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; var dost = typeof(BraxChampionsSalonSprzedaz).GetMethod("Dostarcz", b); var od = (Dictionary<string, GameObject>)typeof(BraxChampionsSalonSprzedaz).GetField("odebrane", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
        foreach (var p in pliki) { int i = Array.FindIndex(sp.pliki, q => q.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0); if (i < 0) i = Array.FindIndex(sp.nazwy, q => q.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0); if (i < 0) { uwagi.Add("salon nie ma " + p + "; ma: " + string.Join(", ", sp.pliki.Select((q, k) => q + "=" + sp.nazwy[k]))); continue; } dost.Invoke(sp, new object[] { i }); if (od.TryGetValue("SALON | " + sp.pliki[i], out var g) && g) { zSalonu[p] = g; Debug.Log("BRAX_FILM z salonu " + p + " = " + sp.nazwy[i]); } else uwagi.Add("salon nie oddał " + p); } yield return null;
    }
    IEnumerator Idz(Vector3 gp, float dlugo)
    {
        G.enabled = true; G.TravelTo(gp, 0f); G.enabled = false; float spok = 0f, t0 = Time.realtimeSinceStartup; yield return null; while (Time.realtimeSinceStartup - t0 < dlugo) { G.transform.position = gp; spok = BraxChampionsObszary.Laduje > 0 ? 0f : spok + Time.unscaledDeltaTime; if (spok > 3f && Time.realtimeSinceStartup - t0 > 7f) break; yield return null; }
    }
    IEnumerator Krec()
    {
        K = Z ? Z.K : 1.2944444f; Lin Jedno(string s) => linie.LastOrDefault(x => x.co == s); float N(string s, float d) { var q = Jedno(s); return q != null ? q.F("_0", d) : d; } czas = N("czas", 3f); przed = N("przed", 1.5f); probki = (int)N("probki", 8); migawka = N("migawka", .5f); var roz = Jedno("rozmiar"); if (roz != null) { W = (int)roz.F("_0"); H = (int)roz.F("_1"); } if (tryb == "4k") { W = 2160; H = 3840; } if (tryb == "proba") { W = 540; H = 960; probki = 1; } if (tryb == "klatki") probki = 4;
        zasieg = N("zasieg", 1f); foreach (var l in linie.Where(x => x.co == "wolno")) wolno.Add(new Vector3(l.F("od"), l.F("do"), l.F("x", .3f)));
        kosz = new GameObject("FILM kosz").transform; kosz.gameObject.SetActive(false); scena = new GameObject("FILM scena").transform; gp0 = G.transform.position; gy0 = G.transform.eulerAngles.y; braxWidac = BraxWalkaMM.Jest && BraxWalkaMM.Jest.cialoGracza ? BraxWalkaMM.Jest.cialoGracza.GetComponentsInChildren<Renderer>(true).Select(r => r.enabled).ToArray() : null;
        if (Jedno("pogoda") != null) { var po = Jedno("pogoda"); int st = (int)po.F("_0"); BraxPogodaMM.Ustaw((BraxPogodaMM.Stan)st); Stat("Zachmurzenie", po.F("chmury", st == 0 ? .06f : .45f)); Stat("Deszcz", po.F("deszcz", 0f)); Stat("Mokro", po.F("mokro", 0f)); Stat("Burzowo", 0f); Stat("Tecza", 0f); } if (Jedno("pora") != null) BraxChampionsNiebo.UstawZegar = N("pora", 900f);
        G.enabled = false; var zs = linie.Where(x => x.co == "auto" && Plik(x.S("_1")) != null).Select(x => Plik(x.S("_1"))).Concat(linie.Where(x => x.co == "ruch" && x.Ma("auta")).SelectMany(x => x.S("auta").Split(',')).Select(Plik).Where(x => x != null)).Distinct().ToList(); if (zs.Count > 0) { var ws = Salon(zs); while (ws.MoveNext()) yield return ws.Current; }
        // gdzie: gracz staje w pobliżu, żeby doczytały się dzielnice i wnętrza
        var gr = Jedno("gracz"); if (gr != null) { var gp = gr.Ma("miejsce") && Z && Z.M(gr.S("miejsce")) != null ? Z.M(gr.S("miejsce")).wejscie + Vector3.up * .1f : gr.Ma("plan") ? new Vector3(gr.V("plan", Vector3.zero).x * K, gr.F("y", 1.2f), gr.V("plan", Vector3.zero).z * K) : new Vector3(gr.F("_0"), gr.F("_1"), gr.F("_2")); if ((gp - G.transform.position).sqrMagnitude > 9f) { var w = Idz(gp, N("czekaj", 70f)); while (w.MoveNext()) yield return w.Current; } }
        Srodek(Jedno("srodek")); slonceL = Jedno("slonce"); halaL = Jedno("hala"); Debug.Log("BRAX_FILM " + nazwa + " środek " + srodek.ToString("F2") + " obrót " + katU.ToString("F0")); Zapamietaj(); Czysc(); if (Z && Jedno("miejscowi") != null) { ukryjMiejscowych = true; foreach (var o in Z.osoby) Schowaj(o); }
        foreach (var l in linie.Where(x => x.co == "kam")) { var q = new Kl { t = l.t, p = l.V("p", new Vector3(0f, 1.5f, -4f)), c = l.V("c", l.Ma("na") ? Vector3.zero : Vector3.up), na = l.S("na", null), fov = l.F("fov", 40f), rol = l.F("rol"), przyp = l.S("przyp", null) }; var os = l.S("ost", ""); if (os == "") q.ost = -1f; else if (float.TryParse(os, NumberStyles.Float, CI, out var od)) q.ost = od; else q.ostNa = os; if (l.Ma("drganie")) drganie = l.F("drganie"); if (l.Ma("przeslona")) przeslona = l.F("przeslona"); if (l.Ma("sprezyna")) ramaSz = l.F("sprezyna"); kamKl.Add(q); } kamKl.Sort((a, b) => a.t.CompareTo(b.t)); if (kamKl.Count == 0) kamKl.Add(new Kl { p = new Vector3(0f, 1.6f, -5f), c = new Vector3(0f, 1.2f, 0f), fov = 40f, ost = -1f });
        foreach (var l in linie) switch (l.co)
            {
                case "ukryj": { var t = Szukaj(l.S("_0"), srodek); if (t) foreach (var r in t.GetComponentsInChildren<Renderer>()) if (!r.forceRenderingOff) { r.forceRenderingOff = true; schowaneR.Add(r); } break; }
                case "aktor": { var p = S(l.V("p", new Vector3(l.F("x"), l.F("y"), l.F("z")))); bool zi = l.F("ziemia", 1f) > 0f; if (zi && Ziemia(p, out float y)) p.y = y; var a = Dodaj(l.S("_0"), l.S("_1"), p, katU + l.F("yaw"), l.S("klip", "Stoi1"), l.F("faza"), l.F("tempo", 1f)); if (a != null) { a.ziemia = zi; a.piesc = l.F("piesci", l.S("klip").StartsWith("Garda") ? 1f : 0f) > 0f; a.piescW = a.piesc ? 1f : 0f; Schowaj(a.wzor); if (l.Ma("patrz")) a.patrzNa = l.S("patrz"); if (l.Ma("przy")) { Rama(l.S("przy"), out var rp, out var rr); a.przy = wozN.TryGetValue(l.S("przy"), out var ww) ? ww.t : rzN.TryGetValue(l.S("przy"), out var rz) ? rz.t : null; if (a.przy) { a.ziemia = false; var lp = l.V("p", Vector3.zero) * K; a.lokP = Quaternion.Inverse(a.przy.rotation) * (rr * lp); a.lokY = l.F("yaw") + rr.eulerAngles.y - a.przy.eulerAngles.y; if (l.F("fotel", 0f) > 0f) a.lokP -= Vector3.up * Biodra(a.c, l.S("klip", "Kierowca")); } } } break; }
                case "auto": { var tr = Trasa(l.S("trasa", "0,0;0,10"), false); var w = DodajAuto(l.S("_0"), l.S("_1"), tr, l.F("s"), l.F("v"), l.F("a", 0f), l.F("vm", l.F("v"))); if (w != null) { w.staly = l.F("stale", 0f) > 0f; if (l.Ma("siad")) w.fotel += l.V("siad", Vector3.zero) * K; if (l.Ma("reflektory")) Reflektory(w, l.F("reflektory")); string kr = l.S("kierowca", "los"); if (kr == "los") { var pu = Pula("miasto"); kr = pu[los.Next(pu.Count)]; } if (kr != "brak") Wsadz(w, kr, -1, l.S("nk", "")); if (l.Ma("pasazer") && w.miejsca.Length > 0) Wsadz(w, l.S("pasazer"), 0, l.S("np", "")); } break; }
                case "ruch": Ruch(l); break;
                case "rzecz": DodajRzecz(l); break;
                case "sedzia": Sedzia(l); break;
                case "trybuny": trybL = l; break;
                case "swiatlo": Swiatlo(l); break;
                case "snop": Snop(l); break;
                case "mikrofon": Mikrofon(l); break;
                case "dym": DodajDym(l); break;
                case "blyski": blyskiL = l; break;
                case "bezruchu": if (BraxPojazdyMM.Jest) foreach (var q in BraxPojazdyMM.Jest.wozy) if (q.t) { foreach (var r in q.t.GetComponentsInChildren<Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; schowaneR.Add(r); } if (q.kierowca) Schowaj(q.kierowca); } break;
            }
        if (trybL != null) Trybuny_(trybL); foreach (var l in linie.Where(x => x.co == "miejsca")) Miejsca(l); foreach (var l in linie.Where(x => x.co == "tlum")) Tlum(l); Obraz(Jedno("obraz")); foreach (var l in linie) if (l.kto != null || l.co == "cios" || l.co == "gest" || l.co == "rekawice") zdarz.Add(l); zdarz.Sort((a, b) => a.t == b.t ? a.nr.CompareTo(b.nr) : a.t.CompareTo(b.t));
        Kamera0(); QualitySettings.lodBias = Mathf.Max(lod0, 6f); QualitySettings.shadowDistance = cien0; if (zasieg > 1f) kam.farClipPlane = far0 * zasieg; if (uk) uk.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "FILM klatka" }; rt.Create(); suma = new RenderTexture(W, H, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); suma.Create(); mat = new Material(Shader.Find("Hidden/BraxFilmSuma")); kam.targetTexture = rt; kam.ResetAspect();
        // rozbieg bez nagrywania
        T = -przed; Rn = 0f; gra = true; int kr0 = Mathf.CeilToInt(przed * 30f); for (int i = 0; i < kr0; i++) { Time.timeScale = 1f; Time.captureDeltaTime = 1f / 30f; yield return null; }
        T = 0f; Rn = 0f; if (tryb == "proba") { var ar = Arkusz(); while (ar.MoveNext()) yield return ar.Current; Zakoncz("arkusz " + nazwa); yield break; }
        Koder(); int klatek = Mathf.RoundToInt(czas * 30f); var kon = new WaitForEndOfFrame(); float otw = migawka / 30f / probki, zam = (1f - migawka) / 30f + otw; Time.captureDeltaTime = otw; float t1 = Time.realtimeSinceStartup;
        for (int f = 0; f < klatek; f++)
        {
            Wyczysc(suma); for (int s = 0; s < probki; s++) { drg = new Vector2(Halton(s + 1, 2) - .5f, Halton(s + 1, 3) - .5f); yield return kon; mat.SetFloat("_Waga", 1f / probki); Graphics.Blit(rt, suma, mat, 0); Time.captureDeltaTime = s == probki - 1 ? zam : otw; Time.timeScale = Tempo(T); }
            Zapisz_(); if (f == 0 || f == klatek / 2 || f == klatek - 1) Podglad(f == 0 ? "a" : f == klatek - 1 ? "c" : "b"); if (f % 15 == 0) Wynik = "kręci " + nazwa + " " + f + "/" + klatek;
        }
        kod.Dispose(); kod = null; Zakoncz("gotowe " + nazwa + ", klatek " + klatek + ", " + W + "x" + H + ", próbek " + probki + ", " + (Time.realtimeSinceStartup - t1).ToString("0") + " s");
    }
    bool trybunyMoje, ognisko; float nastroj = .9f;
    void Srodek(Lin l)
    {
        srodek = G.transform.position; katU = 0f; if (l == null) return; string r = l.S("_0"); if (r == "swiat") srodek = new Vector3(l.F("_1"), l.F("_2"), l.F("_3")); else if (r == "plan") srodek = new Vector3(l.F("_1") * K, l.F("y", 1.5f), l.F("_2") * K); else if (r == "miejsce") { var m = Z.M(l.S("_1")); if (m != null) srodek = l.F("wejscie", 0f) > 0f ? m.wejscie : m.srodek; else uwagi.Add("nie ma miejsca " + l.S("_1")); } else if (r == "arena") { bool j = false; foreach (var q in FindObjectsByType<BraxSedziaGali>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (q.arena == (int)l.F("_1", 2f)) { srodek = q.transform.position; katU = q.transform.eulerAngles.y; j = true; } if (!j) uwagi.Add("hala niewczytana"); } else if (r == "obiekt") { var t = Szukaj(l.S("_1"), srodek); if (t) srodek = t.position; else uwagi.Add("nie ma obiektu " + l.S("_1")); }
        katU += l.F("yaw"); uklad = Quaternion.Euler(0f, katU, 0f); srodek += uklad * l.V("przesun", Vector3.zero) * K; if (l.F("ziemia", 1f) > 0f && r != "arena" && Ziemia(srodek, out float y, l.F("zgory", 1.5f), 12f)) srodek.y = y;
    }
    void Ruch(Lin l)
    {
        var tr = Trasa(l.S("trasa"), false); int n = (int)l.F("n", 5); los = new System.Random((int)l.F("ziarno", 3)); var p = BraxPojazdyMM.Jest; var naz = l.Ma("auta") ? l.S("auta").Split(',').ToList() : p.wozy.Where(w => w.rodzaj == 0 && w.t).Select(w => w.nazwa).Distinct().ToList(); var lu = Pula("miasto"); float s = l.F("s"); for (int i = 0; i < n; i++) { var w = DodajAuto("", naz[(i * 5 + los.Next(3)) % naz.Count], tr, s, l.F("v", 11f), 0f, l.F("v", 11f)); if (w != null) Wsadz(w, lu[(i * 7 + 3) % lu.Count], -1, ""); s += l.F("odstep", 16f) * R(.75f, 1.35f); }
    }

    // ---------------- co krok ----------------
    void Czysc() { foreach (var r in G.GetComponentsInChildren<Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; schowaneR.Add(r); } if (G.contactShadow) foreach (var r in G.contactShadow.GetComponentsInChildren<Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; schowaneR.Add(r); } }
    void Update()
    {
        if (!gra) return; float dt = Time.deltaTime; T += dt; if (T > 0f) Rn += Time.timeScale > .001f ? dt / Time.timeScale : 0f; while (nrZd < zdarz.Count && zdarz[nrZd].t <= T) { var z = zdarz[nrZd++]; try { Zdarzenie(z); } catch (Exception e) { uwagi.Add("linia " + z.nr + ": " + e.Message); } }
        foreach (var a in akt) Rusz(a, dt); Bijatyka(dt); foreach (var w in wozy) Jedz(w, dt); foreach (var r in rzeczy) RuchRzeczy(r, dt); Dymki(dt); Blyski(dt); foreach (var a in akt) if (a.przy) a.t.SetPositionAndRotation(a.przy.position + a.przy.rotation * a.lokP, a.przy.rotation * Quaternion.Euler(0f, a.lokY, 0f));
        if (grafS.IsValid()) { sedT += dt; pozaS.SetTime(sedPetla ? sedT % sedDl : Math.Min(sedT, sedDl)); grafS.Evaluate(0f); }
        if (trybunyMoje) { BraxTrybunyMM.Nastroj = nastroj; BraxTrybunyMM.MaOgnisko = ognisko; BraxTrybunyMM.Ognisko = srodek; }
    }
    void Zdarzenie(Lin l)
    {
        if (l.co == "cios") { ZadajCios(l); return; } if (l.co == "rekawice") { Rekawice(l); return; } if (l.co == "gest") { Gest(l.S("_0", l.S("klip")), l.F("od")); return; } if (l.kto != null && wozN.TryGetValue(l.kto, out var w)) { if (l.Ma("vm")) w.vm = l.F("vm") * K; if (l.Ma("a")) w.a = l.F("a") * K; return; } var a = A(l.kto); if (a == null) return;
        switch (l.co)
        {
            case "piesci": a.piesc = l.F("_0", 1f) > 0f; a.reka = l.S("reka", ""); break;
            case "graj": a.c.Graj(l.S("klip"), l.F("lacz", .3f), l.F("tempo", 1f), true, l.F("od")); a.idzie = false; break;
            case "idz": a.cel = S(l.V("p", new Vector3(l.F("x"), 0f, l.F("z")))); a.v = l.F("v", 1.35f) * K; a.idzie = true; a.stan = l.F("stan", 1f) > 0f; if (l.Ma("klip")) a.chod = l.S("klip"); a.potem = l.S("potem", "StoiTwardo"); a.vc = l.Ma("od") ? l.F("od") * K : a.vc; if (l.Ma("przysp")) a.przysp = l.F("przysp"); a.yawDo = l.Ma("yaw") ? katU + l.F("yaw") : float.NaN; break;
            case "obrot": a.yawDo = katU + l.F("yaw"); a.obrotSz = l.F("szybko", 4f); break;
            case "patrz": a.patrzNa = l.S("_0", null); if (a.patrzNa == "brak") { a.patrzNa = null; a.c.maPatrzec = false; } break;
            case "tempo": a.c.Tempo = l.F("_0", 1f); break;
            case "zdejmij": Zdejmij(a, l); break;
            default: uwagi.Add("nie znam " + l.co); break;
        }
    }
    // lot po ciosie liczony przez fizykę; kto stoi na drodze, też się przewraca
    void Lec(Akt a, Akt bijacy, Vector3 v, Vector3 ob, float siatka)
    {
        a.lot = true; a.idzie = a.spacer = false; a.piesc = false; var byli = new HashSet<Akt> { a, bijacy }; var l = BraxLotMM.Rzuc(a.c, a.t, v, ob, K, srodek, siatka > 0f ? siatka * K : 0f); if (!l) { a.lot = false; a.c.Graj("Nokaut", .1f, 1.35f, true); return; }
        l.naLocie = x => { var p = x.Predkosc; if (p.magnitude < 2.2f * K) return; var kl = x.Klatka; foreach (var n in akt) if (n.woz == null && !n.lot && !byli.Contains(n)) { var d = n.t.position - kl; if (Mathf.Abs(d.y + K) > 1.3f * K) continue; d.y = 0f; if (d.sqrMagnitude > .66f * .66f * K * K) continue; byli.Add(n); var h = p; h.y = 0f; var dd = (d.normalized * .3f + h.normalized * .7f).normalized; Lec(n, a, dd * h.magnitude * .75f + Vector3.up * 1.6f * K, Vector3.Cross(Vector3.up, dd) * 2.8f + Vector3.up * R(-2.5f, 2.5f), siatka); x.Wytrac(.62f); return; } };
    }
    void Rusz(Akt a, float dt)
    {
        if (a.lot) return;
        if (a.woz != null || a.przy || dt <= 0f) return; var p = a.t.position; if (a.odrzut.sqrMagnitude > 1e-4f) { p += a.odrzut * Mathf.Min(1f, dt * 9f); a.odrzut *= Mathf.Exp(-dt * 9f); }
        if (a.spacer) { p += a.kier * a.v * dt; }
        else if (a.idzie)
        {
            var d = a.cel - p; d.y = 0f; float l = d.magnitude, ham = a.stan ? Mathf.Sqrt(2f * 2.2f * K * Mathf.Max(0f, l - .02f * K)) : 99f; a.vc = Mathf.MoveTowards(a.vc, Mathf.Min(a.v, ham), dt * (a.vc > ham ? 9f : a.przysp) * K); if (l < .05f * K || l <= a.vc * dt) { a.idzie = false; a.vc = 0f; if (a.stan) a.c.Graj(a.potem, .4f, a.potemTempo, true); }
            else { var f = d / l; a.t.rotation = Quaternion.Slerp(a.t.rotation, Quaternion.LookRotation(f), 1f - Mathf.Exp(-dt * 6f)); p += f * a.vc * dt; float w = a.c.PredkoscRuchu(a.chod); if (a.c.Nazwa != a.chod) a.c.Graj(a.chod, .35f, 1f, true, .1f); a.c.Tempo = Mathf.Clamp(a.vc / (w > .1f ? w : 1.4f * K), .45f, 1.7f); }
        }
        if (!a.idzie && !a.spacer && !float.IsNaN(a.yawDo)) { float y = a.t.eulerAngles.y; if (Mathf.Abs(Mathf.DeltaAngle(y, a.yawDo)) > .05f) a.t.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(y, a.yawDo, 1f - Mathf.Exp(-dt * Mathf.Max(2.5f, a.obrotSz))), 0f); }
        if (a.ziemia && Ziemia(p, out float yz)) p.y = Mathf.Lerp(p.y, yz, 1f - Mathf.Exp(-dt * 16f)); a.t.position = p; if (a.patrzNa != null) { a.c.patrz = a.patrzNa == "kamera" ? kam.transform.position : Punkt(a.patrzNa, Vector3.zero); a.c.maPatrzec = true; } if (a.tlum) a.c.dokladnosc = (p - kam.transform.position).sqrMagnitude < 144f ? 2 : 1;
    }

    // ---------------- walka: prawdziwe ciosy z gry, tylko kolejność jest z planu ujęcia ----------------
    sealed class Bij { public Akt a, b; public BraxCiosy.Cios c; public float t, sz; public bool traf, nokaut, pudlo; public string reakcja; public float sila, rod, rtempo = 1.35f; public string potem; public Vector3 lot; public float siatka, kreci; } readonly List<Bij> bija = new List<Bij>();
    void ZadajCios(Lin l)
    {
        var a = A(l.S("kto")); var b = A(l.S("kogo")); if (a == null || b == null) return; var c = BraxCiosy.Lista.FirstOrDefault(q => q.ruch == l.S("rodzaj", "Sierp")); if (c == null) { uwagi.Add("nie ma ciosu " + l.S("rodzaj")); return; } bija.RemoveAll(q => q.a == a); float sz = l.F("tempo", 1f); a.idzie = false; a.yawDo = float.NaN; a.c.Graj(c.ruch, l.F("lacz", .1f), c.tempo * sz, true); bija.Add(new Bij { a = a, b = b, c = c, sz = sz, nokaut = l.F("nokaut") > 0f, pudlo = l.F("pudlo") > 0f, reakcja = l.S("reakcja", c.trafiony), sila = l.F("sila", 1f), potem = l.S("potem", "Garda"), rod = l.F("rod"), rtempo = l.F("rtempo", 1.35f), lot = l.V("lot", Vector3.zero), siatka = l.F("siatka"), kreci = l.F("kreci") }); a.piesc = true;
    }
    static Vector3 Kier(Akt a, Akt b) { var d = b.t.position - a.t.position; d.y = 0f; return d.sqrMagnitude > 1e-5f ? d.normalized : a.t.forward; }
    void Bijatyka(float dt)
    {
        foreach (var q in bija.ToArray())
        {
            if (!bija.Contains(q)) continue; q.t += dt; float tr = q.c.Trafia / q.sz, kon = q.c.Koniec / q.sz; var f = Kier(q.a, q.b); if (!q.c.noga && !q.pudlo) { float ci = q.t < tr ? Mathf.SmoothStep(0f, 1f, (q.t - tr * .35f) / (tr * .5f)) : 1f - Mathf.SmoothStep(0f, 1f, (q.t - tr) / .22f); q.a.c.Celuj(q.b.c.GlowaPoz + Vector3.up * .05f * K, ci); }
            if (!q.traf || !q.nokaut) q.a.t.rotation = Quaternion.Slerp(q.a.t.rotation, Quaternion.LookRotation(f), 1f - Mathf.Exp(-dt * 14f)); if (q.t < tr) { var d = q.b.t.position - q.a.t.position; d.y = 0f; float brak = d.magnitude - BraxCiosy.Dystans(q.a.c, q.b.c, q.c) - (q.pudlo ? .35f * K : 0f); if (Mathf.Abs(brak) > .01f) q.a.t.position += f * Mathf.Clamp(brak / Mathf.Max(.05f, tr - q.t), -2.4f * K, 3.8f * K) * dt; }
            if (!q.traf && q.t >= tr) { q.traf = true; if (!q.pudlo) { q.b.idzie = false; bija.RemoveAll(x => x.a == q.b); if (q.nokaut) q.b.piesc = false; q.b.c.Wstrzasnij(f, Mathf.Clamp01(.75f * q.sila)); q.b.odrzut += f * (q.nokaut ? .34f : .2f) * q.sila * K; q.b.yawDo = float.NaN; if (q.lot != Vector3.zero) { q.b.odrzut = Vector3.zero; Lec(q.b, q.a, (f * q.lot.x + Vector3.up * q.lot.y + Vector3.Cross(Vector3.up, f) * q.lot.z) * K, Vector3.Cross(Vector3.up, f) * 3.4f + Vector3.up * q.kreci, q.siatka); } else if (q.nokaut) q.b.c.Graj(q.reakcja.StartsWith("Traf") ? "Nokaut" : q.reakcja, .1f, q.rtempo, true, q.rod); else q.b.c.Graj(q.reakcja, .06f, 1.25f, true); Krople(q.b.c.GlowaPoz + Vector3.up * .06f * K, f, q.sila); } }
            if (q.t >= kon * .93f) { q.a.c.Graj(q.potem, .22f, 1f, true); bija.Remove(q); }
        }
    }
    // pot rozpryskuje się przy mocnym trafieniu, jak w transmisji walk
    ParticleSystem krople;
    void Krople(Vector3 p, Vector3 f, float sila)
    {
        if (linie.Any(x => x.co == "krople" && x.F("_0", 1f) <= 0f)) return; if (!krople) { var g = new GameObject("FILM pot"); g.transform.SetParent(scena, false); krople = g.AddComponent<ParticleSystem>(); krople.Stop(); var m = krople.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = .9f; m.maxParticles = 600; var e = krople.emission; e.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .012f; r.lengthScale = 1.2f; var ms = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); ms.SetFloat("_Surface", 1f); ms.SetFloat("_Blend", 0f); ms.SetOverrideTag("RenderType", "Transparent"); ms.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); ms.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); ms.SetInt("_ZWrite", 0); ms.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); ms.renderQueue = 3000; ms.SetTexture("_BaseMap", Kropla()); r.sharedMaterial = ms; r.shadowCastingMode = ShadowCastingMode.Off; }
        var q = new ParticleSystem.EmitParams(); int n = (int)(46 * sila); for (int i = 0; i < n; i++) { var k = (f * R(.6f, 1.5f) + Vector3.up * R(-.15f, .95f) + Vector3.Cross(Vector3.up, f) * R(-.7f, .7f)).normalized; q.position = p + new Vector3(R(-.07f, .07f), R(-.05f, .09f), R(-.07f, .07f)) * K; q.velocity = k * R(1.2f, 5.2f) * K; q.startSize = R(.004f, .010f) * K; q.startLifetime = R(.35f, .8f); q.startColor = new Color(1f, 1f, 1f, R(.15f, .45f)); krople.Emit(q, 1); }
    }
    static Texture2D Kropla() { var t = new Texture2D(32, 32, TextureFormat.RGBA32, false); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f; t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.35f, 1f, d)))); } t.Apply(); return t; }

    // ---------------- snop światła w lekkim dymie, ten sam co przy wejściu zawodników ----------------
    static Mesh stozek; Material mSnop; readonly List<(Transform t, Lin w)> snopy = new List<(Transform, Lin)>();
    void Snop(Lin l)
    {
        if (!stozek) stozek = (Mesh)typeof(BraxWejscieMM).GetMethod("Stozek", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null); if (!mSnop) mSnop = new Material(Resources.Load<Shader>("Arena/Snop")); ColorUtility.TryParseHtmlString("#" + l.S("kolor", "ffd9a0"), out var k); float kat = l.F("kat", 11f), dl = l.F("dl", 15f) * K, e = l.F("e", .8f);
        var g = new GameObject("FILM snop"); g.transform.SetParent(scena, false); var q = g.AddComponent<Light>(); q.type = LightType.Spot; q.range = dl * 1.6f; q.spotAngle = kat; q.innerSpotAngle = kat * .55f; q.color = k; q.renderMode = LightRenderMode.ForcePixel; q.shadows = LightShadows.None; q.intensity = e * BraxWejscieMM.Moc(.75f, dl * .75f, q.range); var c = new GameObject("snop"); c.transform.SetParent(g.transform, false); float r = dl * Mathf.Tan(kat * .47f * Mathf.Deg2Rad); c.transform.localScale = new Vector3(r, r, dl); c.AddComponent<MeshFilter>().sharedMesh = stozek; var m = c.AddComponent<MeshRenderer>(); m.sharedMaterial = mSnop; m.shadowCastingMode = ShadowCastingMode.Off; m.receiveShadows = false; var b = new MaterialPropertyBlock(); b.SetColor("_Kolor", k * e * l.F("dym", .5f)); m.SetPropertyBlock(b); snopy.Add((g.transform, l));
    }
    void UstawSnopy() { foreach (var (t, l) in snopy) { var p = S(l.V("p", Vector3.up * 9f)); var c = S(l.V("c", Vector3.zero)); t.position = p; var q = Quaternion.LookRotation(c - p); float r = l.F("ruch"); if (r > 0f) q = Quaternion.AngleAxis(Mathf.Sin(Rn * l.F("szybko", .9f) + l.nr * 1.7f) * r, Vector3.up) * q * Quaternion.Euler(Mathf.Sin(Rn * l.F("szybko", .9f) * .73f + l.nr) * r * .5f, 0f, 0f); t.rotation = q; } }

    // ---------------- rękawice BRAXHORN ze sklepu w grze: para podzielona na dwie sztuki, spadają prawdziwą fizyką ----------------
    readonly List<(Mesh m, Material[] mat, Vector3 sk)> sztuki = new List<(Mesh, Material[], Vector3)>(); static PhysicsMaterial guma;
    void WczytajRekawice(string n)
    {
        var id = UnityEditor.AssetDatabase.FindAssets(n).Select(UnityEditor.AssetDatabase.GUIDToAssetPath).Where(p => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p)).OrderBy(p => p.EndsWith(".prefab") ? 1 : 0).ToArray(); if (id.Length == 0) { uwagi.Add("nie ma modelu " + n); return; } uwagi.Add("rękawice " + id[0]); var g = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(id[0]); var kor = g.transform.worldToLocalMatrix; float x0 = 0f, waga = 0f; Vector3 mn = Vector3.one * 1e9f, mx = -mn; var czesci = new List<(Mesh m, Material[] mat, Matrix4x4 a)>();
        foreach (var r in g.GetComponentsInChildren<MeshFilter>(true)) if (r.sharedMesh && r.GetComponent<MeshRenderer>()) { var a = kor * r.transform.localToWorldMatrix; czesci.Add((r.sharedMesh, r.GetComponent<MeshRenderer>().sharedMaterials, a)); } var strony = new (List<Vector3> v, List<Vector3> n, List<Vector4> t, List<Vector2> u, List<List<int>> s, List<Material> m)[2]; for (int i = 0; i < 2; i++) strony[i] = (new List<Vector3>(), new List<Vector3>(), new List<Vector4>(), new List<Vector2>(), new List<List<int>>(), new List<Material>());
        var dane = czesci.Select(c => { using var md = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(c.m); var d = md[0]; var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); var no = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); var ta = new Unity.Collections.NativeArray<Vector4>(d.vertexCount, Unity.Collections.Allocator.Temp); var uv = new Unity.Collections.NativeArray<Vector2>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v); if (d.HasVertexAttribute(VertexAttribute.Normal)) d.GetNormals(no); if (d.HasVertexAttribute(VertexAttribute.Tangent)) d.GetTangents(ta); if (d.HasVertexAttribute(VertexAttribute.TexCoord0)) d.GetUVs(0, uv); var tr = new List<int[]>(); for (int s = 0; s < d.subMeshCount; s++) { var ix = new Unity.Collections.NativeArray<int>(d.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(ix, s, true); tr.Add(ix.ToArray()); ix.Dispose(); } var w = (v: v.ToArray().Select(q => c.a.MultiplyPoint3x4(q)).ToArray(), n: no.ToArray().Select(q => c.a.MultiplyVector(q).normalized).ToArray(), t: ta.ToArray().Select(q => { var h = c.a.MultiplyVector(new Vector3(q.x, q.y, q.z)).normalized; return new Vector4(h.x, h.y, h.z, q.w); }).ToArray(), u: uv.ToArray(), tr: tr, m: c.mat); v.Dispose(); no.Dispose(); ta.Dispose(); uv.Dispose(); return w; }).ToList();
        foreach (var d in dane) foreach (var q in d.v) { mn = Vector3.Min(mn, q); mx = Vector3.Max(mx, q); x0 += q.x; waga++; } var roz = mx - mn; int os = roz.x >= roz.z ? 0 : 2; if (roz.y > roz[os] * 1.15f) os = 1; float sr = (mn[os] + mx[os]) * .5f; // para stoi wzdłuż najdłuższej osi
        var ojciec = new Dictionary<Vector3, Vector3>(); Vector3 Kor(Vector3 q) { while (ojciec[q] != q) { ojciec[q] = ojciec[ojciec[q]]; q = ojciec[q]; } return q; } foreach (var d in dane) foreach (var ix in d.tr) for (int i = 0; i + 2 < ix.Length; i += 3) { for (int k = 0; k < 3; k++) if (!ojciec.ContainsKey(d.v[ix[i + k]])) ojciec[d.v[ix[i + k]]] = d.v[ix[i + k]]; var a = Kor(d.v[ix[i]]); ojciec[Kor(d.v[ix[i + 1]])] = a; ojciec[Kor(d.v[ix[i + 2]])] = Kor(a); }
        var suma = new Dictionary<Vector3, (double s, int n)>(); foreach (var q in ojciec.Keys.ToArray()) { var r = Kor(q); suma.TryGetValue(r, out var x); suma[r] = (x.s + q[os], x.n + 1); } var strona = ojciec.Keys.ToArray().ToDictionary(q => q, q => { var x = suma[Kor(q)]; return x.s / x.n < sr ? 0 : 1; }); float ud = strona.Values.Count(x => x == 0) / (float)strona.Count; int najw = suma.Values.Max(x => x.n); bool dzielic = ud > .3f && ud < .7f && najw < strona.Count * .7f; uwagi.Add("kawałków " + suma.Count + ", lewa " + ud.ToString("0.00") + ", największy " + (najw / (float)strona.Count).ToString("0.00") + (dzielic ? ", dzielę" : ", para razem"));
        foreach (var d in dane) for (int s = 0; s < d.tr.Count; s++) { var ix = d.tr[s]; for (int st = 0; st < 2; st++) { if (!dzielic && st == 1) continue; var o = strony[st]; var mapa = new Dictionary<int, int>(); var li = new List<int>(); for (int i = 0; i + 2 < ix.Length; i += 3) { float c = (d.v[ix[i]][os] + d.v[ix[i + 1]][os] + d.v[ix[i + 2]][os]) / 3f; if (dzielic && strona[d.v[ix[i]]] != st) continue; for (int k = 0; k < 3; k++) { int a = ix[i + k]; if (!mapa.TryGetValue(a, out int b)) { b = o.v.Count; mapa[a] = b; o.v.Add(d.v[a]); o.n.Add(d.n[a]); o.t.Add(d.t[a]); o.u.Add(d.u[a]); } li.Add(b); } } if (li.Count > 0) { o.s.Add(li); o.m.Add(d.m[Mathf.Min(s, d.m.Length - 1)]); } } }
        float naj = 0f; foreach (var o in strony) { if (o.v.Count == 0) continue; var m = new Mesh { name = "rękawica", indexFormat = IndexFormat.UInt32 }; var b = new Bounds(o.v[0], Vector3.zero); foreach (var q in o.v) b.Encapsulate(q); m.SetVertices(o.v.Select(q => q - b.center).ToList()); m.SetNormals(o.n); m.SetTangents(o.t); m.SetUVs(0, o.u); m.subMeshCount = o.s.Count; for (int i = 0; i < o.s.Count; i++) m.SetTriangles(o.s[i], i); m.RecalculateBounds(); naj = Mathf.Max(naj, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z))); sztuki.Add((m, o.m.ToArray(), Vector3.one)); } for (int i = 0; i < sztuki.Count; i++) { var q = sztuki[i]; q.sk = Vector3.one * ((dzielic ? .31f : .40f) * K / naj); sztuki[i] = q; } uwagi.Add("rękawic " + sztuki.Count + ", wymiar pary " + roz.ToString("F3"));
    }
    void Rekawice(Lin l)
    {
        if (sztuki.Count == 0) WczytajRekawice(l.S("model", "rekawice_bokserskie_braxhorn_czarno_zlote")); if (sztuki.Count == 0) return; int nr = (int)l.F("_0"); var q = sztuki[nr % sztuki.Count]; var g = new GameObject("FILM rękawica"); g.layer = 29; g.transform.SetParent(scena, false); g.transform.position = S(l.V("p", new Vector3(0f, 1.2f, 0f))); g.transform.rotation = Quaternion.Euler(l.V("r", Vector3.zero)); g.transform.localScale = q.sk * l.F("skala", 1f); g.AddComponent<MeshFilter>().sharedMesh = q.m; g.AddComponent<MeshRenderer>().sharedMaterials = q.mat; if (!guma) guma = new PhysicsMaterial("rękawica") { bounciness = .16f, dynamicFriction = .75f, staticFriction = .85f }; var c = g.AddComponent<MeshCollider>(); c.convex = true; c.sharedMesh = q.m; c.sharedMaterial = guma; var rb = g.AddComponent<Rigidbody>(); rb.mass = .4f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.linearVelocity = uklad * l.V("v", Vector3.zero) * K; rb.angularVelocity = l.V("w", new Vector3(2f, 1f, 3f));
    }
    void Zdejmij(Akt a, Lin l) { }

    // ---------------- obraz ----------------
    RenderTexture rt, suma, wyj; Material mat; MediaEncoder kod; Texture2D tex; Vector2 drg; bool obrocone;
    static float Halton(int i, int b) { float f = 1f, r = 0f; while (i > 0) { f /= b; r += f * (i % b); i /= b; } return r; }
    static void Wyczysc(RenderTexture r) { var s = RenderTexture.active; RenderTexture.active = r; GL.Clear(false, true, Color.clear); RenderTexture.active = s; }
    void Kamera0() { maRama = false; ObrazKamery(1f); }
    void ObrazKamery(float dt)
    {
        var k0 = kamKl[0]; if (k0.przyp != null) { Rama(k0.przyp, out var p, out var r); if (!maRama) { ramaP = p; ramaR = r; maRama = true; } else { ramaP = p; ramaR = Quaternion.Slerp(ramaR, r, 1f - Mathf.Exp(-dt * ramaSz)); } }
        float t = Mathf.Clamp(Rn, 0f, czas); Kamera(t, out var kp, out var kc, out float fov, out float ost, out float rol); float d = drganie; if (d > 0f) { float q = Rn + 11f; Vector3 dr = new Vector3(Mathf.PerlinNoise(q * .7f, 1f) - .5f, Mathf.PerlinNoise(q * .8f, 5f) - .5f, Mathf.PerlinNoise(q * .6f, 9f) - .5f) * .05f * d * K; kp += dr; float od = Vector3.Distance(kp, kc); kc += new Vector3(Mathf.PerlinNoise(q * 1.7f, 21f) - .5f, Mathf.PerlinNoise(q * 1.9f, 31f) - .5f, Mathf.PerlinNoise(q * 1.6f, 41f) - .5f) * .022f * d * od; }
        kam.transform.SetPositionAndRotation(kp, Quaternion.LookRotation(kc - kp) * Quaternion.Euler(0f, 0f, rol)); kam.fieldOfView = fov; kam.nearClipPlane = .05f; if (dof) { bool ma = ost > 0f; dof.mode.Override(ma ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Off); if (ma) { dof.focusDistance.Override(ost); dof.aperture.Override(przeslona); dof.focalLength.Override(Mathf.Clamp(24f / (2f * Mathf.Tan(fov * .5f * Mathf.Deg2Rad)) * 1.5f, 18f, 200f)); } }
        kam.ResetProjectionMatrix(); if (tryb != "proba" && rt) { var m = kam.projectionMatrix; m[0, 2] += drg.x * 2f / W; m[1, 2] += drg.y * 2f / H; kam.projectionMatrix = m; }
    }
    void LateUpdate() { if (!gra || !kam) return; foreach (var r in schowaneR) if (r && !r.forceRenderingOff) r.forceRenderingOff = true; if (ukryjMiejscowych) foreach (var o in schowani) if (o) o.schowana = true; ObrazKamery(Time.timeScale > .001f ? Time.deltaTime / Time.timeScale : 0f); Piesci(Time.deltaTime); Mikrofony(); Slonce_(); Hala_(); UstawLampy(); UstawSnopy(); }
    void Koder()
    {
        // koder systemu przyjmuje wysokość do 2304, więc pionowe 4K zapisuję obrócone o 90 stopni; montaż je prostuje
        obrocone = H > 2304; int w = obrocone ? H : W, h = obrocone ? W : H; wyj = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); wyj.Create(); tex = new Texture2D(w, h, TextureFormat.RGBA32, false); string pl = Path.Combine(katalog, "film_" + nazwa + (tryb == "4k" ? "_4k" : "") + ".mp4"); if (File.Exists(pl)) File.Delete(pl); uint br = (uint)(W * (long)H > 4000000 ? 90000000 : 40000000);
        var h264 = new H264EncoderAttributes { gopSize = 15, numConsecutiveBFrames = 0, profile = UnityEditor.VideoEncodingProfile.H264High }; kod = new MediaEncoder(pl, new VideoTrackEncoderAttributes(h264) { frameRate = new MediaRational(30), width = (uint)w, height = (uint)h, targetBitRate = br });
    }
    void Zapisz_() { mat.SetFloat("_Obrot", obrocone ? 1f : 0f); Graphics.Blit(suma, wyj, mat, 1); var s = RenderTexture.active; RenderTexture.active = wyj; tex.ReadPixels(new Rect(0, 0, wyj.width, wyj.height), 0, 0, false); tex.Apply(false); RenderTexture.active = s; kod.AddFrame(tex); }
    void Podglad(string n) { var m = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); mat.SetFloat("_Obrot", 0f); Graphics.Blit(suma, m, mat, 1); Zrzut(m, Path.Combine(katalog, "film_" + nazwa + "_" + n + ".jpg"), 90); RenderTexture.ReleaseTemporary(m); }
    static void Zrzut(RenderTexture m, string pl, int q) { var s = RenderTexture.active; RenderTexture.active = m; var t = new Texture2D(m.width, m.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, m.width, m.height), 0, 0, false); t.Apply(false); RenderTexture.active = s; File.WriteAllBytes(pl, t.EncodeToJPG(q)); Destroy(t); }
    IEnumerator Arkusz()
    {
        const int KOL = 4, WIE = 2; int n = KOL * WIE; var duzy = new RenderTexture(W * KOL, H * WIE, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); duzy.Create(); Wyczysc(duzy); var kon = new WaitForEndOfFrame(); int zr = 0; Time.captureDeltaTime = 1f / 30f; Rn = 0f; var mm = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); mat.SetFloat("_Obrot", 0f);
        while (zr < n) { yield return kon; if (Rn >= czas * zr / (n - 1) - .02f) { Graphics.Blit(rt, mm, mat, 1); Graphics.CopyTexture(mm, 0, 0, 0, 0, W, H, duzy, 0, 0, W * (zr % KOL), H * (WIE - 1 - zr / KOL)); zr++; } Time.captureDeltaTime = 1f / 30f; Time.timeScale = Tempo(T); }
        Zrzut(duzy, Path.Combine(katalog, "film_" + nazwa + "_arkusz.jpg"), 88); RenderTexture.ReleaseTemporary(mm); duzy.Release();
    }

    // ---------------- porządek po ujęciu ----------------
    bool koniec;
    void Zakoncz(string w)
    {
        if (koniec) return; koniec = true; gra = false; StopAllCoroutines(); if (G && !G.enabled) G.enabled = true; Time.captureDeltaTime = 0f; Time.timeScale = 1f; if (kod != null) { kod.Dispose(); kod = null; } if (zapisane) { kam.targetTexture = cel0; kam.ResetProjectionMatrix(); kam.ResetAspect(); kam.farClipPlane = far0; kam.fieldOfView = fov0; if (uk) uk.antialiasing = aa0; QualitySettings.lodBias = lod0; QualitySettings.shadowDistance = cien0; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset u) u.renderScale = skala0; }
        foreach (var r in schowaneR) if (r) r.forceRenderingOff = false; foreach (var o in schowani) if (o) o.schowana = false; foreach (var r in rzeczy) if (r.t) { r.t.SetPositionAndRotation(r.p0, r.r0); foreach (var c in r.kolizje) if (c) c.enabled = true; foreach (var m in r.uspione) if (m) m.enabled = true; r.t.gameObject.SetActive(r.aktywna0); if (r.st != null && r.an) { r.st.speed = 1f; } } if (trybunyMoje) { BraxTrybunyMM.Zdjecia = false; BraxTrybunyMM.Obsada = obs0; BraxTrybunyMM.Nastroj = nast0; BraxTrybunyMM.MaOgnisko = false; }
        if (grafS.IsValid()) grafS.Destroy(); if (sedzia) Destroy(sedzia); if (sedStan) sedStan.enabled = true; foreach (var r in new[] { rt, suma, wyj }) if (r) r.Release(); if (tex) Destroy(tex); if (mat) Destroy(mat); Time.fixedDeltaTime = fix0; foreach (var (l, i) in domowe) if (l) l.intensity = i; if (scena) Destroy(scena.gameObject); if (kosz) Destroy(kosz.gameObject); Wynik = w + (uwagi.Count > 0 ? " | uwagi: " + string.Join("; ", uwagi.Distinct().Take(14)) : ""); Debug.Log("BRAX_FILM " + Wynik); try { File.AppendAllText(Path.Combine(katalog, "film_wynik.txt"), DateTime.Now.ToString("HH:mm:ss ") + Wynik + "\n"); } catch (IOException) { } Jest = null; Destroy(gameObject);
    }
    void OnDestroy() { if (!koniec) Zakoncz("przerwane razem z grą"); }
}
#endif
