import re,sys
R='/tmp/nak/unity/Assets/'
def zam(f,pary):
    b=open(R+f,'rb').read(); bom=b.startswith(b'\xef\xbb\xbf'); t=b.decode('utf-8-sig'); cr='\r\n' in t; t=t.replace('\r\n','\n')
    for a,c,*i in pary:
        n=t.count(a); assert n==(i[0] if i else 1),(f,n,a[:90]); t=t.replace(a,c)
    if cr: t=t.replace('\n','\r\n')
    open(R+f,'wb').write((b'\xef\xbb\xbf' if bom else b'')+t.encode())
# ---- wspólna doba
zam('Mistrzowie/MM127Doba.cginc',[
 ('float _MM127Faza;\n','float _MM127Faza;\n#include "Assets/Windows/Niebo/BraxNoc.cginc"\n'),
 ('    return lerp(half3(1,1,1),half3(1,.40,.13),_MM127Doba.z);','    return lerp(lerp(half3(1,1,1),half3(1,.40,.13),_MM127Doba.z), half3(.50,.68,1), _BraxZorza.w > .5 ? _MM127Doba.w : 0);'),
 ('    half bok = saturate(dot(promien,_MM127Slonce.xyz));','    float3 slonce = _BraxZorza.w > .5 ? _BraxZorza.xyz : _MM127Slonce.xyz;\n    half bok = saturate(dot(promien,slonce));'),
 ('    return chmury * (1 - .52 * zorza) + half3(.80,.225,.053) * zorza;','''    if (_BraxZorza.w > .5)
    {
        // komputer: prawdziwa noc zamiast przyciemnionego zdjęcia dnia, płynące chmury, niebo burzowe
        chmury = piksel * lerp(half3(.40,.49,.74),half3(1,1,1),smoothstep(.44,1.0,_MM127Doba.y));
        chmury = lerp(chmury, half3(.42,.46,.52) * _MM127Doba.y, saturate(_BraxPogoda.x * 1.25 - .2) * .85) * (1 - .52 * zorza) + half3(.80,.225,.053) * zorza * (1 - .7 * _BraxPogoda.x);
        chmury = lerp(chmury, BraxNocneNiebo(promien), _MM127Doba.w);
        #ifndef BRAX_BEZ_CHMUR
        half4 ch = BraxChmury(promien, _MM127Doba.w, slonce, lerp(half3(1,1,1),half3(1,.55,.30),_MM127Doba.z), saturate(_MM127Doba.x * 1.2 + .1), _MM127Doba.y);
        chmury = lerp(chmury, ch.rgb, ch.a);
        #endif
        return chmury;
    }
    return chmury * (1 - .52 * zorza) + half3(.80,.225,.053) * zorza;'''),
])
# ---- niebo: gwiazdy, księżyc, słońce tylko prawdziwe
zam('Mistrzowie/ChampionsNieboPanorama.shader',[
 ('            #include "MM127Doba.cginc"','            #define BRAX_BEZ_CHMUR 1\n            #include "MM127Doba.cginc"'),
 ('if (_MM127Slonce.w > .5) cs = dot(ray, _MM127Slonce.xyz);','if (_MM127Slonce.w > .5) cs = dot(ray, _BraxZorza.w > .5 ? _BraxZorza.xyz : _MM127Slonce.xyz);'),
 ('                    half3 kolor = _SloKolor.rgb * MM127Barwa();','                    half3 kolor = _SloKolor.rgb * lerp(half3(1,1,1),half3(1,.40,.13),_MM127Doba.z);'),
 ('                    c = lerp(c, kolor * 1.5, tarcza * widok) + kolor * blask * widok * (1 - _MM127Doba.w);','''                    c = lerp(c, kolor * 1.5, tarcza * widok) + kolor * blask * widok * (1 - _MM127Doba.w);
                    if (_BraxZorza.w > .5)
                    {
                        half nn = _MM127Doba.w * saturate(1 - _BraxPogoda.x * 1.1);
                        if (_MM127Doba.w > .01) { c += BraxGwiazdy(ray) * nn * .55; float4 ks = BraxTarcza(ray); c = lerp(c, ks.rgb, ks.a * widok * saturate(_BraxKsiezyc.w * 1.5)); }
                        half4 ch = BraxChmury(ray, _MM127Doba.w, _BraxZorza.xyz, lerp(half3(1,1,1),half3(1,.55,.30),_MM127Doba.z), saturate(_MM127Doba.x * 1.2 + .1), _MM127Doba.y);
                        c = lerp(c, ch.rgb, ch.a);
                    }'''),
])
# ---- miasto
for f in ('Mistrzowie/BraxChampionsPBR.shader','CityRebuild/Shaders/CityStaticPBR.shader'):
    pbr='Champions' in f
    lamp='colour += (diffL+specL) * WorkingColour(unity_LightColor[li].rgb) * (UNITY_PI*att*nlL) * textureAO;\n                }\n                #endif'
    p=[(lamp,lamp+'\n                // latarnie całego miasta i reflektory aut (komputer): z każdej odległości, bez zapalania się przed graczem\n                colour += BraxLampyMiasta(i.worldPos, n, view, albedo*(1-metallic), f0, roughness) * textureAO;'),
       ('                half3 environment = lerp(ground,sky,reflected.y*.5+.5);','''                half3 environment = lerp(ground,sky,reflected.y*.5+.5);
                half odbicieMoc = _ReflectionStrength;
                if (_BraxZorza.w > .5)
                {
                    // metal bez odbicia nieba był czarny (felgi, listwy); mokra nawierzchnia odbija niebo
                    half3 niebo2 = lerp(lerp(half3(.62,.72,.86), half3(.26,.42,.72), saturate(reflected.y*1.6)) * _MM127Doba.y, BraxNocneNiebo(reflected) * 1.6, _MM127Doba.w);
                    niebo2 = lerp(niebo2, half3(.40,.43,.47) * _MM127Doba.y, _BraxPogoda.x * .8);
                    niebo2 = lerp(ground * .55, niebo2, smoothstep(-.12, .10, reflected.y));
                    half mokreOdb = _BraxPogoda.w * smoothstep(.5,.9,n.y) * saturate(1 - roughness * 1.6);
                    half metalOdb = metallic * saturate(i.baked.y * 1.3);
                    environment = lerp(environment, niebo2, saturate(max(metalOdb, mokreOdb)));
                    odbicieMoc = lerp(odbicieMoc, 1, saturate(max(metallic, mokreOdb)));
                }'''),
       ('colour += environment*viewFresnel*(1-.65*roughness)*_ReflectionStrength*ambientAO;','colour += environment*viewFresnel*(1-.65*roughness)*odbicieMoc*ambientAO;')]
    if pbr:
        p+=[('                half sunRoughness = roughness;','                #ifndef _SKY_GLASS\n                BraxMokro(i.worldPos, i.baked.y, albedo, roughness, n);\n                #endif\n                half sunRoughness = roughness;'),
            ('                if (_MM127Slonce.w > .5) swiatlo *= _MM127Doba.xy;','                // wnętrza (mało nieba w zapisanym świetle) nie gasną w nocy razem z ulicą\n                if (_MM127Slonce.w > .5) swiatlo *= half2(_MM127Doba.x, lerp(_MM127Doba.y, max(_MM127Doba.y, .42), _MM127Doba.w * (1 - smoothstep(.25,.6,i.baked.y))));')]
    zam(f,p)
zam('Mistrzowie/BraxChampionsNiebo.cs',[
 ('Chmury = Shader.PropertyToID("_MM127Faza"), Foto','Chmury = Shader.PropertyToID("_MM127Faza"), Zorza = Shader.PropertyToID("_BraxZorza"), Ksiezyc = Shader.PropertyToID("_BraxKsiezyc"), Foto'),
 ('    float moc, cien, promien, dryf, zapisZa;','    float moc, cien, promien, dryf, zapisZa;'),
 ('        float otoczenie = Mathf.Lerp(.44f + .56f * Gladko(0f, 17f, stopnie), .095f, noc);','''        float zach = BraxPogodaMM.Zachmurzenie, front = Gladko(.35f, 1f, zach);
        blask *= 1f - .88f * front; zloty *= 1f - .6f * front;
        float otoczenie = Mathf.Lerp((.44f + .56f * Gladko(0f, 17f, stopnie)) * (1f - .42f * front), .17f, noc) + BraxPogodaMM.Blysk * .55f;
        // Komputer: w nocy to samo jedyne światło kierunkowe świeci od księżyca (cienie, ludzie, morze), a tarcza słońca ma własny kierunek.
        float u = Mathf.Clamp01((t - DlugoscDnia) / DlugoscNocy), kk = Mathf.Lerp(-8f, 188f, u) * Mathf.Deg2Rad;
        Vector3 wschod = new Vector3(Mathf.Sin(118f * Mathf.Deg2Rad), 0f, Mathf.Cos(118f * Mathf.Deg2Rad)), szczyt = (Vector3.Cross(Vector3.up, wschod) * -.62f + Vector3.up * .78f).normalized;
        Vector3 luna = (wschod * Mathf.Cos(kk) + szczyt * Mathf.Sin(kk)).normalized;
        float ksiezyc = noc * Gladko(0f, .16f, luna.y) * (1f - .8f * front);
        Vector3 tarcza = kierunek; bool nocne = !Dzien && noc > .5f; if (nocne) kierunek = luna;
        if (!Dzien) blask = nocne ? .115f * ksiezyc * Gladko(.5f, 1f, noc) : 0f;'''),
 ('        swiatlo.color = Color.Lerp(barwa, new Color(1f,.63f,.36f), zloty);','        swiatlo.color = nocne ? new Color(.66f,.80f,1f) : Color.Lerp(barwa, new Color(1f,.63f,.36f), zloty);'),
 ('        swiatlo.shadowStrength = cien * Gladko(0f, 5f, stopnie);','        swiatlo.shadowStrength = nocne ? cien * .85f : cien * Gladko(0f, 5f, stopnie) * (1f - .75f * front);'),
 ('new Color(.68f,.80f,1f), noc);\n','new Color(.62f,.77f,1f), noc);\n'),
 ('                                             new Color(.095f,.13f,.205f), noc);','''                                             new Color(.125f,.165f,.265f), noc);
        RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, noc > .5f ? new Color(.10f,.125f,.18f) : new Color(.50f,.54f,.59f) * Mathf.Sqrt(Mathf.Clamp01(otoczenie * 1.5f)), front * .85f);
        // powietrze pełne deszczu: mgła odległości liczona w obrazie, bo shader miasta sam mgły nie ma
        Color mg = RenderSettings.fogColor.linear; Shader.SetGlobalVector("_BraxMgla", new Vector4(mg.r, mg.g, mg.b, front * .00035f + BraxPogodaMM.Deszcz * BraxPogodaMM.Deszcz * .0030f));'''),
 ('BraxChampionsLatarnie.Ciemnosc = Dzien ? 0f : 1f;','BraxChampionsLatarnie.Ciemnosc = BraxNocMM.Moc > .15f ? 1f : 0f;'),
 ('        Shader.SetGlobalVector(Doba, new Vector4(blask,otoczenie,zloty,noc));','        Shader.SetGlobalVector(Doba, new Vector4(blask,otoczenie,zloty,noc));\n        Shader.SetGlobalVector(Zorza, new Vector4(tarcza.x,tarcza.y,tarcza.z,1f));\n        Shader.SetGlobalVector(Ksiezyc, new Vector4(luna.x,luna.y,luna.z,ksiezyc));'),
])
zam('Mistrzowie/BraxChampionsLatarnie.cs',[
 ('    void OnEnable() { Grupy++; stan = -1; nast = 0f; }\n    void OnDisable() { Grupy--;','    void OnEnable() { Grupy++; stan = -1; nast = 0f; BraxNocMM.Dodaj(this); }\n    void OnDisable() { BraxNocMM.Usun(this); Grupy--;'),
])
zam('Mistrzowie/BraxChampionsSkan.shader',[('                half3 direct = GammaToLinearSpace','                #ifdef BRAX_SIATKA\n                ambient += BraxLampyMiasta(mul(unity_ObjectToWorld, v.pos).xyz, normal, normal, 1, 0, 1);\n                #endif\n                half3 direct = GammaToLinearSpace')])
zam('Editor/Mistrzowie/BraxChampionsHorizon.shader',[('_MM127Doba.x * lerp(half3(1,1,1),half3(1,.40,.13),_MM127Doba.z);','_MM127Doba.x * lerp(lerp(half3(1,1,1),half3(1,.40,.13),_MM127Doba.z), half3(.50,.68,1), _MM127Doba.w);')])
# ---- stary shader miasta nie znał pory dnia: świecił w nocy jak w południe
zam('CityRebuild/Shaders/CityStaticPBR.shader',[
 ('            #include "UnityCG.cginc"\n','            #include "UnityCG.cginc"\n            #define BRAX_BEZ_CHMUR 1\n            #include "Assets/Mistrzowie/MM127Doba.cginc"\n'),
 ('                half3 light = normalize(_SunDirection.xyz);','                half3 light = _BraxZorza.w > .5 ? _MM127Slonce.xyz : normalize(_SunDirection.xyz);\n                half2 doba = _BraxZorza.w > .5 ? half2(_MM127Doba.x, lerp(_MM127Doba.y, max(_MM127Doba.y, .42), _MM127Doba.w * (1 - smoothstep(.25,.6,i.baked.y)))) : half2(1,1);'),
 ('WorkingColour(_SunColor.rgb)\n                             * (_SunIntensity * nl','WorkingColour(_SunColor.rgb) * (_BraxZorza.w > .5 ? MM127Barwa() : half3(1,1,1))\n                             * (_SunIntensity * doba.x * nl'),
 ('half3 sky = WorkingColour(_SkyColor.rgb), ground = WorkingColour(_GroundColor.rgb);','half3 sky = WorkingColour(_SkyColor.rgb) * doba.y, ground = WorkingColour(_GroundColor.rgb) * doba.y;'),
])
# ---- liście, trawa i kwiaty na wietrze
zam('Claude/Shaders/OsiedleLiscie.shader',[('_Wind * saturate(r);','_Wind * (1 + _BraxPogoda.z * 5) * saturate(r) + float3(_BraxWiatr.z, 0, _BraxWiatr.w) * (_BraxPogoda.z * _BraxPogoda.z * _Wind * 7 * saturate(r));'),
 ('        struct Input { float2 uv_MainTex; float inner; float hue; };','        float4 _BraxPogoda, _BraxWiatr;\n        struct Input { float2 uv_MainTex; float inner; float hue; };'),
 ('float sway = sin(t * 1.6','t *= 1 + .0 * _BraxPogoda.z; float sway = sin(t * 1.6')])
# ---- obraz: zakres barw jak w kinie (jasne nie wypalają się na biało), lekki kontrast, blask świateł nocą
zam('Windows/Obraz/Resources/ObrazPC/Obraz.shader',[
 ('sampler2D _MainTex, _CameraDepthTexture, _AO;','sampler2D _MainTex, _CameraDepthTexture, _AO, _Blask; float4 _Barwa, _BraxMgla;      // _Barwa: blask, kontrast, nasycenie, biel\n    '),
 ('                return half4(c, s.a);','''                if (_BraxMgla.w > 0) { float zz = min(glebia(i.uvG), 2500) * _BraxMgla.w; c = lerp(c, _BraxMgla.rgb, (1 - exp(-zz * zz)) * .93); }
                c += tex2D(_Blask, i.uvG).rgb * _Barwa.x;
                // do 0,55 bez zmian, wyżej miękkie ramię do bieli przy _Barwa.w (dotąd wszystko ponad 1 było płaską bielą)
                half m = max(c.r, max(c.g, c.b)); if (m > .55) { half x = (m - .55) / .45, W = (_Barwa.w - .55) / .45, y = x * (1 + x / (W * W)) / (1 + x); half3 k = c * ((.55 + .45 * min(y, 1)) / m); c = lerp(k, dot(k, half3(.2126,.7152,.0722)), saturate((m - 2.5) * .08)); }
                half3 g2 = LinearToGammaSpace(saturate(c)); g2 = lerp(g2, g2 * g2 * (3 - 2 * g2), _Barwa.y); half sz = dot(g2, half3(.2126,.7152,.0722)), zyw = max(g2.r, max(g2.g, g2.b)) - min(g2.r, min(g2.g, g2.b));
                g2 = lerp(sz.xxx, g2, 1 + _Barwa.z * (1 - zyw)); g2 += (szum(i.pos.xy) - .5) / 255; c = GammaToLinearSpace(saturate(g2));
                return half4(c, s.a);'''),
 ('    }\n    Fallback Off','''        Pass // 3: jasne miejsca do blasku (ćwierć rozdzielczości)
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            half4 frag(v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy; half3 s = 0; half w = 0;
                for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) { half3 c = min(tex2D(_MainTex, i.uv + (float2(x, y) * 2 - 1) * e).rgb, 12); half q = 1 / (1 + max(c.r, max(c.g, c.b))); s += c * q; w += q; }
                s /= w; half m = max(s.r, max(s.g, s.b)); return half4(s * max(0, m - _Param.x) / max(m, 1e-3), 1);
            }
            ENDCG
        }
        Pass // 4: rozmycie w dół i w górę
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            half4 frag(v2f i) : SV_Target
            {
                float2 e = _MainTex_TexelSize.xy * _Param.y; half3 c = tex2D(_MainTex, i.uv).rgb * 4;
                c += (tex2D(_MainTex, i.uv + float2(e.x, 0)).rgb + tex2D(_MainTex, i.uv - float2(e.x, 0)).rgb + tex2D(_MainTex, i.uv + float2(0, e.y)).rgb + tex2D(_MainTex, i.uv - float2(0, e.y)).rgb) * 2;
                c += tex2D(_MainTex, i.uv + e).rgb + tex2D(_MainTex, i.uv - e).rgb + tex2D(_MainTex, i.uv + float2(e.x, -e.y)).rgb + tex2D(_MainTex, i.uv + float2(-e.x, e.y)).rgb;
                return half4(c / 16 * _Param.z, 1);
            }
            ENDCG
        }
        Pass // 5: dodanie większego poziomu przy powrocie w górę
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            half4 frag(v2f i) : SV_Target { return half4(tex2D(_MainTex, i.uv).rgb * _Param.z, 1); }
            ENDCG
        }
    }
    Fallback Off'''),
])
zam('Windows/Obraz/BraxObrazPC.cs',[
 ('IdPar = Shader.PropertyToID("_Param");','IdPar = Shader.PropertyToID("_Param"), IdBlask = Shader.PropertyToID("_Blask"), IdBarwa = Shader.PropertyToID("_Barwa");\n    readonly RenderTexture[] poz = new RenderTexture[6]; bool hdrBylo;'),
 ('glebiaByla = kam.depthTextureMode;','hdrBylo = kam.allowHDR; kam.allowHDR = true; glebiaByla = kam.depthTextureMode;'),
 ('if (kam) kam.depthTextureMode = glebiaByla;','if (kam) { kam.depthTextureMode = glebiaByla; kam.allowHDR = hdrBylo; }'),
 ('        m.SetTexture(IdAO, a); Graphics.Blit(src, dst, m, 2);','''        // blask: sześć poziomów rozmycia; w dzień prawie niewidoczny, nocą miękka łuna lamp, neonów i reflektorów
        float noc = BraxNocMM.Moc; int bw = w / 2, bh = h / 2, n = 0; RenderTexture od = src;
        for (int i = 0; i < poz.Length && bh > 12; i++, n++) { poz[i] = RenderTexture.GetTemporary(bw, bh, 0, RenderTextureFormat.DefaultHDR); poz[i].filterMode = FilterMode.Bilinear; m.SetVector(IdPar, i == 0 ? new Vector4(Mathf.Lerp(1.15f, .85f, noc), 0f, 0f, 0f) : new Vector4(0f, 1f, 1f, 0f)); Graphics.Blit(od, poz[i], m, i == 0 ? 3 : 4); od = poz[i]; bw /= 2; bh /= 2; }
        for (int i = n - 1; i > 0; i--) { var r = RenderTexture.GetTemporary(poz[i].width, poz[i].height, 0, RenderTextureFormat.DefaultHDR); r.filterMode = FilterMode.Bilinear; m.SetVector(IdPar, new Vector4(0f, 1f, 1f, 0f)); Graphics.Blit(poz[i], r, m, 4); m.SetVector(IdPar, new Vector4(0f, 0f, .85f, 0f)); Graphics.Blit(r, poz[i - 1], m, 5); RenderTexture.ReleaseTemporary(r); }
        m.SetVector(IdPar, new Vector4(.85f, 0f, .72f, .16f)); m.SetVector(IdBarwa, new Vector4(Mathf.Lerp(.05f, .13f, noc), .16f, .12f, 5f)); if (n > 0) m.SetTexture(IdBlask, poz[0]);
        m.SetTexture(IdAO, a); Graphics.Blit(src, dst, m, 2);
        for (int i = 0; i < n; i++) RenderTexture.ReleaseTemporary(poz[i]);'''),
])
# ---- migotanie: dwie powierzchnie w tej samej płaszczyźnie dostają stałą kolejność (poziomy z tabeli materiałów), bez ruszania siatek
for f in ('Mistrzowie/BraxChampionsPBR.shader','CityRebuild/Shaders/CityStaticPBR.shader'):
    t=open(R+f,encoding='utf-8-sig').read().replace('\r\n','\n')
    a=t.index('                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;')
    zam(f,[('                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;','                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;\n                o.pos.z = BraxWarstwa(o.worldPos, o.pos, _BraxWarstwa);'),
           ('            float4 _MainTex_ST,','            float _BraxWarstwa;\n            float4 _MainTex_ST,') if t.count('            float4 _MainTex_ST,')==1 else ('            half4 _Color, _SunColor','            float _BraxWarstwa;\n            half4 _Color, _SunColor'),
           ('    Properties\n    {\n','    Properties\n    {\n        _BraxWarstwa("Kolejność w tej samej płaszczyźnie (komputer)", Float) = 0\n')])
# ---- BRAX W WALCE: zmierzone 25.12 w grze: biodra 0,27 m zamiast ok. 1,05 m, nogi 0,9 m pod podłogą. Montaż zapisał złą wysokość bioder (poza skinowania
# modelu jest inna niż pozycja w grze), a korekta stóp ma granicę 0,4 wysokości bioder. Teraz długość nóg liczy się z kości na stojącym Braxie.
zam('Windows/Zycie/BraxCialo.cs',[
 ('    void Przygotuj()\n    {\n','''    bool zmierzony;
    /// <summary>wysokość bioder i stóp z prawdziwych kości postaci stojącej na podłodze; zmienia dane tylko wtedy, gdy zapisane są wyraźnie złe</summary>
    public void ZmierzStojac()
    {
        if (zmierzony || kosc.Length <= PALCE_P) return; int[] n = { 10, 11, STOPA_L, 18, 19, STOPA_P }; foreach (int i in n) if (!kosc[i]) return; zmierzony = true; float s = Mathf.Max(.0001f, Skala), y0 = transform.position.y;
        float noga = Mathf.Max(Vector3.Distance(kosc[10].position, kosc[11].position) + Vector3.Distance(kosc[11].position, kosc[STOPA_L].position), Vector3.Distance(kosc[18].position, kosc[19].position) + Vector3.Distance(kosc[19].position, kosc[STOPA_P].position)) / s;
        float miednica = Mathf.Clamp((kosc[HIPS].position.y - (kosc[10].position.y + kosc[18].position.y) * .5f) / s, 0f, noga * .2f), st = Mathf.Clamp((Mathf.Min(kosc[STOPA_L].position.y, kosc[STOPA_P].position.y) - y0) / s, noga * .03f, noga * .2f), pal = kosc[PALCE_L] && kosc[PALCE_P] ? Mathf.Clamp((Mathf.Min(kosc[PALCE_L].position.y, kosc[PALCE_P].position.y) - y0) / s, 0f, noga * .1f) : palceY;
        float h = noga + miednica + st; if (Mathf.Abs(h - biodraY) < h * .10f) return;
        Debug.Log("BRAX_WALKA wymiary " + model + ": biodra " + biodraY.ToString("F2") + " → " + h.ToString("F2") + ", stopa " + stopaY.ToString("F2") + " → " + st.ToString("F2")); biodraY = h; biodra0 = new Vector3(0f, h, 0f); stopaY = st; palceY = pal; gotowe = true;
    }
    void Przygotuj()
    {
'''),
])
zam('Windows/Zycie/BraxWalkaMM.cs',[('if (cialoGracza) { cialoGracza.enabled = true;','if (cialoGracza) { cialoGracza.ZmierzStojac(); cialoGracza.enabled = true;')])
# ---- ośmiu mieszkańców miało teksturę głowy na ciele, a ciała na głowie (trzy modele z odwróconą kolejnością materiałów)
zam('Editor/Windows/BraxWindowsZycie.cs',[('ma[i] = mn == "opacity" ?','if (OdwrotneMat.Contains(id)) mn = mn == "body" ? "head" : mn == "head" ? "body" : mn; ma[i] = mn == "opacity" ?'),
 ('    static readonly Dictionary<string, string[]> matMs =','    internal static readonly HashSet<string> OdwrotneMat = new HashSet<string> { "ms_male_adult_10", "ms_male_adult_14", "ms_sports_male_01" };\n    static readonly Dictionary<string, string[]> matMs =')])
zam('Editor/Windows/BraxWindowsBuild.cs',[('    static void Pad()\n','    public static void Pad()\n')])
# ---- zwykłe morze ustępuje w pasie plaży falom liczonym na karcie
zam('Mistrzowie/ChampionsMorze.shader',[('            struct appdata { float4 vertex : POSITION; };','            float4 _BraxFaleRect;\n            struct appdata { float4 vertex : POSITION; };'),
 ('                float2 w = i.world.xz;\n','                float2 w = i.world.xz;\n                if (_BraxFaleRect.z > 0) { float2 fp = float2(w.x - _BraxFaleRect.x, _BraxFaleRect.y - w.y) * _BraxFaleRect.zw; if (all(fp > .0004) && all(fp < .9996)) discard; }\n')])
# ---- rośliny gną się na wietrze
W='        #include "Assets/Windows/Niebo/BraxWiatr.cginc"\n'
zam('Braxhorn/Flora32/FloraLeaves.shader',[('        #pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow\n','        #pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow vertex:gnij\n'+W),('        void surf(Input v,','        void gnij(inout appdata_full v) { BraxGnij(v.vertex); }\n        void surf(Input v,')])
t=open(R+'Mistrzowie/ChampionsDrzewo.shader',encoding='utf-8-sig').read()
import re
s=re.search(r'\n( *)void surf',t); zam('Mistrzowie/ChampionsDrzewo.shader',[('        #pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow\n','        #pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow vertex:gnij\n'+W),(s.group(0).replace('\r',''),'\n        void gnij(inout appdata_full v) { BraxGnij(v.vertex); }'+s.group(0).replace('\r',''))])
zam('Mistrzowie/ChampionsTrawaKarta.shader',[(' * _Wiatr * t;',' * _Wiatr * t * (1 + _BraxPogoda.z * 4) + _BraxWiatr.zw * (_BraxPogoda.z * _BraxPogoda.z * _Wiatr * 6 * t);'),('        void vert(inout appdata_full v, out Input o)','        float4 _BraxPogoda, _BraxWiatr;\n        void vert(inout appdata_full v, out Input o)')])
for f in ('OsiedleKepki','OsiedleKepyInst'):
    zam(f'Claude/Shaders/{f}.shader',[('            v.vertex.x += sway; v.vertex.z += sway * .6;','            sway *= 1 + _BraxPogoda.z * 4; v.vertex.x += sway; v.vertex.z += sway * .6;'),('        void vert (inout appdata_full v, out Input o)','        float4 _BraxPogoda;\n        void vert (inout appdata_full v, out Input o)')])
# ---- komputer z zapasem pamięci (RAM od 15 GB, karta od 11 GB): całe miasto wczytane na stałe na ekranie startowym, nic nie dorysowuje się przed graczem
zam('Windows/BraxPC.cs',[
 ('        inst = g.AddComponent<BraxPC>();','        BraxChampionsObszary.Wszystko = CaleMiasto;\n        inst = g.AddComponent<BraxPC>();'),
 ('    /// <summary>budżet pamięci na dzielnice (MB)','    /// <summary>zmierzone 25.12.2026: 74 dzielnice = 6,6 GB pamięci i 6,5 GB tekstur</summary>\n    public static bool CaleMiasto => SystemInfo.systemMemorySize >= 15000 && SystemInfo.graphicsMemorySize >= 11000;\n    /// <summary>budżet pamięci na dzielnice (MB)'),
 ('Mathf.Clamp((int)(SystemInfo.graphicsMemorySize * .55f), 1024, 6144)','Mathf.Clamp((int)(SystemInfo.graphicsMemorySize * (CaleMiasto ? .70f : .55f)), 1024, 11264)'),
])
# ---- wyjście z każdej wody: gdy build nie postawił brzegu, krawędź znajduje BraxWyjscieZWody; skok też podciąga
zam('BraxGymPlayer.cs',[('    public void EnterSwimmingZone(int zoneId,float surfaceY)\n','    public float TaflaPlywania => swimmingSurfaceY;\n    public void EnterSwimmingZone(int zoneId,float surfaceY)\n')])
zam('Mistrzowie/BraxChampionsWater.cs',[
 ('        return wybrany;\n','        if (!wybrany && player.Swimming) { wybrany = BraxWyjscieZWody.Szukaj(player, player.TaflaPlywania); lip = Vector3.zero; naBrzegu = false; skala = 1f; }\n        return wybrany;\n'),
 ('out float skala) || (key == "jump" && !deck)) return false;','out float skala)) return false;'),
 ('        if (key == "jump" && !deck) return false;\n',''),
])
