// Skóra, ubrania, oczy, zęby, buty i naszywki pracowników. Skóra: światło wchodzi pod powierzchnię, czerwień rozchodzi się najdalej.
Shader "Braxhorn/ObsadaG/Cialo"
{
    Properties
    {
        _MainTex ("Kolor", 2D) = "white" {}
        _Color ("Barwa", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Wypukłość", 2D) = "bump" {}
        _Wypukle ("Siła wypukłości", Float) = 0
        _PolyskTex ("Szorstkość", 2D) = "white" {}
        _MaPolysk ("Szorstkość z mapy", Range(0,1)) = 0
        _Szorst ("Szorstkość", Range(0,1)) = .7
        _Metal ("Metal", Range(0,1)) = 0
        _Odbicie ("Odbicia", Range(0,1)) = .5
        _Skora ("Skóra", Range(0,1)) = 0
        _Meszek ("Meszek tkaniny", Range(0,1)) = 0
        _Cutoff ("Próg przezroczystości", Range(-1,1)) = -1
        _CienOd ("Cień powieki od", Float) = 9
        _CienDo ("Cień powieki do", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Strony", Float) = 2
    }
    CGINCLUDE
    #include "ObsadaG.cginc"
    half4 frag(v2f i, float strona : VFACE) : SV_Target
    {
        half4 c = tex2D(_MainTex, i.uv); clip(c.a - _Cutoff); half3 a = c.rgb * _Color.rgb; a *= lerp(1, .42, smoothstep(_CienOd, _CienDo, i.uv.y));
        half3 nt = UnpackScaleNormal(tex2D(_BumpMap, i.uv), _Wypukle); half3 ng = normalize(i.n) * (strona > 0 ? 1 : -1); half3 n = normalize(i.t * nt.x + i.b * nt.y + ng * max(nt.z, .001)); if (_Wypukle < .001) n = ng;
        half3 v = normalize(_WorldSpaceCameraPos.xyz - i.w), l = kierunekSwiatla(i.w); half s = lerp(_Szorst, tex2D(_PolyskTex, i.uv).r, _MaPolysk);
        UNITY_LIGHT_ATTENUATION(at, i, i.w); half3 sw = _LightColor0.rgb * at;
        half3 f0 = lerp(half3(.04, .04, .04) * (1 - .3 * _Skora), a, _Metal); half3 dyf = a * (1 - _Metal);
        half nl = dot(n, l); half3 zaw = _Skora * half3(.34, .12, .05) + .02; half3 lam = saturate((nl + zaw) / (1 + zaw)); lam = lerp(saturate(nl).xxx, lam, saturate(_Skora + .1));
        half3 h = normalize(l + v); half fre = pow(1 - saturate(dot(v, h)), 5);
        half3 wyn = dyf * sw * lam + (f0 + (1 - f0) * fre) * ggx(n, v, l, s) * saturate(nl) * sw * (_Odbicie * 2);
        half brzeg = 1 - saturate(dot(n, v)); half mesz = brzeg * brzeg * brzeg * _Meszek;
        #ifdef UNITY_PASS_FORWARDBASE
            half3 ns = normalize(lerp(n, ng, .55 * _Skora)); half3 oto = max(0, ShadeSH9(half4(ns, 1))) + i.ot; half3 wn = sala(ns, v) * _SalaGora.a;
            oto += wn; wyn += dyf * oto * lerp(half3(1,1,1), half3(1.06, .99, .95), _Skora) + a * half3(1, .34, .2) * oto * brzeg * brzeg * .22 * _Skora;
            half3 fr = f0 + (max(1 - s, f0) - f0) * pow(brzeg, 5); wyn += odbicie(i.w, v, n, s) * fr * _Odbicie; wyn += wn * fr * pow(1 - s, 2) * _Odbicie * 2;
            wyn += (oto + sw * .3) * mesz * (a * .6 + .03);
        #endif
        half4 o = half4(wyn, 1);
        #ifdef UNITY_PASS_FORWARDADD
            UNITY_APPLY_FOG_COLOR(i.fogCoord, o, half4(0,0,0,0));
        #else
            UNITY_APPLY_FOG(i.fogCoord, o);
        #endif
        return o;
    }
    ENDCG
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" }
        Cull [_Cull]
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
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
            Blend One One ZWrite Off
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
