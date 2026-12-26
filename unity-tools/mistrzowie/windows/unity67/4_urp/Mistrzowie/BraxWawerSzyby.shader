// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "Braxhorn/WawerSzyby"
{
    Properties
    {
        _Color ("Odcień i krycie szkła", Color) = (0.62,0.74,0.78,0.28)
        [HideInInspector] _Srodek ("Środek budynku", Vector) = (0,0,0,0)
        [HideInInspector] _Gotowa ("Odbicie lokalne", Float) = 0
        [NoScaleOffset] _Okolica ("Otoczenie szyb", Cube) = "" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        // OBox ma dwie przeciwne powierzchnie. Każda strona okna widzi tylko jedną.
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
            half4 _Color;
            float4 _Srodek;
            half _Gotowa;
            UNITY_DECLARE_TEXCUBE(_Okolica);
            half4 _Okolica_HDR;
            struct Wejscie
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Dane
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                half3 normal : TEXCOORD1;
                UNITY_SHADOW_COORDS(2)
            };
            Dane vert(Wejscie v)
            {
                Dane o;
                UNITY_INITIALIZE_OUTPUT(Dane, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_SHADOW(o, v.uv);
                return o;
            }
            half4 frag(Dane i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float3 d = i.worldPos - _Srodek.xyz;
                half zew = step(0.0, dot(d,n));
                float3 r = reflect(-v, n);
                half3 okolica;
                UNITY_BRANCH
                if (_Gotowa * zew > 0.5h)
                {
                    // Przybliżenie paralaksy z punktem przecięcia na sferze otoczenia.
                    float b = dot(r, d);
                    float t = sqrt(max(0.0, b*b + 900.0 - dot(d,d))) - b;
                    float3 kierunek = d + r*max(0.0,t);
                    okolica = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(_Okolica,kierunek,0.85), _Okolica_HDR);
                }
                else
                {
                    // Nie wyświetlaj zewnętrznego podwórka jako wnętrza pokoju.
                    half3 niebo = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,r,0.85), unity_SpecCube0_HDR);
                    okolica = lerp(max(UNITY_LIGHTMODEL_AMBIENT.rgb,0.0h), niebo, zew);
                }
                // Szkło o n=1,5. Sumaryczne odbicie obu granic powietrze–szkło
                // uwzględnia wielokrotne odbicia wewnątrz cienkiej szyby.
                half q = 1.0h - saturate(dot(n,v));
                half f = 0.04h + 0.96h*q*q*q*q*q;
                half F = 2.0h*f/(1.0h+f);
                // Zachowaj krycie oryginału na wprost, w tym część odbitą.
                half barwa = saturate((_Color.a - 0.076923h) / 0.923077h) * (1.0h-F);
                UNITY_LIGHT_ATTENUATION(cien, i, i.worldPos);
                half3 l = _WorldSpaceLightPos0.xyz;
                half3 swiatlo = _LightColor0.rgb * (cien * zew * saturate(dot(n,l)));
                half blik = saturate(dot(r,l));
                blik *= blik; blik *= blik; blik *= blik; blik *= blik;
                blik *= blik; blik *= blik; blik *= blik; blik *= blik;
                half3 kolor = F * okolica + barwa * _Color.rgb *
                    (max(UNITY_LIGHTMODEL_AMBIENT.rgb,0.0h) + 0.48h * swiatlo);
                return half4(kolor + 0.8h*blik*swiatlo, F + barwa);
            }
            ENDCG
        }
    }
    Fallback Off
}
