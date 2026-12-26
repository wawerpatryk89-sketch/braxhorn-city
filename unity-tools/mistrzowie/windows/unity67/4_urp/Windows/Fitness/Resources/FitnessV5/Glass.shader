// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "Braxhorn/FitnessV5/Glass" {
 Properties {
  _Body ("Transmission tint (A = absorption)", Color) = (0.46,0.64,0.71,0.113)
  _MainTex ("Glass microtexture", 2D) = "white" {}
  [Normal] _BumpMap ("Normal", 2D) = "bump" {}
  _Surface ("Roughness G", 2D) = "white" {}
  _UseRoughness ("Read map", Float) = 0
  _F0 ("Front reflection", Range(0.042,0.35)) = 0.089
  _Reflection ("Environment intensity", Range(0,2)) = 1
 }
 SubShader {
  Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
  Pass {
   Tags { "LightMode"="UniversalForward" }
   ZWrite Off
   Cull Off
   Blend One OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_fog
   #pragma multi_compile_fwdbase
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "UnityStandardUtils.cginc"
   #include "AutoLight.cginc"
   sampler2D _MainTex, _BumpMap, _Surface;
   float4 _MainTex_ST;
   half4 _Body;
   half _F0, _Reflection, _UseRoughness;
   struct VOut {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    half3 n:TEXCOORD1;
    half4 t:TEXCOORD2;
    float2 uv:TEXCOORD3;
    UNITY_FOG_COORDS(4)
    SHADOW_COORDS(5)
   };
   VOut vert(appdata_full v){
    VOut o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.t=half4(UnityObjectToWorldDir(v.tangent.xyz),v.tangent.w*unity_WorldTransformParams.w);
    o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
    UNITY_TRANSFER_FOG(o,o.pos);
    TRANSFER_SHADOW(o);
    return o;
   }
   half4 frag(VOut i):SV_Target{
    float3 dir=_WorldSpaceCameraPos.xyz-i.world;
    float dist=max(.001,length(dir));
    half3 v=dir/dist;
    half3 n=normalize(i.n);
    half3 tangent=i.t.xyz-n*dot(n,i.t.xyz);
    half2 bump=UnpackNormal(tex2D(_BumpMap,i.uv)).xy;
    n=normalize(n+.28h*(tangent*bump.x+cross(n,tangent)*i.t.w*bump.y));
    n=dot(n,v)>=0?n:-n;
    float3 r=reflect(-v,n);
    float rough=lerp(.053,tex2D(_Surface,i.uv).g,_UseRoughness);
    rough=max(rough,lerp(.085,.32,saturate((dist-30.)/250.)));
    float3 sampleR=r;
    #if defined(UNITY_SPECCUBE_BOX_PROJECTION)
     sampleR=BoxProjectedCubemapDirection(r,i.world,unity_SpecCube0_ProbePosition,unity_SpecCube0_BoxMin,unity_SpecCube0_BoxMax);
    #endif
    half3 env=DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,sampleR,rough*6.),unity_SpecCube0_HDR);
    half grazing=1-saturate(dot(n,v));
    half fresnel=_F0+(1-_F0)*grazing*grazing*grazing*grazing*grazing;
    float3 sun=_WorldSpaceLightPos0.xyz;
    sun*=rsqrt(max(1e-6,dot(sun,sun)));
    float power=lerp(1024.,64.,saturate(rough*2.));
    float sparkle=pow(saturate(dot(sun,r)),power)*saturate(dot(sun,n)*8.)*(1.-saturate(_WorldSpaceLightPos0.w));
    half3 tint=tex2D(_MainTex,i.uv).rgb*_Body.rgb;
    half opacity=saturate(_Body.a*(1-fresnel)+fresnel);
    half3 reflected=env*_Reflection*(1-.42h*rough)+_LightColor0.rgb*(sparkle*SHADOW_ATTENUATION(i)*2.);
    half4 c=half4(tint*(opacity-fresnel)+reflected*fresnel,opacity);
    UNITY_APPLY_FOG_COLOR(i.fogCoord,c,half4(unity_FogColor.rgb*opacity,opacity));
    return c;
   }
   ENDCG
  }
 }
 Fallback Off
}
