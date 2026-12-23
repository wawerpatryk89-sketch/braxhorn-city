// OBÓZ — płomienie mis ogniowych i pochodni: świecąca bryła z miękkim brzegiem i ruchem liczonym w wierzchołkach.
Shader "Braxhorn/ObozOgien"
{
 Properties{_Moc("Moc",Range(0,4))=1.5}
 SubShader
 {
  Tags{"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Blend One One ZWrite Off Cull Back
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   half _Moc;
   struct dane{float4 vertex:POSITION;float3 normal:NORMAL;fixed4 color:COLOR;float2 uv:TEXCOORD0;};
   struct v2f{float4 pos:SV_POSITION;half4 kolor:COLOR0;half3 n:TEXCOORD0;half3 v:TEXCOORD1;half h:TEXCOORD2;};
   v2f vert(dane d)
   {
    v2f o;float faza=d.uv.x*41+_Time.y*7,h=saturate(d.uv.y);
    float3 w=mul(unity_ObjectToWorld,d.vertex).xyz;
    w.x+=(sin(faza+h*5)*.055+sin(faza*1.7+h*9)*.025)*h*h;
    w.z+=(cos(faza*.83+h*4.3)*.05)*h*h;
    w.y+=(sin(faza*1.31)*.05+sin(faza*2.3+1.7)*.03)*h;
    o.pos=mul(UNITY_MATRIX_VP,float4(w,1));o.n=UnityObjectToWorldNormal(d.normal);o.v=UnityWorldSpaceViewDir(w);
    o.kolor=d.color;o.h=h;return o;
   }
   half4 frag(v2f i):SV_Target
   {
    half f=saturate(dot(normalize(i.n),normalize(i.v)));
    half a=f*f*(1-smoothstep(.35h,1,i.h))*(.55h+.45h*smoothstep(0,.12h,i.h));
    return half4(i.kolor.rgb*i.kolor.rgb*(a*_Moc),1);
   }
   ENDCG
  }
 }
 FallBack Off
}
