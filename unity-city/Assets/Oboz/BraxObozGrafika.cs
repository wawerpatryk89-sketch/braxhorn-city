using UnityEngine;

// OBÓZ — ustawienia obrazu tylko dla sceny obozu (01.12; właściciel po filmach z APK 5e822b1: „wszystko migota,
// źle się rysuje, zamula gra, na najniższej muszę grać”). Pełne tekstury rejestrowane są we wspólnym BraxGrafika
// tylko na czas aktywności tej sceny. Pozostałe poprawki nakładane są PO nim (kolejność wykonania 10000):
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
    bool przyScianie;

    void OnEnable()
    {
        BraxGrafika.UstawPelneTeksturySceny(this, true);
        powtorz = 3;
    }
    void OnDisable() => BraxGrafika.UstawPelneTeksturySceny(this, false);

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
        if (!kamera || kamera.targetTexture != null || BraxObozWalka.Trwa) return;
        // The ring disables this helper when it owns the camera near plane.
        // Never overwrite its fighter-safe clipping later in the same frame.
        var helper = kamera.GetComponent<BraxClaudeKamera>();
        if (helper && !helper.enabled) return;
        // Tylko nieruchome przeszkody sceny (ściany, słupy); wyzwalacze się nie liczą.
        float promien = promienPrzeszkody + (przyScianie ? .15f : 0f);
        przyScianie = Physics.CheckSphere(kamera.transform.position, promien, ~(1 << 8), QueryTriggerInteraction.Ignore);
        float cel = przyScianie ? bliskoPrzyScianie : bliskoOtwarte;
        if (!Mathf.Approximately(kamera.nearClipPlane, cel)) kamera.nearClipPlane = cel;
    }
}
