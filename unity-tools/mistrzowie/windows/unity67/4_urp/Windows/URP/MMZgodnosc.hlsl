#ifndef MM_ZGODNOSC_INCLUDED
#define MM_ZGODNOSC_INCLUDED
// Most: kod powierzchni pisany pod stary system (surf, vert) działa na URP bez przepisywania wzorów.
#define fixed half
#define fixed2 half2
#define fixed3 half3
#define fixed4 half4
#define UNITY_PI 3.14159265359
#define UNITY_INITIALIZE_OUTPUT(typ, x) x = (typ)0
#define UnpackScaleNormal(p, s) UnpackNormalScale(p, s)
#define UNITY_SAMPLE_TEX2D(t, u) t.Sample(sampler##t, u)
#define WorldNormalVector(IN, nTS) MMZTS(IN.mmD, nTS)
#define INTERNAL_DATA MMDane mmD;
#ifndef unity_ColorSpaceGrey
#define unity_ColorSpaceGrey half4(.214, .214, .214, .5)
#define unity_ColorSpaceDouble half4(4.595, 4.595, 4.595, 2.)
#define unity_ColorSpaceDielectricSpec half4(.04, .04, .04, .96)
#define unity_ColorSpaceLuminance half4(.0396819152, .458021790, .00609653955, 1.)
#endif
struct appdata_full { float4 vertex; float4 tangent; float3 normal; float4 texcoord, texcoord1, texcoord2, texcoord3; float4 color; };
struct SurfaceOutputStandard { half3 Albedo; float3 Normal; half3 Emission; half Metallic, Smoothness, Occlusion, Alpha; };
struct SurfaceOutput { half3 Albedo; float3 Normal; half3 Emission; half Specular, Gloss, Alpha; };
float3 UnityObjectToWorldNormal(float3 n) { return TransformObjectToWorldNormal(n); }
float3 UnityWorldToObjectDir(float3 d) { return TransformWorldToObjectDir(d); }
float3 UnityObjectToWorldDir(float3 d) { return TransformObjectToWorldDir(d); }
float4 UnityObjectToClipPos(float3 p) { return TransformObjectToHClip(p); }
float4 UnityWorldToClipPos(float3 p) { return TransformWorldToHClip(p); }
float3 UnityWorldSpaceViewDir(float3 p) { return GetCameraPositionWS() - p; }
half LuminancjaMM(half3 c) { return dot(c, half3(.0396819152, .458021790, .00609653955)); }
half3 GammaToLinearSpace(half3 c) { return c * (c * (c * .305306011 + .682171111) + .012522878); }
half3 LinearToGammaSpace(half3 c) { return max(1.055 * pow(max(c, 0.), .416666667) - .055, 0.); }
half3 ShadeSH9(half4 n) { return SampleSH(n.xyz); }
half3 BlendNormals(half3 a, half3 b) { return normalize(half3(a.xy + b.xy, a.z * b.z)); }
float3 MMZTS(MMDane d, float3 nTS) { float3 n = normalize(d.n), t = d.t.xyz; t = dot(t, t) > .1 ? normalize(t - n * dot(n, t)) : normalize(cross(n, abs(n.y) < .99 ? float3(0., 1., 0.) : float3(1., 0., 0.))); float3 b = cross(n, t) * (abs(d.t.w) > .1 ? d.t.w : 1.); return normalize(t * nTS.x + b * nTS.y + n * nTS.z); }
float3 MMWidTS(MMDane d) { float3 n = normalize(d.n), t = d.t.xyz; t = dot(t, t) > .1 ? normalize(t - n * dot(n, t)) : normalize(cross(n, abs(n.y) < .99 ? float3(0., 1., 0.) : float3(1., 0., 0.))); float3 b = cross(n, t) * (abs(d.t.w) > .1 ? d.t.w : 1.); return float3(dot(d.wid, t), dot(d.wid, b), dot(d.wid, n)); }
#define MMLod(t, s, v) SAMPLE_TEXTURE2D_LOD(t, s, (v).xy, (v).w)
#define MMBias(t, s, v) SAMPLE_TEXTURE2D_BIAS(t, s, (v).xy, (v).w)
#endif
