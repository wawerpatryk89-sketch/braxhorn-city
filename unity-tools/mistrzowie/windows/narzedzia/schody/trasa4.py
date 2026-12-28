from wy import *
Hn=np.load('/tmp/Hn2.npy'); L=[]
def foto(n,o,cel,fl='sD'): L.append('%s;%.2f;%.2f;%.2f;%.2f;%.2f;%.2f;%s'%(n,*o,*cel,fl))
def h(x,z): return float(g(Hn,x,z))
G=[(n,m,v,t) for f in('1_przystan','2_plaza','3_sawanna_i_las','4_dzungla_i_gory','5_laguna') for n,m,v,t in glb(U+'Modele/budowle/%s.glb'%f)]
b={}
for n,m,v,t in G: 
    lo,hi=v.min(0),v.max(0); a=b.get(n); b[n]=(lo,hi) if a is None else (np.minimum(a[0],lo),np.maximum(a[1],hi))
for n in b:
    if any(q in n for q in('most','stacja','bar','ratow')): print(n,b[n][0].round(1),b[n][1].round(1))
foto('platforma w dol',(243.2,90.4,155.6),(226,40,138)); foto('platforma lewo',(242.5,90.4,155),(238,70,170)); foto('platforma prawo',(242.5,90.4,155),(232,60,128))
foto('stacja z zewnatrz',(-172,h(-172,-262)+.2,-262),(-172,5.8,-274)); foto('stacja srodek 1',(-172,4.5,-274),(-177,5.6,-278)); foto('stacja srodek 2',(-172,4.5,-274),(-167,5.4,-271))
foto('bar plaza z zewnatrz',(-338,h(-338,-206)+.2,-206),(-352,5.2,-206)); foto('bar plaza srodek 1',(-352,3.95,-206),(-358,5,-209)); foto('bar plaza srodek 2',(-352,3.95,-206),(-347,5,-201))
foto('szczyt zakret',(351,82.9,251.6),(348.6,84.4,248.6)); foto('schody liny wielki',(248,h(248,170)+.2,170),(246,92,158))
open('/mnt/user-data/outputs/p/trasa_wyspa.txt','w').write('\n'.join(L)); print(len(L))
