# paczki klipow + indeks
import sys; sys.path.insert(0,'/home/claude/brax/py')
import pickle,json,zlib,os,pakuj,glob
b=pickle.load(open('/home/claude/brax/baza.pkl','rb')); C=b['clips']; O='/home/claude/brax/pub/k/'; os.makedirs(O,exist_ok=True)
for f in glob.glob(O+'*'): os.remove(f)
ind=[]; buf=b''; pk=0
def zrzut():
    global buf,pk
    if buf: open(f'{O}{pk:03d}.bin','wb').write(b'BXK1'+buf); pk+=1; buf=b''
kol=sorted(range(len(C)),key=lambda i:(C[i]['zr']=='wspolna',C[i]['zr']=='postac',C[i].get('od',''),i)); poprz=None; res={}
for i in kol:
    c=C[i]; m,x=pakuj.zapis(c); co=zlib.compressobj(9,zlib.DEFLATED,-15); z=co.compress(x)+co.flush(); g=(c['zr'],c.get('od'))
    if len(buf)+len(z)>900000 or (g!=poprz and len(buf)>350000): zrzut()
    poprz=g; res[i]=(pk,len(buf)+4,len(z),m); buf+=z
zrzut(); json.dump(res,open('/home/claude/brax/paczki.json','w')); print(pk,'paczek',sum(os.path.getsize(f) for f in glob.glob(O+'*'))/1e6,'MB')
