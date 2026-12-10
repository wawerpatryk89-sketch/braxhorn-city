import io,os,requests,zipfile,subprocess
# plik APK w wydaniu GitHuba: numer zasobu (asset id) i rozmiar w bajtach — domyślnie braxhorn-miastogl-0a912b9.apk
ASSET=os.environ.get('BRAX_APK_ASSET','861232461'); ROZMIAR=int(os.environ.get('BRAX_APK_ROZMIAR','1685534864'))
REPO=os.environ.get('BRAX_REPO','wawerpatryk89-sketch/braxhorn-city'); KATALOG=os.environ.get('BRAX_REPO_DIR','.')
def url():
    tok=subprocess.check_output(['gh','auth','token'],cwd=KATALOG).decode().strip()
    r=requests.get('https://api.github.com/repos/'+REPO+'/releases/assets/'+ASSET,headers={'Authorization':'Bearer '+tok,'Accept':'application/octet-stream'},allow_redirects=False)
    return r.headers['Location']
class Zdalny(io.RawIOBase):
    def __init__(s,u,blok=4<<20): s.u=u;s.p=0;s.blok=blok;s.c={};s.ses=requests.Session()
    def seekable(s): return True
    def readable(s): return True
    def tell(s): return s.p
    def seek(s,o,w=0):
        s.p = o if w==0 else s.p+o if w==1 else ROZMIAR+o; return s.p
    def _b(s,i):
        if i not in s.c:
            a=i*s.blok; b=min(ROZMIAR,a+s.blok)-1
            r=s.ses.get(s.u,headers={'Range':f'bytes={a}-{b}'},timeout=120); r.raise_for_status()
            if len(s.c)>40: s.c.pop(next(iter(s.c)))
            s.c[i]=r.content
        return s.c[i]
    def readinto(s,buf):
        d=s._czytaj(len(buf)); buf[:len(d)]=d; return len(d)
    def _czytaj(s,n=-1):
        if n<0: n=ROZMIAR-s.p
        out=bytearray()
        while n>0 and s.p<ROZMIAR:
            i=s.p//s.blok; d=s._b(i); o=s.p-i*s.blok; k=d[o:o+n]
            out+=k; s.p+=len(k); n-=len(k)
        return bytes(out)
def otworz(): return zipfile.ZipFile(io.BufferedReader(Zdalny(url()),buffer_size=1<<20))
