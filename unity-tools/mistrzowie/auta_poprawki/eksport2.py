# ogolny eksport: python3 eksport2.py <wzor sceny> <regex nazwy korzenia> <folder>
import sys,re,pickle,json,glob,os,numpy as np,collections,UnityPy
src=open('/home/claude/work/eksport.py').read()
scena,wz,fol=sys.argv[1:4]
A='/home/claude/pobrane/dane/all/'
env0=UnityPy.Environment(); env0.load_files([glob.glob(A+scena)[0]])
T={};G={}
for o in env0.objects:
    if o.type.name=='Transform':T[o.path_id]=o.read_typetree()
    elif o.type.name=='GameObject':G[o.path_id]=o.read_typetree()
go={p:t['m_GameObject']['m_PathID'] for p,t in T.items()}; name={p:G[go[p]]['m_Name'] for p in T}
child={p:[c['m_PathID'] for c in t['m_Children']] for p,t in T.items()}; par={p:t['m_Father']['m_PathID'] for p,t in T.items()}
pickle.dump((T,G,name,go,child,par),open('/tmp/scena2.pkl','wb'))
src=src.replace("/home/claude/work/scena.pkl","/tmp/scena2.pkl").replace("'*salon_braxhornauto*.bundle'",repr(scena)).replace('/home/claude/work/auta','/home/claude/work/'+fol)
a,b=src.split("auta={}\n"); b=b[b.index("libs={}"):]
wybor='''auta={}
import re as _re
for p in T:
    if _re.search(WZ,name[p]) and not any(True for _ in [0] if par[p] in T and _re.search(WZ,name[par[p]])):
        k=_re.sub(r'[^A-Za-z0-9]+','_',name[p])[:60]
        if k not in auta: auta[k]=p
'''.replace('WZ',repr(wz))
exec(a+wybor+b)
