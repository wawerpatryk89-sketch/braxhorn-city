#if BRAX_WINDOWS
using System.Collections.Generic;
using Braxhorn.Paliwa;
using UnityEngine;
using UnityEngine.Rendering;

// MYJNIE PRZY STACJI (właściciel 26.12, 05:08; punkt 171): prawdziwa woda i piana, mycie trwa blisko minutę, auto trzeba ustawić w zaznaczonym miejscu.
// Automat (stanowisko 1): spłukanie, piana, szczotki, spłukanie, suszenie. Bezdotykowe (2 i 3): łuk z dyszami, spłukanie, piana, spłukanie. Woda i piana są tylko tam, gdzie dojechał portal.
// Przebieg i pieniądze liczy BraxhornStation, tutaj jest ustawianie auta, obraz i dźwięk.
[DefaultExecutionOrder(5700)]
public sealed class BraxMyjniaMM : MonoBehaviour
{
    public const float CzasAuto = 52f, CzasLuk = 40f; const int Dl = 32, Wy = 12;
    public static BraxMyjniaMM Jest { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { var g = new GameObject("BRAXHORN myjnie"); DontDestroyOnLoad(g); g.AddComponent<BraxMyjniaMM>(); }

    sealed class Stan { public string id; public bool automat; public float x; public Transform punkt; public Vector3 srodek, os, bok; public GameObject znak, luk, podloga; public Material mz, mp; public float zielone; }
    readonly Dictionary<string, Stan> stany = new Dictionary<string, Stan>(); BraxhornStation st; float szukaj, podpowiedz; string bylo = "";
    // auto w myjni: druga warstwa na jego siatkach (piana i woda) i mapa, co już jest namydlone, a co spłukane
    Transform auto; readonly List<GameObject> warstwa = new List<GameObject>(); Material piana; Texture2D mapa; readonly float[] mydlo = new float[Dl * Wy], woda = new float[Dl * Wy]; readonly Color[] piks = new Color[Dl * Wy]; Bounds bryla; float suszy; Stan myty; Vector3 start;
    AudioSource[] gl; readonly System.Random los = new System.Random(); float L() => (float)los.NextDouble(); float S() => L() * 2f - 1f;

    void Awake() { Jest = this; }
    void OnDestroy() { if (Jest == this) Jest = null; Zdejmij(); if (mapa) Destroy(mapa); if (piana) Destroy(piana); foreach (var s in stany.Values) { if (s.mz) Destroy(s.mz); if (s.mp) Destroy(s.mp); } }

    // ---------------- przebieg: gdzie jest portal (0..1 długości toru) i co robi ----------------
    public enum Etap { Splukanie, Piana, Szczotki, Splukanie2, Suszenie }
    static readonly float[] Auto = { 0f, .17f, .36f, .68f, .86f, 1f }, Luk = { 0f, .22f, .52f, .52f, 1f, 1f };
    public static Etap Teraz(float p, bool automat, out float w) { var g = automat ? Auto : Luk; int i = 0; while (i < 4 && p >= g[i + 1]) i++; w = Mathf.Clamp01((p - g[i]) / Mathf.Max(1e-4f, g[i + 1] - g[i])); return (Etap)i; }
    static float Gl(float t) => t * t * (3f - 2f * t);
    /// <summary>położenie portalu na torze; szczotki jadą tam i z powrotem, reszta po jednym przejeździe</summary>
    public static float Portal(float p, bool automat)
    {
        var e = Teraz(p, automat, out float w); switch (e) { case Etap.Splukanie: return Gl(w); case Etap.Piana: return 1f - Gl(w); case Etap.Szczotki: return w < .5f ? Gl(w * 2f) : 1f - Gl(w * 2f - 1f); case Etap.Splukanie2: return automat ? Gl(w) : w < .5f ? Gl(w * 2f) : 1f - Gl(w * 2f - 1f); default: return 1f - Gl(w); }
    }

    // ---------------- ustawienie auta ----------------
    void Znajdz()
    {
        foreach (var s in stany.Values) { if (s.znak) Destroy(s.znak); if (s.luk) Destroy(s.luk); if (s.podloga) Destroy(s.podloga); } stany.Clear(); st = FindFirstObjectByType<BraxhornStation>(); if (!st || !st.enabled) return; var sz = Resources.Load<Shader>("MyjniaMM/Znak"); var sp = Resources.Load<Shader>("MyjniaMM/Podloga");
        float[] xs = { 12.25f, 20.72f, 28.18f }; for (int i = 0; i < 3; i++)
        {
            string id = "Myjnia_" + (i + 1); var t = st.Punkt(id); if (!t) continue; var s = new Stan { id = id, automat = i == 0, x = xs[i], punkt = t, srodek = st.Swiat(xs[i], 29.02f, .17f), os = st.Kierunek(0f, 1f).normalized, bok = st.Kierunek(1f, 0f).normalized }; stany[id] = s; float k = st.Skala;
            if (sz && sz.isSupported) { s.mz = new Material(sz); s.znak = Bryla("znak " + id, Znak(), s.mz, s.srodek + Vector3.up * .012f * k, s.os, k); }
            if (sp && sp.isSupported) { s.mp = new Material(sp); s.podloga = Bryla("mokra posadzka " + id, Plyta(1.75f, 3.35f), s.mp, s.srodek + Vector3.up * .006f * k, s.os, k); s.podloga.SetActive(false); }
            if (!s.automat) { var wz = MaterialStali(); if (wz) s.luk = Bryla("łuk z dyszami " + id, LukRura(), wz, s.srodek, s.os, k); }
        }
    }
    Material MaterialStali() { foreach (var r in st.budynek.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials) if (m && m.name == "steel") return m; return null; }
    GameObject Bryla(string n, Mesh m, Material mat, Vector3 p, Vector3 os, float k) { var g = new GameObject(n) { hideFlags = HideFlags.DontSave }; g.transform.SetParent(st.transform, true); g.transform.SetPositionAndRotation(p, Quaternion.LookRotation(os, Vector3.up)); var ls = st.transform.lossyScale; g.transform.localScale = new Vector3(k / Mathf.Max(1e-4f, Mathf.Abs(ls.x)), k / Mathf.Max(1e-4f, Mathf.Abs(ls.y)), k / Mathf.Max(1e-4f, Mathf.Abs(ls.z))); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = n.StartsWith("łuk") ? ShadowCastingMode.On : ShadowCastingMode.Off; return g; }

    /// <summary>czy auto stoi w zaznaczonym miejscu; co = podpowiedź dla kierowcy</summary>
    public static bool Stoi(string id, Transform auto, out string co)
    {
        co = ""; var j = Jest; if (!j || !auto || !j.stany.TryGetValue(id, out var s)) return true; float k = j.st.Skala; var d = Srodek(auto) - s.srodek; d.y = 0f; float wz = Vector3.Dot(d, s.os) / k, bo = Vector3.Dot(d, s.bok) / k; var f = auto.forward; f.y = 0f; f.Normalize(); float zn = Mathf.Sign(Vector3.Dot(f, s.os)), kat = Vector3.Angle(f * zn, s.os); var c = auto.GetComponent<BraxChampionsCar>();
        if (Mathf.Abs(bo) > .42f) { bool wPrawo = bo * Vector3.Dot(s.bok, Vector3.Cross(Vector3.up, f)) < 0f; co = "Za bardzo z boku, ustaw auto bardziej w " + (wPrawo ? "prawo" : "lewo"); return false; }
        if (kat > 7f) { co = "Auto stoi krzywo, wyprostuj je między liniami"; return false; }
        if (Mathf.Abs(wz) > .50f) { bool przod = wz * zn < 0f; co = (przod ? "Podjedź do przodu " : "Cofnij ") + Mathf.Abs(wz).ToString("0.0").Replace('.', ',') + " m"; return false; }
        if (c && Mathf.Abs(c.Speed) > .35f) { co = "Stój, tu jest dobrze"; return false; } return true;
    }
    static readonly Dictionary<Transform, Vector3> srodki = new Dictionary<Transform, Vector3>();
    static Vector3 Srodek(Transform a) { if (!srodki.TryGetValue(a, out var l)) { var b = Pudlo(a, null); l = b.center; l.y = 0f; srodki[a] = l; } return a.TransformPoint(l); }
    // pudełko auta w jego własnym układzie
    static Bounds Pudlo(Transform a, List<MeshRenderer> lista)
    {
        var b = new Bounds(); bool j = false; var w = a.worldToLocalMatrix; foreach (var r in a.GetComponentsInChildren<MeshRenderer>(false)) { var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh || !r.enabled || r.name == "brud" || r.name == "piana" || r.GetComponent<TextMesh>()) continue; float roz = r.bounds.size.magnitude; if (roz > 20f || roz < .15f) continue; var m = w * r.transform.localToWorldMatrix; var o = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) { var p = m.MultiplyPoint3x4(o.center + Vector3.Scale(o.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))); if (!j) { b = new Bounds(p, Vector3.zero); j = true; } else b.Encapsulate(p); } lista?.Add(r); } return b;
    }

    void Update()
    {
        if (!st) { stany.Clear(); if (Time.time < szukaj) return; szukaj = Time.time + 3f; Znajdz(); if (!st) return; } var g = BraxChampionsGry.Gracz; var woz = st.vehicle; float k = st.Skala, dt = Time.deltaTime; bool mycie = st.Busy && st.Dziala.EndsWith("_wash"); var kam = Camera.main; if (!kam) return;
        foreach (var s in stany.Values)
        {
            bool blisko = (kam.transform.position - s.srodek).sqrMagnitude < 60f * 60f * k * k; if (s.znak && s.znak.activeSelf != blisko) s.znak.SetActive(blisko); if (!blisko || !s.mz) continue; bool moje = mycie && st.Wybrane == s.id; string co = ""; bool dobrze = false, przy = woz && (woz.position - s.srodek).sqrMagnitude < 7f * 7f * k * k; if (przy && !moje) dobrze = Stoi(s.id, woz, out co);
            s.zielone = Mathf.MoveTowards(s.zielone, moje || dobrze ? 1f : 0f, dt * 4f); s.mz.SetFloat("_Dobrze", s.zielone); s.mz.SetFloat("_Mryga", przy && !dobrze && !moje ? 1f : 0f);
            if (przy && !st.Busy && g && g.championsCar && g.championsCar.transform == woz && Time.time > podpowiedz) { string t = dobrze ? "Dobrze stoisz. Włącz mycie." : co; if (t != bylo || !dobrze) BraxChampionsGry.Pokaz(t, .9f); bylo = t; podpowiedz = Time.time + .4f; }
        }
        if (mycie && stany.TryGetValue(st.Wybrane, out var stan)) { if (!auto) Zacznij(woz, stan); if (auto) { if ((auto.position - start).sqrMagnitude > .5f * .5f * k * k) { st.Przerwij("Mycie przerwane, auto odjechało"); return; } Myj(stan, st.Progress, dt, k); } }
        else if (auto) { suszy -= dt; Schnij(dt); if (suszy <= 0f || !auto.gameObject.activeInHierarchy) Zdejmij(); }
        foreach (var s in stany.Values) if (s.mp && s.podloga.activeSelf) { float m = s.mp.GetFloat("_Mokro"), p = s.mp.GetFloat("_Pianka"); if (!(mycie && myty == s)) { m = Mathf.MoveTowards(m, 0f, dt / 90f); p = Mathf.MoveTowards(p, 0f, dt / 25f); s.mp.SetFloat("_Mokro", m); s.mp.SetFloat("_Pianka", p); if (m <= 0f) s.podloga.SetActive(false); } }
        Dzwieki(mycie, dt);
    }

    // ---------------- mycie ----------------
    void Zacznij(Transform woz, Stan s)
    {
        if (!woz) return; var sh = Resources.Load<Shader>("MyjniaMM/Piana"); if (!sh || !sh.isSupported) return; auto = woz; myty = s; start = woz.position; suszy = 45f; System.Array.Clear(mydlo, 0, mydlo.Length); System.Array.Clear(woda, 0, woda.Length);
        if (!mapa) mapa = new Texture2D(Dl, Wy, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave }; if (!piana) piana = new Material(sh) { hideFlags = HideFlags.HideAndDontSave }; piana.SetTexture("_Mapa", mapa);
        var lista = new List<MeshRenderer>(); bryla = Pudlo(woz, lista); foreach (var r in lista)
        {
            if (r.bounds.size.magnitude < .3f) continue; var f = r.GetComponent<MeshFilter>(); var o = new GameObject("piana") { layer = r.gameObject.layer, hideFlags = HideFlags.DontSave }; o.transform.SetParent(r.transform, false); o.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; var n = o.AddComponent<MeshRenderer>(); var mm = new Material[f.sharedMesh.subMeshCount]; for (int i = 0; i < mm.Length; i++) mm[i] = piana; n.sharedMaterials = mm; n.shadowCastingMode = ShadowCastingMode.Off; warstwa.Add(o);
        }
        if (s.podloga) s.podloga.SetActive(true);
    }
    void Zdejmij() { foreach (var o in warstwa) if (o) Destroy(o); warstwa.Clear(); auto = null; myty = null; }
    void Schnij(float dt) { for (int i = 0; i < woda.Length; i++) { woda[i] = Mathf.MoveTowards(woda[i], 0f, dt / 40f); mydlo[i] = Mathf.MoveTowards(mydlo[i], 0f, dt / 12f); } Wyslij(); }
    void Wyslij()
    {
        for (int i = 0; i < piks.Length; i++) piks[i] = new Color(mydlo[i], woda[i], 0f, 0f); mapa.SetPixels(piks); mapa.Apply(false); if (!auto) return; piana.SetMatrix("_Auto", auto.worldToLocalMatrix); piana.SetVector("_Bryla", new Vector4(bryla.min.z, 1f / Mathf.Max(.1f, bryla.size.z), bryla.min.y, 1f / Mathf.Max(.1f, bryla.size.y))); piana.SetFloat("_Skala", Mathf.Max(.01f, auto.lossyScale.x));
    }

    void Myj(Stan s, float p, float dt, float k)
    {
        var e = Teraz(p, s.automat, out _); float tor = Portal(p, s.automat); var portal = st.Swiat(s.x, 26.43f + 5.18f * tor, .16f); if (s.luk) s.luk.transform.position = portal;
        // gdzie jest portal na długości auta
        float pz = Mathf.InverseLerp(bryla.min.z, bryla.max.z, auto.InverseTransformPoint(portal).z), pzN = (auto.InverseTransformPoint(portal).z - bryla.min.z) / Mathf.Max(.1f, bryla.size.z); float szer = .55f / Mathf.Max(1f, bryla.size.z * auto.lossyScale.z / k);
        for (int i = 0; i < Dl; i++)
        {
            float od = Mathf.Abs((i + .5f) / Dl - pzN), w = Mathf.Clamp01(1.35f - od / szer) * dt; for (int j = 0; j < Wy; j++)
            {
                int q = j * Dl + i; float wys = (j + .5f) / Wy; switch (e)
                {
                    case Etap.Splukanie: woda[q] = Mathf.Min(1f, woda[q] + w * 5f); break;
                    case Etap.Piana: mydlo[q] = Mathf.Min(1f, mydlo[q] + w * Mathf.Lerp(1.7f, 2.6f, wys)); woda[q] = 1f; break;
                    case Etap.Szczotki: mydlo[q] = Mathf.Lerp(mydlo[q], .62f, w * 2f); woda[q] = 1f; break;
                    case Etap.Splukanie2: mydlo[q] = Mathf.Max(0f, mydlo[q] - w * Mathf.Lerp(1.6f, 4.2f, wys)); woda[q] = Mathf.Min(1f, woda[q] + w * 5f); break;
                    default: woda[q] = Mathf.Max(.06f, woda[q] - w * 3.4f); mydlo[q] = Mathf.Max(0f, mydlo[q] - w * 3f); break;
                }
                // piana powoli zjeżdża w dół
                if (j + 1 < Wy) { float r = mydlo[q + Dl] * dt * .035f; mydlo[q + Dl] -= r; mydlo[q] = Mathf.Min(1f, mydlo[q] + r * .8f); }
            }
        }
        Wyslij(); if (s.mp) { s.mp.SetFloat("_Mokro", Mathf.MoveTowards(s.mp.GetFloat("_Mokro"), 1f, dt / 5f)); s.mp.SetFloat("_Pianka", Mathf.MoveTowards(s.mp.GetFloat("_Pianka"), e == Etap.Piana || e == Etap.Szczotki ? 1f : e == Etap.Splukanie2 ? .85f : .15f, dt / (e == Etap.Suszenie ? 14f : 7f))); }
        Dysze(s, e, portal, dt, k);
    }

    // strumienie z dysz na portalu: krople lecą na auto, odbijają się od blachy, nad nimi mgiełka
    void Dysze(Stan s, Etap e, Vector3 portal, float dt, float k)
    {
        if (e == Etap.Szczotki) { Ile(260f * dt, () => { float str = L() < .5f ? -1f : 1f; var p = portal + s.bok * str * (1.05f + .15f * S()) * k + Vector3.up * L() * 1.7f * k; BraxMokrzyMM.Struga(p, (s.os * S() * 3f + s.bok * str * L() * 1.4f + Vector3.up * L() * 2.2f) * k, .55f, Mathf.Lerp(.006f, .016f, L()) * k, L() < .6f ? (byte)4 : (byte)0); }); return; }
        bool susz = e == Etap.Suszenie, pian = e == Etap.Piana; float ile = susz ? 130f : pian ? 520f : 1500f;
        Ile(ile * dt, () =>
        {
            float u = L(); Vector3 od, cel; if (u < .36f) { od = s.bok * -1.95f + Vector3.up * Mathf.Lerp(.25f, 2.1f, L()); cel = s.bok; } else if (u < .72f) { od = s.bok * 1.95f + Vector3.up * Mathf.Lerp(.25f, 2.1f, L()); cel = -s.bok; } else { od = s.bok * S() * 1.3f + Vector3.up * 2.55f; cel = Vector3.down; } od *= k;
            var p = portal + od + s.os * S() * .05f * k; var kier = (cel + s.os * S() * .10f + Vector3.up * S() * .07f).normalized; float dal = Trafi(p, kier, out var tr, out var no) ? (tr - p).magnitude : 2.6f * k; if (susz) { if (dal > 2.5f * k) return; BraxMokrzyMM.Struga(tr, (Vector3.Reflect(kier, no) * 2.5f + s.os * S() * 3f + Vector3.down) * k, .4f, .006f * k, 0); return; }
            float v = (pian ? 6f : 13f) * k; BraxMokrzyMM.Struga(p, kier * v, Mathf.Min(.5f, dal / v), Mathf.Lerp(.006f, .012f, L()) * k * (pian ? 1.8f : 1f), pian ? (byte)4 : (byte)0);
            if (dal < 2.5f * k && L() < .7f) { var od2 = Vector3.Reflect(kier, no) * Mathf.Lerp(1.5f, 4f, L()) + new Vector3(S(), L() * 1.6f, S()) * 1.3f; BraxMokrzyMM.Struga(tr + no * .02f, od2 * k, .5f, Mathf.Lerp(.004f, .010f, L()) * k, pian ? (byte)4 : (byte)0); }
            if (L() < (pian ? .012f : .035f)) BraxMokrzyMM.Struga(tr + no * .15f * k, (no * .7f + Vector3.up * .35f) * k, Mathf.Lerp(.8f, 1.8f, L()), Mathf.Lerp(.25f, .55f, L()) * k, 2);
        });
    }
    void Ile(float n, System.Action co) { int c = (int)n; if (L() < n - c) c++; for (int i = 0; i < c; i++) co(); }
    // promień w pudełko auta zwężone u góry, bez pytania fizyki
    bool Trafi(Vector3 p, Vector3 d, out Vector3 tr, out Vector3 no)
    {
        var a = auto.InverseTransformPoint(p); var b = auto.InverseTransformDirection(d) / Mathf.Max(.01f, auto.lossyScale.x); float t0 = 0f, t1 = 1e9f; int os = -1; float zn = 0f; tr = p; no = Vector3.up; float gora = a.y > bryla.min.y + bryla.size.y * .55f ? .74f : .97f; var mn = bryla.center - Vector3.Scale(bryla.extents, new Vector3(gora, 1f, .98f)); var mx = bryla.center + Vector3.Scale(bryla.extents, new Vector3(gora, 1f, .98f));
        for (int i = 0; i < 3; i++) { if (Mathf.Abs(b[i]) < 1e-6f) { if (a[i] < mn[i] || a[i] > mx[i]) return false; continue; } float u = (mn[i] - a[i]) / b[i], w = (mx[i] - a[i]) / b[i]; float z = -1f; if (u > w) { (u, w) = (w, u); z = 1f; } if (u > t0) { t0 = u; os = i; zn = z; } t1 = Mathf.Min(t1, w); if (t0 > t1) return false; }
        if (os < 0) return false; var n = Vector3.zero; n[os] = zn; tr = auto.TransformPoint(a + b * t0); no = auto.TransformDirection(n); return true;
    }

    // ---------------- dźwięk: woda pod ciśnieniem, szczotki, dmuchawy ----------------
    void Dzwieki(bool mycie, float dt)
    {
        if (gl == null) { gl = new AudioSource[3]; string[] n = { "woda", "szczotki", "dmuchawa" }; for (int i = 0; i < 3; i++) { var g = new GameObject("myjnia " + n[i]); g.transform.SetParent(transform, false); var a = g.AddComponent<AudioSource>(); a.clip = Resources.Load<AudioClip>("MyjniaMM/Dzwiek/" + n[i]); a.loop = true; a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = 4f; a.maxDistance = 45f; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0f; a.volume = 0f; gl[i] = a; } }
        var e = Etap.Splukanie; if (mycie && myty != null) { e = Teraz(st.Progress, myty.automat, out _); foreach (var a in gl) a.transform.position = st.Swiat(myty.x, 26.43f + 5.18f * Portal(st.Progress, myty.automat), 1.5f); } bool gra = mycie && myty != null;
        float[] cel = { !gra ? 0f : e == Etap.Splukanie || e == Etap.Splukanie2 ? .85f : e == Etap.Piana ? .35f : e == Etap.Szczotki ? .22f : 0f, gra && e == Etap.Szczotki ? .75f : 0f, gra && e == Etap.Suszenie ? .85f : 0f }; for (int i = 0; i < 3; i++) { var a = gl[i]; if (!a.clip) continue; a.volume = Mathf.MoveTowards(a.volume, cel[i], dt * 1.3f); if (a.volume > .001f && !a.isPlaying) { a.time = L() * a.clip.length * .9f; a.Play(); } else if (a.volume <= .001f && a.isPlaying) a.Stop(); }
    }

    // ---------------- siatki ----------------
    static Mesh Gotowa(string n, List<Vector3> v, List<Vector3> nn, List<Vector2> u, List<int> t) { var m = new Mesh { name = n, hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetNormals(nn); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds(); return m; }
    static void Pas(List<Vector3> v, List<Vector3> nn, List<Vector2> u, List<int> t, float x0, float z0, float x1, float z1, float rodzaj) { int b = v.Count; v.Add(new Vector3(x0, 0, z0)); v.Add(new Vector3(x0, 0, z1)); v.Add(new Vector3(x1, 0, z1)); v.Add(new Vector3(x1, 0, z0)); for (int i = 0; i < 4; i++) { nn.Add(Vector3.up); u.Add(new Vector2(rodzaj, 0)); } t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
    // miejsce postoju: narożniki, linie prowadzące i dwie belki, na których mają stanąć koła
    static Mesh Znak()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); const float X = 1.22f, Z = 2.55f, G = .09f, R = .75f; foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) { float x = sx * X, z = sz * Z; Pas(v, n, u, t, Mathf.Min(x, x - sx * G), Mathf.Min(z, z - sz * R), Mathf.Max(x, x - sx * G), Mathf.Max(z, z - sz * R), 0f); Pas(v, n, u, t, Mathf.Min(x - sx * G, x - sx * R), Mathf.Min(z, z - sz * G), Mathf.Max(x - sx * G, x - sx * R), Mathf.Max(z, z - sz * G), 0f); }
        for (int i = -2; i <= 2; i++) foreach (float sx in new[] { -1f, 1f }) if (Mathf.Abs(i) < 2) Pas(v, n, u, t, sx > 0 ? X - G : -X, i * .85f - .22f, sx > 0 ? X : -X + G, i * .85f + .22f, 1f); Pas(v, n, u, t, -.42f, -.05f, .42f, .05f, 2f); Pas(v, n, u, t, -.05f, -.42f, .05f, -.05f, 2f); Pas(v, n, u, t, -.05f, .05f, .05f, .42f, 2f); return Gotowa("miejsce postoju", v, n, u, t);
    }
    static Mesh Plyta(float x, float z) { var v = new List<Vector3> { new Vector3(-x, 0, -z), new Vector3(-x, 0, z), new Vector3(x, 0, z), new Vector3(x, 0, -z) }; var n = new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; var u = new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }; return Gotowa("posadzka", v, n, u, new List<int> { 0, 1, 2, 0, 2, 3 }); }
    // stalowy łuk nad autem: rura fi 6 cm z dyszami co 20 cm
    static Mesh LukRura()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); var os = new List<Vector3>(); const float X = 1.95f, H = 2.55f, R = .35f; os.Add(new Vector3(-X, .05f, 0)); for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI * .5f; os.Add(new Vector3(-X + R - R * Mathf.Cos(a), H - R + R * Mathf.Sin(a), 0)); } for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI * .5f; os.Add(new Vector3(X - R + R * Mathf.Sin(a), H - R + R * Mathf.Cos(a), 0)); } os.Add(new Vector3(X, .05f, 0)); Rura(v, n, u, t, os, .032f);
        for (int i = 0; i < 10; i++) foreach (float s in new[] { -1f, 1f }) Rura(v, n, u, t, new List<Vector3> { new Vector3(s * X, .25f + i * .2f, 0), new Vector3(s * (X - .085f), .25f + i * .2f, 0) }, .014f); for (int i = -6; i <= 6; i++) Rura(v, n, u, t, new List<Vector3> { new Vector3(i * .2f, H, 0), new Vector3(i * .2f, H - .085f, 0) }, .014f); foreach (float s in new[] { -1f, 1f }) Rura(v, n, u, t, new List<Vector3> { new Vector3(s * 1.2f, H, 0), new Vector3(s * 1.2f, H + 1.35f, 0) }, .022f); return Gotowa("łuk", v, n, u, t);
    }
    static void Rura(List<Vector3> v, List<Vector3> nn, List<Vector2> u, List<int> t, List<Vector3> os, float r)
    {
        const int N = 12; int b = v.Count; float d = 0f; for (int i = 0; i < os.Count; i++) { var k = (os[Mathf.Min(i + 1, os.Count - 1)] - os[Mathf.Max(i - 1, 0)]).normalized; var a = Vector3.forward; if (Mathf.Abs(Vector3.Dot(a, k)) > .9f) a = Vector3.up; var c = Vector3.Cross(k, a).normalized; if (i > 0) d += (os[i] - os[i - 1]).magnitude; for (int j = 0; j <= N; j++) { float f = j / (float)N * Mathf.PI * 2f; var n = a * Mathf.Cos(f) + c * Mathf.Sin(f); v.Add(os[i] + n * r); nn.Add(n); u.Add(new Vector2(j / (float)N, d)); } }
        for (int i = 0; i + 1 < os.Count; i++) for (int j = 0; j < N; j++) { int q = b + i * (N + 1) + j, w = q + N + 1; t.Add(q); t.Add(q + 1); t.Add(w); t.Add(q + 1); t.Add(w + 1); t.Add(w); }
    }
}
#endif
