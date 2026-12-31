# ruchy z nagran CMU -> zapis gry (52 kosci, dlon w dol)
import sys; sys.path[:0]=['/home/claude/work','/home/claude/brax/py']
from build import *; import pickle
cl=pickle.load(open('/home/claude/work/clips.pkl','rb')); print(type(cl), list(cl.keys())[:6] if isinstance(cl,dict) else len(cl))
K=['Hips','Spine','Spine1','Spine2','Neck','Head']+[s+x for s in('Left','Right') for x in('Shoulder','Arm','ForeArm','Hand','UpLeg','Leg','Foot','ToeBase')]; FN=[(s,f,k) for s in('Left','Right') for f in('Thumb','Index','Middle','Ring','Pinky') for k in(1,2,3)]
def gra(o,zac=.35): # zac = zacisk dloni 0..1
    L,hip=o['L'],o['hip']; W,P=fk(L,hip); n=len(L); q=np.zeros((n,52,4)); 
    for i,k in enumerate(K): q[:,i]=W[:,IX[k]]
    for i,(s,f,k) in enumerate(FN):
        g=1 if s=='Left' else -1; h=W[:,IX[s+'Hand']]; kat=(.25+1.1*zac)*k*(1 if f!='Thumb' else .35); q[:,22+i]=qmul(h,np.broadcast_to(qax(2,np.array(-g*kat)),h.shape))
    q=q[...,[1,2,3,0]]; R=.99; f=lambda s:np.stack([P[:,IX[s+'Foot'],0]/R,np.minimum(P[:,IX[s+'Foot'],1]-.09,P[:,IX[s+'ToeBase'],1]-.025)/R,P[:,IX[s+'Foot'],2]/R],1)
    return dict(q=q.astype(np.float32),h=((hip-np.array([0,R,0]))/R).astype(np.float32),L=f('Left').astype(np.float32),P=f('Right').astype(np.float32),T=float(o['T']),fps=(n-1)/o['T'])
if __name__=='__main__':
    print({k:(list(v.keys()) if isinstance(v,dict) else type(v)) for k,v in cl.items()} if isinstance(cl,dict) else '')
