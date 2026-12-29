#if BRAX_WINDOWS
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// PRACA, KTÓRA NIC NIE DAJE NA OBRAZIE (29.12.2026, właściciel: „klatek ma być 50”). Po wczytaniu każdej sceny:
// – stare okna Unity (OnGUI): żadne z naszych nie używa GUILayout, a Unity i tak liczyło ich układ drugi raz na klatkę;
// – modele z plików wykonawców mają składnik Animation bez ani jednego ruchu (ponad 5 tysięcy sztuk), a Unity przegląda je co klatkę;
// – po przycięciu fizyka nadrabia najwyżej trzy kroki, a nie szesnaście (jedno przycięcie robiło następne).
public static class BraxOszczednoscMM
{
    static readonly Dictionary<System.Type, bool> maOkno = new Dictionary<System.Type, bool>(); static readonly List<MonoBehaviour> skrypty = new List<MonoBehaviour>(); static readonly List<Animation> ruchy = new List<Animation>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Start() { SceneManager.sceneLoaded -= Scena; SceneManager.sceneLoaded += Scena; Time.maximumDeltaTime = .066f; Physics.reuseCollisionCallbacks = true; }
    // naklejki (pęknięcia, znaki na jezdni) nie są w mieście używane, a ich przygotowanie szło co klatkę; włączają się same, gdy jakaś się pojawi
    static void Naklejki()
    {
        if (!(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset u)) return; bool sa = Object.FindObjectsByType<UnityEngine.Rendering.Universal.DecalProjector>(FindObjectsInactive.Include).Length > 0;
        foreach (var d in u.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f && f.GetType().Name == "DecalRendererFeature" && f.isActive != sa) { f.SetActive(sa); Debug.Log("BRAX_OSZCZEDNOSC naklejki " + (sa ? "włączone" : "wyłączone, bo żadnej nie ma")); }
    }
    static void Scena(Scene s, LoadSceneMode m)
    {
        Naklejki();
        int okien = 0, pustych = 0; foreach (var g in s.GetRootGameObjects())
        {
            g.GetComponentsInChildren(true, skrypty); foreach (var x in skrypty) { if (!x) continue; var t = x.GetType(); if (!maOkno.TryGetValue(t, out bool jest)) maOkno[t] = jest = t.GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null; if (jest && x.useGUILayout) { x.useGUILayout = false; okien++; } }
            g.GetComponentsInChildren(true, ruchy); foreach (var a in ruchy) if (a.enabled && a.GetClipCount() == 0 && !a.GetComponentInParent<MonoBehaviour>(true) && !a.GetComponentInChildren<SkinnedMeshRenderer>(true)) { /* postaciom ruchy dokładają skrypty w czasie gry, tych nie ruszam */ a.enabled = false; pustych++; }
        }
        skrypty.Clear(); ruchy.Clear(); if (okien + pustych > 0) Debug.Log("BRAX_OSZCZEDNOSC " + s.name + ": okien bez układu " + okien + ", pustych animacji wyłączonych " + pustych);
    }
}
#endif
