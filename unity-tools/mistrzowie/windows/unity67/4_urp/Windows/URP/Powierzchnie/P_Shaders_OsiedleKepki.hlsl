#ifndef MM_CLAUDE_SHADERS_OSIEDLEKEPKI_SHADER
#define MM_CLAUDE_SHADERS_OSIEDLEKEPKI_SHADER
// Kwiaty i kępki (wzory ze starego shadera, światło liczy URP).
#define MM_PRZESWIT
#define MM_CIECIE
#define MM_WLASNE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_GroundTex); SAMPLER(sampler_GroundTex);
CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float _Cutoff;
    float _Ground;
    float4 _GroundColor;
    float4 _Dry;
    float _Tile;
    float _MacroTile;
    float _MacroMix;
    float _DryMix;
    float _Stripe;
    float _StripeMix;
    float _TipLight;
    float _Wind;
    float _FadeStart;
    float _FadeEnd;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _GroundTex_ST, _GroundTex_TexelSize;
CBUFFER_END
fixed3 GroundAt(float2 w)
        {
            float2 r = float2(w.x * .825 - w.y * .565, w.x * .565 + w.y * .825);
            fixed3 c = SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, r / _Tile).rgb;
            fixed3 c2 = SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, w / (_Tile * 2.7) + float2(.31, .77)).rgb;
            c = lerp(c, (c + c2) * .5, .35);
            fixed3 macro = SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, w / _MacroTile + float2(.37, .11)).rgb;
            c *= lerp(1, saturate(dot(macro, float3(.3, .59, .11)) * 2.2), _MacroMix);
            float dry = saturate((SAMPLE_TEXTURE2D(_GroundTex, sampler_GroundTex, w / (_MacroTile * 2.3) + float2(.71, .29)).g - .32) * 4);
            c = lerp(c, c * _Dry.rgb, dry * _DryMix);
            float stripe = step(.5, frac(w.x / (_Stripe * 2)));
            c *= 1 + (stripe - .5) * 2 * _StripeMix;
            return c * _GroundColor.rgb;
        } 
        struct Input { float2 uv_MainTex; float3 worldPos; float fade; float top; } ;
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 wp = mul(UNITY_MATRIX_M, v.vertex).xyz;
            float d = distance(wp.xz, _WorldSpaceCameraPos.xz);
            float f = saturate((d - _FadeStart) / max(_FadeEnd - _FadeStart, .01));
            float top = v.texcoord.y;
            float t = _Time.y;
            float sway = (sin(t * 1.9 + wp.x * .7 + wp.z * .45) + .5 * sin(t * 3.3 + wp.z * 1.3 + wp.x * .2)) * _Wind * top;
            v.vertex.x += sway; v.vertex.z += sway * .6;
            v.vertex.y -= top * f * .08;
            v.normal = float3(0, 1, 0);
            o.fade = f; o.top = top;
        } 
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv_MainTex);
            if (_Ground > .5)
            {
                float var = saturate(dot(c.rgb, float3(.3, .59, .11)) * 2.6);
                o.Albedo = GroundAt(IN.worldPos.xz) * lerp(.96, 1 + _TipLight, IN.top) * lerp(.9, 1.1, var);
            }
            else o.Albedo = c.rgb * _Color.rgb * lerp(.78, 1, IN.top);
            o.Alpha = c.a * (1 - IN.fade);
        }
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.; appdata_full v; v.vertex = float4(w.pos.xyz, 1.); v.tangent = w.tangent; v.normal = w.normal; v.texcoord = float4(w.uv0, 0., 0.); v.texcoord1 = float4(w.uv1, 0., 0.); v.texcoord2 = float4(w.uv2, 0., 0.); v.texcoord3 = w.zap3; v.color = w.kol;
    Input o = (Input)0; vert(v, o); wl1.x = o.fade; wl1.y = o.top;
    w.pos = v.vertex; w.tangent = v.tangent; w.normal = v.normal; w.uv0 = v.texcoord.xy; w.uv1 = v.texcoord1.xy; w.kol = v.color;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.worldPos = d.ws; IN.fade = d.wl1.x; IN.top = d.wl1.y;
    SurfaceOutput o = (SurfaceOutput)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.gladkosc = .12; s.zaciem = lerp(.35, 1., saturate(d.zap.y)); s.n = normalize(d.n); s.ciecie = o.Alpha - _Cutoff;
    s.przeswit = .3; s.owiniecie = .3;
}
float MMCiecie(MMDane d) { MMPow p = MMPusta(d); MMPowierzchnia(d, p); return p.ciecie; }
#endif
