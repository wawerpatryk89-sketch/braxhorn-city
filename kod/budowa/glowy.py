# neutralne głowy z przodu (rzut prostokątny, samo zdjęcie skóry bez światła) + liczba wierzchołków głowy
import sys,json,base64; sys.path.insert(0,'/home/claude/brax/py')
from ui2 import go
OUT='/home/claude/brax/twarz/neu/'
J="""async id=>{const T=THREE,p=APP.D().P.find(p=>p.id===id);APP.id=p.id;await APP.pokazPostac(p.id);const P=Scena.p,m=P.m,sz=P.sz,hj=sz.k[5],nv=m.pos.length/3;
 const H=[];for(let i=0;i<nv;i++){let w=0,s=0;for(let a=0;a<4;a++){s+=m.W[i*4+a];if(m.J[i*4+a]===hj)w+=m.W[i*4+a]}if(w/s>.5)H.push(i)}
 const lo=[1e9,1e9,1e9],hi=[-1e9,-1e9,-1e9];for(const i of H)for(let a=0;a<3;a++){lo[a]=Math.min(lo[a],m.pos[i*3+a]);hi[a]=Math.max(hi[a],m.pos[i*3+a])}
 const g=new T.BufferGeometry();g.setAttribute('position',new T.BufferAttribute(m.pos,3));g.setAttribute('uv',new T.BufferAttribute(m.uv,2));g.setAttribute('normal',new T.BufferAttribute(m.nor,3));g.setIndex(new T.BufferAttribute(m.I,1));
 const mt=[].concat(P.mesh.material).map(x=>new T.MeshBasicMaterial({map:x.map,color:x.color,side:T.DoubleSide,alphaTest:x.alphaTest}));if(m.grupy)m.grupy.forEach(x=>g.addGroup(x[0],x[1],x[2]));
 const sc=new T.Scene();sc.background=new T.Color(0x808080);sc.add(new T.Mesh(g,m.grupy?mt:mt[0]));const wg=hi[1]-lo[1],dd=lo[1]-(/^(nina|gosc_vip|ochroniarz_56|kapitan_02|postac_af7|postac_a08|postac_ad7)/.test(id)?.55:.22)*wg,cx=m.rest[hj][0],cy=(dd+hi[1])/2,r=Math.max(hi[1]-dd,hi[0]-lo[0])*.52;const cam=new T.OrthographicCamera(-r,r,r,-r,.01,10);cam.position.set(cx,cy,hi[2]+1);cam.lookAt(cx,cy,0);const R=Scena.R();const pr=R.getPixelRatio();R.setPixelRatio(1);R.setSize(768,768,false);R.render(sc,cam);const u=R.domElement.toDataURL('image/png');R.setPixelRatio(pr);return{u,f:{cx,cy,r,lo,hi,hj:m.rest[hj].slice(0,3),nv,nh:H.length,tex:mt.map(x=>x.map&&x.map.image?[x.map.image.width,x.map.image.height]:0)}}}"""
def s(pg):
    ids=pg.evaluate("APP.D().P.filter(p=>!p.zn).map(p=>p.id)"); F={}
    for i in ids:
        try: r=pg.evaluate(J,i)
        except Exception as e: print('BLAD',i,str(e)[:200]); continue
        open(OUT+i+'.png','wb').write(base64.b64decode(r['u'].split(',')[1])); F[i]=r['f']
    json.dump(F,open('/home/claude/brax/twarz/ramki.json','w')); print(len(F)); import collections
    print(sorted((f['nh'],f['nv'],i,f['tex']) for i,f in F.items())[::8])
go(s,scale=1)
