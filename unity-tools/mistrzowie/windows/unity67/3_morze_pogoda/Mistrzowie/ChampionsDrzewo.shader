// BRAXHORN MIASTO MISTRZÓW — liście i kora drzew właściciela (brzozy R3DWorks; właściciel 7.12.2026: "Wysyłam ci drzewa,
// tylko akceptujemy modele, które są dobrej jakości"). Paczka ma materiały tylko dla URP - w tej grze (wbudowany potok
// renderowania) byłyby różowe, więc drzewa dostają ten materiał: tekstura koloru z wycięciem alfą (gałązki z liśćmi i kora
// w jednym atlasie), mapa normalnych, obie strony widoczne (liście to płaskie karty; tył oświetlany swoją stroną),
// zwykłe światło i cienie gry (Standard), bez połysku. Nic nie świeci.
Shader "Braxhorn/ChampionsDrzewo"
{
    Properties
    {
        _Color ("Barwa", Color) = (1,1,1,1)
        _MainTex ("Kolor (A = wycięcie)", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Normalne", 2D) = "bump" {}
        _Cutoff ("Próg alfy", Range(0,1)) = .17
        _Glossiness ("Gładkość", Range(0,1)) = .08
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        LOD 200
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow vertex:gnij
        #include "Assets/Windows/Niebo/BraxWiatr.cginc"
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color;
        half _Glossiness;
        struct Input { float2 uv_MainTex; fixed facing : VFACE; };
        void gnij(inout appdata_full v) { BraxGnij(v.vertex); }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb; o.Alpha = c.a;
            fixed3 n = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            n.z *= IN.facing > 0 ? 1 : -1;                 // tył karty: normalna na swoją stronę
            o.Normal = n; o.Metallic = 0; o.Smoothness = _Glossiness;
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/Cutout/Diffuse"
}
