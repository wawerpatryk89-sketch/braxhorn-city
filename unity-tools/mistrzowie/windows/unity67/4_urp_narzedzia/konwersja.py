import re,os,sys; sys.path.insert(0,'/home/claude/urp'); from shaderlab import *
S='/home/claude/urp/stare/Assets/'; A='/home/claude/urp/A/'
TY=r'(?:fixed|half|float|int)[234]?'
def wlasnosci(p):
    o=[]
    for l in re.sub(r'//.*','',p).split('\n'):
        m=re.search(r'(_\w+)\s*\(\s*"[^"]*"\s*,\s*(.*)$',l)
        if m:
            t=m.group(2).strip(); o.append((m.group(1),'2D' if t.startswith('2D)') else '3D' if t.startswith('3D)') else 'Cube' if t.lower().startswith('cube') else '2DArray' if t.lower().startswith('2darray') else 'v4' if re.match(r'(Color|Vector)',t) else 'f'))
    return o
def bez_kom(t): return re.sub(r'/\*.*?\*/','',re.sub(r'//[^\n]*','',t),flags=re.S)
def tekst(c,tex):
    for n in tex:
        c=re.sub(r'\btex2D\s*\(\s*'+n+r'\s*,',f'SAMPLE_TEXTURE2D({n}, sampler{n},',c); c=re.sub(r'\btex2Dbias\s*\(\s*'+n+r'\s*,',f'MMBias({n}, sampler{n},',c); c=re.sub(r'\btex2Dlod\s*\(\s*'+n+r'\s*,',f'MMLod({n}, sampler{n},',c); c=re.sub(r'\btex2Dgrad\s*\(\s*'+n+r'\s*,',f'SAMPLE_TEXTURE2D_GRAD({n}, sampler{n},',c)
    return c
def kod_wspolny(c,W):
    tex=[n for n,t in W if t=='2D']; c=re.sub(r'\bsampler2D(?:_half|_float)?\s+([^;]+);','',c); tw=[]
    for n,t in W:
        if t=='2D': tw.append(n)
    # tekstury spoza właściwości (globalne)
    return c,tw
def surface(rel,dod=None,slowa='',przezr=False,opis=None,extra=lambda s:s,cull=None,define=''):
    st=S+rel; t=open(st,encoding='utf-8-sig',errors='ignore').read(); P=props(st); W=wlasnosci(P); prog=re.search(r'CGPROGRAM(.*?)ENDCG',t,re.S).group(1); pr=re.search(r'#pragma surface\s+(\w+)\s+(\w+)(.*)',prog); surf,mod,opc=pr.groups(); c=bez_kom(prog)
    slow=[l.strip() for l in c.split('\n') if re.match(r'\s*#pragma\s+(shader_feature|multi_compile(?!_instancing))',l)]; c=re.sub(r'(?m)^\s*#pragma.*$','',c); c=re.sub(r'#include\s+"(UnityCG|Lighting|AutoLight|UnityPBSLighting|UnityStandardUtils)\.cginc"','',c)
    alltex=[]; 
    for m in re.finditer(r'\bsampler2D(?:_half|_float)?\s+([^;]+);',c): alltex+=[x.strip() for x in m.group(1).split(',')]
    c=re.sub(r'\bsampler2D(?:_half|_float)?\s+[^;{}()]+;','',c); c=re.sub(r'UNITY_DECLARE_TEX2D(?:_NOSAMPLER)?\(\w+\)\s*;?','',c)
    nazwy=[n for n,_ in W]
    def dekl(m):
        zost=[x.strip() for x in m.group(2).split(',') if re.sub(r'\[.*','',x.strip()) not in nazwy and not any(x.strip()==n+s for n in alltex for s in ('_ST','_TexelSize'))]; return m.group(1)+' '+', '.join(zost)+';' if zost else ''
    # deklaracje tylko na poziomie pliku
    out='';g=0;buf=''
    for part in re.split(r'([{}])',c):
        if part=='{': g+=1
        elif part=='}': g-=1
        out+= re.sub(r'(?m)(?<=[\s;])(uniform\s+)?('+TY+r')\s+(_\w+(?:\s*,\s*_\w+)*)\s*;',lambda m: dekl(re.match(r'('+TY+r')\s+(.*?);',m.group(2)+' '+m.group(3)+';')),' '+part) if g==0 and part not in '{}' else part
    c=out; c=tekst(c,alltex)
    c=c.replace('unity_ObjectToWorld','UNITY_MATRIX_M').replace('unity_WorldToObject','UNITY_MATRIX_I_M')
    inst=set(re.findall(r'UNITY_DEFINE_INSTANCED_PROP\s*\(\s*\w+\s*,\s*(\w+)',c)); W=[x for x in W if x[0] not in inst]; c=c.replace('_LightColor0','_MainLightColor').replace('_WorldSpaceLightPos0','_MainLightPosition')
    cb='\n'.join(['    '+('float4 ' if t=='v4' else 'float ')+n+';' for n,t in W if t in('v4','f')]+[f'    float4 {n}_ST, {n}_TexelSize;' for n,t in W if t=='2D'])
    I=re.search(r'struct\s+Input\s*\{(.*?)\}\s*;',c,re.S); pola=[(x.strip()) for x in I.group(1).split(';') if x.strip()]; wyp=[]; wl=[]; normal=bool(re.search(r'\.Normal\s*=',c)); 
    c=re.sub(r'(struct\s+Input\s*\{)(.*?)(\}\s*;)',lambda m:m.group(1)+re.sub(r'\s*:\s*(COLOR|VFACE|SV_\w+)','',m.group(2)).replace('fixed','half')+m.group(3),c,1,re.S)
    for f in pola:
        if 'INTERNAL_DATA' in f: wyp.append('IN.mmD = d;'); continue
        m=re.match(r'(\w+)\s+(\w+)\s*(:\s*(\w+))?',f); ty,n,sem=m.group(1),m.group(2),m.group(4)
        if n.startswith('uv_'): wyp.append(f'IN.{n} = d.uv.xy * {n[2:]}_ST.xy + {n[2:]}_ST.zw;')
        elif n.startswith('uv2_'): wyp.append(f'IN.{n} = d.uv.zw * {n[3:]}_ST.xy + {n[3:]}_ST.zw;')
        elif n=='worldPos': wyp.append('IN.worldPos = d.ws;')
        elif n=='worldNormal': wyp.append('IN.worldNormal = normalize(d.n);')
        elif n=='viewDir': wyp.append('IN.viewDir = '+('MMWidTS(d);' if normal else 'd.wid;'))
        elif sem=='COLOR': wyp.append(f'IN.{n} = d.kol;')
        elif sem=='VFACE': wyp.append(f'IN.{n} = d.przod ? 1. : -1.;')
        else: wl.append((n,int(ty[-1]) if ty[-1].isdigit() else 1))
    fv=re.search(r'vertex:(\w+)',opc); k=0; pak=[]; roz=[]; ch='xyzw'
    for n,sz in wl:
        if k%4+sz>4: k=(k//4+1)*4
        r=f'wl{k//4+1}.'+ch[k%4:k%4+sz]; pak.append(f'{r} = o.{n};'); roz.append(f'IN.{n} = d.{r};'); k+=sz
    H=['#ifndef MM_'+re.sub(r'\W','_',rel).upper(),'#define MM_'+re.sub(r'\W','_',rel).upper(),'// '+(opis or 'Powierzchnia przeniesiona na URP')+' (wzory ze starego shadera, światło liczy URP).']
    at=re.search(r'alphatest:(\w+)',opc); ciecie=bool(at) or 'clip' in c
    if define: H.append(define)
    if ciecie: H.append('#define MM_CIECIE')
    if fv: H.append('#define MM_WLASNE')
    if przezr: H.append('#define MM_PRZEZROCZYSTE true')
    H+=['#include "Assets/Windows/URP/MMPodstawa.hlsl"','#include "Assets/Windows/URP/MMZgodnosc.hlsl"']+[f'TEXTURE2D({n}); SAMPLER(sampler{n});' for n in alltex]+['CBUFFER_START(UnityPerMaterial)',cb,'CBUFFER_END']
    dodst=[n for n in alltex if n not in nazwy and n+'_ST' in c]; H+=[f'float4 {n}_ST;' for n in dodst]
    H.append(re.sub(r'\n\s*\n+','\n',c.strip()))
    if fv:
        ma_o=re.search(r'\b'+fv.group(1)+r'\s*\(\s*inout\s+appdata_\w+\s+\w+\s*,\s*out\s+Input',c)
        H.append('void MMWierzcholek(inout MMWierz w, out float4 wl1, out float4 wl2)\n{\n    wl1 = wl2 = 0.; appdata_full v; v.vertex = float4(w.pos.xyz, 1.); v.tangent = w.tangent; v.normal = w.normal; v.texcoord = float4(w.uv0, 0., 0.); v.texcoord1 = float4(w.uv1, 0., 0.); v.texcoord2 = float4(w.uv2, 0., 0.); v.texcoord3 = w.zap3; v.color = w.kol;\n    '+(f'Input o = (Input)0; {fv.group(1)}(v, o); ' if ma_o else f'{fv.group(1)}(v); ')+' '.join(pak if ma_o else [])+'\n    w.pos = v.vertex; w.tangent = v.tangent; w.normal = v.normal; w.uv0 = v.texcoord.xy; w.uv1 = v.texcoord1.xy; w.kol = v.color;\n}')
    OT='SurfaceOutputStandard' if mod=='Standard' else 'SurfaceOutput'
    H.append('void MMPowierzchnia(MMDane d, inout MMPow s)\n{\n    Input IN = (Input)0; '+' '.join(wyp+roz)+f'\n    {OT} o = ({OT})0; o.Normal = float3(0., 0., 1.); o.Alpha = 1.; '+('o.Occlusion = 1.; ' if OT.endswith('Standard') else '')+f'{surf}(IN, o);\n    s.albedo = o.Albedo; s.emisja = o.Emission; s.alfa = o.Alpha; '+('s.metal = o.Metallic; s.gladkosc = o.Smoothness; s.zaciem = o.Occlusion * lerp(.35, 1., saturate(d.zap.y));' if OT.endswith('Standard') else 's.gladkosc = .12; s.zaciem = lerp(.35, 1., saturate(d.zap.y));')+(' s.n = MMZTS(d, o.Normal);' if normal else ' s.n = normalize(d.n);')+(f' s.ciecie = o.Alpha - {at.group(1)};' if at else '')+(('\n    '+dod) if dod else '')+'\n}')
    if ciecie: H.append('float MMCiecie(MMDane d) { MMPow p = MMPusta(d); MMPowierzchnia(d, p); return p.ciecie; }')
    H.append('#endif\n'); nm='P_'+re.sub(r'\W','_',os.path.splitext(rel)[0].split('/')[-2]+'_'+os.path.basename(rel)[:-7] if '/' in rel else rel[:-7]); os.makedirs(A+'Windows/URP/Powierzchnie',exist_ok=True); open(A+f'Windows/URP/Powierzchnie/{nm}.hlsl','w',encoding='utf-8').write(extra('\n'.join(H)))
    cu=cull or (re.search(r'(?m)^\s*(Cull\s+\S+)',t) or [0,'Cull Back'])[1]; tg=re.search(r'Tags\s*\{([^}]*)\}',t); tg=tg.group(1).strip() if tg else '"RenderType"="Opaque"'; off=re.search(r'(?m)^\s*(Offset\s+[^\n/]+)',t)
    bl='            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha\n            ZWrite Off\n' if przezr else '            ZWrite On\n'
    os.makedirs(os.path.dirname(A+rel),exist_ok=True); open(A+rel,'w',encoding='utf-8').write(shader(nazwa(st),(opis or 'Przeniesione na URP')+'. Pola materiału bez zmian.',P,f'Assets/Windows/URP/Powierzchnie/{nm}.hlsl','\n'.join(slow)+'\n'+slowa,'        '+cu+'\n'+(('        '+off.group(1)+'\n') if off else ''),bl,tg,cien=not przezr,glebia=not przezr)); return A+rel
