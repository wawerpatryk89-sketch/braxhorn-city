import json,numpy as np,re
B='/home/claude/blend/gra/'; b=json.load(open(B+'baza.json')); p=json.load(open(B+'plan.json')); K=1.294; R=[]; PU=[]; obr=0
us={i for c in p for i in p[c]['us']}
for c in p:
    for i,M in p[c]['ru'].items():
        if int(i) in us: continue
        a=b[i]; M=np.array(M)
        if '/Domek ' in a['p']: continue
        if 'Trophy' in a['p']:
            q=np.array([[x,y,z,1] for x in (a['lo'][0],a['hi'][0]) for y in (a['lo'][1],a['hi'][1]) for z in (a['lo'][2],a['hi'][2])])@M.T; PU.append(q[:,:3]); continue
        s=(np.array(a['lo'])+a['hi'])/2; q=(M@np.r_[s,1])[:3]; d=q-s
        if np.abs(M[:3,:3]-np.eye(3)).max()>.02: obr+=1; print('obrót',c,a['p'][-90:],M[:3,:3].round(2).tolist()); continue
        R.append(dict(p=a['p'],s=[round(float(s[j]*K),3) for j in (0,2,1)],d=[round(float(d[j]*K),4) for j in (0,2,1)]))
PU=np.concatenate(PU); lo,hi=PU.min(0),PU.max(0); pu=dict(p='ORYGINAŁ BRAXHORN CAMP Trophy',s=[round(float(x*K),4) for x in ((lo[0]+hi[0])/2,lo[2],(lo[1]+hi[1])/2)],d=[round(float(x*K),4) for x in (hi[0]-lo[0],hi[2]-lo[2],hi[1]-lo[1])]); print('puchar',pu,'m',lo.round(2),hi.round(2))
json.dump(dict(przesun=R,puchar=pu,podpis=dict(p='Zwycięzca obozu',s=[0,0,0],d=[0,.272,-.415])),open('/home/claude/braxhorn-city/unity-city/Assets/Oboz/Premium/przesuniecia.json','w'),ensure_ascii=False,separators=(',',':')); print(len(R),'obroty',obr)
import collections; print(collections.Counter(re.sub(r'\d+','#','/'.join(r['p'].split('/')[1:3]))[:70]+str(r['d']) for r in R).most_common(45))
