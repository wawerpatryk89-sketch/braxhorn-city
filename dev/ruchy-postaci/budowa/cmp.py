import sys; sys.path.insert(0,'/home/claude/brax/py')
import gra,json,numpy as np,glob
K,d=gra.bxr(); W=gra.wszystkie(); tot=[]
import os
P=[K.index(k) for k in __import__('json').loads(json.dumps(K))]
MY=['Hips','Spine','Spine1','Spine2','Neck','Head']+[s+x for s in('Left','Right') for x in('Shoulder','Arm','ForeArm','Hand','UpLeg','Leg','Foot','ToeBase')]+[s+'Hand'+f+str(k) for s in('Left','Right') for f in('Thumb','Index','Middle','Ring','Pinky') for k in(1,2,3)]
assert MY==K
def ang(a,b): return np.degrees(2*np.arccos(np.clip(np.abs((a*b).sum(-1)),0,1)))
FR={'aneta','monika','gitara','kamil','kiler','mateusz','patryk'}
bad=[]
for m,(k,L,a) in sorted(W.items()):
    f=f'/home/claude/brax/npz/p_{m}.npz'
    if m in FR or not os.path.exists(f): continue
    z=np.load(f); me=json.loads(str(z['meta'])); ix={c['nazwa']:i for i,c in enumerate(me['klipy'])}
    for c in L:
        i=ix.get(c['nazwa']); 
        if i is None: print(m,'nie mam',c['nazwa']); continue
        q=z[f'q{i}']/32767.; g=c['q']/32767.*np.array([1,-1,-1,1]); n=min(len(q),len(g))
        if abs(me['klipy'][i]['fps']-c['fps'])>.6 or len(g)<len(q)-3: continue
        e=ang(q[:n//2],g[:n//2]); tot.append((e[:,:22].mean(),e[:,:22].max(),e[:,22:].mean()))
        if e[:,:22].max()>4: bad.append((m,c['nazwa'],round(e[:,:22].mean(),2),round(e[:,:22].max(),1),K[int(e[:,:22].max(0).argmax())]))
t=np.array(tot); print('klipow porownanych',len(t),'sredni blad st.',t[:,0].mean().round(3),'najwiekszy',t[:,1].max().round(2),'palce',t[:,2].mean().round(3)); print(len(bad),bad[:25])
