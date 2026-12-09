// BRAXHORN MIASTO R1 — okna osiedla bydgoskiego (23.11): „pokój za szybą” jak Braxhorn/UliceOkno, ale pokój liczony z UV2
// (siatka z generatora unity-tools/claude/osiedle_bdg: część całkowita UV2.x = numer pokoju, ułamek = położenie w pokoju,
// UV2.y = kondygnacja + położenie w pionie) — każde okno ma swój pokój, bez ściany działowej w szybie przy dowolnym rozstawie.
// Firanki na całej szybie w części okien (zdjęcia właściciela: większość okien w blokach ma białe firanki), zasłony boczne,
// żaluzje u góry. Na wierzchu odbicie nieba (gładka szyba, Fresnel). Ten sam algorytm co podgląd podglad_blok.html.
Shader "Braxhorn/BydgoszczOkno"
{
    Properties
    {
        _Rooms ("Atlas tylnych ścian (4 x 2)", 2D) = "white" {}
        _Variants ("Liczba wariantów mieszkań", Float) = 5
        _Meble ("Meble na tylnej ścianie (0 = klatka schodowa)", Range(0,1)) = 1
        _CellW ("Szerokość pokoju (m)", Float) = 2.6
        _CellH ("Wysokość kondygnacji (m)", Float) = 2.7
        _Depth ("Głębokość pokoju (m)", Float) = 3.6
        _RoomLight ("Jasność wnętrza", Range(0,1)) = .42
        _Tint ("Odcień szyby", Color) = (.86,.92,.95,1)
        _Gloss ("Gładkość szyby", Range(0,1)) = .95
        _Curtains ("Udział zasłon bocznych", Range(0,1)) = .55
        _Firanki ("Udział firanek na całej szybie", Range(0,1)) = .68
        _Odbicie ("Odbicie nieba i ulicy w szybie (Fresnel)", Range(0,2)) = 1
        _F0 ("Odbicie szyby na wprost (szyba zespolona z powłoką)", Range(0,1)) = .28
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _Rooms;
        float _Variants, _Meble, _CellW, _CellH, _Depth, _RoomLight, _Gloss, _Curtains, _Firanki, _Odbicie, _F0;
        fixed4 _Tint;
        struct Input { float2 uv2_Rooms; float3 worldPos; float3 worldNormal; };

        float Hash(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 N = normalize(IN.worldNormal);
            float3 T = normalize(cross(N, float3(0, 1, 0)));      // wzdłuż elewacji (jak styczna generatora)
            float3 V = normalize(IN.worldPos - _WorldSpaceCameraPos);
            float2 u = IN.uv2_Rooms;
            float2 c = floor(u);
            float3 p = float3(frac(u), 0);
            float3 rd = float3(dot(V, T) / _CellW, V.y / _CellH, max(dot(V, -N) / _Depth, 1e-3));
            float tx = rd.x > 0 ? (1 - p.x) / rd.x : -p.x / min(rd.x, -1e-5);
            float ty = rd.y > 0 ? (1 - p.y) / rd.y : -p.y / min(rd.y, -1e-5);
            float tz = 1 / rd.z;
            float t = min(min(tx, ty), tz);
            float3 h = saturate(p + rd * t);
            float id = Hash(float3(c, 7));
            float3 wallC = lerp(float3(.87, .84, .79), float3(.80, .84, .87), frac(id * 7.31));
            wallC = lerp(wallC, float3(.89, .83, .74), step(.72, frac(id * 13.7)));
            float lod = clamp(log2(distance(IN.worldPos, _WorldSpaceCameraPos) * .3), 0, 6);
            float3 col;
            if (t == tz)
            {
                float k = floor(id * _Variants * .9999);
                float2 tile = float2(fmod(k, 4), floor(k / 4));
                float2 uv = float2((tile.x + h.x) * .25, 1 - (tile.y + 1 - h.y) * .5);
                float4 a = tex2Dlod(_Rooms, float4(uv, 0, lod));
                col = lerp(wallC, a.rgb, a.a * _Meble) * .93;
            }
            else if (t == tx) col = wallC * .8;
            else if (rd.y < 0)
            {
                float row = floor(h.z * 3); float pk = h.x * 6 + row * .37;
                float3 wood = lerp(float3(.52, .38, .26), float3(.64, .49, .33), Hash(float3(floor(pk), row, c.x + c.y * 17)));
                col = wood * (frac(pk) < .04 ? .72 : 1);
            }
            else
            {
                col = float3(.93, .93, .92);
                col = lerp(col, float3(.74, .73, .71), step(length(float2(h.x - .5, (h.z - .5) * 1.2)), .07));
            }
            col *= lerp(1, .55, h.z);
            float cur = step(id, _Curtains) * lerp(.08, .22, frac(id * 3.7));
            float3 fabric = lerp(float3(.93, .91, .86), float3(.72, .68, .62), frac(id * 5.1)) * (.9 + .1 * sin(p.x * 140));
            col = lerp(col, fabric, saturate(step(p.x, cur) + step(1 - cur, p.x)));
            float fir = step(frac(id * 41.7), _Firanki); float fal = .86 + .14 * sin(p.x * _CellW * 38 + id * 9);
            col = lerp(col, float3(.84, .83, .81) * fal, fir * .5);      // 9.12: firanka półprzezroczysta (widać pokój za nią)
            float blind = step(frac(id * 17.3), .3) * .35; float slat = .85 + .15 * step(.5, frac(p.y * 40));
            col = lerp(col, float3(.86, .86, .83) * slat, step(1 - blind, p.y) * step(.001, blind));
            // 9.12 (właściciel 06:32: „te okna jeszcze… żeby odbijały światło tak jak on tam robi”): odbicie jak szkło banku
            // w Mieście Mistrzów — kierunek odbity: wysoko niebo (jasny horyzont → błękit w zenicie), przy poziomie pas
            // kamienic naprzeciwko, niżej ulica; Fresnel szyby zespolonej (F0 0,06), każda szyba minimalnie inna (stare okna
            // nie są w jednej płaszczyźnie); w nocy (słońce zgaszone) odbicie gaśnie, zostaje pokój
            float3 Rr = reflect(V, N); float hy = Rr.y;
            float3 niebo = lerp(float3(.80, .85, .91), float3(.34, .50, .78), saturate(hy * 1.4));
            float3 kam = float3(.44, .41, .37) * (.85 + .3 * frac(id * 31.7)), ul = float3(.22, .21, .20);
            float3 env = hy > .12 ? niebo : (hy > -.05 ? lerp(kam, niebo, saturate((hy + .05) / .17)) : lerp(ul, kam, saturate((hy + .4) / .35)));
            // 9.12, 12:35 (właściciel: „okna rób prawidłowe… te odbicia światła… ciemne okna są wszędzie”): przy F0 0,06
            // pokój (biała ściana × 0,24) przykrywał odbicie i szyby wychodziły ciemnoszare. Szyba zespolona = 4 powierzchnie,
            // często z powłoką niskoemisyjną: na wprost odbija ok. 25–30 %, a niebo jest wielokrotnie jaśniejsze od pokoju —
            // w dzień szyba pokazuje głównie odbicie (niebo z ulicy, kamienice naprzeciw), pokój prześwituje
            float fres = _F0 + (1 - _F0) * pow(1 - saturate(dot(-V, N)), 5);
            float dzien = saturate(dot(_LightColor0.rgb, float3(.2126, .7152, .0722)) / 1.2);
            float odb = saturate(fres * _Odbicie * lerp(.8, 1.2, frac(id * 23.1))) * dzien;
            o.Albedo = _Tint.rgb * .02;
            o.Emission = col * _RoomLight * _Tint.rgb * (1 - odb) + env * odb * 1.3;
            o.Smoothness = _Gloss; o.Metallic = 0; o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Standard"
}
