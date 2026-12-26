// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "Braxhorn/WawerWoda"
{
    Properties
    {
        _Scatter ("Odcień wody", Color) = (0.23, 0.51, 0.55, 1)
        _FullDepth ("Pełna głębokość w metrach", Float) = 0.2105
        _Size ("Szerokość i długość tafli w metrach", Vector) = (0.801, 0.531, 0, 0)
        _Density ("Tłumienie na metr", Range(0.2, 2)) = 0.92
        _Slope ("Zafalowanie", Range(0, 0.075)) = 0.034
        _Rings ("Kręgi", Range(0, 0.09)) = 0.046
        _ReflectionMip ("Rozmycie odbicia", Range(0, 4)) = 1.25
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        // Kolor premultiplikowany. Pozostałą część piksela stanowi rzeczywiste dno poidła.
        Blend One OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Back
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            #include "UnityStandardUtils.cginc"

            half4 _Scatter;
            float4 _Size;
            float _FullDepth;
            half _Density, _Slope, _Rings, _ReflectionMip;

            struct Wejscie
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Dane
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half depth : TEXCOORD2;
                UNITY_SHADOW_COORDS(3)
            };

            Dane vert(Wejscie v)
            {
                Dane o;
                UNITY_INITIALIZE_OUTPUT(Dane, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.uv = v.uv;
                // Wysokość dna jest lokalna względem wzgórza. Poziom cieczy
                // zmienia wyłącznie skalę osi Y grupy poidła względem dna.
                o.depth = _FullDepth * length(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0)));
                UNITY_TRANSFER_SHADOW(o, v.uv);
                return o;
            }

            // UV odpowiada +X,+Z świata. Dwie fale o różnej długości i słabnąca
            // fala kołowa. Rozchylenie zmniejsza się przy krawędziach oraz z dala
            // od kamery, gdy jedna fala przestaje zajmować kilka pikseli.
            float2 Nachylenie(float2 uv, float x, float czas)
            {
                float2 p = (uv - 0.5) * _Size.xy;
                float t = czas + x * 0.37;
                float2 faza = float2(dot(p, float2(27.0, 13.0)) - 2.65*t,
                                     dot(p, float2(-18.0, 41.0)) + 3.42*t);
                float2 fale = cos(faza);
                float2 spadek = _Slope * (float2(0.9, 0.435)*fale.x + float2(-0.24, 0.55)*fale.y);
                float2 d = p - float2(0.11, -0.045);
                float r = sqrt(dot(d, d) + 0.000025);
                float czasFali = frac(t * 0.41);
                float s = r - 0.72 * czasFali;
                float obwiednia = saturate(1.0 - 56.0*s*s);
                obwiednia *= smoothstep(0.0, 0.08, czasFali) * (1.0 - smoothstep(0.55, 0.95, czasFali));
                spadek += _Rings * d/r * sin(83.0*s) * obwiednia * obwiednia;
                float2 brzeg = min(uv, 1.0 - uv) * _Size.xy;
                float piksel = max(fwidth(p.x), fwidth(p.y));
                return spadek * smoothstep(0.0, 0.027, min(brzeg.x, brzeg.y)) * (1.0 - smoothstep(0.012, 0.052, piksel));
            }

            half3 Odbicie(float3 kierunek, float3 punkt)
            {
                float3 promien = kierunek;
                #if UNITY_SPECCUBE_BOX_PROJECTION
                    promien = BoxProjectedCubemapDirection(kierunek, punkt, unity_SpecCube0_ProbePosition,
                                                             unity_SpecCube0_BoxMin, unity_SpecCube0_BoxMax);
                #endif
                half4 probka = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, promien, _ReflectionMip);
                half3 kolor = DecodeHDR(probka, unity_SpecCube0_HDR);
                #if UNITY_SPECCUBE_BLENDING
                    half udzial = unity_SpecCube0_BoxMin.w;
                    UNITY_BRANCH
                    if (udzial < 0.999h)
                    {
                        promien = kierunek;
                        #if UNITY_SPECCUBE_BOX_PROJECTION
                            promien = BoxProjectedCubemapDirection(kierunek, punkt, unity_SpecCube1_ProbePosition,
                                                                     unity_SpecCube1_BoxMin, unity_SpecCube1_BoxMax);
                        #endif
                        half4 druga = UNITY_SAMPLE_TEXCUBE_SAMPLER_LOD(unity_SpecCube1, unity_SpecCube0, promien, _ReflectionMip);
                        kolor = lerp(DecodeHDR(druga, unity_SpecCube1_HDR), kolor, udzial);
                    }
                #endif
                return kolor;
            }

            half4 frag(Dane i) : SV_Target
            {
                // Bez przesuwania geometrii. Przy dnie uspokaja się także normalna.
                float2 spadek = Nachylenie(i.uv, i.worldPos.x, _Time.y) * smoothstep(0.0h, 0.04h, i.depth);
                half3 n = normalize(float3(-spadek.x, 1.0, -spadek.y));
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                half nv = saturate(dot(n, v));
                // Powietrze i woda, F0 = ((1.333 - 1) / (1.333 + 1))².
                half q = 1.0h - nv;
                half fresnel = 0.02037h + 0.97963h * q*q*q*q*q;
                half3 odbicie = Odbicie(reflect(-v, n), i.worldPos);
                UNITY_LIGHT_ATTENUATION(cien, i, i.worldPos);
                half3 l = _WorldSpaceLightPos0.xyz;
                half3 slonce = _LightColor0.rgb * (cien * saturate(dot(n, l)));
                half zgodnosc = saturate(dot(reflect(-l, n), v));
                // Wąska plamka słoneczna, potęga 256 bez funkcji pow.
                half blik = zgodnosc * zgodnosc;
                blik *= blik; blik *= blik; blik *= blik; blik *= blik;
                blik *= blik; blik *= blik; blik *= blik;
                half objetosc = 1.0h - exp2(-1.442695 * _Density * i.depth / max(0.30h, nv));
                half wklad = (1.0h - fresnel) * objetosc;
                half3 woda = _Scatter.rgb * (max(UNITY_LIGHTMODEL_AMBIENT.rgb, 0.0h) + 0.45h * slonce);
                half3 kolor = wklad * woda + fresnel * odbicie + 0.85h * blik * slonce;
                // Ostatnie 2 mm płynnie gasną, zanim sterownik wyłączy pustą taflę.
                return half4(kolor, fresnel + wklad) * smoothstep(0.0h, 0.002h, i.depth);
            }
            ENDCG
        }
    }
    Fallback Off
}
