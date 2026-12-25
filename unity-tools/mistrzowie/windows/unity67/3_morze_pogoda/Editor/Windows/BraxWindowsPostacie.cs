#if BRAX_WINDOWS
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// POSTACIE: poprawki na gotowej scenie, bez ponownego montażu mieszkańców.
public static class BraxWindowsPostacie
{
    [MenuItem("MIASTO MISTRZÓW/Napraw postacie (tekstury głowy i ciała)", priority = 42)]
    public static void Napraw()
    {
        int n = 0; foreach (var c in Object.FindObjectsByType<BraxCialo>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!BraxWindowsZycie.OdwrotneMat.Contains(c.model)) continue; foreach (var s in c.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = s.sharedMaterials; int b = System.Array.FindIndex(m, x => x && x.name.Contains("_body")), h = System.Array.FindIndex(m, x => x && x.name.Contains("_head")); if (b < 0 || h < 0 || PlayerPrefsKlucz(s)) continue; (m[b], m[h]) = (m[h], m[b]); Undo.RecordObject(s, "materiały"); s.sharedMaterials = m; s.gameObject.name = s.gameObject.name + " ·ok"; EditorUtility.SetDirty(s); EditorSceneManager.MarkSceneDirty(s.gameObject.scene); n++;
            }
        }
        Debug.Log("BRAX_POSTACIE poprawione siatki: " + n);
    }
    static bool PlayerPrefsKlucz(Component s) => s.gameObject.name.EndsWith("·ok");      // drugie uruchomienie nie zamienia z powrotem
}
#endif
