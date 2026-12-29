// MATERIAŁY ZE STAREGO SYSTEMU, KTÓRYCH NIE OBJĘŁA ZAMIANA: powstają z plików wykonawców (Akademia MMA, radiowóz P4) albo dopiero w grze.
// W URP byłyby różowe. Po wczytaniu każdej sceny i dwa razy później zamieniam je na URP Lit z tymi samymi obrazami, kolorem i połyskiem.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class BraxMaterialyURP
{
    static readonly HashSet<Material> sprawdzone = new HashSet<Material>(); static readonly List<Material> lista = new List<Material>(); static readonly List<Renderer> siatki = new List<Renderer>(); static Shader lit; static readonly Queue<(float kiedy, Scene s, bool cale)> powtorki = new Queue<(float, Scene, bool)>(); static readonly List<Renderer> bufor = new List<Renderer>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Start()
    {
        sprawdzone.Clear(); powtorki.Clear(); lisci = 0; SceneManager.sceneLoaded -= Scena; RenderPipelineManager.beginContextRendering -= Klatka; if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)) return;
        lit = Shader.Find("Universal Render Pipeline/Lit"); SceneManager.sceneLoaded += Scena; RenderPipelineManager.beginContextRendering += Klatka;
    }
    static void Scena(Scene s, LoadSceneMode m)
    {
        int n = 0; foreach (var g in s.GetRootGameObjects()) { g.GetComponentsInChildren(true, siatki); n += Napraw(siatki); } if (n > 0) Debug.Log("BRAX_MATERIALY " + s.name + ": zamienionych na URP " + n);
        float t = Time.realtimeSinceStartup; bool cale = s.name == "Mistrzowie_Explore" || m == LoadSceneMode.Single; powtorki.Enqueue((t + 4f, s, cale)); if (cale) powtorki.Enqueue((t + 20f, s, true));      // 29.12.2026: całe miasto przeglądane tylko raz, po jego wczytaniu, a dzielnica tylko u siebie
    }
    static void Klatka(ScriptableRenderContext k, List<Camera> c)
    {
        if (powtorki.Count == 0 || Time.realtimeSinceStartup < powtorki.Peek().kiedy) return; var pw = powtorki.Dequeue(); siatki.Clear(); if (pw.cale) siatki.AddRange(Object.FindObjectsByType<Renderer>()); else if (pw.s.isLoaded) foreach (var g in pw.s.GetRootGameObjects()) { g.GetComponentsInChildren(true, bufor); siatki.AddRange(bufor); } int n = Napraw(siatki); if (n > 0) Debug.Log("BRAX_MATERIALY powstałe w grze: zamienionych na URP " + n);
    }
    static readonly string[] Liscie = { "palm", "leaf", "leaves", "lisc", "liść", "liśc", "frond", "foliage", "bamboo", "bambus", "krzew", "krzak", "banana", "strelic", "drzew", "tree", "branch", "gałąz", "galaz", "monstera", "hibis", "bougain" }; static readonly int IdLisc = Shader.PropertyToID("_BraxLisc");
    static int Napraw(List<Renderer> rs)
    {
        int n = 0; foreach (var r in rs)
        {
            r.GetSharedMaterials(lista); bool zwykly = false; foreach (var m in lista)
            {
                if (!m || !m.shader) continue; string sh = m.shader.name; if (sh.StartsWith("Universal") || sh.StartsWith("Shader Graphs") || sh.StartsWith("Standard")) zwykly = true; if (!sprawdzone.Add(m)) continue;
                if (sh.StartsWith("Standard")) { Zamien(m); n++; }
                else if (m.HasProperty(IdLisc) && m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > .5f) { string nz = m.name.ToLowerInvariant(); foreach (var l in Liscie) if (nz.Contains(l)) { m.SetFloat(IdLisc, 1f); lisci++; break; } }
            }
            if (zwykly) r.renderingLayerMask |= BraxLampyURP.Ludzie;
        }
        return n;
    }
    static int lisci; /// <summary>ile materiałów miasta rusza się na wietrze</summary>
    public static int Lisci => lisci;

    static float F(Material m, string n, float d) => m.HasProperty(n) ? m.GetFloat(n) : d; static Texture T(Material m, string n) => m.HasProperty(n) ? m.GetTexture(n) : null;
    static void Slowo(Material m, string s, bool tak) { if (tak) m.EnableKeyword(s); else m.DisableKeyword(s); }
    static void Zamien(Material m)
    {
        if (!lit) return; var kolor = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white; var obraz = T(m, "_MainTex"); Vector2 sk = m.HasProperty("_MainTex") ? m.GetTextureScale("_MainTex") : Vector2.one, pr = m.HasProperty("_MainTex") ? m.GetTextureOffset("_MainTex") : Vector2.zero;
        var met = T(m, "_MetallicGlossMap"); float gl = met ? F(m, "_GlossMapScale", 1f) : F(m, "_Glossiness", .5f), metal = F(m, "_Metallic", 0f), sila = F(m, "_BumpScale", 1f), odc = F(m, "_Cutoff", .5f); var norm = T(m, "_BumpMap"); var zac = T(m, "_OcclusionMap"); float zacS = F(m, "_OcclusionStrength", 1f);
        var em = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black; var emT = T(m, "_EmissionMap"); bool swieci = m.IsKeywordEnabled("_EMISSION") && em.maxColorComponent > 0f; int tryb = (int)F(m, "_Mode", 0f), kolejka = m.renderQueue;
        m.shader = lit; m.SetColor("_BaseColor", kolor); m.SetTexture("_BaseMap", obraz); m.SetTextureScale("_BaseMap", sk); m.SetTextureOffset("_BaseMap", pr); m.SetFloat("_Smoothness", gl); m.SetFloat("_Metallic", metal); m.SetTexture("_MetallicGlossMap", met); Slowo(m, "_METALLICSPECGLOSSMAP", met);
        m.SetTexture("_BumpMap", norm); m.SetFloat("_BumpScale", sila); Slowo(m, "_NORMALMAP", norm); m.SetTexture("_OcclusionMap", zac); m.SetFloat("_OcclusionStrength", zacS); Slowo(m, "_OCCLUSIONMAP", zac); m.SetColor("_EmissionColor", swieci ? em : Color.black); m.SetTexture("_EmissionMap", emT); Slowo(m, "_EMISSION", swieci);
        bool przezr = tryb >= 2; m.SetFloat("_Surface", przezr ? 1f : 0f); m.SetFloat("_AlphaClip", tryb == 1 ? 1f : 0f); m.SetFloat("_Cutoff", odc); Slowo(m, "_ALPHATEST_ON", tryb == 1); Slowo(m, "_SURFACE_TYPE_TRANSPARENT", przezr); Slowo(m, "_ALPHAPREMULTIPLY_ON", tryb == 3);
        m.SetFloat("_SrcBlend", tryb == 3 ? (float)BlendMode.One : tryb == 2 ? (float)BlendMode.SrcAlpha : (float)BlendMode.One); m.SetFloat("_DstBlend", przezr ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero); m.SetFloat("_ZWrite", przezr ? 0f : 1f);
        m.SetOverrideTag("RenderType", przezr ? "Transparent" : tryb == 1 ? "TransparentCutout" : "Opaque"); m.renderQueue = przezr ? Mathf.Max(kolejka, 3000) : tryb == 1 ? 2450 : -1; m.SetShaderPassEnabled("ShadowCaster", !przezr);
    }
}
