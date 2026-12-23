Shader "Braxhorn/ObozSurface"
{
 Properties {
  _MainTex("Original colour",2D)="white"{}
  _BumpMap("Original normal",2D)="bump"{}
  _RoughnessTex("Original roughness / ORM",2D)="white"{}
  _MetallicTex("Original metallic",2D)="black"{}
  _OcclusionTex("Original AO",2D)="white"{}
  _PackedRA("Pilot asphalt: R roughness, G AO (linear 4K)",2D)="white"{}
  _PackedORM("Roughness in green channel",Float)=0
  _RoughnessFactor("Original roughness factor",Range(0,1))=1
  _MetallicFactor("Original metal factor",Range(0,1))=1
  _GroundColor("Gravel colour",2D)="white"{}
  _GroundNormal("Gravel normal",2D)="bump"{}
  _GroundRoughness("Gravel roughness",2D)="white"{}
  _GroundAO("Gravel occlusion",2D)="white"{}
  _GroundUVScale("Gravel relative tiling",Float)=2
  _LawnColor("Lawn colour",2D)="white"{}
  _LawnNormal("Lawn normal",2D)="bump"{}
  _LawnRoughness("Lawn roughness",2D)="white"{}
  _LawnAO("Lawn occlusion",2D)="white"{}
  _LawnUVScale("Lawn relative tiling",Float)=2.142857
  _MudColor("Owner mud forest 2K colour",2D)="white"{}
  _MudNormal("Owner mud forest 2K normal",2D)="bump"{}
  _MudRoughness("Owner mud forest 2K roughness",2D)="white"{}
  _MudUVScale("Mud relative tiling",Float)=1
  _MapaGruntu("Mapa gruntu z Blendera: R trawa, G ziemia, B zwir, A swiatlo lamp",2D)="black"{}
  _MapaZakres("Poczatek x,z i rozmiar x,z mapy (metry obozu)",Vector)=(-82,-160,164,245)
  _MapaWlaczona("Mapa gruntu wlaczona",Float)=0
  _Bejca("Bejca (domki, slupy lamp)",Color)=(1,1,1,1)
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard fullforwardshadows
  #pragma shader_feature_local _ OBOZ_GROUND_BLEND
  #pragma shader_feature_local _ OBOZ_PACKED_RA
  sampler2D _MainTex,_BumpMap,_RoughnessTex,_MetallicTex,_OcclusionTex,_PackedRA;
  float _PackedORM,_RoughnessFactor,_MetallicFactor;
  #if defined(OBOZ_GROUND_BLEND)
  // 2.12.2026 noc: wariant mieszania podłoża miał 14 tekstur + 3 wbudowane (cień, sondy odbić) = 17 samplerów —
  // ponad limit 16 na GLES3 („maximum ps_5_0 sampler register index (16) exceeded”, w buildach 46926118316
  // i 46972607157). Telefon dostawał wtedy zapasowy „Standard” z samym kolorem podstawy: bez trawnika, żwiru
  // i błota, błyszczący i wyblakły. AO trawnika i żwiru (_LawnAO, _GroundAO) zostają w materiale, ale shader
  // ich nie próbkuje — zacienienie daje kanał AO podłoża (rough.r). 12 tekstur + 3 wbudowane = 15.
  sampler2D _GroundColor,_GroundNormal,_GroundRoughness;
  float _GroundUVScale;
  sampler2D _LawnColor,_LawnNormal;
  float _LawnUVScale;
  sampler2D _MudColor,_MudNormal,_MudRoughness;
  float _MudUVScale;
  sampler2D _MapaGruntu;
  float4 _MapaZakres;
  half _MapaWlaczona,_ObozZmierzch;
  #endif
  #if !defined(OBOZ_GROUND_BLEND)
  // Kostka, asfalt, tartan i ganki biorą kręgi światła lamp z tej samej mapy co trawa — ustawia je BraxObozWidokPremium.
  sampler2D _ObozMapaSwiatla;
  float4 _ObozMapaZakres;
  half _ObozMapaMoc,_ObozZmierzch;
  fixed4 _Bejca;
  #endif
  struct Input {float2 uv_MainTex; float4 color : COLOR; float3 worldPos;};
  void surf(Input IN,inout SurfaceOutputStandard o) {
   #if defined(OBOZ_PACKED_RA) && !defined(OBOZ_GROUND_BLEND)
   // For pilot clean_asphalt: independent original roughness.r and AO.r
   // are stored in the R and G channels of one linear packed map.
   float2 packedRA = tex2D(_PackedRA,IN.uv_MainTex).rg;
   float4 rough = float4(packedRA.r,0,0,0);
   #else
   float4 rough=tex2D(_RoughnessTex,IN.uv_MainTex);
   #endif
   o.Albedo=tex2D(_MainTex,IN.uv_MainTex).rgb;
   o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex));
   o.Smoothness=1-saturate(lerp(rough.r,rough.g,_PackedORM)*_RoughnessFactor);
   #if defined(OBOZ_GROUND_BLEND)
   // Terrain's forest source is ORM: AO already lives in rough.r.
   // Avoid two redundant terrain samplers on mobile hardware.
   o.Metallic=0;
   o.Occlusion=rough.r;
   // 23.12.2026: malowana mapa gruntu (12,5 punktu na metr) zamiast samych wierzchołków co 2,5 m; poza mapą zostają wierzchołki.
   float2 mapaUV=(IN.uv_MainTex*(3.0/1.294)-_MapaZakres.xy)/_MapaZakres.zw;
   float2 brzeg=saturate(min(mapaUV,1-mapaUV)*40);
   half4 mapa=tex2D(_MapaGruntu,mapaUV);
   half wMapie=_MapaWlaczona*brzeg.x*brzeg.y;
   half3 maski=lerp(IN.color.rgb,half3(mapa.b,mapa.r,mapa.g),wMapie);
   float lawn=saturate(maski.g);
   float2 lawnUV=IN.uv_MainTex*_LawnUVScale;
   o.Albedo=lerp(o.Albedo,tex2D(_LawnColor,lawnUV).rgb,lawn);
   o.Normal=normalize(lerp(o.Normal,UnpackNormal(tex2D(_LawnNormal,lawnUV)),lawn));
   o.Smoothness=lerp(o.Smoothness,.07,lawn); // stała szorstkość trawy zwalnia próbnik dla mapy gruntu
   float blend=saturate(maski.r);
   float2 gravelUV=IN.uv_MainTex*_GroundUVScale;
   o.Albedo=lerp(o.Albedo,tex2D(_GroundColor,gravelUV).rgb,blend);
   o.Normal=normalize(lerp(o.Normal,UnpackNormal(tex2D(_GroundNormal,gravelUV)),blend));
   o.Smoothness=lerp(o.Smoothness,1-tex2D(_GroundRoughness,gravelUV).r,blend);
   // Niebieska maska: ubity ziemny obóz, polana walk i rzeczywiste
   // mokre błoto przy workach; czerwony tartan ma osobną geometrię.
   float mud=saturate(maski.b);
   float2 mudUV=IN.uv_MainTex*_MudUVScale;
   o.Albedo=lerp(o.Albedo,tex2D(_MudColor,mudUV).rgb,mud);
   o.Normal=normalize(lerp(o.Normal,UnpackNormal(tex2D(_MudNormal,mudUV)),mud));
   o.Smoothness=lerp(o.Smoothness,1-tex2D(_MudRoughness,mudUV).r,mud);
   #else
   o.Albedo*=_Bejca.rgb;
   o.Metallic=tex2D(_MetallicTex,IN.uv_MainTex).r*_MetallicFactor;
   // Drewno, kostka i tartan na dworze są matowe; połysk zostaje metalom.
   o.Smoothness*=lerp(.45,1,o.Metallic);
   #if defined(OBOZ_PACKED_RA)
   o.Occlusion=packedRA.g;
   #else
   o.Occlusion=tex2D(_OcclusionTex,IN.uv_MainTex).r;
   #endif
   #endif
   o.Alpha=1;o.Emission=0;
   #if defined(OBOZ_GROUND_BLEND)
   // Suchy grunt nie błyszczy: niskie słońce robiło na łące jasne plamy jak kałuże.
   o.Smoothness=min(o.Smoothness,.20);
   // Wypalone kręgi światła lamp na ziemi — od zmierzchu.
   half lampy=mapa.a*mapa.a*4*wMapie*_ObozZmierzch;
   o.Emission=o.Albedo*lampy*half3(1,.74,.46);
   #else
   float2 swiatloUV=(IN.worldPos.xz/1.294-_ObozMapaZakres.xy)/max(_ObozMapaZakres.zw,1);
   float2 skraj=saturate(min(swiatloUV,1-swiatloUV)*40);
   half krag=tex2D(_ObozMapaSwiatla,swiatloUV).a;
   krag*=krag*4*skraj.x*skraj.y*saturate(1.6-IN.worldPos.y*1.6)*_ObozMapaMoc*_ObozZmierzch;
   o.Emission=o.Albedo*krag*half3(1,.74,.46);
   #endif
  }
  ENDCG
 }
 Fallback "Standard"
}

