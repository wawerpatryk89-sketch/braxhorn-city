#if BRAX_WINDOWS
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Nowe dzielnice miasta jako osobne sceny (właściciel 29.12.2026, 17:26: „najpierw te budynki do miasta”). Wczytują się razem z miastem i zostają, bo wieże widać z każdego miejsca; wnętrza i meble znikają same z daleka.</summary>
public static class BraxDzielniceMM
{
    const string Miasto = "Mistrzowie_Explore"; static readonly string[] Dzielnice = { "Assets/R1/R1_Wieze.unity" };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Start() { SceneManager.sceneLoaded -= Po; SceneManager.sceneLoaded += Po; }
    static void Po(Scene s, LoadSceneMode m)
    {
        if (s.name != Miasto) return;
#if UNITY_EDITOR
        if (System.IO.File.Exists("../pilot/bez_dzielnic.txt") && System.IO.File.ReadAllText("../pilot/bez_dzielnic.txt").Trim() == "1") { Debug.Log("BRAX_DZIELNICE wyłączone do pomiaru"); return; }
#endif
        foreach (var d in Dzielnice)
        {
            string n = System.IO.Path.GetFileNameWithoutExtension(d); if (SceneManager.GetSceneByName(n).isLoaded) continue; float t = Time.realtimeSinceStartup;
#if UNITY_EDITOR
            if (!System.IO.File.Exists(d)) { Debug.LogWarning("BRAX_DZIELNICE nie ma " + d); continue; } var o = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(d, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            if (!Application.CanStreamedLevelBeLoaded(n)) { Debug.LogWarning("BRAX_DZIELNICE nie ma w grze sceny " + n); continue; } var o = SceneManager.LoadSceneAsync(n, LoadSceneMode.Additive);
#endif
            if (o != null) o.completed += _ => Debug.Log("BRAX_DZIELNICE " + n + " wczytana w " + (Time.realtimeSinceStartup - t).ToString("F1") + " s");
        }
    }
}
#endif
