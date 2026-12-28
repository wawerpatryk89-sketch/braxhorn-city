#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// PNIE DRZEW RYSOWANYCH PRZEZ KARTĘ: drzew są dziesiątki tysięcy, więc zderzenia ma tylko garść najbliższych graczowi. Do tego trawa wie, gdzie stoi gracz (ugina się pod nogami).
[DefaultExecutionOrder(260)]
public sealed class BraxPnieMM : MonoBehaviour
{
    public BraxRoslinySpis spis; public string[] drzewa = { "drzewo", "Conifer", "lipa", "las_brzoza", "las_swierk" }; public float promien = .2f; const int Ile = 40; const float Kr = 14f, Bliskosc = 16f;
    readonly Dictionary<Vector2Int, List<Vector4>> kratki = new Dictionary<Vector2Int, List<Vector4>>(); readonly List<CapsuleCollider> pule = new List<CapsuleCollider>(); readonly List<(float d, Vector4 v)> blisko = new List<(float, Vector4)>(); float nast; static readonly int Id = Shader.PropertyToID("_BraxGraczWyspa");
    static readonly HashSet<Collider> cienkie = new HashSet<Collider>(); /// <summary>pień, przez który kamera może przejść</summary>
    public static bool Cienki(Collider c) => cienkie.Contains(c);
    void OnDestroy() { foreach (var c in pule) cienkie.Remove(c); }
    void Start()
    {
        if (!spis) { enabled = false; return; } foreach (var r in spis.rodzaje) { if (!System.Array.Exists(drzewa, x => r.nazwa.StartsWith(x))) continue; for (int i = r.pierwszy; i < r.pierwszy + r.ile; i++) { var a = spis.sztuki[i * 2]; var k = new Vector2Int(Mathf.FloorToInt(a.x / Kr), Mathf.FloorToInt(a.z / Kr)); if (!kratki.TryGetValue(k, out var l)) kratki[k] = l = new List<Vector4>(); l.Add(a); } }
        for (int i = 0; i < Ile; i++) { var o = new GameObject("pień"); o.transform.SetParent(transform, false); var c = o.AddComponent<CapsuleCollider>(); c.height = 6f; c.center = new Vector3(0f, 3f, 0f); c.radius = promien; o.SetActive(false); pule.Add(c); }
    }
    void LateUpdate()
    {
        var g = BraxChampionsGry.Gracz; if (!g) return; var p = g.transform.position; Shader.SetGlobalVector(Id, new Vector4(p.x, p.y, p.z, 1f)); if (Time.time < nast) return; nast = Time.time + .2f; blisko.Clear(); int x = Mathf.FloorToInt(p.x / Kr), z = Mathf.FloorToInt(p.z / Kr);
        for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) if (kratki.TryGetValue(new Vector2Int(x + i, z + j), out var l)) foreach (var a in l) { float d = new Vector2(a.x - p.x, a.z - p.z).sqrMagnitude; if (d < Bliskosc * Bliskosc) blisko.Add((d, a)); }
        blisko.Sort((a, b) => a.d.CompareTo(b.d)); for (int i = 0; i < pule.Count; i++) { bool jest = i < blisko.Count; var t = pule[i].transform; if (jest) { t.position = new Vector3(blisko[i].v.x, blisko[i].v.y - .3f, blisko[i].v.z); t.localScale = Vector3.one * blisko[i].v.w; if (pule[i].radius * blisko[i].v.w < .62f) cienkie.Add(pule[i]); else cienkie.Remove(pule[i]); } if (t.gameObject.activeSelf != jest) t.gameObject.SetActive(jest); }
    }
}
#endif
