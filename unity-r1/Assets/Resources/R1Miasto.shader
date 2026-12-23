// Nowe Miasto R1: jeden shader na całe miasto. Tekstury w tablicach (2 wspólne + 2 sektora), dane materiału w teksturze,
// dlatego cały sektor rysuje się jednym wywołaniem. _Daleko: sama barwa materiału, bez tekstur.
Shader "R1/Miasto"
{
    Properties
    {
        [NoScaleOffset] _A0("wspólne 512", 2DArray) = "" {}
        [NoScaleOffset] _A1("wspólne 1024", 2DArray) = "" {}
        [NoScaleOffset] _A2("sektor 512", 2DArray) = "" {}
        [NoScaleOffset] _A3("sektor 1024", 2DArray) = "" {}
        [HideInInspector] _Src("", Float) = 1
        [HideInInspector] _Dst("", Float) = 0
        [HideInInspector] _ZW("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend [_Src] [_Dst]
            ZWrite [_ZW]
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _DALEKO
            #pragma multi_compile_local _ _WYCINANE _SZKLO
            #include "UnityCG.cginc"
            UNITY_DECLARE_TEX2DARRAY(_A0); UNITY_DECLARE_TEX2DARRAY(_A1); UNITY_DECLARE_TEX2DARRAY(_A2); UNITY_DECLARE_TEX2DARRAY(_A3);
            sampler2D_float _R1Mat; float4 _R1MatRozm;      // 1/w, 1/h, w, h
            half4 _R1Slonce, _R1Niebo, _R1Ziemia, _R1Lampa; float4 _R1Kier, _R1LampaPoz;
            struct we { float4 v : POSITION; half4 n : NORMAL; float2 uv : TEXCOORD0; float2 m : TEXCOORD1; };
            struct wy { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half3 sw : TEXCOORD1; half4 kol : COLOR0; half3 emi : COLOR1; nointerpolation float2 w : TEXCOORD2; float3 ws : TEXCOORD3; half3 nn : TEXCOORD4; half2 pol : TEXCOORD5; };
            float4 Mat(float i, float k) { return tex2Dlod(_R1Mat, float4((k + .5) * _R1MatRozm.x, (i + .5) * _R1MatRozm.y, 0, 0)); }
            wy vert(we v)
            {
                wy o; o.p = UnityObjectToClipPos(v.v); o.uv = v.uv; o.ws = mul(unity_ObjectToWorld, v.v).xyz;
                float i = round(v.m.x * 65535.0), s = round(v.m.y * 65535.0);
                float4 a = Mat(i, 0), b = Mat(i, 1);            // a: kolor + alfa, b: emisja + szorstkość
                o.kol = a; o.emi = b.rgb; o.pol = half2(1 - b.a, Mat(i, 2).x);
                #ifdef _DALEKO
                    o.kol.rgb *= Mat(i, 3).rgb;
                #endif
                float kl = floor(s / 16384.0); o.w = s > 65534.5 ? float2(-1, 0) : float2(kl, s - kl * 16384.0);
                o.nn = UnityObjectToWorldNormal(v.n.xyz); o.sw = 0;
                return o;
            }
            half4 frag(wy i, fixed front : VFACE) : SV_Target
            {
                half4 t = half4(1, 1, 1, 1);
                #ifndef _DALEKO
                    float2 dx = ddx(i.uv), dy = ddy(i.uv); float3 q = float3(i.uv, i.w.y);
                    UNITY_BRANCH if (i.w.x > 2.5) t = UNITY_SAMPLE_TEX2DARRAY_GRAD(_A3, q, dx, dy);
                    else UNITY_BRANCH if (i.w.x > 1.5) t = UNITY_SAMPLE_TEX2DARRAY_GRAD(_A2, q, dx, dy);
                    else UNITY_BRANCH if (i.w.x > .5) t = UNITY_SAMPLE_TEX2DARRAY_GRAD(_A1, q, dx, dy);
                    else UNITY_BRANCH if (i.w.x > -.5) t = UNITY_SAMPLE_TEX2DARRAY_GRAD(_A0, q, dx, dy);
                #endif
                #ifdef _WYCINANE
                    clip(t.a - .45);
                #endif
                half3 n = normalize(i.nn) * (front > 0 ? 1 : -1);
                half3 b = t.rgb * i.kol.rgb;
                half nl = saturate(dot(n, _R1Kier.xyz));
                half3 sw = _R1Slonce.rgb * nl + lerp(_R1Ziemia.rgb, _R1Niebo.rgb, n.y * .5 + .5);
                float3 dl = _R1LampaPoz.xyz - i.ws; float d2 = dot(dl, dl);
                sw += _R1Lampa.rgb * (saturate(1 - d2 * _R1LampaPoz.w) * saturate(dot(n, dl * rsqrt(max(d2, .01))) * .6 + .4));
                half3 V = normalize(_WorldSpaceCameraPos - i.ws), H = normalize(V + _R1Kier.xyz);
                half sp = pow(saturate(dot(n, H)), 8 + 90 * i.pol.x) * i.pol.x * i.pol.x * nl * .55;
                half3 k = b * sw + sp * _R1Slonce.rgb * lerp(half3(1,1,1), b, i.pol.y) + i.emi * t.rgb;
                #ifdef _SZKLO
                    half f = pow(1 - saturate(dot(n, V)), 4);
                    return half4(k + _R1Niebo.rgb * f * .5, saturate(i.kol.a * t.a + f * .4));
                #endif
                return half4(k, 1);
            }
            ENDCG
        }
    }
}
