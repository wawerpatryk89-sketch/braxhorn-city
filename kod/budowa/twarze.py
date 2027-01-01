# punkty twarzy każdej postaci w jednostkach jej modelu -> pub/twarze.json
import json
D='/home/claude/brax/twarz/'; M=json.load(open(D+'siatka.json')); R=json.load(open(D+'ramki.json'))
OA=[[33,246,161,160,159,158,157,173,133],[33,7,163,144,145,153,154,155,133]]; OB=[[362,398,384,385,386,387,388,466,263],[362,382,381,380,374,373,390,249,263]]
BA=[[70,63,105,66,107],[46,53,52,65,55]]; BB=[[336,296,334,293,300],[285,295,282,283,276]]
U=[[61,185,40,39,37,0,267,269,270,409,291],[78,191,80,81,82,13,312,311,310,415,308],[78,95,88,178,87,14,317,402,318,324,308],[61,146,91,181,84,17,314,405,321,375,291]]
def luk(a,g,b,n=9,st=1.0): # łuk od rogu a przez środek g do rogu b (kształt elipsy)
    o=[]
    for i in range(n):
        u=i/(n-1); x=a[0]+(b[0]-a[0])*u; y=a[1]+(b[1]-a[1])*u; s=(1-(2*u-1)**2)**.75; my=(a[1]+b[1])/2; o.append([x,y+(g-my)*s])
    return o
def oko(a,g,d,b): return [luk(a,g,b),luk(a,d,b)]
# zwierzęta: wskazane ręcznie na zdjęciu głowy. oko: lewy róg, góra, dół, prawy róg
Z={
'bulldog':dict(a=oko((.238,.338),.296,.362,(.334,.345)),b=oko((.64,.343),.298,.360,(.724,.338)),br=.245,nos=.498,us=[(.318,.69),(.345,.62),(.374,.559),(.417,.516),(.478,.501),(.551,.516),(.600,.583),(.625,.64),(.644,.69)],br2=.745,typ=1),
'pitbull':dict(a=oko((.259,.36),.335,.383,(.343,.367)),b=oko((.61,.367),.333,.383,(.70,.36)),br=.29,nos=.614,us=[(.345,.775),(.380,.752),(.417,.717),(.448,.69),(.475,.680),(.505,.69),(.539,.711),(.575,.752),(.606,.775)],br2=.80,typ=1),
'ochroniarz_banku_5cc1e1e1':dict(a=oko((.293,.338),.314,.359,(.372,.34)),b=oko((.600,.34),.314,.359,(.681,.338)),br=.25,nos=.48,us=[(.345,.705),(.386,.65),(.417,.62),(.45,.60),(.488,.593),(.525,.60),(.557,.614),(.60,.65),(.640,.70)],br2=.79,typ=1),
'postac_2e5a5505':dict(a=oko((.275,.295),.268,.311,(.370,.30)),b=oko((.608,.30),.268,.309,(.699,.295)),br=.21,nos=.449,us=[(.393,.70),(.411,.672),(.429,.645),(.447,.62),(.488,.573),(.525,.60),(.545,.627),(.575,.668),(.594,.70)],br2=.715,typ=1),
'zadymiarz_021fef69':dict(a=oko((.283,.325),.298,.347,(.370,.335)),b=oko((.598,.335),.292,.347,(.677,.322)),br=.235,nos=.431,us=[(.358,.715),(.371,.655),(.386,.595),(.423,.547),(.481,.516),(.545,.547),(.583,.595),(.600,.655),(.611,.715)],br2=.745,typ=1),
'vexa':dict(a=oko((.339,.423),.412,.444,(.419,.440)),b=oko((.575,.440),.412,.446,(.657,.411)),br=.36,nos=.614,us=[(.392,.622),(.42,.632),(.448,.640),(.472,.642),(.495,.640),(.518,.642),(.545,.641),(.575,.631),(.603,.620)],br2=.716,typ=1),
'krov':dict(a=oko((.333,.436),.440,.470,(.432,.470)),b=oko((.549,.470),.438,.470,(.646,.434)),br=.395,nos=.665,us=[(.399,.718),(.412,.711),(.435,.703),(.462,.698),(.497,.689),(.525,.692),(.551,.702),(.57,.709),(.588,.717)],br2=.804,typ=1),
'brax':dict(a=oko((.319,.450),.452,.488,(.370,.476)),b=oko((.590,.485),.453,.479,(.653,.446)),br=.415,nos=.702,us=[(.405,.719),(.43,.724),(.455,.727),(.472,.728),(.488,.728),(.505,.728),(.525,.727),(.55,.724),(.572,.719)],br2=.80,typ=2),
'nyxa':dict(a=oko((.357,.525),.533,.566,(.415,.560)),b=oko((.553,.557),.533,.566,(.617,.531)),br=.495,nos=.755,us=[(.432,.769),(.45,.775),(.466,.778),(.48,.779),(.493,.779),(.506,.779),(.52,.778),(.536,.775),(.553,.769)],br2=.815,typ=2),
}
o={}
for i,f in R.items():
    X=lambda p:[round(f['cx']+(p[0]-.5)*2*f['r'],4),round(f['cy']-(p[1]-.5)*2*f['r'],4)]
    if i in Z:
        z=Z[i]; u=z['us']; br=lambda e:[[e[0][k][0],z['br']] for k in(0,2,4,6,8)]
        gr=.018; wg=[[x,y-gr*(1-((k-4)/4)**2)**.5] for k,(x,y) in enumerate(u)]; wd=[[x,y+gr*1.4*(1-((k-4)/4)**2)**.5] for k,(x,y) in enumerate(u)]
        e=dict(a=[[X(p) for p in l] for l in z['a']],b=[[X(p) for p in l] for l in z['b']],ba=[X(p) for p in br(z['a'])],bb=[X(p) for p in br(z['b'])],u=[[X(p) for p in l] for l in (wg,u,u,wd)],nos=X((.5,z['nos']))[1],br=X((.5,z['br2']))[1],typ=z['typ'])
    else:
        P=M[i]; q=lambda l:[X(P[j]) for j in l]; sr=lambda a,b:[[round((p[0]+r[0])/2,4),round((p[1]+r[1])/2,4)] for p,r in zip(q(a),q(b))]
        u=[q(l) for l in U]
        if i=='goryl': # kąciki pyska goryla są szerzej i niżej niż u człowieka
            cx=(u[1][0][0]+u[1][-1][0])/2; hw=u[1][-1][0]-cx
            for l in u:
                for p in l: k=(p[0]-cx)/hw; p[0]=round(cx+(p[0]-cx)*1.28,4); p[1]=round(p[1]-.0022*abs(k)**3-.0012,4)
        e=dict(a=[q(l) for l in OA],b=[q(l) for l in OB],ba=sr(*BA),bb=sr(*BB),u=u,nos=X(P[2])[1],br=X(P[152])[1],typ=3 if i=='goryl' else 0)
    if i=='wiechu': e['bo']=1  # okulary przeciwsłoneczne: oczu nie widać
    if i in('dziecko_003f4e46','dziecko_4347020f','wiechu'): e['ok']=1 # okulary
    if i.startswith(('kapitan_','kurier_','marynarz_','lekarz_34571d97')): e['cz']=1 # czapka tuż nad brwiami
    o[i]=e
json.dump(o,open('/home/claude/brax/pub/twarze.json','w'),separators=(',',':')); import os; print(len(o),os.path.getsize('/home/claude/brax/pub/twarze.json')>>10,'KB')
