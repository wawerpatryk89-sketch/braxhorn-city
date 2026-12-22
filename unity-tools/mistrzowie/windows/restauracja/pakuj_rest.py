# opis dla gry + folder paczki
from pathlib import Path; import json,shutil,re,sys,numpy as np
from PIL import Image
sys.path.insert(0,'/home/claude/win/restauracja/tools'); import styczne
W=Path('/home/claude/win/restauracja'); G=W/'gra'; D=W/'pakiet/Assets/Windows/Modele/Restauracja'; shutil.rmtree(W/'pakiet',ignore_errors=True); (D/'tex').mkdir(parents=True); (D/'glosy').mkdir()
O=json.load(open(G/'opis.json')); R=json.load(open(G/'materialy.json')); K=json.load(open(G/'kafle.json')); GL=json.load(open(G/'glowy.json')); KO=json.load(open(G/'kostki.json')); KS=json.load(open(G/'kafle_stroj.json'))
EXP=.9; lampy=O['emaks']/np.pi*EXP; T=lambda n,e:(G/'tex'/(n+e)).exists()
pl=lambda n: re.sub(r'[^a-z0-9]+','_',n.lower()).strip('_'); po={d['plik']:(n,d) for n,d in K.items()}; ob={pl(n):(n,d) for n,d in R.items() if d['typ']=='obraz'}
MESZEK={'welur_zielony':(.05,.16,.11),'welur_bursztyn':(.30,.15,.05),'len_jasny':(.10,.10,.09)}; M=[]
for n in O['materialy']:
    m=dict(nazwa=n,szorst=1.,metal=0.,r=.5,g=.5,b=.5,swiecenie=0.,liscie=False,dwustronny=False,tkanina=False,szklo=False,wlosy=False,skora=False)
    if n in po: d=po[n][1]; m.update(szorst=d['szorst']*(1-.5*min(d.get('coat',0),1)),r=d['kolor'][0],g=d['kolor'][1],b=d['kolor'][2])
    if n in ob: d=ob[n][1]; m.update(szorst=d['szorst'],metal=d['metal']); m['liscie']=bool(d.get('alfa')); m['dwustronny']=bool(d.get('alfa')) or 'calathea' in n or 'anthurium' in n
    if n=='paleta': m['swiecenie']=float(O['swiecenie'])
    if n=='onyks': m['swiecenie']=1.25
    if n in MESZEK: m['tkanina']=True; m['r'],m['g'],m['b']=MESZEK[n]
    M.append(m)
WL={'hostessa':(.010,.008,.007),'gość':(.012,.009,.008),'kucharka':(.010,.008,.007),'gościni':(.060,.030,.016),'kelnerka':(.085,.038,.018),'kelner':(.036,.020,.012)}
IM={'hostessa':'Hostessa','kelner':'Kelner','gościni':'Kobieta przy stoliku','gość':'Mężczyzna przy stoliku','kelnerka':'Kelnerka','barman':'Barman','szef kuchni':'Szef kuchni','kucharka':'Kucharka'}; OS=[]
def rd(f): b=open(f,'rb').read(); n=int.from_bytes(b[12:16],'little'); return json.loads(b[20:20+n])
for f in sorted(G.glob('zaloga_*.json')):
    I=json.load(open(f)); gl='Zaloga_'+f.stem[7:]+'.glb'; g=rd(G/gl); ms=[]
    for x in g['materials']:
        n=x['name'].replace('G|',''); m=dict(nazwa=n,szorst=1.,metal=0.,r=.5,g=.5,b=.5,swiecenie=0.,liscie=n.endswith('_opacity'),dwustronny=False,tkanina=False,szklo=False,wlosy=n.endswith('_wlosy'),skora=n.endswith('_head'))
        if m['wlosy']: m['r'],m['g'],m['b']=WL[I['kto']]; m['szorst']=.62
        if n in I['kolory']: k=I['kolory'][n]; m['r'],m['g'],m['b']=k['kolor'][:3]; m['szorst']=k['szorst']; m['metal']=k['metal']; m['szklo']=k['szklo'] and 'wino' not in n
        if n=='k_wino_czerwone': m.update(r=.10,g=.004,b=.008,szorst=.06)
        if n=='k_wino_biale': m.update(r=.80,g=.62,b=.22,szorst=.06)
        if n.endswith('_opacity'): m['szorst']=.7
        assert m['wlosy'] or m['szklo'] or n in I['kolory'] or T(n,'_k.jpg') or T(n,'_k.png'),n
        ms.append(m)
    k=KO[I['kto']]; kost=[]
    for i in range(6): kost+= [float(v) for v in k['lampy'][i]]+[float(k['niebo'][i])]
    OS.append(dict(kto=I['kto'],imie=IM[I['kto']],plik=gl,korzen=I['korzen'],miejsce=I['miejsce'],kostka=kost,droga=[*I['droga'][0][:2],*I['droga'][-1][:2]],obrot=I['obrot'],klatki=I['klatki'],materialy=ms)); shutil.copy(G/gl,D/gl); print(gl,'styczne',styczne.dodaj(D/gl,lambda n: T(n.replace('G|',''),'_n.jpg')))
Q=[('q0_hostessa_powitanie',11,'hostessa'),('q1_kelner_1_zamowienie',10,'kelner'),('q2_gosc_kobieta_1',112,'gościni'),('q3_kelner_2_polecenie',222,'kelner'),('q4_gosc_kobieta_2',377,'gościni'),('q5_kelner_3_potwierdzenie',494,'kelner'),('q6_barman_koktajl',10,'barman'),('q7_szef_steki',17,'szef kuchni')]
zg=W/'zip/BRAXHORN_Restauracja_Marina_V3/glosy'
for q,_,_ in Q: shutil.copy(zg/(q+'.wav'),D/'glosy'/(q+'.wav'))
json.dump(dict(lampy=float(lampy),materialy=M,osoby=OS,glosy=[dict(plik=q+'.wav',od=(f-1)/30,kto=k) for q,f,k in Q]),open(D/'Restauracja_Opis.json','w'),ensure_ascii=False,indent=1)
shutil.copy(G/'Restauracja.glb',D); shutil.copy(G/'Restauracja_Kolizje.json',D)
uz=set(O['materialy'])|{x['nazwa'] for o in OS for x in o['materialy']}|{'wlosy'}; n=0
for t in sorted((G/'tex').iterdir()):
    b=re.sub(r'_[kmne]$','',t.stem)
    if b not in uz or b.startswith('wine_bottles_01_glass'): continue
    im=Image.open(t); w,h=im.size
    if w%4 or h%4 or w&(w-1) or h&(h-1): im=im.resize((2**round(np.log2(w)),2**round(np.log2(h))),Image.LANCZOS)
    im.save(D/'tex'/t.name,**({'quality':95,'subsampling':0} if t.suffix=='.jpg' else {})); n+=1
bez=[m['nazwa'] for m in M if m['nazwa'] not in('szyba','krysztal','plomien') and not T(m['nazwa'],'_k.jpg') and not T(m['nazwa'],'_k.png') and m['nazwa']!='onyks']; print('obrazów',n,'bez koloru',bez,'materiałów',len(M),'osób',len(OS),'MB',round(sum(p.stat().st_size for p in D.rglob('*') if p.is_file())/1e6,1))
