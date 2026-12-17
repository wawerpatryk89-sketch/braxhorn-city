// BRAXHORN R2 — trawa osiedla: fotoskan Grass004 rzutowany w metrach świata (XZ),
// dwie skale (detal + duże plamy koloru), łagodne przebarwienia (miejscami suchsza)
// i pasy od koszenia jak na zadbanym trawniku. Nic nie świeci.
Shader "Braxhorn/ChampionsGrass"
{
    Properties
    {
        _MainTex ("Kolor", 2D) = "white" {}
        _BumpMap ("Normalna (GL)", 2D) = "bump" {}
        _ARM ("AO / Roughness / Metal", 2D) = "white" {}
        _Blade ("Geometry blades only", Float) = 0
        _Cull ("Cull mode", Float) = 2
        _Color ("Odcień", Color) = (1,1,1,1)
        _Dry ("Odcień suchszy (mnożnik liniowy, bez konwersji sRGB)", Vector) = (1.12,1.02,.78,1)
        _Tile ("Metry na kafel", Float) = 2
        _MacroTile ("Metry na dużą plamę", Float) = 29
        _MacroMix ("Siła plam", Range(0,1)) = .45
        _DryMix ("Siła przebarwień", Range(0,1)) = .35
        _Stripe ("Szerokość pasa koszenia (m)", Float) = 1.8
        _StripeMix ("Siła pasów", Range(0,.5)) = .045
        _BumpScale ("Siła wypukłości", Range(0,2)) = 1.1
        _Gloss ("Gładkość (mnożnik)", Range(0,1)) = .14
        _MacroMean ("Średnia jasność tekstury (liniowa, .3/.59/.11)", Float) = .1387
        _DryMean ("Średnia zieleń tekstury (liniowa)", Float) = .1631
        _DryThr ("Próg suchszych plam (× średnia)", Float) = 1.45
        _DryGain ("Narastanie suchszych plam", Float) = 2.5
        _SoilTex ("Ziemia: albedo", 2D) = "gray" {}
        _SoilBump ("Ziemia: normalna", 2D) = "bump" {}
        _SoilARM ("Ziemia: AO / roughness / metal", 2D) = "white" {}
        _SoilTile ("Ziemia: metry na kafel", Float) = 1.3
        _SoilTint ("Ziemia: mnożnik (liniowo)", Vector) = (1,1,1,1)
        _Mask ("Maska ziemi (R)", 2D) = "black" {}
        _MaskRect ("Maska: x0, z0, 1/szer., 1/dł. (m)", Vector) = (0,0,1,1)
        _SoilMix ("Udział ziemi", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Standard vertex:vert fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _ARM, _SoilTex, _SoilBump, _SoilARM, _Mask;
        float4 _SoilTint, _MaskRect; float _SoilTile, _SoilMix;
        fixed4 _Color; float4 _Dry;
        float _Tile, _MacroTile, _MacroMix, _DryMix, _Stripe, _StripeMix, _BumpScale, _Gloss, _MacroMean, _DryMean, _DryThr, _DryGain;
        float _Blade;
        struct Input { float3 worldPos; };
        void vert(inout appdata_full v)
        {
            if (_Blade > .5)
            {
                float3 root = mul(unity_ObjectToWorld, float4(0,0,0,1)).xyz;
                float fade = saturate((22.0-distance(root.xz,_WorldSpaceCameraPos.xz))/10.0);
                v.vertex.y *= fade;
            }
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 w = IN.worldPos.xz;
            // detal obrócony o 0.6 rad, żeby kafel nie układał się w linie z ulicami
            float2 r = float2(w.x * .825 - w.y * .565, w.x * .565 + w.y * .825);
            float2 uv = r / _Tile;
            fixed4 c = tex2D(_MainTex, uv);
            fixed3 c2 = tex2D(_MainTex, w / (_Tile * 2.7) + float2(.31, .77)).rgb;
            c.rgb = lerp(c.rgb, (c.rgb + c2) * .5, .35);
            fixed3 macro = tex2D(_MainTex, w / _MacroTile + float2(.37, .11)).rgb;
            float lum = dot(macro, float3(.3, .59, .11));
            // plamy względem średniej tekstury (średnio ×1, bez przyciemniania całego trawnika)
            c.rgb *= 1 + (min(lum / _MacroMean, 2.5) - 1) * _MacroMix;
            // suchsze plamy tam, gdzie duża skala jest jaśniejsza od średniej (~20% powierzchni)
            float dry = saturate((tex2D(_MainTex, w / (_MacroTile * 2.3) + float2(.71, .29)).g / _DryMean - _DryThr) * _DryGain);
            c.rgb = lerp(c.rgb, c.rgb * _Dry.rgb, dry * _DryMix);
            float stripe = step(.5, frac(w.x / (_Stripe * 2)));
            c.rgb *= 1 + (stripe - .5) * 2 * _StripeMix;
            float3 grass = c.rgb * _Color.rgb;
            float3 nGrass = normalize(float3((tex2D(_BumpMap, uv).xy * 2 - 1) * _BumpScale, tex2D(_BumpMap, uv).z * 2 - 1));
            nGrass.xy = float2(.825*nGrass.x+.565*nGrass.y,-.565*nGrass.x+.825*nGrass.y);
            // ziemia: maska (przy ścieżkach, pod drzewami) + plamy z dużej skali, żeby granica nie była gładka
            // Wzgórze zaczyna się za północnym brzegiem maski. Nie powielaj ostatniego rzędu.
            float2 uvMaski = (w - _MaskRect.xy) * _MaskRect.zw;
            float m = tex2D(_Mask, uvMaski).r;
            m *= all(uvMaski >= 0.0) && all(uvMaski <= 1.0) ? 1.0 : 0.0;
            // plamy z dużej skali tylko tam, gdzie maska > 0 (pierścień pod drzewem) — na otwartym trawniku ziemi nie ma wcale
            float soil = saturate((m * 1.25 + (lum / _MacroMean - 1) * .25 * saturate(m * 4) - .08) * _SoilMix);
            float2 su = r / _SoilTile;
            float3 dirt = tex2D(_SoilTex, su).rgb * _SoilTint.rgb;
            o.Albedo = lerp(grass, dirt, soil);
            float3 nSoil = normalize(tex2D(_SoilBump, su).xyz * 2 - 1);
            nSoil.xy = float2(.825*nSoil.x+.565*nSoil.y,-.565*nSoil.x+.825*nSoil.y);
            o.Normal = normalize(lerp(nGrass, nSoil, soil));
            if (_Blade > .5) o.Normal = float3(0,0,1);
            o.Metallic = 0;
            // trawa jest matowa: mała gładkość, inaczej pod niebo (Fresnel) daleki trawnik bieleje
            o.Smoothness = lerp((1-tex2D(_ARM, uv).g) * _Gloss, .12, soil);
            o.Occlusion = lerp(tex2D(_ARM, uv).r, tex2D(_SoilARM, su).r, soil);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

