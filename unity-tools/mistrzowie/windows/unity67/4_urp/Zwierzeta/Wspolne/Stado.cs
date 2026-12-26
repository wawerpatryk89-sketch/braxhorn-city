// Stado (wlasciciel, 26.12.2026: "niektore zwierzeta w stadzie zyja"): kilka sztuk jednego gatunku trzyma sie razem, powoli przenosi sie po swoim terenie,
// a gdy jedna sztuka sie sploszy, uciekaja wszystkie. Sztuki nie wchodza w siebie i nie wchodza do wody. Daleko od gracza stado spi i nic nie kosztuje.
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class Stado : MonoBehaviour
{
    [Tooltip("Prefab zwierzecia")] public GameObject wzor;
    [Min(1)] public int ile = 6;
    [Tooltip("Ile metrow od srodka moga sie rozejsc sztuki")] public float rozrzut = 9f;
    [Tooltip("Promien terenu, po ktorym wedruje cale stado")] public float teren = 55f;
    [Tooltip("Wielkosc wzgledem prawdziwej. Miasto jest wieksze 1,2944 raza, wiec zwierzeta tez")] public float skala = 1.2944444f;
    [Tooltip("Ponizej tej wysokosci jest woda")] public float poziomWody = -1000f;
    [Tooltip("Dalej od kamery stado sie wylacza")] public float zasieg = 320f;
    [Tooltip("Ile sztuk to mlode (mniejsze)")] public int mlode = 0;

    readonly List<Zwierze> kto = new List<Zwierze>(); readonly List<Vector3> miejsce = new List<Vector3>(); Vector3 srodek; float nast, spr; bool aktywne = true; readonly Queue<(float kiedy, Zwierze z, Vector3 od)> ucieczki = new Queue<(float, Zwierze, Vector3)>();
    public IReadOnlyList<Zwierze> Sztuki { get { return kto; } }

    void Start()
    {
        srodek = transform.position; nast = Time.time + Random.Range(40f, 110f); if (!wzor) { enabled = false; return; }
        for (int i = 0; i < ile; i++)
        {
            Vector3 p = srodek; for (int proba = 0; proba < 30; proba++) { var k = Random.insideUnitCircle * rozrzut; if (!Grunt(srodek + new Vector3(k.x, 0f, k.y), out p)) continue; bool blisko = false; foreach (var m in miejsce) blisko |= (srodek + m - p).sqrMagnitude < 4f; if (!blisko) break; }
            var g = Instantiate(wzor, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform); g.name = wzor.name + " " + (i + 1); g.transform.localScale = Vector3.one * skala * (i < mlode ? Random.Range(.5f, .62f) : 1f); var z = g.GetComponent<Zwierze>(); if (!z) { Destroy(g); continue; }
            var an = g.GetComponentInChildren<Animator>(); if (an) an.cullingMode = AnimatorCullingMode.CullUpdateTransforms; z.stado = this; z.Dom(p); kto.Add(z); miejsce.Add(p - srodek);
        }
    }
    /// <summary>suchy grunt pod punktem, bez urwiska</summary>
    public bool Grunt(Vector3 p, out Vector3 w)
    {
        w = p; float naj = float.MaxValue; RaycastHit t = default; foreach (var h in Physics.RaycastAll(p + Vector3.up * 25f, Vector3.down, 90f, ~0, QueryTriggerInteraction.Ignore)) if (h.distance < naj && !h.collider.GetComponentInParent<Zwierze>()) { naj = h.distance; t = h; }
        if (naj == float.MaxValue || t.normal.y < .8f || t.point.y < poziomWody + .25f) return false; w = t.point; return true;
    }
    void Update()
    {
        while (ucieczki.Count > 0 && ucieczki.Peek().kiedy <= Time.time) { var u = ucieczki.Dequeue(); if (u.z && u.z.isActiveAndEnabled) u.z.Uciekaj(u.od); }
        spr -= Time.deltaTime; if (spr > 0f) return; spr = .5f; var ka = Camera.main; if (!ka) return; bool blisko = (ka.transform.position - srodek).sqrMagnitude < (aktywne ? zasieg + 30f : zasieg) * (aktywne ? zasieg + 30f : zasieg); if (blisko != aktywne) { aktywne = blisko; foreach (var z in kto) if (z) z.gameObject.SetActive(blisko); } if (!aktywne) return;
        if (Time.time < nast) return; nast = Time.time + Random.Range(70f, 180f); for (int i = 0; i < 12; i++) { var k = Random.insideUnitCircle * teren; if (!Grunt(transform.position + new Vector3(k.x, 0f, k.y), out var p) || (p - srodek).magnitude > 35f) continue; srodek = p; break; }
        for (int i = 0; i < kto.Count; i++) if (kto[i] && Grunt(srodek + miejsce[i], out var q)) kto[i].Dom(q);
    }
    /// <summary>jedna sztuka sie sploszyla: reszta rusza za nia po ulamku sekundy</summary>
    public void Sploszone(Zwierze pierwsze, Vector3 od) { if (ucieczki.Count > 0) return; float t = Time.time; foreach (var z in kto) if (z && z != pierwsze) { t += Random.Range(.03f, .16f); ucieczki.Enqueue((t, z, od)); } }
    /// <summary>odsuniecie od innych sztuk stojacych na drodze</summary>
    public Vector3 Odstep(Zwierze ja, Vector3 p, float r) { var w = Vector3.zero; foreach (var z in kto) { if (!z || z == ja || !z.isActiveAndEnabled) continue; var d = p - z.transform.position; d.y = 0f; float o = d.magnitude; if (o < r && o > .001f) w += d / o * (1f - o / r); } return w; }
#if UNITY_EDITOR
    void OnDrawGizmosSelected() { Gizmos.color = new Color(1f, .7f, .2f, .6f); Gizmos.DrawWireSphere(transform.position, teren); Gizmos.color = Color.green; Gizmos.DrawWireSphere(transform.position, rozrzut); }
#endif
}
