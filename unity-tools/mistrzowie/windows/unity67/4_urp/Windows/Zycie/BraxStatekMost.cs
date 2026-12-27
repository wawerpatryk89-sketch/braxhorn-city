using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Statek wykonawcy (SERAFINA, P&M DIVINA) w naszej grze: drzwi same się otwierają przed graczem i zamykają za nim, przy windzie jest przycisk na następny pokład, a świecą tylko lampy w pobliżu (na statku są ich tysiące).
/// Listy wypełnia Editor/Windows/BraxStatki.cs przy składaniu; miejsca są w metrach statku, liczone od jego początku.</summary>
public sealed class BraxStatekMost : MonoBehaviour, IBraxInterakcja
{
    [Serializable] public class Postoj { public Vector3 miejsce; public float kierunek; public int poklad; public GameObject co; }
    [Serializable] public class Basen { public Vector3 srodek, wymiar, wyjscie; }
    public List<Basen> baseny = new List<Basen>(); GameObject trzymaj; float trzymajDo;
    [Serializable] public class Winda { public List<Postoj> postoje = new List<Postoj>(); }
    public string nazwa = ""; public Transform[] drzwi = new Transform[0]; public Vector3[] drzwiPoz = new Vector3[0]; public Light[] swiatla = new Light[0]; public Vector3[] swiatlaPoz = new Vector3[0]; public List<Winda> windy = new List<Winda>();
    // woda nie wchodzi do kadłuba: połowa szerokości na linii wody w 64 miejscach od rufy do dziobu (metry statku); dziób patrzy w -X
    public float dlugosc; public float[] liniaWody = new float[0]; public bool[] naZewnatrz = new bool[0]; public Vector3[] sale = new Vector3[0], saleWym = new Vector3[0];
    static readonly List<BraxStatekMost> plywa = new List<BraxStatekMost>(); static readonly int IdS = Shader.PropertyToID("_BraxSuchy"), IdD = Shader.PropertyToID("_BraxSuchyDl"), IdZ = Shader.PropertyToID("_BraxSuchySz"); ReflectionProbe sonda; int sala = -1; float odswiez; bool drugi; static BraxStatekMost ciemny;
    // lampa świeci tylko na swoją salę i na gracza, nie przez ściany do sąsiadów (grupy oświetlenia 10–23, gracz 9)
    public int[] swiatloSala = new int[0]; public const uint GrupaGracza = 1u << 9; float ludzie;
    public int ileSwiatel = 48; public float zasiegSwiatel = 26f; public Vector3 polowa = new Vector3(120f, 25f, 20f), srodek;
    bool[] otwarte; float nastepny; readonly List<(float d, int i)> bliskie = new List<(float d, int i)>(); readonly HashSet<int> pala = new HashSet<int>(), nowe = new HashSet<int>();

    void OnEnable() { BraxInterakcje.Dodaj(this); if (liniaWody.Length == 64 && !plywa.Contains(this)) plywa.Add(this); Obrysy(); }
    void OnDisable() { BraxInterakcje.Usun(this); plywa.Remove(this); Obrysy(); if (ciemny == this) { ciemny = null; BraxSwiatloURP.Srodek = 0f; } }
    static void Obrysy()
    {
        var a = new Vector4[2]; var d = new float[2]; var z = new float[128]; for (int s = 0; s < 2 && s < plywa.Count; s++) { var m = plywa[s]; var t = m.transform; float k = Mathf.Abs(t.lossyScale.x); var o = -t.right; a[s] = new Vector4(t.position.x, t.position.z, o.x, o.z); d[s] = m.dlugosc * k; for (int i = 0; i < 64; i++) z[s * 64 + i] = m.liniaWody[i] * k; }
        Shader.SetGlobalVectorArray(IdS, a); Shader.SetGlobalFloatArray(IdD, d); Shader.SetGlobalFloatArray(IdZ, z);
    }
    /// <summary>punkt jest w środku kadłuba któregoś statku: tam nie ma morza</summary>
    public static bool WKadlubie(Vector3 w)
    {
        foreach (var m in plywa) { var p = m.transform.InverseTransformPoint(w); float u = -p.x / m.dlugosc; if (u <= 0f || u >= 1f || p.y < -8f || p.y > 45f) continue; float k = u * 64f - .5f; int a = Mathf.Clamp(Mathf.FloorToInt(k), 0, 63), b = Mathf.Min(a + 1, 63); if (Mathf.Abs(p.z) < Mathf.Lerp(m.liniaWody[a], m.liniaWody[b], k - a)) return true; }
        return false;
    }
    // w środku nie świeci niebo: rozproszone światło słabnie, a błyski na podłogach i meblach biorą się z tej sali, w której stoi gracz
    void Wnetrze(Vector3 c)
    {
        int naj = -1; float v = float.MaxValue; for (int i = 0; i < sale.Length; i++) { var o = c - sale[i]; var h = saleWym[i] * .5f; if (Mathf.Abs(o.x) > h.x || Mathf.Abs(o.y) > h.y || Mathf.Abs(o.z) > h.z) continue; float q = h.x * h.y * h.z; if (q < v) { v = q; naj = i; } }
        if (naj >= 0) { ciemny = this; BraxSwiatloURP.Srodek = Mathf.MoveTowards(BraxSwiatloURP.Srodek, 1f, .2f); } else if (ciemny == this) { BraxSwiatloURP.Srodek = Mathf.MoveTowards(BraxSwiatloURP.Srodek, 0f, .2f); if (BraxSwiatloURP.Srodek < .001f) ciemny = null; }
        if (naj < 0) { if (sonda) sonda.enabled = false; sala = -1; return; }
        if (!sonda) { QualitySettings.realtimeReflectionProbes = true; var g = new GameObject("odbicia sali"); g.transform.SetParent(transform, false); sonda = g.AddComponent<ReflectionProbe>(); sonda.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime; sonda.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting; sonda.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces; sonda.resolution = 256; sonda.hdr = true; sonda.boxProjection = true; sonda.importance = 100; sonda.nearClipPlane = .15f; sonda.farClipPlane = 90f; sonda.shadowDistance = 0f; sonda.blendDistance = .6f; }
        if (naj != sala) { sala = naj; float K = transform.lossyScale.y; sonda.enabled = true; var s = sale[naj]; s.y = sale[naj].y - saleWym[naj].y * .5f + Mathf.Min(1.7f, saleWym[naj].y * .5f); sonda.transform.localPosition = s; sonda.size = (saleWym[naj] + Vector3.one * .3f) * K; sonda.center = (sale[naj] - s) * K; odswiez = Time.time + .35f; drugi = false; }
        if (odswiez > 0f && Time.time > odswiez) { odswiez = drugi ? 0f : Time.time + 1.8f; drugi = true; sonda.RenderProbe(); }
    }
    void Start() { otwarte = new bool[drzwi.Length]; foreach (var l in swiatla) if (l) l.enabled = false; }

    static bool Przy(Vector3 a, Vector3 b, float r) { a -= b; return Mathf.Abs(a.y) < 2.2f && a.x * a.x + a.z * a.z < r * r; }
    void Update()
    {
        if (Time.time < nastepny) return; nastepny = Time.time + .15f; var g = BraxChampionsGry.Gracz; var k = Camera.main; if (!g || !k) return;
        if (swiatla.Length > 0 && Time.time > ludzie) { ludzie = Time.time + 2f; foreach (var r in g.GetComponentsInChildren<Renderer>()) r.renderingLayerMask |= GrupaGracza; if (g.visual) foreach (var r in g.visual.GetComponentsInChildren<Renderer>()) r.renderingLayerMask |= GrupaGracza; }
        var p = transform.InverseTransformPoint(g.transform.position); for (int i = 0; i < drzwi.Length; i++)
        {
            var d = drzwi[i]; if (!d || !d.gameObject.activeInHierarchy) continue;
            if (!otwarte[i]) { if (Przy(p, drzwiPoz[i], 1.7f)) { otwarte[i] = true; d.SendMessage("Uzyj", g.transform.position, SendMessageOptions.DontRequireReceiver); } }
            else if (!Przy(p, drzwiPoz[i], 2.9f)) { otwarte[i] = false; d.SendMessage("Ustaw", false, SendMessageOptions.DontRequireReceiver); }
        }
        var c = transform.InverseTransformPoint(k.transform.position); var o = c - srodek; bool blisko = Mathf.Abs(o.x) < polowa.x + 40f && Mathf.Abs(o.y) < polowa.y + 25f && Mathf.Abs(o.z) < polowa.z + 40f; bliskie.Clear(); nowe.Clear(); if (sale.Length > 0) Wnetrze(c); bool wSrodku = sala >= 0, noc = Natura.Godzina < 6.6f || Natura.Godzina > 18.8f; float zas = zasiegSwiatel * (wSrodku || naZewnatrz.Length == 0 ? 1f : .75f);
        if (blisko) { for (int i = 0; i < swiatlaPoz.Length; i++) { if (naZewnatrz.Length > i && naZewnatrz[i] && !noc) continue; var v = swiatlaPoz[i] - c; v.y *= 2f; float q = v.sqrMagnitude; if (swiatloSala.Length > i && sala >= 0 && swiatloSala[i] == sala) q *= .2f; if (q < zas * zas) bliskie.Add((q, i)); } if (bliskie.Count > ileSwiatel) bliskie.Sort((a, b) => a.d.CompareTo(b.d)); for (int i = 0; i < bliskie.Count && i < ileSwiatel; i++) nowe.Add(bliskie[i].i); }
        foreach (int i in pala) if (!nowe.Contains(i) && swiatla[i]) swiatla[i].enabled = false; foreach (int i in nowe) if (!pala.Contains(i) && swiatla[i]) swiatla[i].enabled = true; pala.Clear(); pala.UnionWith(nowe);
        int cie = 0; if (sale.Length > 0) for (int i = 0; i < bliskie.Count && i < ileSwiatel; i++) { var l = swiatla[bliskie[i].i]; if (!l) continue; bool t = l.type == LightType.Spot && cie < 4; if (t) cie++; var ch = t ? LightShadows.Soft : LightShadows.None; if (l.shadows != ch) l.shadows = ch; }
    }

    // skrypt wykonawcy wyłącza dalekie pokłady według kamery; tuż po przejeździe windą kamera jest jeszcze na starym, a podłoga nowego musi już być
    void LateUpdate() { if (trzymaj && Time.time < trzymajDo && !trzymaj.activeSelf) trzymaj.SetActive(true); }
    /// <summary>pokład ma zostać włączony jeszcze przez chwilę po przeniesieniu gracza</summary>
    public void Trzymaj(GameObject poklad) { if (!poklad) return; poklad.SetActive(true); trzymaj = poklad; trzymajDo = Time.time + 1.6f; }
    // gracz stoi na dnie głębokiego basenu albo przystani: przycisk wyciąga go na brzeg
    Basen WBasenie(Vector3 gracz) { var p = transform.InverseTransformPoint(gracz); foreach (var b in baseny) { var o = p - b.srodek; if (Mathf.Abs(o.x) < b.wymiar.x * .5f && Mathf.Abs(o.z) < b.wymiar.z * .5f && o.y < -1.25f && o.y > -7f) return b; } return null; }

    Postoj Nastepny(Vector3 gracz)
    {
        var p = transform.InverseTransformPoint(gracz); foreach (var w in windy) for (int i = 0; i < w.postoje.Count; i++) if (w.postoje.Count > 1 && Przy(p, w.postoje[i].miejsce, 1.5f)) return w.postoje[(i + 1) % w.postoje.Count]; return null;
    }
    public string Kontekst(Vector3 gracz) { if (WBasenie(gracz) != null) return BraxTeksty.Kod == "pl" ? "WYJDŹ Z WODY" : BraxTeksty.Swiat("GET OUT OF THE WATER"); var n = Nastepny(gracz); return n == null ? "" : (BraxTeksty.Kod == "pl" ? "WINDA: POKŁAD " : BraxTeksty.Swiat("LIFT: DECK") + " ") + n.poklad; }
    public bool Wykonaj(Vector3 gracz)
    {
        var g = BraxChampionsGry.Gracz; var ba = WBasenie(gracz); if (g && ba != null && !g.Wstrzymany && !g.Martwy) { g.TravelTo(transform.TransformPoint(ba.wyjscie) + Vector3.up * .08f); return true; } var n = Nastepny(gracz); if (!g || n == null || g.Swimming || g.Wstrzymany || g.Martwy) return false;
        // pokład musi już stać, zanim gracz na nim stanie: daleki pokład bywa wyłączony
        Trzymaj(n.co); g.TravelTo(transform.TransformPoint(n.miejsce) + Vector3.up * .08f, n.kierunek + transform.eulerAngles.y - 180f); return true;
    }
}
