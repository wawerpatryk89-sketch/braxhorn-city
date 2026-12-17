using UnityEngine;
using UnityEngine.Video;
using P = BraxChampionsPiksele;

// Tylko przy czynnej licytacji i w pobliżu kamery. Nie modyfikuje materiału
// używanego przez pozostałe plakaty ani programu filmu oglądanego w domu.
public sealed class BraxEkranS9 : MonoBehaviour
{
    public Renderer panel, spot;
    public float zasieg;
    const int W = 384, H = 420;
    Texture2D tablica;
    VideoPlayer film;
    RenderTexture obraz;
    int poprzednia = -1;
    float sprawdzOd;
    void Update()
    {
        if (Time.unscaledTime < sprawdzOd) return;
        sprawdzOd = Time.unscaledTime + .5f;
        var a = BraxAukcjaS9.NaAntenie();
        var kamera = a != null ? Camera.main : null;
        if (!kamera || !panel || !spot ||
            (kamera.transform.position - panel.bounds.center).sqrMagnitude > zasieg * zasieg)
        {
            if (tablica) Zwolnij();
            return;
        }
        if (!tablica)
        {
            tablica = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            obraz = new RenderTexture(640, 360, 0) { wrapMode = TextureWrapMode.Clamp };
            film = gameObject.AddComponent<VideoPlayer>();
            film.playOnAwake = false;
            film.audioOutputMode = VideoAudioOutputMode.None;
            film.source = VideoSource.Url;
            film.url = BraxWideo.Sciezka(false, "tv_07_s9_edition_one.mp4");
            film.renderMode = VideoRenderMode.RenderTexture;
            film.aspectRatio = VideoAspectRatio.FitInside;
            film.targetTexture = obraz;
            film.isLooping = true;
            film.prepareCompleted += Gotowy;
            film.errorReceived += Blad;
            film.Prepare();
        }
        if (poprzednia == a.oferty) return;
        poprzednia = a.oferty;
        var p = new Color32[W * H];
        var zloto = new Color32(239, 198, 113, 255);
        P.Wypelnij(p, new Color32(12, 13, 17, 255));
        P.Srodek(p, W, H, "S9 EDITION ONE", W / 2, 367, 4, zloto);
        P.Srodek(p, W, H, "BRAXHORN  /  01/01", W / 2, 331, 3, P.Bialy);
        P.Prost(p, W, H, 0, 99, W, 321, zloto);
        P.Prost(p, W, H, 0, 102, W, 318, P.Tlo);
        P.Srodek(p, W, H, "LICYTACJA", W / 2, 227, 5, zloto);
        P.Srodek(p, W, H, "SALON AUTO PREMIUM", W / 2, 170, 3, P.Bialy);
        P.Srodek(p, W, H, BraxPortfel.Kwota(a.Cena), W / 2, 56, 4, zloto);
        P.Srodek(p, W, H, a.oferty == 0 ? "DZIŚ / START / TEST" : a.Gracz ? "TEST / PROWADZISZ" : "TEST / PROWADZI NPC",
            W / 2, 20, 3, P.Bialy);
        tablica.SetPixels32(p);
        tablica.Apply(false);
        Pokaz(panel, tablica);
    }

    static void Pokaz(Renderer r, Texture t)
    {
        var b = new MaterialPropertyBlock();
        b.SetTexture("_MainTex", t);
        b.SetTexture("_EmissionMap", t);
        r.SetPropertyBlock(b);
        r.enabled = true;
    }
    void Gotowy(VideoPlayer v)
    {
        if (v != film || !spot || BraxAukcjaS9.NaAntenie() == null) return;
        Pokaz(spot, obraz);
        v.Play();
    }
    void Blad(VideoPlayer v, string blad)
    {
        if (v != film) return;
        if (spot) spot.enabled = false; // pozostaje plansza z prawdziwą ceną próbną
        Debug.LogWarning("S9 | Spot na promenadzie " + blad);
    }
    void OnDisable() => Zwolnij();
    void Zwolnij()
    {
        if (panel) { panel.enabled = false; panel.SetPropertyBlock(null); }
        if (spot) { spot.enabled = false; spot.SetPropertyBlock(null); }
        if (film)
        {
            film.prepareCompleted -= Gotowy;
            film.errorReceived -= Blad;
            film.Stop();
            film.targetTexture = null;
            Destroy(film);
        }
        if (tablica) Destroy(tablica);
        if (obraz) { obraz.Release(); Destroy(obraz); }
        poprzednia = -1;
        film = null; obraz = null; tablica = null;
    }
}
