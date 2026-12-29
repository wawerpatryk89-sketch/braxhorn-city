#if BRAX_WINDOWS
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// OKO PRZYZWYCZAJA SIĘ DO ŚWIATŁA (28.12.2026: w cieniu dżungli, w jaskini i pod dachem Brax był czarną plamą). Po wejściu w cień obraz w ok. sekundę jaśnieje, po wyjściu na słońce wraca, jak w kamerze i w oku.
public sealed class BraxOkoMM : MonoBehaviour
{
    public static BraxOkoMM Jest { get; private set; } public static bool Wlaczone = true; public static float Srodek = -2.1f, Sila = .68f, Gora = 2.7f /* pod gęstym lasem 1.15 dawało prawie czarny kadr: średnia 30 przy 72–80 na zdjęciach dżungli właściciela (29.12, 14:19) */, Dol = -.45f, Baza = -.25f, Jasne = .72f, Mgielka = .0085f; float mg; static readonly int MglaLasu = Shader.PropertyToID("_BraxMglaLasu"); public GraphicsBuffer Bufor { get; private set; } public ComputeShader Cs { get; private set; } public float Jasnosc { get; private set; } = -2.1f; /* najjasniejsze miejsca kadru bez nieba (logarytm): z nich liczy sie granica, zeby sloneczne plamy w lesie nie bialy (wlasciciel 29.12.2026, 01:31: „za jaskrawy, tam gdzie slonce”) */ public float Swiatla { get; private set; } = -1f; public float Ev { get; private set; }
    Volume v; ColorAdjustments k; bool czeka; bool maPomiar;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Zacznij() { var g = new GameObject("BRAXHORN oko"); DontDestroyOnLoad(g); g.AddComponent<BraxOkoMM>(); }
    void OnEnable()
    {
        Jest = this; Cs = Resources.Load<ComputeShader>("URP/Oko"); if (!Cs || !SystemInfo.supportsComputeShaders) { enabled = false; return; } Bufor = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 3, 4); Bufor.SetData(new[] { -2.1f, 0f, -1f }); v = gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 60f; v.weight = 1f; var p = ScriptableObject.CreateInstance<VolumeProfile>(); p.hideFlags = HideFlags.HideAndDontSave; k = p.Add<ColorAdjustments>(false); k.postExposure.Override(.6f); v.profile = p;
    }
    /// <summary>tylko tam, gdzie świat jest nowy: wyspa oraz Rynek z Bartodziejami; reszta miasta ma swoje ustawienie</summary>
    public static bool Tutaj => Wlaczone && (BraxWyspaGra.NaWyspie || Dzielnica); static bool Dzielnica; float nast;
    void Update()
    {
        if (Time.unscaledTime > nast) { nast = Time.unscaledTime + 1f; Dzielnica = UnityEngine.SceneManagement.SceneManager.GetSceneByName("R1_Osiedle").isLoaded; } bool t = Tutaj; if (v.enabled != t) v.enabled = t; if (!t || !BraxWyspaGra.NaWyspie) { if (mg != 0f) { mg = 0f; Shader.SetGlobalVector(MglaLasu, Vector4.zero); } } if (!t) return;
        if (BraxWyspaGra.NaWyspie) { mg = Mathf.MoveTowards(mg, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.28f, .85f, BraxNaturaMM.LasTu)) * Mgielka * (.09f + 2.1f * Ranek + .9f * Mathf.Clamp01(BraxPogodaMM.Deszcz)) + .00001f /* w dzień las jest czysty: biała ściana 40 m przed autem (właściciel 28.12.2026, 23:42–23:47) */, Time.unscaledDeltaTime * .0045f); var kl = RenderSettings.fogColor.linear; Shader.SetGlobalVector(MglaLasu, Barwa(kl, mg)); }
        if (!czeka) { czeka = true; AsyncGPUReadback.Request(Bufor, r => { czeka = false; if (r.hasError || !this) return; var d = r.GetData<float>(); if (d.Length > 1 && d[1] > 1f && !float.IsNaN(d[0])) { float n = Mathf.Clamp(d[0], -12f, 2f); Swiatla = d.Length > 2 && !float.IsNaN(d[2]) ? Mathf.Clamp(d[2], -8f, 2f) : Swiatla; if (!maPomiar) { maPomiar = true; Jasnosc = n; Ev = Cel(); } else Jasnosc = n; } }); }
        float c = Cel(), tempo = c > Ev ? .9f : 1.9f; Ev = Mathf.MoveTowards(Ev, c, Time.unscaledDeltaTime * tempo * Mathf.Clamp(Mathf.Abs(c - Ev) * 2.2f, .15f, 1.4f)); k.postExposure.value = B_ + Ev;
    }
    // barwa mgły: rano chłodna i mleczna, z odrobiną wschodzącego słońca (sama barwa nieba o świcie robiła z lasu pomarańczową ścianę)
    static Vector4 Barwa(Color k, float w) { float l = k.r * .3f + k.g * .59f + k.b * .11f, r = Ranek; var z = new Vector3(k.r * .40f, k.g * .50f, k.b * .40f); var c = Vector3.Lerp(new Vector3(l * .50f, l * .58f, l * .57f), new Vector3(k.r, k.g, k.b) * .55f, .14f); var m = Vector3.Lerp(z, c, r); return new Vector4(m.x, m.y, m.z, w); }
    /// <summary>poranna mgła w dżungli: wstaje przed świtem, najgęstsza ok. 6, po 9 opada</summary>
    public static float Ranek { get { float h = Natura.Godzina; return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.6f, 5.4f, h)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.6f, 8.2f, h))); } }
    static float Dzien => Mathf.Clamp01(Natura.Godzina < 12f ? (Natura.Godzina - 5.2f) / 1.6f : (20.6f - Natura.Godzina) / 1.6f);
    static float B_ => BraxWyspaGra.NaWyspie ? Baza : BazaMiasta; public static float BazaMiasta = -.05f;
    // srednia jasnosc podnosi obraz w cieniu, ale tylko tyle, zeby jasne miejsca zostaly ponizej bieli
    float Cel() { float sr = Mathf.Clamp((Srodek - Jasnosc) * Sila, Dol, Mathf.Lerp(.30f, Gora, Dzien)), gr = Mathf.Log(Jasne, 2f) - Swiatla - B_; return Mathf.Clamp(sr, Dol, Mathf.Max(gr, Mathf.Min(sr, .15f))); }
    void OnDisable() { if (Jest == this) Jest = null; Bufor?.Release(); Bufor = null; }
}
#endif
