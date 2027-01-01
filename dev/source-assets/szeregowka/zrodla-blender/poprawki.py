import json,math,re
D='/home/claude/unity/Assets/Osiedle/Dane/'
n_={}
for i in range(1,5):
    p=f'{D}Dom_{i}.json'; d=json.load(open(p)); mir=i>2
    for e in d['wezly']:
        if re.match(r'Sofa.*_(siedzisko|oparcie)',e['n']): e['k']='n'; n_['poduszki']=n_.get('poduszki',0)+1
        if e['n'].startswith(('modern_arm_chair_01','mid_century_lounge_chair')) and e['typ'] in('','siad'):
            e.update(typ='siad',k='m',h=.42,nazwa='usiądź',szer=.8,pkt=[6.5-1.35 if mir else 1.35,10.55,0.],przod=[(.5 if mir else -.5),-.866,0.]); n_['fotele']=n_.get('fotele',0)+1
    json.dump(d,open(p,'w'),ensure_ascii=False)
p=D+'Ogrod_3.json'; d=json.load(open(p))
ch=[e for e in d['wezly'] if e['n'].startswith('outdoor_table_chair') and e['typ']=='siad']; 
c=[sum(e['pkt'][k] for e in ch)/len(ch) for k in(0,1)]
for e in ch: v=[c[0]-e['pkt'][0],c[1]-e['pkt'][1]]; l=math.hypot(*v); e['przod']=[v[0]/l,v[1]/l,0.]; n_['krzesla']=n_.get('krzesla',0)+1
json.dump(d,open(p,'w'),ensure_ascii=False)
p=D+'Materialy.json'; d=json.load(open(p))
for q in d['materialy']:
    if q['tryb']==1 and not q['dwu']: q['dwu']=1; n_['szyby']=n_.get('szyby',0)+1
json.dump(d,open(p,'w'),ensure_ascii=False,indent=0); print(n_)
