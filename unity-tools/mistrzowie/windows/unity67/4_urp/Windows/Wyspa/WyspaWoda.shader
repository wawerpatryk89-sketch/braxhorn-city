// JEZIORA, RZEKA, POTOKI I WODOSPADY WYSPY (właściciel 26.12, 20:24: „woda naturalna, cząsteczki”): przezroczysta, widać dno, odbija drzewa, skały i niebo, płynie.
Shader "Braxhorn/WyspaWoda"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Obraz (wodospad, piana)", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Zmarszczki (RGB)", 2D) = "gray" {}
        _Typ ("0 jezioro, 1 rzeka, 2 wodospad, 3 piana", Float) = 0
        _Barwa ("Barwa wody (liniowo)", Vector) = (.020,.150,.140,1)
        _Pochlanianie ("Pochłanianie na j.", Vector) = (.75,.17,.15,0)
        _Metnosc ("Mętność na j.", Float) = .20
        _Fala ("Siła zmarszczek", Float) = .5
        _Plyn ("Prędkość", Float) = .45
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex W
            #pragma fragment P
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/MMPodstawa.hlsl"
            #include "Assets/Mistrzowie/MM127Doba.cginc"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Barwa, _Pochlanianie; float _Typ, _Metnosc, _Fala, _Plyn;
            CBUFFER_END
            struct We { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Wy { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float oko : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Wy W(We v) { Wy o = (Wy)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.ws = TransformObjectToWorld(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; o.cs = TransformWorldToHClip(o.ws); o.oko = o.cs.w; return o; }
            float2 Zm(float2 p) { return SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, p).xy * 2. - 1.; }
            float3 Niebo(float3 r) { r = normalize(float3(r.x, max(r.y, .02), r.z)); float3 c = MM127Niebo(float3(.35, .5, .75), r); return c; }
            // odbicie tego, co stoi nad wodą: promień idzie po obrazie i zatrzymuje się na drzewie albo skale
            float4 Lustro(float3 ws, float3 r, float szum)
            {
                float s = .25 + szum * .35; float3 p = ws; [loop] for (int i = 0; i < 30; i++)
                {
                    p += r * s; float4 c = TransformWorldToHClip(p); if (c.w < .05) return 0; float2 q = c.xy / c.w * .5 + .5;
                    #if UNITY_UV_STARTS_AT_TOP
                    q.y = 1. - q.y;
                    #endif
                    if (any(q < .002) || any(q > .998)) return 0; float z = LinearEyeDepth(SampleSceneDepth(q), _ZBufferParams), ro = c.w - z;
                    if (ro > 0. && ro < s * 1.6 + .5) { float2 b = saturate(min(q, 1. - q) * 9.); return float4(SampleSceneColor(q), b.x * b.y * (1. - smoothstep(20., 29., (float)i))); } s *= 1.17;
                }
                return 0;
            }
            float4 P(Wy i, bool przod : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float2 scr = i.cs.xy / _ScaledScreenParams.xy; float3 V = GetWorldSpaceNormalizeViewDir(i.ws); float t = _Time.y, odl = distance(i.ws, _WorldSpaceCameraPos), zd = LinearEyeDepth(SampleSceneDepth(scr), _ZBufferParams), gr = max(zd - i.oko, 0.);
                Light sl = GetMainLight(TransformWorldToShadowCoord(i.ws)); float cien = sl.shadowAttenuation; float3 L = sl.direction, slo = sl.color, amb = SampleSH(float3(0, 1, 0)); float4 wy;
                if (_Typ > 1.5)
                {
                    // spadająca woda i kipiel: trzy smugi z różną prędkością, światło jak na pianie
                    float2 u = i.uv; float a, k;
                    if (_Typ < 2.5) { float3 A = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u + float2(0, t * _Plyn)).rga, B = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u * float2(1.7, .8) + float2(.37, t * _Plyn * 1.38)).rga, C = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u * float2(.6, .45) + float2(.71, t * _Plyn * .8)).rga; a = saturate(A.z * .75 + B.z * .55 * A.z + C.z * .35); k = saturate(.62 + .5 * (A.x * .5 + B.x * .5) * (.5 + C.z * .5)); a *= .55 + .45 * smoothstep(.2, .7, BraxSzum(i.ws.xz * 1.3 + float2(0, i.ws.y * .35 + t * 3.1))); }
                    else { float2 p = i.ws.xz; float A = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, p * .16 + t * float2(.03, .02)).a, B = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, p * .29 - t * float2(.04, .035)).a; float ob = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u).a, puls = BraxSzum(p * .7 + t * float2(.5, .8)); a = ob * saturate(A * B * 1.7 + puls * .55); k = .92; }
                    a *= smoothstep(0., .45, gr) * .92; float3 c = k * (slo * cien * (.45 + .4 * saturate(L.y)) * .32 + amb * .85); c = BlendDistanceFog(c, i.cs); return float4(c * GetPreExposureMultiplier(), a);
                }
                if (V.y < 0.) { float2 zz = Zm(i.ws.xz * .09 + t * .03) * .02; float3 sc = SampleSceneColor(scr + zz) / max(GetPreExposureMultiplier(), 1e-4); return float4(lerp(sc, _Barwa.rgb * (slo * .25 + amb), .45) * GetPreExposureMultiplier(), 1.); }      // spod wody
                float2 p = i.ws.xz, pl = _Typ > .5 ? normalize(float2(ddy(i.uv.y) * ddx(p.x) - ddx(i.uv.y) * ddy(p.x), 1e-4)) * 0. : 0.; float bl = saturate(1. - odl / 140.);
                float2 z; if (_Typ > .5) { float2 u = i.uv; z = Zm(u * float2(1., .6) + float2(0, t * _Plyn * .32)) * .6 + Zm(u * float2(2.3, 1.4) + float2(.3, t * _Plyn * .55)) * .45 * bl + Zm(p * .21 + t * .05) * .3; }
                else z = Zm(p * .055 + t * float2(.012, .009)) * .5 + Zm(p.yx * .13 - t * float2(.016, .021)) * .4 * (.4 + .6 * bl) + Zm(p * .41 + t * float2(.035, -.028)) * .28 * bl;
                float wi = _Fala * lerp(.55, 1.9, saturate(_BraxPogoda.z)); 
                #ifndef BRAX_BEZ_KREGOW
                if (_BraxPogoda.y > .02 && odl < 26.) z += (BraxKregi(p * 5., t * 2.3) + BraxKregi(p * 9. + 3.7, t * 2.9)) * .8 * saturate(1. - odl / 26.);
                #endif
                float3 N = normalize(float3(z.x * wi * .22, 1., z.y * wi * .22));
                float gl = gr * saturate(abs(V.y) * odl / max(i.oko, .1)); float2 q = scr + N.xz * float2(.10, .06) * saturate(gr * .5) * saturate(6. / max(odl, 1.)) * 2.; float zq = LinearEyeDepth(SampleSceneDepth(q), _ZBufferParams); if (zq < i.oko) { q = scr; zq = zd; } float dr = max(zq - i.oko, 0.);
                float3 T = exp(-_Pochlanianie.rgb * dr), dno = SampleSceneColor(q) / max(GetPreExposureMultiplier(), 1e-4); float mu = 1. - exp(-_Metnosc * dr); float3 roz = _Barwa.rgb * (slo * saturate(L.y) * lerp(.35, 1., cien) * .32 + amb);
                float3 c = lerp(dno * T, roz, mu); float F = .02 + .98 * pow(1. - saturate(dot(N, V)), 5.); float3 r = reflect(-V, N); r.y = abs(r.y); float3 ni = Niebo(r); float4 lu = Lustro(i.ws, r, InterleavedGradientNoise(i.cs.xy, 0)); ni = lerp(ni, lu.rgb / max(GetPreExposureMultiplier(), 1e-4), lu.a); c = lerp(c, ni, F * .92);
                float3 H = normalize(L + V); float bs = pow(saturate(dot(N, H)), 700.) * 7. + pow(saturate(dot(N, H)), 90.) * .10; c += slo * bs * cien * .32;
                float br = smoothstep(.30, .02, gl), sz = BraxSzum(p * 2.3 + t * .25) * .6 + BraxSzum(p * 6.1 - t * .4) * .4; float pi = br * smoothstep(.42, .68, sz) * .55; if (_Typ > .5) pi = max(pi, smoothstep(.62, .85, length(z) * .8 + sz * .35) * .35); c = lerp(c, (slo * .28 * lerp(.4, 1., cien) + amb) * .9, pi);
                wy = float4(BlendDistanceFog(c, i.cs) * GetPreExposureMultiplier(), smoothstep(0., .07, gl)); return wy;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
