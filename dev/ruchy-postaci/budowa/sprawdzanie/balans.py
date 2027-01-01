import json,collections
d=json.load(open('/home/claude/w/dane.json')); o=[x for c in range(2) for x in json.load(open(f'/tmp/balans{c}.json'))]
o=[x for x in o if x[5]>.7]; v=sorted(x[3] for x in o); n=len(v); print(n,'mediana',v[n//2],'95%',v[int(n*.95)],'99%',v[int(n*.99)],'poza>2cm',sum(x>2 for x in v),'>5',sum(x>5 for x in v))
m=collections.defaultdict(list)
for x in o:
    if x[3]>2: m[x[2]].append(x)
for i,l in sorted(m.items(),key=lambda a:-max(x[3] for x in a[1]))[:45]: print(i,d['K'][i][0],d['K'][i][1],d['K'][i][2][:16],len(l),sorted({x[1] for x in l})[:5],l[0][3:])
