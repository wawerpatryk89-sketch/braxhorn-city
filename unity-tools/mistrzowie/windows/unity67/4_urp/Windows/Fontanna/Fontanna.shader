// WODA FONTANN, kropla po kropli (właściciel 29.12.2026, 17:44–17:48: „fontanna z życia wzięta”, „każda woda w cząsteczkach policzona tak samo”, „jedną widowiskową, jak tu u mnie”).
// Karta liczy każdą kroplę i każdy odcinek strugi z rzutu: wychodzi z dyszy z prędkością v = √(2gH), leci po paraboli i spada. Woda pamięta chwilę, w której wyszła, więc po zamknięciu zaworu reszta strugi dolatuje do końca, jak w prawdziwej fontannie.
// _Pokaz 1: program zaworów i kolorów (jedna fontanna, w parku wieżowców). 0: klasyczna, płynie stale.
Shader "Braxhorn/Fontanna"
{
    Properties { _Pokaz ("Pokaz", Float) = 0 [HideInInspector] _Stoi ("Chwila do zdjęcia (s), 0 = płynie", Float) = 0 _Krycie ("Krycie", Range(0,1)) = .85 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex W
            #pragma fragment P
            #include_with_pragmas "Assets/Windows/URP/MMPragmyForward.hlsl"
            #define MM_FORWARD
            #include "Assets/Windows/URP/MMPodstawa.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Stoi, _Pokaz, _Krycie; CBUFFER_END
            #include "Assets/Windows/Fontanna/FontannaPokaz.hlsl"
            // p: dysza albo miejsce plusku (m); n: prędkość w bok x (m/s), wysokość H (m), prędkość w bok z; uv: brzeg −1..1 i miejsce na strudze 0..1 (kropla: oba brzegi); a: los, szerokość (m), rodzaj (0 struga, 1 kropla, 2 plusk), grupa; b: opóźnienie (s), o ile niżej kończy się lot (m)
            struct We { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 a : TEXCOORD1; float2 b : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Wy { float4 cs : SV_POSITION; float4 uv : TEXCOORD0; float3 ws : TEXCOORD1; float4 inne : TEXCOORD2; float3 lampy : TEXCOORD3; };
            Wy W(We v)
            {
                Wy o = (Wy)0; UNITY_SETUP_INSTANCE_ID(v); float t = FCzas(), los = v.a.x; int rodzaj = (int)(v.a.z + .5), gr = (int)(v.a.w + .5); float2 wiatr = _BraxWiatr.zw * (_BraxPogoda.z * _BraxPogoda.z * .8);
                float skala = length(TransformObjectToWorldDir(float3(1, 0, 0), false)), H = v.n.y, v0 = sqrt(2 * G9 * H), lot = (v0 + sqrt(v0 * v0 + 2 * G9 * v.b.y)) / G9, wiek = (rodzaj == 0 ? v.uv.y : frac(t / lot + los)) * lot;
                float zaw = Zawor(gr, t - wiek - v.b.x), cis = rodzaj == 2 ? 1 : (.70 + .30 * zaw) * (1 + .025 * sin((t - wiek) * 8.1 + los * 40) + .02 * sin((t - wiek) * 13.7 + los * 71)), v1 = v0 * sqrt(cis), y = v1 * wiek - .5 * G9 * wiek * wiek, vy = v1 - G9 * wiek, w = wiek / lot, krycie = zaw; if (y < -v.b.y) krycie = 0;
                float3 lp = v.p + float3(v.n.x, 0, v.n.z) * wiek + float3(wiatr.x, 0, wiatr.y) * (wiek * wiek); lp.y += max(y, -v.b.y); float szer = v.a.y * (rodzaj == 0 ? 1 + 1.1 * w : .7 + .6 * w); krycie *= rodzaj == 0 ? lerp(1, .62, w) : smoothstep(0, .06, w) * (1 - smoothstep(.93, 1, w)) * (1 - .3 * w);
                float3 c = TransformObjectToWorld(lp), doK = normalize(_WorldSpaceCameraPos - c), pred = TransformObjectToWorldDir(float3(v.n.x + wiatr.x * wiek * 2, vy + (abs(vy) < .05 ? .05 : 0), v.n.z + wiatr.y * wiek * 2)), bok = normalize(cross(pred, doK) + 1e-5);
                float odl = distance(_WorldSpaceCameraPos, c), piksel = odl * 2 / (_ScreenParams.y * abs(UNITY_MATRIX_P._m11)), pol = szer * .5 * skala, pol2 = max(pol, piksel * .8); krycie *= pol / pol2; o.ws = c + bok * (v.uv.x * pol2); if (rodzaj > 0) o.ws += pred * (v.uv.y * (pol2 + length(float3(v.n.x, vy, v.n.z)) * skala * .012));
                if (krycie <= .003) o.ws = c; o.cs = TransformWorldToHClip(o.ws); o.uv = float4(v.uv, wiek, los); o.inne = float4(krycie, y, rodzaj, 0); o.lampy = BarwaLamp(gr, t) * (MocLamp() * (.55 + .75 * exp(-max(y, 0) * .28))); return o;
            }
            float4 P(Wy i) : SV_Target
            {
                float a, jas = 1; if (i.inne.z > .5) { float r = dot(i.uv.xy, i.uv.xy); a = saturate(1 - r); a = sqrt(a) * a; }
                else { float e = saturate(1 - i.uv.x * i.uv.x), tt = i.uv.z - FCzas(), s1 = FSzum(float2(i.uv.w * 37, tt * 9)), s2 = FSzum(float2(i.uv.x * 2.3 + i.uv.w * 71, tt * 31)); a = e * lerp(1, smoothstep(.22, .58, s1 * .55 + s2 * .45), saturate(.25 + 1.1 * i.uv.y)); jas = .78 + .45 * s2; }
                a *= i.inne.x * _Krycie; clip(a - .004); Light s = GetMainLight(TransformWorldToShadowCoord(i.ws)); float3 V = GetWorldSpaceNormalizeViewDir(i.ws); float przod = pow(saturate(dot(V, -s.direction)), 5);
                float3 c = (s.color * lerp(.25, 1, s.shadowAttenuation) * (.38 + 1.1 * przod) + SampleSH(float3(0, 1, 0)) * .9) * jas * .92 + i.lampy * jas; return float4(BlendDistanceFog(c, i.cs) * GetPreExposureMultiplier(), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
