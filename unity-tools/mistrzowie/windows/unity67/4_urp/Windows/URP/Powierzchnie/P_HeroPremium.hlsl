#ifndef MM_HEROPREMIUM_SHADER
#define MM_HEROPREMIUM_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#define MM_WLASNE
#define MM_BEZ_POGODY
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_Orm); SAMPLER(sampler_Orm);
CBUFFER_START(UnityPerMaterial)
    float _BumpScale;
    float _RoughnessFloor;
    float _MetallicScale;
    float _OcclusionStrength;
    float4 _BraxBiteDrift;
    float4 _BraxSportTrim;
    float4 _Color;
    float4 _MainTex_ST, _MainTex_TexelSize;
    float4 _BumpMap_ST, _BumpMap_TexelSize;
    float4 _Orm_ST, _Orm_TexelSize;
CBUFFER_END
void MoveBitePart(inout appdata_full v){
   #if defined(BRAX_BITE_DRIFT)
   v.vertex.xyz+=mul((float3x3)UNITY_MATRIX_I_M,_BraxBiteDrift.xyz);
   #endif
  } 
  struct Input{float2 uv_MainTex;float2 uv_BumpMap;} ;
  void surf(Input IN,inout SurfaceOutputStandard o){
   float3 c=SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex,IN.uv_MainTex).rgb*_Color.rgb;float3 orm=SAMPLE_TEXTURE2D(_Orm, sampler_Orm,IN.uv_MainTex).rgb;
   if (_BraxSportTrim.a > 0) {
    half green = c.g - 1.2h * max(c.r,c.b);
    half mask = smoothstep(0.055h,0.17h,green);
    float2 uv = IN.uv_MainTex;
    float edge = min(uv.y,1.0-uv.y);
    if ((uv.x > .91 && ((edge > .244 && edge < .31) || (edge > .18 && edge < .22))) ||
        (uv.x > .37 && uv.x < .39 && edge < .027) ||
        (uv.x > .728 && uv.x < .752 && edge > .196 && edge < .226)) mask = 0;
    c = lerp(c,saturate(c.g*_BraxSportTrim.rgb),mask);
   }
   o.Albedo=c;float3 n=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap,IN.uv_BumpMap));n.xy*=_BumpScale;o.Normal=normalize(n);
   o.Metallic=saturate(orm.b*_MetallicScale);
   o.Smoothness=1-clamp(orm.g,_RoughnessFloor,.96);
   o.Occlusion=lerp(1,orm.r,_OcclusionStrength);
   o.Emission=0;o.Alpha=1;
  }
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.; appdata_full v; v.vertex = float4(w.pos.xyz, 1.); v.tangent = w.tangent; v.normal = w.normal; v.texcoord = float4(w.uv0, 0., 0.); v.texcoord1 = float4(w.uv1, 0., 0.); v.texcoord2 = float4(w.uv2, 0., 0.); v.texcoord3 = w.zap3; v.color = w.kol;
    MoveBitePart(v); 
    w.pos = v.vertex; w.tangent = v.tangent; w.normal = v.normal; w.uv0 = v.texcoord.xy; w.uv1 = v.texcoord1.xy; w.kol = v.color;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.uv_MainTex = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; IN.uv_BumpMap = d.uv.xy * _BumpMap_ST.xy + _BumpMap_ST.zw;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
