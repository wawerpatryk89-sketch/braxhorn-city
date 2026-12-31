# wypelnia tlo atlasu kolorem najblizszej wyspy UV (bez bialych kropek na szwach)
import json,sys,os,zlib,numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import distance_transform_edt as edt
Image.MAX_IMAGE_PIXELS=None
OUT='/home/claude/brax/pub/p/'; CH=json.load(open('/home/claude/brax/postacie.json')); only=sys.argv[1:] or list(CH)
def uvidx(f):
    b=zlib.decompress(open(f,'rb').read()[4:],-15); n=int.from_bytes(b[:4],'little'); h=json.loads(b[4:4+n]); o=4+n; nv,ni=h['nv'],h['ni']; o+=nv*3*2*2
    z=np.frombuffer(b,np.uint8,nv*2*2,o).astype(np.int32); z=z[:nv*2]|(z[nv*2:]<<8); d=(z>>1)^-(z&1); a=np.cumsum(d.reshape(2,nv),axis=1); a=((a+32768)&65535)-32768; o+=nv*2*2+nv*4+nv*4
    z=np.frombuffer(b,np.uint8,ni*3,o).astype(np.int64); z=z[:ni]|(z[ni:2*ni]<<8)|(z[2*ni:]<<16); i=np.cumsum((z>>1)^-(z&1)); return a.T/32767,i.reshape(-1,3)
for id_ in only:
    c=CH[id_]; uv,I=uvidx(OUT+id_+'.bin'); d=os.path.dirname(c['tex']); nm=[x for x in os.listdir(d) if 'normal' in x.lower()]
    for src,dst,mx,q in[(c['tex'],OUT+id_+'.webp',1536,82)]+([(os.path.join(d,nm[0]),OUT+id_+'_n.webp',1024,74)] if nm else []):
        im=Image.open(src).convert('RGB'); im.thumbnail((2048,2048),Image.LANCZOS) if max(im.size)>2048 else None; W,H=im.size; m=Image.new('L',(W,H),0); D=ImageDraw.Draw(m); P=uv*[W,-H]+[0,H]
        for t in I: D.polygon([tuple(P[k]) for k in t],fill=255)
        m=np.array(m)>0
        from scipy.ndimage import binary_erosion as be
        s=be(m,iterations=1); ix=edt(~s,return_distances=False,return_indices=True); a=np.array(im)[ix[0],ix[1]]; im=Image.fromarray(a); im.thumbnail((mx,mx),Image.LANCZOS); im.save(dst,quality=q,method=5)
    print(id_,'pokrycie %.2f'%m.mean(),os.path.getsize(OUT+id_+'.webp')>>10,flush=True)
