from wy import *
Hn=np.load('/tmp/Hn.npy')
class Kol:
    def __init__(s,pl,fil):
        T=[];N_=[]
        for f in pl:
            for nm,m,v,t in glb(U+'Kolizje/'+f+'.glb'):
                if any(q in nm for q in fil): T.append(v[t]); N_+= [nm]*len(t)
        s.T=np.concatenate(T); s.n=N_; s.lo=s.T[:,:,[0,2]].min(1); s.hi=s.T[:,:,[0,2]].max(1)
    def y(s,x,z):
        i=np.where((s.lo[:,0]<=x)&(s.hi[:,0]>=x)&(s.lo[:,1]<=z)&(s.hi[:,1]>=z))[0]; r=[]
        for k in i:
            a,b,c=s.T[k]; d=(b[0]-a[0])*(c[2]-a[2])-(c[0]-a[0])*(b[2]-a[2])
            if abs(d)<1e-9: continue
            u=((x-a[0])*(c[2]-a[2])-(c[0]-a[0])*(z-a[2]))/d; w=((b[0]-a[0])*(z-a[2])-(x-a[0])*(b[2]-a[2]))/d
            if u>=-1e-6 and w>=-1e-6 and u+w<=1+1e-6: r.append(round(float(a[1]+u*(b[1]-a[1])+w*(c[1]-a[1])),2))
        return sorted(set(r))
if __name__=='__main__':
    K=Kol(['kolizje_budowli'],['KOL_toalety_przystan','KOL_kasa'])
    for n,x,zs in(('toalety',67.95,np.arange(-298.6,-291,.4)),('kasa',38.65,np.arange(-291.6,-284.5,.4))):
        print(n); 
        for z in zs: print('  z %.1f ziemia %.2f bryly %s'%(z,g(Hn,x,z),[q for q in K.y(x,z)]))
