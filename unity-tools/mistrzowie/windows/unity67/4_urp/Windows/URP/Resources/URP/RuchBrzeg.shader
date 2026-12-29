// RUCH NA KRAWĘDZI (właściciel 29.12.2026, 15:09: „wszystko pomazane”): piksel tuż przy brzegu Braxa ma jego kolor, ale ruch tła, więc zostawał na ekranie jako cienki kontur. Każdy piksel bierze ruch z najbliższego kamerze punktu w sąsiedztwie 7×7 (3×3 nie wystarczało: DLSS rozmywa brzeg o piksel dalej, niż sięga sylwetka; sprawdzone w grze 15:32).
Shader "Hidden/Braxhorn/RuchBrzeg"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            Name "Brzeg"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment P
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float2 P(Varyings i) : SV_Target
            {
                int2 m = int2(_BlitTexture_TexelSize.zw), p = int2(i.texcoord * m), n = p; float naj = LoadSceneDepth(p);
                [unroll] for (int y = -3; y <= 3; y++) [unroll] for (int x = -3; x <= 3; x++) { int2 q = clamp(p + int2(x, y), 0, m - 1); float g = LoadSceneDepth(q); if (g > naj) { naj = g; n = q; } }      // w Unity na DX11 bliżej znaczy większa głębia
                return LOAD_TEXTURE2D_X(_BlitTexture, n).xy;
            }
            ENDHLSL
        }
        Pass
        {
            Name "Kopia"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment P
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float2 P(Varyings i) : SV_Target { return LOAD_TEXTURE2D_X(_BlitTexture, int2(i.texcoord * _BlitTexture_TexelSize.zw)).xy; }
            ENDHLSL
        }
    }
    Fallback Off
}
