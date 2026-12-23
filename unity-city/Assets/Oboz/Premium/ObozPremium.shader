// OBÓZ — nowy wygląd z Blendera (grudzień 2026). Jeden lekki shader dla wszystkich nowych brył:
//  • kolor z wierzchołka × kafel powierzchni (średnia 0,5) albo gotowy obraz (_Obraz=1),
//  • A koloru = wypalone zacienienie otoczenia (także przygasza słońce w zamkniętych wnętrzach),
//  • drugi zestaw współrzędnych: R lampy wnętrz (palą się zawsze), G lampy na dworze (od zmierzchu), B połysk, A metal.
// Światło lamp jest wypalone, więc telefon nie liczy dla tych brył żadnych świateł poza słońcem.
Shader "Braxhorn/ObozPremium"
{
 Properties
 {
  _MainTex("Powierzchnia",2D)="gray"{}
  [Normal]_BumpMap("Normalne",2D)="bump"{}
  _Obraz("Obraz zamiast kafla",Float)=0
  _Faktura("Sila normalnych",Range(0,2))=1
  _Odsuniecie("Przesuniecie glebi (linie biezni)",Float)=0
 }
 SubShader
 {
  Tags{"RenderType"="Opaque"}
  LOD 300
  Offset [_Odsuniecie],[_Odsuniecie]
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf ObozPremium fullforwardshadows vertex:vert noforwardadd nolightmap nodynlightmap nodirlightmap nometa exclude_path:deferred exclude_path:prepass
  // Lampy obozu są już wypalone w wierzchołkach; bez wariantu świateł wierzchołkowych nie liczą się drugi raz (światło nieba zostaje).
  #pragma skip_variants VERTEXLIGHT_ON
  #include "UnityPBSLighting.cginc"
  sampler2D _MainTex,_BumpMap;
  half _Obraz,_Faktura;
  half _ObozZmierzch,_ObozWnetrza;
  struct Input{float2 uv_MainTex;half4 color:COLOR;half4 lampa;};
  struct SurfaceOutputOboz{fixed3 Albedo;fixed3 Normal;half3 Emission;half Metallic;half Smoothness;half Occlusion;fixed Alpha;half Slonce;};
  SurfaceOutputStandard Zwykla(SurfaceOutputOboz s)
  {
   SurfaceOutputStandard r;UNITY_INITIALIZE_OUTPUT(SurfaceOutputStandard,r);
   r.Albedo=s.Albedo;r.Normal=s.Normal;r.Emission=s.Emission;r.Metallic=s.Metallic;r.Smoothness=s.Smoothness;r.Occlusion=s.Occlusion;r.Alpha=s.Alpha;return r;
  }
  inline half4 LightingObozPremium(SurfaceOutputOboz s,half3 viewDir,UnityGI gi)
  {
   gi.light.color*=s.Slonce;
   // Tkanina, drewno i kamień nie odbijają nieba jak lakier — bez tego czerwień robiła się różowa, a drewno szare.
   gi.indirect.specular*=max(s.Metallic,lerp(.14h,1,smoothstep(.3h,.75h,s.Smoothness)));
   return LightingStandard(Zwykla(s),viewDir,gi);
  }
  inline void LightingObozPremium_GI(SurfaceOutputOboz s,UnityGIInput data,inout UnityGI gi){LightingStandard_GI(Zwykla(s),data,gi);}
  void vert(inout appdata_full v,out Input o)
  {
   UNITY_INITIALIZE_OUTPUT(Input,o);
   o.lampa=v.texcoord1;
  }
  void surf(Input IN,inout SurfaceOutputOboz o)
  {
   fixed3 kafel=tex2D(_MainTex,IN.uv_MainTex).rgb;
   // Kolor wierzchołka zapisany w sRGB, bo 8 bitów liniowo gubi ciemne drewno i skórę.
   half3 barwa=IN.color.rgb*(IN.color.rgb*(IN.color.rgb*.305306011h+.682171111h)+.012522878h);
   o.Albedo=saturate(barwa*lerp(kafel*2,kafel,_Obraz));
   half3 n=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex));n.xy*=_Faktura;o.Normal=normalize(n);
   o.Metallic=IN.lampa.a;
   o.Smoothness=IN.lampa.b;
   half ao=IN.color.a;
   // Zacienione ściany i podcienia w dzień: odrobina światła odbitego od ziemi, bez rozjaśniania zamkniętych wnętrz.
   o.Occlusion=saturate(ao+.24h*(1-exp(-6*ao)));
   o.Slonce=smoothstep(.03h,.28h,ao);
   half wn=IN.lampa.r*IN.lampa.r*4,zew=IN.lampa.g*IN.lampa.g*4;
   o.Emission=o.Albedo*(wn*_ObozWnetrza*half3(1,.80,.56)+zew*_ObozZmierzch*half3(1,.74,.46));
   o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
