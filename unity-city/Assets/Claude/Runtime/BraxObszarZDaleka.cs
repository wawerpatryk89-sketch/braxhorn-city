using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Kopia z geometrii sektora jest w scenie głównej od pierwszej klatki.
// Żądanie LoadSceneAsync, sam wpis w spisie scen i pusta scena nie wystarczą,
// by ją ukryć. Używamy aktywnej siatki, nie Renderer.isVisible (zależy od kierunku kamery).
public sealed class BraxObszarZDaleka : MonoBehaviour
{
    public string scena;
    public Renderer[] renderery = new Renderer[0];

    static readonly List<GameObject> korzenie = new List<GameObject>();
    static readonly List<MeshRenderer> siatki = new List<MeshRenderer>();
    int stan = -1;
    Coroutine czekanie;

    void OnEnable()
    {
        SceneManager.sceneLoaded += Wczytano;
        SceneManager.sceneUnloaded += Zwolniono;
        stan = -1;
        if (!string.IsNullOrEmpty(scena)) Sprawdz(SceneManager.GetSceneByName(scena));
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= Wczytano;
        SceneManager.sceneUnloaded -= Zwolniono;
        Anuluj();
    }

    void Anuluj()
    {
        if (czekanie != null) StopCoroutine(czekanie);
        czekanie = null;
    }

    void Wczytano(Scene s, LoadSceneMode m) { if (s.name == scena) Sprawdz(s); }
    void Zwolniono(Scene s)
    {
        if (s.name != scena) return;
        Anuluj();
        Ustaw(false);
    }

    static bool JestGeometria(Scene s)
    {
        if (!s.IsValid() || !s.isLoaded || s.rootCount == 0) return false;
        // Tylko przy zmianie tej jednej sceny. Kończymy na pierwszej aktywnej siatce.
        try
        {
            if (korzenie.Capacity <= s.rootCount) korzenie.Capacity = s.rootCount + 1;
            s.GetRootGameObjects(korzenie);
            foreach (var g in korzenie)
            {
                if (!g || !g.activeInHierarchy) continue;
                g.GetComponentsInChildren(false, siatki);
                foreach (var r in siatki)
                {
                    if (!r || !r.enabled || r.forceRenderingOff || !r.sharedMaterial) continue;
                    if (r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && f.sharedMesh.vertexCount >= 3)
                        return true;
                }
            }
            return false;
        }
        finally { korzenie.Clear(); siatki.Clear(); }
    }

    void Sprawdz(Scene s)
    {
        Anuluj();
        bool gotowe = JestGeometria(s);
        Ustaw(gotowe);
        // sceneLoaded wypada przed Start. Ponawiaj tylko dla sceny, która jeszcze nie ma geometrii.
        if (!gotowe && s.IsValid() && s.isLoaded) czekanie = StartCoroutine(PoAktywacji(s));
    }

    IEnumerator PoAktywacji(Scene s)
    {
        yield return null;
        var odstep = new WaitForSecondsRealtime(.5f);
        while (s.IsValid() && s.isLoaded)
        {
            if (JestGeometria(s)) { Ustaw(true); break; }
            yield return odstep;
        }
        czekanie = null;
    }

    void Ustaw(bool wczytany)
    {
        int nowy = wczytany ? 1 : 0;
        if (nowy == stan) return;
        stan = nowy;
        foreach (var r in renderery) if (r) r.enabled = !wczytany;
    }
}
