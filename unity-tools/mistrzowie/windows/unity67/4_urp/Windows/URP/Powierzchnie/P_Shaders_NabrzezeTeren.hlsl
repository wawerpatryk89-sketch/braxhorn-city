#ifndef MM_CLAUDE_SHADERS_NABRZEZETEREN_SHADER
#define MM_CLAUDE_SHADERS_NABRZEZETEREN_SHADER
// Powierzchnia przeniesiona na URP (wzory ze starego shadera, światło liczy URP).
#define MM_WLASNE
#include "Assets/Windows/URP/MMPodstawa.hlsl"
#include "Assets/Windows/URP/MMZgodnosc.hlsl"
TEXTURE2D(_Piasek); SAMPLER(sampler_Piasek);
TEXTURE2D(_PiasekN); SAMPLER(sampler_PiasekN);
TEXTURE2D(_Mokry); SAMPLER(sampler_Mokry);
TEXTURE2D(_Trawa); SAMPLER(sampler_Trawa);
TEXTURE2D(_TrawaN); SAMPLER(sampler_TrawaN);
TEXTURE2D(_Skala); SAMPLER(sampler_Skala);
TEXTURE2D(_SkalaN); SAMPLER(sampler_SkalaN);
CBUFFER_START(UnityPerMaterial)
    float4 _KPiasek;
    float4 _KMokry;
    float4 _KTrawa;
    float4 _KSkala;
    float _TPiasek;
    float _TTrawa;
    float _TSkala;
    float _Makro;
    float _MakroMix;
    float4 _Piasek_ST, _Piasek_TexelSize;
    float4 _PiasekN_ST, _PiasekN_TexelSize;
    float4 _Mokry_ST, _Mokry_TexelSize;
    float4 _Trawa_ST, _Trawa_TexelSize;
    float4 _TrawaN_ST, _TrawaN_TexelSize;
    float4 _Skala_ST, _Skala_TexelSize;
    float4 _SkalaN_ST, _SkalaN_TexelSize;
CBUFFER_END
TEXTURE2D(_BraxSladyMapa); SAMPLER(sampler_BraxSladyMapa); float4 _BraxSladyPar;   // mapa śladów wokół gracza (BraxSladyMapa)
float BraxWysSladu(float2 xz) { float2 m = SAMPLE_TEXTURE2D(_BraxSladyMapa, sampler_BraxSladyMapa, xz * _BraxSladyPar.z).rg; return m.g * .45 - m.r; }   
        struct Input { float3 worldPos; float4 color; float stromo; } ;
        fixed3 Nrm(fixed4 c) { fixed3 n = c.xyz * 2 - 1; n.xy *= .8; return normalize(n); } 
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.stromo = v.texcoord1.x;
        } 
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float4 w = max(IN.color, 0);
            w /= max(dot(w, float4(1, 1, 1, 1)), .001);
            float2 xz = IN.worldPos.xz;
            float2 uP = xz / _TPiasek, uT = xz / _TTrawa;
            float2 uS = lerp(xz, float2(IN.worldPos.x + IN.worldPos.z, IN.worldPos.y), saturate(IN.stromo)) / _TSkala;
            fixed3 makro = SAMPLE_TEXTURE2D(_Piasek, sampler_Piasek, xz / _Makro + float2(.37, .11)).rgb * 1.6;
            fixed3 p = SAMPLE_TEXTURE2D(_Piasek, sampler_Piasek, uP).rgb * _KPiasek.rgb;
            fixed3 m = SAMPLE_TEXTURE2D(_Mokry, sampler_Mokry, uP * 1.13).rgb * _KMokry.rgb;
            fixed3 t = SAMPLE_TEXTURE2D(_Trawa, sampler_Trawa, uT).rgb * _KTrawa.rgb;
            fixed3 s = SAMPLE_TEXTURE2D(_Skala, sampler_Skala, uS).rgb * _KSkala.rgb;
            fixed3 c = p * w.r + m * w.g + t * w.b + s * w.a;
            c = lerp(c, c * makro, _MakroMix);
            float dolek = 0; float2 sp = 0;
            float okno = _BraxSladyPar.w > .5 ? smoothstep(15.6, 14.2, max(abs(xz.x - _BraxSladyPar.x), abs(xz.y - _BraxSladyPar.y))) : 0;
            if (okno > 0)
            {
                float2 mp = SAMPLE_TEXTURE2D(_BraxSladyMapa, sampler_BraxSladyMapa, xz * _BraxSladyPar.z).rg; const float e = .016;
                sp = float2(BraxWysSladu(xz + float2(e, 0)) - BraxWysSladu(xz - float2(e, 0)), BraxWysSladu(xz + float2(0, e)) - BraxWysSladu(xz - float2(0, e))) * okno; dolek = mp.r * okno;
            }
            float piaskowo = saturate(w.r + w.g);
            c *= lerp(1, lerp(.64, .52, w.g), dolek * piaskowo);
            fixed3 nP = Nrm(SAMPLE_TEXTURE2D(_PiasekN, sampler_PiasekN, uP));
            fixed3 nT = Nrm(SAMPLE_TEXTURE2D(_TrawaN, sampler_TrawaN, uT));
            fixed3 nS = Nrm(SAMPLE_TEXTURE2D(_SkalaN, sampler_SkalaN, uS));
            fixed3 nM = lerp(fixed3(0, 0, 1), nP, .35);           
            o.Normal = normalize(nP * w.r + nM * w.g + nT * w.b + nS * w.a + float3(-sp * 1.7 * piaskowo, 0));
            o.Albedo = c;
            o.Metallic = 0;
            o.Smoothness = .10 * w.r + .52 * w.g + .08 * w.b + .18 * w.a;
            o.Alpha = 1;
        }
void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)
{
    wl1 = wl2 = 0.; appdata_full v; v.vertex = float4(w.pos.xyz, 1.); v.tangent = w.tangent; v.normal = w.normal; v.texcoord = float4(w.uv0, 0., 0.); v.texcoord1 = float4(w.uv1, 0., 0.); v.texcoord2 = float4(w.uv2, 0., 0.); v.texcoord3 = w.zap3; v.color = w.kol;
    Input o = (Input)0; vert(v, o); wl1.x = o.stromo;
    w.pos = v.vertex; w.tangent = v.tangent; w.normal = v.normal; w.uv0 = v.texcoord.xy; w.uv1 = v.texcoord1.xy; w.kol = v.color;
}
void MMPowierzchnia(MMDane d, inout MMPow s)
{
    Input IN = (Input)0; IN.worldPos = d.ws; IN.color = d.kol; IN.stromo = d.wl1.x;
    SurfaceOutputStandard o = (SurfaceOutputStandard)0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; o.Occlusion = 1.; surf(IN, o);
    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y)); s.n = MMZTS(d, o.Normal);
}
#endif
