import bpy,json
B='/home/claude/blend/'; N=json.load(open(B+'gra/napisy0.json')); K=1.294; W={}
CZ=['oktagon','sauna','laznia','arena_lesna','tablica','arena_glowna','stanowiska','stolowka','budynki','wiaty','silownia','brama','kadra','bieznia','domek']
for c in CZ:
    with bpy.data.libraries.load(B+f'premium_{c}.blend') as (a,b): S=set(a.objects)
    for n in N:
        if n not in S: W.setdefault(n,[]).append(c)
json.dump({n:dict(N[n],kto=W.get(n,[])) for n in N},open(B+'gra/napisy1.json','w'),ensure_ascii=False)
for n,v in sorted(N.items(),key=lambda t:t[1]['s'][0]): print([round(x/K,1) for x in v['s']],repr(v['x']),W.get(n,'—'))
