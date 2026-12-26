// Deszcz wokół kamery, liczony na karcie. Wzór: filmy właściciela z 26.12, 03:23 (ulewa nad dachem, ulica nocą): tysiące cienkich, bladych, krótkich kropel, dalej zasłona z drobnych smug,
// na ziemi małe koronki rozprysków, a przy ulewie mgiełka tuż nad nawierzchnią. Pod dachem nie pada (wysokości z _BraxDach), krople łapią światło nieba i latarni.
Shader "Hidden/Braxhorn/Deszcz"
{
    SubShader
    {
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_local _ BRYZGI ZASLONA MGIELKA CHLAP
            #include "UnityCG.cginc"
            #include "Assets/Windows/Niebo/BraxNoc.cginc"
            float4 _LightColor0; float _Udzial, _Dal; half4 _MM127Doba; float4 _BraxWiatrT; sampler2D_float _CameraDepthTexture;
            struct we { float4 v : POSITION; float3 n : NORMAL; float4 u : TEXCOORD0; };
            struct wy { float4 p : SV_POSITION; float4 u : TEXCOORD0; float4 c : TEXCOORD1; float3 w : TEXCOORD2; float4 e : TEXCOORD3; };
            float3 Swiatlo(float3 w)
            {
                float3 s = lerp(float3(.60, .65, .71) * _BraxNiebo.x, float3(.030, .042, .075), _BraxNiebo.y) + _BraxBlysk.x * float3(.62, .64, .85);
                #ifdef BRAX_SIATKA
                s += min(BraxLampyMiasta(w, float3(0, 1, 0), float3(0, 1, 0), 1, 0, 1) * .55, 1.8);
                #endif
                return s;
            }
            float2 Niesie() { return _BraxWiatr.zw * lerp(.3, 6.5, _BraxPogoda.z * _BraxPogoda.z); }       // jak szybko wiatr niesie krople (m/s); ta sama liczba sumuje dryf w skrypcie
            float Piksel(float d) { return 2 * d / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y); }
            wy vert(we i)
            {
                wy o; o.p = float4(2, 2, 2, 1); o.u = 0; o.c = 0; o.w = 0; o.e = 0; float3 kam = _WorldSpaceCameraPos;
                #if defined(ZASLONA)
                // walce wokół kamery: i.v = kierunek i wysokość w promieniach, u.x = promień, u.y = kąt 0..1, u.z = nr warstwy
                float R = i.u.x; float3 w = kam + float3(i.v.x * R, i.v.y * R, i.v.z * R); o.w = w; o.u = float4(i.u.y, R, i.u.z, i.v.y); o.p = mul(UNITY_MATRIX_VP, float4(w, 1));
                float2 st = float2(-i.v.z, i.v.x), n = Niesie(); o.e = float4(dot(n, st) / 7.5, 0, 0, 0); o.c = float4(Swiatlo(float3(w.x, max(w.y, kam.y - 1), w.z)), 1); return o;
                #elif defined(CHLAP)
                // krople spod butów i kół (0), krąg na wodzie (1), mgiełka spod kół (2); u.w = rodzaj + wiek 0..1
                float3 w = i.v.xyz, dk = kam - w; float d = length(dk), ro = floor(i.u.w), wiek = frac(i.u.w), px = Piksel(d); o.u = float4(i.u.xy, ro, wiek);
                if (ro < .5 || (ro > 2.5 && ro < 4.5)) { float sz = max(length(i.n), .05), s = max(i.u.z * .5, px * .7); float3 os = i.n / sz, bok = normalize(cross(os, dk) + 1e-5); w += bok * i.u.x * s + os * i.u.y * (s + sz * .008); o.c = float4(Swiatlo(w) * 1.15, .55 * smoothstep(1, .75, wiek) * saturate(i.u.z * .5 / s * 1.6)); if (ro > 2.5) o.c = float4(Swiatlo(w) * float3(.62, .52, .40) + _LightColor0.rgb * float3(.16, .135, .10), .85 * smoothstep(1, .8, wiek)); if (ro > 3.5) o.c = float4(Swiatlo(w) * 1.45 + _LightColor0.rgb * .22, .88 * smoothstep(1, .85, wiek)); }
                else if (ro > 4.5) { /* kurz spod kół i butów: 5 ruda ziemia, 6 suchy piasek */ float s = i.u.z * lerp(1, 4.2, sqrt(wiek)); w += normalize(cross(float3(0, 1, 0), dk)) * i.u.x * s + float3(0, 1, 0) * i.u.y * s * .8; float3 zi = ro < 5.5 ? float3(.52, .31, .17) : float3(.62, .53, .41); o.c = float4(zi * (Swiatlo(w) * .75 + _LightColor0.rgb * .26), .34 * smoothstep(0, .08, wiek) * (1 - wiek) * (1 - wiek)); }
                else if (ro < 1.5) { w += float3(i.u.x, 0, i.u.y) * i.u.z; o.c = float4(Swiatlo(w), .30 * (1 - wiek) * (1 - wiek)); }
                else { float s = i.u.z * lerp(1, 3.6, sqrt(wiek)); w += normalize(cross(float3(0, 1, 0), dk)) * i.u.x * s + float3(0, 1, 0) * i.u.y * s * .6; o.c = float4(Swiatlo(w) * .9, .16 * smoothstep(0, .1, wiek) * (1 - wiek)); }
                o.w = w; o.p = mul(UNITY_MATRIX_VP, float4(w, 1)); return o;
                #else
                if (i.u.z > _Udzial) return o;
                #if defined(BRYZGI)
                float3 box = float3(20, 1, 20); float t = _Time.y * 5.2 + i.u.w * 11, cykl = floor(t), f = frac(t); float2 r = frac(i.v.xz + float2(BraxHasz(float2(cykl, i.u.w * 97)), BraxHasz(float2(i.u.w * 57, cykl))));
                float2 xz = kam.xz + (frac(r - kam.xz / box.xz + .5) - .5) * box.xz; float y = BraxDach(float3(xz.x, 0, xz.y)); if (y < -9e3 || y > kam.y + 8) return o;
                float3 w = float3(xz.x, y, xz.y), dk = kam - w; float d = length(dk), wiel = lerp(.55, 1.25, BraxHasz(float2(i.u.w * 31, cykl))) * lerp(.7, 1, _Udzial), px = Piksel(d), s = max(.030 * wiel, px * 1.5); float3 bok = normalize(cross(float3(0, 1, 0), dk));
                w += bok * i.u.x * s + float3(0, 1, 0) * (i.u.y * 1.5 - .08) * s; o.w = w; o.u = float4(i.u.x, i.u.y * 1.5 - .08, f, BraxHasz(float2(cykl, i.u.w * 13))); o.p = mul(UNITY_MATRIX_VP, float4(w, 1));
                o.c = float4(Swiatlo(w + float3(0, .1, 0)) * 1.1, .42 * saturate(1.5 - d / 7.5)); return o;
                #elif defined(MGIELKA)
                float3 box = float3(44, 1, 44); float2 n = Niesie() * .35, xz = frac(i.v.xz + (n * _Time.y * 0 + _BraxWiatrT.zw * .35) / box.xz) * box.xz; xz = kam.xz + (frac((xz - kam.xz) / box.xz + .5) - .5) * box.xz;
                float y = BraxDach(float3(xz.x, 0, xz.y)); if (y < -9e3 || y > kam.y + 9) return o; float3 w = float3(xz.x, y, xz.y), dk = kam - w; float d = length(dk); float3 bok = normalize(cross(float3(0, 1, 0), dk));
                w += bok * i.u.x * lerp(1.8, 3.4, i.u.w) + float3(0, 1, 0) * (i.u.y * lerp(.45, .95, i.u.w)); o.w = w; o.u = float4(i.u.x, i.u.y, i.u.w, 0); o.p = mul(UNITY_MATRIX_VP, float4(w, 1)); o.e = ComputeScreenPos(o.p); o.e.z = -mul(UNITY_MATRIX_V, float4(w, 1)).z;
                o.c = float4(Swiatlo(w) * .85, .045 * smoothstep(.35, 1, _Udzial) * smoothstep(1.5, 5, d) * smoothstep(22, 13, d)); return o;
                #else
                float3 box = float3(15, 11, 15); float szyb = lerp(6.2, 8.6, i.u.w); float3 w = i.v.xyz * box + float3(_BraxWiatrT.z, -szyb * _Time.y, _BraxWiatrT.w); w = kam + (frac((w - kam) / box + .5) - .5) * box; if (BraxDach(w) > w.y) return o;
                float2 n = Niesie(); float3 pred = float3(n.x, -szyb, n.y), dk = kam - w; float d = length(dk); if (d < 1.1) return o; float3 os = normalize(pred), bok = normalize(cross(os, dk));
                float dl = length(pred) * lerp(.011, .019, i.u.w), px = Piksel(d), pr = lerp(.0006, .0011, i.u.w), szer = max(pr, px * .5); w += bok * i.u.x * szer + os * (i.u.y - .5) * dl;      // smuga = droga kropli w czasie jednej klatki filmu: 7–16 cm
                o.w = w; o.u = float4(i.u.x, i.u.y, 0, 0); o.p = mul(UNITY_MATRIX_VP, float4(w, 1)); o.c = float4(Swiatlo(w) * 1.15, .50 * saturate(pr / szer * 1.8) * smoothstep(1.1, 2.4, d) * smoothstep(8.5, 5, d)); return o;
                #endif
                #endif
            }
            // jedna warstwa smug: kolumna ma stałą szerokość kątową, smugi spadają, w porywach idą falami
            float Smugi(float kat, float y, float R, float skos, float faza, float szyb, float dl, float gest)
            {
                const float N = 1720; float k = kat * N + (skos * (y - _WorldSpaceCameraPos.y) / (6.28318 * R)) * N + faza * 7.31, kol = floor(k), x = frac(k); kol = fmod(kol + N * 8, N); float h = BraxHasz(float2(kol, faza)), wys = lerp(.9, 1.7, h);
                float v = (y + _Time.y * szyb * lerp(.85, 1.15, h)) / wys + h * 37, w = floor(v), q = frac(v); float jest = step(BraxHasz(float2(kol + faza * 91, w)), gest);
                float poc = BraxHasz(float2(w, kol + 3.7)) * .6, l = dl * lerp(.6, 1.3, BraxHasz(float2(w + 11, kol))) / wys, wzd = smoothstep(poc, poc + l * .3, q) * smoothstep(poc + l, poc + l * .6, q), sr = .25 + .5 * BraxHasz(float2(kol + 5, w)), fw = fwidth(kat * N); if (fw > 100) fw = .25;
                return jest * wzd * saturate(1 - abs(x - sr) / max(.15, fw * .75)) * saturate(.30 / max(fw, .15));
            }
            half4 frag(wy i) : SV_Target
            {
                #if defined(ZASLONA)
                float y = i.w.y, R = i.u.y; if (BraxDach(i.w) > y) discard; float podmuch = lerp(1, .55 + .9 * BraxSzum(float2(i.u.x * 40 + _BraxWiatrT.x * .55, y * .10 - _Time.y * .5 + i.u.z * 9)), saturate(_BraxPogoda.z * 1.2)), gest = _Udzial * lerp(.30, .55, i.u.z / 3) * podmuch;
                float s = Smugi(i.u.x, y, R, i.e.x, i.u.z * 2 + 1, 7.6, .16, gest) + Smugi(i.u.x, y, R, i.e.x, i.u.z * 2 + 2, 8.7, .13, gest);
                float a = s * lerp(.42, .30, i.u.z / 3) + _Udzial * _Udzial * .022 * podmuch; a *= smoothstep(1.7, .9, abs(i.u.w)) * (i.u.z > 1.5 ? _Dal : 1); return half4(i.c.rgb, saturate(a));
                #elif defined(BRYZGI)
                // koronka: pięć kropelek po łuku i krótki błysk w miejscu uderzenia
                float2 p = i.u.xy; float f = i.u.z, a = 0; [unroll] for (int k = 0; k < 5; k++) { float h = BraxHasz(float2(k * 3.7, i.u.w * 91)), kx = (k - 2) * .38 + (h - .5) * .3; float2 c = float2(kx * f * 1.15, (2.6 + 1.9 * h) * f * (1 - f) * (1 - .35 * abs(kx))); a += smoothstep(.10, .03, length(p - c)) * (1 - f * f); }
                a += smoothstep(.34, 0, length(p * float2(.8, 2.6))) * smoothstep(.35, 0, f); return half4(i.c.rgb, saturate(a) * i.c.a);
                #elif defined(CHLAP)
                float r = length(i.u.xy); if (i.u.z < .5 || (i.u.z > 2.5 && i.u.z < 4.5)) return half4(i.c.rgb, i.c.a * saturate((1 - r) * 3)); if (i.u.z < 1.5) return half4(i.c.rgb, i.c.a * smoothstep(.16, 0, abs(r - lerp(.12, .85, sqrt(i.u.w)))));
                return half4(i.c.rgb, i.c.a * saturate(1 - r) * saturate(1 - r) * 2 * (.5 + BraxSzum(i.u.xy * 2.3 + i.u.w * 3)));
                #elif defined(MGIELKA)
                float z = LinearEyeDepth(tex2Dproj(_CameraDepthTexture, i.e).r); float a = (1 - i.u.x * i.u.x); a *= a * smoothstep(0, .12, i.u.y) * smoothstep(1, .15, i.u.y) * (.45 + 1.1 * BraxSzum(i.w.xz * .55 + float2(i.w.y * 1.3 - _Time.y * .35, i.u.z * 9)));
                return half4(i.c.rgb, saturate(a * i.c.a * saturate((z - i.e.z) * 1.6)));
                #else
                return half4(i.c.rgb, saturate(i.c.a * (1 - i.u.x * i.u.x) * smoothstep(0, .25, i.u.y) * smoothstep(1, .6, i.u.y)));
                #endif
            }
            ENDCG
        }
    }
}
