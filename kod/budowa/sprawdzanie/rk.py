import sys,base64,io,json; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
from PIL import Image,ImageDraw,ImageFont
ft=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',12)
out=sys.argv[1]; L=sys.argv[2].split(','); COL=int(sys.argv[3]) if len(sys.argv)>3 else 4; W,H,N=150,170,3
MM='kurier kelner lekarka_45 ochroniarz_56 mechaniczka uslugi_4f imprezowiczka_63 krupier'.split()
J="""async([pre,n,W,H,N])=>{const D=APP.D(),p=D.P.find(p=>p.id.startsWith(pre)),s=APP.SI()[n];APP.id=p.id;const z=APP.zrodlo(p,s)||{key:APP.klucz(D.K[s.pr[0]])};await APP.zagraj(z.key,s,true);const P=Scena.p,R=Scena.R(),a=Scena.cam();R.setAnimationLoop(null);Scena.widok(.6);Scena.k.el=.08;if(!window.__c){window.__c=document.createElement('canvas');__c.width=W*N;__c.height=H}const x=__c.getContext('2d');R.setPixelRatio(1);R.setSize(W,H,false);a.aspect=W/H;a.updateProjectionMatrix();Scena.hud=false;P.gra=false;for(let i=0;i<N;i++){P.t=P.r.czas*(i+.45)/N;Scena.cx=Scena.cy=Scena.cz=undefined;Scena.klatka(0);Scena.klatka(1);Scena.klatka(0);Scena.klatka(0);x.drawImage(R.domElement,i*W,0)}return __c.toDataURL('image/jpeg',.88)}"""
def s(pg):
    rw=-(-len(L)//COL); im=Image.new('RGB',(COL*(W*N+6),rw*(H+16)),'white'); d=ImageDraw.Draw(im)
    for q,n in enumerate(L):
        try: u=pg.evaluate(J,[MM[q%len(MM)],n,W,H,N])
        except Exception as e: print('BLAD',n,str(e)[:200]); continue
        X=(q%COL)*(W*N+6); Y=(q//COL)*(H+16); im.paste(Image.open(io.BytesIO(base64.b64decode(u.split(',')[1]))),(X,Y+15)); d.text((X+2,Y),n,fill='black',font=ft)
    im.save(out,quality=88)
go(s,412,915,1)
