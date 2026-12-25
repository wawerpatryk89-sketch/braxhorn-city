import re
src=open('/tmp/c/win/unity-tools/mistrzowie/windows/fale/gl.py').read(); ns={}; exec(src.replace('import moderngl,numpy as np','import numpy as np'),ns)
W,FS=ns['WSP'],ns['FS']
def hl(s):
    for a,b in (('vec2','float2'),('vec3','float3'),('vec4','float4'),('ivec2','int2'),('mat2(','float2x2('),('mix(','lerp('),('fract(','frac(')): s=re.sub(r'(?<![A-Za-z])'+re.escape(a),b,s)
    s=re.sub(r'textureLod\((t\w+),',r'SL(\1,',s); s=re.sub(r'float([234])\(([-+.\w]+)\)',r'((float\1)(\2))',s); s=re.sub(r'(?<![\w.])(\d+)\.(?![\d\w])',r'\1.0',s); return s
c=W[W.index('vec4 bs('):]; bs=c[:c.index('float otw(')]; r=c[c.index('// zmarszczki'):c.index("// wypuklosc")]; k=c[c.index('// wypuklosc'):]
bs=bs.replace('vec2(textureSize(t,0))','r').replace('sampler2D t,vec2 uv','Texture2D<float4> t,vec2 r,vec2 uv').replace('textureLod(t,','SL(t,')
r=r.replace('if(p.y>45.)return vec2(poziomS(p),0.);','').replace('bs(tM,uvS(p))','bs(tM,_FN,uvS(p))').replace('textureLod(tZ1,','ZL(0,').replace('textureLod(tZ2,','ZL(1,').replace('textureLod(tZ3,','ZL(2,')
pi=FS[FS.index('vec3 piasekA('):FS.index('void main()')]
m=FS[FS.index(' float lodn='):FS.index(' col=mgla(col')]
m=m.replace('f=p.y<45.?pianaS(p):vec2(0.)','f=pianaS(p)').replace('step(p.y,45.)','1.').replace('bs(tM,uvS(p))','bs(tM,_FN,uvS(p))').replace('p.y<46.?textureLod(tM,uvS(p),0.).y:1.','textureLod(tM,uvS(p),0.).y').replace('p.y<45.?clamp(f.y*.9+f.x*.10,0.,1.):0.','clamp(f.y*.9+f.x*.10,0.,1.)')
m=m.replace('smoothstep(9.,0.,p.y)','smoothstep(9.,0.,db)').replace('smoothstep(14.,3.,p.y)','smoothstep(14.,3.,db)').replace('smoothstep(26.,75.,p.y)','smoothstep(26.,75.,db)')
m=m.replace('const int M=12;','').replace('i<M','i<12').replace('float(M)','12.').replace('uvF(q)','uvS(q)')
for i in (1,2,3): m=m.replace(f'textureLod(tZ{i},',f'ZL({i-1},')
m=m.replace('mat2(.8,.6,-.6,.8)*cq','vec2(.8*cq.x-.6*cq.y,.6*cq.x+.8*cq.y)').replace('for(int i=0;i<12;i++)','[loop]for(int i=0;i<12;i++)')
m=re.sub(r'#define TP\(o\) (.*)\n',lambda q:'\n#define TP(o) '+hl(q[1]).replace('SL(tP','SL(tP')+'\n',m)
czesci=re.split(r'(\n#define[^\n]*\n)',m); m=''.join(x if x.startswith('\n#define') else hl(x) for x in czesci)
m=m.replace('col=lerp(cP,col,woda);}','}').replace('float c=smuga(','c=smuga(')
sh='''// WODA PRZY PLAŻY (Windows): wygląd z filmu zaakceptowanego 24.12.2026 (unity-tools/mistrzowie/windows/fale/gl.py), światło i niebo z gry. Liczenie wody: Fale.compute.
Shader "Hidden/Braxhorn/MorzeFale"
{
    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Lighting.cginc"
    Texture2D<float4> tS, tM, tD, tN; Texture2D<float2> tF; Texture2D<float> tB, tP, tK; Texture2DArray<float4> tZ; SamplerState sampler_trilinear_repeat, sampler_linear_clamp;
    float4 _FRect, _FKam, _BrzegRect; float _FPoziom, _FPx, T, WG; sampler2D _Brzeg, _SkyPanorama; float _SkyRotation, _SkyExposure;
    #define MM127_ODBICIE
    #include "Assets/Mistrzowie/MM127Doba.cginc"
    static const float KJ = 1.2944444; static const float2 _FL = _FRect.zw / KJ, _FN = round(_FL / .125);
    float4 SL(Texture2D<float4> t, float2 uv, float l) { return t.SampleLevel(sampler_trilinear_repeat, uv, l); }
    float2 SL(Texture2D<float2> t, float2 uv, float l) { return t.SampleLevel(sampler_linear_clamp, uv, l); }
    float2 SL(Texture2D<float> t, float2 uv, float l) { return t.SampleLevel(sampler_trilinear_repeat, uv, l).xx; }
    float4 ZL(int k, float2 uv, float l) { return tZ.SampleLevel(sampler_trilinear_repeat, float3(uv, k), l); }
    float2 uvS(float2 p) { return saturate(p / _FL); }
'''+hl(bs)+'''
    float2 bs2(float2 p) { float2 u = uvS(p) * _FN - .5, f = frac(u); u -= f; float2 f2 = f * f, f3 = f2 * f, w0 = (1 - 3 * f + 3 * f2 - f3) / 6, w1 = (4 - 6 * f2 + 3 * f3) / 6, w3 = f3 / 6, w2 = 1 - w0 - w1 - w3, g0 = w0 + w1, g1 = w2 + w3, a = (u - .5 + w1 / g0) / _FN, b = (u + 1.5 + w3 / g1) / _FN; return (SL(tF, a, 0) * g0.x + SL(tF, float2(b.x, a.y), 0) * g1.x) * g0.y + (SL(tF, float2(a.x, b.y), 0) * g0.x + SL(tF, b, 0) * g1.x) * g1.y; }
    float poziom(float2 p) { return bs(tS, _FN, uvS(p)).x; }
    float poziomS(float2 p) { return tS.SampleLevel(sampler_linear_clamp, uvS(p), 0).x; }
    float bed(float2 p) { return tB.SampleLevel(sampler_linear_clamp, uvS(p), 0); }
    float bedS(float2 p) { return bed(p); }
    float2 pianaS(float2 p) { return bs2(p); }
'''+hl(r)+hl(k)+'''
    float3 niebo(float3 r, float lod)
    {
        r = normalize(float3(r.x, max(r.y, .015), -r.z)); float sa, ca; sincos(radians(_SkyRotation - _MM127Faza), sa, ca); float3 rr = float3(ca * r.x - sa * r.z, r.y, sa * r.x + ca * r.z);
        float2 pano = float2(.5 - atan2(rr.z, rr.x) * (.5 / UNITY_PI), 1 - acos(clamp(rr.y, -1, 1)) / UNITY_PI); return MM127Odbicie(r, rr, pano, lod, 8);
    }
    float Brzeg(float2 w) { return tex2Dlod(_Brzeg, float4((w - _BrzegRect.xy) * _BrzegRect.zw, 0, 0)).r; }
'''+hl(pi)+'''
    ENDCG
    SubShader
    {
        Tags { "Queue"="Geometry+11" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite On Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fog
            #pragma multi_compile _ SHADOWS_SCREEN
            struct v2f { float4 pos : SV_POSITION; float4 P : TEXCOORD0; float3 w : TEXCOORD1; UNITY_FOG_COORDS(2) };
            v2f vert(float4 a : POSITION)
            {
                v2f o; float s, c; sincos(a.x, s, c); float2 wx = _FKam.xz + a.y * KJ * float2(s, c), p = float2(wx.x - _FRect.x, _FRect.y - wx.y) / KJ; float2 q = clamp(p, 0, _FL);
                // wierzchołki spoza pasa zwijają się na jego krawędź
                wx = float2(_FRect.x + q.x * KJ, _FRect.y - q.y * KJ); p = q; float e = poziom(p), b = bed(p), gl = max(e - b, 0), lod = log2(max(.05, a.y * .0025)), y = e; float rant = smoothstep(0, 5, min(min(p.x, _FL.x - p.x), _FL.y - p.y));
                if (gl > .004) { y += zm(p, gl, lod).x; float2 wb = wal(p); wb.y = wal(p + szarp(p, e)).y; float B = wb.y; if (B > .03) { float w = wb.x; y += max(w - e, 0); y += kleby(p, off(p), B, lod, w) * smoothstep(.02, 1.1, gl) * .85; } }
                else y = b + .012;
                y *= lerp(1, rant, step(b, 0)); o.P = float4(p.x, y, p.y, gl); o.w = float3(wx.x, _FPoziom + y * KJ, wx.y); o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1)); UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            float4 frag(v2f IN) : SV_Target
            {
                float2 p = IN.P.xz; if (p.x <= .02 || p.y <= .02 || p.x >= _FL.x - .02 || p.y >= _FL.y - .02) discard; float3 P = IN.P.xyz; float Gl = IN.P.w, Px = _FPx; float3 Cam = float3((_FKam.x - _FRect.x) / KJ, (_FKam.y - _FPoziom) / KJ, (_FRect.y - _FKam.z) / KJ), E = Cam - P; float s = length(E); float3 V = E / s; float st = s * Px, lod = log2(max(st, 1e-4)), grz = max(V.y, .03);
                float3 L = _MM127Slonce.w > .5 ? _MM127Slonce.xyz : normalize(_WorldSpaceLightPos0.xyz); L.z = -L.z; L.y = max(L.y, .05); L = normalize(L); float3 SL_ = _LightColor0.rgb * 2.75, AMB = max(ShadeSH9(float4(0, 1, 0, 1)), 0) * 1.55; float db = Brzeg(IN.w.xz) / KJ, c = 0;
'''+m.replace('SL*','SL_*').replace('(SL.g','(SL_.g')+'''
                float alfa = max(smoothstep(.003, .055, gl), saturate(c));
                float4 wy = woda > 0 ? float4(col * .80, alfa) : float4(cP * .10 + niebo(reflect(-V, Nb), 3) * .18, mok * .42); if (wy.a < .004) discard;
                float rantA = smoothstep(.02, 2.5, min(min(p.x, _FL.x - p.x), _FL.y - p.y)); wy.a *= woda > 0 && bb < -.3 ? 1 : rantA;
                UNITY_APPLY_FOG(IN.fogCoord, wy); return wy;
            }
            ENDCG
        }
        Pass // dno z pola brzegu → metry względem poziomu morza
        {
            ZTest Always ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 4.5
            float4 frag(v2f_img i) : SV_Target
            {
                float2 w = float2(_FRect.x + i.uv.x * _FRect.z, _FRect.y - i.uv.y * _FRect.w), uv = (w - _BrzegRect.xy) * _BrzegRect.zw; float b = 0, sw = 0; [loop] for (int a = -2; a <= 2; a++) [loop] for (int c = -2; c <= 2; c++) { float v = exp(-.4 * (a * a + c * c)); b += v * tex2Dlod(_Brzeg, float4(uv + float2(a, c) * .35 * KJ * _BrzegRect.zw, 0, 0)).g; sw += v; }
                b = (b / sw - _FPoziom) / KJ; float y = i.uv.y * _FRect.w / KJ, dal = y - (_FRect.w / KJ - 34); b = lerp(b, -2.3, smoothstep(0, 14, dal)); b = max(b, -2.6);
                b += .30 * exp(-pow((tex2Dlod(_Brzeg, float4(uv, 0, 0)).r / KJ - 24 - 2.2 * sin(w.x * .021) - 1.4 * sin(w.x * .047 + 2)) / 4.6, 2)) * step(b, 0); return b;
            }
            ENDCG
        }
    }
    Fallback Off
}
'''
open('/tmp/nak/unity/Assets/Windows/Morze/Resources/MorzeFale/Woda.shader','w').write(sh); print(len(sh)); print(m[:1500])
