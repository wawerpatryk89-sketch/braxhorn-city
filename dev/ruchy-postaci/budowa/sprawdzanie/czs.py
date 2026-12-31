import sys,base64,io,json; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
from PIL import Image,ImageDraw
out=sys.argv[1]; IDX={n[8:]:i for i,n in json.load(open('/tmp/rkidx.json'))}; Z=[a.split(':') for a in sys.argv[2:]]; W,H,N=79,118,24
def s(pg):
    R=[]
    for z in Z:
        nm=z[0]; a=float(z[1]) if len(z)>1 else 0; b=float(z[2]) if len(z)>2 else -1; az=float(z[3]) if len(z)>3 else .5
        u,t=pg.evaluate("""async([n,W,H,N,a0,b0,az])=>{const D=APP.D(),p=D.P.find(p=>p.id.startsWith('kurier'));if(APP.id!==p.id||!Scena.p){APP.id=p.id;await APP.pokazPostac(p.id)}const k=D.K[n];const c=await APP.klip(APP.klucz(k)),P=Scena.p,r=APP.gotowy(c,{petla:false,stopy:true,F:15},P.sz,{d:'x',n:'x'});P.graj(r,{odrazu:true});P.gra=false;const R=Scena.R(),a=Scena.cam();const cv=document.createElement('canvas');cv.width=W*N;cv.height=H;const x=cv.getContext('2d');R.setPixelRatio(1);R.setSize(W,H,false);a.aspect=W/H;a.updateProjectionMatrix();Scena.hud=false;const A=a0,B=b0>0?b0:r.czas;for(let i=0;i<N;i++){Scena.k.az=az;Scena.k.el=.06;const t=A+(B-A)*(i+.5)/N;P.t=t;Scena.cx=Scena.cy=Scena.cz=undefined;Scena.klatka(0);Scena.klatka(1);P.t=t;Scena.klatka(0);x.drawImage(R.domElement,i*W,0,W,H)}return[cv.toDataURL('image/jpeg',.9),[A,B]]}""",[IDX[nm],W,H,N,a,b,az])
        R.append((nm,t,Image.open(io.BytesIO(base64.b64decode(u.split(',')[1])))))
    im=Image.new('RGB',(W*N,len(R)*(H+24)),'white'); d=ImageDraw.Draw(im)
    for i,(nm,t,g) in enumerate(R):
        Y=i*(H+24); im.paste(g,(0,Y+24)); d.text((2,Y),nm,fill='red'); [d.text((k*W+20,Y+12),f'{t[0]+(t[1]-t[0])*(k+.5)/N:.1f}',fill='black') for k in range(N)]
    im.save(out)
go(s,scale=1)
