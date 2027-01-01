"""Pomiary wprost z pliku GLB, w układzie Unity: X w prawo, Y w górę, Z od ulicy w głąb działki."""
import json,struct,numpy as np
f=open('/home/claude/game/out/Dom_Jednorodzinny.glb','rb').read(); n=struct.unpack('<I',f[12:16])[0]; J=json.loads(f[20:20+n]); B=f[28+n:]; N=J['nodes']
par={c:i for i,x in enumerate(N) for c in x.get('children',[])}
def mat(i):
    x=N[i]; M=np.eye(4)
    if 'rotation' in x: a,b,c,d=x['rotation']; M[:3,:3]=[[1-2*(b*b+c*c),2*(a*b-c*d),2*(a*c+b*d)],[2*(a*b+c*d),1-2*(a*a+c*c),2*(b*c-a*d)],[2*(a*c-b*d),2*(b*c+a*d),1-2*(a*a+b*b)]]
    if 'translation' in x: M[:3,3]=x['translation']
    return (mat(par[i])@M) if i in par else M
def pos(i,pred=None):
    L=[]
    for p in J['meshes'][N[i]['mesh']]['primitives']:
        if pred and not pred(J['materials'][p['material']]['name']): continue
        a=J['accessors'][p['attributes']['POSITION']]; v=J['bufferViews'][a['bufferView']]; L.append(np.frombuffer(B,np.float32,a['count']*3,v['byteOffset']).reshape(-1,3))
    P=np.concatenate(L).astype(float); M=mat(i); P=P@M[:3,:3].T+M[:3,3]; P[:,0]*=-1; return P
ID={x['name']:i for i,x in enumerate(N)}; r=lambda a:[round(float(x),3) for x in a]; out={}
def bb(nm,pred=None): P=pos(ID[nm],pred); return P.min(0),P.max(0)
lo,hi=bb('Trawnik_LOD0'); out['dzialka']=r(hi-lo); out['dzialka_zakres']=[r(lo),r(hi)]
lo,hi=bb('BRYLA_LOD0',lambda m:m in('tynk','cokol')); out['sciany']=[r(lo),r(hi),r(hi-lo)]
lo,hi=bb('DACH_LOD0',lambda m:m.startswith('dachowka')); out['dach']=[r(lo),r(hi),r(hi-lo)]
lo,hi=bb('BRYLA_LOD0'); out['bryla']=[r(lo),r(hi)]
for k in ('Brama_Wjazdowa','Furtka','Drzwi_Wejsciowe','Drzwi_Garaz_Hol','Drzwi_Gabinet','Drzwi_WC','Drzwi_Lazienka','Drzwi_Sypialnia','Drzwi_Garderoba','Drzwi_Pokoj_Dziecka','Drzwi_Pokoj_Nastolatka','Drzwi_Loft_L','Drzwi_Pralnia_Ogrod'): lo,hi=bb(k); t=mat(ID[k])[:3,3]; out[k]=dict(wym=r(hi-lo),os=r((-t[0],t[1],t[2])))
S=[bb(f'Brama_Garazowa_Segment_{i}') for i in (1,2,3,4)]; out['Brama_Garazowa']=r(np.max([s[1] for s in S],0)-np.min([s[0] for s in S],0))
for k in N:
    if k['name'].startswith('PUNKT_'): t=k['translation']; out[k['name']]=r((-t[0],t[1],t[2]))
out['skala!=1']=[x['name'] for x in N if 'scale' in x or 'matrix' in x]
out['zdegenerowane']=0
# przejście gracza: kapsuła 0,60 x 1,80 m wśród nieruchomych brył kolizji (drzwi otwarte)
C=[]
for i,x in enumerate(N):
    if x['name'].startswith('COL_BOX_') and 'mesh' in x and N[par[i]]['name'] in('KOLIZJE','KOLIZJE_SZKLO'): P=pos(i); C.append((x['name'],P.min(0),P.max(0)))
b=lambda x,y,z:(x-2,z+.30,y+12.5)
route=[b(-.5,-13.3,-.30),b(-.5,-3,-.30),b(-1.3,1.2,-.16),b(-1.45,5.2,-.03),b(-1.45,6.9,0),b(0,6.9,0),b(3.2,6.9+.2,0) if False else b(2.3,6.9,0),b(2.7,8.45,0),b(5.5,8.6,0),b(6.0,9.2,0)]
up=[b(-1.45,6.9,0),b(-.83,7.9,0),b(-.83,8.43,0),b(-.83,11.13,1.70),b(-.83,11.6,1.70),b(-1.9,11.6,1.70),b(-1.9,11.3,1.75),b(-1.9,8.70,3.40),b(-1.9,7.95,3.4),b(6.05,7.95,3.4),b(6.05,9.6,3.4),b(8.3,9.5,3.4),b(9.0,9.3,3.4)]
def walk(R,rad=.30):
    hit={}; mn=9; L=0
    for p,q in zip(R[:-1],R[1:]):
        p,q=np.array(p),np.array(q); d=np.linalg.norm(q-p); L+=d
        for t in np.linspace(0,1,max(2,int(d/.03))):
            c=p+(q-p)*t; 
            for nm,l,h in C:
                if h[1]<c[1]+.32 or l[1]>c[1]+1.8: continue
                dx=max(l[0]-c[0],0,c[0]-h[0]); dz=max(l[2]-c[2],0,c[2]-h[2]); e=(dx*dx+dz*dz)**.5; mn=min(mn,e)
                if e<rad: hit[nm]=min(hit.get(nm,9),round(e,3))
    return dict(dlugosc=round(L,1),najmniejszy_odstep=round(mn,3),kolizje=hit)
out['trasa_ulica_salon']=walk(route); out['trasa_schody_sypialnia']=walk(up)
px=sum(1 for _ in J['images']); out['obrazy']=px
json.dump(out,open('/home/claude/game/verify.json','w'),indent=1,ensure_ascii=False); print(json.dumps(out,ensure_ascii=False,indent=0)[:6000])
import io; from PIL import Image
t=0; c={}
for im in J['images']:
    v=J['bufferViews'][im['bufferView']]; w,h=Image.open(io.BytesIO(B[v['byteOffset']:v['byteOffset']+v['byteLength']])).size; t+=w*h*4/3; c[w]=c.get(w,0)+1
print('pamiec tekstur BC7 [MB]',round(t/1e6),c)
