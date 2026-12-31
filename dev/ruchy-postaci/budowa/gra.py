import struct,numpy as np,glob,os,re
T='/home/claude/brax/gra/txt/'
class R:
    def __init__(s,b): s.b=b; s.p=4
    def S(s): k=s.b[s.p]; v=s.b[s.p+1:s.p+1+k].decode(); s.p+=1+k; return v
    def I(s): v=struct.unpack_from('<i',s.b,s.p)[0]; s.p+=4; return v
    def F(s): v=struct.unpack_from('<f',s.b,s.p)[0]; s.p+=4; return v
    def A(s,n,t): a=np.frombuffer(s.b,t,n,s.p); s.p+=a.nbytes; return a
def bxr(): # wspolna
    b=open(glob.glob(T+'ruchy__*')[0],'rb').read(); r=R(b); K=[r.S() for _ in range(r.I())]; d={}
    for _ in range(r.I()):
        n=r.S(); p=r.b[r.p]!=0; r.p+=1; v=r.F(); m=r.I(); h=r.A(m*3,'<f4').reshape(m,3); st=r.A(m,'<f4'); q=r.A(m*len(K)*4,'<i2').reshape(m,len(K),4); d[n]=dict(nazwa=n,petla=p,v=v,fps=30.,h=h,st=st,q=q)
    assert r.p==len(b),(r.p,len(b)); return K,d
def brw(f):
    b=open(f,'rb').read(); r=R(b); K=[r.S() for _ in range(r.I())]; L=[]
    for _ in range(r.I()):
        n=r.S(); p=r.b[r.p]!=0; r.p+=1; v=r.F(); fps=r.F(); m=r.I(); h=r.A(m*3,'<f4').reshape(m,3); st=r.A(m,'<f4'); q=r.A(m*len(K)*4,'<i2').reshape(m,len(K),4); L.append(dict(nazwa=n,petla=p,v=v,fps=fps,h=h,st=st,q=q))
    a={}
    for _ in range(r.I()): n=r.S(); a[n]=r.I()
    assert r.p==len(b); return K,L,a
def wszystkie(): 
    o={}
    for f in glob.glob(T+'*.bin'):
        if open(f,'rb').read(4)==b'BRW1': o[os.path.basename(f).split('__')[0]]=brw(f)
    return o
