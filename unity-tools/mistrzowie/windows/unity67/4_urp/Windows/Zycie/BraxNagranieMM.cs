#if UNITY_EDITOR && BRAX_WINDOWS
using System.Collections;
using UnityEngine;
using UnityEditor.Media;

// NAGRYWANIE PRÓBY DO PLIKU MP4 (tylko w edytorze): gra liczy równe klatki, więc film jest płynny niezależnie od prędkości komputera. Dźwięk dokłada się potem z zapisanych zdarzeń.
public sealed class BraxNagranieMM : MonoBehaviour
{
    static BraxNagranieMM jest; MediaEncoder kod; string plik; int klatek, h, w, granica; RenderTexture rt; Texture2D t; public static bool Trwa => jest; /// <summary>zrzut ekranu; podaje go edytor, bo gra nie ma modułu ScreenCapture</summary>
    public static System.Func<Texture2D> Zrzut;
    public static string Zacznij(string plik, int wysokosc, int fps, float sekund)
    {
        if (jest) return "już nagrywa"; if (!Application.isPlaying || Zrzut == null) return "najpierw graj"; var g = new GameObject("Nagranie próby"); jest = g.AddComponent<BraxNagranieMM>(); jest.plik = plik; jest.h = wysokosc / 2 * 2; jest.w = Mathf.RoundToInt(wysokosc * (float)Screen.width / Screen.height / 2f) * 2; jest.granica = (int)(sekund * fps);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(plik)); jest.kod = new MediaEncoder(plik, new VideoTrackAttributes { frameRate = new MediaRational(fps), width = (uint)jest.w, height = (uint)jest.h, includeAlpha = false, bitRateMode = UnityEditor.VideoBitrateMode.High }); jest.rt = new RenderTexture(jest.w, jest.h, 0, RenderTextureFormat.ARGB32); jest.t = new Texture2D(jest.w, jest.h, TextureFormat.RGBA32, false); Time.captureFramerate = fps; jest.StartCoroutine(jest.Nagrywa()); return "nagrywam " + jest.w + "×" + jest.h + ", " + fps + " kl/s";
    }
    public static string Koniec() { if (!jest) return "nic nie nagrywa"; string s = "klatek " + jest.klatek + ", " + jest.plik; Destroy(jest.gameObject); jest.Zamknij(); jest = null; return s; }
    IEnumerator Nagrywa()
    {
        var kon = new WaitForEndOfFrame(); while (true)
        {
            yield return kon; var o = Zrzut(); Graphics.Blit(o, rt); Destroy(o); var st = RenderTexture.active; RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, w, h), 0, 0, false); t.Apply(false); RenderTexture.active = st; kod.AddFrame(t); if (++klatek >= granica) { Koniec(); yield break; }
        }
    }
    void Zamknij() { if (kod != null) { kod.Dispose(); kod = null; Debug.Log("BRAX_NAGRANIE " + klatek + " klatek w " + plik); } Time.captureFramerate = 0; if (rt) rt.Release(); }
    void OnDestroy() { Zamknij(); if (jest == this) jest = null; }
}
#endif
