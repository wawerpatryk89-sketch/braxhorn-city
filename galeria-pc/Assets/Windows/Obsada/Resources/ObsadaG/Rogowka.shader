// Rogówka: cienka mokra powłoka na oku. Odbicie otoczenia i jeden żywy błysk lampy, bez którego oko wygląda na martwe.
Shader "Braxhorn/ObsadaG/Rogowka"
{
    Properties { _MainTex ("", 2D) = "white" {} _Blysk ("Błysk", Range(0,2)) = .9 _Odbicie ("Odbicia", Range(0,1)) = .8 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="AlphaTest+20" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap noshadow
            #include "ObsadaG.cginc"
            half _Blysk;
            half4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos.xyz - i.w), l = kierunekSwiatla(i.w); half f = .03 + .97 * pow(1 - saturate(dot(n, v)), 5); half3 oto = max(0, ShadeSH9(half4(0, 1, 0, 1))) + _SalaGora.rgb * _SalaGora.a;
                half3 bok = normalize(cross(half3(0, 1, 0), v)); half3 h = normalize(v + half3(0, .75, 0) + bok * .42); half b = smoothstep(.9925, .9965, dot(n, h));
                half3 c = odbicie(i.w, v, n, .06) * f * _Odbicie + oto * b * _Blysk + _LightColor0.rgb * ggx(n, v, l, .10) * saturate(dot(n, l)) * .035;
                half4 o = half4(c, saturate(f * .5)); UNITY_APPLY_FOG_COLOR(i.fogCoord, o, half4(0,0,0,0)); return o;
            }
            ENDCG
        }
    }
    Fallback Off
}
