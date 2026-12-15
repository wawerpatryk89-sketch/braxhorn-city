// MIASTO MISTRZÓW — the beach fire's flames (owner 9.12.2026: "Ognisko z kłodami"; 16:35 "A ogień ma być prawdziwym ogniem";
// 17:26 his own animated fire: "Zobacz, mam gifa, ogniska ... coś z tego zrobisz?"; BraxChampionsOgnisko).
// HIS FIRE as a flipbook: _Klatki holds his twelve frames (4 x 3, unity-tools/mistrzowie/ognisko/ogien_wlasciciela.py: his
// flames keyed off his white ground, premultiplied), played at his 10 frames a second, each frame blended into the next (no
// stepping). One quad, always turned to the camera about the upright (a cylindrical billboard: the flame never shows its edge),
// its foot on the teepee's middle: the mesh is the quad built along world x (u across, v up, _Szer x _Wys world metres); its
// foot is found back from the corner and the uv, then the corner is laid along the camera's right - the same with static
// batching (world vertices). Premultiplied over the scene (Blend One OneMinusSrcAlpha): it glows at night and stands on the
// sand by day. No depth write, both faces; the frames' phase from where the fire stands.
Shader "Braxhorn/Ognisko"
{
    Properties
    {
        _Klatki("Klatki ognia (premultiplied RGBA)", 2D) = "black" {}
        _Kolumny("Kolumny", Float) = 4
        _Wiersze("Wiersze", Float) = 3
        _Klatek("Klatek", Float) = 12
        _Fps("Klatek na sekundę", Float) = 10
        _Moc("Jasność", Range(0,3)) = 1.15
        _Krycie("Krycie", Range(0,1)) = .92
        _Szer("Szerokość (m)", Float) = 1.97
        _Wys("Wysokość (m)", Float) = 2.54
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="False" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Klatki;
            float _Kolumny, _Wiersze, _Klatek, _Fps, _Moc, _Krycie, _Szer, _Wys;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float faza:TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 stopa = wp - float3((v.uv.x - .5) * _Szer, v.uv.y * _Wys, 0);
                float2 d = stopa.xz - _WorldSpaceCameraPos.xz;
                d = dot(d, d) > 1e-6 ? normalize(d) : float2(0, 1);
                float3 prawo = float3(d.y, 0, -d.x);
                float3 p = stopa + prawo * ((v.uv.x - .5) * _Szer) + float3(0, v.uv.y * _Wys, 0);
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.uv = v.uv;
                o.faza = frac(sin(dot(floor(stopa.xz * 4), float2(12.9898, 78.233))) * 43758.5453) * _Klatek;
                return o;
            }
            float2 Komorka(float k, float2 uv)
            {
                float kol = fmod(k, _Kolumny), wie = floor(k / _Kolumny);
                return float2((kol + uv.x) / _Kolumny, 1 - (wie + 1 - uv.y) / _Wiersze);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _Fps + i.faza;
                float k0 = fmod(floor(t), _Klatek), k1 = fmod(k0 + 1, _Klatek), w = frac(t);
                float2 uv = float2(i.uv.x, clamp(i.uv.y, .002, .998));
                float4 c = lerp(tex2D(_Klatki, Komorka(k0, uv)), tex2D(_Klatki, Komorka(k1, uv)), w);
                return float4(c.rgb * _Moc, c.a * _Krycie);
            }
            ENDCG
        }
    }
    Fallback Off
}
