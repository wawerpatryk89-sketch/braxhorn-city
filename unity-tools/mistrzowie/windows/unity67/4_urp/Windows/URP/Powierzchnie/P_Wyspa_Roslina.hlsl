#ifndef MM_WYSPA_ROSLINA
#define MM_WYSPA_ROSLINA
// ROŚLINY WYSPY (właściciel 26.12, 20:16: „żadna roślina nie ma stać jak słup”): pień, gałęzie, liście i trawa ruszają się zawsze, mocniej przy wietrze; trawa ugina się pod nogami.
#define MM_PRZESWIT
#define MM_CIECIE
#define MM_WLASNY_RUCH
#define MM_WLASNE
#ifdef BRAX_POSREDNIO
#undef INSTANCING_ON
#undef DOTS_INSTANCING_ON
#endif
#ifdef BRAX_POSREDNIO      // sztuki wybrane przez kartę (BraxRoslinyMM): wierzchołek dostaje numer sztuki
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#undef UNITY_VERTEX_INPUT_INSTANCE_ID
#define UNITY_VERTEX_INPUT_INSTANCE_ID uint nr : SV_InstanceID;
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#undef UNITY_VERTEX_INPUT_INSTANCE_ID
#define UNITY_VERTEX_INPUT_INSTANCE_ID
StructuredBuffer<uint> _BraxWidac; StructuredBuffer<float4> _BraxSztuki; float _BraxBaza;
#define MM_SWIAT
#else
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#endif
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_Orm); SAMPLER(sampler_Orm); TEXTURE2D(_DetalK); TEXTURE2D(_DetalN);
CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST, _MainTex_TexelSize, _Color;
    float4 _Srodek;      // środek korony w układzie modelu, w = promień
    float4 _Wiatr;       // pień, gałęzie, liść (m), wysokość rośliny (m)
    float _Cutoff, _AlphaClip, _Kula, _Szorstkosc, _Przeswit, _Trawa, _Relief, _Cull, _Mech, _Pien, _Detal;
CBUFFER_END
float4 _BraxGraczWyspa;  // gdzie stoi gracz, w = 1 gdy jest

float4 _BraxPrz[8]; float _BraxPrzN;      // ciała w liściach: gracz, jego ślad (wracająca gałązka) i zwierzęta; w = siła
// LIŚCIE USTĘPUJĄ CIAŁU (właściciel 28.12.2026, 18:08). Cała gałąź odchodzi w jedną stronę: krzak od ciała ku swojemu środkowi, liść nad głową na boki; siła rośnie łagodnie, więc liście się nie rozciągają. Pień i grube konary stoją.
float3 ROdchyl(float3 ws, float3 p0, float waga, float niski)
{
    [branch] if (_BraxPrzN < .5 || waga < .01) return 0.; float2 o = p0.xz - _BraxPrz[0].xz; [branch] if (dot(o, o) > 1200.) return 0.; float3 s = 0.; int n = (int)_BraxPrzN;
    [loop] for (int i = 0; i < n; i++)
    {
        float4 q = _BraxPrz[i]; float3 d = ws - q.xyz; float r = length(d.xz); if (r > 2.3 || d.y < -.4 || d.y > 4.) continue; float a = 1. - r / 2.3, f = smoothstep(-.3, .7, d.y) * (1. - smoothstep(2.6, 4., d.y)) * q.w; a = a * a * (3. - 2. * a);
        float2 k = p0.xz - q.xz; k /= max(length(k), .75); s.xz += (d.xz / max(r, 1.15) * .42 + k * (.46 * niski)) * (a * f); s.y -= a * .20 * abs(f);
    }
    float l = length(s); return s * (waga * (l > .8 ? .8 / l : 1.));
}
float4 _BraxOkoGracz;      // głowa gracza, w = 1 gdy kamera patrzy zza jego pleców
// KRZAK MIĘDZY KAMERĄ A GRACZEM (28.12.2026, 16:11, film z dżungli): znika w całości i miękko, a nie dziurami w liściach. Drzewa zostają, im rozstępuje się tylko to, co tuż przed kamerą (RBlisko).
float RSztuka(float3 p0, float H, float ra)
{
    [branch] if (H > 7.2 || H < .85) return 1.; float3 A = _WorldSpaceCameraPos, B = _BraxOkoGracz.w > .5 ? _BraxOkoGracz.xyz : A; float2 q = p0.xz - A.xz, e = B.xz - A.xz; [branch] if (dot(q, q) > 400.) return 1.; ra = clamp(ra, .35, 2.2);
    float t = saturate(dot(q, e) / max(dot(e, e), .01)); float3 C = lerp(A, B, t); float g = max(0., C.y - p0.y - H), d = sqrt(dot(p0.xz - C.xz, p0.xz - C.xz) + g * g); float a = smoothstep(ra * .55 + .10, ra * .95 + .50, d); return _BraxOkoGracz.w > .5 ? max(a, smoothstep(.86, .97, t)) : a;
}
static float rPrz = 0., rCzas = 0.; static float3 rP0; static float rSk;      // miejsce i skala tej sztuki
void MMWierzcholek(inout MMWierz v, out float4 wl1, out float4 wl2)
{
    float3 sr; rCzas = _Time.y;
#ifdef BRAX_POSREDNIO
    uint wi = _BraxWidac[(uint)(_BraxBaza + .5) + v.nr], i = wi & 0x1FFFFFu; rPrz = (float)(wi >> 21); float4 a = _BraxSztuki[i * 2], b = _BraxSztuki[i * 2 + 1]; float s, c; sincos(b.x, s, c); float3x3 ob = float3x3(c, 0, s, 0, 1, 0, -s, 0, c);
    rP0 = a.xyz; rSk = a.w; sr = a.xyz + mul(ob, _Srodek.xyz) * a.w; v.pos = float4(a.xyz + mul(ob, v.pos.xyz) * a.w, 1.); v.normal = mul(ob, v.normal); v.tangent.xyz = mul(ob, v.tangent.xyz);
#else
    float4x4 m = GetObjectToWorldMatrix(); rP0 = float3(m._m03, m._m13, m._m23); rSk = max(length(float3(m._m01, m._m11, m._m21)), 1e-3); sr = mul(m, float4(_Srodek.xyz, 1.)).xyz;
#endif
    wl1 = float4(rP0, rSk + 64. * rPrz); wl2 = float4(sr, max(_Srodek.w * rSk, .1));
#if !defined(MM_CIEN) && defined(BRAX_POSREDNIO)
    if (RSztuka(rP0, _Wiatr.w * rSk, wl2.w) <= 0.) v.pos.xyz = rP0;      // schowany krzak nic nie rysuje
#endif
}
#define RUCH_OD 12.
#define RUCH_DO 30.
// DALEKIE DRZEWA STOJĄ (właściciel 29.12.2026, 15:55: „i tak hujowo”, liście jak malowane pędzlem): z daleka ruch liścia to ułamek piksela, a wygładzanie zamieniało go w smugę. W spokojną pogodę kołysze się tylko to, co blisko
// (tam wygładzanie zna ruch, BraxRoslinyMM.RuchBlisko); gdy zbiera się na wichurę, ruszają się wszystkie.
float RSpokoj(float3 p0) { return lerp(1. - smoothstep(RUCH_OD, RUCH_DO, distance(p0, _WorldSpaceCameraPos.xyz)), 1., smoothstep(.16, .45, _BraxPogoda.z)); }
float3 MMRuch(float3 ws, MMWierz v)
{
    [branch] if (_Trawa < 1.5 && RSpokoj(rP0) <= 0.) return ws;      // daleka roślina w spokojną pogodę stoi, więc karta nie liczy wiatru dla milionów wierzchołków (29.12.2026, klatki)
    float3 p0 = rP0, r = ws - p0; float sk = rSk, H = max(_Wiatr.w * sk, .15), h = saturate(r.y / H), t = rCzas;
    float2 k = _BraxWiatr.zw; k = dot(k, k) > .01 ? normalize(k) : float2(.8, .6); float2 bok = float2(-k.y, k.x);
    float bliskoW = RSpokoj(p0), w = max(_BraxPogoda.z * 1.05, .035) * bliskoW, faza = dot(p0.xz, float2(.37, .23)), pod = BraxSzum(p0.xz * .022 - k * (_BraxWiatrT.y + t * 3.5) * .022), sila = w * (.30 + 1.1 * pod);
    if (_Trawa > 1.5)
    {
        // baner między dwoma drążkami: góra i dół trzymają, środek wydyma się i faluje
        float f = saturate(v.uv0.y), b = sin(f * 3.14159); float3 n = TransformObjectToWorldNormal(v.normal); return ws + n * (b * (.10 * w + .16 * sila) * (.55 + .45 * sin(t * 1.3 + faza)) + b * w * .10 * sin(t * 4.1 + f * 9. + v.uv0.x * 4. + faza)) ;
    }
    if (_Trawa > .5)
    {
        // łan: podmuch biegnie po trawie falą, a każde źdźbło drży osobno
        float fala = BraxSzum(ws.xz * .11 - k * (t * 1.35 + _BraxWiatrT.y * .06)), g = pow(h, 1.6) * H, dr = sin(t * 3.7 + dot(ws.xz, float2(2.7, 3.9)) + faza) * .6 + sin(t * 6.1 + dot(ws, float3(5.1, 1.7, 4.3))) * .4;
        float2 o = k * (g * (w * (.10 + .62 * fala * fala) + .25 * sila)) + bok * (g * w * .12 * dr) + k * (g * w * .10 * dr);
        if (_BraxGraczWyspa.w > .5) { float2 d = p0.xz - _BraxGraczWyspa.xz; float dl = length(d), p = saturate(1. - dl / 1.15) * step(abs(p0.y - _BraxGraczWyspa.y), 1.6); o += (dl > .05 ? d / dl : k) * (p * g * .95); ws.y -= p * h * H * .45; }
        ws.xz += o; ws.y -= dot(o, o) / max(H, .2) * .5 * h; return ws;
    }
    float ram = length(r.xz), s = h * h; float2 o = k * (sila * _Wiatr.x * H * s * (.55 + .45 * sin(t * 1.15 + faza))) + bok * (sila * _Wiatr.x * H * s * .45 * sin(t * .87 + faza * 1.7));
    float pie = _Pien * sk, g = saturate((ram - pie) / max(H * .34, .2)); g = g * g * (3. - 2. * g) * (_Pien > .9 ? smoothstep(.38, .72, h) : smoothstep(.05, .35, h)); /* gruby pień stoi jak skała, ruszają się dopiero gałęzie (właściciel 28.12, 17:55, baobab) */ float f2 = faza + dot(r, float3(.31, .23, .37)) * (7. / H); float A = _Wiatr.y * H * g * sila;
    float3 b = float3(0., (sin(t * 1.75 + f2) * .75 + sin(t * 2.9 + f2 * 1.9) * .35) * A, 0.); b.xz = k * (sin(t * 1.45 + f2 * 1.3) * A * .7 + A * .35) + bok * (sin(t * 1.95 + f2 * .8) * A * .55);
    float3 l = _Wiatr.z * (.06 * bliskoW + 1.7 * sila) * float3(sin(t * 4.7 + dot(ws, float3(2.9, 2.1, 1.6))), .8 * sin(t * 5.6 + dot(ws, float3(-1.7, 2.6, 2.3))), cos(t * 4.2 + dot(ws, float3(1.9, -2.2, 2.7))));
    ws.xz += o; ws.y -= dot(o, o) / H * .5; ws += b + l * smoothstep(.02, .2, h); float wo = H < 7.2 && _Pien < .3 ? smoothstep(.0, .30, h) : smoothstep(pie + .30, pie + 1.3, ram) * (_AlphaClip > .5 ? 1. : .75); return ws + ROdchyl(ws, p0, wo, H < 7.2 ? 1. : 0.);
}
float RSkala(float w) { return w - 64. * floor(w / 64.); }
// przenikanie dwóch poziomów szczegółów: jeden traci piksele, drugi dokładnie te same dostaje; wzór zmienia się co klatkę, więc wygładzanie robi z niego płynne przejście
#if defined(MM_FORWARD) && defined(BRAX_POSREDNIO)
// LISTEK ZA LISTKIEM (29.12.2026, pomiar klatek): w koronie leży jedna za drugą kilkanaście warstw liści i każda liczyła pełne światło i cienie. Przebieg głębi wie już, który listek jest na wierzchu, więc zasłonięty odpada przed liczeniem. Obraz jest ten sam.
// Tylko kamera gracza: lustra i sondy nie mają swojej głębi.
TEXTURE2D_FLOAT(_CameraDepthTexture); float4 _BraxOkoPoz;
void RZasloniete(float4 cs) { [branch] if (_BraxOkoPoz.w > .5 && distance(_WorldSpaceCameraPos, _BraxOkoPoz.xyz) < .02) { float g = LOAD_TEXTURE2D(_CameraDepthTexture, uint2(cs.xy)).r; if (cs.z < g * .998 - 1e-7) discard; } }
#define MM_ZASLONIETE(cs) RZasloniete(cs)
#endif
#define MM_PO_CIECIU(d, cs) RPrzejscie(d.wl1.w, cs); RPrzyKamerze(d.ws, cs, RSztuka(d.wl1.xyz, _Wiatr.w * RSkala(d.wl1.w), d.wl2.w))
float RBlisko(float3 ws)
{
    float3 o = _WorldSpaceCameraPos, r = ws - o; float d2 = dot(r, r); [branch] if (d2 > 60.) return 1.; float a = smoothstep(.40, 1.0, sqrt(d2)); [branch] if (_BraxOkoGracz.w > .5) { float3 g = _BraxOkoGracz.xyz - o; float gg = max(dot(g, g), .01), t = dot(r, g) / gg; if (t < .93) { float b = length(r - g * saturate(t)); a = min(a, max(smoothstep(.45, 1.15, b), smoothstep(.80, .93, t))); } } return a;
}
// Liście tuż przed kamerą znikają całymi kawałkami o gładkim brzegu. Wcześniej były to kropki na liściu, a wygładzanie robiło z nich rozmazaną plamę (właściciel 28.12.2026, 18:42, zdjęcie krzaka z bliska).
void RPrzyKamerze(float3 ws, float4 cs, float sz)
{
    float a = min(sz, RBlisko(ws)); [branch] if (a < .999)
    {
        float n = .5 * BraxSzum(ws.xz * 6.5 + ws.y * 4.7) + .5 * BraxSzum(ws.zy * 7.3 - ws.x * 5.1), ig = InterleavedGradientNoise(cs.xy, (int)(frac(_Time.y * .9375) * 64.)); n = saturate((n - .5) * 1.7 + .5);
        clip(a * 1.06 - .03 - lerp(n, ig, .05) - 1e-3);
    }
}
void RPrzejscie(float w, float4 cs) { float f = floor(w / 64. + .001); [branch] if (f < .5) return; float n = InterleavedGradientNoise(cs.xy, (int)(frac(_Time.y * .9375) * 64.)); if (f > 255.5) { float t = (f - 256.) / 255.; clip(t - n - 1e-4); } else clip(n - f / 255.); }
float RKrycie(float2 uv, float a)
{
    // z daleka liście nie znikają: krycie rośnie z odległością, brzeg liścia zawsze ostry
    float2 p = uv * _MainTex_TexelSize.zw; float lod = max(0., .5 * log2(max(max(dot(ddx(p), ddx(p)), dot(ddy(p), ddy(p))), 1e-8))); a *= 1. + lod * (_Trawa > .5 ? .02 : .09); return (a - _Cutoff) / max(fwidth(a), 1e-3) * .5 + .5;
}
// KROPLE NA LIŚCIACH (właściciel 28.12.2026, 17:56): w deszczu spływają po blaszce w dół, zatrzymują się i ruszają dalej, za każdą zostaje mokry ślad. xy = nachylenie, z = połysk
float3 RKrople(float2 uv, float3 ws, float ile)
{
    float2 px = uv * _MainTex_TexelSize.zw / 46., a = ddx(px), b = ddy(px); float yx = ddx(ws.y), yy = ddy(ws.y), de = a.x * b.y - a.y * b.x; float2 dol = -float2(yx * b.y - yy * a.y, yy * a.x - yx * b.x) * sign(de); float dl = length(dol); [branch] if (dl < 1e-9) return 0.; dol /= dl; float2 bok = float2(-dol.y, dol.x); float3 w = 0.;
    [unroll] for (int k = 0; k < 2; k++)
    {
        float2 p = float2(dot(px, bok), dot(px, dol)) * (k ? 1.7 : 1.) + k * 3.7; float ko = floor(p.x), h0 = BraxHasz(float2(ko, 7.3 + k)), t = _Time.y * lerp(.10, .26, h0) + h0 * 9., st = t + .32 * sin(t * 6.2832) / 6.2832 * 2.6; float y = p.y * .30 - st, rz = floor(y), h1 = BraxHasz(float2(ko * 1.7, rz)); if (h1 > ile * .75) continue;
        float2 q = float2(frac(p.x) - .5 - (h1 / max(ile, .01) - .4) * .35, (frac(y) - .72) * 3.33); float r = length(q * float2(1., .8)), R = .17 + .09 * h0, g = saturate(1. - r / R); float sl = saturate(1. - abs(q.x) / .055) * step(q.y, 0.) * saturate(1. + q.y / 1.9);
        w.xy += (bok * q.x + dol * q.y) / R * smoothstep(0., .5, g) * (1. - g) * 1.6; w.z = max(w.z, max(smoothstep(0., .25, g), sl * .55));
    }
    return w;
}
float MMCiecie(MMDane d)
{
    if (_AlphaClip < .5) return 1.; float2 uv = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; return RKrycie(uv, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * _Color.a) - .5;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    float2 uv = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv); s.ciecie = _AlphaClip < .5 ? 1. : RKrycie(uv, c.a * _Color.a) - .5;
    [branch] if (s.ciecie < 0.) return;      // dziura w liściu: nic więcej nie liczyć
    float3 p0 = d.wl1.xyz; float hz = BraxHasz(p0.xz * 3.17), hq = BraxHasz(p0.zx * 1.71 + 9.);
    // każda sztuka ma trochę inny odcień i jasność, jak w prawdziwym lesie
    s.albedo = c.rgb * _Color.rgb; if (_Trawa < 1.5 && (_AlphaClip > .5 || _Trawa > .5)) s.albedo *= lerp(.80, 1.14, hz) * lerp(float3(1.06, 1., .82), float3(.93, 1., 1.05), hq);
    float3 n = normalize(d.n); 
    if (_Relief > .5) { float3 nt = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv).xyz * 2. - 1.; n = MMNormalna(d, normalize(nt), uv, true); } else if (!d.przod) n = -n;
#if defined(MM_NORMALNE)      // przebieg głębi i normalnych: liści jest wiele warstw jedna za drugą, więc bez szumów i barw
    if (_Kula > .01) { float3 k0 = d.ws - d.wl2.xyz; n = normalize(lerp(n, normalize(k0 + float3(0., d.wl2.w * .25, 0.)), _Kula)); }
    if (_Trawa > .5 && _Trawa < 1.5) n = normalize(lerp(n, float3(0., 1., 0.), .72));
    s.n = n; s.gladkosc = _Trawa > .5 ? .08 : _AlphaClip > .5 ? .30 : .20; s.metal = 0.; s.zaciem = 1.; return;
#endif
    float h = saturate((d.ws.y - p0.y) / max(_Wiatr.w * RSkala(d.wl1.w), .1)); s.zaciem = 1.;
    if (_Kula > .01)
    {
        // korona świeci jak bryła, a nie jak tysiąc osobnych kartek: normalna od środka korony, w głębi ciemniej
        float3 k = d.ws - d.wl2.xyz; float ra = d.wl2.w, od = length(k) / ra; float3 kn = normalize(k + float3(0., ra * .25, 0.)); n = normalize(lerp(n, kn, _Kula)); s.zaciem = lerp(.46, 1., smoothstep(.10, .92, od)) * lerp(.76, 1., smoothstep(-.7, .6, kn.y));
        // kępy jaśniejszych i ciemniejszych liści, w głębi korony ciemno, na wierzchu młode, żółtsze
        float3 q = d.ws * .85; float ke = BraxSzum(q.xz + q.y * .73) * .6 + BraxSzum(q.zy * 2.7 + q.x) * .4; s.albedo *= lerp(.70, 1.24, smoothstep(.18, .82, ke)) * lerp(.80, 1.06, smoothstep(.25, .95, od)); s.albedo = lerp(s.albedo, s.albedo * float3(1.22, 1.08, .72), smoothstep(.72, 1., od) * smoothstep(.45, .8, ke) * .55);
    }
    if (_Trawa > .5 && _Trawa < 1.5) { n = normalize(lerp(n, float3(0., 1., 0.), .72)); s.zaciem = lerp(.42, 1., smoothstep(0., .55, h)); s.albedo *= lerp(.62, 1.06, smoothstep(0., .8, h)); }
    [branch] if (_Trawa > .5 && _Trawa < 1.5)      // źdźbła nie są jednego koloru: świeże, zeschłe i przygięte rosną obok siebie, a suche łany nie są cytrynowe
    {
        float z1 = BraxSzum(d.ws.xz * 4.7 + d.ws.y * 1.3), z2 = BraxSzum(d.ws.xz * .23 + 11.); s.albedo *= lerp(float3(.66, .63, .60), 1.04, smoothstep(.2, .75, z1)); s.albedo *= lerp(float3(.90, .97, 1.), float3(1.04, .98, .90), z2);
        float zo = saturate((c.r - c.g * .92) * 9.); float sz = dot(s.albedo, float3(.3, .59, .11)); s.albedo = lerp(s.albedo, lerp(s.albedo, sz.xxx * float3(1.10, 1., .80), .38) * .86, zo);
    }
    if (_Trawa > .5 && _Trawa < 1.5) s.albedo *= lerp(1., .70, smoothstep(26., 110., distance(d.ws, _WorldSpaceCameraPos)));      // kępy z daleka nie świecą jak kulki waty
    [branch] if (_Trawa < 1.5 && (_AlphaClip > .5 || _Trawa > .5))      // prawdziwy liść odbija mało światła i nie jest cytrynowy (właściciel 28.12.2026, 16:11, film z dżungli)
    {
        float3 q = s.albedo; if (q.r < q.g) q.r = min(q.r, q.g * .78); float m = max(q.r, q.g), pr = _Trawa > .5 ? .17 : .115; q *= m > pr ? (pr + (m - pr) * .38) / m : 1.; s.albedo = lerp(dot(q, float3(.3, .59, .11)).xxx, q, .86);
    }
    s.n = n; float r = _Szorstkosc; if (_AlphaClip < .5 && _Trawa < .5) { float3 orm = SAMPLE_TEXTURE2D(_Orm, sampler_Orm, uv).rgb; r *= orm.g; s.zaciem *= orm.r; s.zaciem *= lerp(.55, 1., smoothstep(0., .06, h)); }
    [branch] if (_Detal > .01)      // GŁAZY Z BLISKA (właściciel 28.12.2026, 19:00, zdjęcie z dżungli): skan ma jeden obraz na cały kamień, więc pod nogami był rozmazany; ziarno i rysy dochodzą z trzech stron z obrazu skały
    {
        float3 q = d.ws - p0; float od = distance(d.ws, _WorldSpaceCameraPos), bl = saturate(1. - od / 46.) * _Detal; float3 px = ddx(d.ws), py = ddy(d.ws);
        [branch] if (bl > .01)
        {
            float3 N = n, b = pow(abs(N), 5.); b /= b.x + b.y + b.z; float3 sr = SAMPLE_TEXTURE2D_LOD(_DetalK, sampler_MainTex, float2(.5, .5), 11.).rgb, dn = 0., dk = 1.;
            [unroll] for (int i = 0; i < 2; i++)
            {
                float g = i ? 1.45 : .37; float3 k = 0., m = 0.;
                [branch] if (b.x > .004) { k += SAMPLE_TEXTURE2D_GRAD(_DetalK, sampler_MainTex, q.zy * g, px.zy * g, py.zy * g).rgb * b.x; float2 t = SAMPLE_TEXTURE2D_GRAD(_DetalN, sampler_MainTex, q.zy * g, px.zy * g, py.zy * g).xy * 2. - 1.; m += float3(0., t.y, t.x) * b.x; }
                [branch] if (b.y > .004) { k += SAMPLE_TEXTURE2D_GRAD(_DetalK, sampler_MainTex, q.xz * g, px.xz * g, py.xz * g).rgb * b.y; float2 t = SAMPLE_TEXTURE2D_GRAD(_DetalN, sampler_MainTex, q.xz * g, px.xz * g, py.xz * g).xy * 2. - 1.; m += float3(t.x, 0., t.y) * b.y; }
                [branch] if (b.z > .004) { k += SAMPLE_TEXTURE2D_GRAD(_DetalK, sampler_MainTex, q.xy * g, px.xy * g, py.xy * g).rgb * b.z; float2 t = SAMPLE_TEXTURE2D_GRAD(_DetalN, sampler_MainTex, q.xy * g, px.xy * g, py.xy * g).xy * 2. - 1.; m += float3(t.x, t.y, 0.) * b.z; }
                float w = i ? saturate(1. - od / 16.) : 1.; dk *= lerp(1., clamp(dot(k, .3333) / max(dot(sr, .3333), .02), .42, 1.8), .80 * w); dn += m * (i ? .9 : 1.2) * w;
            }
            s.albedo *= lerp(1., dk, bl); dn -= N * dot(dn, N); n = normalize(N + dn * bl); s.n = n;
        }
    }
    [branch] if (_Mech > .01 && _AlphaClip < .5 && _Trawa < .5)      // MECH: siada w szczelinach kory, na tym, co leży lub patrzy w górę, i gęściej przy ziemi
    {
        float3 q = d.ws; float z = BraxSzum(q.xz * 1.1 + q.y * .8) * .45 + BraxSzum(q.zy * 3.1 + q.x * 1.9) * .33 + BraxSzum(q.xy * 9. + q.z * 6.) * .22, dr = BraxSzum(q.xz * 43. + q.y * 37.) * .5 + BraxSzum(q.zy * 91. + q.x * 57.) * .5;
        float me = smoothstep(.50, .66, z + n.y * .30 + dot(n.xz, float2(-.09, .13)) + (1. - smoothstep(.0, .42, h)) * .16 + (1. - s.zaciem) * .10 - .07 + (dr - .5) * .10) * _Mech;
        s.albedo = lerp(s.albedo, lerp(float3(.022, .036, .008), float3(.088, .118, .026), dr * .75 + z * .25), me * .90); r = lerp(r, .97, me); s.n = normalize(lerp(n, normalize(d.n), me * .45) + (dr - .5) * .22 * me);
    }
    [branch] if (_BraxPogoda.w > .03 && _AlphaClip > .5 && _Trawa < .5)
    {
        float mo = saturate(_BraxPogoda.w * 1.3), od = distance(d.ws, _WorldSpaceCameraPos); s.albedo *= lerp(1., .80, mo); r = lerp(max(r, .56), lerp(.46, .76, smoothstep(6., 26., od)), mo);      // mokry liść błyszczy z bliska; z daleka całe kępy świeciły na biało jak śnieg (29.12.2026)
        [branch] if (od < 13.) { float3 kr = RKrople(uv, d.ws, saturate(max(_BraxPogoda.y * 1.5, mo * .45))) * saturate(2.6 - od / 5.); float3 T = normalize(cross(n, float3(.31, .2, .93))), B = cross(n, T); s.n = normalize(s.n + (T * kr.x + B * kr.y) * .55); r = lerp(r, .07, kr.z); s.albedo *= 1. - .25 * kr.z; }
    }
    else if (_Trawa > .5) r = max(r, .92); else if (_AlphaClip > .5) r = max(r, .56); s.gladkosc = 1. - clamp(r, _BraxPogoda.w > .03 ? .07 : .30, 1.); s.metal = 0.; s.f0 = .04; s.przeswit = _Przeswit * .75; s.owiniecie = _Przeswit * .7;
    // listki na obrysie korony łapały odbicie nieba pod kątem ślizgowym i drzewo miało niebieskawą obwódkę (Rynek, 29.12.2026, 02:19)
    if (_AlphaClip > .5 && _Trawa < .5) { float nw = abs(dot(s.n, normalize(_WorldSpaceCameraPos - d.ws))); s.gladkosc *= lerp(.28, 1., smoothstep(.05, .60, nw)); }
}
// CHUDE PRZEBIEGI (28.12.2026): cień i głębia niosły z wierzchołka po czterdzieści liczb, z których potrzebne są cztery; przy milionach listków to był główny koszt karty w dżungli
#ifdef MM_CHUDE
#if defined(MM_NORMALNE)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
#endif
struct RChude
{
    precise float4 cs : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float2 w : TEXCOORD1;
#if defined(MM_NORMALNE)
    float3 n : TEXCOORD2; float3 ws : TEXCOORD3; nointerpolation float4 sr : TEXCOORD4;
#endif
};
#if defined(MM_CIEN)
float3 _LightDirection, _LightPosition;
#endif
RChude RVert(MMWierz v)
{
    RChude o = (RChude)0; UNITY_SETUP_INSTANCE_ID(v); float4 w1, w2; MMWierzcholek(v, w1, w2);
#if defined(MM_CIEN) && !_CASTING_PUNCTUAL_LIGHT_SHADOW
    // mapa cienia ma cztery części: każda roślina szła do wszystkich czterech, choć trafia zwykle w jedną albo dwie (29.12.2026, pomiar klatek)
    { float4 q = TransformWorldToHClip(w2.xyz); float2 sk = float2(length(UNITY_MATRIX_VP._m00_m01_m02), length(UNITY_MATRIX_VP._m10_m11_m12)); float ra = max(w2.w, distance(rP0, w2.xyz)) * 1.35 + 1.; if (any(abs(q.xy) > 1. + sk * ra)) { o.cs = float4(2., 2., 2., 1.); return o; } }
#endif
#ifdef MM_SWIAT
    float3 ws = MMRuch(v.pos.xyz, v), n = v.normal * rsqrt(max(dot(v.normal, v.normal), 1e-12));
#else
    float3 ws = MMRuch(TransformObjectToWorld(v.pos.xyz), v), n = TransformObjectToWorldNormal(v.normal);
#endif
    o.uv = v.uv0 * _MainTex_ST.xy + _MainTex_ST.zw; o.w = float2(w1.w, RSztuka(rP0, _Wiatr.w * rSk, w2.w));
#if defined(MM_CIEN)
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 L = normalize(_LightPosition - ws);
    #else
    float3 L = _LightDirection;
    #endif
    o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, L)));
#else
    o.cs = TransformWorldToHClip(ws);
#endif
#if defined(MM_NORMALNE)
    o.n = n; o.ws = ws; o.sr = w2;
#endif
    return o;
}
#if defined(MM_CIEN)
// ten sam zasięg liścia co w obrazie: przy grubszej mapie cienia liście znikały, więc dalej było jaśniej, a cień „zapalał się” dopiero przed graczem
half4 RFrag(RChude i) : SV_Target
{
    [branch] if (_AlphaClip > .5) clip(RKrycie(i.uv, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * _Color.a) - .5);
    float f = floor(i.w.x / 64. + .001); [branch] if (f > .5) { float n = InterleavedGradientNoise(i.cs.xy, 0); if (f > 255.5) clip((f - 256.) / 255. - n - 1e-4); else clip(n - f / 255.); } return 0;
}
#elif defined(MM_NORMALNE)
half4 RFrag(RChude i, bool przod : SV_IsFrontFace) : SV_Target0
{
    [branch] if (_AlphaClip > .5) clip(RKrycie(i.uv, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * _Color.a) - .5); RPrzejscie(i.w.x, i.cs); RPrzyKamerze(i.ws, i.cs, i.w.y); float3 n = normalize(i.n); if (!przod) n = -n;
    if (_Kula > .01) n = normalize(lerp(n, normalize(i.ws - i.sr.xyz + float3(0., i.sr.w * .25, 0.)), _Kula)); if (_Trawa > .5 && _Trawa < 1.5) n = normalize(lerp(n, float3(0., 1., 0.), .72));
    half4 o = half4(PackNormalWSToTexture(n), 0.);
    #if defined(_WRITE_SMOOTHNESS)
    o.a = _Trawa > .5 ? .08 : _AlphaClip > .5 ? .30 : .20;
    #endif
    return o;
}
#else
half4 RFrag(RChude i) : SV_Target { [branch] if (_AlphaClip > .5) clip(RKrycie(i.uv, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * _Color.a) - .5); RPrzejscie(i.w.x, i.cs); return i.cs.z; }
#endif
#endif
// WEKTORY RUCHU (28.12.2026, 15:56: „jak się ruszają, to się rozmazują”): wygładzanie obrazu musi wiedzieć, dokąd wiatr przesunął każdy liść, inaczej skleja kolejne klatki w smugę
#ifdef MM_RUCH
struct RRuch { precise float4 cs : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation float2 w : TEXCOORD1; float3 ws : TEXCOORD2; float3 teraz : TEXCOORD3; float3 przed : TEXCOORD4; };
RRuch RuchVert(MMWierz v)
{
    RRuch o = (RRuch)0; float4 w1, w2; MMWierzcholek(v, w1, w2); float3 ws = MMRuch(v.pos.xyz, v); o.uv = v.uv0 * _MainTex_ST.xy + _MainTex_ST.zw; o.w = float2(w1.w, RSztuka(rP0, _Wiatr.w * rSk, w2.w)); o.ws = ws; o.cs = TransformWorldToHClip(ws); o.teraz = mul(_NonJitteredViewProjMatrix, float4(ws, 1.)).xyw;
    rCzas = _LastTimeParameters.x; float3 wp = MMRuch(v.pos.xyz, v); o.przed = mul(_PrevViewProjMatrix, float4(wp, 1.)).xyw; return o;
}
float4 RuchFrag(RRuch i) : SV_Target
{
    [branch] if (_AlphaClip > .5) clip(RKrycie(i.uv, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * _Color.a) - .5); RPrzejscie(i.w.x, i.cs); RPrzyKamerze(i.ws, i.cs, i.w.y); float2 r = i.teraz.xy / i.teraz.z - i.przed.xy / i.przed.z;
    #if UNITY_UV_STARTS_AT_TOP
    r.y = -r.y;
    #endif
    return float4(r * .5, 0., 0.);
}
#endif
#endif
