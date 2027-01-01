import sys,base64,io; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
from PIL import Image,ImageDraw
out=sys.argv[1]; Z=[a.split(':') for a in sys.argv[2:]]; W,H=300,340
def s(pg):
    R=[]
    for pre,n,t in Z:
        u=pg.evaluate("""async([pre,n,W,H,tt])=>{const D=APP.D(),p=D.P.find(p=>p.id.startsWith(pre)),s=APP.SI()[n];APP.id=p.id;await APP.pokazPostac(p.id);const z={key:APP.klucz(D.K[s.pr[0]])};const c=await APP.klip(z.key),P=Scena.p,o=APP.opcje(s,c),r=APP.gotowy(c,o,P.sz,s);P.graj(r,{odrazu:true});P.gra=false;const R=Scena.R(),a=Scena.cam();const cv=document.createElement('canvas');cv.width=W*4;cv.height=H;const x=cv.getContext('2d');R.setPixelRatio(2);R.setSize(W,H,false);a.aspect=W/H;a.updateProjectionMatrix();Scena.hud=false;let i=0;for(const az of[-.8,0,.8,1.6]){Scena.k.az=az;Scena.k.el=.06;const t=r.czas*tt;P.t=t;Scena.cx=Scena.cy=Scena.cz=undefined;Scena.klatka(0);Scena.klatka(1);P.t=t;Scena.klatka(0);const e=R.domElement;x.drawImage(e,e.width*.2,e.height*.12,e.width*.6,e.height*.5,i++*W,0,W,H)}Scena.hud=true;return cv.toDataURL('image/jpeg',.92)}""",[pre,n,W,H,float(t)])
        R.append((f'{pre} {n} {t}',Image.open(io.BytesIO(base64.b64decode(u.split(',')[1])))))
    im=Image.new('RGB',(W*4,len(R)*(H+13)),'white'); d=ImageDraw.Draw(im)
    for i,(t,g) in enumerate(R): im.paste(g,(0,i*(H+13)+13)); d.text((3,i*(H+13)+1),t,fill='black')
    im.save(out)
go(s,scale=1)
