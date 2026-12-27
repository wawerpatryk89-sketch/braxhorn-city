// Kadry reklamy (BraxFilmMM, tylko w edytorze): 0 = dodaj obraz z jedną wagą do sumy klatki, 1 = gotowa klatka do pliku (w razie potrzeby obrócona o 90 stopni).
Shader "Hidden/BraxFilmSuma"
{
    Properties { _MainTex ("", 2D) = "black" {} _Waga ("", Float) = 1 _Obrot ("", Float) = 0 }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex; float _Waga, _Obrot;
    struct v2f { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f v(appdata_img i) { v2f o; o.p = UnityObjectToClipPos(i.vertex); o.uv = i.texcoord; return o; }
    float4 dodaj(v2f i) : SV_Target { return float4(max(0, tex2D(_MainTex, i.uv).rgb) * _Waga, _Waga); }
    float szum(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
    float4 gotowe(v2f i) : SV_Target { float2 uv = _Obrot > .5 ? float2(i.uv.y, 1 - i.uv.x) : i.uv; float3 c = tex2D(_MainTex, uv).rgb; c += (szum(i.p.xy) - .5) / 600.0 * sqrt(max(c, 1e-4)); return float4(saturate(c), 1); }
    ENDCG
    SubShader
    {
        ZTest Always Cull Off ZWrite Off
        Pass { Blend One One
            CGPROGRAM
            #pragma vertex v
            #pragma fragment dodaj
            ENDCG }
        Pass { Blend Off
            CGPROGRAM
            #pragma vertex v
            #pragma fragment gotowe
            ENDCG }
    }
}
