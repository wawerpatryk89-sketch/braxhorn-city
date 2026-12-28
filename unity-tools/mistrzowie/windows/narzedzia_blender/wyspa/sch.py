import sys; sys.path.insert(0,'.'); from gl import wczytaj; import numpy as np
U='/mnt/user-data/uploads/BRAXHORN/ProjektURP/Assets/WyspaZwierzat/'
h=np.fromfile(U+'Teren/wysokosc_4097_16bit.raw','<u2').reshape(4097,4097).astype('f4')/65535*250-50
def g(x,z):
    a=(np.asarray(x)+1024)*2; b=(np.asarray(z)+1024)*2; i=np.floor(a).astype(int); j=np.floor(b).astype(int); u=a-i; w=b-j; return h[j,i]*(1-u)*(1-w)+h[j,i+1]*u*(1-w)+h[j+1,i]*(1-u)*w+h[j+1,i+1]*u*w
def gora(v,t):
    # próbki górnych powierzchni
    a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]; n=np.cross(b-a,c-a); l=np.linalg.norm(n,axis=1)+1e-9; s=abs(n[:,1]/l)>.8; return (a[s]+b[s]+c[s])/3
if __name__=='__main__':
    for f in ('kolizje_dojscia_i_wieze','kolizje_skoki','kolizje_budowli'):
        o,_=wczytaj(U+'Kolizje/'+f+'.glb')
        for n,m,v,t in o:
            if not any(k in n for k in ('schod','stopnie','kladka','pomost','wyjscie')): continue
            p=gora(v,t); 
            if len(p)==0: continue
            d=g(p[:,0],p[:,2])-p[:,1]; zle=(d>.12)&(d<6); print('%-42s %4d powierzchni, teren wyżej o >12 cm w %3d, najwięcej %.1f m'%(n,len(p),zle.sum(),d.max()), 'x %.0f..%.0f z %.0f..%.0f y %.0f..%.0f'%(p[:,0].min(),p[:,0].max(),p[:,2].min(),p[:,2].max(),p[:,1].min(),p[:,1].max()))
