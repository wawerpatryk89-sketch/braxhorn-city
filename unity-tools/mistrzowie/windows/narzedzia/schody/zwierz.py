from wy import *
import re
from collections import Counter,defaultdict
l=[x for x in open(PI+'wynik.txt') if '|zwyspa stada →' in x][-1]; it=re.findall(r'\d+ ([A-Za-z]+)(?: droga)? ?\d* \((-?\d+), (-?\d+), (-?\d+)\) od drogi (\d+).*?sztuk (\d+)/(\d+)',l); K_=1.2944444
H=[(a,(int(x)-700)/K_,(int(z)+6500)/K_,int(n)) for a,x,y,z,o,n,m in it]; print('stad',len(H),'sztuk',sum(h[3] for h in H)); c=Counter(); cs=Counter()
for a,x,z,n in H: c[a]+=1; cs[a]+=n
print({a:(c[a],cs[a]) for a in c})
R=np.array(json.load(open(U+'Dane/nawigacja_drogi_unity.json'))['punkty']); P=np.array([(h[1],h[2]) for h in H]); d=np.sqrt(((R[:,None,[0,2]]-P[None])**2).sum(2)); m=d.min(1); print('odleglosc od punktu drogi do najblizszego stada p50 %.0f p90 %.0f max %.0f m; drogi bez zwierzat w 50 m: %.0f%%'%(np.median(m),np.percentile(m,90),m.max(),100*(m>50).mean()))
nie=[a for a in c]; 
for a in c: k=[i for i,h in enumerate(H) if h[0]==a]; print(a,'widziane do 45 m z %.0f%% drogi'%(100*(d[:,k].min(1)<45).mean()))
print('pierwsze 2600 pkt bez zwierz. %.0f%%, reszta %.0f%%'%(100*(m[:2600]>50).mean(),100*(m[2600:]>50).mean()))
