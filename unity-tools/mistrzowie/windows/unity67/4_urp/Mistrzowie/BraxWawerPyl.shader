// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "Braxhorn/WawerPyl"
{
    Properties { _Color ("Piasek", Color) = (0.92,0.735,0.505,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            half4 _Color;
            struct Dana
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float2 wielkosc : TEXCOORD1;
            };
            struct Wynik
            {
                float4 pos : SV_POSITION;
                half3 uv : TEXCOORD0;
                half3 kolor : COLOR0;
                UNITY_FOG_COORDS(1)
            };
            Wynik vert(Dana v)
            {
                Wynik o;
                float3 p = UnityObjectToViewPos(v.vertex.xyz);
                float skala = length(mul((float3x3)unity_ObjectToWorld, float3(1,0,0)));
                p.xy += v.uv * float2(1,.69) * v.wielkosc.x * skala;
                o.pos = mul(UNITY_MATRIX_P,float4(p,1));
                o.uv = half3(v.uv,v.wielkosc.y);
                half3 otoczenie = max(0.0h, ShadeSH9(half4(0,1,0,1)));
                half slonce = saturate(_WorldSpaceLightPos0.y * .57h + .30h);
                o.kolor = _Color.rgb * clamp(otoczenie + _LightColor0.rgb * slonce, .12h, 1.16h);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Wynik i) : SV_Target
            {
                half2 uv = i.uv.xy;
                half r = saturate(1 - dot(uv,uv));
                half4 c = half4(i.kolor, _Color.a * i.uv.z * r * r);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
