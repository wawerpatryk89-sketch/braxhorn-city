// Włosy, brwi, broda i rzęsy: kosmyki na kartach. Dwa odblaski wzdłuż pasma (jasny i zabarwiony), miękkie krawędzie z wygładzania MSAA.
Shader "Braxhorn/ObsadaG/Wlosy"
{
    Properties
    {
        _MainTex ("Kosmyki", 2D) = "white" {}
        _Color ("Barwa", Color) = (1,1,1,1)
        _Cutoff ("Próg", Range(0,1)) = .36
        _Polysk ("Siła odblasku", Range(0,1)) = .35
        _Gestosc ("Zagęszczenie z daleka", Range(0,1)) = .25
    }
    CGINCLUDE
    #include "ObsadaG.cginc"
    float4 _MainTex_TexelSize; half _Polysk, _Gestosc;
    half krycie(float2 uv) { float2 d = max(abs(ddx(uv)), abs(ddy(uv))) * _MainTex_TexelSize.zw; float mip = max(0, log2(max(d.x, d.y))); return tex2D(_MainTex, uv).a * (1 + mip * _Gestosc); }
    half pasmo(half3 t, half3 h, half ostrosc) { half th = dot(t, h); return smoothstep(-1, 0, th) * pow(sqrt(max(0, 1 - th * th)), ostrosc); }
    half4 frag(v2f i) : SV_Target
    {
        half4 c = tex2D(_MainTex, i.uv); half al = krycie(i.uv); half kr = saturate((al - _Cutoff) / max(fwidth(al), 1e-3) + .5); clip(kr - .02);
        half3 a = c.rgb * _Color.rgb, n = normalize(i.n), t = normalize(i.b), v = normalize(_WorldSpaceCameraPos.xyz - i.w), l = kierunekSwiatla(i.w), h = normalize(l + v);
        UNITY_LIGHT_ATTENUATION(at, i, i.w); half3 sw = _LightColor0.rgb * at; half nl = dot(n, l), roz = saturate(nl * .68 + .32); half szum = c.g * 1.6 - .25;
        half p1 = pasmo(normalize(t + n * (-.10 + szum * .22)), h, 95), p2 = pasmo(normalize(t + n * (.16 + szum * .22)), h, 26);
        half3 wyn = a * sw * roz + sw * saturate(nl * .8 + .3) * _Polysk * (p1 * .28 + p2 * .85 * (a * 2.2 + .015)); half tyl = pow(saturate(dot(-v, l)), 4) * saturate(1 - abs(dot(n, v))); wyn += a * sw * tyl * 1.2;
        #ifdef UNITY_PASS_FORWARDBASE
            half3 wn = sala(n, v) * _SalaGora.a, oto = max(0, ShadeSH9(half4(n, 1))) + i.ot + wn; wyn += a * oto; half3 hg = normalize(half3(0, 1, 0) + v); wyn += (oto) * _Polysk * pasmo(normalize(t + n * (.05 + szum * .2)), hg, 34) * (a * 1.8 + .012);
        #endif
        half4 o = half4(wyn, 1);
        #ifdef UNITY_PASS_FORWARDADD
            UNITY_APPLY_FOG_COLOR(i.fogCoord, o, half4(0,0,0,0)); o.rgb *= kr; o.a = 1;
        #else
            UNITY_APPLY_FOG(i.fogCoord, o); o.a = kr;
        #endif
        return o;
    }
    ENDCG
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest+10" "IgnoreProjector"="True" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            AlphaToMask On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ForwardAdd" }
            Blend One One ZWrite Off ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #pragma multi_compile_fwdadd
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vc
            #pragma fragment fc
            #pragma target 3.0
            #pragma multi_compile_shadowcaster
            struct vs { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; };
            vs vc(appdata_base v) { vs o; o.uv = TRANSFORM_TEX(v.texcoord, _MainTex); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 fc(vs i) : SV_Target { clip(tex2D(_MainTex, i.uv).a - _Cutoff); SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
