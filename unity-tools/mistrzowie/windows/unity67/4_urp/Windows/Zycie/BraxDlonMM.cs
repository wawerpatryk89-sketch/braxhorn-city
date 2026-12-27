#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Zaciśnięta dłoń i mikrofon w ręce (reżyser ujęć i zapowiadający na arenie). Palce z ich własnej pozy spoczynkowej zginają się do środka dłoni.</summary>
public static class BraxDlonMM
{
    public sealed class Dlon { public bool prawa; public Transform h; public Transform[] t; public Quaternion[] cel; }
    static readonly HashSet<string> opisane = new HashSet<string>(); static readonly string[] Palce = { "Index", "Middle", "Ring", "Pinky" };
    public static Dlon[] Dlonie(BraxCialo c)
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
}

/// <summary>Mikrofon w prawej dłoni postaci: trzonek w pięści, siatka przy ustach. Idzie za kośćmi po każdym kroku nagranego ruchu.</summary>
[DefaultExecutionOrder(5500)]
public sealed class BraxMikrofonMM : MonoBehaviour
{
    BraxCialo c; Transform dlon, a, b; BraxDlonMM.Dlon piesc; float K; readonly List<Material> mat = new List<Material>();
    public static BraxMikrofonMM Daj(BraxCialo c, float K)
    {
        Transform T(string n) { int i = Array.IndexOf(BraxRuchy.Kosci, "Right" + n); return i >= 0 && i < c.kosc.Length ? c.kosc[i] : null; } if (!c || !T("Hand")) return null; var g = new GameObject("mikrofon zapowiadającego"); var m = g.AddComponent<BraxMikrofonMM>(); m.c = c; m.K = K; m.dlon = T("Hand"); m.a = T("HandIndex1"); m.b = T("HandPinky1"); m.piesc = BraxDlonMM.Dlonie(c).FirstOrDefault(q => q.prawa);
        Zbuduj(g.transform, K, m.mat); return m;
    }
    public static void Zbuduj(Transform g, float K, List<Material> mat)
    {
        Material Mt(Color k, float me, float gl) { var q = new Material(Shader.Find("Universal Render Pipeline/Lit")); q.SetColor("_BaseColor", k); q.SetFloat("_Metallic", me); q.SetFloat("_Smoothness", gl); mat.Add(q); return q; } void Cz(PrimitiveType t, Vector3 p, Vector3 sk, Material q) { var o = GameObject.CreatePrimitive(t); Destroy(o.GetComponent<Collider>()); o.transform.SetParent(g, false); o.transform.localPosition = p * K; o.transform.localScale = sk * K; o.GetComponent<Renderer>().sharedMaterial = q; }
        Cz(PrimitiveType.Cylinder, new Vector3(0f, .015f, 0f), new Vector3(.030f, .085f, .030f), Mt(new Color(.02f, .02f, .022f), .3f, .45f)); Cz(PrimitiveType.Cylinder, new Vector3(0f, .104f, 0f), new Vector3(.043f, .006f, .043f), Mt(new Color(.42f, .43f, .45f), .9f, .55f)); Cz(PrimitiveType.Sphere, new Vector3(0f, .131f, 0f), new Vector3(.054f, .058f, .054f), Mt(new Color(.10f, .10f, .11f), .85f, .38f));
    }
    void LateUpdate()
    {
        if (!c || !dlon) { Destroy(gameObject); return; } if (piesc != null) for (int i = 0; i < piesc.t.Length; i++) if (piesc.t[i]) piesc.t[i].rotation = piesc.h.rotation * piesc.cel[i];
        var d = a && b ? Vector3.Lerp(dlon.position, (a.position + b.position) * .5f, .92f) : dlon.position; var us = c.GlowaPoz + c.transform.forward * .05f * K; transform.position = d; transform.rotation = Quaternion.FromToRotation(Vector3.up, (us - d).normalized);
    }
    void OnDestroy() { foreach (var q in mat) if (q) Destroy(q); }
}
#endif
