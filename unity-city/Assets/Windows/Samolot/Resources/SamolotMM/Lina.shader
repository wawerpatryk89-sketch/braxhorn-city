// Lina holownicza: ciemna, bez cieniowania, żeby na tle nieba było ją widać z każdej strony.
Shader "Braxhorn/Samolot/Lina"
{
    Properties { _Color ("Barwa", Color) = (.09,.08,.07,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; UNITY_FOG_COORDS(0) };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); UNITY_TRANSFER_FOG(o, o.pos); return o; }
            fixed4 frag(v2f i) : SV_Target { fixed4 c = _Color; UNITY_APPLY_FOG(i.fogCoord, c); return c; }
            ENDCG
        }
    }
    Fallback Off
}
