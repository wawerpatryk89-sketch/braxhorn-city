// OBÓZ — postacie z Areny (Brax, Nyxa) ze STANDARDEM WYGLĄDU GRY (ZASADY 6.1, właściciel 18.11, 16:51: „Każda postać
// w grze… żadnych błysków świecących”; ustawienie „6 bez odblasku” z pokoju prób; 2.12.2026, 02:46: „co dotyczy każdej
// postaci… zero błyszczenia”): połysk 0,00, metaliczność 0, faktura ×1,3.
// Shader Areny (Assets/Oboz/Arena/Shaders/SourcePBR.shader) jest kopią 1:1 pilnowaną sumą SHA-256 i bierze połysk i metal
// wprost z mapy — dlatego obóz ma własny shader o tych samych nazwach tekstur plus trzy pokrętła standardu, UŻYTE
// w liczeniu światła (ZASADY 6.2). BraxObozActors podmienia shader na materiałach Braxa i Nyxy w scenie obozu.
Shader "Braxhorn/Oboz Postac Areny"
{
    Properties
    {
        _Color ("Source diffuse", Color) = (1,1,1,1)
        _MainTex ("Base color", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _MetallicGlossMap ("Metallic R / Smoothness A", 2D) = "white" {}
        _Gladkosc ("Polysk (standard gry: 0)", Range(0,1)) = 0
        _MetalMnoznik ("Metalicznosc (standard gry: 0)", Range(0,1)) = 0
        _SilaNormalnych ("Faktura, mapa normalnych (standard gry: 1.3)", Range(0,2)) = 1.3
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Culling", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _MetallicGlossMap;
        fixed4 _Color;
        half _Gladkosc, _MetalMnoznik, _SilaNormalnych;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 color = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            fixed4 packed = tex2D(_MetallicGlossMap, IN.uv_MainTex);
            o.Albedo = color.rgb;
            o.Alpha = 1;
            o.Metallic = packed.r * _MetalMnoznik;
            o.Smoothness = packed.a * _Gladkosc;
            fixed3 n = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex)); n.xy *= _SilaNormalnych;
            o.Normal = normalize(n) * (IN.facing >= 0 ? 1 : -1);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
