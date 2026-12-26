// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "BRAXHORN/Wawer/Obsada V15" {
 Properties {
  _MainTex ("Stroj i skora", 2D) = "white" {}
  _Mimic ("Mimika", 2D) = "black" {}
  _Person ("Osoba", Float) = 0
 }
 SubShader {
  Tags { "RenderType"="Opaque" "DisableBatching"="True" }
  Pass {
   Tags { "LightMode"="UniversalForward" }
   Cull Back
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   sampler2D _MainTex, _Mimic;
   float4 _Bones[195], _Face;
   float _Person;
   struct Vertex {
     float4 v:POSITION;
     float3 n:NORMAL;
     float4 uv:TEXCOORD0;
     float4 wi:TEXCOORD1;
     float4 id:TEXCOORD2;
     float3 jaw:TEXCOORD3;
     float3 lips:TEXCOORD4;
     float4 area:TEXCOORD5;
     float2 extra:TEXCOORD6;
   };
   struct Pixel {
     float4 pos:SV_POSITION;
     float4 uv:TEXCOORD0;
     half3 n:TEXCOORD1;
     half4 area:TEXCOORD2;
     half2 extra:TEXCOORD3;
     UNITY_FOG_COORDS(4)
   };
   Pixel vert(Vertex v) {
     Pixel o;
     float4 p = float4(v.v.xyz + v.jaw*_Face.x + v.lips*_Face.y,1);
     float4 x=0,y=0,z=0;
     [unroll] for(int k=0;k<4;k++){
       int j=(int)(v.id[k]+.5)*3;
       x+=_Bones[j]*v.wi[k]; y+=_Bones[j+1]*v.wi[k]; z+=_Bones[j+2]*v.wi[k];
     }
     float3 localPos=float3(dot(x,p),dot(y,p),dot(z,p));
     o.pos=UnityObjectToClipPos(localPos);
     o.n=UnityObjectToWorldNormal(float3(dot(x.xyz,v.n),dot(y.xyz,v.n),dot(z.xyz,v.n)));
     o.area=v.area; o.extra=v.extra; o.uv=v.uv;
     UNITY_TRANSFER_FOG(o,o.pos); return o;
   }
   half4 frag(Pixel i):SV_Target {
     half3 tex=tex2D(_MainTex,i.uv.xy).rgb;
     half4 mask=tex2D(_Mimic,i.uv.zw*float2(.25,.5)+float2(.75,0));
     #ifdef UNITY_COLORSPACE_GAMMA
       tex=GammaToLinearSpace(tex);
       mask.rgb=GammaToLinearSpace(mask.rgb);
     #endif
     half hi=max(tex.r,max(tex.g,tex.b)),lo=min(tex.r,min(tex.g,tex.b));
     half sat=(hi-lo)/max(.0001h,hi);
     half zone=i.area.x;
     if(_Person==6)zone*=saturate(2.24h-6.25h*sat);
     if(_Person==3)zone=max(zone,(-i.extra.y)*step(tex.r,tex.g)*step(tex.b,tex.g));
     half3 suit=_Person==3?half3(.089,.09,.119):(_Person==4?half3(.231,.023,.046):half3(.295,.045,.068));
     half3 c=lerp(tex,lerp(half3(.003,.002,.004),suit,dot(tex,half3(.2126,.7152,.0722))),saturate(zone));
     c*=lerp(half3(1,1,1),half3(.47,.046,.133),i.area.y*saturate(sat*4-1.75)*step(tex.g,tex.r)*step(tex.b,tex.g));
     c*=lerp(half3(1,1,1),half3(.22,.215,.235),i.area.z);
     c=lerp(c,mask.rgb,mask.a*saturate(i.area.w*_Face.z+i.extra.x*_Face.x));
     if(i.extra.y>.5)c=i.extra.y<1.5?half3(.95,.633,.245):(i.extra.y<2.5?half3(.009,.012,.018):half3(.43,.015,.025));
     half3 n=normalize(i.n);
     half3 light=max(ShadeSH9(half4(n,1)),half3(.50,.47,.43))+.52*saturate(dot(n,normalize(half3(-.38,.75,-.57))));
     c*=light;
     #ifdef UNITY_COLORSPACE_GAMMA
       c=LinearToGammaSpace(c);
     #endif
     half4 result=half4(c,1);
     UNITY_APPLY_FOG(i.fogCoord,result); return result;
   }
   ENDCG
  }
 }
}
