#if BRAX_WINDOWS
using UnityEngine;
using UnityEngine.SceneManagement;

// WYSPA W GRZE: trawa i krzaki wiedzą, gdzie stoi gracz, i uginają się pod nim.
[DefaultExecutionOrder(210)]
public sealed class BraxWyspaGra : MonoBehaviour
{
    static readonly int Id = Shader.PropertyToID("_BraxGraczWyspa"); Vector3 gdzie; bool byl;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Start0() { var g = new GameObject("BRAXHORN wyspa"); DontDestroyOnLoad(g); g.AddComponent<BraxWyspaGra>(); }
    void LateUpdate()
    {
        var g = BraxChampionsGry.Gracz; if (!g) { if (byl) Shader.SetGlobalVector(Id, Vector4.zero); byl = false; return; } var p = g.transform.position; if (!byl) gdzie = p; byl = true; gdzie = Vector3.Lerp(gdzie, p, 1f - Mathf.Exp(-Time.deltaTime * 9f)); Shader.SetGlobalVector(Id, new Vector4(gdzie.x, gdzie.y, gdzie.z, 1f));
    }
    void OnDestroy() => Shader.SetGlobalVector(Id, Vector4.zero);
}
#endif
