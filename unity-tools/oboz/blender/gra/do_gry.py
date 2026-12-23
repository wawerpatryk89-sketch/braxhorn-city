import cv2,glob,os,shutil,hashlib
B='/home/claude/blend/gra/'; G='/home/claude/braxhorn-city/unity-city/Assets/Oboz/Premium/'; R='/home/claude/braxhorn-city/unity-city/Assets/'
uz=set(); ob=[]; import gzip,json,struct
for f in sorted(glob.glob(B+'wyn/*.bytes')):
    d=gzip.open(f).read(); h=json.loads(d[8:8+struct.unpack('<i',d[4:8])[0]]); uz|={c['rodzina'] for c in h['czesci']}; shutil.copy(f,G+os.path.basename(f))
for old in glob.glob(G+'kafle/*')+glob.glob(G+'obrazy/*'):
    if not old.endswith('.meta'): os.remove(old)
for r in uz:
    if r in('ogien','tartan','zwir','linia'): continue
    if r.startswith('grafika:'): ob.append(r[8:]); continue
    n={'metal':256,'skora':512,'tkanina':512,'kamien':1024,'przekroj':512}.get(r,1024)
    for k in 'kn': a=cv2.imread(B+f'tex/{r}_{k}.png'); cv2.imwrite(G+f'kafle/{r}_{k}.jpg',cv2.resize(a,(n,n),interpolation=cv2.INTER_AREA),[1,93])
def meta(p):
    rel=os.path.relpath(p,R); m=p+'.meta'; g=hashlib.sha256(('oboz/premium/'+rel).encode()).hexdigest()[:32]
    if os.path.exists(m): return
    if p.endswith(('.png','.jpg')): b='TextureImporter:\n  externalObjects: {}\n  serializedVersion: 13\n  mipmaps:\n    enableMipMap: 1\n    sRGBTexture: %d\n  textureType: %d\n  maxTextureSize: 2048\n'%((0,1) if '_n.' in p else ((0,0) if 'mapa_' in p else (1,0)))
    else: b='TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    open(m,'w').write('fileFormatVersion: 2\nguid: '+g+'\n'+b)
for d,_,F in os.walk(G):
    for f in F:
        p=os.path.join(d,f)
        if f.endswith('.meta'):
            if not os.path.exists(p[:-5]): os.remove(p)
        elif not f.endswith('.shader'): meta(p)
import subprocess,tempfile
with tempfile.TemporaryDirectory() as t:
    [shutil.copy(B+'obrazy/'+n,t) for n in ob]; subprocess.run(['python3','premium_obrazy.py','pakuj',t,'/tmp/czapka_enc/recipient.crt'],cwd='/home/claude/braxhorn-city/unity-tools/oboz',check=True)
print(sorted(uz)); print('MB',round(sum(os.path.getsize(os.path.join(d,f)) for d,_,F in os.walk(G) for f in F)/1e6,1))
