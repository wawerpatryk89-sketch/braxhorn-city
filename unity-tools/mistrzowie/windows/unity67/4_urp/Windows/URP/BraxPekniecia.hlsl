#ifndef BRAX_PEKNIECIA
#define BRAX_PEKNIECIA
// SPĘKANIA SKAŁY (właściciel 28.12.2026, 22:09: „skałki bardziej realistyczne”): lita ściana dzieli się na nieregularne bloki, każdy trochę inaczej ustawiony do słońca i trochę innej barwy, a między nimi biegną ciemne szczeliny.
// Trójwymiarowe, więc na żadnej ścianie nic się nie rozciąga. Liczone tylko blisko kamery.
float3 BPekH(float3 p) { p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }
// x: odległość od szczeliny (0 na szczelinie), yzw: stała losowa bloku
float4 BPekniecia(float3 p)
{
    float3 i = floor(p), f = p - i; float a = 9., b = 9.; float3 id = 0.; [loop] for (int x = -1; x <= 1; x++) [loop] for (int y = -1; y <= 1; y++) [loop] for (int z = -1; z <= 1; z++) { float3 g = float3(x, y, z), h = BPekH(i + g), d = g + h * .86 + .07 - f; float q = dot(d, d); if (q < a) { b = a; a = q; id = h; } else if (q < b) b = q; } return float4(sqrt(b) - sqrt(a), id);
}
// k barwa, n odchylenie normalnej, ao; ws w jednostkach gry, odl do kamery. Kształt dobrany na obrazie próbnym: skośne warstwy, kanciaste płyty z poszarpanym brzegiem, szczeliny tylko miejscami
void BSpekaj(float3 ws, float odl, float moc, inout float3 k, inout float3 n, inout float ao)
{
    [branch] if (odl > 70. || moc < .02) return; float bl = moc * smoothstep(70., 34., odl);
    float f1 = BraxSzum(ws.xy * .55 + ws.z * .3), f2 = BraxSzum(ws.yz * .55 + ws.x * .3 + float2(7., 0.)), f3 = BraxSzum(float2(ws.x * 3.1, ws.y * 3.7) + ws.z * 2.), f4 = BraxSzum(float2(ws.x * 9.7, ws.y * 11.) + ws.z * 5.), f5 = BraxSzum(float2(ws.y * 3.3 + ws.x * 1.9, ws.x * 2.9 - ws.z * 3.));
    float3 w = ws + float3((f1 - .5) * .7 + (f3 - .5) * .26 + (f4 - .5) * .10, (f2 - .5) * .5 + (f5 - .5) * .22 + (f4 - .5) * .08, (f3 - .5) * .3); w.y += dot(ws.xz, float2(.31, .17));
    float g = smoothstep(.42, .72, BraxSzum(float2(ws.x * .33 + ws.y * .41 + 3.1, ws.z * .30 + ws.y * .37 - ws.x * .2)) * .7 + f3 * .3); float4 d = BPekniecia(w * float3(.42, 1.05, .42)); float s1 = smoothstep(0., .05 + .10 * f5, d.x);
    n += (d.yzw - .5) * float3(.72, .80, .72) * bl; k *= lerp(1., lerp(.88, 1.10, d.y) * lerp(float3(1.04, 1., .94), float3(.96, 1., 1.04), d.z), bl); float c = lerp(1., lerp(.28, 1., s1), g * bl); k *= c; ao *= c;
    [branch] if (odl < 24.) { float b2 = bl * smoothstep(24., 11., odl); float4 e = BPekniecia(w * float3(1.3, 3.1, 1.3) + 17.); n += (e.yzw - .5) * float3(.46, .52, .46) * b2; float g2 = smoothstep(.55, .8, f4 * .5 + f3 * .5), c2 = lerp(1., lerp(.5, 1., smoothstep(0., .14, e.x)), g2 * b2); k *= c2; ao *= c2; }
}
#endif
