import pickle,numpy as np
b=pickle.load(open('/home/claude/brax/baza.pkl','rb')); C=b['clips']; K=b['K']
def ang(a,b): return np.degrees(2*np.arccos(np.clip(np.abs((a*b).sum(-1)),0,1)))
def rel(q): return q
for p in('doradczyni_6793f1b2','wiechu','zadymiarz_021fef69','kelner_de8be122'):
    for s in('Walk','Idle','Talk'):
        c=C[b['own'][p][s]]; best=[]
        for x in C[:351]:
            if abs(x['T']-c['T'])>.15: continue
            e=ang(c['s'],x['s']); best.append((e.mean(),x['nazwa'],e))
        best.sort(key=lambda t:t[0])
        if not best: print(p,s,'nic podobnej dlugosci',c['T']); continue
        m,n,e=best[0]; print(p,s,round(c['T'],2),n,round(m,2),{K[j]:round(float(e[:,j].mean()),1) for j in range(22)},'zmienne:',round(float(e.std(0).mean()),2))
