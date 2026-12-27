#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// ŻYCIE MIASTA MISTRZÓW (Windows, próba z 22.12.2026). Wszyscy mieszkańcy mają imię, dom, charakter i trzydniowy plan (Resources/ZycieMM/plan.txt); tu jest
// zegar, miejsca, kolejka dróg i rozdział punktów. Miejsca i siatkę chodzenia przygotowuje montaż (BraxWindowsZycie) z prawdziwych kolizji miasta.
[DefaultExecutionOrder(-60), DisallowMultipleComponent]
public sealed class BraxZycie : MonoBehaviour
{
    [Serializable] public struct Siedz { public Vector3 p, dojscie; public float kat, y; public bool lezy; }
    [Serializable] public sealed class Miejsce
    {
        public string nazwa, rodzaj, opis; public bool lekko; public Vector3 srodek, wejscie; public Vector3[] punkty = new Vector3[0]; public Siedz[] siedzenia = new Siedz[0]; public float promien = 10f, polX = 10f, polZ = 10f;
        [NonSerialized] public BraxOsoba[] zajPunkt, zajSiedz; [NonSerialized] public readonly List<BraxOsoba> osoby = new List<BraxOsoba>();
        public bool Dom => rodzaj == "dom"; public bool Wnetrze => rodzaj == "wnetrze" || Dom;
    }
    public static BraxZycie Jest { get; private set; }
    public NavMeshData nav; public Miejsce[] miejsca = new Miejsce[0]; public BraxOsoba[] osoby = new BraxOsoba[0]; public float K = 1.2944444f;
    public float poziomMorza = -2.6f; public BraxSiec siec = new BraxSiec();
    NavMeshDataInstance inst; List<NavMeshLinkInstance> lacza; readonly Dictionary<string, Miejsce> wg = new Dictionary<string, Miejsce>(); readonly Dictionary<string, BraxOsoba> wgId = new Dictionary<string, BraxOsoba>();
    /// <summary>godzina gry 6–30 (30 = szósta rano następnego dnia) i numer dnia od początku gry</summary>
    public static float Godzina { get; private set; } = 8f;
    public static int Dzien { get; private set; }
    public static bool Noc => Godzina >= 21f; public static string Zegarek { get { float g = Godzina % 24f; return ((int)g).ToString("00") + ":" + ((int)((g % 1f) * 60f)).ToString("00"); } }
    /// <summary>ile prawdziwych sekund trwa teraz godzina gry</summary>
    public static float SekundaGodziny => Noc ? 1200f / 9f : 240f;
    static float zegarPoprz = -1f; Camera kam; Transform gracz; public Transform Gracz => gracz; public Camera Kamera => kam ? kam : kam = Camera.main;
    public readonly Queue<BraxOsoba> kolejka = new Queue<BraxOsoba>(); NavMeshObstacle przeszkoda; int obrot; bool gotowe; Plane[] ostrosl = new Plane[6];

    // Postacie zawsze w pełnej rozdzielczości, w jakiej zrobił je właściciel (27.12, 19:20: „one mają być full jakość”): strumieniowanie tekstur nie może im podsunąć mniejszej wersji.
    static readonly HashSet<Texture2D> pelne = new HashSet<Texture2D>(); static readonly List<Material> matPelne = new List<Material>();
    public static void PelneTekstury(GameObject g)
    {
        if (!g) return; foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.GetSharedMaterials(matPelne); foreach (var m in matPelne) if (m) foreach (int id in m.GetTexturePropertyNameIDs()) if (m.GetTexture(id) is Texture2D t && t.streamingMipmaps && pelne.Add(t)) t.requestedMipmapLevel = 0; }
    }
    System.Collections.IEnumerator TeksturyWszystkich()
    {
        yield return new WaitForSecondsRealtime(4f); pelne.Clear(); int i = 0; foreach (var o in osoby) { if (o) PelneTekstury(o.gameObject); if (++i % 6 == 0) yield return null; } if (BraxChampionsGry.Gracz) PelneTekstury(BraxChampionsGry.Gracz.gameObject); Debug.Log("BRAX_ZYCIE postacie w pełnej rozdzielczości: tekstur " + pelne.Count);
    }
    void Awake()
    {
        StartCoroutine(TeksturyWszystkich());
        // klasy z cudzym plikiem (BraxMapaMM.cs, BraxPlazaMM.cs) Unity gubi przy zapisie sceny, więc dochodzą przy starcie
        if (!GetComponent<BraxZycieHud>()) gameObject.AddComponent<BraxZycieHud>(); if (!GetComponent<BraxProgramMM>()) gameObject.AddComponent<BraxProgramMM>(); if (!GetComponent<BraxWejscieMM>()) gameObject.AddComponent<BraxWejscieMM>(); if (!GetComponent<BraxZdrowieMM>()) gameObject.AddComponent<BraxZdrowieMM>(); if (!GetComponent<BraxTrybunyMM>()) gameObject.AddComponent<BraxTrybunyMM>();
        Jest = this; if (nav) inst = NavMesh.AddNavMeshData(nav); lacza = BraxSiec.Wlacz(siec); NavMesh.SetAreaCost(3, 14f); NavMesh.pathfindingIterationsPerFrame = 400;
        foreach (var m in miejsca) { wg[m.nazwa] = m; m.zajPunkt = new BraxOsoba[m.punkty.Length]; m.zajSiedz = new BraxOsoba[m.siedzenia.Length]; }
        foreach (var o in osoby) if (o) wgId[o.id] = o;
        Dzien = PlayerPrefs.GetInt("BraxZycieDzien", 0);
    }
    void OnDestroy() { if (lacza != null) foreach (var l in lacza) l.Remove(); if (inst.valid) inst.Remove(); if (Jest == this) Jest = null; }
    public Miejsce M(string n) => wg.TryGetValue(n, out var m) ? m : null;
    public BraxOsoba O(string id) => wgId.TryGetValue(id, out var o) ? o : null;

    static float Licz(float t) => t < 3600f ? 6f + t / 240f : 21f + (t - 3600f) / 1200f * 9f;
    void Czas()
    {
        float t = BraxChampionsNiebo.Zegar; if (zegarPoprz >= 0f && t < zegarPoprz - 1000f) { Dzien++; PlayerPrefs.SetInt("BraxZycieDzien", Dzien); }
        zegarPoprz = t; Godzina = Licz(t);
    }

    /// <summary>sen i odpoczynek: czas skacze, a każdy od razu jest tam, gdzie wypada o nowej godzinie</summary>
    public void Przeskocz(float godzina, bool nowyDzien)
    {
        if (nowyDzien) { Dzien++; PlayerPrefs.SetInt("BraxZycieDzien", Dzien); PlayerPrefs.Save(); } float t = godzina < 21f ? (godzina - 6f) * 240f : 3600f + (godzina - 21f) / 9f * 1200f; BraxChampionsNiebo.UstawZegar = t; zegarPoprz = -1f; Godzina = godzina; kolejka.Clear(); foreach (var o in osoby) if (o) o.NaMiejsce();
    }
    void Update()
    {
        Czas(); float dt = Time.deltaTime; if (dt <= 0f) return;
        var g = BraxChampionsGry.Gracz; if (!g || !Kamera) return; gracz = g.transform; if (g.Wstrzymany) return;
        if (!przeszkoda) { var o = new GameObject("Gracz | omijanie"); o.transform.SetParent(transform, false); przeszkoda = o.AddComponent<NavMeshObstacle>(); przeszkoda.shape = NavMeshObstacleShape.Capsule; przeszkoda.radius = .42f * K; przeszkoda.height = 1.9f * K; przeszkoda.carving = false; }
        przeszkoda.transform.position = gracz.position + Vector3.up * .95f * K; przeszkoda.enabled = !g.championsCar && !g.vessel && !g.seat;
        GeometryUtility.CalculateFrustumPlanes(kam, ostrosl);
        if (!gotowe) { gotowe = true; foreach (var o in osoby) if (o) o.Start_(this); Debug.Log("BRAX_ZYCIE start: osób " + osoby.Length + ", miejsc " + miejsca.Length + ", dzień " + (Dzien + 1) + ", godzina " + Zegarek + ", siatka chodzenia " + (inst.valid ? "jest" : "BRAK") + ", sieć dróg: " + siec.wezly.Length + " węzłów"); }
        foreach (var o in osoby) if (o) o.Tick(dt);
        // drogi liczone po kilka na klatkę; blisko gracza pierwsze
        for (int i = 0; i < 3 && kolejka.Count > 0; i++) { var o = kolejka.Dequeue(); if (o) o.PoliczDroge(); }
    }

    /// <summary>czy gracz może to teraz zobaczyć (blisko i w kadrze albo tuż obok)</summary>
    public bool Widac(Vector3 p, float zapas = 1.6f)
    {
        if (!kam) return false; float d = (p - kam.transform.position).sqrMagnitude; if (d < 22f * 22f) return true; if (d > 150f * 150f) return false;
        return GeometryUtility.TestPlanesAABB(ostrosl, new Bounds(p + Vector3.up * 1.2f, Vector3.one * 2f * zapas));
    }
    public float OdlKamery(Vector3 p) => kam ? Vector3.Distance(p, kam.transform.position) : 1e6f;

    // ---------------- punkty w miejscach ----------------
    /// <summary>Wolny punkt: każdy ma swoje ulubione, dopiero zajęte przesuwa na następny.</summary>
    public int Punkt(Miejsce m, BraxOsoba o, int ziarno)
    {
        int n = m.punkty.Length; if (n == 0) return -1;
        for (int i = 0; i < n; i++) { int k = (ziarno * 7 + i * (n % 5 == 0 ? 3 : 5)) % n; if (!m.zajPunkt[k] || m.zajPunkt[k] == o) { m.zajPunkt[k] = o; return k; } }
        return ziarno % n;
    }
    public int Siedzenie(Miejsce m, BraxOsoba o, int ziarno, bool lezace)
    {
        int n = m.siedzenia.Length; for (int i = 0; i < n; i++) { int k = (ziarno * 11 + i) % n; if (m.siedzenia[k].lezy == lezace && (!m.zajSiedz[k] || m.zajSiedz[k] == o) && !GraczSiedzi(m.siedzenia[k].p)) { m.zajSiedz[k] = o; return k; } }
        return -1;
    }
    bool GraczSiedzi(Vector3 p) { var g = BraxChampionsGry.Gracz; return g && g.seat && (g.seat.transform.position - p).sqrMagnitude < 1f; }
    public void Zwolnij(BraxOsoba o)
    {
        foreach (var m in miejsca) { for (int i = 0; i < m.zajPunkt.Length; i++) if (m.zajPunkt[i] == o) m.zajPunkt[i] = null; for (int i = 0; i < m.zajSiedz.Length; i++) if (m.zajSiedz[i] == o) m.zajSiedz[i] = null; }
    }
    public static bool NaSiatce(Vector3 p, float r, out Vector3 w) { if (NavMesh.SamplePosition(p, out var h, r, NavMesh.AllAreas)) { w = h.position; return true; } w = p; return false; }
    /// <summary>najbliższa osoba spełniająca warunek</summary>
    public BraxOsoba Najblizsza(Vector3 p, float r, Predicate<BraxOsoba> war)
    {
        BraxOsoba b = null; float bd = r * r; foreach (var o in osoby) if (o && o.Widoczna && (war == null || war(o))) { float d = (o.transform.position - p).sqrMagnitude; if (d < bd) { bd = d; b = o; } }
        return b;
    }
}
#endif
