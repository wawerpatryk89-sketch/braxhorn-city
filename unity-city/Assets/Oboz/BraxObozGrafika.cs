using UnityEngine;

// OBÓZ — ustawienia obrazu tylko dla sceny obozu (01.12; właściciel po filmach z APK 5e822b1: „wszystko migota,
// źle się rysuje, zamula gra, na najniższej muszę grać”). Wspólny BraxGrafika (miasto, osiedle) zostaje bez zmian;
// ten komponent nakłada poprawki obozu PO nim (kolejność wykonania 10000, po każdej zmianie trybu i wczytaniu sceny):
//  • bliska płaszczyzna kamery 0,1 → 0,3 m na otwartym terenie: bufor głębi 24 bit jest 3× dokładniejszy, więc farba
//    bieżni, płyty, tablice i łączenia nawierzchni przestają migotać z dystansu; tuż przy ścianie / w domku (kula
//    0,5 m wokół kamery dotyka przeszkody) wraca 0,1 m, żeby kamera nie zaglądała przez ściany,
//  • wagi kości bez limitu: Brax i Nyxa z Areny mają do 8 kości na wierzchołek — tryb TwoBones z BraxGrafika łamał
//    ich ręce i barki w ruchu (zły rysunek postaci),
//  • ŚREDNIA: miękkie cienie 2048 do 30 m zamiast twardych 1024 do 35 m — krawędzie cieni nie „pełzają” przy ruchu
//    kamery; NISKA i WYSOKA bez zmian (NISKA dalej bez cieni — najlżejsza).
[DefaultExecutionOrder(10000)]
public sealed class BraxObozGrafika : MonoBehaviour
{
    public float bliskoOtwarte = .3f, bliskoPrzyScianie = .1f, promienPrzeszkody = .5f;
    BraxGrafika.Tryb ostatni = (BraxGrafika.Tryb)(-1);
    int powtorz = 3;
    readonly Collider[] trafione = new Collider[4];

    void OnEnable() { powtorz = 3; }

    void LateUpdate()
    {
        if (BraxGrafika.Aktualny != ostatni) { ostatni = BraxGrafika.Aktualny; powtorz = 3; }
        if (powtorz > 0) { powtorz--; Jakosc(); }
        Kamery();
    }

    static void Jakosc()
    {
        if (QualitySettings.skinWeights != SkinWeights.Unlimited) QualitySettings.skinWeights = SkinWeights.Unlimited;
        if (BraxGrafika.Aktualny == BraxGrafika.Tryb.Srednia)
        {
            QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowDistance = 30f; QualitySettings.shadowCascades = 1;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
        }
    }

    void Kamery()
    {
        var kamera = Camera.main;
        if (!kamera || kamera.targetTexture != null) return;
        // The ring disables this helper when it owns the camera near plane.
        // Never overwrite its fighter-safe clipping later in the same frame.
        var helper = kamera.GetComponent<BraxClaudeKamera>();
        if (helper && !helper.enabled) return;
        // Tylko nieruchome przeszkody sceny (ściany, słupy); wyzwalacze się nie liczą.
        int n = Physics.OverlapSphereNonAlloc(kamera.transform.position, promienPrzeszkody, trafione, ~0, QueryTriggerInteraction.Ignore);
        bool przyScianie = false;
        for (int i = 0; i < n; i++)
            if (trafione[i] && !(trafione[i] is CharacterController)) { przyScianie = true; break; }
        float cel = przyScianie ? bliskoPrzyScianie : bliskoOtwarte;
        if (!Mathf.Approximately(kamera.nearClipPlane, cel)) kamera.nearClipPlane = cel;
    }
}
