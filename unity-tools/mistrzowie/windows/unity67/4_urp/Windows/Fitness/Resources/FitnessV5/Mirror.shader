// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "Braxhorn/FitnessV5/Mirror" {
 Properties {
  _Planar ("Reflected camera",2D)="black"{}
  _Plane ("World plane",Vector)=(0,0,0,0)
  _Active ("Planar image active",Float)=0
  _Silver ("Silver backing",Color)=(0.94,0.96,0.98,1)
  _MainTex ("Mirror finish",2D)="white"{}
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Tags {"LightMode"="UniversalForward"}
   Cull Off ZWrite On
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   sampler2D _Planar,_MainTex;
   float4 _Plane,_MainTex_ST;
   half4 _Silver;
   half _Active;
   struct VOut {float4 pos:SV_POSITION; float4 screen:TEXCOORD0; float3 world:TEXCOORD1; half3 n:TEXCOORD2; float2 uv:TEXCOORD3; UNITY_FOG_COORDS(4)};
   VOut vert(appdata_base v){
    VOut o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.screen=ComputeScreenPos(o.pos);
    o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
    o.n=UnityObjectToWorldNormal(v.normal);
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   half4 frag(VOut i):SV_Target{
    half3 n=normalize(i.n);
    half3 eye=normalize(_WorldSpaceCameraPos.xyz-i.world);
    float3 r=reflect(-eye,n);
    half3 refl=DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,r,.36),unity_SpecCube0_HDR);
    if(_Active>.5 && abs(dot(float4(i.world,1),_Plane))<.017 && abs(dot(n,_Plane.xyz))>.97)
      refl=tex2Dproj(_Planar,UNITY_PROJ_COORD(i.screen)).rgb;
    half4 col=half4(_Silver.rgb*refl*lerp(half3(1,1,1),tex2D(_MainTex,i.uv).rgb,.16h),1.);
    UNITY_APPLY_FOG(i.fogCoord,col);
    return col;
   }
   ENDCG
  }
 }
 Fallback "Standard"
}
