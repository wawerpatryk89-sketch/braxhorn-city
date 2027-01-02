"""Drzwi dla czterech klasykow z jednobrylowym nadwoziem: wyciecie z zamknietej bryly, nowe szyby, zawias"""
import pickle,sys,numpy as np,manifold3d as m3,shapely,shapely.geometry as sg,mapbox_earcut as earcut
from shapely.ops import unary_union; from czesci import skladowe
from PIL import Image; import json
from ciecie import w_aucie,nor_aucie; from bryla import bryla; from kd_obrys import obrys
K=1.2944
TEX=json.load(open('/home/claude/work/tex.json'))
# xin: |x| wewnetrznej plaszczyzny drzwi wg wysokosci; xout: tuz poza blacha (dalej sa tylko lusterka); tyl: zawias z tylu
CFG={
 'klasyk_star_zielony':dict(karta=1.215,xin=[(0,.951),(1.55,.951),(1.6,.955),(1.95,.955),(2.1,.945),(2.35,.928),(3,.928)],xinP=[(0,.930),(1.45,.930),(1.5,.934),(1.85,.934),(1.97,.928),(2.17,.921),(2.37,.904),(3,.904)],lus=(1.56,2.25),xout=[(0,1.115),(1.33,1.100),(1.80,1.100),(1.95,1.062),(2.2,1.040),(3,1.030)],zap=.16,wneki=[(.494,1.772,.512,.745,1.25,1),(.494,1.772,.512,.845,1.25,-1)],kolo=('przod_prawe','przod_lewe'),przod=((-1.05,1.75),(1.05,2.68),(1.936,2.799,2.526,2.607,.06),[(-.4,2.2),(.4,2.2)])),
 'klasyk_star_pomaranczowy':dict(karta=1.11,xin=[(0,.929),(1.55,.929),(1.62,.944),(1.72,.944),(1.81,.905),(1.9,.948),(3,.944)],xinP=[(0,.921),(1.25,.921),(1.7,.929),(1.81,.896),(1.92,.935),(2.3,.933),(2.42,.915),(3,.915)],lus=(1.50,2.40),xout=[(0,1.120),(1.2,1.110),(1.68,1.105),(1.95,1.050),(3,1.040)],zap=.16,wneki=[(.476,2.036,.492,.765,1.25,1)],kolo=('przod_prawe','przod_lewe'),przod=((-1.05,1.7),(1.05,2.6),(1.86,2.90,2.35,2.72,.06),[(.3,2.1)])),
 'klasyk_syrena_niebieska':dict(xin=[(0,.70),(.655,.70),(.656,.612),(.8,.619),(.9,.629),(1.0,.645),(1.2,.628),(1.35,.610),(3,.600)],xout=[(0,.90),(.95,.90),(1.02,.86),(1.05,.72),(3,.70)],zap=.10,lus=(.94,.30),klamka=True,przod=((-.75,.9),(.75,1.52),(1.07,.666,1.36,.437,.05),[(.15,1.22)]),tylna=True,wneki=[(.354,1.226,.22,.60,1.0,-1),(.34,-1.061,.22,.70,1.0,-1),(.356,1.225,.22,.60,1.0,1),(.322,-1.059,.22,.70,1.0,1)]),
 'klasyk_zuk_bus':dict(jasne=True,dol=.768,xin=[(0,.760),(1.3,.760),(1.43,.752),(1.7,.735),(2.0,.717),(3,.700)],xout=[(0,.965),(3,.965)],zap=0,przod=((-.85,1.4),(.85,2.12),(1.5,1.86,2.0,1.57,.05),[(.3,1.8)]),bok=((1.40,1.44),(1.90,2.06),.66,(1.55,1.6))),
}
GAP=.002
def pas(a,b,s,z0=-3.5,z1=3.5):
    """bryla miedzy krzywymi |x|=a(y) i |x|=b(y), wyciagnieta wzdluz z"""
    L=[(x,y) for y,x in a]+[(x,y) for y,x in reversed(b)]; L=[(s*x,y) for x,y in L]
    if sg.Polygon(L).exterior.is_ccw is False: L=L[::-1]
    return m3.Manifold.extrude(m3.CrossSection([L]),z1-z0).translate((0,0,z0)).as_original()
def graniastoslup(pol,s,x0=.2,x1=1.7):
    """wielokat (z,y) wyciagniety wzdluz x po stronie s"""
    g=[pol] if pol.geom_type=='Polygon' else list(pol.geoms); cs=m3.CrossSection([np.array(q.exterior.coords)[:-1][::(1 if q.exterior.is_ccw else -1)] for q in g])
    M=m3.Manifold.extrude(cs,x1-x0)       # (a=z,b=y,c) -> x=s*(x0+c)
    return M.transform(np.array([[0,0,s,s*x0],[0,1,0,0],[1,0,0,0]],float)).as_original()
def kolor_uv(p,V,UV,T,wybor):
    """uv teksela o typowym kolorze lakieru"""
    im=np.asarray(Image.open(TEX[p]['_MainTex']).convert('RGB'),float); h,w=im.shape[:2]; c=UV[T[wybor]].mean(1); px=im[np.clip(((1-c[:,1])*h).astype(int),0,h-1),np.clip((c[:,0]*w).astype(int),0,w-1)]; md=np.median(px,0); d=np.abs(px-md).sum(1)
    k=np.argsort(d)[:200]; # gladkie otoczenie
    best=min(k,key=lambda i:im[max(0,int((1-c[i,1])*h)-4):int((1-c[i,1])*h)+5,max(0,int(c[i,0]*w)-4):int(c[i,0]*w)+5].std()); return c[best],md
def gladkie(P,nn,kat=42):
    """normalne rogow: srednia sasiednich scian odchylonych mniej niz kat, wazona katem w rogu"""
    k=len(P)
    if not k: return np.zeros((0,3))
    f=np.repeat(np.arange(k),3); v=P.reshape(-1,3); _,g=np.unique(np.round(v*2e4).astype(np.int64),axis=0,return_inverse=True); g=g.ravel(); e1=np.roll(P,-1,1)-P; e2=np.roll(P,1,1)-P; c=(e1*e2).sum(2)/np.maximum(1e-12,np.linalg.norm(e1,axis=2)*np.linalg.norm(e2,axis=2)); w=np.arccos(np.clip(c,-1,1)).ravel(); o=np.argsort(g,kind='stable'); gr=np.split(o,np.flatnonzero(np.diff(g[o]))+1); r=np.zeros((3*k,3)); cs=np.cos(np.radians(kat))
    for i in gr:
        n=nn[f[i]]; m=(n@n.T>cs)*w[i][None]; r[i]=m@n
    l=np.linalg.norm(r,axis=1,keepdims=True); return np.where(l>1e-9,r/np.maximum(l,1e-12),nn[f])
def wyjmij(M,idn,uvc,latki=(),inne={}):
    """Manifold -> v,n,uv,t bez zaslepek; sciany z ciecia: plaskie normalne, kolor lakieru"""
    m=M.to_mesh64(); pr=np.asarray(m.vert_properties); t=np.asarray(m.tri_verts).astype(np.int64); fid=np.asarray(m.face_id).astype(np.int64); ri=np.asarray(m.run_index).astype(np.int64)//3; ro=np.asarray(m.run_original_id); src=np.zeros(len(t),np.int64)
    for i,o in enumerate(ro): src[ri[i]:ri[i+1]]=o
    cialo=src==idn; zas=cialo&(fid>=10**7)&~np.isin(fid-10**7,latki); v=pr[:,:3]; A=t[cialo&~zas]; u,i=np.unique(A,return_inverse=True); n=pr[u,3:6]; n=n/np.maximum(1e-9,np.linalg.norm(n,axis=1,keepdims=True)); va,ua,ta=v[u],pr[u,6:8],i.reshape(-1,3)
    C=t[~cialo]; uvk=np.array([inne.get(int(o),uvc) for o in src[~cialo]]).reshape(-1,2); P=v[C]; nn=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); l=np.linalg.norm(nn,axis=1); ok=l>1e-12; P,nn,uvk=P[ok],nn[ok]/l[ok][:,None],uvk[ok]; k=len(P)
    nv=gladkie(P,nn)
    return dict(v=np.vstack([va,P.reshape(-1,3)]),n=np.vstack([n,nv]),uv=np.vstack([ua,np.repeat(uvk,3,0)]),t=np.vstack([ta,np.arange(3*k).reshape(-1,3)+len(va)]),ciete=k,zaslepki=int(zas.sum()))
def wlasna(M,uv):
    """czesc zrobiona od zera: jeden kolor, gladkie normalne, wspolne punkty"""
    m=M.to_mesh64(); P=np.asarray(m.vert_properties)[:,:3][np.asarray(m.tri_verts).astype(np.int64)]; nn=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); l=np.linalg.norm(nn,axis=1); ok=l>1e-12; P,nn=P[ok],nn[ok]/l[ok][:,None]; n=gladkie(P,nn); a=np.hstack([P.reshape(-1,3),n]); _,i,g=np.unique(np.round(a*1e4).astype(np.int64),axis=0,return_index=True,return_inverse=True); return dict(v=a[i,:3],n=a[i,3:],uv=np.tile(uv,(len(i),1)),t=g.reshape(-1,3))
def do_mm(W,g):
    A=W[:3,:3]; n=g['n']@A; n/=np.maximum(1e-9,np.linalg.norm(n,axis=1,keepdims=True)); return dict(name='',v=(g['v']*K-W[:3,3])@np.linalg.inv(A).T,n=n,uv=g['uv'],tri=[g['t']])
def ciemny_uv(p,poziom=34):
    im=np.asarray(Image.open(TEX[p]['_MainTex']).convert('RGB'),float); import cv2; g=cv2.blur(im,(15,15)); sd=cv2.blur((im-g)**2,(15,15)).sum(2); k=np.abs(g-poziom).sum(2)+sd*.5; i,j=np.unravel_index(k[10:-10,10:-10].argmin(),k[10:-10,10:-10].shape); return np.array([(j+10.5)/im.shape[1],1-(i+10.5)/im.shape[0]])
def walec(y,z,r,x0,x1,s):
    M=m3.Manifold.cylinder(x1-x0,r,r,96); return M.transform(np.array([[0,0,s,s*x0],[0,1,0,y],[1,0,0,z]],float)).as_original()
def szyba(pol,wz,gr=.004):
    """plaska tafla (z,y)->x=wz(z,y), dwie strony"""
    V=[];N=[];T=[];c=0
    for q in (getattr(pol,'geoms',[pol])):
        r=np.array(q.exterior.coords)[:-1]; f=earcut.triangulate_float64(r,np.array([len(r)],np.uint32)).reshape(-1,3).astype(int); x=wz(r); s=np.sign(x.mean())
        a=np.stack([x,r[:,1],r[:,0]],1)
        for zn,d in((1,gr/2),(-1,-gr/2)):
            v=a+np.array([s*d,0,0]); p=v[f]; n=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]); zle=n[:,0]*s*zn<0; ff=np.where(zle[:,None],f[:,::-1],f); g=np.cross(v[ff[0,1]]-v[ff[0,0]],v[ff[0,2]]-v[ff[0,0]]); g/=np.linalg.norm(g); V.append(v);N.append(np.tile(g,(len(v),1)));T.append(ff+c);c+=len(v)
    V=np.vstack(V); return dict(v=V,n=np.vstack(N),uv=np.zeros((len(V),2)),t=np.vstack(T))
def zawias_(p,c,d,xo,s):
    vt=d['v'][d['t']]; yb=1.4 if 'star' in p else .6 if 'syrena' in p else 1.1; sk=vt.reshape(-1,3); pr=sk[(np.abs(sk[:,1]-yb)<.25)&(np.abs(sk[:,0])<np.interp(yb,[a for a,_ in xo],[b for _,b in xo]))]; zk=(pr[:,2].min() if c.get('tyl') else pr[:,2].max()); kr=pr[np.abs(pr[:,2]-zk)<.03]
    return np.array([s*(np.abs(kr[:,0]).max()-.012),yb,zk+(.008 if c.get('tyl') else -.008)])
def lusterko(L,s,ciem,uvm):
    """okragle chromowane lusterko na nozce w miejscu pogniecionego"""
    b=L.bounding_box(); cx=s*max(abs(b[0]),abs(b[3]))-s*.045; cy=b[4]-.045; cz=(b[2]+b[5])/2; gl=m3.Manifold.sphere(.052,28).scale((1,1,.42)).translate((cx,cy,cz)); k=m3.Manifold.sphere(.007,10); st=m3.Manifold.batch_hull([k.translate((cx,cy-.03,cz)),k.translate((s*.80,1.0,cz+.03)),]); st2=m3.Manifold.batch_hull([k.translate((s*.80,1.0,cz+.03)),k.translate((s*.77,.985,cz+.035))]); q=m3.Manifold.batch_boolean([gl,st,st2],m3.OpType.Add).as_original(); ciem[q.original_id()]=uvm; print('   lusterko',np.round(b,3),np.round((cx,cy,cz),3)); return q
def klamka(D,s,ciem,uvm,P,zs=.355,zt=.594,zk=-.165,r=.107):
    """Syrena 105: klamka z przedniej krawedzi znika (w jej miejsce kawalek tej samej blachy z listwa), nowa jest przy tylnej krawedzi"""
    import okna,wnetrze as wn
    m=D.to_mesh64(); V=np.asarray(m.vert_properties)[:,:3]; T=np.asarray(m.tri_verts).astype(np.int64); d=.002; lo=np.array([-.29,.64]); Z=okna.glebia(np.stack([V[:,2],V[:,1],V[:,0]*s],1),T,lo,np.array([.71,.96]),d); zz=lo[0]+np.arange(Z.shape[0])*d; yy=lo[1]+np.arange(Z.shape[1])*d; A,B_=np.meshgrid(zz,yy,indexing='ij')
    def listwa(z0):
        w=[]
        for i in np.flatnonzero(np.abs(zz-z0)<.03):
            k=(yy>.77)&(yy<.87); t=np.abs(yy-.82)>.03; q=np.polyfit(yy[t&(Z[i]>0)],Z[i][t&(Z[i]>0)],2); e=Z[i]-np.polyval(q,yy); g=np.maximum(e*k-.003,0); 
            if g.sum()>0: w.append((g*yy).sum()/g.sum())
        return float(np.median(w))
    ys,yb,yk=listwa(zs),listwa(.45),listwa(zk); yt=yb+(yb-ys)/(.45-zs)*(zt-.45)
    def pw(z0,y0,a,b,yl):
        h=np.hypot(A-z0,B_-y0); k=(h>a)&(h<b)&(Z>0)&(np.abs(B_-yl)>.024)&(A<.690); f=lambda u,v:(lambda u,v:np.stack([np.ones(len(u)),u,v,u*u,u*v,v*v],1))(np.atleast_1d(u),np.atleast_1d(v)); wg=np.ones(k.sum()); M=f(A[k]-z0,B_[k]-y0)
        for _ in range(15): w=np.linalg.lstsq(M*wg[:,None],Z[k]*wg,rcond=None)[0]; e=np.abs(M@w-Z[k]); wg=1/np.sqrt(1+(e/.001)**2)
        return (lambda u,v:f(np.asarray(u)-z0,np.asarray(v)-y0)@w),float(np.median(e))
    fs,es=pw(zs,ys,r*.5,r+.012,ys); ft,et=pw(zt,yt,r+.001,r+.022,yt); fk,ek=pw(zk,yk-.045,0,.07,yk); xs,xt=float(fs(zs,ys)[0]),float(ft(zt,yt)[0])
    ks=lambda z0,y0,e:graniastoslup(sg.box(z0-r+.02,y0-.052,z0+r-.02,y0+.046).buffer(.02+e),s)
    lat=D^ks(zs,ys,.0012)^pas([(0,xs-.03),(3,xs-.03)],[(0,xs+.06),(3,xs+.06)],s)
    def gnij(v): v=np.asarray(v,float).copy(); u,w=v[:,2],v[:,1]; v[:,0]+=s*(ft(u+zt-zs,w+yt-ys)-fs(u,w)); v[:,2]+=zt-zs; v[:,1]+=yt-ys; return v
    lat=lat.refine_to_length(.03).warp_batch(gnij)^graniastoslup(P.buffer(-GAP,join_style='mitre'),s); D=(D-(ks(zt,yt,0)^pas([(0,xt-.024),(3,xt-.024)],[(0,xt+.06),(3,xt+.06)],s)))+lat
    y0=yk-.045; x0=float(fk(zk,y0)[0]); b=lambda a0,a1,c0,c1,e0,e1,q:wn.pud(min(s*a0,s*a1),max(s*a0,s*a1),c0,c1,e0,e1,q); H=m3.Manifold.batch_boolean([b(x0+.016,x0+.029,y0-.010,y0+.010,zk-.062,zk+.062,.0055),b(x0-.01,x0+.024,y0-.007,y0+.007,zk-.056,zk-.040,.004),b(x0-.01,x0+.024,y0-.007,y0+.007,zk+.040,zk+.056,.004),b(x0-.006,x0+.003,y0-.016,y0+.016,zk-.070,zk+.070,.0035)],m3.OpType.Add).as_original(); ciem[H.original_id()]=uvm
    return D+H,dict(listwa_y=[round(ys,3),round(yb,3),round(yt,3),round(yk,3)],odchylka_mm=[round(e*1000,2) for e in(es,et,ek)])
def zrob(p,N):
    c=CFG[p]; N=[dict(x) for x in N]; ik=[i for i,x in enumerate(N) if x['name']==p+'_korpus'][0]; x=N[ik]; V=w_aucie(x); T=x['mesh']['tri'][0]; UV=x['mesh']['uv']; idn=m3.Manifold.reserve_ids(1)
    B,r=bryla(V,np.hstack([nor_aucie(x),UV]),T,idn); assert B.status()==m3.Error.NoError; print(p,'bryla',B.num_tri(),r['petli'],'zatkanych dziur'); latki=[i for i,a in r['pole'].items() if a<.02 and r['sr'][i][1]>.95]; rap=dict(zalatane=len(latki))
    ciem={}; uvd=ciemny_uv(p); uvk=ciemny_uv(p,62)
    for y_,z_,r_,x0,x1,s_ in c.get('wneki',()): w_=walec(y_,z_,r_,x0,x1,s_); ciem[w_.original_id()]=uvd; v0=B.volume(); B=B-w_; rap.setdefault('wneki_cm3',[]).append(round((v0-B.volume())*1e6))
    import wnetrze; cl=V[T].mean(1); fl=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); sz_=sg.Polygon(obrys(p,'L',False)[0]).buffer(-.05); wl=(cl[:,0]<-.6)&(np.abs(fl[:,0])>.8*np.linalg.norm(fl,axis=1))&(cl[:,1]<(1.9 if 'star' in p else .95 if 'syrena' in p else 1.4))&shapely.contains_xy(sz_,cl[:,2],cl[:,1]); lak,_=kolor_uv(p,V,UV,T,wl); B,kier,rw=wnetrze.zmien(p,B,ciem,lak); assert B.status()==m3.Error.NoError; rap['wnetrze']=rw
    for lit,s,zn in(('L',-1,'FL'),('P',1,'FR')):
        q,_=obrys(p,lit,False); P=sg.Polygon(q).simplify(.0006); P=P&sg.box(-9,c.get('dol',-9),9,9); xo,xi=c['xout'],c['xin'] if lit=='L' else c.get('xinP',c['xin']); far=[(0,1.7),(3,1.7)]
        C=V[T].mean(1); fn=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); fn=fn[:,0]*s/np.maximum(1e-12,np.linalg.norm(fn,axis=1)); zw=np.sign((nor_aucie(x)[T].mean(1)*np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]])).sum(1).mean()); wyb=(C[:,0]*s>.6)&(fn*zw>.8)&(C[:,1]<(1.9 if 'star' in p else .95 if 'syrena' in p else 1.4))&shapely.contains_xy(P.buffer(-.03),C[:,2],C[:,1]); uvc,kol=kolor_uv(p,V,UV,T,wyb)
        if lit=='L': uszcz=[]
        uszcz.append((graniastoslup(P.buffer(GAP+.0003,join_style='mitre'),s)-graniastoslup(P.buffer(-GAP*.7,join_style='mitre'),s))^pas([(y,a+.004) for y,a in xi],[(y,a+.020) for y,a in xi],s))
        zb=[(y,a-.016) for y,a in xi]   # nadwozie ciete 16 mm glebiej niz drzwi: miejsce na boczek
        nd=graniastoslup(P.buffer(-GAP,join_style='mitre'),s)^pas(xi,xo,s); pb=pas(zb,xo,s); nb=graniastoslup(P.buffer(GAP,join_style='mitre'),s)^pb
        if not c.get('jasne'): ciem[pb.original_id()]=uvd
        if c['zap']: z=graniastoslup(P.buffer(c['zap'])&sg.box(c['lus'][1],c['lus'][0],9,9),s)^pas(xo,far,s); 
        D=B^nd; G=B-nb
        if c['zap']:
            L=B^z
            if c.get('klamka') and L.num_tri(): L=lusterko(L,s,ciem,wnetrze.teksel(p,(215,215,212),True)[0])
            D=m3.Manifold.batch_boolean([D,L],m3.OpType.Add); G=G-z
        assert D.status()==m3.Error.NoError and G.status()==m3.Error.NoError
        # luzne okruchy po drugiej stronie ciecia: czesci drzwi mniejsze niz 3 cm3 odpadaja
        cz=D.decompose(); duze=[d for d in cz if abs(d.volume())>3e-6]; D=m3.Manifold.batch_boolean(duze,m3.OpType.Add) if len(duze)>1 else duze[0]; d=wyjmij(D,idn,uvc,latki,ciem); B=G; piv=zawias_(p,c,d,xo,s)
        if c.get('klamka'): D,rap[zn+'_klamka']=klamka(D,s,ciem,wnetrze.teksel(p,(215,215,212),True)[0],P)
        osc=(graniastoslup(P.buffer(.14,join_style='mitre'),s)-graniastoslup(P.buffer(GAP,join_style='mitre'),s))^pas([(y,a-.03) for y,a in xi],xo,s); ob=[]
        for kat in(1.5,3,5,7,9,11,13,16,20,26,35,50,65):
            a=-np.radians(kat)*(1 if s<0 else -1)*(-1 if c.get('tyl') else 1); co,si=np.cos(a),np.sin(a); Rm=np.array([[co,0,si],[0,1,0],[-si,0,co]]); ob.append(osc.transform(np.c_[Rm,piv-Rm@piv]))
        D0=D.volume(); D=D-m3.Manifold.batch_boolean(ob,m3.OpType.Add); cz2=[q for q in D.decompose() if abs(q.volume())>3e-6]; D=m3.Manifold.batch_boolean(cz2,m3.OpType.Add) if len(cz2)>1 else cz2[0]; d=wyjmij(D,idn,uvc,latki,ciem)
        rap[zn]=dict(kolor=kol.round().tolist(),czesci=len(cz),zostaje=len(duze),tri=len(d['t']),ciete=d['ciete'],zaslepki=d['zaslepki'],obj=round(D.volume(),4),podebrane_cm3=round((D0-D.volume())*1e6))
        # okno: to, czego nie zaslania blacha drzwi
        vt=d['v'][d['t']]; xm=np.abs(vt[:,:,0]).max(1); lim=np.interp(vt[:,:,1].mean(1),[a for a,_ in xo],[b for _,b in xo]); blacha=vt[xm<lim+.002]; cien=unary_union([g for g in shapely.polygons(blacha[:,:,[2,1]]) if g.area>1e-9]).buffer(3e-4); ok=P.buffer(-.01).difference(cien); ok=[g for g in getattr(ok,'geoms',[ok]) if g.area>.01]
        # boczek: gladka tapicerka od progu okna w dol, z podlokietnikiem; zakrywa porwane wnetrze zrodla
        prog=min(g.bounds[1] for g in ok)-.012; Cb=P.buffer(-.007).buffer(-.02).buffer(.02)&sg.box(-9,c.get('karta',0),9,prog); a1=graniastoslup(Cb,s); a2=pas([(y,a-.010) for y,a in xi],[(y,a+.045) for y,a in xi],s); kar=a1^a2
        zs=(Cb.bounds[0]+Cb.bounds[2])/2; yp=prog-.20; pod=sg.box(zs-.15,yp-.008,zs+.15,yp+.008).buffer(.016); b1=graniastoslup(pod,s); b2=pas([(y,a-.052) for y,a in xi],[(y,a) for y,a in xi],s); pl_=b1^b2; kol=(pl_^B).volume()*1e6; rap[zn]['podlokietnik_w_kabinie_cm3']=round(kol,1)
        ob2=m3.Manifold.batch_boolean(ob,m3.OpType.Add).as_original(); kar=kar-ob2; pl_=pl_-ob2
        for q_ in(a1,a2,ob2): ciem[q_.original_id()]=uvk
        pr_=[]
        if c.get('klamka'): pr_=[((graniastoslup(P.buffer(-.012)&sg.box(min(g.bounds[0] for g in ok)-.01,prog-.05,max(g.bounds[2] for g in ok)+.01,prog+.0155),s)^pas([(y,a-.002) for y,a in xi],[(y,a+.056) for y,a in xi],s))-ob2).as_original()]; ciem[pr_[0].original_id()]=uvc
        for q_ in(b1,b2): ciem[q_.original_id()]=uvd
        D=m3.Manifold.batch_boolean([D,kar]+pr_+([pl_] if kol<.5 else []),m3.OpType.Add); cz2=[q for q in D.decompose() if abs(q.volume())>3e-6]; D=m3.Manifold.batch_boolean(cz2,m3.OpType.Add) if len(cz2)>1 else cz2[0]; assert D.status()==m3.Error.NoError; d=wyjmij(D,idn,uvc,latki,ciem); rap[zn].update(tri=len(d['t']),czesci_po=len(cz2))
        # plaszczyzna tafli: srodek grubosci ramy wokol okna
        pk=[];gr=[]
        for g in ok:
            ln=sg.Polygon(g.exterior).buffer(.012).exterior; 
            for w in np.linspace(0,ln.length,60,endpoint=False):
                h=ln.interpolate(w); z,y=h.x,h.y; a,b,e=[blacha[:,i][:,[2,1]] for i in range(3)]; cr=lambda m,n:m[:,0]*n[:,1]-m[:,1]*n[:,0]; Dd=cr(b-a,e-a); o=np.abs(Dd)>1e-12; Q=np.array([z,y]); w1=cr(Q-a,e-a)/np.where(o,Dd,1); w2=cr(b-a,Q-a)/np.where(o,Dd,1); hh=o&(w1>=0)&(w2>=0)&(w1+w2<=1)
                if hh.sum()<2: continue
                xx=np.abs(blacha[:,0,0]*(1-w1-w2)+blacha[:,1,0]*w1+blacha[:,2,0]*w2)[hh]
                if .01<np.ptp(xx)<.12: pk.append((1,y,z)); gr.append((xx.max()+xx.min())/2)
        w,_,_,_=np.linalg.lstsq(np.array(pk),np.array(gr),rcond=None); od=np.abs(np.array(pk)@w-gr); wz=lambda r:s*(w[0]+w[1]*r[:,1]+w[2]*r[:,0])
        tafle=sg.MultiPolygon([(sg.Polygon(g.exterior).buffer(.028,join_style='mitre')&P.buffer(-.012)).simplify(.002) for g in ok]); sz=szyba(tafle,wz); rap[zn].update(okien=len(ok),pole_okien=[round(g.area,3) for g in ok],tafla_odchylka_mm=round(float(np.median(od))*1000,1))
        # zawias
        rap[zn]['zawias']=np.round(piv,3).tolist(); rap.setdefault('_d',{})[zn]=(D,piv,s)
        R=N[0]['W']; W=np.eye(4); W[:3,:3]=np.eye(3)*np.linalg.norm(R[:3,:3],axis=0); W[:3,3]=piv*K; ip=len(N); N.append(dict(name='BX_DoorPivot_'+zn,W=W,L=np.linalg.inv(R)@W,parent=0,active=True,path=N[0]['path']+'/BX_DoorPivot_'+zn,tid=-1000-ip,nowy=True))
        ig=[i for i,y in enumerate(N) if y['name']=='szyby (nowe, w otwartych oknach)'][0]
        for nm,g,zr in(('blacha',d,ik),('szyba',sz,ig)): N.append(dict(name=f'{p}_drzwi_{zn}_{nm}',W=W.copy(),L=np.eye(4),parent=ip,active=True,path=N[ip]['path']+f'/{p}_drzwi_{zn}_{nm}',tid=-5000-len(N),mesh=do_mm(W,g),mats=N[zr]['mats'],ren=True,nowy=True,zrodlo=N[zr]['name'],zrodlo_i=zr))
        # stare tafle tego okna znikaja
        y=N[ig]; Vg=w_aucie(y); tg=y['mesh']['tri'][0]; l=skladowe(Vg,tg); zost=np.ones(len(tg),bool); U=unary_union(ok).buffer(.05)
        for k in np.unique(l):
            q_=Vg[np.unique(tg[l==k])]; sr=q_.mean(0)
            if (q_[:,0]*s>.3).all() and U.contains(sg.Point(sr[2],sr[1])) : zost&=l!=k
        rap[zn]['stare_szyby_usuniete']=int((~zost).sum()); m=y['mesh']; u,iv=np.unique(tg[zost],return_inverse=True); N[ig]=dict(y,mesh=dict(m,v=m['v'][u],n=m['n'][u],uv=None if m['uv'] is None else m['uv'][u],tri=[iv.reshape(-1,3)]))
    # przednia szyba (i trojkaty przy slupku w Zuku): nowa tafla w otworze zamiast starej, ktora wystawala
    import okna
    ig=[i for i,y in enumerate(N) if y['name']=='szyby (nowe, w otwartych oknach)'][0]; lo,hi,(y0,z0,y1,z1,lz),zi=c['przod']; pr=lambda a,b:z0+(b-y0)*(z1-z0)/(y1-y0)-lz; nowe=[]
    for z in zi: o=okna.tafla(V,T,lo,hi,pr,z); nowe.append(o); rap.setdefault('przod',[]).append((round(o['pole'],3),round(o['odch']*1000,1)))
    if c.get('tylna'):
        o=okna.tafla(np.stack([V[:,0],V[:,1],-V[:,2]],1),T,(-.75,1.0),(.75,1.47),lambda a,b:1.20+(b-1.08)*(.80-1.20)/.35-.2-.35*a*a,(.2,1.25)); o['v'][:,2]*=-1; o['n'][:,2]*=-1; o['t']=o['t'][:,::-1]; nowe.append(o); rap['tyl']=(round(o['pole'],3),round(o['odch']*1000,1))
    if 'bok' in c:
        lo,hi,pg,zz=c['bok']
        for s in(-1,1):
            U=np.stack([V[:,2],V[:,1],V[:,0]*s],1); o=okna.tafla(U,T,lo,hi,lambda a,b:np.full(a.shape,pg),zz); v_=o['v']; n_=o['n']; o['v']=np.stack([v_[:,2]*s,v_[:,1],v_[:,0]],1); o['n']=np.stack([n_[:,2]*s,n_[:,1],n_[:,0]],1); q=o['v'][o['t']]; zle=(np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0])*o['n'][o['t'][:,0]]).sum(1)<0; o['t'][zle]=o['t'][zle][:,::-1]; nowe.append(o); rap.setdefault('bok',[]).append((round(o['pole'],3),round(o['odch']*1000,1)))
    y=N[ig]; m=y['mesh']; Vg=w_aucie(y); tg=m['tri'][0]; l=skladowe(Vg,tg) if len(tg) else np.zeros(0,int); zost=np.ones(len(tg),bool)
    for k in np.unique(l):
        q_=Vg[np.unique(tg[l==k])]
        if (q_[:,2].max()>c['przod'][2][3]+.1 or (c.get('tylna') and q_[:,2].max()<-.85)) and np.ptp(q_[:,0])>.9: zost&=l!=k
    u,iv=np.unique(tg[zost],return_inverse=True); g=dict(v=np.vstack([Vg[u]]+[o['v'] for o in nowe]),n=np.vstack([nor_aucie(y)[u]]+[o['n'] for o in nowe]),uv=np.zeros((len(u)+sum(len(o['v']) for o in nowe),2)),t=iv.reshape(-1,3)); c_=len(u); tt=[g['t']]
    for o in nowe: tt.append(o['t']+c_); c_+=len(o['v'])
    g['t']=np.vstack(tt); N[ig]=dict(y,mesh=dict(do_mm(y['W'],g),name=m['name'])); rap['szyby']=dict(tri=(len([1 for _ in tg]),len(g['t'])))
    # prawe przednie kolo ciezarowek bylo mniejsze i nizej niz lewe: ten sam srodek i promien co po lewej
    if 'kolo' in c:
        zl,wz_=c['kolo']; il=[i for i,y in enumerate(N) if y['name']=='piasta kolo_'+wz_][0]; ip=[i for i,y in enumerate(N) if y['name']=='piasta kolo_'+zl][0]; pod=lambda i,r:i==r or (i>=0 and pod(N[i]['parent'],r)); R=lambda r:max(np.ptp((w_aucie(y))[:,1])/2 for i,y in enumerate(N) if y.get('mesh') and pod(i,r) and 'LOD' not in y['name']); f=R(il)/R(ip); p0=N[ip]['W'][:3,3].copy(); p1=p0.copy(); p1[1:]=N[il]['W'][1:3,3]; rap['kolo']=dict(skala=round(f,3),przesuniecie_mm=np.round((p1-p0)/K*1000,1).tolist())
        for i,y in enumerate(N):
            if not pod(i,ip): continue
            W=y['W'].copy(); W[:3,3]+=p1-p0; N[i]=dict(y,W=W)
            if i==ip: N[i]['L']=np.linalg.inv(N[y['parent']]['W'])@W; N[i]['przesuniety']=True
            if y.get('mesh'):
                # skala wokol osi: bok opony zostaje tej samej szerokosci
                v=(y['mesh']['v']@y['W'][:3,:3].T+y['W'][:3,3])-p0; v[:,1:]*=f; N[i]['mesh']=dict(y['mesh'],v=(v+p1-W[:3,3])@np.linalg.inv(W[:3,:3]).T); N[i]['zmieniony']=True
        # resztki starej opony takze w modelach z daleka
        for i,y in enumerate(N):
            if 'korpus LOD' not in y['name']: continue
            Vl=w_aucie(y); tl=y['mesh']['tri'][0]; zo=np.ones(len(tl),bool)
            for y_,z_,r_,x0,x1,s_ in c['wneki']: w_=(Vl[:,0]*s_>x0-.03)&(np.hypot(Vl[:,1]-y_,Vl[:,2]-z_)<r_); zo&=~w_[tl].all(1)
            u,iv=np.unique(tl[zo],return_inverse=True); m=y['mesh']; N[i]=dict(y,mesh=dict(m,v=m['v'][u],n=m['n'][u],uv=m['uv'][u],tri=[iv.reshape(-1,3)])); rap.setdefault('opona_z_daleka',[]).append(int((~zo).sum()))
    R0=N[0]['W']; Wk=np.eye(4); Wk[:3,:3]=kier['R']*np.linalg.norm(R0[:3,:3],axis=0)[0]; Wk[:3,3]=kier['o']*K; ip=len(N); N.append(dict(name='BX_Kierownica',W=Wk,L=np.linalg.inv(R0)@Wk,parent=0,active=True,path=N[0]['path']+'/BX_Kierownica',tid=-3000,nowy=True))
    gk=wlasna(wnetrze.wst(kier['bryla'],kier['R'],kier['o']),ciem[kier['bryla'].original_id()]); N.append(dict(name=p+'_kierownica',W=Wk.copy(),L=np.eye(4),parent=ip,active=True,path=N[ip]['path']+'/'+p+'_kierownica',tid=-6000,mesh=do_mm(Wk,gk),mats=N[ik]['mats'],ren=True,nowy=True,zrodlo=N[ik]['name'],zrodlo_i=ik)); rap['kierownica_tri']=len(gk['t'])
    for zn,(Dz,pv,s) in rap.pop('_d').items():
        w=[]
        for kat in(10,25,45,65):
            a=np.radians(kat)*(1 if s<0 else -1)*(-1 if c.get('tyl') else 1); co,si=np.cos(a),np.sin(a); Rm=np.array([[co,0,si],[0,1,0],[-si,0,co]]); X=Dz.transform(np.c_[Rm,pv-Rm@pv]); w.append(round((X^B).volume()*1e6,1))
        rap[zn]['zachodzi_cm3_przy_10_25_45_65']=w
    for us in uszcz: us=us.as_original(); ciem[us.original_id()]=uvd; B=B+us
    b=wyjmij(B,idn,uvc,latki,ciem); N[ik]=dict(x,mesh=dict(do_mm(x['W'],b),name=x['mesh']['name'])); rap['nadwozie']=dict(tri=(len(T),len(b['t'])),ciete=b['ciete'])
    return N,rap
if __name__=='__main__':
    for p in (sys.argv[1:] or CFG):
        N=pickle.load(open(f'nowe_{p}.pkl','rb')); N2,r=zrob(p,N); [print('  ',k,v) for k,v in r.items()]; pickle.dump(N2,open(f'drzwi_{p}.pkl','wb'))
