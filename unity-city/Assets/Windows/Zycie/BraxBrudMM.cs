#if BRAX_WINDOWS
using System.Collections.Generic;
using Braxhorn.Paliwa;
using UnityEngine;

// Samochody się brudzą: nalot i błoto rosną z przejechaną drogą i z czasem, w myjni przy stacji paliw schodzą. Dotyczy auta Braxa i aut mieszkańców.
[DefaultExecutionOrder(5600)]
public sealed class BraxBrudMM : MonoBehaviour
{
    public const float Pelny = 14000f, Dobowy = .15f, Umyj = .7f; const float Widok = 70f;          // 14 km jazdy albo tydzień stania = całkiem brudne
    sealed class Warstwa { public Transform auto; public readonly List<GameObject> go = new List<GameObject>(); public Material m; public readonly List<KeyValuePair<Transform, Material>> kola = new List<KeyValuePair<Transform, Material>>(); public float wys = 1.5f; }
    public static BraxBrudMM Jest { get; private set; }
    readonly Dictionary<Transform, Warstwa> warstwy = new Dictionary<Transform, Warstwa>(); readonly Dictionary<BraxChampionsCar, float> moje = new Dictionary<BraxChampionsCar, float>();
    Shader sh; BraxhornStation stacja; bool myje; float start, zapis, szukaj; int ostrzezenie = -1; float godz = -1f; BraxChampionsCar[] auta = new BraxChampionsCar[0];
    static string Klucz(BraxChampionsCar c) => "BraxBrud." + c.name;
    void Awake() { Jest = this; sh = Resources.Load<Shader>("BrudMM/Brud"); }
    void OnDestroy() { if (stacja) stacja.Effect -= Zdarzenie; if (Jest == this) Jest = null; Zapisz(); }
    void OnApplicationPause(bool p) { if (p) Zapisz(); }
    void Zapisz() { foreach (var p in moje) if (p.Key) PlayerPrefs.SetFloat(Klucz(p.Key), p.Value); PlayerPrefs.Save(); }
    void Zdarzenie(string co) { if (co == "automatic_wash_start" || co == "pressure_wash_start") { myje = true; var c = Moje(); start = c && moje.TryGetValue(c, out var b) ? b : 0f; } }
    BraxChampionsCar Moje() => stacja && stacja.vehicle ? stacja.vehicle.GetComponent<BraxChampionsCar>() : null;

    void LateUpdate()
    {
        var z = BraxZycie.Jest; var g = BraxChampionsGry.Gracz; if (!z || !g || !sh) return; float dt = Time.deltaTime, K = z.K;
        szukaj -= dt; if (szukaj <= 0f) { szukaj = 6f; auta = FindObjectsByType<BraxChampionsCar>(FindObjectsSortMode.None); foreach (var c in auta) if (!moje.ContainsKey(c)) moje[c] = PlayerPrefs.GetFloat(Klucz(c), 0f); if (!stacja) { stacja = FindFirstObjectByType<BraxhornStation>(); if (stacja) stacja.Effect += Zdarzenie; } }
        float doba = 0f, h = BraxZycie.Godzina; if (godz >= 0f) { doba = h - godz; if (doba < -12f) doba += 24f; doba = Mathf.Max(0f, doba) / 24f * Dobowy; } godz = h;
        var jade = g.championsCar as BraxChampionsCar;
        foreach (var c in auta)
        {
            if (!c) continue; float b = moje[c]; if (c == jade) { b += Mathf.Abs(c.Speed) * dt / Mathf.Max(.01f, c.worldScale) / Pelny; b += doba; }
            if (myje && c == Moje()) { float p = stacja.Progress; b = Mathf.Min(b, start * (1f - p)); if (p >= .985f) { b = 0f; myje = false; Zapisz(); } else if (p <= 0f && start > 0f && stacja.Message != "Obsługa...") myje = false; }
            moje[c] = Mathf.Clamp01(b);
            if (c == jade && b > Umyj && ostrzezenie != BraxZycie.Dzien) { ostrzezenie = BraxZycie.Dzien; BraxChampionsGry.Pokaz("Samochód jest brudny. Umyjesz go w myjni przy stacji paliw.", 5f); }
            Pokaz(c.transform, moje[c], K, c.rollingWheels);
        }
        var poj = BraxPojazdyMM.Jest; if (poj) foreach (var w in poj.wozy) if (w.t) { if (w.a != null) w.brud = Mathf.Clamp01(w.brud + Mathf.Max(0f, w.a.v) * dt / Pelny + doba); Pokaz(w.t, w.brud, K, w.kola); }
        zapis -= dt; if (zapis <= 0f) { zapis = 60f; foreach (var p in moje) if (p.Key) PlayerPrefs.SetFloat(Klucz(p.Key), p.Value); }
    }

    void Pokaz(Transform auto, float brud, float K, Transform[] kola)
    {
        var kam = Camera.main; bool widac = brud > .05f && auto.gameObject.activeInHierarchy && kam && (kam.transform.position - auto.position).sqrMagnitude < Widok * Widok * K * K;
        if (!warstwy.TryGetValue(auto, out var w)) { if (!widac) return; w = Zrob(auto, K, kola); warstwy[auto] = w; }
        foreach (var o in w.go) if (o && o.activeSelf != widac) o.SetActive(widac); if (!widac) return;
        Ustaw(w.m, Matrix4x4.TRS(auto.position, auto.rotation, Vector3.one * K).inverse, brud, auto.position.y, w.wys);
        foreach (var k in w.kola) if (k.Key) Ustaw(k.Value, Matrix4x4.TRS(k.Key.position, k.Key.rotation, Vector3.one * K).inverse, brud, auto.position.y, w.wys);
    }
    static readonly int B = Shader.PropertyToID("_Brud"), D = Shader.PropertyToID("_Dol"), W = Shader.PropertyToID("_Wys"), A = Shader.PropertyToID("_Auto");
    static void Ustaw(Material m, Matrix4x4 a, float b, float dol, float wys) { m.SetMatrix(A, a); m.SetFloat(B, b); m.SetFloat(D, dol); m.SetFloat(W, wys); }

    Warstwa Zrob(Transform auto, float K, Transform[] kola)
    {
        var w = new Warstwa { auto = auto, m = new Material(sh) }; float gora = auto.position.y + .8f * K; var lista = new List<MeshRenderer>(); auto.GetComponentsInChildren(false, lista); var kolo = new Dictionary<Transform, Material>();
        foreach (var r in lista)
        {
            var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh || !r.enabled || r.GetComponent<TextMesh>()) continue; var rozm = r.bounds.size; if (rozm.magnitude > 16f * K || rozm.magnitude < .12f * K) continue;
            Material m = w.m; if (kola != null) foreach (var k in kola) if (k && r.transform.IsChildOf(k)) { if (!kolo.TryGetValue(k, out m)) { m = new Material(sh); kolo[k] = m; w.kola.Add(new KeyValuePair<Transform, Material>(k, m)); } break; }
            if (m == w.m) gora = Mathf.Max(gora, r.bounds.max.y);
            var o = new GameObject("brud") { layer = r.gameObject.layer, hideFlags = HideFlags.DontSave }; o.transform.SetParent(r.transform, false); o.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
            var n = o.AddComponent<MeshRenderer>(); var mm = new Material[f.sharedMesh.subMeshCount]; for (int i = 0; i < mm.Length; i++) mm[i] = m; n.sharedMaterials = mm; n.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; n.lightProbeUsage = r.lightProbeUsage; w.go.Add(o);
        }
        w.wys = Mathf.Max(.9f * K, gora - auto.position.y); return w;
    }
}
#endif
