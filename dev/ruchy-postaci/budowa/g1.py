import sys; sys.path.insert(0,'/home/claude/brax/py')
import gra,json,numpy as np
K,d=gra.bxr(); print(len(K),K); print(len(d)); print({n:(round(len(x['h'])/30,1),round(x['v'],2),'P' if x['petla'] else 'R') for n,x in d.items()})
W=gra.wszystkie(); print(len(W)); K2,L,a=W['doradczyni_6793f1b2']; print(K2==K,[(x['nazwa'],len(x['h']),round(x['fps'],1),round(x['v'],2)) for x in L]); print(a)
import collections; c=collections.Counter(); 
for m,(k,L,a) in W.items(): c.update(a.keys())
print('ile postaci ma swoje:',{n:c.get(n,0) for n in d}); print('nazwy spoza wspolnej',[n for n in c if n not in d])
