// R1. Kępy Grass Bermuda 01 na trzech kartach. Przejście do skanu gruntu.
Shader "Braxhorn/R1Kepy"
{
    Properties
    {
        _MainTex ("Atlas kęp (RGBA)", 2D) = "white" {}
        _Cutoff ("Próg alfy", Range(0,1)) = .45
        _TipTint ("Odcień kart (mnożnik liniowy)", Vector) = (1,1,1,1)
        _GroundTex ("Trawnik: albedo", 2D) = "white" {}
        _Mask ("Ziemia przy pniach", 2D) = "black" {}
        _MaskRect ("Maska: położenie i skala", Vector) = (0,0,1,1)
        _GroundTint ("Trawnik: odcień (liniowo)", Vector) = (1,1,1,1)
        _Tile ("Trawnik: metry na kafel", Float) = 2
        _MacroTile ("Trawnik: metry na plamę", Float) = 29
        _MacroMix ("Trawnik: siła plam", Float) = .45
        _MacroMean ("Trawnik: średnia jasność", Float) = .1387
        _Dry ("Trawnik: odcień suchszy (liniowo)", Vector) = (1.12,1.02,.78,1)
        _DryMix ("Trawnik: siła przebarwień", Float) = .35
        _DryMean ("Trawnik: średnia zieleń", Float) = .1631
        _DryThr ("Trawnik: próg suchszych plam", Float) = 1.45
        _DryGain ("Trawnik: narastanie plam", Float) = 2.5
        _Stripe ("Trawnik: pas koszenia (m)", Float) = 1.8
        _StripeMix ("Trawnik: siła pasów", Float) = .045
        _BaseAO ("Cień u nasady", Range(0,1)) = .55
        _Wind ("Wiatr (m)", Float) = .04
        _Near ("Murawa: pełna gęstość do (m)", Float) = 10
        _Mid ("Murawa: połowa gęstości do (m)", Float) = 18
        _Far ("Murawa: koniec kęp (m)", Float) = 22
        _NearL ("Łąka: pełna gęstość do (m)", Float) = 12
        _MidL ("Łąka: połowa gęstości do (m)", Float) = 25
        _FarL ("Łąka: koniec kęp (m)", Float) = 30
        _LakaH ("Granica wysokości łąka/murawa (m)", Float) = .15
        _C0 ("Karta 0 (u, v, w, h)", Vector) = (0,0,1,1)
        _C1 ("Karta 1", Vector) = (0,0,1,1)
        _C2 ("Karta 2", Vector) = (0,0,1,1)
        _C3 ("Karta 3", Vector) = (0,0,1,1)
        _C4 ("Karta 4", Vector) = (0,0,1,1)
        _C5 ("Karta 5", Vector) = (0,0,1,1)
        _Cells ("Liczba kart", Float) = 5
        _AtlasAspect ("Atlas: szerokość / wysokość", Float) = 2
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        LOD 200
        Cull Off
        CGPROGRAM
        // addshadow: głębia kamery (cienie ekranowe) z tym samym kształtem kęp co w obrazie
        #pragma surface surf Standard vertex:vert alphatest:_Cutoff noforwardadd nolightmap nodynlightmap nometa addshadow
        #pragma multi_compile_instancing
        #pragma instancing_options assumeuniformscaling
        #pragma target 3.5
        sampler2D _MainTex, _GroundTex, _Mask;
        float4 _MaskRect, _GroundTex_TexelSize;
        float4 _TipTint, _GroundTint, _C0, _C1, _C2, _C3, _C4, _C5, _Dry;
        float4 _R1Srodek, _R1Strefa;
        float _Tile, _MacroTile, _MacroMix, _MacroMean, _BaseAO, _Wind, _Near, _Mid, _Far, _NearL, _MidL, _FarL, _LakaH, _Cells, _AtlasAspect;
        float _DryMix, _DryMean, _DryThr, _DryGain, _Stripe, _StripeMix;
        struct Input { float2 cardUV; float3 ground; float h; float dal; };   // bez przedrostka „uv” (surface shader traktuje uvX jako UV tekstury X)

        float Hash(float2 p)
        {
            float3 a = frac(p.xyx * .1031);
            a += dot(a, a.yzx + 33.33);
            return frac((a.x + a.y) * a.z);
        }

        // Cztery próbki w wierzchołku. Stały cel 128 tekseli na kafel
        // niezależnie od początkowego poziomu mip tekstury na urządzeniu.
        float3 GroundAt(float2 w)
        {
            float L = max(0, log2(max(1, _GroundTex_TexelSize.z) / 128.0));
            float2 rr = float2(w.x * .825 - w.y * .565, w.x * .565 + w.y * .825);
            float3 c = tex2Dlod(_GroundTex, float4(rr / _Tile, 0, L)).rgb;
            float3 c2 = tex2Dlod(_GroundTex, float4(w / (_Tile * 2.7) + float2(.31, .77), 0, L)).rgb;
            c = lerp(c, (c + c2) * .5, .35);
            float lum = dot(tex2Dlod(_GroundTex, float4(w / _MacroTile + float2(.37, .11), 0, L)).rgb, float3(.3, .59, .11));
            c *= 1 + (min(lum / _MacroMean, 2.5) - 1) * _MacroMix;
            // te same suche plamy i pasy koszenia co R1Trawa (nasada kępy = kolor trawnika pod nią)
            float dry = saturate((tex2Dlod(_GroundTex, float4(w / (_MacroTile * 2.3) + float2(.71, .29), 0, L)).g / _DryMean - _DryThr) * _DryGain);
            c = lerp(c, c * _Dry.rgb, dry * _DryMix);
            c *= 1 + (step(.5, frac(w.x / (_Stripe * 2))) - .5) * 2 * _StripeMix;
            return c * _GroundTint.rgb;
        }

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 root = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
            float pick = Hash(root.xz), rank = Hash(root.zx + 17.31);
            float c = floor(pick * _Cells * .9999);
            float4 r = c < .5 ? _C0 : c < 1.5 ? _C1 : c < 2.5 ? _C2 : c < 3.5 ? _C3 : c < 4.5 ? _C4 : _C5;
            // szerokość karty = wysokość × proporcje komórki atlasu (siatka ma szerokość 1 i wysokość 1)
            float aspect = clamp(r.z / max(r.w, 1e-4) * _AtlasAspect, .7, 2);
            bool maska = _R1Strefa.w > .5;
            float3 origin = maska ? _R1Srodek.xyz : _WorldSpaceCameraPos.xyz;
            float d = distance(root, origin);
            float sc = max(length(mul((float3x3)unity_ObjectToWorld, float3(1,0,0))), 1e-3);
            float pelna = maska ? _R1Strefa.x : _Near;
            float koniec = maska ? _R1Strefa.y : _Far;
            float pas = min(3, koniec - pelna);
            float kres = lerp(koniec, pelna + pas, rank);
            float grow = smoothstep(0, max(pas, .01), kres - d);
            // BTM1 wyznacza teren trawnika. Dodatkowo usuń kępy pod pniami
            // tak samo we wszystkich trzech strefach i w przebiegu głębi.
            // Dla kęp zapisanych w scenie zrobił to już generator przez SoilAt.
            if (maska)
            {
                float2 mu = (root.xz - _MaskRect.xy) * _MaskRect.zw;
                float ziemia = tex2Dlod(_Mask, float4(mu, 0, 0)).r
                    * step(0, min(mu.x,mu.y)) * step(max(mu.x,mu.y), 1);
                grow *= 1 - smoothstep(.05, .8, ziemia);
            }
            float t = v.texcoord.y;
            v.vertex.xz *= aspect;
            v.vertex.y -= .125 * (1 - t);
            float faza = _Time.y * 1.6 + root.x * .21 + root.z * .17 + pick * 6.2832;
            v.vertex.xz += float2(sin(faza), sin(.83 * faza + 1.3)) * .026 / sc * t * t;
            // Powiększaj dalekie sylwetki dopiero gdy plany się rozrzedzą.
            float szczyt = maska ? 1 + .3 * min(_R1Strefa.z, 1) * smoothstep(8, 22, d)
                + .4 * saturate(_R1Strefa.z - 1) * smoothstep(23, 50, d) : 1;
            v.vertex.xyz *= grow * szczyt;
            v.normal = normalize(mul(float3(0, 1, 0), (float3x3)unity_ObjectToWorld));   // normalna świata = w górę (światło jak trawnik); M = s·R, więc Mᵀ·up ∝ R⁻¹·up — bez unity_WorldToObject (instancje z assumeuniformscaling)
            o.cardUV = r.xy + v.texcoord.xy * r.zw;
            #if !defined(UNITY_PASS_SHADOWCASTER)
            o.ground = GroundAt(root.xz);   // przebieg głębi/cieni potrzebuje tylko alfy karty
            #endif
            o.h = t; o.dal = smoothstep(22, 85, d);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.cardUV);
            float3 ground = IN.ground;
            float3 card = c.rgb * _TipTint.rgb;
            float k = smoothstep(0, .55, IN.h) * (1 - .85 * IN.dal);
            o.Albedo = lerp(ground, card, k) * lerp(_BaseAO, 1, max(IN.dal, smoothstep(0, .35, IN.h)));
            o.Metallic = 0; o.Smoothness = .08; o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack Off
}
