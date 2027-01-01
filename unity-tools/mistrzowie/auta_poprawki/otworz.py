import numpy as np,copy
def osQ(q): x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def obrotY(a): a=np.radians(a); c,s=np.cos(a),np.sin(a); return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def drzwi(N,t=1.,zagniezdzone=True,pokrywa=0.):
    """ustawia skrzydla jak BraxChampionsDrzwiSalonu.Obroc(); zagniezdzone=False = po poprawce kodu"""
    N=[dict(x) for x in N]; tid={x['tid']:i for i,x in enumerate(N)}; L=[x['L'].copy() for x in N]; n=0
    for x in N:
        for m in x.get('mono',[]):
            if 'skrzydla' not in m: continue
            if len(m['kanaly']):
                for k in m['kanaly']:
                    i=tid.get(k['cel']['m_PathID']); 
                    if i is None or not k['klatki']: continue
                    f=pokrywa if k['pokrywa'] else t if k['drzwi'] else max(t,pokrywa)
                    kl=k['klatki']; g=min(1,f)*(len(kl)-1); a=int(g); b=min(a+1,len(kl)-1); V=lambda q:np.array([q['x'],q['y'],q['z'],q['w']])
                    v=V(kl[a])*(1-g+a)+V(kl[b])*(g-a)
                    if k['pozycja']: L[i][:3,3]=v[:3]
                    else:
                        s=np.linalg.norm(L[i][:3,:3],axis=0); L[i][:3,:3]=osQ(v/np.linalg.norm(v))*s; 
                    n+=1
                continue
            zaw=[tid.get(s['zawias']['m_PathID']) for s in m['skrzydla']]
            for s,i in zip(m['skrzydla'],zaw):
                if i is None: continue
                if not zagniezdzone:
                    p=N[i]['parent']; 
                    while p>=0 and p not in zaw: p=N[p]['parent']
                    if p>=0: continue
                sk=np.linalg.norm(L[i][:3,:3],axis=0); R=L[i][:3,:3]/sk
                L[i][:3,:3]=(R@obrotY((65 if s['lewe'] else -65)*t))*sk; n+=1
    for i,x in enumerate(N):
        x['W']=L[i] if x['parent']<0 else N[x['parent']]['W']@L[i]
    # korzen: W = inv(root)@L(root) = I
    R0=np.linalg.inv(N[0]['W'])
    for x in N: x['W']=R0@x['W']
    return N,n
