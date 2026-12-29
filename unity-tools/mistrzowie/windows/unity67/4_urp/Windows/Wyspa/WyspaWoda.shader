// JEZIORA, RZEKA, POTOKI I WODOSPADY WYSPY (właściciel 26.12, 20:24: „woda naturalna, cząsteczki”): przezroczysta, widać dno, odbija drzewa, skały i niebo, płynie.
Shader "Braxhorn/WyspaWoda"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Obraz (wodospad, piana)", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Zmarszczki (RGB)", 2D) = "gray" {}
        _Typ ("0 jezioro, 1 rzeka, 2 wodospad, 3 piana", Float) = 0
        _Barwa ("Barwa wody (liniowo)", Vector) = (.020,.150,.140,1)
        _Pochlanianie ("Pochłanianie na j.", Vector) = (.75,.17,.15,0)
        _Metnosc ("Mętność na j.", Float) = .20
        _Fala ("Siła zmarszczek", Float) = .5
        _Plyn ("Prędkość", Float) = .45
        _Prad ("Prąd zapisany w siatce jeziora", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" "IgnoreProjector"="True" }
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
            #include "Assets/Mistrzowie/MM127Doba.cginc"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Barwa, _Pochlanianie; float _Typ, _Metnosc, _Fala, _Plyn, _Prad;
            CBUFFER_END
            struct We { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 k : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Wy { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float oko : TEXCOORD3; float kry : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Wy W(We v) { Wy o = (Wy)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.ws = TransformObjectToWorld(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; o.kry = v.k.a; o.cs = TransformWorldToHClip(o.ws); o.oko = o.cs.w; return o; }
            float2 Zm(float2 p) { return SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, p).xy * 2. - 1.; }
            float2 ZmL(float2 p, float b) { return SAMPLE_TEXTURE2D_BIAS(_BumpMap, sampler_BumpMap, p, b).xy * 2. - 1.; }
            // BARWA PRAWDZIWEJ WODY (właściciel 29.12.2026, 01:37: „nie pierdol, że ta woda dobrze wygląda”): rzeka w dżungli jest oliwkowozielona i lekko brązowa od liści, jezioro górskie szmaragdowe. Turkus był dziesięć razy za jasny.
            // Woda najszybciej gasi czerwień, potem błękit (rozpuszczone liście), najdłużej zostaje zieleń.
            float3 WBarwa() { return _Typ > .5 ? float3(.024, .043, .024) : float3(.013, .046, .038); }
            float3 WGasi() { return _Typ > .5 ? float3(.66, .27, .46) : float3(.62, .17, .22); }
            float WMet() { return _Typ > .5 ? .40 : .20; }
            float3 Niebo(float3 r) { r = normalize(float3(r.x, max(r.y, .02), r.z)); float3 c = MM127Niebo(float3(.35, .5, .75), r); return c; }
            // odbicie tego, co stoi nad wodą: promień idzie po obrazie i zatrzymuje się na drzewie albo skale
            float4 Lustro(float3 ws, float3 r, float szum)
            {
                // 28.12.2026: stały szum wybierał co drugi punkt, który trafi w drzewo, i z daleka jezioro było w kropki. Teraz kroki rosną z odległością, trafienie jest doszukiwane połowieniem, a szum zmienia się co klatkę.
                float od = distance(ws, _WorldSpaceCameraPos), s = .18 + od * .012, d = s * (.35 + szum * .65), dp = 0.; [loop] for (int i = 0; i < 40; i++)
                {
                    float3 p = ws + r * d; float4 c = TransformWorldToHClip(p); if (c.w < .05) return 0; float2 q = c.xy / c.w * .5 + .5;
                    #if UNITY_UV_STARTS_AT_TOP
                    q.y = 1. - q.y;
                    #endif
                    if (any(q < .002) || any(q > .998)) return 0; float z = LinearEyeDepth(SampleSceneDepth(q), _ZBufferParams), ro = c.w - z;
                    if (ro > 0. && ro < max(s * 2.6, 1.5 + od * .10))
                    {
                        float a = dp, b = d; [loop] for (int k = 0; k < 5; k++) { float m = (a + b) * .5; float4 e = TransformWorldToHClip(ws + r * m); float2 u = e.xy / e.w * .5 + .5;
                            #if UNITY_UV_STARTS_AT_TOP
                            u.y = 1. - u.y;
                            #endif
                            if (e.w > LinearEyeDepth(SampleSceneDepth(u), _ZBufferParams)) { b = m; q = u; } else a = m; }
                        float2 br = saturate(min(q, 1. - q) * 9.); return float4(SampleSceneColor(q), br.x * br.y * (1. - smoothstep(30., 39., (float)i)));
                    }
                    dp = d; d += s; s *= 1.13;
                }
                return 0;
            }
            float _BraxKamPodWoda;
            // MIEJSCA, W KTÓRE BIJE WODOSPAD (właściciel 28.12.2026, 21:23: „nie ma realizmu, że woda tam spłynęła na dół”): xz środek, y lustro, w pół szerokości; kierunek odpływu. Wzór: nagranie z 21:25.
            static const float4 Uderz[2] = { float4(1004.44, 28.72, -6316.02, 9.2), float4(856.33, 13.00, -6387.18, 10.6) }; static const float2 UderzK[2] = { float2(-.8644, -.5028), float2(-.8673, -.4978) };
            // x: jak mocno kotłuje się woda (1 w miejscu uderzenia, 0 daleko), y: piana, zw: pochylenie fal rozchodzących się od uderzenia
            float4 Kipiel(float3 ws, float t)
            {
                float4 o = 0.; [loop] for (int i = 0; i < 2; i++)
                {
                    float2 r = ws.xz - Uderz[i].xz; if (abs(ws.y - Uderz[i].y) > 4. || dot(r, r) > 4900.) continue; float2 bo = float2(-UderzK[i].y, UderzK[i].x); float2 naj = bo * clamp(dot(r, bo), -Uderz[i].w, Uderz[i].w), d = r - naj; float dd = max(length(d), .05); float2 ki = d / dd;
                    float szum = BraxSzum(ws.xz * .35 + t * .15), sila = 1. - smoothstep(1.5, 13. + szum * 7., dd);
                    // piana płynie od uderzenia na zewnątrz: dwie fazy, żeby się nie rozciągała
                    float f0 = frac(t * .35), f1 = frac(t * .35 + .5), v = 2.4 * exp(-dd * .05) / .35; float2 a0 = ws.xz - ki * f0 * v, a1 = ws.xz - ki * f1 * v + 7.3; float n0 = BraxSzum(a0 * .9) * .55 + BraxSzum(a0 * 2.6) * .30 + BraxSzum(a0 * 6.3) * .15, n1 = BraxSzum(a1 * .9) * .55 + BraxSzum(a1 * 2.6) * .30 + BraxSzum(a1 * 6.3) * .15, n = lerp(n0, n1, abs(1. - 2. * f0));
                    float prog = lerp(.12, .74, smoothstep(0., 17., dd)), smugi = smoothstep(prog, prog + .20, n) * (1. - smoothstep(13., 27., dd));
                    float fa = dd * 1.55 - t * 3.6 + szum * 3., fb = dd * .72 - t * 2.3 + szum * 5., am = exp(-dd * .055) * smoothstep(0., 3., dd); float2 w = ki * (cos(fa) * .55 + cos(fb) * .75) * am;
                    o = float4(max(o.x, sila), max(o.y, smugi), o.zw + w);
                }
                return o;
            }
            float4 P(Wy i, bool przod : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float2 scr = i.cs.xy / _ScaledScreenParams.xy; float3 V = GetWorldSpaceNormalizeViewDir(i.ws); float t = _Time.y, odl = distance(i.ws, _WorldSpaceCameraPos), zd = LinearEyeDepth(SampleSceneDepth(scr), _ZBufferParams), gr = max(zd - i.oko, 0.);
                Light sl = GetMainLight(TransformWorldToShadowCoord(i.ws)); float cien = sl.shadowAttenuation; float3 L = sl.direction, slo = sl.color, amb = SampleSH(float3(0, 1, 0)); float4 wy;
                if (_Typ > 1.5)
                {
                    // spadająca woda i kipiel z obliczeń kolegi: oś V to czas lotu, więc wszystkie warstwy idą z jedną prędkością i woda sama przyspiesza w dół; zanik na brzegach jest w kolorze wierzchołka
                    float2 u = i.uv; float a, k; float3 nw = normalize(i.n);
                    if (_Typ < 2.5) { float4 A = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u + float2(0, t * _Plyn)); float2 zn = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, u + float2(0, t * _Plyn)).xy * 2. - 1.; a = A.a * i.kry; k = dot(A.rgb, .3333) * (1. + zn.x * .35 * dot(cross(nw, float3(0, 1, 0)), L));
                        // woda spada porcjami: gęste białe kłęby, między nimi cieńsze pasma; wszystko jedzie tą samą osią czasu lotu
                        float2 up = u + float2(0, t * _Plyn); float po = BraxSzum(float2(up.x * 9., up.y * 4.2)) * .5 + BraxSzum(float2(up.x * 23. + 3.1, up.y * 11.)) * .3 + BraxSzum(float2(up.x * 57., up.y * 27.)) * .2; a = 1. - pow(saturate(1. - a), lerp(1.2, 3.4, smoothstep(.30, .68, po))); a = saturate(a * smoothstep(.02, .30, i.kry + po * .12)); k = saturate(k * 1.12 + .10) * lerp(.80, 1.20, smoothstep(.28, .72, po)); }
                    else { float2 r2 = float2(.0125, .009) * t; float A = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u + r2).a, B = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u.yx * 1.31 - r2 * 1.4 + .37).a, puls = BraxSzum(i.ws.xz * .7 + t * float2(.5, .8)); a = saturate(lerp(A, max(A, B), puls) * i.kry * 1.15); k = .92; }
                    a *= smoothstep(0., _Typ < 2.5 ? .45 : .06, gr) * (_Typ < 2.5 ? 1. : .92); float3 c = k * (slo * cien * (.45 + .4 * saturate(L.y)) * .40 + amb * 1.02); c = BlendDistanceFog(c, i.cs); return float4(c * GetPreExposureMultiplier(), a);
                }
                if (V.y < 0.) { if (_BraxKamPodWoda < .5) clip(-1.);      // z powietrza nie ma spodu wody: u góry wodospadu wisiała turkusowa płyta
                    float2 zz = Zm(i.ws.xz * .09 + t * .03) * .02; float3 sc = SampleSceneColor(scr + zz) / max(GetPreExposureMultiplier(), 1e-4); return float4(lerp(sc, WBarwa() * (slo * .25 + amb), .45) * GetPreExposureMultiplier(), 1.); }      // spod wody
                float2 p = i.ws.xz, pl = _Typ > .5 ? normalize(float2(ddy(i.uv.y) * ddx(p.x) - ddx(i.uv.y) * ddy(p.x), 1e-4)) * 0. : 0.; float bl = saturate(1. - odl / 140.);
                float2 z; float bi = smoothstep(18., 120., odl) * 2.2; if (_Typ > .5)
                {
                    // nurt: fale jadą z prądem i są wzdłuż niego wyciągnięte, środek rzeki płynie szybciej niż brzeg; drobne zmarszczki tylko z bliska
                    float2 u = i.uv; float v0 = t * _Plyn * lerp(.45, 1., smoothstep(.1, 1.4, gr)); float2 s1 = ZmL(u * float2(1.1, .42) + float2(.0, v0 * .30), bi), s2 = ZmL(u * float2(2.4, .95) + float2(.31, v0 * .52), bi), s3 = ZmL(p * .34 + float2(.7, .4) * t * .06, bi); z = s1 * .75 + s2 * .42 * bl + s3 * .16 * bl * bl;
                }
                else z = Zm(p * .055 + t * float2(.012, .009)) * .5 + Zm(p.yx * .13 - t * float2(.016, .021)) * .4 * (.25 + .75 * bl) + Zm(p * .41 + t * float2(.035, -.028)) * .28 * bl;
                float pre = 0., pdop = 0.; [branch] if (_Prad > .5 && _Typ < .5 && dot(i.uv, i.uv) > 1e-3)      // przed progiem wodospadu jezioro rusza i przyspiesza (prąd w j./s zapisany w siatce: BraxWyspaPrzejscia.Progi)
                { pre = length(i.uv); float f0 = frac(t * .4), f1 = frac(t * .4 + .5); float2 a0 = p - i.uv * f0 / .4, a1 = p - i.uv * f1 / .4 + 3.7; z = lerp(z, lerp(Zm(a0 * .15) * .7 + Zm(a0 * .43) * .5, Zm(a1 * .15) * .7 + Zm(a1 * .43) * .5, abs(1. - 2. * f0)) * 1.5, saturate(pre * .7));
                    // woda dopływa do krawędzi: piana zbiera się w smugi wzdłuż prądu, gęstnieje i tuż przed przelewem prawie się zamyka (właściciel 28.12.2026, 22:22)
                    [branch] if (pre > .22) { float2 kd = i.uv / pre; float n0 = 0., n1 = 0.; [unroll] for (int k = 0; k < 4; k++) { float2 u0 = a0 - kd * (k * .55), u1 = a1 - kd * (k * .55); n0 += BraxSzum(u0 * 1.15) * .16 + BraxSzum(u0 * 3.4) * .09; n1 += BraxSzum(u1 * 1.15) * .16 + BraxSzum(u1 * 3.4) * .09; } float n = lerp(n0, n1, abs(1. - 2. * f0)), pr1 = smoothstep(.22, 2.6, pre), dro = BraxSzum(p * 9. - i.uv * t * .8) * .5 + BraxSzum(p * 21. - i.uv * t) * .5; pdop = smoothstep(.74 - .30 * pr1, .90 - .24 * pr1, n + (dro - .5) * .22) * lerp(.40, .84, pr1) * lerp(.55, 1., dro); pdop = max(pdop, smoothstep(2.2, 3.4, pre) * smoothstep(.30, .62, n + (dro - .5) * .35) * .85); } }
                float wi = _Fala * lerp(.55, 1.9, saturate(_BraxPogoda.z)); float4 ki = _Typ < .5 ? Kipiel(i.ws, t) : 0.; z += ki.zw * 1.6 + (Zm(p * .33 + t * .11) + Zm(p * .83 - t * .17)) * ki.x * 1.5;
                #ifndef BRAX_BEZ_KREGOW
                if (_BraxPogoda.y > .02 && odl < 26.) z += (BraxKregi(p * 5., t * 2.3) + BraxKregi(p * 9. + 3.7, t * 2.9)) * .8 * saturate(1. - odl / 26.);
                #endif
                wi *= lerp(.85, .30, smoothstep(14., 150., odl)) * lerp(.55, 1., saturate(abs(V.y) * 6.)); float3 N = normalize(float3(z.x * wi * .22, 1., z.y * wi * .22));
                float gl = gr * saturate(abs(V.y) * odl / max(i.oko, .1)); float2 q = scr + N.xz * float2(.055, .035) * saturate(gr * .5) * saturate(6. / max(odl, 1.)) * 2.; float zq = LinearEyeDepth(SampleSceneDepth(q), _ZBufferParams); if (zq < i.oko) { q = scr; zq = zd; } float dr = max(zq - i.oko, 0.);
                float3 T = exp(-WGasi() * dr), dno = SampleSceneColor(q) / max(GetPreExposureMultiplier(), 1e-4); float mu = 1. - exp(-(WMet() + ki.x * 1.1) * dr); float3 roz = WBarwa() * (slo * saturate(L.y) * lerp(.35, 1., cien) * .32 + amb);
                roz = lerp(roz, (slo * saturate(L.y) * lerp(.35, 1., cien) * .32 + amb) * float3(.42, .72, .70), ki.x * .75); float3 c = lerp(dno * T, roz, mu); float F = .02 + .98 * pow(1. - saturate(dot(N, V)), 5.); float3 r = reflect(-V, N); r.y = abs(r.y); float3 ni = Niebo(r); float4 lu = Lustro(i.ws, r, InterleavedGradientNoise(i.cs.xy, (int)(frac(_Time.y * .9375) * 64.))); ni = lerp(ni, lu.rgb / max(GetPreExposureMultiplier(), 1e-4), lu.a); c = lerp(c, ni, F * .92);
                float3 H = normalize(L + V); float ost = lerp(420., 90., smoothstep(10., 90., odl)); float bs = pow(saturate(dot(N, H)), ost) * lerp(3.2, .55, smoothstep(10., 90., odl)) + pow(saturate(dot(N, H)), 40.) * .06; c += slo * bs * cien * .32;
                float br = smoothstep(.30, .02, gl), sz = BraxSzum(p * 2.3 + t * .25) * .6 + BraxSzum(p * 6.1 - t * .4) * .4; float pi = br * smoothstep(.42, .68, sz) * .55; if (pre > .8) pi = max(pi, smoothstep(.45, .95, length(z) * .5 + sz * .5) * smoothstep(.9, 2.8, pre) * .6); pi = max(pi, pdop * .9); if (_Typ > .5) pi = max(pi, smoothstep(.70, .95, length(z) * .7 + sz * .35) * .30 * smoothstep(.75, .15, gl));      // biała woda tylko na płyciźnie i przy kamieniach, a nie na całej rzece c = lerp(c, (slo * .28 * lerp(.4, 1., cien) + amb) * .9, pi);
                c = lerp(c, (slo * .32 * lerp(.4, 1., cien) + amb) * lerp(.86, 1.02, BraxSzum(p * 7. + t * .6)), saturate(ki.y * .92));      // piana bijąca od wodospadu
                wy = float4(BlendDistanceFog(c, i.cs) * GetPreExposureMultiplier(), smoothstep(0., .22, gl)); return wy;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
