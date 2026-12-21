using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Uproszczona bryła zostaje w scenie głównej. Pełny budynek przejmuje widok
// w chwili wczytania, oddzielne wnętrze po aktywacji siatki, a sala po sygnale strefy.
// Przy wyładowaniu od razu widać ponownie uproszczony model.
public sealed class BraxChampionsObszarZDaleka : MonoBehaviour
{
    public string scena;
    public Renderer[] renderery = new Renderer[0];

    public bool osobneWnetrze;
    // Sala może być ukryta także po załadowaniu zewnętrznej sceny (np. trybuny A1).
    public string strefa;
    bool rysowana;
    static readonly Dictionary<string, BraxChampionsObszarZDaleka> skany =
        new Dictionary<string, BraxChampionsObszarZDaleka>();
    public static void Strefa(string id, bool pelna)
    {
        if (!skany.TryGetValue(id, out var skan) || !skan) return;
        skan.rysowana = pelna;
        skan.Synchronizuj();
    }

    float nast; int stan = -1;

    void OnEnable()
    {
        if (!string.IsNullOrEmpty(strefa)) skany[strefa] = this;
        SceneManager.sceneLoaded += Wczytano; SceneManager.sceneUnloaded += Zwolniono;
        Synchronizuj();
    }
    void OnDisable()
    {
        ZapomnijWnetrze();
        SceneManager.sceneLoaded -= Wczytano; SceneManager.sceneUnloaded -= Zwolniono;
        if (!string.IsNullOrEmpty(strefa) && skany.TryGetValue(strefa, out var obecny) && obecny == this) skany.Remove(strefa);
    }
    void Wczytano(Scene s, LoadSceneMode m) { if (s.name == scena) Synchronizuj(); }
    void Zwolniono(Scene s)
    {
        if (s.name != scena) return;
        rysowana = false;
        ZapomnijWnetrze();
        Synchronizuj();
    }

    // sceneLoaded może wyprzedzić Start. Sprawdzamy wyłącznie wnętrze z własnej sceny.
    // Nie używamy isVisible, bo zależy od ustawienia kamery i poprzedniej klatki.
    List<MeshRenderer> siatki;
    MeshRenderer czynna;
    static readonly List<GameObject> korzenie = new List<GameObject>();
    static readonly List<MeshRenderer> bufor = new List<MeshRenderer>();

    void ZapomnijWnetrze()
    {
        czynna = null;
        siatki?.Clear();
    }

    void ZbierzWnetrze(Scene s)
    {
        siatki ??= new List<MeshRenderer>();
        s.GetRootGameObjects(korzenie);
        foreach (var g in korzenie)
        {
            g.GetComponentsInChildren(true, bufor);
            siatki.AddRange(bufor);
        }
        bufor.Clear();
        korzenie.Clear();
    }

    static bool Gotowa(MeshRenderer r)
    {
        return r && r.enabled && !r.forceRenderingOff && r.gameObject.activeInHierarchy &&
            r.sharedMaterial && r.TryGetComponent<MeshFilter>(out var f) &&
            f.sharedMesh && f.sharedMesh.vertexCount >= 3;
    }

    void LateUpdate()
    {
        if (siatki != null && siatki.Count > 0) SprawdzSiatki();
    }

    void SprawdzSiatki()
    {
        if (Gotowa(czynna)) return;
        // Pierwsza czynna siatka wystarcza. Nie przeszukujemy hierarchii co klatkę.
        czynna = null;
        foreach (var r in siatki)
            if (Gotowa(r)) { czynna = r; break; }
        PokazPelne(czynna ? 1 : 0);
    }

    void Update()
    {
        if (Time.unscaledTime < nast) return;
        nast = Time.unscaledTime + .5f;
        Synchronizuj();
    }

    void Synchronizuj()
    {
        if (string.IsNullOrEmpty(scena)) return;
        var s = SceneManager.GetSceneByName(scena);
        int nowy = s.IsValid() && s.isLoaded ? 1 : 0;
        if (osobneWnetrze)
        {
            if (nowy == 0) ZapomnijWnetrze();
            else
            {
                if (siatki == null || siatki.Count == 0) ZbierzWnetrze(s);
                if (siatki.Count > 0) { SprawdzSiatki(); return; }
                nowy = 0;
            }
        }
        if (!string.IsNullOrEmpty(strefa) && !rysowana) nowy = 0;
        PokazPelne(nowy);
    }

    void PokazPelne(int nowy)
    {
        if (nowy == stan) return;
        stan = nowy;
        foreach (var r in renderery) if (r) r.enabled = nowy == 0;
    }
}
