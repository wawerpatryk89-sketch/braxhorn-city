#ifndef MM_WYSPA_SKALA
#define MM_WYSPA_SKALA
// SKAŁY WYSPY (właściciel 28.12.2026, 18:32: „te skały też słabo wyglądają”): siatki klifów mają mało punktów i naciągnięte współrzędne, dlatego kamień idzie z położenia w świecie, z trzech stron naraz.
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/BraxPekniecia.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_ARM); SAMPLER(sampler_ARM);
CBUFFER_START(UnityPerMaterial)
    float4 _Color; float _Kafel, _Mech, _Relief, _Mokro;
CBUFFER_END
struct SSuma { float3 k, n, o; };
void SStrona(float2 uv, float2 dx, float2 dy, float w, float3 N, int os, inout SSuma s)
{
    if (w < .004) return; s.k += SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, dx, dy).rgb * w; s.o += SAMPLE_TEXTURE2D_GRAD(_ARM, sampler_ARM, uv, dx, dy).rgb * w;
    float2 t = (SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BumpMap, uv, dx, dy).xy * 2. - 1.); s.n += (os == 0 ? float3(0., t.y, t.x) : os == 1 ? float3(t.x, 0., t.y) : float3(t.x, t.y, 0.)) * w;
}
SSuma SKamien(float3 p, float3 px, float3 py, float3 b, float3 N)
{
    SSuma s = (SSuma)0; SStrona(p.zy, px.zy, py.zy, b.x, N, 0, s); SStrona(p.xz, px.xz, py.xz, b.y, N, 1, s); SStrona(p.xy, px.xy, py.xy, b.z, N, 2, s); return s;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    float3 N = normalize(d.n) * (d.przod ? 1. : -1.);
#if defined(MM_NORMALNE)
    s.n = N; s.gladkosc = .15; s.metal = 0.; s.zaciem = 1.; return;
#endif
    float3 px = ddx(d.ws), py = ddy(d.ws);
    // strona, z której pada kamień, idzie z prawdziwego nachylenia trójkąta: wygładzona normalna kłamała na rzadkiej siatce i tekstura rozciągała się w pasy (28.12.2026, 21:05)
    float3 Ng = normalize(cross(py, px)); Ng *= dot(Ng, N) < 0. ? -1. : 1.; float3 b = pow(abs(normalize(lerp(N, Ng, lerp(.12, .85, smoothstep(.93, .62, dot(N, Ng)))))), 4.); b /= b.x + b.y + b.z; float odl = distance(d.ws, _WorldSpaceCameraPos), z1 = BraxSzum(d.ws.xz * .045 + d.ws.y * .03), z2 = BraxSzum(d.ws.zx * .19 + d.ws.y * .13 + 5.);
    // warstwy skały lekko pofalowane, żeby kafel nie układał się w proste pasy
    float3 p = d.ws + float3(0., (z1 - .5) * 3.2 + (z2 - .5) * .7, 0.); float q = 1. / _Kafel; SSuma a = SKamien(p * q, px * q, py * q, b, N); float3 k = a.k, n = a.n * _Relief, o = a.o;
    // drugi raz ten sam kamień w innej skali: z daleka duże spękane ściany, z bliska ziarno i rysy pod ręką
    float3 sr = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, float2(.5, .5), 11.).rgb; { float g = q * .23; SSuma c = SKamien(p.zyx * g + .41, px.zyx * g, py.zyx * g, b.zyx, N.zyx); k *= lerp(1., clamp(c.k / max(sr, .02), .55, 1.6), .55); n += c.n.zyx * .55; }
    [branch] if (odl < 42.) { float g = q * 5.3, bl = saturate(1. - odl / 42.); SSuma c = SKamien(d.ws * g, px * g, py * g, b, N); k *= lerp(1., clamp(c.k / max(sr, .02), .45, 1.75), bl * .72); n += c.n * (1.15 * bl); o.r *= lerp(1., c.o.r, bl * .7); }
    BSpekaj(d.ws, odl, 1., k, n, o.r);
    s.zaciem = lerp(1., o.r, .85); k *= _Color.rgb * lerp(.80, 1.14, z1) * lerp(float3(1.05, 1., .94), float3(.95, 1., 1.04), z2); n -= N * dot(n, N); float3 nn = normalize(N + n);
    // mech i porosty: na półkach, w szczelinach i tam, gdzie woda spływa; ściana zostaje goła
    float dr = BraxSzum(d.ws.xz * 23. + d.ws.y * 19.) * .5 + BraxSzum(d.ws.zy * 61. + d.ws.x * 37.) * .5, me = smoothstep(.52, .70, nn.y * .46 + z2 * .34 + z1 * .24 + (1. - o.r) * .30 + (dr - .5) * .16 - .06) * _Mech; float3 zi = lerp(float3(.020, .034, .008), float3(.095, .125, .030), dr * .8 + z2 * .2); k = lerp(k, zi, me * .90); nn = normalize(lerp(nn, N, me * .5) + (dr - .5) * .25 * me);
    float por = smoothstep(.66, .80, BraxSzum(d.ws.xy * 1.7 + d.ws.z * 1.3)) * (1. - me) * .22; k = lerp(k, float3(.36, .37, .30), por);
    s.albedo = k; s.n = nn; s.metal = 0.; s.gladkosc = lerp(clamp((1. - o.g) * .6, .04, .32), .03, me); [branch] if (_Mokro > .01) { /* grota: woda sączy się po ścianie smugami, mokry kamień jest ciemniejszy i lekko błyszczy, reszta matowa */ float sm = smoothstep(.42, .74, BraxSzum(float2(d.ws.x * .9 + d.ws.z * .7, d.ws.y * .16 + z1)) * .7 + BraxSzum(d.ws.zx * .5 + d.ws.y * .2) * .4) * _Mokro; s.albedo *= lerp(.82, .48, sm); s.gladkosc = lerp(s.gladkosc, .62, sm); s.n = normalize(lerp(s.n, N, sm * .35)); } s.f0 = .04;
}
#endif
