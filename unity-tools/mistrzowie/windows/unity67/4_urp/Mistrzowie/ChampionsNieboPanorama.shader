// BRAXHORN MIASTO MISTRZÓW — niebo regionu z panoramą gór (właściciel 7.12: „I tak samo panoramę. Panoramę tak też do
// nas zabrać, bo tamtą usunąć pizdu i tą zabrać, bo tu u nas się nie nadaje panorama do niczego.”).
// NIEBO zostaje to, które właściciel wybrał 17.11 (HDR 360 „sunflowers”): liczone dokładnie jak w Unity Skybox/Panoramic
// (to samo mapowanie, obrót, _Tint × unity_ColorSpaceDouble, ekspozycja) — te same liczby dają ten sam obraz.
// PANORAMA: góry z prawdziwego zdjęcia 360° Poly Haven „Alps Field” — to samo zdjęcie co wokół Osiedla
// (unity-tools/mistrzowie/panorama_miasta.py: wycinek lądu, bez morza). Tekstura _Gory: RGB = krajobraz, A = ziemia (1) /
// niebo (0), u = azymut świata od _GoryZakres.x na szerokości _GoryZakres.y stopni, v = elewacja _GoryZakres.z…w.
// Góry stoją na walcu o promieniu _GoryPromien wokół środka miasta (jak na Osiedlu): przy chodzeniu i lataniu po mieście
// przesuwają się tak, jak krajobraz kilkanaście kilometrów dalej, a nie „jadą” razem z kamerą.
// Powietrze: przy horyzoncie góry bledną do koloru mgły sceny (_MglaKolor = RenderSettings.fogColor, w którym ginie
// daleki ląd i morze), wyżej zostaje lekka mgiełka odległości. Poniżej horyzontu (za końcem dalekiego lądu i morza) kolor
// mgły zamiast dolnej połowy zdjęcia nieba.
// Nic tu nie świeci i nic nie jest przezroczyste: to tło (kolejka Background), jeden przebieg.
//
// SŁOŃCE I CHMURY (właściciel 7.12 21:50: "A my tam słońce w ogóle mamy? Gdzieś za chmurami jest?", "A może zrobić, że
// chmury się zmieniają ... co dzień, czy tam co jakiś czas? ... bo się przesuwają?"):
// - słońce zdjęcia nieba stało nie tam, skąd w grze pada światło (zdjęcie: wschód-południowy wschód, cienie: z południowego
//   zachodu). Teraz tarcza słońca z poświatą jest rysowana w kierunku światła dziennego sceny (_WorldSpaceLightPos0) -
//   dokładnie tam, skąd padają cienie; chmura, która na nie wejdzie, przygasza tarczę (słońce za chmurą);
// - chmury płyną: obraz nieba obraca się powoli wokół pionu (_Chmury stopni na sekundę), zaczynając od _ChmuryFaza, którą
//   gra ustawia z prawdziwego czasu (BraxChampionsNiebo) - przy każdym wejściu do gry chmury są gdzie indziej;
// - słońce zdjęcia i jego jasna poświata nie wędrują z chmurami po niebie: w promieniu ok. 30 st. od niego (przejście do
//   50 st.) jest niebo z przeciwnej strony tego samego zdjęcia.
// Góry, mgła i horyzont stoją (liczone z kierunku świata).
Shader "Braxhorn/ChampionsNieboPanorama"
{
    Properties
    {
        _Tint ("Tint Color", Color) = (.5, .5, .5, .5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        [NoScaleOffset] _MainTex ("Niebo: panorama HDR (równoodległościowa)", 2D) = "grey" {}
        _Chmury ("Chmury: ruch (stopnie na sekundę)", Range(0, 2)) = 0
        _ChmuryFaza ("Chmury: obrót na starcie (stopnie; z prawdziwego czasu)", Float) = 0
        _SloJest ("Słońce rysowane w kierunku światła sceny", Float) = 0
        _SlonceZdjecia ("Słońce zdjęcia: kierunek w zdjęciu (xyz), cos kąta zamiany (w)", Vector) = (0, 1, 0, 2)
        _SloRozmiar ("Słońce: promień (stopnie)", Range(0, 5)) = 1.1
        _SloKolor ("Słońce: kolor", Color) = (1, .97, .88, 1)
        _SloPoswiata ("Słońce: poświata", Range(0, 2)) = .55
        _SloZaChmura ("Słońce: ile gasi je chmura", Range(0, 1)) = .85
        [NoScaleOffset] _Gory ("Góry (RGBA, A = ziemia)", 2D) = "black" {}
        _GoryJest ("Góry włączone", Float) = 0
        _GorySrodek ("Środek walca panoramy (xyz, y = poziom horyzontu)", Vector) = (0, 0, 0, 0)
        _GoryPromien ("Promień walca (m)", Float) = 12000
        _GoryZakres ("Azymut od, szerokość, elewacja dół, góra (st.)", Vector) = (250, 222, -0.5, 24.5)
        _GoryJasnosc ("Jasność krajobrazu", Float) = 1
        _GoryNasycenie ("Nasycenie krajobrazu", Float) = 1
        _MglaKolor ("Kolor mgły (RenderSettings.fogColor)", Color) = (.653, .682, .650, 1)
        _MglaHoryzont ("Mgła gór przy horyzoncie", Range(0, 1)) = .8
        _MglaZasieg ("Do jakiej elewacji mgła horyzontu gaśnie (st.)", Float) = 7
        _MglaDal ("Mgiełka odległości na całych górach", Range(0, 1)) = .2
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #define BRAX_BEZ_CHMUR 1
            #include "MM127Doba.cginc"
            sampler2D _MainTex, _Gory;
            half4 _MainTex_HDR, _Tint, _MglaKolor, _SloKolor;
            half _Exposure, _GoryJasnosc, _GoryNasycenie, _MglaHoryzont, _MglaDal, _SloPoswiata, _SloZaChmura;
            float _Rotation, _GoryJest, _GoryPromien, _MglaZasieg, _Chmury, _ChmuryFaza, _SloJest, _SloRozmiar;
            float4 _GorySrodek, _GoryZakres, _SlonceZdjecia;
            struct appdata_t { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; float3 texcoord : TEXCOORD0; float3 kierunek : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            float3 RotateAroundYInDegrees (float3 vertex, float degrees)
            {
                float alpha = degrees * UNITY_PI / 180.0;
                float sina, cosa; sincos(alpha, sina, cosa);
                float2x2 m = float2x2(cosa, -sina, sina, cosa);
                return float3(mul(m, vertex.xz), vertex.y).xzy;
            }
            inline float2 ToRadialCoords (float3 coords)
            {
                float3 n = normalize(coords);
                float latitude = acos(n.y);
                float longitude = atan2(n.z, n.x);
                float2 sphereCoords = float2(longitude, latitude) * float2(0.5 / UNITY_PI, 1.0 / UNITY_PI);
                return float2(0.5, 1.0) - sphereCoords;
            }
            v2f vert (appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 rotated = RotateAroundYInDegrees(v.vertex.xyz, _Rotation);
                o.vertex = UnityObjectToClipPos(rotated);
                // kierunek w zdjęciu nieba: jak Skybox/Panoramic (wierzchołek), obrócony o drogę chmur
                o.texcoord = RotateAroundYInDegrees(v.vertex.xyz, -(_ChmuryFaza + fmod(_Time.y * _Chmury, 360.0)));
                if (_MM127Slonce.w > .5)
                    o.texcoord = RotateAroundYInDegrees(v.vertex.xyz, -_MM127Faza);
                o.kierunek = rotated;                    // kierunek w świecie: obraz nieba obrócony o _Rotation
                return o;
            }
            // niebo w kierunku zdjęcia: liczby jak Skybox/Panoramic (360°, układ szerokość–długość); mip 0 wprost (niebo jest
            // na ekranie zawsze powiększone), więc szew długości geograficznej nie wybiera złego mipa
            inline half3 Niebo (float3 dir)
            {
                half4 tex = tex2Dlod(_MainTex, float4(ToRadialCoords(dir), 0, 0));
                half3 c = DecodeHDR(tex, _MainTex_HDR);
                c = c * _Tint.rgb * unity_ColorSpaceDouble.rgb;
                return c * _Exposure;
            }
            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.texcoord);
                half3 c = Niebo(d);
                if (_SloJest > .5)
                {
                    // słońce zdjęcia i jego poświata nie wędrują z chmurami: tam niebo z przeciwnej strony zdjęcia
                    half zamiana = smoothstep(_SlonceZdjecia.w, _SlonceZdjecia.w + .22, dot(d, _SlonceZdjecia.xyz));
                    c = lerp(c, Niebo(float3(-d.x, d.y, -d.z)), zamiana);
                    // słońce gry: tam, skąd pada światło dzienne; chmura (biel i szarość: małe nasycenie) przygasza tarczę
                    float cs = dot(normalize(i.kierunek), normalize(_WorldSpaceLightPos0.xyz));
                    float3 ray = normalize(i.kierunek);
                    if (_MM127Slonce.w > .5) cs = dot(ray, _BraxZorza.w > .5 ? _BraxZorza.xyz : _MM127Slonce.xyz);
                    half mx = max(c.r, max(c.g, c.b)), mn = min(c.r, min(c.g, c.b));
                    half chmura = (1 - smoothstep(.20, .40, (mx - mn) / max(mx, 1e-3))) * _SloZaChmura * (_BraxZorza.w > .5 ? 0 : 1);
                    float rr = radians(_SloRozmiar);
                    half tarcza = smoothstep(cos(rr * 1.35), cos(rr), cs) * (1 - chmura);
                    float blask = (pow(saturate(cs), 48.0) * .22 + pow(saturate(cs), 700.0) * .65) * _SloPoswiata * (1 - .5 * chmura);
                    // Ta sama tarcza chowa się od dołu za linią morza. Bez drugiego słońca w HDR.
                    half widok = smoothstep(0.0,.00022,ray.y);
                    half3 kolor = _SloKolor.rgb * lerp(half3(1,1,1),half3(1,.40,.13),_MM127Doba.z);
                    c = MM127Niebo(c,ray);
                    c = lerp(c, kolor * 1.5, tarcza * widok) + kolor * blask * widok * (1 - _MM127Doba.w);
                    if (_BraxZorza.w > .5)
                    {
                        half nn = _MM127Doba.w * saturate(1 - _BraxPogoda.x * 1.1);
                        if (_MM127Doba.w > .01) { c += BraxGwiazdy(ray) * nn * .55; float4 ks = BraxTarcza(ray); c = lerp(c, ks.rgb, ks.a * widok * saturate(_BraxKsiezyc.w * 1.5)); }
                        half4 ch = BraxChmury(ray, _MM127Doba.w, _BraxZorza.xyz, lerp(half3(1,1,1),half3(1,.55,.30),_MM127Doba.z), saturate(_MM127Doba.x * 1.2 + .1), _MM127Doba.y);
                        c = lerp(c, ch.rgb, ch.a);
                    }
                }
                if (_GoryJest > .5)
                {
                    float3 dir = normalize(i.kierunek);
                    float3 cam = _WorldSpaceCameraPos - _GorySrodek.xyz;
                    float a = dot(dir.xz, dir.xz);
                    if (a > 1e-6)
                    {
                        // punkt walca w kierunku patrzenia (kamera zawsze wewnątrz walca)
                        float b = dot(cam.xz, dir.xz);
                        float cc = dot(cam.xz, cam.xz) - _GoryPromien * _GoryPromien;
                        float t = (-b + sqrt(max(b * b - a * cc, 0.0))) / a;
                        float3 p = cam + dir * t;
                        float az = atan2(p.x, p.z) * (180.0 / UNITY_PI);                // od północy (+z) w stronę wschodu (+x)
                        float el = atan2(p.y, _GoryPromien) * (180.0 / UNITY_PI);
                        float u = frac((az - _GoryZakres.x) / 360.0) * (360.0 / _GoryZakres.y);
                        float v = (el - _GoryZakres.z) / (_GoryZakres.w - _GoryZakres.z);
                        half4 g = tex2Dlod(_Gory, float4(saturate(u), saturate(v), 0, 0));
                        g.a *= step(u, 1.0) * step(v, 1.0);                             // poza wycinkiem lądu (morze) i nad górami: niebo
                        half y = dot(g.rgb, half3(.2126, .7152, .0722));
                        g.rgb = max(0, y + (g.rgb - y) * _GoryNasycenie) * _GoryJasnosc;
                        // powietrze: przy horyzoncie do koloru mgły sceny, wyżej lekka mgiełka odległości
                        half mgla = _MglaDal + (_MglaHoryzont - _MglaDal) * (1 - smoothstep(0.0, _MglaZasieg, el));
                        mgla = lerp(1, mgla, smoothstep(0.0, 0.8, el));
                        if (_MM127Slonce.w > .5) g.rgb *= _MM127Doba.y;
                        g.rgb = lerp(g.rgb, _MM127Slonce.w > .5 ? unity_FogColor.rgb : _MglaKolor.rgb, mgla);
                        // poniżej horyzontu zawsze „ziemia” w kolorze mgły (za końcem dalekiego lądu i morza)
                        g.a = max(g.a, 1 - smoothstep(-0.12, 0.0, el));
                        c = lerp(c, g.rgb, g.a);
                    }
                    else if (dir.y < 0) c = _MM127Slonce.w > .5 ? unity_FogColor.rgb : _MglaKolor.rgb;
                }
                if (_BraxZorza.w > .5) c += BraxTecza(normalize(i.kierunek), _BraxZorza.xyz) * .22 * _MM127Doba.y;      // stoi przed górami, jak prawdziwa
                return half4(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
