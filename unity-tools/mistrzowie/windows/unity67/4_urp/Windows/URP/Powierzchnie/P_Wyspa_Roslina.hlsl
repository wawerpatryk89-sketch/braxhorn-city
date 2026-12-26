#ifndef MM_WYSPA_ROSLINA
#define MM_WYSPA_ROSLINA
// ROŚLINY WYSPY (właściciel 26.12, 20:16: „żadna roślina nie ma stać jak słup”): pień, gałęzie, liście i trawa ruszają się zawsze, mocniej przy wietrze; trawa ugina się pod nogami.
#define MM_PRZESWIT
#define MM_CIECIE
#define MM_WLASNY_RUCH
#include "Assets/Windows/URP/MMPodstawa.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_Orm); SAMPLER(sampler_Orm);
CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST, _MainTex_TexelSize, _Color;
    float4 _Srodek;      // środek korony w układzie modelu, w = promień
    float4 _Wiatr;       // pień, gałęzie, liść (m), wysokość rośliny (m)
    float _Cutoff, _AlphaClip, _Kula, _Szorstkosc, _Przeswit, _Trawa, _Relief, _Cull;
CBUFFER_END
float4 _BraxGraczWyspa;  // gdzie stoi gracz, w = 1 gdy jest

float3 MMRuch(float3 ws, MMWierz v)
{
    float4x4 m = GetObjectToWorldMatrix(); float3 p0 = float3(m._m03, m._m13, m._m23), r = ws - p0; float sk = max(length(float3(m._m01, m._m11, m._m21)), 1e-3), H = max(_Wiatr.w * sk, .15), h = saturate(r.y / H), t = _Time.y;
    float2 k = _BraxWiatr.zw; k = dot(k, k) > .01 ? normalize(k) : float2(.8, .6); float2 bok = float2(-k.y, k.x);
    float w = max(_BraxPogoda.z, .26), faza = dot(p0.xz, float2(.37, .23)), pod = BraxSzum(p0.xz * .022 - k * _BraxWiatrT.y * .022), sila = w * (.30 + 1.1 * pod);
    if (_Trawa > .5)
    {
        // łan: podmuch biegnie po trawie falą, a każde źdźbło drży osobno
        float fala = BraxSzum(ws.xz * .11 - k * (t * 1.35 + _BraxWiatrT.y * .06)), g = pow(h, 1.6) * H, dr = sin(t * 3.7 + dot(ws.xz, float2(2.7, 3.9)) + faza) * .6 + sin(t * 6.1 + dot(ws, float3(5.1, 1.7, 4.3))) * .4;
        float2 o = k * (g * (w * (.10 + .62 * fala * fala) + .25 * sila)) + bok * (g * w * .12 * dr) + k * (g * w * .10 * dr);
        if (_BraxGraczWyspa.w > .5) { float2 d = p0.xz - _BraxGraczWyspa.xz; float dl = length(d), p = saturate(1. - dl / 1.15) * step(abs(p0.y - _BraxGraczWyspa.y), 1.6); o += (dl > .05 ? d / dl : k) * (p * g * .95); ws.y -= p * h * H * .45; }
        ws.xz += o; ws.y -= dot(o, o) / max(H, .2) * .5 * h; return ws;
    }
    float ram = length(r.xz), s = h * h; float2 o = k * (sila * _Wiatr.x * H * s * (.55 + .45 * sin(t * 1.15 + faza))) + bok * (sila * _Wiatr.x * H * s * .45 * sin(t * .87 + faza * 1.7));
    float g = saturate(ram / max(H * .34, .2)); g = g * g * (3. - 2. * g) * smoothstep(.05, .35, h); float f2 = faza + dot(r, float3(.31, .23, .37)) * (7. / H); float A = _Wiatr.y * H * g * sila;
    float3 b = float3(0., (sin(t * 1.75 + f2) * .75 + sin(t * 2.9 + f2 * 1.9) * .35) * A, 0.); b.xz = k * (sin(t * 1.45 + f2 * 1.3) * A * .7 + A * .35) + bok * (sin(t * 1.95 + f2 * .8) * A * .55);
    float3 l = _Wiatr.z * (.30 + 1.6 * sila) * float3(sin(t * 4.7 + dot(ws, float3(2.9, 2.1, 1.6))), .8 * sin(t * 5.6 + dot(ws, float3(-1.7, 2.6, 2.3))), cos(t * 4.2 + dot(ws, float3(1.9, -2.2, 2.7))));
    ws.xz += o; ws.y -= dot(o, o) / H * .5; return ws + b + l * smoothstep(.02, .2, h);
}
float RKrycie(float2 uv, float a)
{
    // z daleka liście nie znikają: krycie rośnie z odległością, brzeg liścia zawsze ostry
    float2 p = uv * _MainTex_TexelSize.zw; float lod = max(0., .5 * log2(max(max(dot(ddx(p), ddx(p)), dot(ddy(p), ddy(p))), 1e-8))); a *= 1. + lod * .22; return (a - _Cutoff) / max(fwidth(a), 1e-3) * .5 + .5;
}
float MMCiecie(MMDane d)
{
    if (_AlphaClip < .5) return 1.; float2 uv = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; return RKrycie(uv, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a * _Color.a) - .5;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    float2 uv = d.uv.xy * _MainTex_ST.xy + _MainTex_ST.zw; float4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv); s.ciecie = _AlphaClip < .5 ? 1. : RKrycie(uv, c.a * _Color.a) - .5;
    float4x4 m = GetObjectToWorldMatrix(); float3 p0 = float3(m._m03, m._m13, m._m23); float hz = BraxHasz(p0.xz * 3.17), hq = BraxHasz(p0.zx * 1.71 + 9.);
    // każda sztuka ma trochę inny odcień i jasność, jak w prawdziwym lesie
    s.albedo = c.rgb * _Color.rgb; if (_AlphaClip > .5 || _Trawa > .5) s.albedo *= lerp(.80, 1.14, hz) * lerp(float3(1.06, 1., .82), float3(.93, 1., 1.05), hq);
    float3 n = normalize(d.n); 
    if (_Relief > .5) { float3 nt = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv).xyz * 2. - 1.; n = MMNormalna(d, normalize(nt), uv, true); } else if (!d.przod) n = -n;
    float h = saturate((d.ws.y - p0.y) / max(_Wiatr.w * length(float3(m._m01, m._m11, m._m21)), .1)); s.zaciem = 1.;
    if (_Kula > .01)
    {
        // korona świeci jak bryła, a nie jak tysiąc osobnych kartek: normalna od środka korony, w głębi ciemniej
        float3 sr = mul(m, float4(_Srodek.xyz, 1.)).xyz, k = d.ws - sr; float ra = max(_Srodek.w * length(float3(m._m00, m._m10, m._m20)), .1), od = length(k) / ra; float3 kn = normalize(k + float3(0., ra * .25, 0.)); n = normalize(lerp(n, kn, _Kula)); s.zaciem = lerp(.38, 1., smoothstep(.15, .95, od)) * lerp(.72, 1., smoothstep(-.6, .5, kn.y));
    }
    if (_Trawa > .5) { n = normalize(lerp(n, float3(0., 1., 0.), .72)); s.zaciem = lerp(.42, 1., smoothstep(0., .55, h)); s.albedo *= lerp(.62, 1.06, smoothstep(0., .8, h)); }
    s.n = n; float r = _Szorstkosc; if (_AlphaClip < .5 && _Trawa < .5) { float3 orm = SAMPLE_TEXTURE2D(_Orm, sampler_Orm, uv).rgb; r *= orm.g; s.zaciem *= orm.r; s.zaciem *= lerp(.55, 1., smoothstep(0., .06, h)); }
    s.gladkosc = 1. - clamp(r, .30, 1.); s.metal = 0.; s.f0 = .04; s.przeswit = _Przeswit; s.owiniecie = _Przeswit * .8;
}
#endif
