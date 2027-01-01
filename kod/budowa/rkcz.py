# długie nagrania Rokoko pocięte na zapętlone części: każda postać może stać i mówić inaczej
import sys; sys.path[:0]=['/home/claude/work','/home/claude/brax/py']
import json,pickle,numpy as np,rokoko2
from cialo import *
from rkslot import petla
NAZ=json.load(open('/home/claude/brax/rk_nazwy.json'))
GR=dict(STOI='H_Idle H_Idle_01 H_Idle_02 H_Idle_CharacterLoading01 H_Idle_CharacterLoading02 M_Light M_Medium M_Regular_HeavyCHECK M_Regular_Light M_Regular_Medium',OGL='H_Idle_LookingAround H_Idle_LookingAround02 H_Idle_WatchingSomething M_WatchOverCity',
 MOWI='H_Idle_Conversation M_Lawyer_01 M_Lawyer_02 M_Host M_HomeShopping_TwoHosts M_Contestant',ZACHW='M_Shamwow_Guy',SIEDZI='H_Sitting_Idle01 H_Sitting_Idle02',SMOWI='M_TalkingHead_Intv M_SittingTalking_Gossip M_Witness M_Judge',TEL='H_ScrollingPhone M_OnCellPhone',
 TAN='H_Dancing H_Dancing01 H_Dancing02 H_Dance01 H_Smearballs_dance_150_bpm H_SillowMill_L M_DancingMedium M_GentleSwayingDancing M_HappyDance',KLASK='M_Clap_SarcasticClap M_Clap_SlowClap',WIWAT='H_SportsFan_Celebrating H_Celebration')
def zrob(zszyj):
    ZR=rokoko2.klipy('npz30'); o=[]
    for g,src in GR.items():
        for k in src.split():
            c=ZR[k]; q=ciag(np.asarray(c['q'],float)); h=np.asarray(c['h'],float).copy(); h[:,1]+=.05*(k[:2]=='M_'); L,P=np.asarray(c['L'],float),np.asarray(c['P'],float); n=len(q); s=int(30*(2.6 if k[0]=='H' else 1.8)); kon=n-int(30*(3.4 if k[0]=='H' else 2.2)); nr=0
            mn,mx=(4,14) if g=='TAN' else (7,17)
            while kon-s>mn*30+10:
                e,a,b=petla(q,h,s,min(kon,s+int((mx+6)*30)),mn,mx); e2=e-.3*(1-(b-a)/30/mx)
                if e2>(.42 if g in('TAN','WIWAT','KLASK') else .3) or b<=a: s+=90; continue
                Q,H_,L_,P_=[x[a:b+1] for x in(q,h,L,P)]; y=-np.angle(np.exp(1j*yaw(Q[:,3])).mean()); r=np.broadcast_to(os_(1,np.array(y)),(len(Q),4)); Q=qm(r[:,None].repeat(52,1),Q); H_,L_,P_=[rot(r,v) for v in(H_,L_,P_)]; m=np.array([np.median(H_[:,0]),0,np.median(H_[:,2])]); H_,L_,P_=H_-m,L_-m,P_-m
                w=max(6,min(15,len(Q)//6)); Q,h2=zszyj(Q,H_,w); _,L_=zszyj(Q,L_,w); _,P_=zszyj(Q,P_,w); nr+=1
                o.append(dict(nazwa=f"Rokoko: {NAZ.get(k,[k])[0].replace(', całe','')}, część {nr}",kat_=NAZ.get(k,['','Ulica'])[1],gr=g,q=Q.astype(np.float32),h=h2.astype(np.float32),L=L_.astype(np.float32),P=P_.astype(np.float32),T=(len(Q)-1)/30)); s=b-int((b-a)*.05)
    return o
