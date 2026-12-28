from wy import *
import pickle,sys
Hn=np.load('/tmp/Hn.npy'); B=pickle.load(open('/tmp/biegi.pkl','rb')); L=[]
def foto(n,o,cel,fl='sD'): L.append('%s;%.2f;%.2f;%.2f;%.2f;%.2f;%.2f;%s'%(n,*o,*cel,fl))
for nm in('schody_szlak_domek','stopnie_tygrysy_schron_01','stopnie_legowisko_pantery_02','stopnie_szyb_kopalni_02','stopnie_klif_burz_04','schody_szlak_szczyt'):
    P=np.array([e[0] for e in B[nm]]); k=(P[4]-P[0])[[0,2]]; k/=np.linalg.norm(k); s=P[0][[0,2]]-k*3.; foto(nm.replace('_',' '),(s[0],float(g(Hn,*s))+.3,s[1]),P[6]+[0,.6,0])
P=np.array([e[0] for e in B['stopnie_legowisko_pantery_02']]); foto('w polowie schodow',P[100]+[0,.2,0],P[112]+[0,1,0])
foto('jeepy lada',(126.5,4.6,-269.0),(131,5.4,-265)); foto('powitalny wejscie',(-8,4.5,-285.5),(-8,5.4,-276)); foto('budka polki',(35.2,4.4,-285.9),(34.6,5.3,-283.6)); foto('toalety srodek',(68.4,4.3,-294.0),(69,5.2,-290)); foto('jezioro wielki',(248,87.7,163),(245.8,90.2,159.4))
j=json.load(open(U+'Dane/dojscia_i_wieze.json'))['sciezki']; k=json.load(open(U+'Dane/skoki_z_wodospadow.json'))['sciezki']; n=json.load(open(U+'Dane/nawigacja_drogi_unity.json'))['sciezki_piesze']; print({a:len(b) for a,b in n.items() if a not in j and a not in k})
def sc(nm,q,odw=False):
    q=[p for p in q]; q=q[::-1] if odw else q; z=[q[0]]
    for p in q[1:]:
        if np.hypot(p[0]-z[-1][0],p[2]-z[-1][2])>2.0 or p is q[-1]: z.append(p)
    L.append('>'+nm+';'+';'.join('%.2f,%.2f,%.2f'%(p[0],float(g(Hn,p[0],p[2])),p[2]) if abs(g(Hn,p[0],p[2])-p[1])<1.2 else '%.2f,%.2f,%.2f'%tuple(p) for p in z))
for a in('wielki_wodospad','tygrysy_schron','legowisko_pantery','szyb_kopalni','klif_orli'): sc(a,j[a]['punkty'])
for a in('gora_wielkiego_wodospadu','gora_dolnego_wodospadu'): sc(a,k[a]['punkty'])
def bieg(nm): 
    P=[e[0] for e in B[nm]]; k=(P[0]-P[3])*[1,0,1]; k/=np.linalg.norm(k); return [P[0]+k*2.5,P[0]+k*1.2]+P+[P[-1]-k*1.0]
for a in('schody_szlak_domek','schody_szlak_grota_gora'): sc(a,bieg(a))
open('/mnt/user-data/outputs/p/trasa_wyspa.txt','w').write('\n'.join(L)); print(len(L))
