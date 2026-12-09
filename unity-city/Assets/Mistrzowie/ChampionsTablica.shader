// MIASTO MISTRZÓW — EKRAN TABLICY TOP 10 toru kładów (właściciel 9.12: tablica premium, bez pikseli, obraz ostry i ruchomy;
// „Takiej jakości wymagam wszędzie”; 10:51 jego zdjęcie w tle). Obraz tablicy (BraxChampionsTablicaTop / BraxChampionsTablicaUklad)
// to trzy siatki przed panelem LED: zdjęcie właściciela w tle, kształty w kolorach wierzchołków (gradienty) i litery z atlasu
// fontu premium (Montserrat). Jeden shader na wszystkie: kolor wierzchołka (sRGB → przestrzeń liniowa) × tekstura;
// _TylkoAlfa = 1 dla atlasu liter (z tekstury tylko pokrycie litery, kolor z wierzchołka).
// Bez oświetlenia — ekran świeci sam, jak panel LED; przezroczystość tylko na krawędziach liter i w przejściach.
Shader "Braxhorn/ChampionsTablica"
{
    Properties
    {
        _MainTex ("Atlas (alfa)", 2D) = "white" {}
        _Jasnosc ("Jasność ekranu", Float) = 1
        _TylkoAlfa ("Z tekstury tylko alfa (atlas liter)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST; half _Jasnosc, _TylkoAlfa;
            struct a2v { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            v2f vert (a2v v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.color = v.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.color.rgb = GammaToLinearSpace(o.color.rgb);
                #endif
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                half4 t = tex2D(_MainTex, i.uv);
                half3 rgb = lerp(t.rgb, half3(1, 1, 1), _TylkoAlfa);
                return half4(i.color.rgb * rgb * _Jasnosc, i.color.a * t.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
