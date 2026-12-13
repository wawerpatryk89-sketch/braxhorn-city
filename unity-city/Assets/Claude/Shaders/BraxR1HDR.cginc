#ifndef BRAX_R1_HDR_INCLUDED
#define BRAX_R1_HDR_INCLUDED
// Ten sam liniowy Radiance, ekspozycja, obrót i ruch jak w Miasto Mistrzów.
// Próbkowanie jawne, żeby na szwie 0/360 nie wybrać najniższego mipa.
sampler2D _BraxR1HDR, _BraxR1Alpy;
float4 _BraxR1Horyzont; // HDR, faza startowa (stopnie), ekspozycja, pasmo
float4 _BraxR1Slonce;   // kierunek źródła światła, prędkość chmur (stopnie/s)
inline half3 R1NieboHDR(float3 d, float mip)
{
    float2 kier = dot(d.xz,d.xz) > 1e-12 ? d.xz : float2(1,0);
    float lon = atan2(kier.y,kier.x) + radians(100.8 - _BraxR1Horyzont.y - fmod(_Time.y * _BraxR1Slonce.w,360.0));
    float2 uv = float2(frac(.5 - lon / (2.0 * UNITY_PI)), .5 + asin(clamp(d.y,-1.0,1.0))/UNITY_PI);
    // BraxR1Niebo przyjmuje tylko 4096 × 2048. Szerokość odbicia mierzona
    // w UV tego zdjęcia pozostaje taka sama po usunięciu mipów na telefonie.
    // Jawne pochodne są też niezależne od przeskoku U na południku.
    float2 krok = exp2(mip) * float2(1.0/4096.0, 1.0/2048.0);
    float2 dx = float2(krok.x,0), dy = float2(0,krok.y);
    half3 c = tex2Dgrad(_BraxR1HDR,uv,dx,dy).rgb;
    // Wytnij tarczę ze zdjęcia. Ruch chmur nie może powodować drugiego słońca.
    float l = radians(-36.18), e = radians(43.0);
    float zgoda = length(d.xz) * cos(e) * cos(lon-l) + d.y * sin(e);
    float k = smoothstep(.64278761, .86278761, zgoda);
    if (k > 0.0) c = lerp(c,tex2Dgrad(_BraxR1HDR,float2(frac(uv.x+.5),uv.y),dx,dy).rgb,k);
    return min(c * _BraxR1Horyzont.z, 16.0);
}
inline half3 R1DzienHDR(float3 d)
{
    half3 c = R1NieboHDR(d,0.0);
    float cs = dot(d, _BraxR1Slonce.xyz);
    half mx = max(c.r,max(c.g,c.b)), mn = min(c.r,min(c.g,c.b));
    half chmura = (1-smoothstep(.20,.40,(mx-mn)/max(mx,.001))) * .85;
    float rad = radians(1.1);
    float disc = smoothstep(cos(1.35*rad),cos(rad),cs)*(1-chmura);
    float glow = (pow(saturate(cs),48.0)*.22 + pow(saturate(cs),700.0)*.65)*.55*(1-.5*chmura);
    half3 slonce = half3(1,.97,.88);
    #ifndef UNITY_COLORSPACE_GAMMA
    slonce = GammaToLinearSpace(slonce);
    #endif
    return lerp(c,slonce*1.5,disc) + slonce*glow;
}
// Walec 12 km. Morze w R1 jest po wschodniej stronie (41–134°), w MM od południa.
// Obrót wyłącznie pasa gór o -90° zostawia otwarty sektor morza 22–160°.
inline half3 R1PanoramaHDR(float3 cam, float3 d, half3 tlo)
{
    if (_BraxR1Horyzont.w < .5 || d.y < -.01 || d.y > .55) return tlo;
    float a = max(dot(d.xz,d.xz), .00001);
    float b = dot(cam.xz,d.xz);
    float cc = dot(cam.xz,cam.xz)-12000.0*12000.0;
    float3 p = cam + d*((sqrt(max(0.0,b*b-a*cc))-b)/a);
    float az = degrees(atan2(p.x,p.z));
    float el = degrees(atan2(p.y,12000.0));
    float u = frac((az-160.0)/360.0)*(360.0/222.0);
    float v = (el+.5)/25.0;
    if (u>1.0 || v>1.0 || v<0.0) return tlo;
    half4 g = tex2Dlod(_BraxR1Alpy,float4(u,v,0,0));
    half3 horyzont = half3(.653,.682,.650);
    #ifndef UNITY_COLORSPACE_GAMMA
    horyzont = GammaToLinearSpace(horyzont);
    #endif
    // Łączenie dotyczy wyłącznie odległego pasa fotografii, nigdy geometrii miasta.
    half powietrze = .2+.6*(1.0-smoothstep(0.0,7.0,el));
    powietrze = lerp(1.0,powietrze,smoothstep(0.0,.8,el));
    half krawedz = smoothstep(-.45,.0,el)*smoothstep(0.0,.003,min(u,1.0-u));
    return lerp(tlo,lerp(g.rgb,horyzont,powietrze),g.a*krawedz);
}
#endif
