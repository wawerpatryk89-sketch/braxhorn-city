# anatomia kazdego ruchu: katy stawow w ukladzie ciala (x bok, y gora, z przod)
import json,zlib,numpy as np,sys
B='/home/claude/brax/pub/'
def qm(a,b):
    ax,ay,az,aw=np.moveaxis(a,-1,0); bx,by,bz,bw=np.moveaxis(b,-1,0)
    return np.stack([aw*bx+ax*bw+ay*bz-az*by,aw*by-ax*bz+ay*bw+az*bx,aw*bz+ax*by-ay*bx+az*bw,aw*bw-ax*bx-ay*by-az*bz],-1)
def qi(q): return q*np.array([-1,-1,-1,1.])
def rot(q,v): v=np.broadcast_to(np.asarray(v,float),q.shape[:-1]+(3,)); u=q[...,:3]; t=2*np.cross(u,v); return v+q[...,3:]*t+np.cross(u,t)
K=['Hips','Spine','Spine1','Spine2','Neck','Head']+[s+x for s in('Left','Right') for x in('Shoulder','Arm','ForeArm','Hand','UpLeg','Leg','Foot','ToeBase')]; I={k:i for i,k in enumerate(K)}
def skret(q,os): # skret wokol osi kosci
    t=(q[...,:3]*np.asarray(os)).sum(-1); a=2*np.degrees(np.arctan2(t,q[...,3])); return (a+180)%360-180
def swing(q,os): # kierunek osi po zgieciu
    return rot(q,os)
def pomiar(q,h=None):
    o={}
    for s,g in(('Left',1),('Right',-1)):
        R=qm(qi(q[:,I[s+'UpLeg']]),q[:,I[s+'Leg']]); d=rot(R,[0,-1,0]); o[s+'kol_zgiecie']=np.degrees(np.arctan2(-d[:,2],-d[:,1])); o[s+'kol_bok']=np.degrees(np.arcsin(np.clip(d[:,0]*g,-1,1))); o[s+'kol_skret']=skret(R,[0,1,0])*g
        R=qm(qi(q[:,I[s+'Leg']]),q[:,I[s+'Foot']]); o[s+'stopa_skret']=skret(R,[0,1,0])*g; f=rot(q[:,I[s+'Foot']],[0,1,0]); o[s+'stopa_przechyl']=np.degrees(np.arccos(np.clip(f[:,1],-1,1)))
        R=qm(qi(q[:,I[s+'Arm']]),q[:,I[s+'ForeArm']]); o[s+'lok_skret']=skret(R,[1,0,0]); d=rot(R,[g,0,0]); o[s+'lok_bok']=np.degrees(np.arcsin(np.clip(d[:,1],-1,1))); o[s+'lok_zgiecie']=np.degrees(np.arctan2(d[:,2],d[:,0]*g))
        R=qm(qi(q[:,I[s+'ForeArm']]),q[:,I[s+'Hand']]); o[s+'nad_skret']=skret(R,[1,0,0]); d=rot(R,[g,0,0]); o[s+'nad_zgiecie']=np.degrees(np.arccos(np.clip(d[:,0]*g,-1,1)))
        d=rot(q[:,I[s+'UpLeg']],[0,-1,0]); 
    for k in('Hips','Spine2','Head'): f=rot(q[:,I[k]],[0,1,0]); y=rot(q[:,0],[0,0,1]); n=np.hypot(y[:,0],y[:,2])+1e-9; o[k+'_przod']=np.degrees(np.arctan2(f[:,0]*y[:,0]/n+f[:,2]*y[:,2]/n,f[:,1]))
    # miednica nad stopami (w wysokosciach bioder, przod +)
    y=rot(q[:,0],[0,0,1]); n=np.hypot(y[:,0],y[:,2])+1e-9; S=[]
    for s,g in(('Left',1),('Right',-1)):
        hj=rot(q[:,0],[g*.093,-.04,0]); a=hj+.434*rot(q[:,I[s+'UpLeg']],[0,-1,0])+.434*rot(q[:,I[s+'Leg']],[0,-1,0]); S.append(a)
    m=-(S[0]+S[1])/2; o['miednica_przod']=(m[:,0]*y[:,0]+m[:,2]*y[:,2])/n; o['rozkrok']=np.linalg.norm((S[0]-S[1])[:,[0,2]],axis=1); o['wys']=-np.minimum(S[0][:,1],S[1][:,1])
    return o
def klipy(P=B):
    d=json.load(open(P+'dane.json')); pc={}
    for i,k in enumerate(d['K']):
        f=pc.get(k[4]) or pc.setdefault(k[4],open(P+f'k/{k[4]:03d}.bin','rb').read()); yield i,k,f[k[5]:k[5]+k[6]]
if __name__=='__main__': pass
