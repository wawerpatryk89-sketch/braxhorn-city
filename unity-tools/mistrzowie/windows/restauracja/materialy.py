from wspolne import *
from PIL import Image
otworz(); M=json.load(open(G+'maty.json')); K=json.load(open(G+'kafle.json')); R={}
def wgore(s):
    if not s.is_linked: return None
    q=[s.links[0].from_node]; w=set()
    while q:
        n=q.pop(0)
        if n.name in w: continue
        w.add(n.name)
        if n.type=='TEX_IMAGE' and n.image: return n.image
        for i in n.inputs:
            if i.is_linked: q.append(i.links[0].from_node)
def tab(im,px,kan=3):
    w,h=im.size; a=np.empty(w*h*im.channels,np.float32); im.pixels.foreach_get(a); a=a.reshape(h,w,im.channels)[::-1]; a=a[:,:,:kan] if kan>1 else a[:,:,0]
    if im.is_float and im.colorspace_settings.name.startswith('sRGB'): a=np.clip(a,0,1); a=np.where(a<=.0031308,a*12.92,1.055*a**(1/2.4)-.055)
    b=Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8)); s=px/max(w,h); return b if s>=1 else b.resize((round(w*s),round(h*s)),Image.LANCZOS)
for n in M:
    if n in K: continue
    m=bpy.data.materials.get(n) or next((x for x in bpy.data.materials if x.name.startswith(n+'.')),None); p=principled(m); d={}
    if n=='shrub_04': print([(x.type,x.name,getattr(x,'image',None) and x.image.name, getattr(x,'node_tree',None) and x.node_tree.name) for x in m.node_tree.nodes])
    if n=='shrub_04':
        I_={x.image.name.split('_')[-1].split('.')[0] if 'nor' not in x.image.name else 'nor':x.image for x in m.node_tree.nodes if x.type=='TEX_IMAGE'}; k=tab(I_['diff'],1024); k.putalpha(tab(I_['alpha'],1024,1).resize(k.size)); k.save(G+'tex/shrub_04_k.png'); tab(I_['nor'],1024).save(G+'tex/shrub_04_n.jpg',quality=94,subsampling=0)
        kk=np.asarray(k,np.float32)/255; w=kk[:,:,3]>.5; R[n]=dict(typ='obraz',alfa=True,normal=True,kolor=[float(x) for x in (kk[w][:,:3]**2.2).mean(0)],szorst=.55,metal=0.,coat=0.); print(n,R[n]); continue
    if p is None:
        e=next((x for x in m.node_tree.nodes if x.type=='EMISSION'),None); d['typ']='swiatlo' if e else 'szklo'
        if e and not e.inputs[0].is_linked:
            d['kolor']=list(e.inputs[0].default_value[:3]); mr=next((x for x in m.node_tree.nodes if x.type=='MAP_RANGE'),None); d['moc']=mr.inputs['To Min'].default_value if mr else e.inputs[1].default_value; d['kamera']=mr.inputs['To Max'].default_value if mr else d['moc']
        g=next((x for x in m.node_tree.nodes if x.type in('BSDF_GLASS','BSDF_TRANSPARENT','BSDF_TRANSLUCENT')),None)
        if not e and g: d['kolor']=list((g.inputs.get('Color') or g.inputs[0]).default_value[:3])
    else:
        I=p.inputs; im=wgore(I['Base Color']); d.update(kolor=list(I['Base Color'].default_value[:3]),szorst=I['Roughness'].default_value,metal=I['Metallic'].default_value,coat=I['Coat Weight'].default_value,sss=I['Subsurface Weight'].default_value)
        if im is None: d['typ']='zmienny' if I['Base Color'].is_linked else 'staly'
        else:
            d['typ']='obraz'; f=plik(n); px=2048 if n in('bull_head','strawberry_chocolate_cake','palma liść') else 1024; k=tab(im,px); al=wgore(I['Alpha']); 
            if al: a=tab(al,px,1).resize(k.size); k.putalpha(a); k.save(G+'tex/'+f+'_k.png'); d['alfa']=True
            else: k.save(G+'tex/'+f+'_k.jpg',quality=93,subsampling=0)
            kk=np.asarray(k.convert('RGB'),np.float32)/255; w=(np.asarray(k)[:,:,3]>128) if al else np.ones(kk.shape[:2],bool); d['kolor']=[float(x) for x in (kk[w]**2.2).mean(0)]
            r=wgore(I['Roughness']); t=wgore(I['Metallic']); q=min(px,1024)
            rr=np.asarray(tab(r,q,1)) if r else np.full((64,64),int(d['szorst']*255),np.uint8); mm=np.asarray(tab(t,q,1).resize(rr.shape[::-1])) if t else np.full(rr.shape,int(d['metal']*255),np.uint8)
            Image.fromarray(np.stack([np.full(rr.shape,255,np.uint8),rr,mm],2)).save(G+'tex/'+f+'_m.jpg',quality=92,subsampling=0); d['szorst']=float(rr.mean()/255); d['metal']=float(mm.mean()/255)
            nn=wgore(I['Normal'])
            if nn: tab(nn,q).save(G+'tex/'+f+'_n.jpg',quality=94,subsampling=0); d['normal']=True
    R[n]=d; print(n,{k:([round(x,3) for x in v] if isinstance(v,list) else v if not isinstance(v,float) else round(v,3)) for k,v in d.items()})
json.dump(R,open(G+'materialy.json','w'),ensure_ascii=False,indent=1)
