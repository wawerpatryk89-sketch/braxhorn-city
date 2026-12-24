# zapis stanu po rozbiegu, potem szybkie klatki próbne
import pickle,sys;from rys import *
class Stan:pass
def zapisz(w,n):
    w.wez();np.savez(n,wy=w.wy,F=w.F,D=w.D,M=w.M,kr=w.kr[:w.nk],t=w.t,waga=w.waga)
def wczytaj(n):
    q=np.load(n);o=Stan();o.__dict__.update({k:q[k] for k in q.files});o.t=float(o.t);o.waga=float(o.waga);o.M=o.M.copy();o.M[...,0]=grzbiet(o.wy[...,0]);o.M[...,1]=np.clip(cv2.GaussianBlur(o.M[...,1].copy(),(0,0),5.)*1.15,0,1);o.nk=len(o.kr);o.wez=lambda:None;return o
if __name__=='__main__':
    if sys.argv[1]=='stan':
        w=Swiat();t=time.time();czasy=[float(x) for x in sys.argv[2].split(',')]
        while w.t<czasy[-1]+.01:
            w.krok(piana=w.t>czasy[0]-14,krople=any(0<c-w.t<1.7 for c in czasy))
            for c in czasy:
                if abs(w.t-c)<.0167:zapisz(w,f'/tmp/fala/s{c:g}.npz');print(c,w.nk,round(time.time()-t),flush=True)
    else:
        W,H=map(int,sys.argv[2].split('x'));t=time.time();r=Rys(W,H,float(sys.argv[3]));print('start',round(time.time()-t,1));out=[]
        for c in sys.argv[1].split(','):
            w=wczytaj(f'/tmp/fala/s{c}.npz');t=time.time();r.ustaw(w);t1=time.time();KAM=eval(__import__('os').environ.get('KAM','{}'));a=r.klatka(w,**KAM,tryb=int(sys.argv[4]) if len(sys.argv)>4 else 0);print(c,round(t1-t,2),round(time.time()-t1,2),flush=True);cv2.imwrite(f'/tmp/fala/p{c}.jpg',a[...,::-1],[1,92])
        0 and cv2.imwrite('/tmp/fala/niebo.jpg',np.clip(r.nieboimg[::-2,::2,2::-1]*.45,0,1)**.45*255)
