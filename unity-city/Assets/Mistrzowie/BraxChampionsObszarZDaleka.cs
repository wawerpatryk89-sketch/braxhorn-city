using UnityEngine;
using UnityEngine.SceneManagement;

// AN AREA SEEN FROM FAR (as the city R1's BraxObszarZDaleka): the simplified copy of a building that stays in the main
// scene. It is drawn while the building's own scene is not loaded and hidden in the very frame that scene is in
// (sceneLoaded), so the two never overlap and the building never vanishes; when the scene is let go the copy is back.
// A spare check runs every half second.
public sealed class BraxChampionsObszarZDaleka : MonoBehaviour
{
    public string scena;
    public Renderer[] renderery = new Renderer[0];

    // Sala może być ukryta także po załadowaniu zewnętrznej sceny (np. trybuny A1).
    public string strefa;
    bool rysowana;
    static readonly System.Collections.Generic.Dictionary<string, BraxChampionsObszarZDaleka> skany =
        new System.Collections.Generic.Dictionary<string, BraxChampionsObszarZDaleka>();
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
        SceneManager.sceneLoaded -= Wczytano; SceneManager.sceneUnloaded -= Zwolniono;
        if (!string.IsNullOrEmpty(strefa) && skany.TryGetValue(strefa, out var obecny) && obecny == this) skany.Remove(strefa);
    }
    void Wczytano(Scene s, LoadSceneMode m) { if (s.name == scena) Synchronizuj(); }
    void Zwolniono(Scene s) { if (s.name == scena) { rysowana = false; Synchronizuj(); } }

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
        if (!string.IsNullOrEmpty(strefa) && !rysowana) nowy = 0;
        if (nowy == stan) return;
        stan = nowy;
        foreach (var r in renderery) if (r) r.enabled = nowy == 0;
    }
}
