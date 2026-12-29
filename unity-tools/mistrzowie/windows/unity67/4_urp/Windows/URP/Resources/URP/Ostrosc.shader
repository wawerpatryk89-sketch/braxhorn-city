// OSTROŚĆ OBRAZU (właściciel 29.12.2026, 01:36: „ostrość, jakość”). Wygładzanie krawędzi (DLSS) lekko zmiękcza liście i faktury; tu wraca szczegół, ale bez białych i czarnych obwódek: wynik nie wychodzi poza jasność sąsiadów (metoda RCAS).
Shader "Hidden/Braxhorn/Ostrosc"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Ostrosc" ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment P
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float _Ostrosc;
            float3 Z(int2 p, int2 m) { return sqrt(saturate(LOAD_TEXTURE2D_X(_BlitTexture, clamp(p, 0, m - 1)).rgb)); }
            float4 P(Varyings i) : SV_Target
            {
                int2 m = int2(_BlitTexture_TexelSize.zw), p = int2(i.texcoord * m); float3 e = Z(p, m), b = Z(p + int2(0, -1), m), d = Z(p + int2(-1, 0), m), f = Z(p + int2(1, 0), m), h = Z(p + int2(0, 1), m);
                float3 mn = min(min(b, d), min(f, h)), mx = max(max(b, d), max(f, h)); float3 a1 = min(mn, e) / (4. * mx + 1e-4), a2 = (1. - max(mx, e)) / (4. * mn - 4. - 1e-4); float3 l3 = max(-a1, a2);
                // ostrzej tylko z bliska: niebo, chmury i daleka strzecha dostawały z wyostrzania kropki (właściciel 29.12.2026, 14:30, zdjęcia)
                float od = LinearEyeDepth(SampleSceneDepth(i.texcoord), _ZBufferParams), si = _Ostrosc * (1. - smoothstep(9., 34., od)); if (si < .004) return float4(e * e, 1.);
                // drobne ziarno zostaje w spokoju: dopiero wyraźna krawędź jest wyostrzana
                float roz = max(mx.g - mn.g, abs(e.g - (b.g + d.g + f.g + h.g) * .25)); si *= smoothstep(.012, .05, roz);
                float l = max(-.1875, min(max(l3.r, max(l3.g, l3.b)), 0.)) * si;
                float3 c = (l * (b + d + f + h) + e) / (4. * l + 1.); return float4(c * c, 1.);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
