# arkusz min: postac x mina (zbliżenie twarzy), jak na ekranie
import sys,base64,io; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
from PIL import Image,ImageDraw
out=sys.argv[1]; ids=sys.argv[2].split(','); em=sys.argv[3].split(','); W=int(sys.argv[4]) if len(sys.argv)>4 else 230; AZ=float(sys.argv[5]) if len(sys.argv)>5 else .0; EXT=sys.argv[6] if len(sys.argv)>6 else '{}'
J="""async([pre,em,W,az,ext])=>{const T=THREE,D=APP.D(),p=D.P.find(p=>p.id.startsWith(pre));APP.id=p.id;await APP.pokazPostac(p.id);const P=Scena.p;if(!P.twZ)return null;P.r=null;P.gra=false;const sz=P.sz;const x=P.teraz;x.q.fill(0);for(let j=0;j<Gra.NK;j++)x.q[j*4+3]=1;x.h=[0,0,0];x.st=0;P.ustaw(x,0);const kr=P.krok;P.krok=()=>{};
 const cv=document.createElement('canvas');cv.width=W*em.length;cv.height=W;const c2=cv.getContext('2d');const R=Scena.R(),cam=new T.PerspectiveCamera(18,1,.01,30);const pr=R.getPixelRatio();R.setPixelRatio(1);R.setSize(W,W,false);let sc=P.obj;while(sc.parent)sc=sc.parent;const t=P.tw,hb=P.bones[sz.k[5]];Scena.klatka(0);P.obj.updateMatrixWorld(true);const r=P.m.rest[sz.k[5]];const v=new T.Vector3(t.o[0]-r[0],t.o[1]-.62*t.D-r[1],t.o[2]-r[2]).applyQuaternion(new T.Quaternion(-r[3],-r[4],-r[5],r[6])).applyMatrix4(hb.matrixWorld);
 const d=t.D*P.skala*4.1/2/Math.tan(9*Math.PI/180);
 for(let i=0;i<em.length;i++){const[e,kl]=em[i].split(':');const z=P.twZ;z.odrazu=true;z.bezMr=true;z.ustaw(e);z.lzy=0;z.zeg=0;for(let k=0;k<(kl?+kl:20);k++)z.krok(.05);Object.assign(z.w,ext);z.krok(0);if(e==='mrug'){z.nad={pow:1}}z.wpisz(P.twU);cam.position.set(v.x+Math.sin(az)*d,v.y,v.z+Math.cos(az)*d);cam.lookAt(v);R.render(sc,cam);c2.drawImage(R.domElement,i*W,0)}
 P.krok=kr;R.setPixelRatio(pr);return cv.toDataURL('image/jpeg',.93)}"""
import json
def s(pg):
    L=[]
    for i in ids:
        u=pg.evaluate(J,[i,em,W,AZ,json.loads(EXT)])
        if not u: print('brak twarzy',i); continue
        L.append((i,Image.open(io.BytesIO(base64.b64decode(u.split(',')[1])))))
    im=Image.new('RGB',(W*len(em),(W+12)*len(L))); d=ImageDraw.Draw(im)
    for k,(i,g) in enumerate(L): im.paste(g,(0,k*(W+12)+12)); d.text((3,k*(W+12)),i+'   '+' | '.join(em),fill='white')
    im.save(out,quality=92)
go(s,scale=1)
