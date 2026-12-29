# podgląd: siatka zwierzęcia w rzucie z boku/przodu, cieniowanie płaskie, ziemia z kreskami co 25 cm jadącymi z prędkością chodu
import numpy as np; from PIL import Image, ImageDraw
def rysuj(z,M,v_prz=0.,kier='bok',W=640,H=420,skala=250,sr=(0.,.52,-.05)):
    o=z.skora(M); I=z.I; 
    if kier=='bok': X,Y,Gl=o[:,2],o[:,1],o[:,0]
    elif kier=='przod': X,Y,Gl=-o[:,0],o[:,1],o[:,2]
    elif kier=='gora': X,Y,Gl=o[:,2],-o[:,0],o[:,1]
    else: a=np.radians(35); X=o[:,2]*np.cos(a)-o[:,0]*np.sin(a); Gl=o[:,2]*np.sin(a)+o[:,0]*np.cos(a); Y=o[:,1]*.96+Gl*(-.12)
    c0={'bok':sr[2],'przod':0,'gora':sr[2],'skos':sr[2]*.8}[kier]; px=W/2+(X-c0)*skala; py=H*.86-Y*skala if kier!='gora' else H/2-Y*skala
    im=Image.new('RGB',(W,H),(196,206,214)); d=ImageDraw.Draw(im)
    if kier in('bok',):
        yg=H*.86; d.rectangle([0,yg,W,H],fill=(150,132,104)); 
        for k in range(-12,13): x=W/2+((k*.25-v_prz)%6-3-c0)*skala; d.line([x,yg,x-8,H],fill=(110,92,70),width=2)
    T=o[I]; n=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]); n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9; L=np.array([.55,.75,.35]); L/=np.linalg.norm(L); sh=.38+.62*np.clip(n@L,0,1); por=np.argsort(Gl[I].mean(1)); kol=z.kolT if hasattr(z,'kolT') else np.repeat([[214,140,66]],len(I),0)
    wid=(n@{'bok':np.array([1,0,0.]),'przod':np.array([0,0,1.]),'gora':np.array([0,1.,0]),'skos':np.array([np.cos(np.radians(35)),.15,np.sin(np.radians(35))])}[kier])>0
    P=np.stack([px,py],1)[I]
    for t in por:
        if wid[t]: d.polygon([tuple(P[t,0]),tuple(P[t,1]),tuple(P[t,2])],fill=tuple((kol[t]*sh[t]).astype(int)))
    return im
def kolory(z,plik,siatka):
    # kolor trójkąta z tekstury w GLB
    import io; g=z.g; n=z.id[siatka]; p=g.j['meshes'][g.N[n]['mesh']]['primitives'][0]; uv=g.acc(p['attributes']['TEXCOORD_0']); m=g.j['materials'][p['material']]; t=g.j['textures'][m['pbrMetallicRoughness']['baseColorTexture']['index']]; im=g.j['images'][t['source']]; bv=g.j['bufferViews'][im['bufferView']]; o=bv.get('byteOffset',0); I=Image.open(io.BytesIO(g.d[o:o+bv['byteLength']])).convert('RGB').resize((1024,1024)); a=np.asarray(I); c=uv[z.I].mean(1)%1.; z.kolT=np.clip(a[(c[:,1]*1023).astype(int),(c[:,0]*1023).astype(int)]*1.25,0,255)
def pasek(z,Ms,vs,plik,kier='bok',kol=4,**k):
    r=[rysuj(z,M,v,kier,**k) for M,v in zip(Ms,vs)]; W,H=r[0].size; S=Image.new('RGB',(W*kol,H*((len(r)+kol-1)//kol)))
    for i,x in enumerate(r): S.paste(x,(i%kol*W,i//kol*H))
    S.save(plik,quality=88)
