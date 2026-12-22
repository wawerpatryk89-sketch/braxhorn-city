"""Głowa byka jak trofeum na ścianę: rzeźba z brył (SDF → siatka), rogi, uszy, oczy, sierść."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
import numpy as np, os
PLIK='/home/claude/blend/premium/byk_glowa.npz'
def rzezba(h=.0046):
    from skimage import measure
    X=[np.arange(a,b,h,dtype=np.float32) for a,b in ((-.40,.40),(-.46,.56),(-.74,.30))]; x,y,z=np.meshgrid(*X,indexing='ij'); ax=np.abs(x)
    n=lambda *v:np.asarray(v,np.float32)
    def smin(a,b,k): q=np.clip(.5+.5*(b-a)/k,0,1); return b*(1-q)+a*q-k*q*(1-q)
    def smax(a,b,k): return -smin(-a,-b,k)
    def el(c,r,kat=0,skos=0,p=ax):   # kat: pochylenie w płaszczyźnie y-z, skos: w płaszczyźnie x-y
        u,v,w=p-c[0],y-c[1],z-c[2]
        if skos: cs,sn=np.cos(skos),np.sin(skos); u,v=u*cs+v*sn,-u*sn+v*cs
        if kat: cs,sn=np.cos(kat),np.sin(kat); v,w=v*cs+w*sn,-v*sn+w*cs
        k0=np.sqrt((u/r[0])**2+(v/r[1])**2+(w/r[2])**2)+1e-6; k1=np.sqrt((u/r[0]**2)**2+(v/r[1]**2)**2+(w/r[2]**2)**2)+1e-6; return k0*(k0-1)/k1
    def kap(a,b,r0,r1,sx=1,p=ax):
        a,b=n(*a),n(*b); d=b-a; u,v,w=(p-a[0]),y-a[1],z-a[2]; t=np.clip((u*d[0]+v*d[1]+w*d[2])/float(d@d),0,1); return np.sqrt(((u-t*d[0])/sx)**2+(v-t*d[1])**2+(w-t*d[2])**2)-(r0+(r1-r0)*t)
    P=.86   # pochylenie czoła
    d=el((0,-.015,.015),(.158,.115,.175),P-1.05)                      # czaszka
    d=smin(d,el((0,.02,.135),(.115,.085,.060)),.05)                   # guz między rogami
    d=smin(d,el((.098,-.045,-.035),(.060,.080,.080)),.045)            # oczodoły
    d=smin(d,kap((0,-.105,-.03),(0,-.285,-.285),.100,.070,1.0),.06)    # grzbiet nosa
    d=smin(d,kap((.030,-.12,-.05),(.030,-.29,-.27),.074,.056),.03)      # kanciasty nos
    d=smin(d,el((0,-.312,-.335),(.098,.070,.078),.25),.045)           # pysk
    d=smin(d,el((.050,-.352,-.318),(.047,.040,.048),.3),.022)          # skrzydła nosa
    d=smin(d,el((.052,-.345,-.375),(.045,.038,.030)),.022)            # górna warga
    d=smin(d,kap((0,.05,-.17),(0,-.235,-.385),.090,.050),.05)         # żuchwa
    d=smin(d,el((0,-.285,-.412),(.058,.050,.034),.35),.024)           # broda
    d=smin(d,el((.088,.030,-.120),(.055,.105,.130),-.55),.05)          # mięsień policzka
    d=smin(d,kap((.046,-.186,-.022),(.150,-.106,.018),.034,.030),.024)  # groźne brwi
    d=smin(d,kap((.112,-.115,-.085),(.070,-.235,-.225),.022,.012),.03)  # kość policzkowa
    d=smin(d,el((.100,.005,.120),(.062,.062,.055)),.035)              # nasada rogów
    k=kap((0,.06,-.03),(0,.62,-.13),.200,.330,.88); k=smin(k,el((0,.25,.10),(.15,.28,.13),-.10),.10); d=smin(d,k,.09)   # kark
    d=smin(d,kap((0,.02,-.26),(0,.58,-.50),.055,.13,.62),.10)          # podgardle
    d=smin(d,kap((.165,.10,-.10),(.235,.56,-.33),.045,.09),.09)         # mięśnie szyi
    # rzeźba w głąb
    d=smax(d,-el((.137,-.118,-.034),(.030,.034,.027),0,.35),.012)      # oczodół
    ob=np.sqrt((np.sqrt(((y+.112)/1.12)**2+((z+.034)/.92)**2)-.030)**2+((ax-.128-.25*(y+.112)))**2)-.0075; d=smin(d,ob,.010)   # powieki
    d=smax(d,-el((.054,-.398,-.316),(.016,.026,.021),.5,-.45),.012); d=smax(d,-kap((.062,-.382,-.318),(.084,-.352,-.303),.010,.005),.010)  # nozdrza
    for a,b,r0,r1 in (((0,-.372,-.392),(.050,-.352,-.398),.006,.006),((.050,-.352,-.398),(.082,-.285,-.382),.006,.007),((.082,-.285,-.382),(.094,-.205,-.330),.007,.003)): d=smax(d,-kap(a,b,r0,r1),.012)   # usta
    d=smax(d,-kap((0,-.412,-.33),(0,-.392,-.385),.004,.004),.012)       # rynienka nosa
    for i,(g,sz_) in enumerate(((0,.011),(.024,.010),(.047,.009))): u=(z-.050-g+.55*(ax-.05)+.25*(y+.15)); d=d+.0042*np.exp(-(u/sz_)**2)*np.clip((.125-ax)/.05,0,1)*np.clip((-.10-y)/.04,0,1)   # zmarszczone czoło
    fala=np.clip((y-.09)/.12,0,1)*np.clip((.56-y)/.05,0,1); d=d+fala*(.0075*np.sin(62*(y+.55*z+.02*np.sin(9*z)))+.004*np.sin(121*(y+.42*z)))*np.clip((.10-z)/.25,0,1)   # fałdy szyi
    d=smax(d,y-.50,.004); V,F,_,_=measure.marching_cubes(d,0,spacing=(h,)*3); V+=n(X[0][0],X[1][0],X[2][0]); return V.astype(np.float32),F.astype(np.int32)
if __name__=='__main__':
    V,F=rzezba(); np.savez_compressed(PLIK,V=V,F=F); print(V.shape,F.shape,V.min(0),V.max(0))
