"""Kręgi światła wszystkich lamp i mis ogniowych na ziemi → kanał A mapy gruntu dla gry."""
import bpy,numpy as np,cv2,math,time,os
from embreex import rtcore_scene as rtcs
from embreex.mesh_construction import TriangleMesh
B='/home/claude/blend/'; CZ=['oktagon','sauna','laznia','arena_lesna','tablica','arena_glowna','stanowiska','stolowka','budynki','wiaty','silownia','brama','kadra','bieznia','domek']; L=[]; t=time.time()
for c in CZ:
    bpy.ops.wm.open_mainfile(filepath=B+f'lekkie/premium_{c}.blend')
    for o in bpy.data.objects:
        if o.type!='LIGHT' or o.data.type not in('POINT','SPOT') or o.name.startswith(('dopełn','dzień')): continue
        M=np.array(o.matrix_world); k=-M[:3,2]/np.linalg.norm(M[:3,2]); L.append((c,o.name.split('.')[0],M[:3,3],o.data.energy,k if o.data.type=='SPOT' else None,math.cos(o.data.spot_size/2) if o.data.type=='SPOT' else -1))
D=[(cx-(-43),cy-(-18),r) for cx,cy,r in ((-59.,-18.,1),(-59.,-36.,1),(-43.,-36.,0),(-43.,-53.,0))]; dom=[l for l in L if l[0]=='domek']
obr=lambda q,cx,cy,r: np.array([(-1 if r else 1)*(q[0]+43)+cx,(-1 if r else 1)*(q[1]+18)+cy,q[2]])
for cx,cy,r in ((-59.,-18.,1),(-59.,-36.,1),(-43.,-36.,0),(-43.,-53.,0)): L+=[(l[0],l[1],obr(l[2],cx,cy,r),l[3],None if l[4] is None else l[4]*np.array([-1,-1,1] if r else [1,1,1]),l[5]) for l in dom]
P=[]
for c in CZ:
    z=np.load(B+f'gra/wyn/{c}_kontrola.npz'); n=np.array([bool(__import__('re').search('Szyba|Szkło|Płomień|Bulaj',str(x))) for x in z['ob']])[z['OB']]; p=z['P'][~n]; P.append(p)
    if c=='domek': P+=[np.stack([(-1 if r else 1)*(p[...,0]+43)+cx,(-1 if r else 1)*(p[...,1]+18)+cy,p[...,2]],-1) for cx,cy,r in ((-59.,-18.,1),(-59.,-36.,1),(-43.,-36.,0),(-43.,-53.,0))]
P=np.concatenate(P).astype(np.float32); s=rtcs.EmbreeScene(); TriangleMesh(s,P); print('lamp',len(L),'ścian',len(P),round(time.time()-t),'s',flush=True)
S=4; x0,x1,y0,y1=-82,82,-160,85; W,H=(x1-x0)*S,(y1-y0)*S; X,Y=np.meshgrid(x0+(np.arange(W)+.5)/S,y1-(np.arange(H)+.5)/S); E=np.zeros((H,W),np.float32); rg=np.random.default_rng(2)
for c,n,p,en,k,cs in L:
    R=min(26,math.sqrt(en/(39.5*.004))); a,b=int(max(0,(p[0]-R-x0)*S)),int(min(W,(p[0]+R-x0)*S)); d,e=int(max(0,(y1-p[1]-R)*S)),int(min(H,(y1-p[1]+R)*S))
    if a>=b or d>=e: continue
    q=np.stack([X[d:e,a:b],Y[d:e,a:b],np.full((e-d,b-a),.12)],-1).reshape(-1,3); acc=np.zeros(len(q),np.float32)
    for _ in range(4):
        lp=p+rg.normal(0,.09,3); v=lp-q; r2=(v*v).sum(1); r=np.sqrt(r2); v/=r[:,None]; I=en*np.clip(v[:,2],0,1)/(39.48*np.maximum(r2,.1))
        if k is not None: I*=np.clip((-(v@k)-cs)/max(.02,(1-cs)*.45),0,1)
        w=np.where(I>.002)[0]
        if len(w): z=s.run(q[w].astype(np.float32),v[w].astype(np.float32),dists=np.maximum(.01,r[w]-.3).astype(np.float32),query='OCCLUDED')!=-1; I[w[z]]=0; acc[w]+=I[w]
    E[d:e,a:b]+=(acc/4).reshape(e-d,b-a)
E=cv2.GaussianBlur(E,(0,0),.9); L_=E*3.1; L_=L_/(1+L_/3.2); print('światło max',L_.max().round(2),'śr',L_.mean().round(3),'jasnych',(L_>.15).mean().round(3),round(time.time()-t),'s')
A=cv2.imread('/home/claude/braxhorn-city/unity-tools/oboz/blender/premium/mapy_gruntu/mapa_a.png'); h=2048; w=int(round(A.shape[1]*h/A.shape[0])); w-=w%2; A=cv2.resize(A,(w,h),interpolation=cv2.INTER_AREA); a=cv2.resize(np.sqrt(np.clip(L_,0,4)/4),(w,h),interpolation=cv2.INTER_CUBIC).clip(0,1); cv2.imwrite('/home/claude/braxhorn-city/unity-city/Assets/Oboz/Premium/mapa_gruntu.png',np.dstack([A,(a*255).astype(np.uint8)])); cv2.imwrite('/tmp/ziemia.jpg',cv2.resize((np.clip(L_/1.2,0,1)*255).astype(np.uint8),None,fx=1,fy=1)); print('mapa',w,h)
