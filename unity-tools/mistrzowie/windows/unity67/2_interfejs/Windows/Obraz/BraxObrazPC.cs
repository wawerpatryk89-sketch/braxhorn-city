#if BRAX_WINDOWS
using UnityEngine;

// OBRAZ NA KOMPUTERZE, tryb WYSOKA (F3): cienie w zakamarkach, ostrzejszy detal, dokładniejsze cienie słońca, gęstsza i dalsza trawa, drobne rzeczy
// widoczne z dalszej odległości. Barwy zostają zatwierdzone przez właściciela (31.10: bez tintu i bez bloomu). ŚREDNIA (F2) zostaje taka jak na telefonie — do porównania w tym samym miejscu.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class BraxObrazPC : MonoBehaviour
{
    public static bool Pelny => BraxGrafika.Aktualny == BraxGrafika.Tryb.Wysoka;
    /// <summary>pełna gęstość trawy (m); dalej źdźbła rzedną aż do <see cref="TrawaKoniec"/></summary>
    public static float TrawaGesta(float telefon) => telefon * 1.7f;
    public const float TrawaKoniec = 150f, KrokTrawy = .84f;
    /// <summary>małe przedmioty (ławki, donice, znaki) znikają dopiero 1,8× dalej</summary>
    public static float Dalej => Pelny ? 1.8f : 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { var g = new GameObject("BRAXHORN obraz na komputerze"); DontDestroyOnLoad(g); g.AddComponent<BraxObrazStraznik>(); }

    Camera kam; Material m; DepthTextureMode glebiaByla;
    static readonly int IdAO = Shader.PropertyToID("_AO"), IdKat = Shader.PropertyToID("_Kat"), IdKrok = Shader.PropertyToID("_Krok"), IdPar = Shader.PropertyToID("_Param");

    void OnEnable()
    {
        kam = GetComponent<Camera>(); var s = Resources.Load<Shader>("ObrazPC/Obraz"); if (!s || !s.isSupported) { Debug.LogWarning("BRAX_PC obraz: karta nie obsługuje efektów"); enabled = false; return; }
        if (!m) m = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
        glebiaByla = kam.depthTextureMode; kam.depthTextureMode |= DepthTextureMode.Depth;
    }
    void OnDisable() { if (kam) kam.depthTextureMode = glebiaByla; }
    void OnDestroy() { if (m) Destroy(m); }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (!m || src.width < 64) { Graphics.Blit(src, dst); return; }
        if (!Pelny) { Graphics.Blit(src, dst, m, 3); return; }      // niższe tryby: tylko jasność z ustawień
        int w = src.width, h = src.height; float ty = Mathf.Tan(kam.fieldOfView * .5f * Mathf.Deg2Rad), tx = ty * kam.aspect;
        m.SetVector(IdKat, new Vector4(tx, ty, 1f / w, 1f / h)); m.SetVector(IdPar, new Vector4(.85f, 0f, .72f, .16f));
        var a = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.RGHalf); var b = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.RGHalf); a.filterMode = b.filterMode = FilterMode.Bilinear;
        Graphics.Blit(src, a, m, 0); m.SetVector(IdKrok, new Vector4(2f / w, 0f)); Graphics.Blit(a, b, m, 1); m.SetVector(IdKrok, new Vector4(0f, 2f / h)); Graphics.Blit(b, a, m, 1);
        m.SetTexture(IdAO, a); Graphics.Blit(src, dst, m, 2);
        RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b);
    }
}

// pilnuje, żeby kamera gracza miała efekty w trybie WYSOKA, bohater prawdziwy cień, a słońce cień 8K na karcie z dużą pamięcią
public sealed class BraxObrazStraznik : MonoBehaviour
{
    float nast; bool bylPelny; BraxGymPlayer bohater;
    void Update()
    {
        if (Time.unscaledTime < nast && bylPelny == BraxObrazPC.Pelny) return; nast = Time.unscaledTime + 1f; bylPelny = BraxObrazPC.Pelny;
        // główna postać rzuca prawdziwy cień od pierwszej chwili (na telefonie miała na początku tylko plamkę pod stopami)
        var g = BraxChampionsGry.Gracz; if (g && g != bohater) { bohater = g; foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
        var k = Camera.main; if (!k || k.targetTexture) return;
        bool trzeba = bylPelny || BraxUstawieniaPC.JasnoscZmieniona;
        var o = k.GetComponent<BraxObrazPC>(); if (!o && trzeba) o = k.gameObject.AddComponent<BraxObrazPC>(); if (o && o.enabled != trzeba) o.enabled = trzeba;
        var s = RenderSettings.sun; if (s) { int r = bylPelny && SystemInfo.graphicsMemorySize >= 7500 ? 8192 : -1; if (s.shadowCustomResolution != r) s.shadowCustomResolution = r; }
    }
}
#endif
