#if BRAX_WINDOWS
using System.Collections.Generic;
using UnityEngine;

// FLAGA NA WIEŻYCZKACH RATOWNIKÓW (właściciel 26.12, 04:34: „czerwona flaga musi wisieć, jak są wysokie fale i wichura”). Zielona przy spokojnym morzu, żółta przy średnich falach, czerwona przy dużych i w burzy.
// Zmienia się jak prawdziwa: ratownik ściąga starą na dół i wciąga nową. Tkanina faluje z tym samym wiatrem co palmy.
public sealed class BraxFlagaMM : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { var g = new GameObject("BRAXHORN flagi ratowników"); DontDestroyOnLoad(g); g.AddComponent<BraxFlagaMM>(); }
    /// <summary>0 zielona, 1 żółta, 2 czerwona</summary>
    public static int Stan { get; private set; }
    const int X = 18, Y = 10; const float Szer = 2.3f, Wys = 1.5f, Maszt = 5.2f; static readonly Color[] Kolory = { new Color(.05f, .42f, .12f), new Color(.92f, .68f, .04f), new Color(.72f, .03f, .03f) };
    sealed class Flaga { public Transform wieza; public Vector3 dol; public GameObject go; public Transform plotno; public Mesh m; public Material mat; public float wysok = 1f; public int kolor; }
    readonly List<Flaga> flagi = new List<Flaga>(); float nast, faza; readonly Vector3[] v = new Vector3[X * Y];

    void Update()
    {
        Szukaj();
        float r = BraxMorzeFale.Rozkolys; int cel = BraxPogodaMM.Teraz == BraxPogodaMM.Stan.Burza || BraxPogodaMM.Teraz == BraxPogodaMM.Stan.Huragan || r > .72f ? 2 : r > .36f ? 1 : 0; if (cel < Stan && r > (Stan == 2 ? .60f : .30f)) cel = Stan; Stan = cel;      // wraca do lżejszej dopiero, gdy morze naprawdę się uspokoi
        faza += Time.deltaTime * (1.6f + 6.5f * BraxPogodaMM.Wiatr); var k = Camera.main; if (!k) return; var w = Shader.GetGlobalVector("_BraxWiatr"); var kier = new Vector3(w.z, 0f, w.w); if (kier.sqrMagnitude < .01f) kier = Vector3.right;
        for (int i = flagi.Count - 1; i >= 0; i--)
        {
            var f = flagi[i]; if (!f.wieza) { if (f.go) Destroy(f.go); flagi.RemoveAt(i); continue; } float d = (k.transform.position - f.dol).magnitude; bool widac = d < 500f; if (f.go.activeSelf != widac) f.go.SetActive(widac); if (!widac) continue;
            if (f.kolor != Stan) { f.wysok = Mathf.MoveTowards(f.wysok, 0f, Time.deltaTime / 3.5f); if (f.wysok <= 0f) { f.kolor = Stan; f.mat.SetColor("_BaseColor", Kolory[Stan]); } } else f.wysok = Mathf.MoveTowards(f.wysok, 1f, Time.deltaTime / 3.5f);
            f.plotno.position = f.dol + Vector3.up * Mathf.Lerp(Wys + .3f, Maszt - .08f, f.wysok); f.plotno.rotation = Quaternion.LookRotation(Vector3.Cross(kier, Vector3.up), Vector3.up); if (d < 160f) Tkanina(f, i);
        }
    }
    // tkanina: przy maszcie sztywna, dalej fala; słaby wiatr = zwisa, mocny = wyprostowana i łopocze
    void Tkanina(Flaga f, int nr)
    {
        float w = Mathf.Clamp01(BraxPogodaMM.Wiatr), zwis = Mathf.Lerp(1.15f, .06f, Mathf.Sqrt(w));
        for (int y = 0; y < Y; y++) { float px = 0f, py = -y / (Y - 1f) * Wys, pz = 0f; for (int x = 0; x < X; x++) { float s = x / (X - 1f); v[y * X + x] = new Vector3(px, py, pz); float kr = Szer / (X - 1f), kat = -zwis * (.35f + .65f * s) + .10f * w * Mathf.Sin(faza * 1.7f + s * 5f + y * .4f), bok = (.25f + .75f * s) * (.22f + .55f * w) * Mathf.Sin(faza + nr - s * 7.5f + y * .22f); px += kr * Mathf.Cos(kat) * Mathf.Cos(bok); py += kr * Mathf.Sin(kat); pz += kr * Mathf.Sin(bok); } }
        f.m.SetVertices(v); f.m.RecalculateNormals(); f.m.RecalculateBounds();
    }
    // Wieżyczki szukane tylko w świeżo wczytanych dzielnicach i po kawałku (1500 obiektów na klatkę). Wcześniej co 5 s przeglądane było całe miasto, stąd regularne szarpnięcie.
    readonly Queue<UnityEngine.SceneManagement.Scene> noweSceny = new Queue<UnityEngine.SceneManagement.Scene>(); readonly List<Transform> doSprawdzenia = new List<Transform>(); int spr; readonly List<GameObject> korzenie = new List<GameObject>();
    void OnEnable() { UnityEngine.SceneManagement.SceneManager.sceneLoaded += Wczytana; for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) noweSceny.Enqueue(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i)); }
    void OnDisable() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Wczytana; }
    void Wczytana(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode _) => noweSceny.Enqueue(s);
    void Szukaj()
    {
        if (spr >= doSprawdzenia.Count) { doSprawdzenia.Clear(); spr = 0; if (noweSceny.Count == 0) return; var s = noweSceny.Dequeue(); if (!s.IsValid() || !s.isLoaded) return; s.GetRootGameObjects(korzenie); foreach (var k in korzenie) doSprawdzenia.AddRange(k.GetComponentsInChildren<Transform>()); return; }
        for (int nr = 0; nr < 1500 && spr < doSprawdzenia.Count; nr++)
        {
            var t = doSprawdzenia[spr++]; if (!t) continue;
            if (!t.name.Contains("LIFEGUARD TOWER") || flagi.Exists(x => x.wieza == t)) continue; var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var sh = Shader.Find("Universal Render Pipeline/Lit"); if (!sh) return; var f = new Flaga { wieza = t, kolor = Stan, dol = new Vector3(b.max.x - .35f, 0f, b.min.z + .35f), go = new GameObject("flaga ratownika") }; f.go.transform.SetParent(transform, false);
            // stopa masztu na podeście albo dachu wieżyczki, zależnie od tego, co jest w narożniku
            f.dol.y = Physics.Raycast(new Vector3(f.dol.x, b.max.y + 2f, f.dol.z), Vector3.down, out var h, b.size.y + 4f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? h.point.y : b.max.y; float dod = Mathf.Max(0f, b.max.y - f.dol.y); f.dol.y += dod; 
            var bialy = new Material(sh) { name = "maszt flagi" }; bialy.SetColor("_BaseColor", new Color(.82f, .82f, .80f)); bialy.SetFloat("_Smoothness", .55f); bialy.SetFloat("_Metallic", .1f); var m = GameObject.CreatePrimitive(PrimitiveType.Capsule); Destroy(m.GetComponent<Collider>()); m.name = "maszt"; m.transform.SetParent(f.go.transform, false); m.transform.position = f.dol + Vector3.up * ((Maszt - dod) * .5f); m.transform.localScale = new Vector3(.09f, (Maszt + dod) * .5f, .09f); m.GetComponent<Renderer>().sharedMaterial = bialy;
            var g = new GameObject("flaga"); g.transform.SetParent(f.go.transform, false); f.plotno = g.transform; f.m = new Mesh { name = "flaga ratownika" }; f.m.MarkDynamic(); f.m.SetVertices(v); var uv = new Vector2[X * Y]; var tr = new List<int>(); for (int y = 0; y < Y; y++) for (int x = 0; x < X; x++) { uv[y * X + x] = new Vector2(x / (X - 1f), 1f - y / (Y - 1f)); if (x < X - 1 && y < Y - 1) { int i = y * X + x; tr.Add(i); tr.Add(i + 1); tr.Add(i + X); tr.Add(i + X); tr.Add(i + 1); tr.Add(i + X + 1); } } f.m.uv = uv; f.m.SetTriangles(tr, 0);
            f.mat = new Material(sh) { name = "tkanina flagi" }; f.mat.SetColor("_BaseColor", Kolory[Stan]); f.mat.SetFloat("_Smoothness", .22f); f.mat.SetFloat("_Cull", 0f); f.mat.doubleSidedGI = true; g.AddComponent<MeshFilter>().sharedMesh = f.m; g.AddComponent<MeshRenderer>().sharedMaterial = f.mat; Tkanina(f, flagi.Count); flagi.Add(f); Debug.Log("BRAX_MORZE flaga ratownika na " + t.name + " " + f.dol);
        }
    }
}
#endif
