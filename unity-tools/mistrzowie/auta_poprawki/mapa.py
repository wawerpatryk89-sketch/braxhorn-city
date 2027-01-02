import sys; sys.path.insert(0,'/home/claude/work')
import pickle,glob,numpy as np,okna; from PIL import Image,ImageDraw
src=open('zamkniete.py').read().split('for p,w in PL.items()')[0]; exec(src)
F_={'lewa':lambda V:np.stack([V[:,2],V[:,1],-V[:,0]],1),'prawa':lambda V:np.stack([V[:,2],V[:,1],V[:,0]],1),'przod':lambda V:V,'tyl':lambda V:np.stack([V[:,0],V[:,1],-V[:,2]],1),'gora':lambda V:np.stack([V[:,0],V[:,2],V[:,1]],1),'dol':lambda V:np.stack([V[:,0],V[:,2],-V[:,1]],1)}
W=Image.new('RGB',(1800,1900),'white'); d_=ImageDraw.Draw(W); y=0
for p in('klasyk_syrena_niebieska','klasyk_zuk_bus'):
    A=czesci(pickle.load(open(glob.glob('klasyki/'+PL[p])[0],'rb')),p); B=czesci(pickle.load(open(f'drzwi_{p}.pkl','rb')),p); x=0
    for nz,f in F_.items():
        a=f(A[0]);b=f(B[0]); lo=a.min(0)[:2];hi=a.max(0)[:2]; ZA=okna.glebia(a,A[1],lo,hi,.005);ZB=okna.glebia(b,B[1],lo,hi,.005); d=np.abs(ZA-ZB); g=np.clip((ZB+2.5)/5*200+40,0,255); g[np.abs(ZB)>8]=255; im=np.stack([g,g,g],2); m=(d>.004)&((np.abs(ZA)<8)|(np.abs(ZB)<8)); im[m]=[255,0,0]; im=Image.fromarray(im.astype(np.uint8).transpose(1,0,2)[::-1]); im.thumbnail((590,460))
        W.paste(im,(x%1800,y+470*(x//1800))); d_.text((x%1800+5,y+470*(x//1800)+2),p[7:13]+' '+nz,fill='blue'); x+=600
    y+=945
W.save('foto/A_zamk_mapa.png')
