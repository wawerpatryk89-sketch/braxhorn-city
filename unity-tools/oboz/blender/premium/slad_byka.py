"""Obrys własnego znaku byka BRAXHORN (minimal mark) → kontury do wypukłej płaskorzeźby."""
import cv2,numpy as np,json
a=cv2.imread('/home/claude/braxhorn-city/unity-city/Assets/Source/Claude/Osiedle/signs/byk_braxhorn.png'); a=cv2.resize(a,None,fx=4,fy=4,interpolation=cv2.INTER_CUBIC).astype(np.float32)
a=cv2.GaussianBlur(a,(0,0),2.2); b,g,r=a[...,0],a[...,1],a[...,2]; jas=np.minimum(r,b); srebro=np.clip((jas-62)/60,0,1)*255
# symetria: uśrednij z lustrem, żeby zgubić brud obrazka
m=srebro; W=m.shape[1]; best=min(range(-24,25),key=lambda d:np.abs(m-np.roll(m[:,::-1],d,1)).mean()); m=np.maximum(m,np.roll(m[:,::-1],best,1))*.5+(m+np.roll(m[:,::-1],best,1))*.25; print('przesuniecie',best)
m=cv2.GaussianBlur(m,(0,0),3); _,t=cv2.threshold(m.astype(np.uint8),118,255,cv2.THRESH_BINARY); t=cv2.morphologyEx(t,cv2.MORPH_CLOSE,np.ones((7,7),np.uint8)); t=cv2.morphologyEx(t,cv2.MORPH_OPEN,np.ones((7,7),np.uint8))
C,H=cv2.findContours(t,cv2.RETR_CCOMP,cv2.CHAIN_APPROX_NONE); out=[]
for i,c in enumerate(C):
    if cv2.contourArea(c)<900: continue
    p=cv2.approxPolyDP(c,2.2,True)[:,0].astype(float); p=(p-1024)/2048; p[:,1]*=-1; out.append(dict(dziura=bool(H[0][i][3]>=0),pkt=p.round(5).tolist())); print(len(c),'->',len(p),cv2.contourArea(c),out[-1]['dziura'])
json.dump(out,open('/home/claude/blend/premium/byk_znak.json','w')); v=np.zeros((1024,1024,3),np.uint8)
for o in out: cv2.fillPoly(v,[((np.array(o['pkt'])*[1,-1]+.5)*1024).astype(np.int32)],(40,40,40) if o['dziura'] else (210,210,210))
cv2.imwrite('/home/claude/blend/t.jpg',v)
