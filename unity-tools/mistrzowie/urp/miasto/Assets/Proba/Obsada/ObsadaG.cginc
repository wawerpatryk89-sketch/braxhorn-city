// Wspólne światło pracowników galerii: słońce i lampy z gry, otoczenie, odbicia oraz miękkie światło wnętrza (_Sala*).
#ifndef OBSADA_G
#define OBSADA_G
#include "UnityCG.cginc"
#include "Lighting.cginc"
#include "UnityStandardUtils.cginc"
#include "AutoLight.cginc"
sampler2D _MainTex, _BumpMap, _PolyskTex; float4 _MainTex_ST; half4 _Color; half _Wypukle, _Szorst, _MaPolysk, _Metal, _Odbicie, _Skora, _Meszek, _Cutoff, _CienOd, _CienDo;
half4 _SalaGora, _SalaPrzod, _SalaDol;            // wnętrze: barwa*moc z góry, z przodu (od kamery), od podłogi; a góry = 1 wewnątrz
struct dane { float4 vertex : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float2 uv : TEXCOORD0; };
struct v2f
{
    float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; half3 n : TEXCOORD2; half3 t : TEXCOORD3; half3 b : TEXCOORD4; half3 ot : TEXCOORD5; UNITY_FOG_COORDS(6) UNITY_SHADOW_COORDS(7)
};
v2f vert(dane v)
{
    v2f o; UNITY_INITIALIZE_OUTPUT(v2f, o); o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.n = UnityObjectToWorldNormal(v.normal); o.t = UnityObjectToWorldDir(v.tangent.xyz); o.b = cross(o.n, o.t) * v.tangent.w * unity_WorldTransformParams.w; o.ot = 0;
    #ifdef UNITY_PASS_FORWARDBASE
        #ifdef VERTEXLIGHT_ON
        o.ot = Shade4PointLights(unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0, unity_LightColor[0].rgb, unity_LightColor[1].rgb, unity_LightColor[2].rgb, unity_LightColor[3].rgb, unity_4LightAtten0, o.w, o.n);
        #endif
    #endif
    UNITY_TRANSFER_SHADOW(o, v.uv); UNITY_TRANSFER_FOG(o, o.pos); return o;
}
half3 sala(half3 n, half3 v) { half g = n.y * .5 + .5; return _SalaGora.rgb * g * g + _SalaPrzod.rgb * saturate(dot(n, v) * .6 + .4) * .8 + _SalaDol.rgb * (1 - g) * .6; }
half3 odbicie(float3 w, half3 v, half3 n, half szorst)
{
    float3 r = reflect(-v, n);
    #if defined(UNITY_SPECCUBE_BOX_PROJECTION)
        r = BoxProjectedCubemapDirection(r, w, unity_SpecCube0_ProbePosition, unity_SpecCube0_BoxMin, unity_SpecCube0_BoxMax);
    #endif
    return DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, r, szorst * (1.7 - .7 * szorst) * 6), unity_SpecCube0_HDR);
}
half3 kierunekSwiatla(float3 w) { return normalize(UnityWorldSpaceLightDir(w)); }
half ggx(half3 n, half3 v, half3 l, half szorst)
{
    half3 h = normalize(l + v); half a = max(szorst * szorst, .02), nh = saturate(dot(n, h)), lh = saturate(dot(l, h)); half d = nh * nh * (a * a - 1) + 1.0001; return a * a / (d * d * max(.1, lh * lh) * (a * 4 + 2));
}
#endif
