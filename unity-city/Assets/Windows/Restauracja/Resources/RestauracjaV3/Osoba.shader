// Załoga: skóra, stroje i włosy w świetle miejsca, w którym ktoś stoi (sześć kierunków policzonych razem z lampami), plus słońce i odbicia z gry.
Shader "Braxhorn/Restauracja/Osoba"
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
        _Skora ("Skóra", Range(0,1)) = 0
        _Lampy ("Moc lamp", Float) = .28
        _Cutoff ("Próg", Range(0,1)) = .4
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Strony", Float) = 2
        [Toggle] _A2C ("Miękkie krawędzie", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" }
        Cull [_Cull]
        AlphaToMask [_A2C]
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows noforwardadd addshadow keepalpha nolightmap nodynlightmap
        #pragma target 3.5
        #pragma shader_feature_local _WYPUKLE
        #pragma shader_feature_local _WLOSY
        #pragma shader_feature_local _LISCIE
        sampler2D _MainTex, _MR, _BumpMap;
        half4 _Color; half _Szorst, _Metal, _BumpScale, _Skora, _Lampy, _Cutoff;
        half4 _L0, _L1, _L2, _L3, _L4, _L5;                             // +X −X +Z −Z +Y −Y świata; a = widoczność nieba
        half4 _MM127Doba;
        struct Input { float2 uv_MainTex; float4 color : COLOR; float3 worldNormal; float3 viewDir; INTERNAL_DATA };
        half4 kostka(half3 n) { half3 q = n * n; return q.x * (n.x > 0 ? _L0 : _L1) + q.z * (n.z > 0 ? _L2 : _L3) + q.y * (n.y > 0 ? _L4 : _L5); }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half4 c = tex2D(_MainTex, IN.uv_MainTex);
            #if _WLOSY
                clip(c.a - _Cutoff * .5); o.Alpha = saturate((c.a - _Cutoff) / max(fwidth(c.a), 1e-3) + .5);
                c.rgb *= _Color.rgb * (.55 + IN.color.r * .9);
            #elif _LISCIE
                clip(c.a - _Cutoff * .5); o.Alpha = saturate((c.a - _Cutoff) / max(fwidth(c.a), 1e-3) + .5); c.rgb *= _Color.rgb;
            #else
                c.rgb *= _Color.rgb; o.Alpha = 1;
            #endif
            half3 nt = half3(0,0,1);
            #if _WYPUKLE
                nt = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            #endif
            o.Normal = nt;
            half3 n = WorldNormalVector(IN, nt), ng = WorldNormalVector(IN, half3(0,0,1));
            half4 k = kostka(n), g = kostka(ng);
            // skóra: światło wchodzi pod powierzchnię, czerwień rozchodzi się najszerzej
            half3 lampy = lerp(k.rgb, half3(lerp(k.r, g.r, .75), lerp(k.g, g.g, .4), k.b), _Skora) * _Lampy;
            lampy *= lerp(.8, 1.1, saturate(max(_MM127Doba.z, _MM127Doba.w))); lampy = lampy * (1 + lampy * .06) / (1 + lampy * .42);
            half3 m = tex2D(_MR, IN.uv_MainTex).rgb; half metal = m.b * _Metal;
            half brzeg = 1 - saturate(dot(normalize(IN.viewDir), nt));
            half3 e = c.rgb * lampy * lerp(1, .8, metal) + c.rgb * half3(1,.35,.2) * lampy * _Skora * brzeg * brzeg * .35;
            #if _WLOSY
                e += lampy * pow(1 - abs(dot(normalize(IN.viewDir), nt)), 2) * _Color.rgb * .9 + lampy * .018 * pow(saturate(1 - brzeg), 8);
            #endif
            o.Albedo = c.rgb; o.Metallic = metal; o.Smoothness = 1 - saturate(m.g * _Szorst); o.Occlusion = lerp(.22, 1, g.a); o.Emission = e;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
