#ifndef MM_CLAUDE_SHADERS_ULICEOKNO_SHADER
#define MM_CLAUDE_SHADERS_ULICEOKNO_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_Rooms); SAMPLER(sampler_Rooms);
CBUFFER_START(UnityPerMaterial)
    float _Variant;
    float _Variants;
    float _CellW;
    float _OffsetU;
    float _CellH;
    float _Floor0;
    float _Depth;
    float _RoomLight;
    float4 _Tint;
    float _Gloss;
    float _Curtains;
    float4 _Rooms_ST, _Rooms_TexelSize;
CBUFFER_END
struct Input { float3 worldPos; float3 worldNormal; } ;
        float Hash(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); } 
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = IN.worldNormal;
            float3 N = abs(n.x) > abs(n.z) ? float3(sign(n.x), 0, 0) : float3(0, 0, sign(n.z));
            float3 T = float3(N.z, 0, -N.x);
            float3 V = normalize(IN.worldPos - _WorldSpaceCameraPos);
            float u = (dot(IN.worldPos, T) - _OffsetU) / _CellW, v = (IN.worldPos.y - _Floor0) / _CellH;
            float cu = floor(u), cv = floor(v);
            float3 p = float3(frac(u), frac(v), 0);
            float3 rd = float3(dot(V, T) / _CellW, V.y / _CellH, max(dot(V, -N) / _Depth, 1e-3));
            float tx = rd.x > 0 ? (1 - p.x) / rd.x : -p.x / min(rd.x, -1e-5);
            float ty = rd.y > 0 ? (1 - p.y) / rd.y : -p.y / min(rd.y, -1e-5);
            float tz = 1 / rd.z;
            float t = min(min(tx, ty), tz);
            float3 h = saturate(p + rd * t);
            float id = Hash(float3(cu, cv, floor(dot(IN.worldPos, N) * 2)));
            float3 wallC = lerp(float3(.87, .84, .79), float3(.80, .84, .87), frac(id * 7.31));
            wallC = lerp(wallC, float3(.89, .83, .74), step(.72, frac(id * 13.7)));
            float lod = clamp(log2(distance(IN.worldPos, _WorldSpaceCameraPos) * .3), 0, 6);
            float3 col;
            if (t == tz)
            {
                float k = _Variant + floor(id * _Variants * .9999);
                float2 tile = float2(fmod(k, 4), floor(k / 4));
                float2 uv = float2((tile.x + h.x) * .25, 1 - (tile.y + 1 - h.y) * .5);
                float4 a = MMLod(_Rooms, sampler_Rooms, float4(uv, 0, lod));
                col = lerp(wallC, a.rgb, a.a) * .93;
            }
            else if (t == tx)
            {
                col = wallC * .8;
            }
            else if (rd.y < 0)
            {
                float row = floor(h.z * 3);
                float pk = h.x * 6 + row * .37;
                float3 wood = lerp(float3(.52, .38, .26), float3(.64, .49, .33), Hash(float3(floor(pk), row, cu + cv * 17)));
                col = wood * (frac(pk) < .04 ? .72 : 1);
            }
            else
            {
                col = float3(.93, .93, .92);
                float2 lc = float2(h.x - .5, (h.z - .5) * 1.2);
                col = lerp(col, float3(.74, .73, .71), step(length(lc), .07));
            }
            col *= lerp(1, .55, h.z);
            float zap = step(.7, frac(id * 29.3));
            col = lerp(col, col * float3(1.65, 1.45, 1.05), zap);
            float cur = step(id, _Curtains) * lerp(.08, .22, frac(id * 3.7));
            float3 fabric = lerp(float3(.93, .91, .86), float3(.72, .68, .62), frac(id * 5.1)) * (.9 + .1 * sin(p.x * 140));
            col = lerp(col, fabric, saturate(step(p.x, cur) + step(1 - cur, p.x)));
            float blind = step(frac(id * 17.3), .3) * .35;
            float slat = .85 + .15 * step(.5, frac(p.y * 40));
            col = lerp(col, float3(.86, .86, .83) * slat, step(1 - blind, p.y) * step(.001, blind));
            float fres = pow(1 - saturate(dot(-V, N)), 4);
            o.Albedo = _Tint.rgb * .02;
            o.Emission = col * _RoomLight * _Tint.rgb * (1 - fres * .8);
            o.Smoothness = _Gloss; o.Metallic = 0; o.Alpha = 1;
        }
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.worldPos = d.ws; IN.worldNormal = normalize(d.n);
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = normalize(d.n);
}
#endif
