#ifndef MM_CLAUDE_SHADERS_OSIEDLEWODA_SHADER
#define MM_CLAUDE_SHADERS_OSIEDLEWODA_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float4 _Shallow;
    float _Gloss;
    float _Wave;
    float _Scale;
    float _Speed;
CBUFFER_END
struct Input { float3 worldPos; float3 viewDir; } ;
        float2 Wave(float2 p, float2 dir, float freq, float speed, float t)
        {
            float ph = dot(p, dir) * freq + t * speed;
            return dir * freq * cos(ph);
        } 
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 p = IN.worldPos.xz * _Scale; float t = _Time.y * _Speed;
            float2 g = Wave(p, float2(.80, .60), 1.0, 1.3, t) * .50
                     + Wave(p, float2(-.45, .89), 1.7, 1.9, t) * .30
                     + Wave(p, float2(.97, -.24), 2.9, 2.6, t) * .14
                     + Wave(p, float2(-.70, -.71), 4.3, 3.4, t) * .07;
            float3 n = normalize(float3(-g.x * _Wave * .12, -g.y * _Wave * .12, 1));
            o.Normal = n;
            float facing = saturate(dot(normalize(IN.viewDir), n));
            o.Albedo = lerp(_Color.rgb, _Shallow.rgb, facing * facing);
            o.Smoothness = _Gloss; o.Metallic = 0; o.Alpha = 1;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.worldPos = d.ws; IN.viewDir = MMWidTS(d);
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
