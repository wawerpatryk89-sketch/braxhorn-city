import sys,base64,io; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
from PIL import Image,ImageDraw
# argumenty: plik wyj %d, ile na arkusz, lista postac:slot (albo ALL)
out=sys.argv[1]; per=int(sys.argv[2]); Z=[a.split(':') for a in sys.argv[3:]]; W,H,N=126,170,15
M='zadymiarz_02|kelner|imprezowiczka_5|kurier|lekarz_b|plazowicz_0|ewa'.split('|'); KOB={'PoprawiaWlosy','TrzymaDziecko','Szyje','Placze','IdzieZaRekeK','IdziePodRekeK','Czesze'}
def s(pg):
    R=[]; L=Z
    if Z[0][0]=='ALL':
        zy=pg.evaluate("APP.D().S.filter(s=>s.zycie&&APP.D().K[s.pr[0]][1]==='R').map(s=>s.n)"); L=[(M[6] if n in KOB else M[k%6],n) for k,n in enumerate(zy)]
    for z in L:
        pre,n=z[:2]; az=float(z[2]) if len(z)>2 else .55
        try: u=pg.evaluate("""async([pre,n,W,H,N,az])=>{const D=APP.D(),p=D.P.find(p=>p.id.startsWith(pre)),s=APP.SI()[n];APP.id=p.id;await APP.pokazPostac(p.id);const z=APP.zrodlo(p,s)||{key:APP.klucz(D.K[s.pr[0]])};const c=await APP.klip(z.key),P=Scena.p,o=APP.opcje(s,c),r=APP.gotowy(c,o,P.sz,s);P.graj(r,{odrazu:true});Scena.siedzisko(r,s.sied||s.d==='Siedzenie');P.gra=false;const R=Scena.R(),a=Scena.cam();const cv=document.createElement('canvas');cv.width=W*N;cv.height=H;const x=cv.getContext('2d');R.setPixelRatio(1);R.setSize(W,H,false);a.aspect=W/H;a.updateProjectionMatrix();Scena.hud=false;for(let i=0;i<N;i++){Scena.k.az=az;Scena.k.el=.06;const t=r.czas*(i+.3)/N;P.t=t;Scena.cx=Scena.cy=Scena.cz=undefined;Scena.klatka(0);Scena.klatka(1);P.t=t;Scena.klatka(0);x.drawImage(R.domElement,i*W,0,W,H)}Scena.hud=true;return cv.toDataURL('image/jpeg',.9)}""",[pre,n,W,H,N,az])
        except Exception as e: print('BLAD',n,str(e)[:200]); continue
        R.append((pre[:10]+' '+n,Image.open(io.BytesIO(base64.b64decode(u.split(',')[1])))))
    for p in range(0,len(R),per):
        r=R[p:p+per]; im=Image.new('RGB',(W*N,len(r)*(H+13)),'white'); d=ImageDraw.Draw(im)
        for i,(t,g) in enumerate(r): im.paste(g,(0,i*(H+13)+13)); d.text((3,i*(H+13)+1),t,fill='black')
        im.save(out%(p//per))
    print(len(R))
go(s,scale=1)
