# progi budynkow: ziemia dochodzi do podlogi, wchodzi sie bez podskoku
from wy import *
Hn=np.load('/tmp/Hn.npy'); gx=np.arange(N)/2-1024
B={'wypozyczalnia_jeepow':(4.52,105.0,139.0,-273.5,-260.5),'kasa':(4.32,31.4,40.6,-289.1,-282.9),'toalety_przystan':(4.22,61.4,70.6,-295.6,-288.4),'beach_bar':(3.55,-71.4,-52.6,-311.9,-298.1),'bar_przy_plazy':(3.74,-360.1,-343.9,-214.1,-197.9),'stacja':(4.32,-179.6,-164.4,-278.6,-269.4),'toalety_plaza':(4.42,-304.6,-295.4,-215.6,-208.4),'domek':(16.25,-203.2,-190.3,-147.0,-133.8),
'szyba02':(25.22,26.3,39.5,275.2,286.2),'szyba03':(22.33,116.,128.,-60.8,-55.2),'s1':(20.87,59.7,66.3,-2.2,4.2),'s2':(10.34,-271.6,-265.4,124.4,129.6),'s3':(14.87,-86.3,-81.7,203.1,208.9),'s4':(34.97,116.5,122.5,288.7,295.3),'s5':(75.01,334.7,340.3,295.3,301.7),'s7':(21.35,-80.7,-74.3,-25.8,-19.2),'s8':(23.61,376.4,382.6,-125.8,-119.2),'s9':(6.61,-528.7,-524.3,-44.4,-38.6),'s10':(2.51,-461.,-455.,-211.3,-206.7)}
S=np.load('/tmp/S.npy'); from scipy.spatial import cKDTree; T=cKDTree(S[:,[0,2]])
for n,(y,x0,x1,z0,z1) in B.items():
    i0,i1,k0,k1=[int((v+1024)*2) for v in(x0-4,x1+4,z0-4,z1+4)]; X,Z=np.meshgrid(gx[i0:i1],gx[k0:k1]); d=np.hypot(np.maximum(0,np.maximum(x0-X,X-x1)),np.maximum(0,np.maximum(z0-Z,Z-z1))); h=Hn[k0:k1,i0:i1]; de=(y-.06)-h; r=np.where(de>0,de*np.clip((1.3-de)/.5,0,1),0); u=np.clip((d-.7)/2.3,0,1); w=1-u*u*(3-2*u); 
    in_=d<=0; w[in_]=np.where((np.minimum(np.minimum(X-x0,x1-X),np.minimum(Z-z0,z1-Z))[in_]<.6),1,0)     # pod podloga zostaje nizej
    sc=T.query(np.c_[X.ravel(),Z.ravel()])[0].reshape(X.shape)<1.6; w[sc]=0; h+=r*w; np.minimum(h,y-.06+np.maximum(0,d-.8)*1.0+np.where(d>3.9,99,0),out=h); print(n,'podniesione do %.2f'%(r*w).max(),'nad podloga max %.2f'%(h[in_]-y).max())
np.save('/tmp/Hn2.npy',Hn)
