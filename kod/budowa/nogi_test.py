import pickle,numpy as np,sys
from cialo import *
from stawy import pomiar
def biodro(q): # wyprost uda w tyl wzgledem miednicy i odwiedzenie, stopnie
    o={}
    for s,g in(('Left',1),('Right',-1)):
        R=qm(qi(q[:,0]),q[:,I[s+'UpLeg']]); d=rot(R,[0,-1,0]); o[s+'tyl']=np.degrees(np.arctan2(-d[:,2],-d[:,1])); o[s+'bok']=np.degrees(np.arcsin(np.clip(d[:,0]*g,-1,1)))
        F=qm(qi(q[:,I[s+'Leg']]),q[:,I[s+'Foot']]); f=rot(F,[0,0,1.]); o[s+'kostka']=np.degrees(np.arctan2(f[:,1],f[:,2])); o[s+'kostka_bok']=np.degrees(np.arcsin(np.clip(f[:,0]*g,-1,1)))
    return o
if __name__=='__main__':
    Z=pickle.load(open('/home/claude/brax/zycie.pkl','rb')); zle=[]
    for z in Z:
        q=z['q'].astype(float); p=pomiar(q); b=biodro(q); v=[]
        for s in('Left','Right'):
            a=dict(kol_min=p[s+'kol_zgiecie'].min(),kol_max=p[s+'kol_zgiecie'].max(),kol_bok=np.abs(p[s+'kol_bok']).max(),tyl=b[s+'tyl'].max(),bok=b[s+'bok'].max(),bok_w=b[s+'bok'].min(),ko=b[s+'kostka'].min(),kog=b[s+'kostka'].max(),kb=np.abs(b[s+'kostka_bok']).max())
            f=[]
            if a['kol_min']<-8: f.append(('kolano w tyl',a['kol_min']))
            if a['kol_bok']>20: f.append(('kolano bok',a['kol_bok']))
            if a['tyl']>38: f.append(('udo w tyl',a['tyl']))
            if a['bok']>60: f.append(('udo bok',a['bok']))
            if a['bok_w']<-35: f.append(('udo do srodka',a['bok_w']))
            if a['ko']<-65: f.append(('stopa w dol',a['ko']))
            if a['kog']>45: f.append(('stopa w gore',a['kog']))
            if a['kb']>50: f.append(('stopa bok',a['kb']))
            v+=[(s[0],n,round(float(x))) for n,x in f]
        if v: zle.append(z['slot']); print(z['slot'],'|',z['take'],'|',v)
    print(len(zle),'z',len(Z))
