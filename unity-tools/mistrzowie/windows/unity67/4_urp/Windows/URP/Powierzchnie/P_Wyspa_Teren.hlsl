#ifndef MM_WYSPA_TEREN
#define MM_WYSPA_TEREN
// ZIEMIA WYSPY: osiem rodzajów gruntu naraz (jeden przebieg zamiast dwóch), skały bez rozciągania, mokry piasek przy wodzie, prawdziwe odciski butów, żadnej widocznej kratki.
#define MM_WLASNE
#define MM_CIECIE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/BraxPekniecia.hlsl"
TEXTURE2D_ARRAY(_Kolory); SAMPLER(sampler_Kolory); TEXTURE2D_ARRAY(_Reliefy); SAMPLER(sampler_Reliefy); TEXTURE2D_ARRAY(_Ormy); SAMPLER(sampler_Ormy);
TEXTURE2D(_Maski1); SAMPLER(sampler_Maski1); TEXTURE2D(_Maski2); SAMPLER(sampler_Maski2); TEXTURE2D(_Dziury); SAMPLER(sampler_Dziury);
CBUFFER_START(UnityPerMaterial)
    float4 _Obszar;                                   // x0, z0, 1/szer., 1/dł. w świecie
    float4 _Kafle1, _Kafle2;                          // j. na kafel: trawa, piasek, ściółka, sucha trawa | sucha ziemia, skała, droga, mokry piasek
    float4 _O0, _O1, _O2, _O3, _O4, _O5, _O6, _O7;    // odcienie w tej samej kolejności
    float _Poziom, _MaDziury;
CBUFFER_END
#ifdef UNITY_INSTANCING_ENABLED
Texture2D _TerrainHeightmapTexture; Texture2D _TerrainNormalmapTexture; SAMPLER(sampler_TerrainNormalmapTexture); float4 _TerrainHeightmapRecipSize, _TerrainHeightmapScale;
UNITY_INSTANCING_BUFFER_START(Terrain) UNITY_DEFINE_INSTANCED_PROP(float4, _TerrainPatchInstanceData) UNITY_INSTANCING_BUFFER_END(Terrain)
#endif
TEXTURE2D(_BraxSladyMapa); SAMPLER(sampler_BraxSladyMapa); float4 _BraxSladyPar;
float BraxWysSladu(float2 xz) { float2 m = SAMPLE_TEXTURE2D(_BraxSladyMapa, sampler_BraxSladyMapa, xz * _BraxSladyPar.z).rg; return m.g * .45 - m.r; }

void MMWierzcholek(inout MMWierz v, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.;
#ifdef UNITY_INSTANCING_ENABLED
    float4 da = UNITY_ACCESS_INSTANCED_PROP(Terrain, _TerrainPatchInstanceData); float2 q = (v.pos.xy + da.xy) * da.z; float h = UnpackHeightmap(_TerrainHeightmapTexture.Load(int3(q, 0)));
    v.pos = float4(q.x * _TerrainHeightmapScale.x, h * _TerrainHeightmapScale.y, q.y * _TerrainHeightmapScale.z, 1.); v.normal = _TerrainNormalmapTexture.Load(int3(q, 0)).rgb * 2. - 1.; v.uv0 = q * _TerrainHeightmapRecipSize.zw;
#endif
    v.tangent = float4(1., 0., 0., -1.); v.kol = 1.; v.zap3 = v.zap7 = 0.;
}
float2 TUv(MMDane d) { return (d.ws.xz - _Obszar.xy) * _Obszar.zw; }
float MMCiecie(MMDane d) { return _MaDziury > .5 ? SAMPLE_TEXTURE2D(_Dziury, sampler_Dziury, TUv(d)).r - .5 : 1.; }

struct TSuma { float3 k; float2 n; float3 o; float w; };
void TWarstwa(int i, float2 uv, float2 dx, float2 dy, float w, float3 odc, float dal, inout TSuma s)
{
    if (w < .006) return;
    float3 a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Kolory, sampler_Kolory, uv, i, dx, dy).rgb, sr = SAMPLE_TEXTURE2D_ARRAY_LOD(_Kolory, sampler_Kolory, uv, i, 11.).rgb;
    // ta sama ziemia w siedmiokrotnie większej skali, obrócona: łamie powtarzanie kafla, z daleka zastępuje drobiazgi
    const float2x2 ob = float2x2(.1213, .0713, -.0713, .1213); float3 b = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Kolory, sampler_Kolory, mul(ob, uv) + .37, i, mul(ob, dx), mul(ob, dy)).rgb; float3 plama = clamp(b / max(sr, .02), .55, 1.6);
    a = lerp(a, sr, dal * .45) * lerp(1., plama, .55); float3 orm = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Ormy, sampler_Ormy, uv, i, dx, dy).rgb; float2 n = UnpackNormal(SAMPLE_TEXTURE2D_ARRAY_GRAD(_Reliefy, sampler_Reliefy, uv, i, dx, dy)).xy;
    // przejście po wysokości: ziarno piasku wchodzi między źdźbła, a nie rozmywa się jak farba
    float wy = dot(a, .333) / max(dot(sr, .333), .02) * .5 + orm.r * .4; w = w * max(wy, .08); w *= w;
    s.k += a * odc * w; s.n += n * w; s.o += orm * w; s.w += w;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    float2 uvM = TUv(d), xz = d.ws.xz; s.ciecie = MMCiecie(d); float4 m1 = SAMPLE_TEXTURE2D(_Maski1, sampler_Maski1, uvM); float4 m2 = SAMPLE_TEXTURE2D(_Maski2, sampler_Maski2, uvM);
#ifdef UNITY_INSTANCING_ENABLED
    float3 N = normalize(SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, (uvM / _TerrainHeightmapRecipSize.zw + .5) * _TerrainHeightmapRecipSize.xy).rgb * 2. - 1.);
#else
    float3 N = normalize(d.n);
#endif
    // stromy brzeg to lita skała, a nie pionowa ściana z ziemi i trawy (właściciel 28.12.2026, 19:59: „ostre kliny ziemi”)
    { float str = smoothstep(.81, .66, N.y); m1 *= 1. - str; m2.rba *= 1. - str; m2.g = lerp(m2.g, 1., str); }
    float odl = distance(d.ws, _WorldSpaceCameraPos), dal = smoothstep(30., 240., odl), szum = BraxSzum(xz * .55) * .6 + BraxSzum(xz * 1.9) * .4;
    // laguna: woda stoi, więc piasek jest jasny i suchy prawie do samej wody, bez pręg od fal (zdjęcie właściciela 28.12.2026, 17:32)
    float2 lg = (xz - float2(700., -6500.)) / 1.2944444, la = smoothstep(float2(-560., 165.), float2(-535., 185.), lg) * (1. - smoothstep(float2(-150., 384.), float2(-130., 400.), lg)); float lag = la.x * la.y; m2.a *= 1. - .85 * lag;
    // ukryta wioska: ziemia ubita stopami, z brzegu przechodzi w sciolke, waska sciezka ginie w krzakach (28.12.2026, 22:20)
    { float2 wi = lg - float2(46., -126.); float od = length(wi); [branch] if (od < 44.) { float sz2 = BraxSzum(lg * .42) * 3.2 + BraxSzum(lg * 1.7) * .9 - 2.; float plac = 1. - smoothstep(12.5, 17.5, od + sz2); float kr = 1. - smoothstep(16., 21., od + sz2); m1.g *= 1. - kr; m1.a *= 1. - kr; m2.gba *= 1. - kr; m1.r *= 1. - kr; m1.b = max(m1.b * (1. - plac), kr * (1. - plac)); m2.r *= 1. - kr; m2.b = max(m2.b, plac * .86); m1.b = max(m1.b, plac * .30 * smoothstep(.45, .75, BraxSzum(lg * .8 + 9.))); } }
    // ubita droga nie trzyma się na stromym: tam jest ściółka, a jeszcze stromiej skała (skarpa przy schodach do domku)
    { float sk = smoothstep(.90, .80, N.y); m1.b = max(m1.b, m2.b * sk * (1. - m2.g)); m1.g = max(m1.g, m2.b * sk * .5 * (1. - m2.g)); m2.b *= 1. - sk; }
    float mokro = m1.r * smoothstep(_Poziom + lerp(1.05, .34, lag), _Poziom + lerp(.30, .06, lag), d.ws.y + (szum - .5) * lerp(.55, .16, lag)); float su = m1.r * (1. - saturate(mokro / max(m1.r, .01))); mokro = saturate(mokro + m2.a); float piach = saturate(m1.r + m2.a);      // mokry piasek: z maski kolegi i zawsze tuż nad wodą
#if defined(MM_NORMALNE)
    // przebieg normalnych służy tylko zacienieniu i odbiciom: kształt terenu wystarcza, a osiem warstw gruntu liczyło się tu drugi raz (na sawannie 11 ms, 26.12.2026)
    s.albedo = .5; s.n = N; s.zaciem = 1.; s.metal = 0.; s.gladkosc = lerp(.08, .58, mokro * piach); s.alfa = 1.; return;
#else
    // stroma skarpa (brzeg jeziora, wykop drogi): żwir i ziemia kładą się z boku, a nie rozciągają w smugi (28.12.2026)
    float3 px0 = ddx(d.ws), py0 = ddy(d.ws); float2 gr = xz, dx = px0.xz, dy = py0.xz; [flatten] if (N.y < .80 + (szum - .5) * .12) { if (abs(N.x) > abs(N.z)) { gr = d.ws.zy; dx = px0.zy; dy = py0.zy; } else { gr = d.ws.xy; dx = px0.xy; dy = py0.xy; } } TSuma t = (TSuma)0;
    TWarstwa(0, gr / _Kafle1.x, dx / _Kafle1.x, dy / _Kafle1.x, m1.g, _O0.rgb, dal, t); TWarstwa(1, gr / _Kafle1.y, dx / _Kafle1.y, dy / _Kafle1.y, su, _O1.rgb, dal, t); TWarstwa(2, gr / _Kafle1.z, dx / _Kafle1.z, dy / _Kafle1.z, m1.b, _O2.rgb, dal, t); TWarstwa(3, gr / _Kafle1.w, dx / _Kafle1.w, dy / _Kafle1.w, m1.a, _O3.rgb, dal, t);
    TWarstwa(4, gr / _Kafle2.x, dx / _Kafle2.x, dy / _Kafle2.x, m2.r, _O4.rgb, dal, t); TWarstwa(6, gr / _Kafle2.z, dx / _Kafle2.z, dy / _Kafle2.z, m2.b, _O6.rgb, dal, t); TWarstwa(7, gr / _Kafle2.w, dx / _Kafle2.w, dy / _Kafle2.w, mokro, _O7.rgb, dal, t);
    [branch] if (m2.g > .006)      // skała z trzech stron, na stromym zboczu nic się nie rozciąga
    {
        float3 b = pow(abs(N), 4.); b /= b.x + b.y + b.z; float3 px = ddx(d.ws), py = ddy(d.ws); float q = 1. / _Kafle2.y;
        TWarstwa(5, d.ws.zy * q, px.zy * q, py.zy * q, m2.g * b.x, _O5.rgb, dal, t); TWarstwa(5, d.ws.xz * q, px.xz * q, py.xz * q, m2.g * b.y, _O5.rgb, dal, t); TWarstwa(5, d.ws.xy * q, px.xy * q, py.xy * q, m2.g * b.z, _O5.rgb, dal, t);
    }
    float iw = 1. / max(t.w, 1e-5); float3 k = t.k * iw, orm = t.o * iw; float2 n = t.n * iw;
    // skała ma teraz duży kafel (18 m, jak klify kolegi): z bliska dochodzi drobne spękanie tej samej skały, inaczej pod nogami jest rozmyta
    [branch] if (m2.g > .05 && odl < 34.)
    {
        float3 b2 = abs(N); float2 ud = b2.y > max(b2.x, b2.z) ? d.ws.xz : b2.x > b2.z ? d.ws.zy : d.ws.xy; ud *= 5.3 / _Kafle2.y; float bl2 = saturate(1. - odl / 34.) * saturate(m2.g * 1.4); float3 dr = SAMPLE_TEXTURE2D_ARRAY(_Kolory, sampler_Kolory, ud, 5).rgb, ds = SAMPLE_TEXTURE2D_ARRAY_LOD(_Kolory, sampler_Kolory, ud, 5, 9.).rgb;
        k *= lerp(1., clamp(dr / max(ds, .02), .5, 1.7), bl2 * .75); n += UnpackNormal(SAMPLE_TEXTURE2D_ARRAY(_Reliefy, sampler_Reliefy, ud, 5)).xy * bl2 * .8; float3 n3 = 0.; BSpekaj(d.ws, odl, saturate(m2.g * 1.5 - .3), k, n3, orm.r); n += float2(dot(n3, float3(1., 0., 0.)), dot(n3, float3(0., 0., 1.)));
    }
    [branch] if (mokro > .02) { float3 srM = SAMPLE_TEXTURE2D_ARRAY_LOD(_Kolory, sampler_Kolory, xz / _Kafle2.w, 7, 6.).rgb * _O7.rgb; k = lerp(k, srM * lerp(.94, 1.08, szum), mokro * .55); n *= 1. - mokro * .72; }      // pręgi na mokrym piasku ledwo widoczne
    k *= 1. + .34 * lag * saturate(su + mokro * .6);
    // sawanna z daleka: między kępami widać suchą trawę, nie gołą pomarańczową ziemię
    { float slo = saturate(m1.a * 1.1 + m2.r * .55) * smoothstep(22., 120., odl); k = lerp(k, float3(.40, .29, .105) * lerp(.72, 1.18, szum), slo * .82); }
    // suchy piasek z bliska: drobniejsze ziarno i łagodne fałdy od wiatru zamiast popękanej ziemi (właściciel 26.12, 21:24: „plaża wygląda słabo”)
    [branch] if (su > .02)
    {
        float bl = saturate(1. - odl / 55.); float3 srP = SAMPLE_TEXTURE2D_ARRAY_LOD(_Kolory, sampler_Kolory, xz / _Kafle1.y, 1, 6.).rgb * _O1.rgb; k = lerp(k, srP, su * .42); n *= 1. - su * .45;
        float2 wf = float2(.83, .56); float ph = dot(xz, wf) * 21. + BraxSzum(xz * .75) * 7. + BraxSzum(xz * 2.6) * 2.2, am = smoothstep(.28, .72, BraxSzum(xz * .17 + 3.)) * su * bl; n += wf * (cos(ph) * .20 * am); k *= 1. + sin(ph) * .045 * am; k *= lerp(1., lerp(.93, 1.06, BraxSzum(xz * .33 + 7.)), su);
    }
    // odciski butów na piasku
    float okno = _BraxSladyPar.w > .5 ? smoothstep(15.6, 14.2, max(abs(xz.x - _BraxSladyPar.x), abs(xz.y - _BraxSladyPar.y))) * saturate(piach + (m2.b + m2.r + m1.b * .6) * lerp(.44, .85, saturate(_BraxPogoda.w * 1.3))) : 0.;
    if (okno > 0.)
    {
        float2 mp = SAMPLE_TEXTURE2D(_BraxSladyMapa, sampler_BraxSladyMapa, xz * _BraxSladyPar.z).rg; const float e = .016;
        float2 sp = float2(BraxWysSladu(xz + float2(e, 0)) - BraxWysSladu(xz - float2(e, 0)), BraxWysSladu(xz + float2(0, e)) - BraxWysSladu(xz - float2(0, e))) * okno; n -= sp * 2.9; k *= lerp(1., lerp(.50, .42, mokro), mp.r * okno) * (1. + mp.g * okno * .10);
    }
    s.albedo = k; s.n = normalize(N + float3(n.x, 0., n.y) * lerp(1., .6, dal)); s.zaciem = lerp(1., orm.r, .7); s.metal = 0.; s.gladkosc = lerp(clamp((1. - orm.g) * .55, .02, .30), .58, mokro * piach); s.alfa = 1.;
#endif
}
#endif
