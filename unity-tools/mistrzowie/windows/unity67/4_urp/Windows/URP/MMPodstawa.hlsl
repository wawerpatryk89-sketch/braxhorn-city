#ifndef MM_PODSTAWA_INCLUDED
#define MM_PODSTAWA_INCLUDED
// WSPÓLNA PODSTAWA SHADERÓW MIASTA NA URP 17.7 (Unity 6.7).
// Shader podaje tylko powierzchnię: void MMPowierzchnia(MMDane d, inout MMPow s). Słońce, cienie, lampy, odbicia, światło odbite i mgłę liczy URP.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"

// WILGOTNA MGIEŁKA W DŻUNGLI (właściciel 28.12.2026, 17:33, zdjęcie lamparta w mokrym lesie): z bliska obraz jest czysty i ciemny, dalej między pniami wisi powietrze. xyz = barwa, w = gęstość; poza lasem 0.
float4 _BraxMglaLasu;
float3 BraxMgielka(float3 c, float3 ws)
{
    [branch] if (_BraxMglaLasu.w < 1e-6) return c; float ge = saturate((_BraxMglaLasu.w - .009) * 38.), d = max(0., distance(ws, _WorldSpaceCameraPos) - lerp(11., 6., ge)), g = 1. - exp(-d * _BraxMglaLasu.w * lerp(1.15, .45, saturate((ws.y - _WorldSpaceCameraPos.y) * .06)));
    return lerp(c, _BraxMglaLasu.xyz, min(g, lerp(.62, .84, ge)));      // rano gęsto (właściciel 28.12, 17:50)
}
// PRZEJŚCIE MIĘDZY MAPAMI CIENIA (właściciel 28.12.2026, 23:42: „światło przede mną się włącza”): granica między dokładną a zgrubną mapą szła przed graczem jak linia. W ostatniej ćwiartce zasięgu piksele dzielą się szumem między obie mapy, wygładzanie obrazu robi z tego łagodne przejście.
float4 BraxCienWsp(float3 ws, bool przezr, float2 px)
{
    if (_MAIN_LIGHT_SHADOWS_SCREEN && !przezr) return TransformWorldToShadowCoord(ws, przezr); if (!_MAIN_LIGHT_SHADOWS_CASCADE) return TransformWorldToShadowCoord(ws, przezr);      // słowa kluczowe URP bywają stałymi, nie makrami: sprawdzane tak samo jak w Shadows.hlsl
    float3 d0 = ws - _CascadeShadowSplitSpheres0.xyz, d1 = ws - _CascadeShadowSplitSpheres1.xyz, d2 = ws - _CascadeShadowSplitSpheres2.xyz, d3 = ws - _CascadeShadowSplitSpheres3.xyz; float4 od = float4(dot(d0, d0), dot(d1, d1), dot(d2, d2), dot(d3, d3)) / max(_CascadeShadowSplitSphereRadii, 1e-4);
    int c = od.x < 1. ? 0 : od.y < 1. ? 1 : od.z < 1. ? 2 : 3; float n = InterleavedGradientNoise(px, (int)(frac(_Time.y * .9375) * 64.)), r = c == 0 ? od.x : c == 1 ? od.y : od.z, nast = c == 0 ? od.y : c == 1 ? od.z : od.w;
    if (c < 3 && r > lerp(.56, 1., n) && nast < .97) c++;
    if (od.w >= 1. && c == 3) return TransformWorldToShadowCoord(ws, przezr);
    return float4(mul(_MainLightWorldToShadow[c], float4(ws, 1.)).xyz, 1.);
}
struct MMWierz
{
    float4 pos : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT;
    float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; float4 zap3 : TEXCOORD3; float4 zap7 : TEXCOORD7; float4 kol : COLOR;
#ifdef MM_WEKTORY
    float3 stara : TEXCOORD4;      // miejsce wierzchołka klatkę wcześniej (postacie na kościach)
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct MMDane      // co shader dostaje w punkcie
{
    float4 uv;     // xy: zestaw 0, zw: zestaw 1
    float3 ws, wid; float3 n; float4 t; float4 kol; float2 zap;   // zap: zapisane światło (x słońce, y niebo)
    bool przod;
#ifdef MM_WLASNE
    float4 wl1, wl2;                               // własne wartości z wierzchołka
#endif
};
struct MMPow       // co shader oddaje
{
    float3 albedo, n, emisja, f0; float alfa, metal, gladkosc, zaciem, ciecie;   // ciecie < 0 = dziura
    float lakier, lakierGl;                                                       // bezbarwny lakier na wierzchu (auta)
    float tafla;                                                                  // szyba wieży: 1 = szkło, w którym odbija się prawdziwe niebo
    float przeswit, owiniecie;                                                    // liście i tkaniny: światło przechodzące pod słońce, miękkie przejście cienia
};
float MMPow5(float v) { float s = v * v; return s * s * v; }
MMPow MMPusta(MMDane d) { MMPow s; s.albedo = 1; s.n = d.n; s.emisja = 0; s.f0 = .04; s.alfa = 1; s.metal = 0; s.gladkosc = .3; s.zaciem = 1; s.ciecie = 1; s.lakier = 0; s.lakierGl = 0; s.przeswit = 0; s.owiniecie = 0; s.tafla = 0; return s; }

// miasto ma światło nieba zapisane w wierzchołkach (uv3 albo uv7, znacznik 2718)
float2 MMZapis(float4 a, float4 b)
{
    float ma = step(abs(a.w - 2718.), .1) * step(.99, a.z), mb = step(abs(b.w - 2718.), .1) * step(.99, b.z); return lerp(lerp(float2(1., 1.), a.xy, ma), b.xy, mb);
}
float2 MMUV(float4 uv, float4 st, float2 obrot, float zestaw) { float2 p = lerp(uv.xy, uv.zw, saturate(zestaw)); return float2(p.x * st.x + p.y * obrot.y, p.x * obrot.x + p.y * st.y) + st.zw; }
// normalna z mapy; gdy siatka nie ma stycznych, układ liczony z pochodnych
float3 MMNormalna(MMDane d, float3 nTS, float2 uvN, bool zeStycznych)
{
    float3 n = normalize(d.n), t = d.t.xyz, b;
    if (zeStycznych && dot(t, t) > .1 && abs(d.t.w) > .1) { t = normalize(t - n * dot(n, t)); b = cross(n, t) * d.t.w; }
    else
    {
        float3 dx = ddx(d.ws), dy = ddy(d.ws); float2 ux = ddx(uvN), uy = ddy(uvN); float3 dyP = cross(dy, n), dxP = cross(n, dx); float3 tF = dyP * ux.x + dxP * uy.x, bF = dyP * ux.y + dxP * uy.y;
        float3 aT = abs(tF), aB = abs(bF); float naj = max(max(max(aT.x, aT.y), max(aT.z, aB.x)), max(aB.y, aB.z)), inv = naj > 0. ? 1. / naj : 0.; tF *= inv; bF *= inv; float sk = rsqrt(max(max(dot(tF, tF), dot(bF, bF)), 1.)); t = tF * sk; b = bF * sk;
    }
    return normalize(t * nTS.x + b * nTS.y + n * nTS.z) * (d.przod ? 1. : -1.);
}
// szron świetlny: z daleka drobne normalne nie iskrzą, tylko rozmywają połysk
float MMBezIskier(float gl, float3 n) { float3 dx = ddx(n), dy = ddy(n); float w = min(.18, .5 * (dot(dx, dx) + dot(dy, dy))); float r = 1. - gl; return 1. - sqrt(saturate(r * r + w)); }
// pogoda, noc i wiatr: jedne dla całego miasta (BraxPogodaMM, BraxNocMM)
#include "Assets/Windows/Niebo/BraxNoc.cginc"
#include "Assets/Windows/Niebo/BraxWiatr.cginc"
#ifdef MM_WIATR
#define MM_WLASNY_RUCH
float3 MMRuch(float3 ws, MMWierz v) { float4x4 m = GetObjectToWorldMatrix(); return ws + BraxUgiecie(ws, float3(m._m03, m._m13, m._m23)); }      // drzewa, krzewy: pień stoi, gałęzie i liście falują
#endif
// deszcz na powierzchni: ciemniej, gładziej, kałuże; pod dachem sucho
float MMPogoda(MMDane d, inout MMPow p) { half3 al = p.albedo, nn = p.n; half ro = 1. - p.gladkosc; float m = BraxMokro(d.ws, d.zap.y, al, ro, nn); p.albedo = al; p.gladkosc = 1. - ro; p.n = nn; return m; }
// (szorstkie rzeczy, jak trawa, nie mogą tak odbijać, bo wyglądały jak pod śniegiem: właściciel 26.12, 03:49)
// mokra powierzchnia odbija całe szare niebo, nie tylko to, co stoi przed nią: bez tego bruk w ulewie robił się czarnym lustrem
float3 MMNieboWodne(float3 ws, float3 wid, float3 n, float gladkosc)
{
    float3 r = reflect(-wid, n); float f = .02 + max(gladkosc * .72 - .16, 0.) * pow(1. - saturate(dot(n, wid)), 5.), y = saturate(r.y);
    float3 dz = lerp(float3(.60, .65, .70), float3(.40, .44, .50), y) * _BraxNiebo.x, nc = BraxNocneNiebo(float3(r.x, y, r.z)); return (lerp(dz, nc, _BraxNiebo.y) + _BraxBlysk.x * float3(.6, .66, .9)) * (f * lerp(.12, 1., BraxOtwarteNiebo(ws, r)));
}
#ifndef MM_WLASNY_RUCH
float3 MMRuch(float3 ws, MMWierz v) { return ws; }      // wiatr, fale: shader może podać swój
#endif
#endif
