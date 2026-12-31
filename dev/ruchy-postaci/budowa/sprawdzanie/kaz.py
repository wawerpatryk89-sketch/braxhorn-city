import sys,base64,io; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
from PIL import Image,ImageDraw
W,H=120,175
def s(pg):
    ids=pg.evaluate("APP.D().P.filter(p=>!p.zn).map(p=>p.id)"); R=[]
    for i in ids:
        try: u=pg.evaluate("""async([id,W,H])=>{const D=APP.D(),p=D.P.find(p=>p.id===id);APP.id=id;await APP.pokazPostac(id);const pot=APP.potrzebne(p),f=r=>pot.find(n=>r.test(n)),L=[[f(/^Stoi/),[.2,.7]],[f(/^Mowi|^Tlum|^Doradza/),[.25,.6,.85]],[f(/^Chod|^Spacer|^BiegT/),[.1,.6]],[f(/^Siedzi/),[.4]],[f(/^Telefon|^Pije|^Klaszcze|^Tanczy/),[.3,.8]]];const cv=document.createElement('canvas');cv.width=W*10;cv.height=H;const x=cv.getContext('2d');const R=Scena.R(),a=Scena.cam();let k=0;for(const[n,T]of L){if(!n){k+=T.length;continue}const s=APP.SI()[n],z=APP.zrodlo(p,s);if(!z){k+=T.length;continue}const c=await APP.klip(z.key),P=Scena.p,o=APP.opcje(s,c),r=APP.gotowy(c,o,P.sz,s);P.graj(r,{odrazu:true});Scena.siedzisko(r,s.sied||s.d==='Siedzenie');P.gra=false;R.setPixelRatio(1);R.setSize(W,H,false);a.aspect=W/H;a.updateProjectionMatrix();Scena.hud=false;for(const t0 of T){Scena.k.az=/^Chod|^Spacer|^Bieg/.test(n)?1.3:.5;Scena.k.el=.05;P.t=r.czas*t0;Scena.cx=Scena.cy=Scena.cz=undefined;Scena.klatka(0);Scena.klatka(1);P.t=r.czas*t0;Scena.klatka(0);x.drawImage(R.domElement,k++*W,0,W,H)}}Scena.hud=true;return cv.toDataURL('image/jpeg',.88)}""",[i,W,H])
        except Exception as e: print('BLAD',i,str(e)[:150]); continue
        R.append((i,Image.open(io.BytesIO(base64.b64decode(u.split(',')[1])))))
    per=24; print(len(R))
    for p in range(0,len(R),per):
        r=R[p:p+per]; im=Image.new('RGB',(W*20+10,((len(r)+1)//2)*(H+12)),'white'); d=ImageDraw.Draw(im)
        for i,(t,g) in enumerate(r): X=(i%2)*(W*10+10); Y=(i//2)*(H+12); im.paste(g,(X,Y+12)); d.text((X+2,Y),t,fill='black')
        im.save('/tmp/kz%d.jpg'%(p//per))
go(s,scale=1)
