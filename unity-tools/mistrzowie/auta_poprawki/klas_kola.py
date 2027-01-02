"""Star 28, Star 200, Zuk i niebieska Syrena: kola z daleka z okraglego kola z bliska"""
import pickle,glob,re,numpy as np,meshoptimizer as mo,buduj
from okraglosc import kat
PL={'klasyk_star_zielony':'*STAR_200*','klasyk_star_pomaranczowy':'*STAR_28*','klasyk_syrena_niebieska':'KLASYK_SYRENA*','klasyk_zuk_bus':'*UK_A07*'}
def prosta(m,ile,bl):
    t=m['tri'][0]; u,iv=np.unique(t,return_inverse=True); P=m['v'][u].astype(np.float32).copy(); d=np.zeros(t.size,np.uint32); e=np.zeros(1,np.float32)
    n=mo.simplify(d,iv.ravel().astype(np.uint32).copy(),P,target_index_count=ile*3,target_error=bl,options=mo.SIMPLIFY_ERROR_ABSOLUTE|8,result_error=e); f=d[:n].reshape(-1,3).astype(int); w,i2=np.unique(f,return_inverse=True); s=u[w]
    return dict(name=m['name'],v=m['v'][s],n=m['n'][s],uv=None if m['uv'] is None else m['uv'][s],tri=[i2.reshape(-1,3)])
def zrob(p,w):
    N0=pickle.load(open(glob.glob('klasyki/'+w)[0],'rb')); N=[dict(x) for x in N0]; print('==',p,N[0]['name'][:40],[x['name'] for x in N if x['name'].startswith('klasyk')][:1])
    for i,x in enumerate(N):
        m=re.match(r'(klasyk_.*_kolo\w*) LOD([12])$',x['name'])
        if not m: continue
        z=[y for y in N0 if y['name']==m[1] and y['parent']==x['parent']][0]['mesh']; st=x['mesh']; l=int(m[2]); n=len(st['tri'][0])
        q=prosta(z,int(n*(1.1 if l==1 else 1.4)),.006 if l==1 else .05 if 'star' in p else .02); r=lambda g:kat((g['v']@x['W'][:3,:3].T)[:,1:3]-(lambda a:(a.min(0)+a.max(0))/2)((g['v']@x['W'][:3,:3].T)[:,1:3]))[2]
        x['mesh']=q; print('  ',x['name'][-28:],'tri',n,'->',len(q['tri'][0]),'mm %.1f -> %.1f'%(r(st),r(q)))
    return N0,N
if __name__=='__main__':
    for p,w in PL.items():
        N0,N=zrob(p,w); N0[0]['name']=N[0]['name']=p+' | GLB'; print('  ',buduj.zapisz(N0,N,p)); pickle.dump(N,open(f'nowe_{p}.pkl','wb'))
