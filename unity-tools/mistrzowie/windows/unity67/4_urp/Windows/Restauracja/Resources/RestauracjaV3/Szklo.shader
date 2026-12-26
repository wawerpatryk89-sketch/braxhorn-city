// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
// Kieliszki, kryształ i lód: cienkie szkło z odbiciem otoczenia i jasną krawędzią.
Shader "Braxhorn/Restauracja/Szklo"
{
    Properties { _Color ("Barwa i krycie", Color) = (.92,.95,.97,.05) _Odbicie ("Odbicie", Float) = 1 _Lampy ("Moc wypalonych lamp", Float) = 17 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off Cull Back Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "UnityStandardUtils.cginc"      // BoxProjectedCubemapDirection jest tylko tutaj
            half4 _Color; half _Odbicie, _Lampy;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half4 k : COLOR; UNITY_FOG_COORDS(2) };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); o.k = v.color; UNITY_TRANSFER_FOG(o, o.pos); return o; }
            half4 frag(v2f i) : SV_Target
            {
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.w), n = normalize(i.n); n = dot(n, v) < 0 ? -n : n;
                float3 r = reflect(-v, n);
                #if defined(UNITY_SPECCUBE_BOX_PROJECTION)
                    r = BoxProjectedCubemapDirection(r, i.w, unity_SpecCube0_ProbePosition, unity_SpecCube0_BoxMin, unity_SpecCube0_BoxMax);
                #endif
                half3 e = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, r, .4), unity_SpecCube0_HDR);
                half g = 1 - saturate(dot(n, v)); half f = .05 + .95 * g * g * g * g * g; half brzeg = g * g * g;
                half3 lampy = i.k.rgb * i.k.rgb * _Lampy; lampy /= 1 + lampy * .4;
                half a = saturate(_Color.a + f * .8 + brzeg * .16);
                half3 c = _Color.rgb * _Color.a * (lampy + .15) + e * f * _Odbicie + lampy * brzeg * .16;
                half4 o = half4(c, a); UNITY_APPLY_FOG_COLOR(i.fogCoord, o, half4(unity_FogColor.rgb * a, a)); return o;
            }
            ENDCG
        }
    }
    Fallback Off
}
