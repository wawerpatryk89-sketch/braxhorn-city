// URP, etap 1: przebieg przestawiony na UniversalForward, kierunek i kolor słońca podaje BraxSwiatloURP.
Shader "Braxhorn/WawerFlora"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Mapa drzewa", 2D) = "white" {}
        _Cutoff ("Próg alfa", Range(0,1)) = 0.35
        [HideInInspector] _Leaf ("Liście", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Odrzucane strony", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull [_Cull]
        ZWrite On
        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="UniversalForward" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _MainTex;
            half _Cutoff, _Leaf;
            struct OutFlora
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                half3 ambient : TEXCOORD2;
                half3 diffuse : TEXCOORD3;
                UNITY_FOG_COORDS(4)
                UNITY_SHADOW_COORDS(5)
            };
            OutFlora vert(appdata_full v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                OutFlora o;
                UNITY_INITIALIZE_OUTPUT(OutFlora, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                half3 n = UnityObjectToWorldNormal(v.normal);
                half3 l = normalize(UnityWorldSpaceLightDir(o.worldPos));
                half3 view = normalize(UnityWorldSpaceViewDir(o.worldPos));
                half ndl = dot(n,l);
                half phase = saturate(dot(-l,view));
                half3 scatter = half3(.21h,.24h,.10h) * (phase * phase);
                half3 leaves = (.22h + .75h * abs(ndl)) + scatter;
                o.diffuse = lerp(half3(1,1,1)*saturate(ndl), leaves, _Leaf);
                half3 skyN = normalize(half3(n.x,lerp(n.y,abs(n.y)+.25h,_Leaf),n.z));
                o.ambient = max(0.0h, ShadeSH9(half4(skyN,1)));
                #ifdef VERTEXLIGHT_ON
                    o.ambient += Shade4PointLights(unity_4LightPosX0,unity_4LightPosY0,unity_4LightPosZ0,
                        unity_LightColor[0].rgb,unity_LightColor[1].rgb,unity_LightColor[2].rgb,unity_LightColor[3].rgb,
                        unity_4LightAtten0,o.worldPos,skyN);
                #endif
                UNITY_TRANSFER_FOG(o,o.pos);
                UNITY_TRANSFER_SHADOW(o,v.texcoord1.xy);
                return o;
            }
            half4 frag(OutFlora i) : SV_Target
            {
                half4 t = tex2D(_MainTex, i.uv);
                clip(t.a - _Cutoff);
                UNITY_LIGHT_ATTENUATION(cien, i, i.worldPos);
                half4 color = half4(t.rgb * (i.ambient + _LightColor0.rgb * cien * i.diffuse), 1);
                UNITY_APPLY_FOG(i.fogCoord,color);
                return color;
            }
            ENDCG
        }
        Pass
        {
            Name "CASTER"
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half _Cutoff;
            struct OutShadow
            {
                V2F_SHADOW_CASTER;
                float2 uv : TEXCOORD1;
            };
            OutShadow vert(appdata_full v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                OutShadow o;
                UNITY_INITIALIZE_OUTPUT(OutShadow, o);
                o.uv = v.texcoord.xy;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            half4 frag(OutShadow i) : SV_Target
            {
                clip(tex2D(_MainTex,i.uv).a - _Cutoff);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    FallBack Off
}
