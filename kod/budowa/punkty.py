import json
from PIL import Image,ImageDraw
D='/home/claude/brax/twarz/'; M=json.load(open(D+'siatka.json'))
L=dict(okoA=[[33,246,161,160,159,158,157,173,133],[33,7,163,144,145,153,154,155,133]],okoB=[[263,466,388,387,386,385,384,398,362],[263,249,390,373,374,380,381,382,362]],brA=[[70,63,105,66,107],[46,53,52,65,55]],brB=[[300,293,334,296,336],[276,283,282,295,285]],usta=[[61,185,40,39,37,0,267,269,270,409,291],[61,146,91,181,84,17,314,405,321,375,291]],wn=[[78,191,80,81,82,13,312,311,310,415,308],[78,95,88,178,87,14,317,402,318,324,308]])
K=dict(okoA='cyan',okoB='cyan',brA='yellow',brB='yellow',usta='red',wn='lime')
S=330;C=6
ids=sorted(M)
for k in range(0,len(ids),30):
    g=ids[k:k+30]; im=Image.new('RGB',(C*S,-(-len(g)//C)*S)); d=ImageDraw.Draw(im)
    for n,i in enumerate(g):
        P=M[i]; e=[P[j] for j in(33,263,152,10)]; cx=(P[33][0]+P[263][0])/2; w=abs(P[263][0]-P[33][0])*1.9; cy=(P[168][1]+P[17][1])/2
        b=Image.open(D+'neu/'+i+'.png').convert('RGB'); x0,y0=(cx-w/2),(cy-w/2); b=b.crop([int(v*768) for v in(x0,y0,x0+w,y0+w)]).resize((S,S),3); X,Y=n%C*S,n//C*S; im.paste(b,(X,Y))
        f=lambda j:(X+(P[j][0]-x0)/w*S,Y+(P[j][1]-y0)/w*S)
        for a,ll in L.items():
            for l in ll: d.line([f(j) for j in l],fill=K[a],width=1)
        d.text((X+3,Y+2),i[:24],fill='white')
    im.save(D+f'pkt{k//30}.jpg',quality=88)
