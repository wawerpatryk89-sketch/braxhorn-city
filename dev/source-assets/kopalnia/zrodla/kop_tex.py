"""4K surfaces of the mine. Every map is composed from photographed scans (Poly Haven, CC0). Mask = R metallic, G AO, B 1, A smoothness"""
import real, tex, sys, time, numpy as np; from tex import *; from real import L, lum, neutral, rs, soft, photo, S; from PIL import Image
OUTK='/home/claude/work/Assets/Kopalnia/Textures'; tex.OUT=OUTK; real.OUT=OUTK; nsave=real.nsave
def sc(n,c,q=89): Image.fromarray((np.clip(c,0,1)*255+.5).astype(np.uint8)).save(f'{OUTK}/{n}_BaseColor.jpg',quality=q,subsampling=0 if q>90 else 2,optimize=True)
def sn(n,a,k=1.,q=87): real.OUT=OUTK; nsave(n,a,k,q)
def sm(n,m,ao,s):
    h,w=s.shape; f=lambda x:(np.round(np.clip(np.broadcast_to(np.asarray(x,F),(h,w)),0,1)*42)*6).astype(np.uint8); Image.fromarray(np.stack([f(m),f(ao),np.full((h,w),255,np.uint8),f(s)],-1),'RGBA').save(f'{OUTK}/{n}_Mask.png',compress_level=7)
def patch(seed,t=0.,w=.55):
    """irregular cover 0..1: several scales together, so there are no round blobs"""
    z=.55*soft(seed,1,1,9)+.5*soft(seed+1,1,6,45)+.45*soft(seed+2,1,40,300)+.25*soft(seed+3,1,250,1500); z/=z.std(); return ss(t-w,t+w,z)
def eq(k,x,m): return x
def two(a,b,ra,rb,m,roll=(700,1500)): return lambda k:(mix if k in('col','nor') else lerp)(L(a,k,ra),L(b,k,rb,roll),m)
def rock():
    """tunnel wall: layered dark rock, two scans blended, 4.84 m"""
    m=patch(401); q=two('dark_rock','dark_rock_02',2,2,m); A,B=L('dark_rock',rep=2),L('dark_rock_02',rep=2,roll=(700,1500)); c=mix(A,neutral(B,A.reshape(-1,3).mean(0)*1.12),m); del A,B; st=ss(.6,2.,soft(403,1,1,14)); c=c*2.05*(1+.16*st)[...,None]; c=c*.75+c.mean(-1,keepdims=True)*.25*col(1.04,1,.95); sc('RockWall',c,91); sn('RockWall',q('nor')); wet=ss(1.,2.2,soft(404,1,1,20)); sm('RockWall',0,q('ao'),np.clip(1.02-q('rough'),.05,.45)+.30*wet); h=q('disp'); Image.fromarray((np.clip(h,0,1)*65535).astype(np.uint16)).resize((1024,1024)).save('/home/claude/work/real/RockWall_h.png')
def coal():
    """coal seam: the same kind of broken rock, black, with a glossy break, 2.42 m"""
    c=L('dark_rock'); g=lum(c); g=g/g.mean(); h=L('dark_rock','disp'); v=np.clip(g,.25,2.6)**1.35*.105; band=.5+.5*np.sin((np.mgrid[0:N,0:N][0]/N*7+.25*soft(411,1,1,10))*2*np.pi); c=v[...,None]*col(.96,.98,1.04)*(1+.18*(band-.5))[...,None]; sc('CoalSeam',c,91); sn('CoalSeam',L('dark_rock','nor'),1.1); sm('CoalSeam',0,L('dark_rock','ao'),np.clip(.30+.34*(1-L('dark_rock','rough'))+.22*ss(.9,1.6,g)+.10*(band-.5),.1,.72))
def floor():
    """haulage way: trodden stone and mud under coal dust, puddles, 4.5 m"""
    m=patch(421); q=two('stony_dirt_path','mud_forest',2,2,m); c=q('col'); g=lum(c)[...,None]; c=c*.45+g*.55; c=c*1.05+.01; h=q('disp'); p=ss(.75,1.5,soft(423,1,1,9)-.9*(h-h.mean())/(h.std()+1e-6)*.35); c=c*(1-.5*p)[...,None]; n=mix(q('nor'),np.broadcast_to(col(.5,.5,1),(N,N,3)),p*.93); sc('MineFloor',c); sn('MineFloor',n); sm('MineFloor',0,lerp(q('ao'),1,p),lerp(np.clip(1.05-q('rough'),.08,.35),.95,p))
def _dirt():
    m=ss(-.4,.6,soft(431,1,1,8)+.35*soft(432,1,8,60)); return m,two('rocky_trail_02','brown_mud',2,3,m)
def dirt():
    """forest haul road, 4 m"""
    m=patch(431,.5); A=two('rocky_trail_02','stony_dirt_path',2,2,m); a_,b_=L('rocky_trail_02',rep=2),L('stony_dirt_path',rep=2,roll=(700,1500)); c=mix(neutral(a_,col(.40,.355,.285)),neutral(b_,col(.31,.285,.235)),m); del a_,b_; g=lum(c)[...,None]; c=c*.72+g*.28*col(1.05,1.0,.93); from scipy import ndimage as ndi; coal=patch(434,1.1,.9); c=c*(1-.13*coal)[...,None]; lo=ndi.zoom(ndi.gaussian_filter(lum(c)[::8,::8],22,mode='wrap'),8,order=1)[:N,:N]; c=c*((lo.mean()/lo)**.85)[...,None]; h=A('disp'); p=ss(1.3,1.9,soft(438,1,1,8)+.25*soft(439,1,8,90)-(h-h.mean())/(h.std()+1e-6)*.3); c=c*(1-.16*p)[...,None]; n=mix(A('nor'),np.broadcast_to(col(.5,.5,1),(N,N,3)),p*.9); np.savez('/home/claude/work/real/dirt.npz',c=(c*255).astype(np.uint8),n=(n*255).astype(np.uint8),ao=(A('ao')*255).astype(np.uint8),s=(np.clip(lerp(np.clip(1.05-A('rough'),.06,.3),.92,p),0,1)*255).astype(np.uint8),h=(h*255).astype(np.uint8)); sc('DirtRoad',c); sn('DirtRoad',n); sm('DirtRoad',0,lerp(A('ao'),1,p),lerp(np.clip(1.05-A('rough'),.06,.3),.92,p))
def forest():
    """forest floor: soil with twigs, needles and a little moss, 4 m"""
    m=patch(441,-.1,.9)*.85; t=patch(447,1.25,.5)*.75; q=two('forest_ground_06','forest_leaves_04',2,2,m); A,B,C=L('forest_ground_06',rep=2),L('forest_leaves_04',rep=2,roll=(700,1500)),L('forrest_ground_01','col',2,(300,900)); B=neutral(B,A.reshape(-1,3).mean(0)*col(1.16,1.06,.98)); C=neutral(C,A.reshape(-1,3).mean(0)*col(.98,1.06,.86)); c=mix(mix(A,B,m),C,t); c=c*.85+c.mean(-1,keepdims=True)*.15; del A,B,C
    n=mix(q('nor'),L('forrest_ground_01','nor',2,(300,900)),t); ao=lerp(q('ao'),L('forrest_ground_01','ao',2,(300,900)),t); sc('ForestFloor',c); sn('ForestFloor',n); sm('ForestFloor',0,ao,np.full((N,N),.10,F)+.04*t); h=lerp(q('disp'),L('forrest_ground_01','disp',2,(300,900)),t); np.savez('/home/claude/work/real/forest.npz',c=(np.clip(c,0,1)*255).astype(np.uint8),n=(n*255).astype(np.uint8),ao=(ao*255).astype(np.uint8),h=(h*255).astype(np.uint8))
def edge():
    """strip 4 m along, 2 m across: bottom = road, top = forest floor; the border follows the stones of both photographs"""
    a=np.load('/home/claude/work/real/dirt.npz'); b=np.load('/home/claude/work/real/forest.npz'); H=N//2; f=lambda z,k:z[k][:H].astype(F)/255; y=1-np.mgrid[0:H,0:N][0]/H; nz=soft(451,1,2,40)[:H]*.10+soft(452,1,30,400)[:H]*.07; m=ss(.38,.62,y+nz+.22*(f(b,'h')-f(b,'h').mean())-.18*(f(a,'h')-f(a,'h').mean())); m=m.astype(F); sc('RoadEdge',mix(f(a,'c'),f(b,'c'),m)); sn('RoadEdge',mix(f(a,'n'),f(b,'n'),m)); sm('RoadEdge',0,lerp(f(a,'ao'),f(b,'ao'),m),lerp(f(a,'s'),.11,m))
def plain(name,i,rep=1,lvl=None,k=1.,sm_=None,desat=0.,metal=0.,stain=0.,seed=460,gain=1.):
    c=L(i,rep=rep)*gain
    if desat: c=c*(1-desat)+c.mean(-1,keepdims=True)*desat
    if lvl: c=neutral(c,np.array(lvl,F))
    if stain: c=c*(1-stain*(.55*patch(seed,.6,1.2)+.45*patch(seed+40,.9,.9)))[...,None]
    sc(name,c); sn(name,L(i,'nor',rep),k); import os; r=L(i,'rough',rep); s=np.clip(1.02-r,.04,.6) if sm_ is None else np.clip(sm_+(r.mean()-r)*1.2,.03,.9); sm(name,L(i,'metal',rep)*metal if os.path.exists(f'{S}{i}/metal.jpg') else metal,L(i,'ao',rep),s)
def timber(): plain('Timber','rough_wood',2,stain=.25,seed=461)
def planks(): plain('Planks','weathered_brown_planks',2,stain=.25,seed=462)
def bark(): plain('Bark','pine_bark')
def roof(): plain('Roof','rusty_corrugated_iron',1)
def siding(): plain('Siding','weathered_plank_siding',2,stain=.25,seed=464)
def brick(): plain('BrickOld','medieval_red_brick',2,stain=.3,seed=465)
def rust(): plain('Rust','rusty_metal_05',2,sm_=.28)
def concrete(): plain('ConcreteOld','brushed_concrete_04',2,stain=.3,seed=467)
def tread(): plain('TreadPlate','metal_plate',2,desat=.3,sm_=.42)
def sheet():
    c=L('box_profile_metal_sheet',rep=2); b=np.median(c.reshape(-1,3),0); q=c/b*.66; q=q*.3+q.mean(-1,keepdims=True)*.7; st=ss(.8,2.3,photo(471,1,3,500,ay=10)); q=q*(1-.35*st)[...,None]; sc('Sheet',np.clip(q,0,.92)); sn('Sheet',L('box_profile_metal_sheet','nor',2)); sm('Sheet',0,L('box_profile_metal_sheet','ao',2),np.clip(.48-.2*st,.1,.6))
def belt():
    c=L('brown_mud',rep=2); g=lum(c); g=g/g.mean(); d=ss(.95,1.5,g); v=.11+.05*d; sc('Belt',v[...,None]*col(1,1,1.02)); sn('Belt',L('brown_mud','nor',2),.5); sm('Belt',0,1,np.clip(.34-.2*d,.05,.5))
def mesh_():
    """welded wire netting, 1 m, 10 cm pitch; the wire carries the photographed rust"""
    M_=2048; y,x=np.mgrid[0:M_,0:M_].astype(F)/M_; r=rs('rusty_metal_05','col',M_,M_); wob=.0016*np.sin(y*2*np.pi*3)+.0010*np.sin(x*2*np.pi*5); f=lambda u:np.abs((u*10+.5)%1-.5)/10; dx=f(x+wob); dy=f(y+wob*.8); w=.0034; a=np.maximum(ss(w+.0009,w-.0002,dx),ss(w+.0009,w-.0002,dy)); hx=np.sqrt(np.clip(1-(dx/w)**2,0,1)); hy=np.sqrt(np.clip(1-(dy/w)**2,0,1)); H=ndi.gaussian_filter(np.maximum(hx,hy)*6,1,mode='wrap'); n=tex.normal(H,.5); c=r*.62*(.55+.45*np.maximum(hx,hy))[...,None]; w_=(a>.05)[...,None]; c=np.where(w_,c,r*.35); o=np.concatenate([np.clip(c,0,1),a[...,None]],-1); Image.fromarray((o*255+.5).astype(np.uint8),'RGBA').save(f'{OUTK}/Netting.png',compress_level=7); Image.fromarray(((n*.5+.5)*255+.5).astype(np.uint8)).save(f'{OUTK}/Netting_Normal.jpg',quality=88,subsampling=0)
def tablice():
    """4096 atlas of mine signs: layout drawn here, dirt and scratches from photographs, bull and name from the owner's logo"""
    import mine; from PIL import ImageDraw,ImageFont; SZ=4096; im=Image.new('RGB',(SZ,SZ),(205,203,196)); d=ImageDraw.Draw(im); fb='/usr/share/fonts/truetype/dejavu/DejaVuSansCondensed-Bold.ttf'; U=SZ//4; LG='/home/claude/braxhorn-city/dev/logos/'
    def text(box,s,fg,size,sp=.22):
        while True:
            f=ImageFont.truetype(fb,size); bb=d.multiline_textbbox((0,0),s,font=f,align='center',spacing=size*sp)
            if bb[2]-bb[0]<(box[2]-box[0]) and bb[3]-bb[1]<(box[3]-box[1]): break
            size-=4
        d.multiline_text(((box[0]+box[2])/2,(box[1]+box[3])/2),s,font=f,fill=fg,anchor='mm',align='center',spacing=size*sp)
    T=dict(upadowa=('UPADOWA NR 1','#12324f','#f0eee6'),szyb=('SZYB I','#12324f','#f0eee6'),pociag=('UWAGA!\nPOCIĄG','#e3b009','#121212'),kask=('NOSIĆ KASK\nI LAMPĘ','#1a4f8c','#f0eee6'),zakaz=('WSTĘP\nWZBRONIONY','#e4e2da','#a8120e'),waga=('WAGA\n5 km/h','#1a4f8c','#f0eee6'),przodek=('PRZODEK','#e4e2da','#121212'),warsztat=('WARSZTAT','#e4e2da','#121212'),sanitarny=('PUNKT\nSANITARNY','#0f7a43','#f0eee6'),ogien=('ZAKAZ UŻYWANIA\nOGNIA','#b3160f','#f3f0e8'),wjazd=('WJAZD','#e4e2da','#121212'),wyjazd=('WYJAZD','#e4e2da','#121212'),silos=('ZAŁADUNEK\n4,6 m','#e3b009','#121212'),laznia=('ŁAŹNIA\nI LAMPOWNIA','#12324f','#f0eee6'),sygnaly=('1  STÓJ\n2  W GÓRĘ\n3  W DÓŁ','#e4e2da','#121212'),bhp=('NAJPIERW\nBEZPIECZEŃSTWO','#0f7a43','#f0eee6'))
    for n,x,y,w,h in mine._S:
        X0,Y0,X1,Y1=[int(q*U) for q in (x,y,x+w,y+h)]
        if n=='glowna':
            d.rectangle((X0,Y0,X1,Y1),fill='#0c1116'); d.rectangle((X0+34,Y0+34,X1-34,Y1-34),outline='#7fbf2a',width=12); a=Image.open(LG+'wide_a.webp').convert('RGBA'); a=a.crop((0,0,a.width,int(a.height*.865))); k=min(3100/a.width,800/a.height); a=a.resize((int(a.width*k),int(a.height*k)),Image.LANCZOS); im.paste(a,(X0+(4096-a.width)//2,Y0+90),a); text((X0+300,Y0+940,X1-300,Y0+1420),'KOPALNIA WĘGLA','#e9e6dc',420); text((X0+900,Y0+1420,X1-900,Y1-70),'RUCH GÓRNICZY I','#9a978e',150); continue
        t,bg,fg=T[n]; d.rectangle((X0,Y0,X1,Y1),fill=bg); q=max(10,int((Y1-Y0)*.035)); d.rounded_rectangle((X0+q*2,Y0+q*2,X1-q*2,Y1-q*2),radius=q*2,outline=fg,width=q); text((X0+q*5,Y0+q*4,X1-q*5,Y1-q*4),t,fg,int((Y1-Y0)*.62))
        for cx,cy in ((X0+q*1.1,Y0+q*1.1),(X1-q*1.1,Y0+q*1.1),(X0+q*1.1,Y1-q*1.1),(X1-q*1.1,Y1-q*1.1)): d.ellipse((cx-q*.5,cy-q*.5,cx+q*.5,cy+q*.5),fill='#777570')
    a=np.asarray(im).astype(F)/255; g=rs('green_metal_rust','col',SZ,SZ).mean(-1); g=np.clip(g/np.median(g),.5,1.6); p=rs('concrete_wall_003','col',SZ,SZ).mean(-1); p=np.clip(p/np.median(p),.3,1.1); r=rs('rusty_metal_02','col',SZ,SZ); rm=ss(.20,.36,r[...,0]-r[...,2])*ss(1.5,2.6,soft(491,1,1,30)+.5*soft(492,1,20,300)); a=a*(.62+.38*g)[...,None]*(.68+.32*p)[...,None]; a=mix(a,r*.55,rm*.9); sc('MineSigns',a,92)
if __name__=='__main__':
    for t in sys.argv[1:] or ['rock','coal','floor','dirt','forest','edge','timber','planks','bark','roof','siding','brick','rust','concrete','tread','sheet','belt','mesh_']:
        t0=time.time(); globals()[t](); print(t,round(time.time()-t0,1),'s',flush=True)
