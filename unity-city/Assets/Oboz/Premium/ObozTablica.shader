// OBÓZ — tablica wyników z drewna. Plansze właściciela (tło, siatka, zdjęcie, nagłówki) zostają bez zmian w plikach;
// shader zamienia tylko ciemne, „ekranowe” tło planszy na deski, a napisy i linie zostają ostre. Zdjęcie dyscypliny jest nietknięte.
Shader "Braxhorn/ObozTablica"
{
 Properties
 {
  _MainTex("Plansza",2D)="black"{}
  _Deska("Deska",2D)="gray"{}
  _Zdjecie("Zdjecie: x0,y0,x1,y1",Vector)=(.0375,.3435,.2508,.7215)
 }
 SubShader
 {
  Tags{"RenderType"="Opaque"}
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   sampler2D _MainTex,_Deska;float4 _MainTex_ST,_Zdjecie;half _ObozZmierzch;
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;UNITY_FOG_COORDS(1)};
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);UNITY_TRANSFER_FOG(o,o.pos);return o;}
   fixed4 frag(v2f i):SV_Target
   {
    half3 p=tex2D(_MainTex,i.uv).rgb;
    float2 a=step(_Zdjecie.xy,i.uv)*step(i.uv,_Zdjecie.zw);half foto=a.x*a.y;
    // Klasyfikacja nie ma zdjęcia — wtedy w tym miejscu też są deski.
    foto*=step(.02h,dot(tex2Dlod(_MainTex,float4((_Zdjecie.xy+_Zdjecie.zw)*.5,0,7)).rgb,half3(.3,.59,.11)));
    // Deski poziome po 9 desek na wysokość; rowek między deskami i inny odcień każdej.
    float rz=i.uv.y*9;float nr=floor(rz),w=frac(rz);
    half odcien=.86h+.28h*frac(sin(nr*12.9898)*43758.55);
    half rowek=smoothstep(0,.035,w)*smoothstep(0,.035,1-w);
    half3 slojX=tex2D(_Deska,float2(i.uv.x*3.2+nr*.37,(nr*.31+w*.30))).rgb;
    half jas=dot(p,half3(.3,.59,.11));
    // Tło planszy ma jasność 0,004–0,02 (liniowo); jaśniejsze piksele to napisy, linie i ramki.
    half3 drewno=half3(.155,.088,.047)*slojX*2*odcien*lerp(.35h,1,rowek)*(.78h+18*min(jas,.02h));
    half napis=smoothstep(.022h,.10h,jas);
    half3 k=lerp(drewno,p,max(foto,napis));
    k*=lerp(1,.86h,_ObozZmierzch);
    fixed4 c=fixed4(k,1);UNITY_APPLY_FOG(i.fogCoord,c);return c;
   }
   ENDCG
  }
 }
 FallBack "Unlit/Texture"
}
