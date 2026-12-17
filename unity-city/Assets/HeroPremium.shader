Shader "Braxhorn/HeroPremium"
{
 Properties
 {
  _MainTex("Original Brax colour",2D)="white"{}
  _BumpMap("Original normal",2D)="bump"{}
  _Orm("Original AO roughness metal",2D)="white"{}
  _BumpScale("Normal strength",Range(0,2))=.60
  _RoughnessFloor("Matte cloth and fur",Range(0,1))=.78
  _MetallicScale("Source metal response",Range(0,1))=0
  _OcclusionStrength("Source contact detail",Range(0,1))=.8
  [HideInInspector] _BraxBiteDrift("Released lower body offset",Vector)=(0,0,0,0)
  [HideInInspector] _BraxSportTrim("Sport trim",Vector)=(0,0,0,0)
  _Color("Tint",Color)=(1,1,1,1)
 }
 SubShader{
  Tags{"RenderType"="Opaque"}
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard fullforwardshadows vertex:MoveBitePart
  #pragma shader_feature_local _ BRAX_BITE_DRIFT
  float4 _BraxBiteDrift;
  half4 _BraxSportTrim;
  void MoveBitePart(inout appdata_full v){
   #if defined(BRAX_BITE_DRIFT)
   v.vertex.xyz+=mul((float3x3)unity_WorldToObject,_BraxBiteDrift.xyz);
   #endif
  }
  sampler2D _MainTex,_BumpMap,_Orm;
  float _BumpScale,_RoughnessFloor,_MetallicScale,_OcclusionStrength;fixed4 _Color;
  struct Input{float2 uv_MainTex;float2 uv_BumpMap;};
  void surf(Input IN,inout SurfaceOutputStandard o){
   float3 c=tex2D(_MainTex,IN.uv_MainTex).rgb*_Color.rgb;float3 orm=tex2D(_Orm,IN.uv_MainTex).rgb;
   // Green cloth trim only. Leave the original colour path intact outside Lido.
   if (_BraxSportTrim.a > 0) {
    half green = c.g - 1.2h * max(c.r,c.b);
    half mask = smoothstep(0.055h,0.17h,green);
    // BraxOriginal eye islands share the lime hue. Exclude the atlas rectangles
    // with padding for filtering and either vertical UV convention.
    float2 uv = IN.uv_MainTex;
    float edge = min(uv.y,1.0-uv.y);
    if ((uv.x > .91 && ((edge > .244 && edge < .31) || (edge > .18 && edge < .22))) ||
        (uv.x > .37 && uv.x < .39 && edge < .027) ||
        (uv.x > .728 && uv.x < .752 && edge > .196 && edge < .226)) mask = 0;
    c = lerp(c,saturate(c.g*_BraxSportTrim.rgb),mask);
   }
   o.Albedo=c;float3 n=UnpackNormal(tex2D(_BumpMap,IN.uv_BumpMap));n.xy*=_BumpScale;o.Normal=normalize(n);
   // Keep all three original ORM channels. A roughness floor restrains the
   // plasticky highlight; the original logo is lit, never self-illuminated.
   o.Metallic=saturate(orm.b*_MetallicScale);
   o.Smoothness=1-clamp(orm.g,_RoughnessFloor,.96);
   o.Occlusion=lerp(1,orm.r,_OcclusionStrength);
   o.Emission=0;o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Standard"
}
