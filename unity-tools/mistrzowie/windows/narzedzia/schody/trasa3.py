from wy import *
import pickle
Hn=np.load('/tmp/Hn2.npy'); B=pickle.load(open('/tmp/biegi.pkl','rb')); L=[]
def foto(n,o,cel,fl='sD'): L.append('%s;%.2f;%.2f;%.2f;%.2f;%.2f;%.2f;%s'%(n,*o,*cel,fl))
def h(x,z): return float(g(Hn,x,z))
foto('schody domek nowe',(122,h(122,238.5)+.2,238.5),(125.7,41,246)); foto('skala przy schodach',(120,h(120,256)+.2,256),(127.5,42,257))
foto('wodospad wielki dol',(214,h(214,126)+.2,126),(235,30,142)); foto('wodospad dolny dol',(122.5,h(122.5,72)+.3,72),(121,14.5,87)); foto('jezioro wielki',(248,87.7,163),(245.8,90.2,159.4))
foto('toalety wejscie',(67.95,h(67.95,-299)+.2,-299),(67.95,5.4,-292)); foto('kasa wejscie',(38.6,h(38.6,-293)+.2,-293),(38.6,5.4,-284))
# brzeg morza: biegiem po wodzie po kostki
pts=[]
for x in np.arange(-60,-20,3.):
    z=np.arange(-430,-280,.25); y=g(Hn,np.full_like(z,x),z); i=np.where(y>-.22)[0]; 
    if len(i): pts.append((x,float(y[i[0]]),float(z[i[0]])))
print(pts[:4]); m=pts[len(pts)//2]; foto('brzeg bieg',(m[0],m[1]+.3,m[2]),(m[0]-20,m[1]+1,m[2]),'D')
def sc(nm,q):
    z=[q[0]]
    for p in q[1:]:
        if np.hypot(p[0]-z[-1][0],p[2]-z[-1][2])>2.0 or p is q[-1]: z.append(p)
    L.append('>'+nm+';'+';'.join('%.2f,%.2f,%.2f'%tuple(p) for p in z))
sc('brzeg morza',pts); 
def bieg(nm): 
    P=[e[0] for e in B[nm]]; k=(P[0]-P[3])*[1,0,1]; k/=np.linalg.norm(k); return [P[0]+k*2.5,P[0]+k*1.2]+P
sc('schody_szlak_domek',bieg('schody_szlak_domek')); sc('stopnie_legowisko_pantery_03',bieg('stopnie_legowisko_pantery_03'))
sc('toalety',[(67.95,h(67.95,-299),-299.),(67.95,4.2,-295.),(67.95,4.22,-292.5)]); sc('kasa',[(38.65,3.8,-292.5),(38.65,4.2,-289.),(38.65,4.32,-286.5)])
sc('szlak_szczyt',bieg('schody_szlak_szczyt'))
open('/mnt/user-data/outputs/p/trasa_wyspa.txt','w').write('\n'.join(L)); print(len(L))
