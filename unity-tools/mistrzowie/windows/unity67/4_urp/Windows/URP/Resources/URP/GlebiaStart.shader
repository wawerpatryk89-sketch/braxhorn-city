// GŁĘBIA NA START (właściciel 29.12.2026, 17:02: „klatek to musi być 50 w cięższych miejscach”). Przebieg głębi wie już, co jest na wierzchu, ale obraz zaczynał od pustej głębi i karta liczyła od nowa wszystkie warstwy liści.
// Ta kopia wpisuje gotową głębię przed rysowaniem: zasłonięte trójkąty karta odrzuca sama, całymi grupami, zanim ruszy liczenie światła. Obraz jest ten sam. Odsunięcie o dwie tysięczne: ten sam listek policzony drugi raz nie może przegrać sam ze sobą.
Shader "Hidden/Braxhorn/GlebiaStart"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Glebia"
            ZTest Always ZWrite On Cull Off ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment P
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float P(Varyings i) : SV_Depth { return LoadSceneDepth(uint2(i.positionCS.xy)) * .998; }      // w Unity na DX11 i DX12 bliżej znaczy większa liczba
            ENDHLSL
        }
    }
    Fallback Off
}
