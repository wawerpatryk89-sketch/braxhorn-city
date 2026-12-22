from wspolne import *
BOX=['fartuch biały','fartuch bordo','koszula']; KAFLE={}
from PIL import Image
otworz(); S=bpy.context.scene; T0=time.time()
S.render.engine='CYCLES'; S.cycles.device='CPU'; S.cycles.samples=4; S.cycles.use_denoising=False; S.render.bake.margin=0; S.render.threads_mode='AUTO'
S.view_settings.view_transform='Standard'; S.view_settings.look='None'
sc=bpy.data.scenes.new('wypal'); 
for a in('engine',): sc.render.engine='CYCLES'
sc.cycles.samples=4; sc.cycles.device='CPU'; sc.cycles.use_denoising=False; sc.render.bake.margin=0; bpy.context.window.scene=sc
opis={}
def plaszczyzna(b):
    me=bpy.data.meshes.new('p'); me.from_pydata([(0,0,0),(b,0,0),(b,0,b),(0,0,b)],[],[(0,1,2,3)]); u=me.uv_layers.new(name='UVMap'); u.data.foreach_set('uv',[0,0,1,0,1,1,0,1]); o=bpy.data.objects.new('p',me); sc.collection.objects.link(o); return o
def wypal(m,co,b,px):
    """co: kolor|szorst|normal|swiat -> tablica [px,px,3] 0..1 (liniowo)"""
    k=m.copy(); nt=k.node_tree; p=principled(k); o=plaszczyzna(b); o.data.materials.append(k)
    im=bpy.data.images.new('w',px,px,float_buffer=True,alpha=False); im.colorspace_settings.name='Non-Color'; t=nt.nodes.new('ShaderNodeTexImage'); t.image=im; nt.nodes.active=t; t.select=True
    if co!='normal':
        inp=p.inputs[{'kolor':'Base Color','szorst':'Roughness','swiat':'Emission Color'}[co]]; e=nt.nodes.new('ShaderNodeEmission'); e.inputs[1].default_value=1
        if inp.is_linked: nt.links.new(inp.links[0].from_socket,e.inputs[0])
        else: v=inp.default_value; e.inputs[0].default_value=tuple(v) if hasattr(v,'__len__') else (v,v,v,1)
        out=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'); nt.links.new(e.outputs[0],out.inputs[0])
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.object.bake(type='NORMAL' if co=='normal' else 'EMIT',margin=0)
    a=np.empty(px*px*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(px,px,4)[::-1,:,:3].copy()
    bpy.data.objects.remove(o); bpy.data.images.remove(im); bpy.data.materials.remove(k); return a
def srgb(a): a=np.clip(a,0,1); return np.where(a<=.0031308,a*12.92,1.055*a**(1/2.4)-.055)
def zapisz(a,n,q=93): Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8)).save(G+'tex/'+n+'.jpg',quality=q,subsampling=0)
def bezszwu(a,px):
    n=a.shape[0]-px; w=np.linspace(0,1,n,endpoint=False)+.5/n; w=w*w*(3-2*w)
    b=a[:, :px].copy(); b[:, :n]=a[:, px:px+n]*(1-w)[None,:,None]+a[:, :n]*w[None,:,None]
    c=b[-px:].copy(); # wiersze: obraz jest od góry, dół = v 0
    c[px-n:]=b[-n:]*w[::-1][:,None,None]+b[:n]*(1-w[::-1])[:,None,None]
    return c
for n in BOX+list(KAFLE):
    m=bpy.data.materials[n]; nt=m.node_tree; p=principled(m)
    if n in BOX:
        T=[x for x in nt.nodes if x.type=='TEX_IMAGE']; mp=next(x for x in nt.nodes if x.type=='MAPPING'); bok=1/mp.inputs['Scale'].default_value[0]; rot=list(mp.inputs['Rotation'].default_value)
        uv=nt.nodes.new('ShaderNodeUVMap')
        for t in T: t.projection='FLAT'; nt.links.new(uv.outputs[0],t.inputs[0])
        for r in nt.nodes:
            if r.type=='VALTORGB':
                for e in r.color_ramp.elements: e.color=(1,1,1,1)
        px=1024; kaf=lambda co: wypal(m,co,bok,px)
    else:
        bok,px=KAFLE[n]; rot=[0,0,0]; dod=px//4; kaf=lambda co: bezszwu(wypal(m,co,bok*(px+dod)/px,px+dod),px)
    f=plik(n); d=dict(plik=f,bok=bok,rot=rot,px=px)
    if n=='onyks': k=kaf('swiat'); d['moc']=p.inputs['Emission Strength'].default_value; zapisz(srgb(k),f+'_e'); d['swiat']=k.mean((0,1)).tolist(); d['kolor']=list(p.inputs['Base Color'].default_value[:3])
    else: k=kaf('kolor'); zapisz(srgb(k),f+'_k'); d['kolor']=k.mean((0,1)).tolist()
    if p.inputs['Roughness'].is_linked: r=kaf('szorst')[:,:,0]; d['szorst']=float(r.mean())
    else: r=np.full((px,px),p.inputs['Roughness'].default_value,np.float32); d['szorst']=float(r[0,0])
    if p.inputs['Roughness'].is_linked: zapisz(np.stack([np.ones_like(r),r,np.zeros_like(r)],2),f+'_m')
    if p.inputs['Normal'].is_linked:
        q=kaf('normal'); q=q*2-1; q/=np.linalg.norm(q,axis=2,keepdims=True)+1e-6; d['nmin']=float(q[:,:,2].mean()); zapisz(q*.5+.5,f+'_n',95)
    d['coat']=p.inputs['Coat Weight'].default_value; d['sheen']=p.inputs['Sheen Weight'].default_value; opis[n]=d; print(n,d,round(time.time()-T0),'s',flush=True)
json.dump(opis,open(G+'kafle_stroj.json','w'),ensure_ascii=False,indent=1)
