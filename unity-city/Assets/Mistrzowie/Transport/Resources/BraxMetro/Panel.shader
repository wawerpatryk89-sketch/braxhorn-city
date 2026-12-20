Shader "Braxhorn/MM127/PanelBiletowy" {
 Properties { _MainTex ("Ekran",2D)="white"{} _Color("Barwa",Color)=(1,1,1,1) }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry+4" }
  Pass {
   Cull Off ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
   struct varyingP { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
   sampler2D _MainTex;
   fixed4 _Color;
   varyingP vert(appdata i) { varyingP o; o.vertex=UnityObjectToClipPos(i.vertex); o.uv=i.uv; return o; }
   fixed4 frag(varyingP i):SV_Target { return tex2D(_MainTex,i.uv)*_Color; }
   ENDCG
  }
 }
}
