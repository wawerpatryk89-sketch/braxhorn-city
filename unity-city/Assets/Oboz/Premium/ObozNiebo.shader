// OBÓZ — niebo z panoramy HDR (ten sam plik i to samo ustawienie co Skybox/Panoramic). Panorama ma nad horyzontem jasność 1,1–3,7, a przy
// słońcu 27, więc na ekranie prawie całe niebo było czystą bielą. _Miekko=1 (ustawia gra) zgina najjaśniejsze miejsca i zostawia chmury
// oraz błękit. _Miekko=0 zostaje przy liczeniu światła otoczenia, żeby obóz nie ściemniał.
Shader "Braxhorn/ObozNiebo"
{
 Properties
 {
  _MainTex("Panorama HDR",2D)="grey"{}
  _Exposure("Ekspozycja",Range(0,8))=1
  _Rotation("Obrot",Range(0,360))=0
  _Miekko("Lagodne biele",Range(0,1))=0
 }
 SubShader
 {
  Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
  Cull Off ZWrite Off
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;half4 _MainTex_HDR;float _Exposure,_Rotation,_Miekko;
   struct appdata{float4 vertex:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct v2f{float4 pos:SV_POSITION;float3 kier:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
   v2f vert(appdata v)
   {
    v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float a=_Rotation*UNITY_PI/180.0,s,c;sincos(a,s,c);
    float3 p=float3(c*v.vertex.x-s*v.vertex.z,v.vertex.y,s*v.vertex.x+c*v.vertex.z);
    o.pos=UnityObjectToClipPos(p);o.kier=v.vertex.xyz;return o;
   }
   half4 frag(v2f i):SV_Target
   {
    float3 n=normalize(i.kier);
    float2 uv=float2(.5,1)-float2(atan2(n.z,n.x)*.5,acos(n.y))/UNITY_PI;
    // Szew panoramy: atan2 skacze o 1 i sterownik rysował tam jasną kreskę. Drugi zapis tej samej współrzędnej jest w szwie ciągły.
    float drugi=frac(uv.x+.5)-.5;if(fwidth(drugi)<fwidth(uv.x))uv.x=drugi;
    float3 k=DecodeHDR(tex2Dlod(_MainTex,float4(uv,0,0)),_MainTex_HDR)*_Exposure;
    float m=max(k.r,max(k.g,k.b)),prog=.55*min(1,_Exposure),reszta=max(1e-4,min(1,_Exposure)-prog);
    float zgiete=m>prog?prog+reszta*(1-exp(-(m-prog)/reszta)):m;
    k*=lerp(1,zgiete/max(m,1e-5),_Miekko);
    return half4(k,1);
   }
   ENDCG
  }
 }
 Fallback Off
}
