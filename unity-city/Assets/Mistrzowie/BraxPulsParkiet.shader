// PULS (Miasto Mistrzów) — the LED dance floor 18 x 18 m (owner 2.12 00:28 "tam taka podłoga jest świecąca, mruga ...
// kwadraciki ... zmieniają kolory"; 00:46 "większe nie znaczy szersze, tylko dłuższe"; 00:50 "kręgi od środka chyba lepsze";
// 03:22 "zrób to wszystko"): R1's NOVA floor (Braxhorn/NovaParkiet, unchanged - R1 keeps its three programmes) with ONE
// programme, the rings from the middle - every 8 beats the colours move on, the rings keep running. The same tiles, joints,
// diffuser and dark glass; time and beat from BraxNovaEfekty (_NovaBeat, _NovaAktywny), dark when the player is away.
Shader "Braxhorn/PulsParkiet"
{
    Properties
    {
        _Plytka("Rozmiar płytki (m)", Float) = 1.0
        _Srodek("Środek wzoru (świat XZ / XY)", Vector) = (42,50,0,0)
        _Pion("Ściana (0 = podłoga XZ, 1 = ściana XY, 2 = ściana ZY)", Float) = 0
        _Moc("Jasność", Range(0,4)) = 1.2
        _Baza("Szkło pod płytką", Color) = (.03,.03,.04,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Plytka, _Pion, _Moc; float4 _Srodek; fixed4 _Baza;
            float _NovaCzas, _NovaBeat, _NovaAktywny;
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; };
            struct v2f { float4 pos:SV_POSITION; float3 wp:TEXCOORD0; float3 n:TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float3 Hsv(float h) { float3 k = saturate(abs(frac(h + float3(0, 2.0/3, 1.0/3)) * 6 - 3) - 1); return k; }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = _Pion < .5 ? i.wp.xz : (_Pion < 1.5 ? i.wp.xy : i.wp.zy);
                float2 q = p / _Plytka; float2 id = floor(q); float2 f = frac(q);
                float fuga = step(.04, f.x) * step(f.x, .96) * step(.04, f.y) * step(f.y, .96);
                float beat = _NovaBeat; float faza = frac(beat); float prog = floor(beat / 8.0);
                float2 c = (id + .5) * _Plytka - _Srodek.xy;
                // the rings from the middle only (00:50): R1's third programme
                float d = length(c);
                float jas = pow(saturate(.5 + .5 * cos(d * 1.6 - beat * 3.14159)), 4);
                float barwa = frac(prog * .29 + d * .05);
                float3 kol = Hsv(barwa) * jas * _Moc * fuga * _NovaAktywny;
                // lekka poświata wewnątrz płytki (dyfuzor)
                float2 g = abs(f - .5) * 2; float dyf = 1 - .35 * max(g.x, g.y);
                float3 baza = _Baza.rgb * (1 - fuga * .3);
                return fixed4(baza + kol * dyf, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
