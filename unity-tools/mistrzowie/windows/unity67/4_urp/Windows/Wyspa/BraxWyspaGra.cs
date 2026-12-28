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
    static int cienByl;      // mapa cieni w dżungli: liście z dziurami wypełniają ją wiele razy, 4096 kosztowało 17 ms na klatkę, 2048 ok. 6 ms przy tej samej ostrości z bliska
    /// <summary>rozmiar mapy cieni na wyspie; pierwsza kaskada sięga 20 m, druga 52 m, więc granice są dalej przed graczem</summary>
    public static int Cienie = 4096; static Vector3 kask0;
    public static void Glebia(bool t) { try { if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset a) { if (a.GetRenderer(0) is UnityEngine.Rendering.Universal.UniversalRenderer r) r.depthPrimingMode = t ? UnityEngine.Rendering.Universal.DepthPrimingMode.Forced : UnityEngine.Rendering.Universal.DepthPrimingMode.Disabled; if (t && cienByl == 0) { cienByl = a.mainLightShadowmapResolution; a.mainLightShadowmapResolution = Mathf.Min(cienByl, Cienie); var f = typeof(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset).GetField("m_Cascade4Split", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); if (f != null) { kask0 = (Vector3)f.GetValue(a); f.SetValue(a, new Vector3(.075f, .20f, .46f)); } } else if (!t && cienByl > 0) { a.mainLightShadowmapResolution = cienByl; cienByl = 0; if (kask0 != Vector3.zero) typeof(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset).GetField("m_Cascade4Split", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(a, kask0); } } } catch (System.Exception e) { Debug.LogWarning("BRAX_WYSPA głębia: " + e.Message); } }
    void Swiatlo() { if (Time.unscaledTime < nast) return; nast = Time.unscaledTime + 1f; var s = SceneManager.GetSceneByName("Wyspa_Zwierzat"); var g = BraxChampionsGry.Gracz; bool t = s.isLoaded && (SceneManager.GetSceneByName("Wyspa_Gra").isLoaded || g && g.transform.position.z < -4000f); if (t == wyspa) return; NaWyspie = wyspa = t; if (t) { Jeziora(); int kal = Shader.PropertyToID("_BraxKaluze"); foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (m && m.name.StartsWith("bud_droga")) m.SetFloat(kal, 1f); /* kałuże tylko na materiałach drogi (MiastoPBR.hlsl) */ } BraxSwiatloURP.MocSlonca = t ? 1.75f : 1f; BraxSwiatloURP.MocNieba = t ? 1.75f : 1f; Glebia(t); Shader.SetGlobalVector(IdW, new Vector4(t ? 1f : 0f, 0f, 0f, 0f)); }
    void LateUpdate()
    {
        Swiatlo();
        Plywanie(); var g = BraxChampionsGry.Gracz; if (!g) { if (byl) Shader.SetGlobalVector(Id, Vector4.zero); byl = false; return; } if (NaWyspie && g.body && g.body.slopeLimit < 57f) { g.body.slopeLimit = 58f; g.body.stepOffset = Mathf.Max(g.body.stepOffset, .42f); }      /* górskie schody mają do 48 stopni, a gracz stawał na 45 (28.12.2026) */ var p = g.transform.position; if (!byl) gdzie = p; byl = true; gdzie = Vector3.Lerp(gdzie, p, 1f - Mathf.Exp(-Time.deltaTime * 9f)); Shader.SetGlobalVector(Id, new Vector4(gdzie.x, gdzie.y, gdzie.z, 1f));
    }
    // JEZIORA WYSPY: gdy woda sięga piersi, Brax płynie zamiast chodzić po dnie (28.12.2026: pod wielkim wodospadem zsunął się do niecki i szedł po dnie)
    const int Strefa = 770077; bool plynie;
    void Plywanie()
    {
        var g = BraxChampionsGry.Gracz; if (!g) { plynie = false; return; } if (!NaWyspie || g.vessel || g.seat || g.championsCar || g.Martwy) { if (plynie) g.ExitSwimmingZone(Strefa); plynie = false; return; }
        var p = g.transform.position; bool w = BraxWyspaJeziora.Tafla(p, out float ta); if (!w && p.y < -2.59f) { w = true; ta = -2.59f; /* morze: poza strefą przy przystani Brax szedł po dnie pod wodą (film 28.12.2026, 22:49) */ } float gl = 0f; if (w) gl = Physics.Raycast(new Vector3(p.x, ta + .1f, p.z), Vector3.down, out var h, 16f, ~((1 << 2) | (1 << 8)), QueryTriggerInteraction.Ignore) ? h.distance - .1f : 16f;
        if (!plynie && w && !g.Swimming && ta - p.y > 1.18f && gl > 1.30f) plynie = true; else if (plynie && (!w || gl < 1.12f)) { g.ExitSwimmingZone(Strefa); plynie = false; } if (plynie) { BraxChampionsPodWoda.PlywaDo = Time.time + .3f; g.EnterSwimmingZone(Strefa, ta - Mathf.Max(0f, BraxChampionsPodWoda.Glebokosc)); }
    }
    void OnDestroy() { if (wyspa) Glebia(false); Shader.SetGlobalVector(Id, Vector4.zero); Shader.SetGlobalVector(IdW, Vector4.zero); BraxSwiatloURP.MocSlonca = BraxSwiatloURP.MocNieba = 1f; }
}
#endif
