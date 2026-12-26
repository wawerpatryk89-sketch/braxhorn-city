#ifndef MM_CLAUDE_SHADERS_OSIEDLEKEPYINST_SHADER
#define MM_CLAUDE_SHADERS_OSIEDLEKEPYINST_SHADER
// Kępy trawy (wzory ze starego shadera, światło liczy URP).
#define MM_PRZESWIT
#define MM_CIECIE
#define MM_WLASNE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_GroundTex); SAMPLER(sampler_GroundTex);
CBUFFER_START(UnityPerMaterial)
    float _Cutoff;
    float4 _TipTint;
    float4 _GroundTint;
    float _Tile;
    float _MacroTile;
    float _MacroMix;
    float _MacroMean;
    float4 _Dry;
    float _DryMix;
    float _DryMean;
    float _DryThr;
    float _DryGain;
    float _Stripe;
    float _StripeMix;
    float _BaseAO;
    float _Wind;
    float _Near;
    float _Mid;
    float _Far;
    float _NearL;
    float _MidL;
    float _FarL;
    float _LakaH;
    float4 _C0;
    float4 _C1;
    float4 _C2;
    float4 _C3;
    float4 _C4;
    float _Cells;
    float _AtlasAspect;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _GroundTex_ST, _GroundTex_TexelSize;
CBUFFER_END
struct Input { float2 cardUV; float3 ground; float h; } ;   
        float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); } 
        float3 GroundAt(float2 w)
        {
            const float L = 4;
            float2 rr = float2(w.x * .825 - w.y * .565, w.x * .565 + w.y * .825);
            float3 c = MMLod(_GroundTex, sampler_GroundTex, float4(rr / _Tile, 0, L)).rgb;
            float3 c2 = MMLod(_GroundTex, sampler_GroundTex, float4(w / (_Tile * 2.7) + float2(.31, .77), 0, L)).rgb;
            c = lerp(c, (c + c2) * .5, .35);
            float lum = dot(MMLod(_GroundTex, sampler_GroundTex, float4(w / _MacroTile + float2(.37, .11), 0, L)).rgb, float3(.3, .59, .11));
            c *= 1 + (min(lum / _MacroMean, 2.5) - 1) * _MacroMix;
            float dry = saturate((MMLod(_GroundTex, sampler_GroundTex, float4(w / (_MacroTile * 2.3) + float2(.71, .29), 0, L)).g / _DryMean - _DryThr) * _DryGain);
            c = lerp(c, c * _Dry.rgb, dry * _DryMix);
            c *= 1 + (step(.5, frac(w.x / (_Stripe * 2))) - .5) * 2 * _StripeMix;
            return c * _GroundTint.rgb;
        } 
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 root = mul(UNITY_MATRIX_M, float4(0, 0, 0, 1)).xyz;
            float pick = Hash(root.xz), rank = Hash(root.zx + 17.31);
            float c = floor(pick * _Cells * .9999);
            float4 r = c < .5 ? _C0 : c < 1.5 ? _C1 : c < 2.5 ? _C2 : c < 3.5 ? _C3 : _C4;
            float aspect = r.z / max(r.w, 1e-4) * _AtlasAspect;
            v.vertex.xz *= aspect;
            float sc = max(length(UNITY_MATRIX_M._m00_m10_m20), 1e-3);
            bool laka = sc > _LakaH;
            float n0 = laka ? _NearL : _Near, n1 = laka ? _MidL : _Mid, n2 = laka ? _FarL : _Far;
            float d = distance(root.xz, _WorldSpaceCameraPos.xz);
            float dens = d < n0 ? 1 : d < n1 ? lerp(1, .5, (d - n0) / (n1 - n0)) : lerp(.5, 0, saturate((d - n1) / (n2 - n1)));
            float grow = saturate((dens - rank) / .08);
            float t = v.texcoord.y;
            v.vertex.y *= grow;
            float sway = laka ? (sin(_Time.y * 1.7 + root.x * .6 + root.z * .4) + .5 * sin(_Time.y * 3.1 + root.z * 1.1)) * _Wind / sc * t * t : 0;
            v.vertex.x += sway; v.vertex.z += sway * .6;
            v.normal = normalize(mul(float3(0, 1, 0), (float3x3)UNITY_MATRIX_M));   
            o.cardUV = r.xy + v.texcoord.xy * r.zw;
            #if !defined(UNITY_PASS_SHADOWCASTER)
            o.ground = GroundAt(root.xz);   
            #endif
            o.h = t;
        } 
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.cardUV);
            float3 ground = IN.ground;
            float3 card = c.rgb * _TipTint.rgb;
            float k = smoothstep(0, .55, IN.h);
            o.Albedo = lerp(ground, card, k) * lerp(_BaseAO, 1, smoothstep(0, .35, IN.h));
            o.Metallic = 0; o.Smoothness = .08; o.Alpha = c.a;
        }
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.; appdata_full v; v.vertex = float4(w.pos.xyz, 1.); v.tangent = w.tangent; v.normal = w.normal; v.texcoord = float4(w.uv0, 0., 0.); v.texcoord1 = float4(w.uv1, 0., 0.); v.texcoord2 = float4(w.uv2, 0., 0.); v.texcoord3 = w.zap3; v.color = w.kol;
    Input o = (Input)0; vert(v, o); wl1.xy = o.cardUV; wl2.xyz = o.ground; wl2.w = o.h;
    w.pos = v.vertex; w.tangent = v.tangent; w.normal = v.normal; w.uv0 = v.texcoord.xy; w.uv1 = v.texcoord1.xy; w.kol = v.color;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.cardUV = d.wl1.xy; IN.ground = d.wl2.xyz; IN.h = d.wl2.w;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = normalize(d.n); s.ciecie = o.Alpha - _Cutoff;
    s.przeswit = .35; s.owiniecie = .3;
}
float MMCiecie(MMDane d) { MMPow p = MMPusta(d); MMPowierzchnia(d, p); return p.ciecie; }
#endif
