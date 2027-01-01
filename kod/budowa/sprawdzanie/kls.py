import sys,base64,io,json; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
from PIL import Image,ImageDraw
out=sys.argv[1]; Z=json.load(open(sys.argv[2])); W,H,N=106,142,9; M='kelner|kurier|mechaniczka|uslugi_4f|recepcj|wiechu|imprezowicz_4|lekarz_3'.split('|')
def s(pg):
    R=[]; pg.evaluate("()=>{Scena.hud=false}")
    ost=None
    for w,pre in enumerate(M):
        for n,nm in Z[w::len(M)]:
            u=pg.evaluate("""async([pre,n,W,H,N])=>{const D=APP.D(),p=D.P.find(p=>p.id.startsWith(pre));if(APP.id!==p.id){APP.id=p.id;await APP.pokazPostac(p.id)}const k=D.K[n];const c=await APP.klip(APP.klucz(k)),P=Scena.p,st=true,r=APP.gotowy(c,{petla:false,stopy:st,F:10},P.sz,{d:'x',n:'x'});P.graj(r,{odrazu:true});P.gra=false;const R=Scena.R(),a=Scena.cam();const cv=document.createElement('canvas');cv.width=W*N;cv.height=H;const x=cv.getContext('2d');R.setPixelRatio(1);R.setSize(W,H,false);a.aspect=W/H;a.updateProjectionMatrix();Scena.hud=false;for(let i=0;i<N;i++){Scena.k.az=.55;Scena.k.el=.06;const t=r.czas*(i+.5)/N;P.t=t;Scena.cx=Scena.cy=Scena.cz=undefined;Scena.klatka(0);Scena.klatka(1);P.t=t;Scena.klatka(0);x.drawImage(R.domElement,i*W,0,W,H)}return cv.toDataURL('image/jpeg',.88)}""",[pre,n,W,H,N])
            R.append((nm,Image.open(io.BytesIO(base64.b64decode(u.split(',')[1])))))
    R.sort(key=lambda x:x[0]); per=26
    for p in range(0,len(R),per):
        r=R[p:p+per]; im=Image.new('RGB',(W*N*2+10,((len(r)+1)//2)*(H+13)),'white'); d=ImageDraw.Draw(im)
        for i,(t,g) in enumerate(r): X,Y=i%2*(W*N+10),i//2*(H+13); im.paste(g,(X,Y+13)); d.text((X+2,Y+1),t,fill='black')
        im.save(out%(p//per))
    print(len(R))
go(s,scale=1)
