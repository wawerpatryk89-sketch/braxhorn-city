Shader "Braxhorn/Flora32/Leaves"
{
    Properties
    {
        _MainTex ("Albedo (alpha mask)", 2D) = "white" {}
        [NoScaleOffset] [Normal] _BumpMap ("Normals", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Cutoff", Range(0,1)) = 0.41
        _Glossiness ("Smoothness", Range(0,1)) = 0.08
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Off
        ZWrite On
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow vertex:gnij
        #include "Assets/Windows/Niebo/BraxWiatr.cginc"
        sampler2D _MainTex;
        sampler2D _BumpMap;
        fixed4 _Color;
        half _Glossiness;
        struct Input {
            float2 uv_MainTex;
            fixed faceSign : VFACE;
        };
        void gnij(inout appdata_full v) { BraxGnij(v.vertex); }
        void surf(Input v, inout SurfaceOutputStandard output)
        {
            fixed4 albedo = tex2D(_MainTex, v.uv_MainTex) * _Color;
            half3 normalTS = UnpackNormal(tex2D(_BumpMap, v.uv_MainTex));
            normalTS.z *= (v.faceSign < 0.0h ? -1.0h : 1.0h);
            output.Albedo = albedo.rgb;
            output.Normal = normalTS;
            output.Metallic = 0.0h;
            output.Smoothness = _Glossiness;
            output.Alpha = albedo.a;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}
