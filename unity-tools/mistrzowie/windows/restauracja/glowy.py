# tekstury postaci: ciało, głowa (z zabarwioną skórą pod włosami), rzęsy
from wspolne import *
from PIL import Image
otworz(); sc=bpy.data.scenes.new('w'); sc.render.engine='CYCLES'; sc.cycles.samples=1; sc.cycles.device='CPU'; sc.render.bake.margin=0; bpy.context.window.scene=sc; sr=lambda a:np.where(a<=.0031308,a*12.92,1.055*np.clip(a,0,1)**(1/2.4)-.055)
def upl(m,inp,px):
    k=m.copy(); nt=k.node_tree; p=principled(k); me=bpy.data.meshes.new('p'); me.from_pydata([(0,0,0),(1,0,0),(1,1,0),(0,1,0)],[],[(0,1,2,3)]); u=me.uv_layers.new(name='UVMap'); u.data.foreach_set('uv',[0,0,1,0,1,1,0,1]); o=bpy.data.objects.new('p',me); sc.collection.objects.link(o); me.materials.append(k)
    im=bpy.data.images.new('w',px,px,float_buffer=True); im.colorspace_settings.name='Non-Color'; t=nt.nodes.new('ShaderNodeTexImage'); t.image=im; nt.nodes.active=t; e=nt.nodes.new('ShaderNodeEmission'); s=p.inputs[inp]
    if s.is_linked: nt.links.new(s.links[0].from_socket,e.inputs[0])
    else: v=s.default_value; e.inputs[0].default_value=tuple(v) if hasattr(v,'__len__') else (v,v,v,1)
    nt.links.new(e.outputs[0],next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL').inputs[0]); [x.select_set(False) for x in bpy.context.selected_objects]; o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.bake(type='EMIT',margin=0)
    a=np.empty(px*px*4,np.float32); im.pixels.foreach_get(a); bpy.data.objects.remove(o); bpy.data.images.remove(im); return a.reshape(px,px,4)[::-1,:,:3].copy()
R={}
def z(a,f,q=93): Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8)).save(G+'tex/'+f+'.jpg',quality=q,subsampling=0)
for kto in ['szef kuchni','kucharka','kelnerka','kelner','hostessa','gość','gościni','barman']:
    for cz in('body','head'):
        m=bpy.data.materials[f'{kto} {cz}']; f=plik(m.name); p=principled(m); z(sr(upl(m,'Base Color',2048)),f+'_k'); r=upl(m,'Roughness',1024)[:,:,0]; z(np.stack([np.ones_like(r),r,np.zeros_like(r)],2),f+'_m',90)
        n=next(x for x in m.node_tree.nodes if x.type=='NORMAL_MAP'); im=n.inputs['Color'].links[0].from_node.image; w,h=im.size; a=np.empty(w*h*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(h,w,4)[::-1,:,:3]; Image.fromarray((a*255+.5).astype(np.uint8)).resize((1024,1024),Image.LANCZOS).save(G+'tex/'+f+'_n.jpg',quality=94,subsampling=0); R[f]=dict(szorst=float(r.mean()),sila=n.inputs['Strength'].default_value,sss=p.inputs['Subsurface Weight'].default_value); print(f,R[f],flush=True)
    m=bpy.data.materials.get(kto+' opacity')
    if m:
        im=next(x.image for x in m.node_tree.nodes if x.type=='TEX_IMAGE'); w,h=im.size; a=np.empty(w*h*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(h,w,4)[::-1]; Image.fromarray((a*255+.5).astype(np.uint8)).resize((512,512 if w==h else 256),Image.LANCZOS).save(G+'tex/'+plik(m.name)+'_k.png'); print('opacity',kto,a.reshape(-1,4).mean(0).round(2))
json.dump(R,open(G+'glowy.json','w'),ensure_ascii=False)
