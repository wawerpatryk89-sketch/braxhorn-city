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
            var g = Instantiate(wzor, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform); g.name = wzor.name + " " + (i + 1); g.transform.localScale = Vector3.one * skala * (i < mlode ? Random.Range(.5f, .62f) : 1f); var z = g.GetComponent<Zwierze>(); if (!z) { Destroy(g); continue; } if (z.mozg != null) z.mozg.mlode = i < mlode;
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
        while (ucieczki.Count > 0 && ucieczki.Peek().kiedy <= Time.time) { var u = ucieczki.Dequeue(); if (u.z && u.z.isActiveAndEnabled) { if (u.z.mozg != null) u.z.mozg.Alarm(u.od); else u.z.Uciekaj(u.od); } }
        spr -= Time.deltaTime; if (spr > 0f) return; spr = .5f; var ka = Camera.main; if (!ka) return; bool blisko = (ka.transform.position - srodek).sqrMagnitude < (aktywne ? zasieg + 30f : zasieg) * (aktywne ? zasieg + 30f : zasieg); if (blisko != aktywne) { aktywne = blisko; foreach (var z in kto) if (z) z.gameObject.SetActive(blisko); } if (!aktywne) return;
        if (Wedruje) Prowadz(); if (Time.time < nast) return; nast = Time.time + Random.Range(70f, 180f); if (kto.Count > 0 && kto[0] is Ara) { Vector3 dr; for (int i = 0; i < 12; i++) { var k = Random.insideUnitCircle * teren; if (!Grunt(transform.position + new Vector3(k.x, 0f, k.y), out dr)) continue; srodek = dr; foreach (var z in kto) if (z) { z.Dom(dr); ((Ara)z).Odlec(dr + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f))); } break; } return; }
        // rano i pod wieczor cale stado idzie do wody, w poludnie i noca zostaje, poza tym przenosi sie na nowa trawe
        float h = Natura.Godzina; if (Natura.Noc && !(wzor.GetComponent<Zwierze>() is Tygrys) && !(wzor.GetComponent<Zwierze>() is Hiena)) return; bool pic = h > 6f && h < 10f || h > 16f && h < 20f; if (pic && !PrzyWodzie && Random.value < .7f && ZnajdzBrzeg()) { Rusz(brzeg, true); return; }
        for (int i = 0; i < 14; i++) { var k = Random.insideUnitCircle * teren; if (!Grunt(transform.position + new Vector3(k.x, 0f, k.y), out var p) || (p - srodek).magnitude > 45f || (p - srodek).magnitude < 10f) continue; Rusz(p, false); break; }
    }
    // ---- wedrowka: prowadzi najstarsza sztuka, reszta idzie za nia sladem, mlode w srodku
    bool wedruje, doWody; float odWedr; Vector3 dokad, brzeg; bool maBrzeg, brakBrzegu; readonly List<Vector3> slad = new List<Vector3>(); Zwierze wodz; int strazNr; float strazDo;
    public bool Wedruje { get { return wedruje; } } public bool PrzyWodzie { get; private set; }
    void Rusz(Vector3 p, bool woda) { wodz = null; foreach (var z in kto) if (z && z.mozg_Zyje && (z.mozg == null || !z.mozg.mlode)) { wodz = z; break; } if (!wodz) return; dokad = p; doWody = woda; wedruje = true; PrzyWodzie = false; odWedr = Time.time; slad.Clear(); slad.Add(wodz.transform.position); wodz.Dom(p); }
    void Prowadz()
    {
        if (!wodz || !wodz.mozg_Zyje || Time.time - odWedr > 150f) { Dotarlo(); return; } var w = wodz.transform.position; if (Vector3.Distance(slad[slad.Count - 1], w) > .8f * skala) slad.Add(w); float odst = (wodz is Slon || wodz is Zyrafa ? 3.6f : wodz is Malpa ? .9f : 2.1f) * skala; int nr = 0;
        foreach (var z in kto) { if (!z || z == wodz || !z.mozg_Zyje) continue; nr++; float dl = odst * nr, suma = Vector3.Distance(w, slad[slad.Count - 1]); int i = slad.Count - 1; while (i > 0 && suma < dl) { suma += Vector3.Distance(slad[i], slad[i - 1]); i--; } var bok = i + 1 < slad.Count ? Vector3.Cross(Vector3.up, (slad[i + 1] - slad[i]).normalized) : Vector3.zero; z.Dom(slad[i] + bok * ((nr % 3) - 1) * .7f * skala); }
        srodek = w; if ((dokad - w).sqrMagnitude < 9f * skala * skala) Dotarlo();
    }
    void Dotarlo() { wedruje = false; srodek = wodz ? wodz.transform.position : srodek; PrzyWodzie = doWody && (srodek - dokad).magnitude < 12f * skala; for (int i = 0; i < kto.Count; i++) if (kto[i] && Grunt(srodek + miejsce[i], out var q)) kto[i].Dom(q); if (PrzyWodzie) nast = Time.time + Random.Range(55f, 90f); }
    // brzeg: suchy punkt, a trzy metry dalej juz woda
    bool ZnajdzBrzeg()
    {
        if (maBrzeg) return true; if (brakBrzegu || poziomWody < -500f) return false; float oc = 1e9f; for (int a = 0; a < 28; a++) { var k = Quaternion.Euler(0f, a * 360f / 28f, 0f) * Vector3.forward; Vector3 sucho = default; bool byl = false; for (float d = 3f; d < teren * 2f; d += 2.5f) { var q = transform.position + k * d; Vector3 w; if (Grunt(q, out w)) { sucho = w; byl = true; continue; } if (byl && Physics.Raycast(q + Vector3.up * 25f, Vector3.down, out var h, 90f, ~0, QueryTriggerInteraction.Ignore) && h.point.y < poziomWody + .25f && sucho.y < poziomWody + 2.2f * skala) { float o = d * Random.Range(.8f, 1.3f); if (o < oc) { oc = o; brzeg = sucho; } break; } } } maBrzeg = oc < 1e8f; brakBrzegu = !maBrzeg; return maBrzeg;
    }
    /// <summary>gdzie stanac do picia: najblizej wody, w ktora strone patrzy sztuka</summary>
    public Vector3 Brzeg(Vector3 p) { Vector3 naj = brzeg + (p - brzeg) * .25f; for (int a = 0; a < 12; a++) { var k = Quaternion.Euler(0f, a * 30f, 0f) * Vector3.forward; for (float d = 1f; d < 9f; d += 1f) { Vector3 w; if (!Grunt(p + k * d * skala, out w)) { if (d > 1f && Grunt(p + k * (d - 1f) * skala, out var s)) { if ((s - p).sqrMagnitude < (naj - p).sqrMagnitude) naj = s; } break; } } } return naj; }
    /// <summary>jedna sztuka na zmiane stoi na czatach, reszta spokojnie je albo spi</summary>
    public bool Czuwa(Zwierze z) { if (kto.Count < 3) return false; if (Time.time > strazDo) { strazDo = Time.time + Random.Range(25f, 50f); for (int i = 0; i < kto.Count; i++) { strazNr = (strazNr + 1) % kto.Count; if (kto[strazNr] && kto[strazNr].mozg_Zyje && !(kto[strazNr].mozg != null && kto[strazNr].mozg.mlode)) break; } } return kto[strazNr] == z; }
    public int Ilu(float r, Vector3 p) { int n = 0; foreach (var z in kto) if (z && z.isActiveAndEnabled && z.mozg_Zyje && (z.transform.position - p).sqrMagnitude < r * r) n++; return n; }
    public Zwierze Dorosly(Vector3 p) { Zwierze b = null; float bd = 1e9f; foreach (var z in kto) if (z && z.mozg_Zyje && (z.mozg == null || !z.mozg.mlode)) { float d = (z.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; b = z; } } return b; }
    /// <summary>ostrzezenie: razem uciekaja, a drapiezniki razem ruszaja za przewodnikiem</summary>
    public void Alarm(Zwierze kto_, Vector3 od, bool atak, Charakter wodz_) { if (atak) { foreach (var z in kto) if (z && z != kto_ && z.mozg != null) { if (wodz_ != null) z.mozg.Dolacz(wodz_); } return; } if (ucieczki.Count > 0) return; wedruje = false; PrzyWodzie = false; float t = Time.time; foreach (var z in kto) if (z && z != kto_ && (z.transform.position - kto_.transform.position).sqrMagnitude < 70f * 70f) { t += Random.Range(.03f, .16f); ucieczki.Enqueue((t, z, od)); } }
    public void Zdobycz(Zwierze co) { foreach (var z in kto) if (z && z.mozg != null) z.mozg.Uczta(co); }
    /// <summary>jedna sztuka sie sploszyla: reszta rusza za nia po ulamku sekundy</summary>
    public void Sploszone(Zwierze pierwsze, Vector3 od) { if (ucieczki.Count > 0) return; float t = Time.time; foreach (var z in kto) if (z && z != pierwsze) { t += Random.Range(.03f, .16f); ucieczki.Enqueue((t, z, od)); } }
    /// <summary>dokad uciekac: od zagrozenia, ale nie poza swoj teren; przy jego brzegu stado zatacza luk i wraca</summary>
    public Vector3 Ucieczka(Vector3 ja, Vector3 od, float ile)
    {
        var d = ja - od; d.y = 0f; if (d.sqrMagnitude < .01f) d = Vector3.forward; d.Normalize(); var dom = transform.position; Vector3 naj = srodek; float oc = 1e9f; for (int i = 0; i < 14; i++) { var p = ja + Quaternion.Euler(0f, Random.Range(-14f, 14f) * (1 + i), 0f) * d * ile * Random.Range(.8f, 1.2f); Vector3 g; if (!Grunt(p, out g)) continue; float poza = Mathf.Max(0f, (g - dom).magnitude - teren), blisko = Mathf.Max(0f, (ja - od).magnitude + ile * .35f - (g - od).magnitude), w = poza * 1.6f + blisko * 1.2f + (g - srodek).magnitude * .12f + i * .4f; if (w < oc) { oc = w; naj = g; } } return naj;
    }
    /// <summary>odsuniecie od innych sztuk stojacych na drodze</summary>
    public Vector3 Odstep(Zwierze ja, Vector3 p, float r) { var w = Vector3.zero; foreach (var z in kto) { if (!z || z == ja || !z.isActiveAndEnabled) continue; var d = p - z.transform.position; d.y = 0f; float o = d.magnitude; if (o < r && o > .001f) w += d / o * (1f - o / r); } return w; }
#if UNITY_EDITOR
    void OnDrawGizmosSelected() { Gizmos.color = new Color(1f, .7f, .2f, .6f); Gizmos.DrawWireSphere(transform.position, teren); Gizmos.color = Color.green; Gizmos.DrawWireSphere(transform.position, rozrzut); }
#endif
}
