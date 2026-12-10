import io,json,re,bisect,zdalny,UnityPy,collections
INF=json.load(open('lista.json'))   # lista plików APK: python3 lista.py
class Wirt(io.RawIOBase):
    def __init__(s,z,baza):
        cz=[(n,sz) for n,sz,c in INF if re.fullmatch(r'assets/bin/Data/'+re.escape(baza)+r'(\.split\d+)?',n)]
        cz.sort(key=lambda t:int(t[0].rsplit('split',1)[1]) if 'split' in t[0] else 0)
        s.z=z; s.cz=cz; s.of=[0]
        for n,sz in cz: s.of.append(s.of[-1]+sz)
        s.r=s.of[-1]; s.p=0; s.c=collections.OrderedDict(); s.pob=0
    def readable(s): return True
    def seekable(s): return True
    def tell(s): return s.p
    def seek(s,o,w=0):
        s.p = o if w==0 else s.p+o if w==1 else s.r+o; return s.p
    def _cz(s,i):
        if i not in s.c:
            if len(s.c)>260: s.c.popitem(last=False)
            s.c[i]=s.z.read(s.cz[i][0]); s.pob+=1
        return s.c[i]
    def readinto(s,buf):
        n=len(buf); out=0
        while out<n and s.p<s.r:
            i=bisect.bisect_right(s.of,s.p)-1; d=s._cz(i); o=s.p-s.of[i]; k=d[o:o+n-out]
            buf[out:out+len(k)]=k; out+=len(k); s.p+=len(k)
        return out
def laduj(z,baza):
    w=Wirt(z,baza); env=UnityPy.load(io.BufferedReader(w,buffer_size=1<<16)); return env,w
