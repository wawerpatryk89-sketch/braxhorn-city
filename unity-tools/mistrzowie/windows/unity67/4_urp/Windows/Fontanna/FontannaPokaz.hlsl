#ifndef FONTANNA_POKAZ
#define FONTANNA_POKAZ
#define G9 9.81
inline float FCzas() { return _Stoi > 0 ? _Stoi : _Time.y; }
inline float FHasz(float2 p) { float3 q = frac(float3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
inline float FSzum(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(FHasz(i), FHasz(i + float2(1, 0)), f.x), lerp(FHasz(i + float2(0, 1)), FHasz(i + 1), f.x), f.y); }
// POKAZ: czasy zaworów i barwy odczytane klatka po klatce z filmu właściciela (29.12.2026, 17:48). Grupy: 0 osiem małych strug dookoła, 1 łuki do środka, 2 walec, 3 słup, 4 i więcej: zawsze otwarte.
#define POKAZ_CYKL 44.0
static const float2 FZawory[24] = {
    float2(0, 13.3), float2(18.4, 21.4), float2(22.4, 25.4), float2(36.7, 39.8), float2(0, 0), float2(0, 0),
    float2(5.1, 8.1), float2(10.6, 14.4), float2(15.5, 16.3), float2(17.2, 18.2), float2(19.2, 27.1), float2(34.2, 39.1),
    float2(4.0, 6.9), float2(9.5, 13.3), float2(14.2, 27.0), float2(31.3, 38.9), float2(0, 0), float2(0, 0),
    float2(3.2, 6.3), float2(9.0, 12.9), float2(17.3, 19.1), float2(21.0, 23.2), float2(25.0, 27.6), float2(28.8, 39.6) };
float Zawor(int gr, float t)
{
    if (_Pokaz < .5 || gr > 3) return 1; float p = frac(t / POKAZ_CYKL) * POKAZ_CYKL, o = 0;
    [unroll] for (int i = 0; i < 6; i++) { float2 z = FZawory[gr * 6 + i]; if (z.y > z.x) o = max(o, saturate((p - z.x) / .16) * saturate((z.y - p) / .10)); } return o;
}
float3 FMiedzy(float3 a, float3 b, float p, float kiedy) { return lerp(a, b, smoothstep(kiedy - .12, kiedy + .12, p)); }
float3 BarwaLamp(int gr, float t)
{
    if (_Pokaz < .5) return float3(1, .93, .80); float p = frac(t / POKAZ_CYKL) * POKAZ_CYKL; float3 fiolet = float3(.58, .24, .95), koral = float3(1, .24, .25), zielen = float3(.24, 1, .26), blekit = float3(.22, .22, 1), morski = float3(.20, .86, .90), roz = float3(.95, .28, 1);
    float3 c = FMiedzy(fiolet, koral, p, 3.2); c = FMiedzy(c, zielen, p, 8.5); c = FMiedzy(c, blekit, p, 14.2); c = FMiedzy(c, morski, p, 17.1); c = FMiedzy(c, roz, p, 19.85); if (gr == 3) c = FMiedzy(c, blekit, p, 28.6); if (gr == 2) c = FMiedzy(c, morski, p, 30); return FMiedzy(c, fiolet, p, 42.5);
}
float MocLamp() { return lerp(.10, 1.5, saturate(_BraxLampyMoc)); }
#endif
