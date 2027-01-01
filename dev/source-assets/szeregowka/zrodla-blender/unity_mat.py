import sys; sys.path.insert(0,'/home/claude/src')
from core import *; import core, io, unicodedata, re
from PIL import Image, ImageFilter
U='/home/claude/unity/Assets/Osiedle'; TX=U+'/Tekstury'
def asc(s): s=s.replace('ł','l').replace('Ł','L').replace('–','-'); s=unicodedata.normalize('NFKD',s).encode('ascii','ignore').decode(); return re.sub(r'[^A-Za-z0-9]+','_',s).strip('_')
def srgb(l): l=np.clip(np.asarray(l,float),0,None); return np.where(l<=.0031308,l*12.92,1.055*np.power(np.maximum(l,1e-9),1/2.4)-.055)
def lin(s): s=np.asarray(s,float); return np.where(s<=.04045,s/12.92,((s+.055)/1.055)**2.4)
T={}   # zapisane tekstury
def save(arr,name,q=90):
    if os.path.exists(f'{TX}/{name}'): return name
    os.makedirs(TX,exist_ok=True); p=f'{TX}/{name}'; Image.fromarray(np.clip(arr*255+.5,0,255).astype('uint8')).save(p,**({'quality':q} if name.endswith('jpg') else {'optimize':True})); return name
def loadrgb(p,n): im=Image.open(p).convert('RGB'); im=im.resize((n,n),Image.LANCZOS) if im.size!=(n,n) else im; return np.asarray(im).astype(np.float32)/255
BIG={'white_stucco','concrete_wall_008','wood_floor','herringbone_parquet','asphalt_04','oak_wood_planks','rosewood_veneer_02','grass_ground'}
def maska(tex,metal=0):
    k=('m',tex)
    if k not in T:
        r=np.asarray(Image.open(f'{A}/texs/{tex}/rough.jpg').convert('L').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255; a=np.zeros((1024,1024,4)); a[...,0]=metal; a[...,1]=1; a[...,3]=1-r; T[k]=(save(a,f'{tex}_M.png'),float(r.mean()))
    return T[k]
def normal(tex):
    k=('n',tex)
    if k not in T: n=2048 if tex in BIG else 1024; T[k]=save(loadrgb(f'{A}/texs/{tex}/nor.jpg',n),f'{tex}_N.jpg',92)
    return T[k]
ATL={}
def atlas_bins(name,cols):
    """9 odcieni -> komórki atlasu"""
    from scipy.cluster.vq import kmeans2
    u=np.unique(np.round(cols,3),axis=0); c,_=kmeans2(u,min(9,len(u)),seed=1,minit='++'); ATL[name]=c; return c
UVF={}
def uvfun(name):
    """przekształcenie UV (metry) -> UV tekstury"""
    d=MI.get(name)
    if not d: return None
    k=d['kind']
    if k=='pbr' and not d['attr']:
        s=1000/TEXINFO[d['tex']]['dimensions'][0]/d['scale']; g=d['tex'] in GRAIN_U; return (lambda uv:np.c_[-uv[:,1],uv[:,0]]*s) if g else (lambda uv:uv*s)
    if k=='tiles': p=period(d); return lambda uv:uv/p
    if k=='marble': return lambda uv:uv/2.56
    return None
def period(d): w,h=d['w'],d['h']; px=w*max(1,round(1.2/w)); py=h*max(1,round(1.2/h)); px=px*2 if px<1.0 else px; return np.array([px,py])
def hsv(rgb,h,s,v):
    import colorsys
    mx=rgb.max(-1); mn=rgb.min(-1); d=mx-mn+1e-9; r,g,b=rgb[...,0],rgb[...,1],rgb[...,2]; H=np.where(mx==r,(g-b)/d%6,np.where(mx==g,(b-r)/d+2,(r-g)/d+4))/6; S=np.where(mx>0,d/(mx+1e-9),0); H=(H+h-.5)%1; S=np.clip(S*s,0,1); V=mx*v
    i=np.floor(H*6).astype(int)%6; f=H*6-np.floor(H*6); p=V*(1-S); q=V*(1-f*S); t=V*(1-(1-f)*S); return np.stack([np.choose(i,[V,q,p,p,t,V]),np.choose(i,[t,V,V,q,p,p]),np.choose(i,[p,p,t,V,V,q])],-1)
OUT={}; CACHE={}
def cache_load():
    import glob, json
    for f in glob.glob(W+'/mat_*.json'):
        for q in json.load(open(f))['materialy']: CACHE[q['n']]=q
def spec(m):
    """Blender -> opis materiału Unity"""
    n=m.name
    if n in OUT: return OUT[n]
    c_=CACHE.get(asc(n))
    if c_ and all(not c_[k] or os.path.exists(f'{TX}/{c_[k]}') for k in('a','nm','m')): OUT[n]=c_; return c_
    d=MI.get(n); o=dict(n=asc(n),a='',nm='',m='',kol=[1,1,1,1],gl=.5,met=0.,em=[0,0,0],tryb=0,dwu=0,mirror=0)   # tryb 0 nieprz., 1 przezr., 2 cutout
    if not d: ph(m,o)
    else:
        k=d['kind']
        if k=='pbr':
            tx=d['tex']; lum,mean=meanlum(f'{A}/texs/{tx}/diff.jpg'); N=2048 if tx in BIG else 1024; tint=np.array(hexc(d['tint'])[:3]) if d['tint'] else np.ones(3); gain=.5 if False else 1.
            if d['attr']:
                c=ATL.get(n); base=lin(loadrgb(f'{A}/texs/{tx}/diff.jpg',N))@[.2126,.7152,.0722]; v=(base/lum)**d['contrast']; cell=N//3; im=np.zeros((cell*3,cell*3,3)); nr=loadrgb(f'{A}/texs/{tx}/nor.jpg',N); nn=np.zeros_like(im); z=CELL[n]/(TEXINFO[tx]['dimensions'][0]/1000*d['scale']); w=min(N,max(64,int(N*z)))
                crop=np.asarray(Image.fromarray((np.clip(v/2.5,0,1)*255).astype('uint8')).crop((0,0,w,w)).resize((cell,cell),Image.LANCZOS)).astype(float)/255*2.5; cn=np.asarray(Image.fromarray((nr*255).astype('uint8')).crop((0,0,w,w)).resize((cell,cell),Image.LANCZOS)).astype(float)/255
                for q in range(len(c)): y,x=divmod(q,3); im[(2-y)*cell:(3-y)*cell,x*cell:(x+1)*cell]=crop[...,None]*c[q]*tint; nn[(2-y)*cell:(3-y)*cell,x*cell:(x+1)*cell]=cn
                o['a']=save(srgb(im),asc(n)+'_A.jpg'); o['nm']=save(nn,asc(n)+'_N.jpg',92); o['gl']=max(.05,1-min(1,.75*d['rough']+d['rough_add']))
            elif d['mono']:
                key=('a',tx,d['contrast'])
                if key not in T:
                    v=((lin(loadrgb(f'{A}/texs/{tx}/diff.jpg',N))@[.2126,.7152,.0722])/lum)**d['contrast']; kk=float(np.percentile(v,99.3)); T[key]=(save(np.repeat(srgb(np.clip(v/kk,0,1))[...,None],3,2),f'{tx}_c{int(d["contrast"]*100)}_A.jpg'),kk)
                o['a'],kk=T[key]; col=tint*kk; o['kol']=[*srgb(np.clip(col,0,1)).tolist(),1]
            else:
                key=('c',tx,d['hsv'],str(d['tint']))
                if key not in T: im=lin(loadrgb(f'{A}/texs/{tx}/diff.jpg',N))*tint; T[key]=save(srgb(np.clip(hsv(im,*d['hsv']),0,1)),f'{asc(n)}_A.jpg')
                o['a']=T[key]
            if not d['attr']:
                mk,rm=maska(tx); o['nm']=normal(tx) if d['bump'] else ''; o['m']=mk; want=1-min(1,rm*d['rough']+d['rough_add']); o['gl']=float(np.clip(want/max(1-rm,.02),.05,1)); o['bump']=float(min(d['bump'],1.5))
            if d['translucent']: o['dwu']=1
            o['met']=d['metal']
        elif k=='plain':
            c=hexc(d['color']); o['kol']=[*srgb(c[:3]).tolist(),1]; o['gl']=float(np.clip(1-d['rough'],0,.97)); o['met']=float(d['metal'])
            if d['coat']>.3: o['gl']=max(o['gl'],.9)
            if d['trans']: o['tryb']=1; o['kol'][3]=.28 if 'Woda jac' not in n else .72; o['gl']=.95; o['dwu']=1
            if d['emit']: o['em']=(np.array(hexc(d['ecol'] or d['color'])[:3])*d['emit']).tolist()
        elif k=='glass': t_=np.array(d['tint']); o['kol']=[*srgb(t_*.15).tolist(),float(.14 if t_.mean()>.5 else .72)]; o['tryb']=1; o['gl']=.97
        elif k=='emis': c=np.array(hexc(d['color'])[:3]); o['kol']=[*srgb(c).tolist(),1]; o['em']=(c*min(d['strength'],14)).tolist()
        elif k=='sheer': o['tryb']=1; o['kol']=[.96,.95,.92,.55]; o['gl']=.1; o['dwu']=1
        elif k=='leaf':
            f=.5 if (d['val']>1.04 or 'Kwiat' in n) else 1.
            if d['img']: im=lin(loadrgb(d['img'],1024)); im=hsv(im*f,d['hue'],d['sat'],d['val'])*1.25; o['a']=save(srgb(np.clip(im,0,1)),asc(n)+'_A.jpg')
            else: c=hsv(np.array(hexc(d['color'])[:3])[None]*f,d['hue'],d['sat'],d['val'])[0]*1.15; o['kol']=[*srgb(np.clip(c,0,1)).tolist(),1]
            o['gl']=.25; o['dwu']=1
        elif k=='pic': im=loadrgb(d['path'],1024); o['a']=save(im,asc(n)+'_A.jpg'); o['gl']=.3
        elif k in('tiles','marble'): bake(m,d,o)
    if n in('LED ciepły','Oczko LED','Żarówka ciepła','Opal świecący','Świetlik rurowy','Świetlówka LED','Abażur lniany','LED lodówki','Klosz latarni'): o['lamp']=1
    if n=='Abażur lniany': o['em']=[.9,.62,.34]
    if n=='Klosz latarni': o['em']=[6.,5.,3.8]
    OUT[n]=o; return o
def imgof(sock):
    """znajdź obraz podpięty do gniazda"""
    st=[(l.from_node) for l in sock.links]; seen=set()
    while st:
        x=st.pop()
        if x in seen: continue
        seen.add(x)
        if x.type=='TEX_IMAGE' and x.image: return x.image
        for i in x.inputs: st+=[l.from_node for l in i.links]
def pix(im,n,srgb_=True):
    w,h=im.size; a=np.empty(w*h*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(h,w,4)[::-1]; a=np.clip(a,0,1); im.buffers_free(); I=Image.fromarray((a*255).astype('uint8'),'RGBA'); return I if w<=n else I.resize((n,round(n*h/w)),Image.LANCZOS)
def ph(m,o):
    p=[x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED']; n=asc(m.name); o['n']=n
    if not p:
        if 'Ekran' in m.name: e=[x for x in m.node_tree.nodes if x.type=='TEX_IMAGE'][0]; I=pix(e.image,1024).convert('RGB'); os.makedirs(TX,exist_ok=True); I.save(f'{TX}/{n}_A.jpg',quality=92); o['a']=n+'_A.jpg'; o['em']=[1.1]*3; o['emtex']=1
        return
    p=p[0]; I=p.inputs; im=imgof(I['Base Color']); al=imgof(I['Alpha']); nr=imgof(I['Normal']); ro=imgof(I['Roughness']); os.makedirs(TX,exist_ok=True)
    o['kol']=[*srgb(np.array(I['Base Color'].default_value[:3])).tolist(),1] if not im else [1,1,1,1]; o['gl']=1-I['Roughness'].default_value; o['met']=float(I['Metallic'].default_value)
    tr=I['Transmission Weight'].default_value
    if im:
        a=pix(im,1024)
        if al: o['tryb']=2; o['dwu']=1; a.save(f'{TX}/{n}_A.png'); o['a']=n+'_A.png'
        else: a.convert('RGB').save(f'{TX}/{n}_A.jpg',quality=90); o['a']=n+'_A.jpg'
    if nr: pix(nr,1024).convert('RGB').save(f'{TX}/{n}_N.jpg',quality=92); o['nm']=n+'_N.jpg'
    if ro: q=np.asarray(pix(ro,1024)).astype(float)/255; k=np.zeros(q.shape); k[...,0]=q[...,2] if I['Metallic'].links else I['Metallic'].default_value; k[...,1]=1; k[...,3]=1-q[...,1]; Image.fromarray((k*255).astype('uint8'),'RGBA').save(f'{TX}/{n}_M.png',optimize=True); o['m']=n+'_M.png'; o['gl']=1.
    if tr>.3 or 'glass' in n.lower() or 'wine_clear' in n or 'clearwater' in n: o['tryb']=1; o['kol'][3]=.25 if 'orange' not in n and 'yellow' not in n else .6; o['gl']=.95
    if 'leaves' in n or 'botany' in n or 'orbifolia' in n: o['dwu']=1
def bake(m,d,o):
    s=bpy.context.scene; old=s.render.engine; s.render.engine='CYCLES'; s.cycles.samples=4; s.cycles.use_denoising=False; P=period(d) if d['kind']=='tiles' else np.array([2.56,2.56]); me=bpy.data.meshes.new('b'); me.from_pydata([(0,0,0),(P[0],0,0),(P[0],P[1],0),(0,P[1],0)],[],[(0,1,2,3)]); uv=me.uv_layers.new(name='UV'); u2=me.uv_layers.new(name='B')
    for i,(x,y) in enumerate(((0,0),(1,0),(1,1),(0,1))): uv.data[i].uv=(x*P[0],y*P[1]); u2.data[i].uv=(x,y)
    u2.active=True; u2.active_render=False; uv.active_render=True; ob=bpy.data.objects.new('b',me); s.collection.objects.link(ob); me.materials.append(m); im=bpy.data.images.new('bk',1024,1024); nd=m.node_tree.nodes.new('ShaderNodeTexImage'); nd.image=im; m.node_tree.nodes.active=nd; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active=ob; n=asc(m.name); R_={}
    for t in(('DIFFUSE',{'COLOR'}),('ROUGHNESS',set()),('NORMAL',set())):
        im.colorspace_settings.name='sRGB' if t[0]=='DIFFUSE' else 'Non-Color'
        bpy.ops.object.bake(type=t[0],pass_filter=t[1] or {'NONE'},margin=0,use_clear=True); a=np.empty(1024*1024*4,np.float32); im.pixels.foreach_get(a); R_[t[0]]=a.reshape(1024,1024,4)[::-1,:,:3].copy()
    c=R_['DIFFUSE']; o['a']=save(np.clip(srgb(c),0,1) if c.max()<=1.0 else srgb(np.clip(c,0,1)),n+'_A.jpg',92)
    if d['kind']=='tiles': o['nm']=save(R_['NORMAL'],n+'_N.jpg',94)
    k=np.zeros((1024,1024,4)); k[...,1]=1; k[...,3]=1-R_['ROUGHNESS'][...,0]; o['m']=save(k,n+'_M.png'); o['gl']=1.; o['mirror']=int(d['kind']=='marble')
    m.node_tree.nodes.remove(nd); bpy.data.objects.remove(ob); bpy.data.images.remove(im); s.render.engine=old
CELL={'Cegła elewacyjna':.30,'Kostka betonowa szara':.46,'Dachówka płaska grafit':.44,'Płyty tarasowe':.95}
