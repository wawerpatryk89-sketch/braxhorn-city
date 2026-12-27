#if BRAX_WINDOWS
using UnityEngine;
using UnityEngine.SceneManagement;

// WYSPA W GRZE: trawa i krzaki wiedzą, gdzie stoi gracz, i uginają się pod nim; mocne słońce i błękitne niebo jak na zdjęciach kolegi (właściciel 26.12, 20:19: „z taką grafiką, oświetleniem”).
[DefaultExecutionOrder(210)]
public sealed class BraxWyspaGra : MonoBehaviour
{
    static readonly int Id = Shader.PropertyToID("_BraxGraczWyspa"), IdW = Shader.PropertyToID("_BraxWyspa"); bool wyspa; float nast; /// <summary>gracz jest na wyspie zwierząt</summary>
    public static bool NaWyspie { get; private set; } Vector3 gdzie; bool byl;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Start0() { var g = new GameObject("BRAXHORN wyspa"); DontDestroyOnLoad(g); g.AddComponent<BraxWyspaGra>(); }
    static readonly System.Collections.Generic.List<Bounds> jeziora = new System.Collections.Generic.List<Bounds>();
    /// <summary>poziom wody nad tym miejscem: morze dookoła wyspy albo jezioro, w którego obrysie leży punkt</summary>
    public static bool Woda(Vector3 p, out float tafla) { tafla = float.NegativeInfinity; if (!NaWyspie) return false; tafla = -2.59f; if (BraxWyspaJeziora.Jest) { if (BraxWyspaJeziora.Tafla(p, out float je) && je > tafla) tafla = je; return true; } foreach (var b in jeziora) if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && b.center.y > tafla && p.y > b.center.y - 14f && p.y < b.center.y + 2f) tafla = b.center.y; return true; }
    static void Jeziora() { jeziora.Clear(); foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { var m = r.sharedMaterial; if (m && m.shader.name == "Braxhorn/WyspaWoda" && m.GetFloat("_Typ") < .5f) jeziora.Add(r.bounds); } }
    // na wyspie jest się wtedy, gdy gra jej scena, a miasta nie ma (rejs podmienia sceny) albo gdy gracz stoi na jej ziemi
    // liście zasłaniają się wiele razy: najpierw sama głębia, potem barwa tylko tego, co widać. W mieście wyłączone, bo część rzeczy nie ma tam własnej głębi
    public static void Glebia(bool t) { try { if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset a && a.GetRenderer(0) is UnityEngine.Rendering.Universal.UniversalRenderer r) r.depthPrimingMode = t ? UnityEngine.Rendering.Universal.DepthPrimingMode.Forced : UnityEngine.Rendering.Universal.DepthPrimingMode.Disabled; } catch (System.Exception e) { Debug.LogWarning("BRAX_WYSPA głębia: " + e.Message); } }
    void Swiatlo() { if (Time.unscaledTime < nast) return; nast = Time.unscaledTime + 1f; var s = SceneManager.GetSceneByName("Wyspa_Zwierzat"); var g = BraxChampionsGry.Gracz; bool t = s.isLoaded && (SceneManager.GetSceneByName("Wyspa_Gra").isLoaded || g && g.transform.position.z < -4000f); if (t == wyspa) return; NaWyspie = wyspa = t; if (t) Jeziora(); BraxSwiatloURP.MocSlonca = t ? 1.75f : 1f; BraxSwiatloURP.MocNieba = t ? 1.12f : 1f; Glebia(t); Shader.SetGlobalVector(IdW, new Vector4(t ? 1f : 0f, 0f, 0f, 0f)); }
    void LateUpdate()
    {
        Swiatlo();
        var g = BraxChampionsGry.Gracz; if (!g) { if (byl) Shader.SetGlobalVector(Id, Vector4.zero); byl = false; return; } var p = g.transform.position; if (!byl) gdzie = p; byl = true; gdzie = Vector3.Lerp(gdzie, p, 1f - Mathf.Exp(-Time.deltaTime * 9f)); Shader.SetGlobalVector(Id, new Vector4(gdzie.x, gdzie.y, gdzie.z, 1f));
    }
    void OnDestroy() { Shader.SetGlobalVector(Id, Vector4.zero); Shader.SetGlobalVector(IdW, Vector4.zero); BraxSwiatloURP.MocSlonca = BraxSwiatloURP.MocNieba = 1f; }
}
#endif
