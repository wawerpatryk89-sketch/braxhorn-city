Shader "BRAXHORN/Wawer/BarB01" {
 Properties {
  _MainTex ("Tkanina i twarz", 2D)="white"{}
  _Mode ("Surface",Float)=0
  _Moving ("Animation",Float)=0
  [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source",Float)=1
  [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination",Float)=0
  [Toggle] _WriteZ ("Write depth",Float)=1
 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   Cull Off
   ZWrite [_WriteZ]
   Blend [_Src] [_Dst]
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   float _Mode,_Moving;
   float4 _Bones[192],_Speak;
   sampler2D _MainTex;
   struct Vertex{
    float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;
    float2 uv:TEXCOORD0;float2 ms:TEXCOORD1;float4 delta:TEXCOORD2;float4 id:TEXCOORD3;float4 w:TEXCOORD4;
   };
   struct Pixel{
    float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 tint:COLOR;
    half2 ms:TEXCOORD1;half3 n:TEXCOORD2;float3 world:TEXCOORD3;float3 local:TEXCOORD4;
    UNITY_FOG_COORDS(5)
   };
   Pixel vert(Vertex input){
    Pixel o;
    float3 loc=input.p.xyz;
    float3 normal=input.n;
    if(_Moving>.5 && input.w.x>.0001){
      uint e=(uint)(input.delta.w+.5);
      float4 p=float4(loc.xzy + input.delta.xyz*_Speak[e],1);
      float3 n=normal.xzy;
      float4 ax=0,ay=0,az=0;
      [unroll]for(uint k=0;k<4;k++){
         int ix=(int)(input.id[k]+.5)*3;float weight=input.w[k];
         ax+=weight*_Bones[ix];ay+=weight*_Bones[ix+1];az+=weight*_Bones[ix+2];
      }
      loc=float3(dot(ax,p),dot(az,p),dot(ay,p));
      normal=float3(dot(ax.xyz,n),dot(az.xyz,n),dot(ay.xyz,n));
    }
    o.pos=UnityObjectToClipPos(float4(loc,1));
    o.local=loc;o.world=mul(unity_ObjectToWorld,float4(loc,1)).xyz;
    o.n=UnityObjectToWorldNormal(normal);o.ms=input.ms;o.tint=input.c;o.uv=input.uv;
    UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   half4 frag(Pixel i):SV_Target{
     half3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.world);
     half3 r=reflect(-v,n);
     half edge=pow(1.0h-saturate(abs(dot(n,v))),3.0h);
     half stripe=pow(abs(r.x),10.0h)+pow(abs(r.y),16.0h);
     half3 color=i.tint.rgb;
     if(_Mode>2.5){
        float2 u=i.local.xy+float2(i.local.z,.41*i.local.z);
        float turn=u.y*17.3+u.x*9.8+2.1*sin(3.4*u.x-5.5*u.y)+.35*sin(u.y*31.+u.x*11.);
        half vein=pow(abs(sin(turn*.44)),56.);
        color+=half3(.36,.23,.116)*vein;
     }
     #ifndef UNITY_COLORSPACE_GAMMA
     color=GammaToLinearSpace(color);
     #endif
     if(_Mode>.5 && _Mode<1.5)color=tex2D(_MainTex,i.uv).rgb;
     half metal=i.ms.x,shine=i.ms.y;
     half3 key=normalize(mul((half3x3)unity_ObjectToWorld,half3(-.43,.7,-.61)));
     half3 fill=normalize(mul((half3x3)unity_ObjectToWorld,half3(.59,.24,-.69)));
     half3 lit=half3(.41,.386,.36)+half3(.55,.494,.42)*saturate(dot(key,n))+.30*saturate(dot(fill,n));
     half spec=pow(saturate(dot(n,normalize(key+v))),lerp(13.,96.,shine));
     half3 env=lerp(half3(.055,.048,.04),color,metal);
     half4 q=half4(color*lit*(1-.53*metal)+env*(.17+stripe+edge*.75+spec*2)*shine+color*i.tint.a*5.1,1);
     if(_Mode>1.5 && _Mode<2.5)q=half4(half3(.38,.52,.56)+stripe*.42,.095+edge*.54+stripe*.115);
     UNITY_APPLY_FOG(i.fogCoord,q);
     return q;
   }
   ENDCG
  }
 }
}
