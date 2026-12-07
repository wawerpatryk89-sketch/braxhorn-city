// MIASTO R1 (7.12, właściciel: „Światło, kontrasty… to wszystko z miasta mistrzów trzeba brać”): kopia 1:1 shadera kadru
// Miasta Mistrzów (gałąź gpt/miasto-mistrzow-kasyno-t11-20261105, Assets/Mistrzowie/ChampionsKolor.shader). Używa go BraxR1Obraz.
// MIASTO MISTRZÓW — KOLOR KADRU jak w dużych grach (właściciel 5.12: „te kolory, kontrast sprawdź, czy są faktycznie tak jak
// powinny być, jeżeli może być lepiej, to zrób wszystko jak w dużych grach”). Sprawdzone: przejście Osiedla / R1
// (Braxhorn/OsiedleKolor: nasycenie ×1,15 dla każdego koloru, kontrast ×1,06 liniowo wokół szarości 0,5) ma dwie wady, które
// duże gry usuwają w swoim gradingu:
//  - nasycenie ×1,15 dla wszystkiego przepycha kolory już nasycone (skóra, czerwony lakier, zieleń w słońcu) poza zakres
//    ekranu — wychodzą „plastikowe”, sztuczne (właściciel o R1: „za sztuczne”); tu NASYCENIE JAK „VIBRANCE”: kolory
//    przygaszone dostają więcej (do +24 %), nasycone prawie nic (+2 % przy 90 % nasycenia), średnio te same +15 %;
//  - kontrast liniowy ×1,06 obcina najjaśniejsze i najciemniejsze 2,8 % kadru (biel ścian w słońcu, czerń w cieniu tracą detal
//    materiału); tu KRZYWA S w przestrzeni postrzeganej: półtony dostają to samo nachylenie ×1,06, a końce łagodnie zawijają
//    — czerń zostaje czernią, biel bielą, nic nie jest obcinane;
//  - do tego DITHERING (szum ±½ kroku 8-bitowego ekranu, interleaved gradient noise): bez pasów na niebie, we mgle pod wodą
//    i w gradientach — standard końcowego przejścia w dużych grach.
// Jedno przejście, jedna próbka tekstury na piksel (koszt jak dotychczasowego). Bez bloomu, bez tintu (zasada kolorów 31.10).
// HDR + tonemapping filmowy (ACES) świadomie NIE: na telefonie podwaja przepustowość bufora koloru przy MSAA 4× i wymaga
// przeliczenia wszystkich shaderów regionu — przy obecnym zamykaniu gry w PULS i Salonie to ryzyko bez pomiaru.
Shader "Braxhorn/ChampionsKolor"
{
    Properties
    {
        _MainTex ("Kadr", 2D) = "white" {}
        _Nasycenie ("Nasycenie średnio (vibrance)", Float) = 1.15
        _Kontrast ("Kontrast w półtonach (krzywa S)", Float) = 1.06
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half _Nasycenie, _Kontrast;
            half4 frag (v2f_img i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv);
                half3 rgb = max(c.rgb, 0);
                half mx = max(rgb.r, max(rgb.g, rgb.b)), mn = min(rgb.r, min(rgb.g, rgb.b));
                half nas = mx > 1e-4 ? (mx - mn) / mx : 0;
                half y = dot(rgb, half3(.2126, .7152, .0722));
                rgb = max(0, y + (rgb - y) * (1 + (_Nasycenie - 1) * 1.6 * (1 - nas)));
                half3 g = pow(saturate(rgb), 1 / 2.2);
                g = lerp(g, g * g * (3 - 2 * g), saturate((_Kontrast - 1) * 2));
                float szum = frac(52.9829189 * frac(dot(i.pos.xy, float2(.06711056, .00583715))));
                g += (szum - .5) / 255;
                return half4(pow(max(g, 0), 2.2), c.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
