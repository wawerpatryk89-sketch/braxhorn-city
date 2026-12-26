# sprawdza shader poza Unity: wycina przebiegi, udaje ustawienia Unity 6.7 i kompiluje DXC
import re,os,subprocess,sys,itertools
R='/home/claude/urp'; W=R+'/_w'; os.makedirs(W,exist_ok=True)
def przygotuj():
    if not os.path.exists(W+'/Packages'):
        subprocess.run(['cp','-r',R+'/G/Packages',W+'/Packages'])
        for d,_,fs in os.walk(W+'/Packages'):
            for f in fs:
                if f.endswith('.hlsl'):
                    p=os.path.join(d,f); t=open(p,encoding='utf-8',errors='ignore').read(); n=t.replace('#include_with_pragmas','#include'); n=re.sub(r'(?m)^\s*#pragma (?!once).*$','',n)
                    if n!=t: open(p,'w').write(n)
    subprocess.run(['rm','-rf',W+'/Assets']); subprocess.run(['cp','-r',R+'/A',W+'/Assets'])
    for d,_,fs in os.walk(W+'/Assets'):
        for f in fs:
            if f.endswith('.hlsl'):
                p=os.path.join(d,f); t=open(p,encoding='utf-8').read(); open(p,'w').write(re.sub(r'(?m)^\s*#pragma (?!once).*$','',t.replace('#include_with_pragmas','#include')))
BAZA='SHADER_API_D3D11 UNITY_COMPILER_DXC UNITY_PLATFORM_STANDALONE_WIN SHADER_AVAILABLE_COMPUTE UNITY_REVERSED_Z=1 SHADER_TARGET=45 UNITY_VERSION=60007010 UNITY_COLORSPACE_LINEAR_NOPE'.split()
FWD='_MAIN_LIGHT_SHADOWS_CASCADE _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHT_SHADOWS _CLUSTER_LIGHT_LOOP _SHADOWS_SOFT_HIGH _SCREEN_SPACE_OCCLUSION _FOG_ANALYTIC _LIGHT_FALLOFF_QUADRATIC'.split()
def kompiluj(plik,cicho=False):
    t=open(plik,encoding='utf-8-sig').read(); zle=0; nr=0
    glob=re.findall(r'HLSLINCLUDE(.*?)ENDHLSL',t,re.S); glob='\n'.join(glob)
    for m in re.finditer(r'HLSLPROGRAM(.*?)ENDHLSL',t,re.S):
        k=m.group(1); nr+=1; nm=re.findall(r'Name\s+"([^"]+)"',t[:m.start()]); nm=nm[-1] if nm else str(nr); v=re.search(r'#pragma vertex (\w+)',k).group(1); f=re.search(r'#pragma fragment (\w+)',k).group(1)
        feat=[x for l in re.findall(r'#pragma shader_feature\w*(.*)',k) for x in l.split() if x not in('_','EDITOR_VISUALIZATION')]
        src=re.sub(r'(?m)^\s*#pragma (?!once).*$','',(glob+'\n'+k).replace('#include_with_pragmas','#include')); q=W+'/t.hlsl'; open(q,'w').write(src)
        zest=[[]]+([[x] for x in feat]); fw='UniversalForward' in t[max(0,m.start()-400):m.start()]
        for st,en in (('vs',v),('ps',f)):
            for z in zest:
                for ex in ([[],FWD,FWD+['DEBUG_DISPLAY']] if fw else [[],['LOD_FADE_CROSSFADE','_WRITE_SMOOTHNESS']]):
                    d=BAZA+['SHADER_STAGE_'+('VERTEX' if st=='vs' else 'FRAGMENT')]+z+[x if '=' in x else x+'=1' for x in ex]
                    if 'DOTS_INSTANCING_ON' in ex: d+=['UNITY_INSTANCING_ENABLED_NOPE']
                    r=subprocess.run([R+'/dxc/d/bin/dxc','-T',st+'_6_0','-E',en,'-HV','2018','-I',W,'-Wno-everything','-Vd',q]+sum([['-D',x if '=' in x else x+'=1'] for x in d],[]),capture_output=True,text=True,env={'LD_LIBRARY_PATH':R+'/dxc/d/lib'},cwd=W)
                    if r.returncode:
                        zle+=1
                        if zle<=3: print('BŁĄD',os.path.basename(plik),nm,st,z,len(ex)); print('\n'.join([l for l in r.stderr.split('\n') if 'error' in l][:6]))
    if not cicho or zle: print(('ŹLE ' if zle else 'OK  ')+os.path.basename(plik),nr,'przebiegów, błędów',zle)
    return zle
if __name__=='__main__':
    przygotuj(); s=0
    for p in sys.argv[1:]: s+=kompiluj(p)
    print('razem błędów',s)
