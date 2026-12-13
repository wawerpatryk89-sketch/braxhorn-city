#ifndef BRAX_R1_SZKLO_INCLUDED
#define BRAX_R1_SZKLO_INCLUDED
#include "UnityLightingCommon.cginc"
#include "Assets/Claude/Shaders/BraxR1HDR.cginc"
#include "Assets/Claude/Shaders/BraxSwiatlo.cginc"

// Taki sam próg szorstkości jak na szklanych wieżach Miasta Mistrzów.
// Poszerzenie odbicia daleko od kamery ogranicza błyski wielkości jednego piksela.
inline float R1Szorstkosc(float szorstkosc, float odleglosc)
{
    return max(szorstkosc, lerp(.085, .32, saturate((odleglosc - 30.0) / 250.0)));
}

// Jak w BraxChampionsPBR, cień sceny osłabia tę część słońca, która
// pozostała po uwzględnieniu cienia zapisanego w siatce.
inline half R1Widocznosc(half wypalony, half dynamiczny)
{
    return saturate(wypalony) * saturate(dynamiczny);
}

// Przy biegunach panoramy wiele kolumn zdjęcia trafia w ten sam piksel.
// R1NieboHDR zamienia wybrany poziom na gradienty, również na szwie 360°.
inline float R1MipSzkla(float3 R, float rough)
{
    return max(saturate(rough) * 6.0, -log2(clamp(length(R.xz), .05, 1.0)));
}

// BydgoszczOkno i SzkloFasady mieszają kolory w przestrzeni projektu.
// HDR ma zawsze liniowe próbki. CityStaticPBR konwertuje cały wynik sam.
inline half3 R1BarwaHDR(half3 hdr)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return LinearToGammaSpace(max(hdr, 0));
    #else
    return hdr;
    #endif
}

// Pod horyzontem odbija się grunt. RenderSettings ma już barwę i poziom
// doby. Nie przyciemniamy go drugi raz wieczorem.
inline half3 R1OtoczenieSzkla(half3 niebo, float3 R, float rough, half ao)
{
    half3 dol = unity_AmbientGround.rgb * 1.4h;
    return lerp(niebo, dol, saturate(-R.y * 12.0)) * ((1.0h - .65h * rough) * ao);
}

inline half2 R1CienWierzcholka(float4 uv3, float4 uv7)
{
    float ma3 = step(abs(uv3.w - 2718.0), .1) * step(.99, uv3.z);
    float ma7 = step(abs(uv7.w - 2718.0), .1) * step(.99, uv7.z);
    return saturate(lerp(lerp(float2(1, 1), uv3.xy, ma3), uv7.xy, ma7));
}

inline float3 R1DoSlonca()
{
    float3 L = _WorldSpaceLightPos0.xyz;
    return L * rsqrt(max(dot(L, L), 1e-8)) * (1.0 - saturate(_WorldSpaceLightPos0.w));
}

// Wąski refleks, liczony w float także na telefonie. Zwiększając szerokość
// zmniejszamy szczyt. Różnica wektorów zachowuje precyzję przy małych kątach.
inline float R1Lob(float3 R, float3 L, float szorstkosc)
{
    float a = szorstkosc * szorstkosc;
    float szer = max(4.0 * a * a, .0002);
    float3 delta = R - L;
    float rdzen = szer / (szer + dot(delta, delta));
    return rdzen * rdzen * min(1.0, .001 / szer);
}

inline half3 R1Blik(float3 R, float3 N, float szorstkosc, half widocznosc, half3 fresnel)
{
    float3 L = R1DoSlonca();
    float sila = R1Lob(R, L, szorstkosc) * saturate(dot(N, L) * 12.0) * widocznosc;
    // Kolor i natężenie światła kierunkowego już zawierają zmianę pory dnia.
    return _LightColor0.rgb * (sila * min(fresnel * 28.0, 2.8));
}
#endif
