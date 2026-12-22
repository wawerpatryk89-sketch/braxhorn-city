// RESTAURACJA MARINA V3 — wszystko, co stoi: światło 136 lamp wypalone w kolorze wierzchołków (rgb = √natężenia, a = widoczność nieba),
// słońce, niebo i odbicia z gry. Lampy świecą mocniej o zachodzie i w nocy (zegar BraxChampionsNiebo: _MM127Doba).
Shader "Braxhorn/Restauracja/Material"
{
    Properties
    {
        _MainTex ("Kolor", 2D) = "white" {}
        _Color ("Barwa", Color) = (1,1,1,1)
        _MR ("Szorstkość G, metal B", 2D) = "white" {}
        _Szorst ("Szorstkość", Range(0,1)) = 1
        _Metal ("Metal", Range(0,1)) = 0
        [Normal] _BumpMap ("Wypukłość", 2D) = "bump" {}
        _BumpScale ("Siła wypukłości", Float) = 1
        _Swiatlo ("Świecenie", 2D) = "black" {}
        _Swiecenie ("Moc świecenia", Float) = 0
        _Lampy ("Moc wypalonych lamp", Float) = 17
        _Meszek ("Połysk tkaniny", Color) = (0,0,0,1)
        _Cutoff ("Próg liści", Range(0,1)) = .4
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Strony", Float) = 2
        [Toggle] _A2C ("Miękkie krawędzie", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        AlphaToMask [_A2C]
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows noforwardadd addshadow keepalpha nolightmap nodynlightmap
        #pragma target 3.5
        #pragma shader_feature_local _WYPUKLE
        #pragma shader_feature_local _LISCIE
        #pragma shader_feature_local _TKANINA
        sampler2D _MainTex, _MR, _BumpMap, _Swiatlo;
        half4 _Color, _Meszek; half _Szorst, _Metal, _BumpScale, _Swiecenie, _Lampy, _Cutoff;
        half4 _MM127Doba;                                              // blask, otoczenie, złota godzina, noc
        struct Input { float2 uv_MainTex; float4 color : COLOR; float3 viewDir; fixed facing : VFACE; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            #if _LISCIE
                clip(c.a - _Cutoff * .5);
                o.Alpha = saturate((c.a - _Cutoff) / max(fwidth(c.a), 1e-3) + .5);
            #else
                o.Alpha = 1;
            #endif
            half3 m = tex2D(_MR, IN.uv_MainTex).rgb;
            half3 n = half3(0,0,1);
            #if _WYPUKLE
                n = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            #endif
            n.z *= IN.facing > 0 ? 1 : -1;
            o.Normal = n;
            half metal = m.b * _Metal;
            half3 lampy = IN.color.rgb * IN.color.rgb * _Lampy * lerp(.72, 1.1, saturate(max(_MM127Doba.z, _MM127Doba.w)));
            lampy = lampy * (1 + lampy * .06) / (1 + lampy * .42);     // jasne miejsca łagodnie, bez wypalonych plam
            half3 baza = c.rgb;
            #if _TKANINA
                half brzeg = 1 - saturate(dot(normalize(IN.viewDir), n)); baza += _Meszek.rgb * brzeg * brzeg * brzeg;
            #endif
            o.Albedo = c.rgb;
            o.Metallic = metal;
            o.Smoothness = 1 - saturate(m.g * _Szorst);
            o.Occlusion = lerp(.22, 1, IN.color.a);
            o.Emission = baza * lampy * lerp(1, .8, metal) + tex2D(_Swiatlo, IN.uv_MainTex).rgb * _Swiecenie;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
