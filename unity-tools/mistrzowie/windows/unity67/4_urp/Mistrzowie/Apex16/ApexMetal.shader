// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "BRAXHORN/Wawer/APEX 16" {
 Properties {
   _MainTex ("LCD",2D)="black"{}
   _Live ("Live",Float)=0
   _Mode ("Mode",Float)=0
   [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source",Float)=1
   [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination",Float)=0
   [Toggle] _WriteZ ("Depth",Float)=1
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Tags { "LightMode"="UniversalForward" }
   Cull Back
   Blend [_Src] [_Dst]
   ZWrite [_WriteZ]
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   sampler2D _MainTex;
   float _Mode, _Live;
   struct In { float4 p:POSITION; half3 n:NORMAL; float2 uv:TEXCOORD0; half2 ms:TEXCOORD1; half4 color:COLOR; };
   struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half2 ms:TEXCOORD1; half4 color:COLOR; half3 n:TEXCOORD2; float3 world:TEXCOORD3; UNITY_FOG_COORDS(4) };
   Out vert(In v){
     Out o; o.pos=UnityObjectToClipPos(v.p);o.world=mul(unity_ObjectToWorld,v.p).xyz;
     o.n=UnityObjectToWorldNormal(v.n);o.ms=v.ms;o.uv=v.uv;o.color=v.color;
     UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   half4 frag(Out i):SV_Target{
     half3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.world);
     half rim=pow(1.0-saturate(dot(n,v)),3.0);
     half4 result=half4(0,0,0,1);
     if(_Mode>1.5){
       float2 t=i.uv;
       if(_Mode<2.5 && _Live>.5){
         t.x=(t.x-.5)*1.9775+.5;
         if(t.x<0.0 || t.x>1.0){
           float a=abs(t.x-.5)-.5;
           float edge=(1.0-smoothstep(.001,.014,abs(a-.04)));
           float scan=pow(saturate(cos(125*a-3.0*t.y)),10);
           result.rgb=half3(.018,.026,.074)+half3(.04,.8,.83)*edge+half3(.20,.035,.37)*scan;
           UNITY_APPLY_FOG(i.fogCoord,result);return result;
         }
       }
       result.rgb=tex2D(_MainTex,t).rgb*1.05h;
     }else{
       half3 l=normalize(half3(-.48,.78,-.47)+_WorldSpaceLightPos0.xyz*.3);
       half3 r=reflect(-v,n);
       half3 base=i.color.rgb;
       #ifndef UNITY_COLORSPACE_GAMMA
        base=GammaToLinearSpace(base);
       #endif
       half metal=i.ms.x,gloss=i.ms.y;
       half stripe=smoothstep(.63,.95,abs(r.y))*.58h+smoothstep(.88,.98,abs(r.x))*.4h;
       half3 env=half3(.10,.14,.21)+stripe*half3(1,.89,.77);
       half3 lit=max(ShadeSH9(half4(n,1)),half3(.28,.30,.34))+.62h*saturate(dot(n,l));
       half glint=pow(max(.001h,saturate(dot(n,normalize(l+v)))),lerp(11.0h,110.0h,gloss));
       half3 F=lerp(half3(.065,.065,.065),base,metal);
       result.rgb=base*lit*(1-.63h*metal)+F*(env+1.65h*glint)*gloss+rim*gloss*.16h+base*i.color.a*5.31h;
       if(_Mode>.5)result=half4(half3(.26,.43,.57)+stripe*.75h,.067h+rim*.44h+stripe*.13h);
     }
     UNITY_APPLY_FOG(i.fogCoord,result);return result;
   }
   ENDCG
  }
 }
}
