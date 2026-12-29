from porown import *; from scipy.optimize import minimize
baz=dict(v=1.12,T=1.0,Dp=.65,Dt=.65)
def ust(x): 
    ob,obp,sP,sT,g,gP,l0,l2=x; return dict(baz,obn=ob,obn_p=obp,srP=sP,srT=sT,gora=np.clip(g,.004,.022),goraP=np.clip(gP,.003,.016),lop=(l0,(l0+l2)*.5,l2,(l0+l2)*.45,l0+1))
W={'lokiec':1,'nadg':.6,'kolano':1,'skok':1,'ramie':.7,'przedr':.7,'udo':.8,'podudzie':.7}
def koszt(x):
    try: c=Chod(sz,**ust(x))
    except Exception: return 1e6
    fp=c.przod; a,_=katy(c,fp+1e-3); b,_=katy(c,fp+c.Dp/2); h,_=katy(c,1e-3); m,_=katy(c,c.Dt/2); s=0
    for k in TY: u=(a,b) if k in('lokiec','nadg','ramie','przedr') else (h,m); s+=W[k]*((u[0][k]-TY[k][0])**2+(u[1][k]-TY[k][1])**2)
    r=wyprost(sz,c,16).max(); s+=2e5*max(0,r-.962)**2*10; s+=3e4*(x[2]**2*2+x[3]**2)*.5+ (max(0,abs(x[6])-16)**2+max(0,abs(x[7])-22)**2)*50+1e5*(max(0,-x[0]-.055)**2+max(0,-x[1]-.02)**2)+4e5*max(0,x[1]-x[0]-.062)**2; return s

