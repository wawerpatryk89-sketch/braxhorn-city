// PRÓBA URP: światło pracowników galerii (skóra, ubrania, włosy, oczy) - to samo liczenie co w wersji Windows, lampy i słońce z URP.
#ifndef BRAX_OBSADA_URP_INCLUDED
#define BRAX_OBSADA_URP_INCLUDED
#include "../Shadery/BraxUrp.hlsl"

struct Wejscie { float4 vertex : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Dalej
{
    float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; half3 n : TEXCOORD2; half3 t : TEXCOORD3; half3 b : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
Dalej Wierzcholek(Wejscie i)
{
    Dalej o = (Dalej)0;
    UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
    o.w = TransformObjectToWorld(i.vertex.xyz); o.pos = TransformWorldToHClip(o.w); o.uv = i.uv * _MainTex_ST.xy + _MainTex_ST.zw;
    o.n = half3(TransformObjectToWorldNormal(i.normal)); o.t = half3(TransformObjectToWorldDir(i.tangent.xyz)); o.b = cross(o.n, o.t) * half(i.tangent.w * GetOddNegativeScale());
    return o;
}
half3 Otoczenie(half3 n, float3 w) { return max(0, half3(SampleSH(n))) * lerp(1, _BraxSila.x * 1.5h, BraxWnetrze(w)); }
half Ggx(half3 n, half3 v, half3 l, half szorst)
{
    half3 h = half3(SafeNormalize(l + v)); half a = max(szorst * szorst, .02h), nh = saturate(dot(n, h)), lh = saturate(dot(l, h));
    float d = nh * nh * (a * a - 1) + 1.0001; return half(a * a / (d * d * max(.1, lh * lh) * (a * 4 + 2)));
}

float3 _LightDirection;
Dalej WierzcholekCien(Wejscie i)
{
    Dalej o = Wierzcholek(i); o.pos = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.w, o.n, _LightDirection))); return o;
}
#endif
