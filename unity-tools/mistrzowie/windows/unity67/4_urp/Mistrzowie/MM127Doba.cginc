#ifndef MM127_DOBA_INCLUDED
#define MM127_DOBA_INCLUDED
// xyz to kierunek od obserwatora do tarczy. w=0 zachowuje zwykły podgląd materiału w Edytorze.
float4 _MM127Slonce, _MM127Foto;
half4 _MM127Doba; // światło bezpośrednie, otoczenie, ciepła barwa horyzontu, noc
float _MM127Faza;
#include "Assets/Windows/Niebo/BraxNoc.cginc"
inline half3 MM127Barwa()
{
    return lerp(lerp(half3(1,1,1),half3(1,.40,.13),_MM127Doba.z), half3(.50,.68,1), _BraxZorza.w > .5 ? _MM127Doba.w : 0);
}
inline half3 MM127Niebo(half3 piksel, float3 promien)
{
    if (_MM127Slonce.w < .5) return piksel;
    half pas = 1 - smoothstep(0.0,.46,abs(promien.y));
    float3 slonce = _BraxZorza.w > .5 ? _BraxZorza.xyz : _MM127Slonce.xyz;
    half bok = saturate(dot(promien,slonce));
    half zorza = pas * (.12 + .88 * bok * bok * bok) * _MM127Doba.z;
    half3 chmury = piksel * lerp(half3(.40,.49,.74),half3(1,1,1),smoothstep(.44,1.0,_MM127Doba.y));
    chmury = lerp(chmury, min(chmury,1.0) * half3(.046,.069,.144), _MM127Doba.w);
    if (_BraxZorza.w > .5)
    {
        piksel = BraxCzysteNiebo(normalize(promien), slonce);      // niebo liczone, nie ze zdjęcia: zdjęcie miało wklejone szare chmury, które nigdy nie znikały
        // komputer: prawdziwa noc zamiast przyciemnionego zdjęcia dnia, płynące chmury, niebo burzowe
        chmury = piksel * lerp(half3(.40,.49,.74),half3(1,1,1),smoothstep(.44,1.0,_MM127Doba.y));
        chmury = lerp(chmury, half3(.42,.46,.52) * _MM127Doba.y, saturate(_BraxPogoda.x * 1.25 - .2) * .85) * (1 - .52 * zorza) + half3(.80,.225,.053) * zorza * (1 - .7 * _BraxPogoda.x);
        chmury = lerp(chmury, BraxNocneNiebo(promien), _MM127Doba.w);
        #ifndef BRAX_BEZ_CHMUR
        half4 ch = BraxChmury(promien, _MM127Doba.w, slonce, lerp(half3(1,1,1),half3(1,.55,.30),_MM127Doba.z), saturate(_MM127Doba.x * 1.2 + .1), _MM127Doba.y);
        chmury = lerp(chmury, ch.rgb, ch.a);
        #endif
        return chmury;
    }
    return chmury * (1 - .52 * zorza) + half3(.80,.225,.053) * zorza;
}
#ifdef MM127_ODBICIE
// To samo zdjęcie i ta sama maska co nad miastem. Odbicie ruchomej tarczy daje światło kierunkowe.
inline half3 MM127Odbicie(float3 rd, float3 rr, float2 uv, float lod, half limit)
{
    half3 c = tex2Dlod(_SkyPanorama,float4(uv,0,lod)).rgb;
    half zamiana = smoothstep(_MM127Foto.w, _MM127Foto.w+.22, dot(rr,_MM127Foto.xyz));
    if (zamiana>0)
    {
        half3 druga = tex2Dlod(_SkyPanorama,float4(frac(uv.x+.5),uv.y,0,lod)).rgb;
        c = lerp(c,druga,zamiana);
    }
    return MM127Niebo(min(c*_SkyExposure,limit),rd);
}
#endif
#endif
