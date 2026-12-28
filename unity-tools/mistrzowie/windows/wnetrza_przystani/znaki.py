# DROGOWSKAZY NA ROZSTAJACH (właściciel 28.12.2026, 18:4x: „drogowskazy z nazwami miejsc”): dębowy słup i deski w kształcie strzałek, każda pokazuje prawdziwy kierunek ścieżki
import sys; sys.path.insert(0,'/home/claude/ph/rob'); import wlasne as w, bpy,json,math,mathutils,os,numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
V=mathutils.Vector; L=json.load(open('/home/claude/ph/drogowskazy.json')); FF='/home/claude/ph/f/'; F=lambda n,s: ImageFont.truetype(FF+n+'.ttf',s); PW,PH=1024,150; NW=13
baza=Image.open('/home/claude/ph/tx/weathered_brown_planks_k.jpg').convert('RGB'); rg=np.random.default_rng(5); opisy=[(i,k) for i,l in enumerate(L) for k in range(len(l['tab']))]; atl=[]; gdzie={}
for a in range((len(opisy)+2*NW-1)//(2*NW)):
    im=Image.new('RGB',(2048,2048),(70,50,36))
    for r,(i,k) in enumerate(opisy[a*2*NW:(a+1)*2*NW]):
        kat,pl,en,m=L[i]['tab'][k]; x0=(r%2)*1024; y0=(r//2)*157; ox=int(rg.integers(0,1)); oy=int(rg.integers(0,1024-80)); d=baza.crop((0,oy,1024,oy+75)).resize((PW,PH),Image.LANCZOS); n=np.asarray(d).astype(np.float32); n=n*np.array([1.12,.98,.80])*float(rg.uniform(.9,1.12)); d=Image.fromarray(n.clip(0,255).astype(np.uint8)); g=ImageDraw.Draw(d); f=F('oswald_600',66 if len(pl)<17 else 54); t='%d m'%m if m<1000 else '%.1f km'%(m/1000); fm=F('barlow-condensed_600',50); tw=g.textlength(t,font=fm)
        ma=Image.new('L',(PW,PH),0); h=ImageDraw.Draw(ma); h.text((46,4 if len(pl)<17 else 12),pl,font=f,fill=255); h.text((48,98),en,font=F('barlow-condensed_500',34),fill=205); h.text((PW-92-tw,42),t,font=fm,fill=240)
        cn=ma.filter(ImageFilter.GaussianBlur(2.2)); zu=np.clip(rg.normal(.88,.16,(PH,PW)),.35,1.); A=(np.asarray(ma).astype(np.float32)/255*zu)[...,None]; n=np.asarray(d).astype(np.float32)*(1-.55*np.roll(np.asarray(cn).astype(np.float32)/255,(2,2),(0,1))[...,None]); n=n*(1-A)+np.array([236,226,196])*A; im.paste(Image.fromarray(n.clip(0,255).astype(np.uint8)),(x0,y0)); gdzie[(i,k)]=(a,x0/2048,1-(y0+PH)/2048,(x0+PW)/2048,1-y0/2048)
    p='/home/claude/ph/gr/drogowskazy_%d.jpg'%a; im.save(p,quality=88); atl.append(p)
bpy.ops.wm.read_factory_settings(use_empty=True); kol=bpy.context.scene.collection; w.mats.clear(); dr=w.ciemne(); WY=[]
for i,l in enumerate(L):
    b=w.B('drogowskaz_%02d'%i); n=len(l['tab']); H=1.62+.205*n; b.klocek((0,0,H/2-.25),(.135,.135,H+.5),dr,1.,i*.37,.012); b.klocek((0,0,H+.012),(.17,.17,.03),dr,1.,i*.2,.008)
    for k,(kat,pl,en,m) in enumerate(l['tab']):
        a,u0,v0,u1,v1=gdzie[(i,k)]; mt=w.mat('drogowskazy_%d'%a,w.GR+'drogowskazy_%d.jpg'%a,sz=.86); z=H-.14-.205*k; dl,hh,gr=1.10,.165,.030
        # kierunek w pliku: x odwrócone, −Y to północ gry → kąt kat (0 = +z gry) daje wektor (−sin, −cos)
        c=V((-math.sin(math.radians(kat)),-math.cos(math.radians(kat)),0)); s=V((-c.y,c.x,0)); o=V((0,0,z)); boczne=(.0675+gr/2)*(1 if k%2 else -1); o=o+s*boczne
        zar=[(-.20,0),(-.20,1),(dl-.30,1),(dl-.20,.5),(dl-.30,0)]
        def P(t,h_,st): return o+c*t+V((0,0,(h_-.5)*hh))+s*st*gr/2
        for st in (-1,1):
            q=[P(t,h_,st) for t,h_ in zar]; uv=[]
            for t,h_ in zar:
                f=(t+.20)/dl
                if st>0: f=1-f                       # z drugiej strony napis też czyta się normalnie
                uv.append((u0+(u1-u0)*f,v0+(v1-v0)*h_))
            # która strona patrzy na widza: kolejność wierzchołków według normalnej
            nn=(q[1]-q[0]).cross(q[2]-q[1]); 
            if nn.dot(s*st)<0: q=q[::-1]; uv=uv[::-1]
            b.sciana(q,uv,mt)
        for e in range(5):
            t0,h0=zar[e]; t1,h1=zar[(e+1)%5]; q=[P(t0,h0,-1),P(t1,h1,-1),P(t1,h1,1),P(t0,h0,1)]; b.sciana(q,[(0,0),(.5,0),(.5,.03),(0,.03)],dr); b.sciana(q[::-1],[(0,.03),(.5,.03),(.5,0),(0,0)],dr) if False else None
    o_=b.zrob(kol); WY.append(o_)
for o_ in WY:
    import bmesh; bm=bmesh.new(); bm.from_mesh(o_.data); bm.to_mesh(o_.data); bm.free()
bpy.ops.export_scene.gltf(filepath='/home/claude/ph/drogowskazy.glb',export_format='GLB',export_image_format='JPEG',export_jpeg_quality=86,export_yup=True,export_apply=False,export_tangents=False,export_animations=False); print('PLIK',os.path.getsize('/home/claude/ph/drogowskazy.glb')/1e6,len(WY),len(atl))
with open('/home/claude/ph/znaki.txt','w') as f:
    for i,l in enumerate(L): f.write('R;drogowskaz_%02d;%.2f;%.2f;%.2f;0;0;1;S;130\n'%(i,l['x'],l['y']-.02,l['z']))
# podgląd dwóch
from wid import *; s=bpy.context.scene; ws=start.__globals__ if False else None
