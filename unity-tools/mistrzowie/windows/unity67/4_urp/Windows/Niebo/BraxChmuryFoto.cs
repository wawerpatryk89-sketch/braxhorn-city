#if BRAX_WINDOWS
using UnityEngine;

// CHMURY Z PRAWDZIWEGO ZDJĘCIA (właściciel 28.12.2026, 15:57). Obraz: Poly Haven, „Kloofendal 48d Partly Cloudy (Pure Sky)”, Greg Zaal, CC0. Resources/Niebo/chmury.png: barwa chmury i jej krycie, górna połowa nieba.
// Na starcie panorama obraca się tak, żeby słońce ze zdjęcia było po tej samej stronie co słońce gry (inaczej chmury byłyby oświetlone z drugiej strony), potem powoli płynie.
[DefaultExecutionOrder(200)]
public sealed class BraxChmuryFoto : MonoBehaviour
{
    const float SlonceZdjecia = .594f; public static bool Wlaczone = true; public static float Moc = 1f; static readonly int IdT = Shader.PropertyToID("_BraxChmuryFoto"), IdP = Shader.PropertyToID("_BraxFoto"); Texture2D t; float obrot; bool ust;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Zacznij() { var g = new GameObject("BRAXHORN chmury ze zdjęcia"); DontDestroyOnLoad(g); g.AddComponent<BraxChmuryFoto>(); }
    void OnEnable() { t = Resources.Load<Texture2D>("Niebo/chmury"); if (!t) { enabled = false; return; } Shader.SetGlobalTexture(IdT, t); }
    void Update()
    {
        if (!ust) { var s = RenderSettings.sun; if (s) { var d = -s.transform.forward; obrot = SlonceZdjecia - Mathf.Atan2(d.x, d.z) / (2f * Mathf.PI); ust = true; } }
        obrot += Time.deltaTime * Mathf.Lerp(.00004f, .00022f, BraxPogodaMM.Wiatr); Shader.SetGlobalVector(IdP, new Vector4(Wlaczone ? 1f : 0f, Mathf.Repeat(obrot, 1f), Moc, 0f));
    }
    void OnDisable() { Shader.SetGlobalVector(IdP, Vector4.zero); }
}
#endif
