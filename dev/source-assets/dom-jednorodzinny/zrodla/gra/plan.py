import json,matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle as R
from matplotlib.backends.backend_pdf import PdfPages
W=json.load(open('/home/claude/game/walls.json')); rep=json.load(open('/home/claude/game/rep.json')); F2=3.4
T=lambda x,y:(x-2,y+12.5)
def dim(ax,a,b,t,o=(0,0),fs=7):
    (x0,y0),(x1,y1)=T(*a),T(*b); ax.annotate('',(x0+o[0],y0+o[1]),(x1+o[0],y1+o[1]),arrowprops=dict(arrowstyle='<->',lw=.7,color='#1d4f8f')); ax.text((x0+x1)/2+o[0],(y0+y1)/2+o[1],t,fontsize=fs,color='#1d4f8f',ha='center',va='center',rotation=90 if abs(x1-x0)<abs(y1-y0) else 0,bbox=dict(fc='white',ec='none',pad=.6))
def floor(ax,z):
    for n,lo,hi in rep['boxes']:
        if n.startswith(('Sciana','Scianka','Podloga','Strop','Sufit','Grunt','Podjazd','Opaska','Taras','Plyta','Ogrodzenie','Zywoplot','Komin','Drzewo','Slup_mur','Podest','Stopien','Spocznik','Balustrada')) : continue
        if lo[2]<z+1.2 and hi[2]>z+.15 and lo[2]>=z-.4: x,y=T(lo[0],lo[1]); ax.add_patch(R((x,y),hi[0]-lo[0],hi[1]-lo[1],fc='#efe7d8',ec='#a79b83',lw=.4))
    zc=z+1.1
    for name,axx,do,di,u0,u1,z0,z1,ops in W:
        if not(z0<=zc<=z1): continue
        cut=sorted([(max(q[0],u0),min(q[1],u1),q) for q in ops if q[2]-.05<=zc+.35 and q[3]>=zc-.3]); u=u0
        def bar(a,b,c,lw=0,h=None):
            if b-a<.01: return
            x,y,w,hh=(a,min(do,di),b-a,abs(do-di)) if axx=='x' else (min(do,di),a,abs(do-di),b-a); X,Y=T(x,y); ax.add_patch(R((X,Y),w,hh,fc=c,ec='#222' if h else 'none',lw=.4))
        for a,b,q in cut: bar(u,a,'#2b2d31'); bar(a,b,'white' if (name=='Sciana_M_prawa' and q[0]>7) or name=='Scianka_hol_salon' else '#bcd9ea' if q[2]>z+.2 or b-a>1.55 else 'white',h=1); u=max(u,b)
        bar(u,u1,'#2b2d31')
with PdfPages('/home/claude/pkg/Dom_Rzut_wymiary.pdf') as pdf:
    f,ax=plt.subplots(figsize=(11.7,11.7)); ax.add_patch(R((-15,0),30,30,fc='#dfeccf',ec='#333',lw=1.5))
    for n,lo,hi in rep['boxes']:
        c={'Podjazd':'#c9ccd1','Podest_wejscia':'#aeb2b8','Opaska_front':'#c9ccd1','Opaska_tyl':'#c9ccd1','Opaska_lewa':'#c9ccd1','Taras':'#ece6d8','Taras_ogrod':'#ece6d8','Zywoplot_L':'#6f9a55','Zywoplot_P':'#6f9a55','Zywoplot_tyl':'#6f9a55'}.get(n)
        if c: ax.add_patch(R(T(lo[0],lo[1]),hi[0]-lo[0],hi[1]-lo[1],fc=c,ec='#888',lw=.4))
    for x0,x1,y0,y1,t in ((-10,-2.8,5,14,'Garaż\ni pralnia'),(-2.8,8.5,4,12.5,'Dom, 2 kondygnacje'),(0,7.5,0,4,'Kuchnia (parter)'),(8.5,12.7,7,12,'Salon /\nsypialnia')): ax.add_patch(R(T(x0,y0),x1-x0,y1-y0,fc='#f7f7f7',ec='#222',lw=1.2)); ax.text(*T((x0+x1)/2,(y0+y1)/2),t,ha='center',va='center',fontsize=9)
    dim(ax,(-13,-12.5),(17,-12.5),'30,0 m',(0,-1)); dim(ax,(-13,-12.5),(-13,17.5),'30,0 m',(-1,0)); dim(ax,(-9.2,-12.5),(-3.45,-12.5),'brama 5,75',(0,.9)); dim(ax,(3.75,-12.5),(3.75,0),'12,5',(3,0)); dim(ax,(12.7,10.5),(17,10.5),'4,3'); dim(ax,(-13,10),(-10,10),'3,0')
    ax.plot(0,0,'r+',ms=14,mew=2); ax.text(.3,-.5,'początek modelu (0; 0; 0)',color='r',fontsize=9); ax.text(0,-2.2,'ULICA (strona −Z w Unity)',ha='center',fontsize=10); ax.set_xlim(-17.5,17.5); ax.set_ylim(-3.2,31); ax.set_aspect('equal'); ax.axis('off'); ax.set_title('Dom jednorodzinny: działka, wymiary w metrach',fontsize=13); pdf.savefig(f); plt.close(f)
    for z,ttl,rooms,dims in ((0,'Parter, posadzka 0,30 m nad gruntem',(('Kuchnia',3.9,2.0),('Jadalnia',5,7.35),('Salon',7.3,9.3),('Gabinet',3.1,11.8),('Hol',-.6,7.4),('WC',.65,10.5),('Garaż',-5.2,6.4),('Pralnia',-6.6,12.4),('Schody',-1.35,11.2)),(((0,0),(7.5,0),'7,50',(0,-.6)),((-10,5),(-2.8,5),'7,20',(0,-.6)),((-10,5),(-10,14),'9,00',(-.6,0)),((-2.8,12.5),(8.5,12.5),'11,30',(0,.6)),((12.7,7),(12.7,12),'5,00',(.6,0)),((-8.3,5),(-3.35,5),'brama 4,95',(0,.9)),((7.5,0),(7.5,4),'4,00',(.6,0)),((-2.4,9.8),(1.5,9.8),'3,90'),((1.62,8.4),(8.1,8.4),'6,48'))),
        (F2,'Piętro, posadzka 3,70 m nad gruntem',(('Pokój dziecka',0,6.2),('Pokój nastolatka',5.9,5.9),('Korytarz',3,7.9),('Łazienka',1.9,10.4),('Garderoba',4.45,10.9),('Sypialnia',8.6,9.6),('Schody',-1.35,10.6)),(((-2.8,4),(8.5,4),'11,30',(0,-.6)),((-2.8,4),(-2.8,12.5),'8,50',(-.6,0)),((8.5,12),(12.7,12),'4,20',(0,.6)),((5.12,11.6),(8.1,11.6),'2,98')))):
        f,ax=plt.subplots(figsize=(11.7,8.3)); floor(ax,z if z else 0)
        for t,x,y in rooms: ax.text(*T(x,y),t,ha='center',va='center',fontsize=9,weight='bold',bbox=dict(fc='white',ec='none',alpha=.75,pad=1))
        for d in dims: dim(ax,*d)
        ax.set_xlim(-13.5,12); ax.set_ylim(11,27.6) if z==0 else ax.set_ylim(15,26); ax.set_aspect('equal'); ax.axis('off'); ax.set_title('Dom jednorodzinny: '+ttl,fontsize=13); pdf.savefig(f); f.savefig(f'/tmp/plan{1 if z==0 else 2}.png',dpi=80); plt.close(f)
