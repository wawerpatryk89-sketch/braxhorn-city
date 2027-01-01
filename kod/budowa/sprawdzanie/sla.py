import json,collections
W=json.load(open('/tmp/sl.json')); q=lambda a,p:sorted(a)[min(len(a)-1,int(len(a)*p))] if a else 0
def g(x,s): return [v*175 for v in (x if isinstance(x,list) else [])]
G=collections.defaultdict(list); K=collections.defaultdict(list); pod={}
for w in W:
    if w[2]=='Walka': grp='walka (nie ruszam)'
    elif w[2]=='Taniec': grp='taniec'
    elif w[4]: grp='chód/bieg'
    else: grp='reszta'
    v=g(w[7],w[6]); G[grp]+=v; K[(grp,w[1])]+=v
for k,v in G.items(): print(k,'n',len(v),'med %.1f 95%% %.1f 99%% %.1f max %.1f cm/s'%(q(v,.5),q(v,.95),q(v,.99),max(v)))
R=[(max(g(w[7],0) or [0]),w[0][:14],w[1],w[3],round(w[5],2),len(w[7]) if isinstance(w[7],list) else 0) for w in W if w[2] not in('Walka','Taniec')]
R.sort(reverse=True); print([ (round(a),)+tuple(b) for a,*b in R[:30]]); print('ile z max>60:',sum(r[0]>60 for r in R),'z',len(R)); c=collections.Counter(r[2] for r in R if r[0]>60); print(c.most_common(50))

print('--- STOPA PODPOROWA'); PG=collections.defaultdict(list); PK=collections.defaultdict(list)
for w in W:
    grp='walka' if w[2]=='Walka' else 'taniec' if w[2]=='Taniec' else 'chód/bieg' if w[4] else 'reszta'; v=[x*175 for x in w[8]] if len(w)>8 and w[8] else []
    PG[grp]+=v; PK[(grp,w[1])]+=v
for k,v in PG.items(): print(k,len(v),'med %.1f 95%% %.1f 99%% %.1f 99.9%% %.1f max %.1f'%(q(v,.5),q(v,.95),q(v,.99),q(v,.999),max(v)))
for gr in('chód/bieg','reszta'): print(gr,[(k[1],round(q(v,.95),1),round(q(v,.99),1),round(max(v))) for k,v in sorted(PK.items(),key=lambda x:-q(x[1],.99)) if v and k[0]==gr][:24])
