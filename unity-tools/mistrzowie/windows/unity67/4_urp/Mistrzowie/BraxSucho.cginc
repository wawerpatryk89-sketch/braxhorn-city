// SUCHE WNĘTRZE STATKU (właściciel, 27.12.2026, 22:39: morze stało na schodach statku i wisiało pod sufitem): morze nie rysuje się w obrysie kadłuba na linii wody.
// Obrys podaje BraxStatekMost: rufa i kierunek dziobu, długość, połowa szerokości w 64 miejscach. Do dwóch statków naraz.
#ifndef BRAX_SUCHO
#define BRAX_SUCHO
float4 _BraxSuchy[2]; float _BraxSuchyDl[2]; float _BraxSuchySz[128];
bool BraxSucho(float2 w)
{
    for (int s = 0; s < 2; s++)
    {
        float dl = _BraxSuchyDl[s]; if (dl <= 0) continue; float2 r = w - _BraxSuchy[s].xy, o = _BraxSuchy[s].zw; float u = dot(r, o) / dl; if (u <= 0 || u >= 1) continue;
        float k = u * 64 - .5; int a = clamp((int)floor(k), 0, 63), b = min(a + 1, 63); if (abs(dot(r, float2(-o.y, o.x))) < lerp(_BraxSuchySz[s * 64 + a], _BraxSuchySz[s * 64 + b], saturate(k - a)) - .06) return true;
    }
    return false;
}
#endif
