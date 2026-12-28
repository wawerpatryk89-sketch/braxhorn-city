#if BRAX_WINDOWS
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// OKO PRZYZWYCZAJA SIĘ DO ŚWIATŁA (28.12.2026: w cieniu dżungli, w jaskini i pod dachem Brax był czarną plamą). Po wejściu w cień obraz w ok. sekundę jaśnieje, po wyjściu na słońce wraca, jak w kamerze i w oku.
public sealed class BraxOkoMM : MonoBehaviour
{
    public static BraxOkoMM Jest { get; private set; } public static bool Wlaczone = true; public static float Srodek = -2.1f, Sila = .70f, Gora = 2.1f, Dol = -.35f, Baza = -.20f, Mgielka = .0085f; float mg; static readonly int MglaLasu = Shader.PropertyToID("_BraxMglaLasu"); public GraphicsBuffer Bufor { get; private set; } public ComputeShader Cs { get; private set; } public float Jasnosc { get; private set; } = -2.1f; public float Ev { get; private set; }
    Volume v; ColorAdjustments k; bool czeka; bool maPomiar;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Zacznij() { var g = new GameObject("BRAXHORN oko"); DontDestroyOnLoad(g); g.AddComponent<BraxOkoMM>(); }
    void OnEnable()
    {
        Jest = this; Cs = Resources.Load<ComputeShader>("URP/Oko"); if (!Cs || !SystemInfo.supportsComputeShaders) { enabled = false; return; } Bufor = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 2, 4); Bufor.SetData(new[] { -2.1f, 0f }); v = gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 60f; v.weight = 1f; var p = ScriptableObject.CreateInstance<VolumeProfile>(); p.hideFlags = HideFlags.HideAndDontSave; k = p.Add<ColorAdjustments>(false); k.postExposure.Override(.6f); v.profile = p;
    }
    /// <summary>tylko tam, gdzie świat jest nowy: wyspa oraz Rynek z Bartodziejami; reszta miasta ma swoje ustawienie</summary>
    public static bool Tutaj => Wlaczone && (BraxWyspaGra.NaWyspie || Dzielnica); static bool Dzielnica; float nast;
    void Update()
    {
        if (Time.unscaledTime > nast) { nast = Time.unscaledTime + 1f; Dzielnica = UnityEngine.SceneManagement.SceneManager.GetSceneByName("R1_Osiedle").isLoaded; } bool t = Tutaj; if (v.enabled != t) v.enabled = t; if (!t || !BraxWyspaGra.NaWyspie) { if (mg != 0f) { mg = 0f; Shader.SetGlobalVector(MglaLasu, Vector4.zero); } } if (!t) return;
        if (BraxWyspaGra.NaWyspie) { mg = Mathf.MoveTowards(mg, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.28f, .85f, BraxNaturaMM.LasTu)) * Mgielka + .00001f, Time.unscaledDeltaTime * .0022f); var kl = RenderSettings.fogColor.linear; Shader.SetGlobalVector(MglaLasu, new Vector4(kl.r * .40f, kl.g * .50f, kl.b * .40f, mg)); }
        if (!czeka) { czeka = true; AsyncGPUReadback.Request(Bufor, r => { czeka = false; if (r.hasError || !this) return; var d = r.GetData<float>(); if (d.Length > 1 && d[1] > 1f && !float.IsNaN(d[0])) { float n = Mathf.Clamp(d[0], -12f, 2f); if (!maPomiar) { maPomiar = true; Jasnosc = n; Ev = Cel(); } else Jasnosc = n; } }); }
        float c = Cel(), tempo = c > Ev ? .9f : 1.9f; Ev = Mathf.MoveTowards(Ev, c, Time.unscaledDeltaTime * tempo * Mathf.Clamp(Mathf.Abs(c - Ev) * 2.2f, .15f, 1.4f)); k.postExposure.value = (BraxWyspaGra.NaWyspie ? Baza : .55f) + Ev;
    }
    static float Dzien => Mathf.Clamp01(Natura.Godzina < 12f ? (Natura.Godzina - 5.2f) / 1.6f : (20.6f - Natura.Godzina) / 1.6f);
    float Cel() => Mathf.Clamp((Srodek - Jasnosc) * Sila, Dol, Mathf.Lerp(.30f, Gora, Dzien));
    void OnDisable() { if (Jest == this) Jest = null; Bufor?.Release(); Bufor = null; }
}
#endif
