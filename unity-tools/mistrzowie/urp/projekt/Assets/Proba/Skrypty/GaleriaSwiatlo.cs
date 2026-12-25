using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// PRÓBA URP: lampy galerii, odbicia i jasność. Unity 6 na telefonie liczy naraz 32 lampy (URP, Forward+), a galeria ma ich ponad sto:
// świecą zawsze te najbliżej kamery, z płynnym zapalaniem i gaszeniem. Sondy odbić rysują się raz, na starcie, już w URP.
[DefaultExecutionOrder(15000)]                                    // po ustawieniu kamery: lampy liczone od tego, co naprawdę widać
public sealed class GaleriaSwiatlo : MonoBehaviour
{
    public Light[] lampy = new Light[0]; public float[] moc = new float[0]; public ReflectionProbe[] sondy = new ReflectionProbe[0];
    public Vector3 wnetrzeMin, wnetrzeMax; public Volume obraz;
    public UniversalRenderPipelineAsset niska, wysoka;                 // dwa zestawy URP; wybór trybu jak w grze: MENU -> USTAWIENIA -> GRAFIKA
    public float stale = 1f, silaLamp = 2.2f, odbicia = 1f, slonce = 1f;
    [System.NonSerialized] public int ile = 24; [System.NonSerialized] public bool gotowe; [System.NonSerialized] public int zrobioneSondy;
    int tryb = -1, klatki; float jasnosc, nastepne, odKiedy; int[] kolejnosc; float[] cel; ColorAdjustments barwy; Transform kamera;
    static readonly int Min = Shader.PropertyToID("_BraxWnetrzeMin"), Max = Shader.PropertyToID("_BraxWnetrzeMax"), Sila = Shader.PropertyToID("_BraxSila");

    void Awake() { jedyna = this; kolejnosc = Enumerable.Range(0, lampy.Length).ToArray(); cel = new float[lampy.Length]; for (int i = 0; i < lampy.Length; i++) { lampy[i].enabled = false; lampy[i].intensity = 0f; } Ustaw(); }
    void OnEnable() => Ustaw();
    public void Ustaw()
    {
        Shader.SetGlobalVector(Min, wnetrzeMin); Shader.SetGlobalVector(Max, wnetrzeMax); Shader.SetGlobalVector(Sila, new Vector4(stale, silaLamp, odbicia, slonce));
        if (barwy == null && obraz && obraz.profile) obraz.profile.TryGet(out barwy); if (barwy != null) barwy.postExposure.Override(jasnosc);
    }
    public float Jasnosc { get => jasnosc; set { jasnosc = Mathf.Clamp(value, -1.5f, 1.5f); Ustaw(); } }

    // Tryb z menu gry (USTAWIENIA -> GRAFIKA). NISKA = lżejszy zestaw URP, ŚREDNIA i WYSOKA = pełny; rozdzielczość ekranu zostaje natywna,
    // zmienia się tylko rozdzielczość rysowania sceny (URP Render Scale), więc przyciski są ostre w każdym trybie.
    static GaleriaSwiatlo jedyna;
    void Tryb()
    {
        int t = (int)BraxGrafika.Aktualny; if (t == tryb) return; tryb = t; var a = t > 0 ? wysoka : niska; ile = t == 0 ? 16 : t == 1 ? 22 : 27; if (!a) return;
        klatki = 0; odKiedy = Time.unscaledTime + 4f; a.renderScale = t == 0 ? .8f : t == 1 ? .9f : 1f; if (QualitySettings.renderPipeline != a) QualitySettings.renderPipeline = a;
        Debug.Log("GALERIA URP " + a.name + ", lamp naraz " + ile + ", " + SystemInfo.deviceModel + " | " + SystemInfo.graphicsDeviceName + " | " + SystemInfo.graphicsDeviceType + " | RAM " + SystemInfo.systemMemorySize + " MB");
    }
    // woła BraxGrafika.Zastosuj (zmiana wpisana przez zloz.py tylko w tej próbie): cienie, wygładzanie i skalę ma tu zestaw URP, reszta jak w grze
    public static void Ustawienia(int t)
    {
        QualitySettings.shadows = UnityEngine.ShadowQuality.All; QualitySettings.realtimeReflectionProbes = true; QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; QualitySettings.skinWeights = SkinWeights.FourBones; QualitySettings.lodBias = t == 0 ? 1f : t == 1 ? 1.25f : 2f;
        if (QualitySettings.globalTextureMipmapLimit != 0) QualitySettings.globalTextureMipmapLimit = 0; QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; if (jedyna) jedyna.Tryb();
    }

    IEnumerator Start()
    {
        BraxUstawienia.Licznik = true; Ustawienia((int)BraxGrafika.Aktualny);                                      // licznik klatek i pamięci z menu TEST włączony od razu
        yield return null; yield return null;
        foreach (var s in sondy)
        {
            if (!s) continue; Wybierz(s.transform.position); for (int i = 0; i < lampy.Length; i++) { lampy[i].enabled = cel[i] > 0f; lampy[i].intensity = cel[i]; }
            s.RenderProbe(); zrobioneSondy++; yield return null; yield return null;
        }
        gotowe = true;
    }

    void Wybierz(Vector3 p)
    {
        var d = new float[lampy.Length]; for (int i = 0; i < d.Length; i++) { var w = lampy[i].transform.position - p; w.y *= 2.2f; d[i] = w.sqrMagnitude; }      // piętro niżej liczy się jak dalej
        System.Array.Sort(d, kolejnosc); for (int i = 0; i < kolejnosc.Length; i++) cel[kolejnosc[i]] = i < ile ? moc[kolejnosc[i]] : 0f;
        for (int i = 0; i < kolejnosc.Length; i++) kolejnosc[i] = i;
    }

    // NISKA: gdy telefon nie nadąża, sama scena rysuje się w trochę mniejszej rozdzielczości (najwyżej do 0,6 ekranu, FSR wyostrza), a gdy ma zapas, wraca.
    // Przyciski i napisy zostają ostre. Zmiana najwyżej raz na 2 sekundy, bo URP tworzy wtedy bufory od nowa.
    void Rozdzielczosc()
    {
        klatki++; float t = Time.unscaledTime - odKiedy; if (t < 2f) { if (t < 0f) klatki = 0; return; }
        float kl = klatki / t; klatki = 0; odKiedy = Time.unscaledTime; if (tryb != 0 || !niska) return;
        float s = niska.renderScale, n = kl < 28f ? Mathf.Max(.6f, s - .1f) : kl > 45f ? Mathf.Min(.8f, s + .05f) : s; if (Mathf.Abs(n - s) > .01f) { niska.renderScale = n; Debug.Log("GALERIA rozdzielczość sceny " + n.ToString("F2") + " przy " + kl.ToString("F0") + " kl./s"); }
    }

    void LateUpdate()
    {
        Rozdzielczosc();
        if (!gotowe) return; if (!kamera) { var c = Camera.main; if (!c) return; kamera = c.transform; }
        if (Time.unscaledTime >= nastepne) { nastepne = Time.unscaledTime + .2f; Wybierz(kamera.position); }
        float k = Time.unscaledDeltaTime * 2.2f;
        for (int i = 0; i < lampy.Length; i++)
        {
            var l = lampy[i]; float c = cel[i]; if (!l.enabled && c <= 0f) continue; if (!l.enabled) l.enabled = true;
            l.intensity = Mathf.MoveTowards(l.intensity, c, moc[i] * k); if (l.intensity <= 0f && c <= 0f) l.enabled = false;
        }
    }
}
