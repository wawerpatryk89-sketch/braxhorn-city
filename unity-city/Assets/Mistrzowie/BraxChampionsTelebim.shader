Shader "Braxhorn/Mistrzowie/Telebim"
{
    Properties { _MainTex ("Transmisja", 2D) = "black" {} }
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
            sampler2D _MainTex;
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
                return fixed4(tex2D(_MainTex, i.uv).rgb, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
