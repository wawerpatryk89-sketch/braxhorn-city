"""nowe wnetrza kabin: stare porwane deski, fotele i kierownice wyciete z bryly, w ich miejsce proste czyste czesci (kolory z tekstury auta)"""
import numpy as np,manifold3d as m3,json
from PIL import Image
TEX=json.load(open('/home/claude/work/tex.json'))
def teksel(p,rgb,metal=None,ile=9,kara=.6):
    """uv gladkiego miejsca tekstury o danym kolorze, matowego i nie metalicznego (albo metalicznego)"""
    import cv2
    im=np.asarray(Image.open(TEX[p]['_MainTex']).convert('RGB'),np.float32); ar=cv2.resize(np.asarray(Image.open(TEX[p]['_ARM']).convert('RGB'),np.float32),im.shape[1::-1]); g=cv2.blur(im,(ile,ile)); sd=cv2.blur((im-g)**2,(ile,ile)).sum(2); a=cv2.blur(ar,(ile,ile))
    k=np.abs(g-np.array(rgb,np.float32)).sum(2)+sd*.4+(kara*np.maximum(0,165-a[...,1])+a[...,2]*.8 if not metal else kara*a[...,1]+.5*(255-a[...,2])); b=8; i,j=np.unravel_index(k[b:-b,b:-b].argmin(),k[b:-b,b:-b].shape); i+=b;j+=b
    return np.array([(j+.5)/im.shape[1],1-(i+.5)/im.shape[0]]),g[i,j].round().tolist(),a[i,j].round().tolist()
def pud(x0,x1,y0,y1,z0,z1,r=.01,n=8):
    """pudelko z zaokraglonymi krawedziami"""
    k=m3.Manifold.sphere(r,n); return m3.Manifold.batch_hull([k.translate((x,y,z)) for x in(x0+r,x1-r) for y in(y0+r,y1-r) for z in(z0+r,z1-r)])
def osie(t):
    """obrot: lokalne +z wzdluz kolumny, od kierowcy w przod i w dol; t=kat kolumny od poziomu"""
    s,c=np.sin(t),np.cos(t); return np.array([[1,0,0],[0,c,-s],[0,s,c]],float)
def wst(M,R,o): return M.transform(np.c_[R,np.asarray(o,float)])
def kierownica(R=.2,r=.0125,ramiona=2):
    """lokalnie: plaszczyzna kola xy, +z od kierowcy"""
    T=m3.Manifold.revolve(m3.CrossSection.circle(r,10).translate((R,0)),40); cz=[T,m3.Manifold.cylinder(.05,.036,.030,20).translate((0,0,.0))]; kat=[0,180] if ramiona==2 else [0,180,270]
    for a in kat: cz.append(m3.Manifold.batch_hull([pud(.02,.05,-.016,.016,.010,.026,.006),pud(R-.012,R-.004,-.010,.010,-.005,.005,.004)]).rotate((0,0,a)))
    return m3.Manifold.batch_boolean(cz,m3.OpType.Add)
def fotel(xc,sz,y0,y1,z0,z1,yg,odch,gr=.10,pasy=5):
    """siedzisko z pasami i pochylone oparcie; y0 podstawa, y1 wierzch poduszki, yg wierzch oparcia, odch: o ile oparcie cofa sie u gory"""
    w=sz/pasy; x0=xc-sz/2; pod=[pud(x0+i*w,x0+(i+1)*w,y1-.07,y1,z0,z1,.018) for i in range(pasy)]; baza=pud(x0+.02,x0+sz-.02,y0,y1-.05,z0+.02,z1-.03,.01)
    op=[]; kul=m3.Manifold.sphere(.018,8)
    for i in range(pasy):
        a,b=x0+i*w+.018,x0+(i+1)*w-.018; op.append(m3.Manifold.batch_hull([kul.translate((x,y,z+d)) for x in(a,b) for y,z in((y1-.03,z0+gr*.6),(yg-.018,z0+gr*.6-odch)) for d in(0,-gr+.036)]))
    return pod+op,[baza]
# wytnij: bryly usuwane; doloz: (kolor, bryla); kier: srodek, kat kolumny, promien, ramiona
def opis(p):
    if p=='klasyk_zuk_bus':
        w=[pud(-.70,.70,.875,1.60,.375,1.555,.004,4),pud(-.75,.75,.875,1.34,.575,1.375,.004,4),wst(m3.Manifold.cylinder(.16,.30,.30,40).translate((0,0,-.08)),osie(np.radians(46.5)),(-.40,1.565,1.18)),pud(-.70,.70,1.515,1.58,1.50,1.66,.004,4)]
        d=[('guma',pud(-.705,.705,.862,.884,.37,1.56,.004,4)),('guma',pud(-.755,.755,.862,.884,.57,1.38,.004,4)),('deska',pud(-.71,.71,1.24,1.525,1.395,1.60,.03)),('deska',pud(-.71,.71,1.495,1.53,1.38,1.70,.014)),('ciemny',pud(-.15,.15,.87,1.06,.60,1.50,.04)),('ciemny',pud(-.56,-.24,1.49,1.60,1.40,1.52,.03)),('jasny',wst(m3.Manifold.cylinder(.012,.046,.046,28),np.eye(3),(-.46,1.548,1.392))),('jasny',wst(m3.Manifold.cylinder(.012,.046,.046,28),np.eye(3),(-.34,1.548,1.392)))]
        for xc in(-.40,.40): a,b=fotel(xc,.46,.875,1.075,.60,1.08,1.66,.10); d+=[('tapicerka',q) for q in a]+[('ciemny',q) for q in b]
        for x in(-.52,-.42,-.28): d.append(('ciemny',pud(x-.03,x+.03,.98,1.05,1.47,1.50,.006)))
        d+=[('sufit',pud(-.68,.68,1.992,2.03,-2.0,1.45,.004,4))]
        return w,d,((-.40,1.565,1.18),np.radians(46.5),.205,2,.40)
    if p=='klasyk_syrena_niebieska':
        w=[pud(-.57,.57,.365,1.10,-.64,.49,.004,4),pud(-.42,.42,.365,1.10,-.98,-.60,.004,4),pud(-.70,.70,.372,.665,-.275,.645,.004,4),pud(-.57,.57,.365,.84,.45,.645,.004,4),wst(m3.Manifold.cylinder(.16,.27,.27,40).translate((0,0,-.09)),osie(np.radians(22)),(-.35,1.0,.40))]
        d=[('guma',pud(-.58,.58,.355,.378,-.63,.65,.004,4)),('guma',pud(-.47,-.415,.335,1.02,-1.34,-.62,.004,4)),('guma',pud(.415,.47,.335,1.02,-1.34,-.62,.004,4)),('guma',pud(-.47,.47,.335,1.02,-1.34,-.96,.004,4)),('guma',pud(-.47,.47,.335,.378,-1.34,-.60,.004,4)),('guma',pud(-.70,.70,.355,.378,-.28,.65,.004,4)),('lakier',pud(-.585,.585,.86,1.075,.475,.62,.03)),('ciemny',pud(-.50,-.20,.93,1.05,.455,.50,.02)),('jasny',wst(m3.Manifold.cylinder(.010,.042,.042,28),np.eye(3),(-.41,.99,.449))),('jasny',wst(m3.Manifold.cylinder(.010,.042,.042,28),np.eye(3),(-.29,.99,.449)))]
        for xc in(-.31,.31): a,b=fotel(xc,.50,.37,.545,-.12,.36,1.06,.13); d+=[('tapicerka',q) for q in a]+[('ciemny',q) for q in b]
        a,b=fotel(0,.82,.37,.55,-.86,-.46,.99,.06,pasy=7); d+=[('tapicerka',q) for q in a]+[('ciemny',q) for q in b]
        for x in(-.45,-.35,-.22): d.append(('ciemny',pud(x-.025,x+.025,.46,.53,.60,.625,.006)))
        return w,d,((-.35,1.0,.40),np.radians(22),.19,2,.20)
    if p=='klasyk_star_zielony':
        o=(-.585,1.86,2.475); t=np.radians(59.3); R=osie(t); w=[wst(m3.Manifold.cylinder(.09,.27,.27,40).translate((0,0,-.05)),R,o),wst(m3.Manifold.cylinder(.13,.13,.06,30),R,o),pud(-.88,-.34,1.50,1.82,2.40,2.655,.004,4)]; return w,[('czarny',pud(-.80,-.42,1.575,1.815,2.615,2.72,.02))]+[('jasny',m3.Manifold.cylinder(.012,.052,.052,28).translate((x,1.70,2.608))) for x in(-.69,-.53)],(o,t,.21,2,.62)
    o=(-.585,1.835,2.54); t=np.radians(64.2); R=osie(t); w=[wst(m3.Manifold.cylinder(.09,.25,.25,40).translate((0,0,-.05)),R,o),wst(m3.Manifold.cylinder(.11,.12,.06,30),R,o)]; return w,[],(o,t,.20,2,.22)
KOL={'guma':(30,30,31),'deska':(44,44,46),'ciemny':(34,34,35),'jasny':(205,200,188),'tapicerka':(84,80,76),'czarny':(22,22,23)}
def zmien(p,B,ciem,lakier):
    """zwraca nowa bryle i dane kierownicy; kolory dopisuje do ciem (id bryly -> uv)"""
    uv={}; rap={}
    for k,c in KOL.items(): uv[k],a,b=teksel(p,c); rap[k]=(a,b)
    uv['lakier']=uv['sufit']=lakier; w,d,k=opis(p); W=m3.Manifold.batch_boolean(w,m3.OpType.Add).as_original(); ciem[W.original_id()]=uv['lakier'] if p in('klasyk_zuk_bus','klasyk_syrena_niebieska') else uv['czarny']; B=B-W
    o,t,R,ram,dl=k; M=osie(t); kol=wst(m3.Manifold.cylinder(dl,.019,.019,16).translate((0,0,.03)),M,o); d=d+[('czarny',kol)]
    cz=[q for q in B.decompose()]; x0,y0,z0,x1,y1,z1=W.bounding_box(); cz2=[]; rz=0
    for q in cz:
        b=q.bounding_box(); srodek=b[0]>x0-.05 and b[3]<x1+.05 and b[1]>y0-.05 and b[4]<y1+.05 and b[2]>z0-.05 and b[5]<z1+.05
        if srodek and abs(q.volume())<4e-3: rz+=1
        else: cz2.append(q)
    gr={}
    for kl,q in d: gr.setdefault(kl,[]).append(q)
    dod=[]
    for kl,L in gr.items(): q=m3.Manifold.batch_boolean(L,m3.OpType.Add).as_original(); ciem[q.original_id()]=uv[kl]; dod.append(q)
    B=m3.Manifold.batch_boolean(cz2+dod,m3.OpType.Add); rap['okruchy']=rz; rap['tri_wnetrza']=sum(q.num_tri() for q in dod)
    ko=kierownica(R,ramiona=ram).as_original(); ciem[ko.original_id()]=uv['czarny']; return B,dict(o=np.array(o),R=M,bryla=ko),rap
