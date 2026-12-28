#ifndef BRAX_NOC_INCLUDED
#define BRAX_NOC_INCLUDED
// NOC I POGODA NA KOMPUTERZE (Windows). Latarnie całego miasta leżą w siatce 16 × 16 m i każdy piksel liczy te ze swojej kratki:
// nic nie zapala się przed graczem i nie ma granicy czterech świateł na obiekt. Reflektory aut idą osobno (najbliższe 24).
// Bez skryptu BraxNocMM wszystkie liczby są zerowe i cieniowanie zostaje takie jak wcześniej.
float4 _BraxPogoda;      // zachmurzenie, deszcz, wiatr, mokro (0..1)
float4 _BraxWiatr;       // przesunięcie chmur x, z (m), kierunek wiatru x, z
float4 _BraxZorza;       // prawdziwy kierunek słońca (w = 1: ustawiony); _MM127Slonce wskazuje w nocy księżyc
float4 _BraxKsiezyc;     // kierunek księżyca, w = siła
float4 _BraxBlysk;       // x: błyskawica 0..1, yz: w którą stronę świata uderzyła
float4 _BraxNiebo;       // x: jasność zachmurzonego nieba, y: noc
#if defined(SHADER_API_D3D11)
#define BRAX_SIATKA 1
Texture2D<float4> _BraxLampy, _BraxSiatka, _BraxDach;
float4 _BraxSiatkaPar;   // początek x, z, 1 / kratka, liczba kratek w boku (0 = brak lamp)
float4 _BraxDachPar;     // środek x, z, 1 / kratka, liczba kratek w boku
float4 _BraxReflPoz[24], _BraxReflKier[24]; float _BraxReflIle;
float _BraxLampyMoc;
Texture2D<float4> _BraxChmuryFoto; SamplerState brax_linear_repeatU_clampV_sampler; float4 _BraxFoto;      // x: jest, y: obrót (0..1), z: jasność
#endif

// Powierzchnie leżące w tej samej płaszczyźnie migotały, bo karta losowo wybierała wierzch. Każda dostaje poziom i sama głębia (nie obraz) przesuwa się o kilka milimetrów.
inline float BraxWarstwa(float3 wp, float4 cs, float poziom)
{
    if (poziom == 0) return cs.z; float3 dk = _WorldSpaceCameraPos - wp; float d = length(dk); if (d < .2) return cs.z;
    float4 q = mul(UNITY_MATRIX_VP, float4(wp + dk / d * (poziom * (.0035 + d * .00013)), 1)); return q.z / q.w * cs.w;
}
inline float BraxHasz(float2 p) { float3 q = frac(float3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
inline float BraxSzum(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(BraxHasz(i), BraxHasz(i + float2(1,0)), f.x), lerp(BraxHasz(i + float2(0,1)), BraxHasz(i + 1), f.x), f.y); }

#ifdef BRAX_SIATKA
// jedna lampa: to samo tłumienie co lampy wnętrz, światło głównie w dół; połysk GGX
inline float3 BraxJedna(float3 doL, float zasieg, float3 kolor, float3 n, float3 v, float3 dyf, float3 f0, float r)
{
    float d2 = max(dot(doL, doL), .04), a0 = 25 / (zasieg * zasieg); float3 l = doL * rsqrt(d2);
    float q = d2 / (zasieg * zasieg), tl = saturate(1 - q * q) / (1 + d2 * a0), nl = saturate(dot(n, l)); if (tl * nl <= 0) return 0;
    float3 h = normalize(l + v); float nh = saturate(dot(n, h)), vh = saturate(dot(v, h)), nv = max(saturate(dot(n, v)), .05), a = r * r, a2 = a * a, m = nh * nh * (a2 - 1) + 1;
    float D = a2 / max(3.14159 * m * m, 1e-5), k = (r + 1) * (r + 1) * .125, G = 1 / ((nl * (1 - k) + k) * (nv * (1 - k) + k) * 4); float3 F = f0 + (1 - f0) * pow(1 - vh, 5);
    return (dyf + F * min(D * G, 40) * 3.14159) * kolor * (tl * nl);
}
// dyf = barwa rozproszona (albedo · (1 – metal))
inline float3 BraxLampyMiasta(float3 wp, float3 n, float3 v, float3 dyf, float3 f0, float r)
{
    float3 s = 0;
    if (_BraxLampyMoc > .001 && _BraxSiatkaPar.w > .5)
    {
        int2 c = (int2)floor((wp.xz - _BraxSiatkaPar.xy) * _BraxSiatkaPar.z); int b = (int)_BraxSiatkaPar.w;
        if (all(c >= 0) && all(c < b))
        {
            [loop] for (int t = 0; t < 3; t++)
            {
                float4 ix = _BraxSiatka.Load(int3(c.x * 3 + t, c.y, 0));
                [loop] for (int q = 0; q < 4; q++)
                {
                    int nr = (int)(ix[q] + .5) - 1; if (nr < 0) break;
                    int3 u = int3((nr & 511) * 2, nr >> 9, 0); float4 p = _BraxLampy.Load(u), k = _BraxLampy.Load(u + int3(1, 0, 0));
                    float3 doL = p.xyz - wp; float stozek = lerp(.12, 1, smoothstep(-.05, .35, doL.y * rsqrt(max(dot(doL, doL), 1e-3))));
                    s += BraxJedna(doL, p.w, k.rgb * stozek * _BraxLampyMoc, n, v, dyf, f0, r);
                }
                if (ix.w < .5) break;
            }
        }
    }
    [loop] for (int i = 0; i < (int)_BraxReflIle; i++)
    {
        float3 doL = _BraxReflPoz[i].xyz - wp; float z = _BraxReflPoz[i].w; if (dot(doL, doL) > z * z) continue;
        float c = dot(-normalize(doL), _BraxReflKier[i].xyz); float st = smoothstep(.80, .965, c); if (st <= 0) continue;
        s += BraxJedna(doL, z, float3(1, .95, .86) * (_BraxReflKier[i].w * st), n, v, dyf, f0, r);
    }
    return s;
}
// wysokość dachu nad punktem (siatka promieni 48 × 48 m wokół kamery); poza nią -1e4
inline float BraxDach(float3 wp)
{
    float b = _BraxDachPar.w; if (b < .5) return -1e4; float2 d = abs(wp.xz - _BraxDachPar.xy) * _BraxDachPar.z; if (max(d.x, d.y) > b * .5 - 1) return -1e4;
    int2 c = (int2)floor(wp.xz * _BraxDachPar.z); int m = (int)b; c = ((c % m) + m) % m; return _BraxDach.Load(int3(c, 0)).r;
}
// ile dachu jest nad punktem: 0 = pod gołym niebem, 1 = pod dachem, z miękką granicą
inline float BraxPodDachem(float3 wp, float zapas)
{
    float b = _BraxDachPar.w; if (b < .5) return 0; float2 q = wp.xz * _BraxDachPar.z - .5, f = frac(q); float s = 0; f = f * f * (3 - 2 * f);
    [unroll] for (int k = 0; k < 4; k++) { int2 o = int2(k & 1, k >> 1); float2 c = floor(q) + o + .5; float w = (o.x ? f.x : 1 - f.x) * (o.y ? f.y : 1 - f.y); s += w * step(wp.y + zapas, BraxDach(float3(c.x / _BraxDachPar.z, 0, c.y / _BraxDachPar.z))); } return s;
}
// czy promień odbicia trafia w budynek (mapa dachów wokół kamery): kałuża pod areną odbija arenę, a nie jasne niebo
inline float BraxOtwarteNiebo(float3 wp, float3 r)
{
    if (_BraxDachPar.w < .5) return 1; float o = 1; float2 k = normalize(r.xz + 1e-5); float st = r.y / max(length(r.xz), .05); static const float t[6] = { 1.2, 2.8, 5.5, 9, 14, 21 };
    [loop] for (int i = 0; i < 6; i++) { float3 p = float3(wp.x + k.x * t[i], wp.y + st * t[i] + .3, wp.z + k.y * t[i]); float d = BraxDach(p); if (d > p.y) { o = 0; break; } } return o;
}
// kręgi od kropel: gęste i drobne, przesuwają samą normalną, więc światło lamp i nieba rozbija się w iskierki
inline float2 BraxKregi(float2 p, float t0)
{
    float2 q = floor(p), f = frac(p) - .5, s = 0; float h = BraxHasz(q), t = frac(t0 + h * 7.3), nr = floor(t0 + h * 7.3); float2 o = (float2(BraxHasz(q + nr * 3.1), BraxHasz(q.yx + nr * 5.7)) - .5) * .5; f -= o; float d = length(f);
    s = f / max(d, 1e-3) * (sin((d - t * .42) * 60) * exp(-abs(d - t * .42) * 26) * (1 - t)); return s;
}
// mokra nawierzchnia: ciemniejsza i gładsza, w zagłębieniach kałuże, w piasku i trawie bez kałuż; zwraca, jak bardzo jest mokro
inline float BraxMokro(float3 wp, float niebo, inout half3 albedo, inout half r, inout half3 n)
{
    float m = _BraxPogoda.w; if (m < .01) return 0; m *= smoothstep(.35, .75, niebo); m *= 1 - BraxPodDachem(wp, 2.2); if (m < .01) return 0;
    float plask = smoothstep(.75, .97, n.y), szum = BraxSzum(wp.xz * .22) * .65 + BraxSzum(wp.xz * .9) * .35, trawa = smoothstep(.02, .10, albedo.g - max(albedo.r, albedo.b)), piach = smoothstep(.05, .11, albedo.r - albedo.b) * smoothstep(.10, .25, albedo.r), kaluza = plask * (1 - trawa) * (1 - piach) * smoothstep(.56, .70, szum) * smoothstep(.35, .9, m);
    albedo *= lerp(1, lerp(.68, .55, kaluza), m * lerp(.5, 1, plask)); float dal = distance(_WorldSpaceCameraPos, wp), deszcz = _BraxPogoda.y, blisko = 1 - smoothstep(7, 20, dal);
    r = lerp(r, lerp(max(r * .62, .24), .05 + .05 * deszcz * (1 - blisko), kaluza), m * lerp(.4, 1, plask) * (1 - .8 * trawa) * (1 - .7 * piach));
    float3 g = float3(0, 1, 0); float mok = m * plask * (1 - trawa) * (1 - piach);
    if (deszcz > .02 && blisko > .01 && mok > .01) { float2 fala = BraxKregi(wp.xz * 9, _Time.y * 2.3) + BraxKregi(wp.xz * 14 + 3.7, _Time.y * 2.9) * .7; if (deszcz > .5) fala += BraxKregi(wp.xz * 21 + 8.1, _Time.y * 3.3) * .5; fala *= blisko * lerp(.35, 1, deszcz); g.xz += fala * .55; n.xz += fala * (.16 * mok * (1 - kaluza)); }
    n = normalize(lerp(n, normalize(g), kaluza)); return m * lerp(.25, 1, plask) * (1 - trawa) * (1 - .8 * piach);
}
#else
inline float3 BraxLampyMiasta(float3 wp, float3 n, float3 v, float3 dyf, float3 f0, float r) { return 0; }
inline float BraxMokro(float3 wp, float niebo, inout half3 albedo, inout half r, inout half3 n) { return 0; }
#endif

// ------------ niebo: gradient nocy i chmury (te same dla nieba, morza i szyb) ------------
inline float3 BraxNocneNiebo(float3 d)
{
    float y = saturate(d.y); float3 c = lerp(float3(.030, .052, .118), float3(.0055, .0105, .034), pow(y, .42));
    c += float3(.060, .036, .018) * exp(-y * 9);                                           // łuna miasta przy horyzoncie
    float s = saturate(dot(d, _BraxKsiezyc.xyz)); return c + float3(.10, .13, .20) * (pow(s, 14) * .25 + pow(s, 180) * .8) * _BraxKsiezyc.w * (1 - .8 * _BraxPogoda.x);
}
inline float BraxGestosc(float2 p, int okt)
{
    float s = 0, a = .5; float2x2 m = float2x2(1.6, 1.2, -1.2, 1.6); p += BraxSzum(p * .5) * .6;
    [loop] for (int i = 0; i < okt; i++) { s += a * BraxSzum(p); p = mul(m, p) + 7.3; a *= .5; } return s;
}
// czyste niebo bez zdjęcia: głęboki błękit w górze, jasny pas przy horyzoncie, ciepła poświata wokół słońca (właściciel 26.12, 04:38: „ładniejszą pogodę, mniej chmurek, słońce”)
float4 _BraxWyspa;      // x = 1 na wyspie zwierząt: głębszy błękit i białe, kłębiaste chmury jak na zdjęciach kolegi
inline float3 BraxCzysteNiebo(float3 d, float3 slonce)
{
    float y = saturate(d.y), s = saturate(dot(d, slonce)); float3 c = lerp(float3(.70, .81, .90), float3(.30, .52, .84), 1 - exp(-y * 5.2)); c = lerp(c, float3(.105, .245, .585), smoothstep(.12, 1, y)); if (_BraxWyspa.x > .5) c = lerp(float3(.40, .54, .74), lerp(float3(.105, .250, .560), float3(.040, .125, .385), smoothstep(.10, .95, y)), 1 - exp(-y * 6.5));
    return c + float3(1, .93, .80) * (pow(s, 5) * .07 + pow(s, 32) * .16) * smoothstep(-.02, .1, slonce.y) + float3(.10, .08, .05) * exp(-y * 14) * (.4 + .6 * pow(s, 3));
}
// tęcza: łuk 42° wokół punktu naprzeciw słońca, czerwień na zewnątrz, wewnątrz niebo odrobinę jaśniejsze, wyżej słaby drugi łuk z odwróconymi barwami (_BraxNiebo.z = siła po deszczu)
inline float3 BraxPasmo(float3 x) { return exp(-x * x); }
inline float3 BraxTecza(float3 d, float3 slonce)
{
    if (_BraxNiebo.z < .01 || slonce.y > .66 || d.y < -.05) return 0; float k = degrees(acos(clamp(dot(d, -slonce), -1, 1))); float a = (k - 40.2) / 2.4, b = (53.8 - k) / 3.4; float3 t = float3(a, a, a), c;
    c = BraxPasmo((t - float3(.86, .55, .22)) / float3(.20, .21, .20)) + float3(.30, 0, 0) * BraxPasmo(((a - .05) / .10).xxx); float3 c2 = BraxPasmo((b.xxx - float3(.86, .55, .22)) / float3(.24, .25, .24)) * .28;
    return (c + c2 + .10 * smoothstep(41, 30, k)) * _BraxNiebo.z * smoothstep(-.02, .06, d.y + .02) * (.35 + .65 * BraxSzum(d.xz * 3 + 5));
}
// kłębiaste chmury dobrej pogody (cumulusy) widziane z boku: płaska podstawa, białe głowy z okrągłych kłębów, cień od spodu, jak na zdjęciach kolegi z wyspy. rgb już pomnożone przez krycie
inline void BraxKleby(float3 d, float ile, float2 wys, float2 wiel, float prog, float zi, float3 L, float3 ciemna, float3 jasna, inout float4 o)
{
    float az = atan2(d.x, d.z), el = asin(clamp(d.y, -1, 1)), ws = 6.2831853 / ile, a = az / ws + _Time.y * .0011 + 40; float3 ww = float3(dot(L.xz, float2(cos(az), -sin(az))), L.y, max(-dot(L, d), .30));
    [loop] for (int i = 0; i < 3; i++)
    {
        float id = floor(a) + (i == 2 ? 1 : -i), m = fmod(id, ile) * 3.1 + zi; if (BraxHasz(float2(m, zi * 1.7)) < prog) continue;
        float R = lerp(wiel.x, wiel.y, BraxHasz(float2(m, 21.9 + zi * 1.7))), el0 = lerp(wys.x, wys.y, BraxHasz(float2(m, 14.6 + zi * 1.7))), sr = id + .5 + (BraxHasz(float2(m, 7.3 + zi * 1.7)) - .5) * .7; float2 p = float2((a - sr) * ws * cos(el0), el - el0) / R; if (abs(p.x) > 1.35 || abs(p.y - .25) > 1) continue;
        float s = BraxHasz(float2(m, 36.5 + zi * 1.7)) * 31; float2 q = p; p += (float2(BraxSzum(q * 3.2 + float2(s, zi)), BraxSzum(q * 3.2 + float2(s + 9, 5))) - .5) * float2(.20, .16) + (float2(BraxSzum(q * 8 + float2(s, 3)), BraxSzum(q * 8 + float2(s + 4, 7))) - .5) * .10 + (float2(BraxSzum(q * 19 + float2(s, 3)), BraxSzum(q * 19 + float2(s + 4, 7))) - .5) * .05;
        float su = 0, H = -1; float3 n = 0;
        [loop] for (int j = 0; j < 8; j++)
        {
            float2 k = float2(m + j * 13.7, j * 2.3); float cx = ((j + .5) / 8 * 2 - 1) * .86 + (BraxHasz(k + float2(0, 5.1)) - .5) * .22, e = saturate(1 - cx * cx), r = .13 + .27 * e * (.45 + .55 * BraxHasz(k + float2(0, 10.2))); float2 v = p - float2(cx, r * .30 + e * BraxHasz(k + float2(0, 15.3)) * .34);
            float h = 1 - dot(v, v) / (r * r), z = sqrt(saturate(h)), w = exp(clamp(26 * (z * r + min(h, 0) * .25), -40, 20)); su += w; n += w * float3(v / r, z); H = max(H, h * r * 4);
        }
        n /= su; H -= saturate(-p.y) * 7; H += (BraxSzum(q * 34 + s) - .5) * .22 * saturate(1.2 - H); float k = smoothstep(0, .42, H) * smoothstep(.02, .12, d.y); if (k < .003) continue;
        float gora = saturate(p.y / .55), lit = saturate(.40 + .55 * dot(n, ww)) * (.62 + .38 * gora) + .10 * gora; float3 c = lerp(ciemna, jasna, smoothstep(.16, .80, lit)); o.rgb += (1 - o.a) * k * c; o.a += (1 - o.a) * k; if (o.a > .99) return;
    }
}
// rgb barwa, a krycie. Chmury naprawdę płyną z wiatrem (przesunięcie w metrach), przy horyzoncie rzedną do mgły.
inline float4 BraxChmuryWarstwa(float3 d, float noc, float3 slonce, float3 barwaS, float blask, float otocz)
{
    if (d.y < .015) return 0; float zach = _BraxPogoda.x, burza = saturate((zach - .6) * 2.5);
    float2 p = d.xz / (d.y + .12) * 1.55 + _BraxWiatr.xy * .00085; float g = BraxGestosc(p, 6), prog = lerp(.665, .25, zach) + .16 * saturate(1 - zach * 7), k; if (_BraxWyspa.x > .5) prog -= .02 * saturate(1 - zach * 2); k = smoothstep(prog, prog + lerp(_BraxWyspa.x > .5 ? .24 : .15, .34, saturate(zach * 1.3)), g); if (k <= .002) return 0;
    float g2 = BraxGestosc(p + slonce.xz / (abs(slonce.y) + .35) * .16, 4), sw = exp(-max(0, g2 - prog) * lerp(3.2, 5.5, burza)) * (1 - .35 * k);
    float3 cien = lerp(float3(.68, .75, .86), float3(.15, .17, .20), burza) * otocz, jasno = barwaS * lerp(1.22, .30, burza) * (.25 + .75 * blask);
    float3 dz = cien * .85 + jasno * sw; float s = saturate(dot(d, slonce)); dz += barwaS * blask * pow(s, 10) * .35 * sw * (1 - burza);
    float3 nc = lerp(float3(.016, .022, .044), float3(.010, .012, .020), burza) + float3(.080, .105, .160) * sw * _BraxKsiezyc.w * lerp(1, .25, burza) * (.35 + .65 * pow(saturate(dot(d, _BraxKsiezyc.xyz)), 3)) + float3(.045, .028, .014) * exp(-d.y * 5);
    float3 c = lerp(dz, nc, noc) + float3(.74, .74, 1) * _BraxBlysk.x * (.25 + .75 * g2) * (.30 + (dot(_BraxBlysk.yz, _BraxBlysk.yz) > .1 ? 2.6 * pow(saturate(dot(d, normalize(float3(_BraxBlysk.y, .20, _BraxBlysk.z)))), 26) + .8 * pow(saturate(dot(d, normalize(float3(_BraxBlysk.y, .20, _BraxBlysk.z)))), 5) : .5));
    return float4(c, k * smoothstep(.015, .11, d.y));
}
inline float4 BraxChmury(float3 d, float noc, float3 slonce, float3 barwaS, float blask, float otocz)
{
    // CHMURY Z PRAWDZIWEGO ZDJĘCIA NIEBA (właściciel 28.12.2026, 15:57: „chmurę to trzeba dać panoramę”). Poly Haven „Kloofendal 48d Partly Cloudy (Pure Sky)”, CC0: same chmury wycięte z błękitu, pogoda i pora dnia barwią je jak resztę nieba.
#if defined(SHADER_API_D3D11)
    if (_BraxFoto.x > .5)
    {
        if (d.y < .004) return 0; float ja = saturate(1.25 - _BraxPogoda.x * 2.0); float4 q = 0; if (ja > .01) { q = _BraxChmuryFoto.SampleLevel(brax_linear_repeatU_clampV_sampler, float2(frac(atan2(d.x, d.z) * .15915494 + _BraxFoto.y), asin(saturate(d.y)) * .63661977), 0); float3 kol = q.rgb * 1.2 * _BraxFoto.z; float jj = dot(kol, .3333); 
            float3 sw = lerp(otocz.xxx * float3(.86, .93, 1.06) * .8, barwaS * (.25 + .75 * blask), saturate(jj * 1.15)); float s8 = saturate(dot(d, slonce)); kol = kol * sw + barwaS * blask * pow(s8, 12) * .30 * q.a; q.rgb = lerp(kol, kol * float3(.030, .040, .066) + float3(.045, .028, .014) * exp(-d.y * 6) * .6, noc); q.a *= ja * lerp(1, .75, noc); }
        if (ja > .985) return q; float4 wa = BraxChmuryWarstwa(d, noc, slonce, barwaS, blask, otocz); wa.a *= 1 - ja * .9; float aa = q.a + wa.a * (1 - q.a); return aa < .002 ? 0 : float4((q.rgb * q.a + wa.rgb * wa.a * (1 - q.a)) / aa, aa);
    }
#endif
    float4 w = BraxChmuryWarstwa(d, noc, slonce, barwaS, blask, otocz); if (_BraxWyspa.x < .5 || d.y < .01) return w; float jest = saturate(1.15 - _BraxPogoda.x * 1.9); if (jest < .02) return w;
    w.a *= lerp(1, .62, jest); float4 o = 0; float swi = lerp(1, .045, noc); float3 ci = float3(.47, .55, .69) * otocz * swi, ja = barwaS * float3(1.16, 1.14, 1.12) * (.25 + .75 * blask) * swi; BraxKleby(d, 14, float2(.06, .24), float2(.13, .27), .18, 3, slonce, ci, ja, o); BraxKleby(d, 9, float2(.36, .75), float2(.20, .36), .35, 11, slonce, ci, ja, o); o *= jest;
    float al = o.a + w.a * (1 - o.a); return al < .002 ? 0 : float4((o.rgb + w.rgb * w.a * (1 - o.a)) / al, al);
}
inline float3 BraxGwiazdy(float3 d)
{
    if (d.y < .02) return 0; float3 s = 0; float3 a = abs(d); float2 uv = a.y > max(a.x, a.z) ? d.xz / a.y : (a.x > a.z ? d.zy / a.x + 3 : d.xy / a.z + 7);
    [unroll] for (int w = 0; w < 2; w++)
    {
        float sk = w ? 210 : 95; float2 p = uv * sk, i = floor(p), f = frac(p) - .5; float h = BraxHasz(i + w * 31), h2 = BraxHasz(i + 17.3);
        if (h > (w ? .90 : .955)) { float2 o = (float2(h2, frac(h2 * 57.3)) - .5) * .6; float r = length(f - o), m = (frac(h * 91.7) * .8 + .2) * (.75 + .25 * sin(_Time.y * (2 + h2 * 4) + h2 * 60)); s += lerp(float3(1, .86, .70), float3(.72, .84, 1), frac(h2 * 13.7)) * m * (w ? .45 : 1.1) * smoothstep(.17, .02, r); }
    }
    return s * smoothstep(.02, .3, d.y);
}
// tarcza księżyca z morzami i kraterami
inline float4 BraxTarcza(float3 d)
{
    float3 k = _BraxKsiezyc.xyz; float c = dot(d, k), R = .0205; if (c < cos(R * 1.2)) return 0;
    float3 bok = normalize(cross(float3(0, 1, 0), k)), gora = cross(k, bok); float2 p = float2(dot(d, bok), dot(d, gora)) / R; float r = length(p); 
    float m = BraxSzum(p * 1.7 + 4.2) * .6 + BraxSzum(p * 4.1 + 9) * .28 + BraxSzum(p * 11) * .12, jas = lerp(.50, 1.0, smoothstep(.33, .62, m)) + (BraxSzum(p * 19) - .5) * .12;
    return float4(float3(1, .97, .90) * jas * (1 - .22 * r * r) * 1.35, smoothstep(1.02, .955, r));
}
#endif
