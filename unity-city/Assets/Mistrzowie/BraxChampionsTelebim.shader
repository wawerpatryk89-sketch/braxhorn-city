Shader "Braxhorn/Mistrzowie/Telebim"
{
    Properties { _MainTex ("Transmisja", 2D) = "black" {} _TV ("Kolejność",2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _TV;
            struct ScreenVertex { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            ScreenVertex vert(appdata_base v)
            {
                ScreenVertex o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            fixed4 frag(ScreenVertex i) : SV_Target
            {
                fixed3 img = tex2D(_MainTex, i.uv).rgb;
                fixed3 bar = tex2D(_TV, float2(i.uv.x, saturate((i.uv.y-0.9270833)*13.714286))).rgb;
                return fixed4(lerp(img,bar,step(.9270833,i.uv.y)),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
